using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-343 (2026-12-13, session `fd688454` step 6): the writer opened a slip-away beat in the game room while the plan's
/// place was the den, and the place anchor lived only in the setting section. The SCENE contract now names the place; a
/// movement beat says the move ends there.
/// </summary>
public sealed class ScenePlaceClauseTests
{
    private const string Den = "The Den - Other Man's Overnight Room";

    [Fact]
    public void TheScenePosition_StatesItsPlace_AndNoOtherPositionDoes()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "om.flirt",
            roles: [DramaFixtures.Role("wife", order: 0), DramaFixtures.Role("other", order: 1)],
            contract: new StoryletContract(["a deniable compliment"], [], "stop at the flirt", []));

        var positions = Build(storylet).Positions;

        Assert.Contains(ContractBuilder.ScenePlaceClause(Den, movement: false), positions[0].Contract.MustInclude);
        Assert.DoesNotContain(ContractBuilder.ScenePlaceClause(Den, movement: false), positions[1].Contract.MustInclude);
    }

    [Fact]
    public void AMovementBeat_SaysTheMoveEndsThere()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "brief.slip-away",
            roles: [DramaFixtures.Role("wife", order: 0), DramaFixtures.Role("other", order: 1)],
            effects: ["move_to('wife', 'other')"],
            contract: new StoryletContract(["they slip away"], [], "stop when they are alone", []));

        var positions = Build(storylet).Positions;

        Assert.Contains(ContractBuilder.ScenePlaceClause(Den, movement: true), positions[0].Contract.MustInclude);
    }

    [Fact]
    public void EveryScene_StatesItsContinuity_AndNoOtherPositionDoes()
    {
        // D-354 (2026-12-13, operator: "THIS IS totally DISCONNECTED FROM ANYTHING"): a fragment clause ("Stop pretending and
        // ask.") gave the writer nothing that tied the beat to the scene in motion.
        var storylet = DramaFixtures.MakeStorylet(
            "husband.confront",
            roles: [DramaFixtures.Role("wife", order: 0), DramaFixtures.Role("husband", order: 1)],
            contract: new StoryletContract(["Stop pretending and ask."], [], "stop when the moment has passed", []));

        var positions = Build(storylet).Positions;

        Assert.Contains(ContractBuilder.SceneContinuityClause, positions[0].Contract.MustInclude);
        Assert.DoesNotContain(ContractBuilder.SceneContinuityClause, positions[1].Contract.MustInclude);
    }

    [Fact]
    public void ThePlacePlaceholder_IsFilledWithTheResolvedLabel()
    {
        // D-344 (2026-12-13): "a slip away that does not name where it goes makes no sense". Content writes {place}; the
        // builder fills the resolved label, so the writer is told the destination.
        var storylet = DramaFixtures.MakeStorylet(
            "brief.slip-away",
            roles: [DramaFixtures.Role("wife", order: 0), DramaFixtures.Role("other", order: 1)],
            relocation: "private-if-needed",
            effects: [],
            contract: new StoryletContract(
                ["she stops in {place}, which is quiet and empty"],
                [],
                "stop when they are alone",
                []));

        var positions = Build(storylet).Positions;

        Assert.Contains(positions[0].Contract.MustInclude, clause => clause.Contains(Den, StringComparison.Ordinal));
        Assert.DoesNotContain(positions[0].Contract.MustInclude, clause => clause.Contains("{place}", StringComparison.Ordinal));
    }

    [Fact]
    public void APlacePlaceholderOnABeatWithNoLabel_IsAConfigurationError()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "brief.slip-away",
            roles: [DramaFixtures.Role("wife", order: 0), DramaFixtures.Role("other", order: 1)],
            contract: new StoryletContract(["she stops in {place}"], [], "stop", []));

        var ex = Assert.Throws<DramaConfigurationException>(() => ContractBuilder.Build(new ContractRequest(
            storylet,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                [DramaRoles.Wife] = "becky",
                [DramaRoles.Other] = "dean",
                [DramaRoles.Husband] = "ken",
            },
            [],
            [],
            DramaFixtures.Tempo(),
            "tempo.steady",
            2,
            [],
            DramaFixtures.Settings().AgentControl)));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
    }

    private static ContractSet Build(StoryletEntry storylet)
        => ContractBuilder.Build(new ContractRequest(
            storylet,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                [DramaRoles.Wife] = "becky",
                [DramaRoles.Other] = "dean",
                [DramaRoles.Husband] = "ken",
            },
            [],
            [],
            DramaFixtures.Tempo(),
            "tempo.steady",
            2,
            [],
            DramaFixtures.Settings().AgentControl,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["becky"] = "Becky",
                ["dean"] = "Dean",
                ["ken"] = "Ken",
            },
            SceneLocationLabel: Den));
}
