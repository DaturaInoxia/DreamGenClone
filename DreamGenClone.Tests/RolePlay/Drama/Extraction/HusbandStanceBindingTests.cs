using DreamGenClone.Domain.RolePlay.Drama.Extraction;

namespace DreamGenClone.Tests.RolePlay.Drama.Extraction;

/// <summary>
/// 2026-12-11 (session 6b17084d step 5): the extractor wrote `husband-stance {a: Dean, stance: watches}` for the other
/// man. The fact type's subject is the husband; the wrong-agent fact would claim the husband watched. Only the bound
/// husband's own stance survives.
/// </summary>
public sealed class HusbandStanceBindingTests
{
    [Fact]
    public void AStanceAboutAnotherMan_IsDiscarded_AndTheHusbandsOwnIsKept()
    {
        var facts = new List<ExtractedFact>
        {
            Stance("ken", "ken"),
            Stance("dean", "dean"),
        };
        var discards = new List<ExtractionDiscard>();

        var kept = HusbandStanceBinding.KeepForTheBoundHusband(facts, Bindings, discards);

        var single = Assert.Single(kept);
        Assert.Equal("ken", single.Args["a"]);
        var discard = Assert.Single(discards);
        Assert.Equal("husband-stance", discard.FactTypeId);
        Assert.Contains("dean", discard.Reason, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ken", discard.Reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ACallerWithNoHusbandBinding_IsUnchanged()
    {
        var facts = new List<ExtractedFact> { Stance("dean", "dean") };
        var discards = new List<ExtractionDiscard>();

        var kept = HusbandStanceBinding.KeepForTheBoundHusband(
            facts,
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            discards);

        Assert.Same(facts, kept);
        Assert.Empty(discards);
    }

    [Fact]
    public void AnUnboundBeat_DiscardsAnOtherMansStance_WhenTheCastHusbandIsSupplied()
    {
        var facts = new List<ExtractedFact> { Stance("dean", "dean") };
        var discards = new List<ExtractionDiscard>();

        var kept = HusbandStanceBinding.KeepForTheBoundHusband(
            facts,
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            discards,
            castHusbandId: "ken");

        Assert.Empty(kept);
        var discard = Assert.Single(discards);
        Assert.Equal("husband-stance", discard.FactTypeId);
    }

    private static readonly SortedDictionary<string, string> Bindings = new(StringComparer.Ordinal)
    {
        ["husband"] = "ken",
        ["wife"] = "becky",
    };

    private static ExtractedFact Stance(string agent, string a) => new(
        agent,
        HusbandStanceBinding.FactTypeId,
        FactProvenance.Prose,
        "Public",
        PlannedCheckId: null,
        new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["a"] = a,
            ["b"] = "becky",
            ["stance"] = "watches",
            ["knownToWife"] = "true",
        },
        Confidence: 0.8m,
        EvidenceSpan: "the prose quote");
}
