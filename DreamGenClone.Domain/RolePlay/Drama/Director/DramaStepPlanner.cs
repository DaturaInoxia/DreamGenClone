using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Domain.RolePlay.Drama.World;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>The inputs that make one scenario-aware selection decision.</summary>
public sealed record DramaStepPlanningInput(
    SelectionRequest Selection,
    IReadOnlyList<StoryletEntry> Storylets,
    ScenarioSetup Setup,
    bool AgentDirected,
    IReadOnlySet<string>? AgentsActedThisRound = null,
    IReadOnlySet<string>? DisplayConsumedFamilies = null,
    DirectorPolicySettings? DirectorPolicy = null);

/// <summary>The deterministic selection and commit-preparation data shared by live, headless and preview callers.</summary>
public sealed record DramaStepPlan(
    SelectionOutcome Selection,
    IReadOnlyList<AgentRuntime> Participants,
    EncounterFrame? ActiveEncounterFrame,
    IReadOnlyList<RngDraw> DecisionDraws)
{
    public DramaStepCommitPreparation CommitPreparation
    {
        get
        {
            var result = StoryletSelector.RequireResult(Selection);
            return new(result.Storylet.Id, result.Bindings, result.Draws, ActiveEncounterFrame);
        }
    }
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
        StoryletEntry storylet,
        IReadOnlyDictionary<string, string> bindings,
        SceneSelectionContext? scene,
        EncounterPolicyContext policy,
        int sceneNumber,
        string sceneLocationId,
        bool husbandParticipates)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        ArgumentNullException.ThrowIfNull(bindings);
        ArgumentNullException.ThrowIfNull(policy);
        ArgumentException.ThrowIfNullOrWhiteSpace(sceneLocationId);

        if (scene?.Encounter.IsOpen == true
            || !MayOpenEncounter(storylet.Payload, policy.State.Facts, bindings))
        {
            return null;
        }

        return policy.Open(bindings, sceneNumber, sceneLocationId, husbandParticipates);
    }

    /// <summary>
    /// D-590 (amended by D-628): whether a beat may open an encounter when no encounter is currently open.
    /// </summary>
    public static bool MayOpenEncounter(Storylet payload)
        => payload.Tags.Contains("finish", StringComparer.Ordinal)
            || ActRungs.WritesRouteOpener(payload);

    public static bool MayOpenEncounter(
        Storylet payload,
        IReadOnlyList<Fact> stateFacts,
        IReadOnlyDictionary<string, string> bindings)
    {
        ArgumentNullException.ThrowIfNull(payload);
        ArgumentNullException.ThrowIfNull(stateFacts);
        ArgumentNullException.ThrowIfNull(bindings);
        if (payload.Tags.Contains("finish", StringComparer.Ordinal)
            || ActRungs.WritesRouteOpener(payload))
        {
            return true;
        }
        if (!bindings.TryGetValue(DramaRoles.Wife, out var wifeId))
        {
            return false;
        }
        foreach (var (_, otherId) in DramaRoles.OtherBindings(bindings))
        {
            if ((PhysicalContact.IsContact(payload) || ActRungs.CodeOf(payload) is not null)
                && SceneBoundary.HasActiveIndependentRoutePosition(stateFacts, wifeId, otherId))
            {
                return true;
            }
        }
        return false;
    }

    public sealed record EncounterTransition(
        bool OpensEncounter,
        EncounterIdentity? Encounter,
        EncounterId? EncounterId,
        EncounterFrame? PendingFrame,
        string? RouteRelocation,
        bool RouteApplied);

    public static EncounterTransition PlanEncounterTransition(
        StoryletEntry storylet,
        SceneSelectionContext? scene,
        EncounterIdentity? encounter,
        EncounterId? encounterId,
        EncounterFrame? pendingFrame,
        string? routeRelocation,
        bool routeApplied)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        var opens = scene?.IsOpen != true && MayOpenEncounter(storylet.Payload);
        return new EncounterTransition(
            opens,
            encounter,
            encounterId,
            pendingFrame,
            routeRelocation,
            routeApplied);
    }

    public static SceneSelectionContext? SceneBudget(SceneSelectionContext? scene, DramaState state,
        ScenarioSetup setup, ActSituationTable situations)
    {
        if (scene is not { IsOpen: true })
            return scene;
        var id = scene.EncounterId ?? throw new DramaConfigurationException(
            "DRAMA-CFG-003", "An open v2 encounter requires a durable identity for its budget.");
        var frame = EncounterFrame.LatestFor(state.Facts, id) ?? throw new DramaConfigurationException(
            "DRAMA-CFG-003", $"Open encounter '{id.Value}' has no '{EncounterFrame.FactType}' frame.");
        if (frame.FinishPolicy is null)
            throw new DramaConfigurationException("DRAMA-CFG-003", $"Encounter '{id.Value}' frame requires finishPolicy.");
        var capacity = setup.MaxOtherMen ?? throw new DramaConfigurationException(
            "DRAMA-CFG-002", "ScenarioSetup.maxOtherMen is required.");
        var members = EncounterPolicyContext.ParticipantsFor(frame, state.Facts, state, capacity);
        var other = scene.OtherAgentId ?? throw new DramaConfigurationException(
            "DRAMA-CFG-003", $"Encounter '{id.Value}' scene projection requires its bound other man.");
        var situation = ActSituationDerivation.Resolve(situations,
            SceneSituationFacts(state, setup, frame.CurrentLocationId,
                AgentPresence.ForState(state, frame.CurrentLocationId), frame, other));
        var actsLanded = EncounterBudgetAccountant.ActsLanded(state.Facts, id);
        return scene with
        {
            ActKind = situation.Kind.ToString().ToLowerInvariant(),
            ActBudget = frame.ActBudget,
            ActFinishAllowed = frame.FinishAllowed,
            ActsLanded = actsLanded,
            OpenActCode = OpenActCodeInScene(state.Facts, members.WifeId, other, scene.Encounter.Number),
            OpenActRegister = ActRegisters.LatestKind(state.Facts, members.WifeId, other, id.OpenedAtStep),
            Frame = frame,
            StartRung = frame.StartRungMode,
            FinishPending = frame.FinishAllowed && frame.ActBudget > 0
                && EncounterBudgetAccountant.IsExhausted(frame.ActBudget, actsLanded)
                && (frame.FinishPolicy == EncounterFinishPolicy.SingleFinishEnds
                    ? members.FinishedOtherManIds.Count == 0 : members.ActiveOtherManIds.Count > 0),
        };
    }

    /// <summary>
    /// D-590: the encounter's open act is an act that landed INSIDE the encounter. Before the route beat opens the
    /// encounter an act is a pre-encounter beat in the room, so it is not the encounter's open act: otherwise the
    /// encounter opens already mid-act and the open-act ownership pass excludes its entry rungs while the rest are
    /// reserved elsewhere (harness run `db827bab` step 9 - the encounter opened on <c>cover.pair.take</c> with the
    /// step-6 <c>1f</c> still open, budget 0/2, and <c>DRAMA-SEL-002</c> dead-ended the beat).
    /// </summary>
    private static string? OpenActCodeInScene(IReadOnlyList<Fact> facts, string wifeId, string otherId, int sceneNumber)
        => ActContinuity.Open(facts, wifeId, otherId) is { } open && open.Scene == sceneNumber ? open.Code : null;

    public static ActSituationFacts SceneSituationFacts(DramaState state, ScenarioSetup setup,
        string sceneLocation, IReadOnlyList<AgentPresence> presence, EncounterFrame? frame,
        string? otherId = null)
    {
        var wife = state.Agents.Values.FirstOrDefault(agent => agent.Role == DramaRoles.Wife)?.AgentId;
        var other = otherId;
        if (other is null)
        {
            other = state.Agents.Values.FirstOrDefault(agent => DramaRoles.IsOtherMan(agent.Role))?.AgentId;
        }
        var husband = state.Agents.Values.FirstOrDefault(agent => agent.Role == DramaRoles.Husband)?.AgentId;
        var concealment = ConcealmentState.InForce(state);
        var coverInForce = wife is not null && other is not null && concealment.SharesGroupWith(wife, other)
            && !string.Equals(concealment.CoverOf(wife), "none", StringComparison.Ordinal)
            && !FacadeCover.IsFacadeScopedCover(state.Facts, wife, other);
        var place = setup.Locations.FirstOrDefault(location => location.Id == sceneLocation)
            ?? throw new DramaConfigurationException("DRAMA-CFG-002",
                $"Step records scene location '{sceneLocation}', which the scenario setup does not declare.");
        return ActSituationDerivation.Facts(wife, other, husband, presence, concealment, place.Privacy,
            coverInForce, ActSituationDerivation.SlipIsLive(state.Facts, wife),
            publicCovered: frame is { Axes: { Setting: EncounterSetting.Public, Exposure: EncounterExposure.Covered } });
    }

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

    public const string FinishChoiceStream = "finish-choice";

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

    public static FinishChoice ChooseFinishMoveDeterministically(
        FinishMoveRequest request,
        IReadOnlyList<FinishMove> permitted,
        FinishSettings settings,
        long sessionSeed,
        int stepIndex,
        out RngDraw draw)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(permitted);
        ArgumentNullException.ThrowIfNull(settings);

        if (stepIndex < 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"stream '{FinishChoiceStream}': negative draw index {stepIndex}.");
        }

        if (permitted.Count == 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-004",
                $"Finish move selection at step {stepIndex} has no permitted finish moves for act family '{request.ActFamily}'.");
        }

        var streamSeed = RandomStreams.StreamSeed(unchecked((ulong)sessionSeed), FinishChoiceStream);
        var uniform = RandomStreams.Uniform(RandomStreams.Draw(streamSeed, stepIndex));
        draw = new RngDraw(FinishChoiceStream, stepIndex, uniform, "finish-choice");

        var index = (int)(uniform * permitted.Count);
        if (index >= permitted.Count)
        {
            index = permitted.Count - 1;
        }

        var chosen = permitted[index];
        return FinishSelectionPolicy.ChoiceFor(request, permitted, chosen.Key, settings);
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
            DirectorPolicy = input.DirectorPolicy,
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
        var blocked = new List<string>();
        if (turn.Blocked is { Count: > 0 } blockedItems)
        {
            blocked.AddRange(blockedItems
                .Select(item => item.StoryletId)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(id => id, StringComparer.Ordinal));
        }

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

        var proposalInitiatorRole = turn.Proposal.Candidate.Entry.Payload.Initiator.Role;
        string? pickedPartnerId = null;
        if (string.Equals(proposalInitiatorRole, DramaRoles.Wife, StringComparison.Ordinal)
            && turn.Proposal.Candidate.Bindings.TryGetValue(DramaRoles.Other, out var partnerId)
            && !turn.Proposal.Candidate.Bindings.ContainsKey("other2")
            && DramaRoles.OtherBindings(turn.Proposal.Candidate.Bindings).Count == 1)
        {
            pickedPartnerId = partnerId;
        }

        var initialMatchesProposal = string.Equals(
                turn.Proposal.Candidate.Entry.Id,
                initial.Storylet.Id,
                StringComparison.Ordinal)
            && (proposalInitiatorRole is null
                || (initial.Bindings.TryGetValue(proposalInitiatorRole, out var initialInitiatorId)
                    && string.Equals(initialInitiatorId, turn.Proposal.AgentId, StringComparison.Ordinal)))
            && (pickedPartnerId is null
                || (initial.Bindings.TryGetValue(DramaRoles.Other, out var initialPartnerId)
                    && string.Equals(initialPartnerId, pickedPartnerId, StringComparison.Ordinal)));

        if (initialMatchesProposal)
        {
            return WithDirection(outcome, participants, activeFrame, decisionDraws, turn, input);
        }

        var chosen = StoryletSelector.TrySelect(
            request with
            {
                PickedStoryletId = turn.Proposal.Candidate.Entry.Id,
                PickedInitiatorAgentId = turn.Proposal.AgentId,
                PickedPartnerAgentId = pickedPartnerId,
            });
        if (chosen.Result is not { } resolved
            || !string.Equals(resolved.Storylet.Id, turn.Proposal.Candidate.Entry.Id, StringComparison.Ordinal)
            || (proposalInitiatorRole is not null
                && (!resolved.Bindings.TryGetValue(proposalInitiatorRole, out var resolvedInitiatorId)
                    || !string.Equals(resolvedInitiatorId, turn.Proposal.AgentId, StringComparison.Ordinal)))
            || (pickedPartnerId is not null
                && (!resolved.Bindings.TryGetValue(DramaRoles.Other, out var resolvedPartnerId)
                    || !string.Equals(resolvedPartnerId, pickedPartnerId, StringComparison.Ordinal))))
        {
            throw new DramaConfigurationException(
                "DRAMA-SEL-001",
                $"AgentDirector picked '{turn.Proposal.Candidate.Entry.Id}' for '{turn.Proposal.AgentId}', "
                + "but the same selector could not legally resolve that pick. The baseline selection is not substituted.");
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

    /// <summary>
    /// D-527 Phase 5 Slice 5B (I-68): computes the step-scoped effective <see cref="ScenarioSetup"/> at
    /// <paramref name="targetStepIndex"/> without mutating <paramref name="baseSetup"/>. Returns
    /// <paramref name="baseSetup"/> unchanged when no admission has <c>StepIndex &lt;= targetStepIndex</c>; otherwise
    /// appends <see cref="CastAdmissionDelta.AddedCastMembers"/> and <see cref="CastAdmissionDelta.AddedPairs"/> in
    /// ascending step order so historical steps see the original cast bijection and post-admission steps see the
    /// expanded cast in deterministic scenario+admission order.
    /// </summary>
    public static ScenarioSetup EffectiveSetupAt(
        ScenarioSetup baseSetup,
        IReadOnlyList<(int StepIndex, CastAdmissionDelta Admission)> admissions,
        int targetStepIndex)
    {
        ArgumentNullException.ThrowIfNull(baseSetup);
        ArgumentNullException.ThrowIfNull(admissions);
        if (targetStepIndex < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(targetStepIndex),
                targetStepIndex,
                "A step index is never negative.");
        }

        var applicable = new List<(int StepIndex, CastAdmissionDelta Admission)>();
        foreach (var entry in admissions)
        {
            if (entry.StepIndex <= targetStepIndex)
            {
                if (entry.StepIndex < 1)
                {
                    throw new DramaConfigurationException(
                        "DRAMA-JRN-001",
                        $"Cast admission step index {entry.StepIndex} must be at least 1 (DRAMA-JRN-001).");
                }

                if (entry.Admission is null)
                {
                    throw new DramaConfigurationException(
                        "DRAMA-JRN-001",
                        $"Cast admission at step {entry.StepIndex} has a null delta (DRAMA-JRN-001).");
                }

                applicable.Add(entry);
            }
        }

        if (applicable.Count == 0)
        {
            return baseSetup;
        }

        applicable.Sort((left, right) => left.StepIndex.CompareTo(right.StepIndex));

        var cast = new List<CastMember>(baseSetup.Cast);
        var pairs = new List<PairDefinition>(baseSetup.Pairs);
        var seenAgentIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var existing in baseSetup.Cast)
        {
            seenAgentIds.Add(existing.AgentId);
        }

        var previousStep = 0;
        foreach (var entry in applicable)
        {
            if (entry.StepIndex == previousStep)
            {
                throw new DramaConfigurationException(
                    "DRAMA-JRN-001",
                    $"Multiple cast admissions are recorded at step {entry.StepIndex} (DRAMA-JRN-001).");
            }

            previousStep = entry.StepIndex;

            foreach (var member in entry.Admission.AddedCastMembers)
            {
                if (!seenAgentIds.Add(member.AgentId))
                {
                    throw new DramaConfigurationException(
                        "DRAMA-JRN-001",
                        $"Cast admission at step {entry.StepIndex} adds duplicate cast member '{member.AgentId}' "
                        + "(DRAMA-JRN-001).");
                }

                cast.Add(member);
            }

            foreach (var pair in entry.Admission.AddedPairs)
            {
                pairs.Add(pair);
            }
        }

        return baseSetup with { Cast = cast, Pairs = pairs };
    }

    /// <summary>
    /// D-544: the couple's scene stance for this beat. <paramref name="roomCoverHidesPair"/> is the room cover the
    /// beat's own facade contact act is legal through (<see cref="FacadeCover.RoomCoverHidesPair(LocationDefinition,
    /// StoryletEntry, IReadOnlyList{string}, int)"/>); the opening beat has no committed cover fact yet, and the
    /// commit writes it only after this stance and the contract are built. A committed concealment that hides the
    /// pair is read the same way (D-534). The two are ORed: either one keeps the husband in the room, not watching.
    /// </summary>
    public static SceneStance StanceForBeat(
        ConcealmentState concealment,
        KnowledgeState knowledge,
        string husbandId,
        string wifeId,
        string? otherInSceneId,
        bool husbandInScene,
        bool husbandInTheAct,
        bool roomCoverHidesPair)
    {
        ArgumentNullException.ThrowIfNull(concealment);
        ArgumentException.ThrowIfNullOrWhiteSpace(husbandId);
        ArgumentException.ThrowIfNullOrWhiteSpace(wifeId);

        var husbandCanSeePair = !roomCoverHidesPair
            && husbandInScene
            && concealment.Perceives(husbandId, wifeId)
            && (otherInSceneId is null || concealment.Perceives(husbandId, otherInSceneId));
        return SituationStance.Of(knowledge, husbandInScene, husbandInTheAct, husbandCanSeePair);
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
        var otherInScene = agents.Any(agent =>
            DramaRoles.IsOtherMan(agent.Role)
            && string.Equals(agent.LocationId, wife.LocationId, StringComparison.Ordinal));
        var knowledge = request.Scene is { PostEncounter.Knowledge: { } postKnowledge }
            ? postKnowledge
            : SituationKnowledge.Of(view.State.Facts, husband.AgentId, wife.AgentId);
        // D-534 (operator, session 9f3b8f38): a covered pair is hidden from the husband. The stance must read the
        // concealment perception, not co-location alone (D-525's shape; D-526 reverted it as unrequested).
        // D-544: the opening facade contact has no committed cover fact yet (FacadeCover.Effects writes it at commit);
        // the room cover the selected act is legal through is already in the room graph, so the stance reads it too.
        var concealment = ConcealmentState.InForce(view.State);
        var roomCoverHidesPair = false;
        if (outcome.Result is { } selectedBeat
            && request.Scene is { ActKind: "facade" or "open" })
        {
            // The audience is the visible people outside this beat's bound participants; the inner circle is built
            // from the beat's own bindings, not the open-scene frame (a fixture may carry no open scene frame).
            var innerCircle = new HashSet<string>(StringComparer.Ordinal);
            foreach (var participant in AdvanceMatrix.ActParticipantsFor(selectedBeat.Storylet, selectedBeat.Bindings))
            {
                innerCircle.Add(participant.AgentId);
            }

            var audienceRoles = EncounterLegalityEvaluator.ContactAudienceRoles(
                place,
                request,
                concealment,
                innerCircle);
            var maxDiscoverRisk = request.ExposureRisk?.HardCeilings?.RequireMaxCoverDiscoverRisk();
            var pinnedZoneId = request.Scene.Frame is { } openFrame
                && string.Equals(openFrame.CurrentLocationId, place.Id, StringComparison.Ordinal)
                ? openFrame.CoverZoneId
                : null;
            roomCoverHidesPair = FacadeCover.RoomCoverHidesPair(
                place,
                selectedBeat.Storylet,
                audienceRoles,
                innerCircle.Count,
                maxDiscoverRisk,
                pinnedZoneId);
        }

        var terms = new SituationTerms(
            SituationType.UnderHisNose,
            husbandInScene ? SituationProximity.SameRoom : SituationProximity.Gone,
            knowledge,
            StanceForBeat(
                concealment,
                knowledge,
                husband.AgentId,
                wife.AgentId,
                otherInScene ? other.AgentId : null,
                husbandInScene,
                husbandInScene && otherInScene,
                roomCoverHidesPair),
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

        var directorPolicy = input.DirectorPolicy
            ?? throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "Agent-directed step planning requires EngineSettings.director; director utility and urgency bounds have no code defaults.");

        var allOtherMenAway = request.Scene?.PostEncounter is { OtherManAway: true } awayState
            && agents.Where(agent => DramaRoles.IsOtherMan(agent.Role))
                .All(agent => awayState.IsOtherManAway(agent.AgentId));

        var phase = EncounterPhase.None;
        string? openActCode = null;
        string? openActRegister = null;
        var openActBeats = 0;
        DisplayResponseSnapshot? displayResponse = null;
        DisplayResponseMap? displayResponses = null;
        var mayPreferAct = false;
        IReadOnlyDictionary<string, bool>? mayPreferActByOther = null;
        DurationIntentKind? durationIntent = null;
        if (request.Scene is { } scene)
        {
            phase = scene.Phase;
            openActCode = scene.OpenActCode;
            openActRegister = scene.OpenActRegister;
            if (openActCode is { Length: > 0 } openCode)
            {
                openActBeats = CountOpenActBeats(view.State.Facts, scene, openCode);
            }

            displayResponse = scene.DisplayResponse;
            displayResponses = scene.DisplayResponses;
            mayPreferAct = scene.MayPreferAct;
            mayPreferActByOther = scene.MayPreferActByOther;
            durationIntent = scene.Frame?.DurationIntent;
        }

        var recentActFamilyCounts = CountRecentActFamilies(
            view.State.Facts,
            directorPolicy.RequireRecentActFamilyWindow());

        return AgentDirector.Decide(
            new AgentTurnInput(
                input.Storylets,
                outcome.Report.Candidates,
                agents,
                undressLimit,
                coLocated,
                intent,
                directorPolicy,
                phase,
                openActCode,
                openActRegister,
                allOtherMenAway,
                displayResponse,
                displayResponses,
                MayPreferAct: mayPreferAct,
                MayPreferActByOther: mayPreferActByOther,
                OpenActBeats: openActBeats,
                DurationIntent: durationIntent,
                RecentActFamilyCounts: recentActFamilyCounts,
                RoutePolicy: input.Selection.RoutePolicy,
                PostEncounterOtherMenAwayIds:
                    request.Scene?.PostEncounter is { OtherManAway: true } awayPost
                        ? awayPost.OtherMenAway
                        : null,
                PostEncounter: request.Scene?.PostEncounter,
                DeferredOtherIds: request.Scene?.DeferredOtherIds,
                RebuffedOtherIds: request.Scene?.RebuffedOtherIds,
                PositionedOtherIds: agents
                    .Where(agent => DramaRoles.IsOtherMan(agent.Role))
                    .Where(other => agents.Any(wife => wife.Role == DramaRoles.Wife
                        && SceneBoundary.HasActiveIndependentRoutePosition(view.State.Facts, wife.AgentId, other.AgentId)))
                    .Select(other => other.AgentId)
                    .ToHashSet(StringComparer.Ordinal)),
            input.AgentsActedThisRound,
            displayConsumedFamilies: input.DisplayConsumedFamilies,
            agentTiebreaks: tiebreaks);
    }

    private static IReadOnlyDictionary<string, int> CountRecentActFamilies(
        IReadOnlyList<Fact> facts,
        int window)
    {
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        if (window <= 0)
        {
            return counts;
        }

        // D-459 / D-558: rolling last-N committed intimacy-step beats across encounters, newest first.
        var recentByStep = new SortedDictionary<int, string>();
        for (var index = 0; index < facts.Count; index++)
        {
            var fact = facts[index];
            if (!fact.Truth
                || !string.Equals(fact.Provenance, StateCommitter.Provenance, StringComparison.Ordinal)
                || !string.Equals(fact.FactTypeId, SceneBoundary.IntimacyStepFactType, StringComparison.Ordinal)
                || !fact.Args.TryGetValue("code", out var rawCode)
                || rawCode is not string code
                || AgentPolicy.ActFamilyKey(code) is not { } familyKey)
            {
                continue;
            }

            recentByStep[fact.StepIndex] = familyKey;
        }

        var seen = 0;
        foreach (var entry in recentByStep.Reverse())
        {
            if (seen >= window)
            {
                break;
            }

            if (counts.TryGetValue(entry.Value, out var existing))
            {
                counts[entry.Value] = existing + 1;
            }
            else
            {
                counts[entry.Value] = 1;
            }
            seen++;
        }

        return counts;
    }

    private static int CountOpenActBeats(
        IReadOnlyList<Fact> facts,
        SceneSelectionContext scene,
        string openCode)
    {
        var encounterId = scene.EncounterId;
        if (encounterId is null && scene.Frame is not null)
        {
            encounterId = scene.Frame.EncounterId;
        }

        var sceneNumber = scene.Encounter.Number;
        if (sceneNumber <= 0 && scene.Frame is not null)
        {
            sceneNumber = scene.Frame.SceneNumber;
        }

        if (encounterId is null && sceneNumber <= 0)
        {
            return 0;
        }

        var expectedScene = (decimal)sceneNumber;
        var steps = new HashSet<int>();
        for (var index = 0; index < facts.Count; index++)
        {
            var fact = facts[index];
            if (!fact.Truth
                || !string.Equals(fact.Provenance, StateCommitter.Provenance, StringComparison.Ordinal)
                || !string.Equals(fact.FactTypeId, SceneBoundary.IntimacyStepFactType, StringComparison.Ordinal))
            {
                continue;
            }

            if (!fact.Args.TryGetValue("code", out var rawCode)
                || rawCode is not string code
                || !string.Equals(code, openCode, StringComparison.Ordinal))
            {
                continue;
            }

            if (encounterId is not null)
            {
                if (!fact.Args.TryGetValue(EncounterFrame.Args.Encounter, out var rawEncounter)
                    || rawEncounter is not string id
                    || !string.Equals(id, encounterId.Value, StringComparison.Ordinal))
                {
                    continue;
                }
            }
            else if (!fact.Args.TryGetValue(EncounterFrame.Args.Scene, out var rawScene)
                || rawScene is not decimal factScene
                || factScene != expectedScene)
            {
                continue;
            }

            steps.Add(fact.StepIndex);
        }

        return steps.Count;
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

        var direction = AgentDirector.Journal(turn, input.AgentsActedThisRound);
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
    {
        var thread = selected.Thread;
        if (thread is null)
        {
            thread = original.Thread;
        }

        return selected with
        {
            Ignition = original.Ignition,
            IgnitionEffects = original.IgnitionEffects,
            SceneCondition = original.SceneCondition,
            Budget = selected.Budget is not null ? selected.Budget : original.Budget,
            Thread = thread,
        };
    }

    private static bool IsReservedBeat(SelectionResult result, SelectionRequest request) =>
        result.Storylet.Payload.Tags.Contains("content:finish-resolve", StringComparer.Ordinal)
        || result.Storylet.Payload.Tags.Contains("content:finish-return", StringComparer.Ordinal)
        || result.Storylet.Payload.Tags.Contains("content:encounter-end", StringComparer.Ordinal)
        || (request.Scene is { Phase: EncounterPhase.PostEncounter }
            && (result.Storylet.Payload.Tags.Contains(StoryletSelector.RealizationTag, StringComparer.Ordinal)
                || result.Storylet.Payload.Tags.Contains(StoryletSelector.ReturnSettleTag, StringComparer.Ordinal)
                || SceneThread.IsWorldBeat(result.Storylet.Payload)));

    private static bool IsOpeningArrival(SelectionResult result, SelectionRequest request) =>
        request.StepIndex <= 2
        && result.Storylet.Payload.Tags.Contains("content:arrival", StringComparer.Ordinal);
}

