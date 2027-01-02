using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

public sealed class NonFinishEncounterEndTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";
    private const string PackRoot = "content/drama";

    [Fact]
    public void C52586d4_WarmUpBudgetSpentWithEligibleWarmUpAct_ReservesAuthoredWithoutFinish_ClosesAndSkipsPostEncounter()
    {
        var withoutFinish = LoadStoryletEntry("encounter.end.without-finish");
        var stepBack = LoadStoryletEntry("encounter.end.step-back");
        var warmUpAct = DramaFixtures.MakeStorylet(
            "act.kiss.test",
            initiatorRole: "wife",
            preconditions: "true",
            interest: "60",
            tags: ["ladder", "agenda:intimacy"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '1c', scene: world.scene.number}, channel: 'Private')"]);
        var blockedFinish = DramaFixtures.MakeStorylet(
            "finish.manual.him.test",
            initiatorRole: "wife",
            preconditions: "false",
            interest: "80",
            tags: ["ladder", "finish", "agenda:intimacy"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('finish', {a: other, b: wife, place: 'On Stomach', act: 'manual', scene: world.scene.number}, channel: 'Private')"]);

        var encId = EncounterId.ForOpening(1, 1);
        var privateFrame = EncounterFrameResolver.Resolve(
            DramaFixtures.BudgetPolicyTable(),
            ActSituationKind.Private,
            encounterNumber: 1,
            sceneNumber: 1,
            openSceneLocationId: DramaFixtures.Garden,
            currentLocationId: DramaFixtures.Garden).Routed(DramaFixtures.Garden, 1) with
        {
            EncounterId = encId,
            MaterialChangeSeq = 0,
            Axes = new EncounterAxes(
                EncounterSetting.Private,
                EncounterExposure.None,
                EncounterHusbandRole.Absent,
                EncounterTime.Long,
                EncounterOrigin.Planned,
                EncounterOtherManBand.One),
            MaterialContext = $"{DramaFixtures.Garden}|{Wife};{Other}",
            FinishPolicy = EncounterFinishPolicy.AllActiveMenMustFinish,
            AllowPartialDepartureContinuation = false,
            Disposition = EncounterDisposition.Active,
        };
        var openFacts = new List<Fact>
        {
            EngineFact("slip-1", SceneBoundary.RouteOpenerFactType, 1, ("a", Wife), ("b", Other), ("how", "slipped")),
            EngineFact("open-1", SceneBoundary.OpenFactType, 1, ("a", Wife), ("b", Other), ("participants", $"{Wife};{Other}"), ("scene", 1m), (EncounterFrame.Args.Encounter, encId.Value)),
            EncounterFrame.ToFact("frame-1", privateFrame, 1m, "Engine", 101, 1),
        };
        var moves = new[]
        {
            new FinishMove("finish-locations", "On Her", ["manual"], "nothing", 1, false, "Leads", null, null),
        };

        var request = Request(
            [withoutFinish, stepBack, warmUpAct, blockedFinish],
            actsLanded: 5,
            actBudget: 5,
            finishPending: true,
            openActCode: "1c",
            facts: openFacts,
            frame: privateFrame,
            finishMoves: moves);

        var outcome = StoryletSelector.TrySelect(request);
        Assert.NotNull(outcome.Result);
        Assert.Equal("encounter.end.without-finish", outcome.Result!.Storylet.Id);

        var warmUpRow = outcome.Report.Candidates.Single(c => c.StoryletId == "act.kiss.test");
        Assert.False(warmUpRow.Eligible);
        Assert.Contains(StoryletSelector.NonFinishEndFailure, warmUpRow.Failed);

        // Apply SceneBoundary with EndsEncounter: true -> closes scene as 'declared', clears SlipIsLive, keeps PostEncounter inactive!
        var agents = new Dictionary<string, AgentRuntime>(StringComparer.Ordinal)
        {
            [Wife] = DramaFixtures.Agent(Wife, "wife", location: DramaFixtures.Garden),
            [Other] = DramaFixtures.Agent(Other, "other", location: DramaFixtures.Garden),
            [Husband] = DramaFixtures.Agent(Husband, "husband", location: DramaFixtures.LivingRoom),
        };
        var nextId = 0;
        var closeTransition = SceneBoundary.Apply(new SceneBoundaryRequest(
            openFacts,
            [],
            new Dictionary<string, string?> { [Wife] = DramaFixtures.Garden, [Other] = DramaFixtures.Garden, [Husband] = DramaFixtures.LivingRoom },
            [],
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["wife"] = Wife, ["other"] = Other },
            null,
            null,
            EndsEncounter: false,
            StepIndex: 6,
            ClockMinute: 200,
            NextFactId: () => $"close-{++nextId}",
            SceneLocationId: DramaFixtures.Garden,
            Storylet: withoutFinish,
            EncounterId: encId,
            AgentRuntimes: agents,
            MaxOtherMen: 1));

        var closeFact = Assert.Single(closeTransition.NewFacts, f => f.FactTypeId == SceneBoundary.CloseFactType);
        Assert.Equal(SceneBoundary.DeclaredReason, closeFact.Args["reason"]);

        var postCloseFacts = openFacts.Concat(closeTransition.StepFacts).Concat(closeTransition.NewFacts).ToList();
        Assert.False(ActSituationDerivation.SlipIsLive(postCloseFacts, Wife));
        var postEncounter = PostEncounterState.Of(postCloseFacts, agents.Values.ToList(), 6, DramaFixtures.PostEncounterPolicy());
        Assert.False(postEncounter?.Active == true);
    }

    [Fact]
    public void S3018b7e7_ZeroActOpenEncounter_ReservesAuthoredStepBack()
    {
        var stepBack = LoadStoryletEntry("encounter.end.step-back");
        var withoutFinish = LoadStoryletEntry("encounter.end.without-finish");
        var ordinary = DramaFixtures.MakeStorylet(
            "wife.socialize",
            tags: ["agenda:attention-seeking"],
            roles: [DramaFixtures.Role("wife")]);

        var encId = EncounterId.ForOpening(1, 1);
        var openFacts = new List<Fact>
        {
            EngineFact("open-1", SceneBoundary.OpenFactType, 1, ("a", Wife), ("b", Other), ("scene", 1m), (EncounterFrame.Args.Encounter, encId.Value)),
        };

        var request = Request([stepBack, withoutFinish, ordinary], actsLanded: 0, facts: openFacts);
        var outcome = StoryletSelector.TrySelect(request);

        Assert.NotNull(outcome.Result);
        Assert.Equal("encounter.end.step-back", outcome.Result!.Storylet.Id);
        Assert.Contains(
            StoryletSelector.NonFinishEndFailure,
            outcome.Report.Candidates.Single(c => c.StoryletId == "wife.socialize").Failed);
    }

    [Fact]
    public void HealthyOpenEncounter_ExcludesNonFinishEnds_WhenActOrS2HusbandSeamOwnsTheBeat()
    {
        var stepBack = LoadStoryletEntry("encounter.end.step-back");
        var withoutFinish = LoadStoryletEntry("encounter.end.without-finish");
        var eligibleAct = DramaFixtures.MakeStorylet(
            "act.kiss.test",
            initiatorRole: "wife",
            preconditions: "true",
            interest: "45",
            tags: ["ladder", "agenda:intimacy"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '1c', scene: world.scene.number}, channel: 'Private')"]);

        var encId = EncounterId.ForOpening(1, 1);
        var openFacts = new List<Fact>
        {
            EngineFact("open-1", SceneBoundary.OpenFactType, 1, ("a", Wife), ("b", Other), ("scene", 1m), (EncounterFrame.Args.Encounter, encId.Value)),
        };

        // Case A: eligible ladder act at ActsLanded == 0, FinishPending == false -> act wins, non-finish ends excluded!
        var withAct = StoryletSelector.TrySelect(Request([stepBack, withoutFinish, eligibleAct], actsLanded: 0, facts: openFacts));
        Assert.NotNull(withAct.Result);
        Assert.Equal("act.kiss.test", withAct.Result!.Storylet.Id);
        Assert.False(withAct.Report.Candidates.Single(c => c.StoryletId == "encounter.end.step-back").Eligible);
        Assert.False(withAct.Report.Candidates.Single(c => c.StoryletId == "encounter.end.without-finish").Eligible);

        // Case B: S2 husband seam move owns beat 1 (0 ladder acts eligible, co-located husband seam beat eligible) -> seam beat is NOT wiped!
        var husbandSeamBeat = DramaFixtures.MakeStorylet(
            "facilitate.give-the-room",
            initiatorRole: "husband",
            intentionPredicate: "agent(husband).need.attention >= 0",
            intentionStrength: "agent(husband).need.attention",
            preconditions: "true",
            interest: "50",
            tags: ["content:facilitate", "agenda:watchful"],
            roles: [DramaFixtures.Role("husband")]);
        var baseHusband = DramaFixtures.Agent(Husband, "husband", location: DramaFixtures.LivingRoom);
        var husbandDims = new SortedDictionary<string, decimal>(baseHusband.Dims, StringComparer.Ordinal)
        {
            ["need.attention"] = 50m,
            ["disposition.voyeurism"] = 70m,
            ["disposition.compersion"] = 80m,
        };
        var coLocatedAgents = new[]
        {
            DramaFixtures.Agent(Wife, "wife", location: DramaFixtures.LivingRoom),
            DramaFixtures.Agent(Other, "other", location: DramaFixtures.LivingRoom),
            baseHusband with { Dims = husbandDims },
        };
        var seamState = DramaFixtures.State(agents: coLocatedAgents, facts: openFacts);
        var seamView = DramaFixtures.View(seamState);
        var seamScene = new SceneSelectionContext(true, true, false)
        {
            Encounter = new EncounterIdentity(1, true, 1),
            EncounterId = encId,
            ActKind = "facade",
            ActBudget = 3,
            ActFinishAllowed = true,
            ActsLanded = 0,
            OtherAgentId = Other,
        };
        var seamOutcome = StoryletSelector.TrySelect(new SelectionRequest(
            [stepBack, withoutFinish, husbandSeamBeat],
            coLocatedAgents,
            IntentionCalculator.Compute(coLocatedAgents, [stepBack, withoutFinish, husbandSeamBeat], seamView),
            seamView,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            [],
            [],
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            null,
            2,
            42UL,
            0,
            0,
            DramaFixtures.Locations(),
            Scene: seamScene,
            RoutePolicy: DramaFixtures.RoutePolicy(),
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy(),
            FinishPolicy: DramaFixtures.FinishPolicy()));

        Assert.NotNull(seamOutcome.Result);
        Assert.Equal("facilitate.give-the-room", seamOutcome.Result!.Storylet.Id);
        Assert.False(seamOutcome.Report.Candidates.Single(c => c.StoryletId == "encounter.end.step-back").Eligible);
    }

    [Fact]
    public void BugShapeWithoutExit_OrWhenDisabled_StillThrowsDrmaInvariant()
    {
        var ordinary = DramaFixtures.MakeStorylet(
            "wife.socialize",
            tags: ["agenda:attention-seeking"],
            roles: [DramaFixtures.Role("wife")]);

        var error = Assert.Throws<DramaConfigurationException>(
            () => StoryletSelector.TrySelect(Request([ordinary], actsLanded: 0)));
        Assert.Equal("DRAMA-SEL-002", error.Code);

        var stepBack = LoadStoryletEntry("encounter.end.step-back");
        var encId = EncounterId.ForOpening(1, 1);
        var openFacts = new List<Fact>
        {
            EngineFact("open-1", SceneBoundary.OpenFactType, 1, ("a", Wife), ("b", Other), ("scene", 1m), (EncounterFrame.Args.Encounter, encId.Value)),
        };
        var disabledPolicy = DramaFixtures.RoutePolicy() with { NonFinishEndEnabled = false };
        var disabledReq = Request([stepBack, ordinary], actsLanded: 0, facts: openFacts) with { RoutePolicy = disabledPolicy };
        var disabledError = Assert.Throws<DramaConfigurationException>(
            () => StoryletSelector.TrySelect(disabledReq));
        Assert.Equal("DRAMA-SEL-002", disabledError.Code);
    }

    [Fact]
    public void MultiEncounterWatcherReturn_WorksAfterTerminalEncounter1_ThenNonFinishEncounter2_AndNeverMidOpenEncounter()
    {
        var returnExpr = CelParser.Parse(LoadStoryletPayload("conceal.watcher.return").Preconditions);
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
        celState.SetPresence(Husband, DramaFixtures.Kitchen);
        celState.SetPresence(Wife, DramaFixtures.Garden);
        celState.SetPresence(Other, DramaFixtures.Garden);
        celState.SetAgentDimension(Husband, "affect.tension", 40m);

        var enc1 = EncounterId.ForOpening(2, 1);
        var facts = new List<Fact>
        {
            EngineFact("seen-1", "seen", 1, ("observer", Wife), ("target", Husband), ("loc", DramaFixtures.LivingRoom)),
            EngineFact("open-1", SceneBoundary.OpenFactType, 2, ("a", Wife), ("b", Other), ("scene", 1m), (EncounterFrame.Args.Encounter, enc1.Value)),
            EngineFact("conc-1", "concealed", 3, ("agent", Husband), ("cover", "bunkie-window")),
            EngineFact("fin-1", SceneBoundary.FinishFactType, 5, ("a", Other), ("b", Wife), ("place", "Inside"), ("act", "penetrative"), ("scene", 1m), (EncounterFrame.Args.Encounter, enc1.Value)),
            EngineFact("close-1", SceneBoundary.CloseFactType, 5, ("a", Wife), ("b", Other), ("scene", 1m), ("reason", SceneBoundary.SatietyReason), (EncounterFrame.Args.Encounter, enc1.Value)),
            EngineFact("res-1", "finish-resolved", 6, ("a", Wife), ("b", Other)),
            EngineFact("wret-1", WatcherReturn.WatcherReturnedFactType, 7, ("a", Husband)),
            EngineFact("conc-off-1", "concealed", 7, ("agent", Husband), ("cover", ConcealmentState.NoCover)),
        };

        foreach (var f in facts)
        {
            celState.AddFactAtStep(f.FactTypeId, new SortedDictionary<string, object>(f.Args, StringComparer.Ordinal), f.ClockMinute, f.StepIndex);
        }
        celState.StepIndex = 8;
        Assert.False(WatcherReturn.AwaitingReturn(facts, Husband, Wife, 8));
        Assert.Equal(false, CelEvaluator.Evaluate(returnExpr, celState, bindings));

        // Encounter 2 opens at step 10 and Husband conceals at step 11 -> WHILE OPEN, watcher return MUST stay false!
        var enc2 = EncounterId.ForOpening(10, 2);
        var open2 = EngineFact("open-2", SceneBoundary.OpenFactType, 10, ("a", Wife), ("b", Other), ("scene", 2m), (EncounterFrame.Args.Encounter, enc2.Value));
        var conc2 = EngineFact("conc-2", "concealed", 11, ("agent", Husband), ("cover", "bunkie-window"));
        facts.Add(open2);
        facts.Add(conc2);
        celState.AddFactAtStep(open2.FactTypeId, new SortedDictionary<string, object>(open2.Args, StringComparer.Ordinal), open2.ClockMinute, open2.StepIndex);
        celState.AddFactAtStep(conc2.FactTypeId, new SortedDictionary<string, object>(conc2.Args, StringComparer.Ordinal), conc2.ClockMinute, conc2.StepIndex);
        celState.StepIndex = 12;

        Assert.False(WatcherReturn.AwaitingReturn(facts, Husband, Wife, 12));
        Assert.Equal(false, CelEvaluator.Evaluate(returnExpr, celState, bindings));

        // Encounter 2 closes WITHOUT finish at step 14 -> BOTH AwaitingReturn AND conceal.watcher.return CEL become TRUE!
        var close2 = EngineFact("close-2", SceneBoundary.CloseFactType, 14, ("a", Wife), ("b", Other), ("scene", 2m), ("reason", SceneBoundary.DeclaredReason), (EncounterFrame.Args.Encounter, enc2.Value));
        facts.Add(close2);
        celState.AddFactAtStep(close2.FactTypeId, new SortedDictionary<string, object>(close2.Args, StringComparer.Ordinal), close2.ClockMinute, close2.StepIndex);
        celState.StepIndex = 15;

        Assert.True(WatcherReturn.AwaitingReturn(facts, Husband, Wife, 15));
        Assert.Equal(true, CelEvaluator.Evaluate(returnExpr, celState, bindings));

        var agents = new[]
        {
            DramaFixtures.Agent(Wife, "wife", location: DramaFixtures.Garden),
            DramaFixtures.Agent(Other, "other", location: DramaFixtures.Garden),
            DramaFixtures.Agent(Husband, "husband", location: DramaFixtures.Kitchen),
        };
        var sceneCtx = SceneSelectionContext.For(facts, agents, stepIndex: 15, DramaFixtures.PostEncounterPolicy());
        Assert.NotNull(sceneCtx);
        Assert.True(sceneCtx!.WatcherReturnPending);
        Assert.Equal(EncounterPhase.Resolved, sceneCtx.Phase);

        // Once watcher-returned commits at step 15, AwaitingReturn and CEL both clear!
        var wret2 = EngineFact("wret-2", WatcherReturn.WatcherReturnedFactType, 15, ("a", Husband));
        facts.Add(wret2);
        celState.AddFactAtStep(wret2.FactTypeId, new SortedDictionary<string, object>(wret2.Args, StringComparer.Ordinal), wret2.ClockMinute, wret2.StepIndex);
        celState.StepIndex = 16;
        Assert.False(WatcherReturn.AwaitingReturn(facts, Husband, Wife, 16));
        Assert.Equal(false, CelEvaluator.Evaluate(returnExpr, celState, bindings));
    }

    private static SelectionRequest Request(
        IReadOnlyList<StoryletEntry> storylets,
        int actsLanded,
        int actBudget = 3,
        bool finishPending = false,
        string? openActCode = null,
        IReadOnlyList<Fact>? facts = null,
        EncounterFrame? frame = null,
        IReadOnlyList<FinishMove>? finishMoves = null)
    {
        var agents = new[]
        {
            DramaFixtures.Agent(Wife, "wife", location: DramaFixtures.Garden),
            DramaFixtures.Agent(Other, "other", location: DramaFixtures.Garden),
            DramaFixtures.Agent(Husband, "husband", location: DramaFixtures.LivingRoom),
        };
        var state = DramaFixtures.State(agents: agents, facts: facts ?? []);
        var view = DramaFixtures.View(state);
        var scene = new SceneSelectionContext(
            IsOpen: true,
            PairTogether: true,
            GapActive: false)
        {
            Encounter = new EncounterIdentity(1, true, 1),
            EncounterId = EncounterId.ForOpening(1, 1),
            ActKind = "private",
            ActBudget = actBudget,
            ActFinishAllowed = true,
            ActsLanded = actsLanded,
            FinishPending = finishPending,
            OpenActCode = openActCode,
            OtherAgentId = Other,
            Frame = frame,
        };
        return new SelectionRequest(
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
            5,
            42UL,
            0,
            0,
            DramaFixtures.Locations(),
            Scene: scene,
            FinishMoves: finishMoves ?? [],
            RoutePolicy: DramaFixtures.RoutePolicy(),
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy(),
            FinishPolicy: DramaFixtures.FinishPolicy());
    }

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
