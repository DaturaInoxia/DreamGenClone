using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Journal;

/// <summary>
/// D-338 (2026-12-13, session `45e7a979` steps 12-18: *"THERE IN THE KITCHEN?"*). A prose movement may not walk a
/// PRINCIPAL out of the place the beat staged unless the beat's own plan moved them. A display beat had her "leave" to the
/// hallway, a discovery beat walked her on to the kitchen, and the act opened there.
/// </summary>
public sealed class PairPlacementIntegrityTests
{
    private const string Wife = "becky";
    private const string Husband = "ken";
    private const string Guest = "guest-1";
    private static readonly string[] Principals = [Wife, Husband];

    [Fact]
    public void AProseMoveThatWalksAPrincipalOutOfTheStagedPlace_IsDropped()
    {
        var placed = Map((Wife, "den"), (Husband, "den"));
        var moves = new[] { Move(Wife, "hallway") };

        var result = PairPlacementIntegrity.Filter(
            moves,
            placed,
            "den",
            Planned([], []),
            Ids(Principals),
            beatMovers: Ids([]),
            worldMovement: false);

        var dropped = Assert.Single(result.Dropped);
        Assert.Equal(Wife, dropped.AgentId);
        Assert.Empty(result.Kept);
        Assert.Contains(PairPlacementIntegrity.Code, Assert.Single(result.Notes), StringComparison.Ordinal);
    }

    [Fact]
    public void ABeatThatDeclaresAMove_MayMoveThePrincipal()
    {
        var placed = Map((Wife, "den"), (Husband, "den"));
        var moves = new[] { Move(Wife, "kitchen") };

        var result = PairPlacementIntegrity.Filter(
            moves,
            placed,
            "den",
            Planned([], []),
            Ids(Principals),
            beatMovers: Ids([Wife]),
            worldMovement: false);

        Assert.Empty(result.Dropped);
        Assert.Single(result.Kept);
    }

    [Fact]
    public void APrincipalThePlanItselfMoved_IsNotHeld()
    {
        var placed = Map((Wife, "den"));
        var moves = new[] { Move(Wife, "kitchen") };

        var result = PairPlacementIntegrity.Filter(
            moves,
            placed,
            "den",
            Planned([Wife], []),
            Ids(Principals),
            beatMovers: Ids([]),
            worldMovement: false);

        Assert.Empty(result.Dropped);
        Assert.Single(result.Kept);
    }

    [Fact]
    public void ABackgroundGuest_IsNotThePair_AndIsLeftToThePresenceRules()
    {
        var placed = Map((Wife, "den"), (Guest, "den"));
        var moves = new[] { Move(Guest, "kitchen") };

        var result = PairPlacementIntegrity.Filter(
            moves,
            placed,
            "den",
            Planned([], []),
            Ids(Principals),
            beatMovers: Ids([]),
            worldMovement: false);

        Assert.Empty(result.Dropped);
        Assert.Single(result.Kept);
    }

    [Fact]
    public void AFollowBeat_MovesOnlyTheHusband_SoTheWifeCannotBeWalkedOut()
    {
        // D-347 (2026-12-13, session fd688454 step 17): the follow's own effect is move_to('husband', 'wife'); treating the
        // whole beat as a move let the prose walk the pair out to the garden on a beat planned in the hallway.
        var placed = Map((Wife, "hallway"), (Husband, "den"));
        var moves = new[] { Move(Wife, "garden") };

        var result = PairPlacementIntegrity.Filter(
            moves,
            placed,
            "hallway",
            Planned([], []),
            Ids(Principals),
            Ids([Husband]),
            worldMovement: false);

        Assert.Empty(result.Kept);
        Assert.Single(result.Dropped);
    }

    private static MoveUpdate Move(string agentId, string? locationId) => new(agentId, locationId);

    private static IReadOnlyDictionary<string, string?> Map(params (string AgentId, string? LocationId)[] entries)
    {
        var map = new SortedDictionary<string, string?>(StringComparer.Ordinal);
        foreach (var entry in entries)
        {
            map[entry.AgentId] = entry.LocationId;
        }

        return map;
    }

    private static IReadOnlySet<string> Planned(string[] arrived, string[] moves)
        => new HashSet<string>(arrived.Concat(moves), StringComparer.Ordinal);

    private static IReadOnlySet<string> Ids(string[] ids)
        => new HashSet<string>(ids, StringComparer.Ordinal);
}
