using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.Templates;

namespace DreamGenClone.Domain.RolePlay.Drama.Catalog;

/// <summary>
/// The ONE descriptive-string → numeric-dimension mapping (FINISH-SYSTEM-DESIGN B.5, H.2.1). Ten scales, one table per
/// scale, rank-preserving numbers, and the blank rule. It exists once because a second copy is how the prompt and the
/// state start disagreeing: the string stays in the prompt verbatim, and every engine read goes through the number this
/// class produced at genesis.
/// <para>
/// The level strings are not retyped here: each scale pairs a <see cref="PhysicalAttributesCatalog"/> array with a values
/// array of the same length, and a length mismatch is refused at construction. Re-authoring the catalog therefore cannot
/// silently leave a level unmapped, and <see cref="Scale.Map"/> returns the scale's documented default for a level it
/// does not know (a blank attribute is "not decided", not "average").
/// </para>
/// <para>
/// <b>writableBy.</b> The ten body/technique scales are body properties, not moods: they are genesis-only
/// (FINISH-SYSTEM-DESIGN B.1), and a storylet that tried to move one is a content defect. This class is the only writer
/// outside that rule, and it writes only at genesis.
/// </para>
/// </summary>
public static class PhysicalAttributesMapping
{
    /// <summary>The value a blank or unknown level becomes (FINISH-SYSTEM-DESIGN B.5.7: "blank is not average", so the default is recorded).</summary>
    public const decimal BlankDefault = 50m;

    /// <summary>
    /// The `sex.vaginocervicalResponsiveness` default when nobody authors a preset range. 40, not 50, because the scale
    /// is asymmetric in the population: most women do not orgasm from penetration alone, so 50 would assert that half of
    /// all women are strongly depth-responsive (FINISH-SYSTEM-DESIGN H.2.2).
    /// </summary>
    public const decimal VaginocervicalResponsivenessDefault = 40m;

    /// <summary>One scale: the numeric dimension it projects, its authored levels, the rank-preserving numbers, and its blank default.</summary>
    public sealed record Scale(
        string Dimension,
        IReadOnlyList<string> Levels,
        IReadOnlyList<decimal> Values,
        decimal Default)
    {
        /// <summary>The value for an authored level, or <see cref="Default"/> when the level is blank or unknown.</summary>
        public (decimal Value, bool Mapped) Map(string? level)
        {
            if (!string.IsNullOrWhiteSpace(level))
            {
                var trimmed = level.Trim();
                for (var i = 0; i < Levels.Count; i++)
                {
                    if (string.Equals(Levels[i], trimmed, StringComparison.Ordinal)
                        || string.Equals(Levels[i], trimmed, StringComparison.OrdinalIgnoreCase))
                    {
                        return (Values[i], true);
                    }
                }
            }

            return (Default, false);
        }
    }

    private static Scale ScaleOf(string dimension, IReadOnlyList<string> levels, decimal[] values, decimal blankDefault)
    {
        if (levels.Count != values.Length)
        {
            throw new InvalidOperationException(
                $"PhysicalAttributesMapping scale '{dimension}' pairs {levels.Count} level(s) with {values.Length} value(s).");
        }

        return new Scale(dimension, levels, values, blankDefault);
    }

    // ── Stamina → agent.sex.stamina (7 levels; high = long time-to-climax) ──────────────────────────────────────
    public static readonly Scale Stamina = ScaleOf(
        "sex.stamina",
        PhysicalAttributesCatalog.StaminaOptions,
        [100m, 85m, 70m, 50m, 35m, 20m, 5m],
        BlankDefault);

    // ── Recovery → agent.sex.recovery (6 levels; high = fast recovery = short refractory) ───────────────────────
    public static readonly Scale Recovery = ScaleOf(
        "sex.recovery",
        PhysicalAttributesCatalog.RecoveryOptions,
        [100m, 85m, 70m, 50m, 25m, 5m],
        BlankDefault);

    // ── EjaculationIntensity → agent.sex.ejaculationIntensity (6 levels; high = copious) ───────────────────────
    public static readonly Scale EjaculationIntensity = ScaleOf(
        "sex.ejaculationIntensity",
        PhysicalAttributesCatalog.EjaculationIntensityOptions,
        [100m, 80m, 65m, 45m, 30m, 10m],
        BlankDefault);

    // ── Sensitivity → agent.sex.sensitivity (6 levels; high = exquisitely sensitive) ────────────────────────────
    public static readonly Scale Sensitivity = ScaleOf(
        "sex.sensitivity",
        PhysicalAttributesCatalog.SensitivityOptions,
        [100m, 85m, 65m, 50m, 30m, 10m],
        BlankDefault);

    // ── Lubrication → agent.sex.lubrication (6 levels; high = wet easily) ───────────────────────────────────────
    public static readonly Scale Lubrication = ScaleOf(
        "sex.lubrication",
        PhysicalAttributesCatalog.LubricationOptions,
        [100m, 85m, 70m, 50m, 30m, 10m],
        BlankDefault);

    // ── OrgasmicCapacity → agent.sex.orgasmicCapacity (7 levels; high = easily and repeatedly orgasmic) ─────────
    public static readonly Scale OrgasmicCapacity = ScaleOf(
        "sex.orgasmicCapacity",
        PhysicalAttributesCatalog.OrgasmicCapacityOptions,
        [100m, 85m, 70m, 50m, 30m, 15m, 5m],
        BlankDefault);

    // ── EndowmentLength → agent.sex.endowmentLength (8 levels) ─────────────────────────────────────────────────
    public static readonly Scale EndowmentLength = ScaleOf(
        "sex.endowmentLength",
        PhysicalAttributesCatalog.EndowmentLengths,
        [100m, 85m, 72m, 60m, 50m, 36m, 22m, 8m],
        BlankDefault);

    // ── EndowmentGirth → agent.sex.endowmentGirth (7 levels) ────────────────────────────────────────────────────
    public static readonly Scale EndowmentGirth = ScaleOf(
        "sex.endowmentGirth",
        PhysicalAttributesCatalog.EndowmentGirths,
        [100m, 88m, 76m, 64m, 50m, 32m, 14m],
        BlankDefault);

    // ── OralSkill → agent.sex.oralSkill (6 levels) ──────────────────────────────────────────────────────────────
    public static readonly Scale OralSkill = ScaleOf(
        "sex.oralSkill",
        PhysicalAttributesCatalog.OralSkillOptions,
        [100m, 85m, 68m, 50m, 30m, 12m],
        BlankDefault);

    // ── SexualConfidence → agent.sex.sexualConfidence (7 levels) ────────────────────────────────────────────────
    public static readonly Scale SexualConfidence = ScaleOf(
        "sex.sexualConfidence",
        PhysicalAttributesCatalog.SexualConfidenceOptions,
        [100m, 85m, 70m, 55m, 38m, 22m, 10m],
        BlankDefault);

    /// <summary>
    /// `sex.vaginocervicalResponsiveness` is **new authoring**, not a mapping: no descriptive field measures it, so it is a
    /// preset-range dimension with a documented default (FINISH-SYSTEM-DESIGN H.2.2). It is a scale here anyway, with no
    /// levels, so the projection can treat all eleven dimensions uniformly.
    /// </summary>
    public static readonly Scale VaginocervicalResponsiveness = ScaleOf(
        "sex.vaginocervicalResponsiveness",
        [],
        [],
        VaginocervicalResponsivenessDefault);

    /// <summary>The ten descriptive scales, in the order FINISH-SYSTEM-DESIGN lists them, plus the authored trait.</summary>
    public static readonly IReadOnlyList<Scale> All =
    [
        Stamina,
        Recovery,
        EjaculationIntensity,
        Sensitivity,
        Lubrication,
        OrgasmicCapacity,
        EndowmentLength,
        EndowmentGirth,
        OralSkill,
        SexualConfidence,
        VaginocervicalResponsiveness,
    ];

    /// <summary>The scale for a dimension path (relative to `agent.`, e.g. `sex.stamina`), or null when it has none.</summary>
    public static Scale? For(string dimension)
    {
        foreach (var scale in All)
        {
            if (string.Equals(scale.Dimension, dimension, StringComparison.Ordinal))
            {
                return scale;
            }
        }

        return null;
    }

    /// <summary>
    /// The level a character authored for a scale. This is the ONE place the payload's field names meet the scale names;
    /// a second copy of this switch is a second source of truth for what a character's body is.
    /// </summary>
    public static string? LevelOf(string dimension, CharacterPhysicalAttributes? attributes)
    {
        if (attributes is null)
        {
            return null;
        }

        return dimension switch
        {
            "sex.stamina" => attributes.Stamina,
            "sex.recovery" => attributes.Recovery,
            "sex.ejaculationIntensity" => attributes.EjaculationIntensity,
            "sex.sensitivity" => attributes.Sensitivity,
            "sex.lubrication" => attributes.Lubrication,
            "sex.orgasmicCapacity" => attributes.OrgasmicCapacity,
            "sex.endowmentLength" => attributes.EndowmentLength,
            "sex.endowmentGirth" => attributes.EndowmentGirth,
            "sex.oralSkill" => attributes.OralSkill,
            "sex.sexualConfidence" => attributes.SexualConfidence,
            // New authoring (H.2.2): no descriptive field, so the preset range is the only authored source and the
            // default is the only fallback.
            "sex.vaginocervicalResponsiveness" => null,
            _ => null,
        };
    }

    /// <summary>
    /// Projects one scale from a character's authored attributes. The second element is the provenance reference the
    /// genesis draft records: the authored attribute's field name (mapped) or `attribute-default` (blank/unknown), which is
    /// what makes "blank is not average" auditable (FINISH-SYSTEM-DESIGN B.5.7).
    /// </summary>
    public static (decimal Value, string ProvenanceRef) Project(string dimension, CharacterPhysicalAttributes? attributes)
    {
        var scale = For(dimension)
            ?? throw new ArgumentException($"'{dimension}' has no physical-attribute scale.", nameof(dimension));

        var level = LevelOf(dimension, attributes);
        var (value, mapped) = scale.Map(level);
        return mapped
            ? (value, "attribute:" + dimension)
            : (value, "attribute-default");
    }
}
