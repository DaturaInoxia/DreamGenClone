using System.Text;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;

namespace DreamGenClone.Domain.RolePlay.Drama.Verification;

/// <summary>
/// ARCHITECTURE-V2 section 13 "Repair: re-render the failing position with the violation feedback" and T-S2-37: builds
/// the repair user message for one position. The message quotes the original prompt, every violation with its evidence,
/// and the channel format the re-render must keep; it never restates or changes the decided outcome (I-06: the prose
/// model never decides a load-bearing outcome). The wording follows the V1 repair instruction
/// (<c>tools/drama-v1/prompts/repair.md</c>), which the renderer model was validated against.
/// </summary>
public static class VerifierFeedback
{
    /// <summary>Builds the repair user message for one position from its original user message.</summary>
    public static string BuildRepairMessage(
        string userMessage,
        ChannelFormat format,
        IReadOnlyList<VerificationViolation> violations)
    {
        ArgumentNullException.ThrowIfNull(userMessage);
        ArgumentNullException.ThrowIfNull(format);
        ArgumentNullException.ThrowIfNull(violations);

        if (violations.Count == 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "A repair message needs at least one violation; there is nothing to repair.");
        }

        var text = new StringBuilder(userMessage.Length + 256);
        text.AppendLine(userMessage);
        text.AppendLine();
        text.AppendLine("The previous render violated these checks:");
        foreach (var violation in violations)
        {
            text.Append("- [").Append(violation.AgentId).Append(" / ")
                .Append(VerificationClasses.Name(violation.Class)).Append("] ")
                .AppendLine(violation.Evidence);
        }

        text.AppendLine();
        text.Append("Render the position again, in the SAME channel format (<")
            .Append(format.PublicTag).Append('>').Append('…').Append("</").Append(format.PublicTag)
            .Append(">, <")
            .Append(format.CovertTag).Append(" id=\"…\">…</").Append(format.CovertTag)
            .Append(">, <")
            .Append(format.PrivateTag).Append('>').Append('…').Append("</").Append(format.PrivateTag)
            .Append(">), fixing every listed violation.");
        text.AppendLine(
            "Do not change the decided outcome, the contract, or anything the violations do not mention. "
            + "Output only the tagged channels.");

        return text.ToString();
    }
}
