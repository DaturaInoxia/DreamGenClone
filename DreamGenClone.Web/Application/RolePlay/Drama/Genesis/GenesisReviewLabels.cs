using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Genesis;

/// <summary>One sortable dimension the review screen labels: its registry label, help, and bounds.</summary>
public sealed record GenesisDimensionInfo(string Path, string Label, string Help, decimal? Min, decimal? Max);

/// <summary>
/// B-193 8.2 / EDITORS-S2 section 1: the labels the genesis review screen shows instead of raw ids. Every reference the
/// seed holds (role, character definition, preset, origin type, fact type, reason, dimension) resolves through the pinned
/// catalog scope; a missing entry is <c>DRAMA-CFG-001</c> naming the kind and id, never a substituted label.
/// </summary>
public sealed record GenesisReviewLabels(
    IReadOnlyDictionary<string, string> Roles,
    IReadOnlyDictionary<string, string> CharacterDefinitions,
    IReadOnlyDictionary<string, string> Presets,
    IReadOnlyDictionary<string, PresetLayer> PresetLayers,
    /// <summary>B-193 section 4.2-4.5: each preset's declared roles, normalised to engine role keys. Empty is universal.</summary>
    IReadOnlyDictionary<string, IReadOnlyList<string>> PresetRoles,
    IReadOnlyDictionary<string, string> OriginTypes,
    IReadOnlyDictionary<string, string> FactTypes,
    IReadOnlyDictionary<string, string> Reasons,
    IReadOnlyDictionary<string, GenesisDimensionInfo> Dimensions)
{
    /// <summary>
    /// The role's label. MULTIPLE OTHER MEN (2026-11-23): the pool slots (<c>other2</c>, <c>other3</c>) share the one
    /// <c>role.other-man</c> definition, so a seed whose cast role is a pool slot resolves through the base role.
    /// </summary>
    public string Role(string roleId)
    {
        if (Roles.TryGetValue(roleId, out var label))
        {
            return label;
        }

        if (DramaRoles.IsOtherMan(roleId) && Roles.TryGetValue(DramaRoles.Other, out var other))
        {
            return other;
        }

        return Require(Roles, CatalogKinds.RoleDefinition, roleId);
    }

    /// <summary>The character definition's label.</summary>
    public string CharacterDefinition(string definitionId)
        => Require(CharacterDefinitions, CatalogKinds.CharacterDefinition, definitionId);

    /// <summary>The preset's label.</summary>
    public string Preset(string presetId) => Require(Presets, CatalogKinds.CharacterPreset, presetId);

    /// <summary>The origin type's label.</summary>
    public string OriginType(string originTypeId) => Require(OriginTypes, CatalogKinds.OriginType, originTypeId);

    /// <summary>The fact type's label.</summary>
    public string FactType(string factTypeId) => Require(FactTypes, CatalogKinds.FactType, factTypeId);

    /// <summary>The reason's label.</summary>
    public string Reason(string reasonId) => Require(Reasons, CatalogKinds.ReasonDefinition, reasonId);

    /// <summary>The dimension's registry label (a path with no declaration is a configuration error).</summary>
    public GenesisDimensionInfo Dimension(string path)
    {
        if (Dimensions.TryGetValue(path, out var dimension))
        {
            return dimension;
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-001",
            $"Kind='{CatalogKinds.DimensionDefinition}', Field='{path}': the seed carries a dimension the catalog does not declare.");
    }

    /// <summary>
    /// The active presets of one layer the given role may choose, ordered by label. B-193 section 4.2-4.5 scopes every
    /// preset family to a role (`wife.*` is `role.wife`, `husband.*` is `role.husband`, and so on); a preset with no
    /// roles declared is universal onto every role. The agent's CURRENT selection is always kept, even when it belongs to
    /// another role, so an existing draft's value is visible in the picker instead of rendering an empty select.
    /// </summary>
    public IReadOnlyList<KeyValuePair<string, string>> PresetsForLayer(
        PresetLayer layer,
        string roleId,
        string? selectedPresetId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(roleId);

        var roleKey = DramaRoles.IsOtherMan(roleId) ? DramaRoles.Other : roleId;
        var result = new List<KeyValuePair<string, string>>();
        foreach (var pair in Presets)
        {
            if (!PresetLayers.TryGetValue(pair.Key, out var presetLayer) || presetLayer != layer)
            {
                continue;
            }

            if (!PresetRoles.TryGetValue(pair.Key, out var roles))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-001",
                    $"Kind='{CatalogKinds.CharacterPreset}', EntryId='{pair.Key}': the label projection has no role scope "
                    + "for this preset, so the review screen cannot filter it.");
            }

            if (roles.Count == 0
                || roles.Contains(roleKey, StringComparer.Ordinal)
                || string.Equals(pair.Key, selectedPresetId, StringComparison.Ordinal))
            {
                result.Add(pair);
            }
        }

        result.Sort((left, right) => string.CompareOrdinal(left.Value, right.Value));
        return result;
    }

    private static string Require(IReadOnlyDictionary<string, string> labels, string kind, string entryId)
    {
        if (labels.TryGetValue(entryId, out var label))
        {
            return label;
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-001",
            $"Kind='{kind}', EntryId='{entryId}': the catalog scope holds no entry for this id.");
    }
}

/// <summary>B-193 8.2: loads every label the genesis review screen needs, with the scenario scope overriding Global.</summary>
public static class GenesisReviewLabelsLoader
{
    public static async Task<GenesisReviewLabels> LoadAsync(
        IDramaCatalogStore store,
        string scenarioId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);

        var roleEntries = await LoadScopedAsync(store, CatalogKinds.RoleDefinition, scenarioId, cancellationToken);
        var roles = Titles(CatalogKinds.RoleDefinition, roleEntries);
        var roleKeys = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var entry in roleEntries.Values)
        {
            // A RoleDefinition is stored as `role.wife` but referenced as `wife`; preset.roles carry the stored id, the
            // agent's own Role is the engine key, so the filter must compare in the engine's key space.
            roleKeys[entry.EntryId] = Parse<RoleDefinition>(CatalogKinds.RoleDefinition, entry).RoleId;
        }

        var definitions = await LoadTitlesAsync(store, CatalogKinds.CharacterDefinition, scenarioId, cancellationToken);
        var presetEntries = await LoadScopedAsync(store, CatalogKinds.CharacterPreset, scenarioId, cancellationToken);
        var originTypes = await LoadTitlesAsync(store, CatalogKinds.OriginType, scenarioId, cancellationToken);
        var factTypes = await LoadTitlesAsync(store, CatalogKinds.FactType, scenarioId, cancellationToken);
        var reasons = await LoadTitlesAsync(store, CatalogKinds.ReasonDefinition, scenarioId, cancellationToken);
        var dimensionEntries = await LoadScopedAsync(store, CatalogKinds.DimensionDefinition, scenarioId, cancellationToken);

        var presets = new SortedDictionary<string, string>(StringComparer.Ordinal);
        var presetLayers = new SortedDictionary<string, PresetLayer>(StringComparer.Ordinal);
        var presetRoles = new SortedDictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        foreach (var entry in presetEntries.Values)
        {
            var payload = Parse<CharacterPreset>(CatalogKinds.CharacterPreset, entry);
            presets[entry.EntryId] = entry.Title;
            presetLayers[entry.EntryId] = payload.Layer;
            var resolvedRoles = new List<string>(payload.Roles.Count);
            foreach (var roleId in payload.Roles)
            {
                if (!roleKeys.TryGetValue(roleId, out var engineRole))
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-001",
                        $"Kind='{CatalogKinds.CharacterPreset}', EntryId='{entry.EntryId}', Field='roles': the catalog "
                        + $"holds no pinned '{CatalogKinds.RoleDefinition}' entry '{roleId}', so the preset's role scope "
                        + "cannot be resolved.");
                }

                resolvedRoles.Add(engineRole);
            }

            presetRoles[entry.EntryId] = resolvedRoles;
        }

        var dimensions = new SortedDictionary<string, GenesisDimensionInfo>(StringComparer.Ordinal);
        foreach (var entry in dimensionEntries.Values)
        {
            var payload = Parse<DimensionDefinition>(CatalogKinds.DimensionDefinition, entry);
            var info = new GenesisDimensionInfo(payload.Path, payload.Label, payload.Help, payload.Min, payload.Max);
            dimensions[payload.Path] = info;
            dimensions[EngineKey(CatalogKinds.DimensionDefinition, entry)] = info;
        }

        return new GenesisReviewLabels(
            roles,
            definitions,
            presets,
            presetLayers,
            presetRoles,
            originTypes,
            factTypes,
            reasons,
            dimensions);
    }

    /// <summary>
    /// The key a consumer that speaks engine ids must use for an entry, derived only through
    /// <see cref="DramaCatalogReference"/> so no lookup can invent its own identity.
    /// </summary>
    private static string EngineKey(string kind, DramaCatalogEntry entry)
    {
        return kind switch
        {
            CatalogKinds.RoleDefinition
                => DramaCatalogReference.KeyOf(kind, entry.EntryId, Parse<RoleDefinition>(kind, entry)),
            CatalogKinds.DimensionDefinition
                => DramaCatalogReference.KeyOf(kind, entry.EntryId, Parse<DimensionDefinition>(kind, entry)),
            _ => entry.EntryId,
        };
    }

    private static async Task<SortedDictionary<string, string>> LoadTitlesAsync(
        IDramaCatalogStore store,
        string kind,
        string scenarioId,
        CancellationToken cancellationToken)
    {
        var entries = await LoadScopedAsync(store, kind, scenarioId, cancellationToken);
        return Titles(kind, entries);
    }

    /// <summary>The entry-id and engine-key title projection for one already-loaded kind.</summary>
    private static SortedDictionary<string, string> Titles(
        string kind,
        IReadOnlyDictionary<string, DramaCatalogEntry> entries)
    {
        var titles = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var entry in entries.Values)
        {
            titles[entry.EntryId] = entry.Title;
            titles[EngineKey(kind, entry)] = entry.Title;
        }

        return titles;
    }

    private static async Task<SortedDictionary<string, DramaCatalogEntry>> LoadScopedAsync(
        IDramaCatalogStore store,
        string kind,
        string scenarioId,
        CancellationToken cancellationToken)
    {
        var result = new SortedDictionary<string, DramaCatalogEntry>(StringComparer.Ordinal);
        foreach (var entry in await store.QueryAsync(kind, "Global", DramaCatalogStatus.Active, cancellationToken))
        {
            result[entry.EntryId] = entry;
        }

        if (!string.IsNullOrWhiteSpace(scenarioId))
        {
            foreach (var entry in await store.QueryAsync(kind, "Scenario:" + scenarioId, DramaCatalogStatus.Active, cancellationToken))
            {
                result[entry.EntryId] = entry;
            }
        }

        return result;
    }

    private static T Parse<T>(string kind, DramaCatalogEntry entry)
        where T : class
    {
        var payload = PayloadSchemaValidator.Validate(kind, entry.EntryId, entry.PayloadJson);
        if (payload is T typed)
        {
            return typed;
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"Kind='{kind}', EntryId='{entry.EntryId}': payload is not a {typeof(T).Name}.");
    }
}
