using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama;
using DreamGenClone.Tests.RolePlay.Drama.Director;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// The ladder must not stall or repeat a rung. A crossing rung records <c>intimacy-step</c> when it lands and
/// <c>intimacy-attempt</c> when it is flat; the next rung keys on either, and a rung's own attempt/step gate keeps it from
/// firing twice. A flat attempt therefore ADVANCES the ladder rather than looping it.
/// </summary>
public sealed class LadderProgressionTests
{
    [Fact]
    public void FlatAttempt_BlocksTheSameRungAndUnlocksTheNext()
    {
        var attempt = DramaFixtures.MakeFact(
            "f1",
            "intimacy-attempt",
            1200,
            ("a", "becky"),
            ("b", "dean"),
            ("code", "1a"));

        var result = Select(
            [Storylet("ladder.1a"), Storylet("ladder.1b")],
            [attempt]);

        Assert.Equal("ladder.1b", result.Storylet.Id);
        var blocked = result.Report.Candidates.Single(candidate => candidate.StoryletId == "ladder.1a");
        Assert.False(blocked.Eligible);
        Assert.Contains("preconditions", blocked.Failed);
    }

    [Fact]
    public void LandedRung_StillUnlocksTheNext()
    {
        var landed = DramaFixtures.MakeFact(
            "f1",
            "intimacy-step",
            1200,
            ("a", "becky"),
            ("b", "dean"),
            ("code", "1a"));

        var result = Select(
            [Storylet("ladder.1a"), Storylet("ladder.1b")],
            [landed]);

        Assert.Equal("ladder.1b", result.Storylet.Id);
    }

    [Fact]
    public void FlatOutcome_CommitsAnAttemptFactForTheRung()
    {
        var storylet = Storylet("ladder.1c");
        var plan = DramaFixtures.Plan(
            "ladder.1c",
            checks:
            [
                new ResolvedCheck(
                    "crossing",
                    OutcomeClass.Crossing,
                    "becky",
                    new PropensityTerms(0.5m, 1m, 0.5m),
                    0.99m,
                    "resist"),
            ]);

        var result = StateCommitter.Commit(new CommitInput(
            DramaFixtures.State(agents: Agents()),
            plan,
            storylet,
            [FactType("intimacy-attempt")],
            Array.Empty<ArcRecognizerEntry>(),
            [storylet],
            Array.Empty<ResolvedNoticing>(),
            DramaFixtures.Timeframe(),
            DramaFixtures.Settings(),
            new SortedDictionary<string, decimal>(StringComparer.Ordinal) { [DramaFixtures.LivingRoom] = 30m },
            DramaFixtures.LocationMap(),
            new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)),
            DramaFixtures.LivingRoom,
            DramaFixtures.FactIds()));

        var attempt = Assert.Single(result.NewFacts);
        Assert.Equal("intimacy-attempt", attempt.FactTypeId);
        Assert.Equal("1c", attempt.Args["code"]);
        Assert.Equal("becky", attempt.Args["a"]);
        Assert.Equal("dean", attempt.Args["b"]);
        Assert.DoesNotContain(result.NewFacts, fact => string.Equals(fact.FactTypeId, "intimacy-step", StringComparison.Ordinal));
    }

    [Fact]
    public void LadderRungs_AuthorInterestAsThePressureExpression()
    {
        // W7 Option A: every rung scales its interest with the initiator's need, so pressure produces escalation.
        foreach (var id in new[] { "ladder.1a", "ladder.3c", "ladder.8g" })
        {
            Assert.Equal("8 + (agent(wife).need.intimacy - 50) / 2", Storylet(id).Payload.Interest);
        }
    }

    [Theory]
    [InlineData(50, 8)]
    [InlineData(80, 23)]
    public void RealRung_JournaledInterestRisesWithTheInitiatorsNeed(int intimacy, decimal expected)
    {
        var agents = new[]
        {
            WithIntimacy(DramaFixtures.Agent("becky", "wife"), intimacy),
            WithReceptivity(DramaFixtures.Agent("dean", "other")),
            DramaFixtures.Agent("ken", "husband"),
        };
        var storylet = Storylet("ladder.1a");
        var state = DramaFixtures.State(agents: agents);
        var view = DramaFixtures.View(state);
        var intentions = IntentionCalculator.Compute(agents, [storylet], view);

        var outcome = StoryletSelector.TrySelect(new SelectionRequest(
            [storylet],
            agents,
            intentions,
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            Array.Empty<BoundaryRuleEntry>(),
            Array.Empty<TendencyBundleEntry>(),
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            null,
            1,
            42UL,
            0,
            0,
            DramaFixtures.Locations()));

        var row = Assert.Single(outcome.Report.Candidates);
        Assert.True(row.Eligible);
        Assert.Equal(expected, row.Interest);
    }

    [Fact]
    public void OtherFamilies_KeepConstantInterest()
    {
        // The rest of the pack is deliberately not converted: only the 32 ladder payloads carry an expression.
        Assert.Equal("8", Storylet("wife.socialize").Payload.Interest);
        Assert.Equal("6", Storylet("world.arrival").Payload.Interest);
    }

    private static IReadOnlyList<AgentRuntime> Agents()
        =>
        [
            DramaFixtures.Agent("becky", "wife"),
            WithReceptivity(DramaFixtures.Agent("dean", "other")),
            DramaFixtures.Agent("ken", "husband"),
        ];

    private static AgentRuntime WithIntimacy(AgentRuntime agent, decimal intimacy)
    {
        var dims = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal)
        {
            ["need.intimacy"] = intimacy,
        };
        return agent with { Dims = dims };
    }

    private static AgentRuntime WithReceptivity(AgentRuntime agent)
    {
        var dims = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal)
        {
            ["disposition.receptivity"] = 50m,
        };
        return agent with { Dims = dims };
    }

    private static SelectionResult Select(IReadOnlyList<StoryletEntry> storylets, IReadOnlyList<Fact> facts)
    {
        var agents = Agents();
        var state = DramaFixtures.State(agents: agents, facts: facts);
        var view = DramaFixtures.View(state);
        var intentions = IntentionCalculator.Compute(agents, storylets, view);

        return StoryletSelector.Select(new SelectionRequest(
            storylets,
            agents,
            intentions,
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            Array.Empty<BoundaryRuleEntry>(),
            Array.Empty<TendencyBundleEntry>(),
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            null,
            1,
            42UL,
            0,
            0,
            DramaFixtures.Locations()));
    }

    private static StoryletEntry Storylet(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(StoryletPath(id)));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return new StoryletEntry(entry.EntryId, 1, (Storylet)payload);
    }

    private static FactTypeEntry FactType(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "FactType", id + ".md")));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return new FactTypeEntry(id, (FactType)payload);
    }

    private static string StoryletPath(string id)
        => Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md");
}
