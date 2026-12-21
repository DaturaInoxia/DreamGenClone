using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// The rung window a step may use: the operator floor/ceiling/pin after the timeframe's envelope has capped it. The
/// envelope permits, never commands (A-41): it can only lower the ceiling.
/// </summary>
public sealed record IntensityWindow(int Floor, int Ceiling);

/// <summary>
/// What ARCHITECTURE-V2 section 11 item 9 makes the rung a function of, besides the storylet's own band: the place's
/// privacy, the actors' arousal, the pair's intimacy history, and the inhibiting affect the moment carries.
/// <para>
/// The five values are read from committed state by <see cref="IntensityExecutor.ReadContext"/> and are the only inputs
/// <see cref="IntensityExecutor.Heat"/> uses. They are a plain record so the formula is testable without a catalog, and
/// so a caller can state an exact situation ("arousal 60, two prior rungs, a private room") in a test.
/// </para>
/// </summary>
/// <param name="Privacy">The scene place's privacy, 0-100 as the location vocabulary declares it.</param>
/// <param name="Arousal">The initiating actor's <c>affect.arousal</c>, 0-100.</param>
/// <param name="IntimacySteps">How many <c>intimacy-step</c> facts the pair already holds, i.e. how far up the ladder they are.</param>
/// <param name="Guilt">The initiating actor's <c>affect.guilt</c>, 0-100.</param>
/// <param name="Tension">The initiating actor's <c>affect.tension</c>, 0-100.</param>
public sealed record RungContext(decimal Privacy, decimal Arousal, int IntimacySteps, decimal Guilt, decimal Tension);

/// <summary>The resolved intensity rung plus the window and the storylet band it was resolved from.</summary>
public sealed record IntensityDecision(
    int Rung,
    IntensityRung Definition,
    IntensityWindow Window,
    IntensityBand Band);

/// <summary>
/// B-170 T-S2-32 / ARCHITECTURE-V2 section 11 item 9: the intensity executor. <b>A-41:</b>
/// <c>rung = f(storylet band, privacy, arousal, the pair's intimacy history, affect)</c>, clamped by the timeframe's
/// <c>intensityEnvelope</c> ceiling for the current clock and by the operator's ceiling (and pin).
/// <para>
/// <b>The implemented formula</b> (all inputs 0-1 except the history count, which is a count of prior rungs):
/// <code>
/// arousal   a = context.Arousal / 100
/// history   h = min(context.IntimacySteps, 3) / 3         // three rungs = "they are already lovers"
/// privacy   p = context.Privacy / 100
/// inhibit   i = (context.Guilt + context.Tension) / 200   // 0 confident, 1 consumed by guilt and tension
///
/// heat = clamp( 0.30                 // the baseline heat of any moment that got selected
///             + 0.45 * a             // aroused actors run hotter
///             + 0.20 * h             // a pair with a history runs hotter than a pair with none
///             + 0.25 * p * (0.5 + 0.5 * a)   // privacy only matters between aroused people
///             - 0.35 * i,            // guilt and tension inhibit; this is the only negative term
///             0, 1)
///
/// rung = clamp(band.Min + round(heat * (band.Max - band.Min)), band.Min, min(band.Max, window.Ceiling))
/// </code>
/// <c>heat = 1</c> reproduces the previous rule exactly (<c>min(band.Max, envelope)</c>); <c>heat = 0</c> sits at the
/// bottom of the storylet's band. The band is still never exceeded in either direction (content, not the envelope, owns
/// how far a situation can go), and the operator's <b>floor</b> never pushes a storylet above its own band; it acts
/// through the envelope fit at selection time (a storylet whose band sits entirely below the floor has fit 0 and is not
/// drawn). It never reads an arc recognizer (I-18).
/// </para>
/// <para>
/// A storylet whose band is a single rung (<c>Min == Max</c>) is unaffected by heat by construction. That is a property of
/// the content, not of this executor. The <c>ladder.*</c> family is deliberately NOT authored that way: its
/// <c>IntensityBand</c> is <c>[content level, content level + 2]</c> (see <c>LadderConverter.BandOf</c>), because a rung's
/// band states how explicit the beat's CONTENT is, not its ordinal position in the chain, and heat then decides the
/// register the same moment is written in. A degenerate ladder band made the rung a function of the chain index, so a
/// 20-25 beat night could never render above rung 1.
/// </para>
/// </summary>
public static class IntensityExecutor
{
    /// <summary>How many prior <c>intimacy-step</c> facts make the pair's history "fully established" for the formula.</summary>
    public const int HistorySaturation = 3;

    /// <summary>
    /// Reads the five A-41 inputs from committed state for one selection: the place the initiating actor is in, their
    /// arousal, how many rungs the pair already holds, and their guilt and tension.
    /// <para>
    /// <paramref name="actorAgentId"/> is the bound initiator; <paramref name="partnerAgentId"/> is the other half of the
    /// pair whose intimacy history matters (the bound partner of a two-hander; the initiator again for a solo beat, which
    /// then reads its own history of 0).
    /// </para>
    /// </summary>
    public static RungContext ReadContext(ICelState state, string actorAgentId, string? partnerAgentId)
        => ReadContext(state, actorAgentId, partnerAgentId, state.LocationPrivacy(actorAgentId));

    /// <summary>
    /// D-465: the same five inputs, with the recorded scene's privacy supplied by the caller. The finish selection reads
    /// the WIFE as the actor (the scene's initiator) at the recorded scene privacy, not the finish storylet's other-man
    /// initiator. A null privacy is never defaulted here — callers pass the place.
    /// </summary>
    public static RungContext ReadContext(
        ICelState state,
        string actorAgentId,
        string? partnerAgentId,
        decimal scenePrivacy)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentException.ThrowIfNullOrWhiteSpace(actorAgentId);

        var history = 0;
        if (partnerAgentId is not null && !string.Equals(partnerAgentId, actorAgentId, StringComparison.Ordinal))
        {
            var pattern = new FactPattern(
                "intimacy-step",
                new SortedDictionary<string, object>(StringComparer.Ordinal)
                {
                    ["a"] = actorAgentId,
                    ["b"] = partnerAgentId,
                });
            history = state.QueryFacts(pattern).Count;
        }

        return new RungContext(
            scenePrivacy,
            state.AgentDimension(actorAgentId, "affect.arousal"),
            history,
            state.AgentDimension(actorAgentId, "affect.guilt"),
            state.AgentDimension(actorAgentId, "affect.tension"));
    }

    /// <summary>
    /// Reads the five A-41 inputs for a selected storylet: the initiator is the actor, and the partner whose intimacy
    /// history matters is the first other bound rendering role. A <c>World</c>-initiated beat has no initiator, so its
    /// lowest-order bound role stands in - the beat still happens somewhere, between somebody.
    /// <para>
    /// <b><paramref name="scenePrivacy"/> (added 2026-11-19, conformance fix).</b> The place the rung reads is the place
    /// the beat COMMITS in - the plan's <c>SceneLocationId</c> after any declared relocation - not where the actors stood
    /// when the beat was selected (ARCHITECTURE-V2 section 16.1 rule 1: the recorded place is what every downstream
    /// consumer reads). The heat formula is unchanged and still takes the same five inputs; this only says which place's
    /// authored privacy the fifth of them is. Measured defect it fixes: a ladder rung whose relocation brought the pair
    /// BACK to the garden (started in the hallway, recorded garden) computed heat at the hallway's privacy 10 and
    /// rendered at rung 3 inside a privacy-90 scene; at the garden's 90 the same state is heat 0.813, rung 4.
    /// </para>
    /// </summary>
    public static RungContext ReadContext(
        ICelState state,
        Storylet storylet,
        IReadOnlyDictionary<string, string> bindings,
        decimal? scenePrivacy = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(storylet);
        ArgumentNullException.ThrowIfNull(bindings);

        string? actor = null;
        var initiatorRole = storylet.Initiator.Role;
        if (initiatorRole is not null && bindings.TryGetValue(initiatorRole, out var boundInitiator))
        {
            actor = boundInitiator;
        }

        string? partner = null;
        foreach (var role in storylet.Roles)
        {
            if (!bindings.TryGetValue(role.Name, out var bound))
            {
                continue;
            }

            if (actor is null)
            {
                actor = bound;
                continue;
            }

            if (!string.Equals(bound, actor, StringComparison.Ordinal))
            {
                partner = bound;
                break;
            }
        }

        if (actor is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "The selected storylet has no bound role, so the intensity executor cannot read the situation's heat "
                + "(ARCHITECTURE-V2 section 11 item 9).");
        }

        var context = ReadContext(state, actor, partner);
        return scenePrivacy is null ? context : context with { Privacy = scenePrivacy.Value };
    }

    /// <summary>
    /// How hot the moment is, 0 (cold: unaroused, no history, public, guilty) to 1 (charged: aroused, established, alone,
    /// unconflicted). The formula is stated on the class.
    /// </summary>
    public static decimal Heat(RungContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var arousal = Clamp01(context.Arousal / 100m);
        var privacy = Clamp01(context.Privacy / 100m);
        var history = Math.Min(context.IntimacySteps, HistorySaturation) / (decimal)HistorySaturation;
        var inhibit = Clamp01((context.Guilt + context.Tension) / 200m);

        var heat = 0.30m
            + (0.45m * arousal)
            + (0.20m * history)
            + (0.25m * privacy * (0.5m + (0.5m * arousal)))
            - (0.35m * inhibit);

        return Clamp01(heat);
    }

    /// <summary>The rung the heat selects inside the storylet's band, before the window caps it.</summary>
    public static int RungInBand(IntensityBand band, decimal heat)
    {
        ArgumentNullException.ThrowIfNull(band);
        ValidateBand(band);
        var clamped = Clamp01(heat);
        var span = band.Max - band.Min;
        var offset = (int)decimal.Round(clamped * span, 0, MidpointRounding.AwayFromZero);
        var rung = band.Min + offset;
        return rung > band.Max ? band.Max : rung;
    }

    private static decimal Clamp01(decimal value)
        => value < 0m ? 0m : value > 1m ? 1m : value;
    /// <summary>
    /// The permitted rung window for the current clock: <c>ceiling = min(envelope maxRung at the clock, session
    /// ceiling)</c>, <c>floor = min(session floor, ceiling)</c> (a permit can never be exceeded, so the envelope wins over
    /// a higher operator floor), and <c>[pin, pin]</c> when the operator pinned a rung (the pin is capped the same way).
    /// </summary>
    public static IntensityWindow PermittedWindow(TimeframeProfile timeframe, int clockMinute, IntensitySettings settings)
    {
        ArgumentNullException.ThrowIfNull(timeframe);
        ArgumentNullException.ThrowIfNull(settings);

        if (settings.Floor < 1)
        {
            throw ConfigError($"session intensity floor {settings.Floor} must be at least 1.");
        }

        if (settings.Ceiling < settings.Floor)
        {
            throw ConfigError($"session intensity ceiling {settings.Ceiling} is below the floor {settings.Floor}.");
        }

        if (settings.Pin is not null && settings.Pin.Value < 1)
        {
            throw ConfigError($"session intensity pin {settings.Pin.Value} must be at least 1.");
        }

        var envelopeMax = EnvelopeCeiling(timeframe, clockMinute);
        var ceiling = settings.Ceiling < envelopeMax ? settings.Ceiling : envelopeMax;

        if (settings.Pin is not null)
        {
            var pinned = settings.Pin.Value < ceiling ? settings.Pin.Value : ceiling;
            return new IntensityWindow(pinned, pinned);
        }

        var floor = settings.Floor < ceiling ? settings.Floor : ceiling;
        return new IntensityWindow(floor, ceiling);
    }

    /// <summary>
    /// The ceiling the timeframe's <c>intensityEnvelope</c> permits at the clock. The envelope windows are minutes from
    /// the session start (<c>0..spanMinutes</c>) and must cover the clock; a gap fails fast because the seeded content
    /// is validated to cover the span.
    /// </summary>
    public static int EnvelopeCeiling(TimeframeProfile timeframe, int clockMinute)
    {
        ArgumentNullException.ThrowIfNull(timeframe);

        if (clockMinute < 0 || clockMinute > timeframe.SpanMinutes)
        {
            throw ConfigError($"clock minute {clockMinute} is outside the timeframe span.");
        }

        // The envelope is a fraction of the span, so the same shape serves a one-night scenario and a three-month one.
        var fraction = timeframe.SpanMinutes == 0 ? 0m : (decimal)clockMinute / timeframe.SpanMinutes;
        foreach (var point in timeframe.IntensityEnvelope)
        {
            if (fraction >= point.FromFraction && fraction <= point.ToFraction)
            {
                return point.MaxRung;
            }
        }

        throw ConfigError($"the intensity envelope has no window covering minute {clockMinute} of the timeframe.");
    }

    /// <summary>
    /// How much of the storylet's band the permitted window overlaps, as a fraction in <c>[EnvelopeFitFloor, 1]</c>:
    /// <c>1</c> when the whole band is permitted, a fraction when only part of it is, and the FLOOR when nothing in the
    /// band is permitted. This is the salience term; it never makes a storylet ineligible (ARCHITECTURE-V2 section 11
    /// item 2).
    /// <para>
    /// THE FLOOR (2026-12-05, operator: "the wife's desire is high — if the manager picked it, it must be used"): the old
    /// rule returned 0, which multiplied the salience to zero and made the beat effectively UNDRAWABLE — a warm-up act
    /// the night needed could never be picked. The envelope is a PACING WEIGHT, never a kill switch: a band outside the
    /// window gets a small weight, so the state/the manager can still climb the warm-up ladder.
    /// </para>
    /// </summary>
    /// <summary>The lowest envelope weight: an out-of-window band is unlikely, never undrawable. See EnvelopeFit.</summary>
    public const decimal EnvelopeFitFloor = 0.05m;

    public static decimal EnvelopeFit(IntensityBand band, IntensityWindow window)
    {
        ArgumentNullException.ThrowIfNull(band);
        ArgumentNullException.ThrowIfNull(window);

        ValidateBand(band);
        if (window.Ceiling < window.Floor)
        {
            throw ConfigError($"intensity window [{window.Floor}, {window.Ceiling}] is empty.");
        }

        var lower = band.Min > window.Floor ? band.Min : window.Floor;
        var upper = band.Max < window.Ceiling ? band.Max : window.Ceiling;
        var overlap = upper - lower + 1;
        if (overlap <= 0)
        {
            return EnvelopeFitFloor;
        }

        var size = band.Max - band.Min + 1;
        return (decimal)overlap / size;
    }

    /// <summary>Resolves the rung and its catalog definition (heat directives, image narrative phase).</summary>
    public static IntensityDecision Resolve(
        TimeframeProfile timeframe,
        int clockMinute,
        IntensitySettings settings,
        IntensityBand band,
        IReadOnlyList<IntensityRungEntry> rungs,
        RungContext context)
    {
        ArgumentNullException.ThrowIfNull(timeframe);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(band);
        ArgumentNullException.ThrowIfNull(rungs);
        ArgumentNullException.ThrowIfNull(context);

        ValidateBand(band);
        var window = PermittedWindow(timeframe, clockMinute, settings);

        // A-41: the rung is a function of the situation, inside the storylet's own band. The envelope ceiling still wins
        // over both the band and the heat (it permits, it never commands), and the operator's floor never lifts a
        // storylet above its own band.
        var heat = Heat(context);
        var rung = RungInBand(band, heat);
        if (window.Ceiling < rung)
        {
            rung = window.Ceiling;
        }

        if (rung < band.Min)
        {
            rung = band.Min;
        }

        if (rung > band.Max)
        {
            rung = band.Max;
        }

        IntensityRung? definition = null;
        foreach (var entry in rungs)
        {
            if (entry.Rung == rung)
            {
                definition = entry.Payload;
                break;
            }
        }

        if (definition is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"Kind='IntensityRung', EntryId='{rung}': no resolved rung for storylet band [{band.Min}, {band.Max}] in window [{window.Floor}, {window.Ceiling}].");
        }

        return new IntensityDecision(rung, definition, window, band);
    }

    private static void ValidateBand(IntensityBand band)
    {
        if (band.Min < 1)
        {
            throw ConfigError($"storylet intensity band min {band.Min} must be at least 1.");
        }

        if (band.Max < band.Min)
        {
            throw ConfigError($"storylet intensity band max {band.Max} is below min {band.Min}.");
        }
    }

    private static DramaConfigurationException ConfigError(string reason)
        => new("DRAMA-CFG-002", reason);
}
