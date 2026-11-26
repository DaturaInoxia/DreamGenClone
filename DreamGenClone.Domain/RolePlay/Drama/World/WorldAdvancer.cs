using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.World;

/// <summary>
/// The clock facts a <c>World</c>-initiator storylet is keyed by (ARCHITECTURE-V2 section 16: "<c>World</c> storylets
/// keyed to clock time carry the party's events"). The values are exactly the ones the CEL derives from
/// <see cref="WorldClock.Minute"/>: hour is minutes over 60 and day is minutes over 1440, so a one-night timeframe stays
/// on day 0 and hour is the elapsed hours of story time. The storylet's own <c>preconditions</c> read these through
/// <c>world.clock.*</c>; the world never decides eligibility.
/// </summary>
public sealed record WorldClockKey(int Minute, int Hour, int Day, int MinuteOfDay);

/// <summary>
/// The story instant a timeframe places on the clock: the session start day plus the elapsed minutes, resolved to a
/// wall-clock day and minute of day. It is what a render shows ("day 1, 23:40") and what keys a <c>World</c> storylet to
/// the current timeframe; <c>world.clock.*</c> itself stays the elapsed story minutes the CEL derives.
/// </summary>
public sealed record StoryInstant(int DayIndex, int MinuteOfDay, int HourOfDay);

/// <summary>
/// The outcome of one world advance: the clock before and after, the advance in minutes, whether the step crossed
/// midnight (the overnight step), whether it reached the timeline end, the recorded <c>world.jitter</c> draw, and the
/// tempo that was used. The <c>DramaWorldAdvanced</c> event payload (DATA-MODEL 13) is
/// <c>{clockStart, clockEnd, tempo, draw}</c>.
/// </summary>
public sealed record WorldAdvance(
    WorldClock ClockStart,
    WorldClock ClockEnd,
    int AdvanceMinutes,
    bool CrossesMidnight,
    bool ReachedTimelineEnd,
    RngDraw Draw,
    string TempoId);

/// <summary>
/// B-170 ARCHITECTURE-V2 section 16 / T-S2-29: advances the story clock. The clock is story minutes since the session
/// start (the <see cref="WorldClock"/> contract), so <c>world.clock.hour</c> is elapsed hours and <c>world.clock.day</c>
/// is elapsed days; <see cref="StoryInstant"/> resolves it to the wall clock the timeframe starts at, and the overnight
/// step is the step whose story time crosses midnight. The advance stays inside the tempo's
/// <c>[minMinutes, maxMinutes]</c> band (the band is clamped, never exceeded) and is never allowed past the timeline end.
/// Pure and seeded: the only randomness is the <c>world.jitter</c> draw, which is returned so the caller journals it.
/// </summary>
public static class WorldAdvancer
{
    /// <summary>B-170 DATA-MODEL 6.2: the duration-jitter stream.</summary>
    public const string JitterStream = "world.jitter";

    public const int MinutesPerDay = 1440;

    /// <summary>The clock minute the timeline starts at: story minutes are counted from the session start, so this is 0.</summary>
    public static int StartMinute(TimeframeProfile timeframe)
    {
        ArgumentNullException.ThrowIfNull(timeframe);
        return 0;
    }

    /// <summary>The timeline end (inclusive last minute) of the timeframe: its span in story minutes.</summary>
    public static int EndMinute(TimeframeProfile timeframe)
    {
        ArgumentNullException.ThrowIfNull(timeframe);
        return timeframe.SpanMinutes;
    }

    /// <summary>The elapsed story days (minutes over 1440).</summary>
    public static int DayOf(int clockMinute) => clockMinute / MinutesPerDay;

    /// <summary>The story minute of the day (minutes modulo 1440).</summary>
    public static int MinuteOfDayOf(int clockMinute) => clockMinute % MinutesPerDay;

    /// <summary>
    /// The wall-clock instant a timeframe places on the clock: <c>start.dayIndex</c> plus the elapsed days and
    /// <c>start.minuteOfDay</c> plus the elapsed minutes of the day.
    /// </summary>
    public static StoryInstant InstantOf(TimeframeProfile timeframe, WorldClock clock)
    {
        ArgumentNullException.ThrowIfNull(timeframe);
        ArgumentNullException.ThrowIfNull(clock);

        var totalMinutes = timeframe.Start.DayIndex * MinutesPerDay + timeframe.Start.MinuteOfDay + clock.Minute;
        var day = totalMinutes / MinutesPerDay;
        var minuteOfDay = totalMinutes % MinutesPerDay;
        return new StoryInstant(day, minuteOfDay, minuteOfDay / 60);
    }

    /// <summary>The clock key a <c>World</c>-initiator storylet's preconditions are written against.</summary>
    public static WorldClockKey KeyOf(WorldClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        return new WorldClockKey(clock.Minute, clock.Minute / 60, DayOf(clock.Minute), MinuteOfDayOf(clock.Minute));
    }

    /// <summary>True when the storylet is initiated by the world (DATA-MODEL 3.2 <c>Storylet.initiator.world</c>).</summary>
    public static bool IsWorldInitiated(Storylet storylet)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        return storylet.Initiator.World == true;
    }

    /// <summary>
    /// True when the storylet's <c>preconditions</c> read story time (<c>world.clock.*</c>), i.e. the storylet is keyed
    /// to the current timeframe. Pure static inspection of the parsed CEL; it never evaluates eligibility.
    /// </summary>
    public static bool IsClockKeyed(Storylet storylet)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        return ReadsWorldClock(CelParser.Parse(storylet.Preconditions));
    }

    /// <summary>
    /// The <c>World</c>-initiator storylets that are keyed to the current timeframe (their preconditions read story
    /// time), in entry-id order. Selection still decides whether any of them is eligible; this is the world's report of
    /// which world events the clock can key, used by the inspector and the debug event.
    /// </summary>
    public static IReadOnlyList<StoryletEntry> ClockKeyedWorldStorylets(IReadOnlyList<StoryletEntry> storylets)
    {
        ArgumentNullException.ThrowIfNull(storylets);

        var keyed = new List<StoryletEntry>();
        foreach (var entry in storylets)
        {
            if (IsWorldInitiated(entry.Payload) && IsClockKeyed(entry.Payload))
            {
                keyed.Add(entry);
            }
        }

        keyed.Sort((left, right) => string.CompareOrdinal(left.Id, right.Id));
        return keyed;
    }

    /// <summary>
    /// Advances the clock one step inside the tempo band.
    /// </summary>
    /// <param name="clock">The current story clock (minutes since the session start).</param>
    /// <param name="tempoId">The resolved <c>TempoBounds</c> entry id (journaled in the plan and the event).</param>
    /// <param name="tempo">The resolved tempo band, jitter magnitude, and word target.</param>
    /// <param name="timeframe">The session timeframe; its span bounds the advance.</param>
    /// <param name="sessionSeed">The session seed (the <c>world.jitter</c> stream is derived from it).</param>
    /// <param name="drawIndex">The next index of the <c>world.jitter</c> stream.</param>
    /// <param name="purpose">The journaled purpose of the draw.</param>
    /// <param name="skipMinutes">
    /// STEP 10 (TIME-AND-OCCASIONS §3.1/§3.6): a declared passage of time before the beat — the night's sleep after a
    /// <c>world.*</c> bedtime beat ended the day. It is ADDED to the beat's own advance, so the plan's
    /// <c>clockStart..clockEnd</c> carries it: drift is applied for the whole elapsed time (a night's sleep is a night of
    /// drift, not a free jump), the day boundary is crossed inside the beat, and replay rebuilds the same clock from the
    /// journaled ClockEnd. 0 for every ordinary beat.
    /// </param>
    public static WorldAdvance Advance(
        WorldClock clock,
        string tempoId,
        MinuteRange scene,
        MinuteRange gap,
        TimeframeProfile timeframe,
        ulong sessionSeed,
        long drawIndex,
        string purpose,
        int skipMinutes = 0)
    {
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(gap);
        ArgumentNullException.ThrowIfNull(timeframe);
        ArgumentException.ThrowIfNullOrWhiteSpace(tempoId);
        ArgumentException.ThrowIfNullOrWhiteSpace(purpose);

        Validate(scene, gap, timeframe);
        ValidateSkip(tempoId, skipMinutes);

        var end = EndMinute(timeframe);
        if (clock.Minute < 0)
        {
            throw ConfigError(CatalogKinds.TempoBounds, tempoId, $"clock minute {clock.Minute} is negative.");
        }

        if (clock.Minute >= end)
        {
            throw ConfigError(CatalogKinds.TempoBounds, tempoId, $"the clock is at or past the timeline end {end}; no further step can advance it.");
        }

        var draw = DrawJitter(sessionSeed, drawIndex, purpose);
        var advanceMinutes = AdvanceMinutes(scene, gap, draw.Value) + skipMinutes;

        var clockEnd = clock.Minute + advanceMinutes;
        if (clockEnd > end)
        {
            clockEnd = end;
            advanceMinutes = clockEnd - clock.Minute;
        }

        var crossesMidnight = InstantOf(timeframe, clock).DayIndex != InstantOf(timeframe, new WorldClock(clockEnd)).DayIndex;

        return new WorldAdvance(
            clock,
            new WorldClock(clockEnd),
            advanceMinutes,
            crossesMidnight,
            clockEnd >= end,
            draw,
            tempoId);
    }

    /// <summary>
    /// How far the clock moves for one beat: a uniform draw inside the storylet's duration plus the gap declared before
    /// the beat. Tempo no longer appears here at all - it describes prose speed, not elapsed time.
    /// </summary>
    public static int AdvanceMinutes(MinuteRange scene, MinuteRange gap, decimal uniform)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(gap);

        if (uniform < 0m || uniform >= 1m)
        {
            throw new DramaConfigurationException("DRAMA-CFG-002", $"stream 'world.jitter': draw value {uniform} is outside [0, 1).");
        }

        var min = scene.Min + gap.Min;
        var max = scene.Max + gap.Max;
        if (max == min)
        {
            return min;
        }

        var span = (decimal)(max - min);
        var rounded = (int)decimal.Round(min + (span * uniform), 0, MidpointRounding.AwayFromZero);

        if (rounded < min)
        {
            return min;
        }

        return rounded > max ? max : rounded;
    }
    private static RngDraw DrawJitter(ulong sessionSeed, long drawIndex, string purpose)
    {
        if (drawIndex < 0)
        {
            throw new DramaConfigurationException("DRAMA-CFG-002", $"stream 'world.jitter': negative draw index {drawIndex}.");
        }

        var streamSeed = RandomStreams.StreamSeed(sessionSeed, JitterStream);
        var value = RandomStreams.Uniform(RandomStreams.Draw(streamSeed, drawIndex));
        return new RngDraw(JitterStream, drawIndex, value, purpose);
    }

    private static void Validate(MinuteRange scene, MinuteRange gap, TimeframeProfile timeframe)
    {        if (scene.Min < 0 || gap.Min < 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='Storylet': a scene duration or gap is negative (scene {scene.Min}-{scene.Max}, gap {gap.Min}-{gap.Max}).");
        }

        if (scene.Max < scene.Min || gap.Max < gap.Min)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='Storylet': a duration range is inverted (scene {scene.Min}-{scene.Max}, gap {gap.Min}-{gap.Max}).");
        }

        if (timeframe.SpanMinutes <= 0)
        {
            throw ConfigError(CatalogKinds.TimeframeProfile, "timeframe", $"field 'spanMinutes': {timeframe.SpanMinutes} must be positive.");
        }
    }
    private static void ValidateSkip(string tempoId, int skipMinutes)
    {
        if (skipMinutes < 0)
        {
            throw ConfigError(CatalogKinds.TempoBounds, tempoId, $"the declared time-skip is {skipMinutes} minutes; a skip cannot be negative.");
        }
    }

    private static bool ReadsWorldClock(CelExpression expression)
    {
        switch (expression)
        {
            case CelMember member:
                return RootsAt(member, "world") || ReadsWorldClock(member.Target);

            case CelCall call:
                if (RootsAt(call, "world"))
                {
                    return true;
                }

                foreach (var argument in call.Arguments)
                {
                    if (ReadsWorldClock(argument.Value))
                    {
                        return true;
                    }
                }

                return ReadsWorldClock(call.Target);

            case CelBinary binary:
                return ReadsWorldClock(binary.Left) || ReadsWorldClock(binary.Right);

            case CelUnary unary:
                return ReadsWorldClock(unary.Operand);

            case CelConditional conditional:
                return ReadsWorldClock(conditional.Condition)
                    || ReadsWorldClock(conditional.WhenTrue)
                    || ReadsWorldClock(conditional.WhenFalse);

            case CelList list:
                foreach (var item in list.Items)
                {
                    if (ReadsWorldClock(item))
                    {
                        return true;
                    }
                }

                return false;

            case CelObject obj:
                foreach (var field in obj.Fields)
                {
                    if (ReadsWorldClock(field.Value))
                    {
                        return true;
                    }
                }

                return false;

            default:
                return false;
        }
    }

    private static bool RootsAt(CelExpression expression, string root)
    {
        var current = expression;
        while (true)
        {
            switch (current)
            {
                case CelMember member:
                    current = member.Target;
                    continue;
                case CelCall call:
                    current = call.Target;
                    continue;
                case CelIdentifier identifier:
                    return string.Equals(identifier.Name, root, StringComparison.Ordinal);
                default:
                    return false;
            }
        }
    }

    private static DramaConfigurationException ConfigError(string kind, string entryId, string reason)
        => new("DRAMA-CFG-002", $"Kind='{kind}', EntryId='{entryId}': {reason}");
}
