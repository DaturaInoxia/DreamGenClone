using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Application.RolePlay.Drama;

/// <summary>
/// B-170 DATA-MODEL 2.4/7, B-193 8.1: the Drama session service. S2's genesis slice implements draft, edit, accept,
/// auto-accept, and pin; later S2 tasks add the step orchestrator and replay to this same port.
/// </summary>
public interface IDramaSessionService
{
    /// <summary>
    /// B-193 8.1 steps 1-8: loads the pinned setup, builds the deterministic draft, calls <c>DramaGenesis</c>, validates
    /// and applies the proposal, and persists the seed as <see cref="GenesisSeedStatus.Draft"/>. Replaces an existing
    /// draft; throws when the seed is already accepted (an accepted seed is immutable).
    /// </summary>
    /// <summary>
    /// Moves the session's pinned catalog to the versions that are active now, the explicit operator action that
    /// resolves DRAMA-CFG-001 version drift. Refused once a played step has committed, because those steps were decided
    /// against the old pins.
    /// </summary>
    Task<GenesisSeed> RepinAsync(string sessionId, CancellationToken cancellationToken = default);

    Task<GenesisSeed> CreateGenesisDraftAsync(string sessionId, CancellationToken cancellationToken = default);

    /// <summary>Loads the persisted draft; returns null when no genesis seed exists yet.</summary>
    Task<GenesisSeed?> GetGenesisDraftAsync(string sessionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Applies operator edits to an unaccepted draft. Validates the edited seed (GEN-006/007/010/011 and the
    /// contradiction rules) and persists it; an accepted seed cannot be edited (re-genesis by pin only).
    /// </summary>
    Task<GenesisSeed> EditGenesisDraftAsync(string sessionId, GenesisSeed seed, CancellationToken cancellationToken = default);

    /// <summary>
    /// B-193 8.1 step 10: journals step 0 (<c>Kind = Genesis</c>) and its state snapshot atomically, marks the seed
    /// accepted, advances the session to Ready, and emits <c>DramaGenesisCompleted</c>.
    /// </summary>
    Task<GenesisSeed> AcceptGenesisAsync(string sessionId, CancellationToken cancellationToken = default);

    /// <summary>Creates the draft when needed and accepts it as <c>AutoAccept</c> (auto-play and the first-run test).</summary>
    Task<GenesisSeed> AutoAcceptGenesisAsync(string sessionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// B-193 8.4 pin: copies an accepted seed into a new session (new <c>SessionId</c>, <c>DerivedFromSessionId</c> = the
    /// source), journals its step 0 and snapshot, and marks it accepted. The same world starts under a new session.
    /// </summary>
    Task<GenesisSeed> PinGenesisAsync(
        string sourceSessionId,
        string newSessionId,
        long seedValue,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// B-170 ARCHITECTURE-V2 section 7 / T-S2-39: runs stages 0-12 for one Continue step. The step is atomic: the state
    /// delta is built in memory, and only a fully verified step commits (step + calls + snapshot + facts in one journal
    /// transaction). A policy-rejected step is journaled as <c>Failed</c> and returns its diagnostic code; an engine
    /// failure journals the failed attempt and rethrows. The state and the session head never move on failure.
    /// </summary>
    /// <summary>
    /// Plays one step. <paramref name="granularity"/> is the operator's choice for THIS beat only: Collapse resolves the
    /// scene in one compressed beat, Normal plays it at the storylet's stepping, PlayOut cuts it into smaller beats. It
    /// changes turns and words, never story time.
    /// </summary>
    Task<DramaStepResult> PlayStepAsync(
        string sessionId,
        DramaGranularity? granularity = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// T-S2-58 / T-S2-39: the auto-play loop. It continues steps until the session is <c>Completed</c>, a step fails, or
    /// <c>EngineSettings.autoPlay.maxSteps</c> is reached.
    /// </summary>
    Task<DramaAutoPlayResult> PlayToEndAsync(string sessionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// ENDINGS ARE OFFERED, NOT FORCED (2026-11-22): the explicit operator action that takes the ending available now.
    /// The closing storylet is re-evaluated over the current reached basins with the existing preference rule at the
    /// moment this runs, the closing beat plays as one committed <c>Closing</c> step, and the session becomes
    /// <c>Completed</c>. A terminal basin never does this on its own; the span end still forces the closing.
    /// </summary>
    Task<DramaStepResult> EndSessionAsync(string sessionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// ENDINGS ARE OFFERED, NOT FORCED (2026-11-22): resumes a <c>Completed</c> session. Its status returns to
    /// <c>Running</c>, its completion record is cleared, its facts/state/journal are untouched, and play continues from
    /// the next beat (the committed closing step stays in the journal and the transcript).
    /// </summary>
    Task<DramaSessionRecord> ResumeAsync(string sessionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// B-170 T-S2-40 / ARCHITECTURE-V2 section 15: re-renders, re-verifies, re-extracts, and re-commits the head step with
    /// its journaled <c>StepPlan</c> and draws. The plan and its draws do not change; only the prose (renders, verifier
    /// records, extraction, and the prose facts committed from it) is redone. The replacement is journaled as the next
    /// attempt at the same index and the superseded attempt stays as <c>Truncated</c>.
    /// </summary>
    Task<DramaStepResult> RetryProseAsync(
        string sessionId,
        int stepIndex,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// B-170 T-S2-40 / ARCHITECTURE-V2 section 15: withdraws the head step and plays it again from the state before it with
    /// new draws. The attempt number is raised and mixed into the session seed, so the world advance, selection, and
    /// checks draw new values; the journal keeps the withdrawn attempt and the new one.
    /// </summary>
    Task<DramaStepResult> RetryStepAsync(
        string sessionId,
        int stepIndex,
        CancellationToken cancellationToken = default);
}
