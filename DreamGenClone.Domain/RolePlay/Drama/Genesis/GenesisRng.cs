using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using PayloadRange = DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.Range;

namespace DreamGenClone.Domain.RolePlay.Drama.Genesis;

/// <summary>
/// B-170 DATA-MODEL 6.2 / B-193 8.1 step 4: the genesis draw recorder. Every value comes from a counter-based
/// <see cref="RandomStreams"/> stream (<c>genesis.sample</c>, <c>genesis.attraction</c>, or a per-agent re-derivation
/// stream) and every draw is recorded as an <see cref="RngDraw"/>, so the same session seed reproduces the same draft
/// exactly. Pure: no clock, no <c>System.Random</c>, no I/O.
/// <para>
/// Sequential draws (<see cref="Uniform"/>, <see cref="Range"/>, ...) advance a stream one index at a time. A keyed draw
/// (<see cref="KeyedUniform"/>) addresses a counter slot derived from its purpose instead, so its value is independent
/// of how many draws happened before it and of the order pairs were derived in; it is recorded in the same
/// <see cref="Draws"/> list, with the same stream/index/value/purpose shape.
/// </para>
/// </summary>
public sealed class GenesisRng
{
    public const string SampleStream = "genesis.sample";
    public const string ClickStream = "genesis.click";

    private readonly ulong _streamSeed;
    private readonly SortedDictionary<string, long> _nextIndex = new(StringComparer.Ordinal);
    private readonly List<RngDraw> _draws = new();

    public GenesisRng(long seedValue)
    {
        _streamSeed = (ulong)seedValue;
    }

    /// <summary>
    /// Restores a recorder from draws already made (a proposal applied to a draft must continue the same stream
    /// indexes, not restart them, or the same seed would draw different values).
    /// </summary>
    public GenesisRng(long seedValue, IReadOnlyList<RngDraw> existingDraws)
    {
        _streamSeed = (ulong)seedValue;
        foreach (var draw in existingDraws)
        {
            if (!_nextIndex.TryGetValue(draw.StreamName, out var next) || draw.Index >= next)
            {
                _nextIndex[draw.StreamName] = draw.Index + 1;
            }

            _draws.Add(draw);
        }
    }

    /// <summary>Every draw in the order it was made.</summary>
    public IReadOnlyList<RngDraw> Draws => _draws;

    /// <summary>The next index per stream (DATA-MODEL 6.1 <c>rng: SortedDictionary&lt;streamName, nextIndex&gt;</c>).</summary>
    public SortedDictionary<string, long> NextIndexes()
    {
        var result = new SortedDictionary<string, long>(StringComparer.Ordinal);
        foreach (var pair in _nextIndex)
        {
            result[pair.Key] = pair.Value;
        }

        return result;
    }

    public decimal Uniform(string stream, string purpose)
    {
        var streamSeed = RandomStreams.StreamSeed(_streamSeed, stream);
        var index = NextIndex(stream);
        var value = RandomStreams.Uniform(RandomStreams.Draw(streamSeed, index));
        _draws.Add(new RngDraw(stream, index, value, purpose));
        return value;
    }

    /// <summary>
    /// A counter-addressed uniform draw: <paramref name="index"/> is chosen by the caller (typically from the purpose's
    /// hash), not advanced sequentially. The draw is still a real <see cref="RandomStreams"/> draw and is recorded with
    /// its stream, index, value, and purpose.
    /// <para>
    /// Recording is idempotent: asking again for an already-recorded (stream, index, purpose) returns the recorded value
    /// without appending a second draw, so a draft edit that re-derives the same values cannot duplicate the journal.
    /// A different purpose at an index already used is a key collision and is refused rather than silently sharing one
    /// draw between two pairs.
    /// </para>
    /// </summary>
    public decimal KeyedUniform(string stream, long index, string purpose)
    {
        if (index < 0)
        {
            throw new DramaConfigurationException(
                "GEN-007",
                $"A keyed genesis draw on '{stream}' needs a non-negative index ({purpose}).");
        }

        var streamSeed = RandomStreams.StreamSeed(_streamSeed, stream);
        var value = RandomStreams.Uniform(RandomStreams.Draw(streamSeed, index));
        foreach (var draw in _draws)
        {
            if (draw.Index != index || !string.Equals(draw.StreamName, stream, StringComparison.Ordinal))
            {
                continue;
            }

            if (!string.Equals(draw.Purpose, purpose, StringComparison.Ordinal))
            {
                throw new DramaConfigurationException(
                    "GEN-007",
                    $"Two genesis draws address '{stream}' index {index}: '{draw.Purpose}' and '{purpose}'. The "
                    + "addressing key collided; re-roll the session seed.");
            }

            return draw.Value;
        }

        _draws.Add(new RngDraw(stream, index, value, purpose));
        if (!_nextIndex.TryGetValue(stream, out var next) || index >= next)
        {
            _nextIndex[stream] = index + 1;
        }

        return value;
    }

    /// <summary>Uniform integer in <c>[0, count)</c>; throws when the range is empty.</summary>
    public int Index(int count, string stream, string purpose)
    {
        if (count <= 0)
        {
            throw new DramaConfigurationException("GEN-007", $"Cannot draw an index from an empty range on '{stream}' ({purpose}).");
        }

        var uniform = Uniform(stream, purpose);
        var index = (int)(uniform * count);
        if (index >= count)
        {
            index = count - 1;
        }

        return index;
    }

    /// <summary>Uniform integer in <c>[min, max]</c>.</summary>
    public int Count(int min, int max, string stream, string purpose)
    {
        if (min < 0 || max < min)
        {
            throw new DramaConfigurationException("GEN-007", $"Invalid count range [{min}, {max}] on '{stream}' ({purpose}).");
        }

        var width = max - min + 1;
        return min + Index(width, stream, purpose);
    }

    /// <summary>A weighted categorical draw over the supplied weights (must be non-negative with a positive total).</summary>
    public int WeightedIndex(IReadOnlyList<decimal> weights, string stream, string purpose)
    {
        if (weights.Count == 0)
        {
            throw new DramaConfigurationException("GEN-007", $"Cannot draw from an empty weighted set on '{stream}' ({purpose}).");
        }

        var total = 0m;
        foreach (var weight in weights)
        {
            if (weight < 0m)
            {
                throw new DramaConfigurationException("GEN-007", $"Negative weight {weight} on '{stream}' ({purpose}).");
            }

            total += weight;
        }

        if (total <= 0m)
        {
            throw new DramaConfigurationException("GEN-007", $"Weights on '{stream}' ({purpose}) sum to zero.");
        }

        var target = Uniform(stream, purpose) * total;
        var cumulative = 0m;
        for (var i = 0; i < weights.Count; i++)
        {
            cumulative += weights[i];
            if (target < cumulative)
            {
                return i;
            }
        }

        return weights.Count - 1;
    }

    /// <summary>
    /// Weighted sampling without replacement: returns <paramref name="count"/> distinct pool indexes. Used for the
    /// desire and fantasy tag sets (B-193 3.1).
    /// </summary>
    public IReadOnlyList<int> WeightedDistinct(
        IReadOnlyList<TagWeight> pool,
        int count,
        string stream,
        string purpose)
    {
        if (count < 0 || count > pool.Count)
        {
            throw new DramaConfigurationException(
                "GEN-007",
                $"Cannot draw {count} distinct tag(s) from a pool of {pool.Count} on '{stream}' ({purpose}).");
        }

        var remaining = new List<int>(pool.Count);
        for (var i = 0; i < pool.Count; i++)
        {
            remaining.Add(i);
        }

        var chosen = new List<int>(count);
        for (var pick = 0; pick < count; pick++)
        {
            var weights = new List<decimal>(remaining.Count);
            foreach (var index in remaining)
            {
                var weight = pool[index].Weight;
                if (weight < 0m)
                {
                    throw new DramaConfigurationException(
                        "GEN-007",
                        $"Negative tag weight {weight} for '{pool[index].Tag}' on '{stream}' ({purpose}).");
                }

                weights.Add(weight);
            }

            var pickIndex = WeightedIndex(weights, stream, purpose + ":pick" + pick);
            chosen.Add(remaining[pickIndex]);
            remaining.RemoveAt(pickIndex);
        }

        return chosen;
    }

    /// <summary>A uniform decimal in <c>[min, max]</c> rounded to the registry precision (2).</summary>
    public decimal Range(decimal min, decimal max, string stream, string purpose)
    {
        if (min > max)
        {
            throw new DramaConfigurationException("GEN-007", $"Range [{min}, {max}] is inverted on '{stream}' ({purpose}).");
        }

        var value = min + ((max - min) * Uniform(stream, purpose));
        return decimal.Round(value, 2, MidpointRounding.ToEven);
    }

    public decimal Range(PayloadRange range, string stream, string purpose)
        => Range(range.Min, range.Max, stream, purpose);

    /// <summary>The index of the most recent draw on a stream (used for provenance badges).</summary>
    public long LastIndex(string stream)
    {
        if (!_nextIndex.TryGetValue(stream, out var next))
        {
            throw new DramaConfigurationException("GEN-007", $"No genesis draw has been made on stream '{stream}'.");
        }

        return next - 1;
    }

    private long NextIndex(string stream)
    {
        if (!_nextIndex.TryGetValue(stream, out var index))
        {
            index = 0;
        }

        _nextIndex[stream] = index + 1;
        return index;
    }
}
