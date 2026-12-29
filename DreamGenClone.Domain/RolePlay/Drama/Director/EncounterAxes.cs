using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

public sealed record EncounterAxes
{
    public EncounterSetting Setting { get; }
    public EncounterExposure Exposure { get; }
    public EncounterHusbandRole HusbandRole { get; }
    public EncounterTime Time { get; }
    public EncounterOrigin Origin { get; }
    public EncounterOtherManBand OtherManBand { get; }

    public EncounterAxes(EncounterSetting setting, EncounterExposure exposure, EncounterHusbandRole husbandRole,
        EncounterTime time, EncounterOrigin origin, EncounterOtherManBand otherManBand)
    {
        if (!Enum.IsDefined(setting) || !Enum.IsDefined(exposure) || !Enum.IsDefined(husbandRole)
            || !Enum.IsDefined(time) || !Enum.IsDefined(origin) || !Enum.IsDefined(otherManBand)
            || (setting == EncounterSetting.Private && (exposure != EncounterExposure.None
                || husbandRole == EncounterHusbandRole.Outsider))
            || (setting == EncounterSetting.Public && exposure == EncounterExposure.None))
            throw new DramaConfigurationException("DRAMA-CFG-002",
                $"Structurally impossible EncounterAxes ({setting}, {exposure}, {husbandRole}, {time}, {origin}, {otherManBand}).");
        Setting = setting;
        Exposure = exposure;
        HusbandRole = husbandRole;
        Time = time;
        Origin = origin;
        OtherManBand = otherManBand;
    }

    public override string ToString() => $"{Setting}/{Exposure}/{HusbandRole}/{Time}/{Origin}/{OtherManBand}";

    public static IEnumerable<EncounterAxes> Reachable()
    {
        foreach (var setting in Enum.GetValues<EncounterSetting>())
        foreach (var exposure in Enum.GetValues<EncounterExposure>())
        foreach (var husband in Enum.GetValues<EncounterHusbandRole>())
        foreach (var time in Enum.GetValues<EncounterTime>())
        foreach (var origin in Enum.GetValues<EncounterOrigin>())
        foreach (var men in Enum.GetValues<EncounterOtherManBand>())
        {
            if ((setting == EncounterSetting.Private && (exposure != EncounterExposure.None
                    || husband == EncounterHusbandRole.Outsider))
                || (setting == EncounterSetting.Public && exposure == EncounterExposure.None))
                continue;
            yield return new EncounterAxes(setting, exposure, husband, time, origin, men);
        }
    }
}

public sealed record EncounterAxesReading(EncounterAxes Axes, string MaterialContext, string? CoverZoneId = null);

public static class EncounterAxesDerivation
{
    public static EncounterTime Time(OpportunityBand opportunity) => opportunity switch
    {
        OpportunityBand.Brief => EncounterTime.Brief,
        OpportunityBand.Some => EncounterTime.Some,
        OpportunityBand.Long or OpportunityBand.Open => EncounterTime.Long,
        _ => throw new DramaConfigurationException("DRAMA-CFG-002", $"Invalid OpportunityBand '{opportunity}'."),
    };

    public static EncounterAxesReading Derive(EncounterParticipantSet participants, DramaState state,
        LocationDefinition place, ScenarioEnvironment environment, EncounterOrigin origin,
        decimal? maxCoverDiscoverRisk = null, string? pinnedCoverZoneId = null)
    {
        var concealment = ConcealmentState.InForce(state.Facts);
        var outsiders = EncounterParticipantDeriver.VisibleOutsiders(participants, state, place.Id, concealment);
        var setting = outsiders.Count == 0 ? EncounterSetting.Private : EncounterSetting.Public;
        // D-536 (session 9f3b8f38): map every visible outsider through the same room-graph vantage roles the selector
        // uses. The raw agent role for a background guest is "background", which the room graph does not author; that
        // read no cover and opened every covered living-room encounter as Public/Exposed.
        var audience = outsiders
            .Select(id => EncounterLegalityEvaluator.AudienceVantageRole(place, state.Agents[id]))
            .Distinct(StringComparer.Ordinal)
            .ToList();
        var count = participants.ActiveOtherManIds.Union(participants.FinishedOtherManIds)
            .Except(participants.DepartedOtherManIds).Count();
        if (count < 1)
            throw new DramaConfigurationException("DRAMA-CFG-003", "Encounter has no non-departed other man.");
        var coveredCount = count + 1 + participants.ThirdParticipantIds.Count
            + (participants.HusbandRole == EncounterHusbandRole.Participant ? 1 : 0);
        var cover = setting == EncounterSetting.Public
            ? RoomGraph.ReadFacadeForAudience(
                place,
                audience,
                RoomGraph.WarmUpFamily,
                coveredCount,
                maxCoverDiscoverRisk,
                pinnedCoverZoneId)
            : null;
        var sharedCover = participants.ActiveOtherManIds.All(id => concealment.SharesGroupWith(participants.WifeId, id))
            && concealment.CoverOf(participants.WifeId) is { } coverKind
            && !string.Equals(coverKind, "none", StringComparison.Ordinal);
        var exposure = setting == EncounterSetting.Private ? EncounterExposure.None
            : cover is not null || sharedCover ? EncounterExposure.Covered : EncounterExposure.Exposed;
        if (!FrameBands.TryParseOpportunity(place.Opportunity, out var placeBand)
            || !FrameBands.TryParseOpportunity(environment.Opportunity, out var environmentBand))
            throw new DramaConfigurationException("DRAMA-CFG-002",
                $"Encounter Time requires opportunity on place '{place.Id}' and environment '{environment.Id}'.");
        var time = Time(FrameBands.Narrower(placeBand, environmentBand));
        var role = participants.HusbandRole;
        if (role == EncounterHusbandRole.Outsider && (participants.HusbandId is not { } husband
            || !outsiders.Contains(husband)))
            role = EncounterHusbandRole.Absent;
        var axes = new EncounterAxes(setting, exposure, role, time, origin,
            count == 1 ? EncounterOtherManBand.One : EncounterOtherManBand.Multiple);
        var material = string.Join("|", place.Id, axes.ToString(),
            string.Join(";", outsiders.Order(StringComparer.Ordinal)),
            string.Join(";", participants.InnerCircleAgentIds.Order(StringComparer.Ordinal)),
            cover?.ZoneId, concealment.CoverOf(participants.WifeId));
        return new EncounterAxesReading(axes, material, cover?.ZoneId);
    }
}
