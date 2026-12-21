using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.RolePlay;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Application.RolePlay.ImageStep;
using DreamGenClone.Web.Application.RolePlay.Models;

namespace DreamGenClone.Web.Application.RolePlay;

public sealed class SceneImageProductionService : ISceneImageProductionService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ISceneImageProductionGroupRepository _productionRepository;
    private readonly ISceneImageRepository _imageRepository;
    private readonly ISceneAssetRepository _assetRepository;
    private readonly ISceneImageStorageService _storage;
    private readonly ISceneImageProductionSessionGuard _sessionGuard;
    private readonly TimeProvider _timeProvider;
    private readonly ISceneBeatProductionPlanRepository? _plans;
    private readonly ISceneMomentSetRepository? _momentSets;
    private readonly ISceneMomentEnrichmentRepository? _enrichments;
    private readonly ICharacterImageIdentityRepository? _identityRepository;
    private readonly ICompiledMediaBriefRepository? _briefs;
    private readonly IMultimodalMediaCompilationService? _compilationService;
    private readonly ICharacterIdentityOwnerResolver? _owners;
    private readonly ILogger<SceneImageProductionService> _logger;

    public SceneImageProductionService(
        ISceneImageProductionGroupRepository productionRepository,
        ISceneImageRepository imageRepository,
        ISceneAssetRepository assetRepository,
        ISceneImageStorageService storage,
        ISceneImageProductionSessionGuard sessionGuard,
        TimeProvider timeProvider,
        ILogger<SceneImageProductionService> logger)
        : this(productionRepository, imageRepository, assetRepository, storage, sessionGuard, timeProvider,
            null, null, null, null, null, null, null, logger)
    {
    }

    public SceneImageProductionService(
        ISceneImageProductionGroupRepository productionRepository,
        ISceneImageRepository imageRepository,
        ISceneAssetRepository assetRepository,
        ISceneImageStorageService storage,
        ISceneImageProductionSessionGuard sessionGuard,
        TimeProvider timeProvider,
        ISceneBeatProductionPlanRepository plans,
        ISceneMomentSetRepository momentSets,
        ISceneMomentEnrichmentRepository enrichments,
        ICompiledMediaBriefRepository briefs,
        IMultimodalMediaCompilationService compilationService,
        ICharacterImageIdentityRepository identityRepository,
        ICharacterIdentityOwnerResolver owners,
        ILogger<SceneImageProductionService> logger)
    {
        _productionRepository = productionRepository;
        _imageRepository = imageRepository;
        _assetRepository = assetRepository;
        _storage = storage;
        _sessionGuard = sessionGuard;
        _timeProvider = timeProvider;
        _plans = plans;
        _momentSets = momentSets;
        _enrichments = enrichments;
        _identityRepository = identityRepository;
        _briefs = briefs;
        _compilationService = compilationService;
        _owners = owners;
        _logger = logger;
    }

    /// <summary>
    /// The identity owner (character template) behind a character id from a Moment's frozen state or a caller's
    /// selection. Identity reads must go through this (B-127): packs belong to the template, so reading them with a
    /// scenario character id returns nothing and the stage reported "no approved identity pack" for characters that
    /// have one (reported 2026-09-24: Becky's approved pack lives under her template while the frozen Moment carried
    /// her scenario instance id).
    /// </summary>
    private async Task<CharacterIdentityOwner> ResolveOwnerAsync(string characterId, CancellationToken cancellationToken)
    {
        var owners = _owners
            ?? throw new InvalidOperationException("Identity resolution requires the character identity owner resolver.");
        return await owners.ResolveAsync(characterId.Trim(), cancellationToken);
    }

    public async Task<IReadOnlyList<SceneImageIdentityReadiness>> ResolveIdentityReadinessAsync(
        string productionGroupId,
        IReadOnlyList<SceneImageIdentityReferenceSelection>? selections = null,
        CancellationToken cancellationToken = default)
    {
        Require(productionGroupId, "Production group id");
        var enrichments = _enrichments
            ?? throw new InvalidOperationException("Identity readiness requires the Moment Enrichment repository.");
        var identity = _identityRepository
            ?? throw new InvalidOperationException("Identity readiness requires the character identity repository.");
        var group = await _productionRepository.GetAsync(productionGroupId.Trim(), cancellationToken)
            ?? throw new InvalidOperationException($"Production group '{productionGroupId}' was not found.");
        await _sessionGuard.RequireCurrentAsync(group.SessionId, cancellationToken);
        var enrichment = await enrichments.GetAsync(group.MomentEnrichmentId, cancellationToken)
            ?? throw new InvalidOperationException($"Moment enrichment '{group.MomentEnrichmentId}' was not found.");
        if (enrichment.Status != SceneBeatCatalogueStatus.Complete)
            throw new InvalidOperationException($"Moment enrichment '{enrichment.Id}' is not complete.");

        SceneMomentFrozenStateContract frozen;
        try
        {
            frozen = JsonSerializer.Deserialize<SceneMomentFrozenStateContract>(
                enrichment.FrozenStateContractJson, JsonOptions)
                ?? throw new InvalidOperationException("The completed Moment enrichment has no frozen state contract.");
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException("The completed Moment enrichment has an invalid frozen state contract.", ex);
        }

        var visibleCharacters = frozen.Characters
            .GroupBy(character => character.CharacterId, StringComparer.Ordinal)
            .Select(grouping => grouping.Single())
            .ToArray();
        // Every frozen character id is resolved to its identity owner ONCE, so the pack reads, the selection join and
        // the reported ids all use the template key the packs actually belong to.
        var ownerByFrozenId = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var character in visibleCharacters)
        {
            ownerByFrozenId[character.CharacterId] = (await ResolveOwnerAsync(character.CharacterId, cancellationToken)).TemplateId;
        }

        var selectionsByCharacter = new Dictionary<string, SceneImageIdentityReferenceSelection>(StringComparer.Ordinal);
        if (selections is not null)
        {
            foreach (var selection in selections)
            {
                var ownerId = (await ResolveOwnerAsync(selection.CharacterId, cancellationToken)).TemplateId;
                if (!selectionsByCharacter.TryAdd(ownerId, selection))
                {
                    throw new InvalidOperationException("Identity references must select at most one face asset per character.");
                }
            }

            if (selectionsByCharacter.Count != selections.Count)
                throw new InvalidOperationException("Identity references must select at most one face asset per character.");
        }

        var results = new List<SceneImageIdentityReadiness>(visibleCharacters.Length);
        foreach (var character in visibleCharacters)
        {
            var ownerId = ownerByFrozenId[character.CharacterId];
            if (selections is not null && !selectionsByCharacter.ContainsKey(ownerId))
                continue;
            var packs = await identity.ListPacksAsync(ownerId, cancellationToken);
            var approvedPacks = packs
                .Where(pack => pack.Status == CharacterImageIdentityPackStatus.Approved)
                .OrderByDescending(pack => pack.Version)
                .ToArray();
            if (approvedPacks.Length != 1)
            {
                var reason = approvedPacks.Length == 0
                    ? $"Character '{character.Name}' has no approved identity pack."
                    : $"Character '{character.Name}' has multiple approved identity packs; exactly one is required.";
                throw new InvalidOperationException(reason);
            }

            var pack = approvedPacks[0];
            var selectedAssetId = selectionsByCharacter.TryGetValue(ownerId, out var selection)
                && !string.IsNullOrWhiteSpace(selection.ReferenceAssetId)
                    ? selection.ReferenceAssetId
                    : pack.CanonicalFaceAssetId;
            if (string.IsNullOrWhiteSpace(selectedAssetId))
                throw new InvalidOperationException($"Character '{character.Name}' approved identity pack v{pack.Version} has no canonical face.");
            var asset = await identity.GetAssetAsync(selectedAssetId, cancellationToken);
            if (asset is null
                || !string.Equals(asset.IdentityPackId, pack.Id, StringComparison.Ordinal)
                || asset.AssetKind != SceneImageReferenceAssetKind.Face
                || !asset.IsApproved
                || string.IsNullOrWhiteSpace(asset.FileRelativePath)
                || string.IsNullOrWhiteSpace(asset.Sha256))
            {
                throw new InvalidOperationException(
                    $"Character '{character.Name}' approved identity pack v{pack.Version} has no approved owned canonical face asset.");
            }

            // The reported id is the OWNER (template) id, so the caller can hand it straight back in a selection
            // and the same pack is found again instead of a second, instance-keyed lookup returning nothing.
            results.Add(new SceneImageIdentityReadiness(
                ownerId,
                character.Name,
                pack.Id,
                pack.Version,
                asset.Id,
                asset.FileRelativePath,
                asset.Sha256,
                asset.FaceView));
        }

        if (selections is not null && results.Count != selectionsByCharacter.Count)
            throw new InvalidOperationException("Every selected identity reference must belong to a visible character in this Moment.");

        return results;
    }

    public async Task<IReadOnlyList<SceneImageIdentityReadiness>> ResolveCharacterIdentitySelectionsAsync(
        IReadOnlyList<SceneImageIdentityReferenceSelection> selections,
        CancellationToken cancellationToken = default)
    {
        if (selections is not { Count: > 0 })
            throw new InvalidOperationException("Identity requires at least one selected character reference.");
        var identity = _identityRepository
            ?? throw new InvalidOperationException("Identity resolution requires the character identity repository.");
        var groups = selections
            .Select(selection => new SceneImageIdentityReferenceSelection(selection.CharacterId.Trim(), selection.ReferenceAssetId.Trim()))
            .GroupBy(selection => selection.CharacterId, StringComparer.Ordinal)
            .ToList();
        if (groups.Any(group => string.IsNullOrWhiteSpace(group.Key)))
            throw new InvalidOperationException("Every identity selection requires a character id.");
        if (groups.Any(group => group.Count() != 1))
            throw new InvalidOperationException("Each character may be bound to at most one identity face reference.");

        var results = new List<SceneImageIdentityReadiness>(groups.Count);
        foreach (var group in groups)
        {
            // B-127: the selection names a character (often a scenario instance); the pack belongs to its TEMPLATE.
            var owner = await ResolveOwnerAsync(group.Key, cancellationToken);
            var characterId = owner.TemplateId;
            var packs = await identity.ListPacksAsync(characterId, cancellationToken);
            var approvedPacks = packs
                .Where(pack => pack.Status == CharacterImageIdentityPackStatus.Approved)
                .OrderByDescending(pack => pack.Version)
                .ToArray();
            if (approvedPacks.Length != 1)
            {
                var reason = approvedPacks.Length == 0
                    ? $"Character '{characterId}' has no approved identity pack."
                    : $"Character '{characterId}' has multiple approved identity packs; exactly one is required.";
                throw new InvalidOperationException(reason);
            }

            var pack = approvedPacks[0];
            var selection = group.Single();
            var selectedAssetId = string.IsNullOrWhiteSpace(selection.ReferenceAssetId)
                ? pack.CanonicalFaceAssetId
                : selection.ReferenceAssetId;
            if (string.IsNullOrWhiteSpace(selectedAssetId))
                throw new InvalidOperationException($"Character '{characterId}' approved identity pack v{pack.Version} has no canonical face.");
            var asset = await identity.GetAssetAsync(selectedAssetId, cancellationToken);
            if (asset is null
                || !string.Equals(asset.IdentityPackId, pack.Id, StringComparison.Ordinal)
                || asset.AssetKind != SceneImageReferenceAssetKind.Face
                || !asset.IsApproved
                || string.IsNullOrWhiteSpace(asset.FileRelativePath)
                || string.IsNullOrWhiteSpace(asset.Sha256))
            {
                throw new InvalidOperationException(
                    $"Character '{characterId}' approved identity pack v{pack.Version} has no approved owned face asset.");
            }

            results.Add(new SceneImageIdentityReadiness(
                characterId,
                owner.TemplateName,
                pack.Id,
                pack.Version,
                asset.Id,
                asset.FileRelativePath,
                asset.Sha256,
                asset.FaceView));
        }

        return results;
    }

    public async Task<CompiledMediaBrief> GetOrCreateStillBriefAsync(
        string productionGroupId,
        CancellationToken cancellationToken = default)
    {
        Require(productionGroupId, "Production group id");
        var plans = _plans ?? throw new InvalidOperationException("Still compilation requires the Beat Production Plan repository.");
        var momentSets = _momentSets ?? throw new InvalidOperationException("Still compilation requires the Moment Set repository.");
        var enrichments = _enrichments ?? throw new InvalidOperationException("Still compilation requires the Moment Enrichment repository.");
        var briefs = _briefs ?? throw new InvalidOperationException("Still compilation requires the compiled media brief repository.");
        var compilationService = _compilationService ?? throw new InvalidOperationException("Still compilation requires the multimodal compilation service.");

        var group = await _productionRepository.GetAsync(productionGroupId.Trim(), cancellationToken)
            ?? throw new InvalidOperationException($"Production group '{productionGroupId}' was not found.");
        await _sessionGuard.RequireCurrentAsync(group.SessionId, cancellationToken);
        if (group.Status == SceneImageProductionGroupStatus.Archived)
            throw new InvalidOperationException($"Production group '{group.Id}' is archived.");
        var plan = await plans.GetCurrentAsync(group.CatalogueId, group.BeatId, cancellationToken);
        if (plan is null || plan.Status != SceneBeatCatalogueStatus.Complete
            || !string.Equals(plan.Id, group.BeatProductionPlanId, StringComparison.Ordinal)
            || plan.Version != group.BeatProductionPlanVersion)
            throw new InvalidOperationException("Production group Beat Production Plan is not the exact current completed version.");
        var momentSet = await momentSets.GetCurrentAsync(plan.Id, cancellationToken);
        if (momentSet is null || momentSet.Status != SceneBeatCatalogueStatus.Complete
            || !string.Equals(momentSet.Id, group.MomentSetId, StringComparison.Ordinal)
            || momentSet.Version != group.MomentSetVersion)
            throw new InvalidOperationException("Production group Moment Set is not the exact current completed version.");
        var momentMatches = momentSet.Moments
            .Where(moment => string.Equals(moment.MomentId, group.MomentId, StringComparison.Ordinal))
            .ToList();
        if (momentMatches.Count != 1)
            throw new InvalidOperationException("Production group Moment is absent or ambiguous in the exact current Moment Set.");
        var enrichment = await enrichments.GetCurrentAsync(momentSet.Id, group.MomentId, cancellationToken);
        if (enrichment is null || enrichment.Status != SceneBeatCatalogueStatus.Complete
            || !string.Equals(enrichment.Id, group.MomentEnrichmentId, StringComparison.Ordinal)
            || enrichment.Revision != group.MomentEnrichmentRevision)
            throw new InvalidOperationException("Production group Moment Enrichment is not the exact current completed revision.");

        var existing = (await briefs.ListByMomentEnrichmentAsync(enrichment.Id, cancellationToken))
            .Where(brief => IsExactStillBrief(brief, group))
            .OrderByDescending(brief => brief.CreatedUtc)
            .ThenByDescending(brief => brief.Id, StringComparer.Ordinal)
            .FirstOrDefault();
        if (existing is not null)
            return existing;

        var capabilities = new HashSet<MediaCompilerCapability>
        {
            MediaCompilerCapability.FrozenVisualState,
            MediaCompilerCapability.TypedMediaReferences
        };
        return await compilationService.CompileAndPersistAsync(new CompileMediaBriefRequest(
            plan,
            momentSet,
            momentMatches[0],
            enrichment,
            new MediaCompilerTargetProfile(
                // B-157: version 2 because the compiler's OUTPUT changed — a still brief now records the frame-space
                // blocking (who stands where) beside its typed references. A brief compiled under version 1 has no
                // frame at all, so nothing downstream can name a reference by position; leaving the version at 1 would
                // make IsExactStillBrief keep returning that old brief forever and the whole feature would stay inert
                // for every production group created before it. Bumping the version is what retires them.
                "canonical-still", "3", MediaProductionKind.StillImage,
                "canonical", "deterministic", "1", capabilities, "canonical-request-v1"),
            null,
            [],
            [],
            [],
            null,
            null), cancellationToken);
    }

    private static bool IsExactStillBrief(CompiledMediaBrief brief, SceneImageProductionGroup group)
    {
        var lineage = brief.Lineage;
        return brief.MediaKind == MediaProductionKind.StillImage
            && brief.Status == MediaCompilerStatus.Complete
            && string.Equals(brief.TargetProfileId, "canonical-still", StringComparison.Ordinal)
            && string.Equals(brief.TargetProfileVersion, "3", StringComparison.Ordinal)
            && string.Equals(brief.FamilyKey, "canonical", StringComparison.Ordinal)
            && string.Equals(brief.CompilerKey, "deterministic", StringComparison.Ordinal)
            && string.Equals(brief.CompilerVersion, "1", StringComparison.Ordinal)
            && string.Equals(brief.ProviderRequestContractVersion, "canonical-request-v1", StringComparison.Ordinal)
            && string.Equals(lineage.CatalogueId, group.CatalogueId, StringComparison.Ordinal)
            && string.Equals(lineage.BeatId, group.BeatId, StringComparison.Ordinal)
            && string.Equals(lineage.BeatProductionPlanId, group.BeatProductionPlanId, StringComparison.Ordinal)
            && lineage.BeatProductionPlanVersion == group.BeatProductionPlanVersion
            && string.Equals(lineage.MomentSetId, group.MomentSetId, StringComparison.Ordinal)
            && lineage.MomentSetVersion == group.MomentSetVersion
            && string.Equals(lineage.MomentId, group.MomentId, StringComparison.Ordinal)
            && string.Equals(lineage.MomentEnrichmentId, group.MomentEnrichmentId, StringComparison.Ordinal)
            && lineage.MomentEnrichmentRevision == group.MomentEnrichmentRevision;
    }

    public async Task<SceneImageProductionGroup> GetOrCreateGroupAsync(
        CreateSceneImageProductionGroupRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        Require(request.SessionId, "Session id");
        Require(request.InteractionId, "Interaction id");
        Require(request.CatalogueId, "Catalogue id");
        Require(request.BeatId, "Beat id");
        Require(request.BeatProductionPlanId, "Beat Production Plan id");
        Require(request.MomentSetId, "Moment Set id");
        Require(request.MomentId, "Moment id");
        Require(request.MomentEnrichmentId, "Moment Enrichment id");
        Require(request.Pov, "POV");
        ValidateOptionalJson(request.CameraIntentSnapshotJson, "Camera intent snapshot");
        await _sessionGuard.RequireCurrentAsync(request.SessionId, cancellationToken);

        var current = await _productionRepository.GetCurrentAsync(
            request.MomentEnrichmentId.Trim(), request.Pov.Trim(), cancellationToken);
        if (current is not null)
        {
            EnsureGroupMatchesRequest(current, request);
            return current;
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var group = new SceneImageProductionGroup
        {
            SessionId = request.SessionId.Trim(),
            InteractionId = request.InteractionId.Trim(),
            CatalogueId = request.CatalogueId.Trim(),
            BeatId = request.BeatId.Trim(),
            BeatProductionPlanId = request.BeatProductionPlanId.Trim(),
            BeatProductionPlanVersion = request.BeatProductionPlanVersion,
            MomentSetId = request.MomentSetId.Trim(),
            MomentSetVersion = request.MomentSetVersion,
            MomentId = request.MomentId.Trim(),
            MomentEnrichmentId = request.MomentEnrichmentId.Trim(),
            MomentEnrichmentRevision = request.MomentEnrichmentRevision,
            Pov = request.Pov.Trim(),
            CameraIntentSnapshotJson = string.IsNullOrWhiteSpace(request.CameraIntentSnapshotJson)
                ? null
                : request.CameraIntentSnapshotJson.Trim(),
            Status = SceneImageProductionGroupStatus.Draft,
            IdentityPolicy = SceneImageIdentityPolicy.Required,
            CreatedUtc = now,
            UpdatedUtc = now
        };
        await _productionRepository.CreateAsync(group, cancellationToken);
        return group;
    }

    public Task<SceneImageProductionGroup?> GetCurrentGroupAsync(
        string momentEnrichmentId,
        string pov,
        CancellationToken cancellationToken = default)
        => _productionRepository.GetCurrentAsync(momentEnrichmentId, pov, cancellationToken);

    public Task<SceneImageProductionGroup?> GetGroupAsync(
        string groupId,
        CancellationToken cancellationToken = default)
        => _productionRepository.GetAsync(groupId, cancellationToken);

    public async Task<SceneImageProductionGroup> SkipIdentityAsync(
        string groupId,
        string reason,
        CancellationToken cancellationToken = default)
    {
        Require(groupId, "Production group id");
        Require(reason, "Identity skip reason");
        var group = await _productionRepository.GetAsync(groupId.Trim(), cancellationToken)
            ?? throw new InvalidOperationException($"Production group '{groupId}' was not found.");
        await _sessionGuard.RequireCurrentAsync(group.SessionId, cancellationToken);
        return await _productionRepository.SetIdentityPolicyAsync(
            group.Id, SceneImageIdentityPolicy.SkippedByUser, reason.Trim(),
            _timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
    }

    public async Task<SceneImageProductionGroup> ClearIdentitySkipAsync(
        string groupId,
        CancellationToken cancellationToken = default)
    {
        Require(groupId, "Production group id");
        var group = await _productionRepository.GetAsync(groupId.Trim(), cancellationToken)
            ?? throw new InvalidOperationException($"Production group '{groupId}' was not found.");
        await _sessionGuard.RequireCurrentAsync(group.SessionId, cancellationToken);
        return await _productionRepository.SetIdentityPolicyAsync(
            group.Id, SceneImageIdentityPolicy.Required, null,
            _timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
    }

    public Task<SceneImageProductionGroup> SavePromptDraftAsync(
        string groupId,
        SceneImagePromptSource source,
        string? userIntent,
        ScenePromptOverrides? overrides = null,
        SceneImageExplicitness explicitness = SceneImageExplicitness.Explicit,
        CameraHolderPartsMode cameraHolderParts = CameraHolderPartsMode.None,
        string? cameraHolderPartsText = null,
        string? finalPrompt = null,
        SceneImagePromptStyle? finalPromptStyle = null,
        CancellationToken cancellationToken = default)
    {
        Require(groupId, "Production group id");
        return _productionRepository.SetPromptDraftAsync(
            groupId.Trim(),
            SceneImagePromptDraftJson.Serialize(
                source, userIntent, overrides, explicitness, cameraHolderParts, cameraHolderPartsText,
                finalPrompt, finalPromptStyle),
            _timeProvider.GetUtcNow().UtcDateTime,
            cancellationToken);
    }

    public async Task<IReadOnlyList<SceneImageRecord>> ListAttemptsAsync(
        string groupId,
        CancellationToken cancellationToken = default)
    {
        var group = await _productionRepository.GetAsync(groupId, cancellationToken)
            ?? throw new InvalidOperationException($"Production group '{groupId}' was not found.");
        return await _imageRepository.ListImagesByProductionGroupAsync(group, cancellationToken);
    }

    public Task<IReadOnlyList<ApprovedSceneFrameDecision>> ListApprovalDecisionsAsync(
        string groupId,
        CancellationToken cancellationToken = default)
        => _productionRepository.ListApprovalDecisionsAsync(groupId, cancellationToken);

    public async Task SetDispositionAsync(
        string imageId,
        string groupId,
        SceneImageAttemptDisposition expectedDisposition,
        SceneImageAttemptDisposition nextDisposition,
        CancellationToken cancellationToken = default)
    {
        var group = await _productionRepository.GetAsync(groupId, cancellationToken)
            ?? throw new InvalidOperationException($"Production group '{groupId}' was not found.");
        await _sessionGuard.RequireCurrentAsync(group.SessionId, cancellationToken);
        var changed = await _imageRepository.TrySetDispositionAsync(
            group, imageId, expectedDisposition, nextDisposition, _timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        if (!changed)
        {
            throw new InvalidOperationException(
                $"Scene image '{imageId}' disposition changed concurrently or does not belong to production group '{groupId}'.");
        }
    }

    public async Task<ApprovedSceneFrameDecision> ApproveAsync(
        string groupId,
        string imageId,
        string sha256,
        string decidedBy,
        string? note,
        CancellationToken cancellationToken = default)
    {
        var group = await _productionRepository.GetAsync(groupId, cancellationToken)
            ?? throw new InvalidOperationException($"Production group '{groupId}' was not found.");
        await _sessionGuard.RequireCurrentAsync(group.SessionId, cancellationToken);
        var image = await _imageRepository.GetImageAsync(imageId, cancellationToken)
            ?? throw new InvalidOperationException($"Scene image '{imageId}' was not found.");
        // The ONE gate, asked of the domain, so this refusal and every control that offers the action cannot disagree.
        // It replaced a stage/identity-policy precondition that lived here AND in two pages, each with its own version.
        if (SceneImageFrameApprovalGate.BlockerFor(group, image) is { } blocker)
        {
            throw new InvalidOperationException(blocker.Message);
        }

        return await _productionRepository.ApproveAsync(
            groupId, imageId, sha256, decidedBy, note, _timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
    }

    public async Task<ApprovedSceneFrameDecision> RevokeApprovalAsync(
        string groupId,
        string decidedBy,
        string? note,
        CancellationToken cancellationToken = default)
    {
        var group = await _productionRepository.GetAsync(groupId, cancellationToken)
            ?? throw new InvalidOperationException($"Production group '{groupId}' was not found.");
        await _sessionGuard.RequireCurrentAsync(group.SessionId, cancellationToken);

        // Which approval is current, and whether there is one at all, is the repository's own transactional fact — it
        // reads the group inside the write, so a revoke can never withdraw a decision that a concurrent approve just
        // replaced. Asking it here as well would be a second, non-atomic copy of that rule.
        return await _productionRepository.RevokeCurrentApprovalAsync(
            groupId, decidedBy, note, _timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
    }

    public Task<SceneImageAttemptRetentionPolicy?> GetRetentionPolicyAsync(
        CancellationToken cancellationToken = default)
        => _productionRepository.GetRetentionPolicyAsync(cancellationToken);

    public Task<SceneImageAttemptRetentionPolicy> SaveRetentionPolicyAsync(
        SceneImageAttemptRetentionPolicy policy,
        long? expectedVersion,
        CancellationToken cancellationToken = default)
        => _productionRepository.SaveRetentionPolicyAsync(policy, expectedVersion, cancellationToken);

    public async Task PurgeRejectedBytesAsync(
        string imageId,
        string requestedBy,
        CancellationToken cancellationToken = default)
    {
        Require(imageId, "Scene image id");
        Require(requestedBy, "Purge actor");
        var image = await _imageRepository.GetImageAsync(imageId.Trim(), cancellationToken)
            ?? throw new InvalidOperationException($"Scene image '{imageId}' was not found.");
        await _sessionGuard.RequireCurrentAsync(image.SessionId, cancellationToken);
        if (await _productionRepository.GetRetentionPolicyAsync(cancellationToken) is null)
            throw new InvalidOperationException("Scene image attempt retention policy is not configured.");

        var reservation = await _imageRepository.ReserveRejectedBytesPurgeAsync(
            imageId.Trim(), _timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        try
        {
            await _storage.DeleteAsync(reservation.FileRelativePath, cancellationToken);
        }
        catch
        {
            await _imageRepository.ReleaseRejectedBytesPurgeAsync(reservation, CancellationToken.None);
            throw;
        }

        await _imageRepository.CompleteRejectedBytesPurgeAsync(reservation, cancellationToken);
        _logger.LogInformation(
            "Purged rejected scene image bytes: ImageId={ImageId}, RequestedBy={RequestedBy}",
            reservation.ImageId,
            requestedBy.Trim());
    }

    public async Task<SceneAsset> PromoteApprovedFrameAsync(
        string groupId,
        string name,
        SceneAssetType type,
        string? associationMetadataJson,
        string? characterProfileId,
        string requestedBy,
        CancellationToken cancellationToken = default)
    {
        Require(groupId, "Production group id");
        Require(name, "Asset name");
        Require(requestedBy, "Promotion actor");
        if (!Enum.IsDefined(type))
            throw new InvalidOperationException("Scene asset type is invalid.");
        ValidateOptionalJson(associationMetadataJson, "Association metadata");

        var group = await _productionRepository.GetAsync(groupId.Trim(), cancellationToken)
            ?? throw new InvalidOperationException($"Production group '{groupId}' was not found.");
        await _sessionGuard.RequireCurrentAsync(group.SessionId, cancellationToken);
        if (string.IsNullOrWhiteSpace(group.CurrentApprovedDecisionId))
            throw new InvalidOperationException($"Production group '{group.Id}' has no current approved frame.");
        var decision = await _productionRepository.GetApprovalDecisionAsync(
            group.CurrentApprovedDecisionId, cancellationToken)
            ?? throw new InvalidOperationException($"Current approval decision '{group.CurrentApprovedDecisionId}' was not found.");
        if (decision.Decision != ApprovedSceneFrameDecisionState.Approved)
            throw new InvalidOperationException($"Approval decision '{decision.Id}' is not Approved.");
        var image = await _imageRepository.GetImageAsync(decision.SceneImageId, cancellationToken)
            ?? throw new InvalidOperationException($"Approved scene image '{decision.SceneImageId}' was not found.");
        if (image.Status != SceneImageStatus.Complete
            || !SceneImageGroupMembership.Contains(group, image)
            || string.IsNullOrWhiteSpace(image.FileRelativePath)
            || string.IsNullOrWhiteSpace(image.Sha256)
            || !string.Equals(image.Sha256, decision.Sha256, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Approved scene image '{image.Id}' must be complete, belong to the group, and exactly match the decision path and checksum.");
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var provenance = JsonSerializer.Serialize(new
        {
            promotedBy = requestedBy.Trim(),
            promotedUtc = now,
            approvalDecisionId = decision.Id,
            approvalVersion = decision.Version,
            decisionUtc = decision.DecisionUtc,
            productionGroupId = group.Id,
            sceneImageId = image.Id,
            image.Operation,
            image.SourceImageId,
            image.ProductionStage,
            image.PromptSnapshot,
            image.ModelIdentifier,
            image.ProviderName,
            image.SettingsJson,
            image.TypedReferenceSnapshotJson,
            group.CatalogueId,
            group.BeatId,
            group.BeatProductionPlanId,
            group.BeatProductionPlanVersion,
            group.MomentSetId,
            group.MomentSetVersion,
            group.MomentId,
            group.MomentEnrichmentId,
            group.MomentEnrichmentRevision
        }, JsonOptions);
        var asset = new SceneAsset
        {
            Name = name.Trim(),
            Kind = SceneAssetKind.PromotedApprovedFrame,
            Status = SceneAssetStatus.Complete,
            Type = type,
            AssociationMetadataJson = string.IsNullOrWhiteSpace(associationMetadataJson) ? null : associationMetadataJson.Trim(),
            CharacterProfileId = string.IsNullOrWhiteSpace(characterProfileId) ? null : characterProfileId.Trim(),
            Prompt = image.PromptSnapshot,
            ModelSnapshotJson = image.SettingsJson,
            FileRelativePath = image.FileRelativePath,
            MediaType = MediaTypeFromPath(image.FileRelativePath),
            Sha256 = image.Sha256,
            SourceApprovalDecisionId = decision.Id,
            SourceSceneImageId = image.Id,
            SourceSha256 = image.Sha256,
            SourceProvenanceJson = provenance,
            CreatedUtc = now,
            CompletedUtc = now,
            UpdatedUtc = now
        };
        await _assetRepository.CreatePromotedAsync(asset, cancellationToken);
        _logger.LogInformation(
            "Promoted approved scene frame: GroupId={GroupId}, DecisionId={DecisionId}, AssetId={AssetId}, RequestedBy={RequestedBy}",
            group.Id,
            decision.Id,
            asset.Id,
            requestedBy.Trim());
        return asset;
    }

    private static void ValidateOptionalJson(string? value, string label)
    {
        if (string.IsNullOrWhiteSpace(value)) return;
        try
        {
            using var _ = JsonDocument.Parse(value);
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException($"{label} must be valid JSON.", exception);
        }
    }

    private static string MediaTypeFromPath(string path)
        => Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".webp" => "image/webp",
            _ => "image/png"
        };

    private static void EnsureGroupMatchesRequest(
        SceneImageProductionGroup group,
        CreateSceneImageProductionGroupRequest request)
    {
        if (!string.Equals(group.SessionId, request.SessionId.Trim(), StringComparison.Ordinal)
            || !string.Equals(group.InteractionId, request.InteractionId.Trim(), StringComparison.Ordinal)
            || !string.Equals(group.CatalogueId, request.CatalogueId.Trim(), StringComparison.Ordinal)
            || !string.Equals(group.BeatId, request.BeatId.Trim(), StringComparison.Ordinal)
            || !string.Equals(group.BeatProductionPlanId, request.BeatProductionPlanId.Trim(), StringComparison.Ordinal)
            || group.BeatProductionPlanVersion != request.BeatProductionPlanVersion
            || !string.Equals(group.MomentSetId, request.MomentSetId.Trim(), StringComparison.Ordinal)
            || group.MomentSetVersion != request.MomentSetVersion
            || !string.Equals(group.MomentId, request.MomentId.Trim(), StringComparison.Ordinal)
            || group.MomentEnrichmentRevision != request.MomentEnrichmentRevision)
        {
            throw new InvalidOperationException(
                $"Current production group '{group.Id}' does not match the requested immutable lineage.");
        }
    }

    private static void Require(string? value, string label)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new InvalidOperationException($"{label} is required.");
    }
}