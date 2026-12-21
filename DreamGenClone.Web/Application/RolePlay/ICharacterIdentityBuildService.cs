using DreamGenClone.Domain.RolePlay;

namespace DreamGenClone.Web.Application.RolePlay;

/// <summary>
/// Drives the character identity build state machine (B-121): the target kind's step order, explicit skip,
/// resume from the first incomplete step, per-step re-run, and fail-fast on out-of-order requests,
/// missing input artifacts and missing output artifacts.
/// </summary>
public interface ICharacterIdentityBuildService
{
    /// <summary>
    /// Starts a build for one target kind. The kind selects the step plan, so this is the only thing a new
    /// pipeline shape changes: the machinery below walks whatever steps the plan names.
    /// </summary>
    Task<CharacterIdentityBuild> CreateBuildAsync(
        string characterProfileId,
        string? batchId,
        CharacterIdentityTargetKind targetKind,
        CancellationToken cancellationToken = default);

    Task<CharacterIdentityBuild?> GetBuildAsync(string buildId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CharacterIdentityBuild>> ListBuildsAsync(
        string characterProfileId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CharacterIdentityBuildStepRecord>> ListStepsAsync(
        string buildId, CancellationToken cancellationToken = default);

    Task<CharacterIdentityBuild> CompleteStepAsync(
        string buildId,
        CharacterIdentityBuildStep step,
        string? inputArtifactId,
        string outputArtifactId,
        string? resolvedPromptText = null,
        string? resolvedModelId = null,
        bool mirrorDerived = false,
        CancellationToken cancellationToken = default);

    Task<CharacterIdentityBuild> FailStepAsync(
        string buildId, CharacterIdentityBuildStep step, string failureReason, CancellationToken cancellationToken = default);

    Task<CharacterIdentityBuild> SkipStepAsync(
        string buildId, CharacterIdentityBuildStep step, CancellationToken cancellationToken = default);

    Task<CharacterIdentityBuild> ReRunStepAsync(
        string buildId, CharacterIdentityBuildStep step, CancellationToken cancellationToken = default);

    Task<CharacterIdentityBuild> SetFrontContainerAsync(
        string buildId, string frontContainerAssetId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Records the image the user approved in Panel B as the build's canonical front — the de-clothed /
    /// cropped / enhanced result the later steps work from.
    ///
    /// Changing an EXISTING canonical front is a reset, not a swap: every step after Validate and every face-angle
    /// view was derived from the front being replaced, so those rows are returned to <c>NotStarted</c> and the angle
    /// records are deleted. Silently keeping them would leave the build supplying angles of the previous face.
    ///
    /// An image whose line of descent cannot be fully resolved is still accepted — it is the operator's explicit
    /// choice — and the three pipeline steps are recorded as <c>Skipped</c> with the reason on the image's own
    /// pipeline record. Refusing made the picker a dead end for any image whose edit source had been deleted.
    /// </summary>
    Task<CharacterIdentityBuild> SetCanonicalFrontAsync(
        string buildId, string imageId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Clears the canonical front so a different image can be chosen: the canonical pointer is removed, every step
    /// after Validate is returned to <c>NotStarted</c>, the build returns to the first of them, and every face-angle
    /// record of the build is deleted. It is the explicit undo of an approval, and it exists because approving is
    /// otherwise a one-way door (operator request, 2026-11-11: "be able to Undo what has been set as the Canonical
    /// Front Face and be allowed to choose another").
    /// </summary>
    Task<CharacterIdentityBuild> ClearCanonicalFrontAsync(
        string buildId, CancellationToken cancellationToken = default);
}
