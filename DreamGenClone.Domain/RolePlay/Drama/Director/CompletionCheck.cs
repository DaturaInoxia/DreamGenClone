using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>What stage 12 decided (ARCHITECTURE-V2 section 7 stage 12, section 11 item 12).</summary>
public enum CompletionDecision
{
    /// <summary>The story is still running: neither the timeline nor the basins are done.</summary>
    None,

    /// <summary>
    /// ENDINGS ARE OFFERED, NOT FORCED: every active arc rests in a TERMINAL basin and the content covers it, so the
    /// chosen closing is OFFERED to the operator. Nothing is scheduled and nothing plays: the session stays
    /// <c>Running</c> and continues if the operator keeps playing. The closing id is recomputed when the ending is
    /// taken, so the offer is a decision about the state, never a stored schedule.
    /// </summary>
    EndingAvailable,

    /// <summary>
    /// A closing storylet is scheduled (or was already). The span end FORCES this; a basin never does.
    /// </summary>
    ClosingScheduled,

    /// <summary>The closing step was committed: the session is <c>Completed</c>.</summary>
    Completed,
}

/// <summary>The inputs of the completion check.</summary>
public sealed record CompletionInput(
    DramaState State,
    TimeframeProfile Timeframe,
    IReadOnlyList<StoryletEntry> Storylets,
    bool ClosingStepPlayed,
    IReadOnlyList<ArcRecognizerEntry> Recognizers,
    /// <summary>
    /// THE NIGHT'S HORIZON (D-052/D-053, 2026-11-25): the elapsed-clock minute at which the scenario's CLOSING slot
    /// opens — the Party's breakfast (07:00, clock minute 720). The timeline counts as ended at
    /// <c>min(horizon, span end)</c>, so a night that reaches its closing occasion takes the closing storylet there
    /// instead of playing on to a span end that sits an hour or two past the last thing the timetable offers.
    /// <para>
    /// It is a REQUIRED input, not a default: a caller that has no closing slot to reach passes the span end itself, and
    /// saying so is the caller's job. A silent fallback here would be a scenario that never closes and never says why.
    /// </para>
    /// </summary>
    int HorizonMinute);

/// <summary>The completion decision plus the completion record to store and the basins it rests on.</summary>
public sealed record CompletionResult(
    CompletionDecision Decision,
    Completion? Completion,
    string? ClosingStoryletId,
    IReadOnlyList<string> BasinKeys,
    string Reason);

/// <summary>
/// THEME-ARC (2026-11-21): the chosen closing and the closing it beat, so the reason can say why. <see cref="Preferred"/>
/// is true when the choice was steered by the live dominant theme's arc rather than by coverage alone.
/// </summary>
public sealed record ClosingChoice(StoryletEntry? Storylet, string? RunnerUpId, bool Preferred);

/// <summary>
/// B-170 T-S2-33 / ARCHITECTURE-V2 section 11 item 12: completion. Two triggers exist, and they do DIFFERENT things
/// (ENDINGS ARE OFFERED, NOT FORCED, 2026-11-22): a TERMINAL arc basin being reached OFFERS the chosen closing
/// (<see cref="CompletionDecision.EndingAvailable"/>) without scheduling or playing it, while the timeline reaching its
/// end FORCES the closing (<see cref="CompletionDecision.ClosingScheduled"/>) because A-42 makes "the span end always
/// closes" unconditional. COMPLETION-TERMINAL (2026-11-22) splits the basins: an AMBIENT basin (for example
/// <c>hidden-ongoing</c>) is a resting state the night can show, not an ending, so reaching it is never on its own a
/// reason to close; at the span end it supplies the closing storylet like any other reached basin, and the unnamed basin
/// stays the fallback. The closing storylet is chosen by the reached basins: it must declare them in <c>closesBasins</c>
/// as
/// <c>&lt;recognizerId&gt;:&lt;basinId&gt;</c> (or <c>&lt;recognizerId&gt;:unnamed</c>), and when several declare them the one
/// covering the most reached basins wins, then the lowest entry id. Never a draw, never a counter.
/// <para>
/// A minimum-progress guard is the belt to that brace: a basin-driven closing cannot schedule before
/// <see cref="MinimumBeatsBeforeClosing"/> committed beats of the span, however a basin got there. The span end is exempt
/// because A-42 makes "the span end always closes" unconditional.
/// </para>
/// <para>
/// Completion is never a configuration failure. A reached basin with no covering closing is logged in
/// <see cref="CompletionResult.Reason"/> and the session continues; a span that ends with no named basin (or with a basin
/// the content does not cover) schedules the recognizer's declared <c>unnamed</c> closing, so the story can always end.
/// The session becomes <c>Completed</c> only after the closing step is committed. Pure.
/// </para>
/// </summary>
public static class CompletionCheck
{
    /// <summary>
    /// The belt to the terminal/ambient rule (2026-11-22): a basin-driven closing may not schedule before this many
    /// committed steps of the span. The prologue is step 1, so seven beats have played before the eighth can carry a
    /// closing. The measured defect closed on beat 7 (six committed steps) and the sweep's seed on the same beat; a
    /// terminal basin is proof of an ending, not proof that the night has had enough of itself.
    /// </summary>
    public const int MinimumBeatsBeforeClosing = 7;

    /// <summary>
    /// THE NIGHT'S HORIZON (D-052/D-053, 2026-11-25): the elapsed-clock minute at which the scenario's CLOSING occasion
    /// opens, or the span end when the scenario declares no closing slot. The closing occasion is the activity tagged
    /// <c>closing</c> (the Party's breakfast, 07:00); its wall-clock <c>openMinute</c> is read as "the next occurrence at
    /// or after the scenario starts", so a programme that runs past midnight reads it as the following morning.
    /// <para>
    /// This is scenario data, never a code constant: the engine only knows that something is tagged <c>closing</c>. A
    /// scenario with no such slot (the campground) keeps the unconditional span-end close it always had, which is why the
    /// span end is the answer rather than a null.
    /// </para>
    /// </summary>
    public static int HorizonMinuteOf(TimeframeProfile timeframe, IReadOnlyList<ActivityArena>? activities)
    {
        ArgumentNullException.ThrowIfNull(timeframe);
        var horizon = WorldAdvancer.EndMinute(timeframe);
        if (activities is null)
        {
            return horizon;
        }

        foreach (var activity in activities)
        {
            if (!activity.Tags.Contains(ClosingSlotTag, StringComparer.Ordinal))
            {
                continue;
            }

            // Minutes from the scenario's start to the slot's opening. Zero means it opens exactly with the scenario,
            // which cannot be a horizon (the night would close before it began), so it is not a closing OCCASION.
            var elapsed = ArenaChooser.SinceStart(activity.OpenMinute, timeframe.Start.MinuteOfDay);
            if (elapsed > 0 && elapsed < horizon)
            {
                horizon = elapsed;
            }
        }

        return horizon;
    }

    /// <summary>The activity tag that marks the scenario's closing occasion (the Party's `breakfast`).</summary>
    public const string ClosingSlotTag = "closing";

    public static bool IsTimelineEnded(DramaState state, TimeframeProfile timeframe)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(timeframe);
        return state.Clock.Minute >= WorldAdvancer.EndMinute(timeframe);
    }

    /// <summary>
    /// True when the clock has reached <paramref name="horizonMinute"/> — the scenario's closing occasion — or the
    /// span's own end, whichever comes first (D-052/D-053). This is the ONE expression that decides "the night is over",
    /// so a night cannot close at the horizon but keep playing to the span end (or the reverse).
    /// </summary>
    public static bool IsTimelineEnded(DramaState state, TimeframeProfile timeframe, int horizonMinute)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(timeframe);
        var end = Math.Min(WorldAdvancer.EndMinute(timeframe), horizonMinute);
        return state.Clock.Minute >= end;
    }

    public static CompletionResult Evaluate(CompletionInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(input.State);
        ArgumentNullException.ThrowIfNull(input.Timeframe);
        ArgumentNullException.ThrowIfNull(input.Storylets);
        ArgumentNullException.ThrowIfNull(input.Recognizers);

        var basinKeys = BasinKeys(input.State.Arcs);

        if (input.ClosingStepPlayed)
        {
            var closing = input.State.Completion;
            // The step was committed as a Closing, so the session is over even if the schedule is somehow absent.
            // Completion never fails the loop with a configuration error.
            return new CompletionResult(
                CompletionDecision.Completed,
                closing,
                closing?.ClosingStoryletId,
                basinKeys,
                closing?.ClosingStoryletId is null
                    ? "a closing step was committed without a scheduled closing storylet; completing anyway"
                    : "closing step committed");
        }

        var scheduled = input.State.Completion;
        if (scheduled is not null && scheduled.ClosingStoryletId is not null)
        {
            return new CompletionResult(
                CompletionDecision.ClosingScheduled,
                scheduled,
                scheduled.ClosingStoryletId,
                basinKeys,
                "a closing storylet is already scheduled");
        }

        var timelineEnded = IsTimelineEnded(input.State, input.Timeframe, input.HorizonMinute);
        var allInBasins = AllInBasins(input.State.Arcs);
        var terminalKeys = TerminalBasinKeys(input.State.Arcs, input.Recognizers);

        // ARCHITECTURE-V2 section 11.12, the primary trigger, corrected by COMPLETION-TERMINAL (2026-11-22): a TERMINAL
        // basin reached while every active arc rests in a basin schedules a closing. An ambient basin (hidden-ongoing)
        // is only a resting state, so it is not part of this trigger. It is non-fatal: when the content covers no
        // terminal basin the reason says so and play continues. THEME-ARC §5: the live dominant theme's arc is preferred
        // among the reached terminal basins.
        if (!timelineEnded && allInBasins && terminalKeys.Count > 0)
        {
            if (input.State.StepIndex < MinimumBeatsBeforeClosing)
            {
                // SEVEN-BEAT GUARD: a terminal basin is proof of an ending, not proof that the night has had enough of
                // itself. The closing is deferred, not cancelled: the state still rests in the basin and the next pass
                // (or the span end) will close.
                return new CompletionResult(
                    CompletionDecision.None,
                    null,
                    null,
                    basinKeys,
                    $"the arcs rest in terminal basins [{string.Join(", ", terminalKeys)}] but only "
                    + $"{input.State.StepIndex} beat(s) of the span have played; a basin-driven closing cannot schedule "
                    + $"before beat {MinimumBeatsBeforeClosing}, so the session continues");
            }

            var dominant = DominantThemeOfTheNight(input.State);
            var preferredArc = ThemeArc.ArcOf(dominant);
            var choice = ChooseClosing(terminalKeys, input.Storylets, preferredArc);
            if (choice.Storylet is not null)
            {
                var basinClosing = new Completion(Basins(input.State.Arcs), choice.Storylet.Id);
                var why = ClosingReason(choice, dominant, preferredArc);
                // ENDINGS ARE OFFERED, NOT FORCED (operator request 2026-11-22): a terminal basin OFFERS the chosen
                // closing; it never schedules it. The session stays Running and keeps playing. `Completion` here is the
                // offer's proposed record, not a schedule: the orchestrator records it on the step RESULT and leaves the
                // state's Completion null. The span end is the only forced closing.
                return new CompletionResult(
                    CompletionDecision.EndingAvailable,
                    basinClosing,
                    basinClosing.ClosingStoryletId,
                    basinKeys,
                    "every active arc instance rests in a basin and a terminal basin is reached; an ending is available: "
                    + why);
            }

            // A reached terminal basin with no covering closing does not throw: it is reported and the session continues.
            return new CompletionResult(
                CompletionDecision.None,
                null,
                null,
                basinKeys,
                $"the arcs rest in terminal basins [{string.Join(", ", terminalKeys)}] but no closing storylet declares "
                + "them; the session continues");
        }

        if (!timelineEnded)
        {
            if (allInBasins)
            {
                // An ambient basin is not an ending: the affair is still going, so the night continues to its span end.
                return new CompletionResult(
                    CompletionDecision.None,
                    null,
                    null,
                    basinKeys,
                    $"the arcs rest in basins [{string.Join(", ", basinKeys)}] and none is terminal "
                    + "(the reached basins are ambient); the session continues");
            }

            return new CompletionResult(CompletionDecision.None, null, null, basinKeys, "the story is still running");
        }

        // ARCHITECTURE-V2 section 11.12 / A-42: the span end always closes. The reached basins (terminal and ambient
        // alike) choose the closing — at the span end an ambient basin is exactly the ending the night has earned. With
        // no named basin, or with one the content does not cover, schedule the recognizer's declared unnamed closing
        // instead of failing the step.
        if (allInBasins)
        {
            var dominant = DominantThemeOfTheNight(input.State);
            var preferredArc = ThemeArc.ArcOf(dominant);
            var choice = ChooseClosing(basinKeys, input.Storylets, preferredArc);
            if (choice.Storylet is not null)
            {
                var basinClosing = new Completion(Basins(input.State.Arcs), choice.Storylet.Id);
                var why = ClosingReason(choice, dominant, preferredArc);
                return new CompletionResult(
                    CompletionDecision.ClosingScheduled,
                    basinClosing,
                    basinClosing.ClosingStoryletId,
                    basinKeys,
                    "the timeline ended; " + why);
            }
        }

        var unnamedClosing = TryScheduleUnnamedClosing(input.State.Arcs, input.Recognizers, input.Storylets);
        if (unnamedClosing is not null)
        {
            return new CompletionResult(
                CompletionDecision.ClosingScheduled,
                unnamedClosing,
                unnamedClosing.ClosingStoryletId,
                basinKeys,
                "the timeline ended without a covered basin; the unnamed closing is scheduled");
        }

        // Content that declares no unnamed closing at all still must not stall the loop with a configuration failure.
        return new CompletionResult(
            CompletionDecision.None,
            null,
            null,
            basinKeys,
            "the timeline ended but no unnamed closing storylet is declared; the session is left running (logged)");
    }

    /// <summary>True when there is at least one arc instance and every one of them rests in a basin.</summary>
    public static bool AllInBasins(IReadOnlyList<ArcInstance> arcs)
    {
        ArgumentNullException.ThrowIfNull(arcs);

        // MULTIPLE OTHER MEN (2026-11-23): a recognizer gets one instance PER ROLE BINDING, so a two-suitor cast has two
        // `arc.affair` instances. The guard is about the NIGHT's story-lines, not about every alternate dyad: a
        // recognizer is satisfied when AT LEAST ONE of its instances rests in a basin, and a recognizer with no basin on
        // any instance still blocks the ending. With one instance per recognizer (every pre-slice cast) this is exactly
        // the old rule. A never-starting arc instance must not mask the dyad whose line actually reached its ending.
        var byRecognizer = new SortedDictionary<string, (bool HasInstance, bool AnyBasin)>(StringComparer.Ordinal);
        foreach (var instance in arcs)
        {
            byRecognizer.TryGetValue(instance.RecognizerId, out var seen);
            byRecognizer[instance.RecognizerId] = (
                true,
                seen.AnyBasin || instance.Basin is not null);
        }

        if (byRecognizer.Count == 0)
        {
            return false;
        }

        foreach (var pair in byRecognizer)
        {
            if (!pair.Value.AnyBasin)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// COMPLETION-TERMINAL (2026-11-22): the reached TERMINAL basin keys (<c>&lt;recognizerId&gt;:&lt;basinId&gt;</c>) of the
    /// state's arcs. An ambient basin is excluded because it is a resting state, not an ending; <c>unnamed</c> is excluded
    /// because it is the fallback the span end consults, never a basin-driven reason to close. A basin the pinned
    /// recognizers do not declare is treated as terminal: that is the payload default, so a catalog that predates the flag
    /// keeps its old meaning instead of silently losing every ending.
    /// </summary>
    public static IReadOnlyList<string> TerminalBasinKeys(
        IReadOnlyList<ArcInstance> arcs,
        IReadOnlyList<ArcRecognizerEntry> recognizers)
    {
        ArgumentNullException.ThrowIfNull(arcs);
        ArgumentNullException.ThrowIfNull(recognizers);

        var keys = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var instance in arcs)
        {
            if (instance.Basin is not null
                && IsTerminalBasin(instance.RecognizerId, instance.Basin, recognizers))
            {
                keys.Add($"{instance.RecognizerId}:{instance.Basin}");
            }
        }

        return new List<string>(keys);
    }

    /// <summary>
    /// True when the basin is an ending (the payload's default) and false when it is ambient or is the unnamed fallback.
    /// A recognizer or basin the pinned catalog does not declare is terminal (fail open to the payload default).
    /// </summary>
    public static bool IsTerminalBasin(
        string recognizerId,
        string basinId,
        IReadOnlyList<ArcRecognizerEntry> recognizers)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(recognizerId);
        ArgumentException.ThrowIfNullOrWhiteSpace(basinId);
        ArgumentNullException.ThrowIfNull(recognizers);

        if (string.Equals(basinId, ArcRecognizer.UnnamedBasinId, StringComparison.Ordinal))
        {
            return false;
        }

        foreach (var recognizer in recognizers)
        {
            if (!string.Equals(recognizer.Id, recognizerId, StringComparison.Ordinal))
            {
                continue;
            }

            foreach (var basin in recognizer.Payload.Basins)
            {
                if (string.Equals(basin.Id, basinId, StringComparison.Ordinal))
                {
                    return !basin.Ambient;
                }
            }

            // A basin the recognizer does not declare cannot be reached from its payload; treat it as terminal (the
            // default) rather than suppress an ending on malformed content.
            return true;
        }

        // The recognizer is not pinned at all: keep the pre-flag meaning (terminal) rather than lose an ending.
        return true;
    }

    /// <summary>
    /// Chooses the closing storylet for the basins the arcs rest in, or <c>null</c> when no arc rests in a basin or no
    /// storylet declares the reached basins. Never throws: a missing closing is not a configuration failure.
    /// <paramref name="preferredArc"/> is the live dominant theme's arc (THEME-ARC §5): a closing that covers a basin of
    /// that arc wins over one that merely covers more basins.
    /// </summary>
    public static Completion? TryScheduleClosing(
        IReadOnlyList<ArcInstance> arcs,
        IReadOnlyList<StoryletEntry> storylets,
        string? preferredArc = null)
    {
        ArgumentNullException.ThrowIfNull(arcs);
        ArgumentNullException.ThrowIfNull(storylets);

        var basins = Basins(arcs);
        var keys = BasinKeys(arcs);
        var choice = ChooseClosing(keys, storylets, preferredArc);
        return choice.Storylet is null ? null : new Completion(basins, choice.Storylet.Id);
    }

    /// <summary>
    /// THEME-ARC §5, the ending preference, in one place: among the closings that cover a reached basin, prefer the one
    /// belonging to the live dominant theme's arc, then the one covering the most reached basins, then the lowest entry
    /// id. Never a draw, never a counter. <see cref="ClosingChoice.RunnerUpId"/> is the closing the winner beat, so the
    /// journal can name both.
    /// </summary>
    public static ClosingChoice ChooseClosing(
        IReadOnlyCollection<string> keys,
        IReadOnlyList<StoryletEntry> storylets,
        string? preferredArc = null)
    {
        ArgumentNullException.ThrowIfNull(keys);
        ArgumentNullException.ThrowIfNull(storylets);

        if (keys.Count == 0)
        {
            return new ClosingChoice(null, null, false);
        }

        var ranked = new List<(StoryletEntry Entry, bool Preferred, int Coverage)>();
        foreach (var entry in storylets)
        {
            var closes = entry.Payload.ClosesBasins;
            if (closes is null)
            {
                continue;
            }

            var coverage = 0;
            var preferred = false;
            foreach (var key in keys)
            {
                if (!closes.Contains(key, StringComparer.Ordinal))
                {
                    continue;
                }

                coverage++;
                if (preferredArc is not null
                    && key.StartsWith(preferredArc + ":", StringComparison.Ordinal))
                {
                    preferred = true;
                }
            }

            if (coverage == 0)
            {
                continue;
            }

            ranked.Add((entry, preferred, coverage));
        }

        ranked.Sort((left, right) =>
        {
            var preferred = right.Preferred.CompareTo(left.Preferred);
            if (preferred != 0)
            {
                return preferred;
            }

            var coverage = right.Coverage.CompareTo(left.Coverage);
            return coverage != 0 ? coverage : string.CompareOrdinal(left.Entry.Id, right.Entry.Id);
        });

        if (ranked.Count == 0)
        {
            return new ClosingChoice(null, null, false);
        }

        var best = ranked[0];
        var runnerUp = ranked.Count > 1 ? ranked[1].Entry.Id : null;
        return new ClosingChoice(best.Entry, runnerUp, best.Preferred);
    }

    /// <summary>
    /// THEME-ARC §5: the theme that dominated the night — the live dominant slot when one is still live, else the most
    /// recent <c>theme-ignited</c> dominant. Reading it from facts (never from a stored completion field) keeps the
    /// ending rule a pure function of committed state.
    /// </summary>
    public static string? DominantThemeOfTheNight(DramaState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        var read = ThemeIgnition.Read(state.Facts, state.StepIndex);
        if (read.Dominant is { } dominant)
        {
            return dominant.Theme;
        }

        return ThemeIgnition.LastDominant(state.Facts);
    }

    /// <summary>The reason line for a chosen closing, naming the runner-up and the theme that decided it.</summary>
    private static string ClosingReason(ClosingChoice choice, string? dominantTheme, string? preferredArc)
    {
        if (choice.Storylet is null)
        {
            return "no closing storylet declares the reached basins";
        }

        var over = choice.RunnerUpId is null ? string.Empty : $" over '{choice.RunnerUpId}'";
        var because = dominantTheme is null
            ? " by basin coverage, then the lowest entry id"
            : $" because '{dominantTheme}' was dominant"
                + (preferredArc is null ? string.Empty : $" (arc {preferredArc})")
                + " — the dominant theme's arc comes first, then basin coverage, then the lowest entry id";
        return $"chose '{choice.Storylet.Id}'{over}{because}"
            + (choice.Preferred ? " [arc-preferred]" : " [coverage]");
    }

    /// <summary>The reached basins keyed by arc instance id (the completion record's own shape).</summary>
    private static SortedDictionary<string, string> Basins(IReadOnlyList<ArcInstance> arcs)
    {
        var basins = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var instance in arcs)
        {
            if (instance.Basin is not null)
            {
                basins[instance.InstanceId] = instance.Basin;
            }
        }

        return basins;
    }

    /// <summary>
    /// Chooses the unnamed closing (<c>&lt;recognizerId&gt;:unnamed</c>) for a span that ended without a named basin. The
    /// recognizers consulted are the ones that have an arc instance when any do, otherwise every recognizer in the pinned
    /// catalog; the content decides by basin coverage, then the lowest entry id. Returns <c>null</c> only when no
    /// unnamed closing is declared. Never throws.
    /// </summary>
    public static Completion? TryScheduleUnnamedClosing(
        IReadOnlyList<ArcInstance> arcs,
        IReadOnlyList<ArcRecognizerEntry> recognizers,
        IReadOnlyList<StoryletEntry> storylets)
    {
        ArgumentNullException.ThrowIfNull(arcs);
        ArgumentNullException.ThrowIfNull(recognizers);
        ArgumentNullException.ThrowIfNull(storylets);

        var recognizerIds = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var instance in arcs)
        {
            recognizerIds.Add(instance.RecognizerId);
        }

        if (recognizerIds.Count == 0)
        {
            foreach (var recognizer in recognizers)
            {
                recognizerIds.Add(recognizer.Id);
            }
        }

        var keys = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var recognizerId in recognizerIds)
        {
            keys.Add(UnnamedBasinKey(recognizerId));
        }

        var best = ChooseClosing(keys, storylets).Storylet;
        if (best is null)
        {
            return null;
        }

        // DATA-MODEL 6.1 keys the completion basins by instance id. When instances exist map the covered ones; with no
        // instance at all the recognizer id is the key (the unnamed ending belongs to that narrative line).
        var covered = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var recognizerId in recognizerIds)
        {
            if (best.Payload.ClosesBasins is { } closes
                && closes.Contains(UnnamedBasinKey(recognizerId), StringComparer.Ordinal))
            {
                covered.Add(recognizerId);
            }
        }

        var basins = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var instance in arcs)
        {
            if (covered.Contains(instance.RecognizerId))
            {
                basins[instance.InstanceId] = ArcRecognizer.UnnamedBasinId;
            }
        }

        if (basins.Count == 0)
        {
            foreach (var recognizerId in covered)
            {
                basins[recognizerId] = ArcRecognizer.UnnamedBasinId;
            }
        }

        return new Completion(basins, best.Id);
    }

    /// <summary>The unnamed basin key the content declares: <c>&lt;recognizerId&gt;:unnamed</c>.</summary>
    public static string UnnamedBasinKey(string recognizerId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(recognizerId);
        return $"{recognizerId}:{ArcRecognizer.UnnamedBasinId}";
    }

    /// <summary>The reached basin keys (<c>&lt;recognizerId&gt;:&lt;basinId&gt;</c>) of the state's arcs, sorted ordinally.</summary>
    public static IReadOnlyList<string> BasinKeys(IReadOnlyList<ArcInstance> arcs)
    {
        ArgumentNullException.ThrowIfNull(arcs);

        var keys = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var instance in arcs)
        {
            if (instance.Basin is not null)
            {
                keys.Add($"{instance.RecognizerId}:{instance.Basin}");
            }
        }

        return new List<string>(keys);
    }
}
