using System.Text;

namespace DreamGenClone.Domain.RolePlay.Drama.Random;

/// <summary>
/// B-170 DATA-MODEL section 0: counter-based SplitMix64 streams.
///   streamSeed = SplitMix64(sessionSeed XOR Fnv1a64(streamName))
///   draw i     = SplitMix64(streamSeed + (i + 1) * GOLDEN)
///   uniform    = (decimal)(draw >> 11) / 9007199254740992m   (in [0, 1))
/// Domain-pure: no <c>System.Random</c>, no clock, no I/O.
/// </summary>
public static class RandomStreams
{
    private const ulong Golden = 0x9E3779B97F4A7C15UL;
    private const ulong FnvOffsetBasis = 0xCBF29CE484222325UL;
    private const ulong FnvPrime = 0x100000001B3UL;

    public static ulong SplitMix64(ulong state)
    {
        var z = state + Golden;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }

    public static ulong Fnv1a64(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        var hash = FnvOffsetBasis;
        foreach (var b in Encoding.UTF8.GetBytes(value))
        {
            hash ^= b;
            hash *= FnvPrime;
        }

        return hash;
    }

    public static ulong StreamSeed(ulong sessionSeed, string streamName)
        => SplitMix64(sessionSeed ^ Fnv1a64(streamName));

    /// <summary>
    /// B-170 T-S2-40 / ARCHITECTURE-V2 section 15: the seed a step attempt draws from. Attempt 1 is the session seed
    /// itself, so the first try is exactly the session's seeded stream; every later attempt (a "retry step") mixes its
    /// attempt number into the seed, so the retried step draws new values on the same session seed and both attempts stay
    /// distinguishable in the journal.
    /// </summary>
    public static ulong AttemptSeed(ulong sessionSeed, int attempt)
    {
        if (attempt < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(attempt), attempt, "A step attempt number must be at least 1.");
        }

        if (attempt == 1)
        {
            return sessionSeed;
        }

        return SplitMix64(sessionSeed ^ SplitMix64((ulong)attempt));
    }

    public static ulong Draw(ulong streamSeed, long index)
        => SplitMix64(streamSeed + (ulong)(index + 1) * Golden);

    public static decimal Uniform(ulong draw)
        => (decimal)(draw >> 11) / 9007199254740992m;
}
