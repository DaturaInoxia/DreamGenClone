namespace DreamGenClone.Domain.RolePlay.Drama.Catalog;

/// <summary>
/// D-123 (2026-11-28): the per-character BODY, in words, for the prompt's <c>BODIES IN THIS SCENE</c> block. The source order
/// is the operator's: the profile's own string first; a numeric band label only when the profile is empty; and NOTHING when
/// both are absent - the block must never invent a body. The block never prints a number, because a number is a scale reading
/// and the writer is being asked for a body.
/// <para>
/// The profile strings come from the character's legacy template (<c>Templates.PayloadJson</c>), which is what
/// <see cref="Catalog.Payloads.CharacterDefinition"/>'s physical attributes mirror key-for-key. The band fallback reads the
/// seeded <c>sex.*</c> dimension and names the nearest authored level of the same scale, so the two paths can never disagree
/// about what "Long" means.
/// </para>
/// </summary>
public static class CharacterBodyProjection
{
    /// <summary>
    /// The body dimensions the block reports, in the order it prints them: the male lines, the shared ones, then the female
    /// ones. A character simply has the ones that apply, so both kinds share one list.
    /// </summary>
    public static readonly IReadOnlyList<(string Label, string Dimension)> Lines =
    [
        ("endowment length", "sex.endowmentLength"),
        ("girth", "sex.endowmentGirth"),
        ("stamina", "sex.stamina"),
        ("recovery", "sex.recovery"),
        ("ejaculation", "sex.ejaculationIntensity"),
        ("tightness", "sex.vaginalTightness"),
        ("lubrication", "sex.lubrication"),
        ("sensitivity", "sex.sensitivity"),
    ];

    /// <summary>
    /// One character's body line, or null when there is nothing to say. <paramref name="profileWords"/> are the profile's own
    /// strings keyed by dimension (its authored word, e.g. "Long"); <paramref name="bandValues"/> are the seeded numeric
    /// dimensions, used ONLY where the profile word is missing.
    /// </summary>
    public static string? Line(
        IReadOnlyDictionary<string, string?> profileWords,
        IReadOnlyDictionary<string, decimal>? bandValues)
    {
        ArgumentNullException.ThrowIfNull(profileWords);

        var parts = new List<string>();
        foreach (var (label, dimension) in Lines)
        {
            var word = Word(profileWords, bandValues, dimension);
            if (!string.IsNullOrWhiteSpace(word))
            {
                parts.Add(label + " " + word.Trim());
            }
        }

        return parts.Count == 0 ? null : string.Join(", ", parts);
    }

    /// <summary>
    /// The nearest authored level label for a seeded value: the band fallback. Null when the scale is unknown or the value
    /// sits outside every authored level's neighbourhood.
    /// </summary>
    public static string? BandWord(string dimension, decimal value)
    {
        var scale = PhysicalAttributesMapping.For(dimension);
        if (scale is null || scale.Levels.Count == 0)
        {
            return null;
        }

        var best = -1;
        var bestDistance = decimal.MaxValue;
        for (var i = 0; i < scale.Levels.Count; i++)
        {
            var distance = Math.Abs(scale.Values[i] - value);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = i;
            }
        }

        return best < 0 ? null : scale.Levels[best];
    }

    private static string? Word(
        IReadOnlyDictionary<string, string?> profileWords,
        IReadOnlyDictionary<string, decimal>? bandValues,
        string dimension)
    {
        if (profileWords.TryGetValue(dimension, out var profile) && !string.IsNullOrWhiteSpace(profile))
        {
            return profile;
        }

        return bandValues is not null && bandValues.TryGetValue(dimension, out var value)
            ? BandWord(dimension, value)
            : null;
    }
}
