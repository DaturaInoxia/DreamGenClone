using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-379B: the resolver's answer for one encounter — the selected per-kind packet cell as pure data. It is NOT the raw
/// policy row: it names the packet and the selected cell, and carries the ONE budget and the ONE finish behavior the
/// cell authored. <see cref="BudgetReason"/> is a diagnostic that names both ids; it never alters behavior.
/// </summary>
public sealed record BudgetPolicySelection(
    string PacketId,
    string PolicyId,
    ActSituationKind SituationKind,
    DurationIntentKind DurationIntent,
    string Variation,
    int ActBudget,
    bool FinishAllowed,
    StartRungMode StartRungMode,
    bool MayRouteToPrivate,
    bool RouteRequired,
    int PrivacyFloor,
    string BudgetReason);
