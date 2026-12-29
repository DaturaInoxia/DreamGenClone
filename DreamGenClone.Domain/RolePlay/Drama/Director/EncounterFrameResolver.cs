using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-379 (design §8 S1): the ONE pure resolver that turns the per-kind packet's selected cell into the encounter's
/// stable frame. It consumes the situation kind (already derived once by the existing derivation), the packet table and
/// the places the frame must record, and produces one frame with exactly one act budget and one finish permission.
/// <para>
/// There is no second budget path and no default: the budget/finish/route/privacy values are the selected cell's own
/// (<see cref="ActBudgetPolicyTable.Resolve"/>), the location policy is the cell's route fields projected
/// deterministically (a required route = <see cref="EncounterLocationPolicy.RouteRequired"/>, a permitted private route
/// = <see cref="EncounterLocationPolicy.RouteIfNeeded"/>, otherwise <see cref="EncounterLocationPolicy.CurrentOnly"/>),
/// and nothing reads opportunity, prose or the director's intent. A missing or ambiguous packet/selector/cell is the
/// table's <c>DRAMA-CFG-002</c>.
/// </para>
/// Pure: no clock, no randomness, no I/O, no catalog lookup beyond the table it is handed.
/// </summary>
public static class EncounterFrameResolver
{
    public static EncounterFrame Resolve(EncounterPolicyResolver resolver, EncounterAxesReading reading,
        int encounterNumber, int sceneNumber, string openSceneLocationId, string currentLocationId)
    {
        var policy = resolver.Resolve(reading.Axes);
        var kind = reading.Axes.Setting == EncounterSetting.Private ? ActSituationKind.Private
            : reading.Axes.Exposure == EncounterExposure.Covered ? ActSituationKind.Facade : ActSituationKind.Open;
        var duration = reading.Axes.Time switch
        {
            EncounterTime.Brief => DurationIntentKind.Urgent,
            EncounterTime.Some => DurationIntentKind.Ordinary,
            EncounterTime.Long => DurationIntentKind.Lingering,
            _ => throw new DramaConfigurationException("DRAMA-CFG-002", $"Invalid encounter Time '{reading.Axes.Time}'."),
        };
        return new EncounterFrame(encounterNumber, sceneNumber, kind, duration, policy.Id,
            policy.ActBudget, policy.FinishAllowed, $"EncounterPolicy:{policy.Id};axes:{reading.Axes}",
            StartRungMode.Any, policy.LocationPolicy,
            policy.LocationPolicy == EncounterLocationPolicy.RouteRequired,
            policy.LocationPolicy != EncounterLocationPolicy.CurrentOnly, policy.PrivacyFloor,
            openSceneLocationId, currentLocationId, null, null,
            Axes: reading.Axes, MaterialContext: reading.MaterialContext,
            FinishPolicy: policy.FinishPolicy,
            AllowPartialDepartureContinuation: policy.AllowPartialDepartureContinuation,
            Disposition: policy.Disposition,
            CoverZoneId: reading.CoverZoneId);
    }

    public static EncounterFrame Resolve(
        ActBudgetPolicyTable table,
        ActSituationKind situationKind,
        int encounterNumber,
        int sceneNumber,
        string openSceneLocationId,
        string currentLocationId)
    {
        ArgumentNullException.ThrowIfNull(table);
        ArgumentException.ThrowIfNullOrWhiteSpace(openSceneLocationId);
        ArgumentException.ThrowIfNullOrWhiteSpace(currentLocationId);

        var selection = table.Resolve(situationKind);
        var locationPolicy = selection.RouteRequired
            ? EncounterLocationPolicy.RouteRequired
            : selection.MayRouteToPrivate
                ? EncounterLocationPolicy.RouteIfNeeded
                : EncounterLocationPolicy.CurrentOnly;

        return new EncounterFrame(
            encounterNumber,
            sceneNumber,
            selection.SituationKind,
            selection.DurationIntent,
            selection.PolicyId,
            selection.ActBudget,
            selection.FinishAllowed,
            selection.BudgetReason,
            selection.StartRungMode,
            locationPolicy,
            selection.RouteRequired,
            selection.MayRouteToPrivate,
            selection.PrivacyFloor,
            openSceneLocationId,
            currentLocationId,
            RouteDestinationId: null,
            RouteCompletedAtStep: null);
    }
}
