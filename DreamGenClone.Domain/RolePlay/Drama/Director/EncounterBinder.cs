using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

public enum EncounterBindingMode
{
    None,
    Exact1,
    Exact2,
    AllCurrent,
}

public sealed record EncounterBindingProjection(
    EncounterBindingMode Mode,
    IReadOnlyList<string> OtherManRoles);

/// <summary>
/// Projects the existing storylet role/group declarations onto the bounded encounter binding modes. Group membership
/// is constrained to the committed active participant set; it never falls back to another cast member.
/// </summary>
public static class EncounterBinder
{
    public static EncounterBindingProjection Project(StoryletEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return Project(entry.Id, entry.Payload);
    }

    public static EncounterBindingProjection Project(string entryId, Storylet storylet)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(entryId);
        ArgumentNullException.ThrowIfNull(storylet);
        var otherRoles = storylet.Roles
            .Where(role => DramaRoles.IsOtherMan(role.Name))
            .OrderBy(role => role.Order)
            .ThenBy(role => role.Name, StringComparer.Ordinal)
            .Select(role => role.Name)
            .ToList();

        if (otherRoles.Count == 0)
        {
            return new EncounterBindingProjection(EncounterBindingMode.None, otherRoles);
        }

        if (storylet.GroupScene is true || storylet.GroupParticipants is not null)
        {
            return new EncounterBindingProjection(EncounterBindingMode.AllCurrent, otherRoles);
        }

        return otherRoles.Count switch
        {
            1 => new EncounterBindingProjection(EncounterBindingMode.Exact1, otherRoles),
            2 => new EncounterBindingProjection(EncounterBindingMode.Exact2, otherRoles),
            _ => throw ConfigurationError(
                entryId,
                $"exact other-man binding has {otherRoles.Count} slots; only one or two are supported. "
                + "Declare a group scene to bind all current encounter members."),
        };
    }

    public static BindingSearchResult Enumerate(
        StoryletEntry entry,
        IReadOnlyList<(string Name, string Eligibility)> slots,
        IReadOnlyDictionary<string, string> seed,
        IReadOnlyList<AgentRuntime> scenarioCast,
        ICelState state,
        EncounterParticipantSet? activeParticipants)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(slots);
        ArgumentNullException.ThrowIfNull(seed);
        ArgumentNullException.ThrowIfNull(scenarioCast);
        ArgumentNullException.ThrowIfNull(state);

        var projection = Project(entry);
        if (projection.Mode != EncounterBindingMode.AllCurrent)
        {
            return projection.Mode == EncounterBindingMode.Exact2
                ? RoleBinder.EnumerateOrdered(slots, seed, scenarioCast, state)
                : RoleBinder.Enumerate(slots, seed, scenarioCast, state);
        }

        if (activeParticipants is null || activeParticipants.ActiveOtherManIds.Count == 0)
        {
            return new BindingSearchResult([], projection.OtherManRoles);
        }

        var castById = new Dictionary<string, AgentRuntime>(StringComparer.Ordinal);
        foreach (var agent in scenarioCast)
        {
            if (!castById.TryAdd(agent.AgentId, agent))
            {
                throw ConfigurationError(entry.Id, $"scenario cast contains duplicate agent id '{agent.AgentId}'.");
            }
        }

        var orderedActiveIds = new List<string>();
        foreach (var agent in scenarioCast)
        {
            if (activeParticipants.ActiveOtherManIds.Contains(agent.AgentId))
            {
                if (!DramaRoles.IsOtherMan(agent.Role))
                {
                    throw ConfigurationError(
                        entry.Id,
                        $"active encounter member '{agent.AgentId}' is not an other-man cast member.");
                }

                orderedActiveIds.Add(agent.AgentId);
            }
        }

        foreach (var activeId in activeParticipants.ActiveOtherManIds)
        {
            if (!castById.ContainsKey(activeId))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-003",
                    $"Storylet '{entry.Id}' active encounter participant '{activeId}' is missing from the scenario cast.");
            }

            if (!state.HasAgent(activeId))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-003",
                    $"Storylet '{entry.Id}' active encounter participant '{activeId}' is missing from state.");
            }
        }

        if (orderedActiveIds.Count != projection.OtherManRoles.Count)
        {
            return new BindingSearchResult([], projection.OtherManRoles);
        }

        var participantSeed = new SortedDictionary<string, string>(StringComparer.Ordinal);
        for (var index = 0; index < orderedActiveIds.Count; index++)
        {
            participantSeed.Add(projection.OtherManRoles[index], orderedActiveIds[index]);
        }

        foreach (var pair in seed)
        {
            if (participantSeed.TryGetValue(pair.Key, out var activeId)
                && !string.Equals(activeId, pair.Value, StringComparison.Ordinal))
            {
                return new BindingSearchResult([], [pair.Key]);
            }
        }

        var mergedSeed = new SortedDictionary<string, string>(participantSeed, StringComparer.Ordinal);
        foreach (var pair in seed)
        {
            if (!mergedSeed.TryAdd(pair.Key, pair.Value)
                && !string.Equals(mergedSeed[pair.Key], pair.Value, StringComparison.Ordinal))
            {
                return new BindingSearchResult([], [pair.Key]);
            }
        }

        return RoleBinder.Enumerate(slots, mergedSeed, scenarioCast, state);
    }

    private static DramaConfigurationException ConfigurationError(string entryId, string detail)
        => new("DRAMA-CFG-002", $"Kind='Storylet', EntryId='{entryId}' field 'roles': {detail}");
}
