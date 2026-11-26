using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Tests.RolePlay.Drama;

namespace DreamGenClone.Tests.RolePlay.Drama.Extraction;

/// <summary>
/// 2026-11-21, defect 3(a) and 3(c): a planned check is satisfied only by a fact the check's SUBJECT authored, and a
/// wife's confession to her husband is carried by <c>wife.confess</c>, not by a husband beat.
/// <para>
/// The measured night's `husband.couple-time` beat carried a Disclosure check bound to the husband; the extraction
/// confirmed it with `told` whose `a` was the WIFE and whose evidence was her confession, so the engine committed the
/// husband telling her while the page showed her telling him. It also committed `confessed(a=Becky, b=Ken)` as an
/// addition, so her confession rode his beat.
/// </para>
/// </summary>
public sealed class DisclosureBindingTests
{
    private static readonly IReadOnlyList<FactTypeEntry> FactTypes =
    [
        DramaVerifyFixtures.FactType("told", OutcomeClass.Disclosure),
        DramaVerifyFixtures.FactType("confessed", OutcomeClass.Disclosure),
    ];

    /// <summary>
    /// The reported shape: the check is bound to Ken (husband), the confirming fact's author is Becky (wife). It is a
    /// contradiction, the claim is rejected, and the PLAN wins: the husband's branch is confirmed (his planned effect
    /// applies) under the commit-with-deviation sibling code.
    /// </summary>
    [Fact]
    public void ACheck_IsNotSatisfiedByAReverseDirectionFact()
    {
        var plan = DramaVerifyFixtures.Plan(checks:
        [
            DramaVerifyFixtures.Check("beat", OutcomeClass.Disclosure, subjectAgentId: "ken", outcomeId: "lands"),
        ]);

        var result = FactReconciler.Reconcile(new ReconciliationRequest(
            plan,
            [
                DramaVerifyFixtures.Fact(
                    "becky",
                    "told",
                    plannedCheckId: "beat",
                    args: new SortedDictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["a"] = "becky",
                        ["b"] = "ken",
                    },
                    evidence: "On this table. With someone who isn't you."),
            ],
            FactTypes,
            DramaVerifyFixtures.Verified(),
            DramaVerifyFixtures.Policy(disclosure: VerifierAction.RejectStep)));

        Assert.Empty(result.Accepted);
        var rejected = Assert.Single(result.Rejected);
        Assert.Equal("told", rejected.FactTypeId);

        // SESSION SURVIVAL: the plan's decision stands, so the check is confirmed FOR THE PLAN (its branch effects
        // apply); the prose fact is what stays rejected. Leaving the check unconfirmed withheld the plan's own effect,
        // which was the opposite of "the plan wins".
        Assert.DoesNotContain("beat", result.UnconfirmedCheckIds);

        var contradiction = Assert.Single(result.Contradictions);
        Assert.Equal(ProseContradictionShape.CheckSubjectBinding, contradiction.Shape);
        Assert.Equal("beat", contradiction.CheckId);
        Assert.Equal("ken", contradiction.PlannedSubjectAgentId);
        Assert.Contains("bound to 'ken'", contradiction.Violation.Evidence, StringComparison.Ordinal);
        Assert.Contains("authored from 'becky'", contradiction.Violation.Evidence, StringComparison.Ordinal);
        Assert.Contains("not the reverse", contradiction.Violation.Evidence, StringComparison.Ordinal);

        // SESSION SURVIVAL: the reversed binding is a plan-DECIDED contradiction, so after the repair budget the
        // plan's decision commits and the prose fact is rejected under the sibling code.
        var committable = Assert.Single(ProseDeviations.Committable([contradiction], [contradiction.Violation]));
        var evidence = ProseDeviations.Evidence(committable);
        Assert.Contains("DRAMA-EXT-011", evidence, StringComparison.Ordinal);
        Assert.Contains("proseContradictionDeviatedCommitted", evidence, StringComparison.Ordinal);
        Assert.Contains("'ken'", evidence, StringComparison.Ordinal);
    }

    /// <summary>The same beat with the fact authored by the husband is the confirmation the plan decided.</summary>
    [Fact]
    public void ACheck_IsSatisfiedByAFactTheSubjectAuthored()
    {
        var plan = DramaVerifyFixtures.Plan(checks:
        [
            DramaVerifyFixtures.Check("beat", OutcomeClass.Disclosure, subjectAgentId: "ken", outcomeId: "lands"),
        ]);

        var result = FactReconciler.Reconcile(new ReconciliationRequest(
            plan,
            [
                DramaVerifyFixtures.Fact(
                    "ken",
                    "told",
                    plannedCheckId: "beat",
                    args: new SortedDictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["a"] = "ken",
                        ["b"] = "becky",
                    },
                    evidence: "I've got a quiet minute, and so have you."),
            ],
            FactTypes,
            DramaVerifyFixtures.Verified(),
            DramaVerifyFixtures.Policy()));

        Assert.Single(result.Accepted);
        Assert.Empty(result.Rejected);
        Assert.Empty(result.UnconfirmedCheckIds);
        Assert.Empty(result.Contradictions);
    }

    /// <summary>
    /// Defect 3(c): her confession to her husband on a husband beat is refused - the beat that carries a wife's
    /// confession is <c>wife.confess</c>. The prose stands; the fact does not.
    /// </summary>
    [Fact]
    public void HerConfession_OnAHusbandBeat_IsRefused()
    {
        var plan = DramaVerifyFixtures.Plan();

        var result = FactReconciler.Reconcile(new ReconciliationRequest(
            plan,
            [
                DramaVerifyFixtures.Fact(
                    "becky",
                    "confessed",
                    args: new SortedDictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["a"] = "becky",
                        ["b"] = "ken",
                    },
                    evidence: "I let myself get talked into something tonight"),
            ],
            FactTypes,
            DramaVerifyFixtures.Verified(),
            DramaVerifyFixtures.Policy(disclosure: VerifierAction.RejectStep)));

        var rejected = Assert.Single(result.Rejected);
        Assert.Equal("confessed", rejected.FactTypeId);
        var contradiction = Assert.Single(result.Contradictions);
        Assert.Equal(ProseContradictionShape.ConfessionCarrier, contradiction.Shape);
        Assert.Contains("wife.confess", contradiction.Violation.Evidence, StringComparison.Ordinal);
        Assert.Contains("husband beat", contradiction.Violation.Evidence, StringComparison.Ordinal);

        // SESSION SURVIVAL: the carrier is a plan-DECIDED shape too: the plan wins and the confession fact is rejected.
        var committed = Assert.Single(ProseDeviations.Committable([contradiction], [contradiction.Violation]));
        Assert.Contains(
            "DRAMA-EXT-011",
            ProseDeviations.Evidence(committed),
            StringComparison.Ordinal);
    }

    /// <summary>
    /// The beat that OWNS the confession (its plan writes `confessed`) accepts it: <c>wife.confess</c> is the carrier.
    /// </summary>
    [Fact]
    public void HerConfession_OnTheConfessionBeat_IsAccepted()
    {
        var plan = DramaVerifyFixtures.Plan();
        var declared = new List<PlannedFactPair>
        {
            new("confessed", "becky", "ken"),
        };

        var result = FactReconciler.Reconcile(new ReconciliationRequest(
            plan,
            [
                DramaVerifyFixtures.Fact(
                    "becky",
                    "confessed",
                    args: new SortedDictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["a"] = "becky",
                        ["b"] = "ken",
                    },
                    evidence: "In the guest room. With him."),
            ],
            FactTypes,
            DramaVerifyFixtures.Verified(),
            DramaVerifyFixtures.Policy(),
            PlannedFacts: declared));

        Assert.Single(result.Accepted);
        Assert.Empty(result.Rejected);
        Assert.Empty(result.Contradictions);
    }
}
