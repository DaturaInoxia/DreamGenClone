using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// B13 (2026-11-26, session f04216cc): `fling.approach` asked for *"a man she has never had and makes the first move"* with no
/// name in it, so the writer sent Becky to a background guest (Dana) instead of the bound man - and the facts kept pointing at
/// Dean. The contract must say WHO the other man is on every beat of this kind, because that is where the defect lives; a repair
/// instruction cannot prevent it.
/// </summary>
public sealed class OtherManTargetClauseTests
{
    [Fact]
    public void ABeatAboutTheOtherMan_NamesHimAndSaysNobodyElseIsAParty()
    {
        var positions = Build("fling.approach", tags: ["agenda:pursue", "theme:fling"]);

        var include = string.Join(" ", positions[0].Contract.MustInclude);
        Assert.Contains("the other man is Dean", include, StringComparison.Ordinal);
        Assert.Contains("she is drawn to HIM", include, StringComparison.Ordinal);
        Assert.Contains("background - present, not a party", include, StringComparison.Ordinal);

        var mustNot = string.Join(" ", positions[0].Contract.MustNot);
        Assert.Contains("given to someone other than the other man", mustNot, StringComparison.Ordinal);
    }

    [Fact]
    public void TheClauseReachesEveryPositionOfTheBeat()
    {
        var positions = Build("om.flirt", tags: ["agenda:pursue"]);

        Assert.All(
            positions,
            position => Assert.Contains(
                "the other man is Dean",
                string.Join(" ", position.Contract.MustInclude),
                StringComparison.Ordinal));
    }

    [Fact]
    public void AnActWithContentOm_NamesTheOtherManWithoutAnAgendaPursueTag()
    {
        // B.2 (2026-12-16): the ladder acts are acts, not the other man's approach. They carry content:om for the
        // other-man subject; agenda:pursue no longer has to be overloaded onto every act.
        var positions = Build("act.gaze", tags: ["ladder", "content:om"]);

        var include = string.Join(" ", positions[0].Contract.MustInclude);
        Assert.Contains("the other man is Dean", include, StringComparison.Ordinal);
        Assert.Contains("she is drawn to HIM", include, StringComparison.Ordinal);
    }

    [Fact]
    public void ABeatThatMerelyHasHimPresent_DoesNotClaimHeIsTheOneSheWants()
    {
        // A husband beat has no other-man subject; telling the writer "he is the one she is drawn to" would be a different bug.
        var positions = Build("husband.check-in", tags: ["agenda:couple-time"]);

        var include = string.Join(" ", positions[0].Contract.MustInclude);
        Assert.DoesNotContain("she is drawn to HIM", include, StringComparison.Ordinal);
    }

    private static IReadOnlyList<PositionPlan> Build(string entryId, IReadOnlyList<string> tags)
    {
        var storylet = DramaFixtures.MakeStorylet(
            entryId,
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            tags: tags);

        return ContractBuilder.Build(new ContractRequest(
            storylet,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                [DramaRoles.Wife] = "becky",
                [DramaRoles.Other] = "dean",
            },
            [],
            [],
            PrologueBuilder.Tempo,
            "tempo.steady",
            1,
            [],
            new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
            {
                ["becky"] = AgentControl.Engine,
                ["dean"] = AgentControl.Engine,
            },
            AgentDisplayNames: new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["becky"] = "Becky",
                ["dean"] = "Dean",
            })).Positions;
    }
}
