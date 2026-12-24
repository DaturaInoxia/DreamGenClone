using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>
/// The pure result of <see cref="ExtractionClaimGate"/> (Pass 1 of <see cref="StateCommitter"/>): the reconciled
/// extraction facts that survived identity and contextual checks, every named claim rejection, and the ordered
/// <see cref="CommitStep"/> diagnostics.
/// </summary>
public sealed record ExtractionClaimGateResult(
    IReadOnlyList<Fact> AcceptedFacts,
    IReadOnlyList<FactRejection> Rejections,
    IReadOnlyList<CommitStep> Steps,
    bool LandedAct);

/// <summary>
/// D-527 Phase 5 Slice 5A (Handoff 06 §2–§3, I-527-F): Pass 1 of <see cref="StateCommitter"/>. Enforces participant
/// identity and claim integrity for reconciled extraction facts so prose extraction can never mint engine-authored
/// encounter lifecycle facts, substitute role placeholders for concrete agent ids, or duplicate the same participant
/// across distinct slots (session <c>020dc906</c> step 19 <c>{a: becky, b: dean, c: becky}</c>; session
/// <c>4f1b1890</c> step 17 <c>{c: "other2"}</c>).
/// <para>
/// Every refusal rejects the CLAIM by named diagnostic code into <see cref="FactRejection"/> and lets the step commit
/// cleanly (ARCHITECTURE-V2 section 14 per-fact-claim rule). Pure: no I/O, no clock, no randomness.
/// </para>
/// </summary>
public static class ExtractionClaimGate
{
    /// <summary>Refusal code when prose extraction attempts to mint an engine-authored encounter lifecycle fact.</summary>
    public const string EngineAuthoredFactCode = "DRAMA-EXT-001";

    /// <summary>Refusal code when an Agent-typed argument names a role placeholder or an agent not in the session cast.</summary>
    public const string RolePlaceholderCode = "DRAMA-EXT-002";

    /// <summary>Refusal code when a multi-agent fact repeats the same concrete agent across distinct Agent-typed arguments.</summary>
    public const string DuplicateParticipantCode = "DRAMA-EXT-003";

    /// <summary>
    /// Encounter and participant lifecycle facts owned exclusively by the engine (<see cref="SceneBoundary"/>,
    /// <see cref="EncounterFrame"/>, <see cref="ActiveEncounterRegistry"/>, <see cref="GroupPass"/>). Prose extraction
    /// (<c>Provenance != StateCommitter.Provenance</c>) may never mint these.
    /// </summary>
    public static readonly IReadOnlySet<string> EngineAuthoredEncounterFactTypes = new HashSet<string>(StringComparer.Ordinal)
    {
        SceneBoundary.OpenFactType,
        SceneBoundary.CloseFactType,
        EncounterFrame.FactType,
        ActiveEncounterRegistry.JoinedFactType,
        ActiveEncounterRegistry.LeftFactType,
        SceneBoundary.GroupFactType,
    };

    /// <summary>
    /// Role placeholder keywords that prose extraction must never emit as concrete <c>AgentId</c> arguments unless the
    /// session cast explicitly declares that exact key in <see cref="DramaState.Agents"/>.
    /// </summary>
    public static readonly IReadOnlySet<string> RolePlaceholderKeywords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        DramaRoles.Wife,
        DramaRoles.Husband,
        DramaRoles.Other,
        "other2",
        "other3",
        "background",
        "guest",
    };

    /// <summary>
    /// Multi-agent fact types whose resolved <see cref="FactArgType.Agent"/> arguments must name distinct participants
    /// (never <c>a == b</c>, <c>a == c</c>, or <c>b == c</c>).
    /// </summary>
    public static readonly IReadOnlySet<string> DistinctParticipantFactTypes = new HashSet<string>(StringComparer.Ordinal)
    {
        "group-act",
        SceneBoundary.IntimacyStepFactType,
        SceneBoundary.FinishFactType,
        "crossed",
        "kissed",
        "desire-spoken",
        "asked",
    };

    /// <summary>
    /// Runs Pass 1 claim gating on <paramref name="committedFacts"/> against <paramref name="input"/>.
    /// </summary>
    public static ExtractionClaimGateResult Evaluate(
        CommitInput input,
        IReadOnlyList<Fact> committedFacts,
        IReadOnlySet<string>? withheldKeys = null)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(committedFacts);

        var authoredAct = IsAuthoredAct(input);
        var landedAct = IsLandedAct(input);
        var isFinishBeat = input.Storylet.Payload.Tags.Contains("finish", StringComparer.Ordinal);

        var steps = new List<CommitStep>();
        var rejections = new List<FactRejection>();

        // Contextual guards (authored-act rivalry, finish-no-rung, refusal floor) preserve existing commit truth while
        // logging every drop explicitly instead of filtering silently.
        var contextuallyEligible = FilterContextualClaims(
            committedFacts,
            input.Storylet,
            authoredAct,
            isFinishBeat,
            steps);

        var accepted = new List<Fact>(contextuallyEligible.Count);
        foreach (var fact in contextuallyEligible)
        {
            if (withheldKeys is not null && withheldKeys.Contains(WithheldOutcomeKeys.Fact(fact.FactTypeId)))
            {
                steps.Add(new CommitStep("extract", $"fact-withheld:{fact.FactTypeId}"));
                continue;
            }

            var engineAuthoredRejection = CheckEngineAuthoredEncounterFact(fact);
            if (engineAuthoredRejection is not null)
            {
                rejections.Add(engineAuthoredRejection);
                steps.Add(new CommitStep("extract-rejected", engineAuthoredRejection.Code));
                continue;
            }

            var factType = FindFactTypeOrNull(input.FactTypes, fact.FactTypeId);

            var rolePlaceholderRejection = CheckRolePlaceholderArgument(fact, factType, input.State);
            if (rolePlaceholderRejection is not null)
            {
                rejections.Add(rolePlaceholderRejection);
                steps.Add(new CommitStep("extract-rejected", rolePlaceholderRejection.Code));
                continue;
            }

            var unknownAgentRejection = CheckUnknownAgentArgument(fact, factType, input.State);
            if (unknownAgentRejection is not null)
            {
                rejections.Add(unknownAgentRejection);
                steps.Add(new CommitStep("extract-rejected", unknownAgentRejection.Code));
                continue;
            }

            var duplicateParticipantRejection = CheckDistinctParticipants(fact, factType);
            if (duplicateParticipantRejection is not null)
            {
                rejections.Add(duplicateParticipantRejection);
                steps.Add(new CommitStep("extract-rejected", duplicateParticipantRejection.Code));
                continue;
            }

            var typed = fact with
            {
                Args = FactArgs.RequireAll(fact.Args, fact.FactTypeId, "extraction"),
            };

            var stanceRejection = CheckStanceRegression(typed, input.State, accepted);
            if (stanceRejection is not null)
            {
                rejections.Add(stanceRejection);
                steps.Add(new CommitStep("extract-rejected", stanceRejection.Code));
                continue;
            }

            accepted.Add(typed);
        }

        // If a refusal fact was rejected above, drop any orphaned backed-off claim that no longer has a refusal.
        var survivingRefusal = HasRefusalFact(accepted);
        if (!survivingRefusal)
        {
            var cleaned = new List<Fact>(accepted.Count);
            foreach (var fact in accepted)
            {
                if (string.Equals(fact.FactTypeId, "backed-off", StringComparison.Ordinal))
                {
                    steps.Add(new CommitStep("extract-filtered", "no-refusal:backed-off"));
                    continue;
                }

                cleaned.Add(fact);
            }

            accepted = cleaned;
        }

        return new ExtractionClaimGateResult(accepted, rejections, steps, landedAct);
    }

    /// <summary>
    /// Secondary stance check run after Stage 1 engine effects so a prose <c>husband-stance</c> claim cannot regress
    /// past a stance written by this same step's authored engine effects.
    /// </summary>
    public static (IReadOnlyList<Fact> Kept, IReadOnlyList<FactRejection> Rejections, IReadOnlyList<CommitStep> Steps)
        FilterSameStepStanceRegressions(
            IReadOnlyList<Fact> acceptedFacts,
            DramaState state,
            IReadOnlyList<Fact> engineStepFacts)
    {
        ArgumentNullException.ThrowIfNull(acceptedFacts);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(engineStepFacts);

        var kept = new List<Fact>(acceptedFacts.Count);
        var rejections = new List<FactRejection>();
        var steps = new List<CommitStep>();
        var referenceFacts = new List<Fact>(engineStepFacts.Count + acceptedFacts.Count);
        referenceFacts.AddRange(engineStepFacts);

        foreach (var fact in acceptedFacts)
        {
            var regression = CheckStanceRegression(fact, state, referenceFacts);
            if (regression is not null)
            {
                rejections.Add(regression);
                steps.Add(new CommitStep("extract-rejected", regression.Code));
                continue;
            }

            kept.Add(fact);
            referenceFacts.Add(fact);
        }

        return (kept, rejections, steps);
    }

    private static bool IsProseExtracted(Fact fact)
        => !string.Equals(fact.Provenance, StateCommitter.Provenance, StringComparison.Ordinal);

    private static List<Fact> FilterContextualClaims(
        IReadOnlyList<Fact> committedFacts,
        StoryletEntry storylet,
        bool authoredAct,
        bool isFinishBeat,
        List<CommitStep> steps)
    {
        var list = new List<Fact>(committedFacts.Count);
        foreach (var fact in committedFacts)
        {
            if (authoredAct
                && (string.Equals(fact.FactTypeId, SceneBoundary.BoundaryAssertedFactType, StringComparison.Ordinal)
                    || string.Equals(fact.FactTypeId, SceneBoundary.AdvanceRefusedFactType, StringComparison.Ordinal)
                    || string.Equals(fact.FactTypeId, SceneBoundary.IntimacyStepFactType, StringComparison.Ordinal)))
            {
                steps.Add(new CommitStep("extract-filtered", $"authored-act:{fact.FactTypeId}"));
                continue;
            }

            if (isFinishBeat && string.Equals(fact.FactTypeId, SceneBoundary.IntimacyStepFactType, StringComparison.Ordinal))
            {
                steps.Add(new CommitStep("extract-filtered", "finish:intimacy-step"));
                continue;
            }

            list.Add(fact);
        }

        var stagesActOrAdvance = storylet.Payload.Tags.Contains("ladder", StringComparer.Ordinal)
            || isFinishBeat
            || list.Any(fact => string.Equals(fact.FactTypeId, SceneBoundary.AdvanceRefusedFactType, StringComparison.Ordinal)
                             || string.Equals(fact.FactTypeId, SceneBoundary.IntimacyStepFactType, StringComparison.Ordinal)
                             || string.Equals(fact.FactTypeId, "intimacy-attempt", StringComparison.Ordinal));
        if (!stagesActOrAdvance)
        {
            var filtered = new List<Fact>(list.Count);
            foreach (var fact in list)
            {
                if (string.Equals(fact.FactTypeId, SceneBoundary.BoundaryAssertedFactType, StringComparison.Ordinal))
                {
                    steps.Add(new CommitStep("extract-filtered", "deferral:boundary-asserted"));
                    continue;
                }

                filtered.Add(fact);
            }

            list = filtered;
        }

        if (!HasRefusalFact(list))
        {
            var filtered = new List<Fact>(list.Count);
            foreach (var fact in list)
            {
                if (string.Equals(fact.FactTypeId, "backed-off", StringComparison.Ordinal))
                {
                    steps.Add(new CommitStep("extract-filtered", "no-refusal:backed-off"));
                    continue;
                }

                filtered.Add(fact);
            }

            list = filtered;
        }

        return list;
    }

    private static bool HasRefusalFact(IReadOnlyList<Fact> facts)
    {
        foreach (var fact in facts)
        {
            if (string.Equals(fact.FactTypeId, SceneBoundary.BoundaryAssertedFactType, StringComparison.Ordinal)
                || string.Equals(fact.FactTypeId, SceneBoundary.AdvanceRefusedFactType, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static FactRejection? CheckEngineAuthoredEncounterFact(Fact fact)
    {
        if (!IsProseExtracted(fact) || !EngineAuthoredEncounterFactTypes.Contains(fact.FactTypeId))
        {
            return null;
        }

        return new FactRejection(
            EngineAuthoredFactCode,
            fact.FactId,
            fact.FactTypeId,
            "factTypeId",
            fact.FactTypeId,
            $"the {fact.Provenance}-originated fact '{fact.FactId}' attempted to mint engine-authored encounter "
            + $"identity fact '{fact.FactTypeId}'; encounter lifecycle and participant membership facts are "
            + "engine-authored from StepPlan.RoleBindings only. The claim was refused and the step commits.");
    }

    private static FactRejection? CheckRolePlaceholderArgument(Fact fact, FactType? factType, DramaState state)
    {
        if (!IsProseExtracted(fact) || factType is null)
        {
            return null;
        }

        foreach (var argument in factType.Args)
        {
            if (argument.Type != FactArgType.Agent)
            {
                continue;
            }

            if (!fact.Args.TryGetValue(argument.Name, out var raw)
                || !TryExtractString(raw, out var agentValue)
                || agentValue.Length == 0)
            {
                continue;
            }

            if (RolePlaceholderKeywords.Contains(agentValue) && !state.Agents.ContainsKey(agentValue))
            {
                return new FactRejection(
                    RolePlaceholderCode,
                    fact.FactId,
                    fact.FactTypeId,
                    argument.Name,
                    agentValue,
                    $"the {fact.Provenance}-originated fact '{fact.FactId}' of type '{fact.FactTypeId}' used role "
                    + $"placeholder '{agentValue}' in its '{argument.Name}' argument instead of a concrete session "
                    + "AgentId. The claim was refused and nothing moved; the step commits.");
            }
        }

        return null;
    }

    private static FactRejection? CheckUnknownAgentArgument(Fact fact, FactType? factType, DramaState state)
    {
        if (factType is null)
        {
            return null;
        }

        foreach (var argument in factType.Args)
        {
            if (argument.Type != FactArgType.Agent)
            {
                continue;
            }

            if (!fact.Args.TryGetValue(argument.Name, out var raw)
                || !TryExtractString(raw, out var agentId)
                || agentId.Length == 0
                || state.Agents.ContainsKey(agentId))
            {
                continue;
            }

            return new FactRejection(
                StateCommitter.UnknownAgentArgumentCode,
                fact.FactId,
                fact.FactTypeId,
                argument.Name,
                agentId,
                $"the {fact.Provenance}-originated fact '{fact.FactId}' of type '{fact.FactTypeId}' names "
                + $"'{agentId}' in its '{argument.Name}' argument, and no agent of that id or name is in the session's "
                + $"cast ({state.Agents.Count} agents). The fact was refused and nothing moved; the step commits.");
        }

        return null;
    }

    private static FactRejection? CheckDistinctParticipants(Fact fact, FactType? factType)
    {
        if (!IsProseExtracted(fact)
            || factType is null
            || !DistinctParticipantFactTypes.Contains(fact.FactTypeId))
        {
            return null;
        }

        var seen = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var argument in factType.Args)
        {
            if (argument.Type != FactArgType.Agent)
            {
                continue;
            }

            if (!fact.Args.TryGetValue(argument.Name, out var raw)
                || !TryExtractString(raw, out var agentId)
                || agentId.Length == 0)
            {
                continue;
            }

            if (seen.TryGetValue(agentId, out var firstArgName))
            {
                return new FactRejection(
                    DuplicateParticipantCode,
                    fact.FactId,
                    fact.FactTypeId,
                    argument.Name,
                    agentId,
                    $"the {fact.Provenance}-originated fact '{fact.FactId}' of type '{fact.FactTypeId}' repeats "
                    + $"agent '{agentId}' across '{firstArgName}' and '{argument.Name}'; multi-agent facts require "
                    + "distinct participants. The claim was refused and nothing moved; the step commits.");
            }

            seen[agentId] = argument.Name;
        }

        return null;
    }

    private static FactRejection? CheckStanceRegression(Fact fact, DramaState state, IReadOnlyList<Fact> alreadyAdded)
    {
        if (!string.Equals(fact.FactTypeId, HusbandStance.FactType, StringComparison.Ordinal)
            || !fact.Args.TryGetValue("stance", out var value)
            || value is not string proposed)
        {
            return null;
        }

        var current = HusbandStance.Current(state.Facts.Concat(alreadyAdded));
        if (!HusbandStance.Regresses(current, proposed))
        {
            return null;
        }

        return new FactRejection(
            HusbandStance.Code,
            fact.FactId,
            fact.FactTypeId,
            "stance",
            proposed,
            $"the night already records stance '{current}', so '{proposed}' would move it backwards (D-124: a stance may "
            + "change only forward, and only through the beat that shows the change). The claim was refused and nothing "
            + "moved; the step commits.");
    }

    private static bool IsAuthoredAct(CommitInput input)
    {
        if (!input.Storylet.Payload.Tags.Contains("ladder", StringComparer.Ordinal))
        {
            return false;
        }

        if (input.Storylet.Payload.Effects.Any(effect => effect.Contains("intimacy-step", StringComparison.Ordinal)))
        {
            return true;
        }

        foreach (var check in input.Plan.Checks)
        {
            var outcome = FindOutcomeOrNull(input.Storylet, check);
            if (outcome is not null && outcome.Effects.Any(effect => effect.Contains("intimacy-step", StringComparison.Ordinal)))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsLandedAct(CommitInput input)
    {
        if (!input.Verified)
        {
            return false;
        }

        if (input.Storylet.Payload.Effects.Any(effect => effect.Contains("intimacy-step", StringComparison.Ordinal)))
        {
            return true;
        }

        foreach (var check in input.Plan.Checks)
        {
            if (input.WithheldOutcomeCheckIds is { Count: > 0 }
                && input.WithheldOutcomeCheckIds.Contains(check.CheckId))
            {
                continue;
            }

            var outcome = FindOutcomeOrNull(input.Storylet, check);
            if (outcome is not null && outcome.Effects.Any(effect => effect.Contains("intimacy-step", StringComparison.Ordinal)))
            {
                return true;
            }
        }

        return false;
    }

    private static StoryletOutcome? FindOutcomeOrNull(StoryletEntry storylet, ResolvedCheck check)
    {
        foreach (var declared in storylet.Payload.Checks)
        {
            if (!string.Equals(declared.Id, check.CheckId, StringComparison.Ordinal))
            {
                continue;
            }

            foreach (var outcome in declared.Outcomes)
            {
                if (string.Equals(outcome.Id, check.OutcomeId, StringComparison.Ordinal))
                {
                    return outcome;
                }
            }

            return null;
        }

        return null;
    }

    private static FactType? FindFactTypeOrNull(IReadOnlyList<FactTypeEntry> factTypes, string factTypeId)
    {
        foreach (var entry in factTypes)
        {
            if (string.Equals(entry.Id, factTypeId, StringComparison.Ordinal))
            {
                return entry.Payload;
            }
        }

        return null;
    }

    private static bool TryExtractString(object raw, out string text)
    {
        if (raw is string s)
        {
            text = s;
            return true;
        }

        if (raw is JsonElement element && element.ValueKind == JsonValueKind.String)
        {
            var value = element.GetString();
            if (value is not null)
            {
                text = value;
                return true;
            }
        }

        text = string.Empty;
        return false;
    }
}
