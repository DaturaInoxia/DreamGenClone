using DreamGenClone.Domain.Processing;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Models;

namespace DreamGenClone.Web.Application.RolePlay.Editing;

/// <summary>
/// The ONE edit path. Every surface that edits an existing image (Asset Studio, the role-play
/// Scene Image Studio editor, and the Character Identity steps) drives the same
/// <c>ImageEditWorkspace</c> component through this contract, so a fix or feature lands once.
/// Implementations are per-store adapters; the stores themselves are collapsed in B-124/B124-012.
/// </summary>
public interface IImageEditWorkspaceService
{
    ImageEditSubjectKind Kind { get; }

    /// <summary>True when this store can bind scenario-character identity packs to edited images.</summary>
    bool SupportsIdentity { get; }

    /// <summary>
    /// True when this store can run a PRESET edit pass (B-133): relight an existing image, or change its facial
    /// expression, from a picked preset whose instruction is assembled deterministically with no compilation step.
    ///
    /// A store that cannot says so HERE so the surface renders no control it would have to refuse. It is a
    /// capability, not a fallback: the control is absent rather than present-and-broken.
    /// </summary>
    bool SupportsPresetEdits { get; }

    /// <summary>
    /// Queues a preset edit pass of the subject's stored image and returns the derived image's id. The instruction is
    /// assembled from the preset's store rows and recorded with it, so the run re-derives and proves the same text.
    /// </summary>
    Task<string> RunPresetAsync(
        ImageEditSubject subject,
        string presetKey,
        string editorModelId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// True when this store can run a multi-angle CAMERA edit pass: orbit the source subject to a picked
    /// azimuth/elevation/distance from an editor model whose LoRA declares the multi-angle capability. A store that
    /// cannot says so HERE so the surface renders no control it would have to refuse.
    /// </summary>
    bool SupportsMultiAngleCamera { get; }

    /// <summary>
    /// Queues a multi-angle camera edit pass of the subject's stored image and returns the derived image's id. The
    /// instruction is assembled deterministically from the editor LoRA's <c>&lt;sks&gt;</c> grammar and recorded with the
    /// pose, so the run re-derives and proves the same text.
    /// </summary>
    Task<string> RunMultiAngleAsync(
        ImageEditSubject subject,
        MultiAngleAzimuth azimuth,
        MultiAngleElevation elevation,
        MultiAngleDistance distance,
        string editorModelId,
        CancellationToken cancellationToken = default);

    Task<ImageEditSource?> GetSourceAsync(ImageEditSubject subject, CancellationToken cancellationToken = default);

    Task<ImageEditSessionView> OpenSessionAsync(ImageEditSubject subject, CancellationToken cancellationToken = default);

    Task<ImageEditSessionView> GetSessionAsync(string sessionId, CancellationToken cancellationToken = default);

    Task ReanalyzeAsync(string sessionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// What became of the source-description job this session's analysis runs as, or null when no such job exists.
    ///
    /// The workspace waits for that description before it will prepare an edit, so a description that FAILED has to
    /// be reportable: without it the wait never ends, the panel reports work in flight forever and every control
    /// that depends on it stays disabled with nothing said (2026-09-24 — the provider served a different model id and
    /// "Prepare edit" was greyed out with no message; `debug/071`).
    /// </summary>
    Task<ImageEditDescriptionOutcome?> GetDescriptionOutcomeAsync(
        string sessionId, CancellationToken cancellationToken = default);

    Task<ImageEditAttemptView?> GetLatestAttemptAsync(string sessionId, CancellationToken cancellationToken = default);

    Task<ImageEditAttemptView> PrepareAsync(
        string sessionId,
        string rawIntent,
        IReadOnlyList<string> clarificationHistory,
        string? editorModelId,
        MediaEditRegionOperation? region,
        MediaEditOutpaintOperation? outpaint,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ImageEditRevisionView>> ListRevisionsAsync(
        string compilationAttemptId, CancellationToken cancellationToken = default);

    Task<ImageEditRevisionView> AppendRevisionAsync(
        string sessionId,
        string compilationAttemptId,
        string prompt,
        CancellationToken cancellationToken = default);

    Task<ImageEditResultView> RunAsync(ImageEditRunRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs a deterministic crop of this subject's stored image into a new derived image. It is an
    /// operation of the same pipeline as <see cref="RunAsync"/>, but there is no compiled prompt and no
    /// editor model: the caller supplies the finished crop parameters, including the measured face when
    /// the head-aware mode is used.
    /// </summary>
    Task<ImageEditResultView> RunCropAsync(
        ImageEditSubject subject, MediaEditCropOperation crop, CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs an enhance of this subject's stored image into a new derived image: the configured upscaler
    /// ran on it and the result was scaled back to the configured long edge. It is an operation of the
    /// same pipeline as <see cref="RunCropAsync"/> and, like a crop, involves no editor model or prompt.
    /// </summary>
    Task<ImageEditResultView> RunEnhanceAsync(
        ImageEditSubject subject, MediaEditEnhanceOperation enhance, CancellationToken cancellationToken = default);

    /// <summary>
    /// Resolves the rendered result for the current session, preferring the tracked result id so an
    /// in-flight image stays visible while it progresses.
    /// </summary>
    Task<ImageEditResultView?> ResolveResultAsync(
        ImageEditSubject subject,
        string? sessionId,
        string? trackedResultId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ImageEditLineageItem>> ListLineageAsync(
        ImageEditSubject subject, CancellationToken cancellationToken = default);

    /// <summary>
    /// The references the source image was MADE with, as its own row records them. Read so the workspace can offer the
    /// operator the same references instead of making them bind each one again; each store knows where its own rows
    /// keep that record, which is why this lives on the adapter.
    /// </summary>
    Task<ImageEditSourceReferences> GetSourceReferencesAsync(
        ImageEditSubject subject, CancellationToken cancellationToken = default);

    /// <summary>
    /// The scene LoRAs the source image was MADE with, as its own row records them — the same reason the references are
    /// seeded: an edit should OPEN on the stack the operator already picked instead of making them pick it again on a
    /// second surface. Each store knows where its own row keeps that record.
    ///
    /// <para>
    /// Empty is a configured state (the image was made with no scene LoRA) and is not an error. The value is a SEED for
    /// the workspace's own selection, never a second decision path: once loaded, the workspace's picker owns it, and the
    /// run re-validates it against the editor model's family exactly as it validates a hand-picked stack.
    /// </para>
    /// </summary>
    Task<IReadOnlyList<SceneImageLoraSelection>> GetSourceSceneLorasAsync(
        ImageEditSubject subject, CancellationToken cancellationToken = default);
}

/// <summary>
/// What became of a session's source-description job: whether it can still produce one, and why it did not when it
/// cannot. In-flight states are NOT terminal — only Complete, Failed and Cancelled are — so the caller keeps waiting
/// while work is genuinely still queued or running.
/// </summary>
public sealed record ImageEditDescriptionOutcome(bool IsTerminal, string? FailureMessage)
{
    /// <summary>Reads a durable job row into the answer the workspace needs, with no inference about its type.</summary>
    public static ImageEditDescriptionOutcome From(DurableBackgroundJob job)
    {
        ArgumentNullException.ThrowIfNull(job);

        var terminal = job.Status is DurableBackgroundJobStatus.Complete
            or DurableBackgroundJobStatus.Failed
            or DurableBackgroundJobStatus.Cancelled;
        var failure = job.Status switch
        {
            DurableBackgroundJobStatus.Failed or DurableBackgroundJobStatus.Cancelled =>
                string.IsNullOrWhiteSpace(job.ErrorMessage)
                    ? job.ErrorCode ?? $"The description job ended as {job.Status}."
                    : job.ErrorMessage,
            _ => null
        };

        return new ImageEditDescriptionOutcome(terminal, failure);
    }
}

/// <summary>
/// The optional identity capability. Kept separate from the edit contract so a store without identity
/// packs simply does not implement it and the workspace hides the capability.
///
/// It takes the whole <see cref="ImageEditSubject"/> rather than only the field one store happens to
/// need, because the roster SOURCE is store-specific: a scene image reads the characters of its session's
/// scenario, while an asset image has no session and reads the characters of the library. Only the adapter
/// knows which of its subject's fields name that source.
/// </summary>
public interface IImageIdentityEditService
{
    ImageEditSubjectKind Kind { get; }

    Task<ImageIdentityRosterResult> LoadRosterAsync(
        ImageEditSubject subject, CancellationToken cancellationToken = default);

    /// <summary>
    /// The model that PRODUCED the subject image, as its own row records it, or <c>null</c> when the store has none.
    ///
    /// <para>
    /// This is the pairing key for opening an identity pass on the checkpoint that rendered the frame instead of on
    /// whatever the editor default happens to be. A face correction re-encodes and re-decodes the WHOLE frame, so a
    /// different family (its own VAE, its own text encoder) re-textures every pixel the pass promises to preserve —
    /// which is why the source's own checkpoint is the honest default and a different one is an explicit choice.
    /// </para>
    ///
    /// <para>
    /// Null is a real answer, not a gap: an uploaded photo was not rendered by any checkpoint. The surface then keeps
    /// the editor model it already had, and says so.
    /// </para>
    /// </summary>
    Task<string?> GetSourceModelIdAsync(
        ImageEditSubject subject, CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs the face-only identity correction. <paramref name="editorModelId"/> is the model the editor
    /// form selected — the same decision every other run of that form carries — so the identity run can
    /// never resolve an editor model the user did not choose.
    /// </summary>
    Task<ImageEditResultView> RunIdentityEditAsync(
        ImageEditSubject subject,
        IReadOnlyList<ImageIdentitySelection> selections,
        string editorModelId,
        CancellationToken cancellationToken = default);
}

/// <summary>Selects the adapter for a subject kind. Missing adapters fail fast — never a default.</summary>
public sealed class ImageEditWorkspaceServiceResolver
{
    private readonly IReadOnlyList<IImageEditWorkspaceService> _services;
    private readonly IReadOnlyList<IImageIdentityEditService> _identityServices;

    public ImageEditWorkspaceServiceResolver(
        IEnumerable<IImageEditWorkspaceService> services,
        IEnumerable<IImageIdentityEditService> identityServices)
    {
        _services = services.ToList();
        _identityServices = identityServices.ToList();
    }

    public IImageEditWorkspaceService Resolve(ImageEditSubjectKind kind)
        => _services.FirstOrDefault(service => service.Kind == kind)
            ?? throw new InvalidOperationException(
                $"No image edit workspace service is registered for subject kind '{kind}'.");

    public IImageIdentityEditService? ResolveIdentity(ImageEditSubjectKind kind)
        => _identityServices.FirstOrDefault(service => service.Kind == kind);
}
