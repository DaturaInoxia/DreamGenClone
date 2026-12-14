using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-316 W7 (operator 2026-12-11): the watcher's POV writes no fact. The extraction reads his covert, so the extractor's
/// natural answer to "he sees her take him inside her" is a <c>discovered</c> fact â€” a knowledge state change on an act
/// that decided no discovery, which would flip the night (and the pair's scene kind) to Secret. His sighting is the
/// engine's own watch-response; the prose stands and the fact is discarded by name.
/// </summary>
public sealed class WatcherPovFactsTests
{
    [Fact]
    public void ADiscoveryFromTheWatchersPov_IsDiscarded_AndTheProseStands()
    {
        var plan = Plan(watcherPovAgentId: "ken");
        var discards = new List<ExtractionDiscard>();

        var kept = WatcherPovFacts.KeepKnowledgeOutOfTheWatch(
            [Fact("ken", "discovered"), Fact("becky", "intimacy-step")],
            plan,
            discards);

        Assert.Equal(["intimacy-step"], kept.Select(fact => fact.FactTypeId));
        Assert.Single(discards);
        Assert.Contains("watch-response", discards[0].Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void OtherFactsFromTheWatch_AreLeftToTheOrdinaryRules()
    {
        var plan = Plan(watcherPovAgentId: "ken");
        var discards = new List<ExtractionDiscard>();

        var kept = WatcherPovFacts.KeepKnowledgeOutOfTheWatch(
            [Fact("ken", "touched"), Fact("ken", "found-out")],
            plan,
            discards);

        Assert.Equal(["touched"], kept.Select(fact => fact.FactTypeId));
        Assert.Single(discards);
    }

    [Fact]
    public void ABarelyWatchedBeat_KeepsEveryFact()
    {
        var plan = Plan(watcherPovAgentId: null);
        var discards = new List<ExtractionDiscard>();

        var kept = WatcherPovFacts.KeepKnowledgeOutOfTheWatch([Fact("ken", "discovered")], plan, discards);

        Assert.Single(kept);
        Assert.Empty(discards);
    }

    private static ExtractedFact Fact(string agentId, string factTypeId)
        => new(
            agentId,
            factTypeId,
            "Prose",
            "Public",
            null,
            new SortedDictionary<string, object>(StringComparer.Ordinal),
            0.9m,
            "he watched her");

    private static StepPlan Plan(string? watcherPovAgentId)
    {
        var contract = new BeatContract(
            "becky",
            MustInclude: [],
            MustNot: [],
            StopCondition: "stop",
            TempoId: "tempo.steady",
            IntensityCeiling: 2,
            WordTarget: new WordRange(200, 400),
            CovertActionIds: [],
            NoticedActionIds: [],
            BoundaryRuleIds: []);

        var positions = new List<PositionPlan>
        {
            new("becky", AgentControl.Engine, contract),
        };

        if (watcherPovAgentId is not null)
        {
            positions.Add(new PositionPlan(
                watcherPovAgentId,
                AgentControl.Engine,
                contract with { AgentId = watcherPovAgentId },
                PositionKind.WatcherPov));
        }

        return new StepPlan(
            "step-1",
            1,
            0,
            10,
            "act.oral.mutual",
            1,
            DramaFixtures.LivingRoom,
            [],
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            [],
            positions,
            2,
            "tempo.steady",
            []);
    }
}
