using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Verification;

namespace DreamGenClone.Tests.RolePlay.Drama.Extraction;

/// <summary>
/// T-S2-38: the fact reconciler — a planned outcome extraction does not confirm, a prose-originated load-bearing fact
/// under each policy, and the extraction-versus-verifier contradiction (<c>DRAMA-EXT-001</c>).
/// </summary>
public sealed class FactReconcilerTests
{
    [Fact]
    public void PlannedOutcomeUnconfirmed_IsAViolationOfTheCheckClass()
    {
        var plan = Plan(DramaVerifyFixtures.Check());

        var result = FactReconciler.Reconcile(new ReconciliationRequest(
            plan,
            [],
            [DramaVerifyFixtures.FactType("fact.crossing", OutcomeClass.Crossing)],
            DramaVerifyFixtures.Verified(),
            DramaVerifyFixtures.Policy()));

        var violation = Assert.Single(result.Violations);
        Assert.Equal("becky", violation.AgentId);
        Assert.Equal(VerificationClass.Crossing, violation.Class);
        Assert.StartsWith("outcomeUnconfirmed: ", violation.Evidence, StringComparison.Ordinal);
        Assert.Contains("kiss", violation.Evidence, StringComparison.Ordinal);
        Assert.Empty(result.Accepted);
    }

    [Fact]
    public void PlannedOutcomeConfirmed_IsAccepted()
    {
        var plan = Plan(DramaVerifyFixtures.Check());

        var result = FactReconciler.Reconcile(new ReconciliationRequest(
            plan,
            [DramaVerifyFixtures.Fact("becky", "fact.crossing", plannedCheckId: "kiss")],
            [DramaVerifyFixtures.FactType("fact.crossing", OutcomeClass.Crossing)],
            DramaVerifyFixtures.Verified(),
            DramaVerifyFixtures.Policy()));

        Assert.Empty(result.Violations);
        Assert.Empty(result.Rejected);
        Assert.Single(result.Accepted);
    }

    [Fact]
    public void ProseOriginatedLoadBearingFact_RejectStepPolicy_IsAViolation()
    {
        var result = FactReconciler.Reconcile(new ReconciliationRequest(
            Plan(),
            [DramaVerifyFixtures.Fact("becky", "fact.perception")],
            [DramaVerifyFixtures.FactType("fact.perception", OutcomeClass.Perception)],
            DramaVerifyFixtures.Verified(),
            DramaVerifyFixtures.Policy(perception: VerifierAction.RejectStep)));

        var violation = Assert.Single(result.Violations);
        Assert.Equal(VerificationClass.Perception, violation.Class);
        Assert.StartsWith("proseLoadBearing: ", violation.Evidence, StringComparison.Ordinal);
        var rejected = Assert.Single(result.Rejected);
        Assert.Equal("fact.perception", rejected.FactTypeId);
        Assert.Empty(result.Accepted);
        Assert.Empty(result.Deviations);
    }

    [Fact]
    public void ProseOriginatedLoadBearingFact_AcceptWithDeviation_IsAcceptedAndJournaled()
    {
        var result = FactReconciler.Reconcile(new ReconciliationRequest(
            Plan(),
            [DramaVerifyFixtures.Fact("becky", "fact.perception")],
            [DramaVerifyFixtures.FactType("fact.perception", OutcomeClass.Perception)],
            DramaVerifyFixtures.Verified(),
            DramaVerifyFixtures.Policy(perception: VerifierAction.AcceptWithDeviation)));

        Assert.Empty(result.Violations);
        Assert.Empty(result.Rejected);
        Assert.Single(result.Accepted);
        var deviation = Assert.Single(result.Deviations);
        Assert.Equal("becky", deviation.AgentId);
        Assert.Equal(VerificationClass.Perception, deviation.Class);
        Assert.Equal(VerifierAction.AcceptWithDeviation, deviation.Policy);
        Assert.StartsWith("proseLoadBearing: ", deviation.Evidence, StringComparison.Ordinal);
    }

    [Fact]
    public void ExtractionConfirmingABeatTheVerifierSaysWasNotRendered_ThrowsDramaExt001()
    {
        var plan = Plan(DramaVerifyFixtures.Check());
        var verification = DramaVerifyFixtures.Verified(DramaVerifyFixtures.Violation(
            "becky",
            VerificationClass.Crossing,
            VerificationKinds.MustIncludeMissing,
            "her hand never reaches the felt"));

        var ex = Assert.Throws<DramaConfigurationException>(() => FactReconciler.Reconcile(
            new ReconciliationRequest(
                plan,
                [DramaVerifyFixtures.Fact("becky", "fact.crossing", plannedCheckId: "kiss")],
                [DramaVerifyFixtures.FactType("fact.crossing", OutcomeClass.Crossing)],
                verification,
                DramaVerifyFixtures.Policy())));

        Assert.Equal("DRAMA-EXT-001", ex.Code);
        Assert.Contains("kiss", ex.Message, StringComparison.Ordinal);
        Assert.Contains("her hand never reaches the felt", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void VerifierViolationOfAnotherClass_IsNotAContradiction()
    {
        var plan = Plan(DramaVerifyFixtures.Check());
        var verification = DramaVerifyFixtures.Verified(DramaVerifyFixtures.Violation(
            "becky",
            VerificationClass.Leak,
            VerificationKinds.CovertInPublic,
            "the touch appears in public"));

        var result = FactReconciler.Reconcile(new ReconciliationRequest(
            plan,
            [DramaVerifyFixtures.Fact("becky", "fact.crossing", plannedCheckId: "kiss")],
            [DramaVerifyFixtures.FactType("fact.crossing", OutcomeClass.Crossing)],
            verification,
            DramaVerifyFixtures.Policy()));

        Assert.Empty(result.Violations);
        Assert.Single(result.Accepted);
    }

    [Fact]
    public void ExtractionClaimingAnUnknownPlannedCheck_IsRejectedWithAViolation()
    {
        var result = FactReconciler.Reconcile(new ReconciliationRequest(
            Plan(DramaVerifyFixtures.Check()),
            [DramaVerifyFixtures.Fact("becky", "fact.crossing", plannedCheckId: "ghost")],
            [DramaVerifyFixtures.FactType("fact.crossing", OutcomeClass.Crossing)],
            DramaVerifyFixtures.Verified(),
            DramaVerifyFixtures.Policy()));

        Assert.Contains(
            result.Violations,
            violation => violation.Evidence.StartsWith(
                VerificationKinds.UnknownPlannedOutcome + ": ",
                StringComparison.Ordinal));
        Assert.Single(result.Rejected);
        Assert.Contains(
            result.Violations,
            violation => violation.Evidence.StartsWith(
                VerificationKinds.OutcomeUnconfirmed + ": ",
                StringComparison.Ordinal));
    }

    [Fact]
    public void TextureFactType_ThrowsDramaCfg002()
    {
        var ex = Assert.Throws<DramaConfigurationException>(() => FactReconciler.Reconcile(
            new ReconciliationRequest(
                Plan(),
                [DramaVerifyFixtures.Fact("becky", "fact.texture")],
                [DramaVerifyFixtures.FactType("fact.texture", null, FactCategory.Texture)],
                DramaVerifyFixtures.Verified(),
                DramaVerifyFixtures.Policy())));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
    }

    [Fact]
    public void FactTypeOutsideThePinnedCatalog_ThrowsDramaCfg001()
    {
        var ex = Assert.Throws<DramaConfigurationException>(() => FactReconciler.Reconcile(
            new ReconciliationRequest(
                Plan(),
                [DramaVerifyFixtures.Fact("becky", "fact.missing")],
                [],
                DramaVerifyFixtures.Verified(),
                DramaVerifyFixtures.Policy())));

        Assert.Equal("DRAMA-CFG-001", ex.Code);
    }

    private static StepPlan Plan(params ResolvedCheck[] checks)
        => DramaVerifyFixtures.Plan(checks: checks);
}
