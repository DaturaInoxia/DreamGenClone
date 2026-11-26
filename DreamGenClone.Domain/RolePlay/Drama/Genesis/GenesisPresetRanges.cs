using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Domain.RolePlay.Drama.Genesis;

/// <summary>
/// B-193 section 2 / section 8.1 step 4: the effective range of one agent dimension after the agent's selected layer
/// presets are merged, plus the preset the winning range came from (so the seed's provenance names the value's source).
/// </summary>
public sealed record EffectivePresetRange(DimensionRange Range, string PresetId, PresetLayer Layer);

/// <summary>
/// B-193 section 2: the ONE rule that resolves an agent dimension declared by more than one of an agent's selected
/// presets. Each layer owns a category of value (personality owns the dispositions, sexual self owns libido and the
/// desire/fantasy pools), but generated content can still declare the same dimension twice - `sexself.exhibitionist`
/// declares `disposition.exhibitionism` and every `wife.*` personality preset declares it as well. The operator's
/// sexuality choice is the more specific statement about a sexual dimension, so the layer order is the precedence:
/// <c>Circumstance &gt; SexualSelf &gt; Personality</c> (the order <see cref="GenesisValidator"/> already reads, last
/// declaration wins). A duplicate inside ONE layer is still a content error (<c>GEN-007</c>): the presets of a layer are
/// one choice, not a merge.
/// <para>
/// Both the first draft (<see cref="GenesisDraftBuilder.SampleDimensions"/>) and the preset-change repair
/// (<see cref="GenesisProfileRederivation.RederiveAgent"/>) call this function, so the two can never disagree about which
/// range a dimension came from.
/// </para>
/// </summary>
public static class GenesisPresetRanges
{
    /// <summary>
    /// CUCKOLD COMPLETE validation (2026-11-23): validate an OPERATOR'S dimension pin against the CHOSEN presets' own
    /// ranges, before the draft edit is written, and name the range in the refusal.
    /// <para>
    /// <b>Why this exists.</b> A pin outside the selected preset's range is rejected at genesis accept time with
    /// <c>GEN-007</c>, after the draft edit, the re-derivation and (in the app) a model call — and the message named the
    /// range but not the preset the range came from, so a sweep that pinned a value for a <b>drawn</b> preset could fail
    /// hours later because the draw differed. Making the preset an operator choice (<c>--husband-personality</c>) and
    /// checking the pin against THAT preset's range turns the failure into a usage error before anything runs.
    /// </para>
    /// <para>
    /// The same <c>GEN-007</c> code is kept on purpose: the sweep's analyser and the operator already know it, and the
    /// condition is the same condition the genesis validator checks. Only the message and the moment change.
    /// </para>
    /// </summary>
    /// <param name="option">The operator option as written on the command line, e.g. <c>--husband-dimension</c>.</param>
    /// <param name="presetOption">The preset option the range comes from, e.g. <c>--husband-personality</c>.</param>
    /// <param name="roleLabel">Whose pin it is, e.g. <c>husband</c>.</param>
    /// <param name="path">The pinned dimension path.</param>
    /// <param name="value">The pinned value.</param>
    /// <param name="selections">The CHOSEN presets of that agent, in layer order (personality, sexualSelf, circumstance).</param>
    /// <returns>The effective range the pin was validated against.</returns>
    public static DimensionRange RequireOperatorPin(
        string option,
        string presetOption,
        string roleLabel,
        string path,
        decimal value,
        IReadOnlyList<(string PresetId, PresetLayer Layer, IReadOnlyList<DimensionRange> Ranges)> selections)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(option);
        ArgumentException.ThrowIfNullOrWhiteSpace(presetOption);
        ArgumentException.ThrowIfNullOrWhiteSpace(roleLabel);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(selections);

        var merged = Merge(selections);
        if (!merged.TryGetValue(path, out var effective))
        {
            throw new DramaConfigurationException(
                "GEN-007",
                $"{option} '{path}={value}': the {roleLabel}'s chosen presets "
                + $"({string.Join(", ", selections.Select(selection => selection.PresetId))}) declare no range for "
                + $"'{path}', so there is no range the pin can be valid in. Dimensions they declare: "
                + string.Join(", ", merged.Keys) + ".");
        }

        var range = effective.Range;
        if (value < range.Min || value > range.Max)
        {
            throw new DramaConfigurationException(
                "GEN-007",
                $"{option} '{path}={value}' is outside the {roleLabel}'s chosen preset range [{range.Min}, {range.Max}] for "
                + $"'{path}' (declared by '{effective.PresetId}', the {effective.Layer} layer). Genesis would reject the "
                + $"draft at accept with GEN-007. Pin a value inside [{range.Min}, {range.Max}], or choose a {presetOption} "
                + $"whose range covers {value}.");
        }

        return range;
    }

    /// <summary>B-193 section 2 layer order, lowest precedence first.</summary>
    public static int Precedence(PresetLayer layer) => layer switch
    {
        PresetLayer.Personality => 0,
        PresetLayer.SexualSelf => 1,
        PresetLayer.Circumstance => 2,
        _ => throw new DramaConfigurationException(
            "GEN-007",
            $"Preset layer '{layer}' does not declare agent dimension ranges; only Personality, SexualSelf and "
            + "Circumstance presets do."),
    };

    /// <summary>
    /// Merges the selected presets' ranges into one value per path. A later, higher-precedence layer replaces an earlier
    /// one; a duplicate inside the same layer is <c>GEN-007</c> naming both presets and the shared path.
    /// </summary>
    public static SortedDictionary<string, EffectivePresetRange> Merge(
        IReadOnlyList<(string PresetId, PresetLayer Layer, IReadOnlyList<DimensionRange> Ranges)> selections)
    {
        ArgumentNullException.ThrowIfNull(selections);

        var merged = new SortedDictionary<string, EffectivePresetRange>(StringComparer.Ordinal);
        var declaredByLayer = new SortedDictionary<string, (string PresetId, PresetLayer Layer)>(StringComparer.Ordinal);

        foreach (var selection in selections)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(selection.PresetId);
            ArgumentNullException.ThrowIfNull(selection.Ranges);

            var precedence = Precedence(selection.Layer);
            foreach (var range in selection.Ranges)
            {
                ArgumentNullException.ThrowIfNull(range);

                if (declaredByLayer.TryGetValue(range.Path, out var previous))
                {
                    if (previous.Layer == selection.Layer)
                    {
                        throw new DramaConfigurationException(
                            "GEN-007",
                            $"Presets '{previous.PresetId}' and '{selection.PresetId}' both declare '{range.Path}' in the "
                            + $"{selection.Layer} layer; one layer is one choice, so the value has two sources. Remove one "
                            + "of the ranges from the preset content.");
                    }

                    if (Precedence(previous.Layer) >= precedence)
                    {
                        // The earlier, higher-precedence layer keeps the value (the merge rule is order-independent).
                        continue;
                    }
                }

                merged[range.Path] = new EffectivePresetRange(range, selection.PresetId, selection.Layer);
                declaredByLayer[range.Path] = (selection.PresetId, selection.Layer);
            }
        }

        return merged;
    }
}
