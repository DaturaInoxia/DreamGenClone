using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Journal;

namespace DreamGenClone.Tests.RolePlay.Drama.Extraction;

/// <summary>
/// The observation guard (2026-11-20). Session <c>4c4cf8b1</c> beat 7's empty-contract social beat invented an injury,
/// and the extraction's <c>noticed</c> fact carried that sentence as its evidence, making the injury canon. The guard is
/// deterministic: a Perception fact may not introduce a physical condition that no committed fact carries, while the
/// same description in ordinary prose is untouched.
/// </summary>
public sealed class ObservationGroundingTests
{
    private static readonly IReadOnlyList<FactTypeEntry> FactTypes =
    [
        Entry("noticed", OutcomeClass.Perception, FactObservability.Observable),
        Entry("hides-knows", OutcomeClass.Perception, FactObservability.Interpretive),
        Entry("evidence-found", OutcomeClass.Perception, FactObservability.Observable),
        Entry("told", OutcomeClass.Disclosure, FactObservability.Observable),
    ];

    [Fact]
    public void Noticed_CannotCanoniseAnInventedInjury()
    {
        var fact = Claim("noticed", "the red scrape across the knuckles and a dark bloom of bruise");

        var condition = ObservationGrounding.NewPhysicalCondition(fact, FactTypes, establishedDetails: []);

        Assert.NotNull(condition);
        Assert.Contains(condition!, new[] { "scrape", "bruise" });
        Assert.Contains("does not become a fact", ObservationGrounding.Reason(fact, condition!));
    }

    [Fact]
    public void TheSameInjury_IsAllowedWhenCommittedStateAlreadyCarriesIt()
    {
        var fact = Claim("noticed", "the red scrape across the knuckles and a dark bloom of bruise");

        var condition = ObservationGrounding.NewPhysicalCondition(
            fact,
            FactTypes,
            establishedDetails:
            [
                "he had shown her the scrape and the bruise on his knuckles before the party",
            ]);

        Assert.Null(condition);
    }

    [Fact]
    public void OrdinaryObservation_IsNotRefused()
    {
        var fact = Claim("noticed", "she noticed the way he held the door and waited for her");

        Assert.Null(ObservationGrounding.NewPhysicalCondition(fact, FactTypes, establishedDetails: []));
    }

    [Fact]
    public void ADisclosureWithTheSameWords_IsNotAnObservationClaim()
    {
        var fact = Claim("told", "he said the bruise came from the truck door");

        Assert.Null(ObservationGrounding.NewPhysicalCondition(fact, FactTypes, establishedDetails: []));
    }

    [Theory]
    [InlineData("hides-knows", "a dark bloom of bruise")]
    [InlineData("evidence-found", "a scrape on the door frame")]
    public void TheOtherObservationTypes_AreGuardedToo(string factTypeId, string evidence)
    {
        var fact = Claim(factTypeId, evidence);

        Assert.NotNull(ObservationGrounding.NewPhysicalCondition(fact, FactTypes, establishedDetails: []));
    }

    private static ExtractedFact Claim(string factTypeId, string evidence)
        => new(
            "becky",
            factTypeId,
            FactProvenance.Prose,
            FactChannels.Private,
            PlannedCheckId: null,
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["a"] = "becky",
                ["b"] = "dean",
            },
            0.8m,
            evidence);

    private static FactTypeEntry Entry(string id, OutcomeClass outcomeClass, FactObservability observability)
        => new(
            id,
            new FactType(
                FactCategory.LoadBearing,
                observability,
                outcomeClass,
                [new FactArg("a", FactArgType.Agent, true), new FactArg("b", FactArgType.Agent, true)],
                [],
                [],
                MilestoneCandidate: true,
                ExtractionHint: id));
}
