using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.Processing;
using DreamGenClone.Application.RolePlay;
using DreamGenClone.Domain.Processing;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Web.Application.BackgroundJobs;
using DreamGenClone.Web.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Editing;
using Microsoft.Extensions.Logging;

namespace DreamGenClone.Web.Application.RolePlay;

/// <summary>
/// Default asset-library orchestration service. Creates assets (prompt/upload), enqueues edits and
/// profile-pack generation onto the background job queue, and provides query/delete/download
/// operations with the file-reference guard applied on deletion.
/// </summary>
public sealed class SceneAssetService : ISceneAssetService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ISceneAssetRepository _repository;
    private readonly ISceneAssetStorageService _storage;
    private readonly IDurableBackgroundJobQueue _backgroundJobQueue;
    private readonly ISceneBeatAnalyzerResolver _durableSettingsResolver;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<SceneAssetService> _logger;

    public SceneAssetService(
        ISceneAssetRepository repository,
        ISceneAssetStorageService storage,
        IDurableBackgroundJobQueue backgroundJobQueue,
        ISceneBeatAnalyzerResolver durableSettingsResolver,
        TimeProvider timeProvider,
        ILogger<SceneAssetService> logger)
    {
        _repository = repository;
        _storage = storage;
        _backgroundJobQueue = backgroundJobQueue;
        _durableSettingsResolver = durableSettingsResolver;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<SceneAsset> CreateAssetAsync(
        string name,
        SceneAssetType type,
        string? characterProfileId = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new InvalidOperationException("An asset name is required.");
        if (!Enum.IsDefined(type))
            throw new InvalidOperationException("An asset type is required.");

        var asset = new SceneAsset
        {
            Name = name.Trim(),
            Type = type,
            CharacterProfileId = string.IsNullOrWhiteSpace(characterProfileId) ? null : characterProfileId.Trim(),
            IsContainerOnly = true,
            Kind = SceneAssetKind.Uploaded,
            Status = SceneAssetStatus.Pending
        };
        await _repository.UpsertAsync(asset, cancellationToken);
        _logger.LogInformation("Created scene asset container: AssetId={AssetId}, Name={Name}, Type={Type}", asset.Id, asset.Name, asset.Type);
        return asset;
    }

    public async Task<SceneAsset> CreateLocationContainerAsync(
        string name,
        string description,
        string? scenarioId,
        string? scenarioLocationId,
        string? parentAssetId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new InvalidOperationException("A location container name is required.");
        if (string.IsNullOrWhiteSpace(description))
            throw new InvalidOperationException($"Location container '{name}' has no description; a container is created from a description, not from nothing.");

        var asset = new SceneAsset
        {
            Name = name.Trim(),
            Type = SceneAssetType.Location,
            IsContainerOnly = true,
            Kind = SceneAssetKind.Uploaded,
            Status = SceneAssetStatus.Pending,
            Prompt = description.Trim(),
            ScenarioId = string.IsNullOrWhiteSpace(scenarioId) ? null : scenarioId.Trim(),
            ScenarioLocationId = string.IsNullOrWhiteSpace(scenarioLocationId) ? null : scenarioLocationId.Trim(),
            ParentAssetId = string.IsNullOrWhiteSpace(parentAssetId) ? null : parentAssetId.Trim()
        };
        await _repository.UpsertAsync(asset, cancellationToken);
        _logger.LogInformation(
            "Created location container: AssetId={AssetId}, Name={Name}, Parent={Parent}, ScenarioId={ScenarioId}, ScenarioLocationId={ScenarioLocationId}",
            asset.Id, asset.Name, asset.ParentAssetId, asset.ScenarioId, asset.ScenarioLocationId);
        return asset;
    }

    /// <summary>
    /// The character's OWN pose container (B-197), created on first use and always the same one afterwards. Named
    /// after the character so the asset manager lists it readably; keyed by the character's canonical template id,
    /// which is the same key the identity pack is addressed by.
    /// </summary>
    public async Task<SceneAsset> EnsureCharacterPosesContainerAsync(
        string characterProfileId,
        string characterName,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(characterProfileId))
            throw new InvalidOperationException("A character profile id is required for a pose container.");

        var existing = await _repository.GetCharacterPosesContainerAsync(characterProfileId, cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        var name = characterName?.Trim();
        var asset = new SceneAsset
        {
            Name = $"{(string.IsNullOrWhiteSpace(name) ? "Character" : name)} poses",
            Type = SceneAssetType.CharacterPoses,
            IsContainerOnly = true,
            Kind = SceneAssetKind.Uploaded,
            CharacterProfileId = characterProfileId.Trim()
        };
        await _repository.UpsertAsync(asset, cancellationToken);
        _logger.LogInformation(
            "Created character pose container: AssetId={AssetId}, Character={CharacterId}",
            asset.Id, characterProfileId.Trim());
        return asset;
    }

    /// <summary>
    /// Imports COPIES of a Playground container's completed images into the target container (B-197). Each copy is a
    /// NEW row and a NEW file — the source container can be deleted without touching the copies — and the import is
    /// idempotent: a source already imported into the target is skipped, so re-importing the same container adds
    /// only what is new. The copy carries the source's prompt, name and TAGS, so what was searchable stays
    /// searchable in its new home.
    /// </summary>
    public async Task<PlaygroundImportReport> ImportPlaygroundImagesAsync(
        string sourceAssetId,
        string targetAssetId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sourceAssetId) || string.IsNullOrWhiteSpace(targetAssetId))
            throw new InvalidOperationException("An import needs the source and the target container ids.");
        if (string.Equals(sourceAssetId.Trim(), targetAssetId.Trim(), StringComparison.Ordinal))
            throw new InvalidOperationException("A container cannot import from itself.");

        var source = await RequireAssetAsync(sourceAssetId, cancellationToken);
        if (source.Type != SceneAssetType.Playground)
            throw new InvalidOperationException(
                $"Scene asset '{source.Name}' is {source.Type}, not a Playground container — only Playground "
                + "containers can be imported from.");
        var target = await RequireAssetAsync(targetAssetId, cancellationToken);

        var sources = (await _repository.ListImagesAsync(source.Id, cancellationToken))
            .Where(image => image.Status == SceneAssetStatus.Complete)
            .ToList();
        var existingCopies = (await _repository.ListImagesAsync(target.Id, cancellationToken))
            .Where(image => !string.IsNullOrWhiteSpace(image.ImportedFromImageId))
            .ToDictionary(image => image.ImportedFromImageId!, StringComparer.Ordinal);

        var imported = 0;
        var already = 0;
        var notComplete = (await _repository.ListImagesAsync(source.Id, cancellationToken)).Count
            - sources.Count;

        foreach (var sourceImage in sources)
        {
            if (existingCopies.TryGetValue(sourceImage.Id, out var existing))
            {
                already++;
                // A copy imported before the recipe travelled with it has no metadata to load from, so "load this
                // prompt" on it restored the words while dropping the pose, the identity, the LoRAs and the model.
                // The import is still idempotent — no new row, no new file — but a copy MISSING a recipe field the
                // source records is topped up to what the source carries, so re-importing the same container heals
                // those copies instead of leaving them half-loaded forever.
                if (IsMissingRecipe(existing, sourceImage))
                {
                    existing.AssociationMetadataJson = sourceImage.AssociationMetadataJson;
                    existing.Seed = sourceImage.Seed;
                    existing.ModelSnapshotJson = sourceImage.ModelSnapshotJson;
                    existing.PromptCompilerId = sourceImage.PromptCompilerId;
                    existing.NegativePrompt = sourceImage.NegativePrompt;
                    existing.UpdatedUtc = _timeProvider.GetUtcNow().UtcDateTime;
                    await _repository.UpsertImageAsync(existing, cancellationToken);
                    _logger.LogInformation(
                        "Playground import topped up the recipe of copy {CopyImageId} from source {SourceImageId}",
                        existing.Id, sourceImage.Id);
                }

                continue;
            }

            var copy = new SceneAssetImage
            {
                AssetId = target.Id,
                Kind = SceneAssetKind.Imported,
                Status = SceneAssetStatus.Pending,
                Prompt = sourceImage.Prompt,
                DisplayName = sourceImage.DisplayName,
                TagsJson = sourceImage.TagsJson,
                ImportedFromImageId = sourceImage.Id,
                // The RECIPE travels with the copy, or "load this prompt" on the copy would restore the words while
                // dropping everything that made the picture: the bindings, the pose, the identity, the LoRAs, the
                // model and the seed all live in the source row's own metadata (ImageGenerationDraft and the
                // generation-details rail read it back from there), so a copy without it loads as an empty draft.
                AssociationMetadataJson = sourceImage.AssociationMetadataJson,
                Seed = sourceImage.Seed,
                ModelSnapshotJson = sourceImage.ModelSnapshotJson,
                // The precompiled-prompt marker: a copy whose prompt was authored by a compiler must regenerate as
                // precompiled too, or the render path would recompile text that is already model-ready.
                PromptCompilerId = sourceImage.PromptCompilerId,
                NegativePrompt = sourceImage.NegativePrompt
            };

            await using var content = await _storage.OpenReadAsync(sourceImage.FileRelativePath, cancellationToken);
            var stored = await _storage.SaveAsync($"{copy.Id}{SafeImageExtension(sourceImage.FileRelativePath)}", content, cancellationToken);
            copy.Status = SceneAssetStatus.Complete;
            copy.FileRelativePath = stored.RelativePath;
            copy.MediaType = stored.MediaType;
            copy.Width = stored.Width;
            copy.Height = stored.Height;
            copy.ByteLength = stored.ByteLength;
            copy.Sha256 = stored.Sha256;
            copy.CompletedUtc = _timeProvider.GetUtcNow().UtcDateTime;
            copy.UpdatedUtc = copy.CompletedUtc.Value;
            await _repository.UpsertImageAsync(copy, cancellationToken);
            imported++;
        }

        _logger.LogInformation(
            "Playground import: Source={SourceAssetId}, Target={TargetAssetId}, Imported={Imported}, AlreadyImported={Already}, NotComplete={NotComplete}",
            source.Id, target.Id, imported, already, notComplete);

        return new PlaygroundImportReport(imported, already, notComplete);
    }

    /// <summary>
    /// Whether a copy is missing a recipe field its source records. A repair, not an override: a copy that already
    /// carries a field keeps its own value, so a re-import can never rewrite a recipe an operator's copy already has.
    /// </summary>
    private static bool IsMissingRecipe(SceneAssetImage copy, SceneAssetImage source)
        => (string.IsNullOrWhiteSpace(copy.AssociationMetadataJson)
                && !string.IsNullOrWhiteSpace(source.AssociationMetadataJson))
            || (copy.Seed is null && source.Seed is not null)
            || (string.IsNullOrWhiteSpace(copy.ModelSnapshotJson)
                && !string.IsNullOrWhiteSpace(source.ModelSnapshotJson))
            || (string.IsNullOrWhiteSpace(copy.PromptCompilerId)
                && !string.IsNullOrWhiteSpace(source.PromptCompilerId));

    public async Task<SceneAsset> UpdateLocationContainerAsync(
        string assetId,
        string name,
        string? description,
        string? parentAssetId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(assetId))
            throw new InvalidOperationException("A location container id is required.");
        if (string.IsNullOrWhiteSpace(name))
            throw new InvalidOperationException("A location container name is required.");

        var asset = await _repository.GetAsync(assetId, cancellationToken)
            ?? throw new InvalidOperationException($"Location container '{assetId}' was not found.");
        if (asset.Type != SceneAssetType.Location)
            throw new InvalidOperationException($"'Scene asset {assetId}' is {asset.Type}, not a location container.");

        if (!string.IsNullOrWhiteSpace(parentAssetId)
            && string.Equals(parentAssetId, assetId, StringComparison.Ordinal))
            throw new InvalidOperationException($"Location container '{assetId}' cannot be its own parent.");

        if (asset.ProductionApprovalStatus is not null
            && asset.ProductionApprovalStatus != SceneAssetProductionApprovalStatus.Draft)
        {
            throw new InvalidOperationException(
                $"Scene asset '{assetId}' is {asset.ProductionApprovalStatus} for production and is immutable; create a new asset version instead.");
        }

        // A narrow UPDATE, never an upsert: INSERT OR REPLACE would delete the row and trip the images' foreign key,
        // which is exactly what made "move to parent" fail on a container that has images.
        return await _repository.UpdateLocationContainerAsync(
            assetId,
            name,
            string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            string.IsNullOrWhiteSpace(parentAssetId) ? null : parentAssetId.Trim(),
            cancellationToken);
    }

    public async Task<SceneAssetImage> AddGeneratedImageAsync(
        string assetId,
        string prompt,
        string modelId,
        string imageSize,
        CancellationToken cancellationToken = default,
        IReadOnlyList<ReferenceApplicationSelection>? referenceApplications = null,
        string? candidateBatchId = null,
        SceneAssetImageGenerationOptions? options = null)
    {
        var asset = await RequireAssetAsync(assetId, cancellationToken);
        if (string.IsNullOrWhiteSpace(prompt))
            throw new InvalidOperationException("An image description is required.");
        if (string.IsNullOrWhiteSpace(modelId))
            throw new InvalidOperationException("An exact image model is required.");
        if (string.IsNullOrWhiteSpace(imageSize))
            throw new InvalidOperationException("An image size is required.");
        var referenceApplicationsJson = SerializeReferenceApplications(referenceApplications);

        var image = new SceneAssetImage
        {
            AssetId = asset.Id,
            Kind = SceneAssetKind.PromptGenerated,
            Status = SceneAssetStatus.Pending,
            Prompt = prompt.Trim(),
            NegativePrompt = options?.NegativePrompt,
            PromptCompilerId = string.IsNullOrWhiteSpace(options?.PromptCompilerId)
                ? null
                : options!.PromptCompilerId!.Trim(),
            CandidateBatchId = string.IsNullOrWhiteSpace(candidateBatchId) ? null : candidateBatchId.Trim(),
            CandidateDecision = string.IsNullOrWhiteSpace(candidateBatchId) ? null : SceneAssetCandidateDecision.Undecided,
            // The caller's name for what this image stands for, written with the row rather than renamed after it.
            DisplayName = string.IsNullOrWhiteSpace(options?.DisplayName) ? null : options!.DisplayName!.Trim()
        };
        var hasStance = options?.Pose is not null;
        var hasPosePreset = !string.IsNullOrWhiteSpace(options?.PosePresetId);
        if (hasStance && hasPosePreset)
        {
            // Two pose channels in one request. Refused where the payload is BUILT, so the job never reaches the queue
            // with a pose whose mechanism depends on which branch the handler happens to take.
            throw new InvalidOperationException(
                "An asset generation request cannot carry two poses: a stance and a pose library preset were both set. "
                + "Send one of them.");
        }

        var payload = new SceneAssetGenerationJobPayload
        {
            AssetId = asset.Id,
            ImageId = image.Id,
            ModelId = modelId.Trim(),
            ImageSize = imageSize.Trim(),
            CandidateBatchId = image.CandidateBatchId,
            ReferenceApplicationsJson = referenceApplicationsJson,
            Seed = options?.Seed,
            // Materialised into a List because the selection is queue payload, not a live reference to the UI's state.
            CharacterLoras = options?.CharacterLoras?.ToList(),
            // Scene LoRAs travel the same way and for the same reason. They are NOT identity: the client chains them
            // before the character LoRAs, so identity stays closest to the subject.
            SceneLoras = options?.SceneLoras?.ToList(),
            // Materialised for the same reason as the LoRA selections: this is queue payload, not a live reference.
            AppliedPresets = options?.AppliedPresets?.ToList(),
            DeclaredTags = options?.DeclaredTags?.ToList(),
            // The operator's own description, when they typed one. It travels so the completed image can hand it BACK to
            // the studio: the row's Prompt is the text that renders, which is not the operator's words once a compiler
            // has authored it.
            UserInput = options?.UserInput,
            // Both are stated together or not at all: the stance names the skeleton, the strength says how hard to
            // push it, and a stance with no strength is not a usable request.
            PoseStance = hasStance ? options!.Pose!.Stance.ToString() : null,
            PoseStrength = hasStance ? options!.Pose!.Strength : null,
            // The pose-library route: the preset's own skeleton, read by id at render time.
            PosePresetId = hasPosePreset ? options!.PosePresetId!.Trim() : null,
            PoseSkeletonRelativePath = hasPosePreset && !string.IsNullOrWhiteSpace(options!.PoseSkeletonRelativePath)
                ? options.PoseSkeletonRelativePath.Trim()
                : null,
            IdentityPackId = options?.Identity?.PackId,
            IdentityFaceAssetId = options?.Identity?.FaceAssetId,
            // A body reference travels beside the face reference, never instead of it: a view from directly behind
            // carries no face and still needs the build.
            BodyReferencePackId = options?.BodyReference?.PackId,
            BodyReferenceAssetId = options?.BodyReference?.BodyAssetId,
            // An angle render states BOTH: which angle and which accepted body it is that body turned. One without
            // the other is not a request the render path can honour, so it fails there rather than being guessed at.
            BodyAngleView = options?.BodyAngle?.View.ToString(),
            BodyAngleSourceImageId = options?.BodyAngle?.SourceImageId
        };
        image.AssociationMetadataJson = JsonSerializer.Serialize(payload, JsonOptions);
        await _repository.UpsertImageAsync(image, cancellationToken);
        await EnqueueDurableAsync(
            BackgroundJobTypes.SceneAssetGeneration,
            DurableJobLane.ImageRender,
            JsonSerializer.Serialize(payload, JsonOptions),
            $"{BackgroundJobTypes.SceneAssetGeneration}:{image.Id}",
            cancellationToken);
        _logger.LogInformation("Enqueued scene asset image generation: AssetId={AssetId}, ImageId={ImageId}", asset.Id, image.Id);
        return image;
    }

    public Task<IReadOnlyList<SceneAssetImage>> ListImagesByCandidateBatchAsync(
        string candidateBatchId, CancellationToken cancellationToken = default)
        => _repository.ListImagesByCandidateBatchAsync(candidateBatchId, cancellationToken);

    public Task SetImageCandidateDecisionAsync(
        string imageId,
        SceneAssetCandidateDecision decision,
        string? notes,
        CancellationToken cancellationToken = default)
        => _repository.SetImageCandidateDecisionAsync(imageId, decision, notes, cancellationToken);

    public async Task SetImageValidationResultAsync(
        string imageId,
        string? validationResultJson,
        CancellationToken cancellationToken = default)
    {
        var image = await _repository.GetImageAsync(imageId, cancellationToken)
            ?? throw new InvalidOperationException($"Asset image '{imageId}' was not found.");

        image.ValidationResultJson = validationResultJson;
        image.UpdatedUtc = DateTime.UtcNow;
        await _repository.UpsertImageAsync(image, cancellationToken);
    }

    public async Task SetImagePipelineStepsAsync(
        string imageId,
        string? pipelineStepsJson,
        CancellationToken cancellationToken = default)
    {
        var image = await _repository.GetImageAsync(imageId, cancellationToken)
            ?? throw new InvalidOperationException($"Asset image '{imageId}' was not found.");

        image.PipelineStepsJson = pipelineStepsJson;
        image.UpdatedUtc = DateTime.UtcNow;
        await _repository.UpsertImageAsync(image, cancellationToken);
    }

    public async Task DeleteImageAsync(string imageId, CancellationToken cancellationToken = default)
    {
        var image = await _repository.GetImageAsync(imageId, cancellationToken)
            ?? throw new InvalidOperationException($"Scene asset image '{imageId}' was not found.");

        // An APPROVED image is not deletable HERE, at the one place every asset-image delete goes through, so the asset
        // pages and the wardrobe tab cannot answer "may I delete this?" differently. Approval is what the reference
        // pickers read, so it is what pins the bytes: removing them would leave a picker offering an image that no
        // longer exists. Taking it out of production first is one click on the same card — and advising that step is
        // only honest while that click exists, which it did not until RevokeImageApprovalAsync (2026-10-03).
        if (image.ProductionApprovalStatus == SceneAssetProductionApprovalStatus.Approved)
        {
            throw new InvalidOperationException(
                $"Scene asset image '{imageId}' is approved for production, so it is still offered as a reference. Use 'Stop using' on the image, then delete it.");
        }

        await _repository.DeleteImageAsync(image.Id, cancellationToken);
        if (!string.IsNullOrWhiteSpace(image.FileRelativePath)
            && await _repository.CountByFilePathAsync(image.FileRelativePath, cancellationToken) == 0)
        {
            await _storage.DeleteAsync(image.FileRelativePath, cancellationToken);
        }

        _logger.LogInformation("Hard-deleted scene asset image: ImageId={ImageId}", image.Id);
    }

    private static string? SerializeReferenceApplications(
        IReadOnlyList<ReferenceApplicationSelection>? applications)
    {
        if (applications is not { Count: > 0 })
            return null;

        // The rules live in ONE place: these were three copies that knew only the legacy scene-asset channel, so a
        // binding naming an identity-pack reference or a pose skeleton was refused by the asset path even though the
        // render accepts both (see ReferenceApplicationSelectionValidation).
        ReferenceApplicationSelectionValidation.Validate(applications, "Asset reference");
        return JsonSerializer.Serialize(applications, JsonOptions);
    }

    public async Task<SceneAssetImage> AddUploadedImageAsync(
        string assetId,
        string fileName,
        Stream content,
        CancellationToken cancellationToken = default,
        string? candidateBatchId = null)
    {
        var asset = await RequireAssetAsync(assetId, cancellationToken);
        if (string.IsNullOrWhiteSpace(fileName))
            throw new InvalidOperationException("A file name is required.");

        var image = new SceneAssetImage
        {
            AssetId = asset.Id,
            Kind = SceneAssetKind.Uploaded,
            Status = SceneAssetStatus.Pending,
            CandidateBatchId = string.IsNullOrWhiteSpace(candidateBatchId) ? null : candidateBatchId.Trim(),
            CandidateDecision = string.IsNullOrWhiteSpace(candidateBatchId) ? null : SceneAssetCandidateDecision.Undecided
        };
        var extension = SafeImageExtension(fileName);
        var stored = await _storage.SaveAsync($"{image.Id}{extension}", content, cancellationToken);
        image.Status = SceneAssetStatus.Complete;
        image.FileRelativePath = stored.RelativePath;
        image.MediaType = stored.MediaType;
        image.Width = stored.Width;
        image.Height = stored.Height;
        image.ByteLength = stored.ByteLength;
        image.Sha256 = stored.Sha256;
        image.CompletedUtc = _timeProvider.GetUtcNow().UtcDateTime;
        image.UpdatedUtc = image.CompletedUtc.Value;
        await _repository.UpsertImageAsync(image, cancellationToken);
        _logger.LogInformation("Uploaded scene asset image: AssetId={AssetId}, ImageId={ImageId}", asset.Id, image.Id);
        return image;
    }

    public async Task<SceneAssetImage> AddDerivedImageAsync(
        string assetId,
        string sourceImageId,
        MediaEditOperationKind operation,
        string fileName,
        Stream content,
        CancellationToken cancellationToken = default,
        string? candidateBatchId = null)
    {
        var asset = await RequireAssetAsync(assetId, cancellationToken);
        if (string.IsNullOrWhiteSpace(fileName))
            throw new InvalidOperationException("A file name is required.");
        if (operation is MediaEditOperationKind.Unknown or MediaEditOperationKind.Edit)
        {
            throw new InvalidOperationException(
                $"Operation '{operation}' is not a deterministic in-process derivation, so its output cannot be "
                + "stored here: the editor-model operation belongs on the queue.");
        }

        var source = await _repository.GetImageAsync(sourceImageId, cancellationToken)
            ?? throw new InvalidOperationException($"Source scene asset image '{sourceImageId}' was not found.");
        if (!string.Equals(source.AssetId, asset.Id, StringComparison.Ordinal))
            throw new InvalidOperationException("The source image does not belong to this asset.");
        if (string.IsNullOrWhiteSpace(source.Sha256))
        {
            throw new InvalidOperationException(
                "The source image has no stored checksum, so the derivation cannot be recorded.");
        }

        var image = new SceneAssetImage
        {
            AssetId = asset.Id,
            Kind = SceneAssetKind.Edited,
            Status = SceneAssetStatus.Pending,
            SourceImageId = source.Id,
            SourceProvenanceJson = JsonSerializer.Serialize(new
            {
                operation = MediaEditProvenance.OperationValue(operation),
                sourceImageSha256 = source.Sha256
            }, JsonOptions),
            CandidateBatchId = string.IsNullOrWhiteSpace(candidateBatchId) ? source.CandidateBatchId : candidateBatchId.Trim(),
            CandidateDecision = SceneAssetCandidateDecision.Undecided
        };
        var extension = SafeImageExtension(fileName);
        var stored = await _storage.SaveAsync($"{image.Id}{extension}", content, cancellationToken);
        image.Status = SceneAssetStatus.Complete;
        image.FileRelativePath = stored.RelativePath;
        image.MediaType = stored.MediaType;
        image.Width = stored.Width;
        image.Height = stored.Height;
        image.ByteLength = stored.ByteLength;
        image.Sha256 = stored.Sha256;
        image.CompletedUtc = _timeProvider.GetUtcNow().UtcDateTime;
        image.UpdatedUtc = image.CompletedUtc.Value;
        await _repository.UpsertImageAsync(image, cancellationToken);
        _logger.LogInformation(
            "Stored derived scene asset image: AssetId={AssetId}, ImageId={ImageId}, SourceImageId={SourceImageId}, Operation={Operation}",
            asset.Id, image.Id, source.Id, operation);
        return image;
    }

    public async Task<SceneAssetImage> EnqueueImageEditAsync(
        string assetId,
        string sourceImageId,
        string editPrompt,
        string modelId,
        CancellationToken cancellationToken = default,
        string? candidateBatchId = null,
        IReadOnlyList<ReferenceApplicationSelection>? referenceApplications = null)
    {
        var asset = await RequireAssetAsync(assetId, cancellationToken);
        var source = await _repository.GetImageAsync(sourceImageId, cancellationToken)
            ?? throw new InvalidOperationException($"Source scene asset image '{sourceImageId}' was not found.");
        if (!string.Equals(source.AssetId, asset.Id, StringComparison.Ordinal))
            throw new InvalidOperationException("The source image does not belong to this asset.");
        if (source.Status != SceneAssetStatus.Complete || string.IsNullOrWhiteSpace(source.FileRelativePath))
            throw new InvalidOperationException("Only completed stored images can be edited.");
        if (string.IsNullOrWhiteSpace(editPrompt))
            throw new InvalidOperationException("An edit instruction is required.");
        if (string.IsNullOrWhiteSpace(modelId))
            throw new InvalidOperationException("An exact image editor model is required.");
        var referenceApplicationsJson = SerializeReferenceApplications(referenceApplications);

        var image = new SceneAssetImage
        {
            AssetId = asset.Id,
            Kind = SceneAssetKind.Edited,
            Status = SceneAssetStatus.Pending,
            Prompt = editPrompt.Trim(),
            SourceImageId = source.Id,
            CandidateBatchId = string.IsNullOrWhiteSpace(candidateBatchId) ? null : candidateBatchId.Trim(),
            CandidateDecision = string.IsNullOrWhiteSpace(candidateBatchId) ? null : SceneAssetCandidateDecision.Undecided
        };
        var payload = new SceneAssetEditingJobPayload
        {
            AssetId = asset.Id,
            ImageId = image.Id,
            ModelId = modelId.Trim(),
            CandidateBatchId = image.CandidateBatchId,
            ReferenceApplicationsJson = referenceApplicationsJson
        };
        image.AssociationMetadataJson = JsonSerializer.Serialize(payload, JsonOptions);
        await _repository.UpsertImageAsync(image, cancellationToken);
        await EnqueueDurableAsync(
            BackgroundJobTypes.SceneAssetEditing,
            DurableJobLane.ImageEdit,
            JsonSerializer.Serialize(payload, JsonOptions),
            $"{BackgroundJobTypes.SceneAssetEditing}:{image.Id}",
            cancellationToken);
        _logger.LogInformation("Enqueued scene asset image edit: AssetId={AssetId}, ImageId={ImageId}, SourceImageId={SourceImageId}", asset.Id, image.Id, source.Id);
        return image;
    }

    public Task<IReadOnlyList<SceneAssetImage>> ListImagesAsync(
        string assetId, CancellationToken cancellationToken = default)
        => _repository.ListImagesAsync(assetId, cancellationToken);

    /// <summary>
    /// Replaces an image's tags, refusing anything outside the catalog's vocabulary.
    ///
    /// <para>
    /// The refusal is the point: a hand-typed tag with an invented prefix ("person:becky") would be stored, shown and
    /// never matched by a search that knows the real axis, so it is rejected by name with the list of axes rather than
    /// accepted as nearly-right metadata. Normalization is applied here as well, so "All Fours" and "all fours" are
    /// the same tag.
    /// </para>
    /// </summary>
    public Task<SceneAssetImage?> GetImageAsync(
        string imageId, CancellationToken cancellationToken = default)
        => _repository.GetImageAsync(imageId, cancellationToken);

    /// <summary>
    /// Names or renames an image. The name is what a reference picker shows, so a blank one is refused here as well
    /// as at the data boundary: an unnamed accepted image of a location cannot be told apart from its siblings.
    /// </summary>
    public async Task<SceneAssetImage> SetImageDisplayNameAsync(
        string imageId,
        string displayName,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(displayName))
            throw new InvalidOperationException("A name is required so this image can be told apart from the others.");

        var named = await _repository.SetImageDisplayNameAsync(imageId, displayName, cancellationToken);
        _logger.LogInformation("Scene asset image named: ImageId={ImageId}, Name={Name}", named.Id, named.DisplayName);
        return named;
    }

    /// <summary>
    /// Writes a location node's kind, RP narrative and fixed path-hint bitmask (B-168). The node's image prompt is the
    /// existing <c>Prompt</c>; the narrative is deliberately a separate field and is never pressed into its job.
    /// </summary>
    public async Task<SceneAsset> SetLocationNodeAsync(
        string assetId,
        LocationNodeKind nodeKind,
        string? narrativeDescription,
        LocationPathHint pathHints,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(assetId))
            throw new InvalidOperationException("A location node id is required.");

        var saved = await _repository.SetLocationNodeAsync(
            assetId, nodeKind, narrativeDescription, pathHints, cancellationToken);
        _logger.LogInformation(
            "Saved location node: AssetId={AssetId}, Kind={Kind}, Hints={Hints}",
            saved.Id, saved.LocationNodeKind, saved.PathHints);
        return saved;
    }

    /// <summary>
    /// Writes (or clears, when both texts are blank) a location node's hidden-voyeur vantage text (B-168).
    /// </summary>
    public async Task<SceneAsset> SetVoyeurVariantAsync(
        string assetId,
        string? narrativeDescription,
        string? imagePrompt,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(assetId))
            throw new InvalidOperationException("A location node id is required.");

        var saved = await _repository.SetVoyeurVariantAsync(
            assetId, narrativeDescription, imagePrompt, cancellationToken);
        _logger.LogInformation("Saved voyeur variant: AssetId={AssetId}", saved.Id);
        return saved;
    }

    /// <summary>
    /// Writes a WARDROBE item's RP prose and fixed garment-hint bitmask (B-196). The narrow writer the wardrobe
    /// editor uses, so an unrelated asset save cannot erase operator-authored prose.
    /// </summary>
    public async Task<SceneAsset> SetWardrobeAuthoringAsync(
        string assetId,
        string? narrativeDescription,
        WardrobeGarmentHint? wardrobeHints,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(assetId))
            throw new InvalidOperationException("A wardrobe item id is required.");

        var saved = await _repository.SetWardrobeAuthoringAsync(
            assetId, narrativeDescription, wardrobeHints, cancellationToken);
        _logger.LogInformation(
            "Saved wardrobe authoring: AssetId={AssetId}, Hints={Hints}", saved.Id, saved.WardrobeHints);
        return saved;
    }

    /// <summary>Sets a node's manual order among its siblings (B-168).</summary>
    public async Task SetSortOrderAsync(
        string assetId,
        int? sortOrder,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(assetId))
            throw new InvalidOperationException("A location node id is required.");
        await _repository.SetSortOrderAsync(assetId, sortOrder, cancellationToken);
    }

    /// <summary>
    /// Writes the explicit Drama-location metadata for one node, including the six place affordances and the owner
    /// role (operator ruling B, 2026-11-30: the asset row is the single author of a Drama place). The values are the
    /// projection's input; this method validates the privacy range and delegates the narrow write, so an unrelated
    /// asset save cannot erase them. Affordance vocabularies are validated where the place projects, by name.
    /// </summary>
    public async Task<SceneAsset> SetDramaLocationMetadataAsync(
        string assetId,
        bool dramaInclude,
        string? dramaLocationId,
        int? dramaPrivacy,
        string? dramaAdjacentJson,
        string? dramaSurfacesJson,
        string? dramaUndressLimit,
        string? dramaFacilitiesJson,
        string? dramaSound,
        bool? dramaWalkIn,
        string? dramaOpportunity,
        string? dramaOwnerRole,
        string? dramaGarmentHints,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(assetId))
            throw new InvalidOperationException("A location node id is required.");
        if (dramaPrivacy is < 0 or > 100)
            throw new InvalidOperationException(
                $"Drama privacy for scene asset '{assetId}' must be between 0 and 100, not '{dramaPrivacy}'.");

        await _repository.SetDramaLocationMetadataAsync(
            assetId,
            dramaInclude,
            string.IsNullOrWhiteSpace(dramaLocationId) ? null : dramaLocationId.Trim(),
            dramaPrivacy,
            string.IsNullOrWhiteSpace(dramaAdjacentJson) ? null : dramaAdjacentJson.Trim(),
            string.IsNullOrWhiteSpace(dramaSurfacesJson) ? null : dramaSurfacesJson.Trim(),
            string.IsNullOrWhiteSpace(dramaUndressLimit) ? null : dramaUndressLimit.Trim(),
            string.IsNullOrWhiteSpace(dramaFacilitiesJson) ? null : dramaFacilitiesJson.Trim(),
            string.IsNullOrWhiteSpace(dramaSound) ? null : dramaSound.Trim(),
            dramaWalkIn,
            string.IsNullOrWhiteSpace(dramaOpportunity) ? null : dramaOpportunity.Trim(),
            string.IsNullOrWhiteSpace(dramaOwnerRole) ? null : dramaOwnerRole.Trim(),
            string.IsNullOrWhiteSpace(dramaGarmentHints) ? null : dramaGarmentHints.Trim(),
            cancellationToken);

        return await _repository.GetAsync(assetId, cancellationToken)
            ?? throw new InvalidOperationException(
                $"Scene asset '{assetId}' was not found after its Drama metadata was saved.");
    }

    /// <summary>
    /// D-239 (B-200): writes one place's authored room graph from typed lists. The service owns validation and
    /// serialization: the shared <c>PayloadSchemaValidator.ValidateRoomGraph</c> rule set refuses a partial graph, an
    /// unknown vocabulary value, a dangling reference, a duplicate id or sightline pair, an empty <c>Covers</c> or a
    /// missing/non-positive capacity by name, and nothing is written on refusal. The narrow repository UPDATE keeps an
    /// unrelated asset save from erasing the graph; the reloaded asset is returned.
    /// </summary>
    public async Task<SceneAsset> SetDramaRoomGraphAsync(
        string assetId,
        IReadOnlyList<CoverZone>? coverZones,
        IReadOnlyList<Vantage>? vantages,
        IReadOnlyList<Sightline>? sightlines,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(assetId))
            throw new InvalidOperationException("A location node id is required.");

        var asset = await _repository.GetAsync(assetId, cancellationToken)
            ?? throw new InvalidOperationException(
                $"Scene asset '{assetId}' was not found, so its room graph cannot be saved.");

        DramaRoomGraphEditing.Validate(
            $"Drama room graph of scene asset '{asset.Id}' ('{asset.Name.Trim()}')",
            coverZones,
            vantages,
            sightlines,
            (field, reason) => new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Scene asset '{asset.Id}' ('{asset.Name.Trim()}') room graph: {field} {reason}"));

        await _repository.SetDramaRoomGraphAsync(
            assetId,
            DramaRoomGraphEditing.Serialize(coverZones),
            DramaRoomGraphEditing.Serialize(vantages),
            DramaRoomGraphEditing.Serialize(sightlines),
            cancellationToken);

        return await _repository.GetAsync(assetId, cancellationToken)
            ?? throw new InvalidOperationException(
                $"Scene asset '{assetId}' was not found after its room graph was saved.");
    }

    /// <summary>
    /// D-263 (B-200): writes one place's encounter risk and its authored reason. A risk outside 0..100 is refused by
    /// name; the note is trimmed and a blank note becomes null; a null risk clears the note too (the note is the
    /// risk's reason). The narrow repository UPDATE keeps an unrelated asset save from erasing the risk.
    /// </summary>
    public async Task<SceneAsset> SetEncounterRiskAsync(
        string assetId,
        int? encounterRisk,
        string? riskNote,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(assetId))
            throw new InvalidOperationException("A location node id is required.");
        if (encounterRisk is < 0 or > 100)
            throw new InvalidOperationException(
                $"Scene asset '{assetId}': the encounter risk must be between 0 and 100, not '{encounterRisk}'.");

        var note = encounterRisk is null
            ? null
            : string.IsNullOrWhiteSpace(riskNote) ? null : riskNote.Trim();

        await _repository.SetEncounterRiskAsync(assetId, encounterRisk, note, cancellationToken);

        return await _repository.GetAsync(assetId, cancellationToken)
            ?? throw new InvalidOperationException(
                $"Scene asset '{assetId}' was not found after its encounter risk was saved.");
    }

    /// <summary>Moves every image of one asset to another, keeping the images' identity and approval (B-168 merge).</summary>
    public Task<int> ReassignImagesAsync(
        string fromAssetId,
        string toAssetId,
        CancellationToken cancellationToken = default)
        => _repository.ReassignImagesAsync(fromAssetId, toAssetId, cancellationToken);

    /// <summary>Reclassifies an asset's type (B-168), so it moves between the tree's type groups.</summary>
    public async Task<SceneAsset> SetAssetTypeAsync(
        string assetId,
        SceneAssetType type,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(assetId))
            throw new InvalidOperationException("An asset id is required.");

        var updated = await _repository.SetTypeAsync(assetId, type, cancellationToken);
        _logger.LogInformation("Changed asset type: AssetId={AssetId}, Type={Type}", updated.Id, updated.Type);
        return updated;
    }

    public async Task<SceneAssetImage> ApproveImageForProductionAsync(
        string imageId,
        string sourceProvenanceJson,
        SceneAssetConsentState consentState,
        SceneAssetLicenseState licenseState,
        string licenseLabel,
        SceneAssetApprovedUseScope approvedUseScope,
        string contentPolicyKey,
        string compatibilityMetadataJson,
        CancellationToken cancellationToken = default)
    {
        var approved = await _repository.ApproveImageForProductionAsync(
            imageId, sourceProvenanceJson, consentState, licenseState, licenseLabel,
            approvedUseScope, contentPolicyKey, compatibilityMetadataJson, cancellationToken);
        _logger.LogInformation(
            "Approved scene asset image for production: AssetId={AssetId}, ImageId={ImageId}",
            approved.AssetId, approved.Id);
        return approved;
    }

    /// <summary>
    /// Takes an approved image back out of production. This is the step that has to exist for the delete guard to be
    /// actionable: while an image is approved the reference pickers offer it, and the delete is refused with advice to
    /// stop using it first. The state it returns to, and why it is Draft rather than Revoked, belongs to the store.
    /// </summary>
    public async Task<SceneAssetImage> RevokeImageApprovalAsync(
        string imageId,
        CancellationToken cancellationToken = default)
    {
        var revoked = await _repository.RevokeImageApprovalAsync(imageId, cancellationToken);
        _logger.LogInformation(
            "Took scene asset image out of production: AssetId={AssetId}, ImageId={ImageId}",
            revoked.AssetId, revoked.Id);
        return revoked;
    }

    public async Task<(SceneAsset Asset, SceneAssetImage Image, Stream Stream)> OpenImageForDownloadAsync(
        string imageId, CancellationToken cancellationToken = default)
    {
        var image = await _repository.GetImageAsync(imageId, cancellationToken)
            ?? throw new InvalidOperationException($"Scene asset image '{imageId}' was not found.");
        if (image.Status != SceneAssetStatus.Complete || string.IsNullOrWhiteSpace(image.FileRelativePath))
            throw new InvalidOperationException($"Scene asset image '{imageId}' is not ready to download.");
        var asset = await RequireAssetAsync(image.AssetId, cancellationToken);
        var stream = await _storage.OpenReadAsync(image.FileRelativePath, cancellationToken);
        return (asset, image, stream);
    }

    public async Task<SceneAsset> CreateFromPromptAsync(
        string name,
        string prompt,
        SceneAssetType type,
        string modelId,
        string imageSize,
        string? candidateBatchId = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new InvalidOperationException("An asset name is required.");
        if (string.IsNullOrWhiteSpace(prompt))
            throw new InvalidOperationException("An asset description is required.");
        if (string.IsNullOrWhiteSpace(modelId))
            throw new InvalidOperationException("An exact image model is required.");
        if (string.IsNullOrWhiteSpace(imageSize))
            throw new InvalidOperationException("An image size is required.");

        var payload = new SceneAssetGenerationJobPayload
        {
            ModelId = modelId.Trim(),
            ImageSize = imageSize.Trim(),
            CandidateBatchId = string.IsNullOrWhiteSpace(candidateBatchId) ? null : candidateBatchId.Trim()
        };
        var asset = new SceneAsset
        {
            Name = name.Trim(),
            Kind = SceneAssetKind.PromptGenerated,
            Status = SceneAssetStatus.Pending,
            Type = type,
            Prompt = prompt.Trim(),
            AssociationMetadataJson = string.Empty
        };
        payload.AssetId = asset.Id;
        payload.ImageId = asset.Id;
        asset.AssociationMetadataJson = JsonSerializer.Serialize(payload, JsonOptions);
        await _repository.UpsertAsync(asset, cancellationToken);
        await EnqueueDurableAsync(
            BackgroundJobTypes.SceneAssetGeneration,
            DurableJobLane.ImageRender,
            JsonSerializer.Serialize(payload, JsonOptions),
            $"{BackgroundJobTypes.SceneAssetGeneration}:{asset.Id}",
            cancellationToken);
        _logger.LogInformation("Enqueued scene asset generation: AssetId={AssetId}, Name={Name}", asset.Id, asset.Name);
        return asset;
    }

    public async Task<SceneAsset> CreateFromUploadAsync(
        string name,
        SceneAssetType type,
        string fileName,
        Stream content,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new InvalidOperationException("An asset name is required.");
        if (string.IsNullOrWhiteSpace(fileName))
            throw new InvalidOperationException("A file name is required.");

        var assetId = Guid.NewGuid().ToString("N");
        var extension = Path.GetExtension(fileName);
        if (string.IsNullOrWhiteSpace(extension) || extension.Length > 8 || extension.Contains(' '))
        {
            extension = ".png";
        }

        var stored = await _storage.SaveAsync($"{assetId}{extension.ToLowerInvariant()}", content, cancellationToken);
        var asset = new SceneAsset
        {
            Id = assetId,
            Name = name.Trim(),
            Kind = SceneAssetKind.Uploaded,
            Status = SceneAssetStatus.Complete,
            Type = type,
            FileRelativePath = stored.RelativePath,
            MediaType = stored.MediaType,
            Width = stored.Width,
            Height = stored.Height,
            ByteLength = stored.ByteLength,
            Sha256 = stored.Sha256,
            CompletedUtc = DateTime.UtcNow,
            UpdatedUtc = DateTime.UtcNow
        };
        await _repository.UpsertAsync(asset, cancellationToken);
        _logger.LogInformation("Uploaded scene asset: AssetId={AssetId}, Name={Name}", asset.Id, asset.Name);
        return asset;
    }

    public async Task<SceneAsset> EnqueueEditAsync(
        string sourceAssetId,
        string name,
        string editPrompt,
        string modelId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sourceAssetId))
            throw new InvalidOperationException("A source asset is required to edit.");
        if (string.IsNullOrWhiteSpace(name))
            throw new InvalidOperationException("An asset name is required.");
        if (string.IsNullOrWhiteSpace(editPrompt))
            throw new InvalidOperationException("An edit instruction is required.");
        if (string.IsNullOrWhiteSpace(modelId))
            throw new InvalidOperationException("An exact image editor model is required.");

        var source = await _repository.GetAsync(sourceAssetId, cancellationToken)
            ?? throw new InvalidOperationException($"Source scene asset '{sourceAssetId}' was not found.");
        if (source.Status != SceneAssetStatus.Complete)
            throw new InvalidOperationException("Only completed assets can be edited.");

        var payload = new SceneAssetEditingJobPayload
        {
            ModelId = modelId.Trim()
        };
        var asset = new SceneAsset
        {
            Name = name.Trim(),
            Kind = SceneAssetKind.Edited,
            Status = SceneAssetStatus.Pending,
            Type = source.Type,
            Prompt = editPrompt.Trim(),
            SourceAssetId = source.Id,
            AssociationMetadataJson = string.Empty
        };
        payload.AssetId = asset.Id;
        payload.ImageId = asset.Id;
        asset.AssociationMetadataJson = JsonSerializer.Serialize(payload, JsonOptions);
        await _repository.UpsertAsync(asset, cancellationToken);
        await EnqueueDurableAsync(
            BackgroundJobTypes.SceneAssetEditing,
            DurableJobLane.ImageEdit,
            JsonSerializer.Serialize(payload, JsonOptions),
            $"{BackgroundJobTypes.SceneAssetEditing}:{asset.Id}",
            cancellationToken);
        _logger.LogInformation("Enqueued scene asset edit: AssetId={AssetId}, Source={SourceId}", asset.Id, source.Id);
        return asset;
    }

    public async Task EnqueueProfilePackAsync(
        SceneAssetProfilePackJobPayload payload, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(payload.CharacterProfileId))
            throw new InvalidOperationException("A scenario character is required to generate a profile pack.");
        if (string.IsNullOrWhiteSpace(payload.FrontAssetId) && string.IsNullOrWhiteSpace(payload.Description))
            throw new InvalidOperationException("Provide a front photo or a character description to generate a profile pack.");
        if (string.IsNullOrWhiteSpace(payload.FrontAssetId) && string.IsNullOrWhiteSpace(payload.FrontModelId))
            throw new InvalidOperationException("An exact front image model is required when generating the front portrait.");
        if (string.IsNullOrWhiteSpace(payload.EditorModelId))
            throw new InvalidOperationException("An exact image editor model is required for profile-pack angles.");

        await EnqueueDurableAsync(
            BackgroundJobTypes.SceneAssetProfilePackGeneration,
            DurableJobLane.ImageEdit,
            JsonSerializer.Serialize(payload, JsonOptions),
            $"{BackgroundJobTypes.SceneAssetProfilePackGeneration}:{payload.CharacterProfileId}",
            cancellationToken,
            useStableJobId: false);
        _logger.LogInformation("Enqueued profile pack generation: Character={Character}, FrontAsset={FrontAsset}",
            payload.CharacterProfileId, payload.FrontAssetId ?? "(generate from description)");
    }

    public Task<IReadOnlyList<SceneAsset>> ListAssetsAsync(CancellationToken cancellationToken = default)
        => _repository.ListAsync(cancellationToken);

    public Task<SceneAsset?> GetAssetAsync(string assetId, CancellationToken cancellationToken = default)
        => _repository.GetAsync(assetId, cancellationToken);

    public Task<IReadOnlyList<SceneAsset>> ListAssetsByPackAsync(
        string identityPackId, CancellationToken cancellationToken = default)
        => _repository.ListByPackAsync(identityPackId, cancellationToken);

    public async Task<SceneAsset> ApproveForProductionAsync(
        string assetId,
        string sourceProvenanceJson,
        SceneAssetConsentState consentState,
        SceneAssetLicenseState licenseState,
        string licenseLabel,
        SceneAssetApprovedUseScope approvedUseScope,
        string contentPolicyKey,
        string compatibilityMetadataJson,
        CancellationToken cancellationToken = default)
    {
        var approved = await _repository.ApproveForProductionAsync(
            assetId, sourceProvenanceJson, consentState, licenseState, licenseLabel,
            approvedUseScope, contentPolicyKey, compatibilityMetadataJson, cancellationToken);
        _logger.LogInformation(
            "Approved scene asset for production: AssetId={AssetId}, Version={Version}, UseScope={UseScope}, ContentPolicy={ContentPolicy}",
            approved.Id, approved.ProductionVersion, approved.ApprovedUseScope, approved.ContentPolicyKey);
        return approved;
    }

    public async Task<(SceneAsset Asset, Stream Stream)> OpenForDownloadAsync(
        string assetId, CancellationToken cancellationToken = default)
    {
        var asset = await _repository.GetAsync(assetId, cancellationToken)
            ?? throw new InvalidOperationException($"Scene asset '{assetId}' was not found.");
        if (asset.Status != SceneAssetStatus.Complete || string.IsNullOrWhiteSpace(asset.FileRelativePath))
            throw new InvalidOperationException($"Scene asset '{assetId}' is not ready to download.");
        var stream = await _storage.OpenReadAsync(asset.FileRelativePath, cancellationToken);
        return (asset, stream);
    }

    /// <summary>
    /// Renames an asset. Refused for a pack-owned asset because the pack's own page creates, replaces and deletes those
    /// rows, so a name changed here would drift from the pack the moment it is next promoted - the same boundary the
    /// delete path draws.
    /// </summary>
    public async Task<SceneAsset> RenameAssetAsync(
        string assetId, string name, CancellationToken cancellationToken = default)
    {
        var asset = await RequireAssetAsync(assetId, cancellationToken);
        var trimmed = name?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
        {
            throw new InvalidOperationException(
                "An asset name is required. An unnamed container cannot be told apart from the next one.");
        }

        if (string.Equals(trimmed, asset.Name, StringComparison.Ordinal))
        {
            // Nothing to do, and saying so beats a write that reports success without changing anything.
            return asset;
        }

        if (!string.IsNullOrWhiteSpace(asset.IdentityPackId))
        {
            throw new InvalidOperationException(
                "This asset belongs to an identity pack. Rename it from the Character Identity page instead.");
        }

        await _repository.RenameAsync(asset.Id, trimmed, cancellationToken);
        _logger.LogInformation("Renamed scene asset: AssetId={AssetId}, Name={Name}", asset.Id, trimmed);

        return await RequireAssetAsync(asset.Id, cancellationToken);
    }

    public async Task DeleteAssetAsync(string assetId, CancellationToken cancellationToken = default)
    {
        var asset = await _repository.GetAsync(assetId, cancellationToken)
            ?? throw new InvalidOperationException($"Scene asset '{assetId}' was not found.");
        if (!string.IsNullOrWhiteSpace(asset.IdentityPackId))
        {
            throw new InvalidOperationException(
                "This asset belongs to an identity pack. Delete it from the Character Identity page instead.");
        }

        await _repository.DeleteAsync(asset.Id, cancellationToken);
        if (!string.IsNullOrWhiteSpace(asset.FileRelativePath)
            && await _repository.CountByFilePathAsync(asset.FileRelativePath, cancellationToken) == 0)
        {
            await _storage.DeleteAsync(asset.FileRelativePath, cancellationToken);
        }

        _logger.LogInformation("Deleted scene asset: AssetId={AssetId}", asset.Id);
    }

    private async Task EnqueueDurableAsync(
        string jobType,
        DurableJobLane lane,
        string payloadJson,
        string dedupeKey,
        CancellationToken cancellationToken,
        bool useStableJobId = true)
    {
        var settings = await _durableSettingsResolver.ResolveAsync(cancellationToken);
        var createdUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var job = new DurableBackgroundJob
        {
            Id = useStableJobId ? dedupeKey : Guid.NewGuid().ToString("N"),
            JobType = jobType,
            Lane = lane,
            PayloadJson = payloadJson,
            DedupeKey = dedupeKey,
            MaxAttempts = settings.RetryDelaysSeconds.Count + 1,
            CreatedUtc = createdUtc,
            UpdatedUtc = createdUtc
        };
        if (!await _backgroundJobQueue.TryEnqueueAsync(job, cancellationToken))
            throw new InvalidOperationException($"A durable '{jobType}' job with key '{dedupeKey}' is already active.");
    }

    private async Task<SceneAsset> RequireAssetAsync(string assetId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(assetId))
            throw new InvalidOperationException("An asset is required.");
        return await _repository.GetAsync(assetId, cancellationToken)
            ?? throw new InvalidOperationException($"Scene asset '{assetId}' was not found.");
    }

    private static string SafeImageExtension(string fileName)
    {
        var extension = Path.GetExtension(fileName);
        return string.IsNullOrWhiteSpace(extension) || extension.Length > 8 || extension.Contains(' ')
            ? ".png"
            : extension.ToLowerInvariant();
    }
}
