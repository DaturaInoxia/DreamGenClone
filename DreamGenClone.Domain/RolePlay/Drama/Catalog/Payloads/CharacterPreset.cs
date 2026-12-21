namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>B-170 DATA-MODEL 3.2 <c>CharacterPreset.couple</c> (present when <c>layer = Marriage</c>).</summary>
public sealed record CouplePreset(
    IReadOnlyList<string> Types,
    Range Frequency,
    Range Variety,
    Range InitiativeBalance,
    IReadOnlyList<RoleRange> Satisfaction,
    IReadOnlyList<RoleRange> Love,
    IReadOnlyList<RoleRange> Commitment,
    IReadOnlyList<RoleRange> Resentment);

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>CharacterPreset</c>: a B-193 layer preset.
/// </summary>
public sealed record CharacterPreset(
    PresetLayer Layer,
    IReadOnlyList<string> Roles,
    IReadOnlyList<DimensionRange> Ranges,
    IReadOnlyList<string>? TraitTags,
    IReadOnlyList<string>? Attractions,
    PoolAndCount? Desires,
    PoolAndCount? Fantasies,
    IReadOnlyList<string>? SoftLimits,
    CouplePreset? Couple,
    string? Voice);
