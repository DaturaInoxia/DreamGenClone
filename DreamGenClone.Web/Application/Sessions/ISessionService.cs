using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Domain.RolePlay;
using DreamGenClone.Web.Domain.Story;

namespace DreamGenClone.Web.Application.Sessions;

public interface ISessionService
{
    Task SaveStorySessionAsync(StorySession session, CancellationToken cancellationToken = default);

    Task SaveRolePlaySessionAsync(RolePlaySession session, CancellationToken cancellationToken = default);

    Task<StorySession?> LoadStorySessionAsync(string sessionId, CancellationToken cancellationToken = default);

    Task<RolePlaySession?> LoadRolePlaySessionAsync(string sessionId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SessionListItem>> GetSessionsByTypeAsync(string sessionType, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads the lightweight list projection of every role-play session. The full interaction
    /// payload is never materialized; a session's transcript is only counted. This is the read the
    /// sessions list uses, so a list page cannot be stalled by a few very large sessions.
    /// </summary>
    Task<IReadOnlyList<RolePlaySessionSummary>> GetRolePlaySessionSummariesAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<RolePlaySessionSummary>>([]);

    Task<SessionExportEnvelope?> GetExportEnvelopeAsync(string sessionId, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(string sessionId, CancellationToken cancellationToken = default);
}
