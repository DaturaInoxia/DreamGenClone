using DreamGenClone.Application.RolePlay;

namespace DreamGenClone.Web.Application.RolePlay;

/// <summary>
/// D-135 section 3.7: the documented "not tracked" implementation for a legacy session. Legacy role-play has no garment
/// state, so the studio's beat analysis keeps its pre-D-135 behaviour (static profile clothing, "not established" when
/// none) — null is the absence of tracking, never an invented outfit.
/// </summary>
public sealed class LegacySceneImageWardrobeContext : ISceneImageWardrobeContext
{
    public Task<IReadOnlyList<SceneImageWardrobeState>?> GetWornStateAsync(
        string sessionId,
        string interactionId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(interactionId);

        return Task.FromResult<IReadOnlyList<SceneImageWardrobeState>?>(null);
    }
}
