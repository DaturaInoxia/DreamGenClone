using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Llm;
using DreamGenClone.Tests.RolePlay.Drama;

namespace DreamGenClone.Tests.RolePlay.Drama.Llm;

/// <summary>
/// D-412 (session beb2e274 step 14): the prose put the blue swimsuit "bundled under one arm" and the extraction recorded
/// the dress back on but not the swimsuit coming off, so the next prompt printed both outfits. The extraction prompt
/// now names an off-body garment as a removal, including the carried/bundled case.
/// </summary>
public sealed class WardrobeExtractionPromptTests
{
    [Fact]
    public void ExtractionPrompt_TreatsAMovedGarmentAsARemoval_AndAPutBackOnGarmentAsWorn()
    {
        var request = new ExtractionRequest(
            "session-1",
            "step-14",
            14,
            170,
            [new ExtractionPosition("becky", "Becky", AgentControl.Engine, "prose", string.Empty, "prose")],
            [],
            [new FactTypeEntry("garment-removed", GarmentFactType())],
            Locations: DramaFixtures.Locations(),
            Wardrobe:
            [
                new WornGarment("becky", "swimsuit", "Blue Swimsuit", null, GarmentWearState.Worn, null, 7, null),
            ]);

        var prompt = ExtractionPromptTemplate.BuildUserPrompt(request);

        Assert.Contains("bundled under an arm", prompt, StringComparison.Ordinal);
        Assert.Contains("is gone from the body: report it as garment-removed", prompt, StringComparison.Ordinal);
        Assert.Contains("A garment she puts back on after it was off is garment-worn", prompt, StringComparison.Ordinal);
    }

    private static FactType GarmentFactType()
        => new(
            FactCategory.LoadBearing,
            FactObservability.Observable,
            OutcomeClass.Wardrobe,
            [new FactArg("agent", FactArgType.Agent, true), new FactArg("article", FactArgType.Tag, true)],
            [],
            [],
            false,
            "A character takes off or puts on an article of clothing.");
}
