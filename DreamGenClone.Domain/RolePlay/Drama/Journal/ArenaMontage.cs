using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>
/// A PASS's low-resolution record (STEP 11, TIME-AND-OCCASIONS §3.4/§3.5): the facts it writes and the one sentence it
/// contributes. It is the commit boundary's half of the chooser's verdict, and it writes at most two facts — the
/// activity's own record and, when somebody was there, who took part — so a later beat can say "the meal happened"
/// without the meal ever having been played.
/// <para>
/// <b>Why these facts and not the beat's effects.</b> A pass is not a storylet's beat: nothing about it was drawn,
/// checked or rendered, so no content effect can produce it. The two facts are derived from the timetable and the room
/// exactly as <see cref="ArenaPass"/>'s room facts are — the engine writes them because only the engine knows which
/// activity the clock just walked through.
/// </para>
/// <para>
/// <b>Replay.</b> The facts are committed with the montage step and journaled in its <c>FactsJson</c>, so replay applies
/// them without re-running the chooser; the chooser's own verdict is journaled on the plan
/// (<see cref="StepPlan.ArenaChoice"/>).
/// </para>
/// </summary>
public static class ArenaMontage
{
    /// <summary>The fact type a PASS writes: the activity happened, at low resolution.</summary>
    public const string PassedFactType = "activity-passed";

    /// <summary>The fact type a SKIP writes: the activity did not happen.</summary>
    public const string SkippedFactType = "activity-skipped";

    /// <summary>The one activity fact a pass reuses for "who was where" (it already exists for the movement beats).</summary>
    public const string JoinedActivityFactType = "joined-activity";

    /// <summary>
    /// The synthetic storylet a montage step commits under. A montage has no catalog entry — nothing was selected — so
    /// the plan names this engine id, and the retry path refuses to re-render a plan under it by name.
    /// </summary>
    public const string MontageStoryletId = "engine.arena-montage";

    /// <summary>
    /// The montage's own storylet payload: a World beat with no roles, no checks, no effects and no contract clauses.
    /// The facts come from <see cref="Facts"/> instead — a montage's effects are its facts — and the empty payload is
    /// what makes the commit stage write nothing else (no perception, no milestone, no boundary, no finish).
    /// </summary>
    public static StoryletEntry Storylet() => new(
        MontageStoryletId,
        0,
        new Storylet(
            Initiator: new StoryletInitiator(null, true),
            Duration: new MinuteRange(0, 0),
            Gap: new MinuteRange(0, 0),
            Intention: null,
            Roles: [],
            Preconditions: "true",
            Interest: "0",
            Tags: ["content:montage"],
            Checks: [],
            Effects: [],
            Contract: new StoryletContract([], [], "The sentence is the whole beat.", []),
            Tempo: "tempo.steady",
            IntensityBand: new IntensityBand(1, 1),
            Cooldown: new StoryletCooldown(null, 1, new StoryletScope()),
            Milestones: [],
            ClosesBasins: null));

    /// <summary>
    /// The facts a verdict writes:
    /// <list type="bullet">
    /// <item><b>pass</b> — always <c>activity-passed(activity, place, minutes)</c>; plus, when an expected cast role was
    /// at the place, <c>joined-activity(a, activity)</c> naming who took part ("who was where"). One or two facts,
    /// never zero, never three.</item>
    /// <item><b>skip</b> — <c>activity-skipped(activity, place, reason)</c> on the FIRST skip of that activity only, so a
    /// beat-by-beat re-read of the same closed activity does not flood the store. <see cref="ArenaCard.FirstTime"/> is
    /// the journal's answer to "is this the first", read from the committed plans.</item>
    /// <item><b>play / deviate</b> — nothing: the beat's own commit is the record.</item>
    /// </list>
    /// </summary>
    public static IReadOnlyList<Fact> Facts(
        ArenaCard card,
        int clockMinute,
        int stepIndex,
        IReadOnlyCollection<AgentRuntime> agents,
        Func<string> nextFactId)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(agents);
        ArgumentNullException.ThrowIfNull(nextFactId);

        var facts = new List<Fact>(2);
        switch (card.Verdict)
        {
            case ArenaVerdict.Pass:
                facts.Add(EngineFact(
                    PassedFactType,
                    new SortedDictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["activity"] = card.ActivityId,
                        ["place"] = card.LocationId,
                        ["minutes"] = card.MinutesToClose,
                    },
                    clockMinute,
                    stepIndex,
                    nextFactId));
                var actor = Participating(card, agents);
                if (actor is not null)
                {
                    facts.Add(EngineFact(
                        JoinedActivityFactType,
                        new SortedDictionary<string, object>(StringComparer.Ordinal)
                        {
                            ["a"] = actor.AgentId,
                            ["activity"] = card.Label,
                        },
                        clockMinute,
                        stepIndex,
                        nextFactId));
                }

                return facts;

            case ArenaVerdict.Skip:
                if (!card.FirstTime)
                {
                    return facts;
                }

                facts.Add(EngineFact(
                    SkippedFactType,
                    new SortedDictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["activity"] = card.ActivityId,
                        ["place"] = card.LocationId,
                        ["reason"] = card.Reason,
                    },
                    clockMinute,
                    stepIndex,
                    nextFactId));
                return facts;

            default:
                return facts;
        }
    }

    /// <summary>
    /// The one character a pass names as having taken part: the ordinal-first expected role that is at the activity's
    /// place, resolved to its agent. Deterministic (roles in the arena's declared order, agents ordinal), so two runs of
    /// the same night write the same fact.
    /// </summary>
    public static AgentRuntime? Participating(ArenaCard card, IReadOnlyCollection<AgentRuntime> agents)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(agents);

        if (card.PresentRoles is not { Count: > 0 } present)
        {
            return null;
        }

        SortedDictionary<string, AgentRuntime> byId = new(StringComparer.Ordinal);
        foreach (var agent in agents)
        {
            byId[agent.AgentId] = agent;
        }

        foreach (var role in present)
        {
            var name = string.Equals(role, ArenaSchedule.GuestsRole, StringComparison.Ordinal)
                ? ArenaSchedule.BackgroundRole
                : role;
            foreach (var agent in byId.Values)
            {
                if (DramaRoles.SlotMatches(name, agent.Role)
                    && string.Equals(agent.LocationId, card.LocationId, StringComparison.Ordinal))
                {
                    return agent;
                }
            }
        }

        return null;
    }

    private static Fact EngineFact(
        string factTypeId,
        SortedDictionary<string, object> args,
        int clockMinute,
        int stepIndex,
        Func<string> nextFactId)
        => new(
            nextFactId(),
            factTypeId,
            args,
            StateCommitter.Provenance,
            FactChannels.Public,
            true,
            clockMinute,
            stepIndex,
            false,
            null,
            null);
}
