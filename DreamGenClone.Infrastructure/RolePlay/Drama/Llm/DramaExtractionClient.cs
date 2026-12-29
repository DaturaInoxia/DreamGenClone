using System.Diagnostics;
using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.ModelManager;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Llm;

/// <summary>
/// B-170 ARCHITECTURE-V2 section 14 / T-S2-38: the <c>DramaExtraction</c> role client. It resolves the function's Model
/// Manager row through <see cref="IModelResolutionService"/> (a missing row is <c>DRAMA-CFG-003</c>), makes one batched
/// call over every position, validates every extracted fact against the pinned load-bearing fact types and the step
/// plan (<see cref="ExtractionOutputParser"/>), and returns the facts with every journal-ready
/// <see cref="DramaLlmCallRecord"/>. An unusable answer is re-asked exactly once with the problems quoted; an answer that
/// is still unusable is SILENCE, not a step failure (ARCHITECTURE-V2 section 14, amended 2026-11-10): the client returns
/// no facts plus an <see cref="ExtractionUnusable"/> record carrying the code and reason, so the step commits with any
/// planned <c>lands</c> outcome withheld and the operator can see that the miss was an unreadable answer.
/// <para>
/// Only the model's ANSWER is handled this way. A malformed REQUEST (no positions, a texture fact type in the request),
/// a missing model row, and an infrastructure fault from the completion client still throw and still stop the step: the
/// amendment is about silence, not about swallowing a broken call.
/// </para>
/// </summary>
public sealed class DramaExtractionClient : IDramaExtractionClient
{
    private const string Role = nameof(AppFunction.DramaExtraction);
    private const string ExtractPurpose = "extraction";
    private const string RepairPurpose = "extraction-repair";
    private const string AdjudicationPurpose = "extraction-adjudication";

    /// <summary>
    /// The journaled code for an answer that stayed unreadable after its one repair. It deliberately differs from
    /// <c>DRAMA-EXT-001</c> (extraction contradicts the verifier), so the operator can tell the two apart: an unreadable
    /// answer is silence and the step commits; a contradiction still rejects it.
    /// </summary>
    public const string UnusableAnswerCode = "DRAMA-EXT-003";

    private readonly ICompletionClient _completion;
    private readonly IModelResolutionService _models;

    public DramaExtractionClient(ICompletionClient completion, IModelResolutionService models)
    {
        _completion = completion;
        _models = models;
    }

    public async Task<ExtractionCallResult> ExtractAsync(ExtractionRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Positions);
        ArgumentNullException.ThrowIfNull(request.Checks);
        ArgumentNullException.ThrowIfNull(request.FactTypes);

        if (request.ExcludedScenePassages is { Count: > 0 } passages)
        {
            request = request with { SceneText = LiteraryEvidence.WithoutPassages(request.SceneText, passages) };
        }

        if (request.Positions.Count == 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Step '{request.StepId}' has no rendering position; there is nothing for extraction to read.");
        }

        var context = BuildContext(request);
        var resolved = await ResolveModelAsync(cancellationToken);
        var calls = new List<DramaLlmCallRecord>(2);

        var first = await CallAsync(
            request,
            resolved,
            ExtractionPromptTemplate.SystemPrompt,
            ExtractionPromptTemplate.BuildUserPrompt(request),
            ExtractPurpose,
            1,
            cancellationToken);
        calls.Add(first.Call);

        var parsed = ExtractionOutputParser.Parse(first.Content, context, out var error);
        if (parsed is not null)
        {
            parsed = WithoutLiteraryFacts(parsed, request.ExcludedScenePassages, request.SceneText);
            var confirmed = await ConfirmProseOriginatedAsync(request, resolved, parsed, calls, cancellationToken);
            return new ExtractionCallResult(confirmed.Facts, calls, 1, confirmed.Discarded);
        }

        var problems = new List<string> { error };

        var repaired = await CallAsync(
            request,
            resolved,
            ExtractionPromptTemplate.SystemPrompt,
            ExtractionPromptTemplate.BuildRepairPrompt(request, first.Content, problems),
            RepairPurpose,
            2,
            cancellationToken);
        calls.Add(repaired.Call);

        var repairedParse = ExtractionOutputParser.Parse(repaired.Content, context, out var repairedError);
        if (repairedParse is null)
        {
            // ARCHITECTURE-V2 section 14 (amended 2026-11-10): an answer that is still unreadable after its one repair is
            // treated as silence, not as a failed step. The step reconciles against no facts, withholds any planned
            // landing outcome exactly as an unconfirmed one, and journals this record (code + reason) so the operator
            // can see why the beat's effects were withheld. A malformed request or an infrastructure fault never reaches
            // here - those throw above - so the amendment does not swallow them.
            return new ExtractionCallResult(
                [],
                calls,
                2,
                [],
                new ExtractionUnusable(
                    UnusableAnswerCode,
                    $"the {nameof(AppFunction.DramaExtraction)} answer stayed unusable after one repair: {repairedError} "
                    + "The step treats it as silence (no facts) and withholds any unconfirmed planned outcome "
                    + "(ARCHITECTURE-V2 section 14, amended 2026-11-10)."));
        }

        repairedParse = WithoutLiteraryFacts(repairedParse, request.ExcludedScenePassages, request.SceneText);
        return new ExtractionCallResult(repairedParse.Facts, calls, 2, repairedParse.Discarded);
    }

    private static ExtractionParseResult WithoutLiteraryFacts(
        ExtractionParseResult parsed, IReadOnlyList<string>? passages, string newSceneText)
    {
        if (passages is not { Count: > 0 })
            return parsed;
        var discards = new List<ExtractionDiscard>(parsed.Discarded);
        var facts = LiteraryEvidence.KeepNewFacts(parsed.Facts, passages, discards, newSceneText);
        return new ExtractionParseResult(facts, discards);
    }

    private static ExtractionParseContext BuildContext(ExtractionRequest request)
    {
        if (request.Locations is null || request.Locations.Count == 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Step '{request.StepId}' extraction request has no scenario location vocabulary (ScenarioSetup.locations); "
                + "the extractor cannot address a place without the pinned ids and labels.");
        }

        var agents = new List<ExtractionAgentContext>(request.Positions.Count);
        foreach (var position in request.Positions)
        {
            _ = RequireCovertPrivateText(position, request.StepId);
            var provenance = position.Control == AgentControl.Operator
                ? FactProvenance.Operator
                : FactProvenance.Prose;
            agents.Add(new ExtractionAgentContext(position.AgentId, position.DisplayName, provenance));
        }

        foreach (var entry in request.FactTypes)
        {
            if (entry.Payload.Category != FactCategory.LoadBearing)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='FactType', EntryId='{entry.Id}' field 'category': the synchronous extraction call "
                    + "carries load-bearing fact types only (ARCHITECTURE-V2 section 14; texture extraction is S3).");
            }
        }

        var checkIds = new List<string>(request.Checks.Count);
        foreach (var check in request.Checks)
        {
            checkIds.Add(check.CheckId);
        }

        var cast = new List<ExtractionAgentContext>();
        if (request.Cast is not null)
        {
            cast.Capacity = request.Cast.Count;
            foreach (var position in request.Cast)
            {
                // A cast entry is not a rendering position, so its facts cannot borrow an operator's provenance; the
                // parser only uses these entries to turn a display name into an id.
                cast.Add(new ExtractionAgentContext(position.AgentId, position.DisplayName, FactProvenance.Prose));
            }
        }

        return new ExtractionParseContext(
            agents,
            request.FactTypes,
            checkIds,
            request.Aspects is { Count: > 0 }
                ? request.Aspects.Select(aspect => aspect.Code).ToList()
                : null,
            request.Locations,
            cast);
    }

    private async Task<ResolvedModel> ResolveModelAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await _models.ResolveAsync(AppFunction.DramaExtraction, cancellationToken: cancellationToken);
        }
        catch (ModelResolutionException ex)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                $"The Model Manager row for '{AppFunction.DramaExtraction}' is missing or unusable: {ex.Message}");
        }
    }

/// <summary>
    /// Filters the extraction's prose-originated claims before the reconciler can act on them.
    /// <para>
    /// A claim that the prose "originated" a load-bearing fact is an accusation about prose that is already written, and
    /// acting on it directly failed steps whose prose was innocent: a poker rule read as a disclosure, atmosphere read
    /// as a crossing. Two gates run before such a claim can block a step. The first is free and deterministic - the
    /// quoted evidence must appear in the render that supposedly contains it, so a claim about absent text dies without
    /// a model call. The second is one narrow verdict over the quoted passage; only a confirmed claim survives.
    /// </para>
    /// A verdict that cannot be read keeps the claim: the guard against prose deciding outcomes must not weaken because
    /// one judgement was unreadable.
    /// </summary>
    private async Task<ConfirmedExtraction> ConfirmProseOriginatedAsync(
        ExtractionRequest request,
        ResolvedModel resolved,
        ExtractionParseResult parsed,
        List<DramaLlmCallRecord> calls,
        CancellationToken cancellationToken)
    {
        var confirmed = new List<ExtractedFact>(parsed.Facts.Count);
        var discarded = new List<ExtractionDiscard>(parsed.Discarded);
        foreach (var fact in parsed.Facts)
        {
            // A prologue-aspect fact is coverage bookkeeping, not a claim that the prose originated a load-bearing event:
            // it carries no effects and decides no outcome, and the adjudicator prompt is not about coverage. The parser
            // has already proved its code is one of the step's declared aspects, so it passes straight through.
            if (string.Equals(fact.FactTypeId, PrologueAspectProgress.FactTypeId, StringComparison.Ordinal))
            {
                confirmed.Add(fact);
                continue;
            }

            // The observation guard (2026-11-20): a Perception fact may not turn an incidental physical detail into
            // state. Session 4c4cf8b1 beat 7 recorded noticed(Becky -> Dean) with "the red scrape … bruise" as its
            // evidence, and the injury then became canon even though nothing asked for it and no state could remove it.
            // This gate runs before the planned-outcome pass-through and before the adjudicator: it is deterministic,
            // costs no model call, and a planned confirmation cannot smuggle the detail in either.
            var newCondition = ObservationGrounding.NewPhysicalCondition(fact, request.FactTypes, request.EstablishedDetails);
            if (newCondition is not null)
            {
                discarded.Add(new ExtractionDiscard(
                    null,
                    fact.AgentId,
                    fact.FactTypeId,
                    ObservationGrounding.Reason(fact, newCondition)));
                continue;
            }

            // D-135 section 3.3 (session 31de2d03 step 1): a garment claim must name the article it changes, and the
            // article/garment may be named in the reader-visible paragraph that holds the quoted span: a real removal
            // is often quoted with a pronoun ("she stepped out of the last of it and let it fall"; "drew them down and
            // off"). The paragraph, not the span alone, is the grounder's context (session 2355abfb steps 11-12: the
            // pronoun-only spans dropped the dress and underwear removals, leaving the following beat's wardrobe
            // stale); the earring case's paragraph names no dress.
            var isGarmentFact = GarmentClaimGrounding.IsGarmentFact(fact.FactTypeId);
            var garmentReaderText = isGarmentFact
                ? ReaderVisibleTextFor(request, fact)
                : null;
            if (!GarmentClaimGrounding.IsGrounded(fact, garmentReaderText))
            {
                discarded.Add(new ExtractionDiscard(
                    null,
                    fact.AgentId,
                    fact.FactTypeId,
                    GarmentClaimGrounding.Reason(fact)));
                continue;
            }

            if (fact.PlannedCheckId is not null)
            {
                confirmed.Add(fact);
                continue;
            }

            // S1-2: ground against the text the reader actually saw. A position's <public> is discarded at commit
            // (RepairLoop.PositionRecord), so a claim quoting it quotes prose that never reached the page; a Public fact
            // is grounded in the shared scene (or an operator's own public input), and a Covert/Private fact in that
            // position's own covert/private channels.
            var readerText = isGarmentFact ? garmentReaderText! : ReaderVisibleTextFor(request, fact);
            if (readerText.Length == 0
                || !ProseClaimGrounding.IsGrounded(readerText, fact.EvidenceSpan))
            {
                discarded.Add(new ExtractionDiscard(
                    null,
                    fact.AgentId,
                    fact.FactTypeId,
                    $"fact type '{fact.FactTypeId}' for agent '{fact.AgentId}' was discarded: the quoted evidence "
                    + $"\"{fact.EvidenceSpan}\" does not appear in the reader-visible {fact.Channel} text (source: "
                    + $"{SourceOf(fact)}; prose-claim grounding; a position's discarded <public> is not evidence)."));
                continue;
            }

            var verdict = await CallAsync(
                request,
                resolved,
                AdjudicationPromptTemplate.SystemPrompt,
                AdjudicationPromptTemplate.BuildUserPrompt(fact, RequireFactType(request.FactTypes, fact), readerText),
                AdjudicationPurpose,
                1,
                cancellationToken);
            calls.Add(verdict.Call);

            if (AdjudicationPromptTemplate.ParseVerdict(verdict.Content) is false)
            {
                // B8 (2026-11-28, session 4b579265): the adjudicator refused claims the prose plainly shows - `courted`
                // ("You look better than fine"), `moved`, `husband-neglect-felt` - and each refusal loses the event for the
                // dyad and the theme layer for the rest of the night. The two cases the brief separates:
                //   * the fact names a ROLE this agent cannot hold  -> refuse (that is B1's job, and it is checked by the
                //     fact type's own role semantics, not here);
                //   * the fact is a QUALITATIVE observation the prose supports -> accept at LOWER confidence, never discard.
                // Only the qualitative kinds take the second path, so the guard that stopped a poker rule from reading as a
                // disclosure keeps working for the load-bearing ones.
                if (IsQualitative(fact.FactTypeId))
                {
                    confirmed.Add(fact with { Confidence = fact.Confidence * QualitativeConfidenceScale });
                    continue;
                }

                discarded.Add(new ExtractionDiscard(
                    null,
                    fact.AgentId,
                    fact.FactTypeId,
                    $"fact type '{fact.FactTypeId}' for agent '{fact.AgentId}' was discarded: the adjudicator refused "
                    + $"the prose claim (source: {SourceOf(fact)})."));
                continue;
            }

            confirmed.Add(fact);
        }

        return new ConfirmedExtraction(confirmed, discarded);
    }

    private static string SourceOf(ExtractedFact fact)
        => string.Equals(fact.Provenance, FactProvenance.Operator, StringComparison.Ordinal)
            ? "operator extraction"
            : "prose extraction";

    /// <summary>
    /// D-160 T0.1 (2026-12-02): the adjudicator now receives the claimed fact type's own definition, so it can tell a
    /// commitment ("A future was promised") from an event. The type is pinned in the step's catalog; a claim naming one
    /// that is not is a configuration fault and fails by name rather than being judged blind.
    /// </summary>
    private static FactTypeEntry RequireFactType(IReadOnlyList<FactTypeEntry> factTypes, ExtractedFact fact)
    {
        ArgumentNullException.ThrowIfNull(factTypes);
        ArgumentNullException.ThrowIfNull(fact);

        foreach (var entry in factTypes)
        {
            if (string.Equals(entry.Id, fact.FactTypeId, StringComparison.Ordinal))
            {
                return entry;
            }
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"Kind='FactType', EntryId='{fact.FactTypeId}': the adjudication call cannot judge a claim whose type is "
            + "not in the step's pinned catalog.");
    }

    /// <summary>
    /// B8 (2026-11-28): the QUALITATIVE fact kinds an adjudicator refusal may not lose. These describe what the prose plainly
    /// showed - a courtship, a notice, a man's attention or neglect, a movement - and none of them decides an outcome, so
    /// keeping them at reduced confidence costs nothing and keeps the dyad and the theme layer informed. The load-bearing
    /// kinds (crossings, disclosures) are not here: for those the adjudicator's refusal still discards the claim, which is the
    /// guard SESSION SURVIVAL installed.
    /// </summary>
    private static readonly IReadOnlySet<string> QualitativeFactTypes = new HashSet<string>(StringComparer.Ordinal)
    {
        "courted",
        "noticed",
        "asked",
        "watched",
        "moved",
        "husband-attentive",
        "husband-neglect-felt",
        "attentive",
        // B4/B10 (2026-11-28): the offer that landed on nobody, and the intention a character SAID OUT LOUD. Both are things
        // the page plainly shows, and a refused verdict on either loses the record the night needs; the first measured run
        // with both fact types present discarded one of each.
        "missed",
        "intention",
    };

    private static bool IsQualitative(string factTypeId) => QualitativeFactTypes.Contains(factTypeId);

    /// <summary>How much of a refused claim's confidence survives. A refusal means the reader was unsure, not that the claim
    /// is false, so the fact keeps a third of its weight: enough to be recorded, too little to drive a decision alone.</summary>
    private const decimal QualitativeConfidenceScale = 0.33m;

    private sealed record ConfirmedExtraction(
        IReadOnlyList<ExtractedFact> Facts,
        IReadOnlyList<ExtractionDiscard> Discarded);

    private static string ReaderVisibleTextFor(ExtractionRequest request, ExtractedFact fact)
    {
        ExtractionPosition? position = null;
        foreach (var candidate in request.Positions)
        {
            if (string.Equals(candidate.AgentId, fact.AgentId, StringComparison.Ordinal))
            {
                position = candidate;
                break;
            }
        }

        if (position is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-EXT-002",
                $"The extraction reported a fact for agent '{fact.AgentId}', which is not a rendering position of step '{request.StepId}'.");
        }

        var covertPrivateText = RequireCovertPrivateText(position, request.StepId);
        if (string.Equals(fact.Channel, FactChannels.Public, StringComparison.Ordinal))
        {
            // The scene is every reader's public prose. An operator's own public text is reader-visible too; an engine
            // position's is the discarded scene copy and is deliberately absent from PublicText.
            var parts = new List<string>(2);
            if (!string.IsNullOrWhiteSpace(request.SceneText))
            {
                parts.Add(request.SceneText);
            }

            if (!string.IsNullOrWhiteSpace(position.PublicText))
            {
                parts.Add(position.PublicText);
            }

            return string.Join("\n\n", parts);
        }

        // B4 (2026-11-28, session 4b579265): an OBSERVATION is on the page even when the act is covert. A `watched` fact means
        // "he looked, and she did not know" - the looking is public prose, and the covertness is about who noticed, not about
        // where the evidence lies. Grounding it against the position's covert text alone discarded a true claim whose quoted
        // sentence was in the scene ("Dean had turned from the table... and he looked"), which lost the gaze from the state.
        if (ObservableFactTypes.Contains(fact.FactTypeId) && !string.IsNullOrWhiteSpace(request.SceneText))
        {
            return string.IsNullOrWhiteSpace(covertPrivateText)
                ? request.SceneText
                : request.SceneText + "\n\n" + covertPrivateText;
        }

        return covertPrivateText;
    }

    private static string RequireCovertPrivateText(ExtractionPosition position, string stepId)
    {
        if (position.CovertPrivateText is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Step '{stepId}' extraction position for agent '{position.AgentId}' has null CovertPrivateText; reader-visible text is required.");
        }

        return position.CovertPrivateText;
    }

    /// <summary>
    /// B4: the fact kinds whose ACTION is visible on the page even when the channel is covert. Their evidence may be grounded
    /// in the shared scene, because the observation is what the reader saw; whether the target noticed it is a separate
    /// question, carried by the fact's own args (observer, target).
    /// </summary>
    private static readonly IReadOnlySet<string> ObservableFactTypes = new HashSet<string>(StringComparer.Ordinal)
    {
        "watched",
        "seen",
        "noticed",
        "husband-attentive",
    };

    private async Task<(string Content, DramaLlmCallRecord Call)> CallAsync(
        ExtractionRequest request,
        ResolvedModel resolved,
        string systemPrompt,
        string userMessage,
        string purpose,
        int attempt,
        CancellationToken cancellationToken)
    {
        var requestJson = JsonSerializer.Serialize(new
        {
            system = systemPrompt,
            user = userMessage,
            temperature = resolved.Temperature,
            topP = resolved.TopP,
            maxTokens = resolved.MaxTokens,
            thinking = resolved.ThinkingMode.ToString(),
        }, DramaJson.Options);

        var stopwatch = Stopwatch.StartNew();
        var content = await _completion.GenerateAsync(
            systemPrompt,
            userMessage,
            resolved,
            cancellationToken);
        stopwatch.Stop();

        var record = new DramaLlmCallRecord(
            Guid.NewGuid().ToString("N"),
            request.SessionId,
            request.StepId,
            Role,
            purpose,
            attempt,
            resolved.ModelIdentifier,
            resolved.ProviderName,
            requestJson,
            content,
            null,
            (int)stopwatch.ElapsedMilliseconds,
            DateTime.UtcNow,
            null);

        return (content, record);
    }
}
