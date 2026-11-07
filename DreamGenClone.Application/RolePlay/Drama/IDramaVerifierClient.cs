using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Verification;

namespace DreamGenClone.Application.RolePlay.Drama;

/// <summary>
/// One position as the <c>DramaVerifier</c> model sees it: the agent, the beat contract it must satisfy
/// (ARCHITECTURE-V2 section 9 <c>BeatContract</c>), its accepted render text, and the perceived context its prompt
/// carried (I-07: never another agent's private or unnoticed covert text).
/// </summary>
public sealed record VerifierPosition(string AgentId, BeatContract Contract, string RenderText, string ViewSummary);

/// <summary>
/// B-170 ARCHITECTURE-V2 section 13: one batched verification request for a step. <see cref="Checks"/> are the plan's
/// resolved checks, so the model can judge whether the decided outcomes were rendered.
/// </summary>
public sealed record VerifierRequest(
    string SessionId,
    string StepId,
    IReadOnlyList<VerifierPosition> Positions,
    IReadOnlyList<ResolvedCheck> Checks);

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
