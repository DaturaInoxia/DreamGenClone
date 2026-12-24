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

    [Fact]
    public void LegacyV1DramaStateAndBeliefWithoutOptionalEvidenceOrArcs_HashByteIdentically()
    {
        var belief = new Belief("ken", "told(a=dean,b=ken)", true, 0.9m, 2, "dean", string.Empty, "f-1");
        var beliefJson = JsonSerializer.Serialize(belief, DramaJson.Options);
        Assert.DoesNotContain("\"evidence\"", beliefJson, StringComparison.Ordinal);

        var state = DramaFixtures.State();
        var stateJson = JsonSerializer.Serialize(state, DramaJson.Options);
        Assert.DoesNotContain("\"arcs\"", stateJson, StringComparison.Ordinal);
        var fromLegacy = JsonSerializer.Deserialize<DramaState>(stateJson, DramaJson.Options);
        Assert.NotNull(fromLegacy);
        Assert.Null(fromLegacy!.Arcs);
        Assert.Equal(StateHasher.Compute(state), StateHasher.Compute(fromLegacy));

        // When Arcs is populated, JsonPropertyOrder places "arcs" strictly between "facts" (8) and "cooldowns" (10).
        var withArcs = state with { Arcs = [] };
        var withArcsJson = JsonSerializer.Serialize(withArcs, DramaJson.Options);
        var factsAt = withArcsJson.IndexOf("\"facts\":", StringComparison.Ordinal);
        var arcsAt = withArcsJson.IndexOf("\"arcs\":", StringComparison.Ordinal);
        var cooldownsAt = withArcsJson.IndexOf("\"cooldowns\":", StringComparison.Ordinal);
        Assert.True(factsAt >= 0 && arcsAt > factsAt && cooldownsAt > arcsAt);
    }
}
