using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Domain.RolePlay.Drama.State;

/// <summary>
/// ARCHITECTURE-V2 section 16.1 rule 6 (added 2026-11-10): the committed-state guard that would have caught the party of
/// ghosts.
/// <para>
/// Session <c>3b52193b-96f6-4dd5-a29e-4a307195c101</c> read "they left the room" as "they left the story": every
/// principal was <c>LocationId</c> null from step 2 onward, 82 of about 116 candidates failed eligibility with
/// <c>presence:scene</c>, and the engine kept committing ambient/world beats with nobody to cast. Nothing noticed.
/// </para>
/// <para>
/// The invariant is narrow on purpose: a committed state may legitimately leave every principal off stage at the very
/// end of a story, so this is a WARNING, never a step failure. It exists so the shape can never be silent. The check is
/// over the setup's non-background cast - <see cref="CastMember.Principal"/> - because a scenario's story is about its
/// principals; a background-only stage is the pathological end state this looks for.
/// </para>
/// <para>Pure: no I/O, no clock, no randomness.</para>
/// </summary>
public static class CastPresence
{
    /// <summary>
    /// The principal agent ids that are off stage WHEN EVERY principal is off stage; empty when at least one principal is
    /// still on stage, and empty for a setup that declares no principal (nothing to warn about). An agent missing from the
    /// state counts as off stage: the committed state cannot stage them.
    /// </summary>
    public static IReadOnlyList<string> AllPrincipalsOffStage(DramaState state, IReadOnlyList<CastMember> cast)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(cast);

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

        return offStage.Count == principals.Count ? offStage : [];
    }
}
