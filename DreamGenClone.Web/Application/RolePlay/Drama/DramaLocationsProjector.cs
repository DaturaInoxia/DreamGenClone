using System.Text.Json;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Web.Domain.Scenarios;

namespace DreamGenClone.Web.Application.RolePlay.Drama;

/// <summary>
/// Builds a session's Drama locations from the live scenario-linked <see cref="SceneAsset"/> tree. This is the
/// bridge's only location reader: the active <see cref="ScenarioSetup"/> remains the authored source for cast,
/// opening, tendencies and drama-only places, while asset-backed locations come from the Asset Manager.
///
/// <para>
/// The projection is run once at session creation and the result is snapshotted on the session, so later asset
/// edits affect only the next session. Every required value is explicit or derived by a documented rule; a missing
/// asset node, blank prose or duplicate Drama id is a named <c>DRAMA-CFG-002</c> failure, never a silent omission.
/// </para>
/// </summary>
public static class DramaLocationsProjector
{
    /// <summary>The documented privacy default when the asset has no explicit Drama privacy.</summary>
    public static decimal PrivacyFromPathHints(LocationPathHint? hints)
    {
        if (hints is null)
        {
            return 50m;
        }

        var value = hints.Value;
        if ((value & LocationPathHint.FullySecludedPrivate) != 0) return 90m;
        if ((value & LocationPathHint.SafeSecure) != 0) return 75m;
        if ((value & LocationPathHint.CloseQuarters) != 0) return 65m;
        if ((value & LocationPathHint.AudibleNeighbours) != 0) return 50m;
        if ((value & LocationPathHint.OpenSightline) != 0) return 35m;
        if ((value & LocationPathHint.PublicRisk) != 0) return 25m;
        return 50m;
    }

    public static async Task<ScenarioSetup> ProjectAsync(
        Scenario scenario,
        ScenarioSetup baseSetup,
        ISceneAssetService assets,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(assets);
        var allAssets = await assets.ListAssetsAsync(cancellationToken);
        return Project(scenario, baseSetup, allAssets);
    }

    /// <summary>The projection over an already-loaded asset list (used by tests and diagnostic checks).</summary>
    public static ScenarioSetup Project(
        Scenario scenario,
        ScenarioSetup baseSetup,
        IReadOnlyList<SceneAsset> allAssets)
    {
        ArgumentNullException.ThrowIfNull(scenario);
        ArgumentNullException.ThrowIfNull(baseSetup);
        ArgumentNullException.ThrowIfNull(allAssets);

        var byId = allAssets
            .Where(asset => asset.Type == SceneAssetType.Location && !string.IsNullOrWhiteSpace(asset.Id))
            .GroupBy(asset => asset.Id, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);

        var linkedIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var location in scenario.Locations)
        {
            if (string.IsNullOrWhiteSpace(location.LocationNodeId))
            {
                continue;
            }

            if (!byId.TryGetValue(location.LocationNodeId, out var node))
            {
                throw ConfigError(
                    $"Scenario location '{location.Name ?? location.Id}' links node '{location.LocationNodeId}', "
                    + "which is not a location asset; the Drama projection cannot place it.");
            }

            linkedIds.Add(node.Id);
        }

        // Include every descendant of a linked node: sub-spaces are part of the scenario's place even though they are
        // not separately listed in Scenario.Locations.
        var children = allAssets
            .Where(asset => asset.Type == SceneAssetType.Location && !string.IsNullOrWhiteSpace(asset.ParentAssetId))
            .GroupBy(asset => asset.ParentAssetId!, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.ToList(), StringComparer.Ordinal);

        var queue = new Queue<string>(linkedIds);
        while (queue.Count > 0)
        {
            var parentId = queue.Dequeue();
            if (!children.TryGetValue(parentId, out var descendants))
            {
                continue;
            }

            foreach (var child in descendants)
            {
                if (linkedIds.Add(child.Id))
                {
                    queue.Enqueue(child.Id);
                }
            }
        }

        var projected = new List<LocationDefinition>();
        var idByNodeId = new Dictionary<string, string>(StringComparer.Ordinal);
        var nodes = linkedIds
            .Select(id => byId[id])
            .Where(node => node.DramaInclude)
            .OrderBy(node => node.SortOrder is int sort ? sort : int.MaxValue)
            .ThenBy(node => node.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
        var nameCounts = nodes
            .Select(node => node.Name.Trim())
            .GroupBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.OrdinalIgnoreCase);

        foreach (var node in nodes)
        {
            var id = string.IsNullOrWhiteSpace(node.DramaLocationId)
                ? Slug(node.Name, node.Id)
                : node.DramaLocationId.Trim();
            if (idByNodeId.Values.Contains(id, StringComparer.Ordinal))
            {
                throw ConfigError(
                    $"Drama location id '{id}' is used by more than one asset location; the ids must be unique.");
            }

            var description = node.NarrativeDescription?.Trim();
            if (string.IsNullOrWhiteSpace(description))
            {
                throw ConfigError(
                    $"Location asset '{node.Id}' ('{node.Name}') has no narrative description; Drama cannot render "
                    + "a place with no prose.");
            }

            var privacy = node.DramaPrivacy is int explicitPrivacy
                ? explicitPrivacy
                : PrivacyFromPathHints(node.PathHints);
            if (privacy < 0m || privacy > 100m)
            {
                throw ConfigError(
                    $"Location asset '{node.Id}' has Drama privacy {privacy}, outside the required 0..100.");
            }

            idByNodeId[node.Id] = id;
            projected.Add(new LocationDefinition(
                id,
                LabelFor(node, byId, nameCounts),
                node.ScenarioLocationId,
                privacy,
                [],
                description,
                string.IsNullOrWhiteSpace(node.VoyeurNarrativeDescription)
                    ? null
                    : node.VoyeurNarrativeDescription.Trim()));
        }

        // Explicit adjacency or the parent/children tree. The engine does not consume adjacency yet; carrying it keeps
        // the editor and future movement work aligned without making it a session requirement.
        for (var i = 0; i < projected.Count; i++)
        {
            var node = nodes[i];
            var explicitAdjacent = ParseAdjacent(node.DramaAdjacentJson);
            var adjacent = explicitAdjacent is not null
                ? explicitAdjacent
                : DeriveAdjacent(node, nodes, idByNodeId);
            projected[i] = projected[i] with { Adjacent = adjacent };
        }

        // Drama-only base locations are authored places with no asset row; keep them. Asset-backed base locations are
        // replaced by the projected list, so removing or editing an asset is reflected next session.
        foreach (var location in baseSetup.Locations.Where(location => location.IsDramaOnly))
        {
            if (projected.Any(item => string.Equals(item.Id, location.Id, StringComparison.Ordinal)))
            {
                throw ConfigError(
                    $"Drama-only location '{location.Id}' collides with an asset-backed Drama location of the same id.");
            }

            projected.Add(location);
        }

        if (projected.Count == 0)
        {
            throw ConfigError(
                "The scenario has no Drama locations. Link its places to Asset Manager location nodes (and give each "
                + "a narrative description) before creating a Drama session.");
        }

        var ids = projected.Select(location => location.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var presence in baseSetup.StartPresence)
        {
            if (!ids.Contains(presence.LocationId))
            {
                throw ConfigError(
                    $"Start presence for agent '{presence.AgentId}' names location '{presence.LocationId}', which "
                    + "the current scenario asset set does not contain. Update the Drama setup's start presence.");
            }
        }

        if (!string.IsNullOrWhiteSpace(baseSetup.OpeningLocationId)
            && !projected.Any(location =>
                string.Equals(location.LegacyLocationId, baseSetup.OpeningLocationId, StringComparison.Ordinal)))
        {
            throw ConfigError(
                $"The authored opening names legacy location '{baseSetup.OpeningLocationId}', and no projected "
                + "location maps onto it through its scenario location id.");
        }

        return baseSetup with { Locations = projected };
    }

    private static IReadOnlyList<string>? ParseAdjacent(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            var parsed = JsonSerializer.Deserialize<List<string>>(json);
            return parsed is null ? [] : parsed;
        }
        catch (JsonException exception)
        {
            throw ConfigError($"Drama adjacency JSON is unreadable: {exception.Message}");
        }
    }

    private static IReadOnlyList<string> DeriveAdjacent(
        SceneAsset node,
        IReadOnlyList<SceneAsset> nodes,
        IReadOnlyDictionary<string, string> idByNodeId)
    {
        var result = new List<string>();
        var nodeIds = nodes.Select(item => item.Id).ToHashSet(StringComparer.Ordinal);
        void Add(string? relatedId)
        {
            if (string.IsNullOrWhiteSpace(relatedId)
                || !nodeIds.Contains(relatedId)
                || !idByNodeId.TryGetValue(relatedId, out var dramaId)
                || result.Contains(dramaId, StringComparer.Ordinal))
            {
                return;
            }

            result.Add(dramaId);
        }

        if (node.ParentAssetId is not null)
        {
            Add(node.ParentAssetId);
        }

        foreach (var child in nodes.Where(item =>
                     string.Equals(item.ParentAssetId, node.Id, StringComparison.Ordinal)))
        {
            Add(child.Id);
        }

        return result;
    }

    /// <summary>
    /// A human label. Duplicate names get their parent place's name as a prefix ("Husband and Wife Trailer — Bathroom"),
    /// so the prompt and workspace never show two indistinguishable destinations.
    /// </summary>
    private static string LabelFor(
        SceneAsset node,
        IReadOnlyDictionary<string, SceneAsset> byId,
        IReadOnlyDictionary<string, int> nameCounts)
    {
        var name = string.IsNullOrWhiteSpace(node.Name) ? node.Id : node.Name.Trim();
        if (!nameCounts.TryGetValue(name, out var count) || count <= 1)
        {
            return name;
        }

        if (string.IsNullOrWhiteSpace(node.ParentAssetId)
            || !byId.TryGetValue(node.ParentAssetId, out var parent)
            || string.IsNullOrWhiteSpace(parent.Name))
        {
            return name;
        }

        return $"{parent.Name.Trim()} — {name}";
    }

    /// <summary>
    /// A deterministic Drama id derived from a node name. Only used when the asset author left `DramaLocationId`
    /// blank; a collision is refused by the caller rather than silently suffixed.
    /// </summary>
    public static string Slug(string? name, string fallbackId)
    {
        var source = string.IsNullOrWhiteSpace(name) ? fallbackId : name;
        var builder = new System.Text.StringBuilder(source.Length);
        var separator = false;
        foreach (var character in source.ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(character))
            {
                builder.Append(character);
                separator = false;
            }
            else if (builder.Length > 0 && !separator)
            {
                builder.Append('-');
                separator = true;
            }
        }

        var slug = builder.ToString().Trim('-');
        return slug.Length == 0 ? fallbackId : slug;
    }

    private static DramaConfigurationException ConfigError(string message)
        => new("DRAMA-CFG-002", message);
}
