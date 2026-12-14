using DreamGenClone.Application.RolePlay;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.RolePlay;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Images;

/// <summary>
/// D-135 section 3.7: the implementation the image pipeline resolves. It reads the session's engine kind and delegates
/// to the legacy or the Drama wardrobe provider, exactly as <see cref="SceneImageNarrativeContext"/> does for
/// explicitness, so the studio never branches on the engine and legacy behaviour is untouched.
/// </summary>
public sealed class SceneImageWardrobeContext : ISceneImageWardrobeContext
{
    private readonly ISessionService _sessions;
    private readonly LegacySceneImageWardrobeContext _legacy;
    private readonly DramaSceneImageWardrobeContext _drama;

    public SceneImageWardrobeContext(
        ISessionService sessions,
        LegacySceneImageWardrobeContext legacy,
        DramaSceneImageWardrobeContext drama)
    {
        _sessions = sessions;
        _legacy = legacy;
        _drama = drama;
    }

    public async Task<IReadOnlyList<SceneImageWardrobeState>?> GetWornStateAsync(
        string sessionId,
        string interactionId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(interactionId);

        var session = await _sessions.LoadRolePlaySessionAsync(sessionId, cancellationToken);
        if (session is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Role-play session '{sessionId}' does not exist; its wardrobe state cannot be resolved.");
        }

        return session.EngineKind == RolePlayEngineKind.Drama
            ? await _drama.GetWornStateAsync(sessionId, interactionId, cancellationToken)
            : await _legacy.GetWornStateAsync(sessionId, interactionId, cancellationToken);
    }
}
