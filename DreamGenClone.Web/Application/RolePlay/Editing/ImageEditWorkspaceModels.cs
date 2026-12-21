using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Models;

namespace DreamGenClone.Web.Application.RolePlay.Editing;

/// <summary>
/// Which store an editable image belongs to. The edit workspace treats both stores through
/// <see cref="IImageEditWorkspaceService"/>; the kind only selects the adapter.
/// </summary>
public enum ImageEditSubjectKind
{
    SceneImage = 0,
    AssetImage = 1
}

/// <summary>
/// Identifies the image being edited, plus whatever routing context its store needs.
/// </summary>
public sealed record ImageEditSubject(
    ImageEditSubjectKind Kind,
    string ImageId,
    string? AssetId = null,
    string? SessionId = null,
    string? InteractionId = null,
    string? CandidateBatchId = null)
{
    public static ImageEditSubject ForSceneImage(string sessionId, string interactionId, string imageId)
        => new(ImageEditSubjectKind.SceneImage, imageId, SessionId: sessionId, InteractionId: interactionId);

    public static ImageEditSubject ForAssetImage(string assetId, string imageId)
        => new(ImageEditSubjectKind.AssetImage, imageId, AssetId: assetId);
}

/// <summary>The image the edit starts from.</summary>
/// <param name="ImageSize">
/// The size the image is DISPLAYED at, as "width x height" — the encoded size with the EXIF orientation applied.
/// The crop preview and the crop window are measured in this frame because it is the frame the browser draws and
/// the operator drags in; the row's stored size stays the encoded size.
/// </param>
public sealed record ImageEditSource(
    string ImageId,
    string FileRelativePath,
    string? ImageSize,
    string StatusText,
    bool IsComplete);

/// <summary>A durable edit session for one source image.</summary>
public sealed record ImageEditSessionView(
    string Id,
    string StatusText,
    bool IsCompleted,
    string? DescriptionText,
    string SourceImageSha256);

/// <summary>One prompt-compilation attempt against a session.</summary>
public sealed record ImageEditAttemptView(
    string Id,
    string StatusText,
    string? ParsedResultJson,
    string? Error,
    bool IsInFlight,
    bool IsFailed);

/// <summary>One stored prompt revision (compiler output or user edit).</summary>
public sealed record ImageEditRevisionView(string Id, int Ordinal, string Prompt, string PromptSha256, bool IsUserEdited);

/// <summary>The rendered result of an edit.</summary>
public sealed record ImageEditResultView(
    string ImageId,
    string? FileRelativePath,
    string StatusText,
    bool IsComplete,
    bool IsInFlight,
    string? ErrorMessage);

/// <summary>One image in the source's derived lineage chain.</summary>
public sealed record ImageEditLineageItem(
    string ImageId,
    string FileRelativePath,
    string StatusText,
    bool IsComplete,
    bool IsEdit,
    string? PromptSnapshot,
    DateTime CreatedUtc);

/// <summary>Everything the workspace hands to the adapter to run one edit.</summary>
public sealed record ImageEditRunRequest(
    ImageEditSubject Subject,
    string SessionId,
    string AttemptId,
    string RevisionId,
    string SourceImageSha256,
    string PromptSha256,
    string EditorModelId,
    IReadOnlyList<ReferenceApplicationSelection> ReferenceApplications,
    /// <summary>
    /// The rectangle the operator drew on the source, or null to edit the whole frame. It is the SAME
    /// <see cref="MediaEditRegionOperation"/> the run is queued with, in percent of the frame, so what was drawn and what the
    /// sampler confines cannot drift apart.
    /// </summary>
    MediaEditRegionOperation? Region = null,
    /// <summary>The outpaint extension the operator asked for, or null to keep the frame. Mutually exclusive
    /// with <see cref="Region"/>: a run is a region edit, an outpaint, or a whole-frame edit.</summary>
    MediaEditOutpaintOperation? Outpaint = null,
    /// <summary>
    /// The scene LoRAs the operator picked for THIS edit, or null for none. Carried unchanged onto the queued
    /// payload (<c>SceneLorasJson</c>) so the run applies the exact stack the operator saw when they queued it.
    /// Null is a configured state — the edit graph then emits no scene-LoRA loader node — and a selection is
    /// re-validated against the editor model's family by the run, never applied on trust.
    /// </summary>
    IReadOnlyList<SceneImageLoraSelection>? SceneLoras = null);

/// <summary>Current workspace state, raised to hosts after every refresh.</summary>
public sealed record ImageEditWorkspaceSnapshot(
    ImageEditSubject Subject,
    string? SessionId,
    string? CompilationAttemptId,
    string? PromptRevisionId,
    string? ResultImageId,
    bool ResultComplete,
    string? SourceImageId);

/// <summary>A character choice that has exactly one approved identity pack with approved face references.</summary>
public sealed record ImageIdentityCharacterChoice(
    string CharacterId,
    string CharacterName,
    string IdentityPackId,
    int IdentityPackVersion,
    string CanonicalFaceAssetId,
    IReadOnlyList<SceneImageReferenceAsset> Faces);

/// <summary>The identity roster available for a subject, with an explicit reason when it is empty.</summary>
public sealed record ImageIdentityRosterResult(
    IReadOnlyList<ImageIdentityCharacterChoice> Characters,
    string? UnavailableReason);

/// <summary>One detected person bound to a character's approved face reference.</summary>
public sealed record ImageIdentitySelection(
    string TargetKey,
    string VisibleLocator,
    SceneImageEditTargetRegion? Region,
    string CharacterId,
    string CharacterName,
    string ReferenceAssetId);

/// <summary>
/// The references a source image records it was MADE with, or the reason that record cannot be read.
///
/// <para>
/// The two are different facts and are kept apart deliberately: "this image was made from nothing" is an ordinary
/// upload or prompt-only render, while "this image was made from something this build cannot read" is a defect in the
/// row. Reporting the second as the first would have the surface claim the image was made from nothing.
/// </para>
/// </summary>
public sealed record ImageEditSourceReferences(
    IReadOnlyList<ReferenceApplicationSelection> References,
    string? UnreadableReason)
{
    /// <summary>The image records no references, and its row says so legibly.</summary>
    public static ImageEditSourceReferences None { get; } = new([], null);

    /// <summary>The row's record exists but cannot be read, with the reason to show.</summary>
    public static ImageEditSourceReferences Unreadable(string reason) => new([], reason);

    public bool IsUnreadable => !string.IsNullOrWhiteSpace(UnreadableReason);
}
