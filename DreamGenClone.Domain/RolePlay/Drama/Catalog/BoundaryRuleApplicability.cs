using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Domain.RolePlay.Drama.Catalog;

/// <summary>
/// BOUNDARY-PROSE (2026-11-22): the ONE applicability rule for a hard boundary, used wherever the engine decides which
/// rules are in force for a session/step (the step catalog's rule set, the contract, the verifier, and the extraction
/// gate all read the same answer from it).
/// <para>
/// A <c>Global</c> rule ALWAYS applies: it is the operator's standing limit, and a scenario cannot remove it by declaring
/// a shorter <c>boundaryRuleIds</c> list (the measured 2026-11-22 session <c>196885ea</c> declared none, so the global
/// no-same-sex rule never reached the writer's contract and a closing paragraph staged a kiss between two men). A
/// scenario-scoped rule applies when its scope names this scenario; a character-scoped rule applies when the scope names
/// an agent or character definition in the cast. <see cref="CastMember"/> is the scenario setup's cast, so the rule can
/// see both the agent id and the character definition id the scope may use.
/// </para>
/// </summary>
public static class BoundaryRuleApplicability
{
    public static bool Applies(BoundaryRule rule, string scenarioId, IReadOnlyList<CastMember> cast)
    {
        ArgumentNullException.ThrowIfNull(rule);
        ArgumentException.ThrowIfNullOrWhiteSpace(scenarioId);
        ArgumentNullException.ThrowIfNull(cast);

        switch (rule.Scope)
        {
            case GlobalBoundaryScope:
                return true;

            case ScenarioBoundaryScope scenario:
                return string.Equals(scenario.Scenario, scenarioId, StringComparison.Ordinal);

            case CharacterBoundaryScope character:
                foreach (var member in cast)
                {
                    if (string.Equals(member.AgentId, character.Character, StringComparison.Ordinal)
                        || string.Equals(member.CharacterDefinitionId, character.Character, StringComparison.Ordinal))
                    {
                        return true;
                    }
                }

                return false;

            default:
                // An unknown scope shape is a configuration error, not "does not apply": silently dropping a hard
                // boundary is exactly the failure this helper exists to prevent.
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Boundary rule scope '{rule.Scope.GetType().Name}' is unknown; a hard boundary cannot be silently "
                    + "skipped.");
        }
    }

    /// <summary>Every rule in <paramref name="rules"/> that applies to the scenario/cast, in the input order.</summary>
    public static IReadOnlyList<BoundaryRuleEntry> Select(
        IEnumerable<BoundaryRuleEntry> rules,
        string scenarioId,
        IReadOnlyList<CastMember> cast)
    {
        ArgumentNullException.ThrowIfNull(rules);

        var selected = new List<BoundaryRuleEntry>();
        foreach (var rule in rules)
        {
            if (Applies(rule.Payload, scenarioId, cast))
            {
                selected.Add(rule);
            }
        }

        return selected;
    }
}
