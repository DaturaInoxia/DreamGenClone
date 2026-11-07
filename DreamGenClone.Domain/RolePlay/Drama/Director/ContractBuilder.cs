using System.Text;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>The inputs of one contract build (stage 4, ARCHITECTURE-V2 section 11).</summary>
public sealed record ContractRequest(
    StoryletEntry Storylet,
    IReadOnlyDictionary<string, string> Bindings,
    IReadOnlyList<ResolvedCheck> Checks,
    IReadOnlyList<ResolvedNoticing> Noticing,
    TempoBounds Tempo,
    string TempoId,
    int Rung,
    IReadOnlyList<string> BoundaryRuleIds,
    IReadOnlyDictionary<string, AgentControl> AgentControl);

/// <summary>The positions of one step, ordered by the storylet's role order.</summary>
public sealed record ContractSet(IReadOnlyList<PositionPlan> Positions);

/// <summary>
/// B-170 T-S2-32 / ARCHITECTURE-V2 section 12.3: builds the one-render beat contract for every rendering position.
/// A position's contract is the storylet's own contract clauses plus the clauses of the outcome branch each check it
/// subjects actually took, the tempo word band, the resolved intensity ceiling, the covert actions it authors, the
/// covert actions it noticed, and the hard boundary rule ids the render must respect. Contracts describe only the
/// current moment (I-18): there is no stage, phase, or next beat in a contract. Pure and deterministic.
/// </summary>
public static class ContractBuilder
{
    public static ContractSet Build(ContractRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Bindings);
        ArgumentNullException.ThrowIfNull(request.Checks);
        ArgumentNullException.ThrowIfNull(request.Noticing);
        ArgumentNullException.ThrowIfNull(request.Tempo);
        ArgumentNullException.ThrowIfNull(request.BoundaryRuleIds);
        ArgumentNullException.ThrowIfNull(request.AgentControl);

        var storylet = request.Storylet.Payload;
        var roles = new List<StoryletRole>(storylet.Roles);
        roles.Sort(CompareRoles);

        var positions = new List<PositionPlan>();
        foreach (var role in roles)
        {
            if (!role.Renders)
            {
                continue;
            }

            if (!request.Bindings.TryGetValue(role.Name, out var agentId))
            {
                throw ConfigError($"Kind='Storylet', EntryId='{request.Storylet.Id}': rendering role '{role.Name}' is not bound.");
            }

            if (!request.AgentControl.TryGetValue(agentId, out var control))
            {
                throw ConfigError($"session settings agentControl has no entry for agent '{agentId}'.");
            }

            var mustInclude = new List<string>(storylet.Contract.MustInclude);
            var mustNot = new List<string>(storylet.Contract.MustNot);

            foreach (var check in request.Checks)
            {
                if (!string.Equals(check.SubjectAgentId, agentId, StringComparison.Ordinal))
                {
                    continue;
                }

                var branch = FindOutcome(request.Storylet, check);
                foreach (var clause in branch.Contract.MustInclude)
                {
                    mustInclude.Add(clause);
                }

                foreach (var clause in branch.Contract.MustNot)
                {
                    mustNot.Add(clause);
                }
            }

            var covertActions = new List<string>();
            foreach (var action in storylet.Contract.CovertActions)
            {
                if (request.Bindings.TryGetValue(action.ActorRole, out var actor)
                    && string.Equals(actor, agentId, StringComparison.Ordinal))
                {
                    covertActions.Add(action.Id);
                }
            }

            var noticed = new List<string>();
            foreach (var resolution in request.Noticing)
            {
                if (resolution.Noticed
                    && string.Equals(resolution.ObserverAgentId, agentId, StringComparison.Ordinal)
                    && !noticed.Contains(resolution.ActionId, StringComparer.Ordinal))
                {
                    noticed.Add(resolution.ActionId);
                }
            }

            var contract = new BeatContract(
                agentId,
                mustInclude,
                mustNot,
                storylet.Contract.StopCondition,
                request.TempoId,
                request.Rung,
                request.Tempo.WordTarget,
                covertActions,
                noticed,
                request.BoundaryRuleIds);

            positions.Add(new PositionPlan(agentId, control, contract));
        }

        return new ContractSet(positions);
    }

    /// <summary>
    /// The deterministic contract text a render prompt carries and the <c>DramaContractIssued</c> event records. One
    /// line per clause group, in a fixed order, so two runs of the same plan produce identical text.
    /// </summary>
    public static string Render(BeatContract contract)
    {
        ArgumentNullException.ThrowIfNull(contract);

        // Written in words the model can act on. This used to open with a raw agent GUID and render the tempo, the heat
        // ceiling and the boundary rules as internal identifiers ("position 4a3e… | tempo tempo.steady | intensity
        // ceiling 3 | boundaries boundary.no-same-sex"), which carry no instruction. A section of opaque tokens teaches
        // a model to skim the very constraints it is supposed to obey.
        var text = new StringBuilder();
        text.Append("Words: ").Append(contract.WordTarget.Min).Append('-').Append(contract.WordTarget.Max)
            .Append("; ").Append(contract.WordTarget.Min).Append(" is a floor, not a preference.")
            .AppendLine();
        text.Append("Pace: ").Append(Readable(contract.TempoId, "tempo."))
            .Append("; do not jump forward in time inside this moment.")
            .AppendLine();

        AppendClauses(text, "Must include", contract.MustInclude);
        AppendClauses(text, "Must not", contract.MustNot);
        text.Append("Stop when: ").Append(contract.StopCondition).AppendLine();
        AppendClauses(text, "Cover or imply", [.. contract.CovertActionIds.Select(id => Readable(id, "action."))]);
        AppendClauses(text, "You noticed", [.. contract.NoticedActionIds.Select(id => Readable(id, "action."))]);
        AppendClauses(text, "Boundaries you may not cross", [.. contract.BoundaryRuleIds.Select(id => Readable(id, "boundary."))]);

        return text.ToString();
    }

    /// <summary>
    /// An internal id as the words a reader would use: "tempo.steady" to "steady", "boundary.no-same-sex" to
    /// "no same sex". The model has no way to act on a dotted key; it can act on words.
    /// </summary>
    private static string Readable(string id, string prefix)
    {
        var tail = id.StartsWith(prefix, StringComparison.Ordinal) ? id[prefix.Length..] : id;
        return tail.Replace('-', ' ').Replace('_', ' ').Replace('.', ' ');
    }

    private static void AppendClauses(StringBuilder text, string label, IReadOnlyList<string> clauses)
    {
        if (clauses.Count == 0)
        {
            return;
        }

        text.Append(label).Append(": ").Append(string.Join(" | ", clauses)).AppendLine();
    }

    private static StoryletOutcome FindOutcome(StoryletEntry storylet, ResolvedCheck check)
    {
        foreach (var declared in storylet.Payload.Checks)
        {
            if (!string.Equals(declared.Id, check.CheckId, StringComparison.Ordinal))
            {
                continue;
            }

            foreach (var outcome in declared.Outcomes)
            {
                if (string.Equals(outcome.Id, check.OutcomeId, StringComparison.Ordinal))
                {
                    return outcome;
                }
            }

            throw ConfigError(
                $"Kind='Storylet', EntryId='{storylet.Id}' field 'checks.{check.CheckId}.outcomes': no branch '{check.OutcomeId}'.");
        }

        throw ConfigError($"Kind='Storylet', EntryId='{storylet.Id}' field 'checks': no check '{check.CheckId}'.");
    }

    private static int CompareRoles(StoryletRole left, StoryletRole right)
    {
        var order = left.Order.CompareTo(right.Order);
        return order != 0 ? order : string.CompareOrdinal(left.Name, right.Name);
    }

    private static DramaConfigurationException ConfigError(string reason)
        => new("DRAMA-CFG-002", reason);
}
