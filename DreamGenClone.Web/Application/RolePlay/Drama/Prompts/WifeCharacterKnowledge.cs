using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Prompts;

/// <summary>
/// D-494 (operator, 2026-12-19): the wife knowledge block that carries BOTH men's full physical descriptions - and
/// therefore their endowment and sexual-performance bands - into the prompts. The shared scene writer needs them to write
/// Becky's spoken comparison; Becky's own position prompt needs them for her private. Ken (her husband) is known always;
/// Dean (the other man) is known only once the pair has crossed (<c>crossed</c>, the first genital contact), because
/// before that she has not been with him and does not know his body (the D-494 exception to the old D-172 body gate).
/// Before the crossing the block gives her what she can see of Dean (the appearance) and says plainly that she does not
/// yet know his body or performance; it never hands her his bands.
/// </summary>
public static class WifeCharacterKnowledge
{
    /// <summary>The two-men knowledge block for this state, or null when the cast does not carry the three principals.</summary>
    public static string? Build(DramaStepCatalog catalog, DramaState state)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(state);

        AgentRuntime? wife = null;
        AgentRuntime? other = null;
        AgentRuntime? husband = null;
        foreach (var agent in state.Agents.Values)
        {
            if (string.Equals(agent.Role, DramaRoles.Wife, StringComparison.Ordinal))
            {
                wife = agent;
            }
            else if (string.Equals(agent.Role, DramaRoles.Husband, StringComparison.Ordinal))
            {
                husband = agent;
            }
            else if (DramaRoles.IsOtherMan(agent.Role))
            {
                other ??= agent;
            }
        }

        if (wife is null || other is null || husband is null)
        {
            return null;
        }

        var wifeDefinition = Definition(catalog, wife);
        var otherDefinition = Definition(catalog, other);
        var husbandDefinition = Definition(catalog, husband);
        if (otherDefinition is null || husbandDefinition is null)
        {
            return null;
        }

        var crossed = PostCrossing.HasCrossed(state.Facts, wife.AgentId, other.AgentId);
        return Build(
            crossed,
            wife.DisplayName,
            other.DisplayName,
            otherDefinition,
            husband.DisplayName,
            husbandDefinition,
            wifeDefinition);
    }

    /// <summary>
    /// The pure block: the other man's line is full after the crossing, appearance-only before it. D-496 adds the
    /// wife+other pair instruction after the crossing, when the wife's definition is supplied: the bodies' meanings
    /// (his skill/endowment, her tightness/wetness/sensitivity/orgasmic capacity) and how they combine. The pair line
    /// never appears before the crossing, so the operator's exception still holds.
    /// </summary>
    public static string Build(
        bool crossed,
        string wifeDisplayName,
        string otherDisplayName,
        CharacterDefinition other,
        string husbandDisplayName,
        CharacterDefinition husband,
        CharacterDefinition? wife = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(wifeDisplayName);
        ArgumentException.ThrowIfNullOrWhiteSpace(otherDisplayName);
        ArgumentNullException.ThrowIfNull(other);
        ArgumentException.ThrowIfNullOrWhiteSpace(husbandDisplayName);
        ArgumentNullException.ThrowIfNull(husband);

        var lines = new List<string>(3);
        if (crossed)
        {
            lines.Add($"{otherDisplayName} (other): {CharacterDescriptionBuilder.Text(other)}");
        }
        else
        {
            lines.Add(
                $"{otherDisplayName} (other): {CharacterDescriptionBuilder.AppearanceText(other)} - {wifeDisplayName} "
                + $"has not yet been with {otherDisplayName}; she knows what she can see of him, not his body or performance.");
        }

        lines.Add($"{husbandDisplayName} (husband): {CharacterDescriptionBuilder.Text(husband)}");
        if (crossed
            && wife is not null
            && SexualTraitGuide.Pair(wife, other, wifeDisplayName, otherDisplayName) is { Length: > 0 } pair)
        {
            lines.Add(pair);
        }

        return string.Join("\n", lines);
    }

    private static CharacterDefinition? Definition(DramaStepCatalog catalog, AgentRuntime agent)
    {
        if (agent.CharacterDefinitionId is not { Length: > 0 } definitionId
            || catalog.CharacterDefinitions is not { } definitions)
        {
            return null;
        }

        return definitions.TryGetValue(definitionId, out var definition) ? definition : null;
    }
}
