using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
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
    /// <summary>
    /// ARCHITECTURE-V2 section 14 (amended 2026-11-10): silence is not a contradiction. A planned <c>lands</c> outcome the
    /// extraction did not confirm is a journaled deviation that names the check as withheld, never a step-blocking
    /// violation - even when the class is configured <c>RejectStep</c>.
    /// </summary>
    [Fact]
    public void PlannedLandsOutcomeUnconfirmed_IsAWithheldDeviation_NotAViolation()
    {
        var plan = Plan(DramaVerifyFixtures.Check());

        var result = FactReconciler.Reconcile(new ReconciliationRequest(
            plan,
            [],
            [DramaVerifyFixtures.FactType("fact.crossing", OutcomeClass.Crossing)],
            DramaVerifyFixtures.Verified(),
            DramaVerifyFixtures.Policy(crossing: VerifierAction.RejectStep)));

        // Nothing blocks the step: the miss is a deviation.
        Assert.Empty(result.Violations);
        Assert.Empty(result.Rejected);

        // The check is named in the withheld set the committer receives, so the branch's effects do not move state.
        var checkId = Assert.Single(result.UnconfirmedCheckIds);
        Assert.Equal("kiss", checkId);

        var deviation = Assert.Single(result.Deviations);
        Assert.Equal("becky", deviation.AgentId);
        Assert.Equal(VerificationClass.Crossing, deviation.Class);
        Assert.Equal(VerifierAction.AcceptWithDeviation, deviation.Policy);
        Assert.StartsWith("unconfirmedWithheld: ", deviation.Evidence, StringComparison.Ordinal);
        Assert.Contains("kiss", deviation.Evidence, StringComparison.Ordinal);
        Assert.Contains("WITHHELD", deviation.Evidence, StringComparison.Ordinal);
        Assert.Contains("Silence is not a contradiction", deviation.Evidence, StringComparison.Ordinal);
        Assert.Contains("RejectStep", deviation.Evidence, StringComparison.Ordinal);
    }

    /// <summary>
    /// The same miss when the extraction answer itself was unreadable after its one repair: the deviation's evidence kind
    /// is <c>extractionUnusable</c> (so the operator can tell it from ordinary silence) and the answer's code and reason
    /// are quoted. It is still a deviation, not a rejection, and the check is still withheld.
    /// </summary>
    [Fact]
    public void PlannedLandsOutcomeUnconfirmed_ByAnUnreadableExtraction_IsAnExtractionUnusableDeviation()
    {
        var plan = Plan(DramaVerifyFixtures.Check());
        var unusable = new ExtractionUnusable(
            "DRAMA-EXT-003",
            "the DramaExtraction answer stayed unusable after one repair: the extraction response is not a JSON object.");

        var result = FactReconciler.Reconcile(new ReconciliationRequest(
            plan,
            [],
            [DramaVerifyFixtures.FactType("fact.crossing", OutcomeClass.Crossing)],
            DramaVerifyFixtures.Verified(),
            DramaVerifyFixtures.Policy(crossing: VerifierAction.RejectStep),
            unusable));

        Assert.Empty(result.Violations);
        var checkId = Assert.Single(result.UnconfirmedCheckIds);
        Assert.Equal("kiss", checkId);
        var deviation = Assert.Single(result.Deviations);
        Assert.StartsWith("extractionUnusable: ", deviation.Evidence, StringComparison.Ordinal);
        Assert.Contains("DRAMA-EXT-003", deviation.Evidence, StringComparison.Ordinal);
        Assert.Contains("unusable after its one repair", deviation.Evidence, StringComparison.Ordinal);
        Assert.Contains("WITHHELD", deviation.Evidence, StringComparison.Ordinal);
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

    /// <summary>
    /// ARCHITECTURE-V2 section 14 (amended 2026-11-10): a plan-less fact that contradicts no decided branch and no must-not
    /// clause is an ADDITION. The class's RejectStep policy no longer ends the step: the fact is accepted, journaled as a
    /// visible deviation, and its effects apply.
    /// </summary>
    [Fact]
    public void ProseOriginatedLoadBearingFact_WithNoDecidedCheck_IsAnAddition()
    {
        var result = FactReconciler.Reconcile(new ReconciliationRequest(
            Plan(),
            [DramaVerifyFixtures.Fact("becky", "fact.perception")],
            [DramaVerifyFixtures.FactType("fact.perception", OutcomeClass.Perception)],
            DramaVerifyFixtures.Verified(),
            DramaVerifyFixtures.Policy(perception: VerifierAction.RejectStep)));

        Assert.Empty(result.Violations);
        Assert.Empty(result.Rejected);
        Assert.Single(result.Accepted);
        Assert.Empty(result.WithheldProseFacts);
        var deviation = Assert.Single(result.Deviations);
        Assert.Equal("becky", deviation.AgentId);
        Assert.Equal(VerificationClass.Perception, deviation.Class);
        Assert.Equal(VerifierAction.AcceptWithDeviation, deviation.Policy);
        Assert.StartsWith("proseAddition: ", deviation.Evidence, StringComparison.Ordinal);
        Assert.Contains("ADDITION", deviation.Evidence, StringComparison.Ordinal);
        Assert.Contains("APPLY", deviation.Evidence, StringComparison.Ordinal);
        Assert.Contains("RejectStep", deviation.Evidence, StringComparison.Ordinal);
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
        Assert.StartsWith("proseAddition: ", deviation.Evidence, StringComparison.Ordinal);
    }

    /// <summary>
    /// The live failure (session adfcc9a2 step 3, <c>DRAMA-EXT-001</c>): the prose originated <c>husband-attentive</c>, a
    /// Perception type the plan did not decide, and the class policy rejects. Attentiveness is a reading of a scene, not
    /// an event, so ARCHITECTURE-V2 section 14 (amended 2026-11-10) makes an Interpretive type a journaled deviation with
    /// its effects withheld - never a step-blocking violation.
    /// </summary>
    [Fact]
    public void ProseOriginatedInterpretiveFact_RejectStepPolicy_IsADeviationWithWithheldEffects()
    {
        var result = FactReconciler.Reconcile(new ReconciliationRequest(
            Plan(),
            [DramaVerifyFixtures.Fact("becky", "husband-attentive")],
            [DramaVerifyFixtures.FactType(
                "husband-attentive",
                OutcomeClass.Perception,
                observability: FactObservability.Interpretive)],
            DramaVerifyFixtures.Verified(),
            DramaVerifyFixtures.Policy(perception: VerifierAction.RejectStep)));

        // No step-blocking violation: the class policy would have rejected, and the type's observability overrides it.
        Assert.Empty(result.Violations);

        // The claim is accepted and recorded, and separately named as withheld so the committer applies nothing from it.
        Assert.Single(result.Accepted);
        var withheld = Assert.Single(result.WithheldProseFacts);
        Assert.Equal("husband-attentive", withheld.FactTypeId);

        var deviation = Assert.Single(result.Deviations);
        Assert.Equal("becky", deviation.AgentId);
        Assert.Equal(VerificationClass.Perception, deviation.Class);
        Assert.Equal(VerifierAction.AcceptWithDeviation, deviation.Policy);
        Assert.StartsWith("interpretiveWithheld: ", deviation.Evidence, StringComparison.Ordinal);
        Assert.Contains("Interpretive", deviation.Evidence, StringComparison.Ordinal);
        Assert.Contains("WITHHELD", deviation.Evidence, StringComparison.Ordinal);
        Assert.Contains("RejectStep", deviation.Evidence, StringComparison.Ordinal);
    }

    /// <summary>
    /// ARCHITECTURE-V2 section 14 (amended 2026-11-10) clause (a), the genuine contradiction: the plan decided a Crossing
    /// check for Becky and the branch REFUSED it (the contract records <c>Lands == false</c>), and the prose shows Becky
    /// crossing the line. The fact names two roles (<c>a=becky, b=dean</c>) while the check bound one (Becky); the
    /// intersection is what makes it a contradiction. The confirming fact is supplied so the only violation under test
    /// is the contradiction, not an unconfirmed outcome.
    /// </summary>
    [Fact]
    public void ProseOriginatedObservableFact_ContradictingTheRefusedBranch_StillRejects()
    {
        var plan = RefusedCrossingPlan();

        var result = FactReconciler.Reconcile(new ReconciliationRequest(
            plan,
            [
                DramaVerifyFixtures.Fact("becky", "fact.crossing", plannedCheckId: "kiss"),
                DramaVerifyFixtures.Fact("becky", "fact.crossing"),
            ],
            [DramaVerifyFixtures.FactType("fact.crossing", OutcomeClass.Crossing)],
            DramaVerifyFixtures.Verified(),
            DramaVerifyFixtures.Policy(crossing: VerifierAction.RejectStep)));

        var violation = Assert.Single(result.Violations);
        Assert.Equal(VerificationClass.Crossing, violation.Class);
        Assert.StartsWith("proseContradiction: ", violation.Evidence, StringComparison.Ordinal);
        Assert.Contains("falls-flat", violation.Evidence, StringComparison.Ordinal);
        Assert.Contains("'becky'", violation.Evidence, StringComparison.Ordinal);
        var rejected = Assert.Single(result.Rejected);
        Assert.Equal("fact.crossing", rejected.FactTypeId);
        Assert.Single(result.Accepted);

        // SESSION SURVIVAL: the contradiction is journaled as a named deviation at the reconciler; the commit boundary
        // is what decides whether it fails or commits (the commit-with-deviation rule covers it).
        var deviation = Assert.Single(result.Deviations);
        Assert.StartsWith("DRAMA-EXT-010 proseDeviationCommitted: ", deviation.Evidence, StringComparison.Ordinal);
    }

    /// <summary>
    /// The mirror of the contradiction: the same refused check, but the added fact names only roles the check never bound
    /// (<c>a=dean, b=ken</c>), so it is an addition and commits.
    /// </summary>
    [Fact]
    public void RefusedCheck_ProseShowsTheOutcomeForAnotherRole_IsAnAddition()
    {
        var plan = RefusedCrossingPlan();

        var result = FactReconciler.Reconcile(new ReconciliationRequest(
            plan,
            [
                DramaVerifyFixtures.Fact("becky", "fact.crossing", plannedCheckId: "kiss"),
                DramaVerifyFixtures.Fact(
                    "dean",
                    "fact.crossing",
                    args: new SortedDictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["a"] = "dean",
                        ["b"] = "ken",
                    }),
            ],
            [DramaVerifyFixtures.FactType("fact.crossing", OutcomeClass.Crossing)],
            DramaVerifyFixtures.Verified(),
            DramaVerifyFixtures.Policy(crossing: VerifierAction.RejectStep)));

        Assert.Empty(result.Violations);
        Assert.Empty(result.Rejected);
        Assert.Equal(2, result.Accepted.Count);
        var deviation = Assert.Single(result.Deviations);
        Assert.Equal("dean", deviation.AgentId);
        Assert.StartsWith("proseAddition: ", deviation.Evidence, StringComparison.Ordinal);
    }

    /// <summary>
    /// ARCHITECTURE-V2 section 14 (amended 2026-11-10) clause (b): a prose fact that carries every content word of the
    /// beat's must-not clause is a contradiction and stays step-blocking. The lexical match is the deterministic
    /// verifier's own (<c>ContentWords</c> + whole-word <c>ContainsWord</c>), reported as the same
    /// <c>Commitment</c> / <c>mustNotPresent</c> violation the verifier writes for that clause.
    /// </summary>
    [Fact]
    public void AddedFact_ViolatingTheBeatsMustNotClause_IsAContradiction()
    {
        var plan = DramaVerifyFixtures.Plan(
            positions:
            [
                DramaVerifyFixtures.Position(
                    "becky",
                    DramaVerifyFixtures.Contract("becky", mustNot: ["a confession about the ring"])),
            ]);

        var result = FactReconciler.Reconcile(new ReconciliationRequest(
            plan,
            [
                DramaVerifyFixtures.Fact(
                    "becky",
                    "fact.perception",
                    evidence: "she makes a confession about the ring"),
            ],
            [DramaVerifyFixtures.FactType("fact.perception", OutcomeClass.Perception)],
            DramaVerifyFixtures.Verified(),
            DramaVerifyFixtures.Policy(perception: VerifierAction.AcceptWithDeviation)));

        var violation = Assert.Single(result.Violations);
        Assert.Equal(VerificationClass.Commitment, violation.Class);
        Assert.StartsWith("mustNotPresent: ", violation.Evidence, StringComparison.Ordinal);
        Assert.Contains("confession about the ring", violation.Evidence, StringComparison.Ordinal);
        Assert.Single(result.Rejected);
        Assert.Empty(result.Accepted);

        // SESSION SURVIVAL: the contradiction is journaled as a NAMED deviation at the reconciler, so the class is
        // visible even though the seeded policy accepts Commitment (the real pack's policy) and the step commits.
        var deviation = Assert.Single(result.Deviations);
        Assert.StartsWith("DRAMA-VER-002 mustNotDeviatedCommitted: ", deviation.Evidence, StringComparison.Ordinal);
        Assert.Contains("a confession about the ring", deviation.Evidence, StringComparison.Ordinal);
    }

    /// <summary>
    /// D-315 (2026-12-11, session 6b17084d step 14): a must-not clause can name a FACT FAMILY rather than a phrase. The
    /// watcher contract says "a discovery of the affair"; the extracted `discovered` fact's evidence is the sighting
    /// ("stopped cold at the open side of the pergola"), so the lexical matcher missed it and the discovery committed over
    /// the clause. The fact type realizes the clause's subject, so the same `mustNotPresent` violation is written.
    /// </summary>
    [Fact]
    public void AProseDiscoveredFact_ViolatesTheWatchersMustNot_EvenWhenTheEvidenceIsOnlyTheSighting()
    {
        var plan = DramaVerifyFixtures.Plan(
            positions:
            [
                DramaVerifyFixtures.Position(
                    "becky",
                    DramaVerifyFixtures.Contract("becky", mustNot: ["a discovery of the affair"])),
            ]);

        var result = FactReconciler.Reconcile(new ReconciliationRequest(
            plan,
            [
                DramaVerifyFixtures.Fact(
                    "ken",
                    "discovered",
                    args: new SortedDictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["a"] = "ken",
                        ["b"] = "becky",
                        ["what"] = "him inside her",
                    },
                    evidence: "stopped cold at the open side of the pergola"),
            ],
            [DramaVerifyFixtures.FactType("discovered", OutcomeClass.Perception)],
            DramaVerifyFixtures.Verified(),
            DramaVerifyFixtures.Policy(perception: VerifierAction.AcceptWithDeviation)));

        var violation = Assert.Single(result.Violations);
        Assert.Equal(VerificationClass.Commitment, violation.Class);
        Assert.StartsWith("mustNotPresent: ", violation.Evidence, StringComparison.Ordinal);
        Assert.Contains("a discovery of the affair", violation.Evidence, StringComparison.Ordinal);
        Assert.Single(result.Rejected);
        Assert.Empty(result.Accepted);
        Assert.Single(result.Deviations);
    }

    [Theory]
    [InlineData(ContractBuilder.OtherManBindingProhibition)]
    [InlineData("one other man taking the other's part (an act, line or touch staged for one suitor given to the other, or the two other men treated as one man)")]
    public void TwoManSuitorSeparationProhibition_DoesNotTriggerMustNotPresent_ForBoundPairForbiddenTouch(
        string prohibition)
    {
        var plan = DramaVerifyFixtures.Plan(
            positions:
            [
                DramaVerifyFixtures.Position(
                    "becky",
                    DramaVerifyFixtures.Contract("becky", mustNot: [prohibition])),
            ]);

        var result = FactReconciler.Reconcile(new ReconciliationRequest(
            plan,
            [
                DramaVerifyFixtures.Fact(
                    "becky",
                    "forbidden-touch",
                    args: new SortedDictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["a"] = "becky",
                        ["b"] = "dean",
                    },
                    evidence: "his palm settled on her hip as she leaned in"),
            ],
            [DramaVerifyFixtures.FactType("forbidden-touch", OutcomeClass.Crossing)],
            DramaVerifyFixtures.Verified(),
            DramaVerifyFixtures.Policy(crossing: VerifierAction.AcceptWithDeviation)));

        Assert.DoesNotContain(
            result.Violations,
            violation => violation.Class == VerificationClass.Commitment
                || violation.Evidence.StartsWith("mustNotPresent:", StringComparison.Ordinal));
    }

    /// <summary>
    /// D-611 (session `eab04ca0` step 7): a cover clause that forbids an upper-body touch does not bind a clearly
    /// lower-body forbidden-touch fact — the clause allows the lower body, so the touch is permitted. An upper-body fact
    /// against the same clause still violates, and a general touch clause (no body region) still binds.
    /// </summary>
    [Fact]
    public void D611_UpperBodyCoverClause_DoesNotBindALowerBodyForbiddenTouch()
    {
        var clause = "The tall oak drinks sideboard hides only lap, lower-body, standing-grope: keep the cupped location to the covered lower body or arse and do not touch or cup the breast or expose an upper-body contact.";
        var plan = DramaVerifyFixtures.Plan(
            positions: [DramaVerifyFixtures.Position("becky", DramaVerifyFixtures.Contract("becky", mustNot: [clause]))]);

        ReconciliationRequest Request(string evidence) => new(
            plan,
            [DramaVerifyFixtures.Fact("becky", "forbidden-touch",
                args: new SortedDictionary<string, object>(StringComparer.Ordinal) { ["a"] = "becky", ["b"] = "dean" },
                evidence: evidence)],
            [DramaVerifyFixtures.FactType("forbidden-touch", OutcomeClass.Crossing)],
            DramaVerifyFixtures.Verified(),
            DramaVerifyFixtures.Policy(crossing: VerifierAction.AcceptWithDeviation));

        var lower = FactReconciler.Reconcile(Request("her hand settled flat on the front of Dean's trousers"));
        Assert.DoesNotContain(lower.Violations, v => v.Evidence.StartsWith("mustNotPresent:", StringComparison.Ordinal));

        var upper = FactReconciler.Reconcile(Request("his hand cupped her breast through the cloth"));
        Assert.Contains(upper.Violations, v => v.Evidence.StartsWith("mustNotPresent:", StringComparison.Ordinal));
    }

    [Fact]
    public void D611_GeneralTouchClause_StillBindsALowerBodyForbiddenTouch()
    {
        var plan = DramaVerifyFixtures.Plan(
            positions: [DramaVerifyFixtures.Position("becky", DramaVerifyFixtures.Contract("becky", mustNot: ["no one may touch anyone"]))]);

        var result = FactReconciler.Reconcile(new ReconciliationRequest(
            plan,
            [DramaVerifyFixtures.Fact("becky", "forbidden-touch",
                args: new SortedDictionary<string, object>(StringComparer.Ordinal) { ["a"] = "becky", ["b"] = "dean" },
                evidence: "his hand settled on the front of her trousers")],
            [DramaVerifyFixtures.FactType("forbidden-touch", OutcomeClass.Crossing)],
            DramaVerifyFixtures.Verified(),
            DramaVerifyFixtures.Policy(crossing: VerifierAction.AcceptWithDeviation)));

        Assert.Contains(result.Violations, v => v.Evidence.StartsWith("mustNotPresent:", StringComparison.Ordinal));
    }

    /// <summary>
    /// An addition for roles the plan never bound: no role binding names the fact's agent or its args, so no decided check
    /// can bind it and the fact commits even though its class is configured <c>RejectStep</c>.
    /// </summary>
    [Fact]
    public void ProseAddition_ForRolesThePlanNeverBound_Commits()
    {
        var plan = RefusedCrossingPlan();

        var result = FactReconciler.Reconcile(new ReconciliationRequest(
            plan,
            [
                DramaVerifyFixtures.Fact("becky", "fact.crossing", plannedCheckId: "kiss"),
                DramaVerifyFixtures.Fact(
                    "stranger",
                    "fact.crossing",
                    args: new SortedDictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["a"] = "stranger",
                        ["b"] = "passer-by",
                    },
                    evidence: "a stranger crosses the room"),
            ],
            [DramaVerifyFixtures.FactType("fact.crossing", OutcomeClass.Crossing)],
            DramaVerifyFixtures.Verified(),
            DramaVerifyFixtures.Policy(crossing: VerifierAction.RejectStep)));

        Assert.Empty(result.Violations);
        Assert.Empty(result.Rejected);
        Assert.Equal(2, result.Accepted.Count);
        var deviation = Assert.Single(result.Deviations);
        Assert.Equal("stranger", deviation.AgentId);
        Assert.StartsWith("proseAddition: ", deviation.Evidence, StringComparison.Ordinal);
    }

    /// <summary>
    /// A pinned fact type that reaches the reconciler without an observability cannot be classified by the enum's zero
    /// value, so the missing field is a configuration error that names the entry and the field.
    /// </summary>
    [Fact]
    public void FactTypeWithoutObservability_ThrowsDramaCfg002NamingTheField()
    {
        var entry = new FactTypeEntry(
            "husband-attentive",
            new FactType(
                FactCategory.LoadBearing,
                null,
                OutcomeClass.Perception,
                [new FactArg("a", FactArgType.Agent, true), new FactArg("b", FactArgType.Agent, true)],
                [],
                [],
                false,
                "The husband gives the wife focused attention."));

        var ex = Assert.Throws<DramaConfigurationException>(() => FactReconciler.Reconcile(
            new ReconciliationRequest(
                Plan(),
                [DramaVerifyFixtures.Fact("becky", "husband-attentive")],
                [entry],
                DramaVerifyFixtures.Verified(),
                DramaVerifyFixtures.Policy())));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("husband-attentive", ex.Message, StringComparison.Ordinal);
        Assert.Contains("'observability'", ex.Message, StringComparison.Ordinal);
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
    public void ExtractionConfirmingABeat_WithAMissedInjectedCommitmentClause_DoesNotThrow()
    {
        const string clause =
            "The appointment is still coming: Dean promised Becky - \"come to me in the back hall by the coats\". "
            + "Dean may not be able to wait; if the beat takes it early, say plainly what the standing appointment now is.";
        var plan = Plan(DramaVerifyFixtures.Check());
        var verification = DramaVerifyFixtures.Verified(DramaVerifyFixtures.Violation(
            "scene",
            VerificationClass.Crossing,
            VerificationKinds.MustIncludeMissing,
            "missed clause: " + clause + " - the prose instead: \"The small room at the end of the landing.\""));

        // D-574: the clause is an injected D-161 open-commitment reminder, not the beat's planned outcome. The missed
        // reminder does not contradict a confirmed outcome; only an authored clause does.
        var result = FactReconciler.Reconcile(new ReconciliationRequest(
            plan,
            [DramaVerifyFixtures.Fact("becky", "fact.crossing", plannedCheckId: "kiss")],
            [DramaVerifyFixtures.FactType("fact.crossing", OutcomeClass.Crossing)],
            verification,
            DramaVerifyFixtures.Policy(),
            InjectedCommitmentClauses: [clause]));

        Assert.Single(result.Accepted);
        Assert.Empty(result.Rejected);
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

        // The check the fake claim named is still unconfirmed, and that miss is now a withheld deviation rather than a
        // second step-blocking violation (ARCHITECTURE-V2 section 14, amended 2026-11-10).
        Assert.Equal("kiss", Assert.Single(result.UnconfirmedCheckIds));
        Assert.Single(result.Deviations, deviation => deviation.Evidence.StartsWith(
            VerificationKinds.UnconfirmedWithheld + ": ",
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

    /// <summary>
    /// D-565 (2026-12-25, session f476c460): the engine's own folded facts (time-jump from TimeJump.Fold/D-302,
    /// advance-refused from Rebuff.Fold/D-299) are Texture by design and still travel through this reconciler. The
    /// load-bearing-only rule is for prose/extracted facts; an engine-provenance Texture fact must resolve and be
    /// accepted, or every beat with a time jump or an engine refusal fails and the next beat cannot run.
    /// </summary>
    [Fact]
    public void EngineTextureFact_IsResolvedAndAccepted_NotRejectedAsAnExtractedFact()
    {
        var result = FactReconciler.Reconcile(
            new ReconciliationRequest(
                Plan(),
                [DramaVerifyFixtures.Fact("becky", "fact.texture", provenance: FactProvenance.Engine)],
                [DramaVerifyFixtures.FactType("fact.texture", OutcomeClass.Crossing, FactCategory.Texture)],
                DramaVerifyFixtures.Verified(),
                DramaVerifyFixtures.Policy()));

        var accepted = Assert.Single(result.Accepted.Where(fact => fact.FactTypeId == "fact.texture"));
        Assert.Equal(FactProvenance.Engine, accepted.Provenance);
        Assert.Empty(result.Violations);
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

    /// <summary>
    /// The PAIR RULE (iteration 6). A beat that writes a fact FOR a bound pair cannot have that fact read from prose
    /// about ANOTHER pair. Measured defect: session <c>iter5b-nymph-42</c> beat 21 bound the ladder's <c>other</c> role to
    /// Dean, the prose made Ken the lover, the extraction reported <c>intimacy-step(a=Ken, b=Becky)</c> as an ordinary
    /// ADDITION, and the engine still committed the rung's <c>intimacy-step(a=Becky, b=Dean, code=1e)</c>. The prose fact
    /// for the other pair is a CONTRADICTION of the pair the beat staged, so it is rejected and the step-blocking
    /// violation is a repairable contradiction.
    /// </summary>
    [Fact]
    public void ProseFactForAnotherPair_ContradictsThePairTheBeatStages()
    {
        var result = FactReconciler.Reconcile(new ReconciliationRequest(
            Plan(),
            [
                DramaVerifyFixtures.Fact(
                    "becky",
                    "fact.pair",
                    evidence: "Ken's hand closes over hers",
                    args: PairArgs("becky", "ken")),
            ],
            [DramaVerifyFixtures.FactType("fact.pair", OutcomeClass.Crossing)],
            DramaVerifyFixtures.Verified(),
            DramaVerifyFixtures.Policy(),
            PlannedFacts: [new PlannedFactPair("fact.pair", "becky", "dean")]));

        var violation = Assert.Single(result.Violations);
        Assert.Contains("another pair", violation.Evidence, StringComparison.Ordinal);
        Assert.Single(result.Rejected);
        Assert.Empty(result.Accepted);
    }

    /// <summary>The same fact for the STAGED pair is an ordinary prose fact: the rule must not reject honest prose.</summary>
    [Fact]
    public void ProseFactForTheStagedPair_IsAccepted()
    {
        var result = FactReconciler.Reconcile(new ReconciliationRequest(
            Plan(),
            [
                DramaVerifyFixtures.Fact(
                    "becky",
                    "fact.pair",
                    args: PairArgs("becky", "dean")),
            ],
            [DramaVerifyFixtures.FactType("fact.pair", OutcomeClass.Crossing)],
            DramaVerifyFixtures.Verified(),
            DramaVerifyFixtures.Policy(),
            PlannedFacts: [new PlannedFactPair("fact.pair", "becky", "dean")]));

        Assert.Empty(result.Violations);
        Assert.Single(result.Accepted);
    }

    /// <summary>The staged pair, in the other argument order, is still the same pair.</summary>
    [Fact]
    public void ProseFactForTheStagedPairInReverseOrder_IsAccepted()
    {
        var result = FactReconciler.Reconcile(new ReconciliationRequest(
            Plan(),
            [
                DramaVerifyFixtures.Fact(
                    "becky",
                    "fact.pair",
                    args: PairArgs("dean", "becky")),
            ],
            [DramaVerifyFixtures.FactType("fact.pair", OutcomeClass.Crossing)],
            DramaVerifyFixtures.Verified(),
            DramaVerifyFixtures.Policy(),
            PlannedFacts: [new PlannedFactPair("fact.pair", "becky", "dean")]));

        Assert.Empty(result.Violations);
        Assert.Single(result.Accepted);
    }

    /// <summary>A beat that stages no pair writes no pair fact: the rule is silent for every other storylet.</summary>
    [Fact]
    public void ProseFactForAnotherPair_IsAnAdditionWhenTheBeatStagesNoPair()
    {
        var result = FactReconciler.Reconcile(new ReconciliationRequest(
            Plan(),
            [
                DramaVerifyFixtures.Fact(
                    "becky",
                    "fact.pair",
                    args: PairArgs("becky", "ken")),
            ],
            [DramaVerifyFixtures.FactType("fact.pair", OutcomeClass.Crossing)],
            DramaVerifyFixtures.Verified(),
            DramaVerifyFixtures.Policy(),
            PlannedFacts: []));

        Assert.Empty(result.Violations);
    }

    /// <summary>
    /// SESSION SURVIVAL (2026-11-22): the commit-with-deviation set. Every rejecting violation must be a contradiction
    /// whose decision the plan already made - the refused outcome, a must-not claim, a reversed check-subject binding or a
    /// mis-carried confession. The planned-pair rule is the one hard shape: the prose is about a different pair, so the
    /// plan cannot absorb it, and a set that mixes it with an eligible class commits NOTHING (the mixed-set rule).
    /// </summary>
    [Fact]
    public void CommittableDeviations_CoverThePlanDecidedClasses_AndRejectThePairRule()
    {
        var fact = DramaVerifyFixtures.Fact("becky", "fact.crossing", evidence: "her lips came to his");
        var refused = new ProseContradiction(
            new VerificationViolation("becky", VerificationClass.Crossing, "proseContradiction: refused"),
            fact,
            CheckId: "kiss",
            RefusedOutcomeId: "falls-flat",
            MustNotClause: null,
            Shape: ProseContradictionShape.RefusedOutcome,
            Beat: "7 ('ladder.2b', step 'step-7')");
        var forbidden = new ProseContradiction(
            new VerificationViolation("becky", VerificationClass.Commitment, "mustNotPresent: no lips meet"),
            fact,
            CheckId: null,
            RefusedOutcomeId: null,
            MustNotClause: "no lips meet",
            Shape: ProseContradictionShape.MustNotClause,
            Beat: "7 ('ladder.2b', step 'step-7')",
            MatchedWords: "lips, meet");
        var wrongPair = new ProseContradiction(
            new VerificationViolation("becky", VerificationClass.Disclosure, "proseContradiction: pair"),
            fact,
            CheckId: null,
            RefusedOutcomeId: null,
            MustNotClause: null,
            Shape: ProseContradictionShape.PairRule,
            Beat: "7 ('ladder.2b', step 'step-7')",
            PlannedPair: "'becky', 'dean'");

        // The refused-outcome shape keeps its shipped code and evidence.
        Assert.True(ProseDeviations.IsRefusedOutcomeShown(refused));
        Assert.False(ProseDeviations.IsRefusedOutcomeShown(forbidden));
        var committable = ProseDeviations.Committable([refused], [refused.Violation]);
        Assert.Single(committable);
        var evidence = ProseDeviations.Evidence(refused);
        Assert.Contains("DRAMA-EXT-010", evidence, StringComparison.Ordinal);
        Assert.Contains("kiss", evidence, StringComparison.Ordinal);
        Assert.Contains("her lips came to his", evidence, StringComparison.Ordinal);

        // SESSION SURVIVAL: a must-not claim is now the same absorbable class, with its own named code and the clause,
        // matched words and beat named in the evidence.
        Assert.True(ProseDeviations.IsDeviable(forbidden));
        var mustNotEvidence = ProseDeviations.Evidence(forbidden);
        Assert.Contains("DRAMA-VER-002", mustNotEvidence, StringComparison.Ordinal);
        Assert.Contains("mustNotDeviatedCommitted", mustNotEvidence, StringComparison.Ordinal);
        Assert.Contains("no lips meet", mustNotEvidence, StringComparison.Ordinal);
        Assert.Contains("lips, meet", mustNotEvidence, StringComparison.Ordinal);
        Assert.Contains("ladder.2b", mustNotEvidence, StringComparison.Ordinal);

        // The planned-pair rule is the hard one, and a pass that mixes it with an eligible class keeps failing.
        Assert.True(ProseDeviations.IsHard(wrongPair));
        Assert.Null(ProseDeviations.CodeFor(ProseContradictionShape.PairRule));
        Assert.Empty(ProseDeviations.Committable([refused, wrongPair], [refused.Violation, wrongPair.Violation]));
        Assert.Empty(ProseDeviations.Committable([forbidden, wrongPair], [forbidden.Violation, wrongPair.Violation]));
        Assert.Empty(ProseDeviations.Committable([wrongPair], [wrongPair.Violation]));
    }

    /// <summary>
    /// The per-session tally classifies each journaled deviation by its named code, so a sweep can report the survival
    /// classes separately instead of one flat total.
    /// </summary>
    [Fact]
    public void DeviationTally_CountsEachNamedClassAndTheRest()
    {
        var counts = ProseDeviations.Tally(
        [
            "DRAMA-EXT-010 proseDeviationCommitted: …",
            "DRAMA-EXT-011 proseContradictionDeviatedCommitted: …",
            "DRAMA-VER-002 mustNotDeviatedCommitted: …",
            "DRAMA-VER-002 mustNotDeviatedCommitted: …",
            "unconfirmedWithheld: the plan decided 'beat=lands' …",
        ], out var total);

        Assert.Equal(5, total);
        Assert.Equal(1, counts["DRAMA-EXT-010"]);
        Assert.Equal(1, counts["DRAMA-EXT-011"]);
        Assert.Equal(2, counts["DRAMA-VER-002"]);
        // D-026 (2026-11-28): a labelled string is bucketed by its OWN label now, so "unconfirmedWithheld" gets its own
        // count instead of disappearing into "other" — a real night showed "other: 176", which told an operator nothing.
        // Classify (the CODE classifier) is deliberately unchanged: it still answers only for the named codes.
        Assert.Equal(1, counts["unconfirmedWithheld"]);
        Assert.Equal(0, counts["other"]);
        Assert.Equal(ProseDeviationCodes.RefusedOutcome, ProseDeviations.Classify("DRAMA-EXT-010 x"));
        Assert.Equal("other", ProseDeviations.Classify("proseAddition: x"));
        Assert.Equal("proseAddition", ProseDeviations.Bucket("proseAddition: x"));
    }

    /// <summary>
    /// D-619: a prose <c>asked</c> is engine-owned and may not be minted by the extractor. The claim is rejected and
    /// journaled in the extraction discards with its named reason; no violation is raised, so the step continues without
    /// a repair round. The engine's own <c>asked</c> (a storylet effect) still passes.
    /// </summary>
    [Fact]
    public void ProseAsked_IsRejectedAndDiscarded_WhileEngineAskedPasses()
    {
        var proseDiscards = new List<ExtractionDiscard>();
        var prose = FactReconciler.Reconcile(new ReconciliationRequest(
            Plan(),
            [DramaVerifyFixtures.Fact("ken", "asked", args: PairArgs("ken", "becky"))],
            [DramaVerifyFixtures.FactType("asked", OutcomeClass.Disclosure)],
            DramaVerifyFixtures.Verified(),
            DramaVerifyFixtures.Policy(disclosure: VerifierAction.RejectStep),
            Discards: proseDiscards));

        Assert.Empty(prose.Violations);
        Assert.Empty(prose.Accepted);
        var rejected = Assert.Single(prose.Rejected);
        Assert.Equal("asked", rejected.FactTypeId);
        var discard = Assert.Single(proseDiscards);
        Assert.Equal("asked", discard.FactTypeId);
        Assert.Contains("engine-owned", discard.Reason, StringComparison.Ordinal);

        var engineDiscards = new List<ExtractionDiscard>();
        var engine = FactReconciler.Reconcile(new ReconciliationRequest(
            Plan(),
            [DramaVerifyFixtures.Fact(
                "ken",
                "asked",
                provenance: FactProvenance.Engine,
                args: PairArgs("ken", "becky"))],
            [DramaVerifyFixtures.FactType("asked", OutcomeClass.Disclosure)],
            DramaVerifyFixtures.Verified(),
            DramaVerifyFixtures.Policy(disclosure: VerifierAction.RejectStep),
            Discards: engineDiscards));

        Assert.Empty(engine.Violations);
        Assert.Empty(engine.Rejected);
        Assert.Single(engine.Accepted);
        Assert.Empty(engineDiscards);
    }

    /// <summary>
    /// D-619: <c>courted</c> must bind the other man to the wife. A prose claim with the wife as <c>a</c> and the
    /// husband as <c>b</c> (the beat-3 mispair) is rejected and discarded by name; the correctly paired other -> wife
    /// claim passes.
    /// </summary>
    [Fact]
    public void ProseCourted_MispairedRolesAreRejected_AndOtherToWifePasses()
    {
        var mispairedDiscards = new List<ExtractionDiscard>();
        var mispairedArgs = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["a"] = "becky",
            ["b"] = "ken",
            ["what"] = "a look across the table",
        };
        var mispaired = FactReconciler.Reconcile(new ReconciliationRequest(
            Plan(),
            [DramaVerifyFixtures.Fact("becky", "courted", args: mispairedArgs)],
            [DramaVerifyFixtures.FactType("courted", OutcomeClass.Perception)],
            DramaVerifyFixtures.Verified(),
            DramaVerifyFixtures.Policy(),
            Discards: mispairedDiscards));

        Assert.Empty(mispaired.Violations);
        Assert.Empty(mispaired.Accepted);
        var rejected = Assert.Single(mispaired.Rejected);
        Assert.Equal("courted", rejected.FactTypeId);
        var discard = Assert.Single(mispairedDiscards);
        Assert.Equal("courted", discard.FactTypeId);
        Assert.Contains("other man", discard.Reason, StringComparison.Ordinal);
        Assert.Contains("wife", discard.Reason, StringComparison.Ordinal);

        var pairedDiscards = new List<ExtractionDiscard>();
        var paired = FactReconciler.Reconcile(new ReconciliationRequest(
            Plan(),
            [DramaVerifyFixtures.Fact("becky", "courted", args: PairArgs("dean", "becky"))],
            [DramaVerifyFixtures.FactType("courted", OutcomeClass.Perception)],
            DramaVerifyFixtures.Verified(),
            DramaVerifyFixtures.Policy(),
            Discards: pairedDiscards));

        Assert.Empty(paired.Violations);
        Assert.Empty(paired.Rejected);
        Assert.Single(paired.Accepted);
        Assert.Empty(pairedDiscards);
    }

    private static SortedDictionary<string, object> PairArgs(string a, string b)
        => new(StringComparer.Ordinal)
        {
            ["a"] = a,
            ["b"] = b,
        };

    [Fact]
    public void AProseHusbandPerception_OverADecidedWitnessMiss_IsDiscarded()
    {
        // D-621 IG-13 Q9: the plan-time witness owns perception; prose cannot mint `noticed` over a decided miss.
        var witness = new HusbandWitnessDecision(
            "ken",
            "becky",
            "dean",
            "om.touch",
            HusbandWitness.PerceptionMisses,
            HusbandWitness.KnowledgeMiss,
            HusbandWitness.ResponseMisses,
            HusbandWitness.MissAttentionElsewhere,
            "public",
            DramaFixtures.LivingRoom,
            0m,
            [],
            [],
            [],
            null);
        var plan = Plan() with { HusbandWitness = witness };
        var discards = new List<ExtractionDiscard>();
        var result = FactReconciler.Reconcile(new ReconciliationRequest(
            plan,
            [
                DramaVerifyFixtures.Fact(
                    "ken",
                    "noticed",
                    args: new SortedDictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["a"] = "ken",
                        ["b"] = "becky",
                    }),
            ],
            [DramaVerifyFixtures.FactType("noticed", OutcomeClass.Perception)],
            DramaVerifyFixtures.Verified(),
            DramaVerifyFixtures.Policy(),
            Discards: discards));

        Assert.Single(result.Rejected);
        Assert.Contains(discards, discard => discard.Reason == FactReconciler.HusbandWitnessMissReason);
    }

    private static StepPlan Plan(params ResolvedCheck[] checks)
        => DramaVerifyFixtures.Plan(checks: checks);

    /// <summary>
    /// A plan whose Crossing check for Becky took the refused branch (<c>falls-flat</c>): the subject position's contract
    /// records <c>Lands == false</c>, which is the plan data the reconciler tests a contradiction against.
    /// </summary>
    private static StepPlan RefusedCrossingPlan()
        => DramaVerifyFixtures.Plan(
            positions:
            [
                DramaVerifyFixtures.PositionWithOutcome(
                    "becky",
                    "kiss",
                    OutcomeClass.Crossing,
                    "falls-flat",
                    "cross",
                    lands: false),
            ],
            checks:
            [
                DramaVerifyFixtures.Check(
                    checkId: "kiss",
                    outcomeClass: OutcomeClass.Crossing,
                    subjectAgentId: "becky",
                    outcomeId: "falls-flat"),
            ]);
}
