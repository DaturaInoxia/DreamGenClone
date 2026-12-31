using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-618 Phase 3a (2026-12-30): give the writer her reason in words. The reason pass (<c>ReasonEvaluation</c>) moves and
/// activates the <c>ReasonDefinition</c> tracks; this helper turns the active ones into a writer-facing motive line: the
/// authored catalogue Description plus a strength phrase from the same 34/67 bands <see cref="DimensionBandLexicon"/> and
/// <see cref="AffectMood"/> use. No digits. Only the agent's OWN tracks, only the agents the beat binds (the shape
/// <see cref="AffectMood.Notes"/> uses) — the beat never describes an off-page agent.
/// </summary>
public static class ReasonMood
{
    /// <summary>The motive is present but quiet (progress below the mid band).</summary>
    public const string QuietBand = "a quiet pull";

    /// <summary>The motive is a real pull (progress from the mid band).</summary>
    public const string RealBand = "a real pull";

    /// <summary>The motive is driving her (progress from the high band).</summary>
    public const string DrivingBand = "a driving need";

    /// <summary>
    /// One agent's own motive lines (description + strength phrase, one line per active reason with progress), without a
    /// name prefix — the position prompt's SELF is the character's own. Null when she has no active accruing reason.
    /// </summary>
    public static string? Note(
        DramaState state,
        string agentId,
        IReadOnlyList<ReasonDefinitionEntry>? definitions,
        IReadOnlyDictionary<string, string>? descriptions)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentException.ThrowIfNullOrWhiteSpace(agentId);
        if (definitions is null || definitions.Count == 0 || descriptions is null || descriptions.Count == 0)
        {
            return null;
        }

        var lines = new List<string>();
        foreach (var definition in definitions)
        {
            if (!state.Reasons.TryGetValue(agentId + "|" + definition.Id, out var track))
            {
                continue;
            }

            if (!track.Active || track.Progress <= 0m)
            {
                continue;
            }

            if (!descriptions.TryGetValue(definition.Id, out var description) || string.IsNullOrWhiteSpace(description))
            {
                continue;
            }

            lines.Add(description.Trim() + " (" + Band(track.Progress) + ")");
        }

        return lines.Count == 0 ? null : string.Join('\n', lines);
    }

    /// <summary>
    /// Each bound agent's motive lines, one NAMED line per reason (the display name prefixes every line, the D-137 rule
    /// for an attributed state line), keyed by agent id — the shape the scene prompt takes. Only the bound agents.
    /// </summary>
    public static IReadOnlyDictionary<string, string> Notes(
        DramaState state,
        IReadOnlyList<ReasonDefinitionEntry>? definitions,
        IReadOnlyDictionary<string, string>? descriptions,
        IEnumerable<string> boundAgentIds)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(boundAgentIds);

        var notes = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var agentId in boundAgentIds.Distinct(StringComparer.Ordinal))
        {
            var note = Note(state, agentId, definitions, descriptions);
            if (note is null)
            {
                continue;
            }

            var name = state.Agents.TryGetValue(agentId, out var agent) ? agent.DisplayName : agentId;
            notes[agentId] = string.Join(
                '\n',
                note.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => name + ": " + line.Trim()));
        }

        return notes;
    }

    /// <summary>The strength phrase for a motive's progress, using the shared 34/67 band boundaries.</summary>
    public static string Band(decimal progress) => progress >= DimensionBandLexicon.HighFloor
        ? DrivingBand
        : progress >= DimensionBandLexicon.MidFloor
            ? RealBand
            : QuietBand;
}
