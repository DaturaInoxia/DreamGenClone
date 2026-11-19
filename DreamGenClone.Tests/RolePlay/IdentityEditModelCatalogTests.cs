using DreamGenClone.Application.ModelManager;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Web.Application.ModelManager;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// The identity pass runs on an EDITOR row, and a checkpoint's generation row and editor row are two registrations
/// on purpose. The catalogue is what lets the pass offer the identity-capable checkpoints and start on the one that
/// rendered the image, so these tests pin the two rules that matter: which rows are options at all, and which one is
/// the default. A face pass re-decodes the whole frame, so "the wrong checkpoint" is not a cosmetic difference.
/// </summary>
public sealed class IdentityEditModelCatalogTests
{
    private const string BaseArtifact = "qwen_image_2.1_int8_convrot.safetensors";
    private const string NoctArtifact = "noctQUncensoredRealismBuiltOn_v40Base_3260131.safetensors";
    private const string OmniArtifact = "qwen-image-2.1-step90000-INT8-ConvRot-comfy.safetensors";

    private const string BaseGeneration = "gen-base";
    private const string NoctGeneration = "gen-noct";
    private const string OmniGeneration = "gen-omni";
    private const string BaseEditor = "edit-base";
    private const string NoctEditor = "edit-noct";
    private const string OmniEditor = "edit-omni";
    private const string QmaEditor = "edit-qma";
    private const string RapidAioEditor = "edit-2511";

    [Fact]
    public async Task DescribeAsync_DefaultsToTheCheckpointThatRenderedTheSource()
    {
        var (catalog, _) = Build();

        var described = await catalog.DescribeAsync(NoctGeneration);

        Assert.Equal(NoctEditor, described.DefaultModelId);
        Assert.Equal("Qwen-Image-2.1 Noct Q Uncensored Editor (Local ComfyUI)", described.DefaultModelName);
        // The source's own editor is ranked FIRST, so the default is also the first thing the picker shows.
        Assert.Equal(NoctEditor, described.Choices[0].ModelId);
        Assert.Equal(NoctGeneration, described.SourceModelId);
        Assert.Equal("Qwen-Image-2.1 Noct Q Uncensored (Local ComfyUI)", described.SourceModelName);
        Assert.True(described.DefaultIsTheSourceCheckpoint);
    }

    [Fact]
    public async Task DescribeAsync_OffersEveryIdentityCapableCheckpoint_AndNothingElse()
    {
        var (catalog, _) = Build();

        var described = await catalog.DescribeAsync(NoctGeneration);

        Assert.Equal(
            new[] { NoctEditor, BaseEditor, OmniEditor },
            described.Choices.Select(choice => choice.ModelId).ToArray());
        // A 2511/Rapid-AIO editor declares no identity strategy: no reference image reaches its graph, so a face that
        // never reaches the sampler cannot be transferred. It is not an option, however "editor" it is.
        Assert.DoesNotContain(described.Choices, choice => choice.ModelId == RapidAioEditor);
        // A camera-angle adapter re-orbits the camera around a subject - the opposite of preserving the frame a
        // face-only pass is required to keep.
        Assert.DoesNotContain(described.Choices, choice => choice.ModelId == QmaEditor);
    }

    [Fact]
    public async Task DescribeAsync_WithoutAPairableSource_KeepsTheListAndNamesNoDefault()
    {
        var (catalog, _) = Build();

        var described = await catalog.DescribeAsync(sourceModelId: null);

        Assert.Equal(3, described.Choices.Count);
        Assert.Null(described.DefaultModelId);
        Assert.False(described.DefaultIsTheSourceCheckpoint);
    }

    [Fact]
    public async Task DescribeAsync_PairsAnEditorRowSource_SoASecondPassStaysOnTheSameCheckpoint()
    {
        // An identity/finish attempt records the EDITOR row as its model, so a correction of a correction must pair
        // through the editor's own artifacts rather than through a qualification only generation rows carry.
        var (catalog, _) = Build();

        var described = await catalog.DescribeAsync(OmniEditor);

        Assert.Equal(OmniEditor, described.DefaultModelId);
        Assert.Equal(OmniEditor, described.Choices[0].ModelId);
    }

    [Fact]
    public async Task ResolveAsync_WithoutAChoice_RunsOnTheSourcesOwnCheckpoint()
    {
        var (catalog, resolver) = Build();

        var model = await catalog.ResolveAsync(requestedModelId: null, sourceModelId: NoctGeneration);

        Assert.Equal(NoctEditor, model.RegisteredModelId);
        Assert.Equal(NoctArtifact, model.DiffusionModel);
        // The default is resolved BY ID like any other choice — the catalogue never hands back a model the render
        // path did not resolve, and never falls through to a second, different model.
        Assert.Equal(new[] { NoctEditor }, resolver.ResolvedById);
    }

    [Fact]
    public async Task ResolveAsync_UsesTheOperatorsChoice_WhenItIsAnotherIdentityCapableCheckpoint()
    {
        var (catalog, resolver) = Build();

        var model = await catalog.ResolveAsync(requestedModelId: OmniEditor, sourceModelId: NoctGeneration);

        Assert.Equal(OmniEditor, model.RegisteredModelId);
        Assert.Equal(new[] { OmniEditor }, resolver.ResolvedById);
    }

    [Fact]
    public async Task ResolveAsync_RefusesACheckpointThatCannotCarryAFace()
    {
        var (catalog, _) = Build();

        var refused = await Assert.ThrowsAsync<ModelResolutionException>(
            () => catalog.ResolveAsync(RapidAioEditor, NoctGeneration));

        Assert.Contains("cannot run a face-only identity pass", refused.Message, StringComparison.Ordinal);
        Assert.Contains("NativeMultiReference", refused.Message, StringComparison.Ordinal);
        Assert.Contains("Qwen-Image-2.1 Noct Q Uncensored Editor (Local ComfyUI)", refused.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ResolveAsync_FallsBackToTheConfiguredEditorDefault_WhenNoRowCanCarryAFace()
    {
        var resolver = new StubEditorResolver();
        // The configured default itself is an editor that cannot carry a face - the exact configuration this fallback
        // has to survive without turning into a refusal at the picker.
        resolver.AddEditor(BaseEditor, "Qwen-Image-2.1 Editor (Local ComfyUI)", BaseArtifact, ["TextOnly"]);
        resolver.AddEditor(RapidAioEditor, "Qwen Image Edit Rapid-AIO NSFW v23 (Local ComfyUI)", "Qwen-Rapid-AIO-NSFW-v23.safetensors",
            ["TextOnly"]);
        var catalog = new IdentityEditModelCatalog(resolver, resolver);

        var model = await catalog.ResolveAsync(requestedModelId: null, sourceModelId: NoctGeneration);

        // Nothing to choose between, so the pass keeps the configured editor default and lets the carryability proof
        // name what that model is missing - refusing here would turn a configuration gap into "identity is broken".
        Assert.Equal(StubEditorResolver.DefaultEditor, model.RegisteredModelId);
        Assert.Empty(resolver.ResolvedById);
    }

    private static (IIdentityEditModelCatalog Catalog, StubEditorResolver Resolver) Build()
    {
        var resolver = new StubEditorResolver();
        resolver.AddGeneration(BaseGeneration, "Qwen-Image-2.1 (Local ComfyUI)", BaseArtifact);
        resolver.AddGeneration(NoctGeneration, "Qwen-Image-2.1 Noct Q Uncensored (Local ComfyUI)", NoctArtifact);
        resolver.AddGeneration(OmniGeneration, "Qwen-Image-2.1 Uncensored Omni step90000 int8 (Local ComfyUI)", OmniArtifact);
        resolver.AddEditor(BaseEditor, "Qwen-Image-2.1 Editor (Local ComfyUI)", BaseArtifact, NativeReference);
        resolver.AddEditor(NoctEditor, "Qwen-Image-2.1 Noct Q Uncensored Editor (Local ComfyUI)", NoctArtifact, NativeReference);
        resolver.AddEditor(OmniEditor, "Qwen-Image-2.1 Uncensored Omni step90000 Editor (Local ComfyUI)", OmniArtifact, NativeReference);
        resolver.AddEditor(QmaEditor, "Qwen-Image-2.1 + QMA Camera LoRA (Local ComfyUI)", BaseArtifact, NativeReference,
            multiAngleCamera: true);
        resolver.AddEditor(RapidAioEditor, "Qwen Image Edit Rapid-AIO NSFW v23 (Local ComfyUI)",
            "Qwen-Rapid-AIO-NSFW-v23.safetensors", ["TextOnly"]);
        return (new IdentityEditModelCatalog(resolver, resolver), resolver);
    }

    private static readonly string[] NativeReference = ["TextOnly", "NativeMultiReference"];

    /// <summary>
    /// One stub for the two ports the catalogue reads: the editor listing/resolution, and the model rows the pairing
    /// key comes from. Both are declared-data reads, so a stub is the honest stand-in.
    /// </summary>
    private sealed class StubEditorResolver : IImageEditorModelResolver, IRegisteredModelRepository
    {
        public const string DefaultEditor = BaseEditor;

        private readonly Dictionary<string, RegisteredModel> _rows = new(StringComparer.Ordinal);
        private readonly List<SceneImageModelChoice> _choices = [];

        /// <summary>Model ids the catalogue resolved BY ID, in order (the configured default is not one of these).</summary>
        public List<string> ResolvedById { get; } = [];

        public void AddGeneration(string id, string displayName, string artifact)
        {
            _rows[id] = new RegisteredModel
            {
                Id = id,
                DisplayName = displayName,
                ModelIdentifier = artifact,
                CapabilityQualificationsJson =
                    $$"""[{"Strategy":"NativeMultiReference","Qualified":true,"ProofId":"proof-{{id}}","UnetName":"{{artifact}}","Resolution":1024,"MaxReferences":10}]"""
            };
        }

        public void AddEditor(
            string id, string displayName, string diffusionModel, string[] strategies, bool multiAngleCamera = false)
        {
            _rows[id] = new RegisteredModel
            {
                Id = id,
                DisplayName = displayName,
                ModelIdentifier = id,
                ImageEditorDiffusionModel = diffusionModel,
                ImageEditorGraphKind = "QwenImage21Native"
            };
            _choices.Add(new SceneImageModelChoice(id, displayName, id, "Local ComfyUI", HasIdentity: false)
            {
                QualifiedStrategies = strategies,
                SupportsMultiAngleCamera = multiAngleCamera
            });
        }

        public Task<ResolvedImageEditorModel> ResolveAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(Resolved(DefaultEditor));

        public Task<ResolvedImageEditorModel> ResolveByIdAsync(string modelId, CancellationToken cancellationToken = default)
        {
            ResolvedById.Add(modelId);
            return Task.FromResult(Resolved(modelId));
        }

        public Task<IReadOnlyList<SceneImageModelChoice>> ListImageEditorModelsAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<SceneImageModelChoice>>(_choices);

        private ResolvedImageEditorModel Resolved(string id) => new(
            "http://comfy.test", 600, null, _rows[id].ModelIdentifier, "Local ComfyUI", ImageContentPolicy.AdultAllowed,
            _rows[id].ImageEditorDiffusionModel ?? string.Empty, "text-encoder.safetensors", "vae.safetensors",
            30, 3.0, "euler", "simple", 1.0, 0.0, 0.0, ImageProtocol.ComfyUi, id, ImageEditorGraphKind.QwenImage21Native);

        public Task<RegisteredModel?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
            => Task.FromResult(_rows.TryGetValue(id, out var row) ? row : null);

        public Task<RegisteredModel> SaveAsync(RegisteredModel model, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<List<RegisteredModel>> GetByProviderIdAsync(string providerId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<List<RegisteredModel>> GetAllEnabledAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(_rows.Values.ToList());

        public Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<bool> ExistsByProviderAndIdentifierAsync(
            string providerId, string modelIdentifier, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }
}
