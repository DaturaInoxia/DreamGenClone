using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Genesis;

/// <summary>
/// B-193 section 8.2 / ARCHITECTURE-V2 section 12.3: the selected preset lines a render prompt carries for one agent.
/// The genesis seed records which layer presets the session runs on; this maps that selection to the pinned preset's
/// id and authored description, so the SELF prompt and the prologue say who the character is - not only the sampled
/// numbers the preset produced and never the menu of presets the operator could have chosen.
/// </summary>
public static class GenesisPresetNotes
{
    /// <summary>
    /// One line per selected layer, keyed by agent id. A preset the pinned catalog does not carry is
    /// <c>DRAMA-CFG-001</c>: the selection is the session's configuration and a prompt that silently dropped it would
    /// describe a different character than the one the review screen accepted.
    /// </summary>
    public static IReadOnlyDictionary<string, IReadOnlyList<string>> Build(
        GenesisSeed seed,
        IReadOnlyDictionary<string, string> presetDescriptions)
    {
        ArgumentNullException.ThrowIfNull(seed);
        ArgumentNullException.ThrowIfNull(presetDescriptions);

        var notes = new SortedDictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        foreach (var agent in seed.Agents)
        {
            var lines = new List<string>(3)
            {
                Line("Personality", agent.PresetRefs.Personality, presetDescriptions),
                Line("Sexual self", agent.PresetRefs.SexualSelf, presetDescriptions),
            };

            if (agent.PresetRefs.Circumstance is { } circumstance)
            {
                lines.Add(Line("Circumstance", circumstance, presetDescriptions));
            }

            notes[agent.AgentId] = lines;
        }

        return notes;
    }

    private static string Line(string label, string presetId, IReadOnlyDictionary<string, string> presetDescriptions)
    {
        if (!presetDescriptions.TryGetValue(presetId, out var description))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"Required catalog entry is missing: Kind='{CatalogKinds.CharacterPreset}', EntryId='{presetId}'. The "
                + "SELF and prologue prompts state the genesis-selected preset and need its pinned description "
                + "(B-193 section 8.2).");
        }

        var text = description.Trim();
        return text.Length == 0
            ? label + " (" + presetId + ")"
            : label + " (" + presetId + "): " + text;
    }

    /// <summary>
    /// The authored DESCRIPTION inside one note line, or null when the note carries none (a preset with a blank
    /// description renders as <c>Label (id)</c>). It is the inverse of <see cref="Line"/>, kept here so the one format has
    /// one owner: F-003's operator ruling lets the SCENE render carry the genesis selection "only as authored voice, not
    /// numbers", i.e. the description without the preset id or the SELF-frame label.
    /// </summary>
    public static string? DescriptionOf(string noteLine)
    {
        ArgumentNullException.ThrowIfNull(noteLine);
        var marker = noteLine.IndexOf("): ", StringComparison.Ordinal);
        return marker < 0 ? null : noteLine[(marker + 3)..].Trim();
    }

    /// <summary>
    /// The structural layer label of one note line (<c>Personality</c>, <c>Sexual self</c>, <c>Circumstance</c>), never
    /// the mutable preset id. The scene prompt prints every selected layer's description under its layer label
    /// (D-496) so the writer sees the full cast voice, not only the personality.
    /// </summary>
    public static string? LabelOf(string noteLine)
    {
        ArgumentNullException.ThrowIfNull(noteLine);
        var marker = noteLine.IndexOf(" (", StringComparison.Ordinal);
        if (marker <= 0)
        {
            return null;
        }

        var label = noteLine[..marker].Trim();
        return label.Length == 0 ? null : label;
    }
}
