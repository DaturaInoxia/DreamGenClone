using DreamGenClone.Domain.RolePlay;

namespace DreamGenClone.Application.RolePlay;

/// <summary>
/// SQLite persistence for the app-wide scene asset library. Follows the self-contained repository
/// pattern used by the other scene-image repositories. Assets are free-floating (not scoped to a
/// character) so the same library can back identity packs, locations, and wardrobe packs.
/// </summary>
public interface ISceneAssetRepository
{
    Task<SceneAsset?> GetAsync(string assetId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SceneAsset>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// The character's OWN pose container (B-197), or null when it has not been created yet. Narrow on purpose:
    /// the ensure path asks exactly this question and must not walk the whole library to answer it.
    /// </summary>
    Task<SceneAsset?> GetCharacterPosesContainerAsync(
        string characterProfileId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SceneAsset>> ListByPackAsync(
        string identityPackId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SceneAsset>> ListByCandidateBatchAsync(
        string candidateBatchId, CancellationToken cancellationToken = default);

    Task<SceneAssetImage?> GetImageAsync(
        string imageId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SceneAssetImage>> ListImagesAsync(
        string assetId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SceneAssetImage>> ListImagesByCandidateBatchAsync(
        string candidateBatchId, CancellationToken cancellationToken = default);

    Task UpsertImageAsync(
        SceneAssetImage image, CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes a compiled prompt onto an image row that already exists, with the compiler that authored it.
    /// </summary>
    /// <remarks>
    /// Needed because <see cref="UpsertImageAsync"/> never updates <c>Prompt</c> (a prompt is what an image WAS made
    /// from, so an ordinary upsert must not rewrite it). The wardrobe tab relies on the distinction: it creates the row
    /// the moment the operator asks for an image — so there is something to see, and something to attach a failure to -
    /// and the prompt-drafting job fills the text in afterwards.
    /// </remarks>
    Task SetImagePromptAsync(
        string imageId,
        string prompt,
        string promptCompilerId,
        string? negativePrompt,
        string? associationMetadataJson,
        CancellationToken cancellationToken = default);

    Task SetImageCandidateDecisionAsync(
        string imageId,
        SceneAssetCandidateDecision decision,
        string? notes,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Replaces an image's tag list. The ONE writer of <c>TagsJson</c>, called by the tag editor; the completion step
    /// uses <see cref="AddImageTagsAsync"/> so it cannot erase a tag that was added while the render ran.
    ///
    /// <para>
    /// A narrow UPDATE rather than an upsert, for the same reason <see cref="SetImagePromptAsync"/> is: tags are
    /// edited by hand, and an ordinary save of the image row must not be able to overwrite them. Tags are supplied
    /// already in catalog shape (<c>prefix:value</c>) by <c>ImageTagCatalog</c>, which owns the vocabulary and the
    /// normalization — this layer stores the list and does not decide what a tag means.
    /// </para>
    /// </summary>
    Task SetImageTagsAsync(
        string imageId,
        IReadOnlyList<string> tags,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// ADDS tags to an image, keeping the ones it already carries, and returns the resulting list.
    ///
    /// <para>
    /// This is what a completed render calls. Tags are the one field on an image that can be edited while a render is
    /// still running — the row exists from the moment it is queued — so the completion step unions rather than
    /// replaces: a render that overwrote the list would silently delete a tag an operator had just added, and a tag is
    /// exactly the kind of fact nobody notices going missing.
    /// </para>
    /// </summary>
    Task<IReadOnlyList<string>> AddImageTagsAsync(
        string imageId,
        IReadOnlyList<string> tags,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Sets the operator-entered name of an image and returns the updated row. The ONE writer of <c>DisplayName</c>.
    ///
    /// <para>
    /// A narrow UPDATE rather than an upsert, for the same reason <see cref="SetImageTagsAsync"/> is: the name is
    /// typed by a person, and every other save of the image row (a render completing, an edit stage writing back the
    /// row it produced) must not be able to erase it. A blank name is refused — an unnamed accepted location image is
    /// the state the column exists to prevent, so no path produces one.
    /// </para>
    ///
    /// <para>
    /// Implemented by <c>SceneAssetRepository</c>. The default REFUSES loudly rather than doing nothing, so a store
    /// that cannot honour a naming request says so instead of appearing to succeed.
    /// </para>
    /// </summary>
    Task<SceneAssetImage> SetImageDisplayNameAsync(
        string imageId,
        string displayName,
        CancellationToken cancellationToken = default)
        => throw new NotSupportedException(
            $"'{nameof(SetImageDisplayNameAsync)}' is not implemented by {GetType().Name}, so this image cannot be named.");

    /// <summary>
    /// Writes a location node's kind, RP narrative and fixed path-hint bitmask (B-168). The ONE writer of those three
    /// columns, so an ordinary asset upsert cannot erase text an operator wrote.
    /// </summary>
    Task<SceneAsset> SetLocationNodeAsync(
        string assetId,
        LocationNodeKind nodeKind,
        string? narrativeDescription,
        LocationPathHint pathHints,
        CancellationToken cancellationToken = default)
        => throw new NotSupportedException(
            $"'{nameof(SetLocationNodeAsync)}' is not implemented by {GetType().Name}, so this asset cannot be saved as a location node.");

    /// <summary>
    /// Writes (or clears, when both texts are blank) a location node's hidden-voyeur vantage text (B-168). The ONE
    /// writer of the two voyeur text columns.
    /// </summary>
    Task<SceneAsset> SetVoyeurVariantAsync(
        string assetId,
        string? narrativeDescription,
        string? imagePrompt,
        CancellationToken cancellationToken = default)
        => throw new NotSupportedException(
            $"'{nameof(SetVoyeurVariantAsync)}' is not implemented by {GetType().Name}, so this asset has no voyeur variant to save.");

    /// <summary>
    /// Writes a WARDROBE item's RP prose and fixed garment-hint bitmask (B-196). The ONE writer of the wardrobe
    /// authoring columns, so an ordinary asset upsert cannot erase text an operator wrote.
    /// </summary>
    Task<SceneAsset> SetWardrobeAuthoringAsync(
        string assetId,
        string? narrativeDescription,
        WardrobeGarmentHint? wardrobeHints,
        CancellationToken cancellationToken = default)
        => throw new NotSupportedException(
            $"'{nameof(SetWardrobeAuthoringAsync)}' is not implemented by {GetType().Name}, so this wardrobe item's prose and hints cannot be saved.");

    /// <summary>Sets a node's manual order among its siblings (B-168). A narrow UPDATE, so an unrelated save cannot
    /// lose an operator's ordering.</summary>
    Task SetSortOrderAsync(
        string assetId,
        int? sortOrder,
        CancellationToken cancellationToken = default)
        => throw new NotSupportedException(
            $"'{nameof(SetSortOrderAsync)}' is not implemented by {GetType().Name}, so this asset's order cannot be saved.");

    /// <summary>
    /// Writes the explicit Drama-location metadata for one asset (Drama location bridge): inclusion, stable Drama id,
    /// 0–100 privacy, a JSON array of adjacent Drama ids and — since operator ruling B (2026-11-30) — the six place
    /// affordances and the owner role, which make the asset row the single author of a Drama place. A narrow UPDATE,
    /// so an operator's Drama values are not erased by an unrelated asset save.
    /// </summary>
    Task SetDramaLocationMetadataAsync(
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
        => throw new NotSupportedException(
            $"'{nameof(SetDramaLocationMetadataAsync)}' is not implemented by {GetType().Name}, so this asset's Drama metadata cannot be saved.");

    /// <summary>
    /// D-239 (2026-12-08): writes one place's authored room graph — the cover zones, vantages and sightlines as JSON.
    /// A narrow UPDATE, for the same reason as <see cref="SetDramaLocationMetadataAsync"/>: the room graph is the
    /// operator's authored geometry and an unrelated asset save must not erase it. All three parts are written together
    /// or not at all (null clears them); half a graph is refused by name here as it is by the projection and the pack
    /// validator.
    /// </summary>
    Task SetDramaRoomGraphAsync(
        string assetId,
        string? dramaCoverJson,
        string? dramaVantagesJson,
        string? dramaSightlinesJson,
        CancellationToken cancellationToken = default)
        => throw new NotSupportedException(
            $"'{nameof(SetDramaRoomGraphAsync)}' is not implemented by {GetType().Name}, so this asset's room graph cannot be saved.");

    /// <summary>
    /// D-263 (2026-12-08): writes one place's encounter risk and its authored reason. A narrow UPDATE for the same
    /// reason as the room graph: the risk is an authored gameplay value and an unrelated asset save must not erase it.
    /// The value is 0..100 (0 = explainable, 100 = unexplainable); null clears it.
    /// </summary>
    Task SetEncounterRiskAsync(
        string assetId,
        int? encounterRisk,
        string? riskNote,
        CancellationToken cancellationToken = default)
        => throw new NotSupportedException(
            $"'{nameof(SetEncounterRiskAsync)}' is not implemented by {GetType().Name}, so this asset's encounter risk cannot be saved.");

    /// <summary>Moves every image of one asset to another, keeping the images' identity, approval and version (B-168
    /// merge). Returns how many images moved.</summary>
    Task<int> ReassignImagesAsync(
        string fromAssetId,
        string toAssetId,
        CancellationToken cancellationToken = default)
        => throw new NotSupportedException(
            $"'{nameof(ReassignImagesAsync)}' is not implemented by {GetType().Name}, so these images cannot be moved.");

    /// <summary>
    /// Corrects a location container's name, prompt and parent with a NARROW UPDATE (B-168).
    ///
    /// <para>
    /// Deliberately not <see cref="UpsertAsync"/>: that is INSERT OR REPLACE, which DELETES the row and so trips the
    /// <c>SceneAssetImages.AssetId</c> foreign key on any container that has images. Renaming or reparenting a
    /// container must not delete and recreate it.
    /// </para>
    /// </summary>
    Task<SceneAsset> UpdateLocationContainerAsync(
        string assetId,
        string name,
        string? prompt,
        string? parentAssetId,
        CancellationToken cancellationToken = default)
        => throw new NotSupportedException(
            $"'{nameof(UpdateLocationContainerAsync)}' is not implemented by {GetType().Name}, so this container cannot be updated.");

    /// <summary>Reclassifies an asset's TYPE (B-168 maintenance), so an asset can move between the tree's type groups.</summary>
    Task<SceneAsset> SetTypeAsync(
        string assetId,
        SceneAssetType type,
        CancellationToken cancellationToken = default)
        => throw new NotSupportedException(
            $"'{nameof(SetTypeAsync)}' is not implemented by {GetType().Name}, so this asset's type cannot be changed.");

    /// <summary>
    /// Every image whose tag list matches ALL of <paramref name="tagTerms"/>, newest first.
    ///
    /// <para>
    /// Each term is matched against the tag VALUE, not the raw JSON text, by the same two shapes the client-side
    /// filter applies (value starts with the word, or the word is a complete dash-segment of it), and the terms are
    /// ANDed: an image is a hit only when EVERY word matches at least one of its tags, so "kneeling left" narrows to
    /// the images that are both. The caller splits and normalizes what the operator typed (see
    /// <c>ImageTagCatalog.SplitSearchTerms</c>). An empty term list yields nothing rather than the whole library — a
    /// search that returns everything when asked for nothing is a list, not a search.
    /// </para>
    /// </summary>
    Task<IReadOnlyList<SceneAssetImage>> SearchImagesByTagAsync(
        IReadOnlyList<string> tagTerms,
        int maxResults = 200,
        CancellationToken cancellationToken = default);

    Task DeleteImageAsync(string imageId, CancellationToken cancellationToken = default);

    Task<SceneAssetImage> ApproveImageForProductionAsync(
        string imageId,
        string sourceProvenanceJson,
        SceneAssetConsentState consentState,
        SceneAssetLicenseState licenseState,
        string licenseLabel,
        SceneAssetApprovedUseScope approvedUseScope,
        string contentPolicyKey,
        string compatibilityMetadataJson,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The inverse of <see cref="ApproveImageForProductionAsync"/>: takes an image back out of production so it stops
    /// being offered as a reference and becomes deletable again. Approval is what a reference picker reads and what
    /// blocks <see cref="DeleteImageAsync"/>, so without this an image approved by mistake could never be removed.
    ///
    /// <para>
    /// Implemented by <c>SceneAssetRepository</c>. The default REFUSES loudly rather than doing nothing, so a store
    /// that cannot honour the request says so instead of appearing to have taken the image out of production.
    /// </para>
    /// </summary>
    Task<SceneAssetImage> RevokeImageApprovalAsync(
        string imageId,
        CancellationToken cancellationToken = default)
        => throw new NotSupportedException(
            $"'{nameof(RevokeImageApprovalAsync)}' is not implemented by {GetType().Name}, so this image cannot be taken out of production.");

    /// <summary>Insert a new asset or update mutable fields (status, file metadata, error).</summary>
    Task UpsertAsync(SceneAsset asset, CancellationToken cancellationToken = default);

    Task UpdateCandidateFieldsAsync(
        string assetId,
        string? candidateBatchId,
        SceneAssetCandidateDecision? candidateDecision,
        string? candidateNotes,
        string? candidateSourceAssetId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Renames an asset. The name is the ONLY field the asset workspace lets an operator set directly: everything else
    /// about an asset is produced by a render or set by an approval, and a delete is irreversible.
    /// </summary>
    Task RenameAsync(string assetId, string name, CancellationToken cancellationToken = default);

    Task<SceneAsset> ApproveForProductionAsync(
        string assetId,
        string sourceProvenanceJson,
        SceneAssetConsentState consentState,
        SceneAssetLicenseState licenseState,
        string licenseLabel,
        SceneAssetApprovedUseScope approvedUseScope,
        string contentPolicyKey,
        string compatibilityMetadataJson,
        CancellationToken cancellationToken = default);

    Task CreatePromotedAsync(SceneAsset asset, CancellationToken cancellationToken = default);

    Task DeleteAsync(string assetId, CancellationToken cancellationToken = default);

    /// <summary>Count assets that reference a file path (delete guard for shared files).</summary>
    Task<int> CountByFilePathAsync(string fileRelativePath, CancellationToken cancellationToken = default);
}
