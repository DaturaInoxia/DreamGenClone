using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;

namespace DreamGenClone.Tests.RolePlay.Drama.Journal;

/// <summary>
/// D-299 (2026-12-10): a refused EXPLICIT approach leaves the pair marker the rebuffed phase reads; a landing, a deniable
/// flirt and a failed leading question do not. The marker is an ordinary <c>advance-refused</c> with the approach beat tag,
/// so every existing refusal reader keeps working.
/// </summary>
public sealed class RebuffTests
{
    [Fact]
    public void ARefusedExplicitApproach_WritesTheApproachMarker()
    {
        var plan = DramaFixtures.Plan("om.proposition", checks: [Check("falls-flat")]);

        var facts = Rebuff.Fold(plan);

        var fact = Assert.Single(facts);
        Assert.Equal("advance-refused", fact.FactTypeId);
        Assert.Equal("dean", fact.AgentId);
        Assert.Equal(Rebuff.ApproachBeat, fact.Args["beat"]);
        Assert.Equal("dean", fact.Args["a"]);
        Assert.Equal("becky", fact.Args["b"]);
    }

    [Theory]
    [InlineData("om.proposition", "lands")]
    [InlineData("om.pursue", "lands")]
    [InlineData("om.flirt", "falls-flat")]
    [InlineData("om.leading-question", "falls-flat")]
    public void AnythingElse_WritesNothing(string storyletId, string outcomeId)
    {
        var plan = DramaFixtures.Plan(storyletId, checks: [Check(outcomeId)]);

        Assert.Empty(Rebuff.Fold(plan));
    }

    private static ResolvedCheck Check(string outcomeId)
        => new(
            "beat",
            OutcomeClass.Disclosure,
            "becky",
            new PropensityTerms(0.5m, 1m, 0.5m),
            0.9m,
            outcomeId);
}
