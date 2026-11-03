using DreamGenClone.Web.Domain.Scenarios;

namespace DreamGenClone.Web.Application.Scenarios;

/// <summary>
/// Owns the mapping between a scenario and the Asset Manager containers that represent it: the world/Setting's root
/// container and one container per <see cref="Scenario.Locations"/> entry, parented under it.
///
/// <para>
/// The scenario is the AUTHORITY for this tree. It creates the world container and every scenario-location container;
/// production only ever creates the spot container for a place the moment invented, underneath the container this
/// service established. That is what makes the provenance flow the same way every time instead of drifting into
/// ad-hoc containers that nothing can resolve.
/// </para>
///
/// <para>
/// Runs on scenario save. A blank world name is refused rather than defaulted: a container with an invented name
/// would be a container nobody asked for, and the mapping would be wrong from the first moment.
/// </para>
/// </summary>
public interface IScenarioLocationContainerService
{
    /// <summary>
    /// Ensures the world container and one container per scenario location exist, writing
    /// <see cref="WorldLocationSetting.AssetContainerId"/> and each container's scenario-location mapping back onto
    /// the scenario. Idempotent: an existing container is reused and only corrected when its name or parent drifted.
    /// </summary>
    Task<ScenarioContainerSyncResult> EnsureContainersAsync(
        Scenario scenario,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The container each scenario location currently resolves to, keyed by scenario location id. A location with no
    /// container yet is absent from the map.
    /// </summary>
    /// <remarks>
    /// The world container is deliberately NOT a key here: a dictionary cannot hold a null key, and the world already
    /// has a home on <see cref="WorldLocationSetting.AssetContainerId"/>. Resolution follows the same order as
    /// <see cref="EnsureContainersAsync"/> — the durable <see cref="Location.LocationNodeId"/> wins over the legacy
    /// scenario-location mapping.
    /// </remarks>
    Task<IReadOnlyDictionary<string, string>> ListMappedContainerIdsAsync(
        Scenario scenario,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Each scenario location's linked container, resolved by the durable node id (B-168) and carrying the
    /// container's display NAME, so a surface can show what the place is called instead of a raw id.
    /// </summary>
    Task<IReadOnlyList<ScenarioLocationContainerLink>> ListMappedContainersAsync(
        Scenario scenario,
        CancellationToken cancellationToken = default);
}

/// <summary>A scenario location's linked container, with the name to show and the id to navigate by.</summary>
public sealed record ScenarioLocationContainerLink(string LocationId, string ContainerId, string ContainerName);

/// <summary>What one <see cref="IScenarioLocationContainerService.EnsureContainersAsync"/> pass created or reused.</summary>
public sealed record ScenarioContainerSyncResult(
    string WorldContainerId,
    bool WorldContainerCreated,
    int LocationContainersCreated,
    int LocationContainersReused)
{
    public string Summary => WorldContainerCreated
        ? $"Created the world container and {LocationContainersCreated} location container(s)."
        : $"World container already mapped; created {LocationContainersCreated}, reused {LocationContainersReused}.";
}
