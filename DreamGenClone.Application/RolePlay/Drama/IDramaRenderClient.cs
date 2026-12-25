using DreamGenClone.Domain.RolePlay.Drama.Rendering;

namespace DreamGenClone.Application.RolePlay.Drama;

/// <summary>
/// One <c>DramaRender</c> call: the position, the prompt text, and the channel format to parse the answer with.
/// <see cref="SystemMessage"/> and <see cref="UserMessage"/> are the text the orchestrator sends (T-S2-39 maps the
/// <c>DramaPromptBuilder</c> output — its <c>SystemText</c> and <c>Text</c> — into them);
/// <see cref="ViewSummary"/> is the same position's perceived-context summary (only what that agent could perceive,
/// I-07) and is what the verifier judges "no knowledge outside the view" against (ARCHITECTURE-V2 section 13).
/// <see cref="Format"/> is <c>EngineSettings.channelFormat</c> resolved through <see cref="ChannelFormat.FromSettings"/>.
/// </summary>
public sealed record RenderRequest(
    string SessionId,
    string StepId,
    string AgentId,
    string SystemMessage,
    string UserMessage,
    string ViewSummary,
    ChannelFormat Format,
    /// <summary>
    /// True for the shared scene render, false for a position render. The two output shapes end on different channel
    /// tags (the scene on its public tag, a position on its private tag), so the render client closes the right one.
    /// </summary>
    bool IsScene = false);

/// <summary>
/// B-170 SLICE-S2 section 3: one <c>DramaRender</c> call's outcome. The raw text is always the journaled response; a
/// render whose channels do not parse is the typed <see cref="ParseFailed"/> member so the caller can repair it
/// (ARCHITECTURE-V2 stage 6/7), and it still carries the journal-ready call record (I-04/I-08).
/// </summary>
public abstract record RenderCallResult(string RawText, DramaLlmCallRecord Call)
{
    /// <summary>The journal-ready call records of this attempt (exactly one: the client makes one call).</summary>
    public IReadOnlyList<DramaLlmCallRecord> Calls => new[] { Call };

    /// <summary>A parsed render: DATA-MODEL 8 <c>RenderRecord</c>.</summary>
    public sealed record Rendered(RenderRecord Record, string RawText, DramaLlmCallRecord Call)
        : RenderCallResult(RawText, Call);

    /// <summary>A channel-format failure the caller repairs (codes CH-001..CH-005, see <see cref="ChannelParser"/>).</summary>
    public sealed record ParseFailed(IReadOnlyList<ChannelParseError> Errors, string RawText, DramaLlmCallRecord Call)
        : RenderCallResult(RawText, Call);
}

/// <summary>
/// B-170 ARCHITECTURE-V2 section 19.1 / SLICE-S2 section 3: the <c>DramaRender</c> role client. It resolves the
/// <c>DramaRender</c> Model Manager row (a missing row is <c>DRAMA-CFG-003</c>), makes exactly one call with the
/// position's prompt, parses the channelled output with <see cref="ChannelParser"/>, and returns the journal-ready
/// <see cref="DramaLlmCallRecord"/>. It never repairs: the repair loop owns re-rendering and the
/// <c>VerifierPolicy.maxRepairs</c> limit (T-S2-37). Implemented by <c>DramaRenderClient</c> in Infrastructure.
/// </summary>
public interface IDramaRenderClient
{
    Task<RenderCallResult> RenderAsync(RenderRequest request, CancellationToken cancellationToken = default);
}
