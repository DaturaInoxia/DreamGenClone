using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-179 (2026-12-03, session <c>c8bc01b4</c> step 18): an act's authored mechanics name garments ("her skirt up"), and
/// the verifier enforces them as a must-include. By the beat the act played, the wardrobe recorded the dress removed, so
/// the contract demanded a skirt the state said was gone and the step failed on a correct page. The composed clause drops
/// the fragment that names a garment the character is not wearing, and changes nothing when there is no garment state to
/// read (D-135 rule 7: the engine never invents clothing).
/// </summary>
public sealed class GarmentClausesTests
{
    private const string Body = "she is on her back or braced against him, her legs apart, her skirt up";

    [Fact]
    public void AFragmentNamingAGarmentSheNoLongerWears_IsDropped()
    {
        var her = Wardrobe("becky", ("dress", GarmentWearState.Removed), ("underwear", GarmentWearState.Removed));

        var text = GarmentClauses.Neutralise(Body, her, him: null);

        Assert.DoesNotContain("skirt", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("her legs apart", text, StringComparison.Ordinal);
    }

    [Fact]
    public void AWornGarment_KeepsItsFragment()
    {
        var her = Wardrobe("becky", ("skirt", GarmentWearState.Worn));

        Assert.Contains("her skirt up", GarmentClauses.Neutralise(Body, her, him: null), StringComparison.Ordinal);
    }

    /// <summary>
    /// A documented absence is not "naked": with no garment facts, nothing is removed from the authored sentence.
    /// </summary>
    [Fact]
    public void AnEmptyWardrobe_ChangesNothing()
    {
        Assert.Equal(Body, GarmentClauses.Neutralise(Body, CharacterWardrobe.Empty("becky"), him: null));
        Assert.Equal(Body, GarmentClauses.Neutralise(Body, her: null, him: null));
    }

    /// <summary>A fragment that names no owner is kept rather than guessed at.</summary>
    [Fact]
    public void AnUnattributedFragment_IsKept()
    {
        var her = Wardrobe("becky", ("dress", GarmentWearState.Removed));

        Assert.Contains(
            "the skirt up",
            GarmentClauses.Neutralise("on her back, the skirt up", her, him: null),
            StringComparison.Ordinal);
    }

    /// <summary>
    /// The owner is the possessive that names the garment, not merely one that appears in the fragment: in "his hand under
    /// her dress" the hand is his and the dress is hers.
    /// </summary>
    [Fact]
    public void TheOwnerIsThePossessiveThatNamesTheGarment()
    {
        var her = Wardrobe("becky", ("dress", GarmentWearState.Removed));
        var him = Wardrobe("dean", ("shirt", GarmentWearState.Worn));

        Assert.DoesNotContain(
            "dress",
            GarmentClauses.Neutralise("his hand under her dress", her, him),
            StringComparison.OrdinalIgnoreCase);
        Assert.Contains(
            "his shirt",
            GarmentClauses.Neutralise("her hand on his shirt", her, him),
            StringComparison.Ordinal);
    }

    /// <summary>The under-layer synonyms the extraction uses are one slot: "underwear" is worn when her panties are.</summary>
    [Fact]
    public void AnUnderLayerSynonym_CountsAsWorn()    {
        var her = Wardrobe("becky", ("panties", GarmentWearState.Worn));

        Assert.Contains(
            "her underwear",
            GarmentClauses.Neutralise("her underwear pulled aside", her, him: null),
            StringComparison.Ordinal);
    }

    /// <summary>
    /// The composed clause the writer and the verifier actually receive: the removed garment is gone; the worn one is
    /// still demanded. This is the step-18 shape — her dress recorded removed, "her skirt up" in the mechanics.
    /// </summary>
    [Fact]
    public void TheComposedClause_DoesNotDemandARemovedGarment()
    {
        var entry = DramaFixtures.MakeStorylet(
            "act.manual.her",
            roles: [DramaFixtures.Role("wife", order: 0), DramaFixtures.Role("other", order: 1)],
            tags: ["ladder"]);
        var storylet = entry.Payload with
        {
            Mechanics = new StoryletMechanics(Body: Body, StopHint: "before she comes"),
        };

        var undressed = ContractBuilder.PhysicalClause(
            storylet,
            storylet.Mechanics,
            her: Wardrobe("becky", ("dress", GarmentWearState.Removed), ("underwear", GarmentWearState.Removed)),
            him: null);
        Assert.DoesNotContain("skirt", undressed, StringComparison.OrdinalIgnoreCase);

        var dressed = ContractBuilder.PhysicalClause(
            storylet,
            storylet.Mechanics,
            her: Wardrobe("becky", ("skirt", GarmentWearState.Worn)),
            him: null);
        Assert.Contains("her skirt up", dressed, StringComparison.Ordinal);
    }

    private static CharacterWardrobe Wardrobe(string agent, params (string Article, GarmentWearState State)[] articles)
        => new(
            agent,
            articles.Select(article => new WornGarment(
                agent,
                article.Article,
                article.Article,
                AssetId: null,
                article.State,
                Detail: null,
                SinceStep: 0,
                EvidenceSpan: null)).ToList());
}
