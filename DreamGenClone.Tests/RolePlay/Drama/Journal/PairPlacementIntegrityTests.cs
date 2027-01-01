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
            Bindings(),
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
            Bindings(),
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
            Bindings(),
            "den",
            Planned([Wife], []),
            Ids(Principals),
            beatMovers: Ids([]),
            worldMovement: false);

        Assert.Empty(result.Dropped);
        Assert.Single(result.Kept);
    }

    [Fact]
    public void AProseMoveCannotPutAPlanMoverBackIntoTheStagedPlace()
    {
        // D-621g: withdraw moves the husband out; a prose `moved` back to the pair's room must not undo it.
        var placed = Map((Wife, "den"), (Husband, "garden"));
        var moves = new[] { Move(Husband, "den") };

        var result = PairPlacementIntegrity.Filter(
            moves,
            placed,
            Bindings(),
            "den",
            Planned([], [Husband]),
            Ids(Principals),
            beatMovers: Ids([]),
            worldMovement: false);

        var dropped = Assert.Single(result.Dropped);
        Assert.Equal(Husband, dropped.AgentId);
        Assert.Empty(result.Kept);
    }

    [Fact]
    public void AProseMoveCannotPutAWithdrawnPrincipalBackIntoThePairRoom()
    {
        // D-621 R2-06: give-the-room/retire-early withdraw the husband from his own room while the pair is elsewhere.
        // His scene is his own room; a prose return to the pair's room ("den") must be dropped even though the staged
        // place is "hallway".
        var placed = Map((Wife, "den"), (Guest, "den"), (Husband, "garden"));
        var moves = new[] { Move(Husband, "den") };

        var result = PairPlacementIntegrity.Filter(
            moves,
            placed,
            Bindings(),
            "hallway",
            Planned([], [Husband]),
            Ids(Principals),
            beatMovers: Ids([]),
            worldMovement: false);

        var dropped = Assert.Single(result.Dropped);
        Assert.Equal(Husband, dropped.AgentId);
        Assert.Equal("den", dropped.LocationId);
        Assert.Empty(result.Kept);
        Assert.Contains(PairPlacementIntegrity.Code, Assert.Single(result.Notes), StringComparison.Ordinal);
    }

    [Fact]
    public void AProseMoveCannotReturnAWithdrawnPrincipalToABoundOtherPartnersRoom()
    {
        var placed = Map((Wife, "garden"), (Guest, "den"), (Husband, "kitchen"));
        var moves = new[] { Move(Husband, "den") };

        var result = PairPlacementIntegrity.Filter(
            moves,
            placed,
            Bindings(),
            "hallway",
            Planned([], [Husband]),
            Ids(Principals),
            beatMovers: Ids([]),
            worldMovement: false);

        Assert.Equal(Husband, Assert.Single(result.Dropped).AgentId);
        Assert.Empty(result.Kept);
    }

    [Fact]
    public void AWithdrawnPrincipalMayMoveToARoomThatIsNotThePairRoom()
    {
        var placed = Map((Wife, "den"), (Guest, "den"), (Husband, "garden"));
        var moves = new[] { Move(Husband, "kitchen") };

        var result = PairPlacementIntegrity.Filter(
            moves,
            placed,
            Bindings(),
            "hallway",
            Planned([], [Husband]),
            Ids(Principals),
            beatMovers: Ids([]),
            worldMovement: false);

        Assert.Empty(result.Dropped);
        Assert.Single(result.Kept);
    }

    [Fact]
    public void APlanMoverAlreadyInThePairRoom_IsNotHeld()
    {
        var placed = Map((Wife, "den"), (Guest, "den"), (Husband, "den"));
        var moves = new[] { Move(Husband, "den") };

        var result = PairPlacementIntegrity.Filter(
            moves,
            placed,
            Bindings(),
            "hallway",
            Planned([], [Husband]),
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
            Bindings(),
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
            Bindings(),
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

    private static IReadOnlyDictionary<string, string> Bindings(
        string? wife = Wife,
        string? other = Guest,
        string? husband = Husband)
    {
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal);
        if (wife is not null)
        {
            bindings[DramaRoles.Wife] = wife;
        }

        if (other is not null)
        {
            bindings[DramaRoles.Other] = other;
        }

        if (husband is not null)
        {
            bindings[DramaRoles.Husband] = husband;
        }

        return bindings;
    }
}
