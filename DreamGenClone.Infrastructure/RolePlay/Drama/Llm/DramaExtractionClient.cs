using System.Diagnostics;
using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.ModelManager;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Llm;

/// <summary>
/// B-170 ARCHITECTURE-V2 section 14 / T-S2-38: the <c>DramaExtraction</c> role client. It resolves the function's Model
/// Manager row through <see cref="IModelResolutionService"/> (a missing row is <c>DRAMA-CFG-003</c>), makes one batched
/// call over every position, validates every extracted fact against the pinned load-bearing fact types and the step
/// plan (<see cref="ExtractionOutputParser"/>), and returns the facts with every journal-ready
/// <see cref="DramaLlmCallRecord"/>. An unusable answer is re-asked exactly once with the problems quoted; an answer that
/// is still unusable is <c>DRAMA-EXT-001</c>, because the step cannot reconcile against an unreadable extraction
/// (ARCHITECTURE-V2 section 7 stage 9).
/// </summary>
public sealed class DramaExtractionClient : IDramaExtractionClient
{
    private const string Role = nameof(AppFunction.DramaExtraction);
    private const string ExtractPurpose = "extraction";
    private const string RepairPurpose = "extraction-repair";
    private const string AdjudicationPurpose = "extraction-adjudication";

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

        var facts = ExtractionOutputParser.Parse(first.Content, context, out var error);
        if (facts is not null)
        {
            return new ExtractionCallResult(
                await ConfirmProseOriginatedAsync(request, resolved, facts, calls, cancellationToken), calls, 1);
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

        var repairedFacts = ExtractionOutputParser.Parse(repaired.Content, context, out var repairedError);
        if (repairedFacts is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-EXT-001",
                $"The {nameof(AppFunction.DramaExtraction)} answer stayed unusable after one repair: {repairedError}"
                + " The step cannot reconcile against an unreadable extraction (ARCHITECTURE-V2 section 7 stage 9).");
        }

        return new ExtractionCallResult(repairedFacts, calls, 2);
    }

    private static ExtractionParseContext BuildContext(ExtractionRequest request)
    {
        var agents = new List<ExtractionAgentContext>(request.Positions.Count);
        foreach (var position in request.Positions)
        {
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

        return new ExtractionParseContext(agents, request.FactTypes, checkIds);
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
    private async Task<IReadOnlyList<ExtractedFact>> ConfirmProseOriginatedAsync(
        ExtractionRequest request,
        ResolvedModel resolved,
        IReadOnlyList<ExtractedFact> facts,
        List<DramaLlmCallRecord> calls,
        CancellationToken cancellationToken)
    {
        var confirmed = new List<ExtractedFact>(facts.Count);
        foreach (var fact in facts)
        {
            if (fact.PlannedCheckId is not null)
            {
                confirmed.Add(fact);
                continue;
            }

            var renderText = RenderTextFor(request, fact.AgentId);
            if (!ProseClaimGrounding.IsGrounded(renderText, fact.EvidenceSpan))
            {
                continue;
            }

            var verdict = await CallAsync(
                request,
                resolved,
                AdjudicationPromptTemplate.SystemPrompt,
                AdjudicationPromptTemplate.BuildUserPrompt(fact, renderText),
                AdjudicationPurpose,
                1,
                cancellationToken);
            calls.Add(verdict.Call);

            if (AdjudicationPromptTemplate.ParseVerdict(verdict.Content) is not false)
            {
                confirmed.Add(fact);
            }
        }

        return confirmed;
    }

    private static string RenderTextFor(ExtractionRequest request, string agentId)
    {
        foreach (var position in request.Positions)
        {
            if (string.Equals(position.AgentId, agentId, StringComparison.Ordinal))
            {
                return position.RenderText;
            }
        }

        throw new DramaConfigurationException(
            "DRAMA-EXT-002",
            $"The extraction reported a fact for agent '{agentId}', which is not a rendering position of step '{request.StepId}'.");
    }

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
