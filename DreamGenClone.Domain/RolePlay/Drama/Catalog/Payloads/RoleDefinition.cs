namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>RoleDefinition</c>: a role, its agenda families, and role-wide dimension bounds the
/// presets must sit inside.
/// </summary>
public sealed record RoleDefinition(
    string RoleId,
    IReadOnlyList<string> AgendaTags,
    IReadOnlyList<string> TransgressionAgendaTags,
    IReadOnlyList<PresetLayer> PresetLayers,
    IReadOnlyList<DimensionRange> DimensionRanges);
