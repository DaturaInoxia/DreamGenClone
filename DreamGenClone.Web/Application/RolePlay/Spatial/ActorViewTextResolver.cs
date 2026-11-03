using DreamGenClone.Infrastructure.Configuration;
using DreamGenClone.Infrastructure.RolePlay.Spatial;
using DreamGenClone.Web.Domain.RolePlay;
using DreamGenClone.Web.Domain.Scenarios;
using Microsoft.Extensions.Options;

namespace DreamGenClone.Web.Application.RolePlay.Spatial;

/// <summary>The `View:` text for one prompt's actor, or null when the actor holds no applicable vantage.</summary>
public sealed record ActorViewTexts(string ViewContext, string VantageName);

/// <summary>
/// Resolves an actor's vantage into the compact RP text element (B-169 FR-4 / plan §3). Every miss returns null: no
/// flag, no character, no current node match, no vantage row, or no authored prose. A vantage is never guessed and never
/// falls back to the room text.
/// </summary>
public interface IActorViewTextResolver
{
    Task<ActorViewTexts?> ResolveAsync(
        Scenario? scenario,
        RolePlaySession session,
        string actorName,
        CancellationToken cancellationToken = default);
}

/// <inheritdoc cref="IActorViewTextResolver" />
public sealed class ActorViewTextResolver : IActorViewTextResolver
{
    private readonly SpatialRepository _repository;
    private readonly bool _enabled;

    public ActorViewTextResolver(
        SpatialRepository repository,
        IOptions<RolePlayFeatureFlagsOptions>? featureFlags = null)
    {
        _repository = repository;
        _enabled = featureFlags?.Value.EnableViewContext ?? false;
    }

    public async Task<ActorViewTexts?> ResolveAsync(
        Scenario? scenario,
        RolePlaySession session,
        string actorName,
        CancellationToken cancellationToken = default)
    {
        if (!_enabled || scenario is null)
        {
            return null;
        }

        var character = LocationActorContext.FindActor(scenario, actorName);
        if (character is null) return null;

        var nodeId = LocationActorContext.ResolveCurrentNodeId(scenario, session);
        if (string.IsNullOrWhiteSpace(nodeId)) return null;

        var actorVantage = await _repository.GetActorVantageAsync(session.Id, character.Id, cancellationToken);
        if (actorVantage is null) return null;

        // A vantage row is node-scoped. A node change makes it stale: no `View:` line, never a guessed one.
        if (!string.Equals(actorVantage.LocationNodeId, nodeId, StringComparison.Ordinal))
        {
            await _repository.ClearActorVantageAsync(session.Id, character.Id, cancellationToken);
            return null;
        }

        var vantage = await _repository.GetVantageAsync(actorVantage.VantageId, cancellationToken);
        if (vantage is null
            || !string.Equals(vantage.LocationNodeId, nodeId, StringComparison.Ordinal)
            || string.IsNullOrWhiteSpace(vantage.ViewContext))
        {
            // A vantage without prose is not a silent fallback to room text — it is simply not shown.
            return null;
        }

        return new ActorViewTexts(vantage.ViewContext.Trim(), vantage.Name);
    }
}
