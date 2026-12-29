using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;

namespace DreamGenClone.Application.RolePlay.Drama;

/// <summary>
/// One position as the <c>DramaVerifier</c> model sees it: the agent, the beat contract it must satisfy
/// (ARCHITECTURE-V2 section 9 <c>BeatContract</c>), its accepted render text, and the perceived context its prompt
/// carried (I-07: never another agent's private or unnoticed covert text).
/// </summary>
public sealed record VerifierPosition(string AgentId, BeatContract Contract, string RenderText, string ViewSummary);

/// <summary>
/// The shared scene render as the verifier sees it (ARCHITECTURE-V2 12.1a): the step's public prose and the only render
/// held to the beat's full contract — its word band (Style), its must-include/must-not clauses (Commitment), its stop
/// condition (Tempo), and its boundaries. The engine positions are interiority only and are judged for perception and
/// containment, never for delivering the beat.
/// </summary>
public sealed record VerifierScene(
    string RenderText,
    BeatContract Contract,
    SceneNarrationContext? Narration = null);

/// <summary>
/// B-170 ARCHITECTURE-V2 section 13: one batched verification request for a step. <see cref="Checks"/> are the plan's
/// resolved checks, so the model can judge whether the decided outcomes were rendered. <see cref="Scene"/> is the shared
/// scene render when one was produced; <see cref="Positions"/> are the character renders that follow it.
/// </summary>
public sealed record VerifierRequest(
    string SessionId,
    string StepId,
    IReadOnlyList<VerifierPosition> Positions,
    IReadOnlyList<ResolvedCheck> Checks,
    VerifierScene? Scene = null,
    /// <summary>
    /// D-135 section 3.4: the garment state each present character is recorded wearing as this pass was written, folded
    /// from the committed facts. The verifier uses it to judge <c>WardrobeContinuity</c> — a garment the prose names that
    /// the character is not recorded wearing (<c>namedNotWorn</c>), or a state-of-dress regression
    /// (<c>wardrobeStateRegression</c>). Empty/null means no garment state is recorded, so the class has nothing to judge.
    /// </summary>
    IReadOnlyList<WornGarment>? Wardrobe = null,
    /// <summary>
    /// D-307 (2026-12-11): the previous page's tail, so the model can judge a rewind (a page that re-opens a moment the
    /// previous page already closed) that the label scan cannot see. Null on the first page or a legacy caller.
    /// </summary>
    string? PreviousPage = null,
    /// <summary>
    /// D-307: each present agent's recorded place, so the verifier can compare the page's staged place with the state's.
    /// Null when the caller has no placement to give (fixtures, legacy callers).
    /// </summary>
    IReadOnlyList<VerifierPlacement>? Placement = null,
    /// <summary>D-307: the open act's label when the scene is mid-act, else null.</summary>
    string? OpenAct = null);

/// <summary>D-307 (2026-12-11): one agent's recorded place for the verifier's placement block.</summary>
public sealed record VerifierPlacement(string AgentId, string Place);

/// <summary>
/// B-170 DATA-MODEL 8 / SLICE-S2 section 3: the verifier's violation list with evidence plus the journal-ready call
/// records, including the one repair re-prompt when the model's response was unusable.
/// </summary>
public sealed record VerifierCallResult(
    IReadOnlyList<VerificationViolation> Violations,
    IReadOnlyList<DramaLlmCallRecord> Calls,
    int Attempts);

/// <summary>
/// B-170 ARCHITECTURE-V2 section 13 / SLICE-S2 section 3: the <c>DramaVerifier</c> role client. It resolves the
/// <c>DramaVerifier</c> Model Manager row (a missing row is <c>DRAMA-CFG-003</c>), makes one batched call, and returns
/// the violation list with evidence. An unusable response is re-asked exactly once; a response that is still unusable
/// is <c>DRAMA-VER-001</c> (no step can commit without a verdict). Implemented by <c>DramaVerifierClient</c> in
/// Infrastructure.
/// </summary>
public interface IDramaVerifierClient
{
    Task<VerifierCallResult> VerifyAsync(VerifierRequest request, CancellationToken cancellationToken = default);
}
