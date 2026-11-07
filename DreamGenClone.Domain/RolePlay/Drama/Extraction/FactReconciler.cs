using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Verification;

namespace DreamGenClone.Domain.RolePlay.Drama.Extraction;

/// <summary>
/// B-170 DATA-MODEL 13 <c>DramaProseDeviation</c>: a prose-originated load-bearing fact whose class is configured
/// <c>AcceptWithDeviation</c>. It is journaled and the step continues (ARCHITECTURE-V2 section 14).
/// </summary>
public sealed record ProseDeviation(
    string AgentId,
    VerificationClass Class,
    VerifierAction Policy,
    string Evidence);

/// <summary>The inputs of one reconciliation (ARCHITECTURE-V2 section 14, T-S2-38).</summary>
public sealed record ReconciliationRequest(
    StepPlan Plan,
    IReadOnlyList<ExtractedFact> Facts,
    IReadOnlyList<FactTypeEntry> FactTypes,
    VerificationRecord Verification,
    VerifierPolicy Policy);

/// <summary>
/// B-170 ARCHITECTURE-V2 section 14: the reconciliation result. <see cref="Accepted"/> facts commit;
/// <see cref="Rejected"/> facts do not; <see cref="Violations"/> are step-blocking unless the repair loop's policy
/// already accepted the step; <see cref="Deviations"/> are the journaled <c>AcceptWithDeviation</c> decisions.
/// </summary>
public sealed record ReconciliationResult(
    IReadOnlyList<ExtractedFact> Accepted,
    IReadOnlyList<ExtractedFact> Rejected,
    IReadOnlyList<VerificationViolation> Violations,
    IReadOnlyList<ProseDeviation> Deviations);

/// <summary>
/// B-170 T-S2-38 / ARCHITECTURE-V2 section 14: the fact reconciler. It matches extracted facts to the <c>StepPlan</c>:
/// <list type="bullet">
/// <item>A planned outcome (a <see cref="ResolvedCheck"/>) that the extraction does not confirm is a violation of the
/// check's own class, so crossing, disclosure, and perception keep their <c>RejectStep</c> recommendation.</item>
/// <item>A prose-originated load-bearing fact follows the <c>VerifierPolicy</c> of its outcome class: <c>RejectStep</c>
/// rejects the fact with a violation, <c>AcceptWithDeviation</c> accepts it and journals a
/// <see cref="ProseDeviation"/>.</item>
/// <item>A contradiction between extraction and the verifier — the extraction confirms a planned outcome while the
/// verifier reported that the position did not render the beat's must-include clause — is <c>DRAMA-EXT-001</c>
/// (a step failure, ARCHITECTURE-V2 section 7 stage 9).</item>
/// </list>
/// Pure: no I/O, no clock, no model, no randomness.
/// </summary>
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
        var confirmed = new SortedSet<string>(StringComparer.Ordinal);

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

            if (factType.OutcomeClass is null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='FactType', EntryId='{fact.FactTypeId}' field 'outcomeClass': a load-bearing fact type "
                    + "requires an outcome class (DATA-MODEL 3.2).");
            }

            var factClass = VerificationClasses.FromOutcomeClass(factType.OutcomeClass.Value);
            var action = VerificationClasses.ActionFor(request.Policy, factClass);
            var evidence = VerificationKinds.Evidence(
                VerificationKinds.ProseLoadBearing,
                $"the prose originated the load-bearing {VerificationClasses.Name(factClass)} fact "
                + $"'{fact.FactTypeId}' that the plan did not decide (evidence: \"{fact.EvidenceSpan}\").");

            if (action == VerifierAction.RejectStep)
            {
                rejected.Add(fact);
                violations.Add(new VerificationViolation(fact.AgentId, factClass, evidence));
                continue;
            }

            accepted.Add(fact);
            deviations.Add(new ProseDeviation(fact.AgentId, factClass, action, evidence));
        }

        foreach (var check in request.Plan.Checks)
        {
            if (confirmed.Contains(check.CheckId))
            {
                continue;
            }

            var checkClass = VerificationClasses.FromOutcomeClass(check.Class);
            violations.Add(new VerificationViolation(
                check.SubjectAgentId,
                checkClass,
                VerificationKinds.Evidence(
                    VerificationKinds.OutcomeUnconfirmed,
                    $"the plan decided '{check.CheckId}={check.OutcomeId}' ({VerificationClasses.Name(checkClass)}) "
                    + "but the extraction did not confirm it in the rendered step.")));
        }

        EnsureNoContradiction(request, confirmed);

        return new ReconciliationResult(accepted, rejected, violations, deviations);
    }

    /// <summary>
    /// ARCHITECTURE-V2 section 14: extraction and the verifier must agree that a planned outcome happened. A violation of
    /// the check's class whose evidence kind is <see cref="VerificationKinds.MustIncludeMissing"/> says the position did
    /// not render the beat, so an extraction that confirms the same beat contradicts it (<c>DRAMA-EXT-001</c>).
    /// </summary>
    private static void EnsureNoContradiction(ReconciliationRequest request, SortedSet<string> confirmed)
    {
        foreach (var check in request.Plan.Checks)
        {
            if (!confirmed.Contains(check.CheckId))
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
