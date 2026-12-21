namespace DreamGenClone.Domain.RolePlay.Drama.Rendering;

/// <summary>
/// B-170 DATA-MODEL section 8 <c>RenderRecord</c>: one position's accepted render — the agent, its three channels, and
/// the ids of the <c>DramaLlmCalls</c> that produced it (the first render plus every repair the orchestration journaled).
/// It is journaled inside <see cref="StepProse"/> as <c>DramaSteps.RendersJson</c>: the shared scene public (which every
/// engine position's record carries by design, ARCHITECTURE-V2 12.1a) is stored once at the payload's root, and the
/// position keeps its own covert, private, and call material. It is also projected to the reader transcript (DATA-MODEL
/// section 9.2).
/// </summary>
public sealed record RenderRecord(
    string AgentId,
    string Public,
    IReadOnlyList<CovertSegment> Covert,
    string Private,
    IReadOnlyList<string> CallIds)
{
    /// <summary>
    /// Builds the record of one accepted render from its parsed channels. <paramref name="callIds"/> must name at least
    /// one journaled call: a render with no journaled call cannot be replayed (ARCHITECTURE-V2 section 15).
    /// </summary>
    public static RenderRecord From(string agentId, ParsedChannels channels, IReadOnlyList<string> callIds)
    {
        ArgumentNullException.ThrowIfNull(channels);
        ArgumentNullException.ThrowIfNull(callIds);

        if (string.IsNullOrWhiteSpace(agentId))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "A RenderRecord requires the rendered agent id.");
        }

        if (callIds.Count == 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"The render of agent '{agentId}' has no journaled DramaRender call id; every render is journaled (I-04).");
        }

        return new RenderRecord(agentId, channels.Public, channels.Covert, channels.Private, callIds);
    }

    /// <summary>
    /// The public-only record of an operator-supplied position (ARCHITECTURE-V2 section 12.3: operator text is public
    /// by default). The operator's input is not an LLM call, so it carries <paramref name="callIds"/> supplied by the
    /// caller for the step's journal entry.
    /// </summary>
    public static RenderRecord OperatorText(string agentId, string text, IReadOnlyList<string> callIds)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(callIds);

        if (string.IsNullOrWhiteSpace(agentId))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "A RenderRecord requires the rendered agent id.");
        }

        return new RenderRecord(agentId, text.Trim(), [], string.Empty, callIds);
    }
}
