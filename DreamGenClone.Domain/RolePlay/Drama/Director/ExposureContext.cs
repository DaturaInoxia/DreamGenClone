using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// The one live exposure reading: the place's authored cap, the resolved environment/clock traffic, walk-in and lock
/// affordances, visible occupancy, nearby/traffic risk, pair concealment/cover, and the open frame context. The gate
/// and the route planner read this object; they do not resolve the environment or the occupancy separately.
/// </summary>
public sealed record ExposureContext(
    string LocationId,
    LocationDefinition Place,
    ScenarioEnvironment Environment,
    TrafficBand Traffic,
    bool WalkIn,
    bool Locked,
    bool VisibleBystander,
    bool NearbyPeople,
    bool PairConcealed,
    string? CoverKind,
    int PlaceCap,
    int EffectivePlaceCap,
    bool OpenFrame,
    decimal? FramePrivacyFloor);

/// <summary>
/// ENCOUNTER EXPOSURE Slice 2: the live place/scenario reader. It selects the environment through the same
/// <see cref="SceneBriefBuilder.SelectEnvironment"/> the brief uses, then adds the live occupancy, entry and concealment
/// readings. A missing location affordance (undress limit, walk-in, facilities) is a named <c>DRAMA-CFG-002</c>, never
/// a default. Display never consumes this reader.
/// </summary>
public static class ExposureContextReader
{
    public static ExposureContext Read(
        ICelState state,
        ScenarioSetup setup,
        LocationDefinition place,
        string locationId,
        string wifeId,
        string otherId,
        bool openFrame = false,
        decimal? framePrivacyFloor = null,
        ScenarioEnvironment? environment = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(setup);
        ArgumentNullException.ThrowIfNull(place);
        ArgumentException.ThrowIfNullOrWhiteSpace(locationId);
        ArgumentException.ThrowIfNullOrWhiteSpace(wifeId);
        ArgumentException.ThrowIfNullOrWhiteSpace(otherId);

        environment ??= SceneBriefBuilder.SelectEnvironment(setup, state);
        if (!FrameBands.TryParseTraffic(environment.Traffic, out var traffic))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Scenario environment '{environment.Id}' field 'traffic': '{environment.Traffic}' is not none/low/high.");
        }

        if (!FrameBands.TryParseUndress(place.UndressLimit, out var limit))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Location '{place.Id}' field 'undressLimit': '{place.UndressLimit ?? "(absent)"}' is not none/partial/full.");
        }

        if (place.WalkIn is not { } walkIn)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Location '{place.Id}' field 'walkIn' is required by the exposure context; no default is substituted.");
        }

        if (place.Facilities is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Location '{place.Id}' field 'facilities' is required by the exposure context; no default is substituted.");
        }

        var concealment = ConcealmentState.InForce(state.AllFacts());
        var visibleBystander = false;
        foreach (var present in state.PresentAt(locationId))
        {
            if (string.Equals(present, wifeId, StringComparison.Ordinal)
                || string.Equals(present, otherId, StringComparison.Ordinal))
            {
                continue;
            }

            if (!concealment.IsConcealed(present))
            {
                visibleBystander = true;
                break;
            }
        }

        var pairConcealed = concealment.SharesGroupWith(wifeId, otherId);
        var coverKind = concealment.CoverOf(wifeId);
        var placeCap = ActStaging.CapOf(FrameBands.Name(limit));
        var visibleAlone = CelFunctions.VisibleAlone(state, wifeId, otherId);
        var band = visibleAlone
            ? ConcealmentBand.Hidden
            : pairConcealed
                ? FrameBands.BandOf(FrameBands.LiftOf(coverKind))
                : ConcealmentBand.Exposed;
        var effectivePlaceCap = ActStaging.CapOf(FrameBands.Name(FrameBands.Lift(limit, FrameBands.LiftOf(band))));

        return new ExposureContext(
            locationId,
            place,
            environment,
            traffic,
            walkIn,
            place.Facilities.Contains("lock", StringComparer.Ordinal),
            visibleBystander,
            traffic == TrafficBand.High,
            pairConcealed,
            coverKind,
            placeCap,
            effectivePlaceCap,
            openFrame,
            framePrivacyFloor);
    }
}
