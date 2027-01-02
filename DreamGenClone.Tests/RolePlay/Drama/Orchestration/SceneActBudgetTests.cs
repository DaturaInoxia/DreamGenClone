using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Domain.RolePlay.Drama.World;
using DramaConfigurationException = DreamGenClone.Domain.RolePlay.Drama.DramaConfigurationException;
using DreamGenClone.Tests.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;

namespace DreamGenClone.Tests.RolePlay.Drama.Orchestration;

/// <summary>
/// 2026-12-10 (session 6b17084d step 8): the scene can change kind mid-scene. Two ladder acts landed while the scene was
/// <c>open</c> (`act.gaze` 1a, `act.bare-skin` 2a); when the husband arrived the kind became <c>facade</c>, and the old
/// count spent the facade's 2-act budget on those acts, marking the finish pending. The kind's budget counts only the
/// acts whose own committed step carried that kind.
/// </summary>
public sealed class SceneActBudgetTests
{
    [Fact]
    public void V2WorldBeat_UsesTheSameCommittedPolicyProjectionAsHeadless()
    {
        var catalog = EncounterCatalog();
        var state = DramaFixtures.State(agents:
        [
            DramaFixtures.Agent("becky", "wife", location: "den"),
            DramaFixtures.Agent("dean", "other", location: "den"),
            DramaFixtures.Agent("ken", "husband", location: "living-room"),
        ], stepIndex: 9);
        var openingSetup = catalog.Setup with
        {
            Locations = catalog.Setup.Locations.Select(place => place with { Opportunity = "brief" }).ToList(),
        };
        var policy = new EncounterPolicyContext(
            DreamGenClone.Tests.RolePlay.Drama.Director.EncounterPolicyResolverTests.Resolver(),
            openingSetup, state, DramaFixtures.Settings(),
            openingSetup.Locations.ToDictionary(place => place.Id, place => place.Privacy),
            new RecentBeatWindow(0m, new HashSet<string>()));
        var id = EncounterId.ForOpening(8, 1);
        var frame = policy.Open(new Dictionary<string, string> { ["wife"] = "becky", ["other"] = "dean" },
            1, "den", false) with { EncounterId = id, MaterialChangeSeq = 0 };
        state = state with
        {
            Facts =
            [
                DramaFixtures.MakeFact("v2-open", SceneBoundary.OpenFactType, 100,
                    ("a", "becky"), ("b", "dean"), ("loc", "den"), ("scene", 1m),
                    ("encounter", id.Value)) with { StepIndex = 8 },
                EncounterFrame.ToFact("v2-frame", frame, 1m, "Engine", 100, 8),
                DramaFixtures.MakeFact("v2-act", SceneBoundary.IntimacyStepFactType, 101,
                    ("a", "becky"), ("b", "dean"), ("code", "1c"), ("scene", 1m),
                    ("encounter", id.Value)) with { StepIndex = 8 },
            ],
        };
        var scene = SceneSelectionContext.For(state.Facts, state.Agents.Values.ToList(), 10, DramaFixtures.PostEncounterPolicy());

        var live = DramaStepOrchestrator.SceneBudget(scene, state, catalog, []);
        var headless = DramaStepPlanner.SceneBudget(scene, state, catalog.Setup, catalog.ActSituations);

        Assert.Equal(headless, live);
        Assert.Equal(frame, live!.Frame);
        Assert.Equal(id, live.EncounterId);
        Assert.Equal("policy.private.brief.one", live.Frame!.PolicyId);
        Assert.Equal(2, live.ActBudget);
        Assert.Equal(1, live.ActsLanded);
        Assert.False(live.FinishPending);
    }

    [Fact]
    public void APublicCoveredFrame_MakesTheLiveKindAFacade_WhenTheHusbandIsConcealed()
    {
        // D-549: the frame is Public+Covered (the room-cover audience is the guests; the husband is concealed, so the
        // old visible-husband derivation returned Open). The live scene kind must read the frame's covered-public
        // reading and become Facade; budget/finish still come from the frozen frame.
        var catalog = EncounterCatalog();
        var id = EncounterId.ForOpening(8, 1);
        var frame = new EncounterFrame(
            EncounterNumber: 1,
            SceneNumber: 1,
            SituationKind: ActSituationKind.Facade,
            DurationIntent: DurationIntentKind.Urgent,
            PolicyId: "policy.public.covered.brief",
            ActBudget: 2,
            FinishAllowed: true,
            BudgetReason: "test",
            StartRungMode: StartRungMode.Any,
            LocationPolicy: EncounterLocationPolicy.RouteIfNeeded,
            RouteRequired: false,
            MayRouteToPrivate: true,
            PrivacyFloor: 0m,
            OpenSceneLocationId: "living-room",
            CurrentLocationId: "living-room",
            RouteDestinationId: null,
            RouteCompletedAtStep: null,
            EncounterId: id,
            MaterialChangeSeq: 0,
            Axes: new EncounterAxes(
                EncounterSetting.Public,
                EncounterExposure.Covered,
                EncounterHusbandRole.Absent,
                EncounterTime.Brief,
                EncounterOrigin.Spontaneous,
                EncounterOtherManBand.One),
            MaterialContext: "living-room|Public/Covered/Absent/Brief/Spontaneous/One|guest|living-room.couch-back-hearth|",
            FinishPolicy: EncounterFinishPolicy.AllActiveMenMustFinish,
            AllowPartialDepartureContinuation: true,
            Disposition: EncounterDisposition.Active);
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", "wife", location: "living-room"),
                DramaFixtures.Agent("dean", "other", location: "living-room"),
                DramaFixtures.Agent("ken", "husband", location: "living-room"),
                DramaFixtures.Agent("guest", "background", location: "living-room", principal: false),
            ],
            facts:
            [
                DramaFixtures.MakeFact("open", SceneBoundary.OpenFactType, 100,
                    ("a", "becky"), ("b", "dean"), ("loc", "living-room"), ("scene", 1m),
                    ("encounter", id.Value)) with { StepIndex = 8 },
                EncounterFrame.ToFact("frame", frame, 1m, "Engine", 100, 8),
                DramaFixtures.MakeFact("conceal", "concealed", 105,
                    ("agent", "ken"), ("cover", "dark")) with { StepIndex = 8 },
            ],
            stepIndex: 9);
        var scene = SceneSelectionContext.For(state.Facts, state.Agents.Values.ToList(), 10,
            DramaFixtures.PostEncounterPolicy());

        var budgeted = DramaStepPlanner.SceneBudget(scene, state, catalog.Setup, catalog.ActSituations);

        Assert.NotNull(budgeted);
        Assert.Equal("facade", budgeted!.ActKind);
        Assert.Equal(2, budgeted.ActBudget);
        Assert.True(budgeted.ActFinishAllowed);
        Assert.Equal(frame, budgeted.Frame);
    }

    [Fact]
    public void AnOpeningPendingFrame_FeedsTheBriefBudgetAndFinish()
    {
        // D-549: on the opening beat the encounter is not open yet, so the brief used the old Open row while the
        // pending frame was Facade/2/finish. The pending frame must own the budget/finish and the live Facade kind.
        var catalog = EncounterCatalog();
        var storylet = DramaFixtures.MakeStorylet(
            "finish.test",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            tags: ["finish"]);
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", "wife", location: "living-room"),
                DramaFixtures.Agent("dean", "other", location: "living-room"),
                DramaFixtures.Agent("ken", "husband", location: "living-room"),
                DramaFixtures.Agent("guest", "background", location: "living-room", principal: false),
            ],
            facts:
            [
                DramaFixtures.MakeFact("conceal", "concealed", 105,
                    ("agent", "ken"), ("cover", "dark")) with { StepIndex = 8 },
            ],
            stepIndex: 8);
        var pending = new EncounterFrame(
            EncounterNumber: 1,
            SceneNumber: 1,
            SituationKind: ActSituationKind.Facade,
            DurationIntent: DurationIntentKind.Urgent,
            PolicyId: "policy.public.covered.brief",
            ActBudget: 2,
            FinishAllowed: true,
            BudgetReason: "test",
            StartRungMode: StartRungMode.Any,
            LocationPolicy: EncounterLocationPolicy.RouteIfNeeded,
            RouteRequired: false,
            MayRouteToPrivate: true,
            PrivacyFloor: 0m,
            OpenSceneLocationId: "living-room",
            CurrentLocationId: "living-room",
            RouteDestinationId: null,
            RouteCompletedAtStep: null,
            Axes: new EncounterAxes(
                EncounterSetting.Public,
                EncounterExposure.Covered,
                EncounterHusbandRole.Absent,
                EncounterTime.Brief,
                EncounterOrigin.Spontaneous,
                EncounterOtherManBand.One),
            MaterialContext: "living-room|Public/Covered/Absent/Brief/Spontaneous/One|guest|living-room.couch-back-hearth|",
            FinishPolicy: EncounterFinishPolicy.AllActiveMenMustFinish,
            AllowPartialDepartureContinuation: true,
            Disposition: EncounterDisposition.Active);
        var brief = DramaStepOrchestrator.BuildSceneBrief(
            catalog,
            state,
            DramaFixtures.View(state),
            sceneLocation: "living-room",
            bindings: new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = "becky",
                ["other"] = "dean",
            },
            storylet: storylet,
            eligibleStoryletIds: [],
            presence: AgentPresence.ForState(state, "living-room", []),
            granularity: DramaGranularity.Normal,
            rung: 1,
            stepIndex: 9,
            headStepIndex: 8,
            situation: new ActSituation(ActSituationKind.Facade, 9, true, 0),
            pendingFrame: pending);

        Assert.Equal("facade", brief.ActKind);
        Assert.Equal(2, brief.ActBudget);
        Assert.True(brief.ActFinishAllowed);
        Assert.Equal(2, brief.EncounterActBudget);
        Assert.Equal(ActSituationKind.Facade, brief.EncounterSituation!.Kind);
    }

    [Fact]
    public void ABudgetCountsAPlannedActOnce_EvenWhenTheStepCarriesTwoRungs()
    {
        // Session 093d0854 steps 12-15: the planned act wrote an engine rung and the prose wrote a second one on the
        // same step. Counting both spent two budget units for one planned act.
        var state = DramaFixtures.State(
            facts:
            [
                DramaFixtures.MakeFact("f1", "intimacy-step", args: [("scene", 1m), ("code", "8f")]) with { StepIndex = 13 },
                DramaFixtures.MakeFact("f2", "intimacy-step", args: [("scene", 1m), ("code", "8a")]) with { StepIndex = 13 },
            ],
            stepIndex: 13);

        var kinds = new Dictionary<int, string> { [13] = "Brief" };

        Assert.Equal(1, DramaStepOrchestrator.ActsLandedInKind(state, sceneNumber: 1, "Brief", kinds));
    }

    [Fact]
    public void TheBriefBudget_UsesTheSameDistinctActStepsAsTheSelector()
    {
        // Session 52e13422: step 14 wrote 8f + 8a on one planned act. The selector counted one while the brief's
        // PairSceneState.ActBeatsInScene counted two. The two readers must agree.
        var facts = new List<Fact>
        {
            DramaFixtures.MakeFact("open", "scene-open", 1, ("a", "becky"), ("b", "dean"), ("scene", 1m)),
            DramaFixtures.MakeFact("act-a", "act-in-progress", 14,
                ("a", "becky"), ("b", "dean"), ("code", "8f"), ("what", "x"), ("started", 14m), ("scene", 1m)),
            DramaFixtures.MakeFact("engine", "intimacy-step", 14, ("a", "becky"), ("b", "dean"), ("code", "8f"), ("scene", 1m)),
            DramaFixtures.MakeFact("prose", "intimacy-step", 14, ("a", "becky"), ("b", "dean"), ("code", "8a"), ("scene", 1m)),
        };

        var state = WithEncounterIdentity(DramaFixtures.State(facts: facts, stepIndex: 14), openingStep: 1);
        var kinds = new Dictionary<int, string> { [14] = "Brief" };

        Assert.Equal(1, SceneBoundary.PairState(state.Facts, "becky", "dean", 14).ActBeatsInScene);
        Assert.Equal(1, DramaStepOrchestrator.ActsLandedInKind(state, sceneNumber: 1, "Brief", kinds));
        Assert.Equal(SceneBoundary.PairState(state.Facts, "becky", "dean", 14).ActBeatsInScene,
            DramaStepOrchestrator.ActsLandedInKind(state, sceneNumber: 1, "Brief", kinds));
    }

    /// <summary>
    /// Session 020dc906 steps 12-13 (2026-12-14). A world beat binds only `husband`; the brief used to derive the
    /// encounter's pair from the selected storylet's bindings, so `PairState("", "world-beat-agent")` returned
    /// closed: scene 0, beat 1, no budget, and the finish never promoted. The encounter identity is the session's
    /// wife/other pair, independent of the selected beat's cast.
    /// </summary>
    [Fact]
    public void AWorldBeat_DoesNotResetThePairsOpenScene_AndBudget() 
    {
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", "wife", location: "den"),
                DramaFixtures.Agent("dean", "other", location: "den"),
                DramaFixtures.Agent("ken", "husband", location: "hallway"),
            ],
            facts:
            [
                DramaFixtures.MakeFact("open", "scene-open", 100, ("a", "becky"), ("b", "dean"), ("scene", 1m)) with { StepIndex = 8 },
                DramaFixtures.MakeFact("act-1", "intimacy-step", 110, ("a", "becky"), ("b", "dean"), ("code", "1a"), ("scene", 1m)) with { StepIndex = 8 },
                DramaFixtures.MakeFact("act-2", "intimacy-step", 120, ("a", "becky"), ("b", "dean"), ("code", "2a"), ("scene", 1m)) with { StepIndex = 9 },
                DramaFixtures.MakeFact("act-3", "intimacy-step", 130, ("a", "becky"), ("b", "dean"), ("code", "6a"), ("scene", 1m)) with { StepIndex = 10 },
                DramaFixtures.MakeFact("act-4", "intimacy-step", 140, ("a", "becky"), ("b", "dean"), ("code", "8g"), ("scene", 1m)) with { StepIndex = 12 },
            ],
            stepIndex: 12);
        state = WithEncounterIdentity(state, openingStep: 8);
        var scene = SceneSelectionContext.For(state.Facts, state.Agents.Values.ToList(), stepIndex: 13, DramaFixtures.PostEncounterPolicy());
        var principals = DramaStepOrchestrator.EncounterPrincipalsForBrief(state, headStepIndex: 12);

        Assert.NotNull(scene);
        Assert.True(scene!.IsOpen);
        Assert.Equal(1, scene.Encounter.Number);
        Assert.Equal(["becky", "dean"], principals.ToArray());
        Assert.True(SceneBoundary.PairState(state.Facts, principals[0], principals[1], 12).IsOpen);
        Assert.Equal(4, SceneBoundary.PairState(state.Facts, principals[0], principals[1], 12).ActBeatsInScene);
    }

    [Fact]
    public void AFacadeBudget_DoesNotSpendTheOpenKindsActs()
    {
        var state = DramaFixtures.State(
            facts:
            [
                DramaFixtures.MakeFact("f1", "intimacy-step", args: [("scene", 1m)]) with { StepIndex = 4 },
                DramaFixtures.MakeFact("f2", "intimacy-step", args: [("scene", 1m)]) with { StepIndex = 5 },
                DramaFixtures.MakeFact("f3", "intimacy-step", args: [("scene", 2m)]) with { StepIndex = 7 },
            ],
            stepIndex: 7);

        var kinds = new Dictionary<int, string>
        {
            [4] = "Open",
            [5] = "Open",
            [7] = "Facade",
        };

        Assert.Equal(0, DramaStepOrchestrator.ActsLandedInKind(state, sceneNumber: 1, "Facade", kinds));
        Assert.Equal(2, DramaStepOrchestrator.ActsLandedInKind(state, sceneNumber: 1, "Open", kinds));
        Assert.Equal(1, DramaStepOrchestrator.ActsLandedInKind(state, sceneNumber: 2, "Facade", kinds));
    }

    /// <summary>
    /// D-523 (session 449e3573 steps 5-7): the cover D-521 writes for a facade act is a room cover, not the pair's Brief
    /// cover. Before the scope, ActSituationDerivation read it as Brief, reset the Facade act count and let step 7 pick a
    /// penetrative act. The live kind must stay Facade while the facade-scoped cover is in force.
    /// </summary>
    [Fact]
    public void AFacadeScopedCover_DoesNotTurnTheOpenFacadeIntoBrief()
    {
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", "wife", location: "living-room"),
                DramaFixtures.Agent("dean", "other", location: "living-room"),
                DramaFixtures.Agent("ken", "husband", location: "living-room"),
            ],
            facts:
            [
                DramaFixtures.MakeFact("open", "scene-open", 100,
                    ("a", "becky"), ("b", "dean"), ("loc", "living-room"), ("scene", 1m)) with { StepIndex = 5 },
                DramaFixtures.MakeFact("cover", "cover", 100,
                    ("a", "becky"), ("b", "dean"), ("kind", "sofa"), ("scope", "facade")) with { StepIndex = 5 },
                DramaFixtures.MakeFact("act", "intimacy-step", 110,
                    ("a", "becky"), ("b", "dean"), ("code", "1f"), ("scene", 1m)) with { StepIndex = 5 },
                DramaFixtures.MakeFrameFact("frame", 1, "living-room", ActSituationKind.Facade) with { StepIndex = 5 },
            ],
            stepIndex: 5);

        state = WithEncounterIdentity(state, openingStep: 5);
        var scene = DramaStepOrchestrator.LegacySceneBudget(
            SceneSelectionContext.For(state.Facts, state.Agents.Values.ToList(), stepIndex: 6, DramaFixtures.PostEncounterPolicy()),
            state,
            EncounterCatalog(),
            []);

        Assert.NotNull(scene);
        Assert.True(scene!.IsOpen);
        Assert.Equal("facade", scene.ActKind);
        Assert.Equal(2, scene.ActBudget);
        Assert.Equal(1, scene.ActsLanded);
    }

    /// <summary>
    /// D-368 (2026-12-14, session 668beaf9 steps 15-16): a husband-only world beat in the living-room must read the
    /// open den encounter's budget, not its own place. The scene is still open and the budget stays 8; before the fix
    /// it became 2 and the encounter printed 1 beat left.
    /// </summary>
    [Fact]
    public void ATopRung_NoLongerPromotesTheFinish_WithBudgetUnitsLeft()
    {
        // D-374 (2026-12-14, session 4f7e9d76 step 13): act.penetrative.pounding landed 8g at 6/8. The top rung has no
        // next act, so the next beat must be the finish rather than a world/social beat.
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", "wife", location: "den"),
                DramaFixtures.Agent("dean", "other", location: "den"),
                DramaFixtures.Agent("ken", "husband", location: "den"),
            ],
            facts:
            [
                DramaFixtures.MakeFact("slip", "slipped-away", 90,
                    ("a", "becky"), ("b", "dean"), ("how", "unnoticed")) with { StepIndex = 6 },
                DramaFixtures.MakeFact("open", "scene-open", 100,
                    ("a", "becky"), ("b", "dean"), ("loc", "den"), ("scene", 1m)) with { StepIndex = 8 },
                // D-379/D-379B: the opening beat froze the Brief cell's budget (2) on the frame — even though the den
                // and the party environment are both LONG opportunity (the D-227 override read 8 here).
                DramaFixtures.MakeFrameFact("frame", 1, "den") with { StepIndex = 8 },
                DramaFixtures.MakeFact("act-8g", "intimacy-step", 110,
                    ("a", "becky"), ("b", "dean"), ("code", "8g"), ("scene", 1m)) with { StepIndex = 13 },
                DramaFixtures.MakeFact("open-act-8g", "act-in-progress", 110,
                    ("a", "becky"), ("b", "dean"), ("code", "8g"), ("what", "him inside her"), ("started", 13m), ("scene", 1m)) with { StepIndex = 13 },
            ],
            stepIndex: 14);
        state = WithEncounterIdentity(state, openingStep: 8);
        var catalog = EncounterCatalog();

        var scene = DramaStepOrchestrator.LegacySceneBudget(
            SceneSelectionContext.For(state.Facts, state.Agents.Values.ToList(), stepIndex: 14, DramaFixtures.PostEncounterPolicy()),
            state,
            catalog,
            []);

        Assert.NotNull(scene);
        Assert.True(scene!.IsOpen);
        Assert.Equal("8g", scene.OpenActCode);
        Assert.Equal(1, scene.ActsLanded);
        Assert.Equal(2, scene.ActBudget);
        // D-462: the act ladder's top-rung ending rule is removed; the finish waits for the act budget/the finish gate.
        Assert.False(scene.FinishPending);
    }

    [Fact]
    public void AWorldBeat_UsesTheOpenEncountersBudget_NotItsOwnLocation()
    {
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", "wife", location: "den"),
                DramaFixtures.Agent("dean", "other", location: "den"),
                DramaFixtures.Agent("ken", "husband", location: "living-room"),
            ],
            facts:
            [
                // The den is the brief encounter because the pair slipped away there. Without this fact the den is
                // merely private, which is a different scene-kind path (and the real session's step 6 carried it).
                DramaFixtures.MakeFact("slip", "slipped-away", 90,
                    ("a", "becky"), ("b", "dean"), ("how", "unnoticed")) with { StepIndex = 6 },
                DramaFixtures.MakeFact("open", "scene-open", 100,
                    ("a", "becky"), ("b", "dean"), ("loc", "den"), ("scene", 1m)) with { StepIndex = 14 },
                // D-379/D-379B: the Brief cell's budget (2) is frozen on the frame; the world beat below may not
                // re-derive it from its own place or the opportunity window.
                DramaFixtures.MakeFrameFact("frame", 1, "den") with { StepIndex = 14 },
                DramaFixtures.MakeFact("act-1", "intimacy-step", 110,
                    ("a", "becky"), ("b", "dean"), ("code", "8a"), ("scene", 1m)) with { StepIndex = 14 },
            ],
            stepIndex: 15);
        state = WithEncounterIdentity(state, openingStep: 14);
        var catalog = EncounterCatalog();
        var scene = DramaStepOrchestrator.LegacySceneBudget(
            SceneSelectionContext.For(state.Facts, state.Agents.Values.ToList(), stepIndex: 16, DramaFixtures.PostEncounterPolicy()),
            state,
            catalog,
            []);

        Assert.NotNull(scene);
        Assert.True(scene!.IsOpen);
        Assert.Equal("brief", scene.ActKind);
        Assert.Equal(2, scene.ActBudget);
        Assert.Equal(1, scene.ActsLanded);
        Assert.False(scene.FinishPending);

        // The brief the production orchestration would build for that husband-only world beat: its own place is the
        // living-room, but its encounter frame is the den's open scene. Both the budget and the remaining count must
        // agree with the selector; only the prose/location belongs to the world beat.
        var worldBeat = DramaFixtures.MakeStorylet(
            "world.movement.stays-in-conversation",
            roles: [DramaFixtures.Role("husband")]);
        var worldBindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["husband"] = "ken",
        };
        var brief = DramaStepOrchestrator.BuildSceneBrief(
            catalog,
            state,
            DramaFixtures.View(state),
            sceneLocation: "living-room",
            bindings: worldBindings,
            storylet: worldBeat,
            eligibleStoryletIds: [],
            presence: AgentPresence.ForState(state, "living-room", []),
            granularity: DramaGranularity.Normal,
            rung: 1,
            stepIndex: 16,
            headStepIndex: 15,
            situation: new ActSituation(ActSituationKind.Brief, 2, true, 0),
            encounter: scene);

        Assert.Equal("brief", brief.ActKind);
        Assert.Equal(2, brief.ActBudget);
        Assert.Equal(2, brief.BudgetMax);
        Assert.Equal(1, brief.BeatsRemaining);
        Assert.Equal("Living room", brief.PlaceLabel);
        // The brief's narrative beat number counts all committed beats in the scene (D-245); the fixture opened at
        // step 14 and head is 15. The ACT budget/remaining count is what must not move with the world beat.
        Assert.Equal(3, brief.BeatNumber);
    }

    /// <summary>
    /// D-379 design §2B.3: the frame's kind governs BUDGET and route policy only. A mid-scene live-kind change (the
    /// husband arrives and a private den scene becomes a facade) may not rewrite the frame's budget, finish permission
    /// or route — while the brief still prints the LIVE kind, because act legality and the contract read it live.
    /// </summary>
    [Fact]
    public void ALiveKindChange_DoesNotRewriteTheFramesBudgetOrRoute()
    {
        var state = DramaFixtures.State(
            agents:
            [
                // The husband ARRIVED at the den: the live derivation now reads facade, but the encounter opened
                // private and the frame froze the Private cell (budget 3, finish allowed, route required).
                DramaFixtures.Agent("becky", "wife", location: "den"),
                DramaFixtures.Agent("dean", "other", location: "den"),
                DramaFixtures.Agent("ken", "husband", location: "den"),
            ],
            facts:
            [
                DramaFixtures.MakeFact("open", "scene-open", 100,
                    ("a", "becky"), ("b", "dean"), ("loc", "den"), ("scene", 1m)) with { StepIndex = 8 },
                DramaFixtures.MakeFrameFact("frame", 1, "den", ActSituationKind.Private) with { StepIndex = 8 },
                DramaFixtures.MakeFact("act-1", "intimacy-step", 110,
                    ("a", "becky"), ("b", "dean"), ("code", "2a"), ("scene", 1m)) with { StepIndex = 9 },
            ],
            stepIndex: 10);
        state = WithEncounterIdentity(state, openingStep: 8);
        var catalog = EncounterCatalog();

        var scene = DramaStepOrchestrator.LegacySceneBudget(
            SceneSelectionContext.For(state.Facts, state.Agents.Values.ToList(), stepIndex: 10, DramaFixtures.PostEncounterPolicy()),
            state,
            catalog,
            []);

        Assert.NotNull(scene);
        Assert.True(scene!.IsOpen);
        // The live kind is the facade the husband's arrival made; the BUDGET is still the frozen Private frame's.
        Assert.Equal("facade", scene.ActKind);
        Assert.Equal(3, scene.ActBudget);
        Assert.True(scene.ActFinishAllowed);
        Assert.Equal(1, scene.ActsLanded);
        Assert.False(scene.FinishPending);
    }

    /// <summary>
    /// D-379 design §2B.5: an already-open encounter without a frame fact (a session that predates the frame) fails
    /// fast with DRAMA-CFG-003 — no budget is invented and no opportunity window is read.
    /// </summary>
    [Fact]
    public void AnOpenEncounterWithoutAFrame_FailsFastWithCfg003()
    {
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", "wife", location: "den"),
                DramaFixtures.Agent("dean", "other", location: "den"),
                DramaFixtures.Agent("ken", "husband", location: "living-room"),
            ],
            facts:
            [
                DramaFixtures.MakeFact("open", "scene-open", 100,
                    ("a", "becky"), ("b", "dean"), ("loc", "den"), ("scene", 1m)) with { StepIndex = 8 },
                DramaFixtures.MakeFact("act-1", "intimacy-step", 110,
                    ("a", "becky"), ("b", "dean"), ("code", "1a"), ("scene", 1m)) with { StepIndex = 9 },
            ],
            stepIndex: 10);
        state = WithEncounterIdentity(state, openingStep: 8);

        var error = Assert.Throws<DramaConfigurationException>(() =>
            DramaStepOrchestrator.SceneBudget(
                SceneSelectionContext.For(state.Facts, state.Agents.Values.ToList(), stepIndex: 10, DramaFixtures.PostEncounterPolicy()),
                state,
                EncounterCatalog(),
                []));

        Assert.Equal("DRAMA-CFG-003", error.Code);
        Assert.Contains("encounter-frame", error.Message, StringComparison.Ordinal);
    }

    private static DramaState WithEncounterIdentity(DramaState state, int openingStep)
    {
        var encounterId = EncounterId.ForOpening(openingStep, 1);
        return state with
        {
            Facts = state.Facts.Select(fact => fact.Args.ContainsKey("scene")
                ? fact with
                {
                    Args = new SortedDictionary<string, object>(fact.Args, StringComparer.Ordinal)
                    {
                        [EncounterFrame.Args.Encounter] = encounterId.Value,
                        [EncounterFrame.Args.EncounterNumber] = 1m,
                        [EncounterFrame.Args.MaterialChangeSeq] = 0m,
                    },
                }
                : fact).ToList(),
        };
    }

    private static DramaStepCatalog EncounterCatalog()
    {
        var locations = new List<LocationDefinition>
        {
            new("living-room", "Living room", null, 40m, ["den"],
                "The room the world beat happens in.", Surfaces: ["floor"], UndressLimit: "partial",
                Facilities: [], Sound: "muffled", WalkIn: true, Opportunity: "brief", OwnerRole: "shared"),
            new("den", "Den", null, 75m, ["living-room"],
                "The room the encounter opened in.", Surfaces: ["bed"], UndressLimit: "full",
                Facilities: [], Sound: "muffled", WalkIn: true, Opportunity: "long", OwnerRole: "shared"),
        };
        var setup = DramaFixtures.Setup() with { Locations = locations, MaxOtherMen = 1 };
        var prologueStorylet = DramaFixtures.MakeStorylet("prologue", roles: []);

        return new DramaStepCatalog(
            new EngineSettings(
                1, 1, 1, 0m, 0m, 1,
                new SectionBudgets(20000, 20000, 20000, 20000, 20000, 20000, 20000, 20000, 20000, 20000, 4000),
                new ChannelFormat("public", "covert", "private"),
                [], new AutoPlay(1), new SessionDefaults(0m, 1m, 1, 5, GenesisMode.Review),
                Commitments: CommitmentFixtures.Settings,
                ExposureRisk: DramaFixtures.ExposureRisk(),
                AdvanceResponse: DramaFixtures.AdvanceResponsePolicy(),
                Finish: DramaFixtures.FinishPolicy(),
                Encounter: DramaFixtures.EncounterConfiguration(),
                Director: DramaFixtures.DirectorPolicy(),
                ClaimModes: DramaFixtures.ClaimModePolicy(),
                DisplayRisk: DramaFixtures.DisplayRiskPolicy(),
                Placement: DramaFixtures.PlacementPolicy(),
                PostEncounter: DramaFixtures.PostEncounterPolicy(),
                PrivateTarget: DramaFixtures.PrivateTargetPolicy(),
                Awareness: DramaFixtures.AwarenessPolicy(),
                HusbandWitness: DramaFixtures.HusbandWitnessPolicy(),
                HusbandResponse: DramaFixtures.HusbandResponsePolicy(),
                HusbandInterrupt: DramaFixtures.HusbandInterruptPolicy(),
                Routes: DramaFixtures.RoutePolicy()),
            setup,
            DramaFixtures.Timeframe(),
            new WritingStyle(["keep the prose tactile"], "third", "past", ["purple prose"]),
            new VerifierPolicy(1, new SortedDictionary<string, VerifierAction>(StringComparer.Ordinal),
                new DeterministicVerifierSettings(20, true, true)),
            [],
            [],
            [],
            [],
            [],
            [],
            [],
            [],
            new Dictionary<string, TempoBounds>(StringComparer.Ordinal),
            DramaFixtures.PacingBudgets().ToDictionary(pair => pair.Id, pair => pair.Payload, StringComparer.Ordinal),
            ActSituationTable.From(DramaFixtures.ActSituations().ToDictionary(pair => pair.Id, pair => pair.Payload, StringComparer.Ordinal)),
            DramaFixtures.BudgetPolicyTable(),
            [],
            new Dictionary<string, string>(StringComparer.Ordinal),
            new Dictionary<string, string>(StringComparer.Ordinal),
            new Dictionary<string, string>(StringComparer.Ordinal),
            DramaFixtures.DimensionBands(),
            new Dictionary<string, string>(StringComparer.Ordinal),
            new Dictionary<string, string>(StringComparer.Ordinal),
            new Dictionary<string, string>(StringComparer.Ordinal),
            new Dictionary<string, decimal>(StringComparer.Ordinal),
            new Prologue("prologue", prologueStorylet, "living-room", [], [], new Dictionary<string, string>(StringComparer.Ordinal)),
            LocationMap.From(locations));
    }
}
