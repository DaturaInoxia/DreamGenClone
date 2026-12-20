using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-168: what the director reads for one beat. The candidates are the selector's ELIGIBLE report rows (so the world
/// has already filtered the illegal actions); the storylets resolve the initiator role; the agents supply the
/// dimensions the policy reads; the place and the co-located agents are the manager's hard conditions.
/// </summary>
public sealed record AgentTurnInput(
    IReadOnlyList<StoryletEntry> Storylets,
    IReadOnlyList<EligibilityCandidate> Candidates,
    IReadOnlyList<AgentRuntime> Agents,
    string PlaceUndressLimit,
    IReadOnlyList<string> CoLocatedAgentIds,
    EncounterIntent Intent,
    EncounterPhase Phase = EncounterPhase.None,
    /// <summary>D-462: the act currently open in the encounter, so the agent policy can prefer continuing/escalating it.</summary>
    string? OpenActCode = null,
    /// <summary>D-476: the open act's tone (the newest act-register kind), so the policy can continue the register.</summary>
    string? OpenActRegister = null,
    /// <summary>
    /// D-466: the other man is explicitly away for the return/compose (Settling) part of the post-encounter window. An
    /// agent-initiated beat that binds him is blocked; a world beat may bring him back for the world; the absence ends
    /// with the world/realization and is never permanent.
    /// </summary>
    bool OtherManAway = false);

/// <summary>D-178: one candidate the manager filtered out before the proposal, with the condition it failed.</summary>
public sealed record AgentBlocked(string AgentId, string StoryletId, string Condition);

/// <summary>The director's decision: the chosen proposal (or none), the manager's verdict, every proposal, and what the
/// manager blocked before the proposal (so an empty proposal list is explainable).</summary>
public sealed record AgentTurn(
    AgentProposal? Proposal,
    EncounterVerdict? Verdict,
    IReadOnlyList<AgentProposal> Proposals,
    IReadOnlyList<AgentBlocked>? Blocked = null,
    EncounterIntent? Intent = null);

/// <summary>
/// THE AGENT DIRECTOR (D-168, bridge slice): turns the selector's eligible candidates into per-agent proposals, runs
/// the urgency scheduler, and lets the manager veto a hard-condition break. It does not choose the storylet; the
/// agents propose, the scheduler plays, the manager vetoes. The selector becomes the resolver of this decision.
/// </summary>
public static class AgentDirector
{
    /// <summary>D-168: the journal record of a decision, for the step plan.</summary>
    public static AgentTurnJournal Journal(AgentTurn turn, IReadOnlySet<string>? roundActed = null)
    {
        ArgumentNullException.ThrowIfNull(turn);
        return new AgentTurnJournal(
            turn.Proposals
                .Select(proposal => new AgentProposalRecord(
                    proposal.AgentId,
                    proposal.Goal.Kind,
                    proposal.Candidate.Entry.Id,
                    proposal.Utility,
                    proposal.Urgency))
                .ToList(),
            turn.Proposal?.AgentId,
            turn.Proposal?.Candidate.Entry.Id,
            turn.Verdict?.Allowed,
            turn.Verdict?.FailedCondition,
            Intent: turn.Intent,
            Unmet: turn.Verdict?.Unmet,
            IntentMatch: turn.Verdict?.IntentMatch,
            Blocked: turn.Blocked?
                .Select(blocked => new AgentBlockedRecord(blocked.AgentId, blocked.StoryletId, blocked.Condition))
                .ToList(),
            // D-223: the round the scheduler excluded from, so the panel can show why this agent played. An EMPTY list is
            // meaningful (the round reset); null means the caller did not supply one (a pre-D-223 caller).
            RoundActed: roundActed?.OrderBy(id => id, StringComparer.Ordinal).ToList());
    }

    public static AgentTurn Decide(
        AgentTurnInput input,
        IReadOnlySet<string>? agentsActedThisRound = null,
        decimal managerBias = 1m,
        IReadOnlySet<string>? displayConsumedFamilies = null,
        IReadOnlyDictionary<string, decimal>? agentTiebreaks = null)
    {
        ArgumentNullException.ThrowIfNull(input);

        var entries = input.Storylets.ToDictionary(entry => entry.Id, StringComparer.Ordinal);
        var agents = input.Agents.ToDictionary(agent => agent.AgentId, StringComparer.Ordinal);
        var byAgent = new Dictionary<string, List<AgentCandidate>>(StringComparer.Ordinal);
        var blockedCandidates = new List<AgentBlocked>();

        // Â§12: ActAvailable is the ACTUAL candidate pool the agent received, never the act chain's separate count. It is
        // the ladder/finish law, not the display: the display is the encounter's ENTRY (the cover/seduction), so counting
        // it as "an act is available" made every non-act â€” including the other man's pursuit â€” non-serving in the
        // pre-scene (session efa0d961 steps 3-4, where no ladder act was eligible and only the display was).
        // DRAWABLE, NOT MERELY ADMITTED (D-363/D-364, 2026-12-14, session 6064da8e step 9): the selector's open-act
        // ownership keeps a watcher/other non-act candidate visible in the eligibility report while setting its salience
        // to zero, because the watcher's sight/response belongs on the real act's positions. The director must read the
        // SAME drawability contract as the selector (Eligible AND Salience > 0); filtering only on Eligible let the
        // manager propose and pin `conceal.watcher.follow`, bypassing the open encounter's ownership. A zero-salience
        // candidate is not a manager candidate at all.
        var drawable = input.Candidates
            .Where(candidate => candidate.Eligible && candidate.Salience > 0m)
            .ToList();

        var actAvailable = false;
        foreach (var candidate in drawable)
        {
            if (!entries.TryGetValue(candidate.StoryletId, out var actEntry))
            {
                continue;
            }

            if (actEntry.Payload.Tags.Contains("ladder", StringComparer.Ordinal)
                || actEntry.Payload.Tags.Contains("finish", StringComparer.Ordinal))
            {
                actAvailable = true;
                break;
            }
        }

        var state = new EncounterState(input.Phase, actAvailable, input.Intent);
        var phaseNeedsTheAct = state.Phase is EncounterPhase.Act or EncounterPhase.Finished or EncounterPhase.Resolved
            || (state.Phase is EncounterPhase.None && state.ActAvailable);
        // D-298/D-299: in the deferred/rebuffed phases the filter is INVERTED - the ordinary party/husband beats are what
        // serve, and the act/approach/route are the ones that must not take the beat.
        var approachOverPhase = state.Phase is EncounterPhase.Deferred or EncounterPhase.Rebuffed;
        // D-466: the post-encounter window is an ALLOW-list phase too (compose, regular life/world, realization). The
        // next approach may not take the beat before the realization, even though the pre-scene would normally admit it.
        var postEncounterPhase = state.Phase is EncounterPhase.PostEncounter;
        foreach (var candidate in drawable)
        {
            if (!entries.TryGetValue(candidate.StoryletId, out var entry))
            {
                continue;
            }

            var initiatorRole = entry.Payload.Initiator.Role;
            if (initiatorRole is null)
            {
                continue;
            }

            // ONE DISPLAY PER FAMILY PER ENCOUNTER (D-194, narrowed by D-260, operator ruling 2026-12-08): the display is
            // the invitation that opens the loop (ENCOUNTER-MODEL-ONE-PAGE: WarmUp = the cover/seduction, Open = the acts).
            // At a high exhibitionism her display alignment (0.995 at 98) outbid every ladder act, so the old gate dropped
            // EVERY display once one had played. The operator's rule is narrower: the per-`what` fact already stops the
            // SAME display repeating, and this gate stops the same FAMILY - a different family may show again in the same
            // encounter. No gate can force one: the facilitator's own draw decides.
            if (displayConsumedFamilies is { Count: > 0 } consumed
                && entry.Payload.Tags.Contains("content:display", StringComparer.Ordinal)
                && consumed.Contains(DisplayFamilies.FamilyOfStorylet(entry.Payload) ?? string.Empty))
            {
                continue;
            }

            // The initiator is the role that starts the beat, and the agent who holds that role owns the proposal.
            // Resolve it from the agents by role name (the candidate's bindings can be incomplete, which is why the
            // other man's acts were skipped), so a beat he starts is filed to him.
            var agentId = agents.Values
                .FirstOrDefault(agent => string.Equals(agent.Role, initiatorRole, StringComparison.Ordinal))
                ?.AgentId;
            if (agentId is null || !agents.ContainsKey(agentId))
            {
                continue;
            }

            // D-466 (operator scope correction): while the other man is away for the return/compose part, no
            // agent-initiated beat binds him. World/ambient beats have no agent initiator and are not filtered here.
            if (input.OtherManAway && EncounterPhasePolicy.BindsTheOtherMan(entry))
            {
                blockedCandidates.Add(new AgentBlocked(agentId, entry.Id, EncounterPhasePolicy.PostCounterOtherManAwayFailure));
                continue;
            }

            if (!byAgent.TryGetValue(agentId, out var list))
            {
                byAgent[agentId] = list = [];
            }

            var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var (role, id) in candidate.Bindings)
            {
                bindings[role] = id;
            }

            var agentCandidate = new AgentCandidate(
                entry,
                bindings,
                candidate.Interest,
                candidate.IntentionStrength,
                candidate.Salience);

            // D-177: the manager's hard conditions filter the CANDIDATES, before the policy proposes. A storylet the
            // manager would veto is never offered, so the scheduler never picks it and no veto/re-selection is needed.
            var verdict = EncounterManager.Check(
                agentCandidate,
                state,
                input.PlaceUndressLimit,
                input.CoLocatedAgentIds);
            if (!verdict.Allowed)
            {
                blockedCandidates.Add(new AgentBlocked(agentId, entry.Id, verdict.FailedCondition!));
                continue;
            }

            // Â§12: the manager's match is a phase filter, not a note. When the phase expects the act, a non-serving
            // proposal is not offered, so the scheduler cannot pick it. The hard boundary stays the only veto.
            if ((phaseNeedsTheAct || approachOverPhase || postEncounterPhase) && verdict.IntentMatch == false)
            {
                blockedCandidates.Add(new AgentBlocked(agentId, entry.Id, "phase:not-the-encounter"));
                continue;
            }

            list.Add(agentCandidate with { ServesIntent = verdict.IntentMatch == true });
        }

        var acted = agentsActedThisRound ?? new HashSet<string>(StringComparer.Ordinal);

        var proposals = new List<AgentProposal>();
        foreach (var (agentId, candidates) in byAgent.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            var agent = agents[agentId];
            var proposal = AgentPolicy.Propose(
                new AgentPolicyInput(
                    agentId,
                    agent.Role,
                    AgentGoals.ForRole(agent.Role),
                    candidates,
                    agent.Dims,
                    ManagerUrgency: state.Intent.Urgency,
                    Tiebreak: TiebreakFor(agentTiebreaks, agentId),
                    OpenActCode: input.OpenActCode,
                    OpenActRegister: input.OpenActRegister),
                managerBias);
            if (proposal is not null)
            {
                proposals.Add(proposal);
            }
        }

        // D-294 (operator ruling 2026-12-09): while an escalation act is eligible, the serving ACT outranks every
        // non-act proposal - including the other man's pursuit, which stays a legal fallback but no longer outbids the
        // act the encounter is for. This is the step-7 miss in session 6dfc7865 (her act.gaze 0.5165 lost to om.flirt
        // 0.6458 the beat after the manager routed her to privacy). The act's own gate is the cover check: an act that
        // needs privacy/cover is eligible only where the place affords it.
        var next = ServingAct(proposals, acted) ?? TurnScheduler.Next(proposals, acted);
        if (next is null && proposals.Count > 0)
        {
            // D-195 (2026-12-07, session f92d5108 step 4): every proposer has already acted this round, so the round is
            // complete. The design resets it and lets the highest proposal play; before this, the director returned no
            // proposal and the orchestrator fell through to the selector's baseline draw (the hand-brush played while
            // the wife's act.gaze 0.818 was a real proposal).
            next = TurnScheduler.Next(proposals, new HashSet<string>(StringComparer.Ordinal));
        }

        if (next is null)
        {
            return new AgentTurn(null, null, proposals, blockedCandidates, input.Intent);
        }

        var verdictFinal = EncounterManager.Check(
            next.Candidate,
            state,
            input.PlaceUndressLimit,
            input.CoLocatedAgentIds);
        return new AgentTurn(next, verdictFinal, proposals, blockedCandidates, input.Intent);
    }

    /// <summary>
    /// D-458: a caller that runs the seeded agent path supplies one draw per agent. A missing draw is a caller error, not
    /// a silent fallback to catalog order; a caller that does not run the seeded path supplies no map at all.
    /// </summary>
    private static decimal? TiebreakFor(IReadOnlyDictionary<string, decimal>? draws, string agentId)
    {
        if (draws is null)
        {
            return null;
        }

        if (!draws.TryGetValue(agentId, out var draw))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"AgentDirector: the seeded tiebreak map has no draw for agent '{agentId}'.");
        }

        return draw;
    }

    /// <summary>
    /// D-294: the highest-utility serving escalation act that has not already acted this round, or null when none was
    /// proposed. The act must be a ladder/finish storylet (the display is the encounter's entry, not its act) and the
    /// manager must have marked it as serving. The pursuit's own proposal is untouched: it remains in
    /// <see cref="AgentTurn.Proposals"/> and is chosen whenever no act is proposed.
    /// </summary>
    private static AgentProposal? ServingAct(IReadOnlyList<AgentProposal> proposals, IReadOnlySet<string> acted)
        => proposals
            .Where(proposal => !acted.Contains(proposal.AgentId, StringComparer.Ordinal)
                && proposal.Candidate.ServesIntent
                && IsEscalationAct(proposal.Candidate.Entry))
            .OrderByDescending(proposal => proposal.Utility)
            .ThenByDescending(proposal => proposal.Urgency)
            .FirstOrDefault();

    private static bool IsEscalationAct(StoryletEntry entry)
        => entry.Payload.Tags.Contains("ladder", StringComparer.Ordinal)
            || entry.Payload.Tags.Contains("finish", StringComparer.Ordinal);
}
