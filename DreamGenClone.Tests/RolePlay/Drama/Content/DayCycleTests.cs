using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama;
using Xunit;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// STEP 10 — CHAPTERS / MULTI-DAY SPANS (2026-11-23; TIME-AND-OCCASIONS-DESIGN §3.1/§3.2, THEME-MODEL §3).
/// <para>
/// <b>The claim under test.</b> A scenario's span is the only real difference between the scenarios: the Party is one
/// night, the Campground is fourteen days. The span is a DECLARATION on the timeframe (<c>chapterUnit</c> + <c>days</c>),
/// and a multi-day span plays one day at a time: the day ends when the night closes on the pack's <c>dayEnd</c> world
/// beat (the sleep is a declared skip on the next beat's advance) or when the clock itself passes the day's end. The
/// boundary is journaled (<c>day-closed</c> / <c>day-opened</c> / <c>day-summary</c>) and the day number is the engine's
/// <c>world.clock.day</c>. Nothing about which beats may be played changes: no phase, no slot order (D-06).
/// </para>
/// <para>
/// Every proof here is deterministic and runs the real engine classes over the real committed-pack timeframes where it
/// matters (<see cref="CampgroundTimeframe"/> / <see cref="PartyTimeframe"/> read from <c>content/drama</c>), so the proof
/// is about the shipped content and not only about a fixture.
/// </para>
/// </summary>
public sealed class DayCycleTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";

    // ── the declaration ─────────────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void TheTwoShippedSpansDeclareTheirChapterUnit_OneNightAndFourteenDays()
    {
        var party = PartyTimeframe();
        Assert.False(DayCycle.IsMultiDay(party));
        Assert.Equal(TimeframeProfile.ChapterUnitNight, party.ChapterUnit);
        Assert.Equal(1, DayCycle.DeclaredDays(party));

        var campground = CampgroundTimeframe();
        Assert.True(DayCycle.IsMultiDay(campground));
        Assert.Equal(TimeframeProfile.ChapterUnitDay, campground.ChapterUnit);
        Assert.Equal(14, DayCycle.DeclaredDays(campground));
        Assert.Equal(14, TimeframeProfile.DaysFor(campground.SpanMinutes));
    }

    [Fact]
    public void APayloadWithoutAChapterUnit_IsANamedFailure_NotADefault()
    {
        // Serialising a payload that omits the declaration is exactly what an older fixture/payload would carry. The
        // engine refuses to guess: the unit is the scenario's SHAPE (one night versus a stay), not something to infer.
        var missingUnit = new TimeframeProfile(
            new TimeOfDay(0, 540),
            20160,
            EndBehavior.OfferExtend,
            [new IntensityEnvelopePoint(0m, 1m, 5)],
            new HistoryWindow(12, 6),
            ChapterUnit: null,
            Days: 14);
        var json = JsonSerializer.Serialize(missingUnit, DramaJson.Options);
        var error = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.TimeframeProfile, "timeframe.test", json));
        Assert.Contains("chapterUnit", error.Message, StringComparison.Ordinal);

        // A day count that does not match the span is the same class of failure: the declaration and the clock must agree.
        var wrongDays = new TimeframeProfile(
            new TimeOfDay(0, 540),
            20160,
            EndBehavior.OfferExtend,
            [new IntensityEnvelopePoint(0m, 1m, 5)],
            new HistoryWindow(12, 6),
            TimeframeProfile.ChapterUnitDay,
            Days: 3);
        var daysJson = JsonSerializer.Serialize(wrongDays, DramaJson.Options);
        var daysError = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.TimeframeProfile, "timeframe.test", daysJson));
        Assert.Contains("days", daysError.Message, StringComparison.Ordinal);

        // A 'night' unit cannot hold more than one chapter.
        var nightMany = wrongDays with { ChapterUnit = TimeframeProfile.ChapterUnitNight, Days = 3 };
        var nightJson = JsonSerializer.Serialize(nightMany, DramaJson.Options);
        Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.TimeframeProfile, "timeframe.test", nightJson));

        // The shipped campground payload passes the same validator: the declaration in the pack is a legal one.
        var campground = CampgroundTimeframe();
        var valid = Assert.IsType<TimeframeProfile>(PayloadSchemaValidator.Validate(
            CatalogKinds.TimeframeProfile,
            "timeframe.campground",
            JsonSerializer.Serialize(campground, DramaJson.Options)));
        Assert.Equal(14, DayCycle.DeclaredDays(valid));
    }

    // ── level proof (a): day 1 plays, closes and day 2 opens, journaled and numbered ──────────────────────────────

    [Fact]
    public void LevelProofA_AMultiDaySessionPlaysDayOne_ClosesIt_AndOpensDayTwo_OnTheBedtime()
    {
        var timeframe = CampgroundTimeframe();

        // The span's first commit anchors day 1 (`world.clock.day` 0), so a resumed session has a day-1 record.
        var first = DayCycle.Apply(
            DramaFixtures.State(clockMinute: 0, stepIndex: 0),
            [],
            Plan(clockStart: 0, clockEnd: 20, stepIndex: 1),
            timeframe,
            nightSkipMinutes: 0,
            DramaFixtures.FactIds());
        var opened = Assert.Single(first.Facts, fact => fact.FactTypeId == DayCycle.OpenedFactType);
        Assert.Equal(1m, opened.Args[DayCycle.DayArgument]);
        Assert.Equal(0m, opened.Args[DayCycle.ClockDayArgument]);
        Assert.True(first.OpenedFirstDay);

        // Day 1 runs: the night-closing beat commits at 22:10 (clock 800, still `world.clock.day` 0). THE NIGHT CLOSES
        // HERE: the beat's storylet declares `dayEnd`, so the commit closes the day and journals its one-line summary —
        // the morning beat's prose already reads it.
        var beforeNight = DramaFixtures.State(clockMinute: 800, stepIndex: 6, facts: [opened]);
        Assert.Equal(1, DayCycle.CurrentDay(beforeNight));

        var night = DayCycle.Apply(
            DramaFixtures.State(clockMinute: 780, stepIndex: 5, facts: [opened]),
            [],
            Plan(clockStart: 780, clockEnd: 800, stepIndex: 6),
            timeframe,
            nightSkipMinutes: 0,
            DramaFixtures.FactIds(),
            dayEnds: true);

        var close = Assert.Single(night.Facts, fact => fact.FactTypeId == DayCycle.ClosedFactType);
        Assert.Equal(1m, close.Args[DayCycle.DayArgument]);
        Assert.Equal(0m, close.Args[DayCycle.ClockDayArgument]);
        Assert.Equal(DayCycle.NightReason, close.Args["reason"]);
        Assert.Equal(1440m, close.Args["at"]);
        Assert.True(night.ClosedDay);
        Assert.False(night.OpenedNextDay);

        // The summary is one short line for the closed day, and it is a fact (readable by the next day's prose).
        var summary = Assert.Single(night.Facts, fact => fact.FactTypeId == DayCycle.SummaryFactType);
        var text = Assert.IsType<string>(summary.Args["text"]);
        Assert.StartsWith("Day 1:", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Day 2", text, StringComparison.Ordinal);

        // THE SLEEP is applied by the next beat's world advance: the close at step 6 is the trigger, and the distance to
        // the next day's start (1440) is the night.
        var afterNight = beforeNight with { Facts = [.. beforeNight.Facts, .. night.Facts] };
        var skip = DayCycle.NightSkipMinutes(timeframe, afterNight);
        Assert.Equal(640, skip); // 22:10 -> 09:00 the next morning: 10 hours 40 minutes

        // The first beat of the new day OPENS it — the counter advanced by exactly one and journaled, at the boundary the
        // clock crossed. The close is not re-written (the day already closed on the night-closing beat).
        var morning = DayCycle.Apply(
            afterNight,
            [],
            Plan(clockStart: 800, clockEnd: 800 + skip + 20, stepIndex: 7),
            timeframe,
            skip,
            DramaFixtures.FactIds());

        var openedNext = Assert.Single(morning.Facts, fact => fact.FactTypeId == DayCycle.OpenedFactType);
        Assert.Equal(2m, openedNext.Args[DayCycle.DayArgument]);
        Assert.Equal(1m, openedNext.Args[DayCycle.ClockDayArgument]);
        Assert.True(morning.OpenedNextDay);
        Assert.False(morning.ClosedDay);
        Assert.DoesNotContain(morning.Facts, fact => fact.FactTypeId == DayCycle.ClosedFactType);

        // The day number is `world.clock.day` + 1, the same number the prompt prints, and it is derived from the clock the
        // state will hold — not from a session counter.
        Assert.Equal(2, DayCycle.CurrentDay(DramaFixtures.State(clockMinute: 800 + skip + 20)));
        Assert.Equal(DayCycle.ClockDay(800 + skip + 20), AwakeningDrift.DayOf(800 + skip + 20));
    }

    [Fact]
    public void TheOrdinaryClockCrossing_AlsoClosesTheDay_AndTheNightCanOnlySkipOnce()
    {
        var timeframe = CampgroundTimeframe();

        // A night-closing beat whose OWN advance crossed the boundary (08:40 -> 09:00) already slept: its commit wrote
        // the close AND the new day's open, so the next beat must not sleep another day.
        var carried = DramaFixtures.State(clockMinute: 1460, stepIndex: 4, facts: []);
        var closedAtBedtime = DayClosed(step: 4, clockMinute: 1460, day: 1, clockDay: 0);
        var afterBoundary = carried with { Facts = [.. carried.Facts, closedAtBedtime] };
        Assert.Equal(0, DayCycle.NightSkipMinutes(timeframe, afterBoundary));

        // A beat whose own advance crosses the day's end closes it too, with the clock's reason (no night skip involved).
        var crossing = DayCycle.Apply(
            DramaFixtures.State(clockMinute: 1420, stepIndex: 9, facts: []),
            [],
            Plan(clockStart: 1420, clockEnd: 1460, stepIndex: 10),
            timeframe,
            nightSkipMinutes: 0,
            DramaFixtures.FactIds());
        var close = Assert.Single(crossing.Facts, fact => fact.FactTypeId == DayCycle.ClosedFactType);
        Assert.Equal(DayCycle.ClockReason, close.Args["reason"]);
        // The boundary's own open IS the span's first anchor here: a first beat that crosses must not write two opens.
        var open = Assert.Single(crossing.Facts, fact => fact.FactTypeId == DayCycle.OpenedFactType);
        Assert.Equal(2m, open.Args[DayCycle.DayArgument]);
        Assert.Equal(1m, open.Args[DayCycle.ClockDayArgument]);
    }

    // ── level proof (b): day-scoped counters reset, session-scoped state does not ────────────────────────────────

    [Fact]
    public void LevelProofB_DayScopedCountersResetAtTheBoundary_AndSessionScopedStateDoesNot()
    {
        var dayOneFinish = Finish(factId: "fin-1", clockMinute: 600, act: "manual");
        var intimacy = DramaFixtures.MakeFact("intimacy-1", "intimacy-step", 600, ("a", Wife), ("b", Other));
        var facts = new List<Fact> { dayOneFinish, intimacy };

        // Day 0 is day 1: the dyad's finishes-today counter reads 1, and the session's total is 1 too.
        Assert.Equal(1, DayCycle.FinishesToday(facts, 600, Wife, Other));
        Assert.Equal(1, CountType(facts, "finish"));

        // Day 1 is day 2: the per-day counter is back to 0 (the day's own reset), while the session's total — and the
        // encounter memory — are untouched. That is the difference the requirement turns on.
        var nextDay = 1440 + 600;
        Assert.Equal(0, DayCycle.FinishesToday(facts, nextDay, Wife, Other));
        Assert.Equal(1, CountType(facts, "finish"));
        Assert.Equal(1, CountType(facts, "intimacy-step"));
        Assert.Equal(0, DayCycle.DayOfFact(dayOneFinish));
        Assert.Equal(1, DayCycle.DayOfFact(Finish("fin-next", nextDay, "manual")));

        // The awakening drift's 3-per-day cap is keyed on the SAME day number, so it resets at the same boundary by
        // construction (a new day reads zero prior encounters; the mechanism itself is pinned by AwakeningCompleteTests).
        Assert.Equal(DayCycle.ClockDay(600), AwakeningDrift.DayOf(600));
        Assert.Equal(DayCycle.ClockDay(nextDay), AwakeningDrift.DayOf(nextDay));
        Assert.NotEqual(AwakeningDrift.DayOf(600), AwakeningDrift.DayOf(nextDay));
    }

    [Fact]
    public void TheDayTallyCountsTheClosedDaysOwnFacts_NotTheSessions()
    {
        var timeframe = CampgroundTimeframe();
        var dayOne = new List<Fact>
        {
            Finish("fin-d1", 600, "manual"),
            DramaFixtures.MakeFact("intimacy-d1", "intimacy-step", 620, ("a", Wife), ("b", Other)),
            DramaFixtures.MakeFact("step-d1", "moved", 640, ("a", Wife), ("loc", "fire-pit")),
        };
        var dayTwo = Finish("fin-d2", 1500, "oral");

        var result = DayCycle.Apply(
            DramaFixtures.State(clockMinute: 2860, stepIndex: 9, facts: [.. dayOne, dayTwo]),
            [],
            Plan(clockStart: 2860, clockEnd: 2900, stepIndex: 10),
            timeframe,
            nightSkipMinutes: 0,
            DramaFixtures.FactIds());

        var close = Assert.Single(result.Facts, fact => fact.FactTypeId == DayCycle.ClosedFactType);
        // The closed day is `world.clock.day` 1 (day 2 of the stay), so its tally sees ONE finish — the day-two one — and
        // not the session's two.
        Assert.Equal(2m, close.Args[DayCycle.DayArgument]);
        Assert.Equal(1m, close.Args["finishes"]);
        var summary = Assert.Single(result.Facts, fact => fact.FactTypeId == DayCycle.SummaryFactType);
        Assert.Contains("1 finish", (string)summary.Args["text"], StringComparison.Ordinal);
    }

    // ── level proof (c): arcs and memory persist; nothing ages on the boundary ──────────────────────────────────

    [Fact]
    public void LevelProofC_AMilestoneFromDayOne_IsStillThereOnDayFive()
    {
        var timeframe = CampgroundTimeframe();
        var milestoneFact = new Fact(
            "milestone-1",
            StateCommitter.MilestoneFactType,
            new SortedDictionary<string, object>(StringComparer.Ordinal),
            "Engine",
            FactChannels.Public,
            true,
            600,
            3,
            true,
            null,
            null);
        var arc = new ArcInstance(
            "arc-instance-1",
            "arc.affair",
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["wife"] = Wife, ["other"] = Other },
            0,
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["first-flirt"] = "f3:1" },
            Basin: null);

        var state = DramaFixtures.State(clockMinute: 600, stepIndex: 3, facts: [milestoneFact], arcs: [arc]);

        // Cross four day boundaries, each the real two-commit sequence: the night-closing beat closes the day, and the
        // first beat of the new day opens it. The boundary writes day facts and NOTHING else: no arc update, no fact
        // removal, no aging pass. A milestone from day 1 is still a milestone on day 5.
        for (var boundary = 0; boundary < 4; boundary++)
        {
            var start = (boundary * 1440) + 1400;
            var nightStep = 10 + (boundary * 2);
            state = state with { Clock = new WorldClock(start), StepIndex = nightStep };
            var night = DayCycle.Apply(
                state,
                [],
                Plan(clockStart: start, clockEnd: start + 20, stepIndex: nightStep + 1),
                timeframe,
                nightSkipMinutes: 0,
                DramaFixtures.FactIds(),
                dayEnds: true);
            state = state with
            {
                Facts = [.. state.Facts, .. night.Facts],
                Clock = new WorldClock(start + 20),
                StepIndex = nightStep + 1,
            };

            var skip = DayCycle.NightSkipMinutes(timeframe, state);
            var morning = DayCycle.Apply(
                state,
                [],
                Plan(clockStart: start + 20, clockEnd: start + 20 + skip, stepIndex: nightStep + 2),
                timeframe,
                skip,
                DramaFixtures.FactIds());
            state = state with
            {
                Facts = [.. state.Facts, .. morning.Facts],
                Clock = new WorldClock(start + 20 + skip),
                StepIndex = nightStep + 2,
            };
        }

        Assert.Equal(5, DayCycle.CurrentDay(state));
        Assert.Contains(state.Facts, fact => fact.FactId == "milestone-1");
        Assert.Equal(4, CountType(state.Facts, DayCycle.ClosedFactType));
        var instance = Assert.Single(state.Arcs);
        Assert.Equal("f3:1", instance.Milestones["first-flirt"]);
        Assert.Null(instance.Basin);
    }

    // ── level proof (d): intimacy on day 1 makes day 2 an affair (lovers-before) ─────────────────────────────────

    [Fact]
    public void LevelProofD_CrossingTheDayBoundary_MakesTomorrowsNightAnAffair()
    {
        var timeframe = CampgroundTimeframe();
        var intimacy = DramaFixtures.MakeFact("intimacy-day-one", "intimacy-step", 780, ("a", Wife), ("b", Other));
        var state = DramaFixtures.State(clockMinute: 780, stepIndex: 5, facts: [intimacy]);

        // Later the same night: 20 minutes is not a history, it is the same night.
        var sameNight = DyadHistory.Apply(state, [], 6, 820, DramaFixtures.FactIds());
        Assert.Empty(sameNight);

        // The night closes (the day-ending beat) and the sleep carries the clock into day 2 — the exact boundary this
        // stage adds.
        var night = DayCycle.Apply(
            state,
            [],
            Plan(clockStart: 780, clockEnd: 800, stepIndex: 6),
            timeframe,
            nightSkipMinutes: 0,
            DramaFixtures.FactIds(),
            dayEnds: true);
        var closed = state with
        {
            Clock = new WorldClock(800),
            StepIndex = 6,
            Facts = [.. state.Facts, .. night.Facts],
        };
        var skip = DayCycle.NightSkipMinutes(timeframe, closed);
        var morningClock = 800 + skip + 20;
        Assert.Equal(2, DayCycle.CurrentDay(closed with { Clock = new WorldClock(morningClock) }));

        // Day 2's beat reads the day-one encounter as a PAST: one `lovers-before` fact, which makes the Fling's acts
        // ineligible and the Affair's acts eligible. That is the fling -> affair move, caused by the boundary.
        var nextDayNight = DyadHistory.Apply(closed, [], 7, morningClock, DramaFixtures.FactIds());
        var write = Assert.Single(nextDayNight);
        Assert.Equal("lovers-before", write.Fact.FactTypeId);
        Assert.Equal(Wife, write.Fact.Args["a"]);
        Assert.Equal(Other, write.Fact.Args["b"]);

        // Once written it is never written twice (a resumed day 3 does not re-earn day 1's history).
        var already = closed with { Facts = [.. closed.Facts, write.Fact] };
        Assert.Empty(DyadHistory.Apply(already, [], 8, morningClock + 1440, DramaFixtures.FactIds()));
    }

    // ── level proof (e): the span end closes after the declared days ─────────────────────────────────────────────

    [Fact]
    public void LevelProofE_TheSpanEndClosesAfterTheDeclaredFourteenDays()
    {
        var timeframe = CampgroundTimeframe();
        Assert.Equal(14, DayCycle.DeclaredDays(timeframe));
        Assert.Equal(20160, timeframe.SpanMinutes);

        // Day by day: the night-closing beat ends each day and the sleep lands the clock on the next day's start. After
        // the fourteenth day the clock is exactly at the declared span end — the existing timeline rule, unchanged, now
        // reached by days.
        var state = DramaFixtures.State(clockMinute: 0, stepIndex: 0, facts: []);
        for (var day = 0; day < 14; day++)
        {
            Assert.False(CompletionCheck.IsTimelineEnded(state, timeframe));
            var nightStep = day * 2 + 1;
            var start = day * 1440 + 780;
            state = state with { Clock = new WorldClock(start), StepIndex = nightStep };
            var night = DayCycle.Apply(
                state,
                [],
                Plan(clockStart: start, clockEnd: start + 20, stepIndex: nightStep + 1),
                timeframe,
                nightSkipMinutes: 0,
                DramaFixtures.FactIds(),
                dayEnds: true);
            state = state with { Facts = [.. state.Facts, .. night.Facts], Clock = new WorldClock(start + 20), StepIndex = nightStep + 1 };
            var skip = DayCycle.NightSkipMinutes(timeframe, state);
            state = state with { Clock = new WorldClock(start + 20 + skip), StepIndex = nightStep + 2 };
        }

        Assert.Equal(14 * 1440, state.Clock.Minute);
        Assert.True(CompletionCheck.IsTimelineEnded(state, timeframe));
        Assert.Equal(15, DayCycle.CurrentDay(state));

        // The ending rules themselves are unchanged: at the span end a reached basin schedules the closing, and the
        // shipped content's unnamed closing is the fallback (the same path every other span end takes).
        var storylets = new List<StoryletEntry>
        {
            DramaFixtures.Closing("closing.campground", "arc.affair:unnamed"),
        };
        var completion = CompletionCheck.Evaluate(new CompletionInput(
            state,
            timeframe,
            storylets,
            ClosingStepPlayed: false,
            Recognizers: [DramaFixtures.MakeRecognizer("arc.affair")],
            HorizonMinute: WorldAdvancer.EndMinute(timeframe)));
        Assert.Equal(CompletionDecision.ClosingScheduled, completion.Decision);
        Assert.Equal("closing.campground", completion.ClosingStoryletId);
    }

    // ── level proof (f): the party never opens a day 2 ──────────────────────────────────────────────────────────

    [Fact]
    public void LevelProofF_ThePartyNeverOpensADayTwo_EvenOnItsOwnBedtimeBeat()
    {
        var timeframe = PartyTimeframe();
        Assert.False(DayCycle.IsMultiDay(timeframe));

        // The party's own night-closing beat still plays (it is content), but a single-chapter span runs no boundary: no
        // skip, no facts — not even when the beat declares `dayEnd`.
        var state = DramaFixtures.State(clockMinute: 600, stepIndex: 9, facts: [Finish("fin-party", 620, "manual")]);
        Assert.Equal(0, DayCycle.NightSkipMinutes(timeframe, state));

        var result = DayCycle.Apply(
            state,
            [],
            Plan(clockStart: 620, clockEnd: 660, stepIndex: 10),
            timeframe,
            nightSkipMinutes: 0,
            DramaFixtures.FactIds(),
            dayEnds: true);
        Assert.Empty(result.Facts);
        Assert.Empty(result.Events);
        Assert.False(result.OpenedFirstDay);
        Assert.False(result.ClosedDay);
        Assert.False(result.OpenedNextDay);

        // And even a clock far past a day's worth of minutes writes nothing: there is no second chapter to open.
        var late = DayCycle.Apply(
            state,
            [],
            Plan(clockStart: 600, clockEnd: 1400, stepIndex: 11),
            timeframe,
            nightSkipMinutes: 0,
            DramaFixtures.FactIds());
        Assert.Empty(late.Facts);
    }

    // ── resume ──────────────────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void AResumedMultiDaySession_ContinuesOnTheDayItsClockSays_NotOnDayOne()
    {
        var timeframe = CampgroundTimeframe();
        // Day 3 of the stay: the clock is 2*1440 + 600, and the committed day facts say day 3 opened.
        var dayThreeClock = 2 * 1440 + 600;
        var state = DramaFixtures.State(
            clockMinute: dayThreeClock,
            stepIndex: 40,
            facts: [DayOpened(step: 38, clockMinute: 2 * 1440, day: 3, clockDay: 2)]);

        Assert.Equal(3, DayCycle.CurrentDay(state));

        // Resuming plays the next ordinary beat: no day-1 anchor is re-written, no boundary is invented, and the day is
        // still day 3. Nothing in the pass reads a "session just started" flag.
        var resumed = DayCycle.Apply(
            state,
            [],
            Plan(clockStart: dayThreeClock, clockEnd: dayThreeClock + 25, stepIndex: 41),
            timeframe,
            nightSkipMinutes: 0,
            DramaFixtures.FactIds());
        Assert.Empty(resumed.Facts);
        Assert.Equal(3, DayCycle.CurrentDay(state with { Clock = new WorldClock(dayThreeClock + 25) }));

        // The prompt's day reading and the facts' day reading are the same number.
        Assert.Equal(3, SettingAndTimeDay(dayThreeClock, 14));
    }

    [Fact]
    public void TheSceneBriefCarriesTheDaysAlreadyPlayed_ForTheNextDaysProse()
    {
        var summaryOne = DaySummary(day: 1, clockDay: 0, text: "Day 1: 4 beats; places fire-pit; 1 scene, 1 finish (1 hers).");
        var summaryTwo = DaySummary(day: 2, clockDay: 1, text: "Day 2: 3 beats; places beach; 1 scene, 0 finishes.");
        var facts = new List<Fact> { summaryOne, summaryTwo };

        var lines = DayCycle.RecentSummaries(facts);
        Assert.Equal(2, lines.Count);
        Assert.StartsWith("Day 1:", lines[0], StringComparison.Ordinal);
        Assert.StartsWith("Day 2:", lines[1], StringComparison.Ordinal);

        // Bounded: a fourteen-day stay does not grow the frame without limit.
        Assert.Single(DayCycle.RecentSummaries(facts, max: 1));
        Assert.Equal(2, DayCycle.RecentSummaries(facts, max: 3).Count);
        Assert.Empty(DayCycle.RecentSummaries([]));

        // The frame renders the line and names nobody who is not present (the D.8 rule): a day summary is counts and
        // places, never a cast list.
        var brief = new SceneBrief(
            "campground",
            "The campground",
            "long",
            "Normal",
            "one stage",
            1,
            1,
            4,
            8,
            8,
            1,
            2,
            "now",
            "high",
            "seen",
            "full",
            "none",
            "none",
            "muffled",
            "You believe you are alone here: nobody else is in this room.",
            [],
            [],
            [],
            [],
            [],
            [],
            [],
            [],
            ["a"],
            ["a"],
            Days: lines);
        var render = brief.Render();
        Assert.Contains("Previously:", render, StringComparison.Ordinal);
        Assert.Contains("Day 1:", render, StringComparison.Ordinal);
        Assert.Contains("Day 2:", render, StringComparison.Ordinal);
        Assert.DoesNotContain(Other, render, StringComparison.Ordinal);

        // A single-chapter span carries no days, and the frame is exactly what it was.
        var noDays = brief with { Days = [] };
        Assert.DoesNotContain("Previously:", noDays.Render(), StringComparison.Ordinal);
    }

    // ── day-scoped state: the places that must NOT be session-scoped ──────────────────────────────────────────

    [Fact]
    public void ArenaWindowsRecurEveryDay_BecauseTheyAreMinutesOfTheWallClock()
    {
        var timeframe = CampgroundTimeframe();

        // An arena's window is authored in minutes of the DAY; the engine converts the session clock through the
        // timeframe every beat. A window open at 21:30 on day 1 is open at 21:30 on day 5, so nothing about it is
        // session-scoped (and the pass is re-read per beat, never cached).
        var dayOneEvening = 780;                 // day 1, 22:00
        var dayFiveEvening = 4 * 1440 + 780;     // day 5, 22:00
        Assert.Equal(ArenaSchedule.MinuteOfDay(timeframe, dayOneEvening), ArenaSchedule.MinuteOfDay(timeframe, dayFiveEvening));

        var arena = new ActivityArena("night", "Night", "fire-pit", 1290, 30, ["wife"], ["social"], 0.8m);
        Assert.True(ArenaSchedule.IsLive(arena, ArenaSchedule.MinuteOfDay(timeframe, dayOneEvening)));
        Assert.True(ArenaSchedule.IsLive(arena, ArenaSchedule.MinuteOfDay(timeframe, dayFiveEvening)));
    }

    // ── wiring: the boundary runs through the real commit stage, not only as a pure function ───────────────────

    [Fact]
    public void TheCommitStageWritesTheDayFacts_BecauseTheBoundaryIsAStepOfTheNight()
    {
        var timeframe = CampgroundTimeframe();
        var dayOpened = DayOpened(step: 4, clockMinute: 780, day: 1, clockDay: 0);
        var state = DramaFixtures.State(clockMinute: 780, stepIndex: 4, facts: [dayOpened]);
        var storylet = DramaFixtures.MakeStorylet(
            "world.bedtime",
            initiatorRole: null,
            world: true,
            tags: ["content:world"],
            dayEnd: true);
        var plan = DramaFixtures.Plan("world.bedtime", clockStart: 780, clockEnd: 800, stepIndex: 5);

        var commit = StateCommitter.Commit(new CommitInput(
            state,
            plan,
            storylet,
            [],
            [],
            [storylet],
            [],
            timeframe,
            DramaFixtures.Settings(),
            new SortedDictionary<string, decimal>(StringComparer.Ordinal)
            {
                [DramaFixtures.LivingRoom] = 30m,
                [DramaFixtures.Garden] = 80m,
            },
            DramaFixtures.LocationMap(),
            new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)),
            DramaFixtures.LivingRoom,
            DramaFixtures.FactIds()));

        // The bedtime beat commits the close and its summary, and the commit log names the day stage. Day 1 was already
        // open, so no second anchor is written.
        Assert.Contains(commit.NewFacts, fact => fact.FactTypeId == DayCycle.ClosedFactType);
        Assert.Contains(commit.NewFacts, fact => fact.FactTypeId == DayCycle.SummaryFactType);
        Assert.DoesNotContain(commit.NewFacts, fact => fact.FactTypeId == DayCycle.OpenedFactType);
        Assert.Contains(commit.Steps, step => step.Stage == "day");
        Assert.Contains(commit.State.Facts, fact => fact.FactTypeId == DayCycle.ClosedFactType);

        // The same commit on the Party's single-chapter span writes no day facts at all.
        var partyStorylet = storylet;
        var partyCommit = StateCommitter.Commit(new CommitInput(
            DramaFixtures.State(clockMinute: 780, stepIndex: 4, facts: []),
            plan,
            partyStorylet,
            [],
            [],
            [partyStorylet],
            [],
            PartyTimeframe(),
            DramaFixtures.Settings(),
            new SortedDictionary<string, decimal>(StringComparer.Ordinal)
            {
                [DramaFixtures.LivingRoom] = 30m,
                [DramaFixtures.Garden] = 80m,
            },
            DramaFixtures.LocationMap(),
            new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)),
            DramaFixtures.LivingRoom,
            DramaFixtures.FactIds()));
        Assert.DoesNotContain(partyCommit.NewFacts, fact => DayCycle.IsDayFactType(fact.FactTypeId));
        Assert.DoesNotContain(partyCommit.Steps, step => step.Stage == "day");
    }

    // ── helpers ─────────────────────────────────────────────────────────────────────────────────────────────────

    private static StepPlan Plan(int clockStart, int clockEnd, int stepIndex)
        => DramaFixtures.Plan(
            "world.bedtime",
            clockStart: clockStart,
            clockEnd: clockEnd,
            stepIndex: stepIndex);

    private static Fact DayClosed(int step, int clockMinute, int day, int clockDay)
        => new(
            $"day-closed-{step}",
            DayCycle.ClosedFactType,
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                [DayCycle.DayArgument] = (decimal)day,
                [DayCycle.ClockDayArgument] = (decimal)clockDay,
                ["at"] = (decimal)((clockDay + 1) * 1440),
                ["reason"] = DayCycle.NightReason,
            },
            "Engine",
            FactChannels.Backstory,
            true,
            clockMinute,
            step,
            false,
            null,
            null);

    private static Fact DayOpened(int step, int clockMinute, int day, int clockDay)
        => new(
            $"day-opened-{step}",
            DayCycle.OpenedFactType,
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                [DayCycle.DayArgument] = (decimal)day,
                [DayCycle.ClockDayArgument] = (decimal)clockDay,
                ["at"] = (decimal)(clockDay * 1440),
            },
            "Engine",
            FactChannels.Backstory,
            true,
            clockMinute,
            step,
            false,
            null,
            null);

    private static Fact DaySummary(int day, int clockDay, string text)
        => new(
            $"day-summary-{day}",
            DayCycle.SummaryFactType,
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                [DayCycle.DayArgument] = (decimal)day,
                [DayCycle.ClockDayArgument] = (decimal)clockDay,
                ["at"] = (decimal)((clockDay + 1) * 1440),
                ["text"] = text,
            },
            "Engine",
            FactChannels.Backstory,
            true,
            (clockDay + 1) * 1440,
            5,
            false,
            null,
            null);

    private static Fact Finish(string factId, int clockMinute, string act)
        => new(
            factId,
            "finish",
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["a"] = Wife,
                ["b"] = Other,
                ["act"] = act,
                ["place"] = "On Thighs",
                ["scene"] = 1m,
            },
            "Engine",
            FactChannels.Private,
            true,
            clockMinute,
            3,
            false,
            null,
            null);

    private static int CountType(IReadOnlyList<Fact> facts, string factTypeId)
    {
        var count = 0;
        foreach (var fact in facts)
        {
            if (string.Equals(fact.FactTypeId, factTypeId, StringComparison.Ordinal))
            {
                count++;
            }
        }

        return count;
    }

    private static int SettingAndTimeDay(int clockMinute, int totalDays)
        => DreamGenClone.Web.Application.RolePlay.Drama.Prompts.SettingAndTime.DayOfStay(clockMinute, totalDays);

    private static TimeframeProfile PartyTimeframe()
        => LoadTimeframe("timeframe.the-party");

    private static TimeframeProfile CampgroundTimeframe()
        => LoadTimeframe("timeframe.campground");

    private static TimeframeProfile LoadTimeframe(string entryId)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(),
            "content",
            "drama",
            "TimeframeProfile",
            entryId + ".md")));
        return Assert.IsType<TimeframeProfile>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
