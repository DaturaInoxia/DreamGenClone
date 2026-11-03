using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Application.RolePlay;

namespace DreamGenClone.Web.Application.Scenarios;

/// <summary>
/// The maintenance verbs for location nodes (B-168): <b>rename</b> (the node AND every scenario location that points
/// at it), <b>move</b> (reparent, with a cycle guard), and <b>delete</b>.
/// </summary>
/// <remarks>
/// Kept out of <see cref="ISceneAssetService"/> because a location's name is ALSO the prefix-match key the
/// moment-location resolver uses: a rename that stopped at the container would silently break resolution, so the
/// scenario locations that point at the node must move with it.
/// </remarks>
public interface ILocationMaintenanceService
{
    /// <summary>Renames the node, then renames every scenario location whose <c>LocationNodeId</c> is it.</summary>
    Task<SceneAsset> RenameAsync(string assetId, string newName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reparents a location node. A null/blank <paramref name="newParentId"/> makes it a root. Refuses a
    /// non-location parent and a move under the node's own descendant (which would create a cycle).
    /// </summary>
    Task<SceneAsset> MoveAsync(string assetId, string? newParentId, CancellationToken cancellationToken = default);

    Task DeleteAsync(string assetId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Moves a node up (<paramref name="direction"/> -1) or down (+1) among its siblings, persisting the whole sibling
    /// order so a mixed "null or index" state becomes explicit.
    /// </summary>
    Task ReorderAsync(string assetId, int direction, CancellationToken cancellationToken = default);

    /// <summary>
    /// Merges a duplicate node into a survivor: moves its images and children, repoints any scenario location that
    /// pointed at it, then deletes the now-empty source. Refuses a merge into the source's own descendant.
    /// </summary>
    Task<SceneAsset> MergeAsync(string sourceId, string targetId, CancellationToken cancellationToken = default);
}

/// <inheritdoc cref="ILocationMaintenanceService" />
public sealed class LocationMaintenanceService : ILocationMaintenanceService
{
    private readonly ISceneAssetService _assets;
    private readonly IScenarioService _scenarios;

    public LocationMaintenanceService(ISceneAssetService assets, IScenarioService scenarios)
    {
        _assets = assets;
        _scenarios = scenarios;
    }

    public async Task<SceneAsset> RenameAsync(
        string assetId,
        string newName,
        CancellationToken cancellationToken = default)
    {
        var renamed = await _assets.RenameAssetAsync(assetId, newName, cancellationToken);

        foreach (var scenario in await _scenarios.GetAllScenariosAsync())
        {
            var touched = false;
            foreach (var location in scenario.Locations)
            {
                if (!string.Equals(location.LocationNodeId, assetId, StringComparison.Ordinal))
                {
                    continue;
                }

                location.Name = renamed.Name;
                touched = true;
            }

            if (touched)
            {
                await _scenarios.SaveScenarioAsync(scenario);
            }
        }

        return renamed;
    }

    public async Task<SceneAsset> MoveAsync(
        string assetId,
        string? newParentId,
        CancellationToken cancellationToken = default)
    {
        var asset = await _assets.GetAssetAsync(assetId, cancellationToken)
            ?? throw new InvalidOperationException($"Location '{assetId}' was not found.");
        if (asset.Type != SceneAssetType.Location)
        {
            throw new InvalidOperationException($"Asset '{assetId}' is {asset.Type}, not a location.");
        }

        if (!string.IsNullOrWhiteSpace(newParentId))
        {
            if (string.Equals(newParentId, assetId, StringComparison.Ordinal))
            {
                throw new InvalidOperationException($"Location '{assetId}' cannot be its own parent.");
            }

            var parent = await _assets.GetAssetAsync(newParentId, cancellationToken)
                ?? throw new InvalidOperationException($"Parent location '{newParentId}' was not found.");
            if (parent.Type != SceneAssetType.Location)
            {
                throw new InvalidOperationException($"Asset '{newParentId}' is {parent.Type}, not a location.");
            }

            // Walk UP from the proposed parent: reaching the node being moved means it is a descendant, and the move
            // would orphan the subtree into a cycle.
            var cursor = parent;
            var guard = 0;
            while (cursor is not null && guard++ < 1000)
            {
                if (string.Equals(cursor.Id, assetId, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException(
                        $"'{asset.Name}' cannot be moved under its own descendant '{parent.Name}'.");
                }

                cursor = string.IsNullOrWhiteSpace(cursor.ParentAssetId)
                    ? null
                    : await _assets.GetAssetAsync(cursor.ParentAssetId, cancellationToken);
            }
        }

        return await _assets.UpdateLocationContainerAsync(
            assetId, asset.Name, description: null, newParentId, cancellationToken);
    }

    public Task DeleteAsync(string assetId, CancellationToken cancellationToken = default)
        => _assets.DeleteAssetAsync(assetId, cancellationToken);

    public async Task ReorderAsync(string assetId, int direction, CancellationToken cancellationToken = default)
    {
        if (direction == 0)
        {
            return;
        }

        var asset = await _assets.GetAssetAsync(assetId, cancellationToken)
            ?? throw new InvalidOperationException($"Asset '{assetId}' was not found.");

        // Siblings share a TYPE and a parent: locations nest by parent; library items (wardrobe, prop, style) are
        // grouped by type with no parent, so their manual order is within that type.
        var parentKey = asset.ParentAssetId ?? string.Empty;
        var siblings = (await _assets.ListAssetsAsync(cancellationToken))
            .Where(other => other.Type == asset.Type
                && string.Equals(other.ParentAssetId ?? string.Empty, parentKey, StringComparison.Ordinal))
            .OrderBy(other => other.SortOrder ?? int.MaxValue)
            .ThenBy(other => other.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var index = siblings.FindIndex(other => string.Equals(other.Id, assetId, StringComparison.Ordinal));
        var target = index + Math.Sign(direction);
        if (index < 0 || target < 0 || target >= siblings.Count)
        {
            return;
        }

        (siblings[index], siblings[target]) = (siblings[target], siblings[index]);

        for (var i = 0; i < siblings.Count; i++)
        {
            await _assets.SetSortOrderAsync(siblings[i].Id, i, cancellationToken);
        }
    }

    public async Task<SceneAsset> MergeAsync(
        string sourceId,
        string targetId,
        CancellationToken cancellationToken = default)
    {
        if (string.Equals(sourceId, targetId, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("A location cannot be merged into itself.");
        }

        var source = await _assets.GetAssetAsync(sourceId, cancellationToken)
            ?? throw new InvalidOperationException($"Location '{sourceId}' was not found.");
        var target = await _assets.GetAssetAsync(targetId, cancellationToken)
            ?? throw new InvalidOperationException($"Location '{targetId}' was not found.");
        if (source.Type != SceneAssetType.Location || target.Type != SceneAssetType.Location)
        {
            throw new InvalidOperationException("Only locations can be merged.");
        }

        if (await IsDescendantOrSelfAsync(targetId, sourceId, cancellationToken))
        {
            throw new InvalidOperationException(
                $"'{source.Name}' cannot be merged into its own descendant '{target.Name}'.");
        }

        // Images keep their identity, approval and version; only the owner changes.
        await _assets.ReassignImagesAsync(sourceId, targetId, cancellationToken);

        foreach (var child in (await _assets.ListAssetsAsync(cancellationToken))
            .Where(other => string.Equals(other.ParentAssetId, sourceId, StringComparison.Ordinal))
            .ToList())
        {
            await _assets.UpdateLocationContainerAsync(
                child.Id, child.Name, description: null, targetId, cancellationToken);
        }

        // A scenario location that pointed at the loser now points at the survivor, under the survivor's name.
        foreach (var scenario in await _scenarios.GetAllScenariosAsync())
        {
            var touched = false;
            foreach (var location in scenario.Locations)
            {
                if (!string.Equals(location.LocationNodeId, sourceId, StringComparison.Ordinal))
                {
                    continue;
                }

                location.LocationNodeId = targetId;
                location.Name = target.Name;
                touched = true;
            }

            if (touched)
            {
                await _scenarios.SaveScenarioAsync(scenario);
            }
        }

        await _assets.DeleteAssetAsync(sourceId, cancellationToken);
        return target;
    }

    private async Task<bool> IsDescendantOrSelfAsync(
        string candidateId,
        string ancestorId,
        CancellationToken cancellationToken)
    {
        var cursorId = candidateId;
        var guard = 0;
        while (!string.IsNullOrWhiteSpace(cursorId) && guard++ < 1000)
        {
            if (string.Equals(cursorId, ancestorId, StringComparison.Ordinal))
            {
                return true;
            }

            var cursor = await _assets.GetAssetAsync(cursorId, cancellationToken);
            cursorId = cursor?.ParentAssetId;
        }

        return false;
    }
}
