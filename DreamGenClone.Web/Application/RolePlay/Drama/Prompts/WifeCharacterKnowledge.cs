using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Prompts;

/// <summary>
/// D-494 / D-527 Phase 4: the wife knowledge block that carries her husband's and every cast other man's physical
/// descriptions - and therefore their endowment and sexual-performance bands - into the prompts. The shared scene writer
/// needs them to write her spoken comparison; her own position prompt needs them for her private. Her husband is known
/// always; each cast other man is known in full only once the pair has crossed (<c>PostCrossing.HasCrossed</c>, the
/// first genital contact with THAT man), because before that she has not been with him and does not know his body (the
/// D-494 exception to the old D-172 body gate). Before crossing with a man the block gives her what she can see of him
/// (the appearance) and says plainly that she does not yet know his body or performance; it never hands her his bands.
/// </summary>
public static class WifeCharacterKnowledge
{
    /// <summary>The cast knowledge block for this state, or null when the cast lacks wife, husband, or any resolved other man.</summary>
    public static string? Build(DramaStepCatalog catalog, DramaState state)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(state);

        AgentRuntime? wife = null;
        AgentRuntime? husband = null;
        var others = new List<AgentRuntime>();
        foreach (var agent in RoleBinder.CastOrderedAgents(catalog.Setup.Cast, state.Agents.Values))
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
                others.Add(agent);
            }
        }

        if (wife is null || husband is null || others.Count == 0)
        {
            return null;
        }

        var wifeDefinition = Definition(catalog, wife);
        var husbandDefinition = Definition(catalog, husband);
        if (husbandDefinition is null)
        {
            return null;
        }

        var resolvedOthers = new List<(AgentRuntime Agent, CharacterDefinition Definition)>(others.Count);
        foreach (var man in others)
        {
            if (Definition(catalog, man) is { } otherDefinition)
            {
                resolvedOthers.Add((man, otherDefinition));
            }
        }

        if (resolvedOthers.Count == 0)
        {
            return null;
        }

        var lines = new List<string>(resolvedOthers.Count * 2 + 1);
        var pairLines = new List<string>(resolvedOthers.Count);
        foreach (var (man, otherDefinition) in resolvedOthers)
        {
            var crossed = PostCrossing.HasCrossed(state.Facts, wife.AgentId, man.AgentId);
            if (crossed)
            {
                lines.Add($"{man.DisplayName} (other): {CharacterDescriptionBuilder.Text(otherDefinition)}");
                if (wifeDefinition is not null
                    && SexualTraitGuide.Pair(wifeDefinition, otherDefinition, wife.DisplayName, man.DisplayName) is { Length: > 0 } pair)
                {
                    pairLines.Add(pair);
                }
            }
            else
            {
                lines.Add(
                    $"{man.DisplayName} (other): {CharacterDescriptionBuilder.AppearanceText(otherDefinition)} - {wife.DisplayName} "
                    + $"has not yet been with {man.DisplayName}; she knows what she can see of him, not his body or performance.");
            }
        }

        lines.Add($"{husband.DisplayName} (husband): {CharacterDescriptionBuilder.Text(husbandDefinition)}");
        lines.AddRange(pairLines);
        return string.Join("\n", lines);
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
