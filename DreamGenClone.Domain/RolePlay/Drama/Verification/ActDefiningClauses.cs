using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;

namespace DreamGenClone.Domain.RolePlay.Drama.Verification;

/// <summary>
/// D-379 S4 (2026-12-15): THE ACT-DEFINING CLAUSES of one ladder or finish beat. A wrong-act render is not an ordinary
/// missed Commitment — it is the prose failing to show the act the manager selected. This helper names the clauses that
/// define that act so the repair loop can classify their omission as <see cref="VerificationClass.ActDefining"/>:
/// <list type="bullet">
/// <item>the composed physical/mechanics clause built by <see cref="ContractBuilder.PhysicalClause"/> ("The act: ...
/// Its mechanics: ...") present in a position contract;</item>
/// <item>the storylet's first authored must-include clause (the sentence that defines what the act/finish is), when it
/// is present in a position contract;</item>
/// <item>D-379 correction (2026-12-15, session 1e56d413): the open-act continuity clause ("The encounter is still open:
/// ...") and the "a new act starting in this beat" prohibition present in the built contracts. Both a missed
/// must-include and a present must-not naming these clauses are act-defining, so the finish cannot begin a different act
/// as an ordinary Commitment deviation.</item>
/// </list>
/// Only ladder and finish beats have defining clauses; an ordinary social/world beat returns an empty list, so S4
/// never changes its commitment policy. The list is derived from the built contracts, not guessed in the repair loop:
/// a clause the writer was not asked to deliver can never be a defining omission.
/// </summary>
public static class ActDefiningClauses
{
    /// <summary>True when the selected storylet is a ladder or finish beat (the only families S4 classifies).</summary>
    public static bool IsActOrFinish(Storylet storylet)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        return storylet.Tags.Contains("ladder", StringComparer.Ordinal)
            || storylet.Tags.Contains("finish", StringComparer.Ordinal);
    }

    /// <summary>
    /// The act-defining clauses of the beat's built contracts. Empty for a non-act beat, and empty when an act/finish
    /// contract carries no defining clause at all (a fixture that predates the contract builder); no clause is invented.
    /// </summary>
    public static IReadOnlyList<string> Of(Storylet storylet, IReadOnlyList<PositionPlan> positions)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        ArgumentNullException.ThrowIfNull(positions);

        if (!IsActOrFinish(storylet))
        {
            return [];
        }

        var defining = new List<string>();
        var mustIncludes = new List<IReadOnlyList<string>>(positions.Count);
        var mustNots = new List<IReadOnlyList<string>>(positions.Count);
        foreach (var position in positions)
        {
            mustIncludes.Add(position.Contract.MustInclude);
            mustNots.Add(position.Contract.MustNot);
        }

        // The storylet's first authored must-include is its definition of the act/finish ("Hands on bare skin, and
        // the map he makes of it.", "The finish, staged on the OPEN ACT..."). The later clauses are participation and
        // one-act boilerplate: an ordinary Commitment, not the act itself.
        foreach (var clause in storylet.Contract.MustInclude)
        {
            if (string.IsNullOrWhiteSpace(clause))
            {
                continue;
            }

            if (mustIncludes.Any(contract => contract.Contains(clause, StringComparer.Ordinal)))
            {
                defining.Add(clause);
            }

            break;
        }

        // The composed physical/mechanics clause is act-defining wherever the builder inserted it.
        foreach (var contract in mustIncludes)
        {
            foreach (var clause in contract)
            {
                if (clause.StartsWith(ContractBuilder.ActClausePrefix, StringComparison.Ordinal)
                    && !defining.Contains(clause, StringComparer.Ordinal))
                {
                    defining.Add(clause);
                }
            }
        }

        // D-379 correction (2026-12-15, session 1e56d413 step 7): the open-act continuity clause and the "a new act
        // starting" prohibition define what the ladder/finish beat is allowed to do. They are built by ContractBuilder
        // rather than authored on the storylet, so they are collected from the built contracts. A finish that starts a
        // different act was reported as an ordinary Commitment miss on the open-act clause and committed; including
        // both here makes the omission act-defining. The list still contains no clause the writer was not given.
        foreach (var contract in mustIncludes)
        {
            foreach (var clause in contract)
            {
                if (clause.StartsWith(ContractBuilder.OpenActAroundPrefix, StringComparison.Ordinal)
                    && !defining.Contains(clause, StringComparer.Ordinal))
                {
                    defining.Add(clause);
                }
            }
        }

        foreach (var contract in mustNots)
        {
            if (contract.Contains(ContractBuilder.NewActProhibition, StringComparer.Ordinal)
                && !defining.Contains(ContractBuilder.NewActProhibition, StringComparer.Ordinal))
            {
                defining.Add(ContractBuilder.NewActProhibition);
            }
        }

        return defining;
    }

    /// <summary>
    /// True when the violation is a missed must-include or a present must-not whose evidence names one of the
    /// act-defining clauses. Matching uses the same 40-character prefix convention as <c>RungEarned</c> (the
    /// deterministic verifier quotes the whole clause; a model verdict may truncate it). A Boundary or Format class is
    /// never reclassified, and a non-must-include/must-not violation is never reclassified.
    /// </summary>
    public static bool IsActDefining(VerificationViolation violation, IReadOnlyList<string>? definingClauses)
    {
        ArgumentNullException.ThrowIfNull(violation);
        if (definingClauses is null || definingClauses.Count == 0)
        {
            return false;
        }

        if (violation.Class is VerificationClass.Boundary or VerificationClass.Format)
        {
            return false;
        }

        if (!VerificationKinds.TrySplit(violation.Evidence, out var kind, out var detail)
            || (kind != VerificationKinds.MustIncludeMissing && kind != VerificationKinds.MustNotPresent))
        {
            return false;
        }

        foreach (var clause in definingClauses)
        {
            if (string.IsNullOrWhiteSpace(clause))
            {
                continue;
            }

            var probe = clause.Length > 40 ? clause[..40] : clause;
            if (probe.Length > 0 && detail.Contains(probe, StringComparison.Ordinal))
            {
                return true;
            }

            if (clause.StartsWith(ContractBuilder.ActClausePrefix, StringComparison.Ordinal)
                && (detail.Contains(ContractBuilder.ActClausePrefix, StringComparison.Ordinal)
                    || detail.Contains("Its mechanics:", StringComparison.Ordinal)))
            {
                return true;
            }
        }

        return false;
    }
}
