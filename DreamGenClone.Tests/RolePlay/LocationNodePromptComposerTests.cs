using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.StoryAnalysis;
using DreamGenClone.Web.Application.RolePlay;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// B-168: the one composer both the RP prompt and the image prompt read. The world is a separate ambient element,
/// never a prefix, and the voyeur text is gated per character.
/// </summary>
public sealed class LocationNodePromptComposerTests
{
    private static SceneAsset World() => new()
    {
        Id = "world",
        Name = "Camp Ground",
        Type = SceneAssetType.Location,
        LocationNodeKind = LocationNodeKind.World,
        NarrativeDescription = "A well-treed northern campground in mixed bush.",
        Prompt = "A well-treed northern campground in mixed bush, dappled green light."
    };

    private static SceneAsset Trailer() => new()
    {
        Id = "trailer",
        Name = "Husband and Wife Trailer",
        Type = SceneAssetType.Location,
        LocationNodeKind = LocationNodeKind.Location,
        ParentAssetId = "world",
        NarrativeDescription = "A single-wide on the near side of the grass.",
        Prompt = "A single-wide mobile home on a grassy lot, thin walls, warped blinds.",
        VoyeurNarrativeDescription = "From the other trailer's sliding doors, the living room is visible through the blind gap.",
        VoyeurImagePrompt = "A single-wide seen through a blind gap from across the grass."
    };

    [Fact]
    public void WorldIsASeparateAmbientElement_NeverAPrefixOfTheNode()
    {
        var ambient = LocationNodePromptComposer.WorldAmbient(World());
        var place = LocationNodePromptComposer.NodePlace(Trailer());

        Assert.Equal("A well-treed northern campground in mixed bush.", ambient);
        Assert.Equal("A single-wide on the near side of the grass.", place);
        // Neither text contains the other: they are two elements the caller emits side by side.
        Assert.DoesNotContain(ambient, place, StringComparison.Ordinal);
        Assert.DoesNotContain("campground", place, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TheWorldNodeHasNoPlaceElement_ItsTextIsTheAmbient()
    {
        Assert.Equal(string.Empty, LocationNodePromptComposer.NodePlace(World()));
    }

    [Fact]
    public void VoyeurTextIsGatedByTheCharacter()
    {
        var trailer = Trailer();

        Assert.Equal(string.Empty, LocationNodePromptComposer.VoyeurText(trailer, isVoyeurPath: false));
        Assert.Equal(
            "From the other trailer's sliding doors, the living room is visible through the blind gap.",
            LocationNodePromptComposer.VoyeurText(trailer, isVoyeurPath: true));
    }

    [Fact]
    public void ImagePromptCarriesTheWorldEnvironmentAndTheNodeBrief()
    {
        var prompt = LocationNodePromptComposer.ImagePrompt(World(), Trailer());

        Assert.Contains("dappled green light", prompt, StringComparison.Ordinal);
        Assert.Contains("warped blinds", prompt, StringComparison.Ordinal);
        Assert.DoesNotContain(Trailer().VoyeurImagePrompt!, prompt, StringComparison.Ordinal);
    }

    [Fact]
    public void ImagePromptCanIncludeTheVoyeurBrief()
    {
        var prompt = LocationNodePromptComposer.ImagePrompt(World(), Trailer(), includeVoyeur: true);

        Assert.Contains("blind gap from across the grass", prompt, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null, 0, false)]
    [InlineData(false, 0, false)]
    [InlineData(true, 0, true)]
    [InlineData(false, 45, false)]
    [InlineData(false, 46, true)]
    [InlineData(false, 90, true)]
    [InlineData(true, 46, true)]
    public void IsVoyeurPath_IsTheProfileFlagOrVoyeurismAbove45(bool? hiddenVoyeur, int voyeurism, bool expected)
    {
        var profile = new CharacterProfile { HiddenVoyeur = hiddenVoyeur ?? false };
        if (voyeurism > 0)
        {
            profile.EncounterStats["Voyeurism"] = voyeurism;
        }

        Assert.Equal(expected, LocationNodePromptComposer.IsVoyeurPath(profile));
    }

    [Fact]
    public void IsVoyeurPath_ReadsVoyeurismCaseInsensitively()
    {
        var profile = new CharacterProfile();
        profile.EncounterStats["voyeurism"] = 60;

        Assert.True(LocationNodePromptComposer.IsVoyeurPath(profile));
    }

    [Fact]
    public void IsVoyeurPath_ANullProfileIsNotOnThePath()
    {
        Assert.False(LocationNodePromptComposer.IsVoyeurPath(null));
    }
}
