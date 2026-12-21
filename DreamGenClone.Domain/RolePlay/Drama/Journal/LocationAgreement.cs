using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>
/// B3 (2026-11-28, session 4b579265): the plan's place and the cast's committed place disagree. The audit's beat 6 said Ken was
/// "elsewhere" although beats 3-5 had put him in the game room, and beat 9 moved Marcus in the prose while the state moved Dean -
/// so the next beat was planned from a stale map.
/// <para>
/// This does not move anybody: the plan's place is the record of where the beat happened, and the committed presence is the
/// record of where the cast is. The disagreement IS the finding - a beat whose bound agents are mostly somewhere else and which
/// brings nobody there is a beat staged on a map the engine no longer has. It is journaled by name so the next location fix has
/// evidence instead of a story.
/// </para>
/// </summary>
public static class LocationAgreement
{
    /// <summary>The named deviation a plan/state place disagreement carries.</summary>
    public const string Code = "DRAMA-STG-023";

    /// <summary>
    /// The agents who are elsewhere than the beat's place, when MORE of the bound cast is elsewhere than there - or null when the
    /// plan and the state agree, or when the beat brings them in (an arrival explains the difference and is not a defect).
    /// </summary>
    public static IReadOnlyList<string> Disagree(
        IReadOnlyList<string> boundAgentIds,
        string sceneLocationId,
        IReadOnlyDictionary<string, string?> committedLocations,
        IReadOnlyCollection<string> arrivedAgentIds)
    {
        ArgumentNullException.ThrowIfNull(boundAgentIds);
        ArgumentNullException.ThrowIfNull(committedLocations);
        ArgumentNullException.ThrowIfNull(arrivedAgentIds);

        var here = 0;
        var elsewhere = new List<string>();
        foreach (var agentId in boundAgentIds)
        {
            if (arrivedAgentIds.Contains(agentId))
            {
                // The beat's own movement brings them: the state will agree once it commits.
                here++;
                continue;
            }

            if (!committedLocations.TryGetValue(agentId, out var location) || string.IsNullOrWhiteSpace(location))
            {
                // No committed location is not a disagreement: a genesis-fresh agent has nowhere to be wrong about.
                here++;
                continue;
            }

            if (string.Equals(location, sceneLocationId, StringComparison.Ordinal))
            {
                here++;
            }
            else
            {
                elsewhere.Add(agentId);
            }
        }

        return elsewhere.Count > here ? elsewhere : [];
    }

    /// <summary>The journaled sentence, naming the place, the agents and where they actually are.</summary>
    public static string Evidence(
        IReadOnlyList<string> elsewhere,
        string sceneLocationId,
        IReadOnlyDictionary<string, string?> committedLocations,
        IReadOnlyDictionary<string, string> displayNames)
    {
        var details = new List<string>(elsewhere.Count);
        foreach (var agentId in elsewhere)
        {
            var name = displayNames.TryGetValue(agentId, out var display) && !string.IsNullOrWhiteSpace(display)
                ? display
                : agentId;
            var where = committedLocations.TryGetValue(agentId, out var location) ? location : "(nowhere)";
            details.Add($"{name} in '{where}'");
        }

        return $"{Code} locationDisagreement: the beat happens in '{sceneLocationId}' but most of its bound cast is elsewhere "
            + $"({string.Join(", ", details)}), and the beat brings none of them there. The plan keeps its own place and the "
            + "state keeps the committed one; this is the record that the map and the page disagree, and the next beat is planned "
            + "from a place the cast has left.";
    }
}
