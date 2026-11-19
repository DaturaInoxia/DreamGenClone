using DreamGenClone.Domain.RolePlay.Drama.Random;

namespace DreamGenClone.Domain.RolePlay.Drama.Genesis;

/// <summary>
/// B-193 3.2 / ARCHITECTURE-V2 10.1: the directional attraction seed. <c>attraction(a -&gt; b)</c> is a function of
/// a's appetite and b's appeal, never two halves of one independent roll:
/// <code>
///   appetite(a)    = 0.45 * sex.libido + 0.35 * disposition.receptivity + 0.20 * uninhibited(a)
///   uninhibited(a) = mean(100 - impulseControl, 100 - guiltProneness, 100 - boundaryFirmness)
///   base(a -&gt; b)   = appeal(b) * (0.15 + 0.85 * appetite(a) / 100)
///   attraction(a-&gt;b) = clamp((base + chemistry) * marriageModifier + spread, 0, 100)
/// </code>
/// <para>
/// <see cref="Chemistry"/> evaluates the compatibility rules (W10) against a scratch copy of the dyad, so the CEL
/// chemistry is part of the derived value instead of a second, unrelated roll. <see cref="SpouseModifier"/> reads the
/// marriage dyad's closeness, trust, commitment, and resentment; every other dyad keeps a multiplier of 1.
/// <see cref="Spread"/> is the one seeded variance: a counter-addressed draw on the named <c>genesis.attraction</c>
/// stream, recorded in the seed's draw journal with its stream, index, value, and a purpose naming the directed pair,
/// just like every other genesis draw. The index is derived from the directed pair key, so it is order-independent and
/// survives a profile re-derivation unchanged. The reverse direction is a separate call with the two people swapped.
/// </para>
/// </summary>
public static class GenesisAttraction
{
    /// <summary>The named stream the seeded spread is drawn from (a counter-addressed stream, one draw per direction).</summary>
    public const string Stream = "genesis.attraction";

    // The appetite composite (B-193 3.2 / ARCHITECTURE-V2 10.1 (ii)).
    public const decimal LibidoWeight = 0.45m;
    public const decimal ReceptivityWeight = 0.35m;
    public const decimal UninhibitedWeight = 0.20m;

    // The appetite gate: low appetite still registers a little of the other person's appeal; high appetite lets all of
    // it through.
    public const decimal AppetiteFloor = 0.15m;
    public const decimal AppetiteSpan = 0.85m;

    // The marriage modifiers: being close and trusted, and being committed, raise the response; resentment poisons it.
    public const decimal SpouseBase = 0.60m;
    public const decimal SpouseClosenessTrustWeight = 0.20m;
    public const decimal SpouseCommitmentWeight = 0.25m;
    public const decimal SpouseResentmentWeight = 0.35m;
    public const decimal SpouseMin = 0.35m;
    public const decimal SpouseMax = 1.30m;

    /// <summary>The source's sexual readiness, 0-100 (the base of the derivation).</summary>
    public static decimal Appetite(AgentSeed agent)
    {
        ArgumentNullException.ThrowIfNull(agent);

        var libido = Require(agent, "sex.libido");
        var receptivity = Require(agent, "disposition.receptivity");
        var uninhibited = Uninhibited(agent);
        return decimal.Round(
            (LibidoWeight * libido) + (ReceptivityWeight * receptivity) + (UninhibitedWeight * uninhibited),
            2,
            MidpointRounding.ToEven);
    }

    /// <summary>How uninhibited the agent is: low impulse control, guilt, and boundary firmness all raise it.</summary>
    public static decimal Uninhibited(AgentSeed agent)
    {
        ArgumentNullException.ThrowIfNull(agent);

        var impulse = 100m - Require(agent, "disposition.impulseControl");
        var guilt = 100m - Require(agent, "disposition.guiltProneness");
        var boundary = 100m - Require(agent, "disposition.boundaryFirmness");
        return decimal.Round((impulse + guilt + boundary) / 3m, 2, MidpointRounding.ToEven);
    }

    /// <summary>The target's appeal, 0-100.</summary>
    public static decimal Appeal(AgentSeed agent)
    {
        ArgumentNullException.ThrowIfNull(agent);
        return Require(agent, "appeal");
    }

    /// <summary>The un-spread, un-modified base of one direction: b's appeal gated by a's appetite.</summary>
    public static decimal BaseAttraction(AgentSeed a, AgentSeed b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);

        var gate = AppetiteFloor + (AppetiteSpan * Appetite(a) / 100m);
        return decimal.Round(Appeal(b) * gate, 2, MidpointRounding.ToEven);
    }

    /// <summary>
    /// The spouse multiplier over the marriage dyad's own values: closeness and trust make the response safe,
    /// commitment sanctions it, resentment poisons it. Non-spouse dyads are not passed here.
    /// </summary>
    public static decimal SpouseModifier(SortedDictionary<string, decimal> dyadVector)
    {
        ArgumentNullException.ThrowIfNull(dyadVector);

        var closeness = Value(dyadVector, "closeness");
        var trust = Value(dyadVector, "trust");
        var commitment = Value(dyadVector, "commitment");
        var resentment = Value(dyadVector, "resentment");
        var modifier = SpouseBase
            + (SpouseClosenessTrustWeight * (closeness + trust) / 200m)
            + (SpouseCommitmentWeight * commitment / 100m)
            - (SpouseResentmentWeight * resentment / 100m);
        return ClampRange(modifier, SpouseMin, SpouseMax);
    }

    /// <summary>
    /// The purpose text that names one direction in the draw journal, e.g. <c>attraction:ken-&gt;becky</c>. It is the
    /// audit link between a recorded draw and the dyad dimension it produced.
    /// </summary>
    public static string Purpose(string a, string b) => "attraction:" + a + "->" + b;

    /// <summary>
    /// The one seeded spread, in [-clickSpread, +clickSpread], recorded as a keyed draw on <see cref="Stream"/>. The
    /// index is a pure function of the directed pair key, so its value does not depend on how many dyads exist or in
    /// what order they were derived; <paramref name="rng"/> only supplies the recorded value and appends the draw.
    /// </summary>
    public static decimal Spread(decimal clickSpread, GenesisRng rng, string a, string b)
    {
        ArgumentNullException.ThrowIfNull(rng);

        if (clickSpread < 0m)
        {
            throw new DramaConfigurationException(
                "GEN-007",
                $"GenesisClickSpread {clickSpread} cannot be negative.");
        }

        if (clickSpread == 0m)
        {
            return 0m;
        }

        var key = GenesisCollections.DirectedKey(a, b);
        var index = (long)(RandomStreams.Fnv1a64(Stream + "|" + key) & 0x7FFFFFFFUL);
        var uniform = rng.KeyedUniform(Stream, index, Purpose(a, b));
        return clickSpread * ((uniform * 2m) - 1m);
    }

    /// <summary>
    /// Derives one direction end to end. <paramref name="chemistry"/> is the compatibility-rule contribution
    /// (<see cref="Chemistry"/>); <paramref name="marriage"/> is non-null only when a and b are the couple.
    /// <paramref name="rng"/> records the direction's seeded spread as a journaled draw.
    /// </summary>
    public static decimal Derive(
        AgentSeed a,
        AgentSeed b,
        decimal chemistry,
        decimal clickSpread,
        GenesisRng rng,
        CoupleSeed? marriage,
        SortedDictionary<string, decimal> dyadVector)
    {
        ArgumentNullException.ThrowIfNull(dyadVector);

        var baseAttraction = BaseAttraction(a, b) + chemistry;
        var modifier = marriage is null ? 1m : SpouseModifier(dyadVector);
        var value = (baseAttraction * modifier) + Spread(clickSpread, rng, a.AgentId, b.AgentId);
        return decimal.Round(Clamp(value), 2, MidpointRounding.ToEven);
    }

    /// <summary>
    /// The compatibility rules' attraction contribution for one direction (W10). The rules are evaluated against a
    /// scratch copy of the dyad so the value can be recomputed on a profile change without counting twice and without
    /// writing the other dimensions of the real dyad a second time.
    /// </summary>
    public static decimal Chemistry(
        GenesisInput input,
        GenesisCelState celState,
        string a,
        string b,
        SortedDictionary<string, decimal> dyadVector)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(celState);
        ArgumentNullException.ThrowIfNull(dyadVector);

        var scratch = new SortedDictionary<string, decimal>(dyadVector, StringComparer.Ordinal)
        {
            ["attraction"] = 0m,
        };

        var key = GenesisCollections.DirectedKey(a, b);
        var hadDyad = celState.Dyads.TryGetValue(key, out var original);
        // ApplyCompatibility snapshots the dyad after each effect; give it a state entry even for a marriage dyad that
        // no origin pair created, then restore the real state.
        celState.Dyads[key] = new DyadSeed(a, b, original?.OriginTypeId, scratch, []);
        try
        {
            GenesisDraftBuilder.ApplyCompatibility(
                input,
                celState,
                new SortedDictionary<string, GenesisProvenance>(StringComparer.Ordinal),
                a,
                b,
                scratch,
                key);
        }
        finally
        {
            if (hadDyad)
            {
                celState.Dyads[key] = original!;
            }
            else
            {
                celState.Dyads.Remove(key);
            }
        }

        // The scratch vector always carries "attraction" (it was set to 0 above and every effect clamps in place).
        return scratch["attraction"];
    }

    private static decimal Require(AgentSeed agent, string dimension)
    {
        if (agent.Dimensions.TryGetValue(dimension, out var value))
        {
            return value;
        }

        throw new DramaConfigurationException(
            "GEN-003",
            $"Agent '{agent.AgentId}' has no seeded value for '{dimension}', which directional attraction needs.");
    }

    /// <summary>A directed dimension every validated dyad carries (the validator requires all of them).</summary>
    private static decimal Value(SortedDictionary<string, decimal> vector, string dimension)
        => vector[dimension];

    private static decimal Clamp(decimal value)
    {
        if (value < 0m)
        {
            return 0m;
        }

        return value > 100m ? 100m : value;
    }

    private static decimal ClampRange(decimal value, decimal min, decimal max)
    {
        if (value < min)
        {
            return min;
        }

        return value > max ? max : value;
    }
}
