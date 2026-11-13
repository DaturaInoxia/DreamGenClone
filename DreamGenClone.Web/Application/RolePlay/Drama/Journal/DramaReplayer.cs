using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Journal;

/// <summary>
/// One link of a replay's hash chain: the step, the hash replay started it from, the hash the journal recorded for it,
/// and whether the entry came from the starting snapshot (<c>StepIndex</c> is the snapshot's index) rather than from an
/// applied delta.
/// </summary>
public sealed record ReplayHashEntry(int StepIndex, string StateHashBefore, string StateHash, bool FromSnapshot);

/// <summary>
/// The rebuilt state of <c>ReplayToAsync</c>: the state itself, the hash replay recomputed for it, the snapshot replay
/// started from, and the hash chain of every step from that snapshot to the requested index.
/// </summary>
public sealed record DramaReplayResult(
    DramaState State,
    int StepIndex,
    string StateHash,
    DramaSnapshotRecord Snapshot,
    IReadOnlyList<ReplayHashEntry> HashChain);

/// <summary>
/// B-170 T-S2-40 / ARCHITECTURE-V2 section 15: replays a session's journal to a step index. Loading the head is
/// "latest snapshot + the deltas after it" (DATA-MODEL 2.7); replay instead starts from the <b>earliest</b> snapshot at or
/// before the requested step so the whole journal after it is applied and every step's recorded
/// <c>StateHashAfter</c> is verified. The deterministic layers are captured by the journaled
/// <see cref="DramaJournalDelta"/>, so the rebuild is exact; a mismatch is <c>DRAMA-JRN-001</c> naming the step index and
/// both hashes (tampered or missing delta).
/// </summary>
public sealed class DramaReplayer
{
    private readonly IDramaJournalStore _journal;

    public DramaReplayer(IDramaJournalStore journal)
    {
        _journal = journal ?? throw new ArgumentNullException(nameof(journal));
    }

    /// <summary>
    /// Rebuilds the state at <paramref name="stepIndex"/> from the earliest snapshot plus the committed deltas after it,
    /// verifying the snapshot hash and every step's recorded after-hash. The requested step must be committed.
    /// </summary>
    public async Task<DramaReplayResult> ReplayToAsync(
        string sessionId,
        int stepIndex,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);
        if (stepIndex < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(stepIndex), stepIndex, "A step index is never negative.");
        }

        var committed = await _journal.LoadCommittedStepsAsync(sessionId, cancellationToken);

        var snapshot = await _journal.LoadEarliestSnapshotAsync(sessionId, stepIndex, cancellationToken);
        if (snapshot is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"Session '{sessionId}' has no state snapshot at or before step {stepIndex}; replay cannot start "
                + "(DRAMA-JRN-001).");
        }

        if (snapshot.StepIndex > stepIndex)
        {
            throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"Session '{sessionId}' has no state snapshot at or before step {stepIndex} (the earliest is step "
                + $"{snapshot.StepIndex}) (DRAMA-JRN-001).");
        }

        var snapshotState = DeserializeSnapshot(snapshot, sessionId);
        var snapshotHash = StateHasher.Compute(snapshotState);
        if (!string.Equals(snapshotHash, snapshot.StateHash, StringComparison.Ordinal))
        {
            throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"The snapshot at step {snapshot.StepIndex} of session '{sessionId}' records state hash "
                + $"{snapshot.StateHash} but its state recomputes {snapshotHash}; the snapshot was tampered with "
                + "(DRAMA-JRN-001).");
        }

        var steps = new List<JournalReplayStep>();
        foreach (var step in committed)
        {
            if (step.StepIndex <= snapshot.StepIndex || step.StepIndex > stepIndex)
            {
                continue;
            }

            steps.Add(new JournalReplayStep(
                step.StepIndex,
                step.ClockEnd,
                step.StateHashBefore,
                step.StateHashAfter,
                step.DeltasJson,
                step.FactsJson,
                step.DrawsJson));
        }

        var replay = JournalReplay.Apply(snapshotState, snapshot.StepIndex, steps);

        if (replay.State.StepIndex != stepIndex)
        {
            throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"Session '{sessionId}' has no committed step at index {stepIndex}; replay ends at step "
                + $"{replay.State.StepIndex} because the step's journal row or delta is missing (DRAMA-JRN-001).");
        }

        var chain = new List<ReplayHashEntry>(replay.Entries.Count + 1)
        {
            new(snapshot.StepIndex, snapshotHash, snapshotHash, true),
        };

        foreach (var entry in replay.Entries)
        {
            chain.Add(new ReplayHashEntry(entry.StepIndex, entry.StateHashBefore, entry.RecomputedStateHash, false));
        }

        return new DramaReplayResult(replay.State.NormaliseFactArgs(), stepIndex, replay.StateHash, snapshot, chain);
    }

    private static DramaState DeserializeSnapshot(DramaSnapshotRecord snapshot, string sessionId)
    {
        DramaState? state;
        try
        {
            state = JsonSerializer.Deserialize<DramaState>(snapshot.StateJson, DramaJson.Options);
        }
        catch (JsonException exception)
        {
            throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"The snapshot at step {snapshot.StepIndex} of session '{sessionId}' is unreadable "
                + $"({exception.Message}) (DRAMA-JRN-001).");
        }

        if (state is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"The snapshot at step {snapshot.StepIndex} of session '{sessionId}' has no state (DRAMA-JRN-001).");
        }

        if (!string.Equals(state.SessionId, sessionId, StringComparison.Ordinal))
        {
            throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"The snapshot at step {snapshot.StepIndex} of session '{sessionId}' belongs to session "
                + $"'{state.SessionId}' (DRAMA-JRN-001).");
        }

        return state;
    }
}
