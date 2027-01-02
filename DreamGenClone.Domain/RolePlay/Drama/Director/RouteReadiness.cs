using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Cel;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

public sealed record RouteReadinessResult(
    bool Ready,
    IReadOnlyList<string> AdmittedActFamilies,
    int? HighestAdmittedBand,
    bool FinishPermitted,
    string? FailureReason);

public static class RouteReadiness
{
    public static RouteReadinessResult Evaluate(
        StoryletEntry route,
        IReadOnlyDictionary<string, string> bindings,
        string destinationLocationId,
        SelectionRequest request,
        int minAdmittedBand)
    {
        ArgumentNullException.ThrowIfNull(route);
        ArgumentNullException.ThrowIfNull(bindings);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationLocationId);
        if (request.RoutePolicy is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"RouteReadiness for '{route.Id}' requires EngineSettings.routes; route readiness has no code default.");
        }

        if (!bindings.TryGetValue(DramaRoles.Wife, out var wifeId))
        {
            return new RouteReadinessResult(false, [], null, false,
                "route:not-willing-concrete-pair");
        }
        var partners = DramaRoles.OtherBindings(bindings)
            .Select(binding => binding.Value)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        if (partners.Length == 0)
        {
            return new RouteReadinessResult(false, [], null, false,
                "route:not-willing-concrete-pair");
        }

        if (request.State is not StateCelView projected)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                $"RouteReadiness for '{route.Id}' requires the live StateCelView projection; a synthetic ICelState cannot project a destination.");
        }
        var husband = request.Agents.FirstOrDefault(agent =>
            string.Equals(agent.Role, DramaRoles.Husband, StringComparison.Ordinal));
        if (husband is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"RouteReadiness for '{route.Id}' requires a husband agent on the live cast.");
        }

        var admittedFamilies = new SortedSet<string>(StringComparer.Ordinal);
        int? highestBand = null;
        var failures = new List<string>();
        var admittedCodes = new SortedSet<string>(StringComparer.Ordinal);

        foreach (var partnerBinding in DramaRoles.OtherBindings(bindings))
        {
            var partnerRole = partnerBinding.Key;
            var partnerId = partnerBinding.Value;
            var destination = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [wifeId] = destinationLocationId,
                [partnerId] = destinationLocationId,
            };
            var projectedView = projected.WithAgentsAt(destination);
            foreach (var candidate in request.Candidates)
            {
                var code = ActRungs.CodeOf(candidate.Payload);
                if (code is null
                    || AdvanceResponse.KindOf(candidate.Payload) != AdvanceResponse.Act)
                {
                    continue;
                }
                if (candidate.Payload.GroupParticipants is { Count: > 2 }
                    || candidate.Payload.GroupParticipants?.Contains(DramaRoles.Husband, StringComparer.Ordinal) == true)
                {
                    continue;
                }
                if (candidate.Payload.Roles.Any(role =>
                        !string.Equals(role.Name, DramaRoles.Wife, StringComparison.Ordinal)
                        && !DramaRoles.IsOtherMan(role.Name)
                        && !string.Equals(role.Name, DramaRoles.Husband, StringComparison.Ordinal)))
                {
                    continue;
                }
                if (candidate.Payload.Roles.Any(role =>
                        string.Equals(role.Name, DramaRoles.Husband, StringComparison.Ordinal)))
                {
                    continue;
                }
                if (candidate.Payload.Roles.Count(role =>
                        DramaRoles.IsOtherMan(role.Name)) > 1
                    && candidate.Payload.GroupParticipants is null)
                {
                    continue;
                }

                var pairBindings = new Dictionary<string, string>(bindings, StringComparer.Ordinal)
                {
                    [DramaRoles.Wife] = wifeId,
                };
                foreach (var role in pairBindings.Keys
                    .Where(role => DramaRoles.IsOtherMan(role))
                    .ToArray())
                {
                    pairBindings.Remove(role);
                }
                var candidateOtherRoles = candidate.Payload.Roles
                    .Select(role => role.Name)
                    .Where(DramaRoles.IsOtherMan)
                    .ToArray();
                if (candidateOtherRoles.Contains(partnerRole, StringComparer.Ordinal))
                {
                    pairBindings[partnerRole] = partnerId;
                }
                else if (candidateOtherRoles.Contains(DramaRoles.Other, StringComparer.Ordinal))
                {
                    pairBindings[DramaRoles.Other] = partnerId;
                }
                else
                {
                    continue;
                }

                var band = AdvanceResponse.BandOf(candidate.Payload);
                if (band < minAdmittedBand)
                {
                    continue;
                }

                var celBindings = pairBindings.ToDictionary(
                    pair => pair.Key,
                    pair => (object)pair.Value,
                    StringComparer.Ordinal);
                var preconditions = CelEvaluator.Evaluate(
                    CelParser.Parse(candidate.Payload.Preconditions),
                    projectedView,
                    celBindings);
                if (preconditions is not bool holds)
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CEL-003",
                        $"RouteReadiness for '{route.Id}' requires Storylet '{candidate.Id}' preconditions to return Bool.");
                }
                if (!holds || BoundaryBlocked(candidate, pairBindings, projectedView, request)
                    || HasHardLimit(candidate, pairBindings, request.Agents))
                {
                    if (!holds)
                    {
                        failures.Add("precondition:false");
                    }
                    continue;
                }

                var consentFailures = AdvanceMatrix.ActFailures(
                    candidate,
                    pairBindings,
                    projectedView.State.Facts,
                    projectedView,
                    request.AdvanceResponsePolicy
                        ?? throw new DramaConfigurationException(
                            "DRAMA-CFG-002",
                            $"RouteReadiness for '{route.Id}' requires EngineSettings.advanceResponse; target consent has no code default."));
                if (consentFailures.Count > 0)
                {
                    failures.AddRange(consentFailures);
                    continue;
                }

                if (request.Setup is not null && request.ExposureRisk is not null)
                {
                    var place = request.Locations.FirstOrDefault(location =>
                        string.Equals(location.Id, destinationLocationId, StringComparison.Ordinal));
                    if (place is null)
                    {
                        throw new DramaConfigurationException(
                            "DRAMA-CFG-002",
                            $"RouteReadiness for '{route.Id}' requires destination location '{destinationLocationId}' in the live location catalog.");
                    }

                    var innerCircle = new HashSet<string>(StringComparer.Ordinal) { wifeId, partnerId };
                    var openKnowledge = SituationKnowledge.Of(
                        projectedView.State.Facts,
                        husband.AgentId,
                        wifeId) == KnowledgeState.Open;
                    var exposure = ExposurePolicy.Evaluate(
                        projectedView,
                        request.Setup,
                        place,
                        destinationLocationId,
                        candidate,
                        request.ExposureRisk,
                        wifeId,
                        partnerId,
                        husband.AgentId,
                        innerCircle,
                        openKnowledge);
                    if (exposure is { Allowed: false })
                    {
                        failures.Add(exposure.Failure is { Length: > 0 }
                            ? exposure.Failure
                            : throw new DramaConfigurationException(
                                "DRAMA-CFG-002",
                                $"Exposure readiness for '{route.Id}' returned an allowed=false result without a named failure."));
                        continue;
                    }
                }

                admittedFamilies.Add(AdmittedFamily(code));
                admittedCodes.Add(code);
                highestBand = highestBand is null ? band : Math.Max(highestBand.Value, band);
            }
        }

        var families = admittedFamilies.ToArray();
        if (families.Length == 0)
        {
            return new RouteReadinessResult(false, [], highestBand, false,
                failures.Count == 0 ? "route:no-admitted-act-family" : "route:not-willing-for-encounter");
        }

        var finishPermitted = false;
        if (request.FinishMoves is { Count: > 0 } moves)
        {
            var finishPolicy = request.FinishPolicy
                ?? throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"RouteReadiness for '{route.Id}' requires EngineSettings.finish when evaluating finish permission.");
            foreach (var partnerId in partners)
            {
                foreach (var code in admittedCodes)
                {
                    var finishRequest = FinishMoveSelector.ForState(
                        request.Agents,
                        wifeId,
                        partnerId,
                        code,
                        moves);
                    if (finishRequest is not null
                        && FinishSelectionPolicy.PermittedMoves(
                            finishRequest,
                            finishRequest.HerArousal,
                            finishPolicy).Count > 0)
                    {
                        finishPermitted = true;
                        break;
                    }
                }
                if (finishPermitted)
                {
                    break;
                }
            }
        }

        return new RouteReadinessResult(true, families, highestBand, finishPermitted, null);
    }

    private static string AdmittedFamily(string code)
    {
        if (code.Length > 0 && code[0] is '1' or '2')
        {
            if (string.Equals(code, "2e", StringComparison.Ordinal))
            {
                return "grinding";
            }
            return "warm-up";
        }
        return AgentPolicy.ActFamilyKey(code)
            ?? throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"RouteReadiness cannot classify admitted act code '{code}' without an authored act-family mapping.");
    }

    private static bool HasHardLimit(
        StoryletEntry candidate,
        IReadOnlyDictionary<string, string> bindings,
        IReadOnlyList<AgentRuntime> agents)
    {
        foreach (var binding in bindings)
        {
            var agent = agents.FirstOrDefault(value =>
                string.Equals(value.AgentId, binding.Value, StringComparison.Ordinal));
            if (agent is null)
            {
                continue;
            }
            foreach (var limit in agent.Limits)
            {
                if (limit.Hard && candidate.Payload.Tags.Contains(limit.Tag, StringComparer.Ordinal))
                {
                    return true;
                }
            }
        }
        return false;
    }

    private static bool BoundaryBlocked(
        StoryletEntry candidate,
        IReadOnlyDictionary<string, string> bindings,
        ICelState state,
        SelectionRequest request)
    {
        if (request.Setup is null)
        {
            return false;
        }
        var applicable = BoundaryRuleApplicability.Select(
            request.BoundaryRules,
            request.ScenarioId,
            request.Setup.Cast);
        var celBindings = bindings.ToDictionary(
            pair => pair.Key,
            pair => (object)pair.Value,
            StringComparer.Ordinal);
        foreach (var rule in applicable)
        {
            switch (rule.Payload.Kind)
            {
                case BoundaryKind.Tag:
                    if (rule.Payload.Tags is null)
                    {
                        throw new DramaConfigurationException(
                            "DRAMA-CFG-002",
                            $"Kind='BoundaryRule', EntryId='{rule.Id}' field 'tags': required for a Tag boundary.");
                    }
                    if (rule.Payload.Tags.Any(tag =>
                            candidate.Payload.Tags.Contains(tag, StringComparer.Ordinal)))
                    {
                        return true;
                    }
                    break;
                case BoundaryKind.Predicate:
                    if (rule.Payload.Predicate is null)
                    {
                        throw new DramaConfigurationException(
                            "DRAMA-CFG-002",
                            $"Kind='BoundaryRule', EntryId='{rule.Id}' field 'predicate': required for a Predicate boundary.");
                    }
                    var value = CelEvaluator.Evaluate(
                        CelParser.Parse(rule.Payload.Predicate),
                        state,
                        celBindings);
                    if (value is true)
                    {
                        return true;
                    }
                    if (value is not bool)
                    {
                        throw new DramaConfigurationException(
                            "DRAMA-CEL-003",
                            $"Kind='BoundaryRule', EntryId='{rule.Id}' predicate did not return Bool.");
                    }
                    break;
                case BoundaryKind.Lexicon:
                    if (rule.Payload.Lexicon is null)
                    {
                        throw new DramaConfigurationException(
                            "DRAMA-CFG-002",
                            $"Kind='BoundaryRule', EntryId='{rule.Id}' field 'lexicon': required for a Lexicon boundary.");
                    }
                    if (rule.Payload.Lexicon.Any(term => ContractMentions(candidate, term)))
                    {
                        return true;
                    }
                    break;
                default:
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-002",
                        $"Kind='BoundaryRule', EntryId='{rule.Id}' field 'kind': unknown kind '{rule.Payload.Kind}'.");
            }
        }
        return false;
    }

    private static bool ContractMentions(StoryletEntry candidate, string term)
    {
        var contract = candidate.Payload.Contract;
        if (Mentions(contract.MustInclude, term)
            || Mentions(contract.MustNot, term)
            || contract.StopCondition.Contains(term, StringComparison.Ordinal))
        {
            return true;
        }
        foreach (var check in candidate.Payload.Checks)
        {
            foreach (var outcome in check.Outcomes)
            {
                if (Mentions(outcome.Contract.MustInclude, term)
                    || Mentions(outcome.Contract.MustNot, term))
                {
                    return true;
                }
            }
        }
        return false;
    }

    private static bool Mentions(IReadOnlyList<string> clauses, string term)
        => clauses.Any(clause => clause.Contains(term, StringComparison.Ordinal));
}
