using DreamGenClone.Application.RolePlay;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.RolePlay;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Images;

/// <summary>
/// B-170 DATA-MODEL 9.3 (session routing, I-10): the implementation the image handler resolves. It reads the session's
/// <see cref="RolePlayEngineKind"/> and delegates to the legacy or the Drama explicitness provider, so the handler never
/// branches on the engine and legacy behavior is untouched for every pre-existing session.
/// </summary>
public sealed class SceneImageNarrativeContext : ISceneImageNarrativeContext
{
    private readonly ISessionService _sessions;
    private readonly LegacySceneImageNarrativeContext _legacy;
    private readonly DramaSceneImageNarrativeContext _drama;

    public SceneImageNarrativeContext(
        ISessionService sessions,
        LegacySceneImageNarrativeContext legacy,
        DramaSceneImageNarrativeContext drama)
    {
        _sessions = sessions;
        _legacy = legacy;
        _drama = drama;
    }

    public async Task<string> GetExplicitnessPhaseNameAsync(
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
                $"Role-play session '{sessionId}' does not exist; its image-explicitness phase cannot be resolved.");
        }

        if (session.EngineKind == RolePlayEngineKind.Drama)
        {
            return await _drama.GetExplicitnessPhaseNameAsync(sessionId, interactionId, cancellationToken);
        }

        return await _legacy.GetExplicitnessPhaseNameAsync(sessionId, interactionId, cancellationToken);
    }
}
