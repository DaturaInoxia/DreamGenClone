using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Domain.RolePlay;
using DreamGenClone.Web.Domain.Scenarios;

namespace DreamGenClone.Web.Application.RolePlay;

/// <summary>
/// The two identity/location lookups B-168 and B-169 must agree on. Extracted so the voyeur gate, the actor-vantage
/// resolver and the location-text resolver cannot drift into two different notions of "which character" or "which node"
/// (B-169 D4/Q17c, T5.2).
/// </summary>
public static class LocationActorContext
{
    /// <summary>
    /// The scenario character an actor name denotes. Exact name first, then the persona form <c>Name (Role)</c>; a
    /// name that is merely a PREFIX of another is never matched.
    /// </summary>
    public static Character? FindActor(Scenario? scenario, string? actorName)
    {
        if (scenario is null || string.IsNullOrWhiteSpace(actorName))
        {
            return null;
        }

        var exact = scenario.Characters.FirstOrDefault(character =>
            string.Equals(character.Name, actorName, StringComparison.OrdinalIgnoreCase));
        if (exact is not null)
        {
            return exact;
        }

        // The persona actor name is "Name (Role)"; match that too without matching a name that is merely a prefix.
        return scenario.Characters.FirstOrDefault(character =>
            !string.IsNullOrWhiteSpace(character.Name)
            && actorName.StartsWith(character.Name + " (", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// The location node the session currently resolves to: the moment→location match first, then the scenario's default
    /// starting location. Null when neither resolves (the caller then emits no location block).
    /// </summary>
    public static string? ResolveCurrentNodeId(Scenario? scenario, RolePlaySession session)
    {
        if (scenario is null)
        {
            return null;
        }

        var match = SceneMomentLocationResolver.Match(session.AdaptiveState.CurrentSceneLocation, scenario.Locations);
        var location = match.Location
            ?? scenario.Locations.FirstOrDefault(candidate =>
                string.Equals(candidate.Id, scenario.DefaultStartingLocationId, StringComparison.Ordinal));
        return string.IsNullOrWhiteSpace(location?.LocationNodeId) ? null : location!.LocationNodeId;
    }

    /// <summary>The current node id, resolved through the shared rules above.</summary>
    public static async Task<SceneAsset?> ResolveCurrentNodeAsync(
        Scenario? scenario,
        RolePlaySession session,
        ISceneAssetService assets,
        CancellationToken cancellationToken = default)
    {
        var nodeId = ResolveCurrentNodeId(scenario, session);
        return string.IsNullOrWhiteSpace(nodeId) ? null : await assets.GetAssetAsync(nodeId, cancellationToken);
    }
}
