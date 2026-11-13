using System.Globalization;
using System.Text;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Prompts;

/// <summary>
/// A5-01 / A5-02: the ONE prompt section that carries what the writer cannot otherwise know — the scenario's standing
/// setting anchor and the current story time — for both the scene render and every position render.
/// <para>
/// The time is DERIVED, never guessed: <see cref="TimeLine"/> resolves the state's clock minute through the session's
/// <see cref="TimeframeProfile"/> (the same <see cref="WorldAdvancer.InstantOf"/> the reader transcript uses), so the
/// writer is told 19:22 when the clock is 22 and 21:20 when it is 140. The span's shape ("the night runs 19:00 to
/// 11:00") and how far into it the moment is come from the profile as well. A timeframe that cannot answer those
/// questions (no positive span, a clock outside it) fails fast with <c>DRAMA-CFG-002</c> instead of inventing a time.
/// </para>
/// <para>
/// The anchor is the scenario's own one-to-two-sentence statement of what/where/when the story is. It is required by the
/// payload schema; a setup that reaches the builder without it fails fast naming <c>settingAnchor</c>, because a render
/// prompt with no standing setting is exactly the defect this section exists to fix.
/// </para>
/// </summary>
public static class SettingAndTime
{
    /// <summary>The section heading. It is its own section with its own <c>sectionBudgets.anchor</c> budget.</summary>
    public const string Heading = "SETTING AND TIME";

    /// <summary>
    /// The section's purpose, printed under the heading. It tells the model what the two lines are FOR: a standing
    /// situation to keep true and a clock it may not move.
    /// </summary>
    public const string Purpose =
        "Where and when this moment is: the scenario's standing situation and the engine's clock. Keep the setting true "
        + "and write only this moment; the engine advances the clock between beats.";

    /// <summary>
    /// The bounded section body: the setting anchor and the clock line, in that order, then the rule that the clock is
    /// the engine's. Never longer than the configured <c>sectionBudgets.anchor</c> by construction of the caller (it is
    /// short, authored prose); the caller still checks it like every other section so an over-long anchor fails fast.
    /// </summary>
    public static string Body(ScenarioSetup setup, TimeframeProfile timeframe, int clockMinute)
    {
        ArgumentNullException.ThrowIfNull(setup);
        ArgumentNullException.ThrowIfNull(timeframe);

        if (string.IsNullOrWhiteSpace(setup.SettingAnchor))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "Kind='ScenarioSetup', Field='settingAnchor': the scenario has no setting anchor, so the render prompt "
                + "cannot state what and where this story is. Author it on the scenario's Drama setup; it is never "
                + "defaulted or derived.");
        }

        var body = new StringBuilder();
        body.Append("Setting: ").Append(setup.SettingAnchor.Trim()).AppendLine();
        body.Append(TimeLine(timeframe, clockMinute)).AppendLine();
        body.Append(
            "The clock is the engine's business: this moment happens at that time, and the engine advances it between "
            + "beats. Do not advance, skip or compress time inside this moment, and do not move the scene to another "
            + "time.");
        return body.ToString().TrimEnd();
    }

    /// <summary>
    /// The exact clock line the writer reads, e.g. <c>It is 19:22 — early evening; the night runs 19:00 to 11:00, 22
    /// minutes in.</c> Derived only from the timeframe and the state clock: the instant through
    /// <see cref="WorldAdvancer.InstantOf"/>, the span's start/end instants and the elapsed minutes.
    /// </summary>
    public static string TimeLine(TimeframeProfile timeframe, int clockMinute)
    {
        ArgumentNullException.ThrowIfNull(timeframe);

        // What the line needs, the timeframe must provide. There is no guessing: without a positive span or with a clock
        // outside it, the "current time" has no meaning and the step fails fast instead of inventing one.
        if (timeframe.SpanMinutes <= 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"TimeframeProfile field 'spanMinutes' is {timeframe.SpanMinutes}; the current story time cannot be stated "
                + "without a positive span, and the prompt never invents one.");
        }

        if (clockMinute < 0 || clockMinute > timeframe.SpanMinutes)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"The state clock is {clockMinute} minutes but the TimeframeProfile's span is {timeframe.SpanMinutes}; the "
                + "current story time is outside the span, so the prompt cannot state it truthfully.");
        }

        var now = WorldAdvancer.InstantOf(timeframe, new WorldClock(clockMinute));
        var end = WorldAdvancer.InstantOf(timeframe, new WorldClock(timeframe.SpanMinutes));
        var totalDays = TotalDays(timeframe.SpanMinutes);
        var phase = Phase(now.MinuteOfDay);

        var body = new StringBuilder("It is ");
        body.Append(Clock(now.MinuteOfDay));
        if (totalDays > 1)
        {
            body.Append(" on day ").Append(DayOfStay(clockMinute, totalDays)).Append(" of ").Append(totalDays);
        }

        body.Append(" \u2014 ").Append(phase).Append("; ").Append(SpanShape(timeframe, end, totalDays));
        body.Append(", ").Append(Elapsed(clockMinute)).Append('.');
        return body.ToString();
    }

    /// <summary>How many days the span covers, rounded UP: a 14-day stay is 14, a 900-minute night is 1.</summary>
    public static int TotalDays(int spanMinutes) => (spanMinutes + 1439) / 1440;

    /// <summary>Which day of the span the clock is on, 1-based and clamped to the last day.</summary>
    public static int DayOfStay(int clockMinute, int totalDays)
    {
        var day = clockMinute / 1440 + 1;
        return day > totalDays ? totalDays : day;
    }

    /// <summary>
    /// The span's shape. A multi-day span is a "stay", an overnight single-day span is the "night", and any other
    /// single-day span is "the story" — a rule read off the timeframe's own shape, not an assumption about the content.
    /// </summary>
    private static string SpanShape(TimeframeProfile timeframe, StoryInstant end, int totalDays)
    {
        var start = Clock(timeframe.Start.MinuteOfDay);
        if (totalDays > 1)
        {
            return "the stay runs " + start + " on day 1 to " + Clock(end.MinuteOfDay) + " on day " + totalDays;
        }

        var endMinute = Clock(end.MinuteOfDay);
        var crossesMidnight = end.DayIndex > timeframe.Start.DayIndex;
        var noun = crossesMidnight ? "night" : "story";
        return "the " + noun + " runs " + start + " to " + endMinute;
    }

    /// <summary>How far into the span the moment is, in readable prose, derived from the clock minute alone.</summary>
    private static string Elapsed(int clockMinute)
    {
        if (clockMinute == 0)
        {
            return "at its very start";
        }

        if (clockMinute < 60)
        {
            return clockMinute.ToString(CultureInfo.InvariantCulture)
                + (clockMinute == 1 ? " minute in" : " minutes in");
        }

        if (clockMinute < 90)
        {
            return "about an hour in";
        }

        var hours = (int)Math.Round(clockMinute / 60.0, MidpointRounding.AwayFromZero);
        return "about " + Count(hours) + (hours == 1 ? " hour in" : " hours in");
    }

    /// <summary>A wall-clock instant within the day, invariant culture, 24-hour.</summary>
    public static string Clock(int minuteOfDay)
    {
        if (minuteOfDay < 0 || minuteOfDay >= 1440)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"TimeframeProfile minuteOfDay is {minuteOfDay}; a wall-clock instant must be between 0 and 1439.");
        }

        return (minuteOfDay / 60).ToString("00", CultureInfo.InvariantCulture)
            + ":" + (minuteOfDay % 60).ToString("00", CultureInfo.InvariantCulture);
    }

    /// <summary>The band of the day the story time falls in, used after the clock in the time line.</summary>
    public static string Phase(int minuteOfDay)
    {
        if (minuteOfDay < 0 || minuteOfDay >= 1440)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"TimeframeProfile minuteOfDay is {minuteOfDay}; a wall-clock instant must be between 0 and 1439.");
        }

        return minuteOfDay switch
        {
            < 300 => "the small hours",
            < 480 => "early morning",
            < 720 => "morning",
            < 1020 => "afternoon",
            < 1200 => "early evening",
            < 1380 => "evening",
            _ => "late night",
        };
    }

    /// <summary>Small counts as words (the example reads "about two hours in"), digits above twelve.</summary>
    private static string Count(int value)
    {
        return value switch
        {
            0 => "no",
            1 => "one",
            2 => "two",
            3 => "three",
            4 => "four",
            5 => "five",
            6 => "six",
            7 => "seven",
            8 => "eight",
            9 => "nine",
            10 => "ten",
            11 => "eleven",
            12 => "twelve",
            _ => value.ToString(CultureInfo.InvariantCulture),
        };
    }
}
