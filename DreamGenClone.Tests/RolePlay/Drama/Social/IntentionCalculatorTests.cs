using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Social;

namespace DreamGenClone.Tests.RolePlay.Drama.Social;

public sealed class IntentionCalculatorTests
{
    [Fact]
    public void Compute_ReturnsTheStrengthTheAgentsOwnStateGives()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "wife.seek-attention",
            intentionPredicate: "agent(wife).need.attention > 40",
            intentionStrength: "agent(wife).need.attention",
            tags: ["agenda:seek-attention", "content:attention"]);
        var state = DramaFixtures.State();

        var snapshot = IntentionCalculator.Compute([DramaFixtures.Agent("becky", "wife")], [storylet], DramaFixtures.View(state));

        var intention = Assert.Single(snapshot.Intentions);
        Assert.Equal("becky", intention.AgentId);
        Assert.Equal("wife.seek-attention", intention.StoryletId);
        Assert.Equal("agenda:seek-attention", intention.AgendaTag);
        Assert.Equal(50m, intention.Strength);
    }

    [Fact]
    public void Compute_ReadsNoOtherAgentsPrivateState()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "wife.reads-dean",
            intentionPredicate: "agent(other).need.attention > 0",
            intentionStrength: "1");
        var state = DramaFixtures.State();
        var agents = new[] { DramaFixtures.Agent("becky", "wife"), DramaFixtures.Agent("dean", "other") };

        var ex = Assert.Throws<DramaConfigurationException>(
            () => IntentionCalculator.Compute(agents, [storylet], DramaFixtures.View(state)));

        Assert.Equal("DRAMA-CEL-003", ex.Code);
        Assert.Contains("other", ex.Message);
    }

    [Fact]
    public void Compute_SkipsWorldInitiatedStorylets()
    {
        var world = DramaFixtures.MakeStorylet("world.bedtime", initiatorRole: null, world: true);
        var state = DramaFixtures.State();

        var snapshot = IntentionCalculator.Compute([DramaFixtures.Agent("becky", "wife")], [world], DramaFixtures.View(state));

        Assert.Empty(snapshot.Intentions);
    }

    [Fact]
    public void Compute_ProducesNothingWhenThePredicateDoesNotHold()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "wife.seek-attention",
            intentionPredicate: "agent(wife).need.attention > 90",
            tags: ["agenda:seek-attention"]);
        var state = DramaFixtures.State();

        var snapshot = IntentionCalculator.Compute([DramaFixtures.Agent("becky", "wife")], [storylet], DramaFixtures.View(state));

        Assert.Empty(snapshot.Intentions);
        Assert.False(snapshot.TryGetStrength("becky", "wife.seek-attention", out _));
    }

    [Fact]
    public void Compute_ReportsOneAgendaEntryPerTag_AndTheStrongestPerAgendaInTheEventPayload()
    {
        var attention = DramaFixtures.MakeStorylet(
            "wife.seek-attention",
            intentionPredicate: "true",
            intentionStrength: "agent(wife).need.attention",
            tags: ["agenda:seek-attention"]);
        var arousal = DramaFixtures.MakeStorylet(
            "wife.find-privacy",
            intentionPredicate: "true",
            intentionStrength: "agent(wife).affect.arousal",
            tags: ["agenda:seek-attention"]);
        var state = DramaFixtures.State();

        var snapshot = IntentionCalculator.Compute([DramaFixtures.Agent("becky", "wife")], [attention, arousal], DramaFixtures.View(state));
        var payload = snapshot.ToEventPayload();

        Assert.Equal(2, snapshot.Intentions.Count);
        Assert.Equal("wife.find-privacy", snapshot.Intentions[0].StoryletId);
        Assert.Equal(20m, snapshot.Intentions[0].Strength);
        Assert.Equal(50m, snapshot.Intentions[1].Strength);
        Assert.Equal(50m, payload["becky"]["agenda:seek-attention"]);
    }

    [Fact]
    public void Compute_RequiresAnAgendaTagOnACharacterInitiatedStorylet()
    {
        var storylet = DramaFixtures.MakeStorylet("wife.untagged", tags: ["content:attention"]);
        var state = DramaFixtures.State();

        var ex = Assert.Throws<DramaConfigurationException>(
            () => IntentionCalculator.Compute([DramaFixtures.Agent("becky", "wife")], [storylet], DramaFixtures.View(state)));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("agenda:", ex.Message);
    }

    [Fact]
    public void Compute_RejectsANegativeStrength()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "wife.negative",
            intentionPredicate: "true",
            intentionStrength: "0 - 5");
        var state = DramaFixtures.State();

        var ex = Assert.Throws<DramaConfigurationException>(
            () => IntentionCalculator.Compute([DramaFixtures.Agent("becky", "wife")], [storylet], DramaFixtures.View(state)));

        Assert.Equal("DRAMA-CEL-003", ex.Code);
    }

    [Fact]
    public void Compute_IsDeterministic()
    {
        var storylet = DramaFixtures.MakeStorylet("wife.seek-attention", intentionPredicate: "true", intentionStrength: "10");
        var state = DramaFixtures.State();

        var first = IntentionCalculator.Compute(DramaFixtures.DefaultAgents(), [storylet], DramaFixtures.View(state));
        var second = IntentionCalculator.Compute(DramaFixtures.DefaultAgents(), [storylet], DramaFixtures.View(state));

        Assert.Equal(first.Intentions, second.Intentions);
    }
}
