namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-271 (2026-12-09): THE MODIFIERS' STATE. A modifier is a live flag plus the set of beats it lets play; it is not a
/// theme, it takes no slot, and it is never forced. This class is the one reading of the flags, so the selector, the
/// brief and the tests cannot disagree about whether a modifier is live.
/// </summary>
public static class SituationModifiers
{
    /// <summary>The exhibitionism is live when her display disposition or her thrill carries it.</summary>
    public static bool Exhibitionism(decimal exhibitionism, decimal thrill)
        => exhibitionism >= 40m || thrill >= 45m;

    /// <summary>
    /// The consent frame, from the husband's disposition. The two poles are the operator's own: compersion (stag -
    /// he enjoys it) and humiliation (cuckold - the humiliation is the point). Compersion dominating is stag; humiliation
    /// dominating is cuckold; neither pole is live below the floor, and the husband's simple inattention is not consent.
    /// </summary>
    public static ConsentFrame Consent(decimal compersion, decimal humiliation)
    {
        if (compersion >= 40m && compersion > humiliation)
        {
            return ConsentFrame.Stag;
        }

        if (humiliation >= 25m && humiliation >= compersion)
        {
            return ConsentFrame.Cuckold;
        }

        return ConsentFrame.None;
    }
}

/// <summary>The consent frame a night is in: none, the stag (he enjoys) or the cuckold (he is humiliated).</summary>
public enum ConsentFrame
{
    None,
    Stag,
    Cuckold,
}

/// <summary>
/// D-271: the MODE - the end-game switch. Wife-reawakening is not a modifier and not a theme: it is a per-session
/// world state that turns on when the set of conditions is met and, once on, stays on for the rest of the session. When
/// it is on the NSFW dial goes to 11: the ceilings rise, the thresholds drop, she initiates.
/// <para>
/// The conditions are explicit and testable, never a vibe: her arousal and thrill are running high AND she has crossed
/// into sex at least once this session (the ladder has a landed rung) AND her standards have loosened. The session
/// scope is the caller's (the state's facts are this session's facts).
/// </para>
/// </summary>
public static class SituationModes
{
    /// <summary>The arming conditions of the reawakening in one place.</summary>
    public const decimal ArousalFloor = 60m;

    public const decimal ThrillFloor = 55m;

    public const decimal StandardsCeiling = 40m;

    /// <summary>
    /// Whether the reawakening is armed. <paramref name="landedRungs"/> is the count of intimacy steps this session;
    /// one crossing is the minimum, because the mode is "good sex rewrites her", not "she wants sex".
    /// </summary>
    public static bool WifeReawakening(
        decimal arousal,
        decimal thrill,
        decimal standards,
        int landedRungs)
        => landedRungs >= 1
            && arousal >= ArousalFloor
            && thrill >= ThrillFloor
            && standards <= StandardsCeiling;
}
