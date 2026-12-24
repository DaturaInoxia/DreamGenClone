using System.Collections.Frozen;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

public enum EncounterHusbandRole
{
    Absent,
    Outsider,
    KnownWatcher,
    Participant,
}

/// <summary>
/// Explicit encounter membership supplied by the encounter owner, not inferred from cast order or co-location.
/// Hidden observers are deliberately not part of this value.
/// </summary>
public sealed class EncounterParticipantSet
{
    public string WifeId { get; }
    public IReadOnlySet<string> ActiveOtherManIds { get; }
    public IReadOnlySet<string> FinishedOtherManIds { get; }
    public IReadOnlySet<string> DepartedOtherManIds { get; }
    public EncounterHusbandRole HusbandRole { get; }
    public string? HusbandId { get; }
    public IReadOnlySet<string> ThirdParticipantIds { get; }
    public IReadOnlySet<string> InnerCircleAgentIds { get; }
    public int MaxOtherMen { get; }

    public EncounterParticipantSet(
        string wifeId,
        IEnumerable<string> activeOtherManIds,
        IEnumerable<string> finishedOtherManIds,
        EncounterHusbandRole husbandRole,
        string? husbandId,
        IEnumerable<string> thirdParticipantIds,
        int maxOtherMen)
        : this(
            wifeId,
            activeOtherManIds,
            finishedOtherManIds,
            [],
            husbandRole,
            husbandId,
            thirdParticipantIds,
            maxOtherMen)
    {
    }

    public EncounterParticipantSet(
        string wifeId,
        IEnumerable<string> activeOtherManIds,
        IEnumerable<string> finishedOtherManIds,
        IEnumerable<string> departedOtherManIds,
        EncounterHusbandRole husbandRole,
        string? husbandId,
        IEnumerable<string> thirdParticipantIds,
        int maxOtherMen)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(wifeId);
        ArgumentNullException.ThrowIfNull(activeOtherManIds);
        ArgumentNullException.ThrowIfNull(finishedOtherManIds);
        ArgumentNullException.ThrowIfNull(departedOtherManIds);
        ArgumentNullException.ThrowIfNull(thirdParticipantIds);
        if (!Enum.IsDefined(husbandRole))
        {
            throw Invalid($"Unknown husband role '{husbandRole}'.");
        }

        if (husbandRole != EncounterHusbandRole.Absent && string.IsNullOrWhiteSpace(husbandId))
        {
            throw Invalid($"Husband role '{husbandRole}' requires a husband id.");
        }

        var active = Collect(activeOtherManIds, "active other men");
        var finished = Collect(finishedOtherManIds, "finished other men");
        var departed = Collect(departedOtherManIds, "departed other men");
        var third = Collect(thirdParticipantIds, "third participants");
        var otherMen = new HashSet<string>(active, StringComparer.Ordinal);
        otherMen.UnionWith(finished);
        otherMen.UnionWith(departed);
        if (maxOtherMen < 1 || otherMen.Count < 1 || otherMen.Count > maxOtherMen)
        {
            throw Invalid($"Other-man count {otherMen.Count} must be between 1 and configured maximum {maxOtherMen}.");
        }

        if (active.Overlaps(departed)
            || finished.Any(id => active.Contains(id) && !departed.Contains(id)))
        {
            throw Invalid("Finished other men cannot be both active and departed.");
        }

        var circle = new HashSet<string>(StringComparer.Ordinal) { wifeId };
        foreach (var id in active.Concat(finished).Concat(third))
        {
            if (!circle.Add(id))
            {
                throw Invalid($"Agent '{id}' has conflicting encounter roles.");
            }
        }

        if (husbandId is not null && (string.IsNullOrWhiteSpace(husbandId) || circle.Contains(husbandId)))
        {
            throw Invalid($"Husband id '{husbandId}' is invalid or has another encounter role.");
        }

        if (husbandRole is EncounterHusbandRole.KnownWatcher or EncounterHusbandRole.Participant)
        {
            circle.Add(husbandId!);
        }

        WifeId = wifeId;
        ActiveOtherManIds = active.ToFrozenSet(StringComparer.Ordinal);
        FinishedOtherManIds = finished.ToFrozenSet(StringComparer.Ordinal);
        DepartedOtherManIds = departed.ToFrozenSet(StringComparer.Ordinal);
        HusbandRole = husbandRole;
        HusbandId = husbandId;
        ThirdParticipantIds = third.ToFrozenSet(StringComparer.Ordinal);
        InnerCircleAgentIds = circle.ToFrozenSet(StringComparer.Ordinal);
        MaxOtherMen = maxOtherMen;
    }

    public EncounterParticipantSet WithMembership(
        IEnumerable<string> activeOtherManIds,
        IEnumerable<string> finishedOtherManIds,
        IEnumerable<string> departedOtherManIds)
        => new(
            WifeId,
            activeOtherManIds,
            finishedOtherManIds,
            departedOtherManIds,
            HusbandRole,
            HusbandId,
            ThirdParticipantIds,
            MaxOtherMen);

    private static HashSet<string> Collect(IEnumerable<string> ids, string field)
    {
        var result = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in ids)
        {
            if (string.IsNullOrWhiteSpace(id) || !result.Add(id))
            {
                throw Invalid($"Encounter {field} contains an empty or duplicate agent id '{id}'.");
            }
        }

        return result;
    }

    private static DramaConfigurationException Invalid(string detail) => new("DRAMA-CFG-003", detail);
}

/// <summary>Engine-only concealed observers, never part of encounter company or the inner circle.</summary>
public sealed record ObserverContext(IReadOnlySet<string> ObserverAgentIds);

public static class EncounterParticipantDeriver
{
    public static IReadOnlySet<string> VisibleOutsiders(
        EncounterParticipantSet participants,
        DramaState state,
        string locationId,
        ConcealmentState concealment)
    {
        Validate(participants, state, locationId, concealment);
        return state.Agents.Values
            .Where(agent => string.Equals(agent.LocationId, locationId, StringComparison.Ordinal)
                && !participants.InnerCircleAgentIds.Contains(agent.AgentId)
                && !concealment.IsConcealed(agent.AgentId))
            .Select(agent => agent.AgentId)
            .ToFrozenSet(StringComparer.Ordinal);
    }

    public static ObserverContext Observers(
        EncounterParticipantSet participants,
        DramaState state,
        string locationId,
        ConcealmentState concealment)
    {
        Validate(participants, state, locationId, concealment);
        var observers = state.Agents.Values
            .Where(agent => string.Equals(agent.LocationId, locationId, StringComparison.Ordinal)
                && !participants.InnerCircleAgentIds.Contains(agent.AgentId)
                && concealment.IsConcealed(agent.AgentId)
                && !participants.InnerCircleAgentIds.Any(id =>
                    string.Equals(state.Agents[id].LocationId, locationId, StringComparison.Ordinal)
                    && concealment.Perceives(id, agent.AgentId))
                && participants.InnerCircleAgentIds.Any(id =>
                    !(participants.HusbandRole == EncounterHusbandRole.KnownWatcher
                        && string.Equals(id, participants.HusbandId, StringComparison.Ordinal))
                    && string.Equals(state.Agents[id].LocationId, locationId, StringComparison.Ordinal)
                    && concealment.Perceives(agent.AgentId, id)))
            .Select(agent => agent.AgentId)
            .ToFrozenSet(StringComparer.Ordinal);
        return new ObserverContext(observers);
    }

    private static void Validate(
        EncounterParticipantSet participants,
        DramaState state,
        string locationId,
        ConcealmentState concealment)
    {
        ArgumentNullException.ThrowIfNull(participants);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentException.ThrowIfNullOrWhiteSpace(locationId);
        ArgumentNullException.ThrowIfNull(concealment);
        foreach (var id in participants.InnerCircleAgentIds)
        {
            if (!state.Agents.ContainsKey(id))
            {
                throw new DramaConfigurationException("DRAMA-CFG-003", $"Encounter participant '{id}' is missing from state.");
            }
        }

        if (participants.HusbandId is { } husband && !state.Agents.ContainsKey(husband))
        {
            throw new DramaConfigurationException("DRAMA-CFG-003", $"Encounter husband '{husband}' is missing from state.");
        }
    }
}
