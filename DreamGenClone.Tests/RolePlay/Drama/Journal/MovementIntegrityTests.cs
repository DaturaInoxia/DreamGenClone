using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Journal;

namespace DreamGenClone.Tests.RolePlay.Drama.Journal;

/// <summary>
/// D-076 guard part 2 (2026-11-26): a movement may not contradict the close that bound the pair. The audit night's beat 9 closed
/// with "she took his hand and drew him to the steps... the sound of his steps behind her" and the extraction recorded
/// `moved{Dean -> game-room}`, so beat 10 opened with her alone and denied the close. These proofs pin the narrow rule: a follower
/// goes where the leader goes, and nothing else about movement changes.
/// </summary>
public sealed class MovementIntegrityTests
{
    private const string Wife = "becky";
    private const string Other = "dean";

    [Fact]
    public void AFollowerWhoMovesSomewhereElse_IsDropped()
    {
        // The audit night exactly: he is following her to the gate, the extraction moves him to another room.
        var facts = new List<ExtractedFact>
        {
            Following(Wife, Other),
            Moved(Wife, "gate"),
            Moved(Other, "game-room"),
        };

        var result = MovementIntegrity.Fold(facts, []);

        var dropped = Assert.Single(result.Dropped);
        Assert.Equal(Other, dropped.Movement.AgentId);
        Assert.Equal("game-room", dropped.Movement.Args["loc"]);
        Assert.Contains("gate", dropped.Reason, StringComparison.Ordinal);
        Assert.Equal(2, result.Facts.Count);
    }

    [Fact]
    public void AFollowerWhoMovesWithTheLeader_IsKept()
    {
        var facts = new List<ExtractedFact>
        {
            Led(Wife, Other),
            Moved(Wife, "gate"),
            Moved(Other, "gate"),
        };

        var result = MovementIntegrity.Fold(facts, []);

        Assert.Empty(result.Dropped);
        Assert.Equal(3, result.Facts.Count);
    }

    [Fact]
    public void AFollowerWhoseLeaderDidNotMove_IsAlsoDropped()
    {
        // She did not leave, so neither did he: a bare `moved` for him is the contradiction, not a rounding of it.
        var facts = new List<ExtractedFact>
        {
            Led(Wife, Other),
            Moved(Other, "game-room"),
        };

        var result = MovementIntegrity.Fold(facts, []);

        Assert.Single(result.Dropped);
        Assert.Single(result.Facts);
    }

    [Fact]
    public void AnUnboundPair_MovesFreely()
    {
        var facts = new List<ExtractedFact>
        {
            Moved(Wife, "gate"),
            Moved(Other, "game-room"),
        };

        var result = MovementIntegrity.Fold(facts, []);

        Assert.Empty(result.Dropped);
    }

    [Fact]
    public void TheLeader_MovesFreely()
    {
        var facts = new List<ExtractedFact>
        {
            Led(Wife, Other),
            Moved(Wife, "gate"),
            Moved(Other, "gate"),
            Moved(Wife, "car"),
        };

        var result = MovementIntegrity.Fold(facts, []);

        // The binding names her as the leader; her own movement is hers. Only the follower is held.
        Assert.Empty(result.Dropped);
    }

    private static ExtractedFact Led(string leader, string follower)
        => Fact("led", leader, ("a", leader), ("b", follower), ("how", "by the hand"));

    private static ExtractedFact Following(string leader, string follower)
        => Fact("following", follower, ("a", leader), ("b", follower));

    private static ExtractedFact Moved(string agent, string place)
        => Fact(MovementIntegrity.MovementFactType, agent, ("loc", place));

    private static ExtractedFact Fact(string factTypeId, string agentId, params (string Key, string Value)[] args)
    {
        var values = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var pair in args)
        {
            values[pair.Key] = pair.Value;
        }

        return new ExtractedFact(agentId, factTypeId, FactProvenance.Prose, "Private", null, values, 0.9m, "the close");
    }
}
