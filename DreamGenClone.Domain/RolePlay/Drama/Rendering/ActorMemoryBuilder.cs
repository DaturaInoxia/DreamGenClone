using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Rendering;

/// <summary>
/// One already-committed step's raw journal fields needed to derive memory: its index, its <c>PlanJson</c> (the positions
/// the step planned) and its <c>RendersJson</c> (the strict <see cref="StepProse"/> payload). A pure input so the Domain
/// builder never depends on the Application layer's journal record.
/// </summary>
public sealed record ActorMemoryStep(int StepIndex, string? PlanJson, string? RendersJson);

/// <summary>
/// D-500 (2026-12-19): the deterministic per-character memory builder. For each candidate committed step inside the
/// configured history window, it parses the step's strict <see cref="StepProse"/> and its plan positions, and includes the
/// step ONLY when the actor actually had a rendering position in that step.
/// <para>
/// <b>The simplified first slice (explicit, not a fallback).</b> A prior step where the actor was not a rendering position
/// contributes NO memory entry, even if the actor was present in the scene. Perception for non-rendered steps is not
/// guessed from current presence: the writer relies on natural beliefs and the current LOCATION section for those steps.
/// The operator may later ask for the broader prior-<see cref="ActorView"/> implementation; that is a deliberate scope
/// extension, not a silent behaviour change.
/// </para>
/// <para>
/// For a step where the actor did render, the entry carries the actor's own public/private and its own covert segments, and
/// the shared scene public unless the position is a concealed watcher. A watcher POV (or a scene position whose contract
/// carries the watch covert) receives its own watch covert/private and never the pair's shared close-up scene. The reader
/// summary is never read. Entries are returned newest first; building the same row set twice is byte-identical.
/// </para>
/// </summary>
public static class ActorMemoryBuilder
{
    /// <summary>
    /// Builds the memory for <paramref name="agentId"/> from the committed steps before <paramref name="beforeStepIndex"/>,
    /// bounded by the configured <paramref name="window"/> step/hour bounds. <paramref name="anchorClockMinute"/> is the
    /// current moment's clock (the same value the prompt renders as "now").
    /// </summary>
    public static ActorMemory Build(
        string agentId,
        IReadOnlyList<ActorMemoryStep> committedSteps,
        int beforeStepIndex,
        int anchorClockMinute,
        HistoryWindow window,
        string? previousWatcherCover = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(agentId);
        ArgumentNullException.ThrowIfNull(committedSteps);
        ArgumentNullException.ThrowIfNull(window);

        var minStep = beforeStepIndex - window.Steps + 1;
        var minClock = anchorClockMinute - (window.Hours * 60);
        var entries = new List<MemoryEntry>();

        // Newest first is the fixed, tested order. StepIndex is the committed step identity, so ordering by it is
        // deterministic regardless of the caller's list order.
        foreach (var step in committedSteps.OrderByDescending(candidate => candidate.StepIndex))
        {
            if (step.StepIndex >= beforeStepIndex || step.StepIndex < minStep)
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(step.PlanJson) || string.IsNullOrWhiteSpace(step.RendersJson))
            {
                continue;
            }

            var plan = ParsePlan(step);
            if (plan.ClockEnd < minClock)
            {
                continue;
            }

            var position = FindPosition(plan, agentId);
            if (position is null)
            {
                // Simplified first slice: a non-rendering actor is not falsely given the prior scene from presence alone.
                continue;
            }

            var prose = StepProse.Parse(step.RendersJson, $"Committed step {step.StepIndex}");
            var positionProse = prose.Positions.FirstOrDefault(candidate =>
                string.Equals(candidate.AgentId, agentId, StringComparison.Ordinal));
            if (positionProse is null)
            {
                // The plan named the actor but the step did not actually render them (for example an off-stage position
                // that RepairLoop skipped). No personal memory exists for that step; do not pretend the shared scene was
                // experienced from a position that was never rendered.
                continue;
            }

            var concealedWatcher = position.Kind == PositionKind.WatcherPov
                || position.Contract.CovertActionIds.Contains(
                    ContractBuilder.WatcherPovCovertId,
                    StringComparer.Ordinal);

            // D-506 (2026-12-19): the watcher's prior cover is already printed as the authoritative one-paragraph
            // handoff (`YOUR PREVIOUS HIDDEN COVER`). When this step's previous covert exactly matches that handoff,
            // keep one copy: drop the matched covert from MEMORY, not the watcher's private or any other memory.
            var previousCover = !string.IsNullOrWhiteSpace(previousWatcherCover)
                ? previousWatcherCover.Trim()
                : null;
            var covertTexts = positionProse.Covert
                .Select(segment => segment.Text)
                .Where(text => !string.IsNullOrWhiteSpace(text))
                .Where(text => previousCover is null
                    || !string.Equals(text.Trim(), previousCover, StringComparison.Ordinal))
                .ToList();

            entries.Add(new MemoryEntry(
                step.StepIndex,
                plan.ClockEnd,
                concealedWatcher ? null : BlankToNull(prose.Scene),
                BlankToNull(positionProse.Public),
                covertTexts,
                BlankToNull(positionProse.Private),
                // D-500 4.2: facts are a means to decide important content, not a raw fact log. A first version may omit
                // fact-only highlights entirely; we do, so the writer never receives engine bookkeeping through memory.
                []));
        }

        return new ActorMemory(agentId, entries);
    }

    private static StepPlan ParsePlan(ActorMemoryStep step)
    {
        StepPlan? plan;
        try
        {
            plan = JsonSerializer.Deserialize<StepPlan>(step.PlanJson!, DramaJson.Options);
        }
        catch (JsonException exception)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Committed step {step.StepIndex} has an unreadable PlanJson; actor memory cannot identify its rendering "
                + $"positions ({exception.Message}).");
        }

        return plan ?? throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"Committed step {step.StepIndex} has a null PlanJson; actor memory cannot identify its rendering positions.");
    }

    private static PositionPlan? FindPosition(StepPlan plan, string agentId)
    {
        foreach (var position in plan.Positions)
        {
            if (string.Equals(position.AgentId, agentId, StringComparison.Ordinal))
            {
                return position;
            }
        }

        return null;
    }

    private static string? BlankToNull(string? text)
        => string.IsNullOrWhiteSpace(text) ? null : text;
}
