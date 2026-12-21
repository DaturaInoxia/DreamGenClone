using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Social;

/// <summary>
/// One live intention: the agent, the storylet it wants, the agenda tag the storylet carries, and the strength the
/// agent's own state gives it (DATA-MODEL 3.2 <c>Storylet.intention.strength</c>).
/// </summary>
public sealed record AgentIntention(string AgentId, string StoryletId, string AgendaTag, decimal Strength);

/// <summary>
/// Stage 3's derived intentions (ARCHITECTURE-V2 section 10: "intentions are derived per agent at every step from its
/// own state and view"). It is the input the selector's intention term reads, so the two stages can never disagree, and
/// its <see cref="ToEventPayload"/> shape is the <c>DramaIntentionsComputed</c> metadata
/// (<c>{agents: {agentId: {agendaTag: strength}}}</c>, DATA-MODEL 13).
/// </summary>
public sealed record IntentionsSnapshot(IReadOnlyList<AgentIntention> Intentions)
{
    /// <summary>
    /// The strength the agent's live intention gives the storylet, or <c>false</c> when the agent has no live intention
    /// for it (the storylet's intention predicate does not hold). Never a default: absence is a real answer.
    /// </summary>
    public bool TryGetStrength(string agentId, string storyletId, out decimal strength)
    {
        foreach (var intention in Intentions)
        {
            if (string.Equals(intention.AgentId, agentId, StringComparison.Ordinal)
                && string.Equals(intention.StoryletId, storyletId, StringComparison.Ordinal))
            {
                strength = intention.Strength;
                return true;
            }
        }

        strength = 0m;
        return false;
    }

    /// <summary>
    /// The debug payload: per agent, per agenda tag, the strongest live intention for that agenda (a storylet may carry
    /// more than one agenda tag, and several storylets may share one agenda).
    /// </summary>
    public SortedDictionary<string, SortedDictionary<string, decimal>> ToEventPayload()
    {
        var payload = new SortedDictionary<string, SortedDictionary<string, decimal>>(StringComparer.Ordinal);
        foreach (var intention in Intentions)
        {
            if (!payload.TryGetValue(intention.AgentId, out var agendas))
            {
                agendas = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
                payload[intention.AgentId] = agendas;
            }

            if (!agendas.TryGetValue(intention.AgendaTag, out var existing) || intention.Strength > existing)
            {
                agendas[intention.AgendaTag] = intention.Strength;
            }
        }

        return payload;
    }
}

/// <summary>
/// B-170 T-S2-30 / ARCHITECTURE-V2 section 11 item 1: computes every live intention from each agent's own state.
/// A non-<c>World</c> storylet's <c>intention.predicate</c> and <c>intention.strength</c> are evaluated with exactly one
/// binding — the initiator role mapped to the agent — so an intention that tried to read another agent's private state
/// would have no binding to read it through and fails with <c>DRAMA-CEL-003</c>. Pure: no clock, no randomness.
/// </summary>
public static class IntentionCalculator
{
    public const string AgendaTagPrefix = "agenda:";

    public static IntentionsSnapshot Compute(
        IReadOnlyList<AgentRuntime> agents,
        IReadOnlyList<StoryletEntry> storylets,
        ICelState state)
    {
        ArgumentNullException.ThrowIfNull(agents);
        ArgumentNullException.ThrowIfNull(storylets);
        ArgumentNullException.ThrowIfNull(state);

        var sortedAgents = new List<AgentRuntime>(agents);
        sortedAgents.Sort((left, right) => string.CompareOrdinal(left.AgentId, right.AgentId));

        var sortedStorylets = new List<StoryletEntry>(storylets);
        sortedStorylets.Sort((left, right) => string.CompareOrdinal(left.Id, right.Id));

        var intentions = new List<AgentIntention>();

        foreach (var storylet in sortedStorylets)
        {
            var initiatorRole = storylet.Payload.Initiator.Role;
            if (initiatorRole is null)
            {
                // World-initiated storylets are keyed to world state and clock time, not to a character's intention
                // (DATA-MODEL 3.2: intention is required unless initiator.world).
                continue;
            }

            var agendaTags = AgendaTags(storylet);
            if (storylet.Payload.Intention is null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='Storylet', EntryId='{storylet.Id}' field 'intention': required for a character initiator.");
            }

            var predicate = CelParser.Parse(storylet.Payload.Intention.Predicate);
            var strengthExpression = CelParser.Parse(storylet.Payload.Intention.Strength);

            foreach (var agent in sortedAgents)
            {
                // MULTIPLE OTHER MEN (2026-11-23): a storylet initiated by `other` is an intention ANY other man can
                // hold; the pool rule is shared with the role binder so the two stages can never disagree about who is
                // eligible to act.
                if (!DramaRoles.SlotMatches(initiatorRole, agent.Role))
                {
                    continue;
                }

                var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
                {
                    [initiatorRole] = agent.AgentId,
                };

                var holds = CelEvaluator.Evaluate(predicate, state, bindings);
                if (holds is not bool predicateValue)
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CEL-003",
                        $"Kind='Storylet', EntryId='{storylet.Id}' field 'intention.predicate': expected Bool, got {holds.GetType().Name}.");
                }

                if (!predicateValue)
                {
                    continue;
                }

                var strengthValue = CelEvaluator.Evaluate(strengthExpression, state, bindings);
                if (strengthValue is not decimal strength)
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CEL-003",
                        $"Kind='Storylet', EntryId='{storylet.Id}' field 'intention.strength': expected Number, got {strengthValue.GetType().Name}.");
                }

                if (strength < 0m)
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CEL-003",
                        $"Kind='Storylet', EntryId='{storylet.Id}' field 'intention.strength': {strength} is negative.");
                }

                foreach (var agendaTag in agendaTags)
                {
                    intentions.Add(new AgentIntention(agent.AgentId, storylet.Id, agendaTag, strength));
                }
            }
        }

        return new IntentionsSnapshot(intentions);
    }

    /// <summary>
    /// The <c>agenda:*</c> tags a character-initiated storylet carries, sorted ordinally. A character-initiated storylet
    /// without one cannot contribute an agenda and fails fast (V-012/NS-3 build on agenda tags, and the
    /// <c>DramaIntentionsComputed</c> payload is keyed by them).
    /// </summary>
    public static IReadOnlyList<string> AgendaTags(StoryletEntry storylet)
    {
        ArgumentNullException.ThrowIfNull(storylet);

        var tags = new List<string>();
        foreach (var tag in storylet.Payload.Tags)
        {
            if (tag.StartsWith(AgendaTagPrefix, StringComparison.Ordinal))
            {
                tags.Add(tag);
            }
        }

        if (tags.Count == 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='Storylet', EntryId='{storylet.Id}' field 'tags': a character-initiated storylet requires at least one 'agenda:*' tag.");
        }

        tags.Sort(StringComparer.Ordinal);
        return tags;
    }
}
