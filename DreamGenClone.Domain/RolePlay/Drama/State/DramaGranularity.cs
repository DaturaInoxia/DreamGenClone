namespace DreamGenClone.Domain.RolePlay.Drama.State;

/// <summary>
/// How finely the operator wants the next beat cut (TIME-TEMPO-GRANULARITY section 5). This changes how many turns and how
/// many words a scene gets, never how much story time passes: a 30-minute encounter is 30 minutes whether it is played in
/// one beat or three. It is an explicit operator choice for the next beat only - the engine does not decide what the
/// operator wants to see (A-29). It lives in the Domain because both the session settings and the step request carry it.
/// </summary>
public enum DramaGranularity
{
    /// <summary>
    /// The scene plays at the storylet's own stepping. This is value zero deliberately: a session settings JSON written
    /// before granularity existed deserialises to Normal rather than to whichever member happened to be first, so an old
    /// session keeps the behaviour it had instead of silently switching to Collapse.
    /// </summary>
    Normal = 0,

    /// <summary>The scene resolves in one compressed beat.</summary>
    Collapse = 1,

    /// <summary>The scene is cut into its smallest steps: a shorter beat with its own smaller turning point.</summary>
    PlayOut = 2,
}