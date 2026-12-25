using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-317 / D-316 W8 (operator 2026-12-11): a concealed watcher is not an audience. The scene kind and the "pair alone"
/// reading are the PAIR's belief — a hidden husband is physically in the room, but nobody outside his cover can see him,
/// so counting him turned the pair's private scene into a facade and their brief from hidden to exposed. The engine may
/// not read the truth over their belief.
/// </summary>
public sealed class WatcherVisibilityTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";
    private const string Place = DramaFixtures.LivingRoom;

    private static readonly ActSituationTable Table = ActSituationTable.From(
        DramaFixtures.ActSituations().ToDictionary(pair => pair.Id, pair => pair.Payload, StringComparer.Ordinal));

    [Fact]
    public void AConcealedHusband_IsNotAnAudience()
    {
        var facts = FactsOf(HusbandConcealed());
        var derived = ActSituationDerivation.Facts(Wife, Other, Husband, Presence(husbandConcealed: true), facts, 90m, false, false, publicCovered: false);

        Assert.True(derived.NobodyElsePresent);
        Assert.False(derived.HusbandPresent);
        Assert.Equal(ActSituationKind.Private, ActSituationDerivation.Derive(Table, derived));
    }

    [Fact]
    public void AVisibleHusband_StillMakesTheSceneAFacade()
    {
        var facts = ConcealmentState.None();
        var derived = ActSituationDerivation.Facts(Wife, Other, Husband, Presence(husbandConcealed: false), facts, 90m, false, false, publicCovered: false);

        Assert.False(derived.NobodyElsePresent);
        Assert.True(derived.HusbandPresent);
        Assert.Equal(ActSituationKind.Facade, ActSituationDerivation.Derive(Table, derived));
    }

    [Fact]
    public void APairUnderTheirOwnCover_StillCountAsThePair()
    {
        // The pair hidden together: they are the scene, so they count even though they are concealed from everyone else.
        // He is elsewhere in this beat, so there is no third party to see.
        var facts = FactsOf(DramaFixtures.MakeFact("f-cover", "cover", 1200, ("a", Wife), ("b", Other), ("kind", "blanket")));
        var derived = ActSituationDerivation.Facts(
            Wife,
            Other,
            Husband,
            Presence(husbandConcealed: false, pairConcealed: true, husbandPresent: false),
            facts,
            90m,
            coverInForce: true,
            slippedAway: false,
            publicCovered: false);

        Assert.True(derived.NobodyElsePresent);
        Assert.False(derived.HusbandPresent);
    }

    [Fact]
    public void PairAlone_IsBrokenOnlyByAVisibleThirdParty()
    {
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent(Wife, DramaRoles.Wife, location: Place),
                DramaFixtures.Agent(Other, DramaRoles.Other, location: Place),
                DramaFixtures.Agent(Husband, DramaRoles.Husband, location: Place),
            ],
            facts: [HusbandConcealed()]);

        // Hidden in the room: still "alone" for the pair, which is their belief.
        Assert.True(ActSituationDerivation.PairAlone(state, Wife, Other));

        // Not hidden: a third party in the room and the pair are not alone.
        var visibleState = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent(Wife, DramaRoles.Wife, location: Place),
                DramaFixtures.Agent(Other, DramaRoles.Other, location: Place),
                DramaFixtures.Agent(Husband, DramaRoles.Husband, location: Place),
            ],
            facts: []);

        Assert.False(ActSituationDerivation.PairAlone(visibleState, Wife, Other));

        // Elsewhere is alone.
        var away = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent(Wife, DramaRoles.Wife, location: Place),
                DramaFixtures.Agent(Other, DramaRoles.Other, location: Place),
                DramaFixtures.Agent(Husband, DramaRoles.Husband, location: DramaFixtures.Kitchen),
            ],
            facts: []);

        Assert.True(ActSituationDerivation.PairAlone(away, Wife, Other));
    }

    private static Fact HusbandConcealed()
        => DramaFixtures.MakeFact("f-concealed", "concealed", 1200, ("agent", Husband), ("cover", "dark"));

    private static ConcealmentState FactsOf(params Fact[] facts) => ConcealmentState.InForce(facts);

    private static IReadOnlyList<AgentPresence> Presence(bool husbandConcealed, bool pairConcealed = false, bool husbandPresent = true)
        => [
            new AgentPresence(Wife, "Becky", Present: true, Concealed: pairConcealed, ConcealmentGroup: pairConcealed ? "g-cover" : null, LocationId: Place),
            new AgentPresence(Other, "Dean", Present: true, Concealed: pairConcealed, ConcealmentGroup: pairConcealed ? "g-cover" : null, LocationId: Place),
            new AgentPresence(Husband, "Ken", Present: husbandPresent, Concealed: husbandConcealed, ConcealmentGroup: husbandConcealed ? "g-concealed" : null, LocationId: husbandPresent ? Place : DramaFixtures.Kitchen),
        ];
}
