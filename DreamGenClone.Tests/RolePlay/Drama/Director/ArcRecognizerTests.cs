using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using ArcRecognizerPass = DreamGenClone.Domain.RolePlay.Drama.Director.ArcRecognizer;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

public sealed class ArcRecognizerTests
{
    private const string KissPattern = "exists(fact('intimacy-step', {a: wife, b: other, code: '1c'}))";
    private const string ConcludedPattern = "exists(fact('concluded', {a: wife, b: other}))";
    private const string FlirtPattern = "exists(fact('flirt', {a: wife, b: other}))";
    private const string LeftPattern = "exists(fact('left', {a: wife, b: other}))";

    [Fact]
    public void Recognize_CreatesOneInstancePerBindingOnceAMilestoneIsAchieved()
    {
        var facts = new[] { DramaFixtures.MakeFact("f1", "intimacy-step", 1200, ("a", "becky"), ("b", "dean"), ("code", "1c")) };
        var state = DramaFixtures.State(facts: facts);

        var result = Recognize(state, facts, []);

        var instance = Assert.Single(result.Arcs);
        Assert.Equal("arc.affair:other=dean|wife=becky", instance.InstanceId);
        Assert.Equal("arc.affair", instance.RecognizerId);
        Assert.Equal(1, instance.Episode);
        Assert.Equal("f1", instance.Milestones["first-kiss"]);
        Assert.Null(instance.Basin);
        Assert.False(result.AllInBasins);
    }

    [Fact]
    public void Recognize_DoesNotCreateAnInstanceBeforeAnyMilestone()
    {
        var state = DramaFixtures.State();

        var result = Recognize(state, [], []);

        Assert.Empty(result.Arcs);
        Assert.False(result.AllInBasins);
    }

    [Fact]
    public void Recognize_ReportsTheBasinWhosePredicateHolds()
    {
        var facts = new[]
        {
            DramaFixtures.MakeFact("f1", "intimacy-step", 1200, ("a", "becky"), ("b", "dean"), ("code", "1c")),
            DramaFixtures.MakeFact("f2", "concluded", 1200, ("a", "becky"), ("b", "dean")),
        };
        var state = DramaFixtures.State(facts: facts);

        var result = Recognize(state, facts, []);

        var instance = Assert.Single(result.Arcs);
        Assert.Equal("fling-ended", instance.Basin);
        Assert.Equal(new[] { "arc.affair:fling-ended" }, result.BasinKeys);
        Assert.True(result.AllInBasins);
    }

    [Fact]
    public void Recognize_AssignsTheUnnamedBasinAtTheTimelineEnd()
    {
        var facts = new[] { DramaFixtures.MakeFact("f1", "intimacy-step", 1200, ("a", "becky"), ("b", "dean"), ("code", "1c")) };
        var state = DramaFixtures.State(facts: facts);

        var result = Recognize(state, facts, [], timelineEnded: true);

        var instance = Assert.Single(result.Arcs);
        Assert.Equal(ArcRecognizerPass.UnnamedBasinId, instance.Basin);
        Assert.Equal(new[] { "arc.affair:unnamed" }, result.BasinKeys);
        Assert.True(result.AllInBasins);
    }

    [Fact]
    public void Recognize_AssignsTheUnnamedBasinWhenTheEpisodeEnds()
    {
        var facts = new[]
        {
            DramaFixtures.MakeFact("f1", "intimacy-step", 1200, ("a", "becky"), ("b", "dean"), ("code", "1c")),
            DramaFixtures.MakeFact("f2", "left", 1300, ("a", "becky"), ("b", "dean")),
        };
        var state = DramaFixtures.State(facts: facts);

        var result = Recognize(state, facts, [], episode: new Episode("first-kiss", LeftPattern));

        var instance = Assert.Single(result.Arcs);
        Assert.Equal(ArcRecognizerPass.UnnamedBasinId, instance.Basin);
    }

    [Fact]
    public void Recognize_KeepsAnExistingInstanceAcrossPasses()
    {
        var facts = new[] { DramaFixtures.MakeFact("f1", "intimacy-step", 1200, ("a", "becky"), ("b", "dean"), ("code", "1c")) };
        var state = DramaFixtures.State(facts: facts);
        var first = Recognize(state, facts, []);

        var second = Recognize(state, facts, first.Arcs);

        var instance = Assert.Single(second.Arcs);
        Assert.Equal(first.Arcs[0].InstanceId, instance.InstanceId);
        Assert.Equal("f1", instance.Milestones["first-kiss"]);
    }

    [Fact]
    public void Recognize_RestartsTheEpisodeWhenTheStartMilestoneIsAchievedAgain()
    {
        var facts = new[]
        {
            DramaFixtures.MakeFact("f1", "flirt", 1200, ("a", "becky"), ("b", "dean")),
            DramaFixtures.MakeFact("f2", "concluded", 1210, ("a", "becky"), ("b", "dean")),
        };
        var state = DramaFixtures.State(facts: facts);
        var first = Recognize(state, facts, [], episode: new Episode("first-flirt", LeftPattern));

        var instance = Assert.Single(first.Arcs);
        Assert.Equal("fling-ended", instance.Basin);
        Assert.Equal(1, instance.Episode);

        var second = Recognize(state, facts, first.Arcs, episode: new Episode("first-flirt", LeftPattern));

        var restarted = Assert.Single(second.Arcs);
        Assert.Equal(2, restarted.Episode);
    }

    [Fact]
    public void Recognize_HonoursRoleEligibility()
    {
        var facts = new[] { DramaFixtures.MakeFact("f1", "intimacy-step", 1200, ("a", "becky"), ("b", "dean"), ("code", "1c")) };
        var state = DramaFixtures.State(facts: facts);
        var recognizer = DramaFixtures.MakeRecognizer(
            "arc.affair",
            roles: [new ArcRole("wife", "true"), new ArcRole("other", "agent(other).affect.arousal > 30")]);

        var result = Recognize(state, facts, [], recognizer: recognizer);

        Assert.Empty(result.Arcs);
    }

    [Fact]
    public void Recognize_RecordsTheMilestonesItRecognized()
    {
        var facts = new[] { DramaFixtures.MakeFact("f1", "intimacy-step", 1200, ("a", "becky"), ("b", "dean"), ("code", "1c")) };
        var state = DramaFixtures.State(facts: facts);

        var result = Recognize(state, facts, []);

        var milestone = Assert.Single(result.Milestones);
        Assert.Equal("arc.affair", milestone.RecognizerId);
        Assert.Equal("first-kiss", milestone.MilestoneId);
        Assert.Equal("f1", milestone.FactId);
    }

    [Fact]
    public void InstanceId_IsDerivedFromTheBindingAndNotGenerated()
    {
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["wife"] = "becky",
            ["other"] = "dean",
        };

        Assert.Equal("arc.affair:other=dean|wife=becky", ArcRecognizerPass.InstanceId("arc.affair", bindings));
    }

    private static ArcRecognitionResult Recognize(
        DramaState state,
        IReadOnlyList<Fact> facts,
        IReadOnlyList<ArcInstance> existing,
        bool timelineEnded = false,
        Episode? episode = null,
        ArcRecognizerEntry? recognizer = null)
        => ArcRecognizerPass.Recognize(
            existing,
            [recognizer ?? Recognizer(episode)],
            new List<AgentRuntime>(state.Agents.Values),
            facts,
            DramaFixtures.View(state),
            [],
            timelineEnded);

    private static ArcRecognizerEntry Recognizer(Episode? episode)
        => DramaFixtures.MakeRecognizer(
            "arc.affair",
            milestones:
            [
                new Milestone("first-kiss", "first kiss", false, KissPattern),
                new Milestone("first-flirt", "first flirt", true, FlirtPattern),
            ],
            episode: episode,
            basins:
            [
                new Basin("fling-ended", "the fling ended", "ending.fling-ended", ConcludedPattern, ["closing:fling-ended"]),
                new Basin("feelings", "feelings", "ending.feelings", "agent(wife).need.intimacy > 80", ["closing:feelings"]),
            ]);
}
