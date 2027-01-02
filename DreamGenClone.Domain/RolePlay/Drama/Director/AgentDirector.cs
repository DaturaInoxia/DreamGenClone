using DreamGenClone.Domain.RolePlay.Drama;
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
    DirectorPolicySettings Policy,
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
    bool OtherManAway = false,
    /// <summary>D-508: derived display-response state for the selected pair; null for callers that do not assemble it.</summary>
    DisplayResponseSnapshot? DisplayResponse = null,
    /// <summary>D-527: per-viewer display debt; proposal restrictions read only this viewer-keyed map.</summary>
    DisplayResponseMap? DisplayResponses = null,
    /// <summary>D-508: whether the pair's advance state permits preferring an act over another approach.</summary>
    bool MayPreferAct = false,
    /// <summary>Distinct committed steps already landed for <see cref="OpenActCode"/> in the current open encounter.</summary>
    int OpenActBeats = 1,
    /// <summary>
    /// MULTIPLE OTHER MEN (2026-12-26): the accepted-advance act preference per other man, keyed by agent id. Null for
    /// callers that do not assemble it: the policy falls back to <see cref="MayPreferAct"/>.
    /// </summary>
    IReadOnlyDictionary<string, bool>? MayPreferActByOther = null,
    /// <summary>D-226 / D-558: the open encounter frame's duration intent, or null when no encounter frame is open.</summary>
    DurationIntentKind? DurationIntent = null,
    /// <summary>D-459 / D-558: rolling recent act-family hit counts across the configured recent-use window.</summary>
    IReadOnlyDictionary<string, int>? RecentActFamilyCounts = null,
    /// <summary>D-628: persisted encounter-route thresholds and alignment.</summary>
    RouteSettings? RoutePolicy = null,
    /// <summary>PASS 2: concrete participant ids away in a post-encounter window.</summary>
    IReadOnlySet<string>? PostEncounterOtherMenAwayIds = null,
    /// <summary>PASS 2: post-encounter snapshot so composed back-to-back uninvolved men serve in AgentDirector.</summary>
    PostEncounterState? PostEncounter = null,
    /// <summary>PASS 2: per-other-man deferred appointment set.</summary>
    IReadOnlySet<string>? DeferredOtherIds = null,
    /// <summary>PASS 2: per-other-man rebuffed window set.</summary>
    IReadOnlySet<string>? RebuffedOtherIds = null,
    IReadOnlySet<string>? PositionedOtherIds = null);

/// <summary>D-178: one candidate the manager filtered out before the proposal, with the condition it failed.</summary>
public sealed record AgentBlocked(string AgentId, string StoryletId, string Condition);

/// <summary>The director's decision: the chosen proposal (or none), the manager's verdict, every proposal, and what the
/// manager blocked before the proposal (so an empty proposal list is explainable).</summary>
public sealed record AgentTurn(
    AgentProposal? Proposal,
    EncounterVerdict? Verdict,
    IReadOnlyList<AgentProposal> Proposals,
    IReadOnlyList<AgentBlocked>? Blocked = null,
    EncounterIntent? Intent = null,
    DisplayResponseSnapshot? Display = null);

/// <summary>
/// THE AGENT DIRECTOR (D-168, bridge slice): turns the selector's eligible candidates into per-agent proposals, runs
/// the urgency scheduler, and lets the manager veto a hard-condition break. It does not choose the storylet; the
/// agents propose, the scheduler plays, the manager vetoes. The selector becomes the resolver of this decision.
/// </summary>
public static class AgentDirector
{
    private static readonly IReadOnlySet<string> EmptyAgentSet = new HashSet<string>(StringComparer.Ordinal);

    /// <summary>D-168: the journal record of a decision, for the step plan.</summary>
    public static AgentTurnJournal Journal(
        AgentTurn turn,
        IReadOnlySet<string>? roundActed = null,
        DisplayResponseMap? displayResponses = null)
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
            RoundActed: roundActed?.OrderBy(id => id, StringComparer.Ordinal).ToList(),
            DisplayResponse: turn.Display,
            DisplayResponses: displayResponses);
    }

    public static AgentTurn Decide(
        AgentTurnInput input,
        IReadOnlySet<string>? agentsActedThisRound = null,
        decimal managerBias = 1m,
        IReadOnlySet<string>? displayConsumedFamilies = null,
        IReadOnlyDictionary<string, decimal>? agentTiebreaks = null)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (input.Policy is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "AgentDirector: EngineSettings.director is required; director utility and urgency bounds have no code defaults.");
        }

        var entries = input.Storylets.ToDictionary(entry => entry.Id, StringComparer.Ordinal);
        var agents = input.Agents.ToDictionary(agent => agent.AgentId, StringComparer.Ordinal);
        var otherManCount = 0;
        foreach (var agent in input.Agents)
        {
            if (DramaRoles.IsOtherMan(agent.Role))
            {
                otherManCount++;
            }
        }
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
        var positionedActPartners = new HashSet<string>(StringComparer.Ordinal);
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
                if (input.PositionedOtherIds is { } positioned
                    && AdvanceResponse.KindOf(actEntry.Payload) == AdvanceResponse.Act)
                {
                    foreach (var (_, otherId) in DramaRoles.OtherBindings(candidate.Bindings))
                    {
                        if (positioned.Contains(otherId))
                        {
                            positionedActPartners.Add(otherId);
                        }
                    }
                }
            }
        }

        var state = new EncounterState(
            input.Phase,
            actAvailable,
            input.Intent,
            PostEncounter: input.PostEncounter,
            DeferredOtherIds: input.DeferredOtherIds,
            RebuffedOtherIds: input.RebuffedOtherIds);
        var wifeId = input.Agents.FirstOrDefault(agent =>
            string.Equals(agent.Role, DramaRoleNames.Wife, StringComparison.Ordinal))?.AgentId;
        var phaseNeedsTheAct = state.Phase is EncounterPhase.Act or EncounterPhase.Finished or EncounterPhase.Resolved
            || (state.Phase is EncounterPhase.None && state.ActAvailable);
        // D-298/D-299 + Pass 2: in deferred/rebuffed (including per-man deferred/rebuffed when Phase stays None for an
        // uninvolved second man), enforce the approach-over intent match on candidates bound to that man.
        var approachOverPhase = state.Phase is EncounterPhase.Deferred or EncounterPhase.Rebuffed
            || state.DeferredOtherIds is { Count: > 0 }
            || state.RebuffedOtherIds is { Count: > 0 };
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

            var pairReady = DramaRoles.OtherBindings(candidate.Bindings)
                .Any(other => positionedActPartners.Contains(other.Value));
            var passiveWatch = HusbandWitness.IsPassiveObservation(entry);
            if ((passiveWatch && positionedActPartners.Count > 0)
                || (pairReady && (entry.Payload.Tags.Contains("content:display", StringComparer.Ordinal)
                    || entry.Payload.Tags.Contains("content:flirt", StringComparer.Ordinal))))
            {
                var blockedAgentId = candidate.Bindings.TryGetValue(initiatorRole, out var boundId)
                    ? boundId
                    : throw new DramaConfigurationException("DRAMA-CFG-003",
                        $"Storylet '{entry.Id}' requires an initiator binding for '{initiatorRole}'.");
                blockedCandidates.Add(new AgentBlocked(blockedAgentId, entry.Id, "positioned-pair:contact-ready"));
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
                && DisplayFamilies.FamilyOfStorylet(entry.Payload) is { } family
                && consumed.Contains(family))
            {
                continue;
            }

            // Authored pool slots are semantic names; the candidate's concrete binding identifies the initiator.
            if (!candidate.Bindings.TryGetValue(initiatorRole, out var agentId))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"AgentDirector: storylet '{entry.Id}' has no binding for initiator role '{initiatorRole}'.");
            }

            if (!agents.ContainsKey(agentId))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"AgentDirector: storylet '{entry.Id}' binds initiator role '{initiatorRole}' to missing agent '{agentId}'.");
            }

            // D-466 + Pass 2: while a closed encounter's participating other man is away, no agent-initiated beat
            // (whether initiated by him or by the wife) may bind that away man; uninvolved other men remain free.
            var participantIsAway = false;
            if (input.PostEncounterOtherMenAwayIds is { } awayIds)
            {
                foreach (var (_, boundOtherId) in DramaRoles.OtherBindings(candidate.Bindings))
                {
                    if (awayIds.Contains(boundOtherId))
                    {
                        participantIsAway = true;
                        break;
                    }
                }
            }
            else if (input.OtherManAway && EncounterPhasePolicy.BindsTheOtherMan(entry))
            {
                participantIsAway = true;
            }
            if (participantIsAway)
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

            decimal? partnerArousal = null;
            if (string.Equals(initiatorRole, DramaRoles.Wife, StringComparison.Ordinal)
                && bindings.TryGetValue(DramaRoles.Other, out var partnerId)
                && !bindings.ContainsKey("other2")
                && DramaRoles.OtherBindings(bindings).Count == 1)
            {
                if (agents.TryGetValue(partnerId, out var partnerAgent))
                {
                    if (partnerAgent.Dims.TryGetValue("affect.arousal", out var arousal))
                    {
                        partnerArousal = arousal;
                    }
                }
                else if (otherManCount >= 2)
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-002",
                        $"AgentDirector: storylet '{entry.Id}' binds partner role '{DramaRoles.Other}' to missing agent '{partnerId}'.");
                }
            }

            var agentCandidate = new AgentCandidate(
                entry,
                bindings,
                candidate.Interest,
                candidate.IntentionStrength,
                candidate.Salience,
                ServesRouteForBlockedAct: candidate.ServesRouteForBlockedAct,
                PartnerArousal: partnerArousal,
                CrossingBias: candidate.CrossingBias);

            // D-177 / D-527 Phase 3: phase intent matching lives behind EncounterLegalityEvaluator before the policy proposes.
            var verdict = EncounterLegalityEvaluator.EvaluateIntentMatch(agentCandidate, state);
            if (!verdict.Allowed)
            {
                blockedCandidates.Add(new AgentBlocked(agentId, entry.Id, verdict.FailedCondition!));
                continue;
            }

            // Â§12: the manager's match is a phase filter, not a note. When the phase expects the act, a non-serving
            // proposal is not offered, so the scheduler cannot pick it. The hard boundary stays the only veto.
            if ((phaseNeedsTheAct || approachOverPhase || postEncounterPhase)
                && verdict.IntentMatch == false
                && !candidate.ServesRouteForBlockedAct)
            {
                blockedCandidates.Add(new AgentBlocked(agentId, entry.Id, "phase:not-the-encounter"));
                continue;
            }

            list.Add(agentCandidate with
            {
                ServesIntent = verdict.IntentMatch == true || candidate.ServesRouteForBlockedAct,
            });
        }

        IReadOnlySet<string> acted = agentsActedThisRound is null ? EmptyAgentSet : agentsActedThisRound;

        var actPreferences = input.MayPreferActByOther is { } preferences
            ? new Dictionary<string, bool>(preferences, StringComparer.Ordinal)
            : new Dictionary<string, bool>(StringComparer.Ordinal);
        foreach (var partnerId in positionedActPartners)
        {
            actPreferences[partnerId] = true;
        }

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
                    input.Policy,
                    ManagerUrgency: state.Intent.Urgency,
                    Tiebreak: TiebreakFor(agentTiebreaks, agentId),
                    OpenActCode: input.OpenActCode,
                    OpenActRegister: input.OpenActRegister,
                    MayPreferAct: input.MayPreferAct,
                    MayPreferActByOther: actPreferences.Count > 0 ? actPreferences : input.MayPreferActByOther,
                    MayAnswerDisplayResponse: wifeId is not null
                        && DramaRoles.IsOtherMan(agent.Role)
                        && input.DisplayResponses?.IsOwed(wifeId, agentId) == true,
                    OpenActBeats: input.OpenActBeats,
                    DurationIntent: input.DurationIntent,
                     RecentActFamilyCounts: input.RecentActFamilyCounts,
                     RoutePolicy: input.RoutePolicy),
                managerBias);
            if (proposal is not null)
            {
                proposals.Add(proposal);
            }
        }

        // D-508: one scheduler, one selection path. D-294's category precedence is retired: a serving ladder/finish act
        // no longer overrides a display/approach proposal. Phase eligibility, the opening gate and the target's current
        // response decide what is legal; the round + utility decide who plays.
        var next = TurnScheduler.Next(proposals, acted);
        if (next is null && proposals.Count > 0)
        {
            // D-195 (2026-12-07, session f92d5108 step 4): every proposer has already acted this round, so the round is
            // complete. The design resets it and lets the highest proposal play; before this, the director returned no
            // proposal and the orchestrator fell through to the selector's baseline draw (the hand-brush played while
            // the wife's act.gaze 0.818 was a real proposal).
            next = TurnScheduler.Next(proposals, EmptyAgentSet);
        }

        if (next is null)
        {
            return new AgentTurn(null, null, proposals, blockedCandidates, input.Intent, input.DisplayResponse);
        }

        var verdictFinal = EncounterLegalityEvaluator.EvaluateIntentMatch(next.Candidate, state);
        return new AgentTurn(next, verdictFinal, proposals, blockedCandidates, input.Intent, input.DisplayResponse);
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

    }
