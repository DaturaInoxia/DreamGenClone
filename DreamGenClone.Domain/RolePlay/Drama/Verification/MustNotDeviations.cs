using DreamGenClone.Domain.RolePlay.Drama.Director;

namespace DreamGenClone.Domain.RolePlay.Drama.Verification;

/// <summary>
/// The plan clause a verifier's <c>mustNotPresent</c> verdict identifies, if any, plus the verifier's own quoted evidence.
/// </summary>
public sealed record MustNotOccurrence(string? Clause, string MatchedWords);

/// <summary>
/// SESSION SURVIVAL (2026-11-22): the verifier's <c>mustNotPresent</c> class, which used to end a step after the repair
/// budget (the measured seed 7 died at step 17 with <c>[Crossing] scene: mustNotPresent: he…</c>).
/// <para>
/// A must-not clause states what the beat must NOT show. A render that slipped the forbidden phrase is a prose defect,
/// but it is not a decision the plan failed to make: the plan already decided the beat, and the forbidden claim has no
/// plan fact behind it. So after the repair budget the step commits the plan's step - the prose stands, the plan's facts
/// and effects apply, and the forbidden CLAIM is not committed - and the deviation is journaled as
/// <see cref="ProseDeviationCodes.MustNot"/> <c>mustNotDeviatedCommitted</c>, naming a matched clause when one can be
/// identified, otherwise explicitly recording that no clause was attributed.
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
    /// Resolves the clause and the quoted evidence of one must-not verdict. The deterministic verifier writes
    /// <c>forbidden clause '&lt;clause&gt;' (&lt;words&gt;)</c>, which is parsed directly; a model quote that does not
    /// uniquely identify a plan clause returns a null clause so the caller can journal it without misattribution.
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
            clause = FindNegativeMustInclude(plan, detail)
                ?? FindReportedClause(clauses, detail);
        }

        if (string.IsNullOrWhiteSpace(matched) && clause is not null)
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

        // The model's quote must identify a clause before the deterministic matcher can corroborate that clause on-page.
        // An unrelated clause appearing in the render does not establish what the model verdict was about.
        var clause = FindClause(clauses, text, detail);
        if (clause is null)
        {
            return false;
        }

        var words = DeterministicVerifier.ContentWords(clause);
        return words.Count == 0 || DeterministicVerifier.MustNotFires(text, words, clause);
    }

    /// <summary>
    /// The journaled record of a must-not claim the deterministic matcher could NOT confirm. It is not a committed
    /// deviation (nothing about the step changes), but it is not silent either: the claim, any clause it was resolved to
    /// and the prose it was about are kept so an operator can see the model was overruled.
    /// </summary>
    public static string UncorroboratedEvidence(VerificationViolation violation, StepPlan plan, string text)
    {
        ArgumentNullException.ThrowIfNull(violation);
        ArgumentNullException.ThrowIfNull(plan);

        var occurrence = Resolve(violation, plan, text);
        var target = occurrence.Clause is null
            ? "no uniquely matching plan clause was identified, so no clause was attributed"
            : $"the clause '{occurrence.Clause}'";
        return "DRAMA-VER-003 mustNotUncorroborated: the model verifier reported a must-not verdict on beat "
            + $"{plan.StepIndex} ('{plan.StoryletId}'); {target}, and the deterministic matcher does not confirm the "
            + $"reported restriction on the page, so the verdict was NOT kept: the prose stands with no violation and "
            + $"no deviation. The model's own quote: \"{occurrence.MatchedWords}\".";
    }

    /// <summary>The journaled evidence of a committed must-not deviation, with a clause only when one was identified.</summary>
    public static string Evidence(VerificationViolation violation, StepPlan plan, string sceneText)
    {
        ArgumentNullException.ThrowIfNull(violation);
        ArgumentNullException.ThrowIfNull(plan);

        var occurrence = Resolve(violation, plan, sceneText);
        _ = VerificationKinds.TrySplit(violation.Evidence, out _, out var detail);
        var beat = $"{plan.StepIndex} ('{plan.StoryletId}', step '{plan.StepId}')";
        var attribution = occurrence.Clause is null
            ? "no unique plan clause could be identified, so no clause was attributed"
            : $"the prose carried the beat's forbidden clause '{occurrence.Clause}'";
        return $"{ProseDeviationCodes.MustNot} mustNotDeviatedCommitted: {attribution} in beat {beat}; "
            + $"the verifier reported {VerificationClasses.Name(violation.Class)} mustNotPresent: {detail.Trim()} "
            + $"Verifier quote: \"{occurrence.MatchedWords}\". The step committed the plan's decision: the prose "
            + "stands, the plan's facts and effects apply, and the forbidden claim was NOT committed. The class is "
            + "configured RejectStep, which no longer ends the step once the repair budget is spent.";
    }

    /// <summary>
    /// The SURGICAL repair instruction for a scene that carries a forbidden phrase: when the clause is identified, it
    /// quotes the clause and matched words and asks for exactly those words (and the sentence stating them) to be removed.
    /// An unresolved hard-class finding preserves the model's semantic quote without assigning it to an unrelated clause.
    /// </summary>
    public static string RepairInstruction(VerificationViolation violation, StepPlan plan, string sceneText)
    {
        ArgumentNullException.ThrowIfNull(violation);
        ArgumentNullException.ThrowIfNull(plan);

        var occurrence = Resolve(violation, plan, sceneText);
        if (occurrence.Clause is null)
        {
            return "the verifier's must-not verdict is binding for this repair, but its quote does not uniquely identify "
                + "a plan clause. Remove the violation described in the verifier's quote "
                + $"\"{occurrence.MatchedWords}\" without substituting an equivalent act or wording. SURGICAL FIX, not a "
                + "rewrite: keep every other line of the scene and change nothing else.";
        }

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
    /// Finds a uniquely identified plan clause in the model's quote. The quote is checked with the same phrase/whole-word
    /// rule as the deterministic verifier; a tie between distinct clauses is unresolved rather than assigned by order.
    /// </summary>
    private static string? FindReportedClause(IReadOnlyList<string> clauses, string detail)
    {
        string? best = null;
        foreach (var clause in clauses)
        {
            var wording = ClauseWording(clause);
            var words = DeterministicVerifier.ContentWords(wording);
            if (words.Count == 0 || !DeterministicVerifier.MustNotFires(detail, words, wording))
            {
                continue;
            }

            if (best is not null && !string.Equals(best, clause, StringComparison.Ordinal))
            {
                return null;
            }

            best = clause;
        }

        return best;
    }

    /// <summary>Finds the uniquely reported clause only when its forbidden wording is also present in the render.</summary>
    private static string? FindClause(IReadOnlyList<string> clauses, string sceneText, string detail)
    {
        var clause = FindReportedClause(clauses, detail);
        if (clause is null)
        {
            return null;
        }

        var words = DeterministicVerifier.ContentWords(ClauseWording(clause));
        return DeterministicVerifier.MustNotFires(sceneText, words, ClauseWording(clause)) ? clause : null;
    }

    private static string ClauseWording(string clause)
    {
        var trimmed = clause.TrimStart();
        return HardClass(clause)
            ? trimmed[HardClassMarker.Length..].TrimStart()
            : clause;
    }
}
