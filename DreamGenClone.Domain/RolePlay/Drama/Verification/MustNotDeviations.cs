using DreamGenClone.Domain.RolePlay.Drama.Director;

namespace DreamGenClone.Domain.RolePlay.Drama.Verification;

/// <summary>
/// The must-not clause a verifier's <c>mustNotPresent</c> verdict names, resolved against the beat's plan so the journal
/// can name the clause and the words the prose actually carried.
/// </summary>
public sealed record MustNotOccurrence(string Clause, string MatchedWords);

/// <summary>
/// SESSION SURVIVAL (2026-11-22): the verifier's <c>mustNotPresent</c> class, which used to end a step after the repair
/// budget (the measured seed 7 died at step 17 with <c>[Crossing] scene: mustNotPresent: he…</c>).
/// <para>
/// A must-not clause states what the beat must NOT show. A render that slipped the forbidden phrase is a prose defect,
/// but it is not a decision the plan failed to make: the plan already decided the beat, and the forbidden claim has no
/// plan fact behind it. So after the repair budget the step commits the plan's step - the prose stands, the plan's facts
/// and effects apply, and the forbidden CLAIM is not committed - and the deviation is journaled as
/// <see cref="ProseDeviationCodes.MustNot"/> <c>mustNotDeviatedCommitted</c>, naming the clause, the matched words and
/// the beat.
/// </para>
/// <para>
/// The class is recognised by its evidence KIND (<c>mustNotPresent</c>), not by the verification class: the model may
/// report the same clause under Crossing, Commitment or any class it thinks applies, and the deterministic verifier
/// writes it as Commitment. Format and Boundary stay hard: an unparseable render or a hard boundary is not a prose
/// wording defect. A set mixing a must-not verdict with a different rejecting class keeps failing (see
/// <see cref="CoversEveryRejecting"/>).
/// </para>
/// </summary>
public static class MustNotDeviations
{
    private const string ForbiddenClauseMarker = "forbidden clause '";

    /// <summary>
    /// D-461 (2026-12-18, session d55745e8 step 5): the watch frame puts the witness's exclusion on the MUST-INCLUDE
    /// ("he is not spoken to") because the frame is one instruction. That is an absence, not a positive event, and the
    /// model verifier correctly reports a direct address to the witness as <c>mustNotPresent</c>; there is no must-not
    /// clause to corroborate it against, so the old corroboration dropped the finding (the line "But he's not going to
    /// say anything, are you." was committed with the finding only in <c>discardedMustNots</c>). The model is the only
    /// reader of an absence; a must-include that names the witness address now confirms the finding.
    /// </summary>
    private const string WitnessNotSpokenToPhrase = "not spoken to";

    /// <summary>True when the violation is a must-not verdict that may commit with a deviation (never Format/Boundary).</summary>
    public static bool IsMustNotPresent(VerificationViolation violation)
    {
        ArgumentNullException.ThrowIfNull(violation);
        if (violation.Class is VerificationClass.Format or VerificationClass.Boundary)
        {
            return false;
        }

        return VerificationKinds.TrySplit(violation.Evidence, out var kind, out _)
            && string.Equals(kind, VerificationKinds.MustNotPresent, StringComparison.Ordinal);
    }

    /// <summary>
    /// The MIXED-SET predicate for the verifier side: at least one rejecting violation, and EVERY rejecting violation is
    /// an eligible <c>mustNotPresent</c>. A set that also carries a missing must-include, a leak, a perception breach, a
    /// hard boundary or a format error returns false and keeps the hard failure.
    /// </summary>
    public static bool CoversEveryRejecting(IReadOnlyList<VerificationViolation> rejecting)
    {
        ArgumentNullException.ThrowIfNull(rejecting);
        if (rejecting.Count == 0)
        {
            return false;
        }

        foreach (var violation in rejecting)
        {
            if (!IsMustNotPresent(violation))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Resolves the clause and the matched words of one must-not verdict. The deterministic verifier writes
    /// <c>forbidden clause '&lt;clause&gt;' (&lt;words&gt;)</c>, which is parsed directly; the model's verdict is a short
    /// verbatim quote, so its clause is found among the plan's must-not clauses by the same whole-word rule.
    /// </summary>
    public static MustNotOccurrence Resolve(VerificationViolation violation, StepPlan plan, string sceneText)
    {
        ArgumentNullException.ThrowIfNull(violation);
        ArgumentNullException.ThrowIfNull(plan);

        _ = VerificationKinds.TrySplit(violation.Evidence, out _, out var detail);
        var clauses = plan.Positions.Count > 0 ? plan.Positions[0].Contract.MustNot : [];

        var clause = ParseDeterministicClause(detail);
        var parsedWords = ParseDeterministicWords(detail);
        var matched = parsedWords is null ? detail.Trim() : parsedWords;
        if (clause is null)
        {
            clause = FindNegativeMustInclude(plan, detail) ?? FindClause(clauses, sceneText, detail);
        }

        if (clause is null)
        {
            clause = clauses.Count > 0
                ? clauses[0]
                : "(the verifier named no clause and the beat declares none)";
        }

        if (string.IsNullOrWhiteSpace(matched))
        {
            matched = clause;
        }

        return new MustNotOccurrence(clause, matched);
    }

    /// <summary>
    /// A4.3: whether a must-not clause is of the HARD class. Content marks it with a leading <c>[hard]</c>, which the
    /// ContractBuilder strips before the writer sees the clause - the marker exists for the verifier, not for the prose.
    /// </summary>
    public static bool HardClass(string clause)
        => clause.TrimStart().StartsWith(HardClassMarker, StringComparison.OrdinalIgnoreCase);

    /// <summary>The content marker that puts a clause in the hard class.</summary>
    public const string HardClassMarker = "[hard]";

    /// <summary>
    /// BOUNDARY-STYLE CORROBORATION (2026-11-27). A must-not verdict from the MODEL is kept only when the deterministic
    /// matcher confirms the clause is actually on the page; the deterministic verifier's own verdicts are self-confirming.
    /// <para>
    /// The measured defect, from real night <c>51000933</c>: eleven beats carried a committed <c>DRAMA-VER-002</c>, and
    /// reading their matched words showed the model claiming things the page did not say — beat 21's clause is "a kiss"
    /// and the quoted prose is "He pulled out and stepped back…"; beat 22's "physical contact with anyone" matched on
    /// "Ken unlocked the door and held it for her". The model is a useful reader of MEANING and a poor one of wording, so
    /// its claim is treated exactly as its boundary claim already is (<c>RepairLoop.ModelBoundaryConfirmed</c>): confirm
    /// it, or it is not a violation.
    /// </para>
    /// </summary>
    /// <param name="text">The render the verdict is about — the shared scene for a scene verdict, the position's text otherwise.</param>
    public static bool Corroborated(VerificationViolation violation, StepPlan plan, string text)
    {
        ArgumentNullException.ThrowIfNull(violation);
        ArgumentNullException.ThrowIfNull(plan);

        if (!IsMustNotPresent(violation))
        {
            return true;
        }

        _ = VerificationKinds.TrySplit(violation.Evidence, out _, out var detail);
        if (ParseDeterministicClause(detail) is not null)
        {
            // The deterministic check wrote this one; it only writes after the matcher fired.
            return true;
        }

        var clauses = plan.Positions.Count > 0 ? plan.Positions[0].Contract.MustNot : [];
        if (clauses.Count == 0)
        {
            return true;
        }

        // D-461: the watch frame's "he is not spoken to" is a negative must-include; the model is the only reader of
        // that absence. A finding whose quote names the same phrase stands without must-not keyword corroboration.
        if (FindNegativeMustInclude(plan, detail) is not null)
        {
            return true;
        }

        // A4.3 (2026-11-28, session 4b579265): THE HARD CLASS. A clause like "a stranger watching", "she must not know" or
        // "no climax" names an ABSENCE, so the word matcher can never confirm it is on the page - and an unconfirmed model
        // verdict is dropped, which means the clause is never enforced at all. For these the model's verdict STANDS without
        // keyword corroboration: it is the only reader that can judge an absence, and the operator's ruling is that a hard
        // must-not is published with a deviation rather than silently ignored.
        if (clauses.Any(HardClass))
        {
            return true;
        }

        // The clause the model's quote belongs to, or the clause the journal would name by fallback: BOTH are the clause a
        // reader would see this verdict justified by, so both have to be on the page for it to stand.
        var clause = FindClause(clauses, text, detail) ?? clauses[0];
        var words = DeterministicVerifier.ContentWords(clause);
        return words.Count == 0 || DeterministicVerifier.MustNotFires(text, words, clause);
    }

    /// <summary>
    /// The journaled record of a must-not claim the deterministic matcher could NOT confirm. It is not a committed
    /// deviation (nothing about the step changes), but it is not silent either: the claim, the clause it was resolved to
    /// and the prose it was about are kept so an operator can see the model was overruled.
    /// </summary>
    public static string UncorroboratedEvidence(VerificationViolation violation, StepPlan plan, string text)
    {
        ArgumentNullException.ThrowIfNull(violation);
        ArgumentNullException.ThrowIfNull(plan);

        var occurrence = Resolve(violation, plan, text);
        return "DRAMA-VER-003 mustNotUncorroborated: the model verifier reported a must-not verdict on beat "
            + $"{plan.StepIndex} ('{plan.StoryletId}') for the clause '{occurrence.Clause}', but the deterministic matcher "
            + "does not find that clause on the page, so the verdict was NOT kept: the prose stands with no violation and "
            + $"no deviation. The model's own quote: \"{occurrence.MatchedWords}\".";
    }

    /// <summary>The journaled evidence of a committed must-not deviation: the code, clause, matched words and beat.</summary>
    public static string Evidence(VerificationViolation violation, StepPlan plan, string sceneText)
    {
        ArgumentNullException.ThrowIfNull(violation);
        ArgumentNullException.ThrowIfNull(plan);

        var occurrence = Resolve(violation, plan, sceneText);
        _ = VerificationKinds.TrySplit(violation.Evidence, out _, out var detail);
        var beat = $"{plan.StepIndex} ('{plan.StoryletId}', step '{plan.StepId}')";
        return $"{ProseDeviationCodes.MustNot} mustNotDeviatedCommitted: the prose carried the beat's forbidden clause "
            + $"'{occurrence.Clause}' (matched words: \"{occurrence.MatchedWords}\") in beat {beat}; the verifier "
            + $"reported {VerificationClasses.Name(violation.Class)} mustNotPresent: {detail.Trim()} The step committed "
            + "the plan's decision: the prose stands, the plan's facts and effects apply, and the forbidden claim was "
            + "NOT committed. The class is configured RejectStep, which no longer ends the step once the repair budget "
            + "is spent.";
    }

    /// <summary>
    /// The SURGICAL repair instruction for a scene that carries a forbidden phrase: it quotes the clause and the matched
    /// words and asks for exactly those words (and the sentence stating them) to be removed, not for a general rewrite.
    /// This is the same successful pattern the refused-outcome repair uses (iteration 11); the old instruction was the
    /// verifier's raw evidence under a heading that asked the writer to show MORE of the contract, which reproduced the
    /// violation.
    /// </summary>
    public static string RepairInstruction(VerificationViolation violation, StepPlan plan, string sceneText)
    {
        ArgumentNullException.ThrowIfNull(violation);
        ArgumentNullException.ThrowIfNull(plan);

        var occurrence = Resolve(violation, plan, sceneText);
        return $"the beat's must-not clause '{occurrence.Clause}' must not appear: remove exactly the words "
            + $"\"{occurrence.MatchedWords}\" and the sentence(s) that state them. SURGICAL FIX, not a rewrite: do not "
            + "replace them with another way of showing the same thing, keep every other line of the scene, and change "
            + "nothing else.";
    }

    /// <summary>
    /// D-461: the plan's watch-frame must-include that names the witness address, when the model's finding names the same
    /// negative phrase. Searches every position so the scene's first-position contract does not have to own the frame.
    /// </summary>
    private static string? FindNegativeMustInclude(StepPlan plan, string detail)
    {
        if (!detail.Contains(WitnessNotSpokenToPhrase, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        foreach (var position in plan.Positions)
        {
            foreach (var clause in position.Contract.MustInclude)
            {
                if (clause.Contains(WitnessNotSpokenToPhrase, StringComparison.OrdinalIgnoreCase))
                {
                    return clause;
                }
            }
        }

        return null;
    }

    private static string? ParseDeterministicClause(string detail)
    {
        var start = detail.IndexOf(ForbiddenClauseMarker, StringComparison.Ordinal);
        if (start < 0)
        {
            return null;
        }

        var from = start + ForbiddenClauseMarker.Length;
        var end = detail.IndexOf("' (", from, StringComparison.Ordinal);
        if (end <= from)
        {
            end = detail.LastIndexOf('\'');
        }

        return end > from ? detail[from..end] : null;
    }

    private static string? ParseDeterministicWords(string detail)
    {
        var start = detail.IndexOf(ForbiddenClauseMarker, StringComparison.Ordinal);
        if (start < 0)
        {
            return null;
        }

        var open = detail.IndexOf("' (", start, StringComparison.Ordinal);
        if (open < 0)
        {
            return null;
        }

        var from = open + 3;
        var end = detail.IndexOf(')', from);
        return end > from ? detail[from..end].Trim() : null;
    }

    /// <summary>
    /// Finds the plan clause a model's quote belongs to: all of a clause's content words must appear in the scene (the
    /// same whole-word rule the deterministic check applies), with the clause whose terms appear in the verifier's own
    /// quote preferred. A null means neither the scene nor the quote identifies one clause unambiguously.
    /// </summary>
    private static string? FindClause(IReadOnlyList<string> clauses, string sceneText, string detail)
    {
        string? best = null;
        var bestScore = -1;
        foreach (var clause in clauses)
        {
            var words = DeterministicVerifier.ContentWords(clause);
            if (words.Count == 0)
            {
                continue;
            }

            var inDetail = 0;
            foreach (var word in words)
            {
                if (DeterministicVerifier.ContainsWord(detail, word))
                {
                    inDetail++;
                }
            }

            // The same rule the deterministic check uses (D-041): a short clause is identified by its PHRASE, a long one
            // by its every-word mirror. Pass the clause so a short pronoun+verb clause keeps its own words (D-258).
            if (!DeterministicVerifier.MustNotFires(sceneText, words, clause))
            {
                continue;
            }

            if (inDetail > bestScore)
            {
                best = clause;
                bestScore = inDetail;
            }
        }

        return best;
    }
}
