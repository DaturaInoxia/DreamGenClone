using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.ModelManager;
using DreamGenClone.Application.Processing;
using DreamGenClone.Application.RolePlay;
using DreamGenClone.Domain.Processing;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Application.BackgroundJobs;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace DreamGenClone.Web.Application.RolePlay;

public sealed class ReferenceBootstrapService : IReferenceBootstrapService
{
    /// <summary>
    /// The canvas every identity-pack candidate is generated at: the FACE-reference default from the one owner of these
    /// sizes (<see cref="DreamGenClone.Domain.RolePlay.ImageSizeDefaults"/>). Square and tight, because a face crop
    /// gains nothing from vertical pixels and the encoder rescales a reference to its budget preserving aspect.
    /// </summary>
    private const string CandidateImageSize = DreamGenClone.Domain.RolePlay.ImageSizeDefaults.FaceReference;

    private readonly IReferenceBootstrapRepository _batches;
    private readonly IProducedImageRepository _producedImages;
    private readonly ISceneAssetService _sceneAssets;
    private readonly ISceneAssetStorageService _sceneAssetStorage;
    private readonly ICharacterImageIdentityService _identityService;
    private readonly ICharacterWardrobeLinkRepository? _wardrobeLinks;
    private readonly IDurableBackgroundJobQueue? _backgroundJobQueue;
    private readonly ISceneBeatAnalyzerResolver? _durableSettingsResolver;
    private readonly TimeProvider? _timeProvider;
    private readonly ILogger<ReferenceBootstrapService> _logger;

    public ReferenceBootstrapService(
        IReferenceBootstrapRepository batches,
        IProducedImageRepository producedImages,
        ISceneAssetService sceneAssets,
        IModelResolutionService modelResolution,
        ILogger<ReferenceBootstrapService> logger,
        ISceneAssetStorageService sceneAssetStorage,
        ICharacterImageIdentityService identityService,
        ICharacterWardrobeLinkRepository? wardrobeLinks = null,
        IDurableBackgroundJobQueue? backgroundJobQueue = null,
        ISceneBeatAnalyzerResolver? durableSettingsResolver = null,
        TimeProvider? timeProvider = null)
    {
        _batches = batches;
        _producedImages = producedImages;
        _sceneAssets = sceneAssets;
        _sceneAssetStorage = sceneAssetStorage;
        _identityService = identityService;
        _wardrobeLinks = wardrobeLinks;
        _ = modelResolution;
        _backgroundJobQueue = backgroundJobQueue;
        _durableSettingsResolver = durableSettingsResolver;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<ReferenceBootstrapBatch> CreateBatchAsync(
        ReferenceBootstrapBatch batch,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(batch);
        await _batches.UpsertBatchAsync(batch, cancellationToken);
        return batch;
    }

    public async Task<IReadOnlyList<SceneAsset>> GenerateCandidatesAsync(
        string batchId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(batchId))
            throw new InvalidOperationException("A reference bootstrap batch id is required.");

        var batch = await _batches.GetBatchAsync(batchId, cancellationToken)
            ?? throw new InvalidOperationException($"Reference bootstrap batch '{batchId}' was not found.");
        if (string.IsNullOrWhiteSpace(batch.Description))
            throw new InvalidOperationException($"Reference bootstrap batch '{batch.Id}' has no description.");
        if (batch.TargetAssetType is null || !Enum.IsDefined(batch.TargetAssetType.Value))
            throw new InvalidOperationException($"Reference bootstrap batch '{batch.Id}' has no target asset type.");
        if (batch.RequestedCandidateCount <= 0)
            throw new InvalidOperationException($"Reference bootstrap batch '{batch.Id}' has no requested candidate count.");
        if (_backgroundJobQueue is null || _durableSettingsResolver is null || _timeProvider is null)
            throw new InvalidOperationException("Reference bootstrap generation requires durable job queue configuration.");

        var targetRef = batch.CharacterProfileId;
        if (string.IsNullOrWhiteSpace(targetRef))
            throw new InvalidOperationException($"Reference bootstrap batch '{batch.Id}' has no target reference.");
        var referenceKind = MapReferenceKind(batch.TargetAssetType.Value);
        var backgroundJobQueue = _backgroundJobQueue
            ?? throw new InvalidOperationException("Reference bootstrap generation requires a durable job queue.");
        var durableSettingsResolver = _durableSettingsResolver
            ?? throw new InvalidOperationException("Reference bootstrap generation requires durable retry settings.");
        var timeProvider = _timeProvider
            ?? throw new InvalidOperationException("Reference bootstrap generation requires a time provider.");
        var settings = await durableSettingsResolver.ResolveAsync(cancellationToken);
        var createdUtc = timeProvider.GetUtcNow().UtcDateTime;
        for (var index = 0; index < batch.RequestedCandidateCount; index++)
        {
            var payload = new ProducedImageGenerationJobPayload
            {
                BatchId = batch.Id,
                TargetRef = targetRef.Trim(),
                ReferenceKind = referenceKind,
                VisionText = batch.Description.Trim(),
                ImageSize = CandidateImageSize
            };
            var payloadJson = JsonSerializer.Serialize(payload);
            var dedupeKey = $"{BackgroundJobTypes.ProducedImageGeneration}:{batch.Id}:{index + 1}";
            var job = new DurableBackgroundJob
            {
                Id = dedupeKey,
                JobType = BackgroundJobTypes.ProducedImageGeneration,
                Lane = DurableJobLane.ImageRender,
                PayloadJson = payloadJson,
                DedupeKey = dedupeKey,
                MaxAttempts = settings.RetryDelaysSeconds.Count + 1,
                CreatedUtc = createdUtc,
                UpdatedUtc = createdUtc
            };
            if (!await backgroundJobQueue.TryEnqueueAsync(job, cancellationToken))
                throw new InvalidOperationException($"A durable '{job.JobType}' job with key '{dedupeKey}' is already active.");
        }

        _logger.LogInformation(
            "Enqueued reference bootstrap candidates: BatchId={BatchId}, Count={Count}",
            batch.Id,
            batch.RequestedCandidateCount);
        return [];
    }

    private static ProducedImageReferenceKind MapReferenceKind(SceneAssetType assetType) => assetType switch
    {
        SceneAssetType.CharacterFace => ProducedImageReferenceKind.CharacterFace,
        SceneAssetType.CharacterBody => ProducedImageReferenceKind.CharacterBody,
        SceneAssetType.Wardrobe => ProducedImageReferenceKind.Wardrobe,
        _ => throw new InvalidOperationException($"Scene asset type '{assetType}' cannot generate a reference candidate.")
    };

    public async Task<IReadOnlyList<ProducedImage>> ListCandidatesAsync(
        string batchId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(batchId))
            throw new InvalidOperationException("A reference bootstrap batch id is required.");

        return await _producedImages.ListByBatchAsync(batchId, cancellationToken);
    }

    public async Task SetCandidateDecisionAsync(
        string producedImageId,
        ProducedImageStatus status,
        string? notes,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(producedImageId))
            throw new InvalidOperationException("A produced image id is required.");
        if (!Enum.IsDefined(status))
            throw new InvalidOperationException($"Produced image status '{status}' is invalid.");

        var image = await _producedImages.GetAsync(producedImageId, cancellationToken)
            ?? throw new InvalidOperationException($"Produced image '{producedImageId}' was not found.");
        if (image.Kind != ProducedImageKind.ReferenceCandidate)
            throw new InvalidOperationException($"Produced image '{image.Id}' is not a reference bootstrap candidate.");

        image.Status = status;
        image.CandidateNotes = notes;
        image.UpdatedUtc = DateTime.UtcNow.ToString("O");
        await _producedImages.UpdateAsync(image, cancellationToken);
    }

    public async Task PromoteAcceptedCharacterFaceAsync(
        string batchId,
        string producedImageId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(batchId))
            throw new InvalidOperationException("A reference bootstrap batch id is required.");
        if (string.IsNullOrWhiteSpace(producedImageId))
            throw new InvalidOperationException("A produced image id is required.");

        var batch = await _batches.GetBatchAsync(batchId, cancellationToken)
            ?? throw new InvalidOperationException($"Reference bootstrap batch '{batchId}' was not found.");
        if (string.IsNullOrWhiteSpace(batch.FrozenTextBlock))
            throw new InvalidOperationException(
                $"Reference bootstrap batch '{batch.Id}' cannot promote a reference without a frozen text block.");
        if (batch.TargetAssetType != SceneAssetType.CharacterFace)
            throw new InvalidOperationException(
                $"Reference bootstrap batch '{batch.Id}' does not target a character face.");
        if (string.IsNullOrWhiteSpace(batch.CharacterProfileId))
            throw new InvalidOperationException(
                $"Reference bootstrap batch '{batch.Id}' has no character profile target.");

        var candidate = await _producedImages.GetAsync(producedImageId, cancellationToken)
            ?? throw new InvalidOperationException($"Produced image '{producedImageId}' was not found.");
        if (candidate.Kind != ProducedImageKind.ReferenceCandidate)
            throw new InvalidOperationException(
                $"Produced image '{candidate.Id}' is not a reference bootstrap candidate.");
        if (!string.Equals(candidate.BatchId, batch.Id, StringComparison.Ordinal))
            throw new InvalidOperationException(
                $"Produced image '{candidate.Id}' does not belong to reference bootstrap batch '{batch.Id}'.");
        if (candidate.Status != ProducedImageStatus.Accepted)
            throw new InvalidOperationException(
                $"Produced image '{candidate.Id}' cannot be promoted because its status is not Accepted.");
        if (string.IsNullOrWhiteSpace(candidate.StoragePath))
            throw new InvalidOperationException(
                $"Produced image '{candidate.Id}' does not have stored image bytes.");

        var draftPack = await _identityService.CreateDraftPackAsync(
            batch.CharacterProfileId, CharacterImageIdentityPackScope.FaceOnly, cancellationToken);
        await using var source = await _sceneAssetStorage.OpenReadAsync(candidate.StoragePath, cancellationToken);
        var promoted = await _identityService.UploadAssetAsync(
            draftPack.Id,
            SceneImageReferenceAssetKind.Face,
            $"{candidate.Id}.png",
            source,
            SceneImageReferenceFaceView.Front,
            cancellationToken: cancellationToken);
        await _identityService.SetAssetProvenanceAsync(
            promoted.Id,
            $"Reference bootstrap batch {batch.Id}. Frozen text block: {batch.FrozenTextBlock.Trim()}",
            SceneImageReferenceConsentState.NotApplicable,
            cancellationToken);
    }

    public async Task PromoteAcceptedCharacterBodyAsync(
        string batchId,
        string producedImageId,
        CancellationToken cancellationToken = default)
    {
        var (batch, candidate) = await RequireAcceptedCandidateAsync(
            batchId, producedImageId, SceneAssetType.CharacterBody, cancellationToken);
        if (string.IsNullOrWhiteSpace(batch.CharacterProfileId))
            throw new InvalidOperationException(
                $"Reference bootstrap batch '{batch.Id}' has no character profile target.");

        var draftPack = await _identityService.CreateDraftPackAsync(
            batch.CharacterProfileId, CharacterImageIdentityPackScope.FaceOnly, cancellationToken);
        await using var source = await _sceneAssetStorage.OpenReadAsync(candidate.StoragePath!, cancellationToken);
        var promoted = await _identityService.UploadAssetAsync(
            draftPack.Id,
            SceneImageReferenceAssetKind.FullBody,
            $"{candidate.Id}.png",
            source,
            bodyState: SceneImageReferenceBodyState.Clothed,
            cancellationToken: cancellationToken);
        await _identityService.SetAssetProvenanceAsync(
            promoted.Id,
            $"Reference bootstrap batch {batch.Id}. Frozen text block: {batch.FrozenTextBlock!.Trim()}",
            SceneImageReferenceConsentState.NotApplicable,
            cancellationToken);
    }

    public async Task PromoteAcceptedWardrobeAsync(
        string batchId,
        string producedImageId,
        CancellationToken cancellationToken = default)
    {
        var (batch, candidate) = await RequireAcceptedCandidateAsync(
            batchId, producedImageId, SceneAssetType.Wardrobe, cancellationToken);
        if (string.IsNullOrWhiteSpace(batch.CharacterProfileId))
            throw new InvalidOperationException(
                $"Reference bootstrap batch '{batch.Id}' has no character profile target.");
        if (_wardrobeLinks is null)
            throw new InvalidOperationException("Wardrobe promotion requires wardrobe link configuration.");

        // The batch's character id is the identity owner the operator picked (a character template id — the panel
        // lists character templates), so the link is keyed by the same id the RP resolution path produces.
        await using var source = await _sceneAssetStorage.OpenReadAsync(candidate.StoragePath!, cancellationToken);
        var asset = await _sceneAssets.CreateFromUploadAsync(
            $"Reference bootstrap wardrobe {batch.Id}",
            SceneAssetType.Wardrobe,
            $"{candidate.Id}.png",
            source,
            cancellationToken);
        await _sceneAssets.SetWardrobeAuthoringAsync(
            asset.Id,
            batch.FrozenTextBlock!.Trim(),
            wardrobeHints: null,
            cancellationToken);
        await _wardrobeLinks.AddAsync(new CharacterWardrobeLink
        {
            CharacterTemplateId = batch.CharacterProfileId.Trim(),
            WardrobeAssetId = asset.Id,
            Ordinal = 0
        }, cancellationToken);
    }

    private async Task<(ReferenceBootstrapBatch Batch, ProducedImage Candidate)> RequireAcceptedCandidateAsync(
        string batchId,
        string producedImageId,
        SceneAssetType? targetAssetType,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(batchId))
            throw new InvalidOperationException("A reference bootstrap batch id is required.");
        if (string.IsNullOrWhiteSpace(producedImageId))
            throw new InvalidOperationException("A produced image id is required.");

        var batch = await _batches.GetBatchAsync(batchId, cancellationToken)
            ?? throw new InvalidOperationException($"Reference bootstrap batch '{batchId}' was not found.");
        if (string.IsNullOrWhiteSpace(batch.FrozenTextBlock))
            throw new InvalidOperationException(
                $"Reference bootstrap batch '{batch.Id}' cannot promote a reference without a frozen text block.");
        if (batch.TargetAssetType != targetAssetType)
            throw new InvalidOperationException(
            $"Reference bootstrap batch '{batch.Id}' does not target the required reference kind.");

        var candidate = await _producedImages.GetAsync(producedImageId, cancellationToken)
            ?? throw new InvalidOperationException($"Produced image '{producedImageId}' was not found.");
        if (candidate.Kind != ProducedImageKind.ReferenceCandidate)
            throw new InvalidOperationException(
                $"Produced image '{candidate.Id}' is not a reference bootstrap candidate.");
        if (!string.Equals(candidate.BatchId, batch.Id, StringComparison.Ordinal))
            throw new InvalidOperationException(
                $"Produced image '{candidate.Id}' does not belong to reference bootstrap batch '{batch.Id}'.");
        if (candidate.Status != ProducedImageStatus.Accepted)
            throw new InvalidOperationException(
                $"Produced image '{candidate.Id}' cannot be promoted because its status is not Accepted.");
        if (string.IsNullOrWhiteSpace(candidate.StoragePath))
            throw new InvalidOperationException(
                $"Produced image '{candidate.Id}' does not have stored image bytes.");

        return (batch, candidate);
    }
}