using System.Text.Json.Serialization;

namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>
/// D-379B: ONE matrix cell of the budget policy. The matrix has one row per combination the engine can distinguish, so
/// a row can differ in any field without being bent into a shared shape: <paramref name="SituationKind"/>,
/// <paramref name="DurationIntent"/> and <paramref name="Variation"/> name the axes, and the row owns its complete
/// behavior — exactly one <paramref name="ActBudget"/>, exactly one <paramref name="FinishAllowed"/>, the start-rung
/// mode, the route fields and the privacy floor. There is no candidate list: a variation is a separate row, never a
/// value inside one row (the draft's <c>AllowedBudgets</c> is gone).
/// <para>
/// Every field is required. A missing field must not silently mean "8 acts / no route" — a payload that omits one
/// fails at load, naming the file (DATA-MODEL 3.2).
/// </para>
/// </summary>
public sealed record ActBudgetPolicy(
    [property: JsonRequired] string Id,
    [property: JsonRequired] ActSituationKind SituationKind,
    [property: JsonRequired] DurationIntentKind DurationIntent,
    /// <summary>The authored variation axis (the id's third segment: low, mid, high, or any authored id). One row per
    /// variation; the resolver never ranks variations.</summary>
    [property: JsonRequired] string Variation,
    [property: JsonRequired] int ActBudget,
    [property: JsonRequired] bool FinishAllowed,
    [property: JsonRequired] StartRungMode StartRungMode,
    [property: JsonRequired] bool MayRouteToPrivate,
    [property: JsonRequired] bool RouteRequired,
    [property: JsonRequired] int PrivacyFloor)
{
    public const string Kind = "ActBudgetPolicy";

    /// <summary>The canonical entry id for a policy cell: <c>actbudget.&lt;kind&gt;.&lt;variation&gt;</c>.</summary>
    public static string EntryIdOf(ActSituationKind situationKind, string variation)
        => $"actbudget.{situationKind.ToString().ToLowerInvariant()}.{variation}";
}
