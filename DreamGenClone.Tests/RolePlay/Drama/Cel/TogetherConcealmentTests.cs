using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Cel;

/// <summary>
/// D-340 (2026-12-13, session `0b4c33f8` steps 12/17): a concealed agent is not "together" with someone who cannot perceive
/// him. Location equality alone let the hidden husband in the garden satisfy the pair's `together(husband, wife)`
/// preconditions, so husband-noticing beats were eligible for a man the pair could not see.
/// </summary>
public sealed class TogetherConcealmentTests
{
    private const string Wife = "becky";
    private const string Husband = "ken";
    private const string Dean = "dean";

    [Fact]
    public void AConcealedHusband_IsNotTogetherWithTheWife()
    {
        var state = State(
            [Wife, Husband],
            [DramaFixtures.MakeFact("c-1", "concealed", 10, ("agent", Husband), ("cover", "dark"))]);

        Assert.False(CelFunctions.Together(state, Wife, Husband));
        Assert.False(CelFunctions.Together(state, Husband, Wife));
    }

    [Fact]
    public void SeesIsOneWay_TheConcealedHusbandSeesHer_AndSheDoesNotSeeHim()
    {
        // D-351 (the D-340 consumer audit): `sees` was an alias for `together`; D-340 made that alias mutual, so "he sees
        // her" silently became "they see each other". It is co-location + one-way perception again.
        var state = State(
            [Wife, Husband],
            [DramaFixtures.MakeFact("c-1", "concealed", 10, ("agent", Husband), ("cover", "dark"))]);

        Assert.True(CelFunctions.Sees(state, Husband, Wife));
        Assert.False(CelFunctions.Sees(state, Wife, Husband));
    }

    [Fact]
    public void AConcealedHusbandAtHerPlace_IsStillCoLocated()
    {
        // D-349 (2026-12-13, session ce96016a steps 11-17): the follow's catch-up gate is the place, not visibility. After he
        // caught up, `not together(husband, wife)` stayed true (D-340 makes the concealed pair not-together) and the follow
        // fired every beat. `co-located` ignores perception, so the gate closes once he is in the room.
        var state = State(
            [Wife, Husband],
            [DramaFixtures.MakeFact("c-1", "concealed", 10, ("agent", Husband), ("cover", "dark"))]);

        Assert.False(CelFunctions.Together(state, Husband, Wife));
        Assert.True(CelFunctions.CoLocated(state, Husband, Wife));
    }

    [Fact]
    public void WithoutConcealment_ThePairAreTogether()
    {
        var state = State([Wife, Husband], []);

        Assert.True(CelFunctions.Together(state, Wife, Husband));
    }

    [Fact]
    public void APairUnderTheirOwnCover_StillPerceiveEachOther()
    {
        // The pair's own dyad cover hides them from the room, not from each other: the ladder's acts must still see them as
        // together (the W2 case).
        var state = State(
            [Wife, Dean],
            [DramaFixtures.MakeFact("cover-1", "cover", 10, ("a", Wife), ("b", Dean), ("kind", "curtain"))]);

        Assert.True(CelFunctions.Together(state, Wife, Dean));
    }

    private static ICelState State(string[] agents, IReadOnlyList<Fact> facts)
    {
        var list = new List<AgentRuntime>(agents.Length);
        foreach (var agent in agents)
        {
            list.Add(DramaFixtures.Agent(agent, agent == Husband ? DramaRoles.Husband : DramaRoles.Wife, location: "den"));
        }

        return new StateCelView(
            DramaFixtures.State(agents: list, facts: facts),
            DramaFixtures.Settings(),
            new SortedDictionary<string, decimal>(StringComparer.Ordinal),
            new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)));
    }
}
