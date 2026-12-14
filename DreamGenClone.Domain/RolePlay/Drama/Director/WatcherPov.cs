using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-316 (the watcher's POV in the Covert channel, operator 2026-12-11): WHO is watching an act beat, if anyone.
/// <para>
/// <b>What this answers.</b> On a beat where the concealed husband is in the place the act happens in and can see at
/// least one of its participants, he is the watcher and the engine appends a rendering position for him after the
/// pair's: the pair's act is the public scene, <b>his</b> view of it is his <c>&lt;covert id="watch"&gt;</c>, and how it
/// lands is his <c>&lt;private&gt;</c>. The predicate exists so the answer is computed once and read by every caller.
/// </para>
/// <para>
/// <b>What this must NEVER do.</b> It must not feed the PAIR's plan. The operator's ruling (2026-12-11) is that an
/// <c>act.*</c> beat is watcher-independent: "there should be no difference wheather there is a watcher or not … as far
/// as they know they are fully private". So this value decides only whether the watcher position is appended (and its
/// contract); it may not change the scene location, the frame, the scene kind, the scene brief, the word band or the
/// pair's contracts. The pair believe he is somewhere else because the state says so
/// (<see cref="Rendering.BelievedPresenceBuilder"/>: a concealed agent is never sighted), not because the engine
/// arranges their beat around him.
/// </para>
/// <para>
/// <b>Why each condition is there</b>:
/// </para>
/// <list type="number">
/// <item>there is a husband in the cast (the POV is his; no other agent has one);</item>
/// <item>he is <c>concealed</c> — hiding himself, not the pair under a <c>cover</c> (a dyad cover hides BOTH of them
/// and grants no third party cover, so a covered pair is not visible to him at all);</item>
/// <item>he is in the beat's recorded place (the engine models no sightline beyond co-location; a room-graph vantage
/// exists only for the facade check);</item>
/// <item>he perceives at least one participant (<see cref="ConcealmentState.Perceives"/>): a pair under their own
/// cover is not visible to him, which is the point of the two concealment fact types;</item>
/// <item>the beat is an ENCOUNTER beat — it writes an <c>intimacy-step</c> or a <c>finish</c>, the same evidence set
/// <see cref="Journal.WatcherPass.EvidenceFactTypes"/> uses. Any other beat is not something he can be shown
/// witnessing;</item>
/// <item>the beat does not already render the husband: on his own beats (<c>conceal.watcher.*</c>, <c>watch.*</c>) he
/// already owns the position and the scene is his.</item>
/// </list>
/// <para>
/// The cast CONTROL is not a condition here: whether a covert segment can be produced for him is the caller's
/// decision (an operator-controlled husband's text is public and the verifier does not parse his channels), and
/// keeping it out of this pure predicate leaves the two questions separately testable.
/// </para>
/// <para>Pure: the state, the place, the beat's payload, the bindings and the concealment are everything. No clock, no
/// randomness, no I/O, no name of any preset or archetype.</para>
/// </summary>
public static class WatcherPov
{
    /// <summary>
    /// The agent who watches this beat, or null. See the class remarks for the conditions and for why the value must
    /// never feed the pair's plan.
    /// </summary>
    public static string? AgentId(
        DramaState state,
        string sceneLocationId,
        StoryletEntry storylet,
        IReadOnlyDictionary<string, string> bindings,
        ConcealmentState concealment)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentException.ThrowIfNullOrWhiteSpace(sceneLocationId);
        ArgumentNullException.ThrowIfNull(storylet);
        ArgumentNullException.ThrowIfNull(bindings);
        ArgumentNullException.ThrowIfNull(concealment);

        var husband = HusbandAgentId(state);
        if (husband is null)
        {
            return null;
        }

        if (!state.Agents.TryGetValue(husband, out var watcher))
        {
            return null;
        }

        // (2) He hides himself. A dyad `cover` conceals the pair together and is not his hiding place.
        if (!concealment.IsConcealed(husband))
        {
            return null;
        }

        // (3) He is in the beat's place. No cross-room sightline exists in the state model.
        if (!string.Equals(watcher.LocationId, sceneLocationId, StringComparison.Ordinal))
        {
            return null;
        }

        // (5) The beat is worth watching: it stages the encounter itself.
        if (!IsEncounterBeat(storylet.Payload))
        {
            return null;
        }

        // (6) He is not one of the beat's own rendering roles (on his own beats the scene is already his).
        foreach (var role in storylet.Payload.Roles)
        {
            if (role.Renders && string.Equals(role.Name, DramaRoles.Husband, StringComparison.Ordinal))
            {
                return null;
            }
        }

        // (4) He can see someone in it.
        return SeesAParticipant(husband, bindings, state, concealment) ? husband : null;
    }

    /// <summary>
    /// The cast's husband (role <see cref="DramaRoles.Husband"/>), or null when the cast has none. The first by agent-id
    /// order, so the answer is deterministic even in a malformed cast that names two husbands.
    /// </summary>
    public static string? HusbandAgentId(DramaState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        string? husband = null;
        foreach (var agent in state.Agents.Values)
        {
            if (!string.Equals(agent.Role, DramaRoles.Husband, StringComparison.Ordinal))
            {
                continue;
            }

            if (husband is null || string.CompareOrdinal(agent.AgentId, husband) < 0)
            {
                husband = agent.AgentId;
            }
        }

        return husband;
    }

    /// <summary>
    /// True when the storylet stages the encounter itself: any branch (the beat's own effects or a check outcome's)
    /// writes an <c>intimacy-step</c> or a <c>finish</c>. The same two fact types are the watcher pass's evidence, so
    /// "he can watch it" and "the engine records the watching" cannot disagree about what counts as the act.
    /// </summary>
    public static bool IsEncounterBeat(Storylet storylet)
    {
        ArgumentNullException.ThrowIfNull(storylet);

        if (WritesEncounterFact(storylet.Effects))
        {
            return true;
        }

        foreach (var check in storylet.Checks)
        {
            foreach (var outcome in check.Outcomes)
            {
                if (WritesEncounterFact(outcome.Effects))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool WritesEncounterFact(IReadOnlyList<string> effects)
    {
        foreach (var effect in effects)
        {
            // The authored CEL shape is `fact('intimacy-step', {...})` / `fact('finish', {...})`; the closing quote is
            // what keeps `finish-resolved` and `finish-facial` from matching.
            if (effect.Contains("fact('intimacy-step'", StringComparison.Ordinal)
                || effect.Contains("fact('finish'", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// True when the concealed husband perceives at least one of the beat's bound participants (the wife or any other
    /// man the beat bound). An unbound participant, or one absent from the state, is not evidence of sight.
    /// </summary>
    private static bool SeesAParticipant(
        string husband,
        IReadOnlyDictionary<string, string> bindings,
        DramaState state,
        ConcealmentState concealment)
    {
        foreach (var pair in bindings)
        {
            if (!string.Equals(pair.Key, DramaRoles.Wife, StringComparison.Ordinal) && !DramaRoles.IsOtherMan(pair.Key))
            {
                continue;
            }

            if (!state.Agents.ContainsKey(pair.Value))
            {
                continue;
            }

            if (concealment.Perceives(husband, pair.Value))
            {
                return true;
            }
        }

        return false;
    }
}
