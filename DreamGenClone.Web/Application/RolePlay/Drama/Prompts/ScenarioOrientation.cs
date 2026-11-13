using System.Text;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Prompts;

/// <summary>
/// Renders the scenario's authored <see cref="ScenarioPremise.Goals"/> and <see cref="ScenarioPremise.Conflicts"/> as
/// ORIENTATION in a prompt's system section: what the story is reaching for and what pressure it is under. They are
/// disposition, never deliverables — the wording says so explicitly, they never enter the CONTRACT section, and they are
/// never must-include clauses (a verifier would otherwise grade good prose against them as commitments). A block whose
/// list is empty is omitted entirely, never emitted as an empty heading.
/// </summary>
internal static class ScenarioOrientation
{
    internal const string GoalsHeading =
        "What this evening is reaching for (how the moment should feel and be played, never an outcome to deliver or a "
        + "promise to fulfil):";

    internal const string ConflictsHeading =
        "Pressures in the situation (background pressure that colours behaviour, never an event to deliver):";

    /// <summary>
    /// Appends the authored orientation blocks, each separated by a blank line. Nothing is written when the list is
    /// null/empty or holds only blank entries.
    /// </summary>
    internal static void Append(StringBuilder text, ScenarioPremise premise)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(premise);

        AppendBlock(text, GoalsHeading, premise.Goals);
        AppendBlock(text, ConflictsHeading, premise.Conflicts);
    }

    private static void AppendBlock(StringBuilder text, string heading, IReadOnlyList<string>? lines)
    {
        if (lines is null || lines.Count == 0)
        {
            return;
        }

        var kept = new List<string>(lines.Count);
        foreach (var line in lines)
        {
            if (!string.IsNullOrWhiteSpace(line))
            {
                kept.Add(line.Trim());
            }
        }

        if (kept.Count == 0)
        {
            return;
        }

        text.AppendLine().AppendLine();
        text.AppendLine(heading);
        foreach (var line in kept)
        {
            text.Append("- ").AppendLine(line);
        }
    }
}
