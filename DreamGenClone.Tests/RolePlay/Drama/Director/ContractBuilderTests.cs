using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

public sealed class ContractBuilderTests
{
    private static readonly SortedDictionary<string, string> Bindings = new(StringComparer.Ordinal)
    {
        ["wife"] = "becky",
        ["other"] = "dean",
        ["husband"] = "ken",
    };

    [Fact]
    public void Build_ProducesOnePositionPerRenderingRoleInRoleOrder()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "ladder.1c",
            roles:
            [
                DramaFixtures.Role("other", order: 1),
                DramaFixtures.Role("wife", order: 0),
                DramaFixtures.Role("husband", order: 2, renders: false),
            ]);

        var positions = Build(storylet).Positions;

        Assert.Equal(2, positions.Count);
        Assert.Equal("becky", positions[0].AgentId);
        Assert.Equal("dean", positions[1].AgentId);
        Assert.Equal(AgentControl.Engine, positions[0].Control);
    }

    [Fact]
    public void Build_AddsTheCommittedOutcomeClausesToTheSubjectsPositionOnly()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "ladder.1c",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            checks:
            [
                DramaFixtures.Check(
                    "crossing",
                    outcomes:
                    [
                        DramaFixtures.Outcome("cross", mustInclude: ["her hand settles on his"], mustNot: ["explicit anatomy"]),
                        DramaFixtures.Outcome("resist", mustInclude: ["she steps back"]),
                    ]),
            ]);

        var positions = Build(
            storylet,
            checks: [new ResolvedCheck("crossing", OutcomeClass.Crossing, "becky", new PropensityTerms(0.5m, 1m, 0.5m), 0.25m, "cross")]).Positions;

        var wife = positions.Single(position => position.AgentId == "becky");
        var otherMan = positions.Single(position => position.AgentId == "dean");

        Assert.Contains("her hand settles on his", wife.Contract.MustInclude);
        Assert.Contains("explicit anatomy", wife.Contract.MustNot);
        Assert.DoesNotContain("her hand settles on his", otherMan.Contract.MustInclude);
    }

    [Fact]
    public void Build_GivesTheActorItsCovertActionAndTheObserverWhatItNoticed()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "ladder.1c",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1), DramaFixtures.Role("husband", order: 2)],
            contract: new StoryletContract(
                [],
                [],
                "stop at the touch",
                [DramaFixtures.Covert("knee", "other", noticing: [new Noticing("husband", "0.5")])]));

        var positions = Build(
            storylet,
            noticing: [new ResolvedNoticing("knee", "ken", 0.5m, 0.1m, true)]).Positions;

        var dean = positions.Single(position => position.AgentId == "dean");
        var ken = positions.Single(position => position.AgentId == "ken");

        Assert.Equal(new[] { "knee" }, dean.Contract.CovertActionIds);
        Assert.Empty(dean.Contract.NoticedActionIds);
        Assert.Empty(ken.Contract.CovertActionIds);
        Assert.Equal(new[] { "knee" }, ken.Contract.NoticedActionIds);
    }

    [Fact]
    public void Build_CarriesTheTempoBandTheRungAndTheBoundaryIds()
    {
        var storylet = DramaFixtures.MakeStorylet("ladder.1c", roles: [DramaFixtures.Role("wife")]);

        var position = Assert.Single(Build(storylet, rung: 3, boundaryRuleIds: ["boundary.no-same-sex"]).Positions);

        Assert.Equal("tempo.steady", position.Contract.TempoId);
        Assert.Equal(3, position.Contract.IntensityCeiling);
        Assert.Equal(200, position.Contract.WordTarget.Min);
        Assert.Equal(400, position.Contract.WordTarget.Max);
        Assert.Equal(new[] { "boundary.no-same-sex" }, position.Contract.BoundaryRuleIds);
    }

    [Fact]
    public void Build_KeepsTheOperatorControlForAnOperatorAgent()
    {
        var storylet = DramaFixtures.MakeStorylet("couple.time", roles: [DramaFixtures.Role("husband")]);

        var position = Assert.Single(Build(storylet).Positions);

        Assert.Equal("ken", position.AgentId);
        Assert.Equal(AgentControl.Operator, position.Control);
    }

    [Fact]
    public void Build_ThrowsWhenARenderingRoleIsUnbound()
    {
        var storylet = DramaFixtures.MakeStorylet("ladder.1c", roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("host", order: 1)]);

        var ex = Assert.Throws<DramaConfigurationException>(() => Build(storylet));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("host", ex.Message);
    }

    [Fact]
    public void Render_IsDeterministicTextWithTheContractClauses()
    {
        var storylet = DramaFixtures.MakeStorylet("ladder.1c", roles: [DramaFixtures.Role("wife")]);

        var contract = Assert.Single(Build(storylet).Positions).Contract;
        var first = ContractBuilder.Render(contract);
        var second = ContractBuilder.Render(contract);

        Assert.Equal(first, second);
        Assert.DoesNotContain("position becky", first);
        Assert.Contains("Pace: ", first);
        Assert.Contains("Words: 200-400", first);
        Assert.Contains("Stop when: stop when the beat is done", first);
    }

    private static ContractSet Build(
        StoryletEntry storylet,
        IReadOnlyList<ResolvedCheck>? checks = null,
        IReadOnlyList<ResolvedNoticing>? noticing = null,
        int rung = 2,
        IReadOnlyList<string>? boundaryRuleIds = null)
        => ContractBuilder.Build(new ContractRequest(
            storylet,
            Bindings,
            checks ?? [],
            noticing ?? [],
            DramaFixtures.Tempo(),
            "tempo.steady",
            rung,
            boundaryRuleIds ?? [],
            DramaFixtures.Settings().AgentControl));
}
