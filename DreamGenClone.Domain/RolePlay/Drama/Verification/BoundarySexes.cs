using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Verification;

/// <summary>
/// BOUNDARY-PROSE (2026-11-22): the session's agent sexes, as the same-sex boundary matcher and the extraction gate need
/// them. The Drama state carries no sex field, so the sex is read from the agent's ROLE — and the role's meaning is pack
/// data, not a guess: <c>role.husband</c> is "Primary husband or male partner role", <c>role.other-man</c> is "Third-party
/// male role" (the engine role id is <c>other</c>), and <c>role.wife</c> is the wife role. A background extra's role says
/// nothing about sex, so it is deliberately unknown and can never be half of a same-sex hit.
/// <para>
/// The mapping itself lives in <see cref="DramaRoles.SexOf"/> — the role authority — since D-137 gave the prompt voice the
/// same question. This class stays the verification-facing list builder; it never re-derives the sex.
/// </para>
/// <para>
/// The deterministic verifier, the reader-close gate, and the extraction gate all receive the same
/// <see cref="BoundaryAgent"/> list built here, so a rule cannot flag one surface and miss another.
/// </para>
/// </summary>
public static class BoundarySexes
{
    /// <summary>Male for the husband and every other man (the pool), female for the wife, unknown otherwise.</summary>
    public static bool? OfRole(string? role) => DramaRoles.SexOf(role);

    /// <summary>The known-sex agents of a runtime cast, in id order.</summary>
    public static IReadOnlyList<BoundaryAgent> Of(IEnumerable<AgentRuntime> agents)
    {
        ArgumentNullException.ThrowIfNull(agents);

        var list = new List<BoundaryAgent>();
        foreach (var agent in agents.OrderBy(agent => agent.AgentId, StringComparer.Ordinal))
        {
            if (OfRole(agent.Role) is { } male)
            {
                list.Add(new BoundaryAgent(agent.AgentId, agent.DisplayName, male));
            }
        }

        return list;
    }

    /// <summary>The known-sex agents of a scenario setup's cast (the session-creation path).</summary>
    public static IReadOnlyList<BoundaryAgent> Of(IEnumerable<Catalog.Payloads.CastMember> cast)
    {
        ArgumentNullException.ThrowIfNull(cast);

        var list = new List<BoundaryAgent>();
        foreach (var member in cast.OrderBy(member => member.AgentId, StringComparer.Ordinal))
        {
            if (OfRole(member.Role) is { } male)
            {
                list.Add(new BoundaryAgent(member.AgentId, member.DisplayName, male));
            }
        }

        return list;
    }
}
