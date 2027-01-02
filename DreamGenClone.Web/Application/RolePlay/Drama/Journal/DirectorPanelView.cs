using System.Globalization;
using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Journal;

/// <summary>
/// The four salience terms and the product the selector journaled for one candidate
/// (<c>EligibilityCandidate</c>): intention strength x interest x envelope fit x tendency bias.
/// </summary>
public sealed record DirectorSalienceView(
    decimal IntentionStrength,
    decimal Interest,
    decimal EnvelopeFit,
    decimal TendencyBias,
    decimal Salience);

/// <summary>One gathered candidate: whether it was eligible, whether it was the one drawn, its terms, and why not.</summary>
public sealed record DirectorCandidateView(
    string StoryletId,
    bool Eligible,
    bool Chosen,
    IReadOnlyList<string> Failed,
    IReadOnlyDictionary<string, string> Bindings,
    DirectorSalienceView Terms);

/// <summary>D-444: one candidate's thread class and the thread pass's disposition, as the manager received it.</summary>
public sealed record DirectorThreadCandidateView(
    string StoryletId,
    string StoryletTitle,
    string? Kind,
    string Decision,
    string? Reason,
    bool EligibleBefore,
    bool EligibleAfter,
    decimal SalienceBefore,
    decimal SalienceAfter,
    decimal? InterestMultiplier = null);

/// <summary>D-444: the live thread and the classifier's per-candidate decision for the pre-manager candidate pool.</summary>
public sealed record DirectorThreadView(
    string LiveKind,
    int LiveScene,
    int LiveStartedAtStep,
    int LiveBeats,
    bool CanResolve,
    bool EscapeHatch,
    IReadOnlyList<DirectorThreadCandidateView> Candidates);

/// <summary>
/// D-446: the engine-side answer to an advance beat (initiator, kind, target, verdict, willingness, appointment).
/// Plan data, shown so the advance/response path is never hidden behind the final eligibility report.
/// </summary>
public sealed record DirectorAdvanceResponseView(
    string StoryletId,
    string Kind,
    string InitiatorAgentId,
    string InitiatorDisplayName,
    string TargetAgentId,
    string TargetDisplayName,
    string Verdict,
    decimal Willingness,
    int? AppointmentMinute,
    string? TargetRole = null);

/// <summary>
/// D-508: the display-answer state at this beat. "taken" is his answer to her display, not accepted consent; the
/// other man's own non-contact overture must be recorded before contact can open the encounter.
/// </summary>
public sealed record DirectorDisplayResponseView(
    bool Owed,
    string? How,
    int? AnswerStep,
    string? DisplayWhat,
    int? OvertureStep,
    string? OvertureBeat);

/// <summary>D-527: one per-viewer entry from <see cref="DisplayResponseMap"/>.</summary>
public sealed record DirectorDisplayResponseEntryView(
    string WifeAgentId,
    string WifeDisplayName,
    string ViewerAgentId,
    string ViewerDisplayName,
    bool Owed,
    string? How,
    int? AnswerStep,
    string? DisplayWhat,
    int? OvertureStep,
    string? OvertureBeat);

/// <summary>D-527: the five encounter axes derived for the step's encounter frame.</summary>
public sealed record DirectorEncounterAxesView(
    string Setting,
    string Exposure,
    string HusbandRole,
    string Time,
    string Origin,
    string OtherManBand,
    string? MaterialContext);

/// <summary>D-527: the matched <c>EncounterPolicy</c> id, budget, finish policy, and axes on the encounter frame.</summary>
public sealed record DirectorEncounterPolicyView(
    string? EncounterId,
    int? MaterialChangeSeq,
    string PolicyId,
    string? Disposition,
    int ActBudget,
    bool FinishAllowed,
    string? FinishPolicy,
    string? LocationPolicy,
    decimal? PrivacyFloor,
    bool? AllowPartialDepartureContinuation,
    string? BudgetReason,
    DirectorEncounterAxesView? Axes,
    IReadOnlyList<DirectorEncounterPolicyView> SuccessorFrames);

/// <summary>D-527: encounter membership (active/finished/departed other men + husband role).</summary>
public sealed record DirectorEncounterParticipantsView(
    string? WifeAgentId,
    string? WifeDisplayName,
    IReadOnlyList<DirectorStagedView> ActiveOtherMen,
    IReadOnlyList<DirectorStagedView> FinishedOtherMen,
    IReadOnlyList<DirectorStagedView> DepartedOtherMen,
    string? HusbandRole,
    string? HusbandAgentId,
    string? HusbandDisplayName,
    IReadOnlyList<DirectorStagedView> ThirdParticipants,
    int? MaxOtherMen);

/// <summary>D-527: engine-only concealed observer truth (<see cref="ObserverContext"/>). Never shown to pair prompts.</summary>
public sealed record DirectorObserverContextView(IReadOnlyList<DirectorStagedView> Observers);

/// <summary>One staged rendering position: the agent id and the display name the state gives it.</summary>
public sealed record DirectorStagedView(string AgentId, string DisplayName);

/// <summary>One position's contract: the clauses it carries and the resolved branch of every check it is subject to.</summary>
public sealed record DirectorContractView(
    string AgentId,
    string DisplayName,
    IReadOnlyList<string> MustInclude,
    IReadOnlyList<string> MustNot,
    IReadOnlyList<DirectorOutcomeView> Outcomes);

/// <summary>One resolved branch: the check, its class, the branch taken, the alternative, and whether it landed.</summary>
public sealed record DirectorOutcomeView(
    string CheckId,
    string Class,
    string Branch,
    string? AlternativeBranch,
    bool Lands);

/// <summary>One resolved check: class, subject, propensity terms, draw, and the branch the draw took.</summary>
public sealed record DirectorCheckView(
    string CheckId,
    string Class,
    string SubjectAgentId,
    string SubjectDisplayName,
    string Propensity,
    decimal Draw,
    string Branch,
    string? AlternativeBranch,
    bool Lands);

/// <summary>One fact the step committed.</summary>
public sealed record DirectorFactView(string FactTypeId, string Arguments, string Channel, string Provenance);

/// <summary>One journaled effect/decision note, always with its machine code.</summary>
public sealed record DirectorNoteView(string Code, string Detail);

/// <summary>
/// One agent's presence as the ENGINE knows it (the truth): where they were in the beat's recorded scene, and whether a
/// concealment covered them. This is the only place the truth is shown to the operator; the character prompts carry the
/// character's BELIEF instead, so a concealed watcher is absent from the pair's brief and present here.
/// </summary>
public sealed record DirectorTruthAgentView(
    string AgentId,
    string DisplayName,
    string? LocationId,
    bool Concealed,
    string? Cover);

/// <summary>
/// D-178 (2026-12-04, operator: "record blocked candidates ... use proper names not GUID's"): one agent's proposal as
/// the panel shows it — the operator's display name, the goal in words, and the storylet's own description.
/// </summary>
public sealed record DirectorAgentProposalView(
    string AgentId,
    string DisplayName,
    string Goal,
    string StoryletId,
    string StoryletTitle,
    decimal Utility,
    decimal Urgency,
    /// <summary>D-445: this proposal is the agent/style the manager's pick played.</summary>
    bool Selected = false,
    /// <summary>D-445: the agent had already acted in the round, so this proposal was removed before utility comparison.</summary>
    bool RoundExcluded = false);

/// <summary>D-178: one candidate the manager blocked before the proposal, with the condition in words.</summary>
public sealed record DirectorAgentBlockedView(
    string AgentId,
    string DisplayName,
    string StoryletId,
    string StoryletTitle,
    string Condition,
    string ConditionLabel);

/// <summary>
/// D-178: the AgentDirector / EncounterManager decision, as the operator reads it: who was chosen, the manager's
/// verdict (and the named condition), what each agent proposed, and what the manager blocked before the proposal.
/// </summary>
public sealed record DirectorAgentDirectionView(
    string? ChosenAgentId,
    string? ChosenDisplayName,
    string? ChosenStoryletId,
    string? ChosenStoryletTitle,
    bool? ManagerAllowed,
    string? ManagerCondition,
    string? ManagerConditionLabel,
    string? Note,
    IReadOnlyList<DirectorAgentProposalView> Proposals,
    IReadOnlyList<DirectorAgentBlockedView> Blocked,
    string? IntentGoal = null,
    string? IntentWith = null,
    string? IntentOutcome = null,
    string? IntentSecrecy = null,
    decimal? IntentUrgency = null,
    IReadOnlyList<string>? IntentConditions = null,
    IReadOnlyList<string>? UnmetConditions = null,
    bool? IntentMatch = null,
    /// <summary>
    /// D-223 (2026-12-07): the agents the scheduler had already played this round (its exclusion set), as display names.
    /// An empty list is the reset beat (nobody had acted yet); null means the beat predates the field.
    /// </summary>
    IReadOnlyList<string>? RoundActed = null,
    /// <summary>
    /// DISPLAY EXPOSURE Slice 1: when the final played storylet differs from the original pick because the manager's
    /// soft condition was routed, this is the plain-language reason (for example "Routed because alone (someone else can
    /// see)"). Null when the pick was played, or when the difference had another cause (the Note carries that).
    /// </summary>
    string? RouteReason = null,
    /// <summary>
    /// D-445: every proposer had already acted this round, so the director reset the round and played the highest
    /// proposal. RoundActed is non-empty and a selected proposal can therefore also be a round-acted agent.
    /// </summary>
    bool RoundReset = false);

/// <summary>
/// ARCHITECTURE-V2 section 7 stage 4 and DATA-MODEL 8, read back for the operator: what the Director decided for one
/// step. Every field is derived from the step's own journal columns (<c>PlanJson</c>, <c>EligibilityJson</c>,
/// <c>FactsJson</c>, <c>VerificationJson</c>) exactly as they were written; nothing is re-decided here.
/// <para>
/// A column that is absent (a step from before the field existed, or a genesis row) degrades to an empty list. A column
/// that is present but unreadable throws <c>DRAMA-JRN-001</c> naming it; the inspector catches that and renders the panel
/// as "-" so a malformed payload can never take the read-only page down.
/// </para>
/// </summary>
public sealed record DirectorPanelView(
    string? StoryletId,
    /// <summary>The pinned storylet's authored description, or null when the caller supplied no descriptions (the panel
    /// then shows the id alone, exactly as it did before the description row existed).</summary>
    string? StoryletDescription,
    string? SceneLocationId,
    IReadOnlyList<DirectorCandidateView> Candidates,
    IReadOnlyList<DirectorStagedView> Staged,
    IReadOnlyList<DirectorContractView> Contracts,
    IReadOnlyList<DirectorCheckView> Checks,
    IReadOnlyList<DirectorFactView> Facts,
    IReadOnlyList<DirectorNoteView> WithheldOutcomes,
    IReadOnlyList<DirectorNoteView> Deviations,
    IReadOnlyList<DirectorNoteView> Violations,
    IReadOnlyList<DirectorNoteView> PresenceRejections,
    string? ExtractionUnusableCode,
    string? ExtractionUnusableReason,
    IReadOnlyList<DirectorTruthAgentView> TruthPresence,
    DirectorAgentDirectionView? AgentDirection = null,
    DirectorThreadView? Thread = null,
    DirectorAdvanceResponseView? Advance = null,
    DirectorDisplayResponseView? DisplayResponse = null,
    DirectorEncounterPolicyView? EncounterPolicy = null,
    DirectorEncounterParticipantsView? EncounterParticipants = null,
    IReadOnlyList<DirectorAdvanceResponseView>? AdvanceResponses = null,
    IReadOnlyList<DirectorDisplayResponseEntryView>? DisplayResponses = null,
    DirectorObserverContextView? ObserverContext = null);

/// <summary>
/// Read-only compatibility for two historical journal fields only: pre-D-178 plans omit blocked candidates, and
/// pre-D-006 rows may omit ClockStart while retaining elapsed minutes in the plan. It does not repair malformed JSON
/// or supply values to the engine; both rules are confined to these inspector projections.
/// </summary>
internal static class V1JournalProjectionReader
{
    internal static IReadOnlyList<AgentBlockedRecord> ReadPreD178BlockedCandidates(AgentTurnJournal journal)
    {
        if (journal.Blocked is { } blocked)
        {
            return blocked;
        }

        return [];
    }

    internal static int ReadPreD006ElapsedMinutes(int? clockStart, int clockEnd, int? recordedElapsed)
    {
        if (clockStart is { } start)
        {
            return clockEnd - start;
        }

        if (recordedElapsed is { } elapsed)
        {
            return elapsed;
        }

        return 0;
    }
}

/// <summary>
/// Builds the Director panel for one journaled step. It reads the same fields the engine wrote. Pure and deterministic:
/// no clock, no model, no re-selection.
/// </summary>
public static class DirectorPanelViewBuilder
{
    private static readonly IReadOnlyDictionary<string, string> NoNames =
        new SortedDictionary<string, string>(StringComparer.Ordinal);

    /// <summary>The panel a caller renders when the step's own payload cannot be read at all.</summary>
    public static DirectorPanelView Empty { get; } = new(
        null,
        null,
        null,
        [],
        [],
        [],
        [],
        [],
        [],
        [],
        [],
        [],
        null,
        null,
        [],
        AdvanceResponses: [],
        DisplayResponses: []);

    public static DirectorPanelView Build(
        DramaStepRecord step,
        IReadOnlyDictionary<string, string>? displayNames = null,
        IReadOnlyDictionary<string, string>? storyletDescriptions = null,
        IReadOnlyDictionary<string, string>? locationLabels = null)
    {
        ArgumentNullException.ThrowIfNull(step);

        IReadOnlyDictionary<string, string> names = NoNames;
        if (displayNames is not null)
        {
            names = displayNames;
        }

        // The optional id-to-label lookups: a caller that has them (the workspace, with its loaded catalog) prints
        // operator values; a caller that does not (the inspector's panel) keeps the journal's raw ids, never a guess.
        IReadOnlyDictionary<string, string> labels = NoNames;
        if (locationLabels is not null)
        {
            labels = locationLabels;
        }

        var plan = TryRead<StepPlan>(step.PlanJson, "PlanJson", step.StepIndex);
        JsonElement? planRoot = null;
        if (!string.IsNullOrWhiteSpace(step.PlanJson))
        {
            using var planDocument = JsonDocument.Parse(step.PlanJson);
            if (planDocument.RootElement.ValueKind == JsonValueKind.Object)
            {
                planRoot = planDocument.RootElement.Clone();
            }
        }
        var eligibility = TryRead<EligibilityReport>(step.EligibilityJson, "EligibilityJson", step.StepIndex);
        var facts = TryRead<List<Fact>>(step.FactsJson, "FactsJson", step.StepIndex);
        if (facts is null)
        {
            facts = [];
        }

        var verification = ReadVerification(step.VerificationJson, names, step.StepIndex);

        var candidates = new List<DirectorCandidateView>();
        if (eligibility is not null && eligibility.Candidates is not null)
        {
            foreach (var candidate in eligibility.Candidates)
            {
                var bindings = candidate.Bindings;
                if (bindings is null)
                {
                    bindings = new SortedDictionary<string, string>(StringComparer.Ordinal);
                }

                candidates.Add(new DirectorCandidateView(
                    candidate.StoryletId,
                    candidate.Eligible,
                    string.Equals(eligibility.Drawn, candidate.StoryletId, StringComparison.Ordinal),
                    ValuesOf(candidate.Failed),
                    bindings,
                    new DirectorSalienceView(
                        candidate.IntentionStrength,
                        candidate.Interest,
                        candidate.EnvelopeFit,
                        candidate.TendencyBias,
                        candidate.Salience)));
            }

            // Ranked: the ranking the operator needs is the salience order the selector used for its weighted draw.
            // Ties fall back to the ordinal id so two runs read identically.
            candidates.Sort((left, right) =>
            {
                var bySalience = right.Terms.Salience.CompareTo(left.Terms.Salience);
                return bySalience != 0 ? bySalience : string.CompareOrdinal(left.StoryletId, right.StoryletId);
            });
        }

        var staged = new List<DirectorStagedView>();
        var contracts = new List<DirectorContractView>();
        var checks = new List<DirectorCheckView>();
        if (plan is not null)
        {
            var allOutcomes = new List<ContractOutcome>();
            if (plan.Positions is not null)
            {
                foreach (var position in plan.Positions)
                {
                    staged.Add(new DirectorStagedView(position.AgentId, NameOf(names, position.AgentId)));

                    var contract = position.Contract;
                    if (contract is null)
                    {
                        continue;
                    }

                    var outcomes = new List<DirectorOutcomeView>();
                    if (contract.ResolvedOutcomes is not null)
                    {
                        foreach (var outcome in contract.ResolvedOutcomes)
                        {
                            allOutcomes.Add(outcome);
                            outcomes.Add(new DirectorOutcomeView(
                                outcome.CheckId,
                                outcome.Class.ToString(),
                                outcome.OutcomeId,
                                outcome.AlternativeOutcomeId,
                                outcome.Lands));
                        }
                    }

                    contracts.Add(new DirectorContractView(
                        position.AgentId,
                        NameOf(names, position.AgentId),
                        ValuesOf(contract.MustInclude),
                        ValuesOf(contract.MustNot),
                        outcomes));
                }
            }

            if (plan.Checks is not null)
            {
                foreach (var check in plan.Checks)
                {
                    ContractOutcome? resolved = null;
                    foreach (var outcome in allOutcomes)
                    {
                        if (string.Equals(outcome.CheckId, check.CheckId, StringComparison.Ordinal))
                        {
                            resolved = outcome;
                            break;
                        }
                    }

                    var alternative = resolved is null ? null : resolved.AlternativeOutcomeId;
                    var lands = resolved is not null && resolved.Lands;
                    checks.Add(new DirectorCheckView(
                        check.CheckId,
                        check.Class.ToString(),
                        check.SubjectAgentId,
                        NameOf(names, check.SubjectAgentId),
                        PropensityText(check.Propensity),
                        check.Draw,
                        check.OutcomeId,
                        alternative,
                        lands));
                }
            }
        }

        var factViews = new List<DirectorFactView>(facts.Count);
        foreach (var fact in facts)
        {
            factViews.Add(new DirectorFactView(
                fact.FactTypeId,
                ArgumentsText(fact.Args, names, labels),
                fact.Channel,
                fact.Provenance));
        }

        // The beat's storylet description, from the same pinned catalog the selector drew the beat from; a caller that
        // passes no descriptions keeps the id-alone row the panel has always shown.
        string? storyletDescription = null;
        if (plan is not null
            && storyletDescriptions is not null
            && storyletDescriptions.TryGetValue(plan.StoryletId, out var description))
        {
            storyletDescription = description;
        }

        var encounterPolicy = BuildEncounterPolicy(plan, planRoot);
        var encounterParticipants = BuildEncounterParticipants(plan, planRoot, facts, names);
        var advanceResponses = BuildAdvanceResponses(plan, planRoot, names);
        var primaryAdvance = advanceResponses.Count > 0 ? advanceResponses[0] : null;
        var displayResponses = BuildDisplayResponses(plan, names);
        var observerContext = BuildObserverContext(plan, planRoot, facts, encounterParticipants, names);

        return new DirectorPanelView(
            plan is null ? null : plan.StoryletId,
            storyletDescription,
            plan is null ? null : plan.SceneLocationId,
            candidates,
            staged,
            contracts,
            checks,
            factViews,
            verification.WithheldOutcomes,
            verification.Deviations,
            verification.Violations,
            verification.PresenceRejections,
            verification.ExtractionUnusableCode,
            verification.ExtractionUnusableReason,
            TruthPresence(plan, facts, names),
            BuildAgentDirection(plan, names, storyletDescriptions),
            BuildThread(plan, storyletDescriptions),
            primaryAdvance,
            BuildDisplayResponse(plan),
            encounterPolicy,
            encounterParticipants,
            advanceResponses,
            displayResponses,
            observerContext);
    }

    private static DirectorDisplayResponseView? BuildDisplayResponse(StepPlan? plan)
    {
        if (plan?.AgentDirection?.DisplayResponse is not { } state)
        {
            return null;
        }

        return new DirectorDisplayResponseView(
            state.Owed,
            state.How,
            state.AnswerStep,
            state.DisplayWhat,
            state.OvertureStep,
            state.OvertureBeat);
    }

    private static IReadOnlyList<DirectorDisplayResponseEntryView> BuildDisplayResponses(
        StepPlan? plan,
        IReadOnlyDictionary<string, string> names)
    {
        if (plan?.AgentDirection?.DisplayResponses is not { Entries: { Count: > 0 } entries })
        {
            return [];
        }

        var list = new List<DirectorDisplayResponseEntryView>(entries.Count);
        foreach (var entry in entries)
        {
            var response = entry.Response;
            list.Add(new DirectorDisplayResponseEntryView(
                entry.WifeId,
                NameOf(names, entry.WifeId),
                entry.ViewerId,
                NameOf(names, entry.ViewerId),
                response.Owed,
                response.How,
                response.AnswerStep,
                response.DisplayWhat,
                response.OvertureStep,
                response.OvertureBeat));
        }

        return list;
    }

    /// <summary>
    /// D-446 / D-527: the journaled advance response(s). Single-target plans yield one row; multi-man
    /// <see cref="AdvanceResponseDecision.AdditionalTargets"/> or a JSON <c>advanceResponses</c> array yield one row
    /// per target. Nothing is re-decided here.
    /// </summary>
    private static IReadOnlyList<DirectorAdvanceResponseView> BuildAdvanceResponses(
        StepPlan? plan,
        JsonElement? planRoot,
        IReadOnlyDictionary<string, string> names)
    {
        var list = new List<DirectorAdvanceResponseView>();
        if (plan?.AdvanceResponse is { } advance)
        {
            list.Add(new DirectorAdvanceResponseView(
                advance.StoryletId,
                advance.Kind,
                advance.InitiatorAgentId,
                NameOf(names, advance.InitiatorAgentId),
                advance.TargetAgentId,
                NameOf(names, advance.TargetAgentId),
                advance.Verdict,
                advance.Willingness,
                advance.AppointmentMinute,
                advance.TargetRole));

            if (advance.AdditionalTargets is { Count: > 0 } additional)
            {
                foreach (var target in additional)
                {
                    list.Add(new DirectorAdvanceResponseView(
                        advance.StoryletId,
                        advance.Kind,
                        advance.InitiatorAgentId,
                        NameOf(names, advance.InitiatorAgentId),
                        target.TargetAgentId,
                        NameOf(names, target.TargetAgentId),
                        target.Verdict,
                        target.Willingness,
                        advance.AppointmentMinute,
                        target.TargetRole));
                }
            }

            return list;
        }

        if (planRoot is { } root
            && root.TryGetProperty("advanceResponses", out var array)
            && array.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in array.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                var storyletId = StringProperty(item, "storyletId");
                var kind = StringProperty(item, "kind");
                var initiatorId = StringProperty(item, "initiatorAgentId");
                var targetId = StringProperty(item, "targetAgentId");
                var verdict = StringProperty(item, "verdict");
                if (storyletId is null || kind is null || initiatorId is null || targetId is null || verdict is null)
                {
                    continue;
                }

                var willingness = DecimalProperty(item, "willingness");
                if (willingness is null)
                {
                    continue;
                }

                list.Add(new DirectorAdvanceResponseView(
                    storyletId,
                    kind,
                    initiatorId,
                    NameOf(names, initiatorId),
                    targetId,
                    NameOf(names, targetId),
                    verdict,
                    willingness.Value,
                    IntProperty(item, "appointmentMinute"),
                    StringProperty(item, "targetRole")));
            }
        }

        return list;
    }

    private static DirectorEncounterPolicyView? BuildEncounterPolicy(StepPlan? plan, JsonElement? planRoot)
    {
        var successors = new List<DirectorEncounterPolicyView>();
        if (plan?.MaterialChangeFrames is { Count: > 0 } material)
        {
            foreach (var pair in material.OrderBy(entry => entry.Key, StringComparer.Ordinal))
            {
                if (pair.Value is null)
                {
                    continue;
                }

                foreach (var frame in pair.Value)
                {
                    successors.Add(ProjectEncounterFrame(frame, []));
                }
            }
        }

        if (plan?.EncounterFrame is { } primary)
        {
            return ProjectEncounterFrame(primary, successors);
        }

        if (successors.Count > 0)
        {
            var first = successors[0];
            var rest = successors.Count > 1 ? successors.Skip(1).ToList() : new List<DirectorEncounterPolicyView>();
            return first with { SuccessorFrames = rest };
        }

        if (planRoot is { } root
            && root.TryGetProperty("encounterPolicy", out var policyJson)
            && policyJson.ValueKind == JsonValueKind.Object)
        {
            var policyId = StringProperty(policyJson, "id");
            if (policyId is null)
            {
                policyId = StringProperty(policyJson, "policyId");
            }

            var actBudget = IntProperty(policyJson, "actBudget");
            var finishAllowed = BoolProperty(policyJson, "finishAllowed");
            if (policyId is not null && actBudget is not null && finishAllowed is not null)
            {
                DirectorEncounterAxesView? axes = null;
                if (root.TryGetProperty("encounterAxes", out var axesJson)
                    && axesJson.ValueKind == JsonValueKind.Object)
                {
                    axes = ReadAxesJson(axesJson);
                }

                return new DirectorEncounterPolicyView(
                    plan?.EncounterId?.Value,
                    null,
                    policyId,
                    StringProperty(policyJson, "disposition"),
                    actBudget.Value,
                    finishAllowed.Value,
                    StringProperty(policyJson, "finishPolicy"),
                    StringProperty(policyJson, "locationPolicy"),
                    DecimalProperty(policyJson, "privacyFloor"),
                    BoolProperty(policyJson, "allowPartialDepartureContinuation"),
                    StringProperty(policyJson, "budgetReason"),
                    axes,
                    []);
            }
        }

        return null;
    }

    private static DirectorEncounterPolicyView ProjectEncounterFrame(
        EncounterFrame frame,
        IReadOnlyList<DirectorEncounterPolicyView> successors)
    {
        DirectorEncounterAxesView? axes = null;
        if (frame.Axes is { } frameAxes)
        {
            axes = new DirectorEncounterAxesView(
                frameAxes.Setting.ToString(),
                frameAxes.Exposure.ToString(),
                frameAxes.HusbandRole.ToString(),
                frameAxes.Time.ToString(),
                frameAxes.Origin.ToString(),
                frameAxes.OtherManBand.ToString(),
                frame.MaterialContext);
        }

        return new DirectorEncounterPolicyView(
            frame.EncounterId is { } id ? id.Value : null,
            frame.MaterialChangeSeq,
            frame.PolicyId,
            frame.Disposition is { } disposition ? disposition.ToString() : null,
            frame.ActBudget,
            frame.FinishAllowed,
            frame.FinishPolicy is { } finishPolicy ? finishPolicy.ToString() : null,
            frame.LocationPolicy.ToString(),
            frame.PrivacyFloor,
            frame.AllowPartialDepartureContinuation,
            frame.BudgetReason,
            axes,
            successors);
    }

    private static DirectorEncounterAxesView? ReadAxesJson(JsonElement element)
    {
        var setting = StringProperty(element, "setting");
        var exposure = StringProperty(element, "exposure");
        var husbandRole = StringProperty(element, "husbandRole");
        var time = StringProperty(element, "time");
        var origin = StringProperty(element, "origin");
        var otherManBand = StringProperty(element, "otherManBand");
        if (setting is null || exposure is null || husbandRole is null || time is null || origin is null || otherManBand is null)
        {
            return null;
        }

        return new DirectorEncounterAxesView(
            setting,
            exposure,
            husbandRole,
            time,
            origin,
            otherManBand,
            StringProperty(element, "materialContext"));
    }

    private static DirectorEncounterParticipantsView? BuildEncounterParticipants(
        StepPlan? plan,
        JsonElement? planRoot,
        IReadOnlyList<Fact> facts,
        IReadOnlyDictionary<string, string> names)
    {
        if (planRoot is { } root
            && root.TryGetProperty("encounterParticipants", out var participantsJson)
            && participantsJson.ValueKind == JsonValueKind.Object)
        {
            var wifeId = StringProperty(participantsJson, "wifeId");
            var husbandId = StringProperty(participantsJson, "husbandId");
            var activeIds = StringArrayProperty(participantsJson, "activeOtherManIds");
            var finishedIds = StringArrayProperty(participantsJson, "finishedOtherManIds");
            var departedIds = StringArrayProperty(participantsJson, "departedOtherManIds");
            var thirdIds = StringArrayProperty(participantsJson, "thirdParticipantIds");
            var husbandRole = StringProperty(participantsJson, "husbandRole");
            var maxOtherMen = IntProperty(participantsJson, "maxOtherMen");
            if (maxOtherMen is null && plan is not null)
            {
                maxOtherMen = plan.MaxOtherMen;
            }

            return new DirectorEncounterParticipantsView(
                wifeId,
                wifeId is null ? null : NameOf(names, wifeId),
                ToStagedList(activeIds, names),
                ToStagedList(finishedIds, names),
                ToStagedList(departedIds, names),
                husbandRole,
                husbandId,
                husbandId is null ? null : NameOf(names, husbandId),
                ToStagedList(thirdIds, names),
                maxOtherMen);
        }

        if (plan is null)
        {
            return null;
        }

        var hasEncounterContext = plan.EncounterFrame is not null
            || plan.EncounterId is not null
            || (plan.MaterialChangeFrames is { Count: > 0 });
        if (!hasEncounterContext)
        {
            return null;
        }

        string? derivedWifeId = null;
        string? derivedHusbandId = null;
        var orderedMen = new List<string>();
        var knownMen = new HashSet<string>(StringComparer.Ordinal);
        void AddMan(string? agentId)
        {
            if (!string.IsNullOrWhiteSpace(agentId) && knownMen.Add(agentId))
            {
                orderedMen.Add(agentId);
            }
        }

        if (plan.RoleBindings is not null)
        {
            foreach (var pair in plan.RoleBindings)
            {
                if (string.Equals(pair.Key, DramaRoles.Wife, StringComparison.Ordinal))
                {
                    derivedWifeId = pair.Value;
                }
                else if (string.Equals(pair.Key, DramaRoles.Husband, StringComparison.Ordinal))
                {
                    derivedHusbandId = pair.Value;
                }
                else if (DramaRoles.IsOtherMan(pair.Key))
                {
                    AddMan(pair.Value);
                }
            }
        }

        var departedSet = new HashSet<string>(StringComparer.Ordinal);
        var finishedSet = new HashSet<string>(StringComparer.Ordinal);
        foreach (var fact in facts)
        {
            if (string.Equals(fact.FactTypeId, ActiveEncounterRegistry.JoinedFactType, StringComparison.Ordinal))
            {
                AddMan(Arg(fact, "agent"));
                continue;
            }

            if (string.Equals(fact.FactTypeId, ActiveEncounterRegistry.LeftFactType, StringComparison.Ordinal))
            {
                var leftAgent = Arg(fact, "agent");
                if (leftAgent is not null)
                {
                    AddMan(leftAgent);
                    departedSet.Add(leftAgent);
                }

                continue;
            }

            if (string.Equals(fact.FactTypeId, SceneBoundary.FinishFactType, StringComparison.Ordinal)
                && !IsInActFinish(fact))
            {
                var finisher = Arg(fact, "a");
                if (finisher is not null && !string.Equals(finisher, derivedWifeId, StringComparison.Ordinal))
                {
                    AddMan(finisher);
                    finishedSet.Add(finisher);
                }
            }
        }

        var active = new List<string>();
        var finished = new List<string>();
        var departed = new List<string>();
        foreach (var manId in orderedMen)
        {
            if (departedSet.Contains(manId))
            {
                departed.Add(manId);
            }
            else if (finishedSet.Contains(manId))
            {
                finished.Add(manId);
            }
            else
            {
                active.Add(manId);
            }
        }

        string? derivedHusbandRole = null;
        if (plan.EncounterFrame?.Axes is { } frameAxes)
        {
            derivedHusbandRole = frameAxes.HusbandRole.ToString();
        }
        else if (plan.MaterialChangeFrames is { Count: > 0 } materialFrames)
        {
            foreach (var list in materialFrames.Values)
            {
                var lastAxes = list?.LastOrDefault()?.Axes;
                if (lastAxes is not null)
                {
                    derivedHusbandRole = lastAxes.HusbandRole.ToString();
                    break;
                }
            }
        }

        if (derivedWifeId is null && orderedMen.Count == 0 && derivedHusbandRole is null)
        {
            return null;
        }

        return new DirectorEncounterParticipantsView(
            derivedWifeId,
            derivedWifeId is null ? null : NameOf(names, derivedWifeId),
            ToStagedList(active, names),
            ToStagedList(finished, names),
            ToStagedList(departed, names),
            derivedHusbandRole,
            derivedHusbandId,
            derivedHusbandId is null ? null : NameOf(names, derivedHusbandId),
            [],
            plan.MaxOtherMen);
    }

    private static DirectorObserverContextView? BuildObserverContext(
        StepPlan? plan,
        JsonElement? planRoot,
        IReadOnlyList<Fact> facts,
        DirectorEncounterParticipantsView? participants,
        IReadOnlyDictionary<string, string> names)
    {
        if (planRoot is { } root
            && root.TryGetProperty("observerContext", out var observerJson)
            && observerJson.ValueKind == JsonValueKind.Object)
        {
            var ids = StringArrayProperty(observerJson, "observerAgentIds");
            return new DirectorObserverContextView(ToStagedList(ids, names));
        }

        var innerCircle = new HashSet<string>(StringComparer.Ordinal);
        if (participants is not null)
        {
            if (participants.WifeAgentId is not null)
            {
                innerCircle.Add(participants.WifeAgentId);
            }

            foreach (var man in participants.ActiveOtherMen)
            {
                innerCircle.Add(man.AgentId);
            }

            foreach (var man in participants.FinishedOtherMen)
            {
                innerCircle.Add(man.AgentId);
            }

            foreach (var third in participants.ThirdParticipants)
            {
                innerCircle.Add(third.AgentId);
            }

            if (participants.HusbandAgentId is not null
                && (string.Equals(participants.HusbandRole, EncounterHusbandRole.Participant.ToString(), StringComparison.Ordinal)
                    || string.Equals(participants.HusbandRole, EncounterHusbandRole.KnownWatcher.ToString(), StringComparison.Ordinal)))
            {
                innerCircle.Add(participants.HusbandAgentId);
            }
        }

        var observerIds = new SortedSet<string>(StringComparer.Ordinal);
        if (plan?.Positions is not null)
        {
            foreach (var position in plan.Positions)
            {
                if (position.Kind == PositionKind.WatcherPov && !string.IsNullOrWhiteSpace(position.AgentId))
                {
                    observerIds.Add(position.AgentId);
                }
            }
        }

        foreach (var fact in facts)
        {
            if (!string.Equals(fact.FactTypeId, "concealed", StringComparison.Ordinal))
            {
                continue;
            }

            var agentId = Arg(fact, "agent");
            var cover = Arg(fact, "cover");
            if (agentId is null || string.Equals(cover, "none", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!innerCircle.Contains(agentId))
            {
                observerIds.Add(agentId);
            }
        }

        if (observerIds.Count == 0)
        {
            return null;
        }

        return new DirectorObserverContextView(ToStagedList(observerIds, names));
    }

    private static bool IsInActFinish(Fact fact)
    {
        if (FinishTerminal.IsInAct(fact))
        {
            return true;
        }

        return fact.Args.TryGetValue(FinishTerminal.InActArgument, out var raw)
            && raw is JsonElement element
            && element.ValueKind == JsonValueKind.Number
            && element.TryGetDecimal(out var number)
            && number != 0m;
    }

    private static IReadOnlyList<DirectorStagedView> ToStagedList(
        IEnumerable<string> agentIds,
        IReadOnlyDictionary<string, string> names)
    {
        var list = new List<DirectorStagedView>();
        foreach (var id in agentIds)
        {
            if (!string.IsNullOrWhiteSpace(id))
            {
                list.Add(new DirectorStagedView(id, NameOf(names, id)));
            }
        }

        return list;
    }

    private static IReadOnlyList<string> StringArrayProperty(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var array) || array.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        var result = new List<string>();
        foreach (var item in array.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.String)
            {
                var value = item.GetString();
                if (!string.IsNullOrWhiteSpace(value))
                {
                    result.Add(value);
                }
            }
        }

        return result;
    }

    private static int? IntProperty(JsonElement element, string name)
        => element.TryGetProperty(name, out var value)
            && value.ValueKind == JsonValueKind.Number
            && value.TryGetInt32(out var number)
            ? number
            : null;

    private static decimal? DecimalProperty(JsonElement element, string name)
        => element.TryGetProperty(name, out var value)
            && value.ValueKind == JsonValueKind.Number
            && value.TryGetDecimal(out var number)
            ? number
            : null;

    private static bool? BoolProperty(JsonElement element, string name)
        => element.TryGetProperty(name, out var value)
            && (value.ValueKind == JsonValueKind.True || value.ValueKind == JsonValueKind.False)
            ? value.GetBoolean()
            : null;

    /// <summary>
    /// D-444: the thread classifier report. Excluded candidates sort first: the whole point of the record is the
    /// candidate the final pinned eligibility report can hide. The rows preserve the classifier's kind and the exact
    /// failure/reason the pass wrote.
    /// </summary>
    private static DirectorThreadView? BuildThread(
        StepPlan? plan,
        IReadOnlyDictionary<string, string>? storyletDescriptions)
    {
        if (plan?.Thread is not { } report)
        {
            return null;
        }

        var candidates = report.Candidates
            .Select(candidate => new DirectorThreadCandidateView(
                candidate.StoryletId,
                storyletDescriptions is not null
                    && storyletDescriptions.TryGetValue(candidate.StoryletId, out var description)
                        ? description
                        : candidate.StoryletId,
                candidate.Kind,
                candidate.Decision,
                candidate.Reason,
                candidate.EligibleBefore,
                candidate.EligibleAfter,
                candidate.SalienceBefore,
                candidate.SalienceAfter,
                candidate.InterestMultiplier))
            .OrderBy(candidate => candidate.EligibleAfter ? 1 : 0)
            .ThenBy(candidate => candidate.StoryletId, StringComparer.Ordinal)
            .ToList();

        return new DirectorThreadView(
            report.LiveKind,
            report.LiveScene,
            report.LiveStartedAtStep,
            report.LiveBeats,
            report.CanResolve,
            report.EscapeHatch,
            candidates);
    }

    /// <summary>
    /// D-178: the AgentDirector / EncounterManager journal, named for the operator. Every id is resolved through the
    /// caller's display names and storylet descriptions; an id the caller does not know prints as the journal wrote it.
    /// </summary>
    private static DirectorAgentDirectionView? BuildAgentDirection(
        StepPlan? plan,
        IReadOnlyDictionary<string, string> names,
        IReadOnlyDictionary<string, string>? storyletDescriptions)
    {
        if (plan?.AgentDirection is not { } journal)
        {
            return null;
        }

        string Title(string storyletId) =>
            storyletDescriptions is not null && storyletDescriptions.TryGetValue(storyletId, out var description)
                ? description
                : storyletId;

        // D-445: the round is complete when every proposer was already in RoundActed; AgentDirector then resets it and
        // plays the highest proposal. Until that reset, the scheduler removes the acted proposers before any utility
        // comparison, so a higher score is not a losing comparison - it was never in the race.
        var roundActedIds = journal.RoundActed is { Count: > 0 } actedIds
            ? new HashSet<string>(actedIds, StringComparer.Ordinal)
            : new HashSet<string>(StringComparer.Ordinal);
        var roundReset = roundActedIds.Count > 0
            && journal.Proposals.Count > 0
            && journal.Proposals.All(proposal => roundActedIds.Contains(proposal.AgentId));
        var proposals = journal.Proposals
            .Select(proposal => new DirectorAgentProposalView(
                proposal.AgentId,
                NameOf(names, proposal.AgentId),
                GoalLabel(proposal.Goal),
                proposal.StoryletId,
                Title(proposal.StoryletId),
                proposal.Utility,
                proposal.Urgency,
                Selected: string.Equals(proposal.AgentId, journal.ChosenAgentId, StringComparison.Ordinal)
                    && string.Equals(proposal.StoryletId, journal.ChosenStoryletId, StringComparison.Ordinal),
                RoundExcluded: !roundReset && roundActedIds.Contains(proposal.AgentId)))
            .ToList();

        var blocked = V1JournalProjectionReader.ReadPreD178BlockedCandidates(journal)
            .Select(blocked => new DirectorAgentBlockedView(
                blocked.AgentId,
                NameOf(names, blocked.AgentId),
                blocked.StoryletId,
                Title(blocked.StoryletId),
                blocked.Condition,
                ConditionLabel(blocked.Condition)))
            .ToList();

        var note = journal.Note;
        if (note is null && proposals.Count == 0 && blocked.Count > 0)
        {
            note = "The manager blocked every candidate this beat, so no agent proposed; the engine's own selection "
                + "resolved the beat.";
        }

        return new DirectorAgentDirectionView(
            journal.ChosenAgentId,
            journal.ChosenAgentId is { } chosen ? NameOf(names, chosen) : null,
            journal.ChosenStoryletId,
            journal.ChosenStoryletId is { } chosenStorylet ? Title(chosenStorylet) : null,
            journal.ManagerAllowed,
            journal.ManagerFailedCondition,
            journal.ManagerFailedCondition is { } condition ? ConditionLabel(condition) : null,
            note,
            proposals,
            blocked,
            journal.Intent?.Goal,
            journal.Intent?.WithRole,
            journal.Intent?.Outcome,
            journal.Intent?.Secrecy,
            journal.Intent?.Urgency,
            journal.Intent?.Conditions,
            journal.Unmet,
            journal.IntentMatch,
            journal.RoundActed?.Select(id => NameOf(names, id)).ToList(),
            RouteReasonOf(plan, journal),
            RoundReset: roundReset);
    }

    /// <summary>
    /// The plain reason a routed beat replaced the original pick. The manager already journaled the unmet soft condition;
    /// the panel derives the words from that same record so "the slip was proposed" can never be the reading.
    /// </summary>
    private static string? RouteReasonOf(StepPlan? plan, AgentTurnJournal journal)
    {
        if (plan is null
            || journal.ChosenStoryletId is null
            || string.Equals(plan.StoryletId, journal.ChosenStoryletId, StringComparison.Ordinal))
        {
            return null;
        }

        if (journal.Unmet is { Count: > 0 } unmet)
        {
            return "Routed because " + string.Join("; ", unmet.Select(ConditionLabel));
        }

        // Slice 2: the shared ExposureRoutePlanner writes its named reason into the direction note. The manager's
        // legacy unmet list is empty on these routes, so the note is the plan record the panel reads.
        if (journal.Note is { Length: > 0 } note
            && note.StartsWith("routed ", StringComparison.Ordinal))
        {
            return "Routed because " + note["routed ".Length..];
        }

        return null;
    }

    private static string GoalLabel(string goal) => goal switch
    {
        "own-pleasure" => "own pleasure",
        "pursue-sex" => "pursue sex",
        "his-agenda" => "his agenda",
        _ => goal,
    };

    private static string ConditionLabel(string condition) => condition switch
    {
        EncounterManager.Privacy => "privacy (the place does not allow undress)",
        EncounterManager.CastExclusive => "cast-exclusive (someone else is present)",
        EncounterManager.Cover => "cover (they need a cover or a private spot)",
        "route:not-willing-for-encounter" => "route not willing (no admitted encounter act family)",
        "encounter:non-finish-end-reserved" => "non-finish end reserved",
        "alone" => "alone (someone else can see)",
        _ => condition,
    };

    /// <summary>
    /// The TRUTH of who was where in this beat, for the operator only: the plan's recorded scene, the sightings the
    /// engine wrote (<c>seen</c> names both agents and the place), and the two concealment facts (<c>concealed</c> for a
    /// lone watcher, <c>cover</c> for a dyad). This is why the panel can show the concealed watcher the pair's prompt
    /// must not contain: the panel is the omniscient reader of the journal, and it labels the block as truth.
    /// </summary>
    private static IReadOnlyList<DirectorTruthAgentView> TruthPresence(
        StepPlan? plan,
        IReadOnlyList<Fact> facts,
        IReadOnlyDictionary<string, string> names)
    {
        var agents = new SortedDictionary<string, (string? LocationId, bool Concealed, string? Cover)>(StringComparer.Ordinal);
        var sceneLocation = plan?.SceneLocationId;
        void Touch(string agentId)
        {
            if (!agents.ContainsKey(agentId))
            {
                // A presence fact (a sighting or a concealment) was committed IN this step's recorded scene, so an agent
                // it names was there; the scene is the only place the step happened.
                agents[agentId] = (sceneLocation, false, null);
            }
        }

        if (plan?.Positions is not null)
        {
            foreach (var position in plan.Positions)
            {
                Touch(position.AgentId);
                var current = agents[position.AgentId];
                agents[position.AgentId] = (sceneLocation, current.Concealed, current.Cover);
            }
        }

        foreach (var fact in facts)
        {
            if (string.Equals(fact.FactTypeId, "seen", StringComparison.Ordinal))
            {
                var loc = Arg(fact, "loc");
                foreach (var key in new[] { "observer", "target" })
                {
                    var agentId = Arg(fact, key);
                    if (agentId is null)
                    {
                        continue;
                    }

                    Touch(agentId);
                    var current = agents[agentId];
                    var where = current.LocationId;
                    if (loc is not null)
                    {
                        where = loc;
                    }

                    agents[agentId] = (where, current.Concealed, current.Cover);
                }

                continue;
            }

            if (string.Equals(fact.FactTypeId, "concealed", StringComparison.Ordinal))
            {
                var agentId = Arg(fact, "agent");
                var cover = Arg(fact, "cover");
                if (agentId is null)
                {
                    continue;
                }

                Touch(agentId);
                var current = agents[agentId];
                var hidden = !string.Equals(cover, "none", StringComparison.OrdinalIgnoreCase);
                agents[agentId] = (current.LocationId, hidden, hidden ? cover : null);
                continue;
            }

            if (string.Equals(fact.FactTypeId, "cover", StringComparison.Ordinal))
            {
                var cover = Arg(fact, "kind");
                foreach (var key in new[] { "a", "b" })
                {
                    var agentId = Arg(fact, key);
                    if (agentId is null)
                    {
                        continue;
                    }

                    Touch(agentId);
                    var current = agents[agentId];
                    var hidden = !string.Equals(cover, "none", StringComparison.OrdinalIgnoreCase);
                    agents[agentId] = (current.LocationId, hidden, hidden ? cover : null);
                }
            }
        }

        var views = new List<DirectorTruthAgentView>(agents.Count);
        foreach (var pair in agents)
        {
            views.Add(new DirectorTruthAgentView(
                pair.Key,
                NameOf(names, pair.Key),
                pair.Value.LocationId,
                pair.Value.Concealed,
                pair.Value.Cover));
        }

        return views;
    }

    private static string? Arg(Fact fact, string name)
    {
        if (!fact.Args.TryGetValue(name, out var value))
        {
            return null;
        }

        // A fact read back from the journal carries its args as JsonElement nodes; the live commit carries strings.
        var text = value switch
        {
            string plain => plain,
            JsonElement element when element.ValueKind == JsonValueKind.String => element.GetString(),
            _ => null,
        };
        return string.IsNullOrEmpty(text) ? null : text;
    }

    /// <summary>The invariant-culture number the panel shows: no thousand separators and no trailing zeroes.</summary>
    public static string Number(decimal value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    private static string NameOf(IReadOnlyDictionary<string, string> names, string agentId)
    {
        if (names.TryGetValue(agentId, out var name) && !string.IsNullOrWhiteSpace(name))
        {
            return name;
        }

        return agentId;
    }

    /// <summary>A collection a malformed or older payload left null reads as "nothing here", never as a crash.</summary>
    private static IReadOnlyList<string> ValuesOf(IReadOnlyList<string>? values)
    {
        if (values is null)
        {
            return [];
        }

        return values;
    }

    private static string PropensityText(PropensityTerms terms)
        => Number(terms.Effective) + " (raw " + Number(terms.Raw) + " x scale " + Number(terms.Scale) + ")";

    private static string ArgumentsText(
        SortedDictionary<string, object>? args,
        IReadOnlyDictionary<string, string> names,
        IReadOnlyDictionary<string, string> locationLabels)
    {
        if (args is null || args.Count == 0)
        {
            return "-";
        }

        var parts = new List<string>(args.Count);
        foreach (var pair in args)
        {
            parts.Add(pair.Key + "=" + ArgumentValue(pair.Value, names, locationLabels));
        }

        return string.Join(", ", parts);
    }

    /// <summary>
    /// One argument's operator-facing text: the journal's raw value, except that a value naming an agent prints the
    /// display name the state gives it and a value naming a declared place prints the setup's authored label (operator
    /// request 2026-12-02 - the facts list showed raw agent GUIDs). A value the lookups do not know stays exactly as
    /// the journal wrote it, never a guessed substitution.
    /// </summary>
    private static string ArgumentValue(
        object? value,
        IReadOnlyDictionary<string, string> names,
        IReadOnlyDictionary<string, string> locationLabels)
    {
        var raw = RenderArgument(value);
        if (raw is null)
        {
            return "-";
        }

        if (names.TryGetValue(raw, out var agentName) && !string.IsNullOrWhiteSpace(agentName))
        {
            return agentName;
        }

        if (locationLabels.TryGetValue(raw, out var label) && !string.IsNullOrWhiteSpace(label))
        {
            return label;
        }

        return raw;
    }

    private static string? RenderArgument(object? value)
    {
        if (value is null)
        {
            return null;
        }

        if (value is JsonElement element)
        {
            switch (element.ValueKind)
            {
                case JsonValueKind.String:
                    return element.GetString();

                case JsonValueKind.Number:
                    return element.GetRawText();

                case JsonValueKind.Null:
                case JsonValueKind.Undefined:
                    return null;

                default:
                    return element.ToString();
            }
        }

        return value.ToString();
    }

    /// <summary>
    /// Reads one journal column. An absent column is "no data" (null), never an error: older steps and the genesis row
    /// genuinely do not carry every column. A column that is present but unreadable is a named journal integrity error,
    /// which the inspector turns into the panel's "-" rather than a failed render.
    /// </summary>
    private static T? TryRead<T>(string? json, string column, int stepIndex) where T : class
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<T>(json, DramaJson.Options);
        }
        catch (JsonException exception)
        {
            throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"Step {stepIndex} column {column} is unreadable ({exception.Message}); the Director panel cannot show it "
                + "(DRAMA-JRN-001).");
        }
    }

    /// <summary>
    /// The verification record is read as a document, not deserialised into a private anonymous type: its shape is the
    /// orchestrator's (<c>attempts</c>, <c>extraction</c>, <c>reconciliation</c>, <c>presenceRejections</c>), and an
    /// older step may carry only some of it. Every note's agent prefix prints the DISPLAY NAME the state gives it
    /// (operator request 2026-12-02 - the notes showed raw agent GUIDs); an id the names do not know stays as the
    /// journal wrote it, never a guessed substitution.
    /// </summary>
    private static VerificationView ReadVerification(
        string? verificationJson,
        IReadOnlyDictionary<string, string> names,
        int stepIndex)
    {
        var view = new VerificationView();
        if (string.IsNullOrWhiteSpace(verificationJson))
        {
            return view;
        }

        JsonElement root;
        try
        {
            using var document = JsonDocument.Parse(verificationJson);
            root = document.RootElement.Clone();
        }
        catch (JsonException exception)
        {
            throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"Step {stepIndex} column VerificationJson is unreadable ({exception.Message}); the Director panel cannot show it "
                + "(DRAMA-JRN-001).");
        }

        if (root.ValueKind != JsonValueKind.Object)
        {
            return view;
        }

        if (root.TryGetProperty("reconciliation", out var reconciliation)
            && reconciliation.ValueKind == JsonValueKind.Object)
        {
            if (reconciliation.TryGetProperty("withheldOutcomes", out var withheld)
                && withheld.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in withheld.EnumerateArray())
                {
                    if (item.ValueKind != JsonValueKind.String)
                    {
                        continue;
                    }

                    var key = item.GetString();
                    if (key is not null && key.Length > 0)
                    {
                        view.WithheldOutcomes.Add(new DirectorNoteView("withheldOutcome", key));
                    }
                }
            }

            ReadNotes(reconciliation, "deviations", view.Deviations, names);
            ReadNotes(reconciliation, "violations", view.Violations, names);
        }

        if (root.TryGetProperty("extraction", out var extraction)
            && extraction.ValueKind == JsonValueKind.Object
            && extraction.TryGetProperty("unusable", out var unusable)
            && unusable.ValueKind == JsonValueKind.Object)
        {
            view.ExtractionUnusableCode = StringProperty(unusable, "code");
            view.ExtractionUnusableReason = StringProperty(unusable, "reason");
        }

        if (root.TryGetProperty("presenceRejections", out var presence)
            && presence.ValueKind == JsonValueKind.Array)
        {
            foreach (var rejection in presence.EnumerateArray())
            {
                if (rejection.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                var code = StringProperty(rejection, "code");
                if (code is null)
                {
                    code = "-";
                }

                var agentId = StringProperty(rejection, "agentId");
                var factTypeId = StringProperty(rejection, "factTypeId");
                var reason = StringProperty(rejection, "reason");
                if (reason is null)
                {
                    reason = string.Empty;
                }

                var detail = (agentId is null ? "-" : NameOf(names, agentId))
                    + (factTypeId is null ? string.Empty : " (" + factTypeId + ")")
                    + ": " + reason;
                view.PresenceRejections.Add(new DirectorNoteView(code, detail));
            }
        }

        return view;
    }

    private static void ReadNotes(
        JsonElement parent,
        string property,
        List<DirectorNoteView> notes,
        IReadOnlyDictionary<string, string> names)
    {
        if (!parent.TryGetProperty(property, out var array) || array.ValueKind != JsonValueKind.Array)
        {
            return;
        }

        foreach (var item in array.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            var agentId = StringProperty(item, "agentId");
            var evidence = StringProperty(item, "evidence");
            if (evidence is null)
            {
                evidence = string.Empty;
            }

            var code = "-";
            var detail = evidence;
            if (VerificationKinds.TrySplit(evidence, out var kind, out var remainder))
            {
                code = kind;
                detail = remainder;
            }

            if (agentId is not null && agentId.Length > 0)
            {
                detail = NameOf(names, agentId) + ": " + detail;
            }

            notes.Add(new DirectorNoteView(code, detail));
        }
    }

    private static string? StringProperty(JsonElement element, string name)
        => element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private sealed class VerificationView
    {
        internal List<DirectorNoteView> WithheldOutcomes { get; } = [];

        internal List<DirectorNoteView> Deviations { get; } = [];

        internal List<DirectorNoteView> Violations { get; } = [];

        internal List<DirectorNoteView> PresenceRejections { get; } = [];

        internal string? ExtractionUnusableCode { get; set; }

        internal string? ExtractionUnusableReason { get; set; }
    }
}
