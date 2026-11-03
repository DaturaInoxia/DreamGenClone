using DreamGenClone.Application.StoryAnalysis.Abstractions;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Prompts;
using DreamGenClone.Web.Domain.RolePlay;
using DreamGenClone.Web.Domain.Scenarios;

namespace DreamGenClone.Web.Application.RolePlay;

/// <summary>
/// Resolves the B-168 location text elements for one prompt's actor: the world's shared environment, the current
/// node's place, and the hidden-vantage text (only when the actor is on the voyeur path).
/// </summary>
public interface ILocationNodeTextResolver
{
    /// <summary>
    /// The texts for this actor, or null when no location node resolved — in which case the prompt keeps its previous
    /// output rather than losing the location block.
    /// </summary>
    Task<LocationPromptTexts?> ResolveAsync(
        Scenario? scenario,
        RolePlaySession session,
        string actorName,
        CancellationToken cancellationToken = default);
}

/// <inheritdoc cref="ILocationNodeTextResolver" />
public sealed class LocationNodeTextResolver : ILocationNodeTextResolver
{
    private readonly ISceneAssetService _assets;
    private readonly ICharacterProfileService _profiles;

    public LocationNodeTextResolver(ISceneAssetService assets, ICharacterProfileService profiles)
    {
        _assets = assets;
        _profiles = profiles;
    }

    public async Task<LocationPromptTexts?> ResolveAsync(
        Scenario? scenario,
        RolePlaySession session,
        string actorName,
        CancellationToken cancellationToken = default)
    {
        if (scenario is null)
        {
            return null;
        }

        var world = await ResolveWorldAsync(scenario, cancellationToken);
        var node = await LocationActorContext.ResolveCurrentNodeAsync(scenario, session, _assets, cancellationToken);
        var isVoyeur = await IsOnVoyeurPathAsync(scenario, actorName, cancellationToken);

        var texts = new LocationPromptTexts(
            LocationNodePromptComposer.WorldAmbient(world),
            LocationNodePromptComposer.NodePlace(node),
            LocationNodePromptComposer.VoyeurText(node, isVoyeur));

        return string.IsNullOrWhiteSpace(texts.WorldAmbient)
            && string.IsNullOrWhiteSpace(texts.NodePlace)
            && string.IsNullOrWhiteSpace(texts.VoyeurText)
                ? null
                : texts;
    }

    private async Task<SceneAsset?> ResolveWorldAsync(Scenario scenario, CancellationToken cancellationToken)
    {
        var worldId = scenario.Setting?.WorldLocation?.AssetContainerId;
        return string.IsNullOrWhiteSpace(worldId)
            ? null
            : await _assets.GetAssetAsync(worldId, cancellationToken);
    }

    private async Task<bool> IsOnVoyeurPathAsync(
        Scenario scenario,
        string actorName,
        CancellationToken cancellationToken)
    {
        var character = LocationActorContext.FindActor(scenario, actorName);
        var profileId = character?.DefaultEncounterProfileId;
        if (string.IsNullOrWhiteSpace(profileId))
        {
            // No encounter profile assigned to this character: not on the voyeur path. No guessing by role.
            return false;
        }

        var profile = await _profiles.GetAsync(profileId, cancellationToken);
        return LocationNodePromptComposer.IsVoyeurPath(profile);
    }
}
