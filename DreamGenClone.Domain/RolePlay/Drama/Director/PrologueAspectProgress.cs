using System.Text;
using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// B-170 prologue completion: the scenario's <see cref="ScenarioSetup.PrologueAspects"/> are the declared shape of the
/// prologue, and the prologue is finished when the committed state carries one <c>prologue-aspect</c> fact for every
/// declared code. There is no step counter in this decision: the facts come from the extraction stage, which is told the
/// declared codes for a prologue beat and reports the ones the prose actually established.
/// <para>
/// The aspect facts are bookkeeping about coverage, not load-bearing story events: they carry no effects, the reconciler
/// accepts them without a prose deviation, and the extraction client accepts them without the prose-claim adjudication.
/// </para>
/// </summary>
public static class PrologueAspectProgress
{
    /// <summary>The fact type an established aspect is journaled as; its single required argument is <c>code</c>.</summary>
    public const string FactTypeId = "prologue-aspect";

    /// <summary>The single argument name an aspect fact carries.</summary>
    public const string CodeArg = "code";

    /// <summary>
    /// Safety ceiling, not a length target: after this many Opening beats the prologue must have established its aspects,
    /// or the next beat fails with a named diagnostic instead of looping. The operator-approved design bounds a
    /// non-delivering prologue, not a good one.
    /// </summary>
    public const int MaxBeats = 6;

    /// <summary>The prefix of a must-include clause that carries one aspect; used to re-issue only the missing ones.</summary>
    public const string ClausePrefix = "Establish the prologue aspect '";

    /// <summary>The scenario's declared aspects; null is the same as none declared.</summary>
    public static IReadOnlyList<PrologueAspect> Declared(ScenarioSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);

        if (setup.PrologueAspects is null)
        {
            return Array.Empty<PrologueAspect>();
        }

        return setup.PrologueAspects;
    }

    /// <summary>
    /// The declared aspects the committed state has no <c>prologue-aspect</c> fact for, in declaration order. Empty when
    /// the scenario declares none (the prologue is then a single beat, today's behaviour).
    /// </summary>
    public static IReadOnlyList<PrologueAspect> Missing(ScenarioSetup setup, DramaState head)
    {
        ArgumentNullException.ThrowIfNull(head);

        var declared = Declared(setup);
        if (declared.Count == 0)
        {
            return [];
        }

        var satisfied = new HashSet<string>(StringComparer.Ordinal);
        foreach (var fact in head.Facts)
        {
            if (!string.Equals(fact.FactTypeId, FactTypeId, StringComparison.Ordinal))
            {
                continue;
            }

            var code = ReadCode(fact.Args);
            if (!string.IsNullOrWhiteSpace(code))
            {
                satisfied.Add(code);
            }
        }

        var missing = new List<PrologueAspect>(declared.Count);
        foreach (var aspect in declared)
        {
            if (!satisfied.Contains(aspect.Code))
            {
                missing.Add(aspect);
            }
        }

        return missing;
    }

    /// <summary>The must-include clause that tells the writer to establish one aspect.</summary>
    public static string Clause(PrologueAspect aspect)
    {
        ArgumentNullException.ThrowIfNull(aspect);

        return ClausePrefix + aspect.Code + "': " + aspect.Description;
    }

    /// <summary>
    /// The contracts for one prologue beat: the storylet's own aspect clauses are removed and the MISSING aspects are
    /// added. A re-issued prologue therefore asks only for what its earlier beats did not establish, and a first beat
    /// asks for everything.
    /// </summary>
    public static ContractSet ForStep(ContractSet contracts, IReadOnlyList<PrologueAspect> missing)
    {
        ArgumentNullException.ThrowIfNull(contracts);
        ArgumentNullException.ThrowIfNull(missing);

        var clauses = new List<string>(missing.Count);
        foreach (var aspect in missing)
        {
            clauses.Add(Clause(aspect));
        }

        var positions = new List<PositionPlan>(contracts.Positions.Count);
        foreach (var position in contracts.Positions)
        {
            var mustInclude = new List<string>(position.Contract.MustInclude.Count + clauses.Count);
            foreach (var clause in position.Contract.MustInclude)
            {
                if (!clause.StartsWith(ClausePrefix, StringComparison.Ordinal))
                {
                    mustInclude.Add(clause);
                }
            }

            mustInclude.AddRange(clauses);
            positions.Add(position with { Contract = position.Contract with { MustInclude = mustInclude } });
        }

        return contracts with { Positions = positions };
    }

    /// <summary>
    /// The named diagnostic for a prologue that used its whole beat allowance and still has declared aspects missing: it
    /// lists every missing code with its description so the operator can see what the prose never delivered.
    /// </summary>
    public static string DescribeMissing(int beats, IReadOnlyList<PrologueAspect> missing, int declared)
    {
        ArgumentNullException.ThrowIfNull(missing);

        var detail = new StringBuilder();
        for (var i = 0; i < missing.Count; i++)
        {
            if (i > 0)
            {
                detail.Append("; ");
            }

            detail.Append('\'').Append(missing[i].Code).Append("' (").Append(missing[i].Description).Append(')');
        }

        return $"The prologue has played {beats} beat(s) and {missing.Count} of {declared} declared aspect(s) are still "
            + "not on the page: " + detail
            + ". The prose never delivered what the scenario's opening asked for, so the prologue stops here instead of "
            + "looping forever (DRAMA-PRO-001).";
    }

    private static string? ReadCode(SortedDictionary<string, object> args)
    {
        if (!args.TryGetValue(CodeArg, out var value) || value is null)
        {
            return null;
        }

        return value switch
        {
            string text => text,
            JsonElement element when element.ValueKind == JsonValueKind.String => element.GetString(),
            _ => value.ToString(),
        };
    }
}
