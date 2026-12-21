using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>One group beat's journal record: the fact it wrote and the line the commit log prints.</summary>
public sealed record GroupPassResult(Fact Fact, string Detail);

/// <summary>
/// GROUP SCENES at the commit boundary (2026-11-23, THEME-MODEL §2 "Group is not a theme — it is a scene shape").
/// <para>
/// A three-principal beat declares its participants (<see cref="Storylet.GroupParticipants"/>); this pass writes the one
/// fact that says WHO WAS ACTUALLY IN THE ROOM: <c>group-scene(a, b, c)</c>, naming the declared participants that are
/// bound and co-located in the beat's recorded scene. It is engine-written for three reasons:
/// </para>
/// <list type="number">
/// <item>it is a reading of the room, not of the act — the act's own effects already describe what happened, and a
/// content-written "who was present" would be a second, authorable version of the truth;</item>
/// <item>the scene boundary opens ONE encounter for the group from it (a group open instead of one open per pair), so the
/// presenter of the fact is what makes the encounter identity right by construction;</item>
/// <item>a replay reads the journaled fact and never re-derives presence — the same rule as every other engine pass.</item>
/// </list>
/// <para>
/// A participant the beat declares but the beat does NOT put in the room (the excluded husband waiting in the hall) is not
/// named: the exclusion is written by the act as <c>excluded</c>, and this fact is about the room he is outside of. If
/// fewer than three declared participants are in the room the beat is not a group scene and nothing is written; the
/// selector's placement rule should make that impossible, and the boundary then falls back to the per-pair reading.
/// </para>
/// </summary>
public static class GroupPass
{
    public const string FactType = SceneBoundary.GroupFactType;

    public static GroupPassResult? Apply(
        DramaState state,
        Storylet storylet,
        StepPlan plan,
        IReadOnlyList<MoveUpdate> moves,
        Func<string> nextFactId)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(storylet);
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(moves);
        ArgumentNullException.ThrowIfNull(nextFactId);

        if (!GroupSceneRules.IsDeclared(storylet))
        {
            return null;
        }

        var participants = new List<string>(3);
        foreach (var role in GroupSceneRules.Participants(storylet))
        {
            if (!plan.RoleBindings.TryGetValue(role, out var agentId))
            {
                continue;
            }

            if (!string.Equals(PostLocation(state, moves, agentId), plan.SceneLocationId, StringComparison.Ordinal))
            {
                continue;
            }

            if (!participants.Contains(agentId, StringComparer.Ordinal))
            {
                participants.Add(agentId);
            }
        }

        if (participants.Count < 3)
        {
            return null;
        }

        var args = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["a"] = participants[0],
            ["b"] = participants[1],
            ["c"] = participants[2],
        };
        for (var index = 3; index < participants.Count; index++)
        {
            args[((char)('c' + index - 2)).ToString()] = participants[index];
        }

        var fact = new Fact(
            nextFactId(),
            FactType,
            args,
            StateCommitter.Provenance,
            FactChannels.Public,
            Truth: true,
            plan.ClockEnd,
            plan.StepIndex,
            IsMilestone: false,
            PlannedCheckId: null,
            EvidenceSpan: null);

        return new GroupPassResult(fact, string.Join(",", participants));
    }

    private static string? PostLocation(DramaState state, IReadOnlyList<MoveUpdate> moves, string agentId)
    {
        string? location = state.Agents.TryGetValue(agentId, out var agent) ? agent.LocationId : null;
        foreach (var move in moves)
        {
            if (string.Equals(move.AgentId, agentId, StringComparison.Ordinal))
            {
                location = move.LocationId;
            }
        }

        return location;
    }
}
