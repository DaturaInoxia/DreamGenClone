using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.ModelManager;
using DreamGenClone.Application.Processing;
using DreamGenClone.Application.RolePlay;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.Processing;
using DreamGenClone.Web.Application.BackgroundJobs;
using DreamGenClone.Web.Application.ModelManager;
using DreamGenClone.Web.Application.RolePlay.Editing;
using DreamGenClone.Web.Application.RolePlay.Models;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.RolePlay;
using Microsoft.Extensions.Logging;

namespace DreamGenClone.Web.Application.RolePlay;

/// <summary>
/// Public orchestration surface for the scene-image feature. Enqueues the two-stage pipeline
/// (pre-processor prompt generation + image rendering) onto the background job queue and provides
/// query/delete operations for the studio, gallery, and workspace.
/// </summary>
public sealed class SceneImageService : ISceneImageService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ISessionService _sessionService;
    private readonly ISceneImageRepository _repository;
    private readonly ISceneImageEditRepository _editRepository;
    private readonly ISceneImageStorageService _storage;
    private readonly IBackgroundJobQueue _backgroundJobQueue;
    private readonly SceneImageTurnResolver? _turnResolver;
    private readonly ISceneImageProductionGroupRepository? _productionGroupRepository;
    private readonly ISceneMomentEnrichmentRepository? _momentEnrichmentRepository;
    private readonly ICompiledMediaBriefRepository? _compiledMediaBriefRepository;
    private readonly ISceneImageProductionService? _productionService;
    private readonly IModelResolutionService? _modelResolutionService;
    private readonly ILogger<SceneImageService> _logger;
    private readonly SceneImageRenderingJobHandler? _renderingJobHandler;
    private readonly SceneImageEditingJobHandler? _editingJobHandler;
    private readonly IImageEditorModelResolver? _imageEditorModelResolver;
    private readonly IIdentityEditModelCatalog? _identityEditModelCatalog;
    private readonly IImageEditorEndpointReadiness? _imageEditorEndpointReadiness;
    private readonly IDurableBackgroundJobQueue? _durableJobQueue;
    private readonly IMediaEditCompilationService? _mediaEdits;
    private readonly IImagePresetService? _presets;
    private readonly IReferenceStrategyResolver? _referenceStrategies;

    public SceneImageService(
        ISessionService sessionService,
        ISceneImageRepository repository,
        ISceneImageEditRepository editRepository,
        ISceneImageStorageService storage,
        IBackgroundJobQueue backgroundJobQueue,
        ILogger<SceneImageService> logger)
        : this(sessionService, repository, editRepository, storage, backgroundJobQueue, null, null, null, null, null, null, logger)
    {
    }

    public SceneImageService(
        ISessionService sessionService,
        ISceneImageRepository repository,
        ISceneImageEditRepository editRepository,
        ISceneImageStorageService storage,
        IBackgroundJobQueue backgroundJobQueue,
        SceneImageTurnResolver? turnResolver,
        ILogger<SceneImageService> logger)
        : this(sessionService, repository, editRepository, storage, backgroundJobQueue, turnResolver, null, null, null, null, null, logger)
    {
    }

    public SceneImageService(
        ISessionService sessionService,
        ISceneImageRepository repository,
        ISceneImageEditRepository editRepository,
        ISceneImageStorageService storage,
        IBackgroundJobQueue backgroundJobQueue,
        SceneImageTurnResolver? turnResolver,
        ISceneImageProductionGroupRepository? productionGroupRepository,
        ISceneMomentEnrichmentRepository? momentEnrichmentRepository,
        ICompiledMediaBriefRepository? compiledMediaBriefRepository,
        ILogger<SceneImageService> logger)
        : this(sessionService, repository, editRepository, storage, backgroundJobQueue, turnResolver,
            productionGroupRepository, momentEnrichmentRepository, compiledMediaBriefRepository, null, null, logger)
    {
    }

    public SceneImageService(
        ISessionService sessionService,
        ISceneImageRepository repository,
        ISceneImageEditRepository editRepository,
        ISceneImageStorageService storage,
        IBackgroundJobQueue backgroundJobQueue,
        SceneImageTurnResolver? turnResolver,
        ISceneImageProductionGroupRepository? productionGroupRepository,
        ISceneMomentEnrichmentRepository? momentEnrichmentRepository,
        ICompiledMediaBriefRepository? compiledMediaBriefRepository,
        ISceneImageProductionService? productionService,
        IModelResolutionService? modelResolutionService,
        ILogger<SceneImageService> logger,
        SceneImageRenderingJobHandler? renderingJobHandler = null,
        SceneImageEditingJobHandler? editingJobHandler = null,
        IImageEditorModelResolver? imageEditorModelResolver = null,
        IImageEditorEndpointReadiness? imageEditorEndpointReadiness = null,
        IDurableBackgroundJobQueue? durableJobQueue = null,
        IMediaEditCompilationService? mediaEdits = null,
        IImagePresetService? presets = null,
        IReferenceStrategyResolver? referenceStrategies = null,
        IIdentityEditModelCatalog? identityEditModelCatalog = null)
    {
        _sessionService = sessionService;
        _repository = repository;
        _editRepository = editRepository;
        _storage = storage;
        _backgroundJobQueue = backgroundJobQueue;
        _turnResolver = turnResolver;
        _productionGroupRepository = productionGroupRepository;
        _momentEnrichmentRepository = momentEnrichmentRepository;
        _compiledMediaBriefRepository = compiledMediaBriefRepository;
        _productionService = productionService;
        _modelResolutionService = modelResolutionService;
        _logger = logger;
        _renderingJobHandler = renderingJobHandler;
        _editingJobHandler = editingJobHandler;
        _imageEditorModelResolver = imageEditorModelResolver;
        _imageEditorEndpointReadiness = imageEditorEndpointReadiness;
        _durableJobQueue = durableJobQueue;
        _mediaEdits = mediaEdits;
        _presets = presets;
        _referenceStrategies = referenceStrategies;
        _identityEditModelCatalog = identityEditModelCatalog;
    }

    public Task<SceneImageBeatAnalysisRecord?> GetBeatAnalysisByTurnAsync(
        string sessionId, string turnId, CancellationToken cancellationToken = default)
        => _repository.GetBeatAnalysisByTurnAsync(sessionId, turnId, cancellationToken);

    public async Task<SceneImagePromptRecord> EnqueuePromptAsync(ScenePromptRequest request, CancellationToken cancellationToken = default)
    {
        if (request.PromptSource == SceneImagePromptSource.UserIntent && string.IsNullOrWhiteSpace(request.UserIntent))
        {
            throw new InvalidOperationException(
                "Prompt source 'User Intent' requires the operator's intent text. Add the intent, or choose the 'Scene' "
                + "source — the compiler never falls back to the scene once User Intent is selected.");
        }
        var session = await LoadSessionAsync(request.SessionId, cancellationToken);
        var interaction = FindInteraction(session, request.InteractionId);
        var hasProductionGroup = !string.IsNullOrWhiteSpace(request.ProductionGroupId);
        var hasCompiledBrief = !string.IsNullOrWhiteSpace(request.CompiledMediaBriefId);
        if (hasProductionGroup != hasCompiledBrief)
            throw new InvalidOperationException("Canonical prompt generation requires both a production group id and compiled Still brief id.");
        if (hasProductionGroup)
            return await EnqueueProductionPromptAsync(request, session.Id, interaction.Id, cancellationToken);

        if (string.IsNullOrWhiteSpace(request.BeatAnalysisId))
            throw new InvalidOperationException("A completed beat analysis is required to generate an image prompt.");
        if (string.IsNullOrWhiteSpace(request.BeatSnapshotJson))
            throw new InvalidOperationException("A selected beat is required to generate an image prompt.");
        if (string.IsNullOrWhiteSpace(request.Pov))
            throw new InvalidOperationException("A POV is required to generate an image prompt.");

        var turnResolver = _turnResolver
            ?? throw new InvalidOperationException("Scene image prompt generation requires the turn resolver service.");
        var fullTurn = await turnResolver.ResolveAsync(session, interaction.Id, cancellationToken);
        if (fullTurn.Turn is null)
            throw new InvalidOperationException("Scene image prompt generation requires a persisted RolePlayV2Turn.");
        var analysis = await _repository.GetBeatAnalysisByTurnAsync(session.Id, fullTurn.Turn.TurnId, cancellationToken);
        if (analysis is null || analysis.Status != SceneImageBeatAnalysisStatus.Complete)
            throw new InvalidOperationException("Generate a completed beat analysis before generating an image prompt.");
        if (!string.Equals(analysis.Id, request.BeatAnalysisId, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The selected beat belongs to a replaced analysis. Select a beat from the current analysis.");

        var requestedBeat = JsonSerializer.Deserialize<SceneImageBeat>(request.BeatSnapshotJson, JsonOptions)
            ?? throw new InvalidOperationException("The selected beat snapshot is invalid.");
        var currentBeats = JsonSerializer.Deserialize<IReadOnlyList<SceneImageBeat>>(analysis.BeatsJson, JsonOptions)
            ?? throw new InvalidOperationException("The completed beat analysis has an invalid beat list.");
        var selectedBeat = currentBeats.FirstOrDefault(x => string.Equals(x.BeatId, requestedBeat.BeatId, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException("The selected beat is not part of the current completed analysis.");
        if (selectedBeat.SchemaVersion != SceneImageBeatAnalysisService.CurrentSchemaVersion)
            throw new InvalidOperationException("The selected beat analysis uses an older schema. Generate beats again.");
        if (!string.Equals(request.Pov, SceneImagePovFramer.Omniscient, StringComparison.OrdinalIgnoreCase)
            && !selectedBeat.Characters.Any(x => string.Equals(x.Name, request.Pov, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("The selected character POV is not associated with the selected beat.");

        var record = new SceneImagePromptRecord
        {
            SessionId = session.Id,
            InteractionId = interaction.Id,
            BeatAnalysisId = request.BeatAnalysisId.Trim(),
            BeatSnapshotJson = JsonSerializer.Serialize(selectedBeat, JsonOptions),
            Pov = request.Pov.Trim(),
            SettingsJson = JsonSerializer.Serialize(request.Settings),
            InputExcerpt = request.ExcerptOverride ?? string.Empty,
            RefineInstruction = string.IsNullOrWhiteSpace(request.RefineInstruction) ? null : request.RefineInstruction.Trim(),
            PromptStyle = SceneImagePromptStyleResolver.Effective(request.PromptStyle),
            PromptSource = request.PromptSource,
            UserIntent = string.IsNullOrWhiteSpace(request.UserIntent) ? null : request.UserIntent.Trim(),
            Status = SceneImagePromptStatus.Pending
        };

        await _repository.UpsertPromptAsync(record, cancellationToken);

        var payloadJson = JsonSerializer.Serialize(new SceneImagePromptGenerationJobPayload
        {
            SessionId = session.Id,
            InteractionId = interaction.Id,
                PromptRecordId = record.Id,
                RequestedImageModelId = request.RequestedImageModelId
        });

        _backgroundJobQueue.Enqueue(
            BackgroundJobTypes.SceneImagePromptGeneration,
            payloadJson,
            dedupeKey: $"{BackgroundJobTypes.SceneImagePromptGeneration}:{record.Id}");

        _logger.LogInformation(
            "Enqueued scene image prompt generation: SessionId={SessionId}, InteractionId={InteractionId}, PromptRecordId={PromptRecordId}",
            session.Id,
            interaction.Id,
            record.Id);

        return record;
    }

    public async Task<SceneImageRecord> EnqueueFinishAsync(
        SceneImageFinishRequest request,
        CancellationToken cancellationToken = default)
    {
        var session = await LoadSessionAsync(request.SessionId, cancellationToken);
        var interaction = FindInteraction(session, request.InteractionId);
        Require(request.ProductionGroupId, "Production group id");
        Require(request.SourceImageId, "Finish source image id");
        Require(request.Instruction, "Finish instruction");
        if (!request.FinishChangeClass.HasValue)
            throw new InvalidOperationException("FinishChangeClass is required for every Finish edit.");
        var groupRepository = _productionGroupRepository
            ?? throw new InvalidOperationException("Finish enqueue requires the production group repository.");
        var group = await groupRepository.GetAsync(request.ProductionGroupId.Trim(), cancellationToken)
            ?? throw new InvalidOperationException($"Production group '{request.ProductionGroupId}' was not found.");
        if (!string.Equals(group.SessionId, session.Id, StringComparison.Ordinal)
            || !string.Equals(group.InteractionId, interaction.Id, StringComparison.Ordinal))
            throw new InvalidOperationException("The production group must belong to the selected session and interaction.");
        var parent = await _repository.GetImageAsync(request.SourceImageId.Trim(), cancellationToken)
            ?? throw new InvalidOperationException($"Source scene image '{request.SourceImageId}' was not found.");
        if (parent.Status != SceneImageStatus.Complete)
            throw new InvalidOperationException("Finish requires a completed parent attempt.");
        var identityParent = parent.ProductionStage == SceneImageProductionStage.Identity;
        var skippedCompositionParent = parent.ProductionStage == SceneImageProductionStage.Composition
            && group.IdentityPolicy == SceneImageIdentityPolicy.SkippedByUser;
        if (!identityParent && !skippedCompositionParent)
            throw new InvalidOperationException("Finish requires a completed Identity attempt, or a completed Composition when identity is skipped.");
        if (string.IsNullOrWhiteSpace(parent.FileRelativePath) || string.IsNullOrWhiteSpace(parent.Sha256))
            throw new InvalidOperationException("The completed Finish parent must have stored bytes and a checksum.");
        if (request.RequestAdultContent)
        {
            var modelResolution = _modelResolutionService
                ?? throw new InvalidOperationException("Finish adult-content policy cannot be resolved because model resolution is unavailable.");
            var resolved = await modelResolution.ResolveImageModelAsync(null, cancellationToken);
            if (resolved.ContentPolicy is ImageContentPolicy.SfwFiltered or ImageContentPolicy.Unknown)
                throw new InvalidOperationException("Adult-content Finish edits are unavailable because the resolved editor model does not allow them.");
        }

        // A Finish pass carries its OWN bindings when the form bound any, otherwise the source's: an edit that
        // re-renders the frame conditions on the same references the source did, or the place drifts (B-147). Either
        // way the set is proved against the model that will run it BEFORE the row exists, so a model that cannot carry
        // one refuses here, by name, instead of failing inside the job with nothing on the surface to act on.
        var carriedReferences = request.ReferenceApplications is { Count: > 0 }
            ? request.ReferenceApplications
            : ReadReferenceApplications(parent.AppliedReferenceBindingsJson);
        var resolvedEditorModel = await ResolveEditorModelForDispatchAsync(cancellationToken);
        await RequireReferenceImagesAreCarryableAsync(
            resolvedEditorModel.RegisteredModelId, resolvedEditorModel.ModelIdentifier, carriedReferences, cancellationToken);
        var appliedReferenceBindingsJson = SerializeReferenceApplications(carriedReferences);

        var record = new SceneImageRecord
        {
            SessionId = session.Id,
            InteractionId = interaction.Id,
            PromptRecordId = parent.PromptRecordId,
            PromptSnapshot = request.Instruction.Trim(),
            Status = SceneImageStatus.Pending,
            Operation = SceneImageOperation.Edit,
            SourceImageId = parent.Id,
            ImageSize = parent.ImageSize,
            Style = parent.Style,
            SettingsJson = parent.SettingsJson,
            BeatId = parent.BeatId,
            Pov = parent.Pov,
            ProductionGroupId = group.Id,
            CompiledMediaBriefId = parent.CompiledMediaBriefId,
            ProductionStage = SceneImageProductionStage.Finish,
            FinishChangeClass = request.FinishChangeClass,
            IdentityStale = identityParent && request.FinishChangeClass == SceneImageFinishChangeClass.Geometry,
            EditIntentSnapshot = JsonSerializer.Serialize(new { request.RequestAdultContent }),
            Disposition = SceneImageAttemptDisposition.Active,
            CatalogueId = parent.CatalogueId,
            BeatProductionPlanId = parent.BeatProductionPlanId,
            BeatProductionPlanVersion = parent.BeatProductionPlanVersion,
            MomentSetId = parent.MomentSetId,
            MomentSetVersion = parent.MomentSetVersion,
            MomentId = parent.MomentId,
            MomentEnrichmentId = parent.MomentEnrichmentId,
            MomentEnrichmentRevision = parent.MomentEnrichmentRevision,
            AppliedReferenceBindingsJson = appliedReferenceBindingsJson
        };
        await _repository.InsertImageAsync(record, cancellationToken);
        return await DispatchEditAsync(
            record,
            new SceneImageEditingJobPayload { SessionId = session.Id, InteractionId = interaction.Id, ImageRecordId = record.Id },
            resolvedEditorModel.ImageProtocol,
            resolvedEditorModel,
            // A finish pass re-renders the whole frame: it confines nothing.
            region: null,
            // ...and it is not an outpaint pass, so it asks for no canvas extension either.
            outpaint: null,
            cancellationToken);
    }

    public async Task<SceneImageRecord> EnqueueIdentityAsync(
        SceneImageIdentityRequest request,
        CancellationToken cancellationToken = default)
    {
        var session = await LoadSessionAsync(request.SessionId, cancellationToken);
        var interaction = FindInteraction(session, request.InteractionId);
        Require(request.ProductionGroupId, "Production group id");
        Require(request.SourceImageId, "Composition source image id");
        Require(request.Instruction, "Identity instruction");
        var productionService = _productionService
            ?? throw new InvalidOperationException("Identity enqueue requires the production service.");
        var groupRepository = _productionGroupRepository
            ?? throw new InvalidOperationException("Identity enqueue requires the production group repository.");
        var group = await groupRepository.GetAsync(request.ProductionGroupId.Trim(), cancellationToken)
            ?? throw new InvalidOperationException($"Production group '{request.ProductionGroupId}' was not found.");
        if (!string.Equals(group.SessionId, session.Id, StringComparison.Ordinal)
            || !string.Equals(group.InteractionId, interaction.Id, StringComparison.Ordinal))
            throw new InvalidOperationException("The production group must belong to the selected session and interaction.");
        var parent = await _repository.GetImageAsync(request.SourceImageId.Trim(), cancellationToken)
            ?? throw new InvalidOperationException($"Source scene image '{request.SourceImageId}' was not found.");
        if (parent.Status != SceneImageStatus.Complete
            || !SceneImageGroupMembership.Contains(group, parent))
            throw new InvalidOperationException("Identity requires a completed attempt in the same production group.");
        if (string.IsNullOrWhiteSpace(parent.FileRelativePath) || string.IsNullOrWhiteSpace(parent.Sha256))
            throw new InvalidOperationException("The completed Identity source must have stored bytes and a checksum.");

        var readiness = await productionService.ResolveIdentityReadinessAsync(
            group.Id, request.IdentityReferences, cancellationToken);
        var bindings = readiness.Select((item, index) => new
        {
            ordinal = index + 1,
            characterId = item.CharacterId,
            characterName = item.CharacterName,
            identityPackId = item.IdentityPackId,
            identityPackVersion = item.IdentityPackVersion,
            canonicalFaceAssetId = item.CanonicalFaceAssetId,
            faceView = item.FaceView,
            fileRelativePath = item.FileRelativePath,
            sha256 = item.Sha256
        }).ToArray();
        if (bindings.Length == 0)
            throw new InvalidOperationException("Identity requires at least one known visible character.");
        var faceOnlyInstruction = BuildFaceOnlyIdentityInstruction(
            bindings.Select(binding => (binding.ordinal, binding.characterName)).ToList());
        // An Identity pass carries its OWN bindings when the caller bound any, otherwise the source's, and either way
        // the set is proved against the model that will run it BEFORE the row exists — a model that cannot carry one
        // refuses here, by name, instead of failing inside the job with nothing on the surface to act on.
        var carriedReferences = request.ReferenceApplications is { Count: > 0 }
            ? request.ReferenceApplications
            : ReadReferenceApplications(parent.AppliedReferenceBindingsJson);
        // WHICH checkpoint runs the pass is part of the request, not a hidden default: the operator may change it in
        // the Identity stage, and when they have not, the default is the checkpoint that rendered the source attempt
        // (an editor row of the same DiT / text encoder / VAE), not "whatever the editor function default happens to
        // be". A face is corrected by re-decoding the whole frame, so a different VAE alone re-textures every pixel
        // the pass claims to preserve.
        var resolvedEditorModel = await ResolveIdentityEditorModelAsync(
            request.EditorModelId, parent.RequestedModelId, cancellationToken);
        await RequireReferenceImagesAreCarryableAsync(
            resolvedEditorModel.RegisteredModelId, resolvedEditorModel.ModelIdentifier, carriedReferences, cancellationToken);
        var appliedReferenceBindingsJson = SerializeReferenceApplications(carriedReferences);

        var record = new SceneImageRecord
        {
            SessionId = session.Id,
            InteractionId = interaction.Id,
            PromptRecordId = parent.PromptRecordId,
            PromptSnapshot = faceOnlyInstruction,
            Status = SceneImageStatus.Pending,
            Operation = SceneImageOperation.Edit,
            SourceImageId = parent.Id,
            ImageSize = parent.ImageSize,
            Style = parent.Style,
            SettingsJson = parent.SettingsJson,
            BeatId = parent.BeatId,
            Pov = parent.Pov,
            ProductionGroupId = group.Id,
            CompiledMediaBriefId = parent.CompiledMediaBriefId,
            ProductionStage = SceneImageProductionStage.Identity,
            Disposition = SceneImageAttemptDisposition.Active,
            CatalogueId = parent.CatalogueId,
            BeatProductionPlanId = parent.BeatProductionPlanId,
            BeatProductionPlanVersion = parent.BeatProductionPlanVersion,
            MomentSetId = parent.MomentSetId,
            MomentSetVersion = parent.MomentSetVersion,
            MomentId = parent.MomentId,
            MomentEnrichmentId = parent.MomentEnrichmentId,
            MomentEnrichmentRevision = parent.MomentEnrichmentRevision,
            IdentityReferenceBindingsJson = JsonSerializer.Serialize(bindings, JsonOptions),
            AppliedReferenceBindingsJson = appliedReferenceBindingsJson,
            // The editor row ID, exactly as every other edit pass records it. It is also the pairing key the NEXT
            // identity pass on this image reads to default to the same checkpoint.
            RequestedModelId = resolvedEditorModel.RegisteredModelId
        };
        await _repository.InsertImageAsync(record, cancellationToken);
        return await DispatchEditAsync(
            record,
            new SceneImageEditingJobPayload
            {
                SessionId = session.Id,
                InteractionId = interaction.Id,
                ImageRecordId = record.Id
            },
            resolvedEditorModel.ImageProtocol,
            resolvedEditorModel,
            // Face-only identity passes the whole frame to the writer: the writers place faces, not the sampler.
            region: null,
            outpaint: null,
            cancellationToken);
    }

    public async Task<SceneImageRecord> EnqueueEditorIdentityAsync(
        SceneImageEditorIdentityRequest request,
        CancellationToken cancellationToken = default)
    {
        var session = await LoadSessionAsync(request.SessionId, cancellationToken);
        var interaction = FindInteraction(session, request.InteractionId);
        Require(request.SourceImageId, "Identity source image id");
        var selections = request.Selections ?? [];
        if (selections.Count == 0)
            throw new InvalidOperationException("Identity requires at least one bound character.");
        var parent = await _repository.GetImageAsync(request.SourceImageId.Trim(), cancellationToken)
            ?? throw new InvalidOperationException($"Source scene image '{request.SourceImageId}' was not found.");
        if (parent.Status != SceneImageStatus.Complete
            || string.IsNullOrWhiteSpace(parent.FileRelativePath)
            || string.IsNullOrWhiteSpace(parent.Sha256))
            throw new InvalidOperationException("Identity requires a completed, stored source image with a checksum.");
        if (!string.Equals(parent.SessionId, session.Id, StringComparison.Ordinal)
            || !string.Equals(parent.InteractionId, interaction.Id, StringComparison.Ordinal))
            throw new InvalidOperationException("The source scene image does not belong to the selected session and interaction.");
        if (selections.Any(selection => string.IsNullOrWhiteSpace(selection.CharacterId)
            || string.IsNullOrWhiteSpace(selection.ReferenceAssetId)
            || string.IsNullOrWhiteSpace(selection.CharacterName)
            || string.IsNullOrWhiteSpace(selection.VisibleLocator)))
            throw new InvalidOperationException("Every identity selection requires a character, character name, approved face reference, and visible locator.");
        if (selections.Select(selection => selection.CharacterId.Trim()).Distinct(StringComparer.Ordinal).Count() != selections.Count)
            throw new InvalidOperationException("Each selected character may correct at most one detected person per identity edit.");
        var productionService = _productionService
            ?? throw new InvalidOperationException("Identity enqueue requires the production service.");
        var resolved = await productionService.ResolveCharacterIdentitySelectionsAsync(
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
            return new
            {
                ordinal = index + 1,
                characterId = item.CharacterId,
                characterName = selection.CharacterName.Trim(),
                identityPackId = item.IdentityPackId,
                identityPackVersion = item.IdentityPackVersion,
                canonicalFaceAssetId = item.CanonicalFaceAssetId,
                faceView = item.FaceView,
                fileRelativePath = item.FileRelativePath,
                sha256 = item.Sha256,
                targetKey = selection.TargetKey.Trim(),
                visibleLocator = selection.VisibleLocator.Trim()
            };
        }).ToArray();
        var instruction = BuildEditorIdentityInstruction(
            bindings
                .Select(binding => (
                    binding.ordinal,
                    SubjectLabel: string.IsNullOrWhiteSpace(binding.targetKey) ? binding.characterName : binding.targetKey,
                    binding.visibleLocator))
                .ToList());

        var record = new SceneImageRecord
        {
            SessionId = session.Id,
            InteractionId = interaction.Id,
            PromptRecordId = parent.PromptRecordId,
            PromptSnapshot = instruction,
            Status = SceneImageStatus.Pending,
            Operation = SceneImageOperation.Edit,
            SourceImageId = parent.Id,
            ImageSize = parent.ImageSize,
            Style = parent.Style,
            SettingsJson = parent.SettingsJson,
            BeatId = parent.BeatId,
            Pov = parent.Pov,
            CompiledMediaBriefId = parent.CompiledMediaBriefId,
            ProductionStage = SceneImageProductionStage.Identity,
            Disposition = SceneImageAttemptDisposition.Active,
            CatalogueId = parent.CatalogueId,
            BeatProductionPlanId = parent.BeatProductionPlanId,
            BeatProductionPlanVersion = parent.BeatProductionPlanVersion,
            MomentSetId = parent.MomentSetId,
            MomentSetVersion = parent.MomentSetVersion,
            MomentId = parent.MomentId,
            MomentEnrichmentId = parent.MomentEnrichmentId,
            MomentEnrichmentRevision = parent.MomentEnrichmentRevision,
            IdentityReferenceBindingsJson = JsonSerializer.Serialize(bindings, JsonOptions)
        };
        await _repository.InsertImageAsync(record, cancellationToken);

        // The editor model is the one the editor form chose, resolved here by that exact id. The run's
        // writer carries the same id onward, so the pipeline never resolves a second, different model.
        if (string.IsNullOrWhiteSpace(request.EditorModelId))
            throw new InvalidOperationException("An identity edit requires the editor model chosen in the editor form.");
        var resolvedEditorModel = await ResolveEditorModelByIdForDispatchAsync(request.EditorModelId, cancellationToken);
        return await DispatchEditAsync(
            record,
            new SceneImageEditingJobPayload
            {
                SessionId = session.Id,
                InteractionId = interaction.Id,
                ImageRecordId = record.Id
            },
            resolvedEditorModel.ImageProtocol,
            resolvedEditorModel,
            // Editor identity is the same face-only pass with the editor's own model: whole frame, no rectangle.
            region: null,
            outpaint: null,
            cancellationToken);
    }

    internal static string BuildFaceOnlyIdentityInstruction(
        IReadOnlyList<(int Ordinal, string CharacterName)> selectedCharacters)
    {
        var names = string.Join(", ", selectedCharacters
            .Select(selected => selected.CharacterName)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase));
        if (string.IsNullOrWhiteSpace(names))
            throw new InvalidOperationException("Identity requires named selected characters.");
        var referenceMapping = string.Join(" ", selectedCharacters.Select(selected =>
            $"Reference image {selected.Ordinal + 1} is the approved face identity reference for {selected.CharacterName.Trim()} and applies only to that character's face in image 1."));

        return $"Identity correction only for the selected character faces: {names}. " +
            "Image 1 is the existing scene and must remain the base image. " +
            $"{referenceMapping} " +
            "The additional approved face images are identity references only, not replacement images or composition sources. " +
            "Transfer the approved reference identity into the matching face region: preserve and reproduce the reference's distinguishing facial geometry, eye color and shape, eyebrows, nose, lips, freckles, complexion markers, and hairline-adjacent facial details, adapted to the existing face's scale, angle, expression, and lighting. " +
            "Use the reference only to correct face-local identity details for those selected characters. " +
            "Treat the existing scene's visible neck and body skin tone as authoritative: harmonize the corrected face skin tone, undertone, exposure, and shading with that body under the existing scene lighting, without importing a mismatched complexion from the reference. " +
            "Preserve everything outside those selected face regions exactly: every person and unselected face, bodies, poses, hands, clothing, accessories, expression, action, scene geometry, framing, camera, crop, background, objects, lighting, color, and composition. " +
            "Do not copy the reference image framing, background, body, pose, clothing, or lighting. " +
            "Do not add, remove, move, restyle, or otherwise alter anything outside the selected character face regions.";
    }

    internal static string BuildEditorIdentityInstruction(
        IReadOnlyList<(int Ordinal, string SubjectLabel, string VisibleLocator)> selectedPeople)
    {
        if (selectedPeople.Count == 0)
            throw new InvalidOperationException("Identity requires at least one bound person.");
        if (selectedPeople.Any(person => string.IsNullOrWhiteSpace(person.SubjectLabel) || string.IsNullOrWhiteSpace(person.VisibleLocator)))
            throw new InvalidOperationException("Every identity person requires a subject label and a visible locator.");

        // Proven face-application recipe (base-then-edit-pipeline): short, face-primary, uses
        // "Picture N" for the reference inputs, and ends with an explicit everything-else-unchanged
        // clause. Long hedged instructions make Qwen follow the leading prose instead of swapping faces.
        //
        // The locator rides in a PARENTHETICAL, not after the word "at". It is a field the VISION COMPILER fills,
        // and the 2.1 compiler answered it with a whole direction clause ("on the image left") while this sentence
        // was written as "the woman at center-left" — so the instruction read "the woman at on the image left", a
        // target the editor could not bind to a face, and the reference portrait was composited into the frame
        // instead of swapping the face. Measured 2026-10-13: the same feature produced a clean swap from a v1
        // analysis, with the SAME reference image and model, on the same source. In a parenthetical the sentence
        // reads identically whether the locator is a bare place or a phrase, so what the compiler writes here can no
        // longer mangle the target.
        var mapping = string.Join(" ", selectedPeople.Select(person =>
            $"Apply the face of the person shown in Picture {person.Ordinal + 1} to the {person.SubjectLabel.Trim()} (position: {person.VisibleLocator.Trim()}). " +
            $"Keep that person's facial identity consistent with Picture {person.Ordinal + 1} for the entire image; do not change anyone else."));
        var faces = selectedPeople.Count > 1 ? "faces" : "face";
        return $"{mapping} Keep the pose, bodies, position, clothing, lighting, and everything else in the image exactly unchanged except the selected {faces}.";
    }

    private async Task<SceneImagePromptRecord> EnqueueProductionPromptAsync(
        ScenePromptRequest request,
        string sessionId,
        string interactionId,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.BeatAnalysisId) || !string.IsNullOrWhiteSpace(request.BeatSnapshotJson))
            throw new InvalidOperationException("Canonical prompt generation cannot include legacy beat-analysis lineage.");
        var (group, brief) = await ValidateCanonicalProductionAsync(
            request.ProductionGroupId!, request.CompiledMediaBriefId!, sessionId, interactionId, request.Pov, cancellationToken);
        var record = new SceneImagePromptRecord
        {
            SessionId = sessionId,
            InteractionId = interactionId,
            BeatAnalysisId = string.Empty,
            BeatSnapshotJson = string.Empty,
            ProductionGroupId = group.Id,
            CompiledMediaBriefId = brief.Id,
            Pov = group.Pov,
            SettingsJson = JsonSerializer.Serialize(request.Settings),
            InputExcerpt = request.ExcerptOverride ?? string.Empty,
            RefineInstruction = string.IsNullOrWhiteSpace(request.RefineInstruction) ? null : request.RefineInstruction.Trim(),
            PromptStyle = SceneImagePromptStyleResolver.Effective(request.PromptStyle),
            PromptSource = request.PromptSource,
            UserIntent = string.IsNullOrWhiteSpace(request.UserIntent) ? null : request.UserIntent.Trim(),
            Status = SceneImagePromptStatus.Pending
        };
        await _repository.UpsertPromptAsync(record, cancellationToken);
        _backgroundJobQueue.Enqueue(
            BackgroundJobTypes.SceneImagePromptGeneration,
            JsonSerializer.Serialize(new SceneImagePromptGenerationJobPayload
            {
                SessionId = sessionId,
                InteractionId = interactionId,
                PromptRecordId = record.Id,
                RequestedImageModelId = request.RequestedImageModelId,
                ReferenceApplications = request.ReferenceApplications
            }),
            dedupeKey: $"{BackgroundJobTypes.SceneImagePromptGeneration}:{record.Id}");
        _logger.LogInformation(
            "Enqueued canonical scene image prompt generation: SessionId={SessionId}, InteractionId={InteractionId}, ProductionGroupId={ProductionGroupId}, CompiledMediaBriefId={CompiledMediaBriefId}, PromptRecordId={PromptRecordId}",
            sessionId, interactionId, group.Id, brief.Id, record.Id);
        return record;
    }

    public async Task<SceneImageRecord> EnqueueRenderAsync(SceneRenderRequest request, CancellationToken cancellationToken = default)
    {
        var session = await LoadSessionAsync(request.SessionId, cancellationToken);
        FindInteraction(session, request.InteractionId);

        if (string.IsNullOrWhiteSpace(request.PromptRecordId))
        {
            throw new InvalidOperationException("A prompt record id is required to render a scene image.");
        }

        var promptRecord = await _repository.GetPromptAsync(request.PromptRecordId, cancellationToken)
            ?? throw new InvalidOperationException($"Scene image prompt record '{request.PromptRecordId}' was not found.");
        if (!string.Equals(promptRecord.SessionId, session.Id, StringComparison.Ordinal)
            || !string.Equals(promptRecord.InteractionId, request.InteractionId, StringComparison.Ordinal))
            throw new InvalidOperationException("The prompt record must belong to the render session and interaction.");

        if (string.IsNullOrWhiteSpace(request.Prompt))
        {
            throw new InvalidOperationException("A non-empty prompt is required to render a scene image.");
        }

        var settingsJson = string.IsNullOrWhiteSpace(request.SettingsJson) ? "{}" : request.SettingsJson;

        if (request.RenderMode == SceneImageRenderMode.IdentityControlled
            && string.IsNullOrWhiteSpace(request.IdentityPackId)
            && (request.IdentityPacks is null || request.IdentityPacks.Count == 0))
        {
            throw new InvalidOperationException("At least one approved identity pack is required for identity-controlled rendering.");
        }
        ValidateIdentitySelections(request);

        // The reference BINDINGS decide how a render is executed, so the mode is derived from them rather than
        // trusted as a label. A binding the operator set to NativeMultiReference makes this a native-reference
        // render; labelling that PromptOnly is merely stale, and the render handler would otherwise take the
        // prompt-only branch and drop every reference it was handed. IdentityControlled is deliberately left
        // alone: identity has its own mechanism decision (which may itself be native) and the render handler
        // resolves that per model, so that combination is legitimate rather than a contradiction.
        var renderMode = request.RenderMode == SceneImageRenderMode.PromptOnly
            && request.ReferenceApplications is { Count: > 0 }
            && request.ReferenceApplications.Any(application => string.Equals(
                application.Strategy,
                ReferenceStrategyResolver.IdentityNativeMultiReference,
                StringComparison.OrdinalIgnoreCase))
                ? SceneImageRenderMode.NativeReference
                : request.RenderMode;

        // Native-reference renders carry identity as REFERENCE IMAGES, and the render handler builds those
        // faces from SceneImageRecord.IdentityReferenceBindingsJson. That column was written only by the two
        // identity EDIT paths, so a native-reference CREATE arrived with none: the render either failed fast on
        // an empty reference set or rendered the location and silently dropped every face - the exact thing the
        // reference rules forbid, and why every production row in CASE-20 had IdentityPacksJson = NULL.
        // Resolved here through the SAME production resolver the edit paths use (B-128 section 5.3 U3).
        var identityReferenceBindingsJson = await ResolveNativeReferenceIdentityBindingsAsync(request, renderMode, cancellationToken);

        SceneImageProductionGroup? productionGroup = null;
        string? typedReferenceSnapshotJson = null;
        if (!string.IsNullOrWhiteSpace(request.ProductionGroupId))
        {
            // B-103 part A: one-pass identity is an explicit opt-in ("Generate Composition + Identity").
            // This deliberately allows identity conditioning on a production Composition attempt, a
            // documented deviation from FR-053/FR-054's strict Composition -> Identity stage split.
            // The two-pass identity-after-composition stage remains future work.
            if (string.IsNullOrWhiteSpace(request.CompiledMediaBriefId))
                throw new InvalidOperationException("A compiled Still brief id is required for a production Composition attempt.");
            var canonical = await ValidateCanonicalProductionAsync(
                request.ProductionGroupId, request.CompiledMediaBriefId, session.Id, request.InteractionId,
                request.Pov, cancellationToken);
            productionGroup = canonical.Group;
            if (!string.Equals(promptRecord.ProductionGroupId, productionGroup.Id, StringComparison.Ordinal)
                || !string.Equals(promptRecord.CompiledMediaBriefId, canonical.Brief.Id, StringComparison.Ordinal))
                throw new InvalidOperationException("The production prompt, group, and compiled Still brief must exactly match.");
            typedReferenceSnapshotJson = ExtractTypedReferences(canonical.Brief);
            if (!string.IsNullOrWhiteSpace(request.RegenerateOfId))
            {
                var parent = await _repository.GetImageAsync(request.RegenerateOfId, cancellationToken)
                    ?? throw new InvalidOperationException($"Regeneration source scene image '{request.RegenerateOfId}' was not found.");
                if (parent.Status != SceneImageStatus.Complete
                    || parent.ProductionStage != SceneImageProductionStage.Composition
                    || !SceneImageGroupMembership.Contains(productionGroup, parent))
                {
                    throw new InvalidOperationException("A production regeneration source must be a completed Composition attempt in the same production group.");
                }
            }
        }

        var firstPackId = request.IdentityPacks?.FirstOrDefault()?.PackId;
        var appliedReferenceBindingsJson = SerializeReferenceApplications(request.ReferenceApplications);
        var record = new SceneImageRecord
        {
            SessionId = session.Id,
            InteractionId = request.InteractionId,
            PromptRecordId = promptRecord.Id,
            PromptSnapshot = request.Prompt,
            Status = SceneImageStatus.Pending,
            ImageSize = request.ImageSize,
            RequestedModelId = request.RequestedModelId,
            SettingsJson = settingsJson,
            RegenerateOfId = request.RegenerateOfId,
            RenderMode = renderMode,
            IdentityPackId = renderMode == SceneImageRenderMode.IdentityControlled
                ? (firstPackId ?? request.IdentityPackId)
                : null,
            IdentityPacksJson = renderMode == SceneImageRenderMode.IdentityControlled && request.IdentityPacks is { Count: > 0 }
                ? JsonSerializer.Serialize(request.IdentityPacks, JsonOptions)
                : null,
            IdentityReferenceBindingsJson = identityReferenceBindingsJson,
            ProductionGroupId = productionGroup?.Id,
            CompiledMediaBriefId = productionGroup is null ? null : request.CompiledMediaBriefId,
            ProductionStage = productionGroup is null ? null : SceneImageProductionStage.Composition,
            Disposition = productionGroup is null ? null : SceneImageAttemptDisposition.Active,
            CatalogueId = productionGroup?.CatalogueId,
            BeatProductionPlanId = productionGroup?.BeatProductionPlanId,
            BeatProductionPlanVersion = productionGroup?.BeatProductionPlanVersion,
            MomentSetId = productionGroup?.MomentSetId,
            MomentSetVersion = productionGroup?.MomentSetVersion,
            MomentId = productionGroup?.MomentId,
            MomentEnrichmentId = productionGroup?.MomentEnrichmentId,
            MomentEnrichmentRevision = productionGroup?.MomentEnrichmentRevision,
            TypedReferenceSnapshotJson = typedReferenceSnapshotJson,
            AppliedReferenceBindingsJson = appliedReferenceBindingsJson,
            BeatId = productionGroup?.BeatId ?? request.BeatId,
            Pov = productionGroup?.Pov ?? request.Pov
        };

        // Extract the style/size labels from the settings snapshot so the image card can display
        // them without a separate join. Best-effort metadata only — never a fallback gate.
        try
        {
            var settings = JsonSerializer.Deserialize<SceneImageStudioSettings>(settingsJson);
            if (settings is not null)
            {
                if (!string.IsNullOrWhiteSpace(settings.Style))
                {
                    record.Style = settings.Style;
                }
                if (string.IsNullOrWhiteSpace(record.ImageSize) && !string.IsNullOrWhiteSpace(settings.ImageSize))
                {
                    record.ImageSize = settings.ImageSize;
                }
            }
        }
        catch (JsonException)
        {
            // The settings snapshot is informational; a malformed snapshot does not block rendering.
        }

        // Pose-conditioned composition: fail fast before queueing when the request cannot name a model at all.
        // WHICH mechanism carries the pose is decided at render time by the capability resolver (an OpenPose
        // ControlNet graph, or a native-reference model that takes the skeleton as a reference image) — this gate
        // never assumes a model family, and never substitutes a default.
        var poseReference = ReadPoseReferenceFromSettings(settingsJson);
        if (poseReference is not null)
        {
            if (string.IsNullOrWhiteSpace(request.RequestedModelId))
            {
                throw new InvalidOperationException(
                    "Pose conditioning requires a user-pinned image model: pin a model that can carry a pose (a local ComfyUI model qualifying an OpenPose ControlNet, or one that takes the pose as a reference image) in the Studio, then retry.");
            }
            if (string.IsNullOrWhiteSpace(poseReference.StoragePath))
            {
                throw new InvalidOperationException("Pose-controlled rendering requires a stored pose image.");
            }
            if (poseReference.Strength is <= 0 or > 1)
            {
                throw new InvalidOperationException($"Pose ControlNet strength must be in (0, 1], but was {poseReference.Strength}.");
            }
        }

        await _repository.InsertImageAsync(record, cancellationToken);

        var resolvedImageModel = await ResolveRenderModelForDispatchAsync(record, cancellationToken);
        var payload = new SceneImageRenderingJobPayload
        {
            SessionId = session.Id,
            InteractionId = request.InteractionId,
            ImageRecordId = record.Id
        };
        return await DispatchRenderAsync(record, payload, resolvedImageModel.ImageProtocol, cancellationToken);
    }

    private static SceneImagePoseReference? ReadPoseReferenceFromSettings(string settingsJson)
    {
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

    private static string? SerializeReferenceApplications(
        IReadOnlyList<ReferenceApplicationSelection>? applications)
    {
        if (applications is not { Count: > 0 })
            return null;

        // The rules live in ONE place: these were three copies that knew only the legacy scene-asset channel, so a
        // binding naming an identity-pack reference or a pose skeleton was refused even though the render accepts both
        // (see ReferenceApplicationSelectionValidation).
        ReferenceApplicationSelectionValidation.Validate(applications, "Reference");
        return JsonSerializer.Serialize(applications, JsonOptions);
    }

    /// <summary>The bindings a row carries, so a pass that inherits them proves them exactly as it proves its own.</summary>
    private static IReadOnlyList<ReferenceApplicationSelection> ReadReferenceApplications(string? json)
        => string.IsNullOrWhiteSpace(json)
            ? []
            : JsonSerializer.Deserialize<IReadOnlyList<ReferenceApplicationSelection>>(json, JsonOptions) ?? [];

    /// <summary>
    /// Proves every reference IMAGE a pass will carry against the model that will RUN it, before the row and the job
    /// exist.
    ///
    /// <para>
    /// The capability question is the strategy resolver's own — the same declaration + qualification contract the
    /// render, the editor and the composer ask — so this cannot disagree with them about what a model can carry. It
    /// replaces a refusal raised deep inside the job, after the row existed and with nothing on the surface naming the
    /// binding to clear: "Reference strategy 'NativeMultiReference' for 'Location' is unavailable: Model '…' does not
    /// declare support for 'NativeMultiReference' in Model Manager" (2026-10-13). A binding that travels by another
    /// route (text-only, a pose skeleton the render consolidates, a pack image the editor resolves itself) is left to
    /// that route, selected by the resolver's OWN predicate so the two cannot drift.
    /// </para>
    ///
    /// <para>
    /// Nothing is dropped or downgraded to let the pass proceed: the enqueue is refused, naming the model and the
    /// element.
    /// </para>
    /// </summary>
    private async Task RequireReferenceImagesAreCarryableAsync(
        string? registeredModelId,
        string modelIdentifier,
        IReadOnlyList<ReferenceApplicationSelection>? applications,
        CancellationToken cancellationToken)
    {
        if (applications is not { Count: > 0 })
        {
            return;
        }

        var strategies = _referenceStrategies
            ?? throw new InvalidOperationException(
                "Proving a pass's references against the model that will run it requires the reference strategy resolver.");

        foreach (var application in applications)
        {
            if (!MediaEditReferenceResolver.CarriesReferenceImage(
                    ReferenceStrategyCatalogue.ReferenceImageSurface.Edit, application))
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(registeredModelId))
            {
                throw new InvalidOperationException(
                    "Proving a pass's references against the model that will run it requires the model's registered id.");
            }

            var resolution = await strategies.ResolveAsync(registeredModelId, application.Strategy, cancellationToken);
            if (!resolution.IsAvailable)
            {
                throw new InvalidOperationException(
                    $"The '{application.ElementKey}' reference cannot travel with this pass, because the editor model "
                    + $"'{modelIdentifier}' cannot carry it. {resolution.Reason} Clear that reference, or choose a model "
                    + "that declares it.");
            }
        }
    }

    /// <summary>
    /// The ordered identity-face bindings a NATIVE-REFERENCE render consumes, or null for every other render
    /// mode. Identity on the native route travels as reference images, and the render handler builds them from
    /// <see cref="SceneImageRecord.IdentityReferenceBindingsJson"/> - a column the identity EDIT paths populate
    /// but the create path never did, so a native create lost every face (B-128 section 5.3 U3).
    ///
    /// The packs are resolved from the Moment's VISIBLE CAST through the production service, so the faces sent
    /// are that Moment's approved owned canonical assets rather than whatever ids a caller happened to send. A
    /// requested pack that is not one of them fails fast by name: rendering without a face the operator asked
    /// for is the one outcome the reference rules forbid, so it must never be a silent omission.
    /// </summary>
    private async Task<string?> ResolveNativeReferenceIdentityBindingsAsync(
        SceneRenderRequest request,
        SceneImageRenderMode renderMode,
        CancellationToken cancellationToken)
    {
        if (renderMode != SceneImageRenderMode.NativeReference)
        {
            return null;
        }

        // Bind ONLY what the caller named. Identity intent on the create path is expressed by the packs the page
        // sends, so binding the whole visible cast when the caller named none would INVENT references the operator
        // never asked for - the mirror of dropping them, and just as wrong. A blueprint that wants the whole cast
        // names the whole cast (B130-006).
        if (request.IdentityPacks is not { Count: > 0 })
        {
            return null;
        }

        // No production group means no visible cast, so there is nothing an identity pack could be validated
        // against. The packs cannot be honoured, and saying so beats rendering faceless.
        if (string.IsNullOrWhiteSpace(request.ProductionGroupId))
        {
            throw new InvalidOperationException(
                "A native-reference render that requests identity packs requires a production group, because the approved faces are resolved from that Moment's visible cast.");
        }

        var productionService = _productionService
            ?? throw new InvalidOperationException(
                "A native-reference render requires the production service to resolve its identity faces.");

        var readiness = await productionService.ResolveIdentityReadinessAsync(
            request.ProductionGroupId, null, cancellationToken);

        var requestedPackIds = request.IdentityPacks.Select(selection => (selection.PackId ?? string.Empty).Trim()).ToArray();
        if (requestedPackIds.Any(string.IsNullOrWhiteSpace))
        {
            throw new InvalidOperationException("Every identity pack selection on a native-reference render requires an exact pack id.");
        }
        if (requestedPackIds.Distinct(StringComparer.Ordinal).Count() != requestedPackIds.Length)
        {
            throw new InvalidOperationException("A native-reference render binds at most one approved identity pack per character.");
        }
        if (requestedPackIds.Any(string.IsNullOrWhiteSpace))
        {
            throw new InvalidOperationException("Every identity pack selection on a native-reference render requires an exact pack id.");
        }
        if (requestedPackIds.Distinct(StringComparer.Ordinal).Count() != requestedPackIds.Length)
        {
            throw new InvalidOperationException("A native-reference render binds at most one approved identity pack per character.");
        }

        var readinessByPackId = readiness.ToDictionary(item => item.IdentityPackId, StringComparer.Ordinal);
        var unapproved = requestedPackIds.Where(packId => !readinessByPackId.ContainsKey(packId)).ToArray();
        if (unapproved.Length > 0)
        {
            throw new InvalidOperationException(
                $"Identity pack(s) {string.Join(", ", unapproved)} are not approved packs of this Moment's visible cast, so their faces cannot be rendered. Approve the packs, or remove them from the render.");
        }

        var bindings = requestedPackIds.Select((packId, index) =>
        {
            var item = readinessByPackId[packId];
            return new
            {
                ordinal = index + 1,
                characterId = item.CharacterId,
                characterName = item.CharacterName,
                identityPackId = item.IdentityPackId,
                identityPackVersion = item.IdentityPackVersion,
                canonicalFaceAssetId = item.CanonicalFaceAssetId,
                faceView = item.FaceView,
                fileRelativePath = item.FileRelativePath,
                sha256 = item.Sha256
            };
        }).ToArray();

        return JsonSerializer.Serialize(bindings, JsonOptions);
    }

    private static void ValidateIdentitySelections(SceneRenderRequest request)
    {
        if (request.RenderMode != SceneImageRenderMode.IdentityControlled
            || request.IdentityPacks is not { Count: > 1 } selections)
        {
            return;
        }

        if (selections.Any(selection => string.IsNullOrWhiteSpace(selection.PackId)))
            throw new InvalidOperationException("Every identity actor requires an exact identity pack id.");
        if (selections.Any(selection => string.IsNullOrWhiteSpace(selection.CharacterLabel)))
            throw new InvalidOperationException("Every identity actor requires a character label for ownership.");
        if (selections.Select(selection => selection.PackId).Distinct(StringComparer.Ordinal).Count() != selections.Count)
            throw new InvalidOperationException("Multi-actor identity rendering requires a distinct identity pack for each actor.");
        if (selections.Select(selection => selection.CharacterLabel).Distinct(StringComparer.OrdinalIgnoreCase).Count() != selections.Count)
            throw new InvalidOperationException("Multi-actor identity rendering requires a distinct character label for each actor.");

        foreach (var selection in selections)
        {
            var region = selection.Region
                ?? throw new InvalidOperationException($"Identity actor '{selection.CharacterLabel}' requires an explicit normalized region.");
            if (!double.IsFinite(region.X) || !double.IsFinite(region.Y)
                || !double.IsFinite(region.Width) || !double.IsFinite(region.Height)
                || region.X < 0 || region.Y < 0 || region.Width <= 0 || region.Height <= 0
                || region.X + region.Width > 1 || region.Y + region.Height > 1)
            {
                throw new InvalidOperationException($"Identity actor '{selection.CharacterLabel}' has an invalid normalized region.");
            }
        }

        for (var leftIndex = 0; leftIndex < selections.Count - 1; leftIndex++)
        {
            var left = selections[leftIndex].Region!;
            for (var rightIndex = leftIndex + 1; rightIndex < selections.Count; rightIndex++)
            {
                var right = selections[rightIndex].Region!;
                var overlaps = left.X < right.X + right.Width
                    && right.X < left.X + left.Width
                    && left.Y < right.Y + right.Height
                    && right.Y < left.Y + left.Height;
                if (overlaps)
                {
                    throw new InvalidOperationException(
                        $"Identity actor regions for '{selections[leftIndex].CharacterLabel}' and '{selections[rightIndex].CharacterLabel}' overlap.");
                }
            }
        }
    }

    public async Task<SceneImageRecord> EnqueueEditAsync(SceneImageEditRequest request, CancellationToken cancellationToken = default)
    {
        var session = await LoadSessionAsync(request.SessionId, cancellationToken);
        var interaction = FindInteraction(session, request.InteractionId);
        if (string.IsNullOrWhiteSpace(request.SourceImageId))
            throw new InvalidOperationException("A source image id is required to edit a scene image.");
        if (string.IsNullOrWhiteSpace(request.EditSessionId)
            || string.IsNullOrWhiteSpace(request.CompilationAttemptId)
            || string.IsNullOrWhiteSpace(request.PromptRevisionId)
            || string.IsNullOrWhiteSpace(request.SourceImageSha256)
            || string.IsNullOrWhiteSpace(request.PromptSha256))
            throw new InvalidOperationException("An exact compiled edit session, attempt, prompt revision, source checksum, and prompt checksum are required.");
        if (string.IsNullOrWhiteSpace(request.EditorModelId))
            throw new InvalidOperationException("An exact enabled image editor model is required.");
        var resolvedEditorModel = await ResolveEditorModelByIdForDispatchAsync(request.EditorModelId, cancellationToken);

        var source = await _repository.GetImageAsync(request.SourceImageId, cancellationToken)
            ?? throw new InvalidOperationException($"Source scene image '{request.SourceImageId}' was not found.");
        if (source.Status != SceneImageStatus.Complete)
            throw new InvalidOperationException("Only completed scene images can be edited.");
        if (source.BytesPurgedUtc is not null)
            throw new InvalidOperationException("A purged scene image cannot be edited.");
        if (!string.Equals(source.SessionId, session.Id, StringComparison.OrdinalIgnoreCase)
            || !string.Equals(source.InteractionId, interaction.Id, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("The source scene image must belong to the selected session and interaction.");
        }
        if (string.IsNullOrWhiteSpace(source.FileRelativePath))
            throw new InvalidOperationException("The completed source scene image has no stored image path.");

        var editSession = await _editRepository.GetSessionAsync(request.EditSessionId, cancellationToken)
            ?? throw new InvalidOperationException($"Edit session '{request.EditSessionId}' was not found.");
        if (!string.Equals(editSession.SourceImageId, source.Id, StringComparison.Ordinal)
            || !string.Equals(editSession.SessionId, session.Id, StringComparison.OrdinalIgnoreCase)
            || !string.Equals(editSession.InteractionId, interaction.Id, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The edit session does not belong to the selected source image, session, and interaction.");
        var revision = await _editRepository.GetExecutableRevisionAsync(
            editSession.Id,
            request.CompilationAttemptId,
            request.PromptRevisionId,
            request.SourceImageSha256,
            request.PromptSha256,
            cancellationToken);
        var attempt = await _editRepository.GetAttemptAsync(request.CompilationAttemptId, cancellationToken)
            ?? throw new InvalidOperationException($"Compilation attempt '{request.CompilationAttemptId}' was not found.");
        var provenanceJson = JsonSerializer.Serialize(new
        {
            editSessionId = editSession.Id,
            compilationAttemptId = attempt.Id,
            attemptOrdinal = attempt.Ordinal,
            promptRevisionId = revision.Id,
            revisionOrdinal = revision.Ordinal,
            sourceImageSha256 = editSession.SourceImageSha256,
            promptSha256 = revision.PromptSha256,
            attempt.CompilerSchemaVersion,
            attempt.SystemPromptVersion,
            resolvedModelSnapshot = JsonSerializer.Deserialize<JsonElement>(attempt.ResolvedModelSnapshotJson)
        }, JsonOptions);

        // The edit form's bindings were intersected with the model selected WHEN THEY WERE BOUND, so a model chosen
        // afterwards can leave a binding this run cannot carry. Proving it here refuses the enqueue by name, before the
        // row and the job exist, instead of failing inside the job with nothing on the surface to act on.
        await RequireReferenceImagesAreCarryableAsync(
            resolvedEditorModel.RegisteredModelId, resolvedEditorModel.ModelIdentifier,
            request.ReferenceApplications, cancellationToken);
        var appliedReferenceBindingsJson = SerializeReferenceApplications(request.ReferenceApplications);

        var record = new SceneImageRecord
        {
            SessionId = session.Id,
            InteractionId = interaction.Id,
            PromptRecordId = source.PromptRecordId,
            PromptSnapshot = revision.Prompt,
            Status = SceneImageStatus.Pending,
            Operation = SceneImageOperation.Edit,
            RequestedModelId = request.EditorModelId.Trim(),
            SourceImageId = source.Id,
            EditSessionId = editSession.Id,
            EditCompilationAttemptId = attempt.Id,
            EditPromptRevisionId = revision.Id,
            EditIntentSnapshot = attempt.RawIntent,
            EditCompilerProvenanceJson = provenanceJson,
            ImageSize = source.ImageSize,
            Style = source.Style,
            SettingsJson = source.SettingsJson,
            BeatId = source.BeatId,
            Pov = source.Pov,
            ProductionGroupId = source.ProductionGroupId,
            CompiledMediaBriefId = source.CompiledMediaBriefId,
            CatalogueId = source.CatalogueId,
            BeatProductionPlanId = source.BeatProductionPlanId,
            BeatProductionPlanVersion = source.BeatProductionPlanVersion,
            MomentSetId = source.MomentSetId,
            MomentSetVersion = source.MomentSetVersion,
            MomentId = source.MomentId,
            MomentEnrichmentId = source.MomentEnrichmentId,
            MomentEnrichmentRevision = source.MomentEnrichmentRevision,
            TypedReferenceSnapshotJson = source.TypedReferenceSnapshotJson,
            AppliedReferenceBindingsJson = appliedReferenceBindingsJson
        };
        await _repository.InsertImageAsync(record, cancellationToken);
        return await DispatchEditAsync(
            record,
            new SceneImageEditingJobPayload
            {
                SessionId = session.Id,
                InteractionId = interaction.Id,
                ImageRecordId = record.Id,
                EditorModelId = request.EditorModelId.Trim(),
                SceneLorasJson = SceneLoraSelectionWire.Serialize(request.SceneLoras)
            },
            resolvedEditorModel.ImageProtocol,
            resolvedEditorModel,
            // A compiled edit takes the operator's rectangle when they drew one; null is the whole frame.
            region: request.Region,
            outpaint: request.Outpaint,
            cancellationToken);
    }

    /// <summary>
    /// Queues a PRESET edit pass on an existing scene image (B-133). The instruction is assembled here and recorded with
    /// the preset that produced it, so the stage's writer can re-derive and prove it. Nothing is compiled.
    /// </summary>
    public async Task<SceneImageRecord> EnqueuePresetEditAsync(
        SceneImagePresetEditRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (_presets is null)
        {
            throw new InvalidOperationException(
                "A preset edit requires the preset resolver, which is not registered in this host.");
        }

        if (string.IsNullOrWhiteSpace(request.PresetKey))
            throw new InvalidOperationException("A preset edit requires the preset it was assembled from.");
        if (string.IsNullOrWhiteSpace(request.EditorModelId))
            throw new InvalidOperationException("A preset edit requires the editor model chosen in the editor form.");

        var session = await LoadSessionAsync(request.SessionId, cancellationToken);
        var interaction = FindInteraction(session, request.InteractionId);
        var source = await _repository.GetImageAsync(request.SourceImageId, cancellationToken)
            ?? throw new InvalidOperationException($"Source scene image '{request.SourceImageId}' was not found.");
        if (source.Status != SceneImageStatus.Complete)
            throw new InvalidOperationException("Only completed scene images can be edited.");
        if (source.BytesPurgedUtc is not null)
            throw new InvalidOperationException("A purged scene image cannot be edited.");
        if (!string.Equals(source.SessionId, session.Id, StringComparison.OrdinalIgnoreCase)
            || !string.Equals(source.InteractionId, interaction.Id, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("The source scene image must belong to the selected session and interaction.");
        }
        if (string.IsNullOrWhiteSpace(source.FileRelativePath))
            throw new InvalidOperationException("The completed source scene image has no stored image path.");
        if (string.IsNullOrWhiteSpace(source.Sha256))
            throw new InvalidOperationException("The source scene image has no stored checksum.");

        var resolvedEditorModel = await ResolveEditorModelByIdForDispatchAsync(request.EditorModelId, cancellationToken);

        var characterId = string.IsNullOrWhiteSpace(request.CharacterId) ? null : request.CharacterId.Trim();
        var instruction = await _presets.ResolveInstructionAsync(
            request.PresetKey.Trim(), ImagePresetMode.Change, characterId, cancellationToken);

        var preset = new MediaEditPresetInstruction(
            request.PresetKey.Trim(),
            MediaEditPresetProvenance.InstructionSha256(instruction),
            characterId);
        MediaEditPresetProvenance.Validate(preset);

        var record = new SceneImageRecord
        {
            SessionId = session.Id,
            InteractionId = interaction.Id,
            PromptRecordId = source.PromptRecordId,
            PromptSnapshot = instruction,
            Status = SceneImageStatus.Pending,
            Operation = SceneImageOperation.Edit,
            RequestedModelId = request.EditorModelId.Trim(),
            SourceImageId = source.Id,
            EditCompilerProvenanceJson = JsonSerializer.Serialize(new
            {
                operation = MediaEditProvenance.EditValue,
                sourceImageSha256 = source.Sha256,
                presetInstruction = preset
            }, JsonOptions),
            ImageSize = source.ImageSize,
            Style = source.Style,
            SettingsJson = source.SettingsJson,
            BeatId = source.BeatId,
            Pov = source.Pov,
            ProductionGroupId = source.ProductionGroupId,
            CompiledMediaBriefId = source.CompiledMediaBriefId,
            ProductionStage = SceneImageProductionStage.Preset,
            Disposition = source.Disposition,
            CatalogueId = source.CatalogueId,
            BeatProductionPlanId = source.BeatProductionPlanId,
            BeatProductionPlanVersion = source.BeatProductionPlanVersion,
            MomentSetId = source.MomentSetId,
            MomentSetVersion = source.MomentSetVersion,
            MomentId = source.MomentId,
            MomentEnrichmentId = source.MomentEnrichmentId,
            MomentEnrichmentRevision = source.MomentEnrichmentRevision,
            TypedReferenceSnapshotJson = source.TypedReferenceSnapshotJson,
            // NOT the source's bindings: a preset pass applies an authored, hash-verified instruction to the source
            // IMAGE, which already holds the place and the identity the source was made from. Carrying them made the
            // pass re-resolve another render's references against ITS editor model, which for the edit models (all of
            // them declaring no reference strategy) refused the run outright — a relight could not run at all
            // (2026-10-13).
            AppliedReferenceBindingsJson = null
        };
        await _repository.InsertImageAsync(record, cancellationToken);
        return await DispatchEditAsync(
            record,
            new SceneImageEditingJobPayload
            {
                SessionId = session.Id,
                InteractionId = interaction.Id,
                ImageRecordId = record.Id,
                EditorModelId = request.EditorModelId.Trim()
            },
            resolvedEditorModel.ImageProtocol,
            resolvedEditorModel,
            // A preset edit is confined to the operator's rectangle when they drew one: a relight of one part of
            // the frame is the same instruction as a relight of the whole frame, plus the rectangle.
            region: request.Region,
            outpaint: null,
            cancellationToken);
    }

    /// <summary>
    /// Queues a multi-angle CAMERA edit pass on an existing scene image: orbit the source subject to a picked
    /// azimuth/elevation/distance. The instruction is assembled deterministically from the editor LoRA's
    /// <c>&lt;sks&gt;</c> grammar and recorded with the pose that produced it, so the stage's writer can re-derive and
    /// prove it. Nothing is compiled.
    /// </summary>
    public async Task<SceneImageRecord> EnqueueMultiAngleEditAsync(
        SceneImageMultiAngleEditRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.EditorModelId))
            throw new InvalidOperationException("A multi-angle edit requires the editor model chosen in the editor form.");

        var session = await LoadSessionAsync(request.SessionId, cancellationToken);
        var interaction = FindInteraction(session, request.InteractionId);
        var source = await _repository.GetImageAsync(request.SourceImageId, cancellationToken)
            ?? throw new InvalidOperationException($"Source scene image '{request.SourceImageId}' was not found.");
        if (source.Status != SceneImageStatus.Complete)
            throw new InvalidOperationException("Only completed scene images can be edited.");
        if (source.BytesPurgedUtc is not null)
            throw new InvalidOperationException("A purged scene image cannot be edited.");
        if (!string.Equals(source.SessionId, session.Id, StringComparison.OrdinalIgnoreCase)
            || !string.Equals(source.InteractionId, interaction.Id, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("The source scene image must belong to the selected session and interaction.");
        }
        if (string.IsNullOrWhiteSpace(source.FileRelativePath))
            throw new InvalidOperationException("The completed source scene image has no stored image path.");
        if (string.IsNullOrWhiteSpace(source.Sha256))
            throw new InvalidOperationException("The source scene image has no stored checksum.");

        var resolvedEditorModel = await ResolveEditorModelByIdForDispatchAsync(request.EditorModelId, cancellationToken);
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

        var record = new SceneImageRecord
        {
            SessionId = session.Id,
            InteractionId = interaction.Id,
            PromptRecordId = source.PromptRecordId,
            PromptSnapshot = instruction,
            Status = SceneImageStatus.Pending,
            Operation = SceneImageOperation.Edit,
            RequestedModelId = request.EditorModelId.Trim(),
            SourceImageId = source.Id,
            EditCompilerProvenanceJson = JsonSerializer.Serialize(new
            {
                operation = MediaEditProvenance.EditValue,
                sourceImageSha256 = source.Sha256,
                multiAngleInstruction = pose
            }, JsonOptions),
            ImageSize = source.ImageSize,
            Style = source.Style,
            SettingsJson = source.SettingsJson,
            BeatId = source.BeatId,
            Pov = source.Pov,
            ProductionGroupId = source.ProductionGroupId,
            CompiledMediaBriefId = source.CompiledMediaBriefId,
            ProductionStage = SceneImageProductionStage.MultiAngle,
            Disposition = source.Disposition,
            CatalogueId = source.CatalogueId,
            BeatProductionPlanId = source.BeatProductionPlanId,
            BeatProductionPlanVersion = source.BeatProductionPlanVersion,
            MomentSetId = source.MomentSetId,
            MomentSetVersion = source.MomentSetVersion,
            MomentId = source.MomentId,
            MomentEnrichmentId = source.MomentEnrichmentId,
            MomentEnrichmentRevision = source.MomentEnrichmentRevision,
            TypedReferenceSnapshotJson = source.TypedReferenceSnapshotJson,
            // NOT the source's bindings, for the same reason the preset pass above does not carry them: a camera pass
            // rotates the source IMAGE, and the source already contains the place and the identity it was rendered
            // with. Inheriting them made the pass re-resolve the COMPOSITION's Location reference against the
            // multi-angle editor model — which declares no reference strategy — so every camera angle on an image that
            // had been rendered with a location reference failed before it could render (reported live 2026-10-13).
            AppliedReferenceBindingsJson = null
        };
        await _repository.InsertImageAsync(record, cancellationToken);
        return await DispatchEditAsync(
            record,
            new SceneImageEditingJobPayload
            {
                SessionId = session.Id,
                InteractionId = interaction.Id,
                ImageRecordId = record.Id,
                EditorModelId = request.EditorModelId.Trim()
            },
            resolvedEditorModel.ImageProtocol,
            resolvedEditorModel,
            region: request.Region,
            outpaint: null,
            cancellationToken);
    }

    /// <summary>
    /// Resolves the completed source image an operation derives from and proves it belongs to the selected
    /// session and interaction. Every scene-image operation must satisfy exactly these conditions, so they
    /// are checked here once and only the operation's own name varies in the diagnostics.
    /// </summary>
    private async Task<(SceneImageRecord Source, string SessionId, string InteractionId)> RequireCompletedSourceAsync(
        string sessionId,
        string interactionId,
        string sourceImageId,
        string verb,
        string verbPast,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(sourceImageId))
        {
            throw new InvalidOperationException($"A source image id is required to {verb} a scene image.");
        }

        var session = await LoadSessionAsync(sessionId, cancellationToken);
        var interaction = FindInteraction(session, interactionId);
        var source = await _repository.GetImageAsync(sourceImageId, cancellationToken)
            ?? throw new InvalidOperationException($"Source scene image '{sourceImageId}' was not found.");
        if (source.Status != SceneImageStatus.Complete)
        {
            throw new InvalidOperationException($"Only completed scene images can be {verbPast}.");
        }

        if (source.BytesPurgedUtc is not null)
        {
            throw new InvalidOperationException($"A purged scene image cannot be {verbPast}.");
        }

        if (!string.Equals(source.SessionId, session.Id, StringComparison.OrdinalIgnoreCase)
            || !string.Equals(source.InteractionId, interaction.Id, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("The source scene image must belong to the selected session and interaction.");
        }

        if (string.IsNullOrWhiteSpace(source.FileRelativePath))
        {
            throw new InvalidOperationException("The completed source scene image has no stored image path.");
        }

        if (string.IsNullOrWhiteSpace(source.Sha256))
        {
            throw new InvalidOperationException("The source scene image has no stored checksum.");
        }

        return (source, session.Id, interaction.Id);
    }

    public async Task<SceneImageRecord> EnqueueCropAsync(
        SceneImageCropRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Crop is null)
            throw new InvalidOperationException("A scene image crop requires its crop parameters.");
        request.Crop.Validate();

        var (source, sessionId, interactionId) = await RequireCompletedSourceAsync(
            request.SessionId, request.InteractionId, request.SourceImageId,
            verb: "crop", verbPast: "cropped", cancellationToken);

        // The crop inherits everything descriptive about where its source came from, so it stays in the
        // same lineage, stage and production group. It does NOT inherit reference bindings: the crop
        // applied no references, and claiming otherwise would be untrue.
        var record = new SceneImageRecord
        {
            SessionId = sessionId,
            InteractionId = interactionId,
            PromptRecordId = source.PromptRecordId,
            PromptSnapshot = source.PromptSnapshot,
            Status = SceneImageStatus.Pending,
            Operation = SceneImageOperation.Crop,
            ProductionStage = source.ProductionStage,
            SourceImageId = source.Id,
            EditIntentSnapshot = JsonSerializer.Serialize(new
            {
                operation = "crop",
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
            }, JsonOptions),
            ImageSize = source.ImageSize,
            Style = source.Style,
            SettingsJson = source.SettingsJson,
            BeatId = source.BeatId,
            Pov = source.Pov,
            ProductionGroupId = source.ProductionGroupId,
            CompiledMediaBriefId = source.CompiledMediaBriefId,
            CatalogueId = source.CatalogueId,
            BeatProductionPlanId = source.BeatProductionPlanId,
            BeatProductionPlanVersion = source.BeatProductionPlanVersion,
            MomentSetId = source.MomentSetId,
            MomentSetVersion = source.MomentSetVersion,
            MomentId = source.MomentId,
            MomentEnrichmentId = source.MomentEnrichmentId,
            MomentEnrichmentRevision = source.MomentEnrichmentRevision,
            TypedReferenceSnapshotJson = source.TypedReferenceSnapshotJson
        };
        await _repository.InsertImageAsync(record, cancellationToken);

        var mediaEdits = _mediaEdits
            ?? throw new InvalidOperationException("Scene image crop dispatch requires the shared image editing pipeline.");
        await mediaEdits.EnqueueOperationRunAsync(
            new MediaEditOperationRunRequest(
                MediaEditSubjectKind.SceneImage,
                record.Id,
                MediaEditOperation.ForCrop(request.Crop),
                MaxAttempts: 1,
                ScopeId: sessionId),
            cancellationToken);
        return record;
    }

    /// <summary>
    /// Queues an enhance of a completed scene image. Like a crop it is an operation, so it inherits its
    /// source's lineage and stage while recording the upscaler and target edge it was actually run with.
    /// </summary>
    public async Task<SceneImageRecord> EnqueueEnhanceAsync(
        SceneImageEnhanceRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Enhance is null)
            throw new InvalidOperationException("A scene image enhance requires its enhance parameters.");
        request.Enhance.Validate();

        var (source, sessionId, interactionId) = await RequireCompletedSourceAsync(
            request.SessionId, request.InteractionId, request.SourceImageId,
            verb: "enhance", verbPast: "enhanced", cancellationToken);

        var record = new SceneImageRecord
        {
            SessionId = sessionId,
            InteractionId = interactionId,
            PromptRecordId = source.PromptRecordId,
            PromptSnapshot = source.PromptSnapshot,
            Status = SceneImageStatus.Pending,
            Operation = SceneImageOperation.Enhance,
            ProductionStage = source.ProductionStage,
            SourceImageId = source.Id,
            EditIntentSnapshot = JsonSerializer.Serialize(new
            {
                operation = "enhance",
                upscalerModelName = request.Enhance.UpscalerModelName,
                targetLongEdge = request.Enhance.TargetLongEdge,
                sourceImageSha256 = source.Sha256
            }, JsonOptions),
            ImageSize = source.ImageSize,
            Style = source.Style,
            SettingsJson = source.SettingsJson,
            BeatId = source.BeatId,
            Pov = source.Pov,
            ProductionGroupId = source.ProductionGroupId,
            CompiledMediaBriefId = source.CompiledMediaBriefId,
            CatalogueId = source.CatalogueId,
            BeatProductionPlanId = source.BeatProductionPlanId,
            BeatProductionPlanVersion = source.BeatProductionPlanVersion,
            MomentSetId = source.MomentSetId,
            MomentSetVersion = source.MomentSetVersion,
            MomentId = source.MomentId,
            MomentEnrichmentId = source.MomentEnrichmentId,
            MomentEnrichmentRevision = source.MomentEnrichmentRevision,
            TypedReferenceSnapshotJson = source.TypedReferenceSnapshotJson
        };
        await _repository.InsertImageAsync(record, cancellationToken);

        var mediaEdits = _mediaEdits
            ?? throw new InvalidOperationException("Scene image enhance dispatch requires the shared image editing pipeline.");
        await mediaEdits.EnqueueOperationRunAsync(
            new MediaEditOperationRunRequest(
                MediaEditSubjectKind.SceneImage,
                record.Id,
                MediaEditOperation.ForEnhance(request.Enhance),
                MaxAttempts: 1,
                ScopeId: sessionId),
            cancellationToken);
        return record;
    }

    public Task<SceneImagePromptRecord?> GetPromptAsync(string sessionId, string promptId, CancellationToken cancellationToken = default)
        => _repository.GetPromptAsync(promptId, cancellationToken);
    public Task<SceneImagePromptRecord?> GetLatestPromptAsync(string sessionId, string interactionId, CancellationToken cancellationToken = default)
        => _repository.GetLatestPromptAsync(sessionId, interactionId, cancellationToken);

    public Task<SceneImagePromptRecord?> GetLatestCompletedPromptAsync(
        string sessionId,
        string interactionId,
        string beatAnalysisId,
        string beatId,
        string pov,
        CancellationToken cancellationToken = default)
        => _repository.GetLatestCompletedPromptAsync(
            sessionId, interactionId, beatAnalysisId, beatId, pov, cancellationToken);

    public Task<SceneImagePromptRecord?> GetLatestCompletedProductionPromptAsync(
        string sessionId,
        string interactionId,
        string productionGroupId,
        string compiledMediaBriefId,
        SceneImagePromptStyle? promptStyle = null,
        CancellationToken cancellationToken = default)
        => _repository.GetLatestCompletedProductionPromptAsync(
            sessionId, interactionId, productionGroupId, compiledMediaBriefId, promptStyle, cancellationToken);

    public async Task UpdatePromptOutputAsync(string sessionId, string promptId, string outputPrompt, CancellationToken cancellationToken = default)
    {
        await _repository.UpdatePromptOutputAsync(promptId, outputPrompt, cancellationToken);

        _logger.LogInformation(
            "Updated scene image prompt output: SessionId={SessionId}, PromptRecordId={PromptRecordId}",
            sessionId,
            promptId);
    }

    public Task<IReadOnlyList<SceneImageRecord>> ListImagesByInteractionAsync(string sessionId, string interactionId, CancellationToken cancellationToken = default)
        => _repository.ListImagesByInteractionAsync(sessionId, interactionId, cancellationToken);

    public Task<IReadOnlyList<SceneImageRecord>> ListImagesBySessionAsync(string sessionId, CancellationToken cancellationToken = default)
        => _repository.ListImagesBySessionAsync(sessionId, cancellationToken);

    public async Task<IReadOnlyList<SceneImageRecord>> ListImagesByProductionGroupAsync(
        string productionGroupId, CancellationToken cancellationToken = default)
    {
        // Read through the group, not the raw id: the deck must show every take of this composition, and a take made
        // under an earlier enrichment of the same moment and POV is still a take of it.
        var groupRepository = _productionGroupRepository
            ?? throw new InvalidOperationException("Listing production attempts requires the production group repository.");
        var group = await groupRepository.GetAsync(productionGroupId.Trim(), cancellationToken)
            ?? throw new InvalidOperationException($"Production group '{productionGroupId}' was not found.");
        return await _repository.ListImagesByProductionGroupAsync(group, cancellationToken);
    }

    public Task<bool> TryCancelImageAsync(
        string sessionId,
        string imageId,
        DateTime cancelledUtc,
        CancellationToken cancellationToken = default)
        => _repository.TryCancelImageAsync(imageId, sessionId, cancelledUtc, cancellationToken);

    public async Task SetDispositionAsync(
        string imageId,
        string productionGroupId,
        SceneImageAttemptDisposition expectedDisposition,
        SceneImageAttemptDisposition nextDisposition,
        CancellationToken cancellationToken = default)
    {
        if (!IsAllowedDispositionTransition(expectedDisposition, nextDisposition))
            throw new InvalidOperationException($"Scene image disposition transition from {expectedDisposition} to {nextDisposition} is not allowed.");
        var groupRepository = _productionGroupRepository
            ?? throw new InvalidOperationException("Setting a disposition requires the production group repository.");
        var group = await groupRepository.GetAsync(productionGroupId.Trim(), cancellationToken)
            ?? throw new InvalidOperationException($"Production group '{productionGroupId}' was not found.");
        var updated = await _repository.TrySetDispositionAsync(
            group, imageId, expectedDisposition, nextDisposition, DateTime.UtcNow, cancellationToken);
        if (!updated)
            throw new InvalidOperationException("Scene image disposition changed concurrently or the image does not belong to the production group.");
    }

    private static bool IsAllowedDispositionTransition(
        SceneImageAttemptDisposition expectedDisposition,
        SceneImageAttemptDisposition nextDisposition)
        => (expectedDisposition, nextDisposition) switch
        {
            (SceneImageAttemptDisposition.Active, SceneImageAttemptDisposition.Shortlisted) => true,
            (SceneImageAttemptDisposition.Shortlisted, SceneImageAttemptDisposition.Active) => true,
            (SceneImageAttemptDisposition.Active, SceneImageAttemptDisposition.Rejected) => true,
            (SceneImageAttemptDisposition.Shortlisted, SceneImageAttemptDisposition.Rejected) => true,
            (SceneImageAttemptDisposition.Rejected, SceneImageAttemptDisposition.Archived) => true,
            _ => false
        };

    private async Task<ResolvedImageModel> ResolveRenderModelForDispatchAsync(
        SceneImageRecord record,
        CancellationToken cancellationToken)
    {
        var resolver = _modelResolutionService
            ?? throw new InvalidOperationException("Image render dispatch requires the model resolution service.");
        return string.IsNullOrWhiteSpace(record.RequestedModelId)
            ? await resolver.ResolveImageModelAsync(null, cancellationToken)
            : await resolver.ResolveImageModelByIdAsync(record.RequestedModelId, cancellationToken);
    }

    private async Task<SceneImageRecord> DispatchRenderAsync(
        SceneImageRecord record,
        SceneImageRenderingJobPayload payload,
        ImageProtocol protocol,
        CancellationToken cancellationToken)
    {
        await EnqueueDurableAsync(
            BackgroundJobTypes.SceneImageRendering,
            DurableJobLane.ImageRender,
            payload,
            record.Id,
            protocol,
            null,
            cancellationToken);
        return record;
    }

    private async Task<ResolvedImageEditorModel> ResolveEditorModelForDispatchAsync(CancellationToken cancellationToken)
    {
        var resolver = _imageEditorModelResolver
            ?? throw new InvalidOperationException("Image edit dispatch requires the image editor model resolver.");
        return await resolver.ResolveAsync(cancellationToken);
    }

    private async Task<ResolvedImageEditorModel> ResolveEditorModelByIdForDispatchAsync(
        string modelId,
        CancellationToken cancellationToken)
    {
        var resolver = _imageEditorModelResolver
            ?? throw new InvalidOperationException("Image edit dispatch requires the image editor model resolver.");
        return await resolver.ResolveByIdAsync(modelId.Trim(), cancellationToken);
    }

    /// <summary>
    /// The checkpoint a face-only identity pass runs on. With the catalogue wired, the operator's explicit choice wins,
    /// and an absent one defaults to the checkpoint that rendered the source attempt. Without it, the pre-existing
    /// behaviour is unchanged (the configured editor default), so every host that does not compose the catalogue — the
    /// focused job tests among them — keeps resolving exactly what it did before.
    /// </summary>
    private async Task<ResolvedImageEditorModel> ResolveIdentityEditorModelAsync(
        string? requestedModelId,
        string? sourceModelId,
        CancellationToken cancellationToken)
    {
        if (_identityEditModelCatalog is null)
        {
            return string.IsNullOrWhiteSpace(requestedModelId)
                ? await ResolveEditorModelForDispatchAsync(cancellationToken)
                : await ResolveEditorModelByIdForDispatchAsync(requestedModelId, cancellationToken);
        }

        return await _identityEditModelCatalog.ResolveAsync(requestedModelId, sourceModelId, cancellationToken);
    }

    /// <summary>
    /// Queues an edit run through the shared pipeline. <paramref name="region"/> is the rectangle the edit is confined
    /// to, or null for the whole-frame passes (finish, identity, editor identity) and every earlier edit. It is a
    /// required argument with no default so that each pass states which of the two it is at its own call site.
    /// </summary>
    private async Task<SceneImageRecord> DispatchEditAsync(
        SceneImageRecord record,
        SceneImageEditingJobPayload payload,
        ImageProtocol protocol,
        ResolvedImageEditorModel? editorModel,
        MediaEditRegionOperation? region,
        MediaEditOutpaintOperation? outpaint,
        CancellationToken cancellationToken)
    {
        var mediaEdits = _mediaEdits
            ?? throw new InvalidOperationException("Scene image edit dispatch requires the shared image editing pipeline.");
        var editorModelId = editorModel?.RegisteredModelId;
        if (string.IsNullOrWhiteSpace(editorModelId))
            throw new InvalidOperationException("Scene image edit dispatch requires an explicitly chosen image editor model.");

        // Whether this runs now or waits for a user start is decided by the shared pipeline, from the
        // chosen model: a local endpoint is always running, a serverless one stages until it is warm.
        // Both studios queue through this one call, so neither can drift from the other.
        // The region rides on the run rather than in the payload: it does not change which job was asked for,
        // only what the sampler is allowed to touch, and the pipeline validates it against the chosen model
        // before any render is paid for.
        await mediaEdits.EnqueueRunAsync(
            new MediaEditRunRequest(
                MediaEditSubjectKind.SceneImage,
                record.Id,
                editorModelId,
                MaxAttempts: 1,
                ScopeId: payload.SessionId,
                Region: region,
                Outpaint: outpaint,
                SceneLorasJson: payload.SceneLorasJson),
            cancellationToken);
        return record;
    }

    private async Task EnqueueDurableAsync<TPayload>(
        string jobType,
        DurableJobLane lane,
        TPayload payload,
        string imageRecordId,
        ImageProtocol protocol,
        DurableBackgroundJobStatus? requestedStatus,
        CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(protocol))
            throw new InvalidOperationException($"Unsupported image protocol '{protocol}' for production queue admission.");
        var queue = _durableJobQueue
            ?? throw new InvalidOperationException("Studio image dispatch requires the persisted production queue.");
        var now = DateTime.UtcNow;
        var status = requestedStatus ?? (protocol == ImageProtocol.ComfyUiServerless
            ? DurableBackgroundJobStatus.Staged
            : DurableBackgroundJobStatus.Queued);
        var queued = await queue.TryEnqueueAsync(new DurableBackgroundJob
        {
            Id = Guid.NewGuid().ToString("N"),
            JobType = jobType,
            Lane = lane,
            PayloadJson = JsonSerializer.Serialize(payload),
            DedupeKey = $"{jobType}:{imageRecordId}",
            Status = status,
            MaxAttempts = 1,
            CreatedUtc = now,
            UpdatedUtc = now
        }, cancellationToken);
        _logger.LogInformation(
            "Admitted Studio image work to the persisted production queue: ImageRecordId={ImageRecordId}, JobType={JobType}, Protocol={Protocol}, Status={Status}, Enqueued={Enqueued}",
            imageRecordId, jobType, protocol, status, queued);
    }

    public Task<Dictionary<string, int>> CountImagesByInteractionAsync(string sessionId, CancellationToken cancellationToken = default)
        => _repository.CountImagesByInteractionAsync(sessionId, cancellationToken);

    public async Task DeleteImageAsync(string sessionId, string imageId, CancellationToken cancellationToken = default)
    {
        var image = await _repository.GetImageAsync(imageId, cancellationToken);
        if (image is null)
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(image.FileRelativePath))
        {
            await _storage.DeleteAsync(image.FileRelativePath, cancellationToken);
        }

        await _repository.DeleteImageAsync(imageId, cancellationToken);

        _logger.LogInformation(
            "Deleted scene image: SessionId={SessionId}, ImageId={ImageId}",
            sessionId,
            imageId);
    }

    public Task<SceneImageRecord?> GetImageAsync(string imageId, CancellationToken cancellationToken = default)
        => _repository.GetImageAsync(imageId, cancellationToken);

    public async Task<SceneImageRecord> SetDisplayNameAsync(
        string sessionId, string imageId, string? displayName, CancellationToken cancellationToken = default)
    {
        var image = await _repository.GetImageAsync(imageId, cancellationToken)
            ?? throw new InvalidOperationException($"Scene image '{imageId}' was not found, so it could not be named.");

        // The session is checked from the ROW, not trusted from the caller: a name is written by id, and an id from
        // another session's page would otherwise silently rename an image the operator cannot see.
        if (!string.Equals(image.SessionId, sessionId?.Trim(), StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Scene image '{imageId}' does not belong to session '{sessionId}', so it cannot be named here.");
        }

        var named = await _repository.SetDisplayNameAsync(
            imageId, displayName, DateTime.UtcNow, cancellationToken);
        _logger.LogInformation(
            "Named scene image: SessionId={SessionId}, ImageId={ImageId}, Named={Named}",
            sessionId,
            imageId,
            !string.IsNullOrWhiteSpace(named.DisplayName));
        return named;
    }

    public async Task<IReadOnlyList<SceneImageRecord>> ListSearchableImagesAsync(
        SceneImageSearchScope scope, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        if (string.IsNullOrWhiteSpace(scope.SessionId))
        {
            throw new InvalidOperationException("A search for the app's own images needs the session it is confined to.");
        }

        var images = await _repository.ListImagesBySessionAsync(scope.SessionId.Trim(), cancellationToken);
        return images.Where(image => IsSearchableAppImage(image, scope)).ToList();
    }

    /// <summary>
    /// Whether one rendered image may stand as a reference in this scope. Three facts, all of them things the reference
    /// resolver re-reads before it conditions on the image: the render finished, the bytes are still there (a rejected
    /// attempt's bytes can be purged), and a checksum was recorded — that checksum is what proves the bytes do not
    /// change under the binding.
    /// </summary>
    private static bool IsSearchableAppImage(SceneImageRecord image, SceneImageSearchScope scope)
    {
        if (image.Status != SceneImageStatus.Complete
            || string.IsNullOrWhiteSpace(image.FileRelativePath)
            || string.IsNullOrWhiteSpace(image.Sha256))
        {
            return false;
        }

        return scope.Level switch
        {
            SceneImageSearchScopeLevel.Moment => string.Equals(
                image.MomentId,
                RequireScopeId(scope.MomentId, "moment", nameof(SceneImageSearchScope.MomentId)),
                StringComparison.Ordinal),
            SceneImageSearchScopeLevel.Beat => string.Equals(
                image.BeatId,
                RequireScopeId(scope.BeatId, "beat", nameof(SceneImageSearchScope.BeatId)),
                StringComparison.Ordinal),
            SceneImageSearchScopeLevel.Session => true,
            _ => throw new InvalidOperationException(
                $"Search scope level '{scope.Level}' has no filter. Add one deliberately: a level that silently "
                + "returned everything would answer a different question than the operator asked.")
        };
    }

    private static string RequireScopeId(string? value, string label, string member)
        => string.IsNullOrWhiteSpace(value)
            ? throw new InvalidOperationException(
                $"A {label}-scoped image search needs the {label} id, so '{member}' must be supplied. Widening the "
                + "search to the whole session instead would answer a different question.")
            : value.Trim();

    private async Task<RolePlaySession> LoadSessionAsync(string sessionId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            throw new InvalidOperationException("Session id is required for scene image generation.");
        }

        var session = await _sessionService.LoadRolePlaySessionAsync(sessionId, cancellationToken)
            ?? throw new InvalidOperationException($"Role-play session '{sessionId}' was not found for scene image generation.");

        return session;
    }

    private async Task<(SceneImageProductionGroup Group, CompiledMediaBrief Brief)> ValidateCanonicalProductionAsync(
        string productionGroupId,
        string compiledMediaBriefId,
        string sessionId,
        string interactionId,
        string? pov,
        CancellationToken cancellationToken)
    {
        var groupRepository = _productionGroupRepository
            ?? throw new InvalidOperationException("Production rendering requires the production group repository.");
        var enrichmentRepository = _momentEnrichmentRepository
            ?? throw new InvalidOperationException("Production rendering requires the Moment Enrichment repository.");
        var briefRepository = _compiledMediaBriefRepository
            ?? throw new InvalidOperationException("Canonical production requires the compiled media brief repository.");
        var group = await groupRepository.GetAsync(productionGroupId, cancellationToken)
            ?? throw new InvalidOperationException($"Production group '{productionGroupId}' was not found.");
        if (group.Status == SceneImageProductionGroupStatus.Archived)
            throw new InvalidOperationException($"Production group '{group.Id}' is archived.");
        if (!string.Equals(group.SessionId, sessionId, StringComparison.Ordinal)
            || !string.Equals(group.InteractionId, interactionId, StringComparison.Ordinal))
            throw new InvalidOperationException("Production group session and interaction must exactly match the request.");
        if (!string.Equals(group.Pov, pov, StringComparison.Ordinal))
            throw new InvalidOperationException("Production group POV must exactly match the request POV.");

        var current = await enrichmentRepository.GetCurrentAsync(group.MomentSetId, group.MomentId, cancellationToken);
        if (current is null || current.Status != SceneBeatCatalogueStatus.Complete
            || !string.Equals(current.Id, group.MomentEnrichmentId, StringComparison.Ordinal)
            || current.Revision != group.MomentEnrichmentRevision)
            throw new InvalidOperationException("Production group Moment Enrichment is not the exact current completed revision.");
        EnsureGroupLineage(group, current);
        var brief = await briefRepository.GetAsync(compiledMediaBriefId, cancellationToken)
            ?? throw new InvalidOperationException($"Compiled media brief '{compiledMediaBriefId}' was not found.");
        if (brief.MediaKind != MediaProductionKind.StillImage
            || brief.Status != MediaCompilerStatus.Complete)
            throw new InvalidOperationException("Production Composition requires a complete compiled Still brief.");
        EnsureBriefMatchesGroup(brief, group);
        return (group, brief);
    }

    private static void EnsureBriefMatchesGroup(CompiledMediaBrief brief, SceneImageProductionGroup group)
    {
        var lineage = brief.Lineage;
        if (!string.Equals(lineage.CatalogueId, group.CatalogueId, StringComparison.Ordinal)
            || !string.Equals(lineage.BeatId, group.BeatId, StringComparison.Ordinal)
            || !string.Equals(lineage.BeatProductionPlanId, group.BeatProductionPlanId, StringComparison.Ordinal)
            || lineage.BeatProductionPlanVersion != group.BeatProductionPlanVersion
            || !string.Equals(lineage.MomentSetId, group.MomentSetId, StringComparison.Ordinal)
            || lineage.MomentSetVersion != group.MomentSetVersion
            || !string.Equals(lineage.MomentId, group.MomentId, StringComparison.Ordinal)
            || !string.Equals(lineage.MomentEnrichmentId, group.MomentEnrichmentId, StringComparison.Ordinal)
            || lineage.MomentEnrichmentRevision != group.MomentEnrichmentRevision)
            throw new InvalidOperationException("Compiled Still brief lineage does not exactly match the production group.");
    }

    private static string ExtractTypedReferences(CompiledMediaBrief brief)
    {
        try
        {
            using var document = JsonDocument.Parse(brief.SemanticInputSnapshotJson);
            if (!document.RootElement.TryGetProperty("typedReferences", out var references)
                || references.ValueKind != JsonValueKind.Array)
                throw new InvalidOperationException("The compiled Still brief semantic snapshot has no typed-reference array.");
            return references.GetRawText();
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException("The compiled Still brief semantic snapshot is invalid JSON.", exception);
        }
    }

    private static void EnsureGroupLineage(SceneImageProductionGroup group, SceneMomentEnrichment enrichment)
    {
        if (!string.Equals(group.CatalogueId, enrichment.CatalogueId, StringComparison.Ordinal)
            || !string.Equals(group.BeatId, enrichment.BeatId, StringComparison.Ordinal)
            || !string.Equals(group.BeatProductionPlanId, enrichment.BeatProductionPlanId, StringComparison.Ordinal)
            || group.BeatProductionPlanVersion != enrichment.BeatProductionPlanVersion
            || !string.Equals(group.MomentSetId, enrichment.MomentSetId, StringComparison.Ordinal)
            || group.MomentSetVersion != enrichment.MomentSetVersion
            || !string.Equals(group.MomentId, enrichment.MomentId, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Production group lineage does not exactly match the current Moment Enrichment.");
        }
    }

    private static void ValidateJsonArray(string json, string fieldName)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Array)
                throw new InvalidOperationException($"The {fieldName} must be a JSON array.");
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException($"The {fieldName} must be valid JSON.", exception);
        }
    }

    private static void Require(string value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new InvalidOperationException($"{fieldName} is required.");
    }

    private static RolePlayInteraction FindInteraction(RolePlaySession session, string interactionId)
    {
        if (string.IsNullOrWhiteSpace(interactionId))
        {
            throw new InvalidOperationException("Interaction id is required for scene image generation.");
        }

        return session.Interactions.FirstOrDefault(x => string.Equals(x.Id, interactionId, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"Interaction '{interactionId}' was not found in role-play session '{session.Id}'.");
    }
}
