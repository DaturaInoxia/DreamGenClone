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
    bool ClosingStepPlayed);

/// <summary>The completion decision plus the completion record to store and the basins it rests on.</summary>
public sealed record CompletionResult(
    CompletionDecision Decision,
    Completion? Completion,
    string? ClosingStoryletId,
    IReadOnlyList<string> BasinKeys,
    string Reason);

/// <summary>
/// B-170 T-S2-33 / ARCHITECTURE-V2 section 11 item 12: completion. The story ends when the timeline ends or when every
/// active arc instance rests in a basin; either way a closing storylet is scheduled, and the session becomes
/// <c>Completed</c> only after the closing step is committed. The closing storylet is chosen by the reached basins: it
/// must declare them in <c>closesBasins</c> as <c>&lt;recognizerId&gt;:&lt;basinId&gt;</c> (or
/// <c>&lt;recognizerId&gt;:unnamed</c>), and when several declare them the one covering the most reached basins wins,
/// then the lowest entry id. Never a draw, never a counter. Pure.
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

        var basinKeys = BasinKeys(input.State.Arcs);

        if (input.ClosingStepPlayed)
        {
            var closing = input.State.Completion;
            if (closing is null || closing.ClosingStoryletId is null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    "a closing step was committed without a scheduled closing storylet.");
            }

            return new CompletionResult(CompletionDecision.Completed, closing, closing.ClosingStoryletId, basinKeys, "closing step committed");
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

        var allInBasins = input.State.Arcs.Count > 0;
        foreach (var instance in input.State.Arcs)
        {
            if (instance.Basin is null)
            {
                allInBasins = false;
                break;
            }
        }

        if (!timelineEnded && !allInBasins)
        {
            return new CompletionResult(CompletionDecision.None, null, null, basinKeys, "the story is still running");
        }

        var completion = ScheduleClosing(input.State.Arcs, input.Storylets);
        var reason = timelineEnded ? "the timeline ended" : "every active arc instance rests in a basin";
        return new CompletionResult(CompletionDecision.ClosingScheduled, completion, completion.ClosingStoryletId, basinKeys, reason);
    }

    /// <summary>
    /// Chooses and schedules the closing storylet for the basins the arcs rest in. Fails fast when no arc rests in a basin
    /// or when no storylet declares the reached basins.
    /// </summary>
    public static Completion ScheduleClosing(IReadOnlyList<ArcInstance> arcs, IReadOnlyList<StoryletEntry> storylets)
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

        if (keys.Count == 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "Kind='Storylet': no arc instance rests in a basin, so no closing storylet can be chosen by the basins.");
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

        if (best is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='Storylet': no closing storylet declares the reached basins [{string.Join(", ", keys)}].");
        }

        return new Completion(new SortedDictionary<string, string>(basins, StringComparer.Ordinal), best.Id);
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
