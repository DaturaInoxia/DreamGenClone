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
/// ARCHITECTURE-V2 section 14: a prose-originated fact the reconciler refused because it CONTRADICTS the plan.
/// <see cref="Violation"/> is what the step journals and what the repair loop applies the class policy to;
/// <see cref="Fact"/> is the prose the reader saw, and <see cref="CheckId"/> / <see cref="RefusedOutcomeId"/> or
/// <see cref="MustNotClause"/> is what the plan decided instead. Those last three fields are what turn a contradiction
/// into a REPAIR instruction: the scene is re-rendered with "the scene showed this, the plan decided that", instead of
/// the step failing on the first contradiction (the live DRAMA-EXT-001 step 5 of session 456bbd83).
/// </summary>
public sealed record ProseContradiction(
    VerificationViolation Violation,
    ExtractedFact Fact,
    string? CheckId,
    string? RefusedOutcomeId,
    string? MustNotClause);

/// <summary>
/// The deviations a step may COMMIT instead of failing (iteration 11, stage 2 of the refused-outcome policy). When the plan
/// refused a branch and the prose showed that outcome anyway, the plan is the authority on what happened: after the
/// repair budget is spent, the step commits the plan's branch and journals the deviation, so a story where "she does not
/// say it" was written as said anyway does not end the night. The prose facts stay REJECTED (the committed state keeps the
/// plan's decision); the deviation carries the code <see cref="RefusedOutcomeCommittedCode"/>, the refused fact and the
/// prose fragment, and the Director panel reads it from the prose-deviation event.
/// <para>
/// SCOPE: only <c>the prose showed the outcome the plan refused</c> - <see cref="IsRefusedOutcomeShown"/>. Every other
/// contradiction keeps the old behaviour (repair, then reject): the pair rule (a fact for a pair the beat did not stage)
/// means the prose is about a different pair and the plan cannot absorb it; <c>mustNotPresent</c> on a LANDED branch
/// means the prose showed something the branch explicitly forbids, which is incoherence rather than a decision the plan
/// can overrule; a relocation/contract contradiction and a missing must-include are prose that failed to render the
/// decision, not prose that decided otherwise.
/// </para>
/// </summary>
public static class ProseDeviations
{
    /// <summary>The journal code a committed refused-outcome deviation carries.</summary>
    public const string RefusedOutcomeCommittedCode = "DRAMA-EXT-010";

    /// <summary>True for the one contradiction the plan can absorb: a refused branch whose outcome the prose showed.</summary>
    public static bool IsRefusedOutcomeShown(ProseContradiction contradiction)
    {
        ArgumentNullException.ThrowIfNull(contradiction);
        return contradiction.CheckId is not null
            && contradiction.RefusedOutcomeId is not null
            && contradiction.MustNotClause is null;
    }

    /// <summary>
    /// The contradictions this pass may commit a deviation for: every rejecting violation must be one of them, so a pass
    /// that also carries an unabsorbable contradiction keeps failing. Returns empty when the pass is not eligible.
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
                ReferenceEquals(contradiction.Violation, violation) && IsRefusedOutcomeShown(contradiction));
            if (match is null)
            {
                return [];
            }

            covered.Add(match);
        }

        return covered;
    }

    /// <summary>The evidence the deviation is journaled with: the code, the refused decision, and the prose fragment.</summary>
    public static string Evidence(ProseContradiction contradiction)
    {
        ArgumentNullException.ThrowIfNull(contradiction);
        return $"{RefusedOutcomeCommittedCode} proseDeviationCommitted: the plan refused check "
            + $"'{contradiction.CheckId}' (branch '{contradiction.RefusedOutcomeId}') and the prose showed "
            + $"'{contradiction.Fact.FactTypeId}' - \"{contradiction.Fact.EvidenceSpan.Trim()}\". The step committed the "
            + "plan's decision; the prose fact was not committed.";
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
public sealed record ReconciliationRequest(
    StepPlan Plan,
    IReadOnlyList<ExtractedFact> Facts,
    IReadOnlyList<FactTypeEntry> FactTypes,
    VerificationRecord Verification,
    VerifierPolicy Policy,
    ExtractionUnusable? UnusableExtraction = null,
    IReadOnlyList<PlannedFactPair>? PlannedFacts = null);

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
                    MustNotClause: null));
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
                    MustNotClause: null));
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
                        + $"'{mustNotClause}': every content word of the clause appears in the fact's evidence "
                        + $"(evidence: \"{fact.EvidenceSpan}\")."));
                rejected.Add(fact);
                violations.Add(violation);
                contradictions.Add(new ProseContradiction(
                    violation,
                    fact,
                    CheckId: null,
                    RefusedOutcomeId: null,
                    MustNotClause: mustNotClause));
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
            var words = DeterministicVerifier.ContentWords(clause);
            if (words.Count == 0)
            {
                continue;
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

    private static string DescribeAgents(IReadOnlyCollection<string> agentIds)
        => agentIds.Count == 0 ? "no role" : string.Join(", ", agentIds.Select(agentId => $"'{agentId}'"));

    private static FactType RequireFactType(IReadOnlyList<FactTypeEntry> factTypes, ExtractedFact fact)
    {
        foreach (var entry in factTypes)
        {
            if (!string.Equals(entry.Id, fact.FactTypeId, StringComparison.Ordinal))
            {
                continue;
            }

            if (entry.Payload.Category != FactCategory.LoadBearing)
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
