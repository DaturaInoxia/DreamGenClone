using System.Globalization;
using System.Text;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>One day-lifecycle event the pass wrote, so the commit log names it (the scene boundary's own shape).</summary>
public sealed record DayEvent(string Kind, string Detail);

/// <summary>
/// The day facts one commit writes: the first day's anchor, the day that closed (with its one-line summary), and the day
/// that opened. <see cref="NightSkipMinutes"/> is the sleep the WORLD advance applied for this beat (0 for an ordinary
/// beat), carried so the close's journal line can say why the day ended.
/// </summary>
public sealed record DayCycleResult(
    IReadOnlyList<Fact> Facts,
    IReadOnlyList<DayEvent> Events,
    int NightSkipMinutes,
    bool OpenedFirstDay,
    bool ClosedDay,
    bool OpenedNextDay);

/// <summary>
/// STEP 10 — CHAPTERS / MULTI-DAY SPANS (2026-11-23; TIME-AND-OCCASIONS-DESIGN §3.1/§3.2, THEME-MODEL §3).
/// <para>
/// <b>The problem this answers.</b> A scenario's span is the only real difference between the scenarios: the Party is one
/// night, the Campground is fourteen days. The engine already advances a real clock, but it had no CHAPTER: a 14-day span
/// was one long night, and nothing told the writer which day it was writing or what the previous days had held. This class
/// is that chapter, and it is a boundary the engine OBSERVES — never a phase, never a slot order, never a gate on what may
/// be played next (D-06).
/// </para>
/// <para>
/// <b>The declaration.</b> A timeframe declares <c>chapterUnit</c> and <c>days</c> (TIME-AND-OCCASIONS §3.2: "scenarios
/// declare either fixed chapters or a schedule", §6.1: "declared by TimeframeProfile"). A <c>day</c> unit is a multi-day
/// span and runs the boundary; a <c>night</c> unit is one chapter and the boundary never runs, so the Party never opens a
/// day 2. The unit is read from the payload and is required at load — nothing is inferred from the span in code.
/// </para>
/// <para>
/// <b>The day number.</b> <c>world.clock.day</c> (<c>clockMinute / 1440</c>) is the engine's elapsed-day number and the one
/// the prompt already prints as "day N of D" (<c>SettingAndTime.DayOfStay</c>). The facts journal BOTH readings explicitly:
/// <c>day</c> is the 1-based chapter day (what the prose and the operator see) and <c>clockDay</c> is the literal
/// <c>world.clock.day</c>. The chapter day is the clock day + 1, so a session resumed on day 3 reads day 3 back from the
/// clock and from the <c>day-opened</c> fact it committed.
/// </para>
/// <para>
/// <b>The boundary trigger is the CLOCK, never a beat count.</b> A day ends when the clock leaves it:
/// </para>
/// <list type="number">
/// <item><b>The night closes on a day-ending world beat.</b> The pack declares <c>dayEnd: true</c> on the beat that ends
/// the night (<c>world.bedtime</c>; the campground's <c>campground.world.night</c>). When that beat commits, the day ends
/// there and the night passes: the NEXT beat's world advance is extended to the next day's start
/// (<see cref="NightSkipMinutes"/>), so the clock crosses the boundary and the boundary is journaled at the first beat of
/// the new day. That is the campground's night-one-to-night-two move, and it is why drift applies at day scale: the
/// elapsed time of that beat IS the night.</item>
/// <item><b>The clock passes the day's end.</b> Any beat whose advance crosses the day boundary closes the day as well
/// (the natural case: the night ran long and 09:00 arrived mid-beat).</item>
/// </list>
/// <para>
/// <b>What is written.</b> <c>day-opened{day, clockDay, at}</c> on the first commit of the span and at every boundary;
/// <c>day-closed{day, clockDay, at, reason, beats, finishes, scenes}</c> and <c>day-summary{day, clockDay, text}</c> for
/// the day that ended. All three are <see cref="FactChannels.Backstory"/> — engine bookkeeping nobody perceives — and none
/// is a catalog fact type (like <c>thread-*</c> and <c>milestone</c>), so no effect or influence pass touches them. The
/// summary is DETERMINISTIC (counts read from the committed facts of that day), never prose and never an LLM call: the
/// design's decision 13 (a closed scene leaves facts only) applied to the day.
/// </para>
/// <para>
/// <b>What persists.</b> Nothing is stored in a mutable field: the current day is derived from the committed clock, the
/// day facts are facts, and the summary is read back from them. Replay reproduces all of it, and a resumed session
/// continues on the day its clock already says. Arcs, memory and beliefs are untouched by the boundary — a milestone from
/// day 1 is still a milestone on day 9, because no pass removes one.
/// </para>
/// </summary>
public static class DayCycle
{
    /// <summary>The fact that says a day of the span is being played.</summary>
    public const string OpenedFactType = "day-opened";

    /// <summary>The fact that says a day of the span ended.</summary>
    public const string ClosedFactType = "day-closed";

    /// <summary>The one-line summary of a day, so the next day's prose can refer to it.</summary>
    public const string SummaryFactType = "day-summary";

    /// <summary>The second the day is closed for (<c>world.clock.day / 1440</c>). Stated once.</summary>
    public const int MinutesPerDay = TimeframeProfile.MinutesPerDay;

    /// <summary>A day closed because the night's bedtime beat ended it and the sleep carried the clock over.</summary>
    public const string NightReason = "night";

    /// <summary>A day closed because the clock itself reached the day's end during an ordinary beat.</summary>
    public const string ClockReason = "clock";

    /// <summary>
    /// How many of the most recent day summaries the scene brief carries. Two, not the whole stay: the frame has its own
    /// character budget (the S2 section guard), so the window is bounded rather than the prompt growing with the stay.
    /// The state keeps EVERY day's summary; this is only what the next beat's prose is shown.
    /// </summary>
    public const int PromptSummaryWindow = 2;

    /// <summary>The <c>day</c> argument of a fact.</summary>
    public const string DayArgument = "day";

    /// <summary>The <c>clockDay</c> argument of a fact: the literal <c>world.clock.day</c>.</summary>
    public const string ClockDayArgument = "clockDay";

    private const string AtArgument = "at";
    private const string ReasonArgument = "reason";
    private const string BeatsArgument = "beats";
    private const string FinishesArgument = "finishes";
    private const string ScenesArgument = "scenes";
    private const string TextArgument = "text";

    /// <summary>
    /// True when the timeframe declares a multi-day span (<c>chapterUnit: "day"</c>). A payload without the field is a
    /// named failure, not a default — the same rule the prompt applies to a missing span (no fallback).
    /// </summary>
    public static bool IsMultiDay(TimeframeProfile timeframe)
    {
        ArgumentNullException.ThrowIfNull(timeframe);

        if (string.IsNullOrWhiteSpace(timeframe.ChapterUnit))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "Kind='TimeframeProfile': the payload declares no 'chapterUnit', so the engine cannot tell a one-night span "
                + "from a multi-day stay. Every timeframe must declare 'night' or 'day' (TIME-AND-OCCASIONS §3.2); it is "
                + "never defaulted.");
        }

        return string.Equals(timeframe.ChapterUnit, TimeframeProfile.ChapterUnitDay, StringComparison.Ordinal);
    }

    /// <summary>The number of chapters the span declares, from the payload (validated against the span at load).</summary>
    public static int DeclaredDays(TimeframeProfile timeframe)
    {
        ArgumentNullException.ThrowIfNull(timeframe);

        if (timeframe.Days is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "Kind='TimeframeProfile': the payload declares no 'days', so the span end cannot be stated in days. Every "
                + "timeframe declares the number of chapters its span holds (validated against spanMinutes at load).");
        }

        return timeframe.Days.Value;
    }

    /// <summary>The engine's elapsed-day number: <c>world.clock.day</c>.</summary>
    public static int ClockDay(int clockMinute) => clockMinute / MinutesPerDay;

    /// <summary>The 1-based chapter day the prose and the operator see (<c>world.clock.day + 1</c>).</summary>
    public static int DayNumber(int clockMinute) => ClockDay(clockMinute) + 1;

    /// <summary>The day the committed session is playing, from its clock.</summary>
    public static int CurrentDay(DramaState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return DayNumber(state.Clock.Minute);
    }

    /// <summary>
    /// The sleep the next beat's world advance must apply, in minutes, or 0. It is non-zero only when the LAST committed
    /// beat closed the day (a <c>day-closed</c> fact at that step) AND the clock has not already crossed the boundary in
    /// that same beat. The skip is the distance to the next day's start, so the new day opens at the same wall-clock hour
    /// it always does. Pure: it reads the committed facts and the committed clock, never a storylet and never a beat id —
    /// which is what makes a retry and a replay apply exactly the same night.
    /// </summary>
    public static int NightSkipMinutes(TimeframeProfile timeframe, DramaState state)
    {
        ArgumentNullException.ThrowIfNull(timeframe);
        ArgumentNullException.ThrowIfNull(state);

        if (!IsMultiDay(timeframe))
        {
            return 0;
        }

        var closedDay = ClosedClockDayAtStep(state, state.StepIndex);
        if (closedDay < 0)
        {
            return 0;
        }

        // If the closing beat's OWN advance already crossed the day's end, that commit journaled the close AND the new
        // day's open: the sleep already happened, and skipping again would close a day nobody played.
        if (ClockDay(state.Clock.Minute) > closedDay)
        {
            return 0;
        }

        var offset = state.Clock.Minute % MinutesPerDay;
        var skip = MinutesPerDay - offset;
        return skip <= 0 ? MinutesPerDay : skip;
    }

    /// <summary>
    /// The commit-stage pass. It runs after the beat's own facts (and after the scene boundary and the dyad history) and
    /// before the state is built, so the day facts are part of the same journaled step. A single-chapter span returns an
    /// empty result and writes NOTHING: the Party never opens a day.
    /// </summary>
    /// <param name="dayEnds">
    /// True when the committed beat's storylet declared <c>dayEnd</c> (the pack's night-closing world beat). It is the ONE
    /// content declaration that ends a day early; a beat that does not declare it ends a day only by the clock.
    /// </param>
    public static DayCycleResult Apply(
        DramaState state,
        IReadOnlyList<Fact> stepFacts,
        StepPlan plan,
        TimeframeProfile timeframe,
        int nightSkipMinutes,
        Func<string> nextFactId,
        bool dayEnds = false)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(stepFacts);
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(timeframe);
        ArgumentNullException.ThrowIfNull(nextFactId);

        if (nightSkipMinutes < 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"The world advance reported a night skip of {nightSkipMinutes} minutes; a skip cannot be negative.");
        }

        if (!IsMultiDay(timeframe))
        {
            return new DayCycleResult([], [], 0, OpenedFirstDay: false, ClosedDay: false, OpenedNextDay: false);
        }

        var startDay = ClockDay(plan.ClockStart);
        var endDay = ClockDay(plan.ClockEnd);
        var facts = new List<Fact>();
        var events = new List<DayEvent>();
        var openedFirst = false;
        var closed = false;
        var openedNext = false;

        // The span's first beat anchors day 1. Without it a resumed session would have no day-1 record at all, and "which
        // day is this" would be a derivation with nothing to compare against. A first beat whose own advance crosses the
        // day boundary is the one case where the boundary block already opens the new day, so the anchor is not written
        // twice; a first beat that ENDS the day (a bedtime straight off) anchors first, then closes.
        if (endDay == startDay
            && !HasFactType(state.Facts, OpenedFactType)
            && !HasFactType(stepFacts, OpenedFactType))
        {
            var day = DayNumber(plan.ClockEnd);
            var open = OpenFact(nextFactId(), day, ClockDay(plan.ClockEnd), ClockDay(plan.ClockEnd) * MinutesPerDay, plan);
            facts.Add(open);
            events.Add(new DayEvent(OpenedFactType, $"{day}:{ClockDay(plan.ClockEnd)}"));
            openedFirst = true;
        }

        if (endDay > startDay)
        {
            // A beat can cross at most one day's end with the shipped tempo bands; a jump over more than one (a declared
            // time-skip) still closes each day it left, so `day` never leaps without a close between.
            var reason = nightSkipMinutes > 0 ? NightReason : ClockReason;
            for (var day = startDay; day < endDay; day++)
            {
                if (ClosedAlready(state.Facts, day))
                {
                    // The night already closed this day on the bedtime beat; this beat only carries the clock over.
                    continue;
                }

                var chapterDay = day + 1;
                var at = (day + 1) * MinutesPerDay;
                var tally = Tally(state, stepFacts, day);
                facts.Add(CloseFact(nextFactId(), chapterDay, day, at, reason, tally, plan));
                facts.Add(SummaryFact(nextFactId(), chapterDay, day, at, Summarise(chapterDay, tally), plan));
                events.Add(new DayEvent(ClosedFactType, $"{chapterDay}:{day}:{reason}"));
                closed = true;
            }

            var nextDay = endDay + 1;
            facts.Add(OpenFact(nextFactId(), nextDay, endDay, endDay * MinutesPerDay, plan));
            events.Add(new DayEvent(OpenedFactType, $"{nextDay}:{endDay}"));
            openedNext = true;
        }
        else if (dayEnds && !ClosedAlready(state.Facts, startDay))
        {
            // THE NIGHT CLOSES: the committed beat declared `dayEnd` (the pack's world bedtime / the campground's
            // "the trailers go dark"), so the day ended. The close and the day's one-line summary are written HERE, on the
            // beat the night ended on, so the next day's first prose (the morning beat) already reads what the day held.
            // The next day OPENS on the first beat after the sleep — the world advance then carries the clock over the
            // boundary (see NightSkipMinutes) and that commit writes the `day-opened`.
            var chapterDay = startDay + 1;
            var at = (startDay + 1) * MinutesPerDay;
            var tally = Tally(state, stepFacts, startDay);
            facts.Add(CloseFact(nextFactId(), chapterDay, startDay, at, NightReason, tally, plan));
            facts.Add(SummaryFact(nextFactId(), chapterDay, startDay, at, Summarise(chapterDay, tally), plan));
            events.Add(new DayEvent(ClosedFactType, $"{chapterDay}:{startDay}:{NightReason}"));
            closed = true;
        }

        return new DayCycleResult(facts, events, nightSkipMinutes, openedFirst, closed, openedNext);
    }

    /// <summary>
    /// The most recent day summaries, oldest first, for the scene prompt: the next day's prose can refer to what the
    /// previous days held. Bounded to <paramref name="max"/> so a long stay cannot grow the prompt without limit; the
    /// facts are read back from the committed state, so a resumed session prints what it printed before.
    /// </summary>
    public static IReadOnlyList<string> RecentSummaries(DramaState state, int max = PromptSummaryWindow)
    {
        ArgumentNullException.ThrowIfNull(state);
        return RecentSummaries(state.Facts, max);
    }

    /// <summary>The same read from a fact list (the scene brief holds the committed facts, not the state).</summary>
    public static IReadOnlyList<string> RecentSummaries(IReadOnlyList<Fact> facts, int max = PromptSummaryWindow)
    {
        ArgumentNullException.ThrowIfNull(facts);
        if (max <= 0)
        {
            return [];
        }

        var summaries = new List<(int Day, string Text)>();
        foreach (var fact in facts)
        {
            if (!string.Equals(fact.FactTypeId, SummaryFactType, StringComparison.Ordinal))
            {
                continue;
            }

            if (!fact.Args.TryGetValue(TextArgument, out var raw) || raw is not string text)
            {
                continue;
            }

            var day = 0;
            if (fact.Args.TryGetValue(DayArgument, out var rawDay) && rawDay is decimal value)
            {
                day = (int)value;
            }

            summaries.Add((day, text));
        }

        summaries.Sort(static (left, right) => left.Day.CompareTo(right.Day));
        var start = 0;
        if (summaries.Count > max)
        {
            start = summaries.Count - max;
        }
        var lines = new List<string>(summaries.Count - start);
        for (var index = start; index < summaries.Count; index++)
        {
            lines.Add(summaries[index].Text);
        }

        return lines;
    }

    /// <summary>
    /// True when the fact type is one of the day facts. The commit's effect and perception passes use it to skip them:
    /// they are engine bookkeeping with no catalog entry (like <c>thread-*</c> and <c>milestone</c>), so a catalog lookup
    /// for them would be a category error.
    /// </summary>
    public static bool IsDayFactType(string factTypeId)
        => string.Equals(factTypeId, OpenedFactType, StringComparison.Ordinal)
            || string.Equals(factTypeId, ClosedFactType, StringComparison.Ordinal)
            || string.Equals(factTypeId, SummaryFactType, StringComparison.Ordinal);

    /// <summary>
    /// The per-day finish count for one dyad — the reading the design calls <c>dyad.finishesToday</c>, derived from the
    /// committed facts and the <c>world.clock.day</c> their clock stamp falls in. A new day starts the count at 0 by
    /// construction (no finish of the new day exists yet); the session-scoped total is
    /// <c>count(fact('finish', {…}))</c> and is deliberately untouched by the boundary.
    /// </summary>
    public static int FinishesToday(
        IReadOnlyList<Fact> facts,
        int clockMinute,
        string firstAgentId,
        string secondAgentId)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentException.ThrowIfNullOrWhiteSpace(firstAgentId);
        ArgumentException.ThrowIfNullOrWhiteSpace(secondAgentId);

        var day = ClockDay(clockMinute);
        var count = 0;
        foreach (var fact in facts)
        {
            if (!string.Equals(fact.FactTypeId, SceneBoundary.FinishFactType, StringComparison.Ordinal))
            {
                continue;
            }

            if (ClockDay(fact.ClockMinute) != day || !MentionsBoth(fact, firstAgentId, secondAgentId))
            {
                continue;
            }

            count++;
        }

        return count;
    }

    /// <summary>The day a fact belongs to, by its own clock stamp (<c>world.clock.day</c>).</summary>
    public static int DayOfFact(Fact fact)
    {
        ArgumentNullException.ThrowIfNull(fact);
        return ClockDay(fact.ClockMinute);
    }

    /// <summary>The one-line journal form of the pass.</summary>
    public static string Detail(DayCycleResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        if (result.Events.Count == 0)
        {
            return "none";
        }

        var parts = new List<string>(result.Events.Count);
        foreach (var dayEvent in result.Events)
        {
            parts.Add(dayEvent.Kind + ":" + dayEvent.Detail);
        }

        return string.Join(",", parts);
    }

    private static DayTally Tally(DramaState state, IReadOnlyList<Fact> stepFacts, int day)
    {
        var beats = new SortedSet<int>();
        var scenes = 0;
        var finishes = 0;
        var herFinishes = 0;
        var milestones = 0;
        var discoveries = 0;
        var themes = new SortedSet<string>(StringComparer.Ordinal);
        var places = new SortedSet<string>(StringComparer.Ordinal);
        var wifeId = WifeOf(state);

        CountInto(state.Facts, wifeId, day, beats, ref scenes, ref finishes, ref herFinishes, ref milestones, ref discoveries, themes, places);
        CountInto(stepFacts, wifeId, day, beats, ref scenes, ref finishes, ref herFinishes, ref milestones, ref discoveries, themes, places);

        return new DayTally(beats.Count, scenes, finishes, herFinishes, milestones, discoveries, themes, places);
    }

    private static string? WifeOf(DramaState state)
    {
        foreach (var agent in state.Agents.Values)
        {
            if (string.Equals(agent.Role, "wife", StringComparison.Ordinal))
            {
                return agent.AgentId;
            }
        }

        return null;
    }

    private static void CountInto(
        IReadOnlyList<Fact> facts,
        string? wifeId,
        int day,
        SortedSet<int> beats,
        ref int scenes,
        ref int finishes,
        ref int herFinishes,
        ref int milestones,
        ref int discoveries,
        SortedSet<string> themes,
        SortedSet<string> places)
    {
        foreach (var fact in facts)
        {
            if (ClockDay(fact.ClockMinute) != day)
            {
                continue;
            }

            switch (fact.FactTypeId)
            {
                case SceneBoundary.OpenFactType:
                    scenes++;
                    AddPlace(fact, places);
                    break;

                case SceneBoundary.FinishFactType:
                    finishes++;
                    if (fact.Args.TryGetValue("a", out var finisher) && finisher is string finisherId
                        && wifeId is not null
                        && string.Equals(finisherId, wifeId, StringComparison.Ordinal))
                    {
                        herFinishes++;
                    }

                    if (fact.Args.TryGetValue("place", out var place) && place is string placeText)
                    {
                        places.Add(placeText);
                    }

                    break;

                case StateCommitter.MilestoneFactType:
                    milestones++;
                    break;

                case SceneBoundary.DiscoveredFactType:
                case SceneBoundary.NearDiscoveryFactType:
                    discoveries++;
                    break;

                case "theme-ignited":
                    if (fact.Args.TryGetValue("theme", out var theme) && theme is string themeId)
                    {
                        themes.Add(themeId);
                    }

                    break;
            }

            if (string.Equals(fact.FactTypeId, "moved", StringComparison.Ordinal)
                || string.Equals(fact.FactTypeId, "arrived", StringComparison.Ordinal))
            {
                AddPlace(fact, places);
            }

            beats.Add(fact.StepIndex);
        }
    }

    private static void AddPlace(Fact fact, SortedSet<string> places)
    {
        if (fact.Args.TryGetValue("loc", out var loc) && loc is string location && location.Length > 0)
        {
            places.Add(location);
        }
    }

    private static string Summarise(int chapterDay, DayTally tally)
    {
        var body = new StringBuilder();
        body.Append("Day ").Append(chapterDay.ToString(CultureInfo.InvariantCulture)).Append(": ");
        body.Append(tally.Beats.ToString(CultureInfo.InvariantCulture));
        body.Append(tally.Beats == 1 ? " beat" : " beats");

        if (tally.Places.Count > 0)
        {
            body.Append("; places ").Append(string.Join(", ", tally.Places));
        }

        body.Append("; ").Append(tally.Scenes.ToString(CultureInfo.InvariantCulture));
        body.Append(tally.Scenes == 1 ? " scene" : " scenes");
        body.Append(", ").Append(tally.Finishes.ToString(CultureInfo.InvariantCulture));
        body.Append(tally.Finishes == 1 ? " finish" : " finishes");
        if (tally.HerFinishes > 0)
        {
            body.Append(" (").Append(tally.HerFinishes.ToString(CultureInfo.InvariantCulture)).Append(" hers)");
        }

        if (tally.Milestones > 0)
        {
            body.Append("; ").Append(tally.Milestones.ToString(CultureInfo.InvariantCulture));
            body.Append(tally.Milestones == 1 ? " milestone" : " milestones");
        }

        if (tally.Discoveries > 0)
        {
            body.Append("; ").Append(tally.Discoveries.ToString(CultureInfo.InvariantCulture));
            body.Append(tally.Discoveries == 1 ? " discovery" : " discoveries");
        }

        if (tally.Themes.Count > 0)
        {
            body.Append("; themes ").Append(string.Join(", ", tally.Themes));
        }

        body.Append('.');
        return body.ToString();
    }

    /// <summary>True when a <c>day-closed</c> fact already closed the day whose <c>world.clock.day</c> is this number.</summary>
    private static bool ClosedAlready(IReadOnlyList<Fact> facts, int clockDay)
    {
        foreach (var fact in facts)
        {
            if (string.Equals(fact.FactTypeId, ClosedFactType, StringComparison.Ordinal)
                && fact.Args.TryGetValue(ClockDayArgument, out var raw)
                && raw is decimal value
                && (int)value == clockDay)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The <c>world.clock.day</c> a <c>day-closed</c> fact at this step closed, or -1 when this step closed no day. It is
    /// how <see cref="NightSkipMinutes"/> tells "the night ended here" from "this beat already crossed the day's end".
    /// </summary>
    private static int ClosedClockDayAtStep(DramaState state, int stepIndex)
    {
        var closedDay = -1;
        foreach (var fact in state.Facts)
        {
            if (fact.StepIndex != stepIndex || !string.Equals(fact.FactTypeId, ClosedFactType, StringComparison.Ordinal))
            {
                continue;
            }

            if (fact.Args.TryGetValue(ClockDayArgument, out var raw) && raw is decimal value)
            {
                closedDay = (int)value;
            }
        }

        return closedDay;
    }

    private static bool HasFactType(IReadOnlyList<Fact> facts, string factTypeId)
    {
        foreach (var fact in facts)
        {
            if (string.Equals(fact.FactTypeId, factTypeId, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static bool MentionsBoth(Fact fact, string first, string second)
        => (fact.Args.TryGetValue("a", out var a) && a is string aId && string.Equals(aId, first, StringComparison.Ordinal)
                && fact.Args.TryGetValue("b", out var b) && b is string bId && string.Equals(bId, second, StringComparison.Ordinal))
            || (fact.Args.TryGetValue("a", out var a2) && a2 is string aId2 && string.Equals(aId2, second, StringComparison.Ordinal)
                && fact.Args.TryGetValue("b", out var b2) && b2 is string bId2 && string.Equals(bId2, first, StringComparison.Ordinal));

    private static Fact OpenFact(string factId, int day, int clockDay, int at, StepPlan plan)
        => DayFact(factId, OpenedFactType, day, clockDay, at, plan, null);

    private static Fact CloseFact(
        string factId,
        int day,
        int clockDay,
        int at,
        string reason,
        DayTally tally,
        StepPlan plan)
    {
        var args = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            [DayArgument] = (decimal)day,
            [ClockDayArgument] = (decimal)clockDay,
            [AtArgument] = (decimal)at,
            [ReasonArgument] = reason,
            [BeatsArgument] = (decimal)tally.Beats,
            [FinishesArgument] = (decimal)tally.Finishes,
            [ScenesArgument] = (decimal)tally.Scenes,
        };

        return DayFact(factId, ClosedFactType, args, plan);
    }

    private static Fact SummaryFact(string factId, int day, int clockDay, int at, string text, StepPlan plan)
    {
        var args = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            [DayArgument] = (decimal)day,
            [ClockDayArgument] = (decimal)clockDay,
            [AtArgument] = (decimal)at,
            [TextArgument] = text,
        };

        return DayFact(factId, SummaryFactType, args, plan);
    }

    private static Fact DayFact(string factId, string factType, int day, int clockDay, int at, StepPlan plan, string? reason)
    {
        var args = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            [DayArgument] = (decimal)day,
            [ClockDayArgument] = (decimal)clockDay,
            [AtArgument] = (decimal)at,
        };

        if (reason is not null)
        {
            args[ReasonArgument] = reason;
        }

        return DayFact(factId, factType, args, plan);
    }

    private static Fact DayFact(string factId, string factType, SortedDictionary<string, object> args, StepPlan plan)
        => new(
            factId,
            factType,
            args,
            StateCommitter.Provenance,
            // Engine bookkeeping: nobody perceives "the day closed". The prompt reads the summary through the setting
            // section, not through a character's history.
            FactChannels.Backstory,
            true,
            plan.ClockEnd,
            plan.StepIndex,
            false,
            null,
            null);

    /// <summary>The counts a day's summary is made of. The BEATS are the distinct committed steps that produced facts
    /// stamped in that day, so "three beats" is a real count and not a guess.</summary>
    private sealed record DayTally(
        int Beats,
        int Scenes,
        int Finishes,
        int HerFinishes,
        int Milestones,
        int Discoveries,
        IReadOnlyCollection<string> Themes,
        IReadOnlyCollection<string> Places);
}
