using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Components.Shared;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Journal;

/// <summary>
/// Builds the reader transcript of a committed Drama journal (DATA-MODEL 9.2: the Drama workspace renders from the journal,
/// not from the projected legacy rows). One line is either a clock marker or one <see cref="TranscriptEntry"/>.
/// <para>
/// ARCHITECTURE-V2 12.1a: the step's scene is written once in the journaled <see cref="StepProse"/> and it is read once
/// here. The scene is the beat's narrative passage; each position then contributes only its own material — its own public
/// when it has one (an operator position's text, or a position's own prose when the scene render produced none), its covert
/// segments, and its private monologue — attributed to that character.
/// </para>
/// <para>
/// D-192 (2026-12-05): the close call's output is a RECAP, not the story. It is rendered as its own actor line after the
/// positions (so the reader sees the beat, then the actors' internals, then the summary), never merged into the narrative
/// passage.
/// </para>
/// </summary>
public sealed record TranscriptLine(string? ClockLabel, string? Granularity, TranscriptEntry? Entry, int? StepIndex = null)
{
    public static TranscriptLine ForMarker(string clockLabel, string? granularity, int stepIndex)
        => new(clockLabel, granularity, null, stepIndex);

    public static TranscriptLine ForEntry(TranscriptEntry entry, int stepIndex)
        => new(null, null, entry, stepIndex);
}

/// <summary>The journal-to-transcript projection the Drama workspace renders.</summary>
public static class DramaTranscriptBuilder
{
    /// <summary>The display name the step's one narrative entry (its scene) is attributed to.</summary>
    public const string NarrativeActorName = "Narrative";

    /// <summary>D-192: the display name the step's recap is attributed to.</summary>
    public const string SummaryActorName = "Summary";

    /// <summary>
    /// Builds every committed step's reader lines in step order. <paramref name="head"/> supplies the cast's display
    /// names, so a reader never sees an agent id. A step with no prose payload is skipped unless it is a Moment, which
    /// must have one (<c>DRAMA-JRN-001</c>).
    /// </summary>
    public static IReadOnlyList<TranscriptLine> Build(
        IReadOnlyList<DramaStepRecord> committedSteps,
        DramaState head,
        TimeframeProfile timeframe)
    {
        ArgumentNullException.ThrowIfNull(committedSteps);
        ArgumentNullException.ThrowIfNull(head);
        ArgumentNullException.ThrowIfNull(timeframe);

        var lines = new List<TranscriptLine>();
        foreach (var step in committedSteps)
        {
            if (step.Kind == DramaStepKind.Genesis)
            {
                continue;
            }

            var plan = DeserializePlan(step);
            var clockEnd = RequireClockEnd(step);
            lines.Add(TranscriptLine.ForMarker(
                FormatInstant(WorldAdvancer.InstantOf(timeframe, new WorldClock(clockEnd))),
                GranularityLabel(step.InputJson),
                step.StepIndex));

            var rendersJson = step.RendersJson;
            if (rendersJson is null)
            {
                if (step.Kind == DramaStepKind.Moment)
                {
                    throw new DramaConfigurationException(
                        "DRAMA-JRN-001",
                        $"Committed Moment step {step.StepIndex} has no RendersJson.");
                }

                // STEP 11 — THE CHOOSER: a PASSED activity is one sentence and no positions. It is prose the reader sees
                // (the montage the beat chose instead of a scene), so it becomes the step's narrative entry; a SKIP wrote
                // none and leaves only the clock marker.
                if (step.Kind == DramaStepKind.Montage
                    && plan.ArenaChoice?.Card.Prose is { Length: > 0 } sentence)
                {
                    lines.Add(TranscriptLine.ForEntry(new TranscriptEntry(
                        $"{step.StepIndex}:narrative",
                        NarrativeActorName,
                        TranscriptEntryKind.Narrative,
                        [new TranscriptSegment(sentence, TranscriptSegmentStyle.Normal)]), step.StepIndex));
                }

                continue;
            }

            var prose = StepProse.Parse(rendersJson, $"Committed step {step.StepIndex}");

            var hasReaderText = false;

            // D-192: the scene is the narrative passage. The close call's output is the step's recap and is added as its own
            // actor line AFTER the positions, so the reader sees the beat, the actors' internals, then the summary.
            if (BuildNarrative(prose) is { } narrative)
            {
                lines.Add(TranscriptLine.ForEntry(new TranscriptEntry(
                    $"{step.StepIndex}:narrative",
                    NarrativeActorName,
                    TranscriptEntryKind.Narrative,
                    [new TranscriptSegment(narrative, TranscriptSegmentStyle.Normal)]), step.StepIndex));
                hasReaderText = true;
            }

            foreach (var position in prose.Positions)
            {
                var planPosition = RequirePosition(plan, position.AgentId, step);
                if (!head.Agents.TryGetValue(position.AgentId, out var agent))
                {
                    throw new DramaConfigurationException(
                        "DRAMA-JRN-001",
                        $"Step {step.StepIndex} renders agent '{position.AgentId}', but the committed state has no such agent.");
                }

                // A character with nothing public, covert, or private to say is silent in this beat, not corrupt: the
                // scene already carries the beat, so the position contributes no line of its own.
                var segments = BuildSegments(position);
                if (segments.Count == 0)
                {
                    continue;
                }

                var kind = planPosition.Control == AgentControl.Operator
                    ? TranscriptEntryKind.User
                    : TranscriptEntryKind.Npc;
                lines.Add(TranscriptLine.ForEntry(new TranscriptEntry(
                    $"{step.StepIndex}:{position.AgentId}",
                    agent.DisplayName,
                    kind,
                    segments), step.StepIndex));
                hasReaderText = true;
            }

            if (prose.Summary is { Length: > 0 } summary)
            {
                lines.Add(TranscriptLine.ForEntry(new TranscriptEntry(
                    $"{step.StepIndex}:summary",
                    SummaryActorName,
                    TranscriptEntryKind.Narrative,
                    [new TranscriptSegment(summary, TranscriptSegmentStyle.Normal)]), step.StepIndex));
                hasReaderText = true;
            }

            // Only a step with no reader text at all is a journal integrity failure: every position may be silent as long
            // as the scene or the summary carries the beat.
            if (!hasReaderText)
            {
                throw new DramaConfigurationException(
                    "DRAMA-JRN-001",
                    $"Committed step {step.StepIndex} has no reader text: its scene and summary are empty and no position "
                    + "contributed public, covert, or private text.");
            }
        }

        return lines;
    }

    /// <summary>
    /// The clock label of the last committed step, or <c>null</c> when nothing has committed. The workspace shows it in
    /// the session header.
    /// </summary>
    public static string? ClockLabel(IReadOnlyList<DramaStepRecord> committedSteps, TimeframeProfile timeframe)
    {
        ArgumentNullException.ThrowIfNull(committedSteps);
        ArgumentNullException.ThrowIfNull(timeframe);

        if (committedSteps.Count == 0)
        {
            return null;
        }

        var clockEnd = RequireClockEnd(committedSteps[^1]);
        return FormatInstant(WorldAdvancer.InstantOf(timeframe, new WorldClock(clockEnd)));
    }

    /// <summary>
    /// The step's world-time span, each instant formatted the way the transcript's clock markers format one: "Day N,
    /// HH:MM → Day N, HH:MM". A step whose ClockStart was not journaled shows its end alone — the honest reading of what
    /// the step recorded, not a substituted value. The workspace's step details popup shows it beside the step's ids.
    /// </summary>
    public static string ClockSpan(DramaStepRecord step, TimeframeProfile timeframe)
    {
        ArgumentNullException.ThrowIfNull(step);
        ArgumentNullException.ThrowIfNull(timeframe);

        var end = FormatInstant(WorldAdvancer.InstantOf(timeframe, new WorldClock(RequireClockEnd(step))));
        if (step.ClockStart is not { } start)
        {
            return end;
        }

        return FormatInstant(WorldAdvancer.InstantOf(timeframe, new WorldClock(start))) + " → " + end;
    }

    /// <summary>
    /// The step's committed prose, in words: the same reader-visible text the transcript renders — the narrative
    /// passage (the scene, then the close), then every position's own public, covert segments and private monologue.
    /// A PASSED activity's one sentence (the plan's <c>arenaChoice.card.prose</c>) is its prose; a step that wrote no
    /// prose at all is zero. The word split is the verifier's own. The step details popup shows the count below the
    /// status (operator request 2026-12-02).
    /// </summary>
    public static int WordCount(DramaStepRecord step)
    {
        ArgumentNullException.ThrowIfNull(step);

        if (step.RendersJson is { } rendersJson)
        {
            var prose = StepProse.Parse(rendersJson, $"Committed step {step.StepIndex}");
            // D-255: the word count is the narrative passage (the scene, then the close) - the doc and the operator's
            // request say so - but BuildNarrative returns the scene only (the summary/close is its own line), so the
            // close was never counted. Count the summary here; a null summary is zero.
            var words = WordsOf(BuildNarrative(prose)) + WordsOf(prose.Summary);
            foreach (var position in prose.Positions)
            {
                if (position.Public is { } ownPublic)
                {
                    words += WordsOf(ownPublic);
                }

                foreach (var covert in position.Covert)
                {
                    words += WordsOf(covert.Text);
                }

                words += WordsOf(position.Private);
            }

            return words;
        }

        // STEP 11 — THE CHOOSER: a PASSED activity is one sentence and no positions; a SKIP wrote no prose at all.
        if (step.Kind == DramaStepKind.Montage
            && DeserializePlan(step).ArenaChoice?.Card.Prose is { } sentence)
        {
            return WordsOf(sentence);
        }

        return 0;
    }

    /// <summary>
    /// The verifier's own word split: whitespace-separated tokens, nothing cleverer. A step with no narrative (the scene
    /// empty, a null position private) has zero words - the null arrives from `BuildNarrative` and from a position that
    /// wrote no private, and a UI click must never crash on it (session 090d789d, 2026-12-08).
    /// </summary>
    private static int WordsOf(string? text)
        => string.IsNullOrEmpty(text) ? 0 : text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;

    /// <summary>
    /// The step's narrative passage: the scene only. D-192: the summary is a recap and is rendered as its own actor line;
    /// it is never merged into the scene's passage. A null/empty scene means no narrative entry at all.
    /// </summary>
    private static string? BuildNarrative(StepProse prose)
        => prose.Scene.Length > 0 ? prose.Scene : null;

    /// <summary>
    /// One position's reader body: its own public when the position has one, then its covert segments, then its private
    /// monologue. A position with none of the three is silent in this beat and gets an empty body; it is the caller's job
    /// to skip the position's entry, and the step's own narrative is what keeps the beat readable.
    /// </summary>
    private static IReadOnlyList<TranscriptSegment> BuildSegments(PositionProse position)
    {
        var segments = new List<TranscriptSegment>(position.Covert.Count + 2);
        if (!string.IsNullOrWhiteSpace(position.Public))
        {
            segments.Add(new TranscriptSegment(position.Public, TranscriptSegmentStyle.Normal));
        }

        foreach (var covert in position.Covert)
        {
            if (!string.IsNullOrWhiteSpace(covert.Text))
            {
                segments.Add(new TranscriptSegment(covert.Text, TranscriptSegmentStyle.Covert));
            }
        }

        if (!string.IsNullOrWhiteSpace(position.Private))
        {
            segments.Add(new TranscriptSegment(position.Private, TranscriptSegmentStyle.Private));
        }

        return segments;
    }

    /// <summary>
    /// The one parse of a committed step's plan. Public so the pages read the SAME parse the transcript builds from
    /// (the beat's storylet, place and positions) instead of re-reading the JSON per surface; a column that is absent
    /// or unreadable is the same named <c>DRAMA-JRN-001</c> it already is for the transcript.
    /// </summary>
    public static StepPlan DeserializePlan(DramaStepRecord step)
    {
        if (step.PlanJson is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"Committed step {step.StepIndex} has no PlanJson.");
        }

        var plan = JsonSerializer.Deserialize<StepPlan>(step.PlanJson, DramaJson.Options);
        if (plan is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"Committed step {step.StepIndex} has an unreadable PlanJson.");
        }

        return plan;
    }

    private static PositionPlan RequirePosition(StepPlan plan, string agentId, DramaStepRecord step)
    {
        foreach (var position in plan.Positions)
        {
            if (string.Equals(position.AgentId, agentId, StringComparison.Ordinal))
            {
                return position;
            }
        }

        throw new DramaConfigurationException(
            "DRAMA-JRN-001",
            $"Step {step.StepIndex} has no plan position for rendered agent '{agentId}'.");
    }

    private static int RequireClockEnd(DramaStepRecord step)
    {
        if (step.ClockEnd is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"Committed step {step.StepIndex} has no ClockEnd.");
        }

        return step.ClockEnd.Value;
    }

    private static string FormatInstant(StoryInstant instant)
        => $"Day {instant.DayIndex + 1}, {instant.MinuteOfDay / 60:00}:{instant.MinuteOfDay % 60:00}";

    /// <summary>
    /// The granularity a committed step ran at, read from the journal's InputJson. Normal is the default and shows no
    /// marker; Collapse and PlayOut are shown so the operator can see what produced the prose.
    /// </summary>
    private static string? GranularityLabel(string? inputJson)
    {
        if (string.IsNullOrWhiteSpace(inputJson))
        {
            return null;
        }

        using var document = JsonDocument.Parse(inputJson);
        if (!document.RootElement.TryGetProperty("granularity", out var value))
        {
            return null;
        }

        return value.GetString() switch
        {
            "Collapse" => "Collapsed",
            "PlayOut" => "Played out",
            _ => null,
        };
    }
}
