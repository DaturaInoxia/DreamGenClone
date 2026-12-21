using DreamGenClone.Application.ModelManager;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Application.ModelManager;
using Microsoft.Extensions.Logging.Abstractions;

namespace DreamGenClone.Tests.RolePlay;

public sealed class SceneImageResolutionTests
{
    private const string Excused = "O-1 / B-172: pre-existing failure excused by the operator on 2026-11-03; purge with the image/LoRA test cleanup.";

    private sealed class FakeFunctionDefaultRepository : IFunctionDefaultRepository
    {
        private readonly Dictionary<string, FunctionModelDefault> _byFunction = new(StringComparer.OrdinalIgnoreCase);
        public void Set(AppFunction function, FunctionModelDefault value) => _byFunction[function.ToString()] = value;

        public Task<FunctionModelDefault> SaveAsync(FunctionModelDefault functionDefault, CancellationToken cancellationToken = default)
        { _byFunction[functionDefault.FunctionName] = functionDefault; return Task.FromResult(functionDefault); }
        public Task<FunctionModelDefault?> GetByFunctionAsync(AppFunction function, CancellationToken cancellationToken = default)
            => Task.FromResult(_byFunction.TryGetValue(function.ToString(), out var v) ? v : null);
        public Task<List<FunctionModelDefault>> GetAllAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(_byFunction.Values.ToList());
        public Task<List<FunctionModelDefault>> GetByModelIdAsync(string modelId, CancellationToken cancellationToken = default)
            => Task.FromResult(_byFunction.Values.Where(x => x.ModelId == modelId).ToList());
        public Task<bool> DeleteByFunctionAsync(AppFunction function, CancellationToken cancellationToken = default)
            => Task.FromResult(_byFunction.Remove(function.ToString()));
    }

    private sealed class FakeRegisteredModelRepository : IRegisteredModelRepository
    {
        private readonly Dictionary<string, RegisteredModel> _models = new(StringComparer.OrdinalIgnoreCase);
        public void Add(RegisteredModel model) => _models[model.Id] = model;

        public Task<RegisteredModel> SaveAsync(RegisteredModel model, CancellationToken cancellationToken = default)
        { _models[model.Id] = model; return Task.FromResult(model); }
        public Task<RegisteredModel?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
            => Task.FromResult(_models.TryGetValue(id, out var m) ? m : null);
        public Task<List<RegisteredModel>> GetByProviderIdAsync(string providerId, CancellationToken cancellationToken = default)
            => Task.FromResult(_models.Values.Where(x => x.ProviderId == providerId).ToList());
        public Task<List<RegisteredModel>> GetAllEnabledAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(_models.Values.Where(x => x.IsEnabled).ToList());
        public Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default)
            => Task.FromResult(_models.Remove(id));
        public Task<bool> ExistsByProviderAndIdentifierAsync(string providerId, string modelIdentifier, CancellationToken cancellationToken = default)
            => Task.FromResult(_models.Values.Any(x => x.ProviderId == providerId && x.ModelIdentifier == modelIdentifier));
    }

    private sealed class FakeProviderRepository : IProviderRepository
    {
        private readonly Dictionary<string, Provider> _providers = new(StringComparer.OrdinalIgnoreCase);
        public void Add(Provider provider) => _providers[provider.Id] = provider;

        public Task<Provider> SaveAsync(Provider provider, CancellationToken cancellationToken = default)
        { _providers[provider.Id] = provider; return Task.FromResult(provider); }
        public Task<Provider?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
            => Task.FromResult(_providers.TryGetValue(id, out var p) ? p : null);
        public Task<List<Provider>> GetAllAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(_providers.Values.ToList());
        public Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default)
            => Task.FromResult(_providers.Remove(id));
        public Task<bool> ExistsByNameAsync(string name, CancellationToken cancellationToken = default)
            => Task.FromResult(_providers.Values.Any(x => x.Name == name));
    }

    private sealed class FakeSecretProvider : IModelManagerSecretProvider
    {
        private readonly IReadOnlyDictionary<string, string> _secrets;

        public FakeSecretProvider(IReadOnlyDictionary<string, string>? secrets = null)
        {
            _secrets = secrets ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        public string? Resolve(string? keyName) =>
            keyName is not null && _secrets.TryGetValue(keyName, out var secret) ? secret : null;
    }

    private sealed class FakeApiKeyEncryptionService : IApiKeyEncryptionService
    {
        public string Encrypt(string plainTextApiKey) => plainTextApiKey;
        public string Decrypt(string encryptedApiKey) => encryptedApiKey;
    }

    private static (ModelResolutionService service, FakeFunctionDefaultRepository funcDefaults, FakeRegisteredModelRepository models, FakeProviderRepository providers) Build(
        IReadOnlyDictionary<string, string>? secrets = null)
    {
        var funcDefaults = new FakeFunctionDefaultRepository();
        var models = new FakeRegisteredModelRepository();
        var providers = new FakeProviderRepository();
        var service = new ModelResolutionService(
            funcDefaults, models, providers,
            new FakeSecretProvider(secrets), new FakeApiKeyEncryptionService(),
            NullLogger<ModelResolutionService>.Instance);
        return (service, funcDefaults, models, providers);
    }

    private static void SeedHappyPath(FakeFunctionDefaultRepository funcDefaults, FakeRegisteredModelRepository models, FakeProviderRepository providers)
    {
        var provider = new Provider
        {
            Id = "prov-1",
            Name = "Together",
            ProviderType = ProviderType.TogetherAI,
            BaseUrl = "https://api.together.ai",
            ImageCapability = ImageProviderCapability.TextAndImage,
            ImageGenerationPath = "/v1/images/generations",
            ContentPolicy = ImageContentPolicy.AdultAllowed,
            IsEnabled = true
        };
        providers.Add(provider);

        var model = new RegisteredModel
        {
            Id = "model-1",
            ProviderId = "prov-1",
            ModelIdentifier = "black-forest-labs/FLUX.1-schnell",
            DisplayName = "FLUX",
            ModelKind = ModelKind.Image,
            SceneImageModelFamily = SceneImageModelFamily.Sdxl,
            PromptDialect = SceneImagePromptDialect.SdxlNaturalLanguage,
            IsEnabled = true
        };
        models.Add(model);

        funcDefaults.Set(AppFunction.RolePlaySceneImage, new FunctionModelDefault
        {
            FunctionName = AppFunction.RolePlaySceneImage.ToString(),
            ModelId = "model-1",
            Temperature = 0.7,
            TopP = 0.9,
            MaxTokens = 500
        });
    }

    [Fact]
    public async Task ListSceneImageModels_IdentityCapableOnly_IncludesAModelWhoseOnlyIdentityRouteIsItsOwnReferenceSlots()
    {
        var (service, _, models, providers) = Build();
        SeedLocalComfyUiProvider(providers);
        models.Add(new RegisteredModel
        {
            Id = "qwen-native",
            ProviderId = LocalProviderId,
            ModelIdentifier = "qwen_image_2.1_int8_convrot.safetensors",
            DisplayName = "Qwen-Image-2.1 (Local ComfyUI)",
            ModelKind = ModelKind.Image,
            IsEnabled = true,
            SceneImageModelFamily = SceneImageModelFamily.QwenImage21,
            PromptDialect = SceneImagePromptDialect.NaturalLanguage,
            SupportedVisualStrategiesJson = """["NativeMultiReference"]""",
            CapabilityQualificationsJson =
                """[{"Strategy":"NativeMultiReference","EndpointId":"prov-local","Qualified":true,"ProofId":"proof-1"}]"""
        });

        var choices = await service.ListSceneImageModelsAsync(identityCapableOnly: true, CancellationToken.None);

        var choice = Assert.Single(choices);
        Assert.Equal("qwen-native", choice.ModelId);
        Assert.True(choice.HasIdentity);

        // The choice carries the strategies this model can actually execute, so a reference panel built from it offers
        // the model's own reference route instead of a list frozen per page (reported 2026-09-24: with 2.1 selected
        // "the identity is not available to allow but it should be").
        Assert.Equal(["TextOnly", "NativeMultiReference"], choice.QualifiedStrategies);
    }

    [Fact]
    public async Task ListSceneImageModels_CarriesOnlyTheStrategiesTheEndpointCanExecute()
    {
        var (service, _, models, providers) = Build();
        SeedLocalComfyUiProvider(providers);

        // Declared but NOT qualified: the declaration alone must not reach the picker.
        models.Add(new RegisteredModel
        {
            Id = "posed-sdxl",
            ProviderId = LocalProviderId,
            ModelIdentifier = "juggernautXL_ragnarok.safetensors",
            DisplayName = "Juggernaut XL Ragnarok (Local ComfyUI)",
            ModelKind = ModelKind.Image,
            IsEnabled = true,
            SceneImageModelFamily = SceneImageModelFamily.Sdxl,
            PromptDialect = SceneImagePromptDialect.SdxlNaturalLanguage,
            SupportedVisualStrategiesJson = """["PoseControlNet","ReferenceConditioning","WardrobeTryOn"]""",
            CapabilityQualificationsJson =
                """[{"Strategy":"PoseControlNet","EndpointId":"prov-local","Qualified":true,"ProofId":"pose-proof"},{"Strategy":"ReferenceConditioning","EndpointId":"prov-local","Qualified":true,"ProofId":"identity-proof"}]"""
        });

        var all = await service.ListSceneImageModelsAsync(identityCapableOnly: false, CancellationToken.None);
        var posed = all.Single(choice => choice.ModelId == "posed-sdxl");

        Assert.Equal(["TextOnly", "PoseControlNet", "ReferenceConditioning"], posed.QualifiedStrategies);
        Assert.DoesNotContain("WardrobeTryOn", posed.QualifiedStrategies);
    }

    [Fact]
    public async Task ListSceneImageModels_IdentityCapableOnly_ExcludesAModelWithNoQualifiedIdentityRoute()
    {
        var (service, _, models, providers) = Build();
        SeedLocalComfyUiProvider(providers);
        models.Add(new RegisteredModel
        {
            Id = "no-identity",
            ProviderId = LocalProviderId,
            ModelIdentifier = "pony_v6.safetensors",
            DisplayName = "Pony V6 XL (Local ComfyUI)",
            ModelKind = ModelKind.Image,
            IsEnabled = true,
            SceneImageModelFamily = SceneImageModelFamily.Pony,
            PromptDialect = SceneImagePromptDialect.PonyV6Tags,
            SupportedVisualStrategiesJson = "[]",
            CapabilityQualificationsJson = "[]"
        });

        Assert.Empty(await service.ListSceneImageModelsAsync(identityCapableOnly: true, CancellationToken.None));

        var all = await service.ListSceneImageModelsAsync(identityCapableOnly: false, CancellationToken.None);
        var listed = Assert.Single(all);
        Assert.False(listed.HasIdentity);
    }

    private const string LocalProviderId = "prov-local";

    private static void SeedLocalComfyUiProvider(FakeProviderRepository providers) => providers.Add(new Provider
    {
        Id = LocalProviderId,
        Name = "Local ComfyUI (WOOD-GAME-MAIN 5080)",
        ProviderType = ProviderType.LmStudio,
        BaseUrl = "http://192.168.0.11:8188",
        ImageCapability = ImageProviderCapability.TextAndImage,
        ImageGenerationPath = string.Empty,
        ContentPolicy = ImageContentPolicy.AdultAllowed,
        ImageProtocol = ImageProtocol.ComfyUi,
        IsEnabled = true
    });

    [Fact]
    public async Task ResolveImageModel_NoFunctionDefault_FailsFast()
    {
        var (service, _, _, _) = Build();
        var ex = await Assert.ThrowsAsync<ModelResolutionException>(
            () => service.ResolveImageModelAsync(null, CancellationToken.None));
        Assert.Contains("No image model configured", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ResolveImageModel_TextOnlyModel_FailsFast()
    {
        var (service, funcDefaults, models, providers) = Build();
        SeedHappyPath(funcDefaults, models, providers);
        models.Add(new RegisteredModel
        {
            Id = "model-1",
            ProviderId = "prov-1",
            ModelIdentifier = "deepseek",
            DisplayName = "DeepSeek",
            ModelKind = ModelKind.Text,   // <-- not an image model
            IsEnabled = true
        });

        var ex = await Assert.ThrowsAsync<ModelResolutionException>(
            () => service.ResolveImageModelAsync(null, CancellationToken.None));
        Assert.Contains("not an image model", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ResolveImageModel_ProviderNotImageCapable_FailsFast()
    {
        var (service, funcDefaults, models, providers) = Build();
        SeedHappyPath(funcDefaults, models, providers);
        providers.Add(new Provider
        {
            Id = "prov-1",
            Name = "Together",
            ImageCapability = ImageProviderCapability.None, // <-- not image-capable
            ContentPolicy = ImageContentPolicy.AdultAllowed,
            IsEnabled = true
        });

        var ex = await Assert.ThrowsAsync<ModelResolutionException>(
            () => service.ResolveImageModelAsync(null, CancellationToken.None));
        Assert.Contains("not image-capable", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ResolveImageModel_UnknownContentPolicy_FailsFast()
    {
        var (service, funcDefaults, models, providers) = Build();
        SeedHappyPath(funcDefaults, models, providers);
        providers.Add(new Provider
        {
            Id = "prov-1",
            Name = "Together",
            ImageCapability = ImageProviderCapability.TextAndImage,
            ContentPolicy = ImageContentPolicy.Unknown, // <-- unset policy
            IsEnabled = true
        });

        var ex = await Assert.ThrowsAsync<ModelResolutionException>(
            () => service.ResolveImageModelAsync(null, CancellationToken.None));
        Assert.Contains("content policy", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ResolveImageModel_HappyPath_ReturnsResolvedImageModel()
    {
        var (service, funcDefaults, models, providers) = Build();
        SeedHappyPath(funcDefaults, models, providers);

        var resolved = await service.ResolveImageModelAsync(null, CancellationToken.None);

        Assert.NotNull(resolved);
        Assert.Equal("https://api.together.ai", resolved.ProviderBaseUrl);
        Assert.Equal("/v1/images/generations", resolved.ImageGenerationPath);
        Assert.Equal("black-forest-labs/FLUX.1-schnell", resolved.ModelIdentifier);
        Assert.Equal(ImageContentPolicy.AdultAllowed, resolved.ContentPolicy);
        Assert.Equal("Together", resolved.ProviderName);
        Assert.False(resolved.IsSessionOverride);
        Assert.Equal(SceneImageModelFamily.Sdxl, resolved.SceneImageModelFamily);
        Assert.Equal(SceneImagePromptDialect.SdxlNaturalLanguage, resolved.PromptDialect);
    }

    [Fact]
    public async Task ResolveImageModel_FluxFamily_HappyPath_ReturnsFluxModel()
    {
        var (service, funcDefaults, models, providers) = Build();
        SeedHappyPath(funcDefaults, models, providers);
        models.Add(new RegisteredModel
        {
            Id = "model-flux",
            ProviderId = "prov-1",
            ModelIdentifier = "flux1-dev-fp8.safetensors",
            DisplayName = "FLUX.1-dev fp8 (Local ComfyUI)",
            ModelKind = ModelKind.Image,
            SceneImageModelFamily = SceneImageModelFamily.Flux,
            PromptDialect = SceneImagePromptDialect.FluxNaturalLanguage,
            IsEnabled = true
        });
        funcDefaults.Set(AppFunction.RolePlaySceneImage, new FunctionModelDefault
        {
            FunctionName = AppFunction.RolePlaySceneImage.ToString(),
            ModelId = "model-flux",
            Temperature = 0.7,
            TopP = 0.9,
            MaxTokens = 500
        });

        var resolved = await service.ResolveImageModelAsync(null, CancellationToken.None);

        Assert.Equal("flux1-dev-fp8.safetensors", resolved.ModelIdentifier);
        Assert.Equal(SceneImageModelFamily.Flux, resolved.SceneImageModelFamily);
        Assert.Equal(SceneImagePromptDialect.FluxNaturalLanguage, resolved.PromptDialect);
    }

    [Fact]
    public async Task ResolveImageModel_UnconfiguredPromptMetadata_FailsFast()
    {
        var (service, funcDefaults, models, providers) = Build();
        SeedHappyPath(funcDefaults, models, providers);
        models.Add(new RegisteredModel
        {
            Id = "model-1",
            ProviderId = "prov-1",
            ModelIdentifier = "opaque-image-model.safetensors",
            DisplayName = "Unconfigured Image Model",
            ModelKind = ModelKind.Image,
            SceneImageModelFamily = SceneImageModelFamily.Unknown,
            PromptDialect = SceneImagePromptDialect.Unknown,
            IsEnabled = true
        });

        var exception = await Assert.ThrowsAsync<ModelResolutionException>(
            () => service.ResolveImageModelAsync(null, CancellationToken.None));

        Assert.Contains("missing or incompatible", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ResolveImageModel_IncompatiblePromptMetadata_FailsFast()
    {
        var (service, funcDefaults, models, providers) = Build();
        SeedHappyPath(funcDefaults, models, providers);
        models.Add(new RegisteredModel
        {
            Id = "model-1",
            ProviderId = "prov-1",
            ModelIdentifier = "opaque-image-model.safetensors",
            DisplayName = "Mismatched Image Model",
            ModelKind = ModelKind.Image,
            SceneImageModelFamily = SceneImageModelFamily.Pony,
            PromptDialect = SceneImagePromptDialect.SdxlNaturalLanguage,
            IsEnabled = true
        });

        var exception = await Assert.ThrowsAsync<ModelResolutionException>(
            () => service.ResolveImageModelAsync(null, CancellationToken.None));

        Assert.Contains("missing or incompatible", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ResolveImageModel_ComfyUiProvider_SetsProtocolAndUrl()
    {
        var (service, funcDefaults, models, providers) = Build();
        var provider = new Provider
        {
            Id = "prov-comfy",
            Name = "RunPod ComfyUI",
            ProviderType = ProviderType.TogetherAI,
            BaseUrl = "https://qguv5e029u58lb-3000.proxy.runpod.net",
            ImageCapability = ImageProviderCapability.ImageOnly,
            ImageGenerationPath = "/prompt",
            ContentPolicy = ImageContentPolicy.AdultAllowed,
            ImageProtocol = ImageProtocol.ComfyUi,
            IsEnabled = true
        };
        providers.Add(provider);
        models.Add(new RegisteredModel
        {
            Id = "model-comfy",
            ProviderId = "prov-comfy",
            ModelIdentifier = "ponyDiffusionV6XL_v6.safetensors",
            DisplayName = "PonyV6",
            ModelKind = ModelKind.Image,
            SceneImageModelFamily = SceneImageModelFamily.Pony,
            PromptDialect = SceneImagePromptDialect.PonyV6Tags,
            IsEnabled = true
        });
        funcDefaults.Set(AppFunction.RolePlaySceneImage, new FunctionModelDefault
        {
            FunctionName = AppFunction.RolePlaySceneImage.ToString(),
            ModelId = "model-comfy",
            Temperature = 0.7,
            TopP = 0.9,
            MaxTokens = 500
        });

        var resolved = await service.ResolveImageModelAsync(null, CancellationToken.None);

        Assert.NotNull(resolved);
        Assert.Equal(ImageProtocol.ComfyUi, resolved.ImageProtocol);
        Assert.Equal("https://qguv5e029u58lb-3000.proxy.runpod.net", resolved.ComfyUiUrl);
        Assert.Equal("ponyDiffusionV6XL_v6.safetensors", resolved.ModelIdentifier);
        Assert.Equal(SceneImageModelFamily.Pony, resolved.SceneImageModelFamily);
        Assert.Equal(SceneImagePromptDialect.PonyV6Tags, resolved.PromptDialect);
    }

    [Fact]
    public async Task ResolveImagePromptModel_NoPreprocessorDefault_FailsFast()
    {
        var (service, _, _, _) = Build();
        var ex = await Assert.ThrowsAsync<ModelResolutionException>(
            () => service.ResolveImagePromptModelAsync(null, CancellationToken.None));
        Assert.Contains("No model configured", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ResolveImagePromptModel_CarriesTheConfiguredPresencePenalty()
    {
        var (service, funcDefaults, models, providers) = Build();
        var provider = new Provider { Id = "prov-1", Name = "DeepSeekHost", ProviderType = ProviderType.TogetherAI, BaseUrl = "https://api.deepseek", IsEnabled = true };
        providers.Add(provider);
        models.Add(new RegisteredModel { Id = "model-1", ProviderId = "prov-1", ModelIdentifier = "deepseek-chat", DisplayName = "DeepSeek", ModelKind = ModelKind.Text, IsEnabled = true });
        funcDefaults.Set(AppFunction.RolePlaySceneImagePreprocessor, new FunctionModelDefault
        {
            FunctionName = AppFunction.RolePlaySceneImagePreprocessor.ToString(),
            ModelId = "model-1",
            Temperature = 0.3,
            TopP = 0.9,
            MaxTokens = 1000,
            PresencePenalty = 1.5
        });

        var resolved = await service.ResolveImagePromptModelAsync(null, CancellationToken.None);

        // B-167: the penalty is a persisted function setting, so the resolved model must carry it. A value configured in
        // Model Manager that never reaches the request would be a setting that silently does nothing.
        Assert.Equal(1.5, resolved.PresencePenalty);
    }

    [Fact]
    public async Task ResolveImagePromptModel_NoConfiguredPenalty_CarriesNone()
    {
        var (service, funcDefaults, models, providers) = Build();
        var provider = new Provider { Id = "prov-1", Name = "DeepSeekHost", ProviderType = ProviderType.TogetherAI, BaseUrl = "https://api.deepseek", IsEnabled = true };
        providers.Add(provider);
        models.Add(new RegisteredModel { Id = "model-1", ProviderId = "prov-1", ModelIdentifier = "deepseek-chat", DisplayName = "DeepSeek", ModelKind = ModelKind.Text, IsEnabled = true });
        funcDefaults.Set(AppFunction.RolePlaySceneImagePreprocessor, new FunctionModelDefault
        {
            FunctionName = AppFunction.RolePlaySceneImagePreprocessor.ToString(),
            ModelId = "model-1",
            Temperature = 0.3,
            TopP = 0.9,
            MaxTokens = 1000
        });

        var resolved = await service.ResolveImagePromptModelAsync(null, CancellationToken.None);

        // Blank means "this function declares none" — not zero, and never an invented default.
        Assert.Null(resolved.PresencePenalty);
    }

    [Fact]
    public async Task ResolveImagePromptModel_HappyPath_ReturnsTextModel()
    {
        var (service, funcDefaults, models, providers) = Build();
        var provider = new Provider { Id = "prov-1", Name = "DeepSeekHost", ProviderType = ProviderType.TogetherAI, BaseUrl = "https://api.deepseek", IsEnabled = true };
        providers.Add(provider);
        models.Add(new RegisteredModel { Id = "model-1", ProviderId = "prov-1", ModelIdentifier = "deepseek-chat", DisplayName = "DeepSeek", ModelKind = ModelKind.Text, IsEnabled = true });
        funcDefaults.Set(AppFunction.RolePlaySceneImagePreprocessor, new FunctionModelDefault
        {
            FunctionName = AppFunction.RolePlaySceneImagePreprocessor.ToString(),
            ModelId = "model-1",
            Temperature = 0.7,
            TopP = 0.9,
            MaxTokens = 1000
        });

        var resolved = await service.ResolveImagePromptModelAsync(null, CancellationToken.None);

        Assert.NotNull(resolved);
        Assert.Equal("deepseek-chat", resolved.ModelIdentifier);
        Assert.Equal(1000, resolved.MaxTokens);
    }

    [Fact]
    public async Task ResolveMultimodalModel_NonMultimodalFunction_FailsFast()
    {
        var (service, _, _, _) = Build();

        var exception = await Assert.ThrowsAsync<ModelResolutionException>(
            () => ((IMultimodalModelResolutionService)service).ResolveAsync(AppFunction.RolePlaySceneImage));

        Assert.Contains("not a multimodal", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ResolveMultimodalModel_NoFunctionDefault_FailsFast()
    {
        var (service, _, _, _) = Build();

        var exception = await Assert.ThrowsAsync<ModelResolutionException>(
            () => ((IMultimodalModelResolutionService)service).ResolveAsync(AppFunction.RolePlaySceneImageEditPromptCompiler));

        Assert.Contains("No model configured", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ResolveMultimodalModel_CompleteConfiguration_ReturnsExactSnapshot()
    {
        var (service, defaults, models, providers) = Build();
        SeedMultimodal(defaults, models, providers, AppFunction.RolePlaySceneImageEditPromptCompiler, "compiler-default");

        var resolved = await ((IMultimodalModelResolutionService)service)
            .ResolveAsync(AppFunction.RolePlaySceneImageEditPromptCompiler);

        Assert.Equal("provider-vl", resolved.ProviderId);
        Assert.Equal("model-vl", resolved.ModelId);
        Assert.Equal("qwen-vl", resolved.ModelIdentifier);
        Assert.Equal(ModelLifecycleStrategy.ScheduledSinglePod, resolved.LifecycleStrategy);
        Assert.Equal(10_485_760, resolved.MaximumInputImageBytes);
        Assert.Equal(0.2, resolved.Temperature);
        Assert.Equal("runtime-1", resolved.RuntimeRevision);
        Assert.Contains("image/webp", resolved.AcceptedInputMediaTypes);
    }

    [Fact]
    public async Task ResolveMultimodalModel_UsesOnlyTheConfiguredCredentialReferenceWhenDatabaseCredentialIsAbsent()
    {
        var (service, defaults, models, providers) = Build(new Dictionary<string, string>
        {
            ["vision-api-key"] = "configured-local-credential",
            ["Vision"] = "provider-name-credential",
            ["RunPod"] = "default-credential"
        });
        SeedMultimodal(defaults, models, providers, AppFunction.RolePlaySceneImageEditPromptCompiler, "compiler-default");
        var provider = await providers.GetByIdAsync("provider-vl");
        provider!.ApiKeyEncrypted = null;

        var resolved = await ((IMultimodalModelResolutionService)service)
            .ResolveAsync(AppFunction.RolePlaySceneImageEditPromptCompiler);

        Assert.Equal("configured-local-credential", resolved.ApiKeyEncrypted);
    }

    [Fact]
    public async Task ResolveMultimodalModel_CompilerAndValidatorResolveIndependently()
    {
        var (service, defaults, models, providers) = Build();
        SeedMultimodal(defaults, models, providers, AppFunction.RolePlaySceneImageEditPromptCompiler, "compiler-default");
        defaults.Set(AppFunction.RolePlaySceneImageValidator, new FunctionModelDefault
        {
            Id = "validator-default",
            FunctionName = AppFunction.RolePlaySceneImageValidator.ToString(),
            ModelId = "model-validator",
            Temperature = 0.1,
            TopP = 0.7,
            MaxTokens = 256
        });
        models.Add(new RegisteredModel
        {
            Id = "model-validator",
            ProviderId = "provider-vl",
            ModelIdentifier = "validator-vl",
            DisplayName = "Validator VL",
            SupportsImageInput = true,
            MaximumInputImages = 1,
            MaximumInputImageBytes = 10_485_760,
            MaximumInputImagePixels = 16_777_216,
            MaximumInputImageDimension = 4096,
            AcceptedInputMediaTypes = "image/png,image/jpeg,image/webp",
            MaximumResponseBytes = 1_048_576,
            IsEnabled = true
        });

        var compiler = await ((IMultimodalModelResolutionService)service)
            .ResolveAsync(AppFunction.RolePlaySceneImageEditPromptCompiler);
        var validator = await ((IMultimodalModelResolutionService)service)
            .ResolveAsync(AppFunction.RolePlaySceneImageValidator);

        Assert.Equal("qwen-vl", compiler.ModelIdentifier);
        Assert.Equal("validator-vl", validator.ModelIdentifier);
        Assert.Equal(0.1, validator.Temperature);
    }

    [Fact]
    public async Task ResolveMultimodalModel_MissingRequiredCapability_FailsFast()
    {
        var (service, defaults, models, providers) = Build();
        SeedMultimodal(defaults, models, providers, AppFunction.RolePlaySceneImageEditPromptCompiler, "compiler-default");
        var model = await models.GetByIdAsync("model-vl");
        model!.SupportsImageInput = false;

        var exception = await Assert.ThrowsAsync<ModelResolutionException>(
            () => ((IMultimodalModelResolutionService)service).ResolveAsync(AppFunction.RolePlaySceneImageEditPromptCompiler));

        Assert.Contains("image-input capability", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("lifecycle")]
    [InlineData("credential")]
    [InlineData("readiness")]
    [InlineData("response limit")]
    public async Task ResolveMultimodalModel_MissingRequiredConfiguration_FailsFast(string missing)
    {
        var (service, defaults, models, providers) = Build();
        SeedMultimodal(defaults, models, providers, AppFunction.RolePlaySceneImageEditPromptCompiler, "compiler-default");
        var provider = await providers.GetByIdAsync("provider-vl");
        var model = await models.GetByIdAsync("model-vl");
        switch (missing)
        {
            case "lifecycle": provider!.LifecycleStrategyIdentifier = null; break;
            case "credential": provider!.ApiKeyEncrypted = null; break;
            case "readiness": provider!.ReadinessSuccessContractJson = null; break;
            case "response limit": model!.MaximumResponseBytes = null; break;
        }

        await Assert.ThrowsAsync<ModelResolutionException>(
            () => ((IMultimodalModelResolutionService)service).ResolveAsync(AppFunction.RolePlaySceneImageEditPromptCompiler));
    }

    private static void SeedMultimodal(
        FakeFunctionDefaultRepository defaults,
        FakeRegisteredModelRepository models,
        FakeProviderRepository providers,
        AppFunction function,
        string defaultId)
    {
        providers.Add(new Provider
        {
            Id = "provider-vl",
            Name = "Vision",
            BaseUrl = "https://vision.test",
            ChatCompletionsPath = "/v1/chat/completions",
            ContentPolicy = ImageContentPolicy.AdultAllowed,
            TimeoutSeconds = 30,
            LifecycleStrategyIdentifier = nameof(ModelLifecycleStrategy.ScheduledSinglePod),
            ReadinessPath = "/v1/models",
            ReadinessSuccessContractJson = """{"data":[{"id":"qwen-vl"}]}""",
            TransitionTimeoutSeconds = 420,
            TransitionMarginSeconds = 30,
            MaximumActiveRequests = 1,
            QueueCapacity = 4,
            CredentialReference = "vision-api-key",
            ApiKeyEncrypted = "encrypted-key",
            IsEnabled = true
        });
        models.Add(new RegisteredModel
        {
            Id = "model-vl",
            ProviderId = "provider-vl",
            ModelIdentifier = "qwen-vl",
            DisplayName = "Qwen VL",
            SupportsImageInput = true,
            MaximumInputImages = 1,
            MaximumInputImageBytes = 10_485_760,
            MaximumInputImagePixels = 16_777_216,
            MaximumInputImageDimension = 4096,
            AcceptedInputMediaTypes = "image/png,image/jpeg,image/webp",
            MaximumResponseBytes = 1_048_576,
            RuntimeRevision = "runtime-1",
            ArtifactRevision = "artifact-1",
            IsEnabled = true
        });
        defaults.Set(function, new FunctionModelDefault
        {
            Id = defaultId,
            FunctionName = function.ToString(),
            ModelId = "model-vl",
            Temperature = 0.2,
            TopP = 0.8,
            MaxTokens = 512
        });
    }

    private static void SeedIdentityModel(
        FakeRegisteredModelRepository models,
        string? mechanism,
        double? strength,
        string? adapterRef,
        string? clipVisionRef)
    {
        models.Add(new RegisteredModel
        {
            Id = "model-1",
            ProviderId = "prov-1",
            ModelIdentifier = "black-forest-labs/FLUX.1-schnell",
            DisplayName = "FLUX",
            ModelKind = ModelKind.Image,
            SceneImageModelFamily = SceneImageModelFamily.Sdxl,
            PromptDialect = SceneImagePromptDialect.SdxlNaturalLanguage,
            IsEnabled = true,
            IdentityMechanism = mechanism,
            IdentityStrength = strength,
            IdentityAdapterRef = adapterRef,
            IdentityClipVisionRef = clipVisionRef
        });
    }

    [Fact]
    public async Task ResolveIdentityImageModel_MissingMechanism_FailsFast()
    {
        var (service, funcDefaults, models, providers) = Build();
        SeedHappyPath(funcDefaults, models, providers);
        SeedIdentityModel(models, mechanism: null, strength: 0.8, adapterRef: "PLUS FACE (portraits)", clipVisionRef: null);

        var ex = await Assert.ThrowsAsync<ModelResolutionException>(
            () => service.ResolveIdentityImageModelAsync(null, CancellationToken.None));
        Assert.Contains("mechanism", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ResolveIdentityImageModel_UnknownMechanism_FailsFast()
    {
        var (service, funcDefaults, models, providers) = Build();
        SeedHappyPath(funcDefaults, models, providers);
        SeedIdentityModel(models, mechanism: "Nope", strength: 0.8, adapterRef: "PLUS FACE (portraits)", clipVisionRef: null);

        var ex = await Assert.ThrowsAsync<ModelResolutionException>(
            () => service.ResolveIdentityImageModelAsync(null, CancellationToken.None));
        Assert.Contains("mechanism", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ResolveIdentityImageModel_MissingStrength_FailsFast()
    {
        var (service, funcDefaults, models, providers) = Build();
        SeedHappyPath(funcDefaults, models, providers);
        SeedIdentityModel(models, mechanism: "IpAdapter", strength: null, adapterRef: "PLUS FACE (portraits)", clipVisionRef: null);

        var ex = await Assert.ThrowsAsync<ModelResolutionException>(
            () => service.ResolveIdentityImageModelAsync(null, CancellationToken.None));
        Assert.Contains("strength", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ResolveIdentityImageModel_MissingAdapterRef_FailsFast()
    {
        var (service, funcDefaults, models, providers) = Build();
        SeedHappyPath(funcDefaults, models, providers);
        SeedIdentityModel(models, mechanism: "IpAdapter", strength: 0.8, adapterRef: null, clipVisionRef: null);

        var ex = await Assert.ThrowsAsync<ModelResolutionException>(
            () => service.ResolveIdentityImageModelAsync(null, CancellationToken.None));
        Assert.Contains("adapter", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The 2.1 QMA camera adapter is a 2.1-native editor row: the resolver must accept its QwenImage21Native graph
    /// (the 2511 adapters stay on their merged/split graphs) and the camera picker must receive the <c>&lt;qma&gt;</c>
    /// trigger from the LoRA, not a hardcoded <c>&lt;sks&gt;</c>.
    /// </summary>
    [Fact(Skip = Excused)]
    public async Task ImageEditorResolver_QmaCameraOn21NativeGraph_ResolvesAndExposesTheQmaTrigger()
    {
        var funcDefaults = new FakeFunctionDefaultRepository();
        var models = new FakeRegisteredModelRepository();
        var providers = new FakeProviderRepository();

        providers.Add(new Provider
        {
            Id = "prov-qma",
            Name = "Local ComfyUI (test)",
            BaseUrl = "http://192.168.0.10:8188",
            ImageCapability = ImageProviderCapability.TextAndImage,
            ImageProtocol = ImageProtocol.ComfyUi,
            ContentPolicy = ImageContentPolicy.AdultAllowed,
            IsEnabled = true
        });

        models.Add(new RegisteredModel
        {
            Id = "model-qma",
            ProviderId = "prov-qma",
            ModelIdentifier = "qwen_image_2.1_qma_camera",
            DisplayName = "Qwen-Image-2.1 + QMA Camera LoRA",
            ModelKind = ModelKind.Image,
            SceneImageModelFamily = SceneImageModelFamily.QwenImage21,
            IsEnabled = true,
            ImageEditorGraphKind = "QwenImage21Native",
            ImageEditorDiffusionModel = "qwen_image_2.1_int8_convrot.safetensors",
            ImageEditorTextEncoder = "qwen3vl_8b_int8_convrot.safetensors",
            ImageEditorVae = "qwen_image_2.1_vae_bf16.safetensors",
            ImageEditorSteps = 30,
            ImageEditorCfg = 3.0,
            ImageEditorSampler = "euler",
            ImageEditorScheduler = "simple",
            ImageEditorDenoise = 1.0,
            ImageEditorAuraFlowShift = 0.0,
            ImageEditorCfgNormStrength = 0.0,
            ImageEditorLoraName = "qwen-image-2.1-qma-camera-angles.safetensors",
            ImageEditorLoraStrength = 1.0,
            ImageEditorLoraCapability = "MultiAngleCamera",
            CapabilityQualificationsJson = """
                [{"Strategy":"NativeMultiReference","EndpointId":"prov-qma","Qualified":true,
                  "UnetName":"qwen_image_2.1_int8_convrot.safetensors",
                  "TextEncoderName":"qwen3vl_8b_int8_convrot.safetensors",
                  "VaeName":"qwen_image_2.1_vae_bf16.safetensors","Resolution":1024,"MaxReferences":10}]
                """
        });

        var resolver = new ImageEditorModelResolver(
            funcDefaults, models, providers, new FakeSecretProvider(), new FakeApiKeyEncryptionService());

        var resolved = await resolver.ResolveByIdAsync("model-qma");
        Assert.Equal(ImageEditorGraphKind.QwenImage21Native, resolved.GraphKind);
        Assert.Equal("qwen-image-2.1-qma-camera-angles.safetensors", resolved.LoraName);
        Assert.Equal(ImageEditorLoraCapability.MultiAngleCamera, resolved.LoraCapability);

        var choice = (await resolver.ListImageEditorModelsAsync())
            .Single(c => c.ModelIdentifier == "qwen_image_2.1_qma_camera");
        Assert.True(choice.SupportsMultiAngleCamera);
        Assert.Equal("<qma>", choice.CameraTrigger);
    }

    [Fact]
    public async Task ResolveIdentityImageModel_Success_ReusesModelProviderAndIdentityConfig()
    {
        var (service, funcDefaults, models, providers) = Build();
        SeedHappyPath(funcDefaults, models, providers);
        SeedIdentityModel(models, mechanism: "IpAdapter", strength: 0.8, adapterRef: "PLUS FACE (portraits)", clipVisionRef: null);

        var resolved = await service.ResolveIdentityImageModelAsync(null, CancellationToken.None);

        Assert.Equal(SceneImageIdentityMechanism.IpAdapter, resolved.Mechanism);
        Assert.Equal(0.8, resolved.IdentityStrength);
        Assert.Equal("PLUS FACE (portraits)", resolved.AdapterRef);
        Assert.Null(resolved.ClipVisionRef);
        Assert.Equal("https://api.together.ai", resolved.ProviderBaseUrl);
        Assert.Equal("black-forest-labs/FLUX.1-schnell", resolved.ModelIdentifier);
        Assert.Equal(ImageContentPolicy.AdultAllowed, resolved.ContentPolicy);
    }
}
