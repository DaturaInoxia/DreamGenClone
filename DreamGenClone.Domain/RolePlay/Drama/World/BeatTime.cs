namespace DreamGenClone.Domain.RolePlay.Drama.World;

/// <summary>
/// HOW A BEAT'S ELAPSED STORY TIME WAS DECIDED (TIME-SYSTEM-DESIGN section 4.1). It is the journaled answer to "why did the
/// clock move by this many minutes", so a reader of the plan never has to infer it from a tempo band or a storylet's
/// authored range. Time is not reconstructed; it is recorded.
/// </summary>
public enum TimeSource
{
    /// <summary>The clock does not move: a closing epilogue, or the genesis row.</summary>
    None,

    /// <summary>
    /// The uniform draw inside the played storylet's own <c>duration</c> + <c>gap</c> band. This is the pre-existing
    /// mechanism (D-006) and Phase A records it so the spread is visible per beat; Phase B replaces it with
    /// <see cref="Prose"/> and <see cref="Midpoint"/>.
    /// </summary>
    Draw,

    /// <summary>The close render's own time cue, normalised to minutes (Phase B).</summary>
    Prose,

    /// <summary>No cue on the page: the band's midpoint, never a random minute (Phase B).</summary>
    Midpoint,

    /// <summary>A cue outside the beat's band, clamped to the band and marked as clamped (Phase B).</summary>
    Clamped,

    /// <summary>A declared passage of time added to the advance (a multi-day span's night between days).</summary>
    Skip,

    /// <summary>A passed activity: the chooser's montage jumps the clock to the activity's end.</summary>
    Montage,
}

/// <summary>
/// ONE BEAT'S TIME RECORD, part of the plan (TIME-SYSTEM-DESIGN section 4.1): the elapsed minutes, the band they were chosen
/// inside, the source, the phrase the prose used (null until Phase B reads a cue), and any declared skip included in the
/// elapsed.
/// <para>
/// It is <b>plan data</b> and not a reconstructed value: the plan is the journal's record of every decision the beat made,
/// and "how long this took" is one of them. A plan written before this record existed reads as <c>null</c> at the consumer,
/// which is exactly what an absent optional field can say.
/// </para>
/// </summary>
public sealed record BeatTime(
    int ElapsedMinutes,
    int BandMin,
    int BandMax,
    TimeSource Source,
    string? Cue = null,
    int SkipMinutes = 0)
{
    /// <summary>The record for a beat that does not move the clock (a closing epilogue, the genesis row).</summary>
    public static readonly BeatTime Still = new(0, 0, 0, TimeSource.None);

    /// <summary>True when the elapsed minutes sit inside the recorded band (a clamped or skipped beat does not).</summary>
    public bool WithinBand
        => BandMax > BandMin
            ? ElapsedMinutes >= BandMin && ElapsedMinutes <= BandMax
            : ElapsedMinutes == BandMin;

    /// <summary>The lower-case word the night board prints: <c>draw</c>, <c>prose</c>, <c>skip</c>, ...</summary>
    public string SourceWord => Source switch
    {
        TimeSource.None => "none",
        TimeSource.Draw => "draw",
        TimeSource.Prose => "prose",
        TimeSource.Midpoint => "midpoint",
        TimeSource.Clamped => "clamped",
        TimeSource.Skip => "skip",
        TimeSource.Montage => "montage",
        _ => "?",
    };

    /// <summary>
    /// The one display line the night board prints for a beat: <c>+17 min (draw 15-40)</c>, <c>+58 min (montage)</c>, or
    /// <c>+0 min (none)</c>. A recorded skip is named, because a jump must never be silent.
    /// </summary>
    public string Line => Describe(ElapsedMinutes);

    /// <summary>
    /// The same line, for a caller that holds the elapsed from the journal row rather than from this record (the night
    /// board reads <c>clockStart..clockEnd</c> and this record for the source, so the two can never disagree on the page).
    /// </summary>
    public string Describe(int elapsedMinutes)
    {
        var text = "+" + elapsedMinutes.ToString(System.Globalization.CultureInfo.InvariantCulture) + " min ("
            + SourceWord;
        if (Source is TimeSource.Draw or TimeSource.Prose or TimeSource.Midpoint or TimeSource.Clamped)
        {
            text += " " + BandMin.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + "-" + BandMax.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        if (Cue is not null)
        {
            text += " \"" + Cue + "\"";
        }

        if (SkipMinutes > 0)
        {
            text += "; " + SkipMinutes.ToString(System.Globalization.CultureInfo.InvariantCulture) + " min declared skip";
        }

        return text + ")";
    }
}
