using System.Globalization;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.World;

/// <summary>
/// THE CHOOSER (STEP 11, TIME-AND-OCCASIONS §3.4-3.6): what happens to the activity the timetable is due to run. The
/// four verdicts are the design's, and they are the whole vocabulary — there is no fifth and no per-verdict code path
/// outside this file and the montage commit:
/// <list type="bullet">
/// <item><see cref="Play"/> — the beat is played as a scene with real beats (the engine's normal path, unchanged).</item>
/// <item><see cref="Pass"/> — one sentence of prose, the clock jumps to the activity's end, and one or two low-resolution
/// facts are recorded so a later beat can refer to it. Cheap, but not empty.</item>
/// <item><see cref="Skip"/> — the activity does not happen. No prose. One fact records the miss (on the first skip only,
/// so a beat-by-beat re-read does not flood the store). The beat itself still plays: a skip is a decision about an
/// activity, never a beat burned.</item>
/// <item><see cref="Deviate"/> — play, but not where the activity said: the activity's people are together somewhere else
/// (the prose moved them), the chooser ACCEPTS the reroute and the live-arena list it returns names the other place.
/// A reroute it refuses is journaled with the reason and the activity falls back to the score.</item>
/// </list>
/// <para>
/// <b>Not a second director.</b> The chooser reads four terms, multiplies them by fixed weights, compares the result with
/// two thresholds, and journals every term. It cannot choose a storylet, cannot reorder content, and cannot stage
/// anything: a <see cref="Play"/> verdict leaves selection exactly as it was. Its only lever on the night is time — a
/// passed activity jumps the clock and a skipped one does not happen.
/// </para>
/// <para>
/// <b>The score.</b>
/// <c>score = 0.30·storyFit + 0.30·opportunity + 0.15·novelty + 0.25·pacing</c>.
/// Each term is 0..1. <b>storyFit</b> is 0.9 when a live theme's own acts bind only roles this activity expects (the theme
/// can act here), 0.5 when a theme is live but cannot act here, 0.2 when nothing is live to act. <b>opportunity</b> is the
/// share of the activity's bound expected roles that are AT ITS PLACE right now (1 when the timetable's people are all
/// there). <b>novelty</b> is 1 the first time an activity is judged, 0.8 after it was played, 0.5 after it was
/// passed/skipped (a repeat is worth less). <b>pacing</b> is read from <see cref="DramaGranularity"/>: Collapse 0.30
/// (0.40 on the spine), Normal 0.60 (1.0 on the spine), PlayOut 1.0.
/// <b>Verdicts:</b> <c>score ≥ 0.62</c> plays; <c>0.45 ≤ score &lt; 0.62</c> passes when at least 0.60 of the activity's
/// people are there and the window is short enough to montage (otherwise it skips — there is nothing to montage in an
/// empty room, and a long window is played rather than jumped); <c>score &lt; 0.45</c> skips. A SPINE activity is never
/// skipped: Normal and PlayOut play it, Collapse upgrades its skip to a pass.
/// </para>
/// </summary>
public enum ArenaVerdict
{
    Play,
    Pass,
    Skip,
    Deviate,
}

/// <summary>
/// One judged activity and its four terms — the journal record. Every number here is what the engine acted on, so the
/// transcript, <c>run.json</c>, the analyser and a replay read one record and never re-derive a score.
/// </summary>
public sealed record ArenaCard(
    string ActivityId,
    string Label,
    string LocationId,
    int OpenMinute,
    int CloseMinute,
    int MinutesToClose,
    bool Spine,
    ArenaVerdict Verdict,
    decimal StoryFit,
    decimal Opportunity,
    decimal Novelty,
    decimal Pacing,
    decimal Score,
    string Reason,
    /// <summary>The one-sentence fragment a PASS commits and prints (null for every other verdict).</summary>
    string? Prose = null,
    /// <summary>The place the activity's people are actually in, for an accepted or refused DEVIATE.</summary>
    string? From = null,
    string? To = null,
    /// <summary>The bound role names that were present at the activity's own place when it was judged.</summary>
    IReadOnlyList<string>? PresentRoles = null,
    IReadOnlyList<string>? AbsentRoles = null)
{
    /// <summary>True when this verdict is the activity's first this session, so a fact for it should be written.</summary>
    public bool FirstTime { get; init; } = true;

    /// <summary>
    /// The verdict's one-line journal form: <c>arena drinks: pass (fit .2, opp 1, nov 1, pace .3)</c>. The terms are
    /// printed at one decimal (a leading dot for a fraction) so a sweep can read a night's chooser column at a glance.
    /// </summary>
    public string Line() =>
        "arena " + ActivityId + ": " + VerdictLabel(Verdict) + " (fit " + Term(StoryFit) + ", opp " + Term(Opportunity)
        + ", nov " + Term(Novelty) + ", pace " + Term(Pacing) + ")";

    /// <summary>The verdict in the words the transcript, the analyser and <c>run.json</c> use.</summary>
    public static string VerdictLabel(ArenaVerdict verdict) => verdict switch
    {
        ArenaVerdict.Play => "play",
        ArenaVerdict.Pass => "pass",
        ArenaVerdict.Skip => "skip",
        ArenaVerdict.Deviate => "deviate",
        _ => "play",
    };

    /// <summary>One term at one decimal, with a leading dot for a fraction (<c>1</c>, <c>.8</c>, <c>.25</c>).</summary>
    public static string Term(decimal value)
    {
        var rounded = Math.Round(value, 2, MidpointRounding.AwayFromZero);
        var text = rounded.ToString("0.##", CultureInfo.InvariantCulture);
        return text.StartsWith('0') && text.Length > 1 ? text[1..] : text;
    }
}

/// <summary>
/// What the chooser decided for one beat: the journaled card, the live arenas the rest of the step should read (a
/// deviate reroutes one activity's place), and the minutes a montage jumps.
/// </summary>
public sealed record ArenaChoice(ArenaCard Card, IReadOnlyList<ActivityArena> Arenas, int MontageMinutes)
{
    /// <summary>
    /// The clock minute the chooser decided at: the beat's advance had already run, so a montage's jump starts HERE and
    /// not at the step's ClockStart. Journaled so the transcript can say "decided at 21:05, passed to 00:30" instead of
    /// inferring the jump from two numbers that do not share a starting point.
    /// </summary>
    public int DecidedAtMinute { get; init; }

    /// <summary>True when this beat is a montage: a pass writes the fragment and jumps the clock.</summary>
    public bool IsMontage => Card.Verdict == ArenaVerdict.Pass;

    /// <summary>The clock a montage commits: the decision minute plus the jump.</summary>
    public int ClockEnd => DecidedAtMinute + MontageMinutes;

    /// <summary>The one-line journal entry every surface prints.</summary>
    public string Line() => Card.Line();
}

/// <summary>
/// THE CHOOSER'S EXPLICIT "NOTHING TO JUDGE" RECORD (2026-11-24). <see cref="ArenaChooser.Decide"/> returns null when the
/// beat has no activity to decide, which used to leave the plan's <c>arenaChoice</c> null with no explanation: a reader
/// could not tell "this scenario declares no timetable" from "nothing is open yet" or "every live activity was already
/// skipped". Every ordinary beat now carries either a verdict or this record, so the operator's page and a replay can say
/// which, and "no verdict" is never silent.
/// </summary>
public sealed record ArenaGap(string Code, string Detail)
{
    /// <summary>The scenario declares no activity timetable (the campground, a fixture): the pre-chooser night.</summary>
    public const string NoScheduleCode = "no-schedule";

    /// <summary>The timetable exists and no activity window is open at this beat's clock.</summary>
    public const string NoArenaLiveCode = "no-arena-live";

    /// <summary>Activities are open, but every one of them already carries a SKIP: nothing is left to decide.</summary>
    public const string NoActivityDueCode = "no-activity-due";

    /// <summary>The one display line: <c>no-activity-due: every live activity was already skipped</c>.</summary>
    public string Line => Code + ": " + Detail;
}

/// <summary>
/// The chooser's inputs. <see cref="LiveArenas"/> is the SAME read the selector and the commit receive (one read per
/// beat); <see cref="Activities"/> is the whole schedule, needed for the spine rule (the first and the last activity of
/// the programme).
/// </summary>
public sealed record ArenaChoiceInput(
    IReadOnlyList<ActivityArena>? Activities,
    IReadOnlyList<ActivityArena>? LiveArenas,
    int MinuteOfDay,
    /// <summary>
    /// The scenario timeframe's start, as a wall-clock minute-of-day (the Party begins at 19:00 = 1140). The spine rule
    /// reads "first" and "last" RELATIVE to this, because a programme that runs past midnight declares windows whose raw
    /// minute-of-day is smaller than its own start (<see cref="ArenaChooser.SinceStart"/>).
    /// </summary>
    int StartMinuteOfDay,
    int ClockMinute,
    DramaGranularity Granularity,
    IReadOnlyCollection<AgentRuntime> Agents,
    IReadOnlyCollection<string> DeclaredPlaces,
    /// <summary>The families of the themes that are live at this beat (<see cref="Director.ThemeState.Live"/>).</summary>
    IReadOnlyList<string> LiveThemeFamilies,
    /// <summary>
    /// For each live family, the role names its own acts bind (the union over the family's act storylets). The chooser
    /// never reads the catalog; the caller reads it once, exactly as it reads the live themes.
    /// </summary>
    IReadOnlyDictionary<string, IReadOnlyList<string>> ThemeActRoles,
    /// <summary>Each activity's last journaled verdict this session, so novelty is a read and never a re-derivation.</summary>
    IReadOnlyDictionary<string, ArenaVerdict> PriorVerdicts,
    /// <summary>
    /// True when no ordinary beat has committed yet: the night has not opened, so the chooser always PLAYS this one. A
    /// first activity that montages would begin the evening with a sentence about something that never happened on the
    /// page — and in the Party's case it would montage away the arrival beat that brings the three into one room, which
    /// is the beat the rest of the night reads. It is a rule about the opening, not about any activity.
    /// </summary>
    bool NightNotYetOpened = false);

/// <summary>STEP 11, the chooser. See <see cref="ArenaVerdict"/> for the rule, the formula and the thresholds.</summary>
public static class ArenaChooser
{
    /// <summary>The weight of <c>storyFit</c> in the score.</summary>
    public const decimal StoryFitWeight = 0.30m;

    /// <summary>The weight of <c>opportunity</c> in the score.</summary>
    public const decimal OpportunityWeight = 0.30m;

    /// <summary>The weight of <c>novelty</c> in the score.</summary>
    public const decimal NoveltyWeight = 0.15m;

    /// <summary>The weight of <c>pacing</c> in the score.</summary>
    public const decimal PacingWeight = 0.25m;

    /// <summary>At or above this score the activity is played with real beats.</summary>
    public const decimal PlayThreshold = 0.62m;

    /// <summary>Below this score the activity does not happen at all.</summary>
    public const decimal SkipFloor = 0.45m;

    /// <summary>
    /// A pass needs at least this share of the activity's people at its place: there is nothing to montage in an
    /// activity nobody is at, and passing it would jump the clock over an evening that is happening elsewhere.
    /// </summary>
    public const decimal PassOpportunityFloor = 0.60m;

    /// <summary>
    /// The longest window <see cref="DramaGranularity.Normal"/> or <see cref="DramaGranularity.PlayOut"/> may montage in
    /// one pass. A pass ends the activity at its close, so passing something with three hours left of window would jump
    /// three hours over the other live activities; at those pacings the chooser plays the activity instead. Collapse is
    /// the montage pacing and is deliberately uncapped.
    /// </summary>
    public const int PassWindowCapMinutes = 90;

    /// <summary><c>storyFit</c> when a live theme's own acts bind only roles this activity expects.</summary>
    public const decimal FitHere = 0.9m;

    /// <summary><c>storyFit</c> when a theme is live but cannot act in this activity.</summary>
    public const decimal FitElsewhere = 0.5m;

    /// <summary><c>storyFit</c> when no theme is live: nothing has a stake in this activity yet.</summary>
    public const decimal FitNothing = 0.2m;

    /// <summary><c>novelty</c> for an activity judged for the first time this session.</summary>
    public const decimal NoveltyFresh = 1.0m;

    /// <summary><c>novelty</c> for an activity that was played once already.</summary>
    public const decimal NoveltyPlayed = 0.8m;

    /// <summary><c>novelty</c> for an activity that was already passed or skipped: a repeat is worth less.</summary>
    public const decimal NoveltyMissed = 0.5m;

    /// <summary>The pacing term for a Collapse beat that is not on the spine.</summary>
    public const decimal CollapsePacing = 0.30m;

    /// <summary>The pacing term for a Collapse beat on the spine: above the non-spine row, still below the play band.</summary>
    public const decimal CollapseSpinePacing = 0.40m;

    /// <summary>The pacing term for a Normal beat that is not on the spine.</summary>
    public const decimal NormalPacing = 0.60m;

    /// <summary>The pacing term for a Normal beat on the spine: the spine is played.</summary>
    public const decimal NormalSpinePacing = 1.0m;

    /// <summary>The pacing term for every PlayOut beat: PlayOut plays most.</summary>
    public const decimal PlayOutPacing = 1.0m;

    /// <summary>
    /// The pacing term per granularity. Collapse montages the evening and plays the turn; Normal plays the spine and the
    /// turn; PlayOut plays almost everything. The spine row is the first and last activity of the programme, which the
    /// night needs to make sense of itself.
    /// </summary>
    /// <summary>
    /// The pacing term per granularity. Collapse montages the evening and plays the turn; Normal plays the spine and the
    /// turn; PlayOut plays almost everything. The spine row is the first and last activity of the programme, which the
    /// night needs to make sense of itself. The values are named constants (not inline literals) so the pacing table is
    /// one readable list and no branch is a silent numeric default.
    /// </summary>
    public static decimal Pacing(DramaGranularity granularity, bool spine) => granularity switch
    {
        DramaGranularity.Collapse => spine ? CollapseSpinePacing : CollapsePacing,
        DramaGranularity.PlayOut => PlayOutPacing,
        DramaGranularity.Normal => spine ? NormalSpinePacing : NormalPacing,
        _ => throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"Unknown DramaGranularity '{granularity}'; the chooser has no pacing for it."),
    };

    /// <summary>The score: <c>0.30·fit + 0.30·opp + 0.15·nov + 0.25·pace</c>.</summary>
    public static decimal Score(decimal storyFit, decimal opportunity, decimal novelty, decimal pacing)
        => (StoryFitWeight * storyFit) + (OpportunityWeight * opportunity) + (NoveltyWeight * novelty) + (PacingWeight * pacing);

    /// <summary>
    /// True when this activity is the FIRST or the LAST of the programme. <b>Spine rule:</b> the first and the last
    /// activity cannot be skipped (they may be played or passed), so a night never montages into nothing.
    /// <para>
    /// "First" and "last" are read RELATIVE TO THE PROGRAMME'S OWN START (<paramref name="startMinuteOfDay"/>, the
    /// scenario timeframe's start), never as a raw minute-of-day comparison. The Party runs 19:00 to 09:00 and now
    /// declares a 02:00 window and a 07:00 window (D-053); comparing raw minute-of-day would call the 02:00 slot "the
    /// first activity of the evening" because 120 &lt; 1140, and the spine rule would then protect the wrong window and
    /// leave the real opening beat skippable.
    /// </para>
    /// </summary>
    public static bool IsSpine(IReadOnlyList<ActivityArena> activities, string activityId, int startMinuteOfDay)
    {
        ArgumentNullException.ThrowIfNull(activities);
        var first = FirstOf(activities, startMinuteOfDay);
        var last = LastOf(activities, startMinuteOfDay);
        return (first is not null && string.Equals(first.Id, activityId, StringComparison.Ordinal))
            || (last is not null && string.Equals(last.Id, activityId, StringComparison.Ordinal));
    }

    /// <summary>
    /// The activity whose window opens first <b>after the programme starts</b> (minutes since
    /// <paramref name="startMinuteOfDay"/>, tie by ordinal id), or null. A window that opens before the start is read as
    /// the following morning, not as the previous evening.
    /// </summary>
    public static ActivityArena? FirstOf(IReadOnlyList<ActivityArena> activities, int startMinuteOfDay)
    {
        ArgumentNullException.ThrowIfNull(activities);
        ActivityArena? best = null;
        var bestOpen = int.MaxValue;
        foreach (var arena in activities)
        {
            var open = SinceStart(arena.OpenMinute, startMinuteOfDay);
            if (best is null || open < bestOpen || (open == bestOpen && string.CompareOrdinal(arena.Id, best.Id) < 0))
            {
                best = arena;
                bestOpen = open;
            }
        }

        return best;
    }

    /// <summary>
    /// The activity whose window closes last <b>after the programme starts</b> (minutes since
    /// <paramref name="startMinuteOfDay"/>), tie by ordinal id. A window that wraps midnight closes on the following day
    /// and is read through <see cref="EndMinute"/>.
    /// </summary>
    public static ActivityArena? LastOf(IReadOnlyList<ActivityArena> activities, int startMinuteOfDay)
    {
        ArgumentNullException.ThrowIfNull(activities);
        ActivityArena? best = null;
        var bestEnd = int.MinValue;
        foreach (var arena in activities)
        {
            var end = SinceStart(EndMinute(arena), startMinuteOfDay);
            if (best is null || end > bestEnd || (end == bestEnd && string.CompareOrdinal(arena.Id, best.Id) < 0))
            {
                best = arena;
                bestEnd = end;
            }
        }

        return best;
    }

    /// <summary>
    /// The minutes from the programme's start to <paramref name="minuteOfDay"/>, in <c>[0, 1440)</c>. The ONE ordering
    /// every "first"/"last" reading in this file uses, so the spine, the montage clamp and the chooser cannot disagree
    /// about which window comes first.
    /// </summary>
    public static int SinceStart(int minuteOfDay, int startMinuteOfDay)
    {
        var delta = (Normalize(minuteOfDay) - Normalize(startMinuteOfDay)) % WorldAdvancer.MinutesPerDay;
        return delta < 0 ? delta + WorldAdvancer.MinutesPerDay : delta;
    }

    /// <summary>The wall-clock minute a window ends, read across midnight (<c>close &lt; open</c> ends the next day).</summary>
    public static int EndMinute(ActivityArena arena)
    {
        ArgumentNullException.ThrowIfNull(arena);
        return arena.CloseMinute >= arena.OpenMinute ? arena.CloseMinute : arena.CloseMinute + WorldAdvancer.MinutesPerDay;
    }

    /// <summary>The minutes from <paramref name="minuteOfDay"/> to the activity's close (never 0, never more than a day).</summary>
    public static int MinutesToClose(ActivityArena arena, int minuteOfDay)
    {
        ArgumentNullException.ThrowIfNull(arena);
        var now = Normalize(minuteOfDay);
        var end = EndMinute(arena);
        // The end may be on the following day (a window that wraps midnight), so the difference is read modulo a day.
        var delta = (end - now) % WorldAdvancer.MinutesPerDay;
        if (delta <= 0)
        {
            delta += WorldAdvancer.MinutesPerDay;
        }

        return delta;
    }

    /// <summary>
    /// The activity the beat is about: of the LIVE activities, the one whose window closes soonest (the timetable's
    /// most urgent decision), ties broken by ordinal id so two runs agree. Null when nothing is live.
    /// </summary>
    public static ActivityArena? DueNow(
        IReadOnlyList<ActivityArena> liveArenas,
        int minuteOfDay,
        IReadOnlyDictionary<string, ArenaVerdict>? priorVerdicts = null)
    {
        ArgumentNullException.ThrowIfNull(liveArenas);
        ActivityArena? best = null;
        var bestMinutes = int.MaxValue;
        foreach (var arena in liveArenas)
        {
            // A SKIPPED activity is not re-judged beat after beat: one verdict per activity, and its novelty already says
            // a repeat is worth less. The next due activity takes its place; when every live activity has been skipped,
            // the chooser has nothing to decide and returns null.
            if (priorVerdicts is not null
                && priorVerdicts.TryGetValue(arena.Id, out var prior)
                && prior == ArenaVerdict.Skip)
            {
                continue;
            }

            var minutes = MinutesToClose(arena, minuteOfDay);
            if (best is null || minutes < bestMinutes || (minutes == bestMinutes && string.CompareOrdinal(arena.Id, best.Id) < 0))
            {
                best = arena;
                bestMinutes = minutes;
            }
        }

        return best;
    }

    /// <summary>
    /// Decide one beat's activity. Null when the scenario declares no schedule or nothing is live: a timetable-less
    /// scenario, a fixture and the campground keep the pre-chooser behaviour exactly.
    /// </summary>
    public static ArenaChoice? Decide(ArenaChoiceInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(input.Agents);

        if (input.Activities is not { Count: > 0 } activities || input.LiveArenas is not { Count: > 0 } liveArenas)
        {
            return null;
        }

        var due = DueNow(liveArenas, input.MinuteOfDay, input.PriorVerdicts);
        if (due is null)
        {
            return null;
        }

        var spine = IsSpine(activities, due.Id, input.StartMinuteOfDay);
        var reading = ArenaSchedule.Reading(due, input.Agents, due.LocationId, arrivedAgentIds: null);
        var opportunity = Opportunity(reading);
        var fit = StoryFit(due, input);
        var novelty = Novelty(input, due.Id);
        var pacing = Pacing(input.Granularity, spine);
        var score = Score(fit, opportunity, novelty, pacing);
        var prior = PriorFor(input, due.Id);
        var minutes = MinutesToClose(due, input.MinuteOfDay);

        // DEVIATE first: the activity is happening, but not with everyone the timetable expected — some of its people
        // are at its place and the rest are together somewhere else (the prose moved them). The reroute is ACCEPTED when
        // playing it there is worth a beat and REFUSED (and journaled) otherwise, in which case the activity falls
        // through to the score like any other. The SPINE (the programme's first and last activity) is never rerouted:
        // those two happen where the timetable says, which is what makes the night legible. An activity nobody is at is
        // NOT a reroute — it simply did not happen (skip), and an activity whose people are all there needs none.
        var reroute = spine || opportunity <= 0m || opportunity >= 1m ? null : RerouteFor(due, reading, input);
        if (reroute is { } place)
        {
            var reroutedScore = Score(fit, 1m, novelty, pacing);
            if (reroutedScore >= PlayThreshold)
            {
                var card = new ArenaCard(
                    due.Id,
                    due.Label,
                    due.LocationId,
                    due.OpenMinute,
                    due.CloseMinute,
                    minutes,
                    spine,
                    ArenaVerdict.Deviate,
                    fit,
                    opportunity,
                    novelty,
                    pacing,
                    reroutedScore,
                    "the activity's missing people are together in " + place + ", not in " + due.LocationId
                    + "; the reroute is accepted and the beat plays there",
                    null,
                    due.LocationId,
                    place,
                    reading.PresentRoles,
                    reading.AbsentRoles)
                {
                    FirstTime = prior is null,
                };
                return new ArenaChoice(card, Rerouted(liveArenas, due.Id, place), 0)
                {
                    DecidedAtMinute = input.ClockMinute,
                };
            }
        }

        var verdict = VerdictFor(score, opportunity);
        var reason = ReasonFor(verdict, due, reading, input);

        // The night opens on a scene: the first ordinary beat is played, whatever the score says.
        if (input.NightNotYetOpened && verdict != ArenaVerdict.Play)
        {
            verdict = ArenaVerdict.Play;
            reason = "the night opens on a scene: the first activity is played";
        }

        // SPINE (first/last of the programme) — Normal and PlayOut PLAY it; Collapse may pass it but never skip it.
        else if (spine && input.Granularity != DramaGranularity.Collapse && verdict != ArenaVerdict.Play)
        {
            verdict = ArenaVerdict.Play;
            reason = "spine (first/last of the programme): played at " + input.Granularity + " pacing";
        }

        if (verdict == ArenaVerdict.Pass
            && input.Granularity != DramaGranularity.Collapse
            && minutes > PassWindowCapMinutes)
        {
            // A pass ends the activity at its close: at Normal/PlayOut pacing that must not montage hours of an evening
            // that is still happening in the other live arenas, so the activity is played instead.
            verdict = ArenaVerdict.Play;
            reason = "window too long to montage at " + input.Granularity + " pacing (" + minutes + " minutes); played";
        }

        if (verdict == ArenaVerdict.Skip && spine)
        {
            // SPINE: the first and last activity may pass but never vanish; the night must be able to make sense of
            // itself. The upgrade is journaled with its cause.
            verdict = ArenaVerdict.Pass;
            reason = "spine (first/last of the programme): a skip is upgraded to a pass";
        }

        if (verdict == ArenaVerdict.Pass && string.IsNullOrWhiteSpace(due.PassProse))
        {
            // A pass writes the activity's authored sentence; an activity that authors none cannot be montaged and is
            // recorded as not happening instead of being given prose the content never wrote.
            verdict = ArenaVerdict.Skip;
            reason = "no pass fragment is authored for this activity, so it is recorded as not happening";
        }

        if (reroute is { } refused)
        {
            reason = reason + "; reroute to " + refused + " refused (playing it there would not reach the play threshold)";
        }

        var montageMinutes = 0;
        if (verdict == ArenaVerdict.Pass)
        {
            montageMinutes = MontageMinutes(due, input, activities);
        }
        var chosen = new ArenaCard(
            due.Id,
            due.Label,
            due.LocationId,
            due.OpenMinute,
            due.CloseMinute,
            minutes,
            spine,
            verdict,
            fit,
            opportunity,
            novelty,
            pacing,
            score,
            reason,
            verdict == ArenaVerdict.Pass ? due.PassProse : null,
            null,
            null,
            reading.PresentRoles,
            reading.AbsentRoles)
        {
            FirstTime = prior is null,
        };

        return new ArenaChoice(chosen, liveArenas, montageMinutes)
        {
            DecidedAtMinute = input.ClockMinute,
        };
    }

    /// <summary>
    /// The named reason a beat has no verdict, for the plan's <c>arenaGap</c> record. It answers the same questions
    /// <see cref="Decide"/> answers before it can score anything — is there a schedule, is anything open, is anything
    /// still undecided — so a beat with no verdict is never a silent null. Call it only when <see cref="Decide"/>
    /// returned null (or the caller did not ask because a prologue/closing is scheduled).
    /// </summary>
    public static ArenaGap Gap(IReadOnlyList<ActivityArena>? activities, IReadOnlyList<ActivityArena>? liveArenas)
    {
        if (activities is not { Count: > 0 })
        {
            return new ArenaGap(
                ArenaGap.NoScheduleCode,
                "the scenario declares no activity timetable, so the chooser was never asked");
        }

        if (liveArenas is not { Count: > 0 })
        {
            return new ArenaGap(
                ArenaGap.NoArenaLiveCode,
                "no activity window is open at this beat's clock");
        }

        return new ArenaGap(
            ArenaGap.NoActivityDueCode,
            "every live activity already carries a skip verdict, so there is nothing left to judge");
    }

    /// <summary>
    /// The minutes a pass jumps: to the activity's end, clamped so the montage never jumps over the LAST spine
    /// activity's whole window. The clock always lands on the pass's own activity end or on the spine's opening, never
    /// in the middle of one, so the next beat's timetable is a real set of live arenas.
    /// </summary>
    public static int MontageMinutes(ActivityArena passed, ArenaChoiceInput input, IReadOnlyList<ActivityArena> activities)
    {
        ArgumentNullException.ThrowIfNull(passed);
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(activities);

        var jump = MinutesToClose(passed, input.MinuteOfDay);
        var last = LastOf(activities, input.StartMinuteOfDay);
        if (last is null || string.Equals(last.Id, passed.Id, StringComparison.Ordinal))
        {
            return jump;
        }

        // The last spine's window, in minutes from now. If the pass would end at or after its close and it has not
        // opened yet, the montage stops at its opening so the night can host it.
        var now = Normalize(input.MinuteOfDay);
        var spineOpen = Delta(now, last.OpenMinute);
        var spineClose = Delta(now, last.CloseMinute);
        if (spineOpen > 0 && jump >= spineClose && spineClose > 0)
        {
            return spineOpen;
        }

        return jump;
    }

    /// <summary>
    /// The place the activity's ABSENT expected principals are together in, when they are all in one place that is not
    /// the activity's own. Null when they are scattered (a scattered room is not a reroute, it is an absence).
    /// </summary>
    public static string? RerouteFor(ActivityArena arena, ArenaReading reading, ArenaChoiceInput input)
    {
        ArgumentNullException.ThrowIfNull(arena);
        ArgumentNullException.ThrowIfNull(reading);
        ArgumentNullException.ThrowIfNull(input);

        var expected = new List<string>();
        foreach (var role in reading.AbsentRoles)
        {
            if (string.Equals(role, ArenaSchedule.GuestsRole, StringComparison.Ordinal))
            {
                continue;
            }

            var bound = false;
            foreach (var agent in input.Agents)
            {
                if (DramaRoles.SlotMatches(role, agent.Role))
                {
                    bound = true;
                    break;
                }
            }

            if (bound)
            {
                expected.Add(role);
            }
        }

        if (expected.Count == 0)
        {
            return null;
        }

        var places = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var agent in input.Agents)
        {
            var place = agent.LocationId;
            if (string.IsNullOrWhiteSpace(place) || !input.DeclaredPlaces.Contains(place))
            {
                continue;
            }

            if (!string.Equals(place, arena.LocationId, StringComparison.Ordinal))
            {
                places.Add(place);
            }
        }

        foreach (var place in places)
        {
            var all = true;
            foreach (var role in expected)
            {
                var there = false;
                foreach (var agent in input.Agents)
                {
                    if (DramaRoles.SlotMatches(role, agent.Role)
                        && string.Equals(agent.LocationId, place, StringComparison.Ordinal))
                    {
                        there = true;
                        break;
                    }
                }

                if (!there)
                {
                    all = false;
                    break;
                }
            }

            if (all)
            {
                return place;
            }
        }

        return null;
    }

    /// <summary>The live-arena list with one activity's place rerouted (the deviate's one lever on selection).</summary>
    public static IReadOnlyList<ActivityArena> Rerouted(IReadOnlyList<ActivityArena> liveArenas, string activityId, string place)
    {
        ArgumentNullException.ThrowIfNull(liveArenas);
        var rerouted = new List<ActivityArena>(liveArenas.Count);
        foreach (var arena in liveArenas)
        {
            rerouted.Add(string.Equals(arena.Id, activityId, StringComparison.Ordinal)
                ? arena with { LocationId = place }
                : arena);
        }

        return rerouted;
    }

    /// <summary>The share of the activity's BOUND expected roles that are at its place right now.</summary>
    public static decimal Opportunity(ArenaReading reading)
    {
        ArgumentNullException.ThrowIfNull(reading);
        var total = reading.PresentRoles.Count + reading.AbsentRoles.Count;
        if (total == 0)
        {
            // Every expectation is ambient (`guests` with no background cast): the activity cannot be "empty".
            return 1m;
        }

        return (decimal)reading.PresentRoles.Count / total;
    }

    private static decimal StoryFit(ActivityArena arena, ArenaChoiceInput input)
    {
        if (input.LiveThemeFamilies.Count == 0)
        {
            return FitNothing;
        }

        foreach (var family in input.LiveThemeFamilies)
        {
            if (!input.ThemeActRoles.TryGetValue(family, out var roles) || roles.Count == 0)
            {
                continue;
            }

            var hosted = true;
            foreach (var role in roles)
            {
                var found = false;
                foreach (var expected in arena.ExpectedRoles)
                {
                    if (string.Equals(expected, role, StringComparison.Ordinal)
                        || (string.Equals(role, ArenaSchedule.BackgroundRole, StringComparison.Ordinal)
                            && string.Equals(expected, ArenaSchedule.GuestsRole, StringComparison.Ordinal)))
                    {
                        found = true;
                        break;
                    }
                }

                if (!found)
                {
                    hosted = false;
                    break;
                }
            }

            if (hosted)
            {
                return FitHere;
            }
        }

        return FitElsewhere;
    }

    private static decimal Novelty(ArenaChoiceInput input, string activityId)
    {
        return PriorFor(input, activityId) switch
        {
            null => NoveltyFresh,
            ArenaVerdict.Pass => NoveltyMissed,
            ArenaVerdict.Skip => NoveltyMissed,
            _ => NoveltyPlayed,
        };
    }

    private static ArenaVerdict? PriorFor(ArenaChoiceInput input, string activityId)
        => input.PriorVerdicts.TryGetValue(activityId, out var prior) ? prior : null;

    private static ArenaVerdict VerdictFor(decimal score, decimal opportunity)
    {
        if (score >= PlayThreshold)
        {
            return ArenaVerdict.Play;
        }

        if (score >= SkipFloor && opportunity >= PassOpportunityFloor)
        {
            return ArenaVerdict.Pass;
        }

        return ArenaVerdict.Skip;
    }

    private static string ReasonFor(ArenaVerdict verdict, ActivityArena arena, ArenaReading reading, ArenaChoiceInput input)
    {
        var missing = reading.AbsentRoles.Count == 0
            ? "everyone it expects is there"
            : "missing " + string.Join(", ", reading.AbsentRoles);

        return verdict switch
        {
            ArenaVerdict.Play => "worth a scene under " + input.Granularity + " pacing (" + missing + ")",
            ArenaVerdict.Pass => "worth a sentence, not a scene (" + missing + ")",
            ArenaVerdict.Skip => reading.AbsentRoles.Count == 0
                ? "nothing has a stake in it"
                : "nobody is there for it (" + missing + ")",
            _ => "the beat plays where its people are",
        };
    }

    private static int Delta(int fromMinuteOfDay, int toMinuteOfDay)
    {
        var delta = Normalize(toMinuteOfDay) - Normalize(fromMinuteOfDay);
        if (delta <= 0)
        {
            delta += WorldAdvancer.MinutesPerDay;
        }

        return delta;
    }

    private static int Normalize(int minuteOfDay)
    {
        var minute = minuteOfDay % WorldAdvancer.MinutesPerDay;
        return minute < 0 ? minute + WorldAdvancer.MinutesPerDay : minute;
    }
}
