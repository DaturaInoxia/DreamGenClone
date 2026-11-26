using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;

namespace DreamGenClone.Domain.RolePlay.Drama.Extraction;

/// <summary>
/// One fact a storylet's own effects WRITE, with the agents its <c>a</c>/<c>b</c> arguments bind to (iteration 6).
/// It is the pair the beat stages: the ladder's rung writes <c>intimacy-step(a: wife, b: other)</c>, so the rung's fact
/// is about that pair and no other.
/// </summary>
public sealed record PlannedFactPair(string FactTypeId, string AgentA, string AgentB);

/// <summary>
/// Reads the facts a storylet's own effects write for a bound pair (<see cref="PlannedFactPair"/>), from the top-level
/// effects and from every check outcome's effects. Only a literal <c>fact('type', {a: role, b: role})</c> whose two args
/// resolve to two different bound agents counts: an effect that names its arguments some other way is not a pair the
/// engine can compare against, and inventing one would let the reconciler reject an honest prose fact.
/// <para>
/// The reader exists because the reconciler holds the extracted facts and the plan but not the storylet, and the pair a
/// beat stages is a property of the STORYLET's effects plus the plan's bindings. It is content-reading, like
/// <see cref="DreamGenClone.Domain.RolePlay.Drama.Director.DeclaredMovements"/>, and it is pure.
/// </para>
/// </summary>
public static class PlannedFactPairs
{
    private const string FactEffect = "fact";

    /// <summary>Every fact pair this storylet writes, top-level effects first, then each outcome's, in declaration order.</summary>
    public static IReadOnlyList<PlannedFactPair> Of(
        Storylet storylet,
        IReadOnlyDictionary<string, string> bindings)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        ArgumentNullException.ThrowIfNull(bindings);

        var pairs = new List<PlannedFactPair>();
        foreach (var source in storylet.Effects)
        {
            Read(source, bindings, pairs);
        }

        foreach (var check in storylet.Checks)
        {
            foreach (var outcome in check.Outcomes)
            {
                foreach (var source in outcome.Effects)
                {
                    Read(source, bindings, pairs);
                }
            }
        }

        return pairs;
    }

    /// <summary>
    /// True when the fact writes one of the planned fact types for a DIFFERENT pair than the plan staged, and the fact is
    /// about two agents at all. <paramref name="planned"/> is the planned pair it contradicts (the first match).
    /// </summary>
    public static bool Contradicts(
        IReadOnlyList<PlannedFactPair> plannedPairs,
        ExtractedFact fact,
        out PlannedFactPair planned)
    {
        ArgumentNullException.ThrowIfNull(plannedPairs);
        ArgumentNullException.ThrowIfNull(fact);

        planned = null!;
        var agents = PairAgents(fact);
        if (agents.Count != 2 || string.Equals(agents[0], agents[1], StringComparison.Ordinal))
        {
            return false;
        }

        foreach (var plannedPair in plannedPairs)
        {
            if (!string.Equals(plannedPair.FactTypeId, fact.FactTypeId, StringComparison.Ordinal))
            {
                continue;
            }

            var samePair =
                (string.Equals(agents[0], plannedPair.AgentA, StringComparison.Ordinal)
                    && string.Equals(agents[1], plannedPair.AgentB, StringComparison.Ordinal))
                || (string.Equals(agents[0], plannedPair.AgentB, StringComparison.Ordinal)
                    && string.Equals(agents[1], plannedPair.AgentA, StringComparison.Ordinal));
            if (!samePair)
            {
                planned = plannedPair;
                return true;
            }
        }

        return false;
    }

    /// <summary>The fact's <c>a</c> and <c>b</c> arguments when both name an agent (a string id), in that order.</summary>
    public static IReadOnlyList<string> PairAgents(ExtractedFact fact)
    {
        ArgumentNullException.ThrowIfNull(fact);

        var agents = new List<string>(2);
        foreach (var name in new[] { "a", "b" })
        {
            if (fact.Args.TryGetValue(name, out var value) && value is string agentId && agentId.Length > 0)
            {
                agents.Add(agentId);
            }
        }

        return agents;
    }

    private static void Read(
        string source,
        IReadOnlyDictionary<string, string> bindings,
        List<PlannedFactPair> pairs)
    {
        if (string.IsNullOrWhiteSpace(source))
        {
            return;
        }

        // The source is CEL the catalog validator already parsed and type-checked when the pack was loaded, so a parse
        // failure here cannot happen; if it ever did, it is a catalog bug and must surface, not be swallowed.
        var expression = CelParser.Parse(source);

        if (expression is not CelCall call
            || call.Target is not CelIdentifier name
            || !string.Equals(name.Name, FactEffect, StringComparison.Ordinal)
            || call.Arguments.Count < 2
            || call.Arguments[0].Value is not CelString factType
            || call.Arguments[1].Value is not CelObject factArgs)
        {
            return;
        }

        if (!TryRole(factArgs, "a", out var aRole) || !TryRole(factArgs, "b", out var bRole))
        {
            return;
        }

        if (!bindings.TryGetValue(aRole, out var agentA) || !bindings.TryGetValue(bRole, out var agentB))
        {
            return;
        }

        if (string.Equals(agentA, agentB, StringComparison.Ordinal))
        {
            return;
        }

        pairs.Add(new PlannedFactPair(factType.Value, agentA, agentB));
    }

    private static bool TryRole(CelObject args, string field, out string role)
    {
        foreach (var candidate in args.Fields)
        {
            if (!string.Equals(candidate.Name, field, StringComparison.Ordinal))
            {
                continue;
            }

            // Content writes roles as bare identifiers ({a: wife, b: other}); a literal string is also accepted. Only
            // accepting the string form is the S1b-11b defect: every shipped effect used identifiers, so PlannedFactPairs
            // returned nothing and the reconciler's pair rule never fired. Session 4c4cf8b1's extraction then committed
            // intimacy-step for the wife and the HUSBAND on a ladder beat staged for the wife and the other man, opening
            // a false scene. The identifier resolves through the plan's binding table exactly like the string.
            if (candidate.Value is CelIdentifier identifier && !string.IsNullOrWhiteSpace(identifier.Name))
            {
                role = identifier.Name;
                return true;
            }

            if (candidate.Value is CelString value && !string.IsNullOrWhiteSpace(value.Value))
            {
                role = value.Value;
                return true;
            }
        }

        role = string.Empty;
        return false;
    }
}
