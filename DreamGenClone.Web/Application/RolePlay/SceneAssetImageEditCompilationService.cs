using System.Security.Cryptography;
using System.Text;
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
using DreamGenClone.Web.Application.RolePlay.Models;

namespace DreamGenClone.Web.Application.RolePlay;

public sealed class SceneAssetImageEditCompilationService : ISceneAssetImageEditCompilationService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly ISceneAssetRepository _assetRepository;
    private readonly ISceneAssetImageEditRepository _editRepository;
    private readonly ISceneAssetStorageService _storage;
    private readonly IMultimodalModelResolutionService _modelResolver;
    private readonly ISceneImageEditPromptCompilerResolver _compilers;
    private readonly IImageEditorModelResolver _editorModels;
    private readonly IDurableBackgroundJobQueue _queue;
    private readonly ISceneBeatAnalyzerResolver _durableSettingsResolver;
    private readonly TimeProvider _timeProvider;
    private readonly IMediaEditCompilationService _mediaEdits;
    private readonly ISceneImageProductionService _productionService;
    private readonly IImagePresetService? _presets;

    public SceneAssetImageEditCompilationService(ISceneAssetRepository assetRepository, ISceneAssetImageEditRepository editRepository, ISceneAssetStorageService storage, IMultimodalModelResolutionService modelResolver, ISceneImageEditPromptCompilerResolver compilers, IImageEditorModelResolver editorModels, IDurableBackgroundJobQueue queue, ISceneBeatAnalyzerResolver durableSettingsResolver, TimeProvider timeProvider, IMediaEditCompilationService mediaEdits, ISceneImageProductionService productionService, IImagePresetService? presets = null)
    {
        _assetRepository = assetRepository;
        _editRepository = editRepository;
        _storage = storage;
        _modelResolver = modelResolver;
        _compilers = compilers;
        _editorModels = editorModels;
        _queue = queue;
        _durableSettingsResolver = durableSettingsResolver;
        _timeProvider = timeProvider;
        _mediaEdits = mediaEdits;
        _productionService = productionService;
        _presets = presets;
    }

    public async Task<SceneAssetImageEditSession> CreateSessionAsync(CreateSceneAssetImageEditSessionRequest request, CancellationToken cancellationToken = default)
    {
        var source = await RequireSourceAsync(request.AssetId, request.SourceImageId, cancellationToken);
        await using var stream = await _storage.OpenReadAsync(source.FileRelativePath!, cancellationToken);
        var input = await SceneImageMultimodalInput.ReadAsync(stream, int.MaxValue, cancellationToken);
        RequireUnchanged(input.Sha256, source.Sha256,
            "The stored source asset image bytes do not match their persisted checksum.");
        var session = new SceneAssetImageEditSession { AssetId = source.AssetId, SourceImageId = source.Id, SourceImageSha256 = input.Sha256, Status = SceneAssetImageEditSessionStatus.Active };
        await _editRepository.CreateSessionAsync(session, cancellationToken);
        return session;
    }

    public async Task<SceneAssetImageEditCompilationAttempt> EnqueueCompilationAsync(EnqueueSceneAssetImageEditCompilationRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.RawIntent)) throw new InvalidOperationException("A non-empty edit intent is required for compilation.");
        if (request.ClarificationHistory.Any(string.IsNullOrWhiteSpace)) throw new InvalidOperationException("Clarification history cannot contain empty entries.");
        var session = await GetActiveSessionAsync(request.EditSessionId, cancellationToken);
        var source = await RequireSourceAsync(session.AssetId, session.SourceImageId, cancellationToken);
        var resolved = await _modelResolver.ResolveAsync(AppFunction.RolePlaySceneImageEditPromptCompiler, cancellationToken);
        await using var stream = await _storage.OpenReadAsync(source.FileRelativePath!, cancellationToken);
        var input = await SceneImageMultimodalInput.ReadAsync(stream, resolved.MaximumInputImageBytes, cancellationToken);
        SceneImageMultimodalInput.Validate(input, resolved);
        RequireUnchanged(input.Sha256, session.SourceImageSha256, "The source asset image checksum changed after the edit session was created.");
        var editorModel = string.IsNullOrWhiteSpace(request.EditorModelId)
            ? await _editorModels.ResolveAsync(cancellationToken)
            : await _editorModels.ResolveByIdAsync(request.EditorModelId, cancellationToken);
        var compiler = _compilers.Resolve(editorModel);
        var messages = compiler.BuildMessages(new SceneImageEditCompilerContext(request.RawIntent.Trim(), request.ClarificationHistory, request.Region, request.Outpaint));
        var latest = await _editRepository.GetLatestAttemptAsync(session.Id, cancellationToken);
        var attempt = new SceneAssetImageEditCompilationAttempt { EditSessionId = session.Id, Ordinal = latest is null ? 0 : latest.Ordinal + 1, RawIntent = request.RawIntent.Trim(), ClarificationContextJson = request.ClarificationHistory.Count == 0 ? null : JsonSerializer.Serialize(request.ClarificationHistory, JsonOptions), RegionJson = request.Region is null ? null : JsonSerializer.Serialize(request.Region, JsonOptions), OutpaintJson = request.Outpaint is null ? null : JsonSerializer.Serialize(request.Outpaint, JsonOptions), SourceImageSha256 = input.Sha256, Status = SceneImageEditCompilationAttemptStatus.Pending, ResolvedModelSnapshotJson = SceneImageMultimodalInput.SerializeResolutionSnapshot(resolved), CompilerSchemaVersion = messages.SchemaVersion, SystemPromptVersion = messages.SystemPromptVersion };
        await _editRepository.CreateAttemptAsync(attempt, cancellationToken);
        await _editRepository.UpdateSessionStatusAsync(session.Id, SceneAssetImageEditSessionStatus.Active, DateTime.UtcNow, cancellationToken: cancellationToken);
        await EnqueueAsync(BackgroundJobTypes.SceneAssetImageEditPromptCompilation, DurableJobLane.PromptCompilation, new SceneAssetImageEditCompilationJobPayload { AttemptId = attempt.Id }, attempt.Id, "Compilation attempt", cancellationToken);
        return attempt;
    }

    public async Task EnqueueDescriptionAsync(string editSessionId, bool force = false, CancellationToken cancellationToken = default)
    {
        var session = await GetActiveSessionAsync(editSessionId, cancellationToken);
        if (!force && !string.IsNullOrWhiteSpace(session.DescriptionText)) return;
        var source = await RequireSourceAsync(session.AssetId, session.SourceImageId, cancellationToken);
        var resolved = await _modelResolver.ResolveAsync(AppFunction.RolePlaySceneImageEditPromptCompiler, cancellationToken);
        await using var stream = await _storage.OpenReadAsync(source.FileRelativePath!, cancellationToken);
        var input = await SceneImageMultimodalInput.ReadAsync(stream, resolved.MaximumInputImageBytes, cancellationToken);
        SceneImageMultimodalInput.Validate(input, resolved);
        RequireUnchanged(input.Sha256, session.SourceImageSha256, "The source asset image checksum changed after the edit session was created.");
        await EnqueueAsync(BackgroundJobTypes.SceneAssetImageEditDescription, DurableJobLane.PromptCompilation, new SceneAssetImageEditDescriptionJobPayload { EditSessionId = session.Id }, session.Id, "Asset edit session description", cancellationToken);
    }

    public async Task<SceneAssetImageEditPromptRevision> AppendPromptRevisionAsync(AppendSceneAssetImageEditPromptRevisionRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Prompt)) throw new InvalidOperationException("A non-empty revised prompt is required.");
        var attempt = await _editRepository.GetAttemptAsync(request.CompilationAttemptId, cancellationToken) ?? throw new InvalidOperationException($"Asset compilation attempt '{request.CompilationAttemptId}' was not found.");
        if (!string.Equals(attempt.EditSessionId, request.EditSessionId, StringComparison.Ordinal)) throw new InvalidOperationException("The compilation attempt does not belong to the selected asset edit session.");
        var revisions = await _editRepository.ListRevisionsAsync(attempt.Id, cancellationToken);
        var prompt = request.Prompt.Trim();
        var revision = new SceneAssetImageEditPromptRevision { CompilationAttemptId = attempt.Id, Ordinal = revisions.Count, Prompt = prompt, RevisionKind = SceneImageEditPromptRevisionKind.UserEdited, PromptSha256 = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(prompt))) };
        await _editRepository.CreateRevisionAsync(revision, cancellationToken);
        return revision;
    }

    /// <summary>
    /// Creates the derived image row for a crop and hands it to the shared operation pipeline. Nothing
    /// here needs a compiler, an editor model or a prompt: the operation is deterministic, and its
    /// provenance is the operation record itself.
    /// </summary>
    public async Task<SceneAssetImage> EnqueueCropAsync(
        EnqueueSceneAssetImageCropRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.AssetId))
            throw new InvalidOperationException("An asset image crop requires the asset it belongs to.");
        if (request.Crop is null)
            throw new InvalidOperationException("An asset image crop requires its crop parameters.");
        request.Crop.Validate();

        var source = await RequireSourceAsync(request.AssetId, request.SourceImageId, cancellationToken);
        if (string.IsNullOrWhiteSpace(source.Sha256))
            throw new InvalidOperationException("The source asset image has no stored checksum.");

        var provenance = JsonSerializer.Serialize(new
        {
            operation = MediaEditProvenance.CropValue,
            mode = request.Crop.Mode.ToString(),
            window = request.Crop.Rect is { } dragged
                ? new { x = dragged.X, y = dragged.Y, width = dragged.Width, height = dragged.Height }
                : null,
            targetAspect = request.Crop.Settings.TargetAspect,
            headroomPercent = request.Crop.Settings.HeadroomPercent,
            horizontalOffsetPercent = request.Crop.Settings.HorizontalOffsetPercent,
            zoomFactor = request.Crop.Settings.ZoomFactor,
            centerXPercent = request.Crop.Settings.CenterXPercent,
            centerYPercent = request.Crop.Settings.CenterYPercent,
            measurement = request.Crop.Measurement,
            sourceImageSha256 = source.Sha256
        }, JsonOptions);

        // The batch the caller named first, the source's own only as the fallback. The face-angle cards name their
        // own batch, and their source is the previous view's image: inheriting the source's batch filed the profile's
        // crop under the three-quarter card it was rotated from, so that card listed — and could accept — this card's
        // image (operator report, 2026-11-11: "Profile Right overwrites Profile Left and vice versa").
        var candidateBatchId = string.IsNullOrWhiteSpace(request.CandidateBatchId)
            ? (string.IsNullOrWhiteSpace(source.CandidateBatchId) ? null : source.CandidateBatchId.Trim())
            : request.CandidateBatchId.Trim();

        var image = new SceneAssetImage
        {
            AssetId = source.AssetId,
            Kind = SceneAssetKind.Edited,
            Status = SceneAssetStatus.Pending,
            SourceImageId = source.Id,
            SourceProvenanceJson = provenance,
            CandidateBatchId = candidateBatchId,
            CandidateDecision = candidateBatchId is null ? null : SceneAssetCandidateDecision.Undecided
        };
        await _assetRepository.UpsertImageAsync(image, cancellationToken);

        var operationAttempts = (await _durableSettingsResolver.ResolveAsync(cancellationToken)).RetryDelaysSeconds.Count + 1;
        await _mediaEdits.EnqueueOperationRunAsync(
            new MediaEditOperationRunRequest(
                MediaEditSubjectKind.AssetImage,
                image.Id,
                MediaEditOperation.ForCrop(request.Crop),
                operationAttempts),
            cancellationToken);
        return image;
    }

    public async Task<SceneAssetImage> EnqueueEnhanceAsync(
        EnqueueSceneAssetImageEnhanceRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.AssetId))
            throw new InvalidOperationException("An asset image enhance requires the asset it belongs to.");
        if (request.Enhance is null)
            throw new InvalidOperationException("An asset image enhance requires its enhance parameters.");
        request.Enhance.Validate();

        var source = await RequireSourceAsync(request.AssetId, request.SourceImageId, cancellationToken);
        if (string.IsNullOrWhiteSpace(source.Sha256))
            throw new InvalidOperationException("The source asset image has no stored checksum.");

        var provenance = JsonSerializer.Serialize(new
        {
            operation = MediaEditProvenance.EnhanceValue,
            upscalerModelName = request.Enhance.UpscalerModelName,
            targetLongEdge = request.Enhance.TargetLongEdge,
            sourceImageSha256 = source.Sha256
        }, JsonOptions);

        // Same rule as the crop: the caller's batch wins, the source's own is only the fallback. The push-in's two
        // halves must stay in the batch the surface named, or the enhance lands beside the image it enhanced instead
        // of beside the card that asked for it.
        var candidateBatchId = string.IsNullOrWhiteSpace(request.CandidateBatchId)
            ? (string.IsNullOrWhiteSpace(source.CandidateBatchId) ? null : source.CandidateBatchId.Trim())
            : request.CandidateBatchId.Trim();

        var image = new SceneAssetImage
        {
            AssetId = source.AssetId,
            Kind = SceneAssetKind.Edited,
            Status = SceneAssetStatus.Pending,
            SourceImageId = source.Id,
            SourceProvenanceJson = provenance,
            CandidateBatchId = candidateBatchId,
            CandidateDecision = candidateBatchId is null ? null : SceneAssetCandidateDecision.Undecided
        };
        await _assetRepository.UpsertImageAsync(image, cancellationToken);

        var operationAttempts = (await _durableSettingsResolver.ResolveAsync(cancellationToken)).RetryDelaysSeconds.Count + 1;
        await _mediaEdits.EnqueueOperationRunAsync(
            new MediaEditOperationRunRequest(
                MediaEditSubjectKind.AssetImage,
                image.Id,
                MediaEditOperation.ForEnhance(request.Enhance),
                operationAttempts),
            cancellationToken);
        return image;
    }

    public async Task<SceneAssetImage> EnqueueEditAsync(EnqueueSceneAssetImageEditRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.EditorModelId)) throw new InvalidOperationException("An exact asset image editor model is required.");
        var source = await RequireSourceAsync(request.AssetId, request.SourceImageId, cancellationToken);
        var session = await GetSessionForRunAsync(request.EditSessionId, cancellationToken);
        if (!string.Equals(session.AssetId, source.AssetId, StringComparison.Ordinal) || !string.Equals(session.SourceImageId, source.Id, StringComparison.Ordinal)) throw new InvalidOperationException("The asset edit session does not belong to the selected source image and asset.");
        await using var stream = await _storage.OpenReadAsync(source.FileRelativePath!, cancellationToken);
        var input = await SceneImageMultimodalInput.ReadAsync(stream, int.MaxValue, cancellationToken);
        RequireUnchanged(input.Sha256, session.SourceImageSha256, "The source asset image checksum changed after the edit session was created.");
        RequireUnchanged(input.Sha256, request.SourceImageSha256, "The selected source asset image checksum is stale.");
        var revision = await _editRepository.GetExecutableRevisionAsync(session.Id, request.CompilationAttemptId, request.PromptRevisionId, request.SourceImageSha256, request.PromptSha256, cancellationToken);
        var attempt = await _editRepository.GetAttemptAsync(request.CompilationAttemptId, cancellationToken) ?? throw new InvalidOperationException($"Asset compilation attempt '{request.CompilationAttemptId}' was not found.");
        var provenance = JsonSerializer.Serialize(new { operation = MediaEditProvenance.EditValue, editSessionId = session.Id, compilationAttemptId = attempt.Id, attemptOrdinal = attempt.Ordinal, promptRevisionId = revision.Id, revisionOrdinal = revision.Ordinal, sourceImageSha256 = session.SourceImageSha256, promptSha256 = revision.PromptSha256, attempt.CompilerSchemaVersion, attempt.SystemPromptVersion, resolvedModelSnapshot = JsonSerializer.Deserialize<JsonElement>(attempt.ResolvedModelSnapshotJson) }, JsonOptions);
        var referenceApplicationsJson = SerializeReferenceApplications(request.ReferenceApplications);
        var candidateBatchId = string.IsNullOrWhiteSpace(request.CandidateBatchId) ? null : request.CandidateBatchId.Trim();
        // An edit that does not name a batch belongs to the batch of the image it edited: the user's
        // de-clothe / crop / enhance results are the same candidate's images, so one deck shows them all
        // (B-121 note 007).
        candidateBatchId ??= string.IsNullOrWhiteSpace(source.CandidateBatchId) ? null : source.CandidateBatchId.Trim();
        var image = new SceneAssetImage
        {
            AssetId = source.AssetId,
            Kind = SceneAssetKind.Edited,
            Status = SceneAssetStatus.Pending,
            Prompt = revision.Prompt,
            SourceImageId = source.Id,
            SourceProvenanceJson = provenance,
            CandidateBatchId = candidateBatchId,
            CandidateDecision = candidateBatchId is null ? null : SceneAssetCandidateDecision.Undecided
        };
        await _assetRepository.UpsertImageAsync(image, cancellationToken);

        // The run goes through the shared editing pipeline (B-124 B124-012): one job type, one handler,
        // one writer seam. This service now only owns creating the subject-specific image row.
        var editAttempts = (await _durableSettingsResolver.ResolveAsync(cancellationToken)).RetryDelaysSeconds.Count + 1;
        await _mediaEdits.EnqueueRunAsync(
            new MediaEditRunRequest(
                MediaEditSubjectKind.AssetImage,
                image.Id,
                request.EditorModelId.Trim(),
                editAttempts,
                referenceApplicationsJson,
                Region: request.Region,
                Outpaint: request.Outpaint,
                SceneLorasJson: SceneLoraSelectionWire.Serialize(request.SceneLoras)),
            cancellationToken);
        return image;
    }

    /// <summary>
    /// Creates the derived image row for a face-only identity correction and hands it to the shared editing
    /// pipeline. This is the asset-store twin of the scene identity stage: the instruction is authored from
    /// the bound characters (never compiled — there is no compiler artifact), and the approved identity-pack
    /// faces are persisted on the row as its references, read back by the subject writer.
    /// </summary>
    /// <summary>
    /// Queues a preset edit pass (B-133). The instruction is assembled HERE and recorded with the preset that
    /// produced it, so the writer can re-derive and prove it at run time. Nothing is compiled: a preset is already
    /// model-ready, and sending it through the vision compiler would paraphrase away the detail the operator picked.
    /// </summary>
    public async Task<SceneAssetImage> EnqueuePresetEditAsync(
        EnqueueSceneAssetImagePresetEditRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (_presets is null)
        {
            throw new InvalidOperationException(
                "Preset edits require the preset resolver, which is not registered in this host.");
        }

        if (string.IsNullOrWhiteSpace(request.PresetKey))
        {
            throw new InvalidOperationException("A preset edit requires the preset it was assembled from.");
        }

        if (string.IsNullOrWhiteSpace(request.EditorModelId))
        {
            throw new InvalidOperationException("A preset edit requires the editor model chosen in the editor form.");
        }

        var source = await RequireSourceAsync(request.AssetId, request.SourceImageId, cancellationToken);
        if (string.IsNullOrWhiteSpace(source.Sha256))
        {
            throw new InvalidOperationException("The source asset image has no stored checksum.");
        }

        var characterId = string.IsNullOrWhiteSpace(request.CharacterId) ? null : request.CharacterId.Trim();
        var instruction = await _presets.ResolveInstructionAsync(
            request.PresetKey.Trim(), ImagePresetMode.Change, characterId, cancellationToken);

        var preset = new MediaEditPresetInstruction(
            request.PresetKey.Trim(),
            MediaEditPresetProvenance.InstructionSha256(instruction),
            characterId);
        MediaEditPresetProvenance.Validate(preset);

        var provenance = JsonSerializer.Serialize(new
        {
            operation = MediaEditProvenance.EditValue,
            sourceImageSha256 = source.Sha256,
            presetInstruction = preset
        }, JsonOptions);

        // The source's own batch by default: a relight of an attempt belongs beside that attempt, which is where the
        // operator is looking when they ask for it.
        var candidateBatchId = string.IsNullOrWhiteSpace(request.CandidateBatchId)
            ? (string.IsNullOrWhiteSpace(source.CandidateBatchId) ? null : source.CandidateBatchId.Trim())
            : request.CandidateBatchId.Trim();

        var image = new SceneAssetImage
        {
            AssetId = source.AssetId,
            Kind = SceneAssetKind.Edited,
            Status = SceneAssetStatus.Pending,
            Prompt = instruction,
            SourceImageId = source.Id,
            SourceProvenanceJson = provenance,
            CandidateBatchId = candidateBatchId,
            CandidateDecision = candidateBatchId is null ? null : SceneAssetCandidateDecision.Undecided
        };
        await _assetRepository.UpsertImageAsync(image, cancellationToken);

        var editAttempts = (await _durableSettingsResolver.ResolveAsync(cancellationToken)).RetryDelaysSeconds.Count + 1;
        await _mediaEdits.EnqueueRunAsync(
            new MediaEditRunRequest(
                MediaEditSubjectKind.AssetImage,
                image.Id,
                request.EditorModelId.Trim(),
                editAttempts,
                Region: request.Region),
            cancellationToken);
        return image;
    }

    /// <summary>
    /// Queues a multi-angle CAMERA edit pass of an existing asset image into a new derived image: orbit the source
    /// subject to a picked azimuth/elevation/distance. The instruction is assembled deterministically from the editor
    /// LoRA's <c>&lt;sks&gt;</c> grammar, and the pose plus its instruction checksum travel with the queued row so the run
    /// re-derives and proves the same text.
    /// </summary>
    public async Task<SceneAssetImage> EnqueueMultiAngleEditAsync(
        EnqueueSceneAssetImageMultiAngleEditRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.EditorModelId))
        {
            throw new InvalidOperationException("A multi-angle edit requires the editor model chosen in the editor form.");
        }

        var source = await RequireSourceAsync(request.AssetId, request.SourceImageId, cancellationToken);
        if (string.IsNullOrWhiteSpace(source.Sha256))
        {
            throw new InvalidOperationException("The source asset image has no stored checksum.");
        }

        var resolvedEditorModel = await _editorModels.ResolveByIdAsync(request.EditorModelId.Trim(), cancellationToken);
        if (resolvedEditorModel.LoraCapability != ImageEditorLoraCapability.MultiAngleCamera)
        {
            throw new InvalidOperationException(
                $"Editor model '{resolvedEditorModel.ModelIdentifier}' does not declare the multi-angle camera LoRA capability. "
                + "Set 'Editor LoRA Capability' to Multi-Angle Camera in Model Manager (/model-manager).");
        }

        var cameraTrigger = MultiAngleCameraTokens.ResolveTrigger(resolvedEditorModel.LoraName);
        var instruction = MultiAngleCameraInstructionComposer.Compose(
            request.Azimuth, request.Elevation, request.Distance, cameraTrigger);
        var pose = new MediaEditMultiAngleInstruction(
            request.Azimuth, request.Elevation, request.Distance, MediaEditMultiAngleProvenance.InstructionSha256(instruction))
        {
            TriggerToken = cameraTrigger
        };
        MediaEditMultiAngleProvenance.Validate(pose);

        var provenance = JsonSerializer.Serialize(new
        {
            operation = MediaEditProvenance.EditValue,
            sourceImageSha256 = source.Sha256,
            multiAngleInstruction = pose
        }, JsonOptions);

        // The source's own batch by default: an orbit of an attempt belongs beside that attempt.
        var candidateBatchId = string.IsNullOrWhiteSpace(request.CandidateBatchId)
            ? (string.IsNullOrWhiteSpace(source.CandidateBatchId) ? null : source.CandidateBatchId.Trim())
            : request.CandidateBatchId.Trim();

        var image = new SceneAssetImage
        {
            AssetId = source.AssetId,
            Kind = SceneAssetKind.Edited,
            Status = SceneAssetStatus.Pending,
            Prompt = instruction,
            SourceImageId = source.Id,
            SourceProvenanceJson = provenance,
            CandidateBatchId = candidateBatchId,
            CandidateDecision = candidateBatchId is null ? null : SceneAssetCandidateDecision.Undecided
        };
        await _assetRepository.UpsertImageAsync(image, cancellationToken);

        var editAttempts = (await _durableSettingsResolver.ResolveAsync(cancellationToken)).RetryDelaysSeconds.Count + 1;
        await _mediaEdits.EnqueueRunAsync(
            new MediaEditRunRequest(
                MediaEditSubjectKind.AssetImage,
                image.Id,
                request.EditorModelId.Trim(),
                editAttempts,
                Region: request.Region),
            cancellationToken);
        return image;
    }

    public async Task<SceneAssetImage> EnqueueIdentityEditAsync(
        EnqueueSceneAssetImageIdentityEditRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.EditorModelId))
            throw new InvalidOperationException("An asset identity edit requires the editor model chosen in the editor form.");

        var selections = request.Selections ?? [];
        if (selections.Count == 0)
            throw new InvalidOperationException("An asset identity edit requires at least one bound person.");
        if (selections.Any(selection => string.IsNullOrWhiteSpace(selection.CharacterId)
            || string.IsNullOrWhiteSpace(selection.ReferenceAssetId)
            || string.IsNullOrWhiteSpace(selection.CharacterName)
            || string.IsNullOrWhiteSpace(selection.VisibleLocator)))
        {
            throw new InvalidOperationException(
                "Every identity selection requires a character, character name, approved face reference, and visible locator.");
        }
        if (selections.Select(selection => selection.CharacterId.Trim()).Distinct(StringComparer.Ordinal).Count() != selections.Count)
            throw new InvalidOperationException("Each selected character may correct at most one detected person per identity edit.");

        var source = await RequireSourceAsync(request.AssetId, request.SourceImageId, cancellationToken);
        if (string.IsNullOrWhiteSpace(source.Sha256))
            throw new InvalidOperationException("The source asset image has no stored checksum.");

        // The SAME identity-reference resolution the scene identity stage uses, so an asset run and a scene
        // run can never disagree about what an approved pack face is.
        var resolved = await _productionService.ResolveCharacterIdentitySelectionsAsync(
            selections
                .Select(selection => new SceneImageIdentityReferenceSelection(selection.CharacterId.Trim(), selection.ReferenceAssetId.Trim()))
                .ToList(),
            cancellationToken);
        var resolvedByCharacter = resolved.ToDictionary(item => item.CharacterId, StringComparer.Ordinal);
        if (resolvedByCharacter.Count != selections.Count)
            throw new InvalidOperationException("Every selected character reference must resolve to its approved identity pack.");

        var bindings = selections.Select((selection, index) =>
        {
            var item = resolvedByCharacter[selection.CharacterId.Trim()];
            return new MediaEditIdentityBinding(
                index + 1,
                item.CharacterId,
                selection.CharacterName.Trim(),
                item.IdentityPackId,
                item.IdentityPackVersion,
                item.CanonicalFaceAssetId,
                item.FileRelativePath,
                item.Sha256,
                selection.TargetKey.Trim(),
                selection.VisibleLocator.Trim());
        }).ToList();
        MediaEditIdentityProvenance.Validate(bindings);

        var instruction = SceneImageService.BuildEditorIdentityInstruction(
            bindings
                .Select(binding => (
                    binding.Ordinal,
                    SubjectLabel: string.IsNullOrWhiteSpace(binding.TargetKey) ? binding.CharacterName : binding.TargetKey,
                    binding.VisibleLocator))
                .ToList());

        var provenance = JsonSerializer.Serialize(new
        {
            operation = MediaEditProvenance.EditValue,
            sourceImageSha256 = source.Sha256,
            identityReferences = bindings
        }, JsonOptions);

        var candidateBatchId = string.IsNullOrWhiteSpace(source.CandidateBatchId) ? null : source.CandidateBatchId.Trim();
        var image = new SceneAssetImage
        {
            AssetId = source.AssetId,
            Kind = SceneAssetKind.Edited,
            Status = SceneAssetStatus.Pending,
            Prompt = instruction,
            SourceImageId = source.Id,
            SourceProvenanceJson = provenance,
            CandidateBatchId = candidateBatchId,
            CandidateDecision = candidateBatchId is null ? null : SceneAssetCandidateDecision.Undecided
        };
        await _assetRepository.UpsertImageAsync(image, cancellationToken);

        var editAttempts = (await _durableSettingsResolver.ResolveAsync(cancellationToken)).RetryDelaysSeconds.Count + 1;
        await _mediaEdits.EnqueueRunAsync(
            new MediaEditRunRequest(
                MediaEditSubjectKind.AssetImage,
                image.Id,
                request.EditorModelId.Trim(),
                editAttempts),
            cancellationToken);
        return image;
    }

    public Task<SceneAssetImageEditSession?> GetSessionAsync(string editSessionId, CancellationToken cancellationToken = default) => _editRepository.GetSessionAsync(editSessionId, cancellationToken);
    public Task<SceneAssetImageEditCompilationAttempt?> GetLatestAttemptAsync(string editSessionId, CancellationToken cancellationToken = default) => _editRepository.GetLatestAttemptAsync(editSessionId, cancellationToken);
    public Task<IReadOnlyList<SceneAssetImageEditPromptRevision>> ListRevisionsAsync(string attemptId, CancellationToken cancellationToken = default) => _editRepository.ListRevisionsAsync(attemptId, cancellationToken);

    private async Task<SceneAssetImageEditSession> GetActiveSessionAsync(string editSessionId, CancellationToken cancellationToken)
    {
        var session = await _editRepository.GetSessionAsync(editSessionId, cancellationToken) ?? throw new InvalidOperationException($"Asset edit session '{editSessionId}' was not found.");
        if (session.Status == SceneAssetImageEditSessionStatus.Completed) throw new InvalidOperationException("A completed asset edit session cannot be changed.");
        return session;
    }

    /// <summary>
    /// The session a NEW RUN is about to use.
    ///
    /// <para>
    /// A run is repeatable: the same source image, the same compiled attempt and the operator's current prompt can be
    /// run again to produce another result. "Completed" records that the last run finished — not that this source
    /// image may never be edited again — so running against a completed session REOPENS it and the row goes back to
    /// Active. Without this the editor became read-only the moment its first edit succeeded, and pressing Run again
    /// failed with "A completed asset edit session cannot be changed" (2026-10-08).
    /// </para>
    /// </summary>
    private async Task<SceneAssetImageEditSession> GetSessionForRunAsync(string editSessionId, CancellationToken cancellationToken)
    {
        var session = await _editRepository.GetSessionAsync(editSessionId, cancellationToken)
            ?? throw new InvalidOperationException($"Asset edit session '{editSessionId}' was not found.");

        if (session.Status != SceneAssetImageEditSessionStatus.Completed)
        {
            return session;
        }

        await _editRepository.UpdateSessionStatusAsync(
            session.Id, SceneAssetImageEditSessionStatus.Active, DateTime.UtcNow, cancellationToken: cancellationToken);
        session.Status = SceneAssetImageEditSessionStatus.Active;
        session.CompletedUtc = null;
        return session;
    }

    private async Task<SceneAssetImage> RequireSourceAsync(string assetId, string sourceImageId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(assetId) || string.IsNullOrWhiteSpace(sourceImageId)) throw new InvalidOperationException("Asset and source image ids are required.");
        var asset = await _assetRepository.GetAsync(assetId, cancellationToken) ?? throw new InvalidOperationException($"Scene asset '{assetId}' was not found.");
        var source = await _assetRepository.GetImageAsync(sourceImageId, cancellationToken) ?? throw new InvalidOperationException($"Source scene asset image '{sourceImageId}' was not found.");
        if (!string.Equals(source.AssetId, asset.Id, StringComparison.Ordinal) || source.Status != SceneAssetStatus.Complete || string.IsNullOrWhiteSpace(source.FileRelativePath)) throw new InvalidOperationException("Only a complete stored image owned by the selected asset can be edited.");
        return source;
    }

    private async Task EnqueueAsync<TPayload>(string jobType, DurableJobLane lane, TPayload payload, string dedupeKey, string label, CancellationToken cancellationToken)
    {
        var settings = await _durableSettingsResolver.ResolveAsync(cancellationToken);
        var createdUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var job = new DurableBackgroundJob
        {
            Id = $"{jobType}:{dedupeKey}",
            JobType = jobType,
            Lane = lane,
            PayloadJson = JsonSerializer.Serialize(payload, JsonOptions),
            DedupeKey = $"{jobType}:{dedupeKey}",
            MaxAttempts = settings.RetryDelaysSeconds.Count + 1,
            CreatedUtc = createdUtc,
            UpdatedUtc = createdUtc
        };
        if (!await _queue.TryEnqueueAsync(job, cancellationToken)) throw new InvalidOperationException($"{label} '{dedupeKey}' is already queued.");
    }

    private static string? SerializeReferenceApplications(IReadOnlyList<ReferenceApplicationSelection>? applications)
    {
        if (applications is not { Count: > 0 }) return null;

        // The rules live in ONE place: these were three copies that knew only the legacy scene-asset channel, so a
        // binding naming an identity-pack reference or a pose skeleton was refused even though the render accepts both
        // (see ReferenceApplicationSelectionValidation).
        ReferenceApplicationSelectionValidation.Validate(applications, "Asset reference");
        return JsonSerializer.Serialize(applications, JsonOptions);
    }

    private static void RequireUnchanged(string actual, string expected, string message)
    {
        if (!string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException(message);
    }
}