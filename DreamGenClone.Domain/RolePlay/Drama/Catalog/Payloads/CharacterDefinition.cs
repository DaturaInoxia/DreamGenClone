namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>B-170 DATA-MODEL 3.2 <c>CharacterDefinition.identity</c>.</summary>
public sealed record CharacterIdentity(CharacterIdentitySource Source, string? Ref);

/// <summary>B-170 DATA-MODEL 3.2 <c>CharacterDefinition.presets</c>.</summary>
public sealed record CharacterPresets(PresetOptions Personality, PresetOptions SexualSelf, PresetOptions? Circumstance);

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>CharacterDefinition</c>: a character across scenarios (identity reference, presets,
/// hard limits). <c>hardLimits</c> is explicit and <c>[]</c> is valid (GEN-006).
/// </summary>
public sealed record CharacterDefinition(
    CharacterIdentity Identity,
    CharacterPresets Presets,
    IReadOnlyList<DimensionRange>? Narrow,
    IReadOnlyList<string> HardLimits,
    IReadOnlyList<PropositionSeed> StatedFacts,
    string Voice);
