using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>The inputs that make one scenario-aware selection decision.</summary>
public sealed record DramaStepPlanningInput(
    SelectionRequest Selection,
    IReadOnlyList<StoryletEntry> Storylets,
    ScenarioSetup Setup,
    bool AgentDirected,
    IReadOnlySet<string>? AgentsActedThisRound = null,
    IReadOnlySet<string>? DisplayConsumedFamilies = null);

/// <summary>The deterministic selection and commit-preparation data shared by live, headless and preview callers.</summary>
public sealed record DramaStepPlan(
    SelectionOutcome Selection,
    IReadOnlyList<AgentRuntime> Participants,
    EncounterFrame? ActiveEncounterFrame,
    IReadOnlyList<RngDraw> DecisionDraws)
{
    public DramaStepCommitPreparation CommitPreparation
        => new(
            Selection.Result?.Storylet.Id,
            Selection.Result?.Bindings,
            Selection.Result?.Draws ?? DecisionDraws,
            ActiveEncounterFrame);
}

/// <summary>Replay-stable data required by a caller to prepare the eventual state commit.</summary>
public sealed record DramaStepCommitPreparation(
    string? StoryletId,
    SortedDictionary<string, string>? RoleBindings,
    IReadOnlyList<RngDraw> Draws,
    EncounterFrame? ActiveEncounterFrame);

/// <summary>
/// The pure scenario-aware planning entry point. It fixes participant order from the pinned setup, resolves selection
/// legality before the agent director sees candidates, validates a director pick through the same selector, and returns
/// the active encounter frame alongside the decision for commit preparation.
/// </summary>
public static class DramaStepPlanner
{
    public static DramaStepCommitPreparation PrepareScheduledCommit(
        StoryletEntry storylet,
        StepPlan plan)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        ArgumentNullException.ThrowIfNull(plan);

        if (!string.Equals(storylet.Id, plan.StoryletId, StringComparison.Ordinal))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                $"Scheduled commit for '{storylet.Id}' does not match step '{plan.StepId}'.");
        }

        return new DramaStepCommitPreparation(
            storylet.Id,
            plan.RoleBindings,
            plan.Draws,
            plan.EncounterFrame);
    }

    public static CommitResult PrepareCommit(
        DramaStepCommitPreparation preparation,
        CommitInput input,
        IReadOnlyList<Fact>? committedFacts = null)
    {
        ArgumentNullException.ThrowIfNull(preparation);
        ArgumentNullException.ThrowIfNull(input);

        if (preparation.StoryletId is null
            || !string.Equals(preparation.StoryletId, input.Storylet.Id, StringComparison.Ordinal)
            || !string.Equals(preparation.StoryletId, input.Plan.StoryletId, StringComparison.Ordinal))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                "Commit preparation does not match the selected storylet in the commit input.");
        }

        if (preparation.RoleBindings is null
            || preparation.RoleBindings.Count != input.Plan.RoleBindings.Count
            || preparation.RoleBindings.Any(pair =>
                !input.Plan.RoleBindings.TryGetValue(pair.Key, out var value)
                || !string.Equals(pair.Value, value, StringComparison.Ordinal)))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                $"Commit preparation bindings do not match step '{input.Plan.StepId}'.");
        }

        return committedFacts is null
            ? StateCommitter.Commit(input)
            : StateCommitter.Commit(input, committedFacts);
    }

    public static EncounterFrame ResolveOpeningFrame(
        ActBudgetPolicyTable policies,
        ActSituation situation,
        int encounterNumber,
        int sceneNumber,
        string openSceneLocationId,
        string currentLocationId)
        => EncounterFrameResolver.Resolve(
            policies,
            situation.Kind,
            encounterNumber,
            sceneNumber,
            openSceneLocationId,
            currentLocationId);

    public static EncounterFrame? ResolvePendingFrame(
        SelectionResult selection,
        SceneSelectionContext? scene,
        DramaState state,
        ScenarioSetup setup,
        IReadOnlyList<AgentRuntime> participants,
        string sceneLocationId,
        ActSituationTable? situations,
        ActBudgetPolicyTable? budgetPolicies)
    {
        ArgumentNullException.ThrowIfNull(selection);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(setup);
        ArgumentNullException.ThrowIfNull(participants);
        ArgumentException.ThrowIfNullOrWhiteSpace(sceneLocationId);

        if (scene?.Encounter.IsOpen == true || !MayOpenEncounter(selection.Storylet.Payload))
        {
            return null;
        }

        if (situations is null || budgetPolicies is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Storylet '{selection.Storylet.Id}' may open an encounter, but its ActSituation and "
                + "ActBudgetPolicy catalogs are missing; no frame policy is substituted.");
        }

        if (!selection.Bindings.TryGetValue(DramaRoles.Wife, out var wifeId)
            || DramaRoles.OtherBinding(selection.Bindings) is not { } otherBinding)
        {
            return null;
        }

        var place = setup.Locations.FirstOrDefault(location =>
            string.Equals(location.Id, sceneLocationId, StringComparison.Ordinal))
            ?? throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"ScenarioSetup has no scene location '{sceneLocationId}' for the pending encounter frame.");
        var wife = RequireParticipant(participants, wifeId);
        var other = RequireParticipant(participants, otherBinding.Value);
        var husband = participants.FirstOrDefault(agent =>
            string.Equals(agent.Role, DramaRoles.Husband, StringComparison.Ordinal));
        var concealment = ConcealmentState.InForce(state);
        var covered = concealment.SharesGroupWith(wifeId, otherBinding.Value)
            && !string.Equals(concealment.CoverOf(wifeId), "none", StringComparison.Ordinal)
            && !FacadeCover.IsFacadeScopedCover(state.Facts, wifeId, otherBinding.Value);
        var occupants = participants.Where(agent =>
                string.Equals(agent.LocationId, sceneLocationId, StringComparison.Ordinal)
                || selection.ArrivedAgentIds.Contains(agent.AgentId, StringComparer.Ordinal))
            .ToList();
        var pairIds = new HashSet<string>([wife.AgentId, other.AgentId], StringComparer.Ordinal);
        var nobodyElsePresent = occupants.Count == pairIds.Count
            && occupants.All(agent => pairIds.Contains(agent.AgentId));
        var husbandPresent = husband is not null
            && occupants.Any(agent => string.Equals(agent.AgentId, husband.AgentId, StringComparison.Ordinal));
        var facts = new ActSituationFacts(
            covered,
            ActSituationDerivation.SlipIsLive(state.Facts, wifeId),
            place.Privacy,
            nobodyElsePresent,
            husbandPresent);
        var situation = ActSituationDerivation.Resolve(situations, facts);
        var sceneNumber = state.Facts.Count(fact =>
            string.Equals(fact.FactTypeId, SceneBoundary.OpenFactType, StringComparison.Ordinal)) + 1;

        return ResolveOpeningFrame(
            budgetPolicies,
            situation,
            sceneNumber,
            sceneNumber,
            sceneLocationId,
            sceneLocationId);
    }

    private static bool MayOpenEncounter(Storylet payload)
        => payload.Tags.Contains("finish", StringComparer.Ordinal)
            || (ActRungs.CodeOf(payload) is { } code && ActRungs.OpensEncounter(code));

    private static AgentRuntime RequireParticipant(IReadOnlyList<AgentRuntime> participants, string agentId)
        => participants.FirstOrDefault(agent =>
            string.Equals(agent.AgentId, agentId, StringComparison.Ordinal))
            ?? throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"An encounter binding names participant '{agentId}', which is absent from the scenario cast.");

    public static IReadOnlySet<string> DisplayFamiliesConsumedThisEncounter(
        IReadOnlyList<Fact> facts,
        IReadOnlyList<AgentRuntime> participants)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(participants);
        var wife = participants.FirstOrDefault(agent =>
            string.Equals(agent.Role, DramaRoles.Wife, StringComparison.Ordinal))
            ?? throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "Display-family planning requires the scenario's wife participant.");
        return DisplayFamilies.ConsumedThisEncounter(facts, wife.AgentId);
    }

    public static IReadOnlyList<FinishMove> PermittedFinishes(
        FinishMoveRequest request,
        decimal wifeHeat,
        FinishSettings settings)
        => FinishSelectionPolicy.PermittedMoves(request, wifeHeat, settings);

    public static FinishChoice SelectFinish(
        FinishMoveRequest request,
        decimal wifeHeat,
        string chosenKey,
        FinishSettings settings)
    {
        var permitted = PermittedFinishes(request, wifeHeat, settings);
        return FinishSelectionPolicy.ChoiceFor(request, permitted, chosenKey, settings);
    }

    public static DramaStepPlan PlanStep(DramaStepPlanningInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(input.Selection);
        ArgumentNullException.ThrowIfNull(input.Storylets);
        ArgumentNullException.ThrowIfNull(input.Setup);

        var participants = OrderParticipants(input.Setup, input.Selection.Agents);
        var request = input.Selection with
        {
            Agents = participants,
            Setup = input.Setup,
        };
        var activeFrame = request.Scene?.Frame;
        var outcome = StoryletSelector.TrySelect(request);
        var decisionDraws = new List<RngDraw>();

        if (!input.AgentDirected || outcome.Result is not { } initial
            || request.PickedStoryletId is not null
            || IsReservedBeat(initial, request)
            || IsOpeningArrival(initial, request))
        {
            return new DramaStepPlan(outcome, participants, activeFrame, decisionDraws);
        }

        var turn = Direct(input, request, outcome, participants, decisionDraws);
        var blocked = turn.Blocked?
            .Select(item => item.StoryletId)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToList() ?? [];

        if (turn.Proposal is null)
        {
            if (blocked.Count == 0)
            {
                return WithDirection(outcome, participants, activeFrame, decisionDraws, turn, input);
            }

            var reselected = StoryletSelector.Select(request with { ExcludedStoryletIds = blocked });
            return WithDirection(
                new SelectionOutcome(PreserveDecision(initial, reselected), reselected.Report),
                participants,
                activeFrame,
                decisionDraws,
                turn,
                input,
                "no candidate survived the manager; re-selected without the blocked candidates");
        }

        if (turn.Verdict is { Allowed: false })
        {
            blocked.Add(turn.Proposal.Candidate.Entry.Id);
            var reselected = StoryletSelector.Select(request with
            {
                ExcludedStoryletIds = blocked.Distinct(StringComparer.Ordinal).ToList(),
            });
            return WithDirection(
                new SelectionOutcome(PreserveDecision(initial, reselected), reselected.Report),
                participants,
                activeFrame,
                decisionDraws,
                turn,
                input,
                "vetoed; re-selected without the proposal");
        }

        if (string.Equals(turn.Proposal.Candidate.Entry.Id, initial.Storylet.Id, StringComparison.Ordinal))
        {
            return WithDirection(outcome, participants, activeFrame, decisionDraws, turn, input);
        }

        var chosen = StoryletSelector.TrySelect(
            request with { PickedStoryletId = turn.Proposal.Candidate.Entry.Id });
        if (chosen.Result is not { } resolved
            || !string.Equals(resolved.Storylet.Id, turn.Proposal.Candidate.Entry.Id, StringComparison.Ordinal))
        {
            throw new DramaConfigurationException(
                "DRAMA-SEL-001",
                $"AgentDirector picked '{turn.Proposal.Candidate.Entry.Id}', but the same selector could not legally "
                + "resolve that pick. The baseline selection is not substituted.");
        }

        var selected = PreserveDecision(initial, resolved);
        return WithDirection(
            new SelectionOutcome(selected, chosen.Report),
            participants,
            activeFrame,
            decisionDraws,
            turn,
            input,
            "re-selected the director's pick");
    }

    /// <summary>Returns the setup's participant order and rejects any cast/state mismatch rather than sorting by id.</summary>
    public static IReadOnlyList<AgentRuntime> OrderParticipants(
        ScenarioSetup setup,
        IReadOnlyList<AgentRuntime> agents)
    {
        ArgumentNullException.ThrowIfNull(setup);
        ArgumentNullException.ThrowIfNull(agents);

        if (setup.Cast is null || setup.Cast.Count == 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "ScenarioSetup.cast is required for step planning; participant order has no default.");
        }

        var byId = new Dictionary<string, AgentRuntime>(StringComparer.Ordinal);
        foreach (var agent in agents)
        {
            if (!byId.TryAdd(agent.AgentId, agent))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Step planning received duplicate participant '{agent.AgentId}'.");
            }
        }

        var ordered = new List<AgentRuntime>(setup.Cast.Count);
        var castIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var member in setup.Cast)
        {
            if (!castIds.Add(member.AgentId))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"ScenarioSetup.cast contains duplicate participant '{member.AgentId}'.");
            }

            if (!byId.Remove(member.AgentId, out var agent))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"ScenarioSetup.cast participant '{member.AgentId}' is absent from the committed state.");
            }

            if (!string.Equals(agent.Role, member.Role, StringComparison.Ordinal))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"ScenarioSetup.cast participant '{member.AgentId}' has role '{member.Role}', but state has "
                    + $"'{agent.Role}'.");
            }

            ordered.Add(agent);
        }

        if (byId.Count > 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Committed state has participant '{byId.Keys.OrderBy(id => id, StringComparer.Ordinal).First()}' "
                + "outside ScenarioSetup.cast.");
        }

        return ordered;
    }

    private static AgentTurn Direct(
        DramaStepPlanningInput input,
        SelectionRequest request,
        SelectionOutcome outcome,
        IReadOnlyList<AgentRuntime> agents,
        List<RngDraw> decisionDraws)
    {
        var view = request.State as StateCelView
            ?? throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "Agent-directed step planning requires the committed StateCelView; no synthetic view is substituted.");
        var wife = RequireAgent(agents, DramaRoles.Wife);
        var husband = RequireAgent(agents, DramaRoles.Husband);
        var other = RequireAgent(agents, DramaRoles.Other);
        var placeId = wife.LocationId
            ?? throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Agent-directed step planning requires '{wife.AgentId}' to have a declared location.");
        var place = input.Setup.Locations.FirstOrDefault(location =>
            string.Equals(location.Id, placeId, StringComparison.Ordinal))
            ?? throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"ScenarioSetup has no location '{placeId}' for participant '{wife.AgentId}'.");
        var undressLimit = place.UndressLimit
            ?? throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"ScenarioSetup location '{placeId}' has no undressLimit for AgentDirector policy evaluation.");

        var husbandInScene = string.Equals(husband.LocationId, wife.LocationId, StringComparison.Ordinal);
        var otherInScene = string.Equals(other.LocationId, wife.LocationId, StringComparison.Ordinal);
        var knowledge = request.Scene?.PostEncounter?.Knowledge
            ?? SituationKnowledge.Of(view.State.Facts, husband.AgentId, wife.AgentId);
        var terms = new SituationTerms(
            SituationType.UnderHisNose,
            husbandInScene ? SituationProximity.SameRoom : SituationProximity.Gone,
            knowledge,
            SituationStance.Of(knowledge, husbandInScene, husbandInScene && otherInScene),
            SituationDuration.Brief,
            SituationVisibility.Covert);
        terms = terms with { Situation = SituationResolver.Of(terms) };
        var intent = request.Scene?.PostEncounter is { Active: true } post
            ? post.AftermathIntent
            : EncounterIntentBuilder.Build(terms);
        var coLocated = agents
            .Where(agent => string.Equals(agent.LocationId, placeId, StringComparison.Ordinal))
            .Select(agent => agent.AgentId)
            .ToList();

        var entries = input.Storylets.ToDictionary(entry => entry.Id, StringComparer.Ordinal);
        var candidates = new List<EligibilityCandidate>(outcome.Report.Candidates.Count);
        foreach (var candidate in outcome.Report.Candidates)
        {
            var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var pair in candidate.Bindings)
            {
                bindings[pair.Key] = pair.Value;
            }
            if (entries.TryGetValue(candidate.StoryletId, out var entry)
                && entry.Payload.Initiator.Role is { } initiator)
            {
                var owner = agents.FirstOrDefault(agent =>
                    string.Equals(agent.Role, initiator, StringComparison.Ordinal));
                if (owner is not null)
                {
                    bindings[initiator] = owner.AgentId;
                }
            }

            candidates.Add(candidate with { Bindings = bindings });
        }

        var start = request.AgentTiebreakDrawIndex
            ?? throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Agent-directed selection requires the next '{AgentPolicy.TiebreakStream}' draw index.");
        var tiebreaks = new Dictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var (agentId, index) in agents.Select(agent => agent.AgentId)
                     .Distinct(StringComparer.Ordinal)
                     .OrderBy(id => id, StringComparer.Ordinal)
                     .Select((agentId, index) => (agentId, index)))
        {
            var draw = AgentPolicy.TiebreakDraw(request.SessionSeed, start + index);
            decisionDraws.Add(draw);
            tiebreaks[agentId] = draw.Value;
        }

        return AgentDirector.Decide(
            new AgentTurnInput(
                input.Storylets,
                candidates,
                agents,
                undressLimit,
                coLocated,
                intent,
                request.Scene?.Phase ?? EncounterPhase.None,
                request.Scene?.OpenActCode,
                request.Scene?.OpenActRegister,
                request.Scene?.PostEncounter?.OtherManAway ?? false,
                request.Scene?.DisplayResponse,
                request.Scene?.DisplayResponses,
                MayPreferAct: request.Scene?.MayPreferAct ?? false),
            input.AgentsActedThisRound,
            displayConsumedFamilies: input.DisplayConsumedFamilies,
            agentTiebreaks: tiebreaks);
    }

    private static AgentRuntime RequireAgent(IReadOnlyList<AgentRuntime> agents, string role)
        => agents.FirstOrDefault(agent => string.Equals(agent.Role, role, StringComparison.Ordinal))
            ?? throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Agent-directed step planning requires a cast participant with role '{role}'.");

    private static DramaStepPlan WithDirection(
        SelectionOutcome outcome,
        IReadOnlyList<AgentRuntime> participants,
        EncounterFrame? activeFrame,
        IReadOnlyList<RngDraw> decisionDraws,
        AgentTurn turn,
        DramaStepPlanningInput input,
        string? note = null)
    {
        if (outcome.Result is not { } result)
        {
            return new DramaStepPlan(outcome, participants, activeFrame, decisionDraws);
        }

        var direction = AgentDirector.Journal(turn, input.AgentsActedThisRound, input.Selection.Scene?.DisplayResponse);
        if (note is not null)
        {
            direction = direction with { Note = note };
        }

        return new DramaStepPlan(
            outcome with
            {
                Result = result with
                {
                    Draws = [.. result.Draws, .. decisionDraws],
                    AgentDirection = direction,
                },
            },
            participants,
            activeFrame,
            decisionDraws);
    }

    private static SelectionResult PreserveDecision(SelectionResult original, SelectionResult selected)
        => selected with
        {
            Ignition = original.Ignition,
            IgnitionEffects = original.IgnitionEffects,
            SceneCondition = original.SceneCondition,
            Thread = selected.Thread ?? original.Thread,
        };

    private static bool IsReservedBeat(SelectionResult result, SelectionRequest request) =>
        result.Storylet.Payload.Tags.Contains("content:finish-resolve", StringComparer.Ordinal)
        || result.Storylet.Payload.Tags.Contains("content:finish-return", StringComparer.Ordinal)
        || (request.Scene is { Phase: EncounterPhase.PostEncounter }
            && (result.Storylet.Payload.Tags.Contains(StoryletSelector.RealizationTag, StringComparer.Ordinal)
                || result.Storylet.Payload.Tags.Contains(StoryletSelector.ReturnSettleTag, StringComparer.Ordinal)
                || SceneThread.IsWorldBeat(result.Storylet.Payload)));

    private static bool IsOpeningArrival(SelectionResult result, SelectionRequest request) =>
        request.StepIndex <= 2
        && result.Storylet.Payload.Tags.Contains("content:arrival", StringComparer.Ordinal);
}

