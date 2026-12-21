using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>
/// One beat's arena bookkeeping: the facts the pass wrote and the transition it recorded. <see cref="Detail"/> is the
/// one-line journal entry, so the commit log says <c>arena gathered:(wife,other,husband)@living-room</c> instead of
/// silently gaining facts.
/// </summary>
public sealed record ArenaPassResult(
    IReadOnlyList<Fact> Facts,
    bool GatheredWritten,
    bool BothAbsentWritten,
    string Detail);

/// <summary>
/// THE PARTY AS CONCURRENT ARENAS at the commit boundary (2026-11-23). Two facts are about the ROOM rather than about a
/// beat's own action, and neither can be written by a content effect because both are derived from where everyone is
/// after the beat:
/// <list type="bullet">
/// <item><c>gathered(wife, other, husband)</c> — the three are in one room. A beat may write it explicitly (the arrival
/// and the gather-back do), and this pass writes it for any beat that brought them together without saying so, ON THE
/// TRANSITION only (false → true): "the three are in one room" is a state, and a fact per beat would flood the store.
/// It is the state the arrival beat no-repeats on and the movement beats gate on, so it must be true however they got
/// there.</item>
/// <item><c>both-absent(wife, husband)</c> — the couple are BOTH away from the party's social rooms while the party is
/// still going on. A place is social at this minute when a LIVE arena tagged <c>social</c> names it
/// (<see cref="ArenaSchedule.SocialTag"/>), so the rule is data, not a hardcoded room list. Written on the transition
/// into absence, never while they are both still among the guests, and never when no social arena is live (the dead
/// hours, when everyone has gone to bed, are not an absence anybody would notice). It is the fact discovery reads.</item>
/// </list>
/// <para>
/// Both readings use the WORKING locations after the beat's own moves, so a beat that walks the wife into the den writes
/// the absence in the same commit that created it. The pre-step reading comes from the committed state (the same postures
/// the committer started from), which is what makes "on the transition" exact and replayable: replay applies the
/// journaled facts and never re-derives this pass.
/// </para>
/// </summary>
public static class ArenaPass
{
    public const string GatheredFactType = "gathered";

    public const string BothAbsentFactType = "both-absent";

    private const string WifeRole = "wife";

    private const string HusbandRole = "husband";

    private const string OtherRole = "other";

    /// <summary>
    /// The pass. <paramref name="state"/> is the PRE-step state (its agent locations are the committed pre-beat map) and
    /// <paramref name="moves"/> is every movement the beat committed, in order — the same list the committer's state
    /// composition applies, which is why it is read instead of the committer's working map: a <c>move</c>/<c>move_to</c>
    /// EFFECT moves the character in the committed state, so the room reading must see it too. A scenario with no live
    /// arenas is a no-op for <c>both-absent</c> (it needs a live social arena); <c>gathered</c> follows the trio
    /// regardless, because it is about the room and not about the schedule.
    /// </summary>
    public static ArenaPassResult? Apply(
        DramaState state,
        IReadOnlyList<Fact> stepFacts,
        StepPlan plan,
        IReadOnlyList<ActivityArena>? liveArenas,
        IReadOnlyList<MoveUpdate> moves,
        Func<string> nextFactId)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(stepFacts);
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(moves);
        ArgumentNullException.ThrowIfNull(nextFactId);

        // The post-beat map: the committed locations with every move applied in order (last wins), exactly as the state
        // composition will apply them.
        var postLocations = new SortedDictionary<string, string?>(StringComparer.Ordinal);
        foreach (var pair in state.Agents)
        {
            postLocations[pair.Key] = pair.Value.LocationId;
        }

        foreach (var move in moves)
        {
            postLocations[move.AgentId] = move.LocationId;
        }

        string? wifeId = null;
        string? husbandId = null;
        // MULTIPLE OTHER MEN (2026-11-23): the arena bookkeeping names ONE other man in its gathered/both-absent facts.
        // With a pool, the man it names is the one who is actually in her social room after the beat, else the first in
        // ordinal id order — deterministic, and never whichever suitor the cast happened to list last.
        var otherIds = new List<string>();
        foreach (var agent in state.Agents.Values)
        {
            if (string.Equals(agent.Role, WifeRole, StringComparison.Ordinal))
            {
                wifeId = agent.AgentId;
            }
            else if (string.Equals(agent.Role, HusbandRole, StringComparison.Ordinal))
            {
                husbandId = agent.AgentId;
            }
            else if (DramaRoles.IsOtherMan(agent.Role))
            {
                otherIds.Add(agent.AgentId);
            }
        }

        otherIds.Sort(StringComparer.Ordinal);
        var otherId = otherIds.Count == 0 ? null : otherIds[0];
        if (wifeId is not null)
        {
            foreach (var candidate in otherIds)
            {
                if (string.Equals(PostLocation(postLocations, candidate), PostLocation(postLocations, wifeId), StringComparison.Ordinal))
                {
                    otherId = candidate;
                    break;
                }
            }
        }

        var facts = new List<Fact>();
        var notes = new List<string>();
        var gathered = false;
        var bothAbsent = false;

        if (wifeId is not null && husbandId is not null && otherId is not null)
        {
            var preWife = LocationOf(state, wifeId);
            var preHusband = LocationOf(state, husbandId);
            var preOther = LocationOf(state, otherId);
            var postWife = PostLocation(postLocations, wifeId);
            var postHusband = PostLocation(postLocations, husbandId);
            var postOther = PostLocation(postLocations, otherId);

            var wasTogether = AllSameRoom(preWife, preHusband, preOther);
            var isTogether = AllSameRoom(postWife, postHusband, postOther);
            if (isTogether && !wasTogether && !Wrote(stepFacts, GatheredFactType))
            {
                facts.Add(EngineFact(
                    GatheredFactType,
                    new SortedDictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["a"] = wifeId,
                        ["b"] = otherId,
                        ["c"] = husbandId,
                    },
                    plan,
                    nextFactId));
                gathered = true;
                notes.Add($"gathered:{postWife}");
            }

            var social = SocialLocations(liveArenas);
            if (social.Count > 0
                && preWife is not null
                && preHusband is not null
                && postWife is not null
                && postHusband is not null)
            {
                var wasAbsent = !social.Contains(preWife) && !social.Contains(preHusband);
                var isAbsent = !social.Contains(postWife) && !social.Contains(postHusband);
                if (isAbsent && !wasAbsent && !Wrote(stepFacts, BothAbsentFactType))
                {
                    facts.Add(EngineFact(
                        BothAbsentFactType,
                        new SortedDictionary<string, object>(StringComparer.Ordinal)
                        {
                            ["a"] = wifeId,
                            ["b"] = husbandId,
                        },
                        plan,
                        nextFactId));
                    bothAbsent = true;
                    notes.Add("both-absent");
                }
            }
        }

        if (facts.Count == 0)
        {
            return null;
        }

        return new ArenaPassResult(facts, gathered, bothAbsent, string.Join(",", notes));
    }

    /// <summary>The places a live arena tagged <c>social</c> names at this minute.</summary>
    public static HashSet<string> SocialLocations(IReadOnlyList<ActivityArena>? liveArenas)
    {
        var places = new HashSet<string>(StringComparer.Ordinal);
        if (liveArenas is null)
        {
            return places;
        }

        foreach (var arena in liveArenas)
        {
            if (ArenaSchedule.IsSocial(arena))
            {
                places.Add(arena.LocationId);
            }
        }

        return places;
    }

    private static bool AllSameRoom(string? a, string? b, string? c)
        => a is not null
            && string.Equals(a, b, StringComparison.Ordinal)
            && string.Equals(a, c, StringComparison.Ordinal);

    private static bool Wrote(IReadOnlyList<Fact> stepFacts, string factTypeId)
    {
        foreach (var fact in stepFacts)
        {
            if (string.Equals(fact.FactTypeId, factTypeId, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static string? LocationOf(DramaState state, string agentId)
        => state.Agents.TryGetValue(agentId, out var agent) ? agent.LocationId : null;

    private static string? PostLocation(IReadOnlyDictionary<string, string?> postLocations, string agentId)
        => postLocations.TryGetValue(agentId, out var location) ? location : null;

    private static Fact EngineFact(string factTypeId, SortedDictionary<string, object> args, StepPlan plan, Func<string> nextFactId)
        => new(
            nextFactId(),
            factTypeId,
            args,
            StateCommitter.Provenance,
            FactChannels.Public,
            true,
            plan.ClockEnd,
            plan.StepIndex,
            false,
            null,
            null);
}
