using DreamGenClone.Application.ModelManager;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Application.RolePlay;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using System.Text.Json;

namespace DreamGenClone.Web.Application.ModelManager;

public sealed class ModelResolutionService : IModelResolutionService, IMultimodalModelResolutionService
{
    private readonly IFunctionDefaultRepository _functionDefaultRepository;
    private readonly IRegisteredModelRepository _modelRepository;
    private readonly IProviderRepository _providerRepository;
    private readonly IModelManagerSecretProvider _secretProvider;
    private readonly IApiKeyEncryptionService _encryptionService;
    private readonly ILogger<ModelResolutionService> _logger;

    public ModelResolutionService(
        IFunctionDefaultRepository functionDefaultRepository,
        IRegisteredModelRepository modelRepository,
        IProviderRepository providerRepository,
        IModelManagerSecretProvider secretProvider,
        IApiKeyEncryptionService encryptionService,
        ILogger<ModelResolutionService> logger)
    {
        _functionDefaultRepository = functionDefaultRepository;
        _modelRepository = modelRepository;
        _providerRepository = providerRepository;
        _secretProvider = secretProvider;
        _encryptionService = encryptionService;
        _logger = logger;
    }

    public async Task<ResolvedModel> ResolveAsync(
        AppFunction function,
        string? sessionModelId = null,
        double? sessionTemperature = null,
        double? sessionTopP = null,
        int? sessionMaxTokens = null,
        CancellationToken cancellationToken = default)
    {
        var totalStopwatch = Stopwatch.StartNew();

        // Session override path
        if (!string.IsNullOrEmpty(sessionModelId))
        {
            var modelLookupStopwatch = Stopwatch.StartNew();
            var sessionModel = await _modelRepository.GetByIdAsync(sessionModelId, cancellationToken);
            modelLookupStopwatch.Stop();
            if (sessionModel is null || !sessionModel.IsEnabled)
            {
                throw new ModelResolutionException(
                    $"Session override model '{sessionModelId}' is not available. Select a different model in the settings panel or clear the override.");
            }

            var providerLookupStopwatch = Stopwatch.StartNew();
            var sessionProvider = await _providerRepository.GetByIdAsync(sessionModel.ProviderId, cancellationToken);
            providerLookupStopwatch.Stop();
            if (sessionProvider is null || !sessionProvider.IsEnabled)
            {
                throw new ModelResolutionException(
                    $"Provider for session override model '{sessionModel.DisplayName}' is disabled. Enable the provider in Model Manager or select a different model.");
            }

            // Use session parameters with fallback to function default parameters
            var functionDefaultLookupStopwatch = Stopwatch.StartNew();
            var functionDefault = await _functionDefaultRepository.GetByFunctionAsync(function, cancellationToken);
            functionDefaultLookupStopwatch.Stop();

            var resolved = new ResolvedModel(
                ProviderBaseUrl: sessionProvider.BaseUrl,
                ChatCompletionsPath: sessionProvider.ChatCompletionsPath,
                ProviderTimeoutSeconds: sessionProvider.TimeoutSeconds,
                ApiKeyEncrypted: sessionProvider.ApiKeyEncrypted,
                ModelIdentifier: sessionModel.ModelIdentifier,
                Temperature: sessionTemperature ?? functionDefault?.Temperature ?? 0.7,
                TopP: sessionTopP ?? functionDefault?.TopP ?? 0.9,
                MaxTokens: sessionMaxTokens ?? functionDefault?.MaxTokens ?? 500,
                ProviderName: sessionProvider.Name,
                IsSessionOverride: true);
            resolved = resolved with
            {
                SupportsThinkingControl = sessionModel.SupportsThinkingControl,
                ThinkingMode = functionDefault?.ThinkingMode ?? ThinkingMode.Default,
                PresencePenalty = functionDefault?.PresencePenalty,
                IsSelfHostedRuntime = IsSelfHostedRuntime(sessionProvider.BaseUrl)
            };

            totalStopwatch.Stop();

            _logger.LogInformation(
                "Model resolved via session override: Function={Function}, Model={ModelIdentifier}, Provider={ProviderName}, ModelLookupMs={ModelLookupMs}, ProviderLookupMs={ProviderLookupMs}, FunctionDefaultLookupMs={FunctionDefaultLookupMs}, TotalMs={TotalMs}",
                function,
                resolved.ModelIdentifier,
                resolved.ProviderName,
                modelLookupStopwatch.ElapsedMilliseconds,
                providerLookupStopwatch.ElapsedMilliseconds,
                functionDefaultLookupStopwatch.ElapsedMilliseconds,
                totalStopwatch.ElapsedMilliseconds);

            return resolved;
        }

        // Function default path
        var functionDefaultLookupStopwatchDefaultPath = Stopwatch.StartNew();
        var funcDefault = await _functionDefaultRepository.GetByFunctionAsync(function, cancellationToken);
        functionDefaultLookupStopwatchDefaultPath.Stop();
        if (funcDefault is null)
        {
            throw new ModelResolutionException(
                $"No model configured for function '{function}'. Configure a default model in Model Manager (/model-manager).");
        }

        var modelLookupStopwatchDefaultPath = Stopwatch.StartNew();
        var model = await _modelRepository.GetByIdAsync(funcDefault.ModelId, cancellationToken);
        modelLookupStopwatchDefaultPath.Stop();
        if (model is null || !model.IsEnabled)
        {
            throw new ModelResolutionException(
                $"The default model for function '{function}' is no longer available. Update the model assignment in Model Manager (/model-manager).");
        }

        var providerLookupStopwatchDefaultPath = Stopwatch.StartNew();
        var provider = await _providerRepository.GetByIdAsync(model.ProviderId, cancellationToken);
        providerLookupStopwatchDefaultPath.Stop();
        if (provider is null || !provider.IsEnabled)
        {
            throw new ModelResolutionException(
                $"The provider for function '{function}' default model is disabled. Enable the provider in Model Manager (/model-manager).");
        }

        var result = new ResolvedModel(
            ProviderBaseUrl: provider.BaseUrl,
            ChatCompletionsPath: provider.ChatCompletionsPath,
            ProviderTimeoutSeconds: provider.TimeoutSeconds,
            ApiKeyEncrypted: provider.ApiKeyEncrypted,
            ModelIdentifier: model.ModelIdentifier,
            Temperature: funcDefault.Temperature,
            TopP: funcDefault.TopP,
            MaxTokens: funcDefault.MaxTokens,
            ProviderName: provider.Name,
            IsSessionOverride: false) with
        {
            SupportsThinkingControl = model.SupportsThinkingControl,
            ThinkingMode = funcDefault.ThinkingMode,
            PresencePenalty = funcDefault.PresencePenalty,
            IsSelfHostedRuntime = IsSelfHostedRuntime(provider.BaseUrl)
        };

        totalStopwatch.Stop();

        _logger.LogInformation(
            "Model resolved via function default: Function={Function}, Model={ModelIdentifier}, Provider={ProviderName}, FunctionDefaultLookupMs={FunctionDefaultLookupMs}, ModelLookupMs={ModelLookupMs}, ProviderLookupMs={ProviderLookupMs}, TotalMs={TotalMs}",
            function,
            result.ModelIdentifier,
            result.ProviderName,
            functionDefaultLookupStopwatchDefaultPath.ElapsedMilliseconds,
            modelLookupStopwatchDefaultPath.ElapsedMilliseconds,
            providerLookupStopwatchDefaultPath.ElapsedMilliseconds,
            totalStopwatch.ElapsedMilliseconds);

        return result;
    }

    /// <inheritdoc />
    public Task<ResolvedModel> ResolveImagePromptModelAsync(
        string? sessionOverrideId = null,
        CancellationToken cancellationToken = default)
    {
        // The pre-processor is a standard text completion model; reuse the existing resolution
        // path. Missing configuration fails fast with the standard "no model configured" error.
        return ResolveAsync(AppFunction.RolePlaySceneImagePreprocessor, sessionOverrideId, cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ResolvedImageModel> ResolveImageModelAsync(
        string? sessionOverrideId = null,
        CancellationToken cancellationToken = default)
    {
        var funcDefault = await _functionDefaultRepository.GetByFunctionAsync(AppFunction.RolePlaySceneImage, cancellationToken);
        if (funcDefault is null)
        {
            throw new ModelResolutionException(
                $"No image model configured for function '{AppFunction.RolePlaySceneImage}'. Add an image model + function default in Model Manager (/model-manager).");
        }

        var model = await _modelRepository.GetByIdAsync(funcDefault.ModelId, cancellationToken);
        if (model is null || !model.IsEnabled)
        {
            throw new ModelResolutionException(
                $"The default image model for function '{AppFunction.RolePlaySceneImage}' is no longer available. Update the model assignment in Model Manager (/model-manager).");
        }

        return await ResolveImageModelCoreAsync(model, sessionOverrideId, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ResolvedImageModel> ResolveImageModelByIdAsync(
        string modelId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(modelId))
        {
            throw new ModelResolutionException("A registered image model id is required to resolve a pinned image model.");
        }

        var model = await _modelRepository.GetByIdAsync(modelId, cancellationToken)
            ?? throw new ModelResolutionException($"Image model '{modelId}' was not found. Select an enabled image model in the Studio or Model Manager (/model-manager).");
        if (!model.IsEnabled)
        {
            throw new ModelResolutionException(
                $"Image model '{model.DisplayName}' is disabled. Enable it in Model Manager (/model-manager).");
        }

        return await ResolveImageModelCoreAsync(model, sessionOverrideId: null, cancellationToken);
    }

    private async Task<ResolvedImageModel> ResolveImageModelCoreAsync(
        RegisteredModel model,
        string? sessionOverrideId,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();

        if (model.ModelKind != ModelKind.Image)
        {
            throw new ModelResolutionException(
                $"Model '{model.DisplayName}' is not an image model (ModelKind={model.ModelKind}). Assign an image-kind model to '{AppFunction.RolePlaySceneImage}' in Model Manager (/model-manager).");
        }

        ValidateSceneImagePromptMetadata(model);

        var provider = await _providerRepository.GetByIdAsync(model.ProviderId, cancellationToken);
        if (provider is null || !provider.IsEnabled)
        {
            throw new ModelResolutionException(
                $"The provider for model '{model.DisplayName}' is disabled. Enable the provider in Model Manager (/model-manager).");
        }

        if (provider.ImageCapability == ImageProviderCapability.None)
        {
            throw new ModelResolutionException(
                $"Provider '{provider.Name}' is not image-capable (ImageCapability=None). Set its image capability in Model Manager (/model-manager).");
        }

        if (provider.ContentPolicy == ImageContentPolicy.Unknown)
        {
            throw new ModelResolutionException(
                $"Image content policy not configured for provider '{provider.Name}'. Set its content policy (SFW-filtered or adult-allowed) in Model Manager (/model-manager).");
        }

        stopwatch.Stop();

        _logger.LogInformation(
            "Image model resolved: Function={Function}, Model={ModelIdentifier}, Provider={ProviderName}, Policy={ContentPolicy}, Capability={ImageCapability}, TotalMs={TotalMs}",
            AppFunction.RolePlaySceneImage,
            model.ModelIdentifier,
            provider.Name,
            provider.ContentPolicy,
            provider.ImageCapability,
            stopwatch.ElapsedMilliseconds);

        // Serverless image providers need the RunPod API key. Prefer the DB-encrypted key; if the
        // provider has none, fall back to the git-ignored ModelManagerSecrets (by CredentialReference,
        // then provider name, then the default "RunPod" key) and encrypt it for the client path. No
        // fallback default is ever invented — if no key is configured anywhere, the client will fail
        // fast with the RunPod 401.
        var apiKeyEncrypted = provider.ApiKeyEncrypted;
        if (string.IsNullOrEmpty(apiKeyEncrypted) && provider.ImageProtocol == ImageProtocol.ComfyUiServerless)
        {
            var secret = _secretProvider.Resolve(provider.CredentialReference)
                         ?? _secretProvider.Resolve(provider.Name)
                         ?? _secretProvider.Resolve("RunPod");
            if (!string.IsNullOrEmpty(secret))
            {
                apiKeyEncrypted = _encryptionService.Encrypt(secret);
            }
        }

        return new ResolvedImageModel(
            ProviderBaseUrl: provider.BaseUrl,
            ImageGenerationPath: provider.ImageGenerationPath,
            ProviderTimeoutSeconds: provider.TimeoutSeconds,
            ApiKeyEncrypted: apiKeyEncrypted,
            ModelIdentifier: model.ModelIdentifier,
            ContentPolicy: provider.ContentPolicy,
            ProviderName: provider.Name,
            IsSessionOverride: !string.IsNullOrEmpty(sessionOverrideId),
            SceneImageModelFamily: model.SceneImageModelFamily,
            PromptDialect: model.PromptDialect,
            ImageProtocol: provider.ImageProtocol,
            ComfyUiUrl: provider.ImageProtocol is ImageProtocol.ComfyUi or ImageProtocol.ComfyUiServerless ? provider.BaseUrl : null,
            QwenImage21: model.SceneImageModelFamily == SceneImageModelFamily.QwenImage21
                ? QwenImage21ModelSettings.Resolve(model)
                : null,
            Krea2: model.SceneImageModelFamily == SceneImageModelFamily.Krea2
                ? Krea2ModelSettings.Resolve(model)
                : null,
            RegisteredModelId: model.Id,
            // The label the operator knows the model by. Provenance that a PERSON reads (the image tag, the review
            // panel); nothing in the render branches on it.
            DisplayName: model.DisplayName);
    }

    public async Task<ResolvedIdentityImageModel> ResolveIdentityImageModelAsync(
        string? sessionOverrideId = null,
        CancellationToken cancellationToken = default)
    {
        var resolved = await ResolveImageModelAsync(sessionOverrideId, cancellationToken);

        var funcDefault = await _functionDefaultRepository.GetByFunctionAsync(AppFunction.RolePlaySceneImage, cancellationToken);
        var model = funcDefault is null ? null : await _modelRepository.GetByIdAsync(funcDefault.ModelId, cancellationToken);
        if (model is null)
        {
            throw new ModelResolutionException(
                $"No identity model configured for function '{AppFunction.RolePlaySceneImage}'. Configure its identity mechanism in Model Manager (/model-manager).");
        }

        return ResolveIdentityImageModelCore(resolved, model);
    }

    /// <inheritdoc />
    public async Task<ResolvedIdentityImageModel> ResolveIdentityImageModelByIdAsync(
        string modelId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(modelId))
        {
            throw new ModelResolutionException("A registered image model id is required to resolve a pinned identity image model.");
        }

        var model = await _modelRepository.GetByIdAsync(modelId, cancellationToken)
            ?? throw new ModelResolutionException($"Identity image model '{modelId}' was not found. Select an identity-capable image model in the Studio.");
        if (!model.IsEnabled)
        {
            throw new ModelResolutionException(
                $"Identity image model '{model.DisplayName}' is disabled. Enable it in Model Manager (/model-manager).");
        }

        var resolved = await ResolveImageModelByIdAsync(modelId, cancellationToken);
        return ResolveIdentityImageModelCore(resolved, model);
    }

    private ResolvedIdentityImageModel ResolveIdentityImageModelCore(
        ResolvedImageModel resolved,
        RegisteredModel model)
    {
        if (!Enum.TryParse<SceneImageIdentityMechanism>(model.IdentityMechanism, ignoreCase: true, out var mechanism)
            || mechanism == SceneImageIdentityMechanism.Unknown)
        {
            throw new ModelResolutionException(
                $"Identity mechanism not configured or unknown for model '{model.DisplayName}' (IdentityMechanism='{model.IdentityMechanism}'). " +
                "Set it to IpAdapter or PuLid in Model Manager (/model-manager).");
        }

        if (model.IdentityStrength is not { } strength || strength <= 0)
        {
            throw new ModelResolutionException(
                $"Identity strength not configured for model '{model.DisplayName}'. Set a positive IdentityStrength in Model Manager (/model-manager).");
        }

        if (string.IsNullOrWhiteSpace(model.IdentityAdapterRef))
        {
            throw new ModelResolutionException(
                $"Identity adapter reference not configured for model '{model.DisplayName}'. Set IdentityAdapterRef in Model Manager (/model-manager).");
        }

        _logger.LogInformation(
            "Identity image model resolved: Model={ModelIdentifier}, Mechanism={Mechanism}, Strength={Strength}, Adapter={Adapter}",
            resolved.ModelIdentifier,
            mechanism,
            strength,
            model.IdentityAdapterRef);

        return new ResolvedIdentityImageModel(
            ProviderBaseUrl: resolved.ProviderBaseUrl,
            ProviderTimeoutSeconds: resolved.ProviderTimeoutSeconds,
            ModelIdentifier: resolved.ModelIdentifier,
            ContentPolicy: resolved.ContentPolicy,
            ProviderName: resolved.ProviderName,
            Mechanism: mechanism,
            AdapterRef: model.IdentityAdapterRef.Trim(),
            ClipVisionRef: string.IsNullOrWhiteSpace(model.IdentityClipVisionRef) ? null : model.IdentityClipVisionRef.Trim(),
            IdentityStrength: strength,
            ApiKeyEncrypted: resolved.ApiKeyEncrypted,
            ImageProtocol: resolved.ImageProtocol);
    }

    /// <inheritdoc />
    public async Task<ResolvedVideoModel> ResolveVideoModelAsync(
        string? modelId = null,
        CancellationToken cancellationToken = default)
    {
        RegisteredModel model;
        if (!string.IsNullOrWhiteSpace(modelId))
        {
            model = await _modelRepository.GetByIdAsync(modelId, cancellationToken)
                ?? throw new ModelResolutionException(
                    $"Video model '{modelId}' was not found. Select an enabled video model in the Video Composer or "
                    + "Model Manager (/model-manager).");
            if (!model.IsEnabled)
            {
                throw new ModelResolutionException(
                    $"Video model '{model.DisplayName}' is disabled. Enable it in Model Manager (/model-manager).");
            }
        }
        else
        {
            var functionDefault = await _functionDefaultRepository
                .GetByFunctionAsync(AppFunction.RolePlaySceneVideo, cancellationToken)
                ?? throw new ModelResolutionException(
                    $"No video model configured for function '{AppFunction.RolePlaySceneVideo}'. Assign a video-kind "
                    + "model to 'RP Scene Video (Render)' in Model Manager (/model-manager).");

            model = await _modelRepository.GetByIdAsync(functionDefault.ModelId, cancellationToken)
                ?? throw new ModelResolutionException(
                    $"The default video model for function '{AppFunction.RolePlaySceneVideo}' is no longer available. "
                    + "Update the model assignment in Model Manager (/model-manager).");
            if (!model.IsEnabled)
            {
                throw new ModelResolutionException(
                    $"The default video model '{model.DisplayName}' is disabled. Enable it in Model Manager "
                    + "(/model-manager).");
            }
        }

        return await ResolveVideoModelCoreAsync(model, cancellationToken);
    }

    private async Task<ResolvedVideoModel> ResolveVideoModelCoreAsync(
        RegisteredModel model,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();

        if (model.ModelKind != ModelKind.Video)
        {
            throw new ModelResolutionException(
                $"Model '{model.DisplayName}' is not a video model (ModelKind={model.ModelKind}). Assign a "
                + $"video-kind model to '{AppFunction.RolePlaySceneVideo}' in Model Manager (/model-manager).");
        }

        if (!SceneImagePromptMetadata.IsCompatible(model.SceneImageModelFamily, model.PromptDialect))
        {
            throw new ModelResolutionException(
                $"Video model '{model.DisplayName}' declares family '{model.SceneImageModelFamily}' with dialect "
                + $"'{model.PromptDialect}', which is not a valid pair. Configure the model's video family and its "
                + "prompt dialect together in Model Manager (/model-manager).");
        }

        var provider = await _providerRepository.GetByIdAsync(model.ProviderId, cancellationToken);
        if (provider is null || !provider.IsEnabled)
        {
            throw new ModelResolutionException(
                $"The provider for video model '{model.DisplayName}' is disabled. Enable the provider in Model Manager "
                + "(/model-manager).");
        }

        if (provider.ImageProtocol is not (ImageProtocol.ComfyUi or ImageProtocol.ComfyUiServerless))
        {
            throw new ModelResolutionException(
                $"Provider '{provider.Name}' uses protocol '{provider.ImageProtocol}', but a video render is a "
                + "ComfyUI graph. Set the provider's image protocol to ComfyUI in Model Manager (/model-manager).");
        }

        // D-8 (operator constraint, 2026-10-06): NO content policy is required or consulted for video, and nothing
        // may block, flag or cap video content. The provider's image content policy is deliberately not read here
        // and must not be extended to this path.

        var refs = MiniMaxH3ModelSettings.Resolve(model);
        stopwatch.Stop();

        _logger.LogInformation(
            "Video model resolved: Function={Function}, Model={ModelIdentifier}, Provider={ProviderName}, "
            + "Family={Family}, Frames={FrameMin}-{FrameMax}, RenderTimeoutSeconds={RenderTimeoutSeconds}, TotalMs={TotalMs}",
            AppFunction.RolePlaySceneVideo,
            model.ModelIdentifier,
            provider.Name,
            model.SceneImageModelFamily,
            refs.FramePolicy.MinFrames,
            refs.FramePolicy.MaxFrames,
            refs.RenderTimeoutSeconds,
            stopwatch.ElapsedMilliseconds);

        return new ResolvedVideoModel(
            ProviderBaseUrl: provider.BaseUrl,
            ProviderTimeoutSeconds: provider.TimeoutSeconds,
            ApiKeyEncrypted: provider.ApiKeyEncrypted,
            ModelIdentifier: model.ModelIdentifier,
            ProviderName: provider.Name,
            Family: model.SceneImageModelFamily,
            PromptDialect: model.PromptDialect,
            ImageProtocol: provider.ImageProtocol,
            H3: refs,
            ComfyUiUrl: provider.BaseUrl,
            RegisteredModelId: model.Id);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<SceneImageModelChoice>> ListSceneVideoModelsAsync(
        CancellationToken cancellationToken = default)
    {
        var models = await _modelRepository.GetAllEnabledAsync(cancellationToken);
        var result = new List<SceneImageModelChoice>();
        foreach (var model in models
            .Where(item => item.ModelKind == ModelKind.Video)
            .OrderBy(item => item.DisplayName, StringComparer.OrdinalIgnoreCase))
        {
            var provider = await _providerRepository.GetByIdAsync(model.ProviderId, cancellationToken);
            result.Add(new SceneImageModelChoice(
                model.Id,
                model.DisplayName,
                model.ModelIdentifier,
                provider?.Name ?? "Unknown",
                HasIdentity: false)
            {
                ProviderId = model.ProviderId,
                IsDefaultModel = model.IsDefault,
                IsDefaultProvider = provider?.IsDefault ?? false,
                Family = model.SceneImageModelFamily,
                Dialect = model.PromptDialect,
                // The video reference ceiling comes from the model's own H3 qualification, so the References tab
                // plans its slots from configured data. A malformed row reports 0 here (listing must not throw) and
                // the render path remains the authority that fails fast with the exact reason.
                MaxReferences = TryResolveReferenceCapacity(model)
            });
        }

        return ModelChoiceOrdering.Order(result);
    }

    private int TryResolveReferenceCapacity(RegisteredModel model)
    {
        try
        {
            return MiniMaxH3ModelSettings.Resolve(model).MaxReferenceImages;
        }
        catch (Exception exception) when (exception is ModelResolutionException or JsonException)
        {
            _logger.LogWarning(
                exception,
                "Video reference capacity could not be resolved while listing video models: ModelId={ModelId}, Model={DisplayName}",
                model.Id,
                model.DisplayName);
            return 0;
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<SceneImageModelChoice>> ListSceneImageModelsAsync(
        bool identityCapableOnly,
        CancellationToken cancellationToken = default)
    {
        var models = await _modelRepository.GetAllEnabledAsync(cancellationToken);
        var result = new List<SceneImageModelChoice>();
        foreach (var model in models
            .Where(item => item.ModelKind == ModelKind.Image)
            .Where(item => string.IsNullOrWhiteSpace(item.ImageEditorDiffusionModel))
            .OrderBy(item => item.DisplayName, StringComparer.OrdinalIgnoreCase))
        {
            var provider = await _providerRepository.GetByIdAsync(model.ProviderId, cancellationToken);

            // Identity capability is the SAME decision the render makes (a configured IP-Adapter/PuLID mechanism
            // first, then the model's own reference slots), asked through the one resolver that owns it. A model
            // is offered here only if it can actually carry identity, so "offered" can never exceed "executable".
            var identityCapability = ResolveIdentityCapability(model, provider);
            if (identityCapableOnly && !identityCapability.IsAvailable)
                continue;

            result.Add(new SceneImageModelChoice(
                model.Id,
                model.DisplayName,
                model.ModelIdentifier,
                provider?.Name ?? "Unknown",
                HasIdentity: identityCapability.IsAvailable)
            {
                // Provider identity + the operator's default flags, so the picker can group by provider and put
                // the configured default at the top instead of each page deciding an order for itself.
                ProviderId = model.ProviderId,
                IsDefaultModel = model.IsDefault,
                IsDefaultProvider = provider?.IsDefault ?? false,
                Family = model.SceneImageModelFamily,
                Dialect = model.PromptDialect,
                // The model's own acceptance limit on reference count, so a step that offers slots plans from the
                // model's configured number. 0 = this model declares no reference capacity.
                MaxReferences = QwenImage21ModelSettings.TryResolveReferenceCapacity(model) ?? 0,
                // The strategies this model can actually execute, from the SAME decision the render makes, so a
                // reference panel built from this choice can never offer what the render would refuse.
                QualifiedStrategies = provider is null
                    ? ["TextOnly"]
                    : ReferenceStrategyResolver.ListAvailableStrategies(model, provider)
            });
        }

        // Defaults first, grouped by provider: the same order every picker renders.
        return ModelChoiceOrdering.Order(result);
    }

    /// <summary>
    /// Identity capability for a listed model. Listing must not throw — one malformed row would otherwise take
    /// out every picker on the page — so an unexplainable row is reported as not identity-capable and logged;
    /// the render path remains the authority that fails fast with the exact reason.
    /// </summary>
    private ReferenceStrategyResolution ResolveIdentityCapability(RegisteredModel model, Provider? provider)
    {
        if (provider is null)
        {
            return new(
                ReferenceStrategyResolutionStatus.Unqualified,
                ReferenceStrategyResolver.IdentityNativeMultiReference,
                $"Model '{model.DisplayName}' has no registered provider, so its identity capability cannot be resolved.");
        }

        try
        {
            return ReferenceStrategyResolver.ResolveIdentity(model, provider);
        }
        catch (Exception exception) when (exception is InvalidOperationException or JsonException)
        {
            _logger.LogWarning(
                exception,
                "Identity capability could not be resolved while listing scene image models: ModelId={ModelId}, Model={DisplayName}",
                model.Id,
                model.DisplayName);
            return new(
                ReferenceStrategyResolutionStatus.Unqualified,
                ReferenceStrategyResolver.IdentityNativeMultiReference,
                $"Model '{model.DisplayName}' identity capability could not be resolved: {exception.Message}");
        }
    }

    /// <inheritdoc />
    public async Task<ResolvedImageModel> ResolveImagePromptGenerationModelAsync(
        SceneImagePromptStyle promptStyle,
        string? preferredModelId,
        CancellationToken cancellationToken = default)
    {
        // Single deterministic decision path for the model whose compiler + content policy shape a
        // drafted prompt: (1) the user-pinned model when its family produces the requested style;
        // (2) otherwise the first enabled image model that produces that style (stable display-name
        // order, matching the Studio dropdown). No silent fallback values: if no enabled model can
        // produce the requested style this fails fast. Within a style the compiler is identical, so
        // the tie-break never changes the generated dialect.
        var effective = SceneImagePromptStyleResolver.Effective(promptStyle);

        if (!string.IsNullOrWhiteSpace(preferredModelId))
        {
            var preferred = await ResolveImageModelByIdAsync(preferredModelId, cancellationToken);
            if (SceneImagePromptStyleResolver.FromFamily(preferred.SceneImageModelFamily) == effective)
            {
                _logger.LogInformation(
                    "Scene-image prompt generation model resolved from the pinned selection: Model={ModelIdentifier}, Style={Style}",
                    preferred.ModelIdentifier,
                    effective);
                return preferred;
            }
        }

        var choices = await ListSceneImageModelsAsync(identityCapableOnly: false, cancellationToken);
        foreach (var choice in choices)
        {
            if (SceneImagePromptStyleResolver.FromFamilyDialect(choice.Family, choice.Dialect) != effective)
                continue;
            var resolved = await ResolveImageModelByIdAsync(choice.ModelId, cancellationToken);
            _logger.LogInformation(
                "Scene-image prompt generation model resolved from the {Style} family: Model={ModelIdentifier}, Provider={ProviderName}",
                effective,
                resolved.ModelIdentifier,
                choice.ProviderName);
            return resolved;
        }

        throw new ModelResolutionException(
            $"No enabled image model produces {SceneImagePromptStyleResolver.DisplayLabel(effective)} prompts. " +
            $"Enable a {SceneImagePromptStyleResolver.DisplayLabel(effective)} image model in Model Manager (/model-manager).");
    }

    public async Task<ResolvedMultimodalModel> ResolveAsync(
        AppFunction function,
        CancellationToken cancellationToken = default)
    {
        if (function is not AppFunction.RolePlaySceneImageEditPromptCompiler
            and not AppFunction.RolePlaySceneImageValidator)
        {
            throw new ModelResolutionException($"Function '{function}' is not a multimodal scene-image function.");
        }

        var functionDefault = await _functionDefaultRepository.GetByFunctionAsync(function, cancellationToken)
            ?? throw new ModelResolutionException($"No model configured for function '{function}'. Configure it in Model Manager (/model-manager).");
        var model = await _modelRepository.GetByIdAsync(functionDefault.ModelId, cancellationToken);
        if (model is null || !model.IsEnabled)
            throw new ModelResolutionException($"The configured model for function '{function}' is unavailable.");
        if (!model.SupportsImageInput)
            throw new ModelResolutionException($"Model '{model.DisplayName}' does not have image-input capability enabled.");

        var provider = await _providerRepository.GetByIdAsync(model.ProviderId, cancellationToken);
        if (provider is null || !provider.IsEnabled)
            throw new ModelResolutionException($"The configured provider for function '{function}' is unavailable.");

        var providerBaseUrl = Require(provider.BaseUrl, "provider base endpoint", function);
        if (!Uri.TryCreate(providerBaseUrl, UriKind.Absolute, out var providerUri)
            || providerUri.Scheme is not ("http" or "https"))
        {
            throw new ModelResolutionException($"Function '{function}' has an invalid provider base endpoint.");
        }
        var chatCompletionsPath = RequirePath(provider.ChatCompletionsPath, "chat completions path", function);
        var readinessPath = RequirePath(provider.ReadinessPath, "readiness path", function);
        Require(provider.ReadinessSuccessContractJson, "readiness success contract", function);
        Require(provider.LifecycleStrategyIdentifier, "lifecycle strategy", function);
        Require(provider.CredentialReference, "credential reference", function);
        var apiKeyEncrypted = provider.ApiKeyEncrypted;
        if (string.IsNullOrWhiteSpace(apiKeyEncrypted))
        {
            var credential = _secretProvider.Resolve(provider.CredentialReference);
            if (!string.IsNullOrWhiteSpace(credential))
                apiKeyEncrypted = _encryptionService.Encrypt(credential);
        }
        Require(apiKeyEncrypted, "inference credential", function);
        if (!Enum.TryParse<ModelLifecycleStrategy>(provider.LifecycleStrategyIdentifier, out var lifecycleStrategy)
            || lifecycleStrategy == ModelLifecycleStrategy.Unknown)
        {
            throw new ModelResolutionException($"Function '{function}' has invalid lifecycle strategy '{provider.LifecycleStrategyIdentifier}'.");
        }
        if (provider.ContentPolicy == ImageContentPolicy.Unknown)
            throw new ModelResolutionException($"Function '{function}' requires an explicit image content policy.");
        if (functionDefault.Temperature < 0)
            throw new ModelResolutionException($"Function '{function}' requires a non-negative configured temperature.");
        if (functionDefault.TopP is <= 0 or > 1)
            throw new ModelResolutionException($"Function '{function}' requires configured top-p in the range (0, 1].");

        var acceptedMediaTypes = RequireMediaTypes(model.AcceptedInputMediaTypes, function);
        return new ResolvedMultimodalModel(
            provider.Id,
            model.Id,
            providerBaseUrl,
            chatCompletionsPath,
            readinessPath,
            provider.ReadinessSuccessContractJson!,
            RequirePositive(provider.TimeoutSeconds, "request timeout", function),
            RequirePositive(provider.TransitionTimeoutSeconds, "transition timeout", function),
            RequirePositive(provider.TransitionMarginSeconds, "transition margin", function),
            provider.CredentialReference!,
            apiKeyEncrypted,
            Require(model.ModelIdentifier, "model identifier", function),
            Require(provider.Name, "provider name", function),
            provider.ContentPolicy,
            lifecycleStrategy,
            RequirePositive(model.MaximumInputImages, "maximum input images", function),
            RequirePositive(model.MaximumInputImageBytes, "maximum input image bytes", function),
            RequirePositive(model.MaximumInputImagePixels, "maximum input image pixels", function),
            RequirePositive(model.MaximumInputImageDimension, "maximum input image dimension", function),
            acceptedMediaTypes,
            RequirePositive(model.MaximumResponseBytes, "maximum response bytes", function),
            RequirePositive(provider.MaximumActiveRequests, "maximum active requests", function),
            RequirePositive(provider.QueueCapacity, "queue capacity", function),
            functionDefault.Temperature,
            functionDefault.TopP,
            RequirePositive(functionDefault.MaxTokens, "maximum output tokens", function),
            model.RuntimeRevision,
            model.ArtifactRevision)
        {
            SupportsThinkingControl = model.SupportsThinkingControl,
            ThinkingMode = functionDefault.ThinkingMode
        };
    }

    private static IReadOnlySet<string> RequireMediaTypes(string? configured, AppFunction function)
    {
        Require(configured, "accepted input media types", function);
        var values = configured!.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (values.Count == 0 || values.Any(value => !value.StartsWith("image/", StringComparison.OrdinalIgnoreCase)))
            throw new ModelResolutionException($"Function '{function}' has invalid accepted input media types.");
        return values;
    }

    /// <summary>
    /// True for a loopback or RFC1918 base endpoint — an inference server this app runs itself (LM Studio,
    /// llama.cpp, Ollama). Used to decide whether llama.cpp-style reasoning suppression may be sent.
    /// </summary>
    private static bool IsSelfHostedRuntime(string? baseUrl)
    {
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri))
            return false;
        if (uri.IsLoopback)
            return true;
        if (!System.Net.IPAddress.TryParse(uri.Host, out var address))
            return false;

        var bytes = address.GetAddressBytes();
        if (address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
        {
            return bytes[0] == 10
                || (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31)
                || (bytes[0] == 192 && bytes[1] == 168);
        }

        // IPv6: fc00::/7 unique-local, fe80::/10 link-local.
        return (bytes[0] & 0xFE) == 0xFC || (bytes[0] == 0xFE && (bytes[1] & 0xC0) == 0x80);
    }

    private static void ValidateSceneImagePromptMetadata(RegisteredModel model)
    {
        if (!string.IsNullOrWhiteSpace(model.ImageEditorDiffusionModel))
        {
            throw new ModelResolutionException(
                $"Image model '{model.DisplayName}' is configured as a source-image editor and cannot be used for text-to-image generation.");
        }

        var compatible = (model.SceneImageModelFamily, model.PromptDialect) switch
        {
            (SceneImageModelFamily.Pony, SceneImagePromptDialect.PonyV6Tags) => true,
            (SceneImageModelFamily.Sdxl, SceneImagePromptDialect.SdxlNaturalLanguage) => true,
            (SceneImageModelFamily.Krea2, SceneImagePromptDialect.Krea2NaturalLanguage) => true,
            (SceneImageModelFamily.Api, SceneImagePromptDialect.NaturalLanguage) => true,
            (SceneImageModelFamily.Flux, SceneImagePromptDialect.FluxNaturalLanguage) => true,
            (SceneImageModelFamily.QwenImage21, SceneImagePromptDialect.NaturalLanguage) => true,
            _ => false
        };

        if (!compatible)
        {
            throw new ModelResolutionException(
                $"Image model '{model.DisplayName}' has missing or incompatible scene-image family metadata " +
                $"(Family={model.SceneImageModelFamily}, PromptDialect={model.PromptDialect}). " +
                "Configure a compatible image family and prompt dialect in Model Manager (/model-manager).");
        }
    }

    private static string Require(string? value, string name, AppFunction function) =>
        !string.IsNullOrWhiteSpace(value)
            ? value
            : throw new ModelResolutionException($"Function '{function}' requires configured {name}.");

    private static string RequirePath(string? value, string name, AppFunction function)
    {
        var path = Require(value, name, function);
        if (!path.StartsWith("/", StringComparison.Ordinal) || path.StartsWith("//", StringComparison.Ordinal))
            throw new ModelResolutionException($"Function '{function}' has invalid configured {name}.");
        return path;
    }

    private static int RequirePositive(int? value, string name, AppFunction function) =>
        value is > 0 ? value.Value : throw new ModelResolutionException($"Function '{function}' requires positive configured {name}.");

    private static long RequirePositive(long? value, string name, AppFunction function) =>
        value is > 0 ? value.Value : throw new ModelResolutionException($"Function '{function}' requires positive configured {name}.");
}
