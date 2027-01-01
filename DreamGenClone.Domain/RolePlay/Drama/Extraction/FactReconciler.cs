using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Verification;

namespace DreamGenClone.Domain.RolePlay.Drama.Extraction;

/// <summary>
/// B-170 DATA-MODEL 13 <c>DramaProseDeviation</c>: a prose-originated load-bearing fact the reconciliation accepted as a
/// deviation rather than a contradiction - an ADDITION (the plan did not decide an event the prose showed) or an
/// <c>Interpretive</c> reading whose effects are withheld. It is journaled and the step continues
/// (ARCHITECTURE-V2 section 14).</summary>
public sealed record ProseDeviation(
    string AgentId,
    VerificationClass Class,
    VerifierAction Policy,
    string Evidence);

/// <summary>
/// The SHAPE of a prose/plan contradiction. The shape decides two things: the plain-language repair instruction (a
/// refused branch is inverted, a must-not claim is deleted, a reversed binding is re-authored, a wrongly-carried
/// confession is removed) and whether the plan can ABSORB the contradiction after the repair budget (the refused
/// outcome, the must-not claim, the reversed check-subject binding and the mis-carried confession are all decisions the
/// plan already made; the planned-pair rule is not, because there the prose is about a different pair).
/// </summary>
public enum ProseContradictionShape
{
    /// <summary>The prose showed the outcome a decided check's branch refused.</summary>
    RefusedOutcome,

    /// <summary>The prose carries a phrase one of the beat's must-not clauses forbids.</summary>
    MustNotClause,

    /// <summary>The prose wrote a fact a beat's own effects write for a DIFFERENT pair (a hard failure, never absorbed).</summary>
    PairRule,

    /// <summary>The prose attributed a decided check's outcome to the wrong author (the reverse of the bound subject).</summary>
    CheckSubjectBinding,

    /// <summary>The prose wrote a wife's confession on a beat whose effects do not carry it (<c>wife.confess</c> does).</summary>
    ConfessionCarrier,
}

/// <summary>
/// ARCHITECTURE-V2 section 14: a prose-originated fact the reconciler refused because it CONTRADICTS the plan.
/// <see cref="Violation"/> is what the step journals and what the repair loop applies the class policy to;
/// <see cref="Fact"/> is the prose the reader saw, and <see cref="CheckId"/> / <see cref="RefusedOutcomeId"/> or
/// <see cref="MustNotClause"/> is what the plan decided instead. Those last three fields are what turn a contradiction
/// into a REPAIR instruction: the scene is re-rendered with "the scene showed this, the plan decided that", instead of
/// the step failing on the first contradiction (the live DRAMA-EXT-001 step 5 of session 456bbd83).
/// <para>
/// <see cref="Shape"/> is the classifier: it names what kind of contradiction this is so the commit boundary can decide
/// whether the plan can absorb it (see <see cref="ProseDeviations.IsDeviable"/>). <see cref="Beat"/> names the step the
/// contradiction happened in, and <see cref="MatchedWords"/> carries the terms a must-not clause matched in the prose;
/// both are journaled by the committed deviation so the operator can find the beat without reverse-engineering it from
/// the evidence text.
/// </para>
/// </summary>
public sealed record ProseContradiction(
    VerificationViolation Violation,
    ExtractedFact Fact,
    string? CheckId,
    string? RefusedOutcomeId,
    string? MustNotClause,
    ProseContradictionShape Shape = ProseContradictionShape.RefusedOutcome,
    string? Beat = null,
    string? MatchedWords = null,
    string? PlannedSubjectAgentId = null,
    string? PlannedPair = null);

/// <summary>
/// The deviations a step may COMMIT instead of failing (SESSION SURVIVAL, 2026-11-22). When the plan decided something
/// and the prose showed otherwise, the plan is the authority on what happened: after the repair budget is spent, the step
/// commits the plan's decision and journals the deviation, so a story where "she does not say it" was written as said
/// anyway does not end the night. The prose facts stay REJECTED (the committed state keeps the plan's decision); the
/// deviation carries its named code, the plan's decision and the prose fragment, and the Director panel reads it from the
/// prose-deviation event.
/// <para>
/// SCOPE: only a contradiction the PLAN can absorb - the refused outcome the prose showed (<see
/// cref="ProseContradictionShape.RefusedOutcome"/>), a must-not claim the prose carried (<see
/// cref="ProseContradictionShape.MustNotClause"/>), a decided check's outcome the prose attributed to the wrong author
/// (<see cref="ProseContradictionShape.CheckSubjectBinding"/>), and a wife's confession the prose wrote on a beat that
/// does not carry it (<see cref="ProseContradictionShape.ConfessionCarrier"/>). Every other contradiction keeps the old
/// behaviour (repair, then reject): the planned-pair rule (<see cref="ProseContradictionShape.PairRule"/>) means the
/// prose is about a different pair and the plan cannot absorb it; a relocation/contract contradiction and a missing
/// must-include are prose that failed to render the decision, not prose that decided otherwise.
/// </para>
/// <para>
/// The refused-outcome shape keeps the code <see cref="RefusedOutcomeCommittedCode"/> it already shipped with; the two
/// newly absorbed shapes use <see cref="ProseContradictionCommittedCode"/> (a plan-decided contradiction that is not a
/// refusal) and <see cref="MustNotCommittedCode"/> (a forbidden claim). The codes live in
/// <see cref="ProseDeviationCodes"/> so the per-session tally and the sweep read one vocabulary.
/// </para>
/// </summary>
public static class ProseDeviations
{
    /// <summary>The journal code a committed refused-outcome deviation carries.</summary>
    public const string RefusedOutcomeCommittedCode = ProseDeviationCodes.RefusedOutcome;

    /// <summary>The journal code a committed plan-decided contradiction (binding / confession carrier) carries.</summary>
    public const string ProseContradictionCommittedCode = ProseDeviationCodes.ProseContradiction;

    /// <summary>The journal code a committed must-not deviation carries (verifier or reconciler).</summary>
    public const string MustNotCommittedCode = ProseDeviationCodes.MustNot;

    /// <summary>True for the refused branch whose outcome the prose showed (the shape iteration 11 shipped with).</summary>
    public static bool IsRefusedOutcomeShown(ProseContradiction contradiction)
    {
        ArgumentNullException.ThrowIfNull(contradiction);
        return contradiction.Shape == ProseContradictionShape.RefusedOutcome
            && contradiction.CheckId is not null
            && contradiction.RefusedOutcomeId is not null
            && contradiction.MustNotClause is null;
    }

    /// <summary>
    /// True for a contradiction whose decision the plan already made and can therefore absorb after the repair budget:
    /// a refused outcome shown, a must-not claim present, a reversed check-subject binding, or a mis-carried confession.
    /// The public exact predicate for item SESSION-SURVIVAL-1. A <see cref="ProseContradictionShape.PairRule"/> is the
    /// one contradiction that is NOT deviable: there the prose is about a different pair, so the plan cannot absorb it.
    /// </summary>
    public static bool IsDeviable(ProseContradiction contradiction)
    {
        ArgumentNullException.ThrowIfNull(contradiction);
        return contradiction.Shape is ProseContradictionShape.RefusedOutcome
            or ProseContradictionShape.MustNotClause
            or ProseContradictionShape.CheckSubjectBinding
            or ProseContradictionShape.ConfessionCarrier;
    }

    /// <summary>True when the plan canNOT absorb the contradiction (today only the planned-pair rule).</summary>
    public static bool IsHard(ProseContradiction contradiction)
    {
        ArgumentNullException.ThrowIfNull(contradiction);
        return !IsDeviable(contradiction);
    }

    /// <summary>
    /// The named code a committed deviation carries for the contradiction's shape, or null when the shape is hard.
    /// A must-not contradiction (the reconciler's own mustNotPresent) shares the verifier's code: it is the same
    /// proposition - the prose carried a phrase the beat forbids - found one stage later.
    /// </summary>
    public static string? CodeFor(ProseContradictionShape shape)
        => shape switch
        {
            ProseContradictionShape.RefusedOutcome => RefusedOutcomeCommittedCode,
            ProseContradictionShape.MustNotClause => MustNotCommittedCode,
            ProseContradictionShape.CheckSubjectBinding or ProseContradictionShape.ConfessionCarrier =>
                ProseContradictionCommittedCode,
            _ => null,
        };

    /// <summary>
    /// The contradictions this pass may commit a deviation for: every rejecting violation must be one of them, so a pass
    /// that also carries an unabsorbable contradiction (the planned-pair rule, an unknown planned outcome, or any
    /// violation the reconciler cannot name as a contradiction) keeps failing. Returns empty when the pass is not
    /// eligible. This is the MIXED-SET predicate: a single hard member makes the whole set empty.
    /// </summary>
    public static IReadOnlyList<ProseContradiction> Committable(
        IReadOnlyList<ProseContradiction> contradictions,
        IReadOnlyList<VerificationViolation> rejecting)
    {
        ArgumentNullException.ThrowIfNull(contradictions);
        ArgumentNullException.ThrowIfNull(rejecting);

        if (rejecting.Count == 0)
        {
            return [];
        }

        var covered = new List<ProseContradiction>(rejecting.Count);
        foreach (var violation in rejecting)
        {
            var match = contradictions.FirstOrDefault(contradiction =>
                ReferenceEquals(contradiction.Violation, violation) && IsDeviable(contradiction));
            if (match is null)
            {
                return [];
            }

            covered.Add(match);
        }

        return covered;
    }

    /// <summary>The evidence the deviation is journaled with: the code, the plan's decision, and the prose fragment.</summary>
    public static string Evidence(ProseContradiction contradiction)
    {
        ArgumentNullException.ThrowIfNull(contradiction);
        var span = contradiction.Fact.EvidenceSpan.Trim();
        var beat = contradiction.Beat is null ? "the committed step" : contradiction.Beat;
        var matchedWords = contradiction.MatchedWords is null ? span : contradiction.MatchedWords;
        return contradiction.Shape switch
        {
            ProseContradictionShape.RefusedOutcome =>
                $"{RefusedOutcomeCommittedCode} proseDeviationCommitted: the plan refused check "
                + $"'{contradiction.CheckId}' (branch '{contradiction.RefusedOutcomeId}') and the prose showed "
                + $"'{contradiction.Fact.FactTypeId}' - \"{span}\". The step committed the plan's decision; the prose "
                + "fact was not committed.",

            ProseContradictionShape.MustNotClause =>
                $"{MustNotCommittedCode} mustNotDeviatedCommitted: the prose carried the beat's forbidden clause "
                + $"'{contradiction.MustNotClause}' (matched words: \"{matchedWords}\") in beat "
                + $"{beat}; the prose showed '{contradiction.Fact.FactTypeId}' - \"{span}\". The step committed the "
                + "plan's decision: the prose stands, the plan's facts and effects apply, and the forbidden claim was "
                + "NOT committed (the prose fact is rejected).",

            ProseContradictionShape.CheckSubjectBinding =>
                $"{ProseContradictionCommittedCode} proseContradictionDeviatedCommitted: the plan decided check "
                + $"'{contradiction.CheckId}' for its bound subject '{contradiction.PlannedSubjectAgentId}' (branch "
                + $"'{contradiction.RefusedOutcomeId}'), but the prose showed '{contradiction.Fact.FactTypeId}' "
                + $"authored from '{contradiction.Fact.AgentId}' in beat {beat} - \"{span}\". The plan wins: the prose "
                + "fact was NOT committed and the planned branch's effects were withheld.",

            ProseContradictionShape.ConfessionCarrier =>
                $"{ProseContradictionCommittedCode} proseContradictionDeviatedCommitted: the plan did not carry the "
                + $"prose's '{contradiction.Fact.FactTypeId}' on this beat (a wife's confession belongs to "
                + $"'wife.confess') in beat {beat} - \"{span}\". The plan wins: the prose fact was NOT committed and "
                + "the beat's own effects apply.",

            _ => throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "The planned-pair contradiction is never committable: the prose is about a different pair and the plan "
                + "cannot absorb it. This is a programming error in the commit-with-deviation policy."),
        };
    }

    /// <summary>
    /// The per-session count of each committed deviation class. Every evidence string is classified by its leading
    /// named code; deviations without one (the pre-existing unconfirmedWithheld / proseAddition / guard families) are
    /// counted under <c>other</c> so the total still adds up. This is what a sweep reports instead of one flat total.
    /// </summary>
    public static SortedDictionary<string, int> Tally(IEnumerable<string> evidence, out int total)
    {
        ArgumentNullException.ThrowIfNull(evidence);

        // SEEDED FROM THE CODE TABLE, never from a second hand-written list (2026-11-27). This dictionary used to name
        // four codes by hand while Classify iterated the Committed table; when a fifth and sixth code were added
        // (DRAMA-EXT-018, DRAMA-STG-021) the first night that produced one crashed the run report with a
        // KeyNotFoundException. One list, two readers.
        var counts = new SortedDictionary<string, int>(StringComparer.Ordinal);
        foreach (var code in ProseDeviationCodes.Committed)
        {
            counts[code] = 0;
        }

        counts["other"] = 0;

        total = 0;
        foreach (var item in evidence)
        {
            if (string.IsNullOrWhiteSpace(item))
            {
                continue;
            }

            total++;
            var bucket = Bucket(item);
            counts.TryGetValue(bucket, out var seen);
            counts[bucket] = seen + 1;
        }

        return counts;
    }

    /// <summary>
    /// The REPORTING bucket of one evidence string (D-026, 2026-11-28): the named DRAMA code when it has one, otherwise the
    /// evidence own leading label — <c>proseAddition</c>, <c>interpretiveWithheld</c>, <c>unconfirmedWithheld</c>,
    /// <c>castIsolated</c> — and <c>other</c> only when the string carries no label at all.
    /// <para>
    /// MEASURED: a real night (session <c>51000933</c>) journaled 176 deviations and the summary showed
    /// <c>other: 176</c>, which tells an operator nothing. The classes were always there in the evidence; nothing read them.
    /// The leading label is the evidence own first word before a colon, so this cannot drift from the producers: the label
    /// IS what they write.
    /// </para>
    /// </summary>
    public static string Bucket(string evidence)
    {
        ArgumentNullException.ThrowIfNull(evidence);

        var code = Classify(evidence);
        if (!string.Equals(code, "other", StringComparison.Ordinal))
        {
            return code;
        }

        var colon = evidence.IndexOf(':');
        if (colon <= 0)
        {
            return "other";
        }

        var label = evidence[..colon].Trim();
        if (label.Length == 0 || label.Length > 48)
        {
            return "other";
        }

        foreach (var character in label)
        {
            if (!char.IsLetterOrDigit(character) && character != '-' && character != '_')
            {
                return "other";
            }
        }

        return label;
    }

    /// <summary>The named code an evidence string starts with, or <c>other</c>.</summary>
    public static string Classify(string evidence)
    {
        ArgumentNullException.ThrowIfNull(evidence);
        foreach (var code in ProseDeviationCodes.Committed)
        {
            if (evidence.StartsWith(code, StringComparison.Ordinal))
            {
                return code;
            }
        }

        return "other";
    }
}

/// <summary>The inputs of one reconciliation (ARCHITECTURE-V2 section 14, T-S2-38).</summary>
/// <param name="Plan">The step plan the facts are reconciled against.</param>
/// <param name="Facts">The extraction's readable load-bearing facts; empty when the extraction produced none.</param>
/// <param name="FactTypes">The pinned load-bearing fact types.</param>
/// <param name="Verification">The step's verification record (the contradiction check reads it).</param>
/// <param name="Policy">The step's per-class verifier policy.</param>
/// <param name="UnusableExtraction">
/// Set when the extraction answer stayed unreadable after its one repair. The step treats that as silence - no facts -
/// and this context is what turns the withheld planned outcomes' deviations into <c>extractionUnusable</c> records so the
/// operator can tell an unreadable answer from ordinary extraction silence (ARCHITECTURE-V2 section 14, amended
/// 2026-11-10). It never turns the miss into a contradiction.
/// </param>
/// <param name="InjectedCommitmentClauses">
/// The D-161 open-commitment clauses the engine appended to this beat's contract (the early reminder, the due-now
/// clause, the lapsed clause). They are reminders about a separate promise, not the beat's planned outcome: a verifier
/// <c>mustIncludeMissing</c> for one of them does not contradict a confirmed outcome (<c>DRAMA-EXT-001</c>, D-574).
/// Authored storylet/contract clauses are never in this list and keep the strict rule.
/// </param>
public sealed record ReconciliationRequest(
    StepPlan Plan,
    IReadOnlyList<ExtractedFact> Facts,
    IReadOnlyList<FactTypeEntry> FactTypes,
    VerificationRecord Verification,
    VerifierPolicy Policy,
    ExtractionUnusable? UnusableExtraction = null,
    IReadOnlyList<PlannedFactPair>? PlannedFacts = null,
    IReadOnlyList<string>? InjectedCommitmentClauses = null,
    /// <summary>
    /// D-619: the step's extraction-discard journal. When supplied, a fact the reconciler refuses as engine-owned
    /// (<c>asked</c> from prose) or structurally mispaired (<c>courted</c> not other-man -> wife) is recorded here with
    /// its named reason, so it is visible beside the parser's other discards. The refusal is still a rejection (the fact
    /// does not commit), never a contradiction and never a repair round.
    /// </summary>
    List<ExtractionDiscard>? Discards = null);

/// <summary>
/// B-170 ARCHITECTURE-V2 section 14: the reconciliation result. <see cref="Accepted"/> facts commit;
/// <see cref="Rejected"/> facts do not; <see cref="Violations"/> are step-blocking unless the repair loop's policy
/// already accepted the step; <see cref="Deviations"/> are the journaled <c>AcceptWithDeviation</c> decisions.
/// <see cref="UnconfirmedCheckIds"/> names every planned check the extraction did not confirm, including checks whose
/// class the policy accepts with a deviation: an accepted step must still withhold that branch's effects. A planned
/// check whose decided branch is non-landing is never named: such a branch is confirmed by default (section 14, amended
/// 2026-11-10), so its effects apply. A <c>lands</c> check that is named also carries a <see cref="ProseDeviation"/>
/// - kind <c>unconfirmedWithheld</c>, or <c>extractionUnusable</c> when the extraction itself was unreadable - because an
/// unconfirmed outcome is now a deviation rather than a step-blocking violation.
/// <see cref="WithheldProseFacts"/> names the accepted prose claims whose own effects must be withheld: a prose-originated
/// load-bearing fact of an <see cref="FactObservability.Interpretive"/> type, which the plan did not decide (section 14,
/// amended 2026-11-10). The step does not fail on it and the state does not move with it.
/// <see cref="Contradictions"/> is every refused contradiction with the plan decision it contradicts, in fact order. It
/// is the repair loop's input: a contradiction is a re-render instruction before it is a verdict. Its violations are the
/// same objects as the matching entries of <see cref="Violations"/>, so the journal and the re-render agree.
/// </summary>
public sealed record ReconciliationResult(
    IReadOnlyList<ExtractedFact> Accepted,
    IReadOnlyList<ExtractedFact> Rejected,
    IReadOnlyList<VerificationViolation> Violations,
    IReadOnlyList<ProseDeviation> Deviations,
    IReadOnlyList<string> UnconfirmedCheckIds,
    IReadOnlyList<ExtractedFact> WithheldProseFacts,
    IReadOnlyList<ProseContradiction> Contradictions);

/// <summary>
/// B-170 T-S2-38 / ARCHITECTURE-V2 section 14: the fact reconciler. It matches extracted facts to the <c>StepPlan</c>:
/// <list type="bullet">
/// <item>A planned <c>lands</c> outcome (a <see cref="ResolvedCheck"/>) that the extraction does not confirm is NOT a
/// step-blocking violation (section 14, amended 2026-11-10): silence is not a contradiction. The check is named in
/// <see cref="ReconciliationResult.UnconfirmedCheckIds"/>, a <c>unconfirmedWithheld</c> deviation is journaled, and the
/// committer withholds the branch's effects and outcome-gated milestones. When the extraction answer itself was
/// unreadable after its repair the deviation's kind is <c>extractionUnusable</c> instead, because the miss's cause is the
/// model's answer rather than the prose. Only a <c>lands</c> outcome requires confirmation: the extraction confirms
/// presence, never absence, so a decided <c>falls-flat</c> (or any non-landing) branch is confirmed by default.</item>
/// <item>A prose-originated load-bearing fact is classified as a CONTRADICTION or an ADDITION (section 14, amended
/// 2026-11-10). It contradicts only when it shows an outcome a decided check's branch refused for a role that check
/// bound, or when it violates one of the beat's must-not clauses; those stay step-blocking per the class policy. Any
/// other fact merely adds an event the plan did not mention: it is accepted, journaled as a
/// <see cref="ProseDeviation"/>, its effects apply, and the step continues. A contradiction is ALSO returned in
/// <see cref="ReconciliationResult.Contradictions"/>: the step re-renders the scene with "the prose showed this, the
/// plan decided that" before the class policy may fail it, so the violation is a repair instruction first and a verdict
/// second (live DRAMA-EXT-001, session 456bbd83 step 5: a falls-flat crossing was written as a crossing and the step
/// died on the first contradiction instead of asking for a rewrite).</item>
/// <item>A contradiction between extraction and the verifier — the extraction confirms a planned outcome while the
/// verifier reported that the position did not render the beat's must-include clause — is <c>DRAMA-EXT-001</c>
/// (a step failure, ARCHITECTURE-V2 section 7 stage 9).</item>
/// </list>
/// Pure: no I/O, no clock, no model, no randomness.
public static class FactReconciler
{
    /// <summary>D-619: the named reason a prose <c>asked</c> claim is discarded.</summary>
    public const string AskedOwnedByEngineReason =
        "`asked` is engine-owned; prose may not mint it. The engine writes the fact from the storylet that owns the "
        + "question (discovery.the-question, om.claim/om.claim.tender/om.proposition, wife.proposition).";

    /// <summary>D-619: the named reason a <c>courted</c> fact with the wrong role pair is discarded.</summary>
    public const string CourtedRolePairReason =
        "`courted` must bind the other man to the wife (a = other/other2, b = wife); the prose claim is discarded.";

    /// <summary>D-621 Q9: the named reason a prose-minted husband perception is discarded over a decided witness miss.</summary>
    public const string HusbandWitnessMissReason =
        "the plan-time husband witness decided a miss on this beat; prose may not mint a husband perception fact over "
        + "the engine's decided perception.";

    private static readonly HashSet<string> HusbandPerceptionFactTypes = new(StringComparer.Ordinal)
    {
        "noticed",
        "discovered",
        "evidence-found",
        "observed-interaction",
        "witness-response",
        "watch-response",
    };

    public static ReconciliationResult Reconcile(ReconciliationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Plan);
        ArgumentNullException.ThrowIfNull(request.Facts);
        ArgumentNullException.ThrowIfNull(request.FactTypes);
        ArgumentNullException.ThrowIfNull(request.Verification);
        ArgumentNullException.ThrowIfNull(request.Policy);

        var accepted = new List<ExtractedFact>(request.Facts.Count);
        var rejected = new List<ExtractedFact>();
        var violations = new List<VerificationViolation>();
        var deviations = new List<ProseDeviation>();
        var contradictions = new List<ProseContradiction>();
        var confirmed = new SortedSet<string>(StringComparer.Ordinal);
        var unconfirmed = new List<string>();
        var withheldProseFacts = new List<ExtractedFact>();

        foreach (var fact in request.Facts)
        {
            var factType = RequireFactType(request.FactTypes, fact);

            // D-619 (the silent watch): a prose `asked` is never a fact. The real question storylet writes it with
            // Engine provenance; the prose extractor's "demands or presses" judgment must not become a disclosure or a
            // discovery-arc confrontation. A discard, not a contradiction, so the step continues with no repair round.
            if (string.Equals(fact.FactTypeId, "asked", StringComparison.Ordinal)
                && string.Equals(fact.Provenance, FactProvenance.Prose, StringComparison.Ordinal))
            {
                rejected.Add(fact);
                request.Discards?.Add(new ExtractionDiscard(
                    null,
                    fact.AgentId,
                    fact.FactTypeId,
                    AskedOwnedByEngineReason));
                continue;
            }

            // D-619: `courted` has a role pair - a is the other man, b is the wife. A prose claim with any other pair
            // (the beat-3 wife->husband mispair) is not a fact and is rejected by name, never re-paired or repaired.
            if (string.Equals(fact.FactTypeId, "courted", StringComparison.Ordinal)
                && !CourtedBindsOtherManToWife(fact, request.Plan.RoleBindings))
            {
                rejected.Add(fact);
                request.Discards?.Add(new ExtractionDiscard(
                    null,
                    fact.AgentId,
                    fact.FactTypeId,
                    CourtedRolePairReason));
                continue;
            }

            // D-621 Q9 (operator ruling): a prose-minted husband perception may not override a decided witness miss.
            // The prose still stands; only the fact claim is refused and journaled.
            if (request.Plan.HusbandWitness is { } witness
                && string.Equals(witness.Perception, HusbandWitness.PerceptionMisses, StringComparison.Ordinal)
                && fact.Provenance == FactProvenance.Prose
                && HusbandPerceptionFactTypes.Contains(fact.FactTypeId)
                && FactNamesHusband(fact, witness.HusbandAgentId))
            {
                rejected.Add(fact);
                request.Discards?.Add(new ExtractionDiscard(
                    null,
                    fact.AgentId,
                    fact.FactTypeId,
                    HusbandWitnessMissReason));
                continue;
            }

            if (fact.PlannedCheckId is not null)
            {
                var check = FindCheck(request.Plan, fact.PlannedCheckId);
                if (check is null)
                {
                    rejected.Add(fact);
                    violations.Add(new VerificationViolation(
                        fact.AgentId,
                        VerificationClass.Commitment,
                        VerificationKinds.Evidence(
                            VerificationKinds.UnknownPlannedOutcome,
                            $"the extraction claims planned check '{fact.PlannedCheckId}', which the step plan does not "
                            + "contain.")));
                    continue;
                }

                // THE CHECK-SUBJECT BINDING (2026-11-21, defect 3(a)). A planned check is satisfied only by a fact the
                // check's SUBJECT authored. The measured night: a Disclosure check bound to the HUSBAND (subjectRole
                // husband) was "confirmed" by the extraction's `told` fact whose `a` was the WIFE and whose evidence was
                // her confession — so the engine committed the husband telling her (the plan's own effect) while the page
                // showed her telling him. Direction is the whole proposition of a Disclosure, so a reversed fact is a
                // contradiction, not a confirmation: the check stays unconfirmed (its branch effects are withheld), the
                // prose claim is rejected, and the deviation is visible.
                if (!AuthoredByCheckSubject(fact, factType, check.SubjectAgentId))
                {
                    var bindingViolation = new VerificationViolation(
                        fact.AgentId,
                        VerificationClasses.FromOutcomeClass(check.Class),
                        VerificationKinds.Evidence(
                            VerificationKinds.ProseContradiction,
                            $"the {VerificationClasses.Name(VerificationClasses.FromOutcomeClass(check.Class))} check "
                            + $"'{check.CheckId}' is bound to '{check.SubjectAgentId}', but the confirming fact "
                            + $"'{fact.FactTypeId}' was authored from '{AuthorOf(fact, factType)}' "
                            + $"(evidence: \"{fact.EvidenceSpan}\"). A check's fact must be authored by the agent the "
                            + "check binds - a Disclosure whose subject is A is satisfied only by A telling B, not the "
                            + "reverse - so the claim is refused and the check is not confirmed."));
                    rejected.Add(fact);
                    violations.Add(bindingViolation);
                    // SESSION SURVIVAL (2026-11-22): the prose showed the plan's outcome with the roles reversed, so the
                    // plan's decision is the one that stands. The check is CONFIRMED for the plan: the committed branch's
                    // effects apply (the subject did it, not the reverse author) and only the prose fact is rejected.
                    // Leaving it unconfirmed withheld the plan's own effect and made "the plan wins" untrue.
                    confirmed.Add(check.CheckId);
                    contradictions.Add(new ProseContradiction(
                        bindingViolation,
                        fact,
                        CheckId: check.CheckId,
                        RefusedOutcomeId: check.OutcomeId,
                        MustNotClause: null,
                        Shape: ProseContradictionShape.CheckSubjectBinding,
                        Beat: BeatOf(request.Plan),
                        PlannedSubjectAgentId: check.SubjectAgentId));
                    continue;
                }

                confirmed.Add(check.CheckId);
                accepted.Add(fact);
                continue;
            }

            // A prologue-aspect fact is coverage bookkeeping about the prologue, not a prose-originated load-bearing
            // event: it has no effects, decides nothing, and must not be journaled as a deviation. It commits like any
            // other fact so the next step can read which aspects are established.
            if (string.Equals(fact.FactTypeId, PrologueAspectProgress.FactTypeId, StringComparison.Ordinal))
            {
                accepted.Add(fact);
                continue;
            }

            // THE CONFESSION CARRIER (2026-11-21, defect 3(c)). A wife's confession to her husband belongs to the beat
            // that authors it: `wife.confess`. The measured night committed `confessed(a=Becky, b=Ken)` as an ADDITION on
            // `husband.couple-time`, so her confession was carried by HIS beat (and then misdescribed the encounter). A
            // prose confession to the bound husband is refused unless this beat's own plan writes `confessed`; the fact
            // stays prose and the deviation names the carrier.
            if (IsWifeConfessionToHusband(fact, request))
            {
                var confessionViolation = new VerificationViolation(
                    fact.AgentId,
                    VerificationClass.Disclosure,
                    VerificationKinds.Evidence(
                        VerificationKinds.ProseContradiction,
                        $"the prose wrote her confession '{fact.FactTypeId}' to her husband on a beat whose own effects "
                        + "do not confess: the beat that carries a wife's confession is `wife.confess`, not a husband "
                        + $"beat (evidence: \"{fact.EvidenceSpan}\")."));
                rejected.Add(fact);
                violations.Add(confessionViolation);
                contradictions.Add(new ProseContradiction(
                    confessionViolation,
                    fact,
                    CheckId: null,
                    RefusedOutcomeId: null,
                    MustNotClause: null,
                    Shape: ProseContradictionShape.ConfessionCarrier,
                    Beat: BeatOf(request.Plan)));
                continue;
            }

            // --- The pair rule (iteration 6, ARCHITECTURE-V2 section 14). ---
            // A beat may write a fact FOR a bound pair: the ladder's rung writes intimacy-step(a: wife, b: other). When
            // the prose shows that fact for a DIFFERENT pair, the beat's own fact cannot stand: session
            // <c>iter5b seed 42</c> beat 21 bound Dean, the prose made Ken the lover, the extraction reported
            // intimacy-step(a=Ken, b=Becky) as an ordinary ADDITION, and the engine still committed
            // intimacy-step(a=Becky, b=Dean, code=1e). The same fact type for another pair is a CONTRADICTION of the
            // pair the plan staged, not an addition to the night.
            // The pairs this beat's own effects write, or null when the caller staged none (the pair rule then never
            // fires - it is not a fallback to an empty list, it is "this beat declares no pair").
            if (request.PlannedFacts is { Count: > 0 } plannedFacts
                && PlannedFactPairs.Contradicts(plannedFacts, fact, out var plannedPair))
            {
                var pairViolation = new VerificationViolation(
                    fact.AgentId,
                    VerificationClass.Disclosure,
                    VerificationKinds.Evidence(
                        VerificationKinds.ProseContradiction,
                        $"the prose wrote '{fact.FactTypeId}' for {DescribeAgents(PlannedFactPairs.PairAgents(fact))}, but this beat's "
                        + $"own '{fact.FactTypeId}' is between {DescribeAgents([plannedPair.AgentA, plannedPair.AgentB])}: "
                        + $"the beat's fact cannot be written for another pair (evidence: \"{fact.EvidenceSpan}\")."));
                rejected.Add(fact);
                violations.Add(pairViolation);
                contradictions.Add(new ProseContradiction(
                    pairViolation,
                    fact,
                    CheckId: null,
                    RefusedOutcomeId: null,
                    MustNotClause: null,
                    Shape: ProseContradictionShape.PairRule,
                    Beat: BeatOf(request.Plan),
                    PlannedPair: DescribeAgents([plannedPair.AgentA, plannedPair.AgentB])));
                continue;
            }

            if (factType.OutcomeClass is null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='FactType', EntryId='{fact.FactTypeId}' field 'outcomeClass': a load-bearing fact type "
                    + "requires an outcome class (DATA-MODEL 3.2).");
            }

            var factClass = VerificationClasses.FromOutcomeClass(factType.OutcomeClass.Value);
            var action = VerificationClasses.ActionFor(request.Policy, factClass);

            // ARCHITECTURE-V2 section 14 (amended 2026-11-10): only an Observable type may reject a step as a
            // prose-originated load-bearing fact. An Interpretive type names a reading of the scene (attentiveness,
            // suspicion, degradation), and a model reading prose can only guess at a reading, so rejecting the step would
            // reject a mood rather than a contradiction. It follows the deviation policy instead: the claim is accepted,
            // the deviation is journaled, and because the plan did not decide it its effects are withheld by the
            // committer (its key goes into the same withheld set an unconfirmed outcome uses).
            if (factType.Observability == FactObservability.Interpretive)
            {
                accepted.Add(fact);
                withheldProseFacts.Add(fact);
                deviations.Add(new ProseDeviation(
                    fact.AgentId,
                    factClass,
                    VerifierAction.AcceptWithDeviation,
                    VerificationKinds.Evidence(
                        VerificationKinds.InterpretiveWithheld,
                        $"the prose originated the {VerificationClasses.Name(factClass)} reading '{fact.FactTypeId}', an "
                        + "Interpretive fact type: it names a reading of the scene that prose cannot decide, and only an "
                        + "Observable type may reject a step as a prose-originated load-bearing fact "
                        + $"(ARCHITECTURE-V2 section 14, amended 2026-11-10). The step continued with this deviation"
                        + (action == VerifierAction.RejectStep
                            ? $" (its class is configured {VerifierAction.RejectStep}, which no longer applies to an interpretation)"
                            : string.Empty)
                        + " and the claim's effects were WITHHELD (not applied): the prose stands and the state does not "
                        + $"move (evidence: \"{fact.EvidenceSpan}\").")));
                continue;
            }

            // ARCHITECTURE-V2 section 14 (amended 2026-11-10): a prose-originated load-bearing fact rejects a step only
            // when it CONTRADICTS the plan. Two contradiction shapes are decided from the fact itself:
            //   (a) it shows the outcome of a decided check whose branch refused it, for a role that check bound; and
            //   (b) it violates one of the beat's must-not clauses.
            // The third shape - a fact for the subject of a planned check that went unconfirmed - is the existing
            // outcomeUnconfirmed violation that the unconfirmed loop below emits for every unconfirmed check; leaving it
            // there is what keeps "a RejectStep-class unconfirmed outcome still fails".
            // Anything else is an ADDITION: the prose showed an event the plan did not mention (another character speaks,
            // a question is asked, a departure is observed). It is recorded, its effects apply because the prose showed
            // it, and the step continues. A class-based RejectStep does not apply to an addition (that is the amendment).
            var factRoleAgentIds = NamedRoleAgentIds(fact, factType);
            var refused = RefusedCheckTheFactContradicts(request.Plan, factClass, factRoleAgentIds);
            if (refused is not null)
            {
                var violation = new VerificationViolation(
                    fact.AgentId,
                    factClass,
                    VerificationKinds.Evidence(
                        VerificationKinds.ProseContradiction,
                        $"the prose showed the {VerificationClasses.Name(factClass)} outcome the plan refused: the fact "
                        + $"'{fact.FactTypeId}' names {DescribeAgents(factRoleAgentIds)}, and the plan decided check "
                        + $"'{refused.CheckId}' ({VerificationClasses.Name(factClass)}) for "
                        + $"'{refused.SubjectAgentId}' on the refused branch '{refused.OutcomeId}' "
                        + $"(evidence: \"{fact.EvidenceSpan}\")."));
                rejected.Add(fact);
                violations.Add(violation);
                contradictions.Add(new ProseContradiction(
                    violation,
                    fact,
                    refused.CheckId,
                    refused.OutcomeId,
                    MustNotClause: null,
                    Shape: ProseContradictionShape.RefusedOutcome,
                    Beat: BeatOf(request.Plan)));
                continue;
            }

            var mustNotClause = ViolatedMustNotClause(request.Plan, fact);
            if (mustNotClause is not null)
            {
                // The same violation the deterministic verifier writes for a must-not clause (Commitment +
                // mustNotPresent), so the step-blocking policy is the one the verifier already applies to that clause.
                var violation = new VerificationViolation(
                    fact.AgentId,
                    VerificationClass.Commitment,
                    VerificationKinds.Evidence(
                        VerificationKinds.MustNotPresent,
                        $"the prose-originated fact '{fact.FactTypeId}' violates the beat's must-not clause "
                        + $"'{mustNotClause}': the fact type realizes the clause's subject and/or every content word "
                        + $"of the clause appears in the fact's evidence (evidence: \"{fact.EvidenceSpan}\")."));
                rejected.Add(fact);
                violations.Add(violation);
                contradictions.Add(new ProseContradiction(
                    violation,
                    fact,
                    CheckId: null,
                    RefusedOutcomeId: null,
                    MustNotClause: mustNotClause,
                    Shape: ProseContradictionShape.MustNotClause,
                    Beat: BeatOf(request.Plan),
                    MatchedWords: MatchedWordsFor(mustNotClause, fact.EvidenceSpan)));
                continue;
            }

            accepted.Add(fact);
            deviations.Add(new ProseDeviation(
                fact.AgentId,
                factClass,
                VerifierAction.AcceptWithDeviation,
                VerificationKinds.Evidence(
                    VerificationKinds.ProseAddition,
                    $"the prose originated the load-bearing {VerificationClasses.Name(factClass)} fact "
                    + $"'{fact.FactTypeId}' that the plan did not decide. It is an ADDITION, not a contradiction: it "
                    + "adds an event the plan did not mention, no decided check that bound one of its roles refused "
                    + "that outcome, and it violates no must-not clause. The step continued with this deviation and the "
                    + "claim's effects APPLY because the prose showed it"
                    + (action == VerifierAction.RejectStep
                        ? $" (its class is configured {VerifierAction.RejectStep}, which no longer rejects an addition, "
                          + "ARCHITECTURE-V2 section 14, amended 2026-11-10)"
                        : string.Empty)
                    + $" (evidence: \"{fact.EvidenceSpan}\").")));
        }

        // SESSION SURVIVAL (2026-11-22): every deviable contradiction is journaled as a NAMED deviation here, at the
        // reconciler, so the class is visible whether its per-class policy already accepts it (the real pack's
        // Commitment) or the commit boundary absorbs it after the repair budget (the harness's RejectStep). The
        // planned-pair rule is hard and is never deviable, so it does not enter this list.
        foreach (var contradiction in contradictions)
        {
            if (!ProseDeviations.IsDeviable(contradiction))
            {
                continue;
            }

            deviations.Add(new ProseDeviation(
                contradiction.Fact.AgentId,
                contradiction.Violation.Class,
                VerifierAction.AcceptWithDeviation,
                ProseDeviations.Evidence(contradiction)));
        }

        foreach (var check in request.Plan.Checks)
        {
            if (confirmed.Contains(check.CheckId))
            {
                continue;
            }

            // ARCHITECTURE-V2 section 14 (amended 2026-11-10): only a 'lands' outcome requires confirmation. The
            // extraction confirms what the prose SHOWS; it cannot confirm what the prose did not do, because "the
            // disclosure did not happen" has no sentence to quote. Every non-landing branch would therefore be
            // unconfirmable by construction, and under the seeded RejectStep policy for crossing, disclosure, and
            // perception every falls-flat beat would end the session (live failure: session adfcc9a2 step 4,
            // "the plan decided 'beat=falls-flat' (Disclosure) but the extraction did not confirm it").
            // A decided non-landing branch is confirmed by default: the plan made the decision, the contract told the
            // writer to show the non-event, and the verifier - not the extraction - judges whether the prose showed it.
            // The opposite case stays covered by the contradiction rule: if the prose shows the act the branch refused,
            // clause (a) above rejects it as proseContradiction. A plan that carries no resolved outcome for the check
            // cannot prove a refusal, so it keeps requiring confirmation (a lands branch does anyway).
            if (DecidedBranchRefused(request.Plan, check))
            {
                continue;
            }

            // ARCHITECTURE-V2 section 14 (amended 2026-11-10): SILENCE IS NOT A CONTRADICTION. An outcome the extraction
            // did not confirm is not, by itself, evidence that the prose failed; rejection stays reserved for a
            // contradiction. So the unconfirmed lands outcome does not produce a step-blocking violation. The check joins
            // UnconfirmedCheckIds - the same withheld set the orchestrator hands the committer - and a deviation is
            // journaled so the operator sees that the branch's effects and outcome-gated milestones were withheld. The
            // step commits and the prose stands. When the extraction answer itself was unreadable after its one repair,
            // the deviation carries the extractionUnusable kind and the answer's code/reason so the operator can tell
            // this case from ordinary extraction silence.
            var checkClass = VerificationClasses.FromOutcomeClass(check.Class);
            unconfirmed.Add(check.CheckId);
            var unusable = request.UnusableExtraction;
            deviations.Add(new ProseDeviation(
                check.SubjectAgentId,
                checkClass,
                VerifierAction.AcceptWithDeviation,
                VerificationKinds.Evidence(
                    unusable is null ? VerificationKinds.UnconfirmedWithheld : VerificationKinds.ExtractionUnusable,
                    unusable is null
                        ? $"the plan decided '{check.CheckId}={check.OutcomeId}' "
                          + $"({VerificationClasses.Name(checkClass)}) but the extraction did not confirm it in the "
                          + "rendered step. Silence is not a contradiction (ARCHITECTURE-V2 section 14, amended "
                          + "2026-11-10): the committed prose stands as written, the step continued with this deviation, "
                          + "and the planned branch's effects and outcome-gated milestones were WITHHELD (not applied)."
                          + $" The class is configured {VerificationClasses.ActionFor(request.Policy, checkClass)}, which "
                          + "no longer rejects a miss."
                        : $"the plan decided '{check.CheckId}={check.OutcomeId}' "
                          + $"({VerificationClasses.Name(checkClass)}) but the extraction answer stayed unusable after its "
                          + $"one repair ({unusable.Code}: {unusable.Reason}), so it produced no fact to confirm the "
                          + "outcome. An unreadable extraction is treated as silence, not as a contradiction "
                          + "(ARCHITECTURE-V2 section 14, amended 2026-11-10): the committed prose stands as written, the "
                          + "step continued with this deviation, and the planned branch's effects and outcome-gated "
                          + "milestones were WITHHELD (not applied).")));
        }

        EnsureNoContradiction(request, confirmed);

        return new ReconciliationResult(
            accepted,
            rejected,
            violations,
            deviations,
            unconfirmed,
            withheldProseFacts,
            contradictions);
    }

    /// <summary>
    /// ARCHITECTURE-V2 section 14: extraction and the verifier must agree that a planned outcome happened. A violation of
    /// the check's class whose evidence kind is <see cref="VerificationKinds.MustIncludeMissing"/> says the position did
    /// not render the beat, so an extraction that confirms the same beat contradicts it (<c>DRAMA-EXT-001</c>).
    /// <para>
    /// A NON-LANDING branch is the exception, and not a contradiction at all: its outcome IS "it did not happen", so an
    /// extraction that confirms the refusal and a verifier that reports the attempt (or the absence) as under-written are
    /// saying the same thing about the decision and disagreeing only about how much prose the non-event got. §14 reserves
    /// rejection for a CONTRADICTION - the prose showing the opposite of what the plan decided - and the measured defect
    /// is exactly this shape: session <c>e1e41c40</c> step 3 (2026-11-19) confirmed <c>beat=falls-flat</c> while the
    /// verifier reported the attempt under-written, and the step died after the session had already committed three
    /// beats. A landed branch keeps the strict check: there, a confirmed outcome beside "the beat was not rendered" is
    /// the genuine disagreement this exists to catch.
    /// </para>
    /// </summary>
    private static void EnsureNoContradiction(ReconciliationRequest request, SortedSet<string> confirmed)
    {
        foreach (var check in request.Plan.Checks)
        {
            if (!confirmed.Contains(check.CheckId))
            {
                continue;
            }

            if (IsNonLanding(request.Plan, check.CheckId))
            {
                continue;
            }

            var checkClass = VerificationClasses.FromOutcomeClass(check.Class);
            foreach (var violation in request.Verification.Violations)
            {
                if (violation.Class != checkClass)
                {
                    continue;
                }

                if (!VerificationKinds.TrySplit(violation.Evidence, out var kind, out var detail))
                {
                    continue;
                }

                if (!string.Equals(kind, VerificationKinds.MustIncludeMissing, StringComparison.Ordinal))
                {
                    continue;
                }

                // D-574 (2026-12-25): an injected D-161 open-commitment clause is a reminder about a separate
                // promise, not the beat's planned outcome. The verifier may quote a miss of it, but that does not
                // contradict a confirmed outcome; the strict authored-clause rule below is unchanged.
                if (IsInjectedCommitmentClause(request, detail))
                {
                    continue;
                }

                throw new DramaConfigurationException(
                    "DRAMA-EXT-001",
                    $"The extraction confirms the planned outcome '{check.CheckId}={check.OutcomeId}' for agent "
                    + $"'{check.SubjectAgentId}', but the verifier reported that the beat was not rendered for "
                    + $"'{violation.AgentId}' ({detail}). Extraction and verification must agree before the step "
                    + "commits.");
            }
        }
    }

    /// <summary>
    /// Whether the verifier's missed-clause detail quotes one of the D-161 open-commitment clauses the engine injected
    /// into this beat's contract. The clause text is passed in by the orchestrator; a match is an exact substring of the
    /// detail because the verifier quotes the clause verbatim. No injected list means no exemption: an authored clause
    /// still throws <c>DRAMA-EXT-001</c>.
    /// </summary>
    private static bool IsInjectedCommitmentClause(ReconciliationRequest request, string detail)
    {
        if (request.InjectedCommitmentClauses is not { Count: > 0 } clauses)
        {
            return false;
        }

        foreach (var clause in clauses)
        {
            if (!string.IsNullOrEmpty(clause) && detail.Contains(clause, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Whether the plan's contract records the check's taken branch as a non-landing one. The plan's
    /// <see cref="ResolvedCheck"/> does not carry the flag; the resolved outcomes on the positions' contracts do, which is
    /// the same value the render and verifier prompts were built from.
    /// </summary>
    private static bool IsNonLanding(StepPlan plan, string checkId)
    {
        foreach (var position in plan.Positions)
        {
            if (position.Contract.ResolvedOutcomes is null)
            {
                continue;
            }

            foreach (var outcome in position.Contract.ResolvedOutcomes)
            {
                if (string.Equals(outcome.CheckId, checkId, StringComparison.Ordinal))
                {
                    return !outcome.Lands;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// The agents a prose fact names as roles. The extraction writes the branch's fact arguments - the DATA-MODEL
    /// <c>a</c> / <c>b</c> agent args - as agent ids, so a fact about an exchange names both parties: the rendering
    /// position it was reported for (<see cref="ExtractedFact.AgentId"/>) plus every agent-typed argument. The check's
    /// subject is therefore matched whether the fact puts it first or second (a dyad fact such as <c>desire-spoken</c> is
    /// keyed <c>a=wife, b=other</c> whichever of the two acted). A fact that names two roles is tested role by role: it
    /// concerns a bound role when the intersection is non-empty even when the plan bound only one of the two.
    /// </summary>
    /// <summary>
    /// Whether the fact was authored by the agent a planned check is bound to (2026-11-21, defect 3(a)). The author is
    /// the fact's agent-typed <c>a</c> argument when it has one (the extractor writes the teller/finisher as <c>a</c>),
    /// otherwise the rendering position the extraction reported it for. A fact that names the subject only as <c>b</c>
    /// is the REVERSE direction and is not a confirmation.
    /// </summary>
    private static bool AuthoredByCheckSubject(ExtractedFact fact, FactType factType, string subjectAgentId)
        => string.Equals(AuthorOf(fact, factType), subjectAgentId, StringComparison.Ordinal);

    /// <summary>
    /// D-619: whether a <c>courted</c> fact binds the role pair the fact type declares - <c>a</c> is one of the plan's
    /// other-man bindings (<c>other</c>/<c>other2</c>/...) and <c>b</c> is the wife. Both arguments must be concrete
    /// agent strings; anything else is not the pair and is rejected by name.
    /// </summary>
    private static bool CourtedBindsOtherManToWife(
        ExtractedFact fact,
        IReadOnlyDictionary<string, string> bindings)
    {
        if (!bindings.TryGetValue(DramaRoles.Wife, out var wife) || string.IsNullOrWhiteSpace(wife))
        {
            return false;
        }

        if (!fact.Args.TryGetValue("a", out var subjectValue)
            || subjectValue is not string subject
            || string.IsNullOrWhiteSpace(subject)
            || !fact.Args.TryGetValue("b", out var objectValue)
            || objectValue is not string target
            || string.IsNullOrWhiteSpace(target))
        {
            return false;
        }

        if (!string.Equals(target, wife, StringComparison.Ordinal))
        {
            return false;
        }

        foreach (var other in DramaRoles.OtherBindings(bindings))
        {
            if (string.Equals(other.Value, subject, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static bool FactNamesHusband(ExtractedFact fact, string husbandId)
    {
        if (string.Equals(fact.AgentId, husbandId, StringComparison.Ordinal))
        {
            return true;
        }

        foreach (var pair in fact.Args)
        {
            if (pair.Value is string value && string.Equals(value, husbandId, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The agent a fact is authored FROM: its agent-typed <c>a</c> argument, else the extracted position.</summary>
    private static string AuthorOf(ExtractedFact fact, FactType factType)
    {
        foreach (var arg in factType.Args)
        {
            if (!string.Equals(arg.Name, "a", StringComparison.Ordinal) || arg.Type != FactArgType.Agent)
            {
                continue;
            }

            if (fact.Args.TryGetValue(arg.Name, out var value) && value is string agentId && agentId.Length > 0)
            {
                return agentId;
            }
        }

        return fact.AgentId;
    }

    /// <summary>
    /// True for a wife's confession to the husband the beat binds (2026-11-21, defect 3(c)): the fact is
    /// <c>confessed</c>, its two agents are the bound wife and husband, and this beat's own plan does not write a
    /// confession. Such a confession belongs to <c>wife.confess</c> and is refused as an addition here.
    /// </summary>
    private static bool IsWifeConfessionToHusband(ExtractedFact fact, ReconciliationRequest request)
    {
        if (!string.Equals(fact.FactTypeId, "confessed", StringComparison.Ordinal))
        {
            return false;
        }

        if (!request.Plan.RoleBindings.TryGetValue("wife", out var wife)
            || !request.Plan.RoleBindings.TryGetValue("husband", out var husband))
        {
            return false;
        }

        var agents = PlannedFactPairs.PairAgents(fact);
        if (agents.Count != 2)
        {
            return false;
        }

        var fromWifeToHusband =
            (string.Equals(agents[0], wife, StringComparison.Ordinal)
                && string.Equals(agents[1], husband, StringComparison.Ordinal))
            || (string.Equals(agents[0], husband, StringComparison.Ordinal)
                && string.Equals(agents[1], wife, StringComparison.Ordinal));
        if (!fromWifeToHusband)
        {
            return false;
        }

        // The plan writes the confession (wife.confess's landed branch): this is the carrier beat and the fact is
        // legitimate. The PlannedFactPairs reader covers both branches; a falls-flat branch's prose confession is the
        // separate refused-outcome contradiction, not this rule.
        if (request.PlannedFacts is { Count: > 0 } planned)
        {
            foreach (var pair in planned)
            {
                if (string.Equals(pair.FactTypeId, "confessed", StringComparison.Ordinal))
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static SortedSet<string> NamedRoleAgentIds(ExtractedFact fact, FactType factType)
    {
        var roles = new SortedSet<string>(StringComparer.Ordinal);
        if (!string.IsNullOrWhiteSpace(fact.AgentId))
        {
            roles.Add(fact.AgentId);
        }

        foreach (var arg in factType.Args)
        {
            if (arg.Type != FactArgType.Agent)
            {
                continue;
            }

            if (fact.Args.TryGetValue(arg.Name, out var value)
                && value is string agentId
                && !string.IsNullOrWhiteSpace(agentId))
            {
                roles.Add(agentId);
            }
        }

        return roles;
    }

    /// <summary>
    /// ARCHITECTURE-V2 section 14 (amended 2026-11-10) clause (a): a decided check whose branch refused the outcome the
    /// fact names, for a role that check bound. <c>null</c> when the fact is not a refused-outcome contradiction.
    /// </summary>
    private static ResolvedCheck? RefusedCheckTheFactContradicts(
        StepPlan plan,
        VerificationClass factClass,
        SortedSet<string> factRoleAgentIds)
    {
        foreach (var check in plan.Checks)
        {
            // The fact's outcome class must be the check's class: a Disclosure fact cannot contradict a Crossing
            // decision even for the same role, because it is not the same event class.
            if (VerificationClasses.FromOutcomeClass(check.Class) != factClass)
            {
                continue;
            }

            if (!FactConcernsACheckBoundRole(plan, check, factRoleAgentIds))
            {
                continue;
            }

            if (!DecidedBranchRefused(plan, check))
            {
                continue;
            }

            return check;
        }

        return null;
    }

    private static bool IsThirdPartyTouchClause(string clause)
        => clause.Contains("another character touching", StringComparison.OrdinalIgnoreCase)
            || clause.Contains("touching either of", StringComparison.OrdinalIgnoreCase);

    private static bool IsBoundPairTouch(StepPlan plan, ExtractedFact fact)
    {
        if (!fact.Args.TryGetValue("a", out var rawA)
            || !fact.Args.TryGetValue("b", out var rawB)
            || rawA is not string a
            || rawB is not string b)
        {
            return false;
        }

        var wife = plan.RoleBindings.TryGetValue("wife", out var wifeId) ? wifeId : null;
        var pairIds = new HashSet<string>(DramaRoles.OtherBindings(plan.RoleBindings).Select(binding => binding.Value), StringComparer.Ordinal);
        if (!string.IsNullOrWhiteSpace(wife))
        {
            pairIds.Add(wife);
        }

        return pairIds.Contains(a, StringComparer.Ordinal) && pairIds.Contains(b, StringComparer.Ordinal);
    }

    /// <summary>
    /// Whether the fact names a role the plan bound to the decided check. The computation, spelled out:
    /// <list type="number">
    /// <item><see cref="StepPlan.RoleBindings"/> is the plan's role-to-agent binding table. A decided check binds exactly
    /// one of those roles: the role whose bound agent is the check's <see cref="ResolvedCheck.SubjectAgentId"/> (that is
    /// why <c>ContractBuilder</c> places the check's resolved outcome on that role's rendering position; the branch's
    /// other parties are bound to the beat, not to this check's decision).</item>
    /// <item><see cref="NamedRoleAgentIds"/> is the set of agents the fact names: its own <c>AgentId</c> plus its
    /// agent-typed args <c>a</c> / <c>b</c>.</item>
    /// <item>The fact concerns the bound role when the check's bound agent is in that set. A fact naming two roles (say
    /// the subject and an unbound partner) matches on the subject; a fact naming only unbound roles does not.</item>
    /// </list>
    /// </summary>
    private static bool FactConcernsACheckBoundRole(
        StepPlan plan,
        ResolvedCheck check,
        SortedSet<string> factRoleAgentIds)
    {
        foreach (var binding in plan.RoleBindings)
        {
            if (string.Equals(binding.Value, check.SubjectAgentId, StringComparison.Ordinal))
            {
                return factRoleAgentIds.Contains(binding.Value);
            }
        }

        // A hand-built or migrated plan can carry the check without its binding table entry. The check still names the
        // subject it was resolved for, so treat that subject as the bound role rather than silently turning a refusal
        // the prose contradicts into an addition.
        return factRoleAgentIds.Contains(check.SubjectAgentId);
    }

    /// <summary>
    /// Whether the plan's decided branch for <paramref name="check"/> was the refused one. The branch decision is already
    /// plan data: <see cref="ContractOutcome.Lands"/> on the subject position's resolved outcomes. <c>Lands == false</c>
    /// means the check took the alternative branch (the advance was refused, the disclosure was not made), which is the
    /// "falls-flat (or a non-crossing branch)" case the amendment names. A plan that carries no resolved outcome for the
    /// check cannot prove a refusal, so it cannot prove a contradiction either: the fact stays an addition (and a
    /// <c>RejectStep</c> class whose check went unconfirmed still fails through the unconfirmed violation below).
    /// <para>
    /// The same plan data decides confirmation (section 14, amended 2026-11-10): a refused branch is a non-landing branch,
    /// and a non-landing branch needs no confirmation because there is nothing prose can show. Both uses ask the same
    /// question - did the plan decide the attempt does not land? - so both read it here rather than from two copies of the
    /// rule that could drift apart.
    /// </para>
    /// </summary>
    private static bool DecidedBranchRefused(StepPlan plan, ResolvedCheck check)
    {
        foreach (var position in plan.Positions)
        {
            var outcomes = position.Contract.ResolvedOutcomes;
            if (outcomes is null)
            {
                continue;
            }

            foreach (var outcome in outcomes)
            {
                if (!string.Equals(outcome.CheckId, check.CheckId, StringComparison.Ordinal))
                {
                    continue;
                }

                return !outcome.Lands;
            }
        }

        return false;
    }

    /// <summary>
    /// ARCHITECTURE-V2 section 14 (amended 2026-11-10) clause (b): the must-not clause the fact violates, if any. The beat
    /// contract the deterministic verifier holds the shared scene to is the first position's contract, so its must-not
    /// clauses are the ones tested. The vocabulary match is the verifier's own: every content word of the clause
    /// (<see cref="DeterministicVerifier.ContentWords"/>) must occur as a whole word
    /// (<see cref="DeterministicVerifier.ContainsWord"/>) in the fact's evidence span - the same rule
    /// <c>CheckContractClauses</c> applies to the rendered text. A clause with no content word cannot be judged
    /// lexically and is left to the model verifier, exactly as it is there.
    /// </summary>
    private static string? ViolatedMustNotClause(StepPlan plan, ExtractedFact fact)
    {
        if (plan.Positions.Count == 0)
        {
            return null;
        }

        foreach (var clause in plan.Positions[0].Contract.MustNot)
        {
            if (IsThirdPartyTouchClause(clause)
                && string.Equals(fact.FactTypeId, "forbidden-touch", StringComparison.Ordinal)
                && IsBoundPairTouch(plan, fact))
            {
                continue;
            }

            var words = DeterministicVerifier.ContentWords(clause);
            if (words.Count == 0)
            {
                continue;
            }

            // D-315 (2026-12-11, session 6b17084d step 14): a clause may name a FACT FAMILY rather than a phrase. "A
            // discovery of the affair" is realized by `discovered`/`found-out`; the step-14 fact's evidence was the
            // sighting ("stopped cold at the open side of the pergola"), so the lexical rule alone let the discovery
            // through. The family match is checked first; the lexical rule still covers every other clause.
            // Suitor-separation prohibitions forbid swapping one suitor's part onto the other, not a bound-pair touch.
            if (!(IsSuitorSeparationClause(clause)
                    && string.Equals(fact.FactTypeId, "forbidden-touch", StringComparison.Ordinal))
                && MustNotFactFamilies.Matches(words, fact.FactTypeId, clause, fact.EvidenceSpan))
            {
                return clause;
            }

            var allPresent = true;
            foreach (var word in words)
            {
                if (!DeterministicVerifier.ContainsWord(fact.EvidenceSpan, word))
                {
                    allPresent = false;
                    break;
                }
            }

            if (allPresent)
            {
                return clause;
            }
        }

        return null;
    }

    private static bool IsSuitorSeparationClause(string clause)
        => string.Equals(clause, ContractBuilder.OtherManBindingProhibition, StringComparison.Ordinal)
            || clause.StartsWith("one other man taking the other's part", StringComparison.OrdinalIgnoreCase);

    private static string DescribeAgents(IReadOnlyCollection<string> agentIds)
        => agentIds.Count == 0 ? "no role" : string.Join(", ", agentIds.Select(agentId => $"'{agentId}'"));

    /// <summary>The beat a contradiction happened in, as its journaled identity: index, storylet and step id.</summary>
    private static string BeatOf(StepPlan plan)
        => $"{plan.StepIndex} ('{plan.StoryletId}', step '{plan.StepId}')";

    /// <summary>
    /// The clause terms the prose actually matched, in clause order. It is the same whole-word rule the deterministic
    /// must-not check applies, so the deviation names the words the operator can find in the prose rather than the whole
    /// clause repeated.
    /// </summary>
    private static string MatchedWordsFor(string clause, string evidenceSpan)
    {
        var matched = new List<string>();
        foreach (var word in DeterministicVerifier.ContentWords(clause))
        {
            if (DeterministicVerifier.ContainsWord(evidenceSpan, word))
            {
                matched.Add(word);
            }
        }

        return matched.Count == 0 ? clause : string.Join(", ", matched);
    }

    private static FactType RequireFactType(IReadOnlyList<FactTypeEntry> factTypes, ExtractedFact fact)
    {
        foreach (var entry in factTypes)
        {
            if (!string.Equals(entry.Id, fact.FactTypeId, StringComparison.Ordinal))
            {
                continue;
            }

            // D-565 (2026-12-25, session f476c460): the load-bearing-only rule is for PROSE/extracted facts. The engine's
            // own folded facts are committed through this reconciler too, and two of them are Texture by design:
            // `time-jump` (D-302/TimeJump.Fold) and `advance-refused` (D-299/Rebuff.Fold). Rejecting the engine's own
            // Texture facts made every beat with a time jump or an engine refusal fail DRAMA-CFG-001/002 ("next beat
            // cannot run"). Engine-provenance facts are trusted plan facts, not prose claims, so they resolve here.
            if (entry.Payload.Category != FactCategory.LoadBearing
                && !string.Equals(fact.Provenance, FactProvenance.Engine, StringComparison.Ordinal))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='FactType', EntryId='{fact.FactTypeId}' field 'category': the synchronous extraction "
                    + "reconciles load-bearing facts only (ARCHITECTURE-V2 section 14; texture extraction is S3).");
            }

            // A payload that reaches the reconciler without a classification would otherwise be treated as Observable
            // (the enum's zero value) and could reject a step, so the missing field is a configuration error by name.
            if (entry.Payload.Observability is null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='FactType', EntryId='{fact.FactTypeId}' field 'observability': required - declare whether the "
                    + "type names an event prose can show (Observable) or a reading of a scene (Interpretive) "
                    + "(ARCHITECTURE-V2 section 14, amended 2026-11-10).");
            }

            return entry.Payload;
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-001",
            $"Kind='FactType', EntryId='{fact.FactTypeId}': the extracted fact type is not in the pinned catalog.");
    }

    private static ResolvedCheck? FindCheck(StepPlan plan, string checkId)
    {
        foreach (var check in plan.Checks)
        {
            if (string.Equals(check.CheckId, checkId, StringComparison.Ordinal))
            {
                return check;
            }
        }

        return null;
    }
}
