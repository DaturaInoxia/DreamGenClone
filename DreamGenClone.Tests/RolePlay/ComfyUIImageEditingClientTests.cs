using System.Text.Json.Nodes;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Infrastructure.Models;

namespace DreamGenClone.Tests.RolePlay;

public sealed class ComfyUIImageEditingClientTests
{
    private static ResolvedImageEditorModel Resolve(ImageEditorGraphKind? graphKind = null) => new(
        ComfyUiUrl: "https://qwen.example.test",
        ProviderTimeoutSeconds: 120,
        ApiKeyEncrypted: null,
        ModelIdentifier: "qwen-image-edit-2511",
        ProviderName: "Qwen ComfyUI",
        ContentPolicy: ImageContentPolicy.AdultAllowed,
        DiffusionModel: "qwen_image_edit_2511_fp8mixed.safetensors",
        TextEncoder: "qwen_2.5_vl_7b_fp8_scaled.safetensors",
        Vae: "qwen_image_vae.safetensors",
        Steps: 40,
        Cfg: 4.0,
        Sampler: "euler",
        Scheduler: "simple",
        Denoise: 1.0,
        AuraFlowShift: 3.1,
        CfgNormStrength: 1.0,
        GraphKind: graphKind);

    [Fact]
    public void BuildResolvedWorkflow_SplitUnetGraph_EmitsSeparateLoaderGraph()
    {
        var workflow = ComfyUIImageEditingClient.BuildResolvedWorkflow(
            Resolve(ImageEditorGraphKind.SplitUnet),
            "input/source.png",
            "Move only the hand to the center of the shirt-covered chest.");
        var json = workflow.ToJsonString();

        Assert.Contains("UNETLoader", json, StringComparison.Ordinal);
        Assert.DoesNotContain("CheckpointLoaderSimple", json, StringComparison.Ordinal);
    }

    /// <summary>
    /// A REGION changes the sampler's STARTING LATENT to one that encodes the source under the mask (CASE-21). The
    /// encoder's own latent carries the source only as a REFERENCE, so without this swap the sampler regenerates the
    /// whole frame - which is exactly why a region named in the instruction cannot contain an edit (CASE-23, measured).
    /// The pixels are proved on a host; what a unit test can pin is the WIRING.
    /// </summary>
    [Fact]
    public void BuildResolvedWorkflow_Qwen21WithARegion_StartsTheSamplerFromAMaskedLatent()
    {
        var mask = new ImageEditingMask(Stream.Null, "region.png", "sha256-region", GrowMaskBy: 12, FeatherPixels: 0);

        var json = ComfyUIImageEditingClient.BuildResolvedWorkflow(
            Resolve(ImageEditorGraphKind.QwenImage21Native) with { ResolutionBudget = 1024 },
            "source.png",
            "Change the shirt to bright red.",
            referenceImageNames: null,
            maskImageName: "region.png",
            mask: mask).ToJsonString();

        Assert.Contains("\"LoadImageMask\"", json, StringComparison.Ordinal);
        // The region recipe is VAEEncode + SetLatentNoiseMask: the source's own encoding, with the sampler confined to
        // the mask. VAEEncodeForInpaint's grey inpaint fill bleeds across the mask boundary and is the visible seam
        // (085) - it must never come back.
        Assert.Contains("\"VAEEncode\"", json, StringComparison.Ordinal);
        Assert.Contains("\"SetLatentNoiseMask\"", json, StringComparison.Ordinal);
        Assert.DoesNotContain("VAEEncodeForInpaint", json, StringComparison.Ordinal);
        Assert.DoesNotContain("grow_mask_by", json, StringComparison.Ordinal);
        // The sampler now starts from the masked source latent instead of the encoder's output[2].
        Assert.Contains("\"latent_image\":[\"44\",0]", json, StringComparison.Ordinal);
        // The host FeatherMask node feathers the frame border, not an interior region, so it is never emitted.
        Assert.DoesNotContain("FeatherMask", json, StringComparison.Ordinal);
    }

    /// <summary>
    /// Feathering is baked into the mask at build time, so a feathered run reads the mask straight from
    /// LoadImageMask - no host FeatherMask node, because that node feathers the frame border and cannot soften an
    /// interior rectangle's edge.
    /// </summary>
    [Fact]
    public void BuildResolvedWorkflow_Qwen21WithFeather_ReadsTheBakedMaskWithNoHostFeatherNode()
    {
        var mask = new ImageEditingMask(Stream.Null, "region.png", "sha256-region", GrowMaskBy: 0, FeatherPixels: 24);

        var json = ComfyUIImageEditingClient.BuildResolvedWorkflow(
            Resolve(ImageEditorGraphKind.QwenImage21Native) with { ResolutionBudget = 1024 },
            "source.png",
            "Change the shirt to bright red.",
            referenceImageNames: null,
            maskImageName: "region.png",
            mask: mask).ToJsonString();

        Assert.Contains("\"mask\":[\"40\",0]", json, StringComparison.Ordinal);
        Assert.DoesNotContain("FeatherMask", json, StringComparison.Ordinal);
    }

    /// <summary>
    /// Outpaint (CASE-24) carries non-zero pads: the source is padded with ImagePadForOutpaint before it is encoded,
    /// so the sampler's latent has the larger canvas the mask (built at the padded size) describes.
    /// </summary>
    [Fact]
    public void BuildResolvedWorkflow_Qwen21WithOutpaint_PadsTheSourceAndUsesTheMask()
    {
        var mask = new ImageEditingMask(Stream.Null, "outpaint.png", "sha256-outpaint", GrowMaskBy: 0, FeatherPixels: 32, RightPad: 608);

        var json = ComfyUIImageEditingClient.BuildResolvedWorkflow(
            Resolve(ImageEditorGraphKind.QwenImage21Native) with { ResolutionBudget = 1024 },
            "source.png",
            "Extend the image to the right.",
            referenceImageNames: null,
            maskImageName: "outpaint.png",
            mask: mask).ToJsonString();

        Assert.Contains("\"ImagePadForOutpaint\"", json, StringComparison.Ordinal);
        Assert.Contains("\"pixels\":[\"43\",0]", json, StringComparison.Ordinal);
        Assert.Contains("\"right\":608", json, StringComparison.Ordinal);
        Assert.Contains("\"mask\":[\"40\",0]", json, StringComparison.Ordinal);
    }

    /// <summary>No region means the proven whole-frame edit, byte for byte.</summary>
    [Fact]
    public void BuildResolvedWorkflow_Qwen21WithoutARegion_KeepsTheEncoderLatent()
    {
        var json = ComfyUIImageEditingClient.BuildResolvedWorkflow(
            Resolve(ImageEditorGraphKind.QwenImage21Native) with { ResolutionBudget = 1024 },
            "source.png",
            "Change the shirt to bright red.").ToJsonString();

        Assert.Contains("\"latent_image\":[\"6\",2]", json, StringComparison.Ordinal);
        Assert.DoesNotContain("VAEEncodeForInpaint", json, StringComparison.Ordinal);
        Assert.DoesNotContain("SetLatentNoiseMask", json, StringComparison.Ordinal);
        Assert.DoesNotContain("VAEEncode", json, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confinement exists in ONE graph. Emitting a graph that ignores the region would come back as a whole-frame edit
    /// that looks exactly like a leak, so the refusal names the fix instead.
    /// </summary>
    [Fact]
    public void BuildResolvedWorkflow_RegionOnANonQwen21Graph_IsRefusedNamingTheFix()
    {
        var mask = new ImageEditingMask(Stream.Null, "region.png", "sha256-region", GrowMaskBy: 0, FeatherPixels: 0);

        var exception = Assert.Throws<InvalidOperationException>(() =>
        {
            _ = ComfyUIImageEditingClient.BuildResolvedWorkflow(
                Resolve(ImageEditorGraphKind.MergedCheckpoint),
                "source.png",
                "Change the shirt to bright red.",
                referenceImageNames: null,
                maskImageName: "region.png",
                mask: mask);
        });

        Assert.Contains("Qwen-Image-2.1", exception.Message, StringComparison.Ordinal);
        Assert.Contains("Editor Graph", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// A merged checkpoint (for example Qwen-Rapid-AIO-NSFW-v23 on a local ComfyUI host or the RunPod
    /// serverless endpoint) bundles model+clip+vae, so the graph must load it with
    /// <c>CheckpointLoaderSimple</c> and use that checkpoint's own sampler settings.
    /// </summary>
    [Fact]
    public void BuildResolvedWorkflow_MergedCheckpointGraph_EmitsCheckpointLoaderGraphWithResolvedSettings()
    {
        var model = Resolve(ImageEditorGraphKind.MergedCheckpoint) with
        {
            DiffusionModel = "Qwen-Rapid-AIO-NSFW-v23.safetensors",
            Steps = 8,
            Cfg = 1.0,
            Sampler = "euler_ancestral",
            Scheduler = "beta"
        };

        var workflow = ComfyUIImageEditingClient.BuildResolvedWorkflow(
            model,
            "input/source.png",
            "The man is now looking down.");
        var json = workflow.ToJsonString();
        var sampler = workflow["3"]!["inputs"]!.AsObject();

        Assert.Contains("CheckpointLoaderSimple", json, StringComparison.Ordinal);
        Assert.Contains("Qwen-Rapid-AIO-NSFW-v23.safetensors", json, StringComparison.Ordinal);
        Assert.DoesNotContain("UNETLoader", json, StringComparison.Ordinal);
        Assert.DoesNotContain("CLIPLoader", json, StringComparison.Ordinal);
        Assert.Equal(8, sampler["steps"]!.GetValue<int>());
        Assert.Equal(1.0, sampler["cfg"]!.GetValue<double>());
        Assert.Equal("euler_ancestral", sampler["sampler_name"]!.GetValue<string>());
        Assert.Equal("beta", sampler["scheduler"]!.GetValue<string>());
    }

    /// <summary>
    /// An editor LoRA affects BOTH the diffusion model and the CLIP, so the LoraLoader must feed the
    /// sampler branch AND both text encodes. Wiring only the model branch would silently apply the LoRA
    /// to the image path alone and leave the text conditioning unmodified.
    /// </summary>
    [Fact]
    public void BuildResolvedWorkflow_MergedCheckpointWithLora_RewiresModelAndBothClipBranches()
    {
        var model = Resolve(ImageEditorGraphKind.MergedCheckpoint) with
        {
            DiffusionModel = "Qwen-Rapid-AIO-NSFW-v23.safetensors",
            LoraName = "QwenEdit2511_AllIncludedGay_v2.safetensors",
            LoraStrength = 0.8
        };

        var workflow = ComfyUIImageEditingClient.BuildResolvedWorkflow(
            model,
            "input/source.png",
            "The man is now looking down.");

        var lora = workflow["17"]!.AsObject();
        Assert.Equal("LoraLoader", lora["class_type"]!.GetValue<string>());
        var loraInputs = lora["inputs"]!.AsObject();
        Assert.Equal("QwenEdit2511_AllIncludedGay_v2.safetensors", loraInputs["lora_name"]!.GetValue<string>());
        Assert.Equal(0.8, loraInputs["strength_model"]!.GetValue<double>());
        Assert.Equal(0.8, loraInputs["strength_clip"]!.GetValue<double>());
        Assert.Equal("16", loraInputs["model"]!.AsArray()[0]!.GetValue<string>());
        Assert.Equal("16", loraInputs["clip"]!.AsArray()[0]!.GetValue<string>());

        Assert.Equal("17", workflow["5"]!["inputs"]!["model"]!.AsArray()[0]!.GetValue<string>());
        Assert.Equal("17", workflow["6"]!["inputs"]!["clip"]!.AsArray()[0]!.GetValue<string>());
        Assert.Equal("17", workflow["7"]!["inputs"]!["clip"]!.AsArray()[0]!.GetValue<string>());
    }

    [Fact]
    public void BuildResolvedWorkflow_SplitUnetWithLora_RewiresUnetAndClipLoader()
    {
        var model = Resolve(ImageEditorGraphKind.SplitUnet) with
        {
            LoraName = "QwenEdit2511_AllIncludedGay_v2.safetensors",
            LoraStrength = 1.0
        };

        var workflow = ComfyUIImageEditingClient.BuildResolvedWorkflow(
            model,
            "input/source.png",
            "The man is now looking down.");

        var loraInputs = workflow["17"]!["inputs"]!.AsObject();
        Assert.Equal("4", loraInputs["model"]!.AsArray()[0]!.GetValue<string>());
        Assert.Equal("10", loraInputs["clip"]!.AsArray()[0]!.GetValue<string>());
        Assert.Equal("17", workflow["5"]!["inputs"]!["model"]!.AsArray()[0]!.GetValue<string>());
        Assert.Equal("17", workflow["6"]!["inputs"]!["clip"]!.AsArray()[0]!.GetValue<string>());
    }

    /// <summary>No configured LoRA must mean no node at all, never a defaulted weight.</summary>
    [Fact]
    public void BuildResolvedWorkflow_WithoutLora_EmitsNoLoraNode()
    {
        var workflow = ComfyUIImageEditingClient.BuildResolvedWorkflow(
            Resolve(ImageEditorGraphKind.MergedCheckpoint),
            "input/source.png",
            "Change only the shirt to red.");

        Assert.DoesNotContain("LoraLoader", workflow.ToJsonString(), StringComparison.Ordinal);
        Assert.Null(workflow["17"]);
    }

    /// <summary>A LoRA name with no strength must fail fast rather than inventing a weight.</summary>
    [Fact]
    public void BuildResolvedWorkflow_LoraNameWithoutStrength_FailsFast()
    {
        var model = Resolve(ImageEditorGraphKind.MergedCheckpoint) with
        {
            LoraName = "QwenEdit2511_AllIncludedGay_v2.safetensors"
        };

        var exception = Assert.Throws<InvalidOperationException>(() =>
            ComfyUIImageEditingClient.BuildResolvedWorkflow(
                model,
                "input/source.png",
                "Change only the shirt to red."));

        Assert.Contains("without a strength", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildResolvedWorkflow_UnconfiguredGraph_FailsFastWithoutGuessing()
    {
        var exception = Assert.Throws<InvalidOperationException>(() =>
            ComfyUIImageEditingClient.BuildResolvedWorkflow(
                Resolve(),
                "input/source.png",
                "Change only the shirt to red."));

        Assert.Contains("Editor Graph", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void GraphKindPersistence_RoundTripsKnownValuesAndRejectsUnknown()
    {
        Assert.Null(ImageEditorGraphKinds.ParseOrNull(null));
        Assert.Null(ImageEditorGraphKinds.ParseOrNull("  "));
        Assert.Equal(ImageEditorGraphKind.SplitUnet, ImageEditorGraphKinds.ParseOrNull("SplitUnet"));
        Assert.Equal(ImageEditorGraphKind.MergedCheckpoint, ImageEditorGraphKinds.ParseOrNull(" MergedCheckpoint "));
        Assert.Equal("SplitUnet", ImageEditorGraphKinds.ToPersistedValue(ImageEditorGraphKind.SplitUnet));
        Assert.Equal("MergedCheckpoint", ImageEditorGraphKinds.ToPersistedValue(ImageEditorGraphKind.MergedCheckpoint));
        Assert.Throws<InvalidOperationException>(() => ImageEditorGraphKinds.ParseOrNull("Split"));
    }

    [Fact]
    public void BuildWorkflow_UsesOnlyResolvedQwenArtifactsAndSamplerSettings()
    {
        var workflow = ComfyUIImageEditingClient.BuildWorkflow(
            Resolve(),
            "input/source.png",
            "Move only the hand to the center of the shirt-covered chest.");
        var json = workflow.ToJsonString();

        Assert.Contains("input/source.png", json, StringComparison.Ordinal);
        Assert.Contains("qwen_image_edit_2511_fp8mixed.safetensors", json, StringComparison.Ordinal);
        Assert.Contains("qwen_2.5_vl_7b_fp8_scaled.safetensors", json, StringComparison.Ordinal);
        Assert.Contains("qwen_image_vae.safetensors", json, StringComparison.Ordinal);
        Assert.Contains("\"steps\":40", json, StringComparison.Ordinal);
        Assert.Contains("\"cfg\":4", json, StringComparison.Ordinal);
        Assert.Contains("\"sampler_name\":\"euler\"", json, StringComparison.Ordinal);
        Assert.Contains("\"scheduler\":\"simple\"", json, StringComparison.Ordinal);
        Assert.Contains("\"denoise\":1", json, StringComparison.Ordinal);
        Assert.Contains("\"shift\":3.1", json, StringComparison.Ordinal);
        Assert.Contains("\"strength\":1", json, StringComparison.Ordinal);
        Assert.DoesNotContain("CheckpointLoaderSimple", json, StringComparison.Ordinal);
        Assert.DoesNotContain("CLIPSetLastLayer", json, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BuildWorkflow_BindsOrderedReferencesToBothEncoders(bool mergedCheckpoint)
    {
        var references = new[] { "becky-face.png", "dean-face.png" };
        var workflow = mergedCheckpoint
            ? ComfyUIImageEditingClient.BuildAioMergedCheckpointWorkflow(Resolve(), "composition.png", "Apply the approved faces.", references)
            : ComfyUIImageEditingClient.BuildWorkflow(Resolve(), "composition.png", "Apply the approved faces.", references);

        var positive = workflow["6"]!["inputs"]!.AsObject();
        var negative = workflow["7"]!["inputs"]!.AsObject();
        Assert.Equal(new JsonArray("20", 0).ToJsonString(), positive["image2"]!.ToJsonString());
        Assert.Equal(new JsonArray("21", 0).ToJsonString(), positive["image3"]!.ToJsonString());
        Assert.Equal(new JsonArray("20", 0).ToJsonString(), negative["image2"]!.ToJsonString());
        Assert.Equal(new JsonArray("21", 0).ToJsonString(), negative["image3"]!.ToJsonString());
        Assert.Equal("becky-face.png", workflow["20"]!["inputs"]!["image"]!.GetValue<string>());
        Assert.Equal("dean-face.png", workflow["21"]!["inputs"]!["image"]!.GetValue<string>());
        Assert.Equal(40, workflow["3"]!["inputs"]!["steps"]!.GetValue<int>());
        Assert.Equal(4, workflow["3"]!["inputs"]!["cfg"]!.GetValue<double>());
        Assert.Equal("euler", workflow["3"]!["inputs"]!["sampler_name"]!.GetValue<string>());
        Assert.Equal("simple", workflow["3"]!["inputs"]!["scheduler"]!.GetValue<string>());
        Assert.Equal(1, workflow["3"]!["inputs"]!["denoise"]!.GetValue<double>());
    }

    /// <summary>
    /// A picked scene LoRA must reach the EDIT graph, chained above the cache so the sampler reads its output. The
    /// files are model-only, so the text encode keeps reading CLIPLoader directly: <c>LoraLoader</c> would try to patch
    /// the 8B Qwen3-VL text encoder with nothing and report "lora key not loaded" for its clip half.
    /// </summary>
    [Fact]
    public void BuildResolvedWorkflow_Qwen21WithSceneLoras_ChainsThemAboveTheCache()
    {
        var model = Resolve(ImageEditorGraphKind.QwenImage21Native) with
        {
            ResolutionBudget = 1024,
            SceneLoras = [new ResolvedSceneLora("FELLATIO-v2.safetensors", 1.0, "oral act")]
        };

        var workflow = ComfyUIImageEditingClient.BuildResolvedWorkflow(model, "source.png", "Change the pose.");

        var sceneNode = workflow["20"]!;
        Assert.Equal("LoraLoaderModelOnly", sceneNode["class_type"]!.GetValue<string>());
        Assert.Equal("FELLATIO-v2.safetensors", sceneNode["inputs"]!["lora_name"]!.GetValue<string>());
        Assert.Equal(1.0, sceneNode["inputs"]!["strength_model"]!.GetValue<double>());
        Assert.Equal(new JsonArray("5", 0).ToJsonString(), sceneNode["inputs"]!["model"]!.ToJsonString());
        Assert.Equal(new JsonArray("20", 0).ToJsonString(), workflow["7"]!["inputs"]!["model"]!.ToJsonString());
        Assert.Equal(new JsonArray("3", 0).ToJsonString(), workflow["6"]!["inputs"]!["clip"]!.ToJsonString());
    }

    /// <summary>
    /// No selection is a CONFIGURED state: the graph must emit no scene loader at all, so an edit made without one is
    /// wired exactly as it was before edit-mode LoRA selection existed.
    /// </summary>
    [Fact]
    public void BuildResolvedWorkflow_Qwen21WithNoSceneLoras_EmitsNoSceneLoader()
    {
        var workflow = ComfyUIImageEditingClient.BuildResolvedWorkflow(
            Resolve(ImageEditorGraphKind.QwenImage21Native) with { ResolutionBudget = 1024 },
            "source.png",
            "Change the pose.");

        Assert.DoesNotContain("LoraLoaderModelOnly", workflow.ToJsonString(), StringComparison.Ordinal);
        Assert.Equal(new JsonArray("5", 0).ToJsonString(), workflow["7"]!["inputs"]!["model"]!.ToJsonString());
    }

    /// <summary>
    /// The per-model editor LoRA stays LAST, closest to the sampler: scene LoRAs describe content and the editor
    /// adapter describes the checkpoint's own behaviour, so the editor adapter must win where they overlap.
    /// </summary>
    [Fact]
    public void BuildResolvedWorkflow_Qwen21WithSceneLorasAndAnEditorLora_KeepsTheEditorAdapterLast()
    {
        var model = Resolve(ImageEditorGraphKind.QwenImage21Native) with
        {
            ResolutionBudget = 1024,
            SceneLoras = [new ResolvedSceneLora("nsfw-posture-v3.safetensors", 0.8, "pose")],
            LoraName = "Qwen-Image-2.1 NSFW Image EditV3.safetensors",
            LoraStrength = 0.8
        };

        var workflow = ComfyUIImageEditingClient.BuildResolvedWorkflow(model, "source.png", "Remove the shirt.");

        Assert.Equal(new JsonArray("5", 0).ToJsonString(),
            workflow["20"]!["inputs"]!["model"]!.ToJsonString());
        Assert.Equal(new JsonArray("20", 0).ToJsonString(),
            workflow["17"]!["inputs"]!["model"]!.ToJsonString());
        Assert.Equal(new JsonArray("17", 0).ToJsonString(),
            workflow["7"]!["inputs"]!["model"]!.ToJsonString());
    }

    /// <summary>
    /// The 2.1 native graph's editor adapters are model-only (QMA carries no text-encoder tensors), so the editor
    /// LoRA must be a <c>LoraLoaderModelOnly</c> and the text encode must keep reading CLIPLoader directly.
    /// </summary>
    [Fact]
    public void BuildResolvedWorkflow_Qwen21EditorLora_IsModelOnlyAndLeavesClipOnTheLoader()
    {
        var model = Resolve(ImageEditorGraphKind.QwenImage21Native) with
        {
            ResolutionBudget = 1024,
            LoraName = "qwen-image-2.1-qma-camera-angles.safetensors",
            LoraStrength = 1.0
        };

        var workflow = ComfyUIImageEditingClient.BuildResolvedWorkflow(
            model, "source.png", "<qma> front view eye-level shot medium shot");

        var lora = workflow["17"]!.AsObject();
        Assert.Equal("LoraLoaderModelOnly", lora["class_type"]!.GetValue<string>());
        var loraInputs = lora["inputs"]!.AsObject();
        Assert.Equal("qwen-image-2.1-qma-camera-angles.safetensors", loraInputs["lora_name"]!.GetValue<string>());
        Assert.Equal(1.0, loraInputs["strength_model"]!.GetValue<double>());
        Assert.False(loraInputs.ContainsKey("strength_clip"));
        Assert.Equal("5", loraInputs["model"]!.AsArray()[0]!.GetValue<string>());

        Assert.Equal("3", workflow["6"]!["inputs"]!["clip"]!.AsArray()[0]!.GetValue<string>());
        Assert.Equal("17", workflow["7"]!["inputs"]!["model"]!.AsArray()[0]!.GetValue<string>());
    }

    /// <summary>
    /// The chain is appended from the graph's own highest id, so it cannot overwrite the reference loaders (20+) or the
    /// confinement nodes (40/42/43). A hardcoded id here would replace identity inputs with LoRA loaders - the defect
    /// the generation client already fixed once.
    /// </summary>
    [Fact]
    public void BuildResolvedWorkflow_Qwen21WithSceneLoras_DoesNotOverwriteReferenceOrMaskNodes()
    {
        var mask = new ImageEditingMask(Stream.Null, "region.png", "sha256-region", GrowMaskBy: 12, FeatherPixels: 0);
        var model = Resolve(ImageEditorGraphKind.QwenImage21Native) with
        {
            ResolutionBudget = 1024,
            SceneLoras =
            [
                new ResolvedSceneLora("nsfw-posture-v3.safetensors", 0.8),
                new ResolvedSceneLora("qwen21_fullbody_pass2_3270473.safetensors", 1.0)
            ]
        };

        var workflow = ComfyUIImageEditingClient.BuildResolvedWorkflow(
            model,
            "source.png",
            "Change the pose.",
            referenceImageNames: ["becky-face.png", "dean-face.png"],
            maskImageName: "region.png",
            mask: mask);

        Assert.Equal("LoadImage", workflow["20"]!["class_type"]!.GetValue<string>());
        Assert.Equal("LoadImage", workflow["21"]!["class_type"]!.GetValue<string>());
        Assert.Equal("LoadImageMask", workflow["40"]!["class_type"]!.GetValue<string>());
        Assert.Equal("VAEEncode", workflow["42"]!["class_type"]!.GetValue<string>());
        Assert.Equal("SetLatentNoiseMask", workflow["44"]!["class_type"]!.GetValue<string>());

        // Highest existing node is 44 (the latent mask), so the chain starts at 45 and the sampler reads the LAST chain node.
        Assert.Equal("LoraLoaderModelOnly", workflow["45"]!["class_type"]!.GetValue<string>());
        Assert.Equal("LoraLoaderModelOnly", workflow["46"]!["class_type"]!.GetValue<string>());
        Assert.Equal(new JsonArray("45", 0).ToJsonString(), workflow["46"]!["inputs"]!["model"]!.ToJsonString());
        Assert.Equal(new JsonArray("46", 0).ToJsonString(), workflow["7"]!["inputs"]!["model"]!.ToJsonString());
    }

    /// <summary>
    /// A selection on a graph with no edit-mode LoRA wiring is REFUSED, not dropped: quietly rendering without it would
    /// produce an image nobody asked for and look exactly like success.
    /// </summary>
    [Fact]
    public void BuildResolvedWorkflow_WithSceneLorasOnAnUnsupportedGraph_Refuses()
    {
        var model = Resolve(ImageEditorGraphKind.SplitUnet) with
        {
            SceneLoras = [new ResolvedSceneLora("nsfw-posture-v3.safetensors", 0.8)]
        };

        var error = Assert.Throws<InvalidOperationException>(() =>
            ComfyUIImageEditingClient.BuildResolvedWorkflow(model, "source.png", "Change the pose."));

        Assert.Contains("scene LoRA", error.Message, StringComparison.OrdinalIgnoreCase);
    }
}