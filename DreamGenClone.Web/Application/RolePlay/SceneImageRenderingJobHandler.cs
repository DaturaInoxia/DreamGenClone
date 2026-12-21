using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.ModelManager;
using DreamGenClone.Application.Processing;
using DreamGenClone.Application.RolePlay;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.Processing;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Application.BackgroundJobs;
using DreamGenClone.Web.Application.ModelManager;
using DreamGenClone.Web.Application.RolePlay.Editing;
using DreamGenClone.Web.Application.RolePlay.ImageStep;
using DreamGenClone.Web.Application.RolePlay.Models;
using Microsoft.Extensions.Logging;

namespace DreamGenClone.Web.Application.RolePlay;

/// <summary>
/// Renders an image from a prompt snapshot using the configured image model. Marks the image
/// record Generating → Complete/Failed.
/// </summary>
public sealed class SceneImageRenderingJobHandler : IBackgroundJobHandler, IDurableBackgroundJobHandler
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ISceneImageRepository _repository;
    private readonly ISceneImageStorageService _storage;
    private readonly IModelResolutionService _modelResolutionService;
    private readonly IImageGenerationClient _imageClient;
    private readonly IIdentityConditionedImageClient _identityClient;
    private readonly IIdentityControlledRequestCompiler _identityRequestCompiler;
    private readonly IPoseConditionedImageClient _poseClient;
    private readonly IPoseImageModelResolver _poseResolver;
    private readonly ISceneImagePromptCompilerRegistry _compilerRegistry;
    // B-135 D10: the negative prompt is the CHECKPOINT PROFILE's declared value. This is the only source; the
    // compiler no longer carries one, and a profile declares an empty negative unless external research requires it.
    private readonly IImageCompilerProfileResolver _compilerProfileResolver;
    private readonly IRolePlayDebugEventSink _debugEventSink;
    private readonly ILogger<SceneImageRenderingJobHandler> _logger;
    private readonly IProducedImageRepository _producedImages;

    /// <summary>
    /// Optional: only a native-reference render needs it, and such a render fails fast when it is absent
    /// rather than degrading to a prompt-only image that silently drops the references.
    /// </summary>
    private readonly IReferenceConditionedImageClient? _referenceConditionedClient;

    /// <summary>
    /// Optional: only a native-reference render that carries approved scene-asset references needs it,
    /// and such a render fails fast when it is absent rather than dropping the references.
    /// </summary>
    private readonly MediaEditReferenceResolver? _referenceResolver;

    /// <summary>Optional: only a native-reference render that carries identity faces needs it.</summary>
    private readonly ICharacterImageAssetStorageService? _identityStorage;

    /// <summary>Owns the ONE identity mechanism decision (IP-Adapter/PuLID graph vs the model's own reference slots).</summary>
    private readonly IReferenceStrategyResolver _referenceStrategyResolver;

    /// <summary>Resolves the approved canonical face a selected identity pack contributes.</summary>
    private readonly IdentityFaceReferenceResolver? _identityFaceResolver;

    /// <summary>
    /// Optional: only a native-reference render whose step bound an identity-pack BODY reference needs it, and such a
    /// render fails fast when it is absent rather than leaving the build to the model.
    /// </summary>
    private readonly IdentityBodyReferenceResolver? _identityBodyResolver;

    /// <summary>
    /// Optional: only a render that SELECTED a character LoRA needs it, and such a render fails fast when it is
    /// absent rather than rendering the character without their identity (which would be indistinguishable from a
    /// render that applied it). A render that selected none never asks for it.
    /// </summary>
    private readonly ISceneImageCharacterLoraResolver? _characterLoraResolver;

    /// <summary>
    /// Optional: only a render that SELECTED a scene LoRA (unlock / act / anatomy / style) needs it, and such a
    /// render fails fast when it is absent rather than rendering without the LoRA the operator picked (which would be
    /// indistinguishable from a render that applied it). A render that selected none never asks for it.
    /// </summary>
    private readonly ISceneLoraResolver? _sceneLoraResolver;

    /// <summary>
    /// Optional: the compiled brief this render's record points at, read for its frame-space blocking so the role
    /// clause can name each character by POSITION instead of by pack view (B-157).
    ///
    /// <para>
    /// Absent, or a record with no brief, or a brief compiled before framing existed all mean "no frame was derived":
    /// the clause then uses the established scene-level form, which is what every render did before this feature.
    /// That is an optional input being absent, not a configured value being substituted — a still that HAS a brief
    /// always has its blocking read from it, and the frame is never re-derived at render time (a later staging-profile
    /// edit must not rewrite how a past render was framed).
    /// </para>
    /// </summary>
    private readonly ICompiledMediaBriefRepository? _briefs;

    public SceneImageRenderingJobHandler(
        ISceneImageRepository repository,
        ISceneImageStorageService storage,
        IModelResolutionService modelResolutionService,
        IImageGenerationClient imageClient,
        IIdentityConditionedImageClient identityClient,
        IIdentityControlledRequestCompiler identityRequestCompiler,
        IPoseConditionedImageClient poseClient,
        IPoseImageModelResolver poseResolver,
        ISceneImagePromptCompilerRegistry compilerRegistry,
        IImageCompilerProfileResolver compilerProfileResolver,
        IRolePlayDebugEventSink debugEventSink,
        ILogger<SceneImageRenderingJobHandler> logger,
        IProducedImageRepository producedImages,
        IReferenceConditionedImageClient? referenceConditionedClient = null,
        MediaEditReferenceResolver? referenceResolver = null,
        ICharacterImageAssetStorageService? identityStorage = null,
        IReferenceStrategyResolver? referenceStrategyResolver = null,
        IdentityFaceReferenceResolver? identityFaceResolver = null,
        IdentityBodyReferenceResolver? identityBodyResolver = null,
        ISceneImageCharacterLoraResolver? characterLoraResolver = null,
        ISceneLoraResolver? sceneLoraResolver = null,
        ICompiledMediaBriefRepository? briefs = null)
    {
        _repository = repository;
        _storage = storage;
        _modelResolutionService = modelResolutionService;
        _imageClient = imageClient;
        _identityClient = identityClient;
        _identityRequestCompiler = identityRequestCompiler;
        _poseClient = poseClient;
        _poseResolver = poseResolver;
        _compilerRegistry = compilerRegistry;
        _compilerProfileResolver = compilerProfileResolver;
        _debugEventSink = debugEventSink;
        _logger = logger;
        _producedImages = producedImages;
        _referenceConditionedClient = referenceConditionedClient;
        _referenceResolver = referenceResolver;
        _identityStorage = identityStorage;
        _referenceStrategyResolver = referenceStrategyResolver;
        _identityFaceResolver = identityFaceResolver;
        _identityBodyResolver = identityBodyResolver;
        _characterLoraResolver = characterLoraResolver;
        _sceneLoraResolver = sceneLoraResolver;
        _briefs = briefs;
    }

    public string JobType => BackgroundJobTypes.SceneImageRendering;

    public async Task HandleAsync(BackgroundJobEnvelope job, CancellationToken cancellationToken)
        => await HandlePayloadAsync(job.PayloadJson, cancellationToken);

    public async Task HandleAsync(DurableBackgroundJob job, CancellationToken cancellationToken = default)
        => await HandlePayloadAsync(job.PayloadJson, cancellationToken);

    private async Task HandlePayloadAsync(string payloadJson, CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Deserialize<SceneImageRenderingJobPayload>(payloadJson, JsonOptions)
            ?? throw new InvalidOperationException("Scene image rendering job payload is missing or invalid.");

        if (string.IsNullOrWhiteSpace(payload.SessionId))
            throw new InvalidOperationException("Scene image rendering payload is missing SessionId.");
        if (string.IsNullOrWhiteSpace(payload.InteractionId))
            throw new InvalidOperationException("Scene image rendering payload is missing InteractionId.");
        if (string.IsNullOrWhiteSpace(payload.ImageRecordId))
            throw new InvalidOperationException("Scene image rendering payload is missing ImageRecordId.");

        var image = await _repository.GetImageAsync(payload.ImageRecordId, cancellationToken)
            ?? throw new InvalidOperationException($"Scene image record '{payload.ImageRecordId}' was not found.");

        if (image.Status is SceneImageStatus.Complete or SceneImageStatus.Cancelled)
        {
            _logger.LogDebug("Skipping scene image rendering; already terminal: ImageRecordId={ImageRecordId}, Status={Status}", image.Id, image.Status);
            return;
        }

        // Mark generating so the UI shows progress (monotonic forward transition).
        image.Status = SceneImageStatus.Generating;
        image.StartedUtc ??= DateTime.UtcNow;
        image.UpdatedUtc = DateTime.UtcNow;
        await _repository.InsertImageAsync(image, cancellationToken);

        ResolvedImageModel? resolved = null;
        try
        {
            // Resolve the image model + provider content policy (fail-fast, no fallback). A user-pinned
            // model (RequestedModelId) wins; otherwise the configured default for RolePlaySceneImage.
            resolved = string.IsNullOrWhiteSpace(image.RequestedModelId)
                ? await _modelResolutionService.ResolveImageModelAsync(null, cancellationToken)
                : await _modelResolutionService.ResolveImageModelByIdAsync(image.RequestedModelId, cancellationToken);
            var compiler = _compilerRegistry.Resolve(resolved.SceneImageModelFamily, resolved.PromptDialect);

            var prompt = image.PromptSnapshot;

            var stopwatch = Stopwatch.StartNew();
            var negative = await ResolveNegativePromptAsync(resolved, cancellationToken);
            var injectedPrompt = InjectPlaceholders(prompt, image.SettingsJson);
            // The seed is decided HERE, once, for two reasons. A caller can PIN one (the composer's Seed box) or leave
            // it blank to ask for a NEW result; either way the number below is the one the sampler receives, so it can
            // be RECORDED. Drawing it inside the workflow builder — which is what happens when null is passed straight
            // through — makes the value unknowable, and an image nobody can reproduce is an image nobody can build on.
            // The asset render has always followed this rule; the scene render passed null through, so the seed was not
            // on the row and the image card's reload had nothing to reload.
            var seed = ResolveSeed(image.SettingsJson) ?? Random.Shared.Next(0, int.MaxValue);
            image.Seed = seed;

            // Character LoRA identity, chosen per render. A render that selected no LoRA gets an empty list and its
            // resolved model, prompt and graph stay EXACTLY as they were, so the reference/IP-Adapter route is
            // untouched for every other render. The trigger token goes into the prompt here, before the audit
            // event, because an audit that showed the prompt without the token would not be the prompt we sent.
            var characterLoras = await ResolveCharacterLorasAsync(resolved, image.SettingsJson, cancellationToken);
            if (characterLoras.Count > 0)
            {
                resolved = resolved with { Loras = characterLoras };
                injectedPrompt = CharacterLoraPromptTokens.Prepend(injectedPrompt, characterLoras);
            }

            // Scene LoRAs (non-identity: unlock / act / anatomy / style), the operator's multi-select. Resolved from
            // the catalog and filtered to this model's family; a render that selected none gets an empty list and its
            // graph is byte-identical to one made before the catalog existed. Chained BEFORE the character LoRAs
            // above (the graph builder orders them), so identity stays closest to the subject.
            var sceneLoras = await ResolveSceneLorasAsync(resolved, image.SettingsJson, cancellationToken);
            if (sceneLoras.Count > 0)
            {
                resolved = resolved with { SceneLoras = sceneLoras };
            }

            // Permanent observability: record the EXACT payload the app submits to ComfyUI so the
            // submitted positive/negative/seed/checkpoint can be audited against the script or
            // provider results, and verified unchanged from the user's pasted prompt.
            await WriteDebugEventAsync("SceneImageRequestSubmitted", payload.SessionId, payload.InteractionId, new
            {
                recordId = image.Id,
                checkpoint = resolved.ModelIdentifier,
                provider = resolved.ProviderName,
                protocol = resolved.ImageProtocol,
                size = image.ImageSize,
                seed = seed.ToString(),
                positive = injectedPrompt,
                negative = negative ?? "(baseline client negative)",
                // The sampler recipe is part of the audited request: without it a wrong-envelope render (the 2.1
                // cfg-5 / dpmpp_2m_sde case found on 2026-09-24) cannot be told apart from a bad prompt.
                family = resolved.SceneImageModelFamily.ToString(),
                steps = ResolveAuditedSteps(resolved, image.SettingsJson),
                cfg = ResolveAuditedCfg(resolved, image.SettingsJson),
                sampler = ResolveAuditedSampler(resolved, image.SettingsJson),
                scheduler = ResolveAuditedScheduler(resolved, image.SettingsJson),
                // The LoRA chains belong in the audited request for the same reason the sampler recipe does: an
                // image made with version 1 of a character's LoRA must be tellable apart from version 2, the
                // recorded checksum is what makes that comparison exact rather than eyeballed, and an image made
                // with an unlock or an act LoKr in the stack must be tellable apart from one made without it.
                sceneLoras = sceneLoras.Select(lora => new
                {
                    file = lora.FileName,
                    strength = lora.Strength,
                    purpose = lora.Purpose
                }).ToArray(),
                loras = characterLoras.Select(lora => new
                {
                    artifactId = lora.ArtifactId,
                    character = lora.CharacterName,
                    file = lora.FileName,
                    strength = lora.Strength,
                    sha256 = lora.Sha256,
                    triggerToken = lora.TriggerToken
                }).ToArray()
            }, cancellationToken);

            byte[] bytes;
            var poseReference = ReadPoseReference(image.SettingsJson);

            // HOW this model carries a pose is decided ONCE, by the same resolver that owns every other
            // capability question. Two mechanisms exist and they are not interchangeable: a configured OpenPose
            // ControlNet graph conditions the sampler, while a native-reference model takes the skeleton as one
            // more reference image in the same call (measured 2026-09-23: 2.1 follows the skeleton's geometry
            // even when the prompt says the opposite). A model that qualifies neither fails here with its reason
            // rather than rendering without the pose.
            ReferenceStrategyResolution? poseStrategy = null;
            if (poseReference is not null)
                poseStrategy = await ResolvePoseStrategyAsync(image, resolved, cancellationToken);
            var poseIsNative = poseStrategy is not null
                && string.Equals(poseStrategy.Strategy, ReferenceStrategyResolver.IdentityNativeMultiReference, StringComparison.OrdinalIgnoreCase);

            if (image.RenderMode == SceneImageRenderMode.NativeReference)
            {
                if (poseReference is not null && !poseIsNative)
                {
                    throw new InvalidOperationException(
                        "A native-reference render cannot run the pose ControlNet graph: this model carries a pose by "
                        + $"'{poseStrategy!.Strategy}'. Use the pose-conditioned render instead, or select a model that "
                        + "takes its pose as a reference image.");
                }

                bytes = await RenderNativeReferenceAsync(
                    image, resolved, injectedPrompt, negative ?? string.Empty, seed, payload, cancellationToken,
                    poseReference is null ? null : await BuildPoseReferenceAsync(poseReference, cancellationToken));
            }
            else if (image.RenderMode == SceneImageRenderMode.IdentityControlled)
            {
                if (poseReference is not null && !poseIsNative)
                {
                    throw new InvalidOperationException(
                        "Pose conditioning cannot be combined with identity-controlled rendering: that mechanism "
                        + $"conditions identity through '{poseStrategy!.Strategy}' and the pose through a separate "
                        + "ControlNet graph. Select a model that carries both as references.");
                }

                bytes = await RenderIdentityControlledAsync(
                    image, resolved, injectedPrompt, negative, seed, payload, cancellationToken,
                    poseReference is null ? null : await BuildPoseReferenceAsync(poseReference, cancellationToken));
            }
            else if (poseReference is not null && poseIsNative)
            {
                // A plain render that carries a pose on a native-reference model IS a native-reference render:
                // the skeleton travels as the reference set.
                bytes = await RenderNativeReferenceAsync(
                    image, resolved, injectedPrompt, negative ?? string.Empty, seed, payload, cancellationToken,
                    await BuildPoseReferenceAsync(poseReference, cancellationToken));
            }
            else if (poseReference is not null)
            {
                bytes = await RenderPoseControlledAsync(image, injectedPrompt, negative, seed, poseReference, payload, cancellationToken);
            }
            else
            {
                bytes = await _imageClient.GenerateAsync(resolved, injectedPrompt, image.ImageSize, negative, seed, cancellationToken, ResolveGenerationOptions(image.SettingsJson));
            }
            stopwatch.Stop();

            if (bytes is null || bytes.Length == 0)
            {
                throw new ImageGenerationException(
                    SceneImageRefusalMessage.ForUser(
                        resolved.ModelIdentifier,
                        resolved.ProviderName,
                        SceneImageRefusalMode.EmptyOutput),
                    resolved.ProviderName,
                    reasonCode: "empty_response");
            }

            var fileName = $"{image.Id}.png";
            await using (var stream = new MemoryStream(bytes))
            {
                image.FileRelativePath = await _storage.SaveAsync(payload.SessionId, fileName, stream, cancellationToken);
            }

            image.ModelIdentifier = resolved.ModelIdentifier;
            image.ProviderName = resolved.ProviderName;
            image.ContentPolicy = resolved.ContentPolicy;
            image.Sha256 = Convert.ToHexString(SHA256.HashData(bytes));
            image.Status = SceneImageStatus.Complete;
            image.CompletedUtc = DateTime.UtcNow;
            image.UpdatedUtc = DateTime.UtcNow;
            if (!await _repository.TryCompleteImageAsync(image, cancellationToken))
            {
                _logger.LogInformation("Skipping scene image completion after concurrent terminal transition: ImageRecordId={ImageRecordId}", image.Id);
                return;
            }

            var producedImage = new ProducedImage
            {
                Kind = ProducedImageKind.MomentImage,
                SessionId = payload.SessionId,
                InteractionId = payload.InteractionId,
                VisionSource = ProducedImageVisionSource.BeatMetadata,
                VisionText = image.PromptSnapshot,
                PromptCompiled = image.PromptSnapshot,
                NegativePrompt = negative,
                Seed = seed,
                ModelId = resolved.ModelIdentifier,
                EndpointId = resolved.ProviderName,
                StoragePath = image.FileRelativePath,
                Status = ProducedImageStatus.Undecided,
                RefusalMode = SceneImageRefusalMode.None
            };
            await _producedImages.InsertAsync(producedImage, cancellationToken);

            await WriteDebugEventAsync("SceneImageResponseReceived", payload.SessionId, payload.InteractionId, new
            {
                recordId = image.Id,
                stage = "renderer",
                status = "Complete",
                bytes = bytes.Length,
                durationMs = stopwatch.ElapsedMilliseconds
            }, cancellationToken);

            _logger.LogInformation(
                "Scene image rendering completed: SessionId={SessionId}, InteractionId={InteractionId}, ImageRecordId={ImageRecordId}, Model={ModelIdentifier}, Provider={ProviderName}, Bytes={Bytes}, DurationMs={DurationMs}",
                payload.SessionId,
                payload.InteractionId,
                image.Id,
                resolved.ModelIdentifier,
                resolved.ProviderName,
                bytes.Length,
                stopwatch.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            var refusalMode = ex is ImageGenerationException imageException
                ? ResolveRefusalMode(imageException)
                : SceneImageRefusalMode.None;
            var failureMessage = refusalMode == SceneImageRefusalMode.None || resolved is null
                ? ex.Message
                : SceneImageRefusalMessage.ForUser(resolved.ModelIdentifier, resolved.ProviderName, refusalMode);
            image.Status = SceneImageStatus.Failed;
            image.ErrorMessage = failureMessage;
            image.UpdatedUtc = DateTime.UtcNow;
            if (!await _repository.TryFailImageAsync(image, cancellationToken))
            {
                _logger.LogInformation("Skipping scene image failure after concurrent terminal transition: ImageRecordId={ImageRecordId}", image.Id);
                return;
            }

            if (refusalMode != SceneImageRefusalMode.None && resolved is not null)
            {
                await WriteDebugEventAsync("SceneImageRefusalRecorded", payload.SessionId, payload.InteractionId, new
                {
                    recordId = image.Id,
                    model = resolved.ModelIdentifier,
                    provider = resolved.ProviderName,
                    mode = refusalMode.ToString(),
                    message = failureMessage
                }, cancellationToken);
            }

            _logger.LogWarning(
                "Scene image rendering failed: SessionId={SessionId}, ImageRecordId={ImageRecordId}, Error={ErrorMessage}",
                payload.SessionId,
                image.Id,
                failureMessage);

            throw;
        }
    }

    /// <summary>
    /// The frame-space blocking the brief this record was compiled from carries, or null when there is none (B-157).
    /// </summary>
    private async Task<SceneBlocking?> ReadBlockingAsync(SceneImageRecord image, CancellationToken cancellationToken)
    {
        if (_briefs is null || string.IsNullOrWhiteSpace(image.CompiledMediaBriefId))
        {
            return null;
        }

        var brief = await _briefs.GetAsync(image.CompiledMediaBriefId, cancellationToken);
        var blocking = SceneBlockingJson.TryRead(brief?.SemanticInputSnapshotJson);
        if (blocking is null)
        {
            return null;
        }

        // A participant POV is an egocentric camera: the brief's blocking places every subject in an EXTERNAL frame,
        // so naming a reference "the person on the LEFT" would assert a placement that POV does not have (and, worse,
        // names the camera holder as a subject of their own shot). The scene-level clause still names the reference.
        if (!string.IsNullOrWhiteSpace(image.Pov)
            && !string.Equals(image.Pov, SceneImagePovFramer.Omniscient, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        // B-157 T7.1 / B-161: the operator's own placement AND framing corrections are applied HERE, the one place the
        // frame is read, so the preview and the render apply the same rule to the same snapshotted frame — and neither
        // re-derives one from the staging profile. The same entry point the draft is written through, so the prose and
        // the block cannot describe one frame two ways.
        // B-166 D7: this branch is Omniscient-only (a participant POV returned above), so the lean snapshotted into the
        // brief applies unless the operator named a framing.
        var applied = SceneBlockingResolver.ApplyForPrompt(
            blocking,
            ReadStudioSettings(image.SettingsJson)?.SceneBlockingOverride,
            blocking.Camera.OmniscientShotSize);

        // Seats belong to the people the frame shows: a remote observer named as out of frame must not hold one, or the
        // one visible person is described standing at the LEFT edge of a frame they are alone in.
        return SceneImagePovProjection.BlockingForFrame(brief, image.Pov, applied);
    }

    private static SceneImageRefusalMode ResolveRefusalMode(ImageGenerationException exception)
    {
        if (string.Equals(exception.ReasonCode, "empty_response", StringComparison.Ordinal))
            return SceneImageRefusalMode.EmptyOutput;
        if (string.Equals(exception.ReasonCode, "payment_required", StringComparison.Ordinal))
            return SceneImageRefusalMode.None;
        if (exception.StatusCode is >= 400 and < 500)
            return SceneImageRefusalMode.PolicyError;
        return SceneImageRefusalMode.None;
    }

    /// <summary>
    /// Native multi-reference render: the references themselves condition the generation in ONE call.
    /// No identity mechanism, no editing pass, no prompt-only fallback — an empty or oversized
    /// reference set fails here rather than silently producing an unconditioned image.
    /// </summary>
    private async Task<byte[]> RenderNativeReferenceAsync(
        SceneImageRecord image,
        ResolvedImageModel resolved,
        string prompt,
        string negative,
        long? seed,
        SceneImageRenderingJobPayload payload,
        CancellationToken cancellationToken,
        ReferenceConditionedImageInput? poseReference = null)
    {
        // The role list is built ALONGSIDE the reference list — one entry per image actually added — so the <imageN>
        // numbering in the prompt cannot diverge from the order the images are sent in. Deriving it afterwards from a
        // second source is the one mistake that would silently re-point every tag.
        var roles = new List<ReferenceRoleClauses.ReferenceRole>();
        var references = await BuildNativeReferencesAsync(image, resolved, roles, cancellationToken);
        // Pose goes LAST: the measured order is faces, then approved scene assets, then the pose skeleton. Slot
        // order controls placement, and the proof landed all three in any order, so this is a deterministic
        // convention rather than a capability requirement.
        if (poseReference is not null)
        {
            references.Add(poseReference);
            roles.Add(new ReferenceRoleClauses.ReferenceRole(ImageStepSlotKind.Pose, null));
        }

        if (references.Count == 0)
        {
            throw new InvalidOperationException(
                "A native-reference render needs at least one reference image. Select a character identity, an "
                + "approved scene-asset reference (a location, for example), or a pose before rendering, or use the "
                + "prompt-only path.");
        }

        // Qwen's <imageN> tagging is mandatory for two or more input images, and ComfyUI's 2.1 encoder passes the
        // prompt through untouched, so this is the only thing that binds a reference image to a description of it.
        // Composed HERE, from the images about to be sent, so every route into a render gets it — including a prompt
        // generated before the references were bound, which is how the reported case reached the model unnamed.
        //
        // B-157: assembled through the ONE plan owner, with the brief's own frame-space blocking, so each character's
        // references are named by POSITION and grouped under that person rather than by the pack view they came from.
        // The blocking is READ from the brief, never re-derived: a later staging-profile edit must not rewrite how a
        // past render was framed.
        var blocking = await ReadBlockingAsync(image, cancellationToken);
        // An operator-edited "Prompt sent to the model" already contains the reference and camera blocks. Appending
        // them again would duplicate every reference sentence and state two cameras; the flag is set by the composer
        // only when that text was edited.
        var promptIsFinal = ReadStudioSettings(image.SettingsJson)?.PromptIsFinal == true;
        var promptWithRoles = FinalImagePromptPlanBuilder.Build(
            prompt, roles, resolved.SceneImageModelFamily, ReferenceRoleClauses.LeadingImageCount.Generate, blocking,
            appendAuthoritativeBlocks: !promptIsFinal).Prompt;

        // The camera holder's visible body is NOT appended here any more. It is stated to the caption writer verbatim
        // (SceneImagePovProjection's shot block) and required inside the compiled caption by the contract validator, so
        // appending it again would repeat the same body twice in the image model's input. The append was a real safety
        // net for the WORDING ("behind" cannot be scrambled by a writer that never writes it) but it cost the BODY: the
        // image model treated a trailing block as an addendum and drew the subject alone (operator report, 2026-10-23).
        // The wording is protected by the rule text instead, which forbids the impossible inversion explicitly.

        var request = new ReferenceConditionedImageRequest
        {
            PositivePrompt = promptWithRoles,
            NegativePrompt = negative,
            Size = image.ImageSize,
            Seed = seed,
            Options = ResolveGenerationOptions(image.SettingsJson),
            References = references,
            CorrelationId = image.Id
        };

        await WriteDebugEventAsync("NativeReferenceRenderSubmitted", payload.SessionId, payload.InteractionId, new
        {
            recordId = image.Id,
            checkpoint = resolved.ModelIdentifier,
            provider = resolved.ProviderName,
            registeredModelId = resolved.RegisteredModelId,
            referenceCount = references.Count,
            references = references.Select(reference => reference.SemanticRole).ToList(),
            taggedReferenceCount = ReferenceRoleClauses.TaggedReferenceCount(roles.Count),
            seed = seed.HasValue ? seed.Value.ToString() : "random",
            positive = promptWithRoles,
            negative
        }, cancellationToken);

        return await (_referenceConditionedClient
                ?? throw new InvalidOperationException(
                    "A native-reference render requires a reference-conditioned image client; the configured provider "
                    + "protocol has none (only ComfyUI-backed Qwen-Image-2.1 does)."))
            .GenerateWithReferencesAsync(resolved, request, cancellationToken);
    }

    /// <summary>
    /// The ordered reference set for a native-reference render: identity faces FIRST (they anchor the
    /// composition — measured 2026-09-23), then the approved scene-asset references (location, pose,
    /// props). Order is request data, and the resolver revalidates every asset against its approved
    /// immutable selection, so a stale reference fails fast instead of being rendered anyway.
    ///
    /// <para>
    /// Identity-pack bindings are resolved here too, and they are a DIFFERENT store from approved scene assets: a pack
    /// image is a <c>SceneImageReferenceAsset</c> addressed by its own pack id, so it can never be handed to
    /// <see cref="MediaEditReferenceResolver"/> (which reads approved <c>SceneAssets</c> and skips anything without an
    /// asset id). The pack is where a character's approved faces and builds actually live, which is why a bound pack
    /// face or build travels as its own reference image instead of being dropped on the floor — the silent drop the
    /// reference rules forbid. The face and build resolvers re-read the pack, so a reference superseded or unapproved
    /// between queueing and rendering fails the render rather than quietly producing a different person.
    /// </para>
    ///
    /// <para>
    /// Exactly one route brings in a pack FACE: the channel (<c>IdentityReferenceBindingsJson</c>) serves the
    /// identity-controlled render — the pack dropdown's canonical face — while a step that BINDS a pack face serves the
    /// native-reference render, where the operator's exact view is what travels. The composition host sends the channel
    /// only on the identity-controlled route and never both, so the two cannot stack.
    /// </para>
    /// </summary>
    private async Task<List<ReferenceConditionedImageInput>> BuildNativeReferencesAsync(
        SceneImageRecord image,
        ResolvedImageModel resolved,
        List<ReferenceRoleClauses.ReferenceRole> roles,
        CancellationToken cancellationToken)
    {
        var references = new List<ReferenceConditionedImageInput>();

        if (!string.IsNullOrWhiteSpace(image.IdentityReferenceBindingsJson))
        {
            var identityStorage = _identityStorage
                ?? throw new InvalidOperationException(
                    "A native-reference render with character identity faces requires the identity asset storage service.");

            var bindings = JsonSerializer.Deserialize<List<NativeReferenceIdentityBinding>>(
                    image.IdentityReferenceBindingsJson, JsonOptions)
                ?? throw new InvalidOperationException("Identity reference bindings are invalid.");

            if (bindings.Count == 0
                || !bindings.Select(binding => binding.Ordinal).SequenceEqual(bindings.Select(binding => binding.Ordinal).OrderBy(ordinal => ordinal)))
            {
                throw new InvalidOperationException("Identity reference bindings must be non-empty and ordinally ordered.");
            }

            foreach (var binding in bindings.OrderBy(binding => binding.Ordinal))
            {
                if (string.IsNullOrWhiteSpace(binding.FileRelativePath) || string.IsNullOrWhiteSpace(binding.Sha256))
                {
                    throw new InvalidOperationException("Identity reference binding is missing exact asset metadata.");
                }

                await using var stream = await identityStorage.OpenReadAsync(binding.FileRelativePath, cancellationToken);
                references.Add(new ReferenceConditionedImageInput
                {
                    SemanticRole = $"identity face for {binding.CharacterName}",
                    FileName = $"{binding.CharacterId}.png",
                    Content = await ReadAllBytesAsync(stream, cancellationToken)
                });
                roles.Add(new ReferenceRoleClauses.ReferenceRole(ImageStepSlotKind.Face, binding.CharacterName));
            }
        }

        if (!string.IsNullOrWhiteSpace(image.AppliedReferenceBindingsJson))
        {
            var applications = JsonSerializer.Deserialize<List<ReferenceApplicationSelection>>(
                    image.AppliedReferenceBindingsJson, JsonOptions)
                ?? throw new InvalidOperationException("Applied reference bindings are invalid.");

            // Send order comes from ONE place (ReferenceBindingShape), shared with the role clause that numbers the
            // same images in the prompt: a second copy of this rule would re-point every <imageN> tag onto the wrong
            // image without failing anything.
            var ordered = ReferenceBindingShape.InSendOrder(applications);

            var packBindings = ordered.Where(ReferenceBindingShape.IsIdentityPackBinding).ToList();
            if (packBindings.Count > 0)
            {
                await AddIdentityPackReferencesAsync(packBindings, references, roles, cancellationToken);
            }

            // Only the asset-backed bindings go to the asset resolver, using the SAME predicate the resolver selects
            // by: a pack binding has no scene asset id to validate and is already resolved above, and a pose binding
            // is a skeleton from the pose library that this route appends itself. Counting "not a pack binding" here
            // instead is what made a bound pose look like an image the resolver had dropped.
            var assetBacked = ordered.Where(ReferenceBindingShape.IsAssetBacked).ToList();
            if (assetBacked.Count > 0)
            {
                var resolver = _referenceResolver
                    ?? throw new InvalidOperationException(
                        "A native-reference render with scene-asset references requires the reference resolver.");

                var assetReferences = await resolver.ResolveAsync(
                    resolved.RegisteredModelId ?? image.RequestedModelId,
                    assetBacked,
                    ReferenceStrategyCatalogue.ReferenceImageSurface.Generate,
                    cancellationToken);

                // The roles are paired with the inputs BY POSITION, so a resolver that returned a different number of
                // images would number the prompt against images the model never receives. Fail instead.
                if (assetReferences.Count != assetBacked.Count)
                {
                    throw new InvalidOperationException(
                        $"The reference resolver returned {assetReferences.Count} images for {assetBacked.Count} "
                        + "approved bindings, so the prompt's <imageN> tags cannot be paired with them.");
                }

                for (var index = 0; index < assetReferences.Count; index++)
                {
                    var reference = assetReferences[index];
                    await using var stream = await reference.OpenAsync(cancellationToken);
                    references.Add(new ReferenceConditionedImageInput
                    {
                        SemanticRole = reference.Description,
                        FileName = reference.FileName,
                        Content = await ReadAllBytesAsync(stream, cancellationToken)
                    });
                    roles.Add(new ReferenceRoleClauses.ReferenceRole(
                        ReferenceBindingShape.SlotKindOf(assetBacked[index]),
                        assetBacked[index].ReferenceLabel ?? reference.Description,
                        // A location binding carries no actor key and stays scene-level; a character's approved asset
                        // carries the profile key and joins the frame like any other per-character reference.
                        ReferenceRoleClauses.SubjectKeyOf(assetBacked[index]),
                        // ...and the CONTAINER, so two location bindings from different places are described as separate
                        // places in one frame. Without it each claimed to be the whole room AND forbade the other, which is
                        // a frame the model cannot render — it satisfies the text by inventing a scene instead (found
                        // 2026-10-13 by the guard that now pins every one of these sites).
                        assetBacked[index].SceneAssetId,
                        // The operator's own statement about this reference, if they made one (B-159).
                        assetBacked[index].Directions));
                }
            }
        }

        return references;
    }

    /// <summary>
    /// Appends one reference image per bound pack FACE or BUILD, in the order the step planned them (the face first,
    /// because the first reference anchors the frame). The slot kind decides which axis of the pack is read, and a pack
    /// binding on any other element is refused by name rather than resolved as a guess: a pack carries faces and bodies
    /// only, so a wardrobe or location binding that claims a pack is a blueprint bug, not a reference.
    /// </summary>
    private async Task AddIdentityPackReferencesAsync(
        IReadOnlyList<ReferenceApplicationSelection> packBindings,
        List<ReferenceConditionedImageInput> references,
        List<ReferenceRoleClauses.ReferenceRole> roles,
        CancellationToken cancellationToken)
    {
        var storage = _identityStorage
            ?? throw new InvalidOperationException(
                "A native-reference render with identity-pack references requires the identity asset storage service.");

        // Already in send order - the caller partitions through ReferenceBindingShape, the single owner of that rule,
        // so re-sorting here would be a second copy of it.
        foreach (var binding in packBindings)
        {
            string semanticRole;
            string fileName;
            string relativePath;
            if (string.Equals(binding.Kind, nameof(ImageStepSlotKind.Face), StringComparison.OrdinalIgnoreCase))
            {
                var resolver = _identityFaceResolver
                    ?? throw new InvalidOperationException(
                        "A native-reference render with a bound identity-pack face requires the identity face reference resolver.");
                var face = await resolver.ResolveExactFaceAsync(
                    binding.Ordinal ?? 0, binding.IdentityPackId!, binding.ReferenceAssetId!, cancellationToken);
                semanticRole = $"approved identity face for {DescribePackOwner(binding)}"
                    + (face.FaceView is { } faceView ? $" ({IdentityPackReferenceLabels.FaceView(faceView)})" : string.Empty);
                fileName = $"{face.FaceAssetId}.png";
                relativePath = face.FileRelativePath;
            }
            else if (string.Equals(binding.Kind, nameof(ImageStepSlotKind.Body), StringComparison.OrdinalIgnoreCase))
            {
                var resolver = _identityBodyResolver
                    ?? throw new InvalidOperationException(
                        "A native-reference render with a bound identity-pack build requires the identity body reference resolver.");
                var body = await resolver.ResolveExactBodyAsync(
                    binding.Ordinal ?? 0, binding.IdentityPackId!, binding.ReferenceAssetId!, cancellationToken);
                var state = body.BodyView is { } bodyView && body.BodyState is { } bodyState
                    ? $" ({IdentityPackReferenceLabels.BodyView(bodyView)} · {IdentityPackReferenceLabels.BodyState(bodyState)})"
                    : string.Empty;
                semanticRole = $"approved identity build for {DescribePackOwner(binding)}{state}";
                fileName = $"{body.BodyAssetId}.png";
                relativePath = body.FileRelativePath;
            }
            else
            {
                throw new InvalidOperationException(
                    $"Reference '{binding.Kind ?? binding.ElementKey}' is bound to an identity-pack image, but a pack "
                    + "carries faces and builds only. Bind it from an approved scene asset instead.");
            }

            await using var stream = await storage.OpenReadAsync(relativePath, cancellationToken);
            references.Add(new ReferenceConditionedImageInput
            {
                SemanticRole = semanticRole,
                FileName = fileName,
                Content = await ReadAllBytesAsync(stream, cancellationToken)
            });
            // The role cell is the pack's own view label ("Front", "Front · Unclothed"), which is exactly what tells
            // two identity images of the same person apart in the prompt.
            //
            // B-157: the binding's actor key is the participant profile key, and carrying it here is what lets the
            // clause name this person by FRAME POSITION ("the person on the LEFT") and group their body and wardrobe
            // under them — instead of labelling both characters' faces "Front · Clothed", which is the collision the
            // model resolved by keeping whichever face it noticed first.
            roles.Add(new ReferenceRoleClauses.ReferenceRole(
                ReferenceBindingShape.SlotKindOf(binding),
                binding.ReferenceLabel,
                ReferenceRoleClauses.SubjectKeyOf(binding),
                // The container, on the same terms as every other role site — see the guard that pins them.
                binding.SceneAssetId,
                // ...and the operator's own statement, if they made one (B-159).
                binding.Directions));
        }
    }

    /// <summary>
    /// Whose pack image this is, for the reference's own name. The actor key is what a reference needs to carry so a
    /// multi-character frame can be read back, and the binding's display label is deliberately NOT used here: the
    /// resolved pack row names the same view authoritatively, and printing both reads as the same fact twice.
    /// </summary>
    private static string DescribePackOwner(ReferenceApplicationSelection binding) =>
        string.IsNullOrWhiteSpace(binding.ActorKey) ? "character" : binding.ActorKey;

    private static async Task<byte[]> ReadAllBytesAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, cancellationToken);
        return buffer.ToArray();
    }

    private sealed record NativeReferenceIdentityBinding
    {
        public int Ordinal { get; init; }
        public string CharacterId { get; init; } = string.Empty;
        public string CharacterName { get; init; } = string.Empty;
        public string? FileRelativePath { get; init; }
        public string? Sha256 { get; init; }
    }

    private async Task<byte[]> RenderIdentityControlledAsync(
        SceneImageRecord image,
        ResolvedImageModel resolved,
        string prompt,
        string? negative,
        long? seed,
        SceneImageRenderingJobPayload payload,
        CancellationToken cancellationToken,
        ReferenceConditionedImageInput? poseReference = null)
    {
        // HOW this model carries identity is ONE decision, asked of the same resolver the picker asks, so a
        // render can never take a mechanism the UI would not offer (and vice versa). The two mechanisms are NOT
        // interchangeable: a configured IP-Adapter/PuLID graph conditions the sampler's model input, while a
        // native-reference model takes the approved face as an image alongside the prompt in one call. Falling
        // back from one to the other would produce an unconditioned image that looks exactly like a conditioned
        // one, so an unavailable strategy fails here instead.
        var identityModelId = string.IsNullOrWhiteSpace(resolved.RegisteredModelId)
            ? image.RequestedModelId
            : resolved.RegisteredModelId;
        if (string.IsNullOrWhiteSpace(identityModelId))
        {
            throw new InvalidOperationException(
                "Identity rendering requires the exact registered image model id.");
        }

        var strategyResolver = _referenceStrategyResolver
            ?? throw new InvalidOperationException(
                "Identity rendering requires the reference capability resolver; without it the identity "
                + "mechanism cannot be decided.");
        var strategy = await ReferenceStrategyResolver.ResolveIdentityAsync(
            strategyResolver, identityModelId, cancellationToken);
        if (!strategy.IsAvailable)
        {
            throw new InvalidOperationException(
                $"Identity conditioning was requested, but this model cannot carry it: {strategy.Reason}");
        }

        if (string.Equals(
                strategy.Strategy,
                ReferenceStrategyResolver.IdentityNativeMultiReference,
                StringComparison.OrdinalIgnoreCase))
        {
            return await RenderNativeIdentityAsync(image, resolved, strategy, prompt, negative, seed, payload, cancellationToken, poseReference);
        }

        // The model must declare and qualify an identity MECHANISM; the resolver above fails fast otherwise.
        // A user-pinned model (RequestedModelId) wins; otherwise the configured default identity model.
        var identityModel = string.IsNullOrWhiteSpace(image.RequestedModelId)
            ? await _modelResolutionService.ResolveIdentityImageModelAsync(null, cancellationToken)
            : await _modelResolutionService.ResolveIdentityImageModelByIdAsync(image.RequestedModelId, cancellationToken);

        var compiled = await _identityRequestCompiler.CompileAsync(
            new IdentityRequestCompilationInput(image, prompt, negative ?? string.Empty, seed),
            cancellationToken);

        await WriteDebugEventAsync("IdentityRenderRequestSubmitted", payload.SessionId, payload.InteractionId, new
        {
            recordId = image.Id,
            checkpoint = identityModel.ModelIdentifier,
            mechanism = identityModel.Mechanism,
            strength = identityModel.IdentityStrength,
            packs = compiled.References,
            seed = seed.HasValue ? seed.Value.ToString() : "random",
            positive = prompt,
            negative = negative ?? string.Empty
        }, cancellationToken);

        return await _identityClient.GenerateAsync(identityModel, compiled.Request, cancellationToken);
    }

    /// <summary>
    /// Identity through the model's OWN reference slots: each selected identity pack contributes its approved
    /// canonical face as a reference image in the same call as the prompt. The pack and its face are re-read
    /// here rather than trusted from the queue, so a reference that was superseded, unapproved or deleted
    /// between queueing and rendering fails the render instead of silently producing a different person.
    /// </summary>
    private async Task<byte[]> RenderNativeIdentityAsync(
        SceneImageRecord image,
        ResolvedImageModel resolved,
        ReferenceStrategyResolution strategy,
        string prompt,
        string? negative,
        long? seed,
        SceneImageRenderingJobPayload payload,
        CancellationToken cancellationToken,
        ReferenceConditionedImageInput? poseReference = null)
    {
        var faceResolver = _identityFaceResolver
            ?? throw new InvalidOperationException(
                "A native-reference identity render requires the identity face reference resolver.");
        var identityStorage = _identityStorage
            ?? throw new InvalidOperationException(
                "A native-reference identity render requires the identity asset storage service.");

        var packSelections = IdentityControlledRequestCompiler.DeserializePackSelections(image);
        if (packSelections.Count == 0)
        {
            throw new InvalidOperationException(
                "A native-reference identity render needs at least one selected identity pack.");
        }

        var references = new List<ReferenceConditionedImageInput>(packSelections.Count);
        // Built alongside the reference list, one entry per image actually added, so the prompt's <imageN> numbering
        // and the order the images are sent in cannot drift apart (see ReferenceRoleClauses).
        var roles = new List<ReferenceRoleClauses.ReferenceRole>(packSelections.Count);
        for (var index = 0; index < packSelections.Count; index++)
        {
            var selection = packSelections[index];
            var face = await faceResolver.ResolveCanonicalFaceAsync(index + 1, selection.PackId, cancellationToken);
            byte[] referenceBytes;
            await using (var stream = await identityStorage.OpenReadAsync(face.FileRelativePath, cancellationToken))
            {
                referenceBytes = await ReadAllBytesAsync(stream, cancellationToken);
            }

            if (referenceBytes.Length == 0)
            {
                throw new InvalidOperationException($"Identity face asset '{face.FaceAssetId}' contains no image bytes.");
            }

            var label = string.IsNullOrWhiteSpace(selection.CharacterLabel)
                ? "character"
                : selection.CharacterLabel;
            references.Add(new ReferenceConditionedImageInput
            {
                SemanticRole = $"approved identity face for {label} ({face.FaceView?.ToString() ?? "unspecified view"})",
                FileName = $"{face.FaceAssetId}.png",
                Content = referenceBytes
            });
            roles.Add(new ReferenceRoleClauses.ReferenceRole(
                ImageStepSlotKind.Face,
                label,
                // B-157: the profile key, when the selection carries one, so this route names the person by frame
                // position too. Null keeps the established scene-level wording.
                selection.ActorKey));
        }

        // Pose travels as the last reference: a native-reference model carries a pose as an image, so identity
        // and pose compose in ONE call instead of needing two graphs (the ControlNet route's constraint).
        if (poseReference is not null)
        {
            references.Add(poseReference);
            roles.Add(new ReferenceRoleClauses.ReferenceRole(ImageStepSlotKind.Pose, null));
        }

        // B-157: assembled through the ONE plan owner with the brief's own blocking. The selections on this route
        // carry no profile key (IdentityPackSelection exposes a pack id and a display label only), so these
        // references keep their scene-level sentence: the route is ported for the single assembly owner and its
        // validation, not yet for positional naming. Giving them a key is a data-model change, not a port.
        var promptIsFinal = ReadStudioSettings(image.SettingsJson)?.PromptIsFinal == true;
        var promptWithRoles = FinalImagePromptPlanBuilder.Build(
            prompt, roles, resolved.SceneImageModelFamily, blocking: await ReadBlockingAsync(image, cancellationToken),
            appendAuthoritativeBlocks: !promptIsFinal).Prompt;

        await WriteDebugEventAsync("IdentityNativeReferenceRenderSubmitted", payload.SessionId, payload.InteractionId, new
        {
            recordId = image.Id,
            checkpoint = resolved.ModelIdentifier,
            provider = resolved.ProviderName,
            registeredModelId = resolved.RegisteredModelId,
            strategy = strategy.Strategy,
            referenceCount = references.Count,
            taggedReferenceCount = ReferenceRoleClauses.TaggedReferenceCount(roles.Count),
            poseReference = poseReference?.FileName,
            packs = packSelections
                .Select(selection => new { selection.PackId, selection.CharacterLabel })
                .ToList(),
            seed = seed.HasValue ? seed.Value.ToString() : "random",
            positive = promptWithRoles,
            negative = negative ?? string.Empty
        }, cancellationToken);

        return await (_referenceConditionedClient
                ?? throw new InvalidOperationException(
                    "A native-reference identity render requires a reference-conditioned image client; the "
                    + "configured provider protocol has none (only ComfyUI-backed models do)."))
            .GenerateWithReferencesAsync(
                resolved,
                new ReferenceConditionedImageRequest
                {
                    PositivePrompt = promptWithRoles,
                    NegativePrompt = negative ?? string.Empty,
                    Size = image.ImageSize,
                    Seed = seed,
                    Options = ResolveGenerationOptions(image.SettingsJson),
                    References = references,
                    CorrelationId = image.Id
                },
                cancellationToken);
    }

    private async Task<byte[]> RenderPoseControlledAsync(
        SceneImageRecord image,
        string prompt,
        string? negative,
        long? seed,
        SceneImagePoseReference pose,
        SceneImageRenderingJobPayload payload,
        CancellationToken cancellationToken)
    {
        // This is the ControlNet mechanism branch. It is reached only when the capability resolver says the model
        // carries a pose through an OpenPose ControlNet graph (the native-reference route is handled earlier, as a
        // reference image). The pose resolver then fails fast unless the model also declares + qualifies
        // PoseControlNet on a ComfyUI provider — no silent text-only fallback.
        if (string.IsNullOrWhiteSpace(image.RequestedModelId))
        {
            throw new InvalidOperationException(
                "ControlNet pose conditioning requires a user-pinned local ComfyUI image model. Pin a model that "
                + "qualifies PoseControlNet (e.g. BigLust/Juggernaut/FLUX on the local ComfyUI) in the Studio, then retry.");
        }
        var poseModel = await _poseResolver.ResolveAsync(image.RequestedModelId, cancellationToken);

        if (string.IsNullOrWhiteSpace(pose.StoragePath))
        {
            throw new InvalidOperationException("Pose-controlled rendering requires a stored pose image.");
        }
        if (pose.Strength is <= 0 or > 1)
        {
            throw new InvalidOperationException($"Pose ControlNet strength must be in (0, 1], but was {pose.Strength}.");
        }

        byte[] poseBytes;
        await using (var source = await _storage.OpenReadAsync(pose.StoragePath, cancellationToken))
        using (var buffer = new MemoryStream())
        {
            await source.CopyToAsync(buffer, cancellationToken);
            poseBytes = buffer.ToArray();
        }
        if (poseBytes.Length == 0)
        {
            throw new InvalidOperationException($"Stored pose image '{pose.StoragePath}' contains no image bytes.");
        }

        await WriteDebugEventAsync("PoseRenderRequestSubmitted", payload.SessionId, payload.InteractionId, new
        {
            recordId = image.Id,
            checkpoint = poseModel.ModelIdentifier,
            controlNet = poseModel.ControlNetAdapterRef,
            strength = pose.Strength,
            poseStoragePath = pose.StoragePath,
            seed = seed.HasValue ? seed.Value.ToString() : "random",
            positive = prompt,
            negative = negative ?? string.Empty
        }, cancellationToken);

        return await _poseClient.GenerateAsync(poseModel, new PoseConditionedImageRequest
        {
            PositivePrompt = prompt,
            NegativePrompt = negative ?? string.Empty,
            Size = image.ImageSize,
            Seed = seed,
            PoseImageBytes = poseBytes,
            Strength = pose.Strength,
            CorrelationId = image.Id
        }, cancellationToken);
    }

    /// <summary>
    /// How this model carries a pose, decided by the one resolver that owns capability questions. Fails fast with the
    /// model's own reason when it qualifies neither an OpenPose ControlNet graph nor native references, rather than
    /// rendering an unconditioned image that would look identical to a posed one.
    /// </summary>
    private async Task<ReferenceStrategyResolution> ResolvePoseStrategyAsync(
        SceneImageRecord image,
        ResolvedImageModel resolved,
        CancellationToken cancellationToken)
    {
        var modelId = string.IsNullOrWhiteSpace(resolved.RegisteredModelId)
            ? image.RequestedModelId
            : resolved.RegisteredModelId;
        if (string.IsNullOrWhiteSpace(modelId))
        {
            throw new InvalidOperationException("Pose conditioning requires the exact registered image model id.");
        }

        var resolver = _referenceStrategyResolver
            ?? throw new InvalidOperationException(
                "Pose conditioning requires the reference capability resolver; without it the pose mechanism "
                + "cannot be decided.");
        var strategy = await ReferenceStrategyResolver.ResolvePoseAsync(resolver, modelId, cancellationToken);
        if (!strategy.IsAvailable)
        {
            throw new InvalidOperationException(
                $"Pose conditioning was requested, but this model cannot carry it: {strategy.Reason}");
        }

        return strategy;
    }

    /// <summary>
    /// The pose skeleton as a reference image. A skeleton is a ControlNet conditioning map, but a native-reference
    /// model reads it as pose guidance (measured 2026-09-23: the figure follows the skeleton's geometry even when the
    /// prompt says the opposite), so one stored file drives both mechanisms.
    /// </summary>
    private async Task<ReferenceConditionedImageInput> BuildPoseReferenceAsync(
        SceneImagePoseReference pose,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(pose.StoragePath))
        {
            throw new InvalidOperationException("Pose conditioning requires a stored pose image.");
        }

        byte[] poseBytes;
        await using (var source = await _storage.OpenReadAsync(pose.StoragePath, cancellationToken))
        {
            poseBytes = await ReadAllBytesAsync(source, cancellationToken);
        }

        if (poseBytes.Length == 0)
        {
            throw new InvalidOperationException($"Stored pose image '{pose.StoragePath}' contains no image bytes.");
        }

        return new ReferenceConditionedImageInput
        {
            SemanticRole = "pose reference (OpenPose skeleton)",
            FileName = "pose-skeleton.png",
            Content = poseBytes
        };
    }

    /// <summary>Reads the optional pose conditioning from the settings snapshot; null when absent or malformed.</summary>
    /// <summary>
    /// The character LoRAs this render applies. No selection returns an empty list without asking any repository,
    /// so the common render costs nothing; a render that DID select one fails fast when the resolver is not
    /// registered, because rendering the character without it would look exactly like success.
    /// </summary>
    private async Task<IReadOnlyList<ResolvedCharacterLora>> ResolveCharacterLorasAsync(
        ResolvedImageModel resolved,
        string settingsJson,
        CancellationToken cancellationToken)
    {
        var settings = ReadStudioSettings(settingsJson);
        if (settings?.CharacterLoras is not { Count: > 0 })
        {
            return [];
        }

        var resolver = _characterLoraResolver
            ?? throw new InvalidOperationException(
                "This render selects character LoRA(s), but the character LoRA resolver is not available, so the "
                + "selected identity cannot be applied. Rendering without it would produce a different person.");
        return await resolver.ResolveAsync(resolved, settings, cancellationToken);
    }

    /// <summary>
    /// The NON-IDENTITY scene LoRAs this render applies (unlock / act / anatomy / style). No selection returns an
    /// empty list without asking the catalog, so the common render costs nothing; a render that DID select one fails
    /// fast when the resolver is not registered, because rendering without it would look exactly like success.
    /// </summary>
    private async Task<IReadOnlyList<ResolvedSceneLora>> ResolveSceneLorasAsync(
        ResolvedImageModel resolved,
        string settingsJson,
        CancellationToken cancellationToken)
    {
        var settings = ReadStudioSettings(settingsJson);
        if (settings?.SceneLoras is not { Count: > 0 })
        {
            return [];
        }

        var resolver = _sceneLoraResolver
            ?? throw new InvalidOperationException(
                "This render selects scene LoRA(s), but the scene-LoRA resolver is not available, so the selected "
                + "LoRAs cannot be applied. Rendering without them would produce a different image from the one "
                + "requested.");
        return await resolver.ResolveAsync(resolved, settings, cancellationToken);
    }

    private static SceneImageStudioSettings? ReadStudioSettings(string? settingsJson)
    {
        if (string.IsNullOrWhiteSpace(settingsJson))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<SceneImageStudioSettings>(settingsJson, JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static SceneImagePoseReference? ReadPoseReference(string? settingsJson)
    {
        if (string.IsNullOrWhiteSpace(settingsJson))
        {
            return null;
        }

        try
        {
            var settings = JsonSerializer.Deserialize<SceneImageStudioSettings>(settingsJson, JsonOptions);
            return settings?.PoseReference is { StoragePath.Length: > 0 } ? settings.PoseReference : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private async Task WriteDebugEventAsync<T>(string kind, string sessionId, string interactionId, T metadata, CancellationToken cancellationToken)
    {
        await _debugEventSink.WriteAsync(new RolePlayDebugEventRecord
        {
            SessionId = sessionId,
            InteractionId = interactionId,
            EventKind = kind,
            Severity = "Info",
            Summary = kind,
            MetadataJson = JsonSerializer.Serialize(metadata, JsonOptions)
        }, cancellationToken);
    }

    /// <summary>
    /// Substitutes the option placeholders ({{style}}, {{size}}, {{angle}}) in a generated prompt
    /// with the current studio settings snapshot. Unchanged placeholders are replaced with the
    /// provider-agnostic values or a neutral fallback so no "<c>{{...}}</c>" literal reaches the model.
    /// </summary>
    private static string InjectPlaceholders(string prompt, string settingsJson)
    {
        var style = "realistic";
        var size = "1024x1024";
        var angle = "frame the complete visible event";

        if (!string.IsNullOrWhiteSpace(settingsJson))
        {
            try
            {
                var settings = JsonSerializer.Deserialize<SceneImageStudioSettings>(settingsJson, JsonOptions);
                if (settings is not null)
                {
                    if (!string.IsNullOrWhiteSpace(settings.Style)) style = settings.Style.Trim();
                    if (!string.IsNullOrWhiteSpace(settings.ImageSize)) size = settings.ImageSize.Trim();
                    if (!string.IsNullOrWhiteSpace(settings.OmniscientAngle)) angle = settings.OmniscientAngle.Trim();
                    else if (!string.IsNullOrWhiteSpace(settings.AspectRatio)) angle = $"{settings.AspectRatio} aspect ratio";
                }
            }
            catch (JsonException)
            {
                // Fall through to neutral defaults; a malformed settings snapshot must not block a render.
            }
        }

        var result = prompt
            .Replace("{{style}}", style, StringComparison.Ordinal)
            .Replace("{{size}}", size, StringComparison.Ordinal)
            .Replace("{{angle}}", angle, StringComparison.Ordinal);
        return result.Trim();
    }

    /// <summary>
    /// Resolves the optional fixed sampler seed from the studio settings snapshot. Returns null when unset or
    /// unparsable, and the caller then draws one ONCE and records it, so the number the sampler used is always on the
    /// row.
    /// </summary>
    private static long? ResolveSeed(string settingsJson)
    {
        if (string.IsNullOrWhiteSpace(settingsJson)) return null;
        try
        {
            var settings = JsonSerializer.Deserialize<SceneImageStudioSettings>(settingsJson, JsonOptions);
            return settings?.Seed;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Resolves the optional ComfyUI sampler/CLIP overrides from the studio settings snapshot.
    /// Returns null when none are set so the client applies its model-family default recipe.
    /// </summary>
    private static SceneImageGenerationOptions? ResolveGenerationOptions(string settingsJson)
    {
        if (string.IsNullOrWhiteSpace(settingsJson)) return null;
        try
        {
            var settings = JsonSerializer.Deserialize<SceneImageStudioSettings>(settingsJson, JsonOptions);
            if (settings is null) return null;
            int? clipSkip = int.TryParse(settings.ClipSkip, out var parsed) ? parsed : null;
            return new SceneImageGenerationOptions
            {
                Cfg = settings.Cfg,
                Steps = settings.Steps,
                SamplerName = settings.SamplerName,
                Scheduler = settings.Scheduler,
                ClipSkip = clipSkip
            };
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// The sampler recipe actually submitted, for the audit event. Qwen-Image-2.1 takes its envelope from the
    /// MODEL's qualification - the studio's sampler/cfg/steps are SDXL-family values and are deliberately not
    /// applied to it (a 2.1 render that received cfg 5 / dpmpp_2m_sde / karras produced blown-out, grainy output,
    /// reported 2026-09-24). Every other family still reports the studio override when one is set, and the
    /// client's documented family default otherwise.
    /// </summary>
    private static string ResolveAuditedValue(
        ResolvedImageModel model, string settingsJson, Func<QwenImage21Refs, string> fromQwen, Func<SceneImageGenerationOptions, string> fromOptions, string familyDefault)
    {
        if (model.SceneImageModelFamily == SceneImageModelFamily.QwenImage21 && model.QwenImage21 is { } refs)
        {
            return fromQwen(refs);
        }

        var options = ResolveGenerationOptions(settingsJson);
        return options is null ? familyDefault : fromOptions(options);
    }

    private static string ResolveAuditedSteps(ResolvedImageModel model, string settingsJson) =>
        ResolveAuditedValue(model, settingsJson, refs => refs.Steps.ToString(), options => options.Steps?.ToString() ?? "model-default", "model-default");

    private static string ResolveAuditedCfg(ResolvedImageModel model, string settingsJson) =>
        ResolveAuditedValue(model, settingsJson, refs => refs.Cfg.ToString("0.###"), options => options.Cfg?.ToString("0.###") ?? "model-default", "model-default");

    private static string ResolveAuditedSampler(ResolvedImageModel model, string settingsJson) =>
        ResolveAuditedValue(model, settingsJson, refs => refs.SamplerName, options => options.SamplerName ?? "model-default", "model-default");

    private static string ResolveAuditedScheduler(ResolvedImageModel model, string settingsJson) =>
        ResolveAuditedValue(model, settingsJson, refs => refs.Scheduler, options => options.Scheduler ?? "model-default", "model-default");

    /// <summary>
    /// The negative prompt for this render, taken from the CONTINUATION's checkpoint profile (B-135 D10).
    ///
    /// <para>
    /// There is deliberately no other source. The compiler-level negative and the computed "who is absent from
    /// frame" negative are gone: the positive prompt describes the desired state, including who is in frame, and a
    /// negative list that fought the model was a repo-invented deviation rather than author guidance (2026-09-08
    /// per-model research). Every profile declares an empty negative except the ones whose external research
    /// requires one, so an empty result here is a configured fact and not a fallback.
    /// </para>
    /// </summary>
    private async Task<string?> ResolveNegativePromptAsync(ResolvedImageModel resolved, CancellationToken cancellationToken)
    {
        var profile = await _compilerProfileResolver.ResolveAsync(resolved, cancellationToken);
        return profile.Negative;
    }
}
