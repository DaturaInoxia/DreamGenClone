using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-621 Slice 3/4: the committed-state seam classifier, the S2 invariant exemption, the follow cue gate and the
/// oblivious interrupt event reservation.
/// </summary>
public sealed class EncounterSeamTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";

    [Fact]
    public void AnOpenEncounterWithNoAct_IsS2_UntilAhusbandMoveHasLanded()
    {
        var state = State(stepIndex: 2);
        var scene = S2Scene();
        var request = Request([], state, scene);

        Assert.Equal(EncounterSeamKind.S2EncounterOpen, EncounterSeam.Of(state, request));

        var moved = state with
        {
            Facts = [.. state.Facts, DramaFixtures.MakeFact("moved", "facilitated", args:
                [("a", (object)Husband), ("b", (object)"wife"), ("what", (object)"give-the-room"), ("mode", (object)"arranged")])],
        };
        Assert.Equal(EncounterSeamKind.None, EncounterSeam.Of(moved, Request([], moved, scene)));
    }

    [Fact]
    public void AConcealedHusband_IsNotASeamActor()
    {
        var state = State(stepIndex: 2);
        state = state with
        {
            Facts = [.. state.Facts, DramaFixtures.MakeFact("hidden", "concealed", args:
                [("agent", (object)Husband), ("cover", (object)"dark")])],
        };

        Assert.Equal(EncounterSeamKind.None, EncounterSeam.Of(state, Request([], state, S2Scene())));
    }

    [Fact]
    public void AFinishPendingBeat_IsNotAnS2Seam()
    {
        var state = State(stepIndex: 2);
        var scene = S2Scene() with { FinishPending = true };

        Assert.Equal(EncounterSeamKind.None, EncounterSeam.Of(state, Request([], state, scene)));
    }

    [Fact]
    public void AnS2HusbandMove_IsEligibleAndNeverThrowsDramaSel002()
    {
        var state = State(stepIndex: 2);
        var storylets = new List<StoryletEntry>
        {
            DramaFixtures.MakeStorylet(
                "facilitate.test-seam",
                initiatorRole: "husband",
                intentionPredicate: "agent(husband).need.attention >= 0",
                intentionStrength: "agent(husband).need.attention",
                tags: ["content:facilitate", "agenda:watchful"],
                roles: [DramaFixtures.Role("husband")],
                preconditions: "true",
                interest: "40"),
            DramaFixtures.MakeStorylet(
                "act.test-seam",
                tags: ["ladder", "agenda:pursue"],
                roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
                preconditions: "true",
                interest: "10",
                effects: ["fact('intimacy-step', {a: wife, b: other, code: '1g', scene: world.scene.number})"],
                contract: new StoryletContract([], [], "stop after the act", [])),
        };

        var outcome = StoryletSelector.TrySelect(Request(storylets, state, S2Scene()));

        Assert.NotNull(outcome.Result);
        var seam = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "facilitate.test-seam");
        Assert.True(seam.Eligible, string.Join(",", seam.Failed));
        Assert.DoesNotContain("encounter:the-open-act-owns-the-beat", seam.Failed);
    }

    [Fact]
    public void AnS3HusbandMove_IsEligibleAndNeverThrowsDramaSel002()
    {
        // D-621 R2-03: after a fresh perceived departure the pair's encounter is still open at S3; the husband's seam
        // move is the remaining eligible beat. The guard must recognize it (as it already does at S2) and not throw.
        var state = State(stepIndex: 2) with
        {
            Facts =
            [
                .. State(stepIndex: 2).Facts,
                DramaFixtures.MakeFact(
                    "departure",
                    "observed-interaction",
                    args:
                    [
                        ("a", (object)Husband),
                        ("b", (object)Wife),
                        ("c", (object)Other),
                        ("kind", (object)"departure"),
                        ("loc", (object)DramaFixtures.LivingRoom),
                    ]),
            ],
        };
        var storylets = new List<StoryletEntry>
        {
            DramaFixtures.MakeStorylet(
                "facilitate.test-s3-seam",
                initiatorRole: "husband",
                intentionPredicate: "agent(husband).need.attention >= 0",
                intentionStrength: "agent(husband).need.attention",
                tags: ["content:facilitate", "agenda:watchful"],
                roles: [DramaFixtures.Role("husband")],
                preconditions: "true",
                interest: "40"),
        };
        var scene = S2Scene() with { ActsLanded = 1, OpenActCode = "8f" };
        var request = Request(storylets, state, scene);

        Assert.Equal(EncounterSeamKind.S3Departure, EncounterSeam.Of(state, request));

        var outcome = StoryletSelector.TrySelect(request);

        Assert.Equal("facilitate.test-s3-seam", outcome.Result?.Storylet.Id);
        var seam = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "facilitate.test-s3-seam");
        Assert.True(seam.Eligible, string.Join(",", seam.Failed));
        Assert.DoesNotContain("encounter:the-open-act-owns-the-beat", seam.Failed);
    }

    [Fact]
    public void AnUnknownDestinationDeparture_OpensTheS3SearchWindow_ForANonWatcher()
    {
        // F16 (session f16be111 step 11): the witness heard the pair leave (departure cue loc=unknown). D-621m opens the
        // S3 window so the husband's SEARCH can compete with the pair's act instead of being zeroed by open-act
        // ownership. D-621n (same operator ruling) grounds the follow/trail on the same cue for a disposed voyeur; this
        // fixture uses a husband below the follow/trail motive gates so the search path is the one exercised.
        var agents = Agents(husbandLocation: DramaFixtures.Kitchen, voyeurism: 10m);
        var state = DramaFixtures.State(
            agents: agents,
            facts:
            [
                DramaFixtures.MakeFact("open", "scene-open", args:
                    [("a", (object)Wife), ("b", (object)Other), ("scene", (object)1m)]),
                DramaFixtures.MakeFact("act", "intimacy-step", args:
                    [("a", (object)Wife), ("b", (object)Other), ("code", (object)"8f"), ("scene", (object)1m)]),
                DramaFixtures.MakeFact("departure-unknown", "observed-interaction", args:
                    [("a", (object)Husband), ("b", (object)Wife), ("c", (object)Other), ("kind", (object)"departure"),
                     ("loc", (object)"unknown")]),
            ],
            stepIndex: 2);
        var follow = Load("conceal.watcher.follow");
        var search = DramaFixtures.MakeStorylet(
            "husband.test-search",
            initiatorRole: "husband",
            intentionPredicate: "agent(husband).need.attention >= 0",
            intentionStrength: "agent(husband).need.attention",
            tags: ["agenda:watchful"],
            roles: [DramaFixtures.Role("husband")],
            preconditions: "true",
            interest: "40");
        var act = DramaFixtures.MakeStorylet(
            "act.test-open",
            tags: ["ladder", "agenda:pursue"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            preconditions: "true",
            interest: "40",
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '8g', scene: world.scene.number})"],
            contract: new StoryletContract([], [], "stop after the act", []));
        var scene = S2Scene() with { ActsLanded = 1, OpenActCode = "8f" };
        var request = Request([follow, search, act], state, scene);

        Assert.Equal(EncounterSeamKind.S3Departure, EncounterSeam.Of(state, request));

        var outcome = StoryletSelector.TrySelect(request);
        var followRow = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "conceal.watcher.follow");
        Assert.False(followRow.Eligible);
        Assert.Contains("preconditions", followRow.Failed);
        Assert.DoesNotContain(StoryletSelector.WatcherFollowCueFailure, followRow.Failed);
        var searchRow = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "husband.test-search");
        Assert.True(searchRow.Eligible, string.Join(",", searchRow.Failed));
        Assert.DoesNotContain("encounter:the-open-act-owns-the-beat", searchRow.Failed);

        // The director race must then PROPOSE the husband's search instead of leaving the pair's act to play alone.
        var setup = DramaFixtures.Setup() with
        {
            Cast = agents
                .Select(agent => new CastMember(
                    agent.AgentId,
                    agent.DisplayName,
                    "char.test",
                    agent.Role,
                    CastControl.Engine,
                    true,
                    []))
                .ToList(),
        };
        var plan = DramaStepPlanner.PlanStep(new DramaStepPlanningInput(
            request,
            [follow, search, act],
            setup,
            AgentDirected: true,
            DirectorPolicy: DramaFixtures.DirectorPolicy()));

        Assert.Equal("husband.test-search", plan.Selection.Result?.Storylet.Id);
        Assert.Equal(Husband, plan.Selection.Result?.AgentDirection?.ChosenAgentId);
    }

    [Fact]
    public void ANonConcealedFollowWithoutAPerceivedDepartureCue_IsIneligible()
    {
        var agents = Agents(husbandLocation: "hallway", voyeurism: 60m);
        var state = DramaFixtures.State(
            agents: agents,
            facts:
            [
                DramaFixtures.MakeFact("open", "scene-open", args:
                    [("a", (object)Wife), ("b", (object)Other), ("scene", (object)1m)]),
                DramaFixtures.MakeFact("act", "intimacy-step", args:
                    [("a", (object)Wife), ("b", (object)Other), ("code", (object)"8f"), ("scene", (object)1m)]),
            ],
            stepIndex: 13);
        var follow = Load("conceal.watcher.follow");
        var outcome = StoryletSelector.TrySelect(Request([follow], state, S2Scene() with
        {
            IsOpen = true,
            PairTogether = false,
            ActsLanded = 1,
            OpenActCode = "8f",
            FinishPending = false,
        }));

        var row = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "conceal.watcher.follow");
        Assert.False(row.Eligible);
        Assert.Contains("preconditions", row.Failed);
    }

    [Fact]
    public void AnUnperceivedSlip_ExcludesTheTrailFromTheOrdinaryProposalPool()
    {
        // D-621 R2-05: the non-concealed trail is grounded on the perceived departure/overheard cue, not on a
        // slipped-away the husband never perceived. The exclusion must run even when the one-shot cue is not pending.
        var slip = DramaFixtures.MakeFact(
            "slip",
            "slipped-away",
            args: [("a", (object)Wife), ("b", (object)Other), ("how", (object)"slipped")]);
        var state = TrailState(stepIndex: 2, slip);
        var storylets = new List<StoryletEntry>
        {
            Load("conceal.watcher.trail"),
            DramaFixtures.MakeStorylet(
                "party.test",
                tags: ["agenda:socialize"],
                roles: [DramaFixtures.Role("wife")],
                preconditions: "true",
                interest: "20"),
        };

        var outcome = StoryletSelector.TrySelect(Request(
            storylets,
            state,
            new SceneSelectionContext(IsOpen: false, PairTogether: true, GapActive: false)));

        var trail = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "conceal.watcher.trail");
        Assert.False(trail.Eligible);
        Assert.Contains(StoryletSelector.WatcherFollowCueFailure, trail.Failed);
    }

    [Fact]
    public void ASecondEncounterPerceivedDeparture_AfterAReturn_KeepsTheTrailEligible()
    {
        // D-621 R2-05: Encounter 1's aftermath return releases the slip cue; an Encounter 2 perceived departure is a
        // fresh cue. The trail's return-freshness clause must accept the observed-interaction departure, not only a
        // post-return slipped-away.
        var aftermathReturn = DramaFixtures.MakeFact(
            "return",
            "aftermath",
            args: [("a", (object)Wife), ("kind", (object)"return")]);
        var departure = DramaFixtures.MakeFact(
            "departure",
            "observed-interaction",
            args:
            [
                ("a", (object)Husband),
                ("b", (object)Wife),
                ("c", (object)Other),
                ("kind", (object)"departure"),
                ("loc", (object)DramaFixtures.LivingRoom),
            ]) with { StepIndex = 2 };
        var state = TrailState(stepIndex: 3, aftermathReturn, departure);
        var storylets = new List<StoryletEntry>
        {
            Load("conceal.watcher.trail"),
            DramaFixtures.MakeStorylet(
                "party.test",
                tags: ["agenda:socialize"],
                roles: [DramaFixtures.Role("wife")],
                preconditions: "true",
                interest: "20"),
        };

        var outcome = StoryletSelector.TrySelect(Request(
            storylets,
            state,
            new SceneSelectionContext(IsOpen: false, PairTogether: true, GapActive: false)));

        var trail = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "conceal.watcher.trail");
        Assert.True(trail.Eligible, string.Join(",", trail.Failed));
        Assert.DoesNotContain(StoryletSelector.WatcherFollowCueFailure, trail.Failed);
    }

    [Fact]
    public void ANoWatchMarker_ExcludesTheWatcherAndWatchLanesForThatEncounter()
    {
        var state = State(stepIndex: 2) with
        {
            Facts =
            [
                .. State(stepIndex: 2).Facts,
                DramaFixtures.MakeFact("no-watch", "facilitated", args:
                    [("a", (object)Husband), ("b", (object)"wife"), ("what", (object)"give-the-room"), ("mode", (object)"no-watch")]),
            ],
        };
        var storylets = new List<StoryletEntry>
        {
            DramaFixtures.MakeStorylet(
                "watch.confront",
                initiatorRole: "husband",
                intentionPredicate: "agent(husband).need.attention >= 0",
                intentionStrength: "agent(husband).need.attention",
                tags: ["content:watch", "agenda:watchful"],
                roles: [DramaFixtures.Role("husband")],
                preconditions: "true",
                interest: "40"),
            DramaFixtures.MakeStorylet(
                "party.test",
                tags: ["agenda:socialize"],
                roles: [DramaFixtures.Role("wife")],
                preconditions: "true",
                interest: "20"),
        };

        var outcome = StoryletSelector.TrySelect(Request(
            storylets,
            state,
            new SceneSelectionContext(IsOpen: false, PairTogether: true, GapActive: false)));

        var watch = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "watch.confront");
        Assert.False(watch.Eligible);
        Assert.Contains(StoryletSelector.HusbandNoWatchFailure, watch.Failed);
    }

    [Fact]
    public void TheObliviousInterruptEvent_ReservesTheBeatAndDoesNotThrowDramaSel002()
    {
        var state = State(stepIndex: 2);
        var storylets = new List<StoryletEntry>
        {
            DramaFixtures.MakeStorylet(
                "husband.interrupt-unaware",
                initiatorRole: "husband",
                intentionPredicate: "agent(husband).need.attention >= 0",
                intentionStrength: "agent(husband).need.attention",
                tags: ["content:interrupt", "agenda:oblivious"],
                roles: [DramaFixtures.Role("husband"), DramaFixtures.Role("wife", order: 1)],
                preconditions: "true",
                interest: "5"),
            DramaFixtures.MakeStorylet(
                "act.test-interrupt",
                tags: ["ladder", "agenda:pursue"],
                roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
                preconditions: "true",
                interest: "40",
                effects: ["fact('intimacy-step', {a: wife, b: other, code: '1g', scene: world.scene.number})"]),
        };
        var policy = new HusbandInterruptSettings(
            BaseChance: 1m,
            WalkInChance: 0m,
            TrafficChance: 0m,
            EncounterRiskChance: 0m,
            ObliviousPerceptivenessCeiling: 50m);

        var outcome = StoryletSelector.TrySelect(Request(storylets, state, S2Scene(), policy));

        Assert.Equal("husband.interrupt-unaware", outcome.Result?.Storylet.Id);
        Assert.Contains(
            outcome.Result!.Draws,
            draw => string.Equals(draw.StreamName, StoryletSelector.HusbandInterruptStream, StringComparison.Ordinal));
        var act = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.test-interrupt");
        Assert.False(act.Eligible);
        Assert.Contains(StoryletSelector.InterruptReservedFailure, act.Failed);
    }

    [Fact]
    public void AnInterruptCandidateAboveTheAuthoredCeiling_CannotWalkIn()
    {
        var state = State(stepIndex: 2);
        var storylets = new List<StoryletEntry>
        {
            DramaFixtures.MakeStorylet(
                "husband.interrupt-unaware",
                initiatorRole: "husband",
                intentionPredicate: "agent(husband).need.attention >= 0",
                intentionStrength: "agent(husband).need.attention",
                tags: ["content:interrupt", "agenda:oblivious"],
                roles: [DramaFixtures.Role("husband"), DramaFixtures.Role("wife", order: 1)],
                preconditions: "true",
                interest: "5"),
            DramaFixtures.MakeStorylet(
                "act.test-interrupt",
                tags: ["ladder", "agenda:pursue"],
                roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
                preconditions: "true",
                interest: "40",
                effects: ["fact('intimacy-step', {a: wife, b: other, code: '1g', scene: world.scene.number})"]),
        };
        var policy = new HusbandInterruptSettings(1m, 0m, 0m, 0m, ObliviousPerceptivenessCeiling: 30m);

        var outcome = StoryletSelector.TrySelect(Request(storylets, state, S2Scene(), policy));

        Assert.Equal("act.test-interrupt", outcome.Result?.Storylet.Id);
        var interrupt = outcome.Report.Candidates.Single(candidate =>
            candidate.StoryletId == "husband.interrupt-unaware");
        Assert.False(interrupt.Eligible);
        Assert.Contains(StoryletSelector.InterruptReservedFailure, interrupt.Failed);
    }

    [Fact]
    public void ANoWatchMarker_SurvivesTheSceneOpen_AndClearsAtSceneClose()
    {
        var facts = new List<Fact>
        {
            DramaFixtures.MakeFact("no-watch", "facilitated", args:
                [("a", (object)Husband), ("mode", (object)"no-watch")]),
            DramaFixtures.MakeFact("open", "scene-open", args: [("a", (object)Wife), ("b", (object)Other)]),
        };

        Assert.True(EncounterSeam.HasNoWatchMarker(facts, Husband, 3));

        facts.Add(DramaFixtures.MakeFact("close", "scene-close", args: [("a", (object)Wife), ("b", (object)Other)]));
        Assert.False(EncounterSeam.HasNoWatchMarker(facts, Husband, 4));
    }

    private static DramaState State(int stepIndex)
        => DramaFixtures.State(
            agents: Agents(husbandLocation: DramaFixtures.LivingRoom, voyeurism: 70m),
            facts:
            [
                DramaFixtures.MakeFact("open", "scene-open", args:
                    [("a", (object)Wife), ("b", (object)Other), ("scene", (object)1m)]),
            ],
            stepIndex: stepIndex);

    /// <summary>D-621 R2-05: the pair together in the living room, the husband elsewhere with the watchdog disposition.</summary>
    private static DramaState TrailState(int stepIndex, params Fact[] facts)
    {
        var husband = DramaFixtures.Agent(Husband, "husband", location: DramaFixtures.Kitchen) with
        {
            Dims = WithDimension(
                WithDimension(DramaFixtures.Agent(Husband, "husband").Dims, "disposition.voyeurism", 40m),
                "disposition.attentiveness",
                40m),
        };
        return DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent(Wife, "wife", location: DramaFixtures.LivingRoom),
                DramaFixtures.Agent(Other, "other", location: DramaFixtures.LivingRoom),
                husband,
            ],
            facts: facts,
            stepIndex: stepIndex);
    }

    private static List<AgentRuntime> Agents(string husbandLocation, decimal voyeurism)
    {
        var husband = DramaFixtures.Agent(Husband, "husband", location: husbandLocation) with
        {
            Dims = WithDimension(
                WithDimension(DramaFixtures.Agent(Husband, "husband").Dims, "disposition.voyeurism", voyeurism),
                "disposition.compersion",
                80m),
        };
        return
        [
            DramaFixtures.Agent(Wife, "wife", location: DramaFixtures.LivingRoom),
            DramaFixtures.Agent(Other, "other", location: DramaFixtures.LivingRoom),
            husband,
        ];
    }

    private static SortedDictionary<string, decimal> WithDimension(
        SortedDictionary<string, decimal> dims,
        string path,
        decimal value)
    {
        var copy = new SortedDictionary<string, decimal>(dims, StringComparer.Ordinal)
        {
            [path] = value,
        };
        return copy;
    }

    private static SceneSelectionContext S2Scene() => new(IsOpen: true, PairTogether: true, GapActive: false)
    {
        Phase = EncounterPhase.Act,
        Encounter = new EncounterIdentity(1, true, 1),
        ActKind = "private",
        ActBudget = 2,
        ActsLanded = 0,
        ActFinishAllowed = true,
        FinishPending = false,
        OpenActCode = null,
    };

    private static SelectionRequest Request(
        IReadOnlyList<StoryletEntry> storylets,
        DramaState state,
        SceneSelectionContext scene,
        HusbandInterruptSettings? interrupt = null)
        => new(
            storylets,
            state.Agents.Values.ToList(),
            IntentionCalculator.Compute(state.Agents.Values.ToList(), storylets, DramaFixtures.View(state)),
            DramaFixtures.View(state),
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            [],
            [],
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            PickedStoryletId: null,
            StepIndex: state.StepIndex,
            SessionSeed: 42UL,
            SelectDrawIndex: 0,
            TiebreakDrawIndex: 0,
            DramaFixtures.Locations(),
            Scene: scene,
            Affair: new AffairContext(HasHusband: true, HusbandLocationId: DramaFixtures.LivingRoom),
            Setup: DramaFixtures.Setup(),
            HusbandInterruptPolicy: interrupt,
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy(),
            FinishPolicy: DramaFixtures.FinishPolicy(),
            AgentTiebreakDrawIndex: 0);

    private static StoryletEntry Load(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return new StoryletEntry(
            entry.EntryId,
            1,
            (Storylet)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
