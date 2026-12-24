using System.Text.Json.Serialization;
using DreamGenClone.Domain.RolePlay.Drama.Director;

namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

public enum EncounterSetting { Private, Public }
public enum EncounterExposure { None, Covered, Exposed }
public enum EncounterTime { Brief, Some, Long }
public enum EncounterOrigin { Spontaneous, Planned }
public enum EncounterOtherManBand { One, Multiple }
public enum EncounterDisposition { Active, RouteOrBlock }
public enum EncounterFinishPolicy { SingleFinishEnds, AllActiveMenMustFinish }

public sealed record EncounterPolicyMatch
{
    public required EncounterSetting Setting { get; init; }
    public required EncounterExposure Exposure { get; init; }
    public required IReadOnlyList<EncounterHusbandRole> HusbandRoles { get; init; }
    public required IReadOnlyList<EncounterTime> Times { get; init; }
    public required IReadOnlyList<EncounterOrigin> Origins { get; init; }
    public required IReadOnlyList<EncounterOtherManBand> OtherManBands { get; init; }

    public bool Matches(EncounterAxes axes) =>
        Setting == axes.Setting && Exposure == axes.Exposure
        && HusbandRoles.Contains(axes.HusbandRole) && Times.Contains(axes.Time)
        && Origins.Contains(axes.Origin) && OtherManBands.Contains(axes.OtherManBand);
}

public sealed record EncounterPolicy
{
    public required string Id { get; init; }
    public required bool Active { get; init; }
    public required int Priority { get; init; }
    public required EncounterPolicyMatch Match { get; init; }
    public required EncounterDisposition Disposition { get; init; }
    public required int ActBudget { get; init; }
    public required bool FinishAllowed { get; init; }
    public required EncounterFinishPolicy FinishPolicy { get; init; }
    public required EncounterLocationPolicy LocationPolicy { get; init; }
    public required decimal PrivacyFloor { get; init; }
    public required bool AllowPartialDepartureContinuation { get; init; }
}

public sealed record EncounterSettings([property: JsonRequired] int MaxActBudget);
