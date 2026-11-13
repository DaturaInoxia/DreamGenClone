using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>
/// B-170 DATA-MODEL 2.5 / T-S2-40: the journal columns replay needs from one committed step. The step's committed facts
/// live in <c>FactsJson</c>, its draws in <c>DrawsJson</c>, and its complete state delta in <c>DeltasJson</c>.
/// </summary>
public sealed record JournalReplayStep(
    int StepIndex,
    int? ClockEnd,
    string? StateHashBefore,
    string? StateHashAfter,
    string? DeltasJson,
    string? FactsJson,
    string? DrawsJson);

/// <summary>The hash chain entry of one replayed step: the hash before it, and the recorded and recomputed hashes after.</summary>
public sealed record JournalReplayEntry(int StepIndex, string StateHashBefore, string RecordedStateHash, string RecomputedStateHash);

/// <summary>The rebuilt state and the hash chain that proves it.</summary>
public sealed record JournalReplayResult(DramaState State, string StateHash, IReadOnlyList<JournalReplayEntry> Entries);

/// <summary>
/// B-170 ARCHITECTURE-V2 section 15 / T-S2-40: the deterministic replay of a journal. It starts from a state snapshot and
/// applies every later committed step's journaled delta through <see cref="StateCommitter.ApplyDelta"/>, checking that
/// each step's recorded <c>StateHashBefore</c> is the hash it starts from and that its recorded
/// <c>StateHashAfter</c> is the hash it recomputes. A tampered, missing, or out-of-order delta is
/// <c>DRAMA-JRN-001</c>, naming the step index and both hashes. Pure: no I/O, no clock, no randomness.
/// </summary>
public static class JournalReplay
{
    /// <summary>
    /// Replays <paramref name="stepsAfterSnapshot"/> over <paramref name="snapshotState"/>. The steps must be the
    /// committed steps in index order, starting at the snapshot's own index + 1 and contiguous from there; that
    /// contiguity is what makes a missing delta detectable.
    /// </summary>
    public static JournalReplayResult Apply(
        DramaState snapshotState,
        int snapshotStepIndex,
        IReadOnlyList<JournalReplayStep> stepsAfterSnapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshotState);
        ArgumentNullException.ThrowIfNull(stepsAfterSnapshot);

        if (snapshotState.StepIndex != snapshotStepIndex)
        {
            throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"The snapshot at step {snapshotStepIndex} carries a state whose StepIndex is {snapshotState.StepIndex}; "
                + "the snapshot and the journal disagree (DRAMA-JRN-001).");
        }

        var state = snapshotState;
        var entries = new List<JournalReplayEntry>(stepsAfterSnapshot.Count);
        var expected = snapshotStepIndex + 1;

        foreach (var step in stepsAfterSnapshot)
        {
            if (step.StepIndex != expected)
            {
                throw new DramaConfigurationException(
                    "DRAMA-JRN-001",
                    $"Replay expected step {expected} after step {expected - 1} but the journal has step {step.StepIndex}; "
                    + "a committed step's delta is missing (DRAMA-JRN-001).");
            }

            expected++;

            var clockEnd = step.ClockEnd ?? throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"Step {step.StepIndex} has no ClockEnd; replay cannot rebuild the state it committed (DRAMA-JRN-001).");

            var delta = DramaJournalDelta.Parse(step.DeltasJson, step.StepIndex);
            var facts = ParseFacts(step.FactsJson, step.StepIndex);
            var draws = ParseDraws(step.DrawsJson, step.StepIndex);

            var before = StateHasher.Compute(state);
            if (step.StateHashBefore is not null
                && !string.Equals(step.StateHashBefore, before, StringComparison.Ordinal))
            {
                throw new DramaConfigurationException(
                    "DRAMA-JRN-001",
                    $"Step {step.StepIndex} records state hash before {step.StateHashBefore} but replay starts it from "
                    + $"{before}; the step before it was tampered with or its delta is missing (DRAMA-JRN-001).");
            }

            var replayed = StateCommitter.ApplyDelta(
                state,
                delta.ToStateDelta(),
                step.StepIndex,
                clockEnd,
                delta.Arcs,
                delta.Completion,
                draws);

            // Facts are appended AFTER the journaled delta, never inside it: a presence fact is an EVENT, and its
            // movement was resolved by the committer into delta.Moves. Handing facts to ApplyDelta is how a replay could
            // re-derive a presence move from prose (the live DRAMA-JRN-001 shape: a moved{loc:"the garden"} fact must
            // not move anyone here; the journaled move is the only movement). See DramaJournalDelta.ToStateDelta.
            replayed = AppendJournaledFacts(replayed, facts);

            var recomputed = StateHasher.Compute(replayed);
            var recorded = step.StateHashAfter ?? throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"Step {step.StepIndex} has no StateHashAfter; the journal row is incomplete (DRAMA-JRN-001).");

            if (!string.Equals(recorded, recomputed, StringComparison.Ordinal))
            {
                throw new DramaConfigurationException(
                    "DRAMA-JRN-001",
                    $"Step {step.StepIndex} records state hash {recorded} but replay recomputes {recomputed}; its delta "
                    + "was tampered with or is incomplete (DRAMA-JRN-001).");
            }

            entries.Add(new JournalReplayEntry(step.StepIndex, before, recorded, recomputed));
            state = replayed;
        }

        // Facts read back from the journal carry JsonElement args; normalise before the state is handed on, so perception
        // (ArgsNameAgent) and fact-pattern matching see strings and decimals, not JSON nodes.
        var normalisedState = state.NormaliseFactArgs();
        return new JournalReplayResult(normalisedState, StateHasher.Compute(normalisedState), entries);
    }

    private static DramaState AppendJournaledFacts(DramaState state, IReadOnlyList<Fact> facts)
    {
        if (facts.Count == 0)
        {
            return state;
        }

        var combined = new List<Fact>(state.Facts.Count + facts.Count);
        combined.AddRange(state.Facts);
        combined.AddRange(facts);
        return state with { Facts = combined };
    }

    private static IReadOnlyList<Fact> ParseFacts(string? factsJson, int stepIndex)
    {
        if (string.IsNullOrWhiteSpace(factsJson))
        {
            throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"Step {stepIndex} has no FactsJson; replay cannot rebuild the facts it appended (DRAMA-JRN-001).");
        }

        List<Fact>? facts;
        try
        {
            facts = JsonSerializer.Deserialize<List<Fact>>(factsJson, DramaJson.Options);
        }
        catch (JsonException exception)
        {
            throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"Step {stepIndex} has an unreadable FactsJson ({exception.Message}) (DRAMA-JRN-001).");
        }

        if (facts is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"Step {stepIndex} has an empty FactsJson; replay cannot rebuild the facts it appended (DRAMA-JRN-001).");
        }

        return facts;
    }

    private static IReadOnlyList<RngDraw> ParseDraws(string? drawsJson, int stepIndex)
    {
        if (string.IsNullOrWhiteSpace(drawsJson))
        {
            throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"Step {stepIndex} has no DrawsJson; replay cannot rebuild the RNG stream positions it advanced (DRAMA-JRN-001).");
        }

        List<RngDraw>? draws;
        try
        {
            draws = JsonSerializer.Deserialize<List<RngDraw>>(drawsJson, DramaJson.Options);
        }
        catch (JsonException exception)
        {
            throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"Step {stepIndex} has an unreadable DrawsJson ({exception.Message}) (DRAMA-JRN-001).");
        }

        if (draws is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"Step {stepIndex} has an empty DrawsJson; replay cannot rebuild the RNG stream positions it advanced (DRAMA-JRN-001).");
        }

        return draws;
    }
}
