namespace DreamGenClone.Application.RolePlay.Drama;

/// <summary>
/// The reader close's prompt, assembled by the Drama prompt builder (T-S2-35, ARCHITECTURE-V2 section 12.3) from the
/// close's omniscient view. The close has no channel format: it is one reader-facing narrative paragraph
/// (DATA-MODEL 9.2).
/// </summary>
public sealed record CloseRequest(
    string SessionId,
    string StepId,
    string SystemMessage,
    string UserMessage);

/// <summary>
/// B-170 SLICE-S2 section 3: one <c>DramaNarrativeClose</c> call's outcome — the reader close's text plus the
/// journal-ready call record.
/// </summary>
public sealed record CloseCallResult(string Text, DramaLlmCallRecord Call)
{
    /// <summary>The journal-ready call records of this attempt (exactly one: the client makes one call).</summary>
    public IReadOnlyList<DramaLlmCallRecord> Calls => new[] { Call };
}

/// <summary>
/// B-170 ARCHITECTURE-V2 section 19.1 / SLICE-S2 section 3: the <c>DramaNarrativeClose</c> role client. It resolves the
/// <c>DramaNarrativeClose</c> Model Manager row (a missing row is <c>DRAMA-CFG-003</c>), makes exactly one call, and
/// returns the close text with the journal-ready <see cref="DramaLlmCallRecord"/>. Implemented by
/// <c>DramaCloseClient</c> in Infrastructure.
/// </summary>
public interface IDramaCloseClient
{
    Task<CloseCallResult> CloseAsync(CloseRequest request, CancellationToken cancellationToken = default);
}
