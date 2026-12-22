using System.Globalization;
using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Journal;

/// <summary>
/// ONE ACT A THEME COMMITTED ON A BEAT, read back from the plan's own journal (<c>ignition.actRecords</c>, with the older
/// <c>ignition.actFamilies</c> as the pre-record form). The workspace prints the family, the slot it came from and the
/// selector's reason, so "the theme acted" is visible on the operator's page and not only inside PlanJson.
/// </summary>
public sealed record NightThemeActView(string Family, string Slot, string Reason)
{
    /// <summary>The one display line: <c>act stag-vixen (Dominant, dominant)</c>.</summary>
    public string Line => "act " + Family + " (" + Slot + ", " + Reason + ")";
}

/// <summary>ONE LIVE THEME at the beat (<c>ignition.advances</c>): the slot, the stage it holds and the stage next.</summary>
public sealed record NightLiveThemeView(string Family, string Slot, string Stage, string NextStage)
{
    /// <summary>The one display line: <c>stag-vixen (Dominant, ignited -> pattern)</c>.</summary>
    public string Line => Family + " (" + Slot + ", " + Stage + " -> " + NextStage + ")";
}

/// <summary>
/// THE THEME COLUMN OF ONE BEAT (THEMES-IGNITE, THEME LIVENESS, THEME EXHAUSTION): the family that ignited on this beat
/// with its slot, the act(s) the draw committed, the release(s) the read reported (<c>dud</c>, <c>exhausted</c>,
/// <c>decayed</c>), the themes still live, and the act reservation's own journal line. Every field is read from the plan's
/// <c>ignition</c> report exactly as the engine wrote it; nothing is recomputed here.
/// </summary>
public sealed record NightThemeView(
    string? IgnitedTheme,
    string? IgnitedSlot,
    IReadOnlyList<NightThemeActView> Acts,
    IReadOnlyList<string> DudReleases,
    IReadOnlyList<string> ExhaustedReleases,
    IReadOnlyList<string> Decayed,
    IReadOnlyList<NightLiveThemeView> Live,
    string? ReservationLine)
{
    /// <summary>The ignition line: <c>ignited stag-vixen -> Dominant</c>, or null when no theme took a slot.</summary>
    public string? IgnitedLine => IgnitedTheme is null ? null : "ignited " + IgnitedTheme + " -> " + IgnitedSlot;

    /// <summary>True when the beat carries no theme record at all (a prologue, or a plan written before themes).</summary>
    public bool IsEmpty => IgnitedTheme is null
        && Acts.Count == 0
        && DudReleases.Count == 0
        && ExhaustedReleases.Count == 0
        && Decayed.Count == 0
        && Live.Count == 0
        && ReservationLine is null;
}

/// <summary>ONE ARENA LIVE AT THE BEAT (<c>plan.arenas</c>): its label, its place, and who of its cast is actually there.</summary>
public sealed record NightArenaView(
    string Label,
    string Place,
    bool CoPresent,
    IReadOnlyList<string> PresentRoles,
    IReadOnlyList<string> AbsentRoles)
{
    /// <summary>
    /// The one display line: <c>Drinks in the living room at Living room (everyone expected is there)</c>, or with the
    /// missing roles named. The roles are the timetable's own authored role names, never agent ids.
    /// </summary>
    public string Line
    {
        get
        {
            var people = CoPresent
                ? "everyone expected is there"
                : "missing " + string.Join(", ", AbsentRoles);
            return Label + " at " + Place + " (" + people + ")";
        }
    }
}

/// <summary>
/// THE CHOOSER'S VERDICT ON ONE BEAT (STEP 11, TIME-AND-OCCASIONS §3.4-3.6), read back from <c>plan.arenaChoice</c>: the
/// activity, the verdict word, the four score terms and the score, the engine's reason, and — for a PASS — the one-sentence
/// fragment and the clock jump the beat committed. The numbers are the journaled ones; a replay reads this record.
/// </summary>
public sealed record NightVerdictView(
    string ActivityLabel,
    string Verdict,
    decimal StoryFit,
    decimal Opportunity,
    decimal Novelty,
    decimal Pacing,
    decimal Score,
    string Reason,
    string? Sentence,
    string? JumpLine,
    bool Montage)
{
    /// <summary>
    /// The four journaled terms and the score, in the journal's own one-decimal form. The score uses
    /// <see cref="ArenaCard.Term"/> exactly as the terms do, so the line reads "fit .2, … ; score .61" — the same leading-dot
    /// form the domain writes and the plan JSON carries, not "0.61". Two spellings of the same number in one line was the
    /// measured defect (DramaNightViewTests, 2026-11-25).
    /// </summary>
    public string TermsLine => "fit " + ArenaCard.Term(StoryFit)
        + ", opp " + ArenaCard.Term(Opportunity)
        + ", nov " + ArenaCard.Term(Novelty)
        + ", pace " + ArenaCard.Term(Pacing)
        + "; score " + ArenaCard.Term(Score);

    /// <summary>The one display line: <c>Cards: pass (fit .2, opp 1, nov 1, pace .3; score .585) — worth a sentence…</c>.</summary>
    public string Line => ActivityLabel + ": " + Verdict + " (" + TermsLine + ") - " + Reason;
}

/// <summary>
/// ONE BEAT'S TIME (TIME-SYSTEM-DESIGN section 4.1, D-006 Phase A): the elapsed minutes the journal row recorded
/// (<c>clockStart..clockEnd</c>) and the plan's own time record — the band it was chosen inside, the source, any cue and
/// any declared skip. The elapsed comes from the ROW (the journal's fact); the record only explains it, so an older plan
/// with no time record still shows its minutes and says the source was not recorded.
/// </summary>
public sealed record NightTimeView(int ElapsedMinutes, BeatTime? Record)
{
    /// <summary>
    /// The one display line: <c>+17 min (draw 15-40)</c> for a recorded beat, <c>+17 min (unrecorded source)</c> for a plan
    /// written before the record existed.
    /// </summary>
    public string Line => Record is null
        ? "+" + ElapsedMinutes.ToString(CultureInfo.InvariantCulture) + " min (unrecorded source)"
        : Record.Describe(ElapsedMinutes);
}

/// <summary>
/// ONE COMMITTED BEAT of the operator's night view: the beat number, its kind, the clock it ended at, the time it took and
/// why, and the two records that were invisible before — the theme reading and the timetable reading (the live arenas, the
/// chooser's verdict or the explicit no-decision record). The transcript beside it keeps the prose; this block is the
/// engine's decision.
/// </summary>
public sealed record NightBeatView(
    int Beat,
    string Kind,
    string Clock,
    NightTimeView Time,
    NightThemeView? Theme,
    IReadOnlyList<NightArenaView> Arenas,
    NightVerdictView? Verdict,
    string? NoActivityDue);

/// <summary>One labelled count in the session card (a family, a verdict word).</summary>
public sealed record NightCountView(string Label, int Count)
{
    /// <summary>The one display line: <c>stag-vixen 2</c>.</summary>
    public string Line => Label + " " + Count.ToString(CultureInfo.InvariantCulture);
}

/// <summary>
/// THE WHOLE SESSION'S NIGHT BOARD: the session-level counters the operator asked for (ignitions, theme acts by family,
/// duds/exhausted/decayed, activities played/passed/skipped/deviated, montages) and every committed beat's theme and
/// timetable. It is built once from the journal's committed rows by <see cref="DramaNightViewBuilder"/>; the workspace
/// renders it above the transcript and again as one small block per beat beside that beat's prose.
/// </summary>
public sealed record DramaNightView(
    int Beats,
    int Ignitions,
    int Acts,
    IReadOnlyList<NightCountView> ActsByFamily,
    int Duds,
    int Exhausted,
    int Decayed,
    int NoActRefusals,
    int Montages,
    int NoActivityDueBeats,
    IReadOnlyList<NightCountView> Verdicts,
    IReadOnlyList<NightBeatView> BeatRows,
    /// <summary>
    /// TIME-SYSTEM-DESIGN section 4.3 (D-006 Phase A): the night's own time ledger — the sum of the committed beats'
    /// elapsed minutes and the fastest/slowest beat. Derived from the journal rows the board already reads, never from a
    /// model or a re-selection.
    /// </summary>
    int TotalMinutes = 0,
    int FastestMinutes = 0,
    int SlowestMinutes = 0)
{
    /// <summary>
    /// The theme summary line: <c>ignitions 1; acts 2 (stag-vixen 2); duds 1; exhausted 0; decayed 0; no-act refusals 0</c>.
    /// </summary>
    public string ThemeSummaryLine
    {
        get
        {
            var families = new List<string>(ActsByFamily.Count);
            foreach (var family in ActsByFamily)
            {
                families.Add(family.Line);
            }

            return "ignitions " + Ignitions.ToString(CultureInfo.InvariantCulture)
                + "; acts " + Acts.ToString(CultureInfo.InvariantCulture)
                + (families.Count == 0 ? string.Empty : " (" + string.Join(", ", families) + ")")
                + "; duds " + Duds.ToString(CultureInfo.InvariantCulture)
                + "; exhausted " + Exhausted.ToString(CultureInfo.InvariantCulture)
                + "; decayed " + Decayed.ToString(CultureInfo.InvariantCulture)
                + "; no-act refusals " + NoActRefusals.ToString(CultureInfo.InvariantCulture);
        }
    }

    /// <summary>
    /// The activity summary line: <c>played 8; passed 2; skipped 3; deviated 1; no activity due 0; montages 2</c>.
    /// </summary>
    public string ActivitySummaryLine
    {
        get
        {
            var counts = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (var verdict in Verdicts)
            {
                counts[verdict.Label] = verdict.Count;
            }

            return "played " + CountOf(counts, ArenaCard.VerdictLabel(ArenaVerdict.Play))
                + "; passed " + CountOf(counts, ArenaCard.VerdictLabel(ArenaVerdict.Pass))
                + "; skipped " + CountOf(counts, ArenaCard.VerdictLabel(ArenaVerdict.Skip))
                + "; deviated " + CountOf(counts, ArenaCard.VerdictLabel(ArenaVerdict.Deviate))
                + "; no activity due " + NoActivityDueBeats.ToString(CultureInfo.InvariantCulture)
                + "; montages " + Montages.ToString(CultureInfo.InvariantCulture);
        }
    }

    /// <summary>
    /// THE TIME LEDGER (TIME-SYSTEM-DESIGN section 4.3, D-006 Phase A): the night's total story time, the beat count, and
    /// the extreme beats — <c>89 min over 3 beats; fastest 14, slowest 58</c>. It is the one line that makes "175 minutes
    /// for a story that reads as an hour" visible on the operator's page instead of only in a table someone built by hand.
    /// </summary>
    public string TimeLedgerLine
    {
        get
        {
            if (Beats == 0)
            {
                return "no committed beat yet";
            }

            var beats = Beats == 1 ? "1 beat" : Beats.ToString(CultureInfo.InvariantCulture) + " beats";
            var text = TotalMinutes.ToString(CultureInfo.InvariantCulture) + " min over " + beats;
            if (Beats > 1)
            {
                text += "; fastest " + FastestMinutes.ToString(CultureInfo.InvariantCulture)
                    + ", slowest " + SlowestMinutes.ToString(CultureInfo.InvariantCulture);
            }

            return text;
        }
    }

    /// <summary>The beat's own record, or null when the session has not committed that beat yet.</summary>
    public NightBeatView? ForBeat(int beat)
    {
        foreach (var row in BeatRows)
        {
            if (row.Beat == beat)
            {
                return row;
            }
        }

        return null;
    }

    private static string CountOf(IReadOnlyDictionary<string, int> counts, string label)
    {
        if (counts.TryGetValue(label, out var count))
        {
            return count.ToString(CultureInfo.InvariantCulture);
        }

        return "0";
    }
}

/// <summary>
/// Builds the operator's night board from the committed journal. It reads the SAME columns the engine wrote
/// (<c>PlanJson</c> → <c>arenas</c>, <c>arenaChoice</c>, <c>arenaGap</c>, <c>ignition</c>) and adds nothing: this is a
/// view, not a second director. Pure and deterministic — no clock, no model, no re-selection.
/// </summary>
public static class DramaNightViewBuilder
{
    private static readonly IReadOnlyDictionary<string, string> NoLabels =
        new SortedDictionary<string, string>(StringComparer.Ordinal);

    /// <summary>
    /// Builds one row per committed beat (the genesis row carries no plan and is skipped) and the session counters over
    /// those rows. A column that is absent (an older plan, a caller that assembles no arenas) is an empty reading; a
    /// column that is present but unreadable is <c>DRAMA-JRN-001</c>, exactly as the transcript's own plan read is.
    /// </summary>
    public static DramaNightView Build(
        IReadOnlyList<DramaStepRecord> committedSteps,
        TimeframeProfile timeframe,
        IReadOnlyDictionary<string, string>? locationLabels = null)
    {
        ArgumentNullException.ThrowIfNull(committedSteps);
        ArgumentNullException.ThrowIfNull(timeframe);

        IReadOnlyDictionary<string, string> labels = NoLabels;
        if (locationLabels is not null)
        {
            labels = locationLabels;
        }

        var rows = new List<NightBeatView>();
        var actsByFamily = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var verdictCounts = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var ignitions = 0;
        var acts = 0;
        var duds = 0;
        var exhausted = 0;
        var decayed = 0;
        var refusals = 0;
        var montages = 0;
        var noActivityDue = 0;
        // TIME-SYSTEM-DESIGN 4.3: the ledger's running terms.
        var totalMinutes = 0;
        var fastestMinutes = int.MaxValue;
        var slowestMinutes = 0;

        foreach (var step in committedSteps)
        {
            if (step.Kind == DramaStepKind.Genesis)
            {
                continue;
            }

            var plan = RequirePlan(step);
            if (step.ClockEnd is null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-JRN-001",
                    $"Committed step {step.StepIndex} has no ClockEnd; the night board cannot place it.");
            }

            var clockEnd = step.ClockEnd.Value;
            // The elapsed is the ROW's own arithmetic (clockStart..clockEnd) — the journal's fact, not a re-derivation.
            var elapsed = V1JournalProjectionReader.ReadPreD006ElapsedMinutes(
                step.ClockStart,
                clockEnd,
                plan.Time?.ElapsedMinutes);
            totalMinutes += elapsed;
            if (elapsed < fastestMinutes)
            {
                fastestMinutes = elapsed;
            }

            if (elapsed > slowestMinutes)
            {
                slowestMinutes = elapsed;
            }

            var theme = ThemeOf(plan);
            if (theme is not null)
            {
                if (theme.IgnitedTheme is not null)
                {
                    ignitions++;
                }

                foreach (var act in theme.Acts)
                {
                    acts++;
                    if (actsByFamily.TryGetValue(act.Family, out var known))
                    {
                        actsByFamily[act.Family] = known + 1;
                    }
                    else
                    {
                        actsByFamily[act.Family] = 1;
                    }
                }

                duds += theme.DudReleases.Count;
                exhausted += theme.ExhaustedReleases.Count;
                decayed += theme.Decayed.Count;
            }

            var report = plan.Ignition;
            if (report is not null)
            {
                foreach (var spark in report.Sparks)
                {
                    if (string.Equals(spark.Blocked, ThemeIgnition.NoActFailure, StringComparison.Ordinal))
                    {
                        refusals++;
                    }
                }
            }

            var verdict = VerdictOf(plan, timeframe, labels);
            if (verdict is not null)
            {
                if (verdictCounts.TryGetValue(verdict.Verdict, out var knownCount))
                {
                    verdictCounts[verdict.Verdict] = knownCount + 1;
                }
                else
                {
                    verdictCounts[verdict.Verdict] = 1;
                }

                if (verdict.Montage)
                {
                    montages++;
                }
            }

            string? gapLine = null;
            if (plan.ArenaGap is { } gap)
            {
                noActivityDue++;
                gapLine = "no decision (" + gap.Code + "): " + gap.Detail;
            }

            rows.Add(new NightBeatView(
                step.StepIndex,
                step.Kind.ToString(),
                FormatClock(WorldAdvancer.InstantOf(timeframe, new WorldClock(clockEnd))),
                new NightTimeView(elapsed, plan.Time),
                theme,
                ArenasOf(plan, labels),
                verdict,
                gapLine));
        }

        var familyCounts = new List<NightCountView>(actsByFamily.Count);
        foreach (var pair in actsByFamily)
        {
            familyCounts.Add(new NightCountView(pair.Key, pair.Value));
        }

        var verdictViews = new List<NightCountView>(verdictCounts.Count);
        foreach (var pair in verdictCounts)
        {
            verdictViews.Add(new NightCountView(pair.Key, pair.Value));
        }

        return new DramaNightView(
            rows.Count,
            ignitions,
            acts,
            familyCounts,
            duds,
            exhausted,
            decayed,
            refusals,
            montages,
            noActivityDue,
            verdictViews,
            rows,
            totalMinutes,
            rows.Count == 0 ? 0 : fastestMinutes,
            slowestMinutes);
    }

    /// <summary>The theme reading of one beat, or null when the plan carries no ignition report at all.</summary>
    private static NightThemeView? ThemeOf(StepPlan plan)
    {
        if (plan.Ignition is not { } report)
        {
            return null;
        }

        var acts = new List<NightThemeActView>(report.ActRecords.Count);
        foreach (var record in report.ActRecords)
        {
            acts.Add(new NightThemeActView(record.Family, record.Slot.ToString(), record.Reason));
        }

        // An older journal row carries the act families without the slot/reason records; the family list is still the
        // committed record of the same beat, so a reader never sees "no act" for a beat that acted.
        if (acts.Count == 0)
        {
            foreach (var family in report.ActFamilies)
            {
                acts.Add(new NightThemeActView(family, "-", "recorded without a slot"));
            }
        }

        var live = new List<NightLiveThemeView>(report.Advances.Count);
        foreach (var advance in report.Advances)
        {
            live.Add(new NightLiveThemeView(
                advance.Theme,
                advance.Slot.ToString(),
                advance.Stage,
                advance.NextStage));
        }

        string? reservationLine = null;
        if (report.Reservation is { } reservation)
        {
            reservationLine = reservation.Summary();
        }

        return new NightThemeView(
            report.IgnitedTheme,
            SlotLabel(report.IgnitedSlot),
            acts,
            report.DudReleases,
            report.ExhaustedReleases,
            report.Decayed,
            live,
            reservationLine);
    }

    /// <summary>The chooser's verdict, or null when the beat carries none (a prologue, a closing, or a no-verdict record).</summary>
    private static NightVerdictView? VerdictOf(
        StepPlan plan,
        TimeframeProfile timeframe,
        IReadOnlyDictionary<string, string> labels)
    {
        if (plan.ArenaChoice is not { } choice)
        {
            return null;
        }

        var card = choice.Card;
        string? sentence = null;
        if (card.Prose is { Length: > 0 } prose)
        {
            sentence = prose;
        }

        string? jump = null;
        if (choice.IsMontage)
        {
            var decided = ArenaSchedule.MinuteOfDay(timeframe, choice.DecidedAtMinute);
            var arrival = ArenaSchedule.MinuteOfDay(timeframe, choice.ClockEnd);
            jump = "clock jumps " + choice.MontageMinutes.ToString(CultureInfo.InvariantCulture)
                + " min (" + ArenaSchedule.ClockLabel(decided) + " -> " + ArenaSchedule.ClockLabel(arrival) + ")";
        }

        return new NightVerdictView(
            card.Label,
            ArenaCard.VerdictLabel(card.Verdict),
            card.StoryFit,
            card.Opportunity,
            card.Novelty,
            card.Pacing,
            card.Score,
            card.Reason,
            sentence,
            jump,
            choice.IsMontage);
    }

    /// <summary>The live arenas at the beat, each with its place label and the cast roles that were there.</summary>
    private static IReadOnlyList<NightArenaView> ArenasOf(StepPlan plan, IReadOnlyDictionary<string, string> labels)
    {
        if (plan.Arenas is null)
        {
            return [];
        }

        var arenas = new List<NightArenaView>(plan.Arenas.Count);
        foreach (var arena in plan.Arenas)
        {
            arenas.Add(new NightArenaView(
                arena.Label,
                PlaceLabel(labels, arena.LocationId),
                arena.CoPresent,
                arena.PresentRoles,
                arena.AbsentRoles));
        }

        return arenas;
    }

    private static string PlaceLabel(IReadOnlyDictionary<string, string> labels, string locationId)
    {
        if (labels.TryGetValue(locationId, out var label) && !string.IsNullOrWhiteSpace(label))
        {
            return label;
        }

        return locationId;
    }

    private static string? SlotLabel(ThemeSlot? slot)
    {
        if (slot is null)
        {
            return null;
        }

        return slot.Value.ToString();
    }

    private static StepPlan RequirePlan(DramaStepRecord step)
    {
        if (step.PlanJson is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"Committed step {step.StepIndex} has no PlanJson; the night board cannot show what it decided.");
        }

        var plan = JsonSerializer.Deserialize<StepPlan>(step.PlanJson, DramaJson.Options);
        if (plan is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"Committed step {step.StepIndex} has an unreadable PlanJson; the night board cannot show what it decided.");
        }

        return plan;
    }

    /// <summary>The same label the transcript stamps a beat with: <c>Day 1, 19:18</c>.</summary>
    private static string FormatClock(StoryInstant instant)
        => "Day " + (instant.DayIndex + 1).ToString(CultureInfo.InvariantCulture)
            + ", " + (instant.MinuteOfDay / 60).ToString("00", CultureInfo.InvariantCulture)
            + ":" + (instant.MinuteOfDay % 60).ToString("00", CultureInfo.InvariantCulture);
}
