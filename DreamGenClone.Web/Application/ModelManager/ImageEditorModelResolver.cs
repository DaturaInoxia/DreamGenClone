using DreamGenClone.Application.ModelManager;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Application.RolePlay;

namespace DreamGenClone.Web.Application.ModelManager;

/// <summary>Single configuration-resolution path for the Qwen source-image editor.</summary>
public sealed class ImageEditorModelResolver : IImageEditorModelResolver
{
    private readonly IFunctionDefaultRepository _functionDefaultRepository;
    private readonly IRegisteredModelRepository _modelRepository;
    private readonly IProviderRepository _providerRepository;
    private readonly IModelManagerSecretProvider _secretProvider;
    private readonly IApiKeyEncryptionService _encryptionService;

    public ImageEditorModelResolver(
        IFunctionDefaultRepository functionDefaultRepository,
        IRegisteredModelRepository modelRepository,
        IProviderRepository providerRepository,
        IModelManagerSecretProvider secretProvider,
        IApiKeyEncryptionService encryptionService)
    {
        _functionDefaultRepository = functionDefaultRepository;
        _modelRepository = modelRepository;
        _providerRepository = providerRepository;
        _secretProvider = secretProvider;
        _encryptionService = encryptionService;
    }

    public async Task<ResolvedImageEditorModel> ResolveAsync(CancellationToken cancellationToken = default)
    {
        var functionDefault = await _functionDefaultRepository.GetByFunctionAsync(
            AppFunction.RolePlaySceneImageEditor, cancellationToken)
            ?? throw new ModelResolutionException(
                $"No image editor model configured for function '{AppFunction.RolePlaySceneImageEditor}'. Configure an image model and its Qwen editor workflow in Model Manager (/model-manager).");

        return await ResolveByIdAsync(functionDefault.ModelId, cancellationToken);
    }

    public async Task<ResolvedImageEditorModel> ResolveByIdAsync(
        string modelId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(modelId))
            throw new ModelResolutionException("An exact image editor model ID is required.");

        var model = await _modelRepository.GetByIdAsync(modelId.Trim(), cancellationToken);
        if (model is null || !model.IsEnabled)
        {
            throw new ModelResolutionException(
                $"Image editor model '{modelId}' is not available. Choose an enabled editor model in Model Manager (/model-manager).");
        }

        if (model.ModelKind != ModelKind.Image)
        {
            throw new ModelResolutionException(
                $"Model '{model.DisplayName}' is not an image model (ModelKind={model.ModelKind}). Assign an image-kind model to '{AppFunction.RolePlaySceneImageEditor}' in Model Manager (/model-manager).");
        }

        var provider = await _providerRepository.GetByIdAsync(model.ProviderId, cancellationToken);
        if (provider is null || !provider.IsEnabled)
        {
            throw new ModelResolutionException(
                $"The provider for image editor model '{model.DisplayName}' is disabled. Enable it in Model Manager (/model-manager).");
        }

        if (provider.ImageCapability == ImageProviderCapability.None)
        {
            throw new ModelResolutionException(
                $"Provider '{provider.Name}' is not image-capable (ImageCapability=None). Set its image capability in Model Manager (/model-manager).");
        }

        if (provider.ImageProtocol is not (ImageProtocol.ComfyUi or ImageProtocol.ComfyUiServerless))
        {
            throw new ModelResolutionException(
                $"Image editor provider '{provider.Name}' must use the ComfyUI or RunPod Serverless image protocol. Set Image Protocol to ComfyUI or ComfyUI Serverless in Model Manager (/model-manager).");
        }

        if (provider.ContentPolicy == ImageContentPolicy.Unknown)
        {
            throw new ModelResolutionException(
                $"Image content policy not configured for image editor provider '{provider.Name}'. Set its content policy in Model Manager (/model-manager).");
        }

        // The graph shape is configured data, never inferred from artifact names. A ComfyUI-protocol
        // editor must declare it; a serverless editor always runs the merged-checkpoint graph, so any
        // other declared value is a configuration conflict rather than something to silently ignore.
        var graphKind = ImageEditorGraphKinds.ParseOrNull(model.ImageEditorGraphKind);
        if (provider.ImageProtocol == ImageProtocol.ComfyUi && graphKind is null)
        {
            throw new ModelResolutionException(
                $"Image editor model '{model.DisplayName}' has no editor graph configured. Set 'Editor Graph' in Model Manager (/model-manager): '{ImageEditorGraphKinds.SplitUnet}' for separate diffusion-model/text-encoder/VAE artifacts, or '{ImageEditorGraphKinds.MergedCheckpoint}' for a single merged checkpoint such as Qwen-Rapid-AIO-NSFW-v23.safetensors.");
        }
        if (provider.ImageProtocol == ImageProtocol.ComfyUiServerless && graphKind is not null && graphKind != ImageEditorGraphKind.MergedCheckpoint)
        {
            throw new ModelResolutionException(
                $"Image editor model '{model.DisplayName}' uses the RunPod Serverless protocol, which requires the '{ImageEditorGraphKinds.MergedCheckpoint}' editor graph. Set 'Editor Graph' to '{ImageEditorGraphKinds.MergedCheckpoint}' or clear it in Model Manager (/model-manager).");
        }

        // Serverless image editors need the RunPod API key. Prefer the DB-encrypted key; if the
        // provider has none, fall back to the git-ignored ModelManagerSecrets (by CredentialReference,
        // then provider name, then the default "RunPod" key) and encrypt it for the client path —
        // mirroring ModelResolutionService for generation/identity. No fallback default is invented;
        // if no key is configured anywhere, the serverless client fails fast with the RunPod 401.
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

        // Editor LoRA is an explicitly configured pair, never defaulted. An absent name means "no LoRA"
        // (a configured state, not a fallback). A configured name requires an explicit positive strength,
        // and a strength without a name is a configuration conflict rather than something to ignore
        // silently — the same contract CharacterLoraRepository applies to identity LoRA bindings.
        var loraName = string.IsNullOrWhiteSpace(model.ImageEditorLoraName)
            ? null
            : model.ImageEditorLoraName.Trim();
        if (loraName is null && model.ImageEditorLoraStrength is not null)
        {
            throw new ModelResolutionException(
                $"Image editor model '{model.DisplayName}' has an editor LoRA strength configured without an editor LoRA name. Set 'Editor LoRA' in Model Manager (/model-manager), or clear the strength.");
        }
        if (loraName is not null && model.ImageEditorLoraStrength is not > 0)
        {
            throw new ModelResolutionException(
                $"Image editor model '{model.DisplayName}' configures editor LoRA '{loraName}' without an explicit positive strength. Set 'Editor LoRA Strength' in Model Manager (/model-manager).");
        }

        // A LoRA capability names what the configured LoRA is FOR. MultiAngleCamera is a real contract: it needs a
        // LoRA (the trigger grammar lives in the LoRA, not in the checkpoint) and the graph the adapter was trained
        // for - the 2511 adapters on a 2511 graph, the 2.1 QMA adapter on the 2.1 native graph. A capability without
        // its LoRA, or on a graph the LoRA was not trained for, is a configuration conflict rather than something to
        // ignore.
        var loraCapability = ImageEditorLoraCapabilities.ParseOrNone(model.ImageEditorLoraCapability);
        string? cameraTrigger = null;
        if (loraCapability == ImageEditorLoraCapability.MultiAngleCamera)
        {
            if (loraName is null)
            {
                throw new ModelResolutionException(
                    $"Image editor model '{model.DisplayName}' declares the multi-angle camera LoRA capability but configures no editor LoRA. Set 'Editor LoRA' in Model Manager (/model-manager), or clear the capability.");
            }

            try
            {
                cameraTrigger = MultiAngleCameraTokens.ResolveTrigger(loraName);
            }
            catch (InvalidOperationException ex)
            {
                throw new ModelResolutionException(ex.Message, ex);
            }

            if (cameraTrigger == MultiAngleCameraTokens.QmaTrigger)
            {
                if (graphKind != ImageEditorGraphKind.QwenImage21Native)
                {
                    throw new ModelResolutionException(
                        $"Image editor model '{model.DisplayName}' declares the 2.1 QMA camera LoRA, which requires the " +
                        $"'QwenImage21Native' editor graph. Its graph is '{model.ImageEditorGraphKind}'. Set 'Editor Graph' in Model Manager (/model-manager).");
                }
            }
            else if (graphKind is not (ImageEditorGraphKind.MergedCheckpoint or ImageEditorGraphKind.SplitUnet))
            {
                throw new ModelResolutionException(
                    $"Image editor model '{model.DisplayName}' declares the multi-angle camera LoRA capability, which requires a 2511 editor graph ('MergedCheckpoint' or 'SplitUnet'). Its graph is '{model.ImageEditorGraphKind}'. Set 'Editor Graph' in Model Manager (/model-manager).");
            }
        }

        // 2.1 native editing carries its reference pixel budget with the capability it was qualified
        // for, so it is required exactly for that graph kind. Never inferred, never defaulted.
        // Note: the configured 'AuraFlow shift' and 'CFGNorm strength' are validated and persisted for
        // every editor row, but the QwenImage21Native graph emits neither ModelSamplingAuraFlow nor
        // CFGNorm, so both values are inert for this kind (as they are for the other kinds that do not
        // emit those nodes). They are still resolved from configuration above — not defaulted.
        int? resolutionBudget = null;
        if (graphKind == ImageEditorGraphKind.QwenImage21Native)
        {
            resolutionBudget = QwenImage21ModelSettings.ResolveReferenceResolutionBudget(model);
        }

        return new ResolvedImageEditorModel(
            ComfyUiUrl: provider.BaseUrl,
            ProviderTimeoutSeconds: provider.TimeoutSeconds,
            ApiKeyEncrypted: apiKeyEncrypted,
            ModelIdentifier: model.ModelIdentifier,
            ProviderName: provider.Name,
            ContentPolicy: provider.ContentPolicy,
            DiffusionModel: RequiredText(model.ImageEditorDiffusionModel, "diffusion model", model),
            TextEncoder: RequiredText(model.ImageEditorTextEncoder, "text encoder", model),
            Vae: RequiredText(model.ImageEditorVae, "VAE", model),
            Steps: RequiredPositive(model.ImageEditorSteps, "steps", model),
            Cfg: RequiredNonNegative(model.ImageEditorCfg, "CFG", model),
            Sampler: RequiredText(model.ImageEditorSampler, "sampler", model),
            Scheduler: RequiredText(model.ImageEditorScheduler, "scheduler", model),
            Denoise: RequiredNonNegative(model.ImageEditorDenoise, "denoise", model),
            AuraFlowShift: RequiredNonNegative(model.ImageEditorAuraFlowShift, "AuraFlow shift", model),
            CfgNormStrength: RequiredNonNegative(model.ImageEditorCfgNormStrength, "CFGNorm strength", model),
            ImageProtocol: provider.ImageProtocol,
            RegisteredModelId: model.Id,
            GraphKind: graphKind,
            LoraName: loraName,
            LoraStrength: model.ImageEditorLoraStrength,
            ResolutionBudget: resolutionBudget,
            SceneImageModelFamily: model.SceneImageModelFamily,
            LoraCapability: loraCapability);
    }

    public async Task<IReadOnlyList<SceneImageModelChoice>> ListImageEditorModelsAsync(
        CancellationToken cancellationToken = default)
    {
        var choices = new List<SceneImageModelChoice>();
        foreach (var model in await _modelRepository.GetAllEnabledAsync(cancellationToken))
        {
            if (model.ModelKind != ModelKind.Image)
                continue;
            try
            {
                var resolved = await ResolveByIdAsync(model.Id, cancellationToken);
                var provider = await _providerRepository.GetByIdAsync(model.ProviderId, cancellationToken);
                choices.Add(new SceneImageModelChoice(
                    model.Id, model.DisplayName, model.ModelIdentifier, resolved.ProviderName, false)
                {
                    // Provider identity + the operator's default flags, so the picker can group by provider and put
                    // the configured default at the top instead of the page deciding an order for itself.
                    ProviderId = model.ProviderId,
                    IsDefaultModel = model.IsDefault,
                    IsDefaultProvider = provider?.IsDefault ?? false,
                    Family = model.SceneImageModelFamily,
                    Dialect = model.PromptDialect,
                    // The model's own acceptance limit, so the composer plans from the model's number instead of one a
                    // host might guess. 0 = declares no reference capacity.
                    MaxReferences = QwenImage21ModelSettings.TryResolveReferenceCapacity(model) ?? 0,
                    // The strategies this editor model can actually execute, from the SAME decision the edit render
                    // makes. The edit surface used to hardcode ["TextOnly","NativeMultiReference"], which hid every
                    // other strategy a model qualifies for (reference conditioning included) and would have offered
                    // native references on a model that has none.
                    QualifiedStrategies = provider is null
                        ? ["TextOnly"]
                        : ReferenceStrategyResolver.ListAvailableStrategies(model, provider),
                    // The camera tab lists only models whose editor LoRA declares the multi-angle capability.
                    SupportsMultiAngleCamera = resolved.LoraCapability == ImageEditorLoraCapability.MultiAngleCamera,
                    CameraTrigger = resolved.LoraCapability == ImageEditorLoraCapability.MultiAngleCamera
                        ? MultiAngleCameraTokens.ResolveTrigger(resolved.LoraName)
                        : null
                });
            }
            catch (ModelResolutionException)
            {
                // The selector lists only fully configured, callable editor models.
            }
        }
        return ModelChoiceOrdering.Order(choices);
    }
    private static string RequiredText(string? value, string setting, RegisteredModel model) =>
        string.IsNullOrWhiteSpace(value)
            ? throw MissingSetting(setting, model)
            : value.Trim();

    private static int RequiredPositive(int? value, string setting, RegisteredModel model) =>
        !value.HasValue || value.Value <= 0
            ? throw MissingSetting(setting, model)
            : value.Value;

    private static double RequiredNonNegative(double? value, string setting, RegisteredModel model) =>
        !value.HasValue || value.Value < 0
            ? throw MissingSetting(setting, model)
            : value.Value;

    private static ModelResolutionException MissingSetting(string setting, RegisteredModel model) => new(
        $"Image editor model '{model.DisplayName}' is missing required Qwen editor setting '{setting}'. Configure it in Model Manager (/model-manager).");
}