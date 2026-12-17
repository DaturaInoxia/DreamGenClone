namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>
/// D-379B: the encounter's DURATION intent a budget policy cell matches. Deliberately not named
/// <c>EncounterIntentKind</c>: the director's situation intent (<c>EncounterIntent</c>, D-168) is a different concept,
/// and the two must never share a label or be substituted for each other (design §2A.1). Authored values are the enum
/// names case-insensitively.
/// </summary>
public enum DurationIntentKind
{
    Urgent,
    Ordinary,
    Lingering,
}

/// <summary>D-379: how the encounter may start its act ladder.</summary>
public enum StartRungMode
{
    Any,
    State,
    Low,
    High,
}

/// <summary>D-379: where the encounter happens. The policy and the route action decide this, never a code default.</summary>
public enum EncounterLocationPolicy
{
    CurrentOnly,
    RouteIfNeeded,
    RouteRequired,
}
