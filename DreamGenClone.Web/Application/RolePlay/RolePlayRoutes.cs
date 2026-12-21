using DreamGenClone.Web.Domain.RolePlay;

namespace DreamGenClone.Web.Application.RolePlay;

public static class RolePlayRoutes
{
    public const string LegacyRolePlay = "/roleplay";
    public const string Create = "/roleplay/create";
    public const string Sessions = "/roleplay/sessions";
    public const string Workspace = "/roleplay/workspace/{sessionId}";
    public const string Debug = "/roleplay/debug/{sessionId}";

    /// <summary>B-170 A-13: the Drama workspace route (T-S2-58 owns the page).</summary>
    public const string DramaWorkspace = "/drama/session/{sessionId}";

    /// <summary>
    /// B-170 T-S2-56 / B-193 8.2: the genesis review route. A Drama session is created in <c>Genesis</c> and lands here
    /// until its seed is accepted (the workspace is the destination after acceptance).
    /// </summary>
    public const string DramaGenesis = "/drama/session/{sessionId}/genesis";

    public static string GetWorkspace(string sessionId) => $"/roleplay/workspace/{sessionId}";

    public static string GetDebug(string sessionId) => $"/roleplay/debug/{sessionId}";

    public static string GetDramaWorkspace(string sessionId) => $"/drama/session/{sessionId}";

    public static string GetDramaGenesis(string sessionId) => $"/drama/session/{sessionId}/genesis";

    /// <summary>
    /// B-170 DATA-MODEL 2.9 (A-13): the sessions list's routing decision, kept in one place so the list component and its
    /// test agree. A Drama session opens the Drama workspace; every other session keeps the legacy route unchanged.
    /// </summary>
    public static string GetSessionWorkspace(RolePlaySession session)
    {
        ArgumentNullException.ThrowIfNull(session);

        return GetSessionWorkspace(session.Id, session.EngineKind);
    }

    /// <summary>The same routing decision for a caller that holds only the session id and its engine kind.</summary>
    public static string GetSessionWorkspace(string sessionId, RolePlayEngineKind engineKind)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);

        return engineKind == RolePlayEngineKind.Drama ? GetDramaWorkspace(sessionId) : GetWorkspace(sessionId);
    }
}
