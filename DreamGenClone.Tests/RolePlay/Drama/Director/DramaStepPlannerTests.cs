using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-527 Phase 7 Slice 7A: focused proofs for <see cref="DramaStepPlanner.ChooseFinishMoveDeterministically"/>,
/// per-initiator re-selection on the same storylet ID, and once-only completed route exclusion.
/// </summary>
public sealed class DramaStepPlannerTests
{
    private static readonly IReadOnlyList<FinishMove> OralMoves =
    [
        new(FinishVocabulary.HisListId, "On Chest", ["oral"], "oral", 1, false, "Asks", null, null, Intense: false, Description: "Across her chest."),
        new(FinishVocabulary.HisListId, "In Mouth", ["oral"], "oral", 2, false, "Asks", null, null, Intense: false, Description: "In her mouth."),
        new(FinishVocabulary.HisListId, "On Face", ["oral"], "oral", 3, true, "Leads", null, "Wet", Intense: true, Description: "Across her face."),
    ];

    [Fact]
    public void ChooseFinishMoveDeterministically_IsDeterministic_AndRecordsFinishChoiceDraw()
    {
        var settings = DramaFixtures.FinishPolicy();
        var request = OralRequest();
        var permitted = DramaStepPlanner.PermittedFinishes(request, wifeHeat: 1.0m, settings);
        Assert.Equal(3, permitted.Count);

        var first = DramaStepPlanner.ChooseFinishMoveDeterministically(
            request, permitted, settings, sessionSeed: 12345L, stepIndex: 7, out var firstDraw);
        var second = DramaStepPlanner.ChooseFinishMoveDeterministically(
            request, permitted, settings, sessionSeed: 12345L, stepIndex: 7, out var secondDraw);

        Assert.Equal(first.Move.Key, second.Move.Key);
        Assert.Equal(firstDraw, secondDraw);
        Assert.Equal(DramaStepPlanner.FinishChoiceStream, firstDraw.StreamName);
        Assert.Equal(7L, firstDraw.Index);
        Assert.InRange(firstDraw.Value, 0m, 1m);

        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (var step = 1; step <= 30; step++)
        {
            var choice = DramaStepPlanner.ChooseFinishMoveDeterministically(
                request, permitted, settings, sessionSeed: 12345L, stepIndex: step, out _);
            seen.Add(choice.Move.Key);
        }

        Assert.True(seen.Count >= 2, "Seeded finish chooser must vary across steps over a multi-move menu.");
    }

    [Fact]
    public void ChooseFinishMoveDeterministically_EmptyPermittedMenu_FailsFastWithDramaCfg004()
    {
        var settings = DramaFixtures.FinishPolicy();
        var request = OralRequest();

        var error = Assert.Throws<DramaConfigurationException>(() =>
            DramaStepPlanner.ChooseFinishMoveDeterministically(
                request,
                permitted: [],
                settings,
                sessionSeed: 42L,
                stepIndex: 5,
                out _));

        Assert.Equal("DRAMA-CFG-004", error.Code);
    }

    [Fact]
    public void ChooseFinishMoveDeterministically_RespectsHeatGatedPermittedMenu()
    {
        var settings = DramaFixtures.FinishPolicy();
        var request = OralRequest();
        var lowHeatPermitted = DramaStepPlanner.PermittedFinishes(
            request,
            wifeHeat: settings.IntenseWifeHeatThreshold - 0.10m,
            settings);

        Assert.DoesNotContain(lowHeatPermitted, move => move.Intense);
        for (var step = 1; step <= 20; step++)
        {
            var choice = DramaStepPlanner.ChooseFinishMoveDeterministically(
                request, lowHeatPermitted, settings, sessionSeed: 99L, stepIndex: step, out _);
            Assert.False(choice.Move.Intense);
        }
    }

    [Theory]
    [InlineData(EncounterLocationPolicy.CurrentOnly, false)]
    [InlineData(EncounterLocationPolicy.RouteIfNeeded, true)]
    public void CompletedRoute_ExcludesPrivateRouteProducers_EvenWhenCurrentOnlyOrFinishPending(
        EncounterLocationPolicy locationPolicy,
        bool finishPending)
    {
        var route = DramaFixtures.MakeStorylet(
            "brief.slip-away",
            initiatorRole: "wife",
            tags: ["content:route", "content:relocation", "agenda:conceal"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            relocation: StoryletRelocations.PrivateIfNeeded);
        var act = DramaFixtures.MakeStorylet(
            "act.kiss",
            initiatorRole: "wife",
            tags: ["ladder", "agenda:intimacy"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '1c'}, channel: 'Private')"]);
        var agents = new[]
        {
            DramaFixtures.Agent("becky", "wife", location: DramaFixtures.Garden),
            DramaFixtures.Agent("dean", "other", location: DramaFixtures.Garden),
            DramaFixtures.Agent("ken", "husband", location: DramaFixtures.Kitchen),
        };
        var encounterId = EncounterId.ForOpening(6, 1);
        var openFact = DramaFixtures.MakeFact(
            "f-open",
            SceneBoundary.OpenFactType,
            args:
            [
                ("a", "becky"),
                ("b", "dean"),
                ("scene", 1m),
                (EncounterFrame.Args.Encounter, encounterId.Value),
            ]) with { StepIndex = 6 };
        var state = DramaFixtures.State(agents: agents, facts: [openFact], stepIndex: 12);
        var view = DramaFixtures.View(state);
        var frame = new EncounterFrame(
            EncounterNumber: 1,
            SceneNumber: 1,
            SituationKind: ActSituationKind.Private,
            DurationIntent: DurationIntentKind.Ordinary,
            PolicyId: "policy.private",
            ActBudget: 4,
            FinishAllowed: true,
            BudgetReason: "test",
            StartRungMode: StartRungMode.Any,
            LocationPolicy: locationPolicy,
            RouteRequired: false,
            MayRouteToPrivate: false,
            PrivacyFloor: 67m,
            OpenSceneLocationId: DramaFixtures.LivingRoom,
            CurrentLocationId: DramaFixtures.Garden,
            RouteDestinationId: DramaFixtures.Garden,
            RouteCompletedAtStep: 11,
            EncounterId: encounterId,
            MaterialChangeSeq: 1,
            Axes: new EncounterAxes(
                EncounterSetting.Private,
                EncounterExposure.None,
                EncounterHusbandRole.Absent,
                EncounterTime.Long,
                EncounterOrigin.Planned,
                EncounterOtherManBand.One),
            FinishPolicy: EncounterFinishPolicy.SingleFinishEnds,
            Disposition: EncounterDisposition.Active);

        var outcome = StoryletSelector.TrySelect(new SelectionRequest(
            [route, act],
            agents,
            IntentionCalculator.Compute(agents, [route, act], view),
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            [],
            [],
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            null,
            12,
            42UL,
            0,
            0,
            DramaFixtures.Locations(),
            Scene: new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
            {
                Phase = EncounterPhase.Act,
                Frame = frame,
                EncounterId = encounterId,
                FinishPending = finishPending,
                ActBudget = 4,
                ActsLanded = finishPending ? 4 : 2,
                ActFinishAllowed = true,
            },
            Affair: AffairPlacement.Ambient(agents, null, null, placement: DramaFixtures.PlacementPolicy()),
            Setup: DramaFixtures.Setup() with { MaxOtherMen = 2 },
            ExposureRisk: DramaFixtures.ExposureRisk(),
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy(),
            FinishPolicy: DramaFixtures.FinishPolicy()));

        var routeRow = Assert.Single(outcome.Report.Candidates, candidate => candidate.StoryletId == route.Id);
        Assert.False(routeRow.Eligible);
        Assert.Contains(StoryletSelector.RouteCompletedFailure, routeRow.Failed);
    }

    [Fact]
    public void DirectorReselection_PreservesOriginalBudget_WhenPinnedReselectionHasNullBudget()
    {
        var kiss = DramaFixtures.MakeStorylet(
            "act.kiss",
            initiatorRole: "wife",
            intentionPredicate: "true",
            intentionStrength: "100",
            interest: "1000",
            tags: ["ladder", "agenda:intimacy"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '1c'}, channel: 'Private')"]);
        var breast = DramaFixtures.MakeStorylet(
            "act.breast",
            initiatorRole: "other",
            intentionPredicate: "true",
            intentionStrength: "1",
            interest: "1",
            tags: ["ladder", "agenda:pursue"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '2b'}, channel: 'Private')"]);
        var storylets = new[] { kiss, breast };
        var agents = new[]
        {
            WithDims(
                DramaFixtures.Agent("becky", "wife", arousal: 20m, location: DramaFixtures.Garden),
                ("affect.arousal", 20m),
                ("need.climax", 20m),
                ("disposition.riskTolerance", 70m),
                ("disposition.exhibitionism", 10m)),
            WithDims(
                DramaFixtures.Agent("dean", "other", location: DramaFixtures.Garden),
                ("drive.pursuit", 95m),
                ("need.sexual", 95m),
                ("disposition.riskTolerance", 90m)),
            DramaFixtures.Agent("ken", "husband", location: DramaFixtures.Kitchen),
        };
        var encounterId = EncounterId.ForOpening(6, 1);
        var openFact = DramaFixtures.MakeFact(
            "f-open",
            SceneBoundary.OpenFactType,
            args:
            [
                ("a", "becky"),
                ("b", "dean"),
                ("scene", 1m),
                (EncounterFrame.Args.Encounter, encounterId.Value),
            ]) with { StepIndex = 6 };
        var state = DramaFixtures.State(agents: agents, facts: [openFact], stepIndex: 10);
        var view = DramaFixtures.View(state);
        var setup = SetupWithCast(agents);
        var scene = new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
        {
            Phase = EncounterPhase.Act,
            Encounter = new EncounterIdentity(1, true, 1),
            EncounterId = encounterId,
            ActKind = "private",
            ActBudget = 4,
            ActsLanded = 2,
            ActFinishAllowed = true,
            MayPreferAct = true,
        };
        var request = new SelectionRequest(
            storylets,
            agents,
            IntentionCalculator.Compute(agents, storylets, view),
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            [],
            [],
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            null,
            10,
            42UL,
            0,
            0,
            setup.Locations,
            Scene: scene,
            Affair: AffairPlacement.Ambient(agents, null, null, placement: DramaFixtures.PlacementPolicy()),
            Setup: setup,
            ExposureRisk: DramaFixtures.ExposureRisk(),
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy(),
            AgentTiebreakDrawIndex: 0,
            FinishPolicy: DramaFixtures.FinishPolicy());

        var baseline = StoryletSelector.TrySelect(request);
        Assert.NotNull(baseline.Result);
        Assert.Equal("act.kiss", baseline.Result!.Storylet.Id);
        Assert.NotNull(baseline.Result.Budget);

        var pinned = StoryletSelector.TrySelect(request with
        {
            PickedStoryletId = "act.breast",
            PickedInitiatorAgentId = "dean",
        });
        Assert.NotNull(pinned.Result);
        Assert.Null(pinned.Result!.Budget);

        var planned = DramaStepPlanner.PlanStep(new DramaStepPlanningInput(
            request,
            storylets,
            setup,
            AgentDirected: true,
            DirectorPolicy: DramaFixtures.DirectorPolicy()));

        Assert.NotNull(planned.Selection.Result);
        Assert.Equal("act.breast", planned.Selection.Result!.Storylet.Id);
        Assert.Equal(baseline.Result.Budget, planned.Selection.Result.Budget);
    }

    [Fact]
    public void PlanStep_CountsDistinctOpenActBeats_AndHandsOffToHigherInterestActPastCap()
    {
        var kiss = DramaFixtures.MakeStorylet(
            "act.kiss",
            initiatorRole: "wife",
            intentionStrength: "60",
            interest: "20",
            tags: ["ladder", "agenda:intimacy"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '1c'}, channel: 'Private')"]);
        var bareSkin = DramaFixtures.MakeStorylet(
            "act.bare-skin",
            initiatorRole: "wife",
            intentionStrength: "60",
            interest: "80",
            tags: ["ladder", "agenda:intimacy"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '2a'}, channel: 'Private')"]);
        var storylets = new[] { kiss, bareSkin };
        var agents = new[]
        {
            WithDims(
                DramaFixtures.Agent("becky", "wife", arousal: 70m, location: DramaFixtures.Garden),
                ("affect.arousal", 70m),
                ("need.climax", 70m),
                ("disposition.riskTolerance", 80m),
                ("disposition.exhibitionism", 0m)),
            DramaFixtures.Agent("dean", "other", location: DramaFixtures.Garden),
            DramaFixtures.Agent("ken", "husband", location: DramaFixtures.Kitchen),
        };
        var encounterId = EncounterId.ForOpening(6, 1);
        var setup = SetupWithCast(agents);

        Fact StepFact(string factId, int stepIndex) => DramaFixtures.MakeFact(
            factId,
            SceneBoundary.IntimacyStepFactType,
            args:
            [
                ("a", "becky"),
                ("b", "dean"),
                ("code", "1c"),
                ("scene", 1m),
                (EncounterFrame.Args.Encounter, encounterId.Value),
            ]) with { Provenance = StateCommitter.Provenance, StepIndex = stepIndex };

        DramaStepPlan RunWith(params Fact[] committedSteps)
        {
            var openFact = DramaFixtures.MakeFact(
                "f-open",
                SceneBoundary.OpenFactType,
                args:
                [
                    ("a", "becky"),
                    ("b", "dean"),
                    ("scene", 1m),
                    (EncounterFrame.Args.Encounter, encounterId.Value),
                ]) with { StepIndex = 6 };
            var state = DramaFixtures.State(agents: agents, facts: [openFact, .. committedSteps], stepIndex: 10);
            var view = DramaFixtures.View(state);
            var scene = new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
            {
                Phase = EncounterPhase.Act,
                Encounter = new EncounterIdentity(1, true, 1),
                EncounterId = encounterId,
                ActKind = "private",
                ActBudget = 6,
                ActsLanded = committedSteps.Length,
                ActFinishAllowed = true,
                OpenActCode = "1c",
            };
            var request = new SelectionRequest(
                storylets,
                agents,
                IntentionCalculator.Compute(agents, storylets, view),
                view,
                new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
                [],
                [],
                DramaFixtures.Settings(),
                1m,
                new IntensityWindow(1, 5),
                DramaFixtures.ScenarioId,
                null,
                10,
                42UL,
                0,
                0,
                setup.Locations,
                Scene: scene,
                Affair: AffairPlacement.Ambient(agents, null, null, placement: DramaFixtures.PlacementPolicy()),
                Setup: setup,
                ExposureRisk: DramaFixtures.ExposureRisk(),
                AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy(),
                AgentTiebreakDrawIndex: 0,
                FinishPolicy: DramaFixtures.FinishPolicy());

            return DramaStepPlanner.PlanStep(new DramaStepPlanningInput(
                request,
                storylets,
                setup,
                AgentDirected: true,
                DirectorPolicy: DramaFixtures.DirectorPolicy() with { MaxOpenActContinuationBeats = 1 }));
        }

        // One distinct step (even with duplicate intimacy-step rows on the same step) stays within cap = 1 -> kiss continues.
        var afterOneStep = RunWith(StepFact("s1-a", 6), StepFact("s1-b", 6));
        Assert.Equal("act.kiss", afterOneStep.Selection.Result!.Storylet.Id);

        // Two distinct steps exceed cap = 1 -> continuation turns off and higher-interest act.bare-skin wins.
        var afterTwoSteps = RunWith(StepFact("s1", 6), StepFact("s2", 7));
        Assert.Equal("act.bare-skin", afterTwoSteps.Selection.Result!.Storylet.Id);
    }

    [Fact]
    public void PlanStep_WifeInitiatedSingleOtherAct_EmitsBothPartners_AndPreservesHigherArousalSamOnPinnedReselection()
    {
        const string beckyId = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
        const string kenId = "e5043e83-e414-4ced-9f79-239623df0ab3";
        const string deanId = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
        const string samId = "28d673b0-88ce-4932-a99e-65c5b4957412";

        var grindHer = DramaFixtures.MakeStorylet(
            "act.grind.her",
            initiatorRole: "wife",
            intentionPredicate: "agent(wife).affect.arousal >= 10",
            intentionStrength: "agent(wife).affect.arousal",
            preconditions: "present(wife) and present(other) and together(wife, other)",
            interest: "50",
            tags: ["agenda:pursue", "agenda:intimacy", "ladder", "content:om"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '4c'}, channel: 'Private')"],
            band: new IntensityBand(4, 5));

        var agents = new[]
        {
            WithDims(
                DramaFixtures.Agent(beckyId, DramaRoles.Wife, arousal: 75m, location: DramaFixtures.Garden),
                ("affect.arousal", 75m),
                ("need.climax", 70m),
                ("disposition.riskTolerance", 80m),
                ("disposition.exhibitionism", 0m)),
            WithDims(
                DramaFixtures.Agent(deanId, DramaRoles.Other, arousal: 25.5m, location: DramaFixtures.Garden),
                ("affect.arousal", 25.5m),
                ("affect.guilt", 0m),
                ("sex.libido", 80m),
                ("disposition.conscience", 10m),
                ("disposition.boundaryFirmness", 10m),
                ("drive.pursuit", 85m),
                ("need.attention", 60m)),
            DramaFixtures.Agent(kenId, DramaRoles.Husband, location: DramaFixtures.Kitchen),
            WithDims(
                DramaFixtures.Agent(samId, DramaRoles.Other, arousal: 31.65m, location: DramaFixtures.Garden),
                ("affect.arousal", 31.65m),
                ("affect.guilt", 0m),
                ("sex.libido", 80m),
                ("disposition.conscience", 10m),
                ("disposition.boundaryFirmness", 10m),
                ("drive.pursuit", 85m),
                ("need.attention", 60m)),
        };

        var dyads = new[]
        {
            DramaFixtures.Dyad(beckyId, deanId, trust: 70m, attraction: 80m),
            DramaFixtures.Dyad(deanId, beckyId, trust: 70m, attraction: 80m),
            DramaFixtures.Dyad(beckyId, samId, trust: 70m, attraction: 80m),
            DramaFixtures.Dyad(samId, beckyId, trust: 70m, attraction: 80m),
        };
        var state = DramaFixtures.State(agents: agents, dyads: dyads, stepIndex: 14);
        var view = DramaFixtures.View(state);
        var setup = SetupWithCast(agents);
        var storylets = new[] { grindHer };
        var request = new SelectionRequest(
            storylets,
            agents,
            IntentionCalculator.Compute(agents, storylets, view),
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            [],
            [],
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            null,
            15,
            42UL,
            0,
            0,
            setup.Locations,
            Scene: new SceneSelectionContext(IsOpen: false, PairTogether: true, GapActive: false)
            {
                Phase = EncounterPhase.None,
                ActKind = "private",
            },
            Setup: setup,
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy(),
            AgentTiebreakDrawIndex: 0,
            FinishPolicy: DramaFixtures.FinishPolicy());

        // Selector emits BOTH (Becky, Dean) and (Becky, Sam), while baseline selection keeps cast-first Dean on tie.
        var baseline = StoryletSelector.TrySelect(request);
        Assert.NotNull(baseline.Result);
        Assert.Equal(deanId, baseline.Result!.Bindings[DramaRoles.Other]);
        var eligible = baseline.Report.Candidates
            .Where(candidate => candidate.StoryletId == "act.grind.her" && candidate.Eligible)
            .ToList();
        Assert.Equal(2, eligible.Count);
        Assert.Contains(eligible, candidate => candidate.Bindings[DramaRoles.Other] == deanId);
        Assert.Contains(eligible, candidate => candidate.Bindings[DramaRoles.Other] == samId);

        // AgentDirector proposes (act.grind.her, other=Sam) because Sam (31.65) outranks post-release Dean (25.5),
        // and DramaStepPlanner pins BOTH initiator=Becky and partner=Sam so re-selection never snaps back to Dean.
        var planned = DramaStepPlanner.PlanStep(new DramaStepPlanningInput(
            request,
            storylets,
            setup,
            AgentDirected: true,
            DirectorPolicy: DramaFixtures.DirectorPolicy()));

        var selected = Assert.IsType<SelectionResult>(planned.Selection.Result);
        Assert.Equal("act.grind.her", selected.Storylet.Id);
        Assert.Equal(beckyId, selected.Bindings[DramaRoles.Wife]);
        Assert.Equal(samId, selected.Bindings[DramaRoles.Other]);
        var direction = Assert.IsType<AgentTurnJournal>(selected.AgentDirection);
        Assert.Equal(beckyId, direction.ChosenAgentId);
        Assert.Equal("re-selected the director's pick", direction.Note);
    }

    [Fact]
    public void OpeningCoveredFacade_StanceReadsTheRoomCover_NotOnlyACommittedCoverFact()
    {
        // D-544 (session 1be74b5d step 5): the opening facade contact has no committed cover fact yet; the room cover
        // the act is legal through already hides the pair from the husband. The stance is Hidden before the commit
        // writes the cover, so the contract does not fall back to the watch frame. Without that cover the same beat is
        // the ordinary table-watches case (D-534 leaves the uncovered facade on the watch frame).
        var none = ConcealmentState.None();

        var hidden = DramaStepPlanner.StanceForBeat(
            none,
            KnowledgeState.Open,
            husbandId: "ken",
            wifeId: "becky",
            otherInSceneId: "dean",
            husbandInScene: true,
            husbandInTheAct: false,
            roomCoverHidesPair: true);
        Assert.Equal(SceneStance.Hidden, hidden);

        var watches = DramaStepPlanner.StanceForBeat(
            none,
            KnowledgeState.Open,
            husbandId: "ken",
            wifeId: "becky",
            otherInSceneId: "dean",
            husbandInScene: true,
            husbandInTheAct: false,
            roomCoverHidesPair: false);
        Assert.Equal(SceneStance.Watches, watches);

        // After the commit the facade cover fact hides the pair the same way (D-534); the room-cover flag is no longer
        // needed for that beat's stance.
        var cover = ConcealmentState.InForce(
        [
            DramaFixtures.MakeFact(
                "facade-cover",
                "cover",
                5,
                ("a", "becky"),
                ("b", "dean"),
                ("kind", "sofa"),
                ("scope", "facade")),
        ]);
        Assert.Equal(
            SceneStance.Hidden,
            DramaStepPlanner.StanceForBeat(
                cover,
                KnowledgeState.Open,
                husbandId: "ken",
                wifeId: "becky",
                otherInSceneId: "dean",
                husbandInScene: true,
                husbandInTheAct: false,
                roomCoverHidesPair: false));
    }

    private static ScenarioSetup SetupWithCast(IReadOnlyList<AgentRuntime> agents)
        => DramaFixtures.Setup() with
        {
            Locations = DramaFixtures.Locations(),
            Cast = agents
                .Select(agent => new CastMember(
                    agent.AgentId,
                    agent.AgentId,
                    "char." + agent.AgentId,
                    agent.Role,
                    CastControl.Engine,
                    true,
                    []))
                .ToList(),
        };

    private static AgentRuntime WithDims(AgentRuntime agent, params (string Key, decimal Value)[] updates)
    {
        var dims = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal);
        foreach (var (key, value) in updates)
        {
            dims[key] = value;
        }

        return agent with { Dims = dims };
    }

    private static FinishMoveRequest OralRequest() => new(
        OralMoves,
        ActFamily: "oral",
        HerArousal: 85m,
        HerThrill: 70m,
        HerSelfRegard: 60m,
        HerAssertiveness: 40m,
        HisAssertiveness: 80m,
        HisEjaculationIntensity: 70m,
        HerLimits: [],
        Draw: 0.0);
}
