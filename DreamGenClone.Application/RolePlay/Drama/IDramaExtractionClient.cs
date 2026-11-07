using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Application.RolePlay.Drama;

/// <summary>
/// One extraction position: the rendered agent, who controls it (an operator-supplied position's facts carry
/// <see cref="FactProvenance.Operator"/> provenance, ARCHITECTURE-V2 A-29), and its rendered text.
/// </summary>
public sealed record ExtractionPosition(string AgentId, string DisplayName, AgentControl Control, string RenderText);

/// <summary>
/// B-170 ARCHITECTURE-V2 section 14: one batched synchronous load-bearing extraction over every channel of a step,
/// with the <c>StepPlan</c> context — the resolved checks an extraction can confirm and the pinned load-bearing fact
/// types it may report.
/// </summary>
public sealed record ExtractionRequest(
    string SessionId,
    string StepId,
    int StepIndex,
    int ClockMinute,
    IReadOnlyList<ExtractionPosition> Positions,
    IReadOnlyList<ResolvedCheck> Checks,
    IReadOnlyList<FactTypeEntry> FactTypes);

/// <summary>
/// B-170 DATA-MODEL 8 / SLICE-S2 section 3: the extracted load-bearing facts plus the journal-ready call records,
/// including the one repair re-prompt when the model's response was unusable.
/// </summary>
public sealed record ExtractionCallResult(
    IReadOnlyList<ExtractedFact> Facts,
    IReadOnlyList<DramaLlmCallRecord> Calls,
    int Attempts);

/// <summary>
/// B-170 ARCHITECTURE-V2 section 14 / SLICE-S2 section 3: the <c>DramaExtraction</c> role client. It resolves the
/// <c>DramaExtraction</c> Model Manager row (a missing row is <c>DRAMA-CFG-003</c>), makes one batched call, validates
/// every fact against the pinned catalog and the plan, and returns the journal-ready records. An unusable response is
/// re-asked exactly once; a response that is still unusable is <c>DRAMA-EXT-001</c> (the step cannot reconcile).
/// Implemented by <c>DramaExtractionClient</c> in Infrastructure.
/// </summary>
public interface IDramaExtractionClient
{
    Task<ExtractionCallResult> ExtractAsync(ExtractionRequest request, CancellationToken cancellationToken = default);
}
