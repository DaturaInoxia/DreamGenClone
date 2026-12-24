using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

public static class AdvanceMatrix
{
    public const string ResponseFailurePrefix = "opening:response-";
    public const string DisplayDebtFailurePrefix = "opening:display-response-owed:";
    public const string JoinRequiresOpenEncounterFailure = "join:requires-open-encounter";

    public static IReadOnlyList<(string WifeId, string OtherId)> ActPairsFor(
        StoryletEntry entry,
        IReadOnlyDictionary<string, string> bindings)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(bindings);
        if (AdvanceResponse.KindOf(entry.Payload) != AdvanceResponse.Act
            || !bindings.TryGetValue(DramaRoles.Wife, out var wifeId))
        {
            return [];
        }

        return ActParticipantsFor(entry, bindings)
            .Where(participant => !string.Equals(participant.AgentId, wifeId, StringComparison.Ordinal))
            .Select(participant => (wifeId, participant.AgentId))
            .ToList();
    }

    public static IReadOnlyList<(string Role, string AgentId)> ActParticipantsFor(
        StoryletEntry entry,
        IReadOnlyDictionary<string, string> bindings)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(bindings);
        if (AdvanceResponse.KindOf(entry.Payload) != AdvanceResponse.Act)
        {
            return [];
        }

        var roleNames = entry.Payload.GroupParticipants is { } groupParticipants
            ? groupParticipants
            : new[] { DramaRoles.Wife }
                .Concat(DramaRoles.OtherBindings(bindings).Select(binding => binding.Key))
                .ToList();
        var participants = new List<(string Role, string AgentId)>(roleNames.Count);
        var participantIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var role in roleNames)
        {
            if (!bindings.TryGetValue(role, out var agentId))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Act storylet '{entry.Id}' declares participant role '{role}' without a concrete binding.");
            }

            if (!participantIds.Add(agentId))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-003",
                    $"Act storylet '{entry.Id}' binds participant agent '{agentId}' more than once.");
            }

            participants.Add((role, agentId));
        }

        return participants;
    }

    public static IReadOnlyList<string> ActFailures(
        StoryletEntry entry,
        IReadOnlyDictionary<string, string> bindings,
        IReadOnlyList<Fact> facts,
        ICelState state,
        AdvanceResponseSettings policy)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(bindings);
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(policy);

        if (AdvanceResponse.KindOf(entry.Payload) != AdvanceResponse.Act)
        {
            return [];
        }

        var initiatorRole = entry.Payload.Initiator?.Role;
        if (initiatorRole is null || !bindings.TryGetValue(initiatorRole, out var initiatorId))
        {
            return [];
        }

        var band = AdvanceResponse.BandOf(entry.Payload);
        var failures = new List<string>();
        foreach (var (targetRole, targetId) in ActParticipantsFor(entry, bindings))
        {
            if (string.Equals(targetId, initiatorId, StringComparison.Ordinal))
            {
                continue;
            }

            var willingness = AdvanceResponse.Willingness(
                state,
                targetId,
                initiatorId,
                targetRole,
                policy,
                band);
            var verdict = AdvanceResponse.VerdictForScore(willingness, policy, band);
            if (!string.Equals(verdict, AdvanceResponse.Accept, StringComparison.Ordinal))
            {
                failures.Add(ResponseFailurePrefix + verdict + ":" + targetId);
            }
        }

        return failures;
    }

    public static string? DisplayDebtFailure(
        StoryletEntry entry,
        IReadOnlyDictionary<string, string> bindings,
        IReadOnlyList<Fact> facts)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(bindings);
        ArgumentNullException.ThrowIfNull(facts);
        if (!PhysicalContact.IsContact(entry.Payload)
            || !bindings.TryGetValue(DramaRoles.Wife, out var wifeId))
        {
            return null;
        }

        foreach (var (role, viewerId) in DramaRoles.OtherBindings(bindings))
        {
            if (!DisplayResponseState.Read(facts, wifeId, viewerId).Owed
                || DisplayResponseState.WritesAdvanceStarted(entry, role))
            {
                continue;
            }

            return DisplayDebtFailurePrefix + viewerId;
        }

        return null;
    }

    public static AdvanceResponseDecision? Resolve(
        StoryletEntry entry,
        IReadOnlyDictionary<string, string> bindings,
        ICelState state,
        AdvanceResponseSettings policy,
        EncounterId? encounterId = null,
        int? encounterSceneNumber = null)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(bindings);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(policy);

        var kind = AdvanceResponse.KindOf(entry.Payload);
        var initiatorRole = entry.Payload.Initiator?.Role;
        if (kind is null
            || initiatorRole is null
            || !bindings.TryGetValue(initiatorRole, out var initiatorId))
        {
            return null;
        }

        if (kind == AdvanceResponse.Join && encounterId is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                $"Join storylet '{entry.Id}' requires the durable id of its open encounter.");
        }
        if (kind == AdvanceResponse.Join
            && (encounterSceneNumber is null or <= 0))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                $"Join storylet '{entry.Id}' requires the scene number of its open encounter.");
        }

        var targets = TargetsFor(entry, kind, initiatorRole, initiatorId, bindings);
        if (targets.Count == 0)
        {
            if (kind == AdvanceResponse.Join)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Join storylet '{entry.Id}' has no bound wife/joining-man consent target.");
            }

            return null;
        }

        var responses = targets.Select(target => AdvanceResponse.ResolveForTarget(
            entry,
            bindings,
            state,
            policy,
            kind,
            initiatorRole,
            initiatorId,
            target.Role,
            target.AgentId,
            encounterId,
            encounterSceneNumber)).ToList();
        var primary = responses[0];
        if (responses.Count == 1)
        {
            return primary;
        }

        return primary with
        {
            AdditionalTargets = responses.Skip(1)
                .Select(response => new AdvanceResponseTargetDecision(
                    response.TargetAgentId,
                    response.TargetRole,
                    response.Verdict,
                    response.Willingness,
                    response.MustInclude,
                    response.MustNot,
                    response.Effects))
                .ToList(),
        };
    }

    private static IReadOnlyList<(string Role, string AgentId)> TargetsFor(
        StoryletEntry entry,
        string kind,
        string initiatorRole,
        string initiatorId,
        IReadOnlyDictionary<string, string> bindings)
    {
        var targets = new List<(string Role, string AgentId)>();
        if (kind == AdvanceResponse.Act)
        {
            targets.AddRange(ActParticipantsFor(entry, bindings)
                .Where(target => !string.Equals(target.AgentId, initiatorId, StringComparison.Ordinal)));
        }
        else if (kind == AdvanceResponse.Join)
        {
            if (string.Equals(initiatorRole, DramaRoles.Wife, StringComparison.Ordinal))
            {
                var joinRoles = entry.Payload.Roles
                    .Select(role => role.Name)
                    .Where(DramaRoles.IsOtherMan)
                    .Distinct(StringComparer.Ordinal)
                    .ToList();
                if (joinRoles.Count != 1)
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-002",
                        $"Join storylet '{entry.Id}' must name exactly one concrete other-man join role.");
                }

                var joinerRole = joinRoles[0];
                if (bindings.TryGetValue(joinerRole, out var joinerId)
                    && !string.IsNullOrWhiteSpace(joinerId))
                {
                    targets.Add((joinerRole, joinerId));
                }
                else
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-002",
                        $"Join storylet '{entry.Id}' initiated by the wife has no bound joining man.");
                }
            }
            else if (DramaRoles.IsOtherMan(initiatorRole)
                && bindings.TryGetValue(DramaRoles.Wife, out var wifeId))
            {
                targets.Add((DramaRoles.Wife, wifeId));
            }
            else
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Join storylet '{entry.Id}' must be initiated by the wife or a bound other-man role.");
            }
        }
        else if (kind == AdvanceResponse.Display && string.Equals(initiatorRole, DramaRoles.Wife, StringComparison.Ordinal))
        {
            targets.AddRange(DramaRoles.OtherBindings(bindings)
                .Select(binding => (binding.Key, binding.Value)));
        }
        else if (AdvanceResponse.TargetRoleOf(initiatorRole) is { } targetRole
            && bindings.TryGetValue(targetRole, out var targetId))
        {
            targets.Add((targetRole, targetId));
        }

        return targets;
    }
}
