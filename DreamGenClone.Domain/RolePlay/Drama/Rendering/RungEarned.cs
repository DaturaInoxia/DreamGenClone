using DreamGenClone.Domain.RolePlay.Drama.Verification;

namespace DreamGenClone.Domain.RolePlay.Drama.Rendering;

/// <summary>
/// D-122 change 4's rung, as one rule: an act's <c>intimacy-step</c> is earned when the prose was verified OR when the beat
/// STAGED the act (D-140). This type holds the second half, because it had become wrong in a way neither the journal nor a
/// night could explain without it.
/// <para>
/// <b>THE SCENE IS NOBODY'S POSITION</b> (2026-11-29, operator session <c>8df71e24-d0af-4d33-a698-ed8bd1361054</c>). The
/// old rule vetoed on ANY <see cref="VerificationClass.Commitment"/> violation. But the scene position
/// (<see cref="DeterministicVerifier.SceneAgentId"/>) carries the FRAME's clauses — "the other man is Dean", the relocation
/// walk — not the act's. On the operator's step 3 <c>act.touch.clothed</c> was selected and staged, and the ONLY violation
/// was the scene's walk clause; the rung was withheld, no scene opened, and the chain could not start. A frame clause is not
/// a statement that the act did not happen.
/// </para>
/// <para>
/// <b>What still vetoes.</b> A Commitment miss on a POSITION's own contract, and — since 2026-12-01 — a miss that quotes one
/// of THE STORYLET'S OWN must-include clauses wherever it is attributed: the <c>ladder.*</c> beats render their act clause on
/// the scene position, so treating every scene miss as a frame clause let an unperformed act earn its rung (measured in
/// session <c>5e926fee</c> step 15: the ladder clause was among the misses and <c>intimacy-step 3a</c> still landed).
/// Overruns and crossing findings still do not veto — that is D-140's ruling.
/// </para>
/// </summary>
public static class RungEarned
{
    /// <summary>True when the beat staged the act: no POSITION's own clause was missed, and no clause the STORYLET itself
    /// demanded was missed anywhere.</summary>
    /// <param name="violations">The last attempt's violations.</param>
    /// <param name="ownClauses">
    /// The storylet's own must-include clauses, or null when the caller has none to compare against. Matching is by a
    /// 40-character prefix because the verifier's evidence may quote the clause in full or truncate it.
    /// </param>
    public static bool ActStaged(
        IReadOnlyList<VerificationViolation> violations,
        IReadOnlyList<string>? ownClauses = null)
    {
        ArgumentNullException.ThrowIfNull(violations);

        foreach (var violation in violations)
        {
            if (violation.Class != VerificationClass.Commitment)
            {
                continue;
            }

            if (!string.Equals(violation.AgentId, DeterministicVerifier.SceneAgentId, StringComparison.Ordinal))
            {
                return false;
            }

            if (ownClauses is not null && QuotesAny(violation.Evidence, ownClauses))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>True when the evidence quotes one of the storylet's own clauses (by prefix — the verifier may truncate).</summary>
    private static bool QuotesAny(string evidence, IReadOnlyList<string> clauses)
    {
        foreach (var clause in clauses)
        {
            var probe = clause.Length > 40 ? clause[..40] : clause;
            if (probe.Length > 0 && evidence.Contains(probe, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The rung for one beat: verified, or staged. <paramref name="attempts"/> empty means no verdict was recorded, which is
    /// not verified (D-122 change 4) and cannot be staged.
    /// </summary>
    public static bool Of(
        bool proseVerified,
        IReadOnlyList<VerificationRecord> attempts,
        IReadOnlyList<string>? ownClauses = null)
    {
        ArgumentNullException.ThrowIfNull(attempts);

        if (proseVerified)
        {
            return true;
        }

        return attempts.Count > 0 && ActStaged(attempts[^1].Violations, ownClauses);
    }
}
