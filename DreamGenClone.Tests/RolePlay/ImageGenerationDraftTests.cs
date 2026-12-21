using System.Text.Json;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Application.RolePlay.ImageStep;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// Reading an existing image's own settings back so a result can be reproduced or varied.
///
/// <para>
/// Read from the image ROW, and specifically from the shape <c>SceneAssetGenerationJobHandler</c> WRITES when the bytes
/// arrive - it rewrites <c>AssociationMetadataJson</c> on completion, so the enqueue payload's shape is not what a
/// finished image carries. Each field is taken from the one place that owns it, and a field the row never recorded
/// stays null: substituting anything would make a reproduction silently differ from the original, which is the single
/// thing this exists to prevent.
/// </para>
/// </summary>
public sealed class ImageGenerationDraftTests
{
    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    [Fact]
    public void FromImage_ReadsWhatTheRenderRecorded()
    {
        var image = new SceneAssetImage
        {
            Id = "image-1",
            AssetId = "asset-1",
            Prompt = "a woman on a bed, warm light",
            Seed = 20311,
            NegativePrompt = "deformed, bad anatomy",
            AssociationMetadataJson = HandlerMetadata(
                compiledPrompt: "a photorealistic scene of a woman on a bed",
                requestedModelId: "biglust",
                imageSize: "1024x1024",
                negativePrompt: "deformed, bad anatomy",
                referenceApplicationsJson: null)
        };

        var draft = ImageGenerationDraft.FromImage(image);

        // An image that recorded no operator input reports the row's Prompt column: for a prompt written by hand, that
        // column IS the description, so "Your input" comes back as what the operator wrote.
        Assert.Equal("a woman on a bed, warm light", draft.UserInput);
        Assert.Equal("a photorealistic scene of a woman on a bed", draft.CompiledPrompt);
        Assert.Equal("biglust", draft.ModelId);
        Assert.Equal("1024x1024", draft.ImageSize);
        Assert.Equal("deformed, bad anatomy", draft.NegativePrompt);
        Assert.Equal(20311, draft.Seed);
        Assert.Empty(draft.Bindings);
        Assert.True(draft.HasAnythingToLoad);
    }

    [Fact]
    public void FromImage_ReadsTheOperatorsOwnWordsBackInsteadOfTheGeneratedPrompt()
    {
        var image = new SceneAssetImage
        {
            Id = "image-3",
            AssetId = "asset-1",
            // What RENDERS: a compiler authored this, so the row holds model-ready text, not a description.
            Prompt = "score_9, photorealistic, a maintenance shed at dusk",
            PromptCompilerId = "asset-prompt-compiler",
            AssociationMetadataJson = HandlerMetadata(
                compiledPrompt: "score_9, photorealistic, a maintenance shed at dusk",
                requestedModelId: "juggernaut-xl",
                imageSize: "1024x1024",
                negativePrompt: null,
                referenceApplicationsJson: null,
                userInput: "a maintenance shed at dusk")
        };

        var draft = ImageGenerationDraft.FromImage(image);

        // The operator's words, so the round-trip fills "Your input" with what they wrote rather than with the prompt
        // the compiler made from it.
        Assert.Equal("a maintenance shed at dusk", draft.UserInput);
        Assert.Equal("score_9, photorealistic, a maintenance shed at dusk", draft.CompiledPrompt);
    }

    [Fact]
    public void FromImage_ReadsBackTheBindingsTheRenderCarried()
    {
        var bindings = new List<ReferenceApplicationSelection>
        {
            new()
            {
                ElementKey = "Identity",
                SemanticRole = "identity",
                Kind = "Face",
                Strategy = "NativeMultiReference",
                IdentityPackId = "pack-1",
                ReferenceAssetId = "asset-image-1"
            }
        };

        var image = new SceneAssetImage
        {
            Id = "image-2",
            AssetId = "asset-1",
            Prompt = "a woman",
            AssociationMetadataJson = HandlerMetadata(
                compiledPrompt: null,
                requestedModelId: "qwen-image-2.1",
                imageSize: null,
                negativePrompt: null,
                referenceApplicationsJson: JsonSerializer.Serialize(bindings, WebJson))
        };

        var draft = ImageGenerationDraft.FromImage(image);

        var binding = Assert.Single(draft.Bindings);
        Assert.Equal("Face", binding.Kind);
        Assert.Equal("pack-1", binding.IdentityPackId);
        Assert.Equal("asset-image-1", binding.ReferenceAssetId);
    }

    /// <summary>
    /// An image that recorded nothing loadable reports nulls rather than a substitute, and says so - an uploaded
    /// image and a pre-metadata row are both legitimate and neither has a prompt to reproduce.
    /// </summary>
    [Fact]
    public void FromImage_LeavesUnrecordedFieldsNull()
    {
        var image = new SceneAssetImage { Id = "image-3", AssetId = "asset-1" };

        var draft = ImageGenerationDraft.FromImage(image);

        Assert.Null(draft.UserInput);
        Assert.Null(draft.CompiledPrompt);
        Assert.Null(draft.ModelId);
        Assert.Null(draft.ImageSize);
        Assert.Null(draft.Seed);
        Assert.Empty(draft.Bindings);
        Assert.Empty(draft.SceneLoras);
        Assert.Empty(draft.AppliedPresets);
        Assert.False(draft.HasAnythingToLoad);
    }

    /// <summary>Unreadable provenance is the same fact as absent provenance for a read-back, not an error to surface.</summary>
    [Fact]
    public void FromImage_TreatsUnreadableMetadataAsUnrecorded()
    {
        var image = new SceneAssetImage
        {
            Id = "image-4",
            AssetId = "asset-1",
            Prompt = "a woman",
            AssociationMetadataJson = "{ this is not json",
            ModelSnapshotJson = "also not json"
        };

        var draft = ImageGenerationDraft.FromImage(image);

        Assert.Equal("a woman", draft.UserInput);
        Assert.Null(draft.CompiledPrompt);
        Assert.Null(draft.ModelId);
        Assert.Empty(draft.Bindings);
    }

    /// <summary>A blank binding list is stored as an empty string by the enqueue path, which is not a parse failure.</summary>
    [Fact]
    public void FromImage_ToleratesABlankBindingSet()
    {
        var image = new SceneAssetImage
        {
            Id = "image-5",
            AssetId = "asset-1",
            AssociationMetadataJson = HandlerMetadata(
                compiledPrompt: "a prompt",
                requestedModelId: "biglust",
                imageSize: "1024x1024",
                negativePrompt: null,
                referenceApplicationsJson: string.Empty)
        };

        var draft = ImageGenerationDraft.FromImage(image);

        Assert.Empty(draft.Bindings);
        Assert.Equal("a prompt", draft.CompiledPrompt);
    }

    /// <summary>
    /// The conditioning comes back too, not just the prompt (B-140 FR-11). "Load this image's settings" used to restore
    /// the text and the references while dropping the pose, both LoRA kinds and the presets that shaped the render — so
    /// the reproduction it promised was of a different image.
    /// </summary>
    [Fact]
    public void FromImage_ReadsBackThePoseBothLoraKindsAndTheAppliedPresets()
    {
        var image = new SceneAssetImage
        {
            Id = "image-6",
            AssetId = "asset-1",
            Prompt = "kneeling on a bed",
            AssociationMetadataJson = JsonSerializer.Serialize(new
            {
                semanticDescription = "kneeling on a bed",
                compiledPrompt = "a photorealistic scene of a woman kneeling on a bed",
                requestedModelId = "qwen-image-2.1",
                imageSize = "1024x1024",
                posePresetId = "preset-kneel-1",
                poseSkeletonRelativePath = "poses/kneel-1.png",
                characterLoras = new[]
                {
                    new DreamGenClone.Web.Application.RolePlay.Models.SceneImageCharacterLoraSelection
                    {
                        ArtifactId = "artifact-becky-v3",
                        Strength = 0.85
                    }
                },
                sceneLoras = new[]
                {
                    new DreamGenClone.Domain.ModelManager.ResolvedSceneLora(
                        "krea2_nsfw_v4_v43exp.safetensors", 0.7, "Krea2 NSFW unlock")
                },
                appliedPresets = new[]
                {
                    new DreamGenClone.Web.Application.RolePlay.Models.AppliedImagePreset(
                        ImagePresetAxis.Expression,
                        "image.preset.expression.laughing",
                        "She is laughing, eyes crinkled.")
                }
            }, WebJson)
        };

        var draft = ImageGenerationDraft.FromImage(image);

        Assert.Equal("preset-kneel-1", draft.PosePresetId);
        Assert.Equal("poses/kneel-1.png", draft.PoseSkeletonRelativePath);

        var characterLora = Assert.Single(draft.CharacterLoras);
        Assert.Equal("artifact-becky-v3", characterLora.ArtifactId);
        Assert.Equal(0.85, characterLora.Strength);

        var sceneLora = Assert.Single(draft.SceneLoras);
        Assert.Equal("krea2_nsfw_v4_v43exp.safetensors", sceneLora.FileName);
        Assert.Equal(0.7, sceneLora.Strength);

        var preset = Assert.Single(draft.AppliedPresets);
        Assert.Equal(ImagePresetAxis.Expression, preset.Axis);
        Assert.Equal("image.preset.expression.laughing", preset.Key);
        Assert.Equal("She is laughing, eyes crinkled.", preset.Clause);
        Assert.True(preset.IsComplete);
    }

    [Fact]
    public void FromImage_ReadsBackTheCharacterReferencesAPlaygroundRunRecorded()
    {
        // A POSE-SUITE run records its character references on the payload — pack id and asset id, face and body —
        // rather than as reference applications. An image whose recipe lives only in those fields must still load as
        // one that had a character in it, or "load this image's settings" reproduces the prompt and drops the identity.
        var image = new SceneAssetImage
        {
            Id = "image-8",
            AssetId = "asset-1",
            Prompt = "a naked woman kneeling",
            AssociationMetadataJson = JsonSerializer.Serialize(new
            {
                requestedModelId = "qwen-image-2.1",
                imageSize = "1024x1024",
                identityPackId = "pack-1",
                identityFaceAssetId = "face-Front",
                bodyReferencePackId = "pack-1",
                bodyReferenceAssetId = "body-Front-Unclothed"
            }, WebJson)
        };

        var draft = ImageGenerationDraft.FromImage(image);

        Assert.Equal("pack-1", draft.IdentityPackId);
        Assert.Equal("face-Front", draft.IdentityFaceAssetId);
        Assert.Equal("pack-1", draft.BodyReferencePackId);
        Assert.Equal("body-Front-Unclothed", draft.BodyReferenceAssetId);
        Assert.True(draft.HasAnythingToLoad);
    }

    /// <summary>
    /// A row that recorded no conditioning loads as EMPTY collections and no pose, which is a distinguishable fact from
    /// a population: the panel then leaves those pickers as the operator left them rather than clearing a character LoRA
    /// somebody had just chosen.
    /// </summary>
    [Fact]
    public void FromImage_WithNoConditioningRecorded_ReadsEmptyCollections()
    {
        var image = new SceneAssetImage
        {
            Id = "image-7",
            AssetId = "asset-1",
            Prompt = "a woman",
            AssociationMetadataJson = HandlerMetadata(
                compiledPrompt: null,
                requestedModelId: "biglust",
                imageSize: null,
                negativePrompt: null,
                referenceApplicationsJson: null)
        };

        var draft = ImageGenerationDraft.FromImage(image);

        Assert.Null(draft.PosePresetId);
        Assert.Null(draft.PoseSkeletonRelativePath);
        Assert.Empty(draft.CharacterLoras);
        Assert.Empty(draft.SceneLoras);
        Assert.Empty(draft.AppliedPresets);
    }

    /// <summary>
    /// The "use as reference" command's rule, stated once on the draft: the reload drops the recipe's own reference
    /// for the slot the command fills — as a binding, and (for the body) as the identity build — so the selected image
    /// always wins that slot instead of fighting the reference the image was created with. The plain "load this
    /// prompt" keeps the recipe verbatim; only the command that NAMES a slot drops it.
    /// </summary>
    [Fact]
    public void WithoutSlotReferences_Body_DropsTheBodyBindingAndTheIdentityBuild_KeepsEverythingElse()
    {
        var draft = ImageGenerationDraft.FromImage(ImageWithBindings(
            bindings: [SlotBinding(ImageStepSlotKind.Body), SlotBinding(ImageStepSlotKind.Face), SlotBinding(ImageStepSlotKind.Location)],
            identityPackId: "pack-1",
            identityFaceAssetId: "face-asset-1",
            bodyReferencePackId: "body-pack-1",
            bodyReferenceAssetId: "body-asset-1"));

        var filtered = draft.WithoutSlotReferences(ImageStepSlotKind.Body);

        // The body binding is gone; the face and the location survive.
        Assert.DoesNotContain(filtered.Bindings, binding => string.Equals(binding.Kind, nameof(ImageStepSlotKind.Body), StringComparison.Ordinal));
        Assert.Contains(filtered.Bindings, binding => string.Equals(binding.Kind, nameof(ImageStepSlotKind.Face), StringComparison.Ordinal));
        Assert.Contains(filtered.Bindings, binding => string.Equals(binding.Kind, nameof(ImageStepSlotKind.Location), StringComparison.Ordinal));

        // The identity build — the body's OTHER channel — is dropped with it, or the restore would re-bind the pack
        // build right after the binding was dropped.
        Assert.Null(filtered.BodyReferencePackId);
        Assert.Null(filtered.BodyReferenceAssetId);

        // Everything else survives verbatim.
        Assert.Equal("pack-1", filtered.IdentityPackId);
        Assert.Equal("face-asset-1", filtered.IdentityFaceAssetId);
        Assert.Equal(20311, filtered.Seed);
    }

    [Fact]
    public void WithoutSlotReferences_Body_DropsTheIdentityBuild_EvenWithoutABodyBinding()
    {
        // A recipe can carry its body reference ONLY as the identity build (no Body binding at all) — the drop is
        // about the slot, not about one shape the reference happened to travel in.
        var filtered = ImageGenerationDraft.FromImage(ImageWithBindings(bodyReferencePackId: "body-pack-1", bodyReferenceAssetId: "body-asset-1"))
            .WithoutSlotReferences(ImageStepSlotKind.Body);

        Assert.Empty(filtered.Bindings);
        Assert.Null(filtered.BodyReferencePackId);
        Assert.Null(filtered.BodyReferenceAssetId);
    }

    /// <summary>
    /// ALL the tags a loaded image carries ride into the composition's declared tags — the operator's hand edits (a
    /// pose tag on an image whose recipe recorded no pose), a suite position, the source. The tag builder's axis rule
    /// decides what survives beside the new render's own facts, which is what keeps a reload from creating duplicate
    /// or stale tags.
    /// </summary>
    [Fact]
    public void FromImage_CarriesAllTheImageSTags()
    {
        var image = new SceneAssetImage
        {
            Id = "image-1",
            AssetId = "asset-1",
            Prompt = "a woman on a bed, warm light",
            TagsJson = JsonSerializer.Serialize(new[]
            {
                "character:becky",
                "source:composer",
                "scene-lora:nsfw-posture-v3-2-1",
                "model:qwen-image-2-1-noct-q-uncensored-local-comfyui",
                "pose:cat",
                "stance:all-fours",
                "rating:nsfw",
                "direction:profile-left",
                "set:pose-vocabulary"
            }, WebJson)
        };

        var draft = ImageGenerationDraft.FromImage(image);

        // Every tag, verbatim — the axis rule that decides what survives is the builder's, not the draft's.
        Assert.Equal(
            new[]
            {
                "character:becky",
                "source:composer",
                "scene-lora:nsfw-posture-v3-2-1",
                "model:qwen-image-2-1-noct-q-uncensored-local-comfyui",
                "pose:cat",
                "stance:all-fours",
                "rating:nsfw",
                "direction:profile-left",
                "set:pose-vocabulary"
            },
            draft.DeclaredTags);
    }

    [Fact]
    public void WithoutSlotReferences_Location_DropsOnlyTheLocationBinding()
    {        var filtered = ImageGenerationDraft.FromImage(ImageWithBindings(
                bindings: [SlotBinding(ImageStepSlotKind.Location), SlotBinding(ImageStepSlotKind.Face)],
                bodyReferencePackId: "body-pack-1",
                bodyReferenceAssetId: "body-asset-1"))
            .WithoutSlotReferences(ImageStepSlotKind.Location);

        Assert.DoesNotContain(filtered.Bindings, binding => string.Equals(binding.Kind, nameof(ImageStepSlotKind.Location), StringComparison.Ordinal));
        Assert.Contains(filtered.Bindings, binding => string.Equals(binding.Kind, nameof(ImageStepSlotKind.Face), StringComparison.Ordinal));

        // The identity build is a BODY channel — untouched by a location command.
        Assert.Equal("body-pack-1", filtered.BodyReferencePackId);
        Assert.Equal("body-asset-1", filtered.BodyReferenceAssetId);
    }

    private static SceneAssetImage ImageWithBindings(
        ReferenceApplicationSelection[]? bindings = null,
        string? identityPackId = null,
        string? identityFaceAssetId = null,
        string? bodyReferencePackId = null,
        string? bodyReferenceAssetId = null)
    {
        var metadata = HandlerMetadata(
            compiledPrompt: "a photorealistic scene",
            requestedModelId: "model-42",
            imageSize: "1024x1024",
            negativePrompt: null,
            referenceApplicationsJson: bindings is { Length: > 0 }
                ? JsonSerializer.Serialize(bindings, WebJson)
                : null);
        var withIdentity = metadata.TrimEnd('}')
            + $",\"identityPackId\":{(identityPackId is null ? "null" : $"\"{identityPackId}\"")}"
            + $",\"identityFaceAssetId\":{(identityFaceAssetId is null ? "null" : $"\"{identityFaceAssetId}\"")}"
            + $",\"bodyReferencePackId\":{(bodyReferencePackId is null ? "null" : $"\"{bodyReferencePackId}\"")}"
            + $",\"bodyReferenceAssetId\":{(bodyReferenceAssetId is null ? "null" : $"\"{bodyReferenceAssetId}\"")}"
            + "}";
        return new SceneAssetImage
        {
            Id = "image-1",
            AssetId = "asset-1",
            Prompt = "a woman on a bed, warm light",
            Seed = 20311,
            AssociationMetadataJson = withIdentity
        };
    }

    private static ReferenceApplicationSelection SlotBinding(ImageStepSlotKind slotKind) => new()
    {
        ElementKey = slotKind.ToString(),
        Kind = slotKind.ToString(),
        SemanticRole = slotKind.ToString(),
        AssetType = SceneAssetType.Character,
        Strategy = "NativeMultiReference"
    };

    /// <summary>
    /// Mirrors the handler's own anonymous object, property names included, so this test fails if the stored shape
    /// changes rather than silently reading nothing.
    /// </summary>
    private static string HandlerMetadata(
        string? compiledPrompt,
        string? requestedModelId,
        string? imageSize,
        string? negativePrompt,
        string? referenceApplicationsJson,
        string? userInput = null) =>
        JsonSerializer.Serialize(new
        {
            semanticDescription = "a woman on a bed",
            compiledPrompt,
            // Written by the handler when the enqueue payload carried the operator's own description.
            userInput,
            compilerId = "asset-prompt-compiler",
            compilerVersion = (string?)null,
            requestedModelId,
            imageSize,
            negativePrompt,
            seed = 20311,
            referenceApplicationsJson
        }, WebJson);
}
