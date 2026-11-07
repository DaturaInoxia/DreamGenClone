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

/// <summary>B-170 DATA-MODEL 3.2 <c>TimeframeProfile.historyWindow</c>.</summary>
public sealed record HistoryWindow(int Steps, int Hours);

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>TimeframeProfile</c>: the session clock, span, ceiling envelope, and history window.
/// </summary>
public sealed record TimeframeProfile(
    TimeOfDay Start,
    int SpanMinutes,
    EndBehavior EndBehavior,
    IReadOnlyList<IntensityEnvelopePoint> IntensityEnvelope,
    HistoryWindow HistoryWindow);
