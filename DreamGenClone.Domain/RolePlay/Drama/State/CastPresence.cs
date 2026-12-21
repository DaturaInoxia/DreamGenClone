using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Domain.RolePlay.Drama.State;

/// <summary>
/// ARCHITECTURE-V2 section 16.1 rule 6 (added 2026-11-10, widened 2026-11-17): the committed-state guard that would have
/// caught the party of ghosts.
/// <para>
/// Session <c>3b52193b-96f6-4dd5-a29e-4a307195c101</c> read "they left the room" as "they left the story": every
/// principal was <c>LocationId</c> null from step 2 onward, 82 of about 116 candidates failed eligibility with
/// <c>presence:scene</c>, and the engine kept committing ambient/world beats with nobody to cast. Nothing noticed.
/// </para>
/// <para>
/// Session <c>a227cf3b-e60d-42de-aabc-7a9c8884655c</c> then showed the guard was too narrow: only Becky and Ken were
/// taken off stage while Dean stayed, so "every principal is off stage" never held, and ten beats of world/background
/// activity followed. The dangerous shape is not the empty stage - it is a principal the story currently depends on
/// leaving it. So the guard now also names every off-stage principal bound to an ACTIVE arc (an <see cref="ArcInstance"/>
/// with no <see cref="ArcInstance.Basin"/>), and keeps the original every-principal case.
/// </para>
/// <para>
/// The invariant is narrow on purpose: a committed state may legitimately leave every principal off stage at the very
/// end of a story, so this is a WARNING, never a step failure. It exists so the shape can never be silent. The check is
/// over the setup's non-background cast - <see cref="CastMember.Principal"/> - because a scenario's story is about its
/// principals.
/// </para>
/// <para>Pure: no I/O, no clock, no randomness.</para>
/// </summary>
public static class CastPresence
{
    /// <summary>
    /// The principal agent ids off stage that the guard must name, in cast order: EVERY principal when the whole
    /// principal cast is off stage (the original case), otherwise only those bound to an active arc - the characters the
    /// story currently depends on. Empty when no principal is off stage, when a setup declares no principal, and when an
    /// off-stage principal is bound to no active arc (a story may legitimately stage someone else for a beat). An agent
    /// missing from the state counts as off stage: the committed state cannot stage them.
    /// <para>
    /// "Bound to an active arc" is available at the commit boundary: <see cref="DramaState.Arcs"/> is the post-step arc
    /// list (arc recognition runs inside the commit), <see cref="ArcInstance.Basin"/> is null while the arc is in
    /// progress, and <see cref="ArcInstance.Bindings"/> values are agent ids.
    /// </para>
    /// </summary>
    public static IReadOnlyList<string> PrincipalsOffStage(
        DramaState state,
        IReadOnlyList<CastMember> cast,
        IReadOnlyList<ArcInstance> arcs)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(cast);
        ArgumentNullException.ThrowIfNull(arcs);

        var principals = new List<string>();
        foreach (var member in cast)
        {
            if (member.Principal)
            {
                principals.Add(member.AgentId);
            }
        }

        if (principals.Count == 0)
        {
            return [];
        }

        var offStage = new List<string>(principals.Count);
        foreach (var agentId in principals)
        {
            if (!state.Agents.TryGetValue(agentId, out var agent) || agent.LocationId is null)
            {
                offStage.Add(agentId);
            }
        }

        if (offStage.Count == 0)
        {
            return [];
        }

        // The original, still-kept case: an ending may legitimately empty the stage, but the shape is never silent.
        if (offStage.Count == principals.Count)
        {
            return offStage;
        }

        var arcBound = new HashSet<string>(StringComparer.Ordinal);
        foreach (var arc in arcs)
        {
            if (arc.Basin is not null)
            {
                continue;
            }

            foreach (var agentId in arc.Bindings.Values)
            {
                arcBound.Add(agentId);
            }
        }

        if (arcBound.Count == 0)
        {
            return [];
        }

        var endangered = new List<string>(offStage.Count);
        foreach (var agentId in offStage)
        {
            if (arcBound.Contains(agentId))
            {
                endangered.Add(agentId);
            }
        }

        return endangered;
    }

    /// <summary>
    /// The old, narrower predicate: the principal agent ids off stage WHEN EVERY principal is off stage; empty otherwise.
    /// Kept so the all-principals case can be told apart from the arc-bound case when the guard words its evidence.
    /// </summary>
    public static IReadOnlyList<string> AllPrincipalsOffStage(DramaState state, IReadOnlyList<CastMember> cast)
        => PrincipalsOffStage(state, cast, []);
}
