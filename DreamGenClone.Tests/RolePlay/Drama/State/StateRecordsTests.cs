using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.State;

public sealed class StateRecordsTests
{
    [Fact]
    public void AgentRuntime_With_ProducesNewRecord_AndPreservesOriginal()
    {
        var a = new AgentRuntime(
            "becky", "wife", AgentControl.Engine, true, "Becky", null, null,
            new SortedDictionary<string, decimal>(StringComparer.Ordinal) { ["need.intimacy"] = 50m },
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            [], [], [new Limit("blood", true)], [], []);

        var b = a with { DisplayName = "Becky Updated" };

        Assert.NotEqual(a, b);
        Assert.Equal("Becky", a.DisplayName);
        Assert.Equal("Becky Updated", b.DisplayName);
    }

    [Fact]
    public void DramaState_Hash_IsStableAcrossEqualConstruction()
    {
        Assert.Equal(StateHasher.Compute(MakeState()), StateHasher.Compute(MakeState()));
    }

    [Fact]
    public void DramaState_Hash_ChangesOnMutation()
    {
        var s1 = MakeState();
        var s2 = s1 with { StepIndex = 1 };
        Assert.NotEqual(StateHasher.Compute(s1), StateHasher.Compute(s2));
    }

    [Fact]
    public void Fact_Args_SerializeAsStringOrNumber()
    {
        var fact = new Fact(
            "f1", "kissed",
            new SortedDictionary<string, object>(StringComparer.Ordinal) { ["a"] = "becky", ["count"] = 2m },
            "scenario", "Public", true, 0, 0, false, null, null);

        var json = JsonSerializer.Serialize(fact, DramaJson.Options);
        Assert.Contains("\"a\":\"becky\"", json);
        Assert.Contains("\"count\":2", json);
    }

    [Fact]
    public void DramaState_Hash_IgnoresDictionaryInsertionOrder()
    {
        var a = MakeState() with
        {
            Rng = new SortedDictionary<string, long>(StringComparer.Ordinal) { ["z"] = 1, ["a"] = 2 },
        };
        var b = MakeState() with
        {
            Rng = new SortedDictionary<string, long>(StringComparer.Ordinal) { ["a"] = 2, ["z"] = 1 },
        };

        Assert.Equal(StateHasher.Compute(a), StateHasher.Compute(b));
    }

    private static DramaState MakeState() => new(
        "session-1",
        0,
        new WorldClock(0),
        new SortedDictionary<string, AgentRuntime>(StringComparer.Ordinal),
        new SortedDictionary<string, DyadRuntime>(StringComparer.Ordinal),
        new SortedDictionary<string, CoupleRuntime>(StringComparer.Ordinal),
        new SortedDictionary<string, ReasonTrack>(StringComparer.Ordinal),
        new SortedDictionary<string, Belief>(StringComparer.Ordinal),
        new List<Fact>(),
        new List<ArcInstance>(),
        new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
        new SortedDictionary<string, long>(StringComparer.Ordinal),
        "arrangement",
        null);
}
