using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Domain.Scenarios;

namespace DreamGenClone.Web.Application.Scenarios;

/// <inheritdoc cref="IScenarioLocationContainerService" />
public sealed class ScenarioLocationContainerService : IScenarioLocationContainerService
{
    private readonly ISceneAssetService _assets;

    public ScenarioLocationContainerService(ISceneAssetService assets)
    {
        _assets = assets;
    }

    public async Task<ScenarioContainerSyncResult> EnsureContainersAsync(
        Scenario scenario,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scenario);
        if (string.IsNullOrWhiteSpace(scenario.Id))
            throw new InvalidOperationException("A scenario id is required before its location containers can be created.");
        if (scenario.Setting is null)
            throw new InvalidOperationException($"Scenario '{scenario.Id}' has no Setting, so it has no world to link a container to.");

        var world = scenario.Setting.WorldLocation ??= new WorldLocationSetting();
        if (string.IsNullOrWhiteSpace(world.Name))
        {
            throw new InvalidOperationException(
                $"Scenario '{scenario.Name ?? scenario.Id}' has no world container name. Name the world (Setting/World) " +
                "before saving: that container is the root every location container in this scenario hangs under, and " +
                "production resolves it to place a moment's location.");
        }

        var containers = (await _assets.ListAssetsAsync(cancellationToken))
            .Where(asset => asset.Type == SceneAssetType.Location)
            .ToList();

        var worldContainerCreated = false;
        var worldContainer = FindById(containers, world.AssetContainerId);
        if (worldContainer is null)
        {
            worldContainer = await _assets.CreateLocationContainerAsync(
                world.Name,
                WorldDescriptionOrDefault(world),
                scenarioId: null,
                scenarioLocationId: null,
                parentAssetId: null,
                cancellationToken);
            containers.Add(worldContainer);
            worldContainerCreated = true;
        }
        else if (!string.Equals(worldContainer.Name, world.Name.Trim(), StringComparison.Ordinal)
            || worldContainer.ParentAssetId is not null)
        {
            // A world container is a ROOT. Correcting the parent here is what keeps the tree well-formed when a
            // location was previously (mis)created as a world.
            worldContainer = await _assets.UpdateLocationContainerAsync(
                worldContainer.Id, world.Name, description: null, parentAssetId: null, cancellationToken);
        }

        world.AssetContainerId = worldContainer.Id;
        if (string.IsNullOrWhiteSpace(world.RenderingDescription))
        {
            world.RenderingDescription = worldContainer.Prompt;
        }

        // B-168: the world node owns the shared environment ("grass and trees"). Its kind and narrative are seeded
        // once and never re-stamped on later saves, so an operator's edit survives a scenario save.
        worldContainer = await EnsureNodeAsync(
            worldContainer,
            LocationNodeKind.World,
            seedNarrative: string.IsNullOrWhiteSpace(world.RenderingDescription) ? world.Name : world.RenderingDescription,
            cancellationToken);
        ReplaceInList(containers, worldContainer);

        var created = 0;
        var reused = 0;
        foreach (var location in scenario.Locations)
        {
            if (string.IsNullOrWhiteSpace(location.Id) || string.IsNullOrWhiteSpace(location.Name))
            {
                continue;
            }

            // B-168: a scenario location may already POINT AT a node (LocationNodeId). That is the durable relation;
            // the name is only the lookup key the moment resolver prefix-matches. Fall back to the scenario-location
            // mapping for a payload written before this existed.
            var mapped = FindById(containers, location.LocationNodeId)
                ?? containers.FirstOrDefault(asset =>
                    string.Equals(asset.ScenarioId, scenario.Id, StringComparison.Ordinal)
                    && string.Equals(asset.ScenarioLocationId, location.Id, StringComparison.Ordinal));

            if (mapped is null)
            {
                var seed = string.IsNullOrWhiteSpace(location.Description) ? location.Name : location.Description!;
                var child = await _assets.CreateLocationContainerAsync(
                    location.Name,
                    seed,
                    scenario.Id,
                    location.Id,
                    worldContainer.Id,
                    cancellationToken);
                child = await EnsureNodeAsync(child, LocationNodeKind.Location, seed, cancellationToken);
                containers.Add(child);
                location.LocationNodeId = child.Id;
                created++;
                continue;
            }

            reused++;
            location.LocationNodeId = mapped.Id;

            var corrected = mapped;
            if (!string.Equals(mapped.Name, location.Name.Trim(), StringComparison.Ordinal)
                || !string.Equals(mapped.ParentAssetId, worldContainer.Id, StringComparison.Ordinal))
            {
                corrected = await _assets.UpdateLocationContainerAsync(
                    mapped.Id, location.Name, description: null, parentAssetId: worldContainer.Id, cancellationToken);
            }

            // Seed the node's own narrative from the (legacy) inline description ONLY when it has none yet. After that
            // the node owns its text and the scenario's Description is the per-scenario override.
            corrected = await EnsureNodeAsync(
                corrected,
                LocationNodeKind.Location,
                seedNarrative: string.IsNullOrWhiteSpace(corrected.NarrativeDescription) ? location.Description : null,
                cancellationToken);
            ReplaceInList(containers, corrected);
        }

        return new ScenarioContainerSyncResult(worldContainer.Id, worldContainerCreated, created, reused);
    }

    /// <summary>
    /// Ensures a container carries its location-node kind, and (only when it has no narrative yet) the seed text.
    /// Never overwrites an existing narrative: the node owns its text once written.
    /// </summary>
    private async Task<SceneAsset> EnsureNodeAsync(
        SceneAsset node,
        LocationNodeKind kind,
        string? seedNarrative,
        CancellationToken cancellationToken)
    {
        var narrative = string.IsNullOrWhiteSpace(node.NarrativeDescription) ? seedNarrative : null;
        if (node.LocationNodeKind == kind && narrative is null)
        {
            return node;
        }

        return await _assets.SetLocationNodeAsync(
            node.Id,
            kind,
            narrative ?? node.NarrativeDescription,
            node.PathHints ?? LocationPathHint.None,
            cancellationToken);
    }

    private static void ReplaceInList(List<SceneAsset> containers, SceneAsset updated)
    {
        var index = containers.FindIndex(asset => string.Equals(asset.Id, updated.Id, StringComparison.Ordinal));
        if (index >= 0)
        {
            containers[index] = updated;
        }
    }

    public async Task<IReadOnlyDictionary<string, string>> ListMappedContainerIdsAsync(
        Scenario scenario,
        CancellationToken cancellationToken = default)
    {
        var links = await ListMappedContainersAsync(scenario, cancellationToken);
        return links.ToDictionary(link => link.LocationId, link => link.ContainerId, StringComparer.Ordinal);
    }

    public async Task<IReadOnlyList<ScenarioLocationContainerLink>> ListMappedContainersAsync(
        Scenario scenario,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scenario);

        var containers = (await _assets.ListAssetsAsync(cancellationToken))
            .Where(asset => asset.Type == SceneAssetType.Location)
            .ToList();

        var links = new List<ScenarioLocationContainerLink>();
        foreach (var location in scenario.Locations)
        {
            if (string.IsNullOrWhiteSpace(location.Id))
            {
                continue;
            }

            // Same resolution order as EnsureContainersAsync: the durable node id wins over the legacy
            // scenario-location mapping, so a location picked from the library still links after a reload.
            var match = FindById(containers, location.LocationNodeId)
                ?? containers.FirstOrDefault(asset =>
                    string.Equals(asset.ScenarioId, scenario.Id, StringComparison.Ordinal)
                    && string.Equals(asset.ScenarioLocationId, location.Id, StringComparison.Ordinal));
            if (match is not null)
            {
                links.Add(new ScenarioLocationContainerLink(location.Id, match.Id, match.Name));
            }
        }

        return links;
    }

    private static SceneAsset? FindById(IReadOnlyList<SceneAsset> containers, string? id)
        => string.IsNullOrWhiteSpace(id)
            ? null
            : containers.FirstOrDefault(asset => string.Equals(asset.Id, id, StringComparison.Ordinal));

    private static string WorldDescriptionOrDefault(WorldLocationSetting world)
        => string.IsNullOrWhiteSpace(world.RenderingDescription)
            ? world.Name!
            : world.RenderingDescription!;
}
