using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Migration;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// Slice 1 (2026-12-15): the display's husband side is the witness seam, not a storylet Perception result. The seam is
/// display-only: it places an openly nearby husband, resolves perception from his awareness pair, records what he knows,
/// and chooses his response from his own state. The display's other man remains the target.
/// </summary>
public sealed class DisplayPerceptionDecisionTests
{
    private const string WifeId = "becky";
    private const string OtherId = "dean";
    private const string HusbandId = "ken";

    [Fact]
    public void TheHusbandAbsent_ThereIsNoWitnessAndNoHusbandPosition()
    {
        var state = State(husbandLocation: null);
        var decision = Resolve("display.kneel", state, seed: 0);
        Assert.Null(decision);
    }

    [Fact]
    public void Pretends_SeesAndGivesNoSign_AndWritesHidesKnows()
    {
        var state = State(husbandLocation: DramaFixtures.LivingRoom);
        var decision = Resolve("display.pretends", state, seed: 0);

        Assert.NotNull(decision);
        Assert.Equal(DisplayWitness.Pretends, decision!.Response);
        Assert.Contains(decision.Effects, effect => effect.Contains(
            "fact('hides-knows', {a: 'ken', b: 'becky'}",
            StringComparison.Ordinal));
    }

    [Fact]
    public void AThrillShapedHusband_GetsTheThrillResponse_WithoutForcingHidesKnows()
    {
        var state = State(
            husbandLocation: DramaFixtures.LivingRoom,
            voyeurism: 90m,
            riskTolerance: 90m);
        var decision = Resolve("display.kneel", state, seed: SeedBelow(0.80m));

        Assert.NotNull(decision);
        Assert.Equal(DisplayWitness.PerceptionSees, decision!.Perception);
        Assert.Equal(DisplayWitness.Thrills, decision.Response);
        Assert.DoesNotContain(decision.Effects, effect => effect.Contains(
            "fact('hides-knows'",
            StringComparison.Ordinal));
    }

    [Fact]
    public void TheSharedResponsePolicy_ChangesTheDisplayResponse()
    {
        // D-621 R2-04 (Option 3): DisplayWitness reads the same authored husbandResponse thresholds as the general
        // witness and the watcher pass. Raising the watch voyeurism floor above the husband's voyeurism turns the
        // thrill response into the fallthrough pretence.
        var state = State(
            husbandLocation: DramaFixtures.LivingRoom,
            voyeurism: 90m,
            riskTolerance: 90m);
        var policy = DramaFixtures.HusbandResponsePolicy() with { WatchVoyeurism = 100m };
        var decision = Resolve("display.kneel", state, seed: SeedBelow(0.80m), responsePolicy: policy);

        Assert.NotNull(decision);
        Assert.Equal(DisplayWitness.Pretends, decision!.Response);
    }

    [Fact]
    public void AHighAcceptanceLowJealousyHusband_KnowsAndDoesNotCare_WithoutConfrontationOrHidesKnows()
    {
        var state = State(
            husbandLocation: DramaFixtures.LivingRoom,
            acceptance: 90m,
            jealousy: 0m);
        var decision = Resolve("display.kneel", state, seed: SeedBelow(0.80m));

        Assert.NotNull(decision);
        Assert.Equal(DisplayWitness.PerceptionSees, decision!.Perception);
        Assert.Equal(DisplayWitness.DoesNotCare, decision.Response);
        Assert.Contains(decision.MustNot, clause =>
            clause.Contains("a confrontation or a grant of permission", StringComparison.Ordinal));
        Assert.DoesNotContain(decision.Effects, effect => effect.Contains(
            "fact('hides-knows'",
            StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("display.reach-up")]
    [InlineData("display.kneel")]
    public void OrdinaryDisplays_UseAwarenessDraw_AndCanMissWhenHusbandIsLowAwareness(string storyletId)
    {
        var storylet = Load(storyletId);
        Assert.DoesNotContain(DisplayWitness.KnowsSheDoesNotTag, storylet.Tags);

        var state = State(
            husbandLocation: DramaFixtures.LivingRoom,
            perceptiveness: 10m,
            attentiveness: 10m);
        var decision = Resolve(storyletId, state, seed: SeedAtOrAbove(0.10m));

        Assert.NotNull(decision);
        Assert.Equal("auto", decision!.KnowledgeMode);
        Assert.Equal(DisplayWitness.PerceptionMiss, decision.Perception);
        Assert.Equal(DisplayWitness.Misses, decision.Response);
        Assert.NotNull(decision.Draw);
        Assert.DoesNotContain(decision.Effects, effect => effect.Contains("fact('hides-knows'", StringComparison.Ordinal));
    }

    [Fact]
    public void ExplicitKnowsSheDoesNotRow_WritesKnowsSheDoesNot_WhenResponseDoesNotConceal()
    {
        var state = State(
            husbandLocation: DramaFixtures.LivingRoom,
            voyeurism: 90m,
            riskTolerance: 90m);
        var decision = Resolve("display.knows-she-does-not", state, seed: 0);

        Assert.NotNull(decision);
        Assert.Equal(DisplayWitness.Thrills, decision!.Response);
        Assert.DoesNotContain(decision.Effects, effect => effect.Contains("fact('hides-knows'", StringComparison.Ordinal));
        Assert.Contains(decision.Effects, effect => effect.Contains(
            "fact('knows-she-does-not', {a: 'ken', b: 'becky'}",
            StringComparison.Ordinal));
    }

    [Fact]
    public void SharedSceneContract_IncludesPublicWitnessOutcome_ForBothWriterAndVerifier()
    {
        var state = State(
            husbandLocation: DramaFixtures.LivingRoom,
            perceptiveness: 10m,
            attentiveness: 10m);
        var decision = Resolve("display.reach-up", state, seed: SeedAtOrAbove(0.10m));
        Assert.NotNull(decision);

        var positions = Contract("display.reach-up", state, decision!);
        var plan = new StepPlan(
            "s:1",
            1,
            120,
            130,
            "display.reach-up",
            1,
            DramaFixtures.LivingRoom,
            [],
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = WifeId,
                ["other"] = OtherId,
                ["husband"] = HusbandId,
            },
            [],
            positions,
            1,
            "tempo.steady",
            [],
            DisplayWitness: decision);

        var sceneContract = ContractBuilder.SceneContractFor(plan, new WordRange(150, 300));
        Assert.Contains(sceneContract.MustInclude, clause =>
            clause.Contains("does not register or react to the display", StringComparison.Ordinal));
        Assert.Contains(sceneContract.MustNot, clause =>
            clause.Contains("the husband seeing, registering or answering the display", StringComparison.Ordinal));
    }

    [Fact]
    public void TheKnowledgeRow_KeepsTheHusbandAsItsPremise_AndTheWitnessDoesNotDuplicateHisPosition()
    {
        var state = State(husbandLocation: DramaFixtures.LivingRoom);
        var decision = Resolve("display.unaware", state, seed: 0);
        Assert.NotNull(decision);

        var positions = Contract("display.unaware", state, decision!);
        Assert.Equal(1, positions.Count(position => position.AgentId == HusbandId));
        Assert.Equal(1, positions.Count(position => position.AgentId == WifeId));
        Assert.Equal(1, positions.Count(position => position.AgentId == OtherId));
    }

    [Fact]
    public void TheOptionalRow_AppendsTheOpenlyNearbyHusbandAsASceneWitness()
    {
        var state = State(husbandLocation: DramaFixtures.LivingRoom);
        var decision = Resolve("display.kneel", state, seed: 0);
        Assert.NotNull(decision);

        var positions = Contract("display.kneel", state, decision!);
        var husband = Assert.Single(positions, position => position.AgentId == HusbandId);
        Assert.Equal(PositionKind.Scene, husband.Kind);
        Assert.Contains(husband.Contract.MustInclude, clause =>
            clause.Contains("the risk and the audience", StringComparison.Ordinal));
    }

    /// <summary>
    /// D-515 (2026-12-20, session 9d5555aa step 8): the built display.pretends contract carries the latest stop and the
    /// display-is-for-the-other-man contract; the husband's watching stays on his own witness position, where the latest
    /// gating put it.
    /// </summary>
    [Fact]
    public void ThePretendsContract_CarriesTheLatestStop_AndTargetsTheOtherMan()
    {
        var state = State(husbandLocation: DramaFixtures.LivingRoom);
        var decision = Resolve("display.pretends", state, seed: 0);
        Assert.NotNull(decision);

        var positions = Contract("display.pretends", state, decision!);
        var wife = Assert.Single(positions, position => position.AgentId == WifeId);
        Assert.Contains("the beat may close on his brief answer", wife.Contract.StopCondition, StringComparison.Ordinal);
        Assert.Contains(wife.Contract.MustInclude, clause =>
            clause.StartsWith("She displays for the other man;", StringComparison.Ordinal));
        Assert.DoesNotContain(wife.Contract.MustInclude, clause =>
            clause.Contains("for the room", StringComparison.Ordinal));

        var husband = Assert.Single(positions, position => position.AgentId == HusbandId);
        Assert.Contains(husband.Contract.MustInclude, clause =>
            clause.Contains("the risk and the audience", StringComparison.Ordinal));
    }

    [Fact]
    public void TheOtherManRemainsTheDisplayTarget()
    {
        var storylet = Load("display.kneel");
        var effect = Assert.Single(storylet.Effects, value => value.Contains("fact('displayed'", StringComparison.Ordinal));
        Assert.Contains("a: wife", effect, StringComparison.Ordinal);
        Assert.Contains("b: other", effect, StringComparison.Ordinal);
        Assert.DoesNotContain("b: husband", effect, StringComparison.Ordinal);
        Assert.DoesNotContain("exposureTier", storylet.Preconditions, StringComparison.Ordinal);
    }

    private static DisplayWitnessDecision? Resolve(
        string storyletId,
        DramaState state,
        ulong seed,
        HusbandResponseSettings? responsePolicy = null)
    {
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["wife"] = WifeId,
            ["other"] = OtherId,
        };
        var controls = new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
        {
            [WifeId] = AgentControl.Engine,
            [OtherId] = AgentControl.Engine,
            [HusbandId] = AgentControl.Engine,
        };

        return DisplayWitness.Resolve(
            LoadEntry(storyletId),
            bindings,
            state,
            DramaFixtures.LivingRoom,
            seed,
            drawIndex: 0,
            controls,
            DramaFixtures.DisplayRiskPolicy(),
            responsePolicy ?? DramaFixtures.HusbandResponsePolicy());
    }

    private static IReadOnlyList<PositionPlan> Contract(
        string storyletId,
        DramaState state,
        DisplayWitnessDecision decision)
    {
        var storylet = LoadEntry(storyletId);
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["wife"] = WifeId,
            ["other"] = OtherId,
        };
        if (storylet.Payload.Roles.Any(role => role.Name == "husband"))
        {
            bindings["husband"] = HusbandId;
        }

        var controls = new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
        {
            [WifeId] = AgentControl.Engine,
            [OtherId] = AgentControl.Engine,
            [HusbandId] = AgentControl.Engine,
        };
        var names = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            [WifeId] = "Becky",
            [OtherId] = "Dean",
            [HusbandId] = "Ken",
        };

        return ContractBuilder.Build(new ContractRequest(
            storylet,
            bindings,
            [],
            [],
            DramaFixtures.Tempo(),
            "tempo.steady",
            2,
            [],
            controls,
            names,
            DisplayWitness: decision)).Positions;
    }

    private static DramaState State(
        string? husbandLocation,
        decimal perceptiveness = 80m,
        decimal attentiveness = 80m,
        decimal jealousy = 0m,
        decimal voyeurism = 0m,
        decimal riskTolerance = 0m,
        decimal acceptance = 0m)
    {
        var agents = new List<AgentRuntime>
        {
            DramaFixtures.Agent(WifeId, "wife"),
            DramaFixtures.Agent(OtherId, "other"),
        };
        if (husbandLocation is not null)
        {
            var husband = DramaFixtures.Agent(HusbandId, "husband", location: husbandLocation);
            husband.Dims["disposition.perceptiveness"] = perceptiveness;
            husband.Dims["disposition.attentiveness"] = attentiveness;
            husband.Dims["disposition.jealousy"] = jealousy;
            husband.Dims["disposition.voyeurism"] = voyeurism;
            husband.Dims["disposition.riskTolerance"] = riskTolerance;
            husband.Dims["disposition.acceptance"] = acceptance;
            agents.Add(husband);
        }

        var state = DramaFixtures.State(
            agents: agents,
            dyads: [DramaFixtures.Dyad(WifeId, OtherId)],
            clockMinute: 120);
        state.Agents[WifeId].Dims["disposition.exhibitionism"] = 80m;
        state.Agents[WifeId].Dims["affect.thrill"] = 60m;
        return state;
    }

    /// <summary>A deterministic session seed whose first display-witness draw is below the supplied bound.</summary>
    private static ulong SeedBelow(decimal bound)
    {
        for (ulong seed = 0; seed < 1000; seed++)
        {
            var value = RandomStreams.Uniform(RandomStreams.Draw(
                RandomStreams.StreamSeed(seed, DisplayWitness.DrawStream),
                0));
            if (value < bound)
            {
                return seed;
            }
        }

        throw new InvalidOperationException("No display-witness seed below the requested bound.");
    }

    private static ulong SeedAtOrAbove(decimal bound)
    {
        for (ulong seed = 0; seed < 1000; seed++)
        {
            var value = RandomStreams.Uniform(RandomStreams.Draw(
                RandomStreams.StreamSeed(seed, DisplayWitness.DrawStream),
                0));
            if (value >= bound)
            {
                return seed;
            }
        }

        throw new InvalidOperationException("No display-witness seed at or above the requested bound.");
    }

    private static Storylet Load(string id)
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(directory, id + ".md")));
        return Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }

    private static StoryletEntry LoadEntry(string id) => new(id, 10, Load(id));
}
