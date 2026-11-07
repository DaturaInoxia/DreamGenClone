using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Editors.Previews;

/// <summary>
/// One candidate subject's propensity for a check (EDITORS-S2 section 3 row 3): the raw CEL value, the session's
/// crossing scale, and the effective propensity the draw would compare against. When another role cannot be bound the
/// subject's terms are absent (<see cref="Bound"/> is false) rather than a made-up number.
/// </summary>
public sealed record PropensitySubject(
    string SubjectAgentId,
    string SubjectLabel,
    bool Bound,
    IReadOnlyList<string> UnboundRoles,
    decimal? Raw,
    decimal? Scale,
    decimal? Effective);

/// <summary>
/// The propensity report for one storylet check: the check's own contract (class, subject role, source, outcomes) and
/// the terms per candidate subject.
/// </summary>
public sealed record PropensityResult(
    string StoryletId,
    string StoryletLabel,
    string CheckId,
    OutcomeClass CheckClass,
    string SubjectRole,
    string PropensitySource,
    string PlainLanguage,
    IReadOnlyList<string> OutcomeIds,
    IReadOnlyList<PropensitySubject> Subjects);

/// <summary>
/// B-170 T-S2-48 / EDITORS-S2 section 3 row 3: "for a check: the propensity per candidate subject with the contributing
/// terms". The terms come from the real <see cref="CheckResolver"/>, so the preview shows exactly what a step would
/// compare against (raw CEL value, the crossing scale, the effective value).
/// <para>
/// Candidate subjects are the cast members whose role matches the check's subject role — the same rule the role binder
/// uses. The other roles are bound to the first eligible cast member in ordinal id order, evaluated in role order (so a
/// later role may read an earlier binding, never a later one); a role nobody can fill leaves the subject unbound and is
/// reported by name. Normal "no eligible subject" returns zero subjects; a misconfigured storylet throws its diagnostic.
/// </para>
/// </summary>
public sealed class PropensityPreview
{
    private readonly CelPlainLanguage _plainLanguage;

    public PropensityPreview(CelPlainLanguage plainLanguage)
    {
        ArgumentNullException.ThrowIfNull(plainLanguage);
        _plainLanguage = plainLanguage;
    }

    public PropensityResult Run(DramaPreviewSnapshot snapshot, string storyletId, string checkId)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentException.ThrowIfNullOrWhiteSpace(storyletId);
        ArgumentException.ThrowIfNullOrWhiteSpace(checkId);

        var storylet = snapshot.RequireStorylet(storyletId);
        var check = RequireCheck(storylet, checkId);
        var state = snapshot.State;
        var view = snapshot.View();

        var agents = new List<AgentRuntime>(state.Agents.Values);
        agents.Sort((left, right) => string.CompareOrdinal(left.AgentId, right.AgentId));

        var subjects = new List<PropensitySubject>();
        foreach (var agent in agents)
        {
            if (!string.Equals(agent.Role, check.SubjectRole, StringComparison.Ordinal))
            {
                continue;
            }

            var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                [check.SubjectRole] = agent.AgentId,
            };

            var unbound = new List<string>();
            BindRemainingRoles(storylet, bindings, agents, view, unbound);

            if (unbound.Count > 0)
            {
                subjects.Add(new PropensitySubject(
                    agent.AgentId,
                    DramaPreviewSnapshot.PersonLabel(agent.AgentId),
                    false,
                    unbound,
                    null,
                    null,
                    null));
                continue;
            }

            var resolution = CheckResolver.Resolve(new CheckRequest(
                storylet,
                bindings,
                view,
                snapshot.Settings.CrossingPropensityScale,
                snapshot.SessionSeed,
                snapshot.DrawIndex(CheckResolver.ChecksStream),
                snapshot.DrawIndex(CheckResolver.NoticingStream)));

            var resolved = RequireResolved(resolution, storylet, check);
            subjects.Add(new PropensitySubject(
                agent.AgentId,
                DramaPreviewSnapshot.PersonLabel(agent.AgentId),
                true,
                [],
                resolved.Propensity.Raw,
                resolved.Propensity.Scale,
                resolved.Propensity.Effective));
        }

        var outcomeIds = new List<string>(check.Outcomes.Count);
        foreach (var outcome in check.Outcomes)
        {
            outcomeIds.Add(outcome.Id);
        }

        return new PropensityResult(
            storylet.Id,
            snapshot.Title(storylet.Id),
            check.Id,
            check.Class,
            check.SubjectRole,
            check.Propensity,
            _plainLanguage.Render(check.Propensity).Text,
            outcomeIds,
            subjects);
    }

    /// <summary>
    /// Fills every role of the storylet except the already bound one. Roles are visited in reading order; each takes the
    /// first cast member in ordinal id order whose role matches and whose eligibility predicate holds against the
    /// bindings made so far. A role with no candidate is reported as unbound, never bound to a substitute.
    /// </summary>
    private static void BindRemainingRoles(
        StoryletEntry storylet,
        SortedDictionary<string, string> bindings,
        IReadOnlyList<AgentRuntime> agents,
        ICelState state,
        List<string> unbound)
    {
        var roles = new List<StoryletRole>(storylet.Payload.Roles);
        roles.Sort((left, right) =>
        {
            var order = left.Order.CompareTo(right.Order);
            return order != 0 ? order : string.CompareOrdinal(left.Name, right.Name);
        });

        foreach (var role in roles)
        {
            if (bindings.ContainsKey(role.Name))
            {
                continue;
            }

            var bound = false;
            foreach (var agent in agents)
            {
                if (!string.Equals(agent.Role, role.Name, StringComparison.Ordinal) || bindings.ContainsValue(agent.AgentId))
                {
                    continue;
                }

                bindings[role.Name] = agent.AgentId;
                if (Holds(role, bindings, state))
                {
                    bound = true;
                    break;
                }

                bindings.Remove(role.Name);
            }

            if (!bound)
            {
                unbound.Add(role.Name);
            }
        }
    }

    private static bool Holds(StoryletRole role, SortedDictionary<string, string> bindings, ICelState state)
    {
        var values = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var pair in bindings)
        {
            values[pair.Key] = pair.Value;
        }

        var value = CelEvaluator.Evaluate(CelParser.Parse(role.Eligibility), state, values);
        if (value is bool holds)
        {
            return holds;
        }

        throw new DramaConfigurationException(
            "DRAMA-CEL-003",
            $"Kind='Storylet', role '{role.Name}' field 'eligibility': expected Bool, got {value.GetType().Name}.");
    }

    private static StoryletCheck RequireCheck(StoryletEntry storylet, string checkId)
    {
        foreach (var check in storylet.Payload.Checks)
        {
            if (string.Equals(check.Id, checkId, StringComparison.Ordinal))
            {
                return check;
            }
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-001",
            $"Kind='{CatalogKinds.Storylet}', EntryId='{storylet.Id}' has no check '{checkId}'.");
    }

    private static ResolvedCheck RequireResolved(CheckResolution resolution, StoryletEntry storylet, StoryletCheck check)
    {
        foreach (var resolved in resolution.Checks)
        {
            if (string.Equals(resolved.CheckId, check.Id, StringComparison.Ordinal))
            {
                return resolved;
            }
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"Kind='{CatalogKinds.Storylet}', EntryId='{storylet.Id}' field 'checks.{check.Id}': the resolver returned no result for it.");
    }
}
