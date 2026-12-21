using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.State;

/// <summary>
/// D-179 (2026-12-04, session <c>c8bc01b4</c> step 0): the hint fallback returned "dress" for every character, so the
/// Party's "Sleek Semi Formal" was recorded as <c>garment-worn {article: dress}</c> on the other man, and the verifier
/// then reported his jacket as a garment not in the record. The article is a body SLOT; a male role's fallback names the
/// lower-body slot the exposure model reads. A named garment still wins, and an unknown role keeps the old fallback
/// because the role says nothing.
/// </summary>
public sealed class WardrobeArticleByRoleTests
{
    [Fact]
    public void AMansFormalOutfit_IsRecordedInAHisSlot_NotAsADress()
    {
        var outfit = Resolve(role: "other", Garment("Sleek Semi Formal", WardrobeGarmentHint.Formal));

        Assert.Equal("trousers", Assert.Single(outfit).Article);
    }

    [Fact]
    public void AWomansFormalOutfit_StaysADress()
    {
        var outfit = Resolve(role: "wife", Garment("Sleek Semi Formal", WardrobeGarmentHint.Formal));

        Assert.Equal("dress", Assert.Single(outfit).Article);
    }

    [Fact]
    public void ANamedGarment_WinsOverTheRoleFallback()
    {
        // The fallback is only the fallback: a garment whose own name names a slot keeps that slot for every character.
        var outfit = Resolve(role: "other", Garment("Evening Dress", WardrobeGarmentHint.Formal));

        Assert.Equal("dress", Assert.Single(outfit).Article);
    }

    [Fact]
    public void AMansAthleticOutfit_IsShorts()
    {
        var outfit = Resolve(role: "husband", Garment("Weekend Kit", WardrobeGarmentHint.Athletic));

        Assert.Equal("shorts", Assert.Single(outfit).Article);
    }

    /// <summary>A background extra's role carries no sex, so the resolver keeps the old fallback rather than guessing.</summary>
    [Fact]
    public void AnUnknownRole_KeepsTheOldFallback()
    {
        var outfit = Resolve(role: "background", Garment("Sleek Semi Formal", WardrobeGarmentHint.Formal));

        Assert.Equal("dress", Assert.Single(outfit).Article);
    }

    private static IReadOnlyList<StartingGarment> Resolve(string role, WardrobeGarmentDefinition garment)
    {
        var member = new CastMember(
            "dean",
            "Dean",
            "char.dean",
            role,
            CastControl.Engine,
            Principal: true,
            StatedFacts: [],
            Wardrobe: new CastWardrobeSnapshot([garment], []));

        return WardrobeStartResolver.Resolve(
            member,
            "living-room",
            [
                new LocationDefinition(
                    "living-room",
                    "Living room",
                    LegacyLocationId: null,
                    Privacy: 50m,
                    Adjacent: [],
                    Description: "A room.",
                    GarmentHints: WardrobeGarmentHint.Formal),
            ],
            WardrobeLeanMatch.None,
            sessionSeed: 11);
    }

    private static WardrobeGarmentDefinition Garment(string name, WardrobeGarmentHint hints)
        => new("asset-1", name, Prose: null, hints, HasApprovedImage: true);
}
