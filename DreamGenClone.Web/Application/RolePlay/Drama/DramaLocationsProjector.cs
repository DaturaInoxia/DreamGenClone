using System.Text.Json;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.World;
using DreamGenClone.Web.Domain.Scenarios;

namespace DreamGenClone.Web.Application.RolePlay.Drama;

/// <summary>
/// Builds a session's Drama locations from the live scenario-linked <see cref="SceneAsset"/> tree. This is the
/// bridge's only location reader, and - since operator ruling B (2026-11-30) - the asset row is the SINGLE AUTHOR of
/// a Drama place: prose, voyeur prose, privacy, adjacency, the six place affordances and the owner role all come
/// from the Asset Manager node. The active <see cref="ScenarioSetup"/> remains the authored source for cast,
/// opening, tendencies and drama-only places (which have no asset row); it no longer co-authors asset-backed places.
///
/// <para>
/// The projection is run once at session creation and the result is snapshotted on the session, so later asset
/// edits affect only the next session. Every required value is explicit or derived by a documented rule; a missing
/// asset node, blank prose, a missing place affordance or duplicate Drama id is a named <c>DRAMA-CFG-002</c>
/// failure, never a silent omission.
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

        var collected = CollectScenarioNodes(scenario, allAssets);
        var byId = collected.ById;
        var nodes = collected.Nodes;
        var nameCounts = collected.NameCounts;

        var projected = new List<LocationDefinition>();
        var idByNodeId = new Dictionary<string, string>(StringComparer.Ordinal);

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
            // OPERATOR RULING B (2026-11-30): the Asset Manager row is the SINGLE AUTHOR of a Drama place. The six
            // affordances and the owner role are read from the asset node exactly like the prose, the privacy and the
            // adjacency; the authored ScenarioSetup no longer co-authors a place (its locations[] keeps only
            // drama-only places, which have no asset row). Sub-rooms (descendants of a linked node) project exactly
            // like directly linked places and carry the same required fields: authoring the place once in Location
            // Studio is the only step - no scenario-list or pack change is needed. A place that is missing an
            // affordance fails the projection by name; a defaulted affordance is a place the brief silently
            // mis-reads, so there is no default.
            var place = new LocationDefinition(
                id,
                LabelFor(node, byId, nameCounts),
                node.ScenarioLocationId,
                privacy,
                [],
                description,
                string.IsNullOrWhiteSpace(node.VoyeurNarrativeDescription)
                    ? null
                    : node.VoyeurNarrativeDescription.Trim(),
                Surfaces: ParseDramaList(node.DramaSurfacesJson, node, id, "surfaces"),
                UndressLimit: node.DramaUndressLimit,
                Facilities: ParseDramaList(node.DramaFacilitiesJson, node, id, "facilities"),
                Sound: node.DramaSound,
                WalkIn: node.DramaWalkIn,
                Opportunity: node.DramaOpportunity,
                // 2026-11-21: whose room the place is. Authored on the asset row like the six affordances (operator
                // ruling B): the resolved setup snapshot carries it, and the escalation's suitability ranking never
                // silently falls back to privacy for an unowned place.
                OwnerRole: node.DramaOwnerRole,
                // D-135 (2026-12-03): the garment hints the place calls for. Authored on the asset row like the
                // affordances; absent means the place has no expectation (documented absence Ã¢â‚¬â€ it ranks nothing and
                // never triggers a re-dress).
                GarmentHints: ParseGarmentHints(node.DramaGarmentHints, node, id),
                // D-239 (2026-12-08): the room graph Ã¢â‚¬â€ what the furniture hides, who sees from where. Authored on the
                // asset row like the affordances; a place authors all three parts or none (the validator names a partial
                // graph, and an empty list is a real authored value: a corridor has no cover zone).
                CoverZones: ParseRoomGraphPart<CoverZone>(node.DramaCoverJson, node, id, "cover zones"),
                Vantages: ParseRoomGraphPart<Vantage>(node.DramaVantagesJson, node, id, "vantages"),
                Sightlines: ParseRoomGraphPart<Sightline>(node.DramaSightlinesJson, node, id, "sightlines"),
                // D-263 (2026-12-08): the cost of the pair being found here. Authored on the asset row; REQUIRED for a
                // private-enough place (a place the private relocation can actually choose), absent on a public one.
                EncounterRisk: node.DramaEncounterRisk,
                RiskNote: string.IsNullOrWhiteSpace(node.DramaRiskNote) ? null : node.DramaRiskNote.Trim());

            // THE ONE affordance rule set (shared with the pack validator,
            // PayloadSchemaValidator.ValidatePlaceAffordanceSet): presence and vocabulary are checked once, and the
            // diagnostic names the asset node and the place id it projects to.
            PayloadSchemaValidator.ValidatePlaceAffordanceSet(
                $"Drama place '{id}' (location asset '{node.Id}', '{node.Name.Trim()}')",
                place,
                (field, reason) => ConfigError(
                    $"Location asset '{node.Id}' ('{node.Name.Trim()}') projects Drama place '{id}': {field} {reason}"));

            // D-263 (2026-12-08): the encounter risk is a REQUIRED authored value for a private-enough place - the
            // private relocation can choose it, and a missing risk would silently rank it as harmless. A public place
            // (below the private edge) cannot be a private-relocation destination and may omit it.
            if (place.Privacy >= LocationMap.PrivateEnoughPrivacy && place.EncounterRisk is null)
            {
                throw ConfigError(
                    $"Location asset '{node.Id}' ('{node.Name.Trim()}') projects Drama place '{id}' with privacy "
                    + $"{place.Privacy}: encounterRisk is required for a private place (0..100; 0 = explainable, "
                    + "100 = unexplainable). The private relocation cannot rank a place that does not say what being "
                    + "caught there would cost.");
            }

            if (place.EncounterRisk is < 0m or > 100m)
            {
                throw ConfigError(
                    $"Location asset '{node.Id}' ('{node.Name.Trim()}') projects Drama place '{id}' with encounterRisk "
                    + $"{place.EncounterRisk}, outside the required 0..100.");
            }

            projected.Add(place);
        }

        // Explicit adjacency or the parent/children tree. The engine does not consume adjacency yet; carrying it keeps
        // the editor and future movement work aligned without making it a session requirement.
        for (var i = 0; i < projected.Count; i++)
        {
            var projectedId = projected[i].Id;
            SceneAsset? node = null;
            foreach (var candidate in nodes)
            {
                if (idByNodeId.TryGetValue(candidate.Id, out var mapped)
                    && string.Equals(mapped, projectedId, StringComparison.Ordinal))
                {
                    node = candidate;
                    break;
                }
            }

            if (node is null)
            {
                continue;
            }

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

        // OPERATOR RULING B (2026-11-30): the schedule's place check lives here now. The pack's locations[] no longer
        // carries the asset-backed places a schedule names (the asset tree owns them), so the pack validator cannot
        // see the place set; the projection builds it from the linked assets and fails an arena that names a place the
        // scenario does not have by name - a schedule that cannot happen is a load failure, not a silent dead entry.
        if (baseSetup.Activities is not null)
        {
            for (var i = 0; i < baseSetup.Activities.Count; i++)
            {
                var arena = baseSetup.Activities[i];
                if (ids.Contains(arena.LocationId))
                {
                    continue;
                }

                throw ConfigError(
                    $"The scenario's activity '{arena.Id}' (activities[{i}]) names Drama place '{arena.LocationId}', "
                    + "which the current scenario asset set does not contain. Link the place's location asset to the "
                    + "scenario, or correct the schedule.");
            }
        }

        if (!string.IsNullOrWhiteSpace(baseSetup.OpeningLocationId)
            && !projected.Any(location =>
                string.Equals(location.Id, baseSetup.OpeningLocationId, StringComparison.Ordinal)
                || string.Equals(location.LegacyLocationId, baseSetup.OpeningLocationId, StringComparison.Ordinal)))
        {
            throw ConfigError(
                $"The authored opening names location '{baseSetup.OpeningLocationId}', and no projected location has "
                + "that Drama place id or maps onto it through its scenario location id.");
        }

        return baseSetup with { Locations = projected };
    }

    /// <summary>
    /// Parses a Drama list column (surfaces, facilities) from a location asset. Null or blank stays null - "not
    /// authored" - and the shared affordance rule set fails the place by name; an authored empty list is a real value
    /// (a corridor offers nothing). Unreadable JSON is a named failure, never an ignored column.
    /// </summary>
    /// <summary>
    /// D-135 (2026-12-03): the authored garment hints of a place ("Swimwear" or "Swimwear, Revealing"). An unreadable or
    /// out-of-vocabulary value is a named projection failure, never a silent absence Ã¢â‚¬â€ a typo must not quietly switch the
    /// hint ranking and the arrival re-dress off.
    /// </summary>
    private static WardrobeGarmentHint? ParseGarmentHints(string? hints, SceneAsset node, string id)
    {
        if (string.IsNullOrWhiteSpace(hints))
        {
            return null;
        }

        var mask = WardrobeGarmentHint.None;
        foreach (var part in hints.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!Enum.TryParse<WardrobeGarmentHint>(part, ignoreCase: true, out var parsed)
                || !Enum.IsDefined(parsed))
            {
                throw ConfigError(
                    $"Location asset '{node.Id}' ('{node.Name.Trim()}') authors Drama garment hints for place '{id}' as "
                    + $"'{part}', which is not one of: {string.Join(", ", Enum.GetNames<WardrobeGarmentHint>())}.");
            }

            mask |= parsed;
        }

        return WardrobeGarmentHintCatalog.Validate(mask);
    }

    private static IReadOnlyList<string>? ParseDramaList(string? json, SceneAsset node, string id, string field)
    {        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<List<string>>(json);
        }
        catch (JsonException exception)
        {
            throw ConfigError(
                $"Location asset '{node.Id}' ('{node.Name.Trim()}') authors Drama {field} for place '{id}' as JSON the "
                + $"projection cannot read: {exception.Message}");
        }
    }

    /// <summary>
    /// D-239: parses one room-graph part (cover zones / vantages / sightlines) from the asset row. Null or blank stays
    /// null Ã¢â‚¬â€ "not authored" Ã¢â‚¬â€ and the shared validator refuses a partial graph. An authored empty array is a real
    /// value (a corridor has no cover zone). Unreadable JSON is a named projection failure, never an ignored column.
    /// </summary>
    private static IReadOnlyList<T>? ParseRoomGraphPart<T>(string? json, SceneAsset node, string id, string field)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<List<T>>(json, RoomGraphJsonOptions);
        }
        catch (JsonException exception)
        {
            throw ConfigError(
                $"Location asset '{node.Id}' ('{node.Name.Trim()}') authors Drama {field} for place '{id}' as JSON the "
                + $"projection cannot read: {exception.Message}");
        }
    }

    private static readonly JsonSerializerOptions RoomGraphJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private static IReadOnlyList<string>? ParseAdjacent(string? json)    {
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
    /// A human label. Duplicate names get their parent place's name as a prefix ("Husband and Wife Trailer Ã¢â‚¬â€ Bathroom"),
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

        return $"{parent.Name.Trim()} Ã¢â‚¬â€ {name}";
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

    /// <summary>
    /// One place a scenario offers, as the editors list it: the Drama place id (what every other setup field uses), the
    /// label to show, and the legacy scenario location id when the asset maps onto one. <see cref="LegacyLocationId"/> is
    /// null for a place with no legacy row Ã¢â‚¬â€ a sub-room, or a place linked after the Asset Manager became the author.
    /// </summary>
    public sealed record DramaPlaceOption(string Id, string Label, string? LegacyLocationId);

    /// <summary>
    /// The scenario's places for an editor picker, WITHOUT the projection's content checks. An authoring form must list
    /// the places it has while it is still being written: a place with no narrative description yet, or a start presence
    /// that names a place the current asset set lost, has to stay visible and editable instead of failing the form. The
    /// inclusion rule Ã¢â‚¬â€ linked nodes plus every descendant, <c>DramaInclude</c> only, authored sort order, the same ids
    /// and labels Ã¢â‚¬â€ is the SAME rule <see cref="Project"/> applies, because both read <see cref="CollectScenarioNodes"/>.
    /// </summary>
    public static IReadOnlyList<DramaPlaceOption> ListPlaces(Scenario scenario, IReadOnlyList<SceneAsset> allAssets)
    {
        ArgumentNullException.ThrowIfNull(scenario);
        ArgumentNullException.ThrowIfNull(allAssets);

        var collected = CollectScenarioNodes(scenario, allAssets);
        var places = new List<DramaPlaceOption>(collected.Nodes.Count);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var node in collected.Nodes)
        {
            var id = string.IsNullOrWhiteSpace(node.DramaLocationId)
                ? Slug(node.Name, node.Id)
                : node.DramaLocationId.Trim();
            if (!seen.Add(id))
            {
                throw ConfigError(
                    $"Drama location id '{id}' is used by more than one asset location; the ids must be unique.");
            }

            places.Add(new DramaPlaceOption(
                id,
                LabelFor(node, collected.ById, collected.NameCounts),
                string.IsNullOrWhiteSpace(node.ScenarioLocationId) ? null : node.ScenarioLocationId));
        }

        return places;
    }

    /// <summary>
    /// The scenario's location asset nodes: every node the scenario links plus every descendant, <c>DramaInclude</c>
    /// only, in the authored sort order. One implementation shared by the session projection and the editors' place
    /// list, so a picker can never offer a place the projection would not create.
    /// </summary>
    private static CollectedScenarioNodes CollectScenarioNodes(Scenario scenario, IReadOnlyList<SceneAsset> allAssets)
    {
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

        return new CollectedScenarioNodes(nodes, byId, nameCounts);
    }

    private sealed record CollectedScenarioNodes(
        List<SceneAsset> Nodes,
        Dictionary<string, SceneAsset> ById,
        Dictionary<string, int> NameCounts);

    private static DramaConfigurationException ConfigError(string message)
        => new("DRAMA-CFG-002", message);
}
