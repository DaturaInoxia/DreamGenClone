using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-379 S3: the ONE explicit path for the encounter frame's <see cref="StartRungMode"/> preference. It is a ranking
/// preference on an eligible act, never a gate: every factor is positive, an ineligible or non-act candidate is untouched,
/// and the act's own state gates still decide what may play (the design §6 contract).
/// <list type="bullet">
/// <item><b>Any</b> — no start-rung preference: every state-admitted act keeps its own weight.</item>
/// <item><b>State</b> — prefer the band the current state opens (the deepest state-admitted band in this pool); lower
/// admitted bands keep their own weight. The state itself is the only shape.</item>
/// <item><b>Low</b> — prefer lower bands for a slow build (the deeper the band, the less the preference).</item>
/// <item><b>High</b> — prefer higher state-admitted bands for urgency (the deeper the band, the more the preference).</item>
/// </list>
/// <para>
/// The selector scales the candidate's interest (and so its salience and the director's utility) by the factor; this type
/// is the only place the four modes are interpreted, so selector, director and tests cannot drift apart. A missing mode
/// (a fixture/preview that assembles no frame) means no preference; an undefined enum value is a named
/// <c>DRAMA-CFG-002</c>, never a silent default. **D-390:** while an agent has a legal display candidate, the agent
/// policy does not apply the frame's start-rung preference to that agent's ladder acts — the display is the encounter's
/// entry and the D-182 own-pleasure alignment decides that choice. The preference resumes when no display is offered.
/// The selector's baseline scaling is unchanged; the manager's pick is the law.
/// </para>
/// </summary>
public static class StartRungRanking
{
    /// <summary>The strongest extra weight a low start gives the lowest band (and a high start the highest band).</summary>
    public const decimal Gradient = 1.5m;

    /// <summary>The extra weight the State mode gives the band the current state opens.</summary>
    public const decimal StateFrontierBoost = 1.5m;

    /// <summary>Validates the mode by name; a value outside the authored enum is a configuration failure.</summary>
    public static void EnsureDefined(StartRungMode mode)
    {
        if (!Enum.IsDefined(mode))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='EncounterFrame' field 'startRungMode': '{mode}' is not a start-rung mode (any, state, low, high). "
                + "The frame's preference is always one authored mode; no default is substituted.");
        }
    }

    /// <summary>The deepest band among the supplied act codes (0 when none carries a band).</summary>
    public static int StateBandOf(IEnumerable<string?> codes)
    {
        ArgumentNullException.ThrowIfNull(codes);
        var deepest = 0;
        foreach (var code in codes)
        {
            if (ActRungs.BandOf(code) is int band && band > deepest)
            {
                deepest = band;
            }
        }

        return deepest;
    }

    /// <summary>
    /// The multiplier the mode gives one act code in the current eligible pool. Non-acts (a finish, a display, a world
    /// beat) have no band and always return 1. Every returned factor is >= 1: the preference can only raise a candidate,
    /// so no mode can turn into a gate.
    /// </summary>
    /// <param name="mode">The frame's authored mode.</param>
    /// <param name="code">The candidate's intimacy-step code, or null when the beat is not an act.</param>
    /// <param name="stateBand">The deepest band the current state opens; read only by <see cref="StartRungMode.State"/>.</param>
    public static decimal Factor(StartRungMode mode, string? code, int stateBand = 0)
    {
        EnsureDefined(mode);
        if (ActRungs.BandOf(code) is not int band)
        {
            return 1m;
        }

        return mode switch
        {
            StartRungMode.Any => 1m,
            StartRungMode.State => stateBand > 0 && band == stateBand ? 1m + StateFrontierBoost : 1m,
            StartRungMode.Low => 1m + Gradient * (8 - band),
            StartRungMode.High => 1m + Gradient * (band - 1),
            _ => throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='EncounterFrame' field 'startRungMode': '{mode}' is not a start-rung mode (any, state, low, high)."),
        };
    }

    /// <summary>The factor for an optional mode (absent, no preference) — validates when present.</summary>
    public static decimal FactorOrOne(StartRungMode? mode, string? code, int stateBand = 0)
        => mode is { } value ? Factor(value, code, stateBand) : 1m;
}
