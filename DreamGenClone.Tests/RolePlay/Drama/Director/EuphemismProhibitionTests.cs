using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-341 (2026-12-13, session `064fd41b` beat 9): where a beat's own clause names the body IN THE BODY'S OWN WORDS, a
/// euphemism is a miss - the page wrote "the wet of her" against a clause naming her pussy and her clit. The prohibition
/// is attached to the contract so the repair names it.
/// </summary>
public sealed class EuphemismProhibitionTests
{
    [Fact]
    public void ABeatThatNamesTheBodyInItsOwnWords_CarriesTheEuphemismProhibition()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "act.manual.her",
            tags: ["ladder"],
            roles: [DramaFixtures.Role("wife", order: 0), DramaFixtures.Role("other", order: 1)],
            contract: new StoryletContract(
                [
                    "Name what is touching what, in the body's own words: his hand and his fingers, her pussy, her clit.",
                ],
                [],
                "stop at the act",
                []));

        var positions = Build(storylet).Positions;

        Assert.All(positions, position => Assert.Contains(
            ContractBuilder.EuphemismProhibition,
            position.Contract.MustNot));
    }

    [Fact]
    public void TheActsOwnClause_IsTheFirstInstruction()
    {
        // D-359 (2026-12-13, session a87dc946 step 10): the page wrote intercourse on a mutual-oral beat - the act, its
        // mechanics, its staging and the continuation were all missed. The act's clause is the beat, so it comes first.
        var storylet = DramaFixtures.MakeStorylet(
            "act.oral.mutual",
            tags: ["ladder"],
            roles: [DramaFixtures.Role("wife", order: 0), DramaFixtures.Role("other", order: 1)],
            contract: new StoryletContract(["both mouths at once"], [], "stop at the act", []));

        var positions = Build(storylet).Positions;

        Assert.StartsWith("The act:", positions[0].Contract.MustInclude[0], StringComparison.Ordinal);
    }

    [Fact]
    public void AnOrdinaryBeat_DoesNotCarryIt()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "om.flirt",
            roles: [DramaFixtures.Role("wife", order: 0), DramaFixtures.Role("other", order: 1)],
            contract: new StoryletContract(["a deniable compliment"], [], "stop at the flirt", []));

        var positions = Build(storylet).Positions;

        Assert.All(positions, position => Assert.DoesNotContain(
            ContractBuilder.EuphemismProhibition,
            position.Contract.MustNot));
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
            }));
}
