using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Journal;

/// <summary>
/// Gathered-integrity guard (2026-11-30): a prose presence movement may not undo the gather the same beat declared. The
/// measured night (session 2ba96e0f beat 15) wrote <c>gathered(wife, other, husband)</c>, placed all three in the living
/// room, and then the prose moved the wife and the husband to the game room and left the other man behind -- so
/// <c>together(wife, other)</c> was false and every act storylet was refused `preconditions` for 13 beats. These proofs
/// pin the narrow rule, including the shape it must NOT touch: a beat whose own authored moves already split the trio.
/// </summary>
public sealed class GatheredIntegrityTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";
    private const string Guest = "guest-1";

    [Fact]
    public void AProseMoveThatSplitsTheGatheredTrio_IsDropped()
    {
        // The measured beat exactly: all three placed together, then the prose moves the pair away and leaves him.
        var placed = Map((Wife, "living-room"), (Other, "living-room"), (Husband, "living-room"), (Guest, "living-room"));
        var moves = new[]
        {
            Move(Wife, "game-room"),
            Move(Husband, "game-room"),
            Move(Guest, "game-room"),
        };

        var result = GatheredIntegrity.Filter([Gathered(Wife, Other, Husband)], placed, moves);

        Assert.Equal([Wife, Husband], result.Dropped.Select(move => move.AgentId).ToArray());
        var kept = Assert.Single(result.Kept);
        Assert.Equal(Guest, kept.AgentId);
        Assert.All(result.Dropped, move => Assert.Equal("game-room", move.LocationId));
        Assert.Contains(
            result.Notes,
            note => note.Contains(Wife, StringComparison.Ordinal) && note.Contains(GatheredIntegrity.Code, StringComparison.Ordinal));
    }

    [Fact]
    public void AProseMoveThatWalksAPlacedArrivalOutOfTheScene_IsDropped()
    {
        // D-331 (2026-12-13, session 1af48d4a beat 7): the trail's plan arrived the husband at the den, and the prose's
        // `moved {hallway}` ("the back hall") took the state out of the scene. The next beat's WatcherPov needs him
        // co-located, so the watcher vanished from the act without an error.
        var placed = Map((Wife, "den"), (Other, "den"), (Husband, "den"));
        var moves = new[] { Move(Husband, "hallway") };

        var result = GatheredIntegrity.Filter(
            [],
            placed,
            moves,
            placedAtScene: [Husband],
            sceneLocationId: "den");

        var dropped = Assert.Single(result.Dropped);
        Assert.Equal(Husband, dropped.AgentId);
        Assert.Empty(result.Kept);
    }

    [Fact]
    public void AProseMoveOfAnAgentThePlanDidNotPlace_IsKept()
    {
        var placed = Map((Wife, "den"), (Other, "den"), (Husband, "hallway"));
        var moves = new[] { Move(Husband, "lobby") };

        var result = GatheredIntegrity.Filter(
            [],
            placed,
            moves,
            placedAtScene: [Wife],
            sceneLocationId: "den");

        Assert.Empty(result.Dropped);
        Assert.Single(result.Kept);
    }

    [Fact]
    public void AProseMoveThatLeavesTheGatherTrue_IsKept()
    {
        var placed = Map((Wife, "living-room"), (Other, "living-room"), (Husband, "living-room"));
        var moves = new[] { Move(Wife, "living-room") };

        var result = GatheredIntegrity.Filter([Gathered(Wife, Other, Husband)], placed, moves);

        Assert.Empty(result.Dropped);
        Assert.Single(result.Kept);
    }

    [Fact]
    public void AProseMoveThatTakesAGatheredAgentOffStage_IsDropped()
    {
        var placed = Map((Wife, "living-room"), (Other, "living-room"), (Husband, "living-room"));
        var moves = new[] { Move(Other, null) };

        var result = GatheredIntegrity.Filter([Gathered(Wife, Other, Husband)], placed, moves);

        var dropped = Assert.Single(result.Dropped);
        Assert.Equal(Other, dropped.AgentId);
        Assert.Null(dropped.LocationId);
        Assert.Contains("off-stage", Assert.Single(result.Notes), StringComparison.Ordinal);
    }

    /// <summary>
    /// The shape this guard must not touch (HusbandApproachTests): the beat's OWN authored moves already split the trio,
    /// so the gather fact is a record of the party having come together earlier and there is no room to hold them to.
    /// </summary>
    [Fact]
    public void ABeatWhoseOwnMovesAlreadySplitThem_ArmsNothing()
    {
        var placed = Map((Wife, "kitchen"), (Other, "kitchen"), (Husband, "hallway"));
        var moves = new[] { Move(Wife, "kitchen"), Move(Husband, "hallway") };

        var result = GatheredIntegrity.Filter([Gathered(Wife, Other, Husband)], placed, moves);

        Assert.Empty(result.Dropped);
        Assert.Equal(2, result.Kept.Count);
    }

    [Fact]
    public void OnlyTheAgentsTheFactNames_AreProtected()
    {
        var placed = Map((Wife, "living-room"), (Other, "living-room"), (Husband, "living-room"), (Guest, "living-room"));
        var moves = new[] { Move(Guest, "garden") };

        var result = GatheredIntegrity.Filter([Gathered(Wife, Other, Husband)], placed, moves);

        Assert.Empty(result.Dropped);
        Assert.Equal(Guest, Assert.Single(result.Kept).AgentId);
    }

    [Fact]
    public void AGatherWhoseAgentsWereNotAllPlaced_ArmsNothing()
    {
        // An off-stage agent has no room, so the fact was already not a co-presence claim this guard can enforce.
        var placed = Map((Wife, "living-room"), (Other, null), (Husband, "living-room"));
        var moves = new[] { Move(Wife, "game-room") };

        var result = GatheredIntegrity.Filter([Gathered(Wife, Other, Husband)], placed, moves);

        Assert.Empty(result.Dropped);
        Assert.Single(result.Kept);
    }

    [Fact]
    public void AFactThatIsNotAGather_ArmsNothing()
    {
        var placed = Map((Wife, "living-room"), (Other, "living-room"));
        var moves = new[] { Move(Wife, "game-room") };

        var result = GatheredIntegrity.Filter([Fact("scene-beat", ("code", "world.gather-back"))], placed, moves);

        Assert.Empty(result.Dropped);
        Assert.Single(result.Kept);
    }

    private static MoveUpdate Move(string agentId, string? locationId) => new(agentId, locationId);

    private static Dictionary<string, string?> Map(params (string Agent, string? Room)[] entries)
    {
        var map = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (var entry in entries)
        {
            map[entry.Agent] = entry.Room;
        }

        return map;
    }

    private static Fact Gathered(params string[] agents)
    {
        var args = new List<(string, string)>(agents.Length);
        var names = new[] { "a", "b", "c", "d" };
        for (var index = 0; index < agents.Length; index++)
        {
            args.Add((names[index], agents[index]));
        }

        return Fact(GatheredIntegrity.GatheredFactType, [.. args]);
    }

    private static Fact Fact(string factTypeId, params (string Key, string Value)[] args)
    {
        var sorted = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var pair in args)
        {
            sorted[pair.Key] = pair.Value;
        }

        return new Fact(
            "f-1",
            factTypeId,
            sorted,
            "Engine",
            "Public",
            true,
            240,
            15,
            false,
            null,
            null);
    }
}
