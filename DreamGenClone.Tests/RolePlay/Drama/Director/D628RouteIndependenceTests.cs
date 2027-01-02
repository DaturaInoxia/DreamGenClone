using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-628 Slices 2 &amp; 3 regression suite: independent route positions (<c>cover.pair.take</c>,
/// <c>cover.pair.leave</c>, <c>brief.slip-away.talk</c>), willingness-gated encounter openers
/// (<c>world.commit.a-private-room</c>, willing <c>brief.slip-away*</c>, or landed contact acts under cover/talk),
/// cover chaining &amp; release, P3/P4 pre-encounter alignment, single-pass 3-family variety damping, and
/// Encounter-2 watcher trail freshness.
/// </summary>
public sealed class D628RouteIndependenceTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";
    private const string PackRoot = "content/drama";

    [Fact]
    public void LowWillingnessPreset_ExcludesWillingRoutes_WhileKeepingTalkSlipCoverAndFlirtsEligible()
    {
        var privateRoom = LoadStoryletEntry("world.commit.a-private-room");
        var willingSlip = LoadStoryletEntry("brief.slip-away");
        var talkSlip = LoadStoryletEntry("brief.slip-away.talk");
        var coverTake = LoadStoryletEntry("cover.pair.take");
        var privateAct = LoadStoryletEntry("act.touch.clothed.other");
        var flirt = DramaFixtures.MakeStorylet(
            "wife.flirt.test",
            initiatorRole: "wife",
            preconditions: "present(wife) and present(other)",
            interest: "25",
            tags: ["agenda:opportunity", "agenda:attention-seeking", "content:flirt"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)]);

        var cast = LowWillingnessCast();
        var facts = new List<Fact>
        {
            EngineFact("f-courted", "courted", 1, ("a", Other), ("b", Wife)),
            EngineFact("f-desire", "desire-spoken", 2, ("a", Wife), ("b", Other)),
            EngineFact("f-adv", AdvanceResponse.FactType, 3,
                ("a", Wife), ("b", Other), ("kind", AdvanceResponse.Formal), ("beat", "om.flirt"), ("verdict", AdvanceResponse.Accept), ("score", 0.6m)),
        };
        for (var beat = 0; beat < 7; beat++)
        {
            facts.Add(EngineFact($"party-{beat}", "scene-beat", 4 + beat, ("code", "world.join-the-party")));
        }

        var state = DramaFixtures.State(
            agents: cast,
            dyads: [DramaFixtures.Dyad(Wife, Other, attraction: 55m)],
            facts: facts,
            clockMinute: 240,
            stepIndex: 12);
        var view = DramaFixtures.View(state);
        StoryletEntry[] candidates = [privateRoom, willingSlip, talkSlip, coverTake, privateAct, flirt];

        var outcome = StoryletSelector.TrySelect(new SelectionRequest(
            candidates,
            cast,
            IntentionCalculator.Compute(cast, candidates, view),
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            Array.Empty<BoundaryRuleEntry>(),
            Array.Empty<TendencyBundleEntry>(),
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            null,
            12,
            42UL,
            0,
            0,
            LocationsWithCover(),
            Scene: new SceneSelectionContext(false, true, false) { Phase = EncounterPhase.None },
            Affair: AffairPlacement.Ambient(cast, null, null, placement: DramaFixtures.PlacementPolicy()),
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy(),
            RoutePolicy: DramaFixtures.RoutePolicy()));

        var privateRow = outcome.Report.Candidates.Single(c => c.StoryletId == "world.commit.a-private-room");
        var willingSlipRow = outcome.Report.Candidates.Single(c => c.StoryletId == "brief.slip-away");
        var talkSlipRow = outcome.Report.Candidates.Single(c => c.StoryletId == "brief.slip-away.talk");
        var coverRow = outcome.Report.Candidates.Single(c => c.StoryletId == "cover.pair.take");
        var flirtRow = outcome.Report.Candidates.Single(c => c.StoryletId == "wife.flirt.test");

        Assert.False(privateRow.Eligible);
        Assert.Contains(StoryletSelector.RouteNotWillingFailure, privateRow.Failed);
        Assert.False(willingSlipRow.Eligible);
        Assert.Contains(StoryletSelector.RouteNotWillingFailure, willingSlipRow.Failed);

        Assert.True(talkSlipRow.Eligible, string.Join(",", talkSlipRow.Failed));
        Assert.True(coverRow.Eligible, string.Join(",", coverRow.Failed));
        Assert.True(flirtRow.Eligible, string.Join(",", flirtRow.Failed));
    }

    [Fact]
    public void CoverPairTakeAndLeave_WorkTwiceInOneNight_WithoutAppendOnlyPoisoning()
    {
        var takeExpr = CelParser.Parse(LoadStoryletPayload("cover.pair.take").Preconditions);
        var leaveExpr = CelParser.Parse(LoadStoryletPayload("cover.pair.leave").Preconditions);
        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["wife"] = Wife,
            ["other"] = Other,
        };

        var celState = new FakeCelState();
        celState.AddAgent(Wife);
        celState.AddAgent(Other);
        celState.AddAgent(Husband);
        celState.SetPresence(Wife, "living-room");
        celState.SetPresence(Other, "living-room");
        celState.SetPresence(Husband, "living-room");
        celState.SetLocationPrivacy(Wife, 20m);
        celState.SetLocationPrivacy(Other, 20m);

        // 1. Party open: cover.pair.take is eligible, cover.pair.leave is ineligible.
        Assert.Equal(true, CelEvaluator.Evaluate(takeExpr, celState, bindings));
        Assert.Equal(false, CelEvaluator.Evaluate(leaveExpr, celState, bindings));

        // 2. First cover.pair.take lands: hidden(wife) becomes true -> leave is eligible, take is ineligible.
        celState.AddFact("cover", new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["a"] = Wife,
            ["b"] = Other,
            ["kind"] = "table",
            ["scope"] = "facade",
            ["zone"] = "sofa-back",
        }, 100);
        Assert.Equal(false, CelEvaluator.Evaluate(takeExpr, celState, bindings));
        Assert.Equal(true, CelEvaluator.Evaluate(leaveExpr, celState, bindings));

        // 3. First cover.pair.leave writes append-only cover {kind: 'none'}: hidden(wife) clears, so take works a 2nd time!
        celState.AddFact("cover", new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["a"] = Wife,
            ["b"] = Other,
            ["kind"] = "none",
        }, 110);
        Assert.Equal(true, CelEvaluator.Evaluate(takeExpr, celState, bindings));
        Assert.Equal(false, CelEvaluator.Evaluate(leaveExpr, celState, bindings));

        // 4. Second cover.pair.take lands: cover.pair.leave works a 2nd time despite prior kind:'none' in journal!
        celState.AddFact("cover", new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["a"] = Wife,
            ["b"] = Other,
            ["kind"] = "table",
            ["scope"] = "facade",
            ["zone"] = "sofa-back",
        }, 120);
        Assert.Equal(false, CelEvaluator.Evaluate(takeExpr, celState, bindings));
        Assert.Equal(true, CelEvaluator.Evaluate(leaveExpr, celState, bindings));
    }

    [Fact]
    public void CoverPairTake_DoesNotOpenEncounterAlone_ThenLandedIntimacyStepOpensFacadeEncounterWithPinnedZoneAndWhisperSpeech()
    {
        var livingWithCover = DramaFixtures.Locations().Single(l => l.Id == "living-room") with
        {
            CoverZones =
            [
                new CoverZone(
                    "sofa-back",
                    "behind the high-backed sofa",
                    "table",
                    "waist",
                    "opaque",
                    "fixed",
                    ["torso", "hips"],
                    "behind",
                    DiscoverRisk: 0.15m),
            ],
        };
        var agents = new Dictionary<string, AgentRuntime>(StringComparer.Ordinal)
        {
            [Wife] = DramaFixtures.Agent(Wife, "wife", location: "living-room"),
            [Other] = DramaFixtures.Agent(Other, "other", location: "living-room"),
            [Husband] = DramaFixtures.Agent(Husband, "husband", location: "living-room"),
        };
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal) { ["wife"] = Wife, ["other"] = Other };
        var locations = new Dictionary<string, string?> { [Wife] = "living-room", [Other] = "living-room", [Husband] = "living-room" };

        // Step 1: cover.pair.take lands -> NO scene-open emitted!
        var coverStepFacts = new List<Fact>
        {
            EngineFact("f-cover", ConcealmentState.DyadCoverFactType, 1,
                ("a", Wife), ("b", Other), ("kind", "table"), ("scope", "facade"), ("zone", "sofa-back")),
        };
        var nextId = 0;
        var step1 = SceneBoundary.Apply(new SceneBoundaryRequest(
            [],
            coverStepFacts,
            locations,
            [],
            bindings,
            null,
            null,
            EndsEncounter: false,
            StepIndex: 1,
            ClockMinute: 100,
            NextFactId: () => $"b1-{++nextId}",
            SceneLocationId: "living-room",
            ScenePlace: livingWithCover,
            Storylet: LoadStoryletEntry("cover.pair.take"),
            AgentRuntimes: agents,
            MaxOtherMen: 1));

        Assert.DoesNotContain(step1.NewFacts, f => f.FactTypeId == SceneBoundary.OpenFactType);

        // Step 2: intimacy-step lands under active cover -> scene-open IS emitted with facade kind & sofa-back zone!
        var priorAfterCover = new List<Fact>(step1.StepFacts);
        priorAfterCover.AddRange(step1.NewFacts);
        var encId = EncounterId.ForOpening(2, 1);
        var actStepFacts = new List<Fact>
        {
            EngineFact("f-act", SceneBoundary.IntimacyStepFactType, 2, ("a", Wife), ("b", Other), ("code", "1f")),
        };
        var pendingFrame = EncounterFrameResolver.Resolve(
            DramaFixtures.BudgetPolicyTable(),
            ActSituationKind.Facade,
            encounterNumber: 1,
            sceneNumber: 1,
            openSceneLocationId: "living-room",
            currentLocationId: "living-room") with
        {
            EncounterId = encId,
            MaterialChangeSeq = 0,
            Axes = new EncounterAxes(
                EncounterSetting.Public,
                EncounterExposure.Covered,
                EncounterHusbandRole.Outsider,
                EncounterTime.Some,
                EncounterOrigin.Spontaneous,
                EncounterOtherManBand.One),
            CoverZoneId = "sofa-back",
            MaterialContext = $"living-room|{Wife};{Other}",
            FinishPolicy = EncounterFinishPolicy.AllActiveMenMustFinish,
            AllowPartialDepartureContinuation = false,
            Disposition = EncounterDisposition.Active,
        };

        var step2 = SceneBoundary.Apply(new SceneBoundaryRequest(
            priorAfterCover,
            actStepFacts,
            locations,
            [],
            bindings,
            null,
            null,
            EndsEncounter: false,
            StepIndex: 2,
            ClockMinute: 105,
            NextFactId: () => $"b2-{++nextId}",
            SceneLocationId: "living-room",
            ScenePlace: livingWithCover,
            Storylet: LoadStoryletEntry("act.touch.clothed.other"),
            PendingFrame: pendingFrame,
            EncounterId: encId,
            AgentRuntimes: agents,
            MaxOtherMen: 1));

        var sceneOpen = Assert.Single(step2.NewFacts, f => f.FactTypeId == SceneBoundary.OpenFactType);
        Assert.Equal(encId.Value, sceneOpen.Args[EncounterFrame.Args.Encounter]);

        var frameFact = Assert.Single(step2.NewFacts, f => f.FactTypeId == EncounterFrame.FactType);
        var resolvedFrame = EncounterFrame.FromFact(frameFact);
        Assert.Equal(ActSituationKind.Facade, resolvedFrame.SituationKind);
        Assert.Equal("sofa-back", resolvedFrame.CoverZoneId);
    }

    [Fact]
    public void CoverChainsCleanlyIntoPrivateRoomAndTalkSlip_ReleasingFacadeCoverInStage3b()
    {
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal) { ["wife"] = Wife, ["other"] = Other };
        var gardenLocations = new Dictionary<string, string?> { [Wife] = "garden", [Other] = "garden", [Husband] = "living-room" };
        var gardenPlace = DramaFixtures.Locations().Single(l => l.Id == "garden");
        var agents = new Dictionary<string, AgentRuntime>(StringComparer.Ordinal)
        {
            [Wife] = DramaFixtures.Agent(Wife, "wife", location: "garden"),
            [Other] = DramaFixtures.Agent(Other, "other", location: "garden"),
            [Husband] = DramaFixtures.Agent(Husband, "husband", location: "living-room"),
        };

        var standaloneCoverPrior = new List<Fact>
        {
            EngineFact("f-cover", ConcealmentState.DyadCoverFactType, 1,
                ("a", Wife), ("b", Other), ("kind", "table"), ("scope", "facade"), ("zone", "sofa-back")),
        };

        // Case A: standalone cover -> world.commit.a-private-room opens Private encounter AND emits cover {kind: 'none'}!
        var encId = EncounterId.ForOpening(2, 1);
        var commitStepFacts = new List<Fact>
        {
            EngineFact("f-commit", "private-room-committed", 2, ("a", Wife), ("b", Other)),
        };
        var pendingPrivate = EncounterFrameResolver.Resolve(
            DramaFixtures.BudgetPolicyTable(),
            ActSituationKind.Private,
            encounterNumber: 1,
            sceneNumber: 1,
            openSceneLocationId: "garden",
            currentLocationId: "garden") with
        {
            EncounterId = encId,
            MaterialChangeSeq = 0,
            Axes = new EncounterAxes(
                EncounterSetting.Private,
                EncounterExposure.None,
                EncounterHusbandRole.Absent,
                EncounterTime.Some,
                EncounterOrigin.Planned,
                EncounterOtherManBand.One),
            MaterialContext = $"garden|{Wife};{Other}",
            FinishPolicy = EncounterFinishPolicy.AllActiveMenMustFinish,
            AllowPartialDepartureContinuation = false,
            Disposition = EncounterDisposition.Active,
        };
        var nextId = 0;
        var privateTransition = SceneBoundary.Apply(new SceneBoundaryRequest(
            standaloneCoverPrior,
            commitStepFacts,
            gardenLocations,
            [new MoveUpdate(Wife, "garden"), new MoveUpdate(Other, "garden")],
            bindings,
            null,
            null,
            EndsEncounter: false,
            StepIndex: 2,
            ClockMinute: 110,
            NextFactId: () => $"priv-{++nextId}",
            SceneLocationId: "garden",
            ScenePlace: gardenPlace,
            RouteApplied: true,
            RouteRelocation: StoryletRelocations.PrivateRoom,
            Storylet: LoadStoryletEntry("world.commit.a-private-room"),
            PendingFrame: pendingPrivate,
            EncounterId: encId,
            AgentRuntimes: agents,
            MaxOtherMen: 1));

        var openFact = Assert.Single(privateTransition.NewFacts, f => f.FactTypeId == SceneBoundary.OpenFactType);
        Assert.Equal(encId.Value, openFact.Args[EncounterFrame.Args.Encounter]);
        Assert.Contains(privateTransition.NewFacts, f =>
            f.FactTypeId == ConcealmentState.DyadCoverFactType
            && string.Equals(f.Args["kind"] as string, ConcealmentState.NoCover, StringComparison.Ordinal));

        // Case B: standalone cover -> brief.slip-away.talk does NOT open an encounter AND emits cover {kind: 'none'}!
        var talkStepFacts = new List<Fact>
        {
            EngineFact("f-talk", SceneBoundary.RouteOpenerFactType, 2, ("a", Wife), ("b", Other), ("how", "talk")),
        };
        var talkTransition = SceneBoundary.Apply(new SceneBoundaryRequest(
            standaloneCoverPrior,
            talkStepFacts,
            gardenLocations,
            [new MoveUpdate(Wife, "garden"), new MoveUpdate(Other, "garden")],
            bindings,
            null,
            null,
            EndsEncounter: false,
            StepIndex: 2,
            ClockMinute: 110,
            NextFactId: () => $"talk-{++nextId}",
            SceneLocationId: "garden",
            ScenePlace: gardenPlace,
            RouteApplied: true,
            RouteRelocation: StoryletRelocations.PrivateIfNeeded,
            Storylet: LoadStoryletEntry("brief.slip-away.talk"),
            AgentRuntimes: agents,
            MaxOtherMen: 1));

        Assert.DoesNotContain(talkTransition.NewFacts, f => f.FactTypeId == SceneBoundary.OpenFactType);
        Assert.Contains(talkTransition.NewFacts, f =>
            f.FactTypeId == ConcealmentState.DyadCoverFactType
            && string.Equals(f.Args["kind"] as string, ConcealmentState.NoCover, StringComparison.Ordinal));
    }

    [Fact]
    public void PreEncounterAlignment_P3SceneContinuityKeepsRoutes_AndP4DeferredOrRebuffedBlocksRoutes()
    {
        var coverTake = LoadStoryletEntry("cover.pair.take");
        var coverLeave = LoadStoryletEntry("cover.pair.leave");
        var ladderUnderCover = DramaFixtures.MakeStorylet(
            "test.act.1f",
            initiatorRole: "wife",
            preconditions: "hidden(wife)",
            interest: "30",
            tags: ["ladder", "agenda:intimacy"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '1f', scene: world.scene.number}, channel: 'Private')"]);
        var worldFiller = DramaFixtures.MakeStorylet(
            "world.filler",
            initiatorRole: null,
            world: true,
            preconditions: "true",
            interest: "20",
            tags: ["agenda:world"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)]);

        var cast = WillingCast();

        // P3: In pre-scene (Phase None) under standalone cover, when an escalation act is eligible (standDownTrigger),
        // IsRouteBeat keeps cover.pair.leave eligible while world.filler is excluded with "scene-continuity"!
        var continuityFacts = new List<Fact>
        {
            EngineFact("cov-1", ConcealmentState.DyadCoverFactType, 1, ("a", Wife), ("b", Other), ("kind", "table"), ("scope", "facade"), ("zone", "sofa-back")),
            EngineFact("adv-post", AdvanceResponse.FactType, 2, ("a", Wife), ("b", Other), ("kind", AdvanceResponse.Formal), ("beat", "om.flirt"), ("verdict", AdvanceResponse.Accept), ("score", 0.5m)),
        };
        var continuityState = DramaFixtures.State(agents: cast, facts: continuityFacts, clockMinute: 200, stepIndex: 4);
        var continuityView = DramaFixtures.View(continuityState);
        var continuityScene = SceneSelectionContext.For(continuityFacts, cast, stepIndex: 4, DramaFixtures.PostEncounterPolicy());
        StoryletEntry[] pool = [coverLeave, ladderUnderCover, worldFiller];

        var p3Outcome = StoryletSelector.TrySelect(new SelectionRequest(
            pool,
            cast,
            IntentionCalculator.Compute(cast, pool, continuityView),
            continuityView,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            Array.Empty<BoundaryRuleEntry>(),
            Array.Empty<TendencyBundleEntry>(),
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            null,
            4,
            42UL,
            0,
            0,
            LocationsWithCover(),
            Scene: continuityScene,
            Affair: AffairPlacement.Ambient(cast, null, null, placement: DramaFixtures.PlacementPolicy()),
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy(),
            RoutePolicy: DramaFixtures.RoutePolicy()));

        var p3Route = p3Outcome.Report.Candidates.Single(c => c.StoryletId == "cover.pair.leave");
        var p3World = p3Outcome.Report.Candidates.Single(c => c.StoryletId == "world.filler");
        Assert.True(p3Route.Eligible, string.Join(",", p3Route.Failed));
        Assert.False(p3World.Eligible);
        Assert.Contains(StoryletSelector.SceneContinuityFailure, p3World.Failed);

        // P4: In Deferred and Rebuffed (ApproachOver), both cover.pair.take and brief.slip-away.talk (content:route)
        // are blocked with "phase:not-the-encounter"!
        var talkSlip = LoadStoryletEntry("brief.slip-away.talk");
        foreach (var overPhase in new[] { EncounterPhase.Deferred, EncounterPhase.Rebuffed })
        {
            var p4State = DramaFixtures.State(agents: cast, facts: [], clockMinute: 210, stepIndex: 3);
            var p4View = DramaFixtures.View(p4State);
            var p4Scene = new SceneSelectionContext(false, true, false) { Phase = overPhase };

            var p4Outcome = StoryletSelector.TrySelect(new SelectionRequest(
                [coverTake, talkSlip, worldFiller],
                cast,
                IntentionCalculator.Compute(cast, [coverTake, talkSlip, worldFiller], p4View),
                p4View,
                new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
                Array.Empty<BoundaryRuleEntry>(),
                Array.Empty<TendencyBundleEntry>(),
                DramaFixtures.Settings(),
                1m,
                new IntensityWindow(1, 5),
                DramaFixtures.ScenarioId,
                null,
                3,
                42UL,
                0,
                0,
                LocationsWithCover(),
                Scene: p4Scene,
                Affair: AffairPlacement.Ambient(cast, null, null, placement: DramaFixtures.PlacementPolicy()),
                AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy(),
                RoutePolicy: DramaFixtures.RoutePolicy()));

            var p4Cover = p4Outcome.Report.Candidates.Single(c => c.StoryletId == "cover.pair.take");
            var p4Talk = p4Outcome.Report.Candidates.Single(c => c.StoryletId == "brief.slip-away.talk");
            Assert.False(p4Cover.Eligible);
            Assert.Contains("phase:not-the-encounter", p4Cover.Failed);
            Assert.False(p4Talk.Eligible);
            Assert.Contains("phase:not-the-encounter", p4Talk.Failed);
        }
    }

    [Fact]
    public void RouteVarietyDamping_AppliesSinglePassHalfMultiplierAcrossCoverSlipAndPrivateRoomFamilies()
    {
        var privateRoom = DramaFixtures.MakeStorylet(
            "world.commit.a-private-room",
            initiatorRole: "wife",
            preconditions: "present(wife) and present(other)",
            interest: "40",
            tags: ["content:route", "content:relocation", "agenda:conceal"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            relocation: StoryletRelocations.PrivateRoom);
        var willingSlip = DramaFixtures.MakeStorylet(
            "brief.slip-away",
            initiatorRole: "wife",
            preconditions: "present(wife) and present(other)",
            interest: "40",
            tags: ["content:route", "content:relocation", "agenda:conceal", "theme:brief-disappearance"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            relocation: StoryletRelocations.PrivateIfNeeded);
        var coverTake = LoadStoryletEntry("cover.pair.take");
        var privateAct = DramaFixtures.MakeStorylet(
            "test.act.2a",
            initiatorRole: "wife",
            preconditions: "location(wife).privacy >= 50",
            interest: "20",
            tags: ["ladder", "agenda:intimacy"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '2a', scene: world.scene.number}, channel: 'Private')"]);

        StoryletEntry[] pool = [privateRoom, willingSlip, coverTake, privateAct];

        var baseline = RunReadySelection(pool, extraFacts: []);
        var basePrivateSalience = baseline.Report.Candidates.Single(c => c.StoryletId == "world.commit.a-private-room").Salience;
        var baseSlipSalience = baseline.Report.Candidates.Single(c => c.StoryletId == "brief.slip-away").Salience;
        var baseCoverSalience = baseline.Report.Candidates.Single(c => c.StoryletId == "cover.pair.take").Salience;
        Assert.True(basePrivateSalience > 0m);
        Assert.True(baseSlipSalience > 0m);
        Assert.True(baseCoverSalience > 0m);

        // 1. Latest family = private-room -> world.commit.a-private-room damped by 0.5x ONCE (not 0.5^4), slip & cover untouched!
        var enc1 = EncounterId.ForOpening(1, 1);
        var afterPrivate = RunReadySelection(pool, extraFacts:
        [
            EngineFact("open-1", SceneBoundary.OpenFactType, 1, ("a", Wife), ("b", Other), ("scene", 1m), (EncounterFrame.Args.Encounter, enc1.Value)),
            EngineFact("priv-1", "private-room-committed", 1, ("a", Wife), ("b", Other)),
            EngineFact("close-1", SceneBoundary.CloseFactType, 2, ("a", Wife), ("b", Other), ("scene", 1m), ("reason", SceneBoundary.SeparationReason), (EncounterFrame.Args.Encounter, enc1.Value)),
        ]);
        Assert.Equal(basePrivateSalience * 0.5m, afterPrivate.Report.Candidates.Single(c => c.StoryletId == "world.commit.a-private-room").Salience);
        Assert.Equal(baseSlipSalience, afterPrivate.Report.Candidates.Single(c => c.StoryletId == "brief.slip-away").Salience);
        Assert.Equal(baseCoverSalience, afterPrivate.Report.Candidates.Single(c => c.StoryletId == "cover.pair.take").Salience);

        // 2. Latest family = slip -> brief.slip-away damped by 0.5x ONCE, privateRoom & cover untouched!
        var afterSlip = RunReadySelection(pool, extraFacts:
        [
            EngineFact("open-1", SceneBoundary.OpenFactType, 1, ("a", Wife), ("b", Other), ("scene", 1m), (EncounterFrame.Args.Encounter, enc1.Value)),
            EngineFact("slip-1", SceneBoundary.RouteOpenerFactType, 1, ("a", Wife), ("b", Other), ("how", "slipped")),
            EngineFact("close-1", SceneBoundary.CloseFactType, 2, ("a", Wife), ("b", Other), ("scene", 1m), ("reason", SceneBoundary.SeparationReason), (EncounterFrame.Args.Encounter, enc1.Value)),
        ]);
        Assert.Equal(baseSlipSalience * 0.5m, afterSlip.Report.Candidates.Single(c => c.StoryletId == "brief.slip-away").Salience);
        Assert.Equal(basePrivateSalience, afterSlip.Report.Candidates.Single(c => c.StoryletId == "world.commit.a-private-room").Salience);

        // 3. Latest family = cover (after cover released with kind:'none') -> cover.pair.take damped by 0.5x ONCE!
        var afterCover = RunReadySelection(pool, extraFacts:
        [
            EngineFact("cov-on", ConcealmentState.DyadCoverFactType, 1, ("a", Wife), ("b", Other), ("kind", "table"), ("scope", "facade")),
            EngineFact("cov-off", ConcealmentState.DyadCoverFactType, 2, ("a", Wife), ("b", Other), ("kind", ConcealmentState.NoCover)),
        ]);
        Assert.Equal(baseCoverSalience * 0.5m, afterCover.Report.Candidates.Single(c => c.StoryletId == "cover.pair.take").Salience);
    }

    [Fact]
    public void WatcherTrail_RemainsEligibleInEncounter2_AfterEncounter1ReturnedComposed()
    {
        var expr = CelParser.Parse(LoadStoryletPayload("conceal.watcher.trail").Preconditions);
        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["husband"] = Husband,
            ["wife"] = Wife,
            ["other"] = Other,
        };

        var celState = new FakeCelState();
        celState.AddAgent(Husband);
        celState.AddAgent(Wife);
        celState.AddAgent(Other);
        celState.SetPresence(Husband, "living-room");
        celState.SetPresence(Wife, "garden");
        celState.SetPresence(Other, "garden");
        celState.SetAgentDimension(Husband, "disposition.voyeurism", 50m);
        celState.SetAgentDimension(Husband, "disposition.attentiveness", 30m);

        // Encounter 1: slipped-away {how: 'slipped'} at step 5 -> watcher trail IS eligible!
        celState.AddFactAtStep("slipped-away", new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["a"] = Wife,
            ["b"] = Other,
            ["how"] = "slipped",
        }, 100, 5);
        celState.StepIndex = 6;
        Assert.Equal(true, CelEvaluator.Evaluate(expr, celState, bindings));

        // Encounter 1 ends: returned-composed at step 8 -> watcher trail becomes ineligible.
        celState.AddFactAtStep("returned-composed", new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["a"] = Wife,
            ["b"] = Other,
        }, 120, 8);
        celState.StepIndex = 9;
        Assert.Equal(false, CelEvaluator.Evaluate(expr, celState, bindings));

        // Encounter 2: second slipped-away {how: 'slipped'} at step 12 (while step-8 returned-composed stays in journal!)
        // -> beats_since(slipped-away) <= beats_since(returned-composed), so watcher trail IS ELIGIBLE AGAIN!
        celState.AddFactAtStep("slipped-away", new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["a"] = Wife,
            ["b"] = Other,
            ["how"] = "slipped",
        }, 150, 12);
        celState.StepIndex = 13;
        Assert.Equal(true, CelEvaluator.Evaluate(expr, celState, bindings));
    }

    private static SelectionOutcome RunReadySelection(StoryletEntry[] pool, IReadOnlyList<Fact> extraFacts)
    {
        var cast = WillingCast();
        var facts = new List<Fact>(extraFacts)
        {
            EngineFact("f-started", DisplayResponseState.AdvanceStartedFactType, 3,
                ("a", Other), ("b", Wife), ("kind", DisplayResponseState.Overture), ("beat", "om.flirt")),
        };
        for (var beat = 0; beat < 7; beat++)
        {
            facts.Add(EngineFact($"party-{beat}", "scene-beat", 4 + beat, ("code", "world.join-the-party")));
        }

        var state = DramaFixtures.State(
            agents: cast,
            dyads: [DramaFixtures.Dyad(Wife, Other, attraction: 80m)],
            facts: facts,
            clockMinute: 300,
            stepIndex: 15);
        var view = DramaFixtures.View(state);
        return StoryletSelector.TrySelect(new SelectionRequest(
            pool,
            cast,
            IntentionCalculator.Compute(cast, pool, view),
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            Array.Empty<BoundaryRuleEntry>(),
            Array.Empty<TendencyBundleEntry>(),
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            null,
            15,
            42UL,
            0,
            0,
            LocationsWithCover(),
            Scene: new SceneSelectionContext(false, true, false) { Phase = EncounterPhase.None },
            Affair: AffairPlacement.Ambient(cast, null, null, placement: DramaFixtures.PlacementPolicy()),
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy(),
            DirectorPolicy: DramaFixtures.DirectorPolicy(),
            RoutePolicy: DramaFixtures.RoutePolicy()));
    }

    private static IReadOnlyList<AgentRuntime> WillingCast()
        => DramaFixtures.DefaultAgents().Select(agent =>
        {
            if (string.Equals(agent.Role, DramaRoles.Wife, StringComparison.Ordinal))
            {
                var dims = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal)
                {
                    ["affect.arousal"] = 80m,
                    ["affect.venturesome"] = 75m,
                    ["sex.libido"] = 80m,
                    ["disposition.receptivity"] = 75m,
                    ["disposition.boundaryFirmness"] = 10m,
                    ["disposition.conscience"] = 10m,
                };
                return agent with { Dims = dims };
            }
            if (string.Equals(agent.Role, DramaRoles.Other, StringComparison.Ordinal))
            {
                var dims = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal)
                {
                    ["affect.arousal"] = 80m,
                    ["sex.libido"] = 80m,
                    ["drive.pursuit"] = 80m,
                    ["disposition.assertiveness"] = 75m,
                    ["disposition.boundaryFirmness"] = 10m,
                    ["disposition.conscience"] = 10m,
                };
                return agent with { Dims = dims };
            }
            return agent;
        }).ToList();

    private static IReadOnlyList<LocationDefinition> LocationsWithCover()
        => DramaFixtures.Locations().Select(loc =>
            string.Equals(loc.Id, "living-room", StringComparison.Ordinal)
                ? loc with
                {
                    CoverZones =
                    [
                        new CoverZone(
                            "sofa-back",
                            "behind the high-backed sofa",
                            "table",
                            "waist",
                            "opaque",
                            "fixed",
                            ["lap", "lower-body"],
                            "behind",
                            MaxCoveredParticipants: 2,
                            DiscoverRisk: 0.15m),
                    ],
                    Vantages =
                    [
                        new Vantage("hearth", "the hearth couch", "seat", "seated", [DramaRoles.Husband], "the room", "west wall"),
                        new Vantage("sofa-side", "behind the high-backed sofa", "standing", "standing", [DramaRoles.Wife, DramaRoles.Other], "the room", "behind"),
                    ],
                    Sightlines =
                    [
                        new Sightline("hearth->sofa-back", "hearth", "sofa-back", ["sofa-back"], "blocked", "sofa blocks direct view"),
                    ],
                }
                : loc).ToList();

    private static IReadOnlyList<AgentRuntime> LowWillingnessCast()
        => DramaFixtures.DefaultAgents().Select(agent =>
        {
            if (string.Equals(agent.Role, DramaRoles.Wife, StringComparison.Ordinal))
            {
                var dims = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal)
                {
                    ["affect.arousal"] = 50m,
                    ["affect.tension"] = 40m,
                    ["affect.venturesome"] = 35m,
                    ["sex.libido"] = 30m,
                    ["disposition.receptivity"] = 5m,
                    ["disposition.boundaryFirmness"] = 95m,
                    ["disposition.conscience"] = 95m,
                };
                return agent with
                {
                    Dims = dims,
                    Limits = [new Limit("agenda:intimacy", true)],
                };
            }
            return agent;
        }).ToList();

    private static Fact EngineFact(string id, string factTypeId, int stepIndex, params (string Key, object Value)[] args)
        => DramaFixtures.MakeFact(id, factTypeId, 100 + stepIndex, args) with { StepIndex = stepIndex };

    private static Storylet LoadStoryletPayload(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), PackRoot, CatalogKinds.Storylet, $"{id}.md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }

    private static StoryletEntry LoadStoryletEntry(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), PackRoot, CatalogKinds.Storylet, $"{id}.md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        var payload = Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
        return new StoryletEntry(entry.EntryId, 1, payload);
    }
}
