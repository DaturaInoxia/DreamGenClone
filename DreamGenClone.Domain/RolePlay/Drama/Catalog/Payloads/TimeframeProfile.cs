using System.Text.Json.Serialization;

namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>B-170 DATA-MODEL 3.2 <c>TimeframeProfile.start</c>.</summary>
public sealed record TimeOfDay(int DayIndex, int MinuteOfDay);

/// <summary>B-170 DATA-MODEL 3.2 <c>TimeframeProfile.intensityEnvelope</c> (permits, never commands — A-41).</summary>
/// <summary>
/// One band of the intensity envelope, expressed as a FRACTION of the scenario's span rather than as absolute minutes.
/// A 960-minute night and a three-month season both put their peak at 50-80% of the span; keying to minutes 480-780 only
/// means anything for the night. See TIME-TEMPO-GRANULARITY section 4.
/// </summary>
public sealed record IntensityEnvelopePoint(decimal FromFraction, decimal ToFraction, int MaxRung);

/// <summary>
/// D-501 (2026-12-19): the writer-memory tier settings inside <c>historyWindow</c>. Required and authored in every
/// timeframe payload; there is no code default and no legacy fallback.
/// <list type="bullet">
/// <item><see cref="FullRecentBeats"/>: recent experienced beats rendered in full (minimum 1, at most
/// <c>historyWindow.steps</c>).</item>
/// <item><see cref="ExcerptOlderBeats"/>: older experienced beats carried as deterministic excerpts (0 allowed).</item>
/// <item><see cref="ExcerptSentences"/>: leading sentences kept in one older excerpt (minimum 1).</item>
/// <item><see cref="ExcerptMaxChars"/>: hard character bound for one older excerpt, including its truncation marker
/// (minimum 1).</item>
/// </list>
/// </summary>
public sealed record MemoryWindow(
    int FullRecentBeats,
    int ExcerptOlderBeats,
    int ExcerptSentences,
    int ExcerptMaxChars);

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>TimeframeProfile.historyWindow</c>. <see cref="Steps"/> and <see cref="Hours"/> bound the
/// fact window and the memory window; <see cref="Memory"/> (D-501) authors the writer's full-beat and excerpt tiers.
/// </summary>
public sealed record HistoryWindow(int Steps, int Hours, MemoryWindow Memory);

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>TimeframeProfile</c>: the session clock, span, ceiling envelope, and history window.
/// <para>
/// <b>The chapter unit (STEP 10, TIME-AND-OCCASIONS-DESIGN §3.2).</b> A scenario declares what one CHAPTER of play is —
/// the unit the engine closes and opens as the span plays — because the span itself is the only real difference between
/// the scenarios: the Party is one night, the Campground is fourteen days. <see cref="ChapterUnit"/> is that declaration
/// (<see cref="ChapterUnitNight"/> for the single-night Party, <see cref="ChapterUnitDay"/> for the campground);
/// <see cref="Days"/> is the number of chapters the span declares. Both are REQUIRED at load (the payload schema names a
/// missing or inconsistent value): a chapter unit defaulted in code is a scenario shape the engine guessed, which is the
/// one thing §2 principle 3 forbids.
/// </para>
/// <para>
/// The unit is a DECLARATION, not a phase and not a slot order (D-06): the day is a boundary the engine observes — the
/// clock crossing the day's end, or the night closing on a <c>world.*</c> bedtime beat — never a gate on what may be
/// played next. Nothing about which beats are eligible changes with the chapter.
/// </para>
/// </summary>
public sealed record TimeframeProfile(
    TimeOfDay Start,
    int SpanMinutes,
    EndBehavior EndBehavior,
    IReadOnlyList<IntensityEnvelopePoint> IntensityEnvelope,
    HistoryWindow HistoryWindow,
    /// <summary>
    /// The chapter unit of the span: <see cref="ChapterUnitNight"/> (one night) or <see cref="ChapterUnitDay"/> (a
    /// multi-day stay). Nullable in the record only so an older caller/fixture still compiles; a loaded pack requires it.
    /// </summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? ChapterUnit = null,
    /// <summary>
    /// How many chapters the span declares: <c>ceil(spanMinutes / 1440)</c> — 1 for the Party's 960-minute night, 14 for
    /// the Campground's 20160-minute stay. Required at load and validated against the span, so the declared day count and
    /// the clock can never disagree about how long the stay is.
    /// </summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    int? Days = null)
{
    /// <summary>A single-night span: one chapter, no day boundary.</summary>
    public const string ChapterUnitNight = "night";

    /// <summary>A multi-day span: the chapter is the day, and the engine closes/opens one per day played.</summary>
    public const string ChapterUnitDay = "day";

    /// <summary>Every chapter unit a timeframe may declare, for the schema message and the editors.</summary>
    public static readonly IReadOnlyList<string> ChapterUnits = [ChapterUnitNight, ChapterUnitDay];

    /// <summary>The minutes in one story day (the <c>world.clock.day</c> divisor, stated once for the payload too).</summary>
    public const int MinutesPerDay = 1440;

    /// <summary>The day count a span of <paramref name="spanMinutes"/> declares, rounded UP (the same rule as the prompt's).</summary>
    public static int DaysFor(int spanMinutes) => (spanMinutes + (MinutesPerDay - 1)) / MinutesPerDay;
}
