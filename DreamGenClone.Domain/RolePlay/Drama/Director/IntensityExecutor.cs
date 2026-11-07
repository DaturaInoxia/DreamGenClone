using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// The rung window a step may use: the operator floor/ceiling/pin after the timeframe's envelope has capped it. The
/// envelope permits, never commands (A-41): it can only lower the ceiling.
/// </summary>
public sealed record IntensityWindow(int Floor, int Ceiling);

/// <summary>The resolved intensity rung plus the window and the storylet band it was resolved from.</summary>
public sealed record IntensityDecision(
    int Rung,
    IntensityRung Definition,
    IntensityWindow Window,
    IntensityBand Band);

/// <summary>
/// B-170 T-S2-32 / ARCHITECTURE-V2 section 11 item 9: the intensity executor. The rung is the top of the storylet's own
/// band (the strongest the situation supports) capped by the timeframe's <c>intensityEnvelope</c> window for the current
/// clock and by the operator's ceiling (and pin). The storylet band is never exceeded in either direction: content, not
/// the envelope, owns how far a situation can go. The operator's <b>floor</b> never pushes a storylet above its own band;
/// it acts through the envelope fit at selection time (a storylet whose band sits entirely below the floor has fit 0 and
/// is not drawn). It never reads an arc recognizer (I-18).
/// </summary>
public static class IntensityExecutor
{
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
    /// How much of the storylet's band the permitted window overlaps, as a fraction in <c>[0, 1]</c>: <c>1</c> when the
    /// whole band is permitted, a fraction when only part of it is, and <c>0</c> when nothing in the band is permitted.
    /// This is the salience term; it never makes a storylet ineligible (ARCHITECTURE-V2 section 11 item 2).
    /// </summary>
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
            return 0m;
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
        IReadOnlyList<IntensityRungEntry> rungs)
    {
        ArgumentNullException.ThrowIfNull(timeframe);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(band);
        ArgumentNullException.ThrowIfNull(rungs);

        ValidateBand(band);
        var window = PermittedWindow(timeframe, clockMinute, settings);

        var rung = band.Max;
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
