using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Editing;

namespace DreamGenClone.Web.Application.RolePlay;

/// <summary>
/// Optional pose conditioning for a generated asset image: which VERIFIED stance skeleton drives the render, and how
/// strongly. Only the stances in <see cref="BodyStanceSkeletons.Available"/> are accepted — the rest are poses this
/// stack has measured the model re-posing, so conditioning on one would not hold.
/// </summary>
public sealed record SceneAssetPoseConditioning(BodyReferenceStance Stance, double Strength);

/// <summary>
/// What one Playground import did (B-197): the copies it made, the sources skipped because they were already
/// imported into the target, and the sources that could not be copied (not Complete). The counts are what the
/// Poses tab's report line shows, so an operator can tell a fresh import from a no-op re-import.
/// </summary>
public sealed record PlaygroundImportReport(
    int Imported,
    int AlreadyImported,
    int NotComplete);

/// <summary>/// The approved identity reference a generated asset image is conditioned on. The caller resolves and validates the
/// pack; the render path re-reads BOTH the pack and the asset before using them, so an image can never be conditioned
/// on a reference that was unapproved, superseded or deleted in between the queue and the render.
/// </summary>
public sealed record SceneAssetIdentityConditioning(string PackId, string FaceAssetId);

/// <summary>
/// The approved BODY reference a generated asset image is conditioned on, so the character's BUILD travels with
/// the render instead of being left to the model. The caller resolves it from the cell's own rule (the coverage
/// plan already records the body slot and the state per cell) and the render path re-reads the pack and the
/// asset before using it, exactly as the face reference does.
///
/// It is a SECOND reference, not a replacement: it conditions on an approved full-body image whose clothing
/// state matches the cell, because a reference IMAGE carries its state with it (measured 2026-09-23 — a
/// bare-shouldered reference made a clothed render come out unclothed).
///
/// Only a model that carries references natively (its own reference slots, e.g. Qwen-Image-2.1) can take it. A
/// model whose identity travels through a single-slot graph (IP-Adapter / PuLID) refuses the render by name
/// rather than dropping the second reference silently.
/// </summary>
public sealed record SceneAssetBodyReferenceConditioning(string PackId, string BodyAssetId);

/// <summary>
/// A canonical body angle asked for as a RENDER rather than as an edit: the accepted body image supplies the build
/// and the committed angle skeleton supplies the turn (measured 2026-09-23 — cases body-angle-*, runbook
/// <c>specs/image-generator-tests/qwen-21-native-reference/RUNBOOK.md</c>). The source is named by IMAGE id: the
/// render path re-reads the image and its bytes, so a source that was deleted between the queue and the render fails
/// the render instead of quietly rendering from something else.
///
/// Measured, not assumed: without the accepted body the model invents a different build, and adding the face
/// reference on top changes nothing (mean absolute pixel difference 2.89/255).
/// </summary>
public sealed record SceneAssetBodyAngleConditioning(SceneImageReferenceBodyView View, string SourceImageId);

/// <summary>
/// Everything a generated asset image needs beyond its prompt, model and size.
///
/// ONE object rather than a growing list of optional parameters: the negative, the compiler provenance and the two
/// conditionings travel as a set, and a positional list made every addition a change to every caller and every test
/// double — three times over in one session.
/// </summary>
public sealed record SceneAssetImageGenerationOptions
{
    /// <summary>
    /// Null when no compiler authored the prompt (the render path compiles the description instead). The EMPTY string
    /// means the author deliberately chose an empty negative — a different fact from "there is none".
    /// </summary>
    public string? NegativePrompt { get; init; }

    /// <summary>The compiler that authored the prompt, or null when it is still a semantic description.</summary>
    public string? PromptCompilerId { get; init; }

    /// <summary>
    /// What the OPERATOR typed as the description, when they typed one, or null when the prompt box itself is what they
    /// wrote.
    ///
    /// <para>
    /// It is a separate fact from the prompt because a compiled prompt is not a description: once the compiler has
    /// authored the text, the image's own description - the words the operator would recognise as theirs - exists
    /// nowhere else. Recorded so the studio hands it BACK to "Your input" instead of showing them the generated prompt.
    /// </para>
    /// </summary>
    public string? UserInput { get; init; }

    public SceneAssetPoseConditioning? Pose { get; init; }

    /// <summary>
    /// A POSE LIBRARY preset whose own skeleton conditions this render, or null when the pose (if any) comes from a
    /// stance. Separate from <see cref="Pose"/> on purpose: a stance is a canonical body pose the body card owns and
    /// the provider verified; a preset is a named skeleton an operator picked, whose artifact is the file the pose
    /// proofs used (B-130 §020). Exactly one of the two may be set - both is a duplicate pose channel and fails.
    /// </summary>
    public string? PosePresetId { get; init; }

    /// <summary>The preset's skeleton path, recorded for provenance. The handler resolves the BYTES from
    /// <see cref="PosePresetId"/>, so a stale path cannot make the render read a different file than the preset.</summary>
    public string? PoseSkeletonRelativePath { get; init; }

    public SceneAssetIdentityConditioning? Identity { get; init; }

    /// <summary>
    /// The approved body reference the character's build comes from, or null for a render that does not condition
    /// on one. Carried beside <see cref="Identity"/> rather than inside it: a cell can legitimately need the body
    /// without a face (a view from directly behind has no face in frame) and the two travel to different slots.
    /// </summary>
    public SceneAssetBodyReferenceConditioning? BodyReference { get; init; }

    /// <summary>A canonical angle rendered from an accepted body image, or null for a render that starts from text.</summary>
    public SceneAssetBodyAngleConditioning? BodyAngle { get; init; }

    /// <summary>
    /// The sampler seed to render with, or null to draw a fresh one. Null asks for a NEW result; a pinned value asks
    /// for a repeatable one. Whichever is used is recorded on the image, so a result worth keeping can be reproduced
    /// after the fact even when it was discovered by accident.
    /// </summary>
    public long? Seed { get; init; }

    /// <summary>
    /// The character LoRA(s) this render selects, or null for none. They travel on the resolved MODEL, which is the
    /// same channel the studio's render uses, so the ComfyUI client injects one LoraLoader chain either way and the two
    /// paths cannot disagree about which LoRAs a render carried.
    /// </summary>
    public IReadOnlyList<DreamGenClone.Web.Application.RolePlay.Models.SceneImageCharacterLoraSelection>? CharacterLoras { get; init; }

    /// <summary>
    /// The NON-IDENTITY scene LoRA(s) this render selects (unlock / act / anatomy / style), or null for none.
    ///
    /// <para>
    /// Siblings of <see cref="CharacterLoras"/>, not a replacement, and applied through the same channel: they travel
    /// on the resolved MODEL, so the ComfyUI client chains scene LoRAs FIRST and character identity LoRAs last
    /// whatever surface asked for them. This is the asset/Playground path's counterpart of
    /// <c>SceneImageStudioSettings.SceneLoras</c> — without it, a catalog run could not apply the unlock or the act
    /// LoKr a cell needs, and the operator had no way to say so (B-140 T1.3).
    /// </para>
    /// </summary>
    public IReadOnlyList<DreamGenClone.Web.Application.RolePlay.Models.SceneImageLoraSelection>? SceneLoras { get; init; }

    /// <summary>
    /// The lighting / expression presets this render applied, each with the clause that reached the prompt, or null
    /// for a render that applied none.
    ///
    /// <para>
    /// Recorded so the image's own row answers "which preset lit this, and what did it say" (B-140 D4), and so the
    /// round-trip can RESELECT the preset in the picker instead of leaving the panel showing none for an image that was
    /// visibly lit by one. Empty is the configured "no preset" state and is recorded as such.
    /// </para>
    /// </summary>
    public IReadOnlyList<DreamGenClone.Web.Application.RolePlay.Models.AppliedImagePreset>? AppliedPresets { get; init; }

    /// <summary>
    /// The OPERATOR-facing name the image is born with, or null to leave it unnamed (the older labelling). A caller
    /// that knows what the image stands for — a pose-suite run naming each render by its character, the pose's
    /// attributes and the pose — states it here, so the name is written with the row rather than renamed after the
    /// fact.
    /// </summary>
    public string? DisplayName { get; init; }

    /// <summary>
    /// Tags the CALLER states about this render, in catalog shape (<c>prefix:value</c>) — the character's display name,
    /// the suite cell or catalog position it stands for, the wardrobe and location that were picked, a sex position the
    /// operator typed.
    ///
    /// <para>
    /// These travel from the caller because they are facts only the caller has: the render knows the ids it was given,
    /// not the names the operator chose from a picker. The render DERIVES the rest of the tags from what it resolved
    /// (pose metadata, scene LoRAs, applied presets, model) and unions the two lists, so nothing is tagged twice and
    /// nothing the caller stated is lost.
    /// </para>
    /// </summary>
    public IReadOnlyList<string>? DeclaredTags { get; init; }
}

/// <summary>/// Orchestration surface for the app-wide asset library (Asset Studio). Creates assets by prompt or
/// upload, enqueues Qwen edits and the special profile-pack function, and provides list/view/
/// download/delete operations. The UI talks to this service, never to the repository or storage.
/// </summary>
public interface ISceneAssetService
{
    Task<SceneAsset> CreateAssetAsync(
        string name,
        SceneAssetType type,
        string? characterProfileId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a location container carrying an optional hierarchy (<paramref name="parentAssetId"/>) and
    /// scenario-location mapping (<paramref name="scenarioId"/> / <paramref name="scenarioLocationId"/>). The
    /// description is stored on the container's <c>Prompt</c> so its studio shows it as the editable starting text.
    ///
    /// <para>
    /// The scenario is what creates the world container and every scenario-location container underneath it; the
    /// production studio creates the spot container from a moment. One creator for both, so the hierarchy and the
    /// mapping are written the same way wherever a container is born.
    /// </para>
    /// </summary>
    Task<SceneAsset> CreateLocationContainerAsync(
        string name,
        string description,
        string? scenarioId,
        string? scenarioLocationId,
        string? parentAssetId,
        CancellationToken cancellationToken = default)
        => throw new NotSupportedException(
            $"'{nameof(CreateLocationContainerAsync)}' is not implemented by {GetType().Name}.");

    /// <summary>
    /// The character's OWN pose container (B-197) — created on first use, always the same one afterwards. The Poses
    /// tab addresses its images through this container, which is a real asset so the whole existing image loop
    /// (storage, tags, the generation job handler) serves it. <paramref name="characterName"/> names the container
    /// at creation ("<character> poses") and is ignored once it exists.
    /// </summary>
    Task<SceneAsset> EnsureCharacterPosesContainerAsync(
        string characterProfileId,
        string characterName,
        CancellationToken cancellationToken = default)
        => throw new NotSupportedException(
            $"'{nameof(EnsureCharacterPosesContainerAsync)}' is not implemented by {GetType().Name}.");

    /// <summary>
    /// Imports COPIES of a Playground container's completed images into a target container (B-197). Each copy is a
    /// NEW row pointing at a NEW file — the source container can be deleted without touching the copies — and the
    /// import is idempotent: a source already imported into the target is skipped, so re-importing the same
    /// container adds only what is new.
    /// </summary>
    Task<PlaygroundImportReport> ImportPlaygroundImagesAsync(
        string sourceAssetId,
        string targetAssetId,
        CancellationToken cancellationToken = default)
        => throw new NotSupportedException(
            $"'{nameof(ImportPlaygroundImagesAsync)}' is not implemented by {GetType().Name}.");

    /// <summary>
    /// Corrects an existing location container's name, description and parent — what a scenario save does when a
    /// location was renamed or re-parented. Refused on a production-approved container, which is immutable.
    /// </summary>
    Task<SceneAsset> UpdateLocationContainerAsync(
        string assetId,
        string name,
        string? description,
        string? parentAssetId,
        CancellationToken cancellationToken = default)
        => throw new NotSupportedException(
            $"'{nameof(UpdateLocationContainerAsync)}' is not implemented by {GetType().Name}.");

    Task<SceneAssetImage> AddGeneratedImageAsync(
        string assetId,
        string prompt,
        string modelId,
        string imageSize,
        CancellationToken cancellationToken = default,
        IReadOnlyList<ReferenceApplicationSelection>? referenceApplications = null,
        string? candidateBatchId = null,
        SceneAssetImageGenerationOptions? options = null);

    Task<SceneAssetImage> AddUploadedImageAsync(
        string assetId,
        string fileName,
        Stream content,
        CancellationToken cancellationToken = default,
        string? candidateBatchId = null);

    /// <summary>
    /// Store an image produced from another image by a deterministic, in-process operation (no model), with the
    /// operation and the source's checksum recorded in the image's own provenance. The image is Complete when
    /// this returns: the bytes are already in hand, so nothing is queued. A model-backed operation belongs on
    /// the queue instead.
    /// </summary>
    Task<SceneAssetImage> AddDerivedImageAsync(
        string assetId,
        string sourceImageId,
        MediaEditOperationKind operation,
        string fileName,
        Stream content,
        CancellationToken cancellationToken = default,
        string? candidateBatchId = null);

    Task<SceneAssetImage> EnqueueImageEditAsync(
        string assetId,
        string sourceImageId,
        string editPrompt,
        string modelId,
        CancellationToken cancellationToken = default,
        string? candidateBatchId = null,
        IReadOnlyList<ReferenceApplicationSelection>? referenceApplications = null);

    Task<IReadOnlyList<SceneAssetImage>> ListImagesAsync(
        string assetId, CancellationToken cancellationToken = default);

    Task<SceneAssetImage?> GetImageAsync(
        string imageId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Names an image, or renames one. Returns the updated row.
    ///
    /// <para>
    /// The name is what a reference picker shows, so it is how an operator tells one accepted image of a location
    /// from another. Required before a location image can be approved for production; a blank name is refused here
    /// and again at the data boundary.
    /// </para>
    ///
    /// <para>
    /// Implemented by <c>SceneAssetService</c>. The default REFUSES loudly rather than doing nothing, so an
    /// implementer that cannot honour a naming request says so instead of appearing to succeed: a silent no-op here
    /// would leave an operator believing an image was named when it was not.
    /// </para>
    /// </summary>
    Task<SceneAssetImage> SetImageDisplayNameAsync(
        string imageId,
        string displayName,
        CancellationToken cancellationToken = default)
        => throw new NotSupportedException(
            $"'{nameof(SetImageDisplayNameAsync)}' is not implemented by {GetType().Name}, so this image cannot be named.");

    /// <summary>
    /// Writes a location node's kind, RP narrative and fixed path-hint bitmask (B-168). Implemented by
    /// <c>SceneAssetService</c>; the default refuses loudly.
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
    /// Writes (or clears, when both texts are blank) a location node's hidden-voyeur vantage text (B-168).
    /// Implemented by <c>SceneAssetService</c>; the default refuses loudly.
    /// </summary>
    Task<SceneAsset> SetVoyeurVariantAsync(
        string assetId,
        string? narrativeDescription,
        string? imagePrompt,
        CancellationToken cancellationToken = default)
        => throw new NotSupportedException(
            $"'{nameof(SetVoyeurVariantAsync)}' is not implemented by {GetType().Name}, so this asset has no voyeur variant to save.");

    /// <summary>
    /// Writes a WARDROBE item's RP prose and fixed garment-hint bitmask (B-196). Implemented by
    /// <c>SceneAssetService</c>; the default refuses loudly.
    /// </summary>
    Task<SceneAsset> SetWardrobeAuthoringAsync(
        string assetId,
        string? narrativeDescription,
        WardrobeGarmentHint? wardrobeHints,
        CancellationToken cancellationToken = default)
        => throw new NotSupportedException(
            $"'{nameof(SetWardrobeAuthoringAsync)}' is not implemented by {GetType().Name}, so this wardrobe item's prose and hints cannot be saved.");

    /// <summary>Sets a node's manual order among its siblings (B-168). Implemented by <c>SceneAssetService</c>.</summary>
    Task SetSortOrderAsync(
        string assetId,
        int? sortOrder,
        CancellationToken cancellationToken = default)
        => throw new NotSupportedException(
            $"'{nameof(SetSortOrderAsync)}' is not implemented by {GetType().Name}, so this asset's order cannot be saved.");

    /// <summary>
    /// Writes the explicit Drama-location metadata for one location node: inclusion, stable Drama id, 0–100 privacy,
    /// a JSON array of adjacent Drama ids and — since operator ruling B (2026-11-30) — the six place affordances
    /// (surfaces, undress limit, facilities, sound, walk-in, opportunity) and the owner role. The shape is the
    /// projection's input; missing values are real states (null) resolved by the projection rules, never invented
    /// here — a Drama-included place that is missing one fails the projection by name.
    /// </summary>
    Task<SceneAsset> SetDramaLocationMetadataAsync(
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
    /// D-239 (B-200): writes one place's authored room graph — the cover zones, vantages and sightlines as typed
    /// lists. The service owns validation (the shared <c>PayloadSchemaValidator.ValidateRoomGraph</c> rule set) and
    /// canonical serialization, so an invalid graph cannot be written through a different caller. All three parts are
    /// written together or not at all (null clears them); an empty list is a real authored value (<c>[]</c>).
    /// </summary>
    Task<SceneAsset> SetDramaRoomGraphAsync(
        string assetId,
        IReadOnlyList<DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.CoverZone>? coverZones,
        IReadOnlyList<DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.Vantage>? vantages,
        IReadOnlyList<DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.Sightline>? sightlines,
        CancellationToken cancellationToken = default)
        => throw new NotSupportedException(
            $"'{nameof(SetDramaRoomGraphAsync)}' is not implemented by {GetType().Name}, so this asset's room graph cannot be saved.");

    /// <summary>
    /// D-263 (B-200): writes one place's encounter risk (0..100; null clears it) and its authored reason. A blank
    /// note is stored as null; a null risk clears the note too (the note is the risk's reason, not a standalone
    /// field). Out-of-range values are refused by name, never coerced or defaulted.
    /// </summary>
    Task<SceneAsset> SetEncounterRiskAsync(
        string assetId,
        int? encounterRisk,
        string? riskNote,
        CancellationToken cancellationToken = default)
        => throw new NotSupportedException(
            $"'{nameof(SetEncounterRiskAsync)}' is not implemented by {GetType().Name}, so this asset's encounter risk cannot be saved.");

    /// <summary>Moves every image of one asset to another, keeping the images' identity and approval (B-168 merge).</summary>
    Task<int> ReassignImagesAsync(
        string fromAssetId,
        string toAssetId,
        CancellationToken cancellationToken = default)
        => throw new NotSupportedException(
            $"'{nameof(ReassignImagesAsync)}' is not implemented by {GetType().Name}, so these images cannot be moved.");

    /// <summary>Reclassifies an asset's TYPE (B-168), so an asset can move between the tree's type groups.</summary>
    Task<SceneAsset> SetAssetTypeAsync(
        string assetId,
        SceneAssetType type,
        CancellationToken cancellationToken = default)
        => throw new NotSupportedException(
            $"'{nameof(SetAssetTypeAsync)}' is not implemented by {GetType().Name}, so this asset's type cannot be changed.");

    Task<IReadOnlyList<SceneAssetImage>> ListImagesByCandidateBatchAsync(
        string candidateBatchId, CancellationToken cancellationToken = default);

    Task SetImageCandidateDecisionAsync(
        string imageId,
        SceneAssetCandidateDecision decision,
        string? notes,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Store an image's eye-gate result on that image (B-121 note 001). The verdict describes the image,
    /// so it is written beside the image's own metadata rather than on the build that produced it.
    /// </summary>
    Task SetImageValidationResultAsync(
        string imageId,
        string? validationResultJson,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Store the front-pipeline steps that produced an image (B-121 note 002). Like the validation result,
    /// this describes the image itself, so it is written beside the image rather than on the build.
    /// </summary>
    Task SetImagePipelineStepsAsync(
        string imageId,
        string? pipelineStepsJson,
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
    /// being offered as a reference and becomes deletable again.
    ///
    /// <para>
    /// Implemented by <c>SceneAssetService</c>. The default REFUSES loudly rather than doing nothing: a silent no-op
    /// here would leave an operator believing a wrongly-approved image had been withdrawn while the pickers kept
    /// offering it and the delete kept failing.
    /// </para>
    /// </summary>
    Task<SceneAssetImage> RevokeImageApprovalAsync(
        string imageId,
        CancellationToken cancellationToken = default)
        => throw new NotSupportedException(
            $"'{nameof(RevokeImageApprovalAsync)}' is not implemented by {GetType().Name}, so this image cannot be taken out of production.");

    Task<(SceneAsset Asset, SceneAssetImage Image, Stream Stream)> OpenImageForDownloadAsync(
        string imageId, CancellationToken cancellationToken = default);

    Task<SceneAsset> CreateFromPromptAsync(
        string name,
        string prompt,
        SceneAssetType type,
        string modelId,
        string imageSize,
        string? candidateBatchId = null,
        CancellationToken cancellationToken = default);

    Task<SceneAsset> CreateFromUploadAsync(
        string name,
        SceneAssetType type,
        string fileName,
        Stream content,
        CancellationToken cancellationToken = default);

    Task<SceneAsset> EnqueueEditAsync(
        string sourceAssetId,
        string name,
        string editPrompt,
        string modelId,
        CancellationToken cancellationToken = default);

    Task EnqueueProfilePackAsync(SceneAssetProfilePackJobPayload payload, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SceneAsset>> ListAssetsAsync(CancellationToken cancellationToken = default);

    Task<SceneAsset?> GetAssetAsync(string assetId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SceneAsset>> ListAssetsByPackAsync(
        string identityPackId, CancellationToken cancellationToken = default);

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

    /// <summary>Open a complete asset's stored bytes for viewing/downloading.</summary>
    Task<(SceneAsset Asset, Stream Stream)> OpenForDownloadAsync(
        string assetId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Renames an asset (a run container, a wardrobe item, a location …) and returns the stored row.
    ///
    /// <para>
    /// The name is the only thing about an asset an operator can change by typing: status, approval, version and
    /// checksum are all produced. A blank name is refused rather than accepted as an empty label, because an unnamed
    /// container is unreadable once there are several - the same reason a run refuses to start without a run name.
    /// </para>
    /// </summary>
    Task<SceneAsset> RenameAssetAsync(string assetId, string name, CancellationToken cancellationToken = default);

    Task DeleteAssetAsync(string assetId, CancellationToken cancellationToken = default);
}
