namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-168 (operator-approved): urgency with one reaction per round. Every agent proposes; the scheduler plays the
/// highest utility proposal whose agent has not already acted this round. The round is the caller's bookkeeping
/// (it resets when every agent has proposed or the encounter stage changes); this type only answers "who plays next".
/// </summary>
public static class TurnScheduler
{
    public static AgentProposal? Next(
        IReadOnlyList<AgentProposal> proposals,
        IReadOnlyCollection<string> agentsActedThisRound)
    {
        ArgumentNullException.ThrowIfNull(proposals);
        ArgumentNullException.ThrowIfNull(agentsActedThisRound);

        return proposals
            .Where(proposal => !agentsActedThisRound.Contains(proposal.AgentId, StringComparer.Ordinal))
            .OrderByDescending(proposal => proposal.Utility)
            .ThenByDescending(proposal => proposal.Urgency)
            .FirstOrDefault();
    }
}
