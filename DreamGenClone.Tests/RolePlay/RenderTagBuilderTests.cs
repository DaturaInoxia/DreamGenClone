using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Models;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// The one place that decides which facts about a render become searchable tags (B-140 FR-6): what the caller DECLARED
/// merged with what the render DERIVED.
///
/// <para>
/// Two failure modes are pinned here. A tag nobody can search for is worthless, so a derived fact must reach the list
/// in the catalog's own words; and a fact the render does NOT know (a character LoRA's name, a reference's name) must
/// NOT be invented from an id, because a guid in a tag list looks like metadata while finding nothing.
/// </para>
/// </summary>
public sealed class RenderTagBuilderTests
{
    [Fact]
    public void Build_MergesDeclaredAndDerivedTagsDeclaredFirst()
    {
        var request = new RenderTagRequest
        {
            DeclaredTags = ["character:becky", "source:suite"],
            AssetName = "Becky",
            AssetType = SceneAssetType.Character,
            ModelDisplayName = "Qwen-2.1",
            Pose = Pose()
        };

        var tags = RenderTagBuilder.Build(request);

        // Declared first: the operator's own words are not reordered behind derived ones.
        Assert.Equal("character:becky", tags[0]);
        Assert.Equal("source:suite", tags[1]);
        Assert.Contains("stance:kneeling", tags);
        Assert.Contains("rating:nsfw", tags);
        Assert.Contains("pose:kneeling-front", tags);
        Assert.Contains("model:qwen-2-1", tags);
    }

    [Fact]
    public void Build_OfADeclaredTagThatTheRenderAlsoDerives_KeepsItOnce()
    {
        var request = new RenderTagRequest
        {
            DeclaredTags = ["character:becky"],
            AssetName = "Becky",
            AssetType = SceneAssetType.Character
        };

        var tags = RenderTagBuilder.Build(request);

        Assert.Single(tags, tag => tag == "character:becky");
    }

    [Fact]
    public void Build_TagsTheModelsRegistrationName_NotItsIdentifierOrGuid()
    {
        var request = new RenderTagRequest
        {
            ModelDisplayName = "Qwen-Image-2.1 Noct Q Uncensored (Local ComfyUI)"
        };

        var tags = RenderTagBuilder.Build(request);

        // The model tag is the DISPLAY NAME the operator picked in Model Manager — the word they search for —
        // normalized the way every tag value is. The checkpoint identifier and the registered row id are not it.
        Assert.Equal(["model:qwen-image-2-1-noct-q-uncensored-local-comfyui"], tags);
    }

    [Theory]
    [InlineData(SceneAssetType.Character, "character:becky")]
    [InlineData(SceneAssetType.CharacterFace, "character:becky")]
    [InlineData(SceneAssetType.CharacterBody, "character:becky")]
    [InlineData(SceneAssetType.Location, "location:becky")]
    [InlineData(SceneAssetType.Wardrobe, "wardrobe:becky")]
    public void Build_TagsTheOwnerByTheAssetsType(SceneAssetType type, string expected)
    {
        var tags = RenderTagBuilder.Build(new RenderTagRequest { AssetName = "Becky", AssetType = type });

        Assert.Contains(expected, tags);
    }

    [Fact]
    public void Build_OfAnAssetWhoseTypeDescribesNobody_DeclaresNoOwnerTag()
    {
        // A Playground container or a style asset has no owner tag: there is no axis for "the thing this image is of",
        // and inventing one (tagging a location as a character) would file the image under a lie.
        var tags = RenderTagBuilder.Build(new RenderTagRequest
        {
            AssetName = "Run 7",
            AssetType = SceneAssetType.Playground
        });

        Assert.Empty(tags);
    }

    [Fact]
    public void Build_UsesThePayloadStanceOnlyWhenThereIsNoPreset()
    {
        var withoutPreset = RenderTagBuilder.Build(new RenderTagRequest { PoseStance = "Kneeling" });
        Assert.Contains("stance:kneeling", withoutPreset);

        var withPreset = RenderTagBuilder.Build(new RenderTagRequest
        {
            PoseStance = "Standing",
            Pose = Pose()
        });

        // The preset is the honest source: it carries the stance as an enum, and the payload string is the weaker
        // record of the same fact, so it must not produce a second, contradicting tag.
        Assert.Contains("stance:kneeling", withPreset);
        Assert.DoesNotContain("stance:standing", withPreset);
    }

    [Fact]
    public void Build_TagsAppliedPresetsByTheWordInTheirKey()
    {
        var tags = RenderTagBuilder.Build(new RenderTagRequest
        {
            AppliedPresets =
            [
                new AppliedImagePreset(ImagePresetAxis.Expression, "image.preset.expression.laughing", "…"),
                new AppliedImagePreset(ImagePresetAxis.Lighting, "image.preset.lighting.indoor-dim", "…")
            ]
        });

        Assert.Contains("expression:laughing", tags);
        Assert.Contains("lighting:indoor-dim", tags);
    }

    [Fact]
    public void Build_TagsSceneLorasByTheCatalogsOwnPurpose()
    {
        var tags = RenderTagBuilder.Build(new RenderTagRequest
        {
            SceneLoras = [new ResolvedSceneLora("krea2_nsfw_v4_v43exp.safetensors", 0.7, "Krea2 NSFW unlock")]
        });

        Assert.Contains("scene-lora:krea2-nsfw-unlock", tags);
    }

    [Fact]
    public void Build_TagsASceneLoraWithNoRecordedPurposeByItsFileStem()
    {
        var tags = RenderTagBuilder.Build(new RenderTagRequest
        {
            SceneLoras = [new ResolvedSceneLora("cowgirl_act_v2.safetensors", 0.6)]
        });

        Assert.Contains("scene-lora:cowgirl-act-v2", tags);
    }

    [Fact]
    public void Build_OfARenderWhoseModelNameWasNotResolved_DeclaresNoModelTag()
    {
        // The render knows the model it loaded — a checkpoint file name — but no registered DISPLAY NAME. Neither the
        // file name nor the registration's GUID is substituted: a GUID looks like provenance while finding nothing,
        // and the file name is not the word the model is called by. The honest record of an unresolved name is NO tag.
        var tags = RenderTagBuilder.Build(new RenderTagRequest
        {
            DeclaredTags = [],
            AssetType = SceneAssetType.Character,
            AssetName = "Becky"
        });

        Assert.Equal(["character:becky"], tags);
        Assert.DoesNotContain(tags, tag => tag.StartsWith("model:", StringComparison.Ordinal));
    }

    [Fact]
    public void Build_OfARenderWithNothingToSay_IsEmptyRatherThanAPlaceholder()
        => Assert.Empty(RenderTagBuilder.Build(new RenderTagRequest()));

    /// <summary>
    /// The carry-over rule for a LOADED image's tags: ALL of them ride into the next render as declared facts, and
    /// the render's own facts win their axis — a declared tag on an axis the render states (the model it runs, the
    /// pose it binds) is replaced by the fresh value, while a tag on an axis the render does NOT state (a hand-added
    /// pose tag on a reload whose recipe recorded no pose, a suite position, the source) survives.
    /// </summary>
    [Fact]
    public void Build_TheRenderStatedFactsWinTheirAxis_TheRestOfTheDeclaredTagsSurvive()
    {
        var tags = RenderTagBuilder.Build(new RenderTagRequest
        {
            // The reload's carried tags: the OLD render's model and pose, plus hand-added curation the recipe
            // cannot restate.
            DeclaredTags =
            [
                "model:old-model",
                "pose:cat",
                "stance:all-fours",
                "rating:nsfw",
                "set:pose-vocabulary",
                "source:composer"
            ],
            // The new render states its own model — and no pose at all (the recipe recorded none).
            ModelDisplayName = "new model"
        });

        // The fresh model replaces the carried one — one model tag, not two.
        Assert.Contains("model:new-model", tags);
        Assert.DoesNotContain(tags, tag => tag.StartsWith("model:old", StringComparison.Ordinal));

        // The hand-added pose curation survives: the render stated no pose, so nothing replaces it.
        Assert.Contains("pose:cat", tags);
        Assert.Contains("stance:all-fours", tags);
        Assert.Contains("rating:nsfw", tags);
        Assert.Contains("set:pose-vocabulary", tags);
        Assert.Contains("source:composer", tags);
    }

    [Fact]
    public void Build_TheOwnerDerivationStandsDown_WhenTheCallerAlreadyDeclaredTheAxis()
    {
        // The composer states the SUBJECT's character; the container's own name must not sit beside it as a second
        // character tag.
        var tags = RenderTagBuilder.Build(new RenderTagRequest
        {
            DeclaredTags = ["character:becky", "source:composer"],
            AssetName = "Becky poses",
            AssetType = SceneAssetType.CharacterPoses
        });

        Assert.Equal(["character:becky", "source:composer"], tags);
    }

    [Fact]
    public void Build_TheOwnerDerivationFires_WhenTheCallerDeclaredNoCharacter()
    {
        var tags = RenderTagBuilder.Build(new RenderTagRequest
        {
            AssetName = "Becky poses",
            AssetType = SceneAssetType.CharacterPoses
        });

        Assert.Equal(["character:becky-poses"], tags);
    }

    private static PosePreset Pose() => new()
    {
        Id = "preset-1",
        Name = "Kneeling Front",
        Category = "kneeling",
        LibraryId = "library-1",
        Stance = PoseStance.Kneeling,
        Direction = PoseFacingDirection.Front,
        CameraAngle = PoseCameraAngle.EyeLevel,
        ContentRating = PoseContentRating.Nsfw
    };
}
