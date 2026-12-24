using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Web.Application.RolePlay.Drama.Prompts;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Journal;

/// <summary>
/// D-527 Phase 5 Slice 5A: D-514 <see cref="BeliefEvidence"/> / <see cref="Belief.Evidence"/> tests, byte-identical
/// replay/hash tests, <see cref="BeliefWriter"/> concrete-evidence rendering tests, and DQ-11 restored
/// <see cref="ArcRecognizer"/> persistence &amp; replay tests.
/// </summary>
public sealed class BeliefEvidenceTests
{
    private const string StepPattern = "exists(fact('intimacy-step', {a: wife, b: other, code: '2b'}))";
    private const string ConcludedPattern = "exists(fact('concluded', {a: wife, b: other}))";

    [Fact]
    public void ExtractFromPerceivedFact_ReadsConcreteWhatAndNeverLeaksBookkeeping()
    {
        var state = DramaFixtures.State();
        var fact = DramaFixtures.MakeFact(
            "f-disc-1",
            "discovered",
            300,
            ("a", "ken"),
            ("b", "becky"),
            ("what", "his hand at her dress."),
            ("gravity", 40m),
            ("band", "moderate"));

        var evidence = BeliefEvidence.ExtractFromPerceivedFact(
            fact,
            "ken",
            new HashSet<string>(StringComparer.Ordinal) { "f-disc-1" },
            state.Agents,
            DramaFixtures.Setup().Locations);

        Assert.Equal("his hand at her dress", evidence);
        Assert.DoesNotContain("40", evidence!, StringComparison.Ordinal);
        Assert.DoesNotContain("moderate", evidence!, StringComparison.Ordinal);
        Assert.DoesNotContain("f-disc-1", evidence!, StringComparison.Ordinal);
    }

    [Fact]
    public void ExtractFromPerceivedFact_NonPerceivedFactCannotSupplyEvidence()
    {
        var state = DramaFixtures.State();
        var fact = DramaFixtures.MakeFact(
            "f-secret-1",
            "discovered",
            300,
            ("a", "becky"),
            ("b", "dean"),
            ("what", "alone with him in the garden"));

        var evidence = BeliefEvidence.ExtractFromPerceivedFact(
            fact,
            "ken",
            new HashSet<string>(StringComparer.Ordinal),
            state.Agents,
            DramaFixtures.Setup().Locations);

        Assert.Null(evidence);
    }

    [Fact]
    public void ExtractFromPerceivedFact_RejectsBackstoryPresenceAndRawIdentifiers()
    {
        var state = DramaFixtures.State();
        var backstory = DramaFixtures.MakeFact("f-bg", "watch-response", 300, ("what", "watched"))
            with { Channel = FactChannels.Backstory };
        var sighting = DramaFixtures.MakeFact("f-seen", "seen", 300, ("observer", "ken"), ("target", "becky"), ("loc", "living-room"));
        var guidWhat = DramaFixtures.MakeFact("f-guid", "discovered", 300, ("what", "11111111-2222-3333-4444-555555555555"));
        var agentIdWhat = DramaFixtures.MakeFact("f-agent", "discovered", 300, ("what", "becky"));
        var factIdWhat = DramaFixtures.MakeFact("f-self-id", "discovered", 300, ("what", "f-self-id"));
        var emptyDiscovered = DramaFixtures.MakeFact("f-empty", "discovered", 300, ("a", "ken"), ("b", "becky"));

        var allPerceived = new HashSet<string>(StringComparer.Ordinal)
        {
            "f-bg", "f-seen", "f-guid", "f-agent", "f-self-id", "f-empty",
        };

        Assert.Null(BeliefEvidence.ExtractFromPerceivedFact(backstory, "ken", allPerceived, state.Agents));
        Assert.Null(BeliefEvidence.ExtractFromPerceivedFact(sighting, "ken", allPerceived, state.Agents));
        Assert.Null(BeliefEvidence.ExtractFromPerceivedFact(guidWhat, "ken", allPerceived, state.Agents));
        Assert.Null(BeliefEvidence.ExtractFromPerceivedFact(agentIdWhat, "ken", allPerceived, state.Agents));
        Assert.Null(BeliefEvidence.ExtractFromPerceivedFact(factIdWhat, "ken", allPerceived, state.Agents));
        Assert.Null(BeliefEvidence.ExtractFromPerceivedFact(emptyDiscovered, "ken", allPerceived, state.Agents));
    }

    [Fact]
    public void Extract_SupportsFinishActPlaceCodeKindAndAuthoredLocationLabel()
    {
        var locations = DramaFixtures.Setup().Locations;
        var finish = DramaFixtures.MakeFact("f-fin", "finish", 300, ("a", "dean"), ("b", "becky"), ("act", "oral"), ("place", "face"));
        var step = DramaFixtures.MakeFact("f-step", "intimacy-step", 300, ("a", "becky"), ("b", "dean"), ("code", "5a"));
        var kind = DramaFixtures.MakeFact("f-kind", "aftermath", 300, ("a", "becky"), ("kind", "return"));
        var loc = DramaFixtures.MakeFact("f-loc", "evidence-found", 300, ("a", "ken"), ("b", "becky"), ("loc", "guest-room"));
        var unknownLoc = DramaFixtures.MakeFact("f-bad-loc", "evidence-found", 300, ("a", "ken"), ("b", "becky"), ("loc", "unauthored-slug"));

        Assert.Equal("oral (face)", BeliefEvidence.Extract(finish, locations: locations));
        Assert.Equal("5a", BeliefEvidence.Extract(step, locations: locations));
        Assert.Equal("return", BeliefEvidence.Extract(kind, locations: locations));
        Assert.Equal("Guest room", BeliefEvidence.Extract(loc, locations: locations));
        Assert.Null(BeliefEvidence.Extract(unknownLoc, locations: locations));
    }

    [Fact]
    public void StateCommitter_StampsEvidenceFromPerceivedFactOnly_AndPreservesThroughApplyDeltaAndViewBuilder()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "discover.beat",
            roles: [DramaFixtures.Role("husband"), DramaFixtures.Role("wife", order: 1)],
            effects: ["fact('discovered', {a: husband, b: wife, what: 'her dress bunched at her waist'}, channel: 'Private')"],
            checks: []);

        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", DramaRoles.Wife) with { DisplayName = "Becky" },
                DramaFixtures.Agent("dean", DramaRoles.Other) with { DisplayName = "Dean" },
                DramaFixtures.Agent("ken", DramaRoles.Husband, control: AgentControl.Operator) with { DisplayName = "Ken" },
            ]);
        var plan = DramaFixtures.Plan("discover.beat", checks: [], stepIndex: 2, clockStart: 300, clockEnd: 310);

        var commit = StateCommitter.Commit(new CommitInput(
            state,
            plan,
            storylet,
            [DiscoveredFactType()],
            [],
            [storylet],
            [],
            DramaFixtures.Timeframe(),
            DramaFixtures.Settings(),
            new SortedDictionary<string, decimal>(StringComparer.Ordinal) { [DramaFixtures.LivingRoom] = 30m },
            DramaFixtures.LocationMap(),
            new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)),
            DramaFixtures.LivingRoom,
            DramaFixtures.FactIds()));

        var beliefUpdate = Assert.Single(commit.BeliefUpdates);
        Assert.Equal("ken", beliefUpdate.HolderId);
        Assert.Equal("her dress bunched at her waist", beliefUpdate.Evidence);

        var stored = commit.State.Beliefs["ken|discovered(a=ken,b=becky)"];
        Assert.Equal("her dress bunched at her waist", stored.Evidence);
        // Dean was not named by the Private fact and therefore receives no belief/evidence.
        Assert.DoesNotContain(commit.State.Beliefs.Values, b => b.HolderId == "dean");

        // Replay through DramaJournalDelta + JournalReplay preserves Evidence and hashes identically.
        var journalDelta = DramaJournalDelta.Create(
            commit.DimensionUpdates,
            commit.BeliefUpdates,
            commit.Cooldowns,
            commit.Moves,
            commit.State.Completion,
            commit.State.Arcs);
        var replay = JournalReplay.Apply(
            state,
            state.StepIndex,
            [
                new JournalReplayStep(
                    2,
                    310,
                    StateHasher.Compute(state),
                    StateHasher.Compute(commit.State),
                    DramaJournalDelta.Serialize(journalDelta),
                    JsonSerializer.Serialize(commit.NewFacts, DramaJson.Options),
                    JsonSerializer.Serialize(plan.Draws, DramaJson.Options)),
            ]);

        Assert.Equal(StateHasher.Compute(commit.State), replay.StateHash);
        Assert.Equal("her dress bunched at her waist", replay.State.Beliefs["ken|discovered(a=ken,b=becky)"].Evidence);

        // ViewBuilder carries Evidence into BeliefView and BeliefWriter renders it cleanly.
        var views = ViewBuilder.Build(new ViewRequest(
            replay.State,
            [Position("ken", AgentControl.Operator)],
            [],
            [],
            plan.RoleBindings,
            [],
            new IntentionsSnapshot([]),
            DramaFixtures.LivingRoom,
            DramaFixtures.Timeframe().HistoryWindow,
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            [DiscoveredFactType()],
            DramaFixtures.Setup()));
        var kenView = Assert.Single(views);
        var beliefView = Assert.Single(kenView.Beliefs);
        Assert.Equal("her dress bunched at her waist", beliefView.Evidence);

        var rendered = BeliefWriter.Render(kenView);
        Assert.Equal("You believe that you discovered about Becky: her dress bunched at her waist.", rendered);
        Assert.DoesNotContain("becky", rendered, StringComparison.Ordinal);
        Assert.DoesNotContain("learned what", rendered, StringComparison.Ordinal);
        Assert.DoesNotContain("confidence", rendered, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void WatcherPass_PretenceBelief_CarriesWatchedActEvidenceAndNeverLeaksPretence()
    {
        var ken = DramaFixtures.Agent("ken", DramaRoles.Husband, location: DramaFixtures.Garden, control: AgentControl.Operator);
        ken.Dims["disposition.perceptiveness"] = 80m;
        ken.Dims["disposition.jealousy"] = 20m;
        ken.Dims["affect.tension"] = 20m;
        ken.Dims["disposition.discretion"] = 80m;
        ken.Dims["disposition.compersion"] = 20m;
        ken.Dims["disposition.assertiveness"] = 20m;
        ken.Dims["disposition.voyeurism"] = 20m;
        ken.Dims["disposition.riskTolerance"] = 20m;

        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", DramaRoles.Wife, location: DramaFixtures.Garden),
                DramaFixtures.Agent("dean", DramaRoles.Other, location: DramaFixtures.Garden),
                ken,
            ],
            facts:
            [
                DramaFixtures.MakeFact("open-1", "scene-open", 100, ("a", "becky"), ("b", "dean"), ("scene", 1m)),
                DramaFixtures.MakeFact("concealed-1", "concealed", 110, ("agent", "ken"), ("cover", "dark")),
            ]);

        var finish = DramaFixtures.MakeStorylet(
            "finish.test",
            tags: ["finish"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('finish', {a: other, b: wife, act: 'oral', place: 'face'}, channel: 'Public')"],
            checks: []);

        var plan = DramaFixtures.Plan(
            "finish.test",
            checks: [],
            sceneLocationId: DramaFixtures.Garden) with
        {
            Positions =
            [
                Position("becky", AgentControl.Engine),
                Position("dean", AgentControl.Engine),
            ],
        };

        var commit = StateCommitter.Commit(new CommitInput(
            state,
            plan,
            finish,
            [
                DramaFixtures.MakeFactType("finish"),
                DramaFixtures.MakeFactType("concealed"),
                DramaFixtures.MakeFactType("seen"),
                DramaFixtures.MakeFactType("scene-open"),
                DramaFixtures.MakeFactType("scene-close"),
            ],
            [],
            [finish],
            [],
            DramaFixtures.Timeframe(),
            DramaFixtures.Settings(),
            new SortedDictionary<string, decimal>(StringComparer.Ordinal) { [DramaFixtures.Garden] = 80m },
            DramaFixtures.LocationMap(),
            new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)),
            DramaFixtures.Garden,
            DramaFixtures.FactIds()));

        var watchBelief = Assert.Single(commit.BeliefUpdates, b => b.HolderId == "ken" && b.PropositionKey.StartsWith("discovered(", StringComparison.Ordinal));
        Assert.Equal("oral (face)", watchBelief.Evidence);
        Assert.Equal(WatcherPass.PretenceText, watchBelief.Pretence);
        Assert.DoesNotContain(WatcherPass.PretenceText, watchBelief.Evidence!, StringComparison.Ordinal);
    }

    [Fact]
    public void NullEvidenceAndNullArcs_SerializeByteIdenticallyToLegacyV1Json()
    {
        const string legacyBeliefJson =
            "{\"holderId\":\"ken\",\"propositionKey\":\"told(a=dean,b=ken)\",\"believedValue\":true,\"confidence\":0.9,\"level\":2,\"aboutAgentId\":\"dean\",\"pretence\":\"\",\"sourceFactId\":\"f-1\"}";
        const string legacyUpdateJson =
            "{\"holderId\":\"ken\",\"propositionKey\":\"told(a=dean,b=ken)\",\"believedValue\":true,\"confidence\":0.9,\"level\":2,\"pretence\":\"\",\"aboutAgentId\":\"dean\",\"sourceFactId\":\"f-1\"}";

        var belief = JsonSerializer.Deserialize<Belief>(legacyBeliefJson, DramaJson.Options);
        var update = JsonSerializer.Deserialize<BeliefUpdate>(legacyUpdateJson, DramaJson.Options);
        Assert.NotNull(belief);
        Assert.NotNull(update);
        Assert.Null(belief!.Evidence);
        Assert.Null(update!.Evidence);

        Assert.Equal(legacyBeliefJson, JsonSerializer.Serialize(belief, DramaJson.Options));
        Assert.Equal(legacyUpdateJson, JsonSerializer.Serialize(update, DramaJson.Options));

        var state = DramaFixtures.State();
        var stateJson = JsonSerializer.Serialize(state, DramaJson.Options);
        Assert.DoesNotContain("\"arcs\"", stateJson, StringComparison.Ordinal);
        Assert.DoesNotContain("\"evidence\"", stateJson, StringComparison.Ordinal);
        var roundTripped = JsonSerializer.Deserialize<DramaState>(stateJson, DramaJson.Options)!;
        Assert.Null(roundTripped.Arcs);
        Assert.Equal(StateHasher.Compute(state), StateHasher.Compute(roundTripped));
    }

    [Fact]
    public void BeliefWriter_RendersConcreteEvidence_AndSuppressesNullDiscoveredAndPresenceBeliefs()
    {
        var frame = new ActorFrame(
            "ken",
            DramaRoles.Husband,
            "Ken",
            "character.ken",
            null,
            new SortedDictionary<string, decimal>(StringComparer.Ordinal),
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            [],
            [],
            [],
            [],
            [],
            [],
            []);
        var view = new ActorView(
            "ken",
            AgentControl.Operator,
            frame,
            DramaFixtures.LivingRoom,
            [],
            [],
            [
                new BeliefView("discovered(a=ken,b=becky)", true, 0.9m, 2, "becky", WatcherPass.PretenceText, "f-1", "his hand at her dress"),
                new BeliefView("discovered(a=ken,b=dean)", true, 0.9m, 2, "dean", string.Empty, "f-2", null),
                new BeliefView("evidence-found(a=ken,b=becky)", true, 0.8m, 2, "becky", string.Empty, "f-3", "a lipstick mark on his collar"),
                new BeliefView("seen(observer=ken,target=becky,loc=living-room)", true, 1m, 2, "becky", string.Empty, "f-4", "Living room"),
                new BeliefView("present-at:living-room", true, 1m, 2, "becky", string.Empty, "f-5", "Living room"),
            ],
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["ken"] = "Ken",
                ["becky"] = "Becky",
                ["dean"] = "Dean",
            },
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            DramaFixtures.Setup(),
            5,
            []);

        var text = BeliefWriter.Render(view);

        Assert.Contains("You believe that you discovered about Becky: his hand at her dress.", text, StringComparison.Ordinal);
        Assert.Contains("You believe that you found evidence of what Becky is hiding: a lipstick mark on his collar.", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Dean", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Living room", text, StringComparison.Ordinal);
        Assert.DoesNotContain("present-at:", text, StringComparison.Ordinal);
        Assert.DoesNotContain("learned what", text, StringComparison.Ordinal);
        Assert.DoesNotContain(WatcherPass.PretenceText, text, StringComparison.Ordinal);
    }

    [Fact]
    public void ArcRecognizer_NullRecognizersFailsFastWithCfg002()
    {
        var storylet = DramaFixtures.MakeStorylet("beat.1", checks: []);
        var input = new CommitInput(
            DramaFixtures.State(),
            DramaFixtures.Plan("beat.1", checks: []),
            storylet,
            [],
            null!,
            [storylet],
            [],
            DramaFixtures.Timeframe(),
            DramaFixtures.Settings(),
            new SortedDictionary<string, decimal>(StringComparer.Ordinal) { [DramaFixtures.LivingRoom] = 30m },
            DramaFixtures.LocationMap(),
            new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)),
            DramaFixtures.LivingRoom,
            DramaFixtures.FactIds());

        var ex = Assert.Throws<DramaConfigurationException>(() => StateCommitter.Commit(input));
        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("Recognizers", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ArcRecognizer_RestoresDurableStateArcsAcrossConsecutiveSteps_AndReplaysToIdenticalStateHash()
    {
        var recognizer = DramaFixtures.MakeRecognizer(
            "arc.affair",
            milestones: [new Milestone("crossing", "crossing", false, StepPattern)],
            basins: [new Basin("crossed", "crossed", "ending.crossed", ConcludedPattern, ["closing:crossed"])]);

        var step1Storylet = DramaFixtures.MakeStorylet(
            "ladder.2b",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '2b'}, channel: 'Public')"],
            checks: []);
        var step2Storylet = DramaFixtures.MakeStorylet(
            "arc.conclude",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('concluded', {a: wife, b: other}, channel: 'Public')"],
            checks: []);

        var factTypes = new[]
        {
            DramaFixtures.MakeFactType("intimacy-step"),
            DramaFixtures.MakeFactType("concluded"),
        };

        var initial = DramaFixtures.State(stepIndex: 1, clockMinute: 300);
        var plan1 = DramaFixtures.Plan("ladder.2b", checks: [], stepIndex: 2, clockStart: 300, clockEnd: 310);
        var commit1 = StateCommitter.Commit(new CommitInput(
            initial,
            plan1,
            step1Storylet,
            factTypes,
            [recognizer],
            [step1Storylet, step2Storylet],
            [],
            DramaFixtures.Timeframe(),
            DramaFixtures.Settings(),
            new SortedDictionary<string, decimal>(StringComparer.Ordinal) { [DramaFixtures.LivingRoom] = 30m },
            DramaFixtures.LocationMap(),
            new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)),
            DramaFixtures.LivingRoom,
            DramaFixtures.FactIds()));

        var arc1 = Assert.Single(commit1.Arcs);
        Assert.NotNull(commit1.State.Arcs);
        Assert.Single(commit1.State.Arcs!);
        Assert.Equal("arc.affair", arc1.RecognizerId);
        Assert.True(arc1.Milestones.ContainsKey("crossing"));
        Assert.Null(arc1.Basin);

        var plan2 = DramaFixtures.Plan("arc.conclude", checks: [], stepIndex: 3, clockStart: 310, clockEnd: 320);
        var commit2 = StateCommitter.Commit(new CommitInput(
            commit1.State,
            plan2,
            step2Storylet,
            factTypes,
            [recognizer],
            [step1Storylet, step2Storylet],
            [],
            DramaFixtures.Timeframe(),
            DramaFixtures.Settings(),
            new SortedDictionary<string, decimal>(StringComparer.Ordinal) { [DramaFixtures.LivingRoom] = 30m },
            DramaFixtures.LocationMap(),
            new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)),
            DramaFixtures.LivingRoom,
            DramaFixtures.FactIds()));

        var arc2 = Assert.Single(commit2.Arcs);
        Assert.NotNull(commit2.State.Arcs);
        Assert.Equal(arc1.InstanceId, arc2.InstanceId);
        Assert.Equal(arc1.Milestones["crossing"], arc2.Milestones["crossing"]);
        Assert.Equal("crossed", arc2.Basin);

        // Replay both steps from initial snapshot and verify identical StateHash and restored Arcs!
        var delta1 = DramaJournalDelta.Create(
            commit1.DimensionUpdates,
            commit1.BeliefUpdates,
            commit1.Cooldowns,
            commit1.Moves,
            commit1.State.Completion,
            commit1.State.Arcs);
        var delta2 = DramaJournalDelta.Create(
            commit2.DimensionUpdates,
            commit2.BeliefUpdates,
            commit2.Cooldowns,
            commit2.Moves,
            commit2.State.Completion,
            commit2.State.Arcs);

        var replay = JournalReplay.Apply(
            initial,
            initial.StepIndex,
            [
                new JournalReplayStep(
                    2,
                    310,
                    StateHasher.Compute(initial),
                    StateHasher.Compute(commit1.State),
                    DramaJournalDelta.Serialize(delta1),
                    JsonSerializer.Serialize(commit1.NewFacts, DramaJson.Options),
                    JsonSerializer.Serialize(plan1.Draws, DramaJson.Options)),
                new JournalReplayStep(
                    3,
                    320,
                    StateHasher.Compute(commit1.State),
                    StateHasher.Compute(commit2.State),
                    DramaJournalDelta.Serialize(delta2),
                    JsonSerializer.Serialize(commit2.NewFacts, DramaJson.Options),
                    JsonSerializer.Serialize(plan2.Draws, DramaJson.Options)),
            ]);

        Assert.Equal(StateHasher.Compute(commit2.State), replay.StateHash);
        Assert.NotNull(replay.State.Arcs);
        var replayedArc = Assert.Single(replay.State.Arcs!);
        Assert.Equal("crossed", replayedArc.Basin);
        Assert.Equal(arc1.Milestones["crossing"], replayedArc.Milestones["crossing"]);
    }

    private static PositionPlan Position(string agentId, AgentControl control)
        => new(
            agentId,
            control,
            new BeatContract(agentId, [], [], "stop", "tempo.steady", 2, new WordRange(200, 400), [], [], []));

    private static FactTypeEntry DiscoveredFactType()
        => new(
            "discovered",
            new FactType(
                FactCategory.LoadBearing,
                FactObservability.Observable,
                OutcomeClass.Perception,
                [
                    new FactArg("a", FactArgType.Agent, true),
                    new FactArg("b", FactArgType.Agent, true),
                    new FactArg("what", FactArgType.Text, true),
                ],
                [],
                [
                    new FactInfluence(
                        "a",
                        ["believe(perceiver, fact('discovered', {a: a, b: b}), value: true, confidence: 0.7, level: 2, pretence: '')"]),
                ],
                true,
                "concrete discovery"));
}
