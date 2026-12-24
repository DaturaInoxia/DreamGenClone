using System.Text.Json.Serialization;

namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>B-170 DATA-MODEL 3.2 <c>CharacterDefinition.identity</c>.</summary>
public sealed record CharacterIdentity(CharacterIdentitySource Source, string? Ref);

/// <summary>B-170 DATA-MODEL 3.2 <c>CharacterDefinition.presets</c>.</summary>
public sealed record CharacterPresets(PresetOptions Personality, PresetOptions SexualSelf, PresetOptions? Circumstance);

/// <summary>
/// The physical description a character carries, mirrored key-for-key from the scenario row's
/// <c>Scenarios.PayloadJson</c> → <c>Characters[].PhysicalAttributes</c>. Every field is nullable because "not authored"
/// is a real state: the scenario row writes an explicit <c>null</c> for a field nobody has decided, and this record keeps
/// that <c>null</c> instead of substituting a default. The four legacy measurement aliases are kept so the scenario
/// entry's own key set is not narrowed on the way into the catalog.
/// <para>
/// A character is a character: the session persona (<c>IsPersona</c>) carries exactly the same shape as every other
/// character. Nothing here is conditional on the persona flag.
/// </para>
/// </summary>
public sealed record CharacterPhysicalAttributes(
    string? Age,
    string? Height,
    string? Ethnicity,
    string? HairColour,
    string? HairStyle,
    string? EyeColour,
    string? SkinTone,
    string? SkinTexture,
    string? FaceShape,
    string? EyeShape,
    string? Eyebrows,
    string? NoseShape,
    string? LipsShape,
    string? Jawline,
    string? FacialHair,
    string? FacePiercings,
    string? BodyBuild,
    string? Silhouette,
    string? Adiposity,
    string? FatDistribution,
    string? MuscleMass,
    string? MuscleDefinition,
    string? BodyHair,
    string? BustSize,
    string? WaistSize,
    string? HipSize,
    string? ButtSize,
    string? ClothingStyle,
    string? DefaultClothing,
    string? DistinguishingMarks,
    string? Piercings,
    string? Tattoos,
    string? PubicHair,
    int? AttractivenessRating,
    string? Scent,
    string? SexualSkill,
    string? SexualDrive,
    string? SexualConfidence,
    string? OralSkill,
    string? EndowmentLength,
    string? EndowmentGirth,
    string? Stamina,
    string? Recovery,
    string? EjaculationIntensity,
    string? VaginalTightness,
    string? Sensitivity,
    string? Lubrication,
    string? OrgasmicCapacity,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? BustMeasurement,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? WaistMeasurement,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? HipMeasurement,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? FemaleGenitalia)
{
    /// <summary>
    /// Resolves the canonical <see cref="FemaleGenitalia"/> field or its legacy <see cref="VaginalTightness"/> schema
    /// alias from the scenario payload. Returns <see cref="FemaleGenitalia"/> when non-whitespace; otherwise returns
    /// <see cref="VaginalTightness"/>.
    /// </summary>
    public string? ResolvedFemaleGenitalia()
    {
        if (!string.IsNullOrWhiteSpace(FemaleGenitalia))
        {
            return FemaleGenitalia;
        }

        return VaginalTightness;
    }
}

/// <summary>
/// The five adaptive base stats a scenario row authors for a character (<c>Characters[].BaseStats</c>). The values are
/// nullable so an absent stat stays absent rather than becoming a silent zero.
/// </summary>
public sealed record CharacterBaseStats(
    int? Desire,
    int? Restraint,
    int? Dominance,
    int? Loyalty,
    int? SelfRespect);

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>CharacterDefinition</c>: a character across scenarios (identity reference, presets,
/// hard limits). <c>hardLimits</c> is explicit and <c>[]</c> is valid (GEN-006).
/// <para>
/// The scenario row also authors the descriptive material — <see cref="Description"/>, <see cref="PhysicalAttributes"/>
/// and <see cref="BaseStats"/> — and it is carried here unchanged. The three are null when the character has no matching
/// scenario entry (the generated background cast), which is a valid character: presence is data, not a requirement.
/// </para>
/// </summary>
public sealed record CharacterDefinition(
    CharacterIdentity Identity,
    CharacterPresets Presets,
    IReadOnlyList<DimensionRange>? Narrow,
    IReadOnlyList<string> HardLimits,
    IReadOnlyList<PropositionSeed> StatedFacts,
    string Voice,
    string? Description,
    CharacterPhysicalAttributes? PhysicalAttributes,
    CharacterBaseStats? BaseStats,
    /// <summary>
    /// D-437 (§0 ruling 2) / D-512 (2026-12-20) / D-525 (2026-12-21): the character's authored speech range — vocal
    /// presence V0-V5, explicitness X0-X3, the role-relative adoration band (the wife's cock-adoration ladder, the man's
    /// pussy-adoration ladder) and the other man's independent husband-reference band (None, Mention, Compare, Claim).
    /// Authored beside the voice line for EVERY cast member; the catalog validator requires it, so a missing profile is
    /// a named load failure, never an inferred default.
    /// </summary>
    SpeechProfile? SpeechProfile = null,
    /// <summary>
    /// D-437 (§0 ruling 11): optional weighted speech-profile options. When a character authors them, genesis draws one
    /// per session (the personality-preset rail), the review shows it, and the accepted seed pins it; the standing
    /// profile above then governs only characters that author no options. An empty list is treated as absent.
    /// </summary>
    IReadOnlyList<SpeechProfileOption>? SpeechOptions = null);
