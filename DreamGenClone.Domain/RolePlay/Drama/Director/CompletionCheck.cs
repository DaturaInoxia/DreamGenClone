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

    /// <summary>A closing storylet is scheduled (or was already); it plays next.</summary>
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
    IReadOnlyList<ArcRecognizerEntry> Recognizers);

/// <summary>The completion decision plus the completion record to store and the basins it rests on.</summary>
public sealed record CompletionResult(
    CompletionDecision Decision,
    Completion? Completion,
    string? ClosingStoryletId,
    IReadOnlyList<string> BasinKeys,
    string Reason);

/// <summary>
/// B-170 T-S2-33 / ARCHITECTURE-V2 section 11 item 12: completion. Two triggers schedule the closing storylet, exactly as
/// the design states: every active arc instance resting in a basin (the primary, state-driven trigger), or the timeline
/// reaching its end. The closing storylet is chosen by the reached basins: it must declare them in <c>closesBasins</c> as
/// <c>&lt;recognizerId&gt;:&lt;basinId&gt;</c> (or <c>&lt;recognizerId&gt;:unnamed</c>), and when several declare them the one
/// covering the most reached basins wins, then the lowest entry id. Never a draw, never a counter.
/// <para>
/// Completion is never a configuration failure. A reached basin with no covering closing is logged in
/// <see cref="CompletionResult.Reason"/> and the session continues; a span that ends with no named basin (or with a basin
/// the content does not cover) schedules the recognizer's declared <c>unnamed</c> closing, so the story can always end.
/// The session becomes <c>Completed</c> only after the closing step is committed. Pure.
/// </para>
/// </summary>
public static class CompletionCheck
{
    public static bool IsTimelineEnded(DramaState state, TimeframeProfile timeframe)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(timeframe);
        return state.Clock.Minute >= WorldAdvancer.EndMinute(timeframe);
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

        var timelineEnded = IsTimelineEnded(input.State, input.Timeframe);

        // ARCHITECTURE-V2 section 11.12, the primary trigger: every active arc instance resting in a basin schedules a
        // closing. It is non-fatal: when the content covers no reached basin the reason says so and play continues.
        var allInBasins = AllInBasins(input.State.Arcs);
        if (allInBasins)
        {
            var basinClosing = TryScheduleClosing(input.State.Arcs, input.Storylets);
            if (basinClosing is not null)
            {
                return new CompletionResult(
                    CompletionDecision.ClosingScheduled,
                    basinClosing,
                    basinClosing.ClosingStoryletId,
                    basinKeys,
                    timelineEnded ? "the timeline ended" : "every active arc instance rests in a basin");
            }
        }

        if (!timelineEnded)
        {
            if (allInBasins)
            {
                // A reached basin with no covering closing does not throw: it is reported and the session continues.
                return new CompletionResult(
                    CompletionDecision.None,
                    null,
                    null,
                    basinKeys,
                    $"the arcs rest in basins [{string.Join(", ", basinKeys)}] but no closing storylet declares them; "
                    + "the session continues");
            }

            return new CompletionResult(CompletionDecision.None, null, null, basinKeys, "the story is still running");
        }

        // ARCHITECTURE-V2 section 11.12 / A-42: the span end always closes. With no named basin — or with one the
        // content does not cover — schedule the recognizer's declared unnamed closing instead of failing the step.
        var unnamedClosing = TryScheduleUnnamedClosing(input.State.Arcs, input.Recognizers, input.Storylets);
        if (unnamedClosing is not null)
        {
            return new CompletionResult(
                CompletionDecision.ClosingScheduled,
                unnamedClosing,
                unnamedClosing.ClosingStoryletId,
                basinKeys,
                "the timeline ended without a named basin; the unnamed closing is scheduled");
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

        if (arcs.Count == 0)
        {
            return false;
        }

        foreach (var instance in arcs)
        {
            if (instance.Basin is null)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Chooses the closing storylet for the basins the arcs rest in, or <c>null</c> when no arc rests in a basin or no
    /// storylet declares the reached basins. Never throws: a missing closing is not a configuration failure.
    /// </summary>
    public static Completion? TryScheduleClosing(IReadOnlyList<ArcInstance> arcs, IReadOnlyList<StoryletEntry> storylets)
    {
        ArgumentNullException.ThrowIfNull(arcs);
        ArgumentNullException.ThrowIfNull(storylets);

        var basins = new SortedDictionary<string, string>(StringComparer.Ordinal);
        var keys = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var instance in arcs)
        {
            if (instance.Basin is null)
            {
                continue;
            }

            basins[instance.InstanceId] = instance.Basin;
            keys.Add($"{instance.RecognizerId}:{instance.Basin}");
        }

        var best = ChooseClosing(keys, storylets);
        return best is null ? null : new Completion(new SortedDictionary<string, string>(basins, StringComparer.Ordinal), best.Id);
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

        var best = ChooseClosing(keys, storylets);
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

    private static StoryletEntry? ChooseClosing(IReadOnlyCollection<string> keys, IReadOnlyList<StoryletEntry> storylets)
    {
        if (keys.Count == 0)
        {
            return null;
        }

        StoryletEntry? best = null;
        var bestCoverage = 0;
        foreach (var entry in storylets)
        {
            var closes = entry.Payload.ClosesBasins;
            if (closes is null)
            {
                continue;
            }

            var coverage = 0;
            foreach (var key in keys)
            {
                if (closes.Contains(key, StringComparer.Ordinal))
                {
                    coverage++;
                }
            }

            if (coverage == 0)
            {
                continue;
            }

            if (coverage > bestCoverage
                || (coverage == bestCoverage && best is not null && string.CompareOrdinal(entry.Id, best.Id) < 0))
            {
                best = entry;
                bestCoverage = coverage;
            }
        }

        return best;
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
