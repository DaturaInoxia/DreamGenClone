using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-172 (2026-12-04, operator: "Becky does not know Dean has a large penis, until she is with him and sees it"):
/// the per-agent body exposure folded from the recorded wardrobe — the man's cock out, the woman's cunt bare. The scene
/// prompts gate the others' body lines on it.
/// </summary>
public sealed class WardrobeExposureTests
{
    [Fact]
    public void TheMansCock_IsExposed_WhenHisLowerIsOpen()
    {
        var wardrobe = new CharacterWardrobe(
            "dean",
            [new WornGarment("dean", "trousers", "trousers", null, GarmentWearState.Adjusted, "open", 3, null)]);

        Assert.True(WardrobeExposure.BodyExposed(wardrobe, female: false));
    }

    [Fact]
    public void AClothedMan_IsNotExposed()
    {
        var wardrobe = new CharacterWardrobe(
            "dean",
            [new WornGarment("dean", "trousers", "trousers", null, GarmentWearState.Worn, null, 3, null)]);

        Assert.False(WardrobeExposure.BodyExposed(wardrobe, female: false));
    }

    [Fact]
    public void TheWomansCunt_IsExposed_WhenHerUnderIsPulledAside()
    {
        var wardrobe = new CharacterWardrobe(
            "becky",
            [new WornGarment("becky", "panties", "panties", null, GarmentWearState.Adjusted, "pulled aside", 3, null)]);

        Assert.True(WardrobeExposure.BodyExposed(wardrobe, female: true));
    }

    [Fact]
    public void ADressedWoman_IsNotExposed()
    {
        var wardrobe = new CharacterWardrobe(
            "becky",
            [
                new WornGarment("becky", "dress", "dress", null, GarmentWearState.Removed, "taken off", 3, null),
                new WornGarment("becky", "panties", "panties", null, GarmentWearState.Worn, null, 3, null),
            ]);

        Assert.False(WardrobeExposure.BodyExposed(wardrobe, female: true));
    }

    [Fact]
    public void AnEmptyWardrobe_IsNeverAnExposure()
    {
        Assert.False(WardrobeExposure.BodyExposed(null, female: false));
        Assert.False(WardrobeExposure.BodyExposed(new CharacterWardrobe("dean", []), female: false));
    }
}
