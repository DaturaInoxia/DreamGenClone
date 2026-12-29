using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>One bound candidate handed to <see cref="EncounterLegalityEvaluator"/> before the director picks.</summary>
public sealed record ExposureLegalityCandidate(
    StoryletEntry Storylet,
    IReadOnlyDictionary<string, string> Bindings,
    string? SceneLocationId,
    bool Eligible,
    decimal Salience);

/// <summary>Pre-pick exposure evaluation of a single bound candidate.</summary>
public sealed record CandidateLegalityResult(
    bool Allowed,
    string? Failure,
    IReadOnlySet<string> InnerCircleAgentIds,
    ExposurePolicy.ExposureGateResult? ExposureGate);

/// <summary>Pre-pick exposure failures and promoted <c>content:route</c> candidate indices.</summary>
public sealed record ExposureLegalityOutcome(
    IReadOnlyDictionary<int, string> ExposureFailures,
    IReadOnlySet<int> RoutePromotions);

/// <summary>Pre-pick shared-zone facade/contact cover failures by candidate index.</summary>
public sealed record SharedCoverLegalityOutcome(
    IReadOnlyDictionary<int, string> CoverFailures);

/// <summary>
/// D-527 Phase 3 (Handoff 03 §4): single pure pre-pick legality evaluator for encounter acts, shared-zone cover,
/// <c>content:route</c> destination projection across the full active inner circle, and phase intent matching.
/// Replaces the retired <c>EncounterManager.Check</c> methods and keeps exposure + cover + route legality behind
/// one deterministic owner before <see cref="AgentDirector"/> proposes.
/// </summary>
public static class EncounterLegalityEvaluator
{
    public const string RouteTag = "content:route";

    /// <summary>
    /// Evaluates whether a bound candidate serves the current encounter phase. Hard boundaries remain the only veto
    /// (enforced pre-pick during selection); this returns the phase intent match note without soft unmet conditions.
    /// </summary>
    public static EncounterVerdict EvaluateIntentMatch(
        AgentCandidate candidate,
        EncounterState state)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        ArgumentNullException.ThrowIfNull(state);

        var serves = EncounterPhasePolicy.Serves(candidate, state);
        return new EncounterVerdict(
            Allowed: true,
            FailedCondition: null,
            Unmet: null,
            IntentMatch: serves,
            MatchNote: serves ? null : $"this beat does not serve the {state.Phase} phase");
    }

    /// <summary>
    /// Evaluates exposure legality for one bound candidate in its resolved scene location against the complete
    /// encounter inner circle. Missing setup, exposureRisk, required bindings, or cast husband fail <c>DRAMA-CFG-002</c>.
    /// </summary>
    public static CandidateLegalityResult EvaluateCandidate(
        SelectionRequest request,
        StoryletEntry storylet,
        IReadOnlyDictionary<string, string> bindings,
        string? sceneLocationId)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(storylet);
        ArgumentNullException.ThrowIfNull(bindings);

        if (ExposurePolicy.RequiredCap(storylet) is not int)
        {
            return new CandidateLegalityResult(true, null, new HashSet<string>(StringComparer.Ordinal), null);
        }

        if (string.IsNullOrWhiteSpace(sceneLocationId))
        {
            return new CandidateLegalityResult(true, null, new HashSet<string>(StringComparer.Ordinal), null);
        }

        if (!bindings.TryGetValue(DramaRoles.Wife, out var wifeId)
            || !bindings.TryGetValue(DramaRoles.Other, out var otherId))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Storylet '{storylet.Id}' is an exposure act but its binding lacks the wife/other pair; "
                + "the exposure gate reads the live pair and has no default.");
        }

        if (request.Setup is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Storylet '{storylet.Id}' is an exposure act but the selection request has no scenario "
                + "setup; the live environment/traffic reading is required and has no default.");
        }

        if (request.ExposureRisk is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Storylet '{storylet.Id}' is an exposure act but the selection request has no "
                + "exposureRisk block; the actor-risk gate has no default.");
        }

        var husband = RequireHusband(request, storylet.Id);
        var place = request.Places.Require(
            sceneLocationId,
            $"the exposure requirement of '{storylet.Id}'");
        var openKnowledge = SituationKnowledge.Of(request.State.AllFacts(), husband.AgentId, wifeId)
            == KnowledgeState.Open;
        var frame = request.Scene?.Frame;
        var innerCircleAgentIds = InnerCircleAgentIds(request, storylet, bindings);
        var gate = ExposurePolicy.Evaluate(
            request.State,
            request.Setup,
            place,
            sceneLocationId,
            storylet,
            request.ExposureRisk,
            wifeId,
            otherId,
            husband.AgentId,
            innerCircleAgentIds,
            openKnowledge,
            openFrame: frame is not null,
            framePrivacyFloor: frame?.PrivacyFloor);

        if (gate is null || gate.Allowed)
        {
            return new CandidateLegalityResult(true, null, innerCircleAgentIds, gate);
        }

        if (string.IsNullOrWhiteSpace(gate.Failure))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Storylet '{storylet.Id}' has a blocked exposure gate with no failure reason.");
        }

        return new CandidateLegalityResult(false, gate.Failure, innerCircleAgentIds, gate);
    }

    /// <summary>
    /// Pre-pick exposure legality across the candidate pool plus <c>content:route</c> projection across the full
    /// active inner circle for blocked exposure acts. Fails fast on missing <see cref="ExposureRiskSettings"/> or
    /// missing <see cref="PlacementSettings"/> for ranked private-relocation routes.
    /// </summary>
    public static ExposureLegalityOutcome EvaluateExposureAndRoute(
        IReadOnlyList<ExposureLegalityCandidate> candidates,
        SelectionRequest request)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(request);

        var failures = new Dictionary<int, string>();
        var routePromotions = new HashSet<int>();
        var blockedActs = new List<(int Index, ExposurePolicy.ExposureGateResult Gate, IReadOnlySet<string> InnerCircle)>();

        for (var index = 0; index < candidates.Count; index++)
        {
            var candidate = candidates[index];
            if (!candidate.Eligible)
            {
                continue;
            }

            if (candidate.Storylet.Payload.Tags.Contains(RouteTag, StringComparer.Ordinal)
                && RequiresPlacementSettings(candidate.Storylet.Payload.Relocation)
                && request.Affair?.Placement is null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Encounter legality: route storylet '{candidate.Storylet.Id}' requires AffairContext with "
                    + "EngineSettings.placement; quiet/normal house multipliers have no code defaults.");
            }

            var result = EvaluateCandidate(request, candidate.Storylet, candidate.Bindings, candidate.SceneLocationId);
            if (!result.Allowed && result.Failure is not null && result.ExposureGate is not null)
            {
                failures[index] = result.Failure;
                blockedActs.Add((index, result.ExposureGate, result.InnerCircleAgentIds));
            }
        }

        if (blockedActs.Count == 0 || request.Scene?.Frame?.RouteCompletedAtStep is not null)
        {
            return new ExposureLegalityOutcome(failures, routePromotions);
        }

        for (var routeIndex = 0; routeIndex < candidates.Count; routeIndex++)
        {
            var route = candidates[routeIndex];
            if (!route.Eligible
                || failures.ContainsKey(routeIndex)
                || !route.Storylet.Payload.Tags.Contains(RouteTag, StringComparer.Ordinal)
                || string.IsNullOrWhiteSpace(route.SceneLocationId))
            {
                continue;
            }

            foreach (var (actIndex, blockedGate, innerCircleAgentIds) in blockedActs)
            {
                var act = candidates[actIndex];
                if (!act.Bindings.TryGetValue(DramaRoles.Wife, out var wifeId)
                    || !act.Bindings.TryGetValue(DramaRoles.Other, out var otherId))
                {
                    continue;
                }

                if (request.Setup is null)
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-002",
                        $"Encounter legality: route projection for '{act.Storylet.Id}' requires ScenarioSetup.");
                }

                if (request.ExposureRisk is null)
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-002",
                        $"Encounter legality: route projection for '{act.Storylet.Id}' requires EngineSettings.exposureRisk.");
                }

                if (request.State is not StateCelView stateView)
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-002",
                        "Pre-pick exposure routing requires the live StateCelView for destination projection.");
                }

                var destinationState = stateView.WithAgentsAt(innerCircleAgentIds.ToDictionary(
                    agentId => agentId,
                    _ => route.SceneLocationId,
                    StringComparer.Ordinal));
                var destination = request.Places.Require(
                    route.SceneLocationId,
                    $"the pre-pick route destination of '{route.Storylet.Id}'");
                var husband = RequireHusband(request, act.Storylet.Id);
                var openKnowledge = SituationKnowledge.Of(
                    request.State.AllFacts(),
                    husband.AgentId,
                    wifeId) == KnowledgeState.Open;
                var frame = request.Scene?.Frame;
                var destinationGate = ExposurePolicy.Evaluate(
                    destinationState,
                    request.Setup,
                    destination,
                    route.SceneLocationId,
                    act.Storylet,
                    request.ExposureRisk,
                    wifeId,
                    otherId,
                    husband.AgentId,
                    innerCircleAgentIds,
                    openKnowledge,
                    openFrame: frame is not null,
                    framePrivacyFloor: frame?.PrivacyFloor);

                if (destinationGate is { Allowed: true }
                    && destinationGate.RequiredCap == blockedGate.RequiredCap)
                {
                    routePromotions.Add(routeIndex);
                    break;
                }
            }
        }

        return new ExposureLegalityOutcome(failures, routePromotions);
    }

    /// <summary>
    /// Pre-pick shared-zone facade/contact cover legality across the visible audience outside the complete
    /// encounter inner circle.
    /// </summary>
    public static SharedCoverLegalityOutcome EvaluateSharedCover(
        IReadOnlyList<ExposureLegalityCandidate> candidates,
        SelectionRequest request,
        string facadeNoCoverFailure,
        string contactNoCoverFailure)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(request);

        var failures = new Dictionary<int, string>();
        if (request.Scene is not { ActKind: "facade" or "open" })
        {
            return new SharedCoverLegalityOutcome(failures);
        }

        var concealment = ConcealmentState.InForce(request.State.AllFacts());
        var maxDiscoverRisk = request.ExposureRisk?.HardCeilings?.RequireMaxCoverDiscoverRisk();
        for (var index = 0; index < candidates.Count; index++)
        {
            var candidate = candidates[index];
            if (!candidate.Eligible
                || candidate.Salience <= 0m
                || string.IsNullOrEmpty(candidate.SceneLocationId))
            {
                continue;
            }

            var family = RoomGraph.FacadeFamily(candidate.Storylet.Payload);
            if (family is null)
            {
                continue;
            }

            var location = candidate.SceneLocationId;
            var place = request.Locations.SingleOrDefault(item =>
                string.Equals(item.Id, location, StringComparison.Ordinal))
                ?? throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Facade cover check for '{candidate.Storylet.Id}' names missing location '{location}'.");
            var innerCircleAgentIds = InnerCircleAgentIds(request, candidate.Storylet, candidate.Bindings);
            var audiences = ContactAudienceRoles(place, request, concealment, innerCircleAgentIds);

            if (audiences.Count == 0)
            {
                continue;
            }

            var pinnedZoneId = request.Scene?.Frame is { } openFrame
                && string.Equals(openFrame.CurrentLocationId, location, StringComparison.Ordinal)
                ? openFrame.CoverZoneId
                : null;
            if (RoomGraph.ReadFacadeForAudience(
                    place,
                    audiences,
                    family,
                    coveredParticipantCount: innerCircleAgentIds.Count,
                    maxDiscoverRisk: maxDiscoverRisk,
                    pinnedZoneId: pinnedZoneId) is null)
            {
                failures[index] = request.Scene.ActKind == "facade"
                    ? facadeNoCoverFailure
                    : contactNoCoverFailure;
            }
        }

        return new SharedCoverLegalityOutcome(failures);
    }

    /// <summary>
    /// The complete encounter inner circle: committed open-encounter participants (when open) unioned with the
    /// candidate act's bound participants.
    /// </summary>
    public static IReadOnlySet<string> InnerCircleAgentIds(
        SelectionRequest request,
        StoryletEntry storylet,
        IReadOnlyDictionary<string, string> bindings)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(storylet);
        ArgumentNullException.ThrowIfNull(bindings);

        var innerCircle = new HashSet<string>(StringComparer.Ordinal);
        if (request.Scene is { IsOpen: true } openScene)
        {
            var frame = openScene.Frame
                ?? throw new DramaConfigurationException(
                    "DRAMA-CFG-003",
                    $"Open scene for '{storylet.Id}' has no encounter frame.");
            var maxOtherMen = request.Setup?.MaxOtherMen
                ?? throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Storylet '{storylet.Id}' requires scenario-configured maxOtherMen to project its open encounter.");
            var agents = request.Agents.ToDictionary(agent => agent.AgentId, StringComparer.Ordinal);
            var participants = EncounterPolicyContext.ParticipantsFor(
                frame,
                request.State.AllFacts(),
                agents,
                maxOtherMen);
            innerCircle.UnionWith(participants.InnerCircleAgentIds);
        }

        foreach (var participant in AdvanceMatrix.ActParticipantsFor(storylet, bindings))
        {
            if (!request.State.HasAgent(participant.AgentId))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-003",
                    $"Storylet '{storylet.Id}' participant role '{participant.Role}' names missing agent '{participant.AgentId}'.");
            }

            innerCircle.Add(participant.AgentId);
        }

        // D-582: ActParticipantsFor returns nothing for a non-advance kind, but a display-family encounter act
        // (act.show.him.*, which writes both intimacy-step and displayed) is still bound to the pair. Without this
        // the exposure reader saw an empty inner circle with a closed scene and failed DRAMA-CFG-003. The bound
        // participant roles are the same source ActParticipantsFor uses by default (wife + every bound other-man).
        if (AdvanceMatrix.ActParticipantsFor(storylet, bindings).Count == 0
            && ActExposure.IsEncounterAct(storylet.Payload))
        {
            foreach (var (role, agentId) in BoundParticipantRoles(bindings))
            {
                if (!request.State.HasAgent(agentId))
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-003",
                        $"Storylet '{storylet.Id}' participant role '{role}' names missing agent '{agentId}'.");
                }

                innerCircle.Add(agentId);
            }
        }

        return innerCircle;
    }

    /// <summary>The candidate's bound participant roles: the wife role plus every bound other-man role.</summary>
    private static IEnumerable<(string Role, string AgentId)> BoundParticipantRoles(
        IReadOnlyDictionary<string, string> bindings)
    {
        if (bindings.TryGetValue(DramaRoles.Wife, out var wifeId) && !string.IsNullOrWhiteSpace(wifeId))
        {
            yield return (DramaRoles.Wife, wifeId);
        }

        foreach (var binding in DramaRoles.OtherBindings(bindings))
        {
            if (!string.IsNullOrWhiteSpace(binding.Value))
            {
                yield return (binding.Key, binding.Value);
            }
        }
    }

    /// <summary>
    /// The room graph vantage role for a visible non-participant (D-460/D-527): the husband is <c>husband</c>; another
    /// principal (a second other man) is <c>other</c> only when the room authors that vantage; every other visible
    /// person (background guests, a guest or a host) is <c>guests</c>. The one mapping the selector, the brief, the
    /// verifier and the encounter-axes derivation all read; D-536 fixes the axes path, which had passed the raw
    /// <c>background</c> role and therefore read no cover.
    /// </summary>
    public static string AudienceVantageRole(LocationDefinition place, AgentRuntime agent)
    {
        ArgumentNullException.ThrowIfNull(place);
        ArgumentNullException.ThrowIfNull(agent);
        if (string.Equals(agent.Role, DramaRoles.Husband, StringComparison.Ordinal))
        {
            return DramaRoles.Husband;
        }

        return agent.Principal && RoomGraph.VantagesOf(place, DramaRoles.Other).Count > 0
            ? DramaRoles.Other
            : "guests";
    }

    /// <summary>
    /// Visible audience outside the complete encounter inner circle, mapped to the room graph's authored vantage roles.
    /// </summary>
    public static IReadOnlyList<string> ContactAudienceRoles(
        LocationDefinition place,
        SelectionRequest request,
        ConcealmentState concealment,
        IReadOnlySet<string> innerCircleAgentIds)
    {
        ArgumentNullException.ThrowIfNull(place);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(concealment);
        ArgumentNullException.ThrowIfNull(innerCircleAgentIds);

        var roles = new List<string>(4);
        foreach (var person in request.State.PresentAt(place.Id))
        {
            if (innerCircleAgentIds.Contains(person) || concealment.IsConcealed(person))
            {
                continue;
            }

            AgentRuntime? agent = null;
            foreach (var candidate in request.Agents)
            {
                if (string.Equals(candidate.AgentId, person, StringComparison.Ordinal))
                {
                    agent = candidate;
                    break;
                }
            }

            if (agent is null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-003",
                    $"Visible person '{person}' at '{place.Id}' is absent from the selection cast.");
            }

            var audienceRole = AudienceVantageRole(place, agent);
            if (!roles.Contains(audienceRole, StringComparer.Ordinal))
            {
                roles.Add(audienceRole);
            }
        }

        return roles;
    }

    private static AgentRuntime RequireHusband(SelectionRequest request, string storyletId)
        => request.Agents.FirstOrDefault(agent =>
            string.Equals(agent.Role, DramaRoles.Husband, StringComparison.Ordinal))
            ?? throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Storylet '{storyletId}' is an exposure act but the cast has no husband; the actor-risk "
                + "husband-caution term has no default.");

    private static bool RequiresPlacementSettings(string? relocation)
        => string.Equals(relocation, StoryletRelocations.PrivateIfNeeded, StringComparison.Ordinal)
            || string.Equals(relocation, StoryletRelocations.PrivateRoom, StringComparison.Ordinal);
}
