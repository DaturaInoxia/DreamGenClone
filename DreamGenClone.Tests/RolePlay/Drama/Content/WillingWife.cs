using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Web.Application.RolePlay.Drama;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// Pins the wife's willingness dimensions on a session's genesis draft, the way the review screen's dimension edit does
/// (same <c>EditGenesisDraftAsync</c> call, same provenance source).
/// <para>
/// Why a test needs it: the escalation ladder now consults a willingness gate, so a session on the REAL pack's default
/// cast cannot escalate at all - <c>char.becky</c> draws <c>wife.devoted</c> (70%) or <c>wife.reserved</c> (30%), whose
/// boundary/conscience average 0.83-0.93, at or above the ladder's 0.80 refusal ceiling. That is the intended content
/// behaviour (a devoted wife holds), so a test whose subject is the ladder's MECHANICS - state movement, the arc basin's
/// intimacy milestones, a night that breaks the chain - must start from a wife whose state says yes, exactly as the
/// operator would by choosing an uninhibited personality or editing the dimension.
/// </para>
/// <para>
/// The pinned profile is the MIDDLE one the gate was calibrated against (boundary 55, conscience 60, resistance 0.575):
/// eligible, at 0.5625 of the rung's situation weight, so escalation is possible but not automatic. Because the genesis
/// validator checks a pinned value against the SELECTED personality's declared range, the pin also selects a personality
/// whose range contains those values (<c>wife.curious</c>: boundary 45-65, conscience 55-75) - the same two saves the
/// review screen makes, preset first and value second.
/// </para>
/// </summary>
internal static class WillingWife
{
    internal const decimal BoundaryFirmness = 55m;

    internal const decimal Conscience = 60m;

    /// <summary>The personality preset whose declared ranges contain the pinned profile.</summary>
    internal const string Personality = "wife.curious";

    /// <summary>Creates the draft, selects a personality that admits the profile, pins it, and accepts.</summary>
    internal static async Task PinAsync(DramaSessionService service, string sessionId)
    {
        ArgumentNullException.ThrowIfNull(service);
        await service.CreateGenesisDraftAsync(sessionId);
        var draft = await service.GetGenesisDraftAsync(sessionId)
            ?? throw new InvalidOperationException(
                $"Session '{sessionId}' has no genesis draft after CreateGenesisDraftAsync.");

        // Save 1: the preset dropdown, which re-derives the wife's dimensions from the new personality's ranges.
        var withPreset = draft with
        {
            Agents = draft.Agents
                .Select(agent => string.Equals(agent.Role, "wife", StringComparison.Ordinal)
                    ? agent with
                    {
                        PresetRefs = new GenesisPresetRefs(
                            Personality,
                            agent.PresetRefs.SexualSelf,
                            agent.PresetRefs.Circumstance),
                    }
                    : agent)
                .ToList(),
        };
        await service.EditGenesisDraftAsync(sessionId, withPreset);

        // Save 2: the dimension edit, on the profile the first save derived.
        var selected = await service.GetGenesisDraftAsync(sessionId)
            ?? throw new InvalidOperationException(
                $"Session '{sessionId}' has no genesis draft after the preset edit.");

        var agents = new List<AgentSeed>(selected.Agents.Count);
        var provenance = new SortedDictionary<string, GenesisProvenance>(selected.Provenance, StringComparer.Ordinal);
        var pinnedWife = false;
        foreach (var agent in selected.Agents)
        {
            if (!string.Equals(agent.Role, "wife", StringComparison.Ordinal))
            {
                agents.Add(agent);
                continue;
            }

            var dimensions = new SortedDictionary<string, decimal>(agent.Dimensions, StringComparer.Ordinal)
            {
                ["disposition.boundaryFirmness"] = BoundaryFirmness,
                ["disposition.conscience"] = Conscience,
            };
            agents.Add(agent with { Dimensions = dimensions });
            pinnedWife = true;
            foreach (var path in new[] { "disposition.boundaryFirmness", "disposition.conscience" })
            {
                provenance["agent." + agent.AgentId + ".dimensions." + path] =
                    new GenesisProvenance(GenesisSource.Operator, "operator", null, null);
            }
        }

        if (!pinnedWife)
        {
            throw new InvalidOperationException($"Session '{sessionId}' has no cast member with role 'wife'.");
        }

        await service.EditGenesisDraftAsync(sessionId, selected with { Agents = agents, Provenance = provenance });
        await service.AcceptGenesisAsync(sessionId);
    }
}
