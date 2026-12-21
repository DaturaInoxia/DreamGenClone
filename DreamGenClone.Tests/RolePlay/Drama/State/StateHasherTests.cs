using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.State;

public sealed class StateHasherTests
{
    private enum TestKind { First, Second }

    private sealed record SampleState(string Name, decimal Ratio, TestKind Kind);

    [Fact]
    public void Hash_Is64CharLowercaseHex()
    {
        var hash = StateHasher.Compute(new SampleState("a", 1.5m, TestKind.First));
        Assert.Matches("^[0-9a-f]{64}$", hash);
    }

    [Fact]
    public void Hash_IsDeterministic()
    {
        var a = StateHasher.Compute(new SampleState("a", 1.5m, TestKind.First));
        var b = StateHasher.Compute(new SampleState("a", 1.5m, TestKind.First));
        Assert.Equal(a, b);
    }

    [Fact]
    public void Hash_IsKeyOrderIndependent()
    {
        var ordered = new SortedDictionary<string, int>(StringComparer.Ordinal)
        {
            ["z"] = 1,
            ["a"] = 2,
        };
        var reversed = new SortedDictionary<string, int>(StringComparer.Ordinal)
        {
            ["a"] = 2,
            ["z"] = 1,
        };

        var hashOrdered = StateHasher.Compute(ordered);
        var hashReversed = StateHasher.Compute(reversed);
        Assert.Equal(hashOrdered, hashReversed);
    }

    [Fact]
    public void Enums_SerializeAsStrings()
    {
        // DATA-MODEL section 0: enums as strings (their name), matching "enums stored as name" in the DB.
        var json = JsonSerializer.Serialize(new SampleState("a", 1m, TestKind.Second), DramaJson.Options);
        Assert.Contains("\"Second\"", json);
        Assert.DoesNotContain("\"kind\":1", json);
    }

    [Fact]
    public void Decimal_UsesInvariantDot()
    {
        var json = JsonSerializer.Serialize(new SampleState("a", 1.5m, TestKind.First), DramaJson.Options);
        Assert.Contains("1.5", json);
        Assert.DoesNotContain("1,5", json);
    }

    [Fact]
    public void RoundTrip_PreservesValue()
    {
        var state = new SampleState("s", 2.25m, TestKind.Second);
        var json = JsonSerializer.Serialize(state, DramaJson.Options);
        var back = JsonSerializer.Deserialize<SampleState>(json, DramaJson.Options);

        Assert.NotNull(back);
        Assert.Equal("s", back.Name);
        Assert.Equal(2.25m, back.Ratio);
        Assert.Equal(TestKind.Second, back.Kind);
    }
}
