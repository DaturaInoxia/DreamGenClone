using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>Pure live inputs shared by opening and commit-time material-change resolution.</summary>
public sealed record EncounterPolicyContext(EncounterPolicyResolver Resolver, ScenarioSetup Setup, DramaState State,
    SessionSettings Settings, IReadOnlyDictionary<string, decimal> LocationPrivacy, RecentBeatWindow Recent,
    decimal? MaxCoverDiscoverRisk = null)
{
    public EncounterFrame Open(IReadOnlyDictionary<string, string> bindings, int sceneNumber,
        string locationId, bool husbandParticipates)
    {
        ArgumentNullException.ThrowIfNull(bindings);
        if (!bindings.TryGetValue(DramaRoles.Wife, out var wife))
            throw Invalid("Encounter opening requires a bound wife.");
        var boundAgents = bindings.Values.Distinct(StringComparer.Ordinal)
            .Select(id => State.Agents.TryGetValue(id, out var agent)
                ? agent
                : throw Invalid($"Encounter opening binding '{id}' is not present in state."))
            .ToList();
        if (!State.Agents.TryGetValue(wife, out var wifeAgent)
            || !string.Equals(wifeAgent.Role, DramaRoles.Wife, StringComparison.Ordinal))
            throw Invalid($"Encounter opening binding '{DramaRoles.Wife}' must name a wife.");

        var men = boundAgents.Where(agent => DramaRoles.IsOtherMan(agent.Role))
            .Select(agent => agent.AgentId).ToList();
        var thirdParticipants = boundAgents
            .Where(agent => !string.Equals(agent.Role, DramaRoles.Wife, StringComparison.Ordinal)
                && !DramaRoles.IsOtherMan(agent.Role)
                && !string.Equals(agent.Role, DramaRoles.Husband, StringComparison.Ordinal))
            .Select(agent => agent.AgentId).ToList();
        var husbands = State.Agents.Values.Where(agent => agent.Role == DramaRoles.Husband).ToList();
        if (husbands.Count > 1)
            throw Invalid("Encounter opening requires at most one husband in the cast.");
        var husband = husbands.SingleOrDefault()?.AgentId;
        if (husbandParticipates && (husband is null || !boundAgents.Any(agent => agent.AgentId == husband)))
            throw Invalid("A participating husband must be among the encounter's bound participants.");
        var role = husbandParticipates ? EncounterHusbandRole.Participant
            : husband is null ? EncounterHusbandRole.Absent : EncounterHusbandRole.Outsider;
        var participants = new EncounterParticipantSet(wife, men, [], role, husband, thirdParticipants, Capacity());
        var pinnedCoverZoneId = ActiveCoverZoneId(State.Facts, wife, men);
        return Resolve(participants, Origin(State.Facts, participants), sceneNumber, sceneNumber, locationId, locationId,
            pinnedCoverZoneId);
    }

    public EncounterFrame Successor(EncounterFrame previous, IReadOnlyList<Fact> facts, bool force)
    {
        var id = previous.EncounterId ?? throw Invalid("A policy successor requires a durable encounter id.");
        var participants = Participants(previous, facts);
        var location = State.Agents[participants.WifeId].LocationId
            ?? throw Invalid($"Encounter '{id.Value}' wife has no location.");
        var place = Place(location);
        var environment = SceneBriefBuilder.SelectEnvironment(Setup, new StateCelView(State with { Facts = facts },
            Settings, LocationPrivacy, Recent));
        var origin = previous.Axes?.Origin ?? throw Invalid($"Encounter '{id.Value}' has no D-527 axes.");
        var pinnedCoverZoneId = string.Equals(location, previous.CurrentLocationId, StringComparison.Ordinal)
            ? previous.CoverZoneId
            : null;
        var reading = EncounterAxesDerivation.Derive(
            participants,
            State with { Facts = facts },
            place,
            environment,
            origin,
            MaxCoverDiscoverRisk,
            pinnedCoverZoneId);
        if (!force && reading.MaterialContext == previous.MaterialContext)
            return previous;
        return EncounterFrameResolver.Resolve(Resolver, reading, previous.EncounterNumber, previous.SceneNumber,
            previous.OpenSceneLocationId, location) with
        {
            EncounterId = id,
            MaterialChangeSeq = previous.MaterialChangeSeq,
            RouteDestinationId = previous.RouteDestinationId,
            RouteCompletedAtStep = previous.RouteCompletedAtStep,
        };
    }

    public EncounterParticipantSet Participants(EncounterFrame frame, IReadOnlyList<Fact> facts)
        => ParticipantsFor(frame, facts, State, Capacity());

    public static EncounterParticipantSet ParticipantsFor(EncounterFrame frame, IReadOnlyList<Fact> facts,
        DramaState state, int maxOtherMen)
        => ParticipantsFor(frame, facts, state.Agents, maxOtherMen);

    public static EncounterParticipantSet ParticipantsFor(EncounterFrame frame, IReadOnlyList<Fact> facts,
        IReadOnlyDictionary<string, AgentRuntime> agents, int maxOtherMen)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(agents);
        var id = frame.EncounterId ?? throw Invalid("Encounter participant projection requires a durable id.");
        var scoped = facts.Where(fact => fact.Args.TryGetValue("encounter", out var value)
            && value is string text && text == id.Value).ToList();
        var open = scoped.SingleOrDefault(fact => fact.FactTypeId == SceneBoundary.OpenFactType)
            ?? throw Invalid($"Encounter '{id.Value}' has no unique scene-open.");
        var ids = ActiveEncounterRegistry.ParticipantIds(open);
        AgentRuntime Agent(string agentId)
            => agents.TryGetValue(agentId, out var agent)
                ? agent
                : throw Invalid($"Encounter '{id.Value}' names missing agent '{agentId}'.");

        var wife = ids.SingleOrDefault(agentId => Agent(agentId).Role == DramaRoles.Wife)
            ?? throw Invalid($"Encounter '{id.Value}' has no unique wife.");
        var men = ids.Where(agentId => DramaRoles.IsOtherMan(Agent(agentId).Role))
            .Concat(scoped.Where(fact => fact.FactTypeId == ActiveEncounterRegistry.JoinedFactType)
                .Select(fact => FactText(fact, "agent"))).ToHashSet(StringComparer.Ordinal);
        var departed = scoped.Where(fact => fact.FactTypeId == ActiveEncounterRegistry.LeftFactType)
            .Select(fact => FactText(fact, "agent")).ToHashSet(StringComparer.Ordinal);
        var finished = scoped.Where(fact => fact.FactTypeId == SceneBoundary.FinishFactType
                && !FinishTerminal.IsInAct(fact)).Select(fact => FactText(fact, "a"))
            .Where(men.Contains).ToHashSet(StringComparer.Ordinal);
        var husbands = agents.Values.Where(agent => agent.Role == DramaRoles.Husband).ToList();
        if (husbands.Count > 1)
            throw Invalid($"Encounter '{id.Value}' has more than one husband agent.");
        var husband = husbands.SingleOrDefault()?.AgentId;
        var role = husband is null ? EncounterHusbandRole.Absent
            : ids.Contains(husband) ? EncounterHusbandRole.Participant
            : frame.Axes?.HusbandRole == EncounterHusbandRole.KnownWatcher ? EncounterHusbandRole.KnownWatcher
            : EncounterHusbandRole.Outsider;
        return new EncounterParticipantSet(wife, men.Except(finished).Except(departed), finished,
            departed, role, husband, ids.Where(agentId => agentId != wife && agentId != husband && !men.Contains(agentId)), maxOtherMen);
    }

    private EncounterFrame Resolve(EncounterParticipantSet participants, EncounterOrigin origin, int encounterNumber,
        int sceneNumber, string openingLocation, string location, string? pinnedCoverZoneId = null)
    {
        var environment = SceneBriefBuilder.SelectEnvironment(Setup, new StateCelView(State, Settings, LocationPrivacy, Recent));
        var reading = EncounterAxesDerivation.Derive(
            participants,
            State,
            Place(location),
            environment,
            origin,
            MaxCoverDiscoverRisk,
            pinnedCoverZoneId);
        return EncounterFrameResolver.Resolve(Resolver, reading, encounterNumber, sceneNumber, openingLocation, location);
    }

    private LocationDefinition Place(string id) => Setup.Locations.SingleOrDefault(place => place.Id == id)
        ?? throw new DramaConfigurationException("DRAMA-CFG-002", $"Encounter place '{id}' is not authored.");

    private static string? ActiveCoverZoneId(IReadOnlyList<Fact> facts, string wifeId, IReadOnlyList<string> otherIds)
    {
        var concealment = ConcealmentState.InForce(facts);
        foreach (var record in concealment.Records)
        {
            if (!string.Equals(record.FactTypeId, "cover", StringComparison.Ordinal)
                || string.Equals(record.Cover, ConcealmentState.NoCover, StringComparison.OrdinalIgnoreCase)
                || !record.Agents.Contains(wifeId, StringComparer.Ordinal))
            {
                continue;
            }
            if (!otherIds.Any(otherId => record.Agents.Contains(otherId, StringComparer.Ordinal)))
            {
                continue;
            }
            var fact = facts.ElementAtOrDefault(record.Order - 1);
            if (fact is null)
            {
                continue;
            }
            if (fact.Args.TryGetValue("zoneId", out var zone)
                && zone is string zoneValue
                && !string.IsNullOrWhiteSpace(zoneValue))
            {
                return zoneValue;
            }
        }
        return null;
    }

    private int Capacity() => Setup.MaxOtherMen
        ?? throw new DramaConfigurationException("DRAMA-CFG-002", "ScenarioSetup.maxOtherMen is required.");

    private static EncounterOrigin Origin(IReadOnlyList<Fact> facts, EncounterParticipantSet participants)
    {
        var close = facts.Where(fact => fact.FactTypeId == SceneBoundary.CloseFactType
                && Names(fact, participants.WifeId)).Select(fact => fact.StepIndex).DefaultIfEmpty(-1).Max();
        var afterClose = facts.Where(fact => fact.StepIndex > close).ToList();
        var plannedRoute = afterClose.Any(fact => fact.FactTypeId == "scene-beat"
            && Names(fact, participants.WifeId)
            && (Has(fact, "code", "world.commit.a-private-room")
                || Has(fact, "code", "brief.slip-away")
                || Has(fact, "code", "brief.slip-away.hungry")
                || Has(fact, "code", "brief.slip-away.escaping")));
        var privateCommitment = afterClose.Any(fact =>
            fact.FactTypeId == "private-room-committed"
            && Names(fact, participants.WifeId));
        return plannedRoute || privateCommitment || afterClose.Any(fact =>
            (Names(fact, participants.WifeId)
                && (fact.FactTypeId is "secret-meeting" or "slipped-away"
                    || (fact.FactTypeId == "offer-answered" && Has(fact, "answer", "accepted"))))
            || (fact.FactTypeId == "advance-answered"
                && Names(fact, participants.WifeId)
                && Has(fact, "kind", "formal")
                && Has(fact, "verdict", "accept")
                && afterClose.Any(route => route.FactTypeId == "scene-beat"
                    && Names(route, participants.WifeId)
                    && (Has(route, "code", "world.commit.a-private-room")
                        || Has(route, "code", "brief.slip-away")
                        || Has(route, "code", "brief.slip-away.hungry")
                        || Has(route, "code", "brief.slip-away.escaping"))))
            || (fact.FactTypeId == "scene-beat" && Has(fact, "code", "world.commit.a-private-room")
                && afterClose.Any(related => related.StepIndex == fact.StepIndex
                    && related.FactTypeId == "joined-activity" && Names(related, participants.WifeId))))
            ? EncounterOrigin.Planned : EncounterOrigin.Spontaneous;
    }

    private static bool Names(Fact fact, string id) => fact.Args.Values.Any(value => value is string text && text == id);
    private static bool Has(Fact fact, string key, string value) =>
        fact.Args.TryGetValue(key, out var raw) && raw is string text && text == value;
    private static string FactText(Fact fact, string key) => fact.Args.TryGetValue(key, out var raw) && raw is string text
        ? text : throw Invalid($"Fact '{fact.FactId}' requires '{key}'.");
    private static DramaConfigurationException Invalid(string message) => new("DRAMA-CFG-003", message);
}
