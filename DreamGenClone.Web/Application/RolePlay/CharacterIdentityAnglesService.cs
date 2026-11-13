using System.Text.Json;
using DreamGenClone.Application.RolePlay;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Infrastructure.Configuration;
using DreamGenClone.Web.Application.RolePlay.Editing;
using Microsoft.Extensions.Options;

namespace DreamGenClone.Web.Application.RolePlay;

public sealed class CharacterIdentityAnglesService : ICharacterIdentityAnglesService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static readonly CharacterIdentityAngleView[] Ordered =
    [
        CharacterIdentityAngleView.ThreeQuarterLeft,
        CharacterIdentityAngleView.ThreeQuarterRight,
        CharacterIdentityAngleView.ProfileLeft,
        CharacterIdentityAngleView.ProfileRight
    ];

    private readonly ICharacterIdentityBuildRepository _repository;
    private readonly ICharacterIdentityBuildService _builds;
    private readonly ISceneAssetService _assets;
    private readonly IImageWorkflowTemplateService _templates;
    private readonly ICharacterIdentityMeasurementService _measurements;
    private readonly IImageMirrorEngine _mirrorEngine;
    private readonly PersistenceOptions _persistence;

    public CharacterIdentityAnglesService(
        ICharacterIdentityBuildRepository repository,
        ICharacterIdentityBuildService builds,
        ISceneAssetService assets,
        IImageWorkflowTemplateService templates,
        ICharacterIdentityMeasurementService measurements,
        IImageMirrorEngine mirrorEngine,
        IOptions<PersistenceOptions> persistence)
    {
        _repository = repository;
        _builds = builds;
        _assets = assets;
        _templates = templates;
        _measurements = measurements;
        _mirrorEngine = mirrorEngine;
        _persistence = persistence.Value;
    }

    public Task<IReadOnlyList<CharacterIdentityAngleRecord>> ListAsync(
        string buildId, CancellationToken cancellationToken = default)
        => _repository.ListAnglesAsync(buildId, cancellationToken);

    public static string CandidateBatchIdFor(string buildId, CharacterIdentityAngleView view)
        => $"angles-{buildId}-{view.ToString().ToLowerInvariant()}";

    public async Task<IReadOnlyList<CharacterIdentityAngleAttempt>> ListAttemptsAsync(
        string buildId, CharacterIdentityAngleView view, CancellationToken cancellationToken = default)
    {
        var angle = (await _repository.ListAnglesAsync(buildId, cancellationToken)).FirstOrDefault(a => a.View == view);
        return angle is null ? [] : await _repository.ListAngleAttemptsAsync(angle.Id, cancellationToken);
    }

    public async Task<CharacterIdentityAngleRecord> PrepareAsync(
        string buildId,
        CharacterIdentityAngleView view,
        string modelId,
        string? promptOverride = null,
        CancellationToken cancellationToken = default)
    {
        var build = await _builds.GetBuildAsync(buildId, cancellationToken)
            ?? throw new InvalidOperationException($"Character identity build '{buildId}' was not found.");
        if (build.CurrentStep != CharacterIdentityBuildStep.Angles)
            throw new InvalidOperationException($"Face angles can only run at the Angles step; current step is {build.CurrentStep}.");

        var canonical = build.CanonicalFrontAssetId
            ?? throw new InvalidOperationException("Approve a canonical front before creating face angles.");
        var angles = (await _repository.ListAnglesAsync(build.Id, cancellationToken)).ToList();
        var sourceId = ResolveSource(view, canonical, angles);
        var key = PromptKey(view);
        var template = await _templates.ResolveAsync(key, build.CharacterTemplateId, cancellationToken);
        var prompt = string.IsNullOrWhiteSpace(promptOverride) ? template.Body : promptOverride.Trim();
        var source = await _assets.GetImageAsync(sourceId, cancellationToken)
            ?? throw new InvalidOperationException($"Angle source image '{sourceId}' was not found.");

        var record = angles.FirstOrDefault(a => a.View == view)
            ?? new CharacterIdentityAngleRecord { BuildId = build.Id, View = view };
        if (record.Status == CharacterIdentityAngleStatus.NotStarted || record.Status == CharacterIdentityAngleStatus.Failed)
            record.InputArtifactId = source.Id;
        record.ResolvedPromptText = prompt;
        record.ResolvedModelId = modelId.Trim();
        record.FailureReason = null;
        record.ManualConfirmationRequired = view is CharacterIdentityAngleView.ProfileLeft or CharacterIdentityAngleView.ProfileRight;
        record.UpdatedUtc = DateTime.UtcNow;
        await _repository.UpsertAngleAsync(record, cancellationToken);
        return record;
    }

    public async Task<CharacterIdentityAngleRecord> UploadAsync(
        string buildId,
        CharacterIdentityAngleView view,
        string fileName,
        Stream content,
        CancellationToken cancellationToken = default)
    {
        var build = await _builds.GetBuildAsync(buildId, cancellationToken)
            ?? throw new InvalidOperationException($"Character identity build '{buildId}' was not found.");
        if (build.CurrentStep != CharacterIdentityBuildStep.Angles)
            throw new InvalidOperationException($"Face angles can only be uploaded at the Angles step; current step is {build.CurrentStep}.");
        var canonical = build.CanonicalFrontAssetId
            ?? throw new InvalidOperationException("Approve a canonical front before uploading face angles.");
        var angles = (await _repository.ListAnglesAsync(build.Id, cancellationToken)).ToList();
        var sourceId = ResolveSource(view, canonical, angles);
        var source = await _assets.GetImageAsync(sourceId, cancellationToken)
            ?? throw new InvalidOperationException($"Angle source image '{sourceId}' was not found.");
        var uploaded = await _assets.AddUploadedImageAsync(
            source.AssetId,
            fileName,
            content,
            cancellationToken,
            candidateBatchId: CandidateBatchIdFor(build.Id, view));

        var record = angles.FirstOrDefault(a => a.View == view)
            ?? new CharacterIdentityAngleRecord { BuildId = build.Id, View = view };
        record.InputArtifactId = source.Id;
        record.OutputArtifactId = uploaded.Id;
        record.Status = CharacterIdentityAngleStatus.Complete;
        record.ResolvedPromptText = null;
        record.ResolvedModelId = null;
        record.ManualConfirmationRequired = view is CharacterIdentityAngleView.ProfileLeft or CharacterIdentityAngleView.ProfileRight;
        record.UpdatedUtc = DateTime.UtcNow;
        await _repository.UpsertAngleAsync(record, cancellationToken);
        var attempts = await _repository.ListAngleAttemptsAsync(record.Id, cancellationToken);
        var attempt = new CharacterIdentityAngleAttempt
        {
            AngleId = record.Id,
            AttemptNumber = attempts.Count + 1,
            InputArtifactId = source.Id,
            OutputArtifactId = uploaded.Id,
            Status = CharacterIdentityAngleStatus.Complete
        };
        await _repository.UpsertAngleAttemptAsync(attempt, cancellationToken);

        // An image exists, so the view's direction can be checked now: measure it, then pass it, remedy it or
        // block it. A profile is measured as evidence but not asserted — its direction is the user's
        // explicit confirmation (D4).
        return await ApplyDirectionGateAsync(build, record, attempt, uploaded, cancellationToken);
    }

    public async Task<CharacterIdentityAngleRecord> RecordResultAsync(
        string buildId,
        CharacterIdentityAngleView view,
        string outputArtifactId,
        string? promptText = null,
        CancellationToken cancellationToken = default)
    {
        var angles = (await _repository.ListAnglesAsync(buildId, cancellationToken)).ToList();
        var record = angles.FirstOrDefault(a => a.View == view)
            ?? throw new InvalidOperationException($"Angle '{view}' has not been prepared.");
        var build = await _builds.GetBuildAsync(buildId, cancellationToken)
            ?? throw new InvalidOperationException($"Character identity build '{buildId}' was not found.");
        var output = await RequireCompleteImageAsync(outputArtifactId, cancellationToken);
        RequireOwnBatch(view, build, output);
        var existingAttempt = (await _repository.ListAngleAttemptsAsync(record.Id, cancellationToken))
            .FirstOrDefault(attempt => string.Equals(attempt.OutputArtifactId, output.Id, StringComparison.Ordinal));
        if (existingAttempt is not null)
        {
            existingAttempt.Status = CharacterIdentityAngleStatus.Complete;
            existingAttempt.UpdatedUtc = DateTime.UtcNow;
            await _repository.UpsertAngleAttemptAsync(existingAttempt, cancellationToken);
            return await ApplyDirectionGateAsync(build, record, existingAttempt, output, cancellationToken);
        }
        if (!string.IsNullOrWhiteSpace(promptText))
            record.ResolvedPromptText = promptText.Trim();
        var attempts = await _repository.ListAngleAttemptsAsync(record.Id, cancellationToken);
        var created = new CharacterIdentityAngleAttempt
        {
            AngleId = record.Id,
            AttemptNumber = attempts.Count + 1,
            InputArtifactId = record.InputArtifactId ?? throw new InvalidOperationException($"Angle '{view}' has no input artifact."),
            OutputArtifactId = output.Id,
            PromptText = record.ResolvedPromptText,
            ResolvedModelId = record.ResolvedModelId,
            Status = CharacterIdentityAngleStatus.Complete
        };
        await _repository.UpsertAngleAttemptAsync(created, cancellationToken);
        return await ApplyDirectionGateAsync(build, record, created, output, cancellationToken);
    }

    /// <summary>
    /// A view's result must be an image of THIS view's candidate batch. The batch is the ownership stamp every
    /// image a card produces carries, and the same rule acceptance already enforces
    /// (<see cref="AcceptCandidateAsync"/>). Without it here, the workspace could hand a picture belonging to
    /// another card to this one, and the card would then render the other card's image — the operator report of
    /// 2026-11-11 ("Profile Right overwrites Profile Left and vice versa"). An image with no batch at all is a
    /// legacy row whose provenance predates the stamp: it is not evidence of another owner, so it is allowed.
    /// </summary>
    private static void RequireOwnBatch(
        CharacterIdentityAngleView view, CharacterIdentityBuild build, SceneAssetImage image)
    {
        var expected = CandidateBatchIdFor(build.Id, view);
        if (string.IsNullOrWhiteSpace(image.CandidateBatchId)
            || string.Equals(image.CandidateBatchId, expected, StringComparison.Ordinal))
        {
            return;
        }

        throw new InvalidOperationException(
            $"Image '{image.Id}' belongs to batch '{image.CandidateBatchId}', not to {view}'s batch '{expected}', "
            + $"so it cannot be recorded as {view}'s result. Accept it on the card that owns it instead.");
    }

    public async Task<CharacterIdentityAngleRecord> RunAsync(
        string buildId,
        CharacterIdentityAngleView view,
        string modelId,
        string? promptOverride = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(modelId))
            throw new InvalidOperationException("An exact image editor model is required for an angle.");

        var build = await _builds.GetBuildAsync(buildId, cancellationToken)
            ?? throw new InvalidOperationException($"Character identity build '{buildId}' was not found.");
        if (build.CurrentStep != CharacterIdentityBuildStep.Angles)
            throw new InvalidOperationException($"Face angles can only run at the Angles step; current step is {build.CurrentStep}.");

        var canonical = build.CanonicalFrontAssetId
            ?? throw new InvalidOperationException("Approve a canonical front before creating face angles.");
        var angles = (await _repository.ListAnglesAsync(build.Id, cancellationToken)).ToList();
        var sourceId = ResolveSource(view, canonical, angles);
        var key = PromptKey(view);
        var template = await _templates.ResolveAsync(key, build.CharacterTemplateId, cancellationToken);
        var prompt = string.IsNullOrWhiteSpace(promptOverride) ? template.Body : promptOverride.Trim();
        var source = await _assets.GetImageAsync(sourceId, cancellationToken)
            ?? throw new InvalidOperationException($"Angle source image '{sourceId}' was not found.");
        var image = await _assets.EnqueueImageEditAsync(
            source.AssetId,
            sourceId,
            prompt,
            modelId,
            cancellationToken,
            candidateBatchId: CandidateBatchIdFor(build.Id, view));

        var record = angles.FirstOrDefault(a => a.View == view) ?? new CharacterIdentityAngleRecord { BuildId = build.Id, View = view };
        record.Status = CharacterIdentityAngleStatus.Pending;
        record.InputArtifactId = sourceId;
        record.OutputArtifactId = image.Id;
        record.ResolvedPromptText = prompt;
        record.ResolvedModelId = modelId.Trim();
        record.FailureReason = null;
        record.ManualConfirmationRequired = view is CharacterIdentityAngleView.ProfileLeft or CharacterIdentityAngleView.ProfileRight;
        record.UpdatedUtc = DateTime.UtcNow;
        await _repository.UpsertAngleAsync(record, cancellationToken);
        var attempts = await _repository.ListAngleAttemptsAsync(record.Id, cancellationToken);
        await _repository.UpsertAngleAttemptAsync(new CharacterIdentityAngleAttempt
        {
            AngleId = record.Id,
            AttemptNumber = attempts.Count + 1,
            InputArtifactId = sourceId,
            OutputArtifactId = image.Id,
            PromptText = prompt,
            ResolvedModelId = modelId.Trim(),
            Status = CharacterIdentityAngleStatus.Pending
        }, cancellationToken);
        return record;
    }

    public async Task<CharacterIdentityAngleRecord> AcceptAsync(
        string buildId,
        CharacterIdentityAngleView view,
        bool manualConfirmed = false,
        CancellationToken cancellationToken = default)
    {
        var build = await _builds.GetBuildAsync(buildId, cancellationToken)
            ?? throw new InvalidOperationException($"Character identity build '{buildId}' was not found.");
        var angles = (await _repository.ListAnglesAsync(build.Id, cancellationToken)).ToList();
        var record = angles.FirstOrDefault(a => a.View == view)
            ?? throw new InvalidOperationException($"Angle '{view}' has not been run.");
        if (string.IsNullOrWhiteSpace(record.AcceptedAttemptId) || string.IsNullOrWhiteSpace(record.OutputArtifactId))
            throw new InvalidOperationException($"Angle '{view}' has no accepted attempt.");
        var image = await _assets.GetImageAsync(record.OutputArtifactId, cancellationToken)
            ?? throw new InvalidOperationException($"Angle output '{record.OutputArtifactId}' was not found.");
        if (image.Status != SceneAssetStatus.Complete)
            throw new InvalidOperationException($"Angle '{view}' is not complete yet.");
        if (record.ManualConfirmationRequired && !manualConfirmed && !record.ManualConfirmed)
            throw new InvalidOperationException($"Angle '{view}' requires explicit visual confirmation.");

        record.ManualConfirmed |= manualConfirmed;
        record.Status = CharacterIdentityAngleStatus.Accepted;
        record.UpdatedUtc = DateTime.UtcNow;
        await _repository.UpsertAngleAsync(record, cancellationToken);

        var acceptedViews = (await _repository.ListAnglesAsync(build.Id, cancellationToken))
            .ToDictionary(a => a.View, a => a.Status);
        if (Ordered.All(required => acceptedViews.TryGetValue(required, out var status)
            && status == CharacterIdentityAngleStatus.Accepted))
        {
            var front = build.CanonicalFrontAssetId!;
            await _builds.CompleteStepAsync(build.Id, CharacterIdentityBuildStep.Angles, front, record.OutputArtifactId, cancellationToken: cancellationToken);
        }

        return record;
    }

    public async Task<CharacterIdentityAngleRecord> AcceptAttemptAsync(
        string buildId, CharacterIdentityAngleView view, string attemptId, bool manualConfirmed = false,
        CancellationToken cancellationToken = default)
    {
        var angles = (await _repository.ListAnglesAsync(buildId, cancellationToken)).ToList();
        var angle = angles.FirstOrDefault(a => a.View == view)
            ?? throw new InvalidOperationException($"Angle '{view}' has not been prepared.");
        var attempts = await _repository.ListAngleAttemptsAsync(angle.Id, cancellationToken);
        var attempt = attempts.FirstOrDefault(a => a.Id == attemptId)
            ?? throw new InvalidOperationException($"Angle attempt '{attemptId}' was not found.");
        var image = await _assets.GetImageAsync(attempt.OutputArtifactId, cancellationToken)
            ?? throw new InvalidOperationException($"Angle attempt image '{attempt.OutputArtifactId}' was not found.");
        if (image.Status != SceneAssetStatus.Complete)
            throw new InvalidOperationException($"Angle attempt {attempt.AttemptNumber} is not complete yet.");
        if (angle.ManualConfirmationRequired && !manualConfirmed && !angle.ManualConfirmed)
        {
            throw new InvalidOperationException(
                $"Angle '{view}' requires explicit visual confirmation: a profile's direction cannot be measured, "
                + "so tick the confirmation for this view before accepting it.");
        }

        if (attempt.Status != CharacterIdentityAngleStatus.Complete && !attempt.ManualOverrideApplied)
            throw new InvalidOperationException($"Angle attempt {attempt.AttemptNumber} has not passed validation or received a manual override.");
        angle.OutputArtifactId = attempt.OutputArtifactId;
        angle.InputArtifactId = attempt.InputArtifactId;
        angle.AcceptedAttemptId = attempt.Id;
        angle.ResolvedPromptText = attempt.PromptText;
        angle.ResolvedModelId = attempt.ResolvedModelId;
        angle.Status = CharacterIdentityAngleStatus.Pending;
        angle.ManualConfirmed |= manualConfirmed;
        await _repository.UpsertAngleAsync(angle, cancellationToken);
        attempt.Status = CharacterIdentityAngleStatus.Accepted;
        attempt.UpdatedUtc = DateTime.UtcNow;
        await _repository.UpsertAngleAttemptAsync(attempt, cancellationToken);
        angle.Status = CharacterIdentityAngleStatus.Accepted;
        await _repository.UpsertAngleAsync(angle, cancellationToken);
        var acceptedViews = (await _repository.ListAnglesAsync(buildId, cancellationToken))
            .ToDictionary(a => a.View, a => a.Status);
        if (Ordered.All(required => acceptedViews.TryGetValue(required, out var status)
            && status == CharacterIdentityAngleStatus.Accepted))
        {
            var build = await _builds.GetBuildAsync(buildId, cancellationToken)
                ?? throw new InvalidOperationException($"Character identity build '{buildId}' was not found.");
            await _builds.CompleteStepAsync(
                buildId,
                CharacterIdentityBuildStep.Angles,
                build.CanonicalFrontAssetId,
                attempt.OutputArtifactId,
                cancellationToken: cancellationToken);
        }
        return angle;
    }

    /// <summary>
    /// Accepts ONE image of this view's flow as the angle — including an image the edit / crop / enhance chain
    /// produced from an attempt, which the attempt list alone cannot select. Operator report, 2026-09-24: "the review
    /// deck lets me accept the final enhanced one, but it does not show as the 3/4 panel accepted, and it does not
    /// show the cropped edit either" — the renders and the chain built from them are all images of the view's
    /// candidate batch, so the batch is what membership is checked against, never a guess.
    ///
    /// The attempt the image descends from is resolved by walking <c>SourceImageId</c> back to an attempt output and
    /// is recorded when it resolves; when an older operation lost that link, the acceptance is still explicit and the
    /// link is left empty rather than invented.
    /// </summary>
    public async Task<CharacterIdentityAngleRecord> AcceptCandidateAsync(
        string buildId,
        CharacterIdentityAngleView view,
        string imageId,
        bool manualConfirmed = false,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(imageId))
            throw new InvalidOperationException("An image id is required to accept an angle image.");

        var build = await _builds.GetBuildAsync(buildId, cancellationToken)
            ?? throw new InvalidOperationException($"Character identity build '{buildId}' was not found.");
        var angle = (await _repository.ListAnglesAsync(build.Id, cancellationToken)).FirstOrDefault(a => a.View == view)
            ?? throw new InvalidOperationException($"Angle '{view}' has not been run.");
        var image = await _assets.GetImageAsync(imageId.Trim(), cancellationToken)
            ?? throw new InvalidOperationException($"Angle image '{imageId}' was not found.");
        if (image.Status != SceneAssetStatus.Complete)
            throw new InvalidOperationException($"Angle image '{image.Id}' is not complete yet ({image.Status}).");

        var batchId = CandidateBatchIdFor(build.Id, view);
        if (!string.Equals(image.CandidateBatchId, batchId, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Image '{image.Id}' belongs to batch '{image.CandidateBatchId ?? "(none)"}', not to "
                + $"{view}'s batch '{batchId}'. Only this view's images can be accepted as it.");
        }

        if (angle.ManualConfirmationRequired && !manualConfirmed && !angle.ManualConfirmed)
        {
            throw new InvalidOperationException(
                $"Angle '{view}' requires explicit visual confirmation: a profile's direction cannot be measured, "
                + "so tick the confirmation for this view before accepting it.");
        }

        var attempts = await _repository.ListAngleAttemptsAsync(angle.Id, cancellationToken);
        var source = await ResolveSourceAttemptAsync(view, image, attempts, cancellationToken);
        if (source is not null
            && source.Status != CharacterIdentityAngleStatus.Complete
            && !source.ManualOverrideApplied)
        {
            throw new InvalidOperationException(
                $"Attempt {source.AttemptNumber} of angle '{view}' has not passed validation or received a manual "
                + "override, so the image built from it cannot be accepted.");
        }

        var now = DateTime.UtcNow;
        angle.OutputArtifactId = image.Id;
        angle.AcceptedAttemptId = source?.Id;
        angle.Status = CharacterIdentityAngleStatus.Accepted;
        angle.ManualConfirmed |= manualConfirmed;
        if (source is not null)
        {
            angle.InputArtifactId = source.InputArtifactId;
            angle.ResolvedPromptText = source.PromptText;
            angle.ResolvedModelId = source.ResolvedModelId;
        }

        angle.UpdatedUtc = now;
        await _repository.UpsertAngleAsync(angle, cancellationToken);

        // Exactly one attempt of an angle is the accepted one: the chain's acceptance replaces the render that was
        // selected before, so the older selection is demoted to Complete instead of two rows claiming "Selected".
        foreach (var accepted in attempts.Where(candidate => candidate.Status == CharacterIdentityAngleStatus.Accepted))
        {
            accepted.Status = source is not null && string.Equals(accepted.Id, source.Id, StringComparison.Ordinal)
                ? CharacterIdentityAngleStatus.Accepted
                : CharacterIdentityAngleStatus.Complete;
            accepted.UpdatedUtc = now;
            await _repository.UpsertAngleAttemptAsync(accepted, cancellationToken);
        }

        if (source is not null && source.Status != CharacterIdentityAngleStatus.Accepted)
        {
            source.Status = CharacterIdentityAngleStatus.Accepted;
            source.UpdatedUtc = now;
            await _repository.UpsertAngleAttemptAsync(source, cancellationToken);
        }

        await CompleteAnglesStepIfAllAcceptedAsync(build, image.Id, cancellationToken);
        return angle;
    }

    /// <summary>
    /// The attempt an image was derived from: the image itself when it IS an attempt's output, otherwise the first
    /// attempt output found by walking <c>SourceImageId</c> upwards. Bounded and cycle-guarded, because a broken or
    /// circular link must fail to resolve rather than loop; an unresolvable link returns null, which the caller
    /// records as "no attempt link" instead of inventing one.
    /// </summary>
    private async Task<CharacterIdentityAngleAttempt?> ResolveSourceAttemptAsync(
        CharacterIdentityAngleView view,
        SceneAssetImage image,
        IReadOnlyList<CharacterIdentityAngleAttempt> attempts,
        CancellationToken cancellationToken)
    {
        var outputs = attempts.ToDictionary(attempt => attempt.OutputArtifactId, StringComparer.Ordinal);
        var current = image;
        for (var hop = 0; hop < 64; hop++)
        {
            if (outputs.TryGetValue(current.Id, out var matched))
                return matched;

            if (string.IsNullOrWhiteSpace(current.SourceImageId))
                return null;

            var next = await _assets.GetImageAsync(current.SourceImageId, cancellationToken);
            if (next is null || string.Equals(next.Id, current.Id, StringComparison.Ordinal))
                return null;
            current = next;
        }

        // A lineage that never terminates is a broken record, not a long chain: refuse it by name rather than
        // accepting an image whose origin cannot be read.
        throw new InvalidOperationException(
            $"Image '{image.Id}' has a circular source lineage, so the angle attempt it descends from cannot be read.");
    }

    /// <summary>
    /// Completes the Angles step once every required view is accepted, naming the artifact the acceptance produced.
    /// One writer for that transition, shared by both acceptance paths.
    /// </summary>
    private async Task CompleteAnglesStepIfAllAcceptedAsync(
        CharacterIdentityBuild build, string acceptedArtifactId, CancellationToken cancellationToken)
    {
        var acceptedViews = (await _repository.ListAnglesAsync(build.Id, cancellationToken))
            .ToDictionary(a => a.View, a => a.Status);
        if (!Ordered.All(required => acceptedViews.TryGetValue(required, out var status)
                && status == CharacterIdentityAngleStatus.Accepted))
        {
            return;
        }

        await _builds.CompleteStepAsync(
            build.Id,
            CharacterIdentityBuildStep.Angles,
            build.CanonicalFrontAssetId,
            acceptedArtifactId,
            cancellationToken: cancellationToken);
    }

    public async Task DeleteAttemptAsync(
        string buildId, CharacterIdentityAngleView view, string attemptId,
        CancellationToken cancellationToken = default)
    {
        var angle = (await _repository.ListAnglesAsync(buildId, cancellationToken)).FirstOrDefault(a => a.View == view)
            ?? throw new InvalidOperationException($"Angle '{view}' has not been prepared.");
        var attempt = (await _repository.ListAngleAttemptsAsync(angle.Id, cancellationToken)).FirstOrDefault(a => a.Id == attemptId)
            ?? throw new InvalidOperationException($"Angle attempt '{attemptId}' was not found.");
        if (string.Equals(angle.OutputArtifactId, attempt.OutputArtifactId, StringComparison.Ordinal))
            throw new InvalidOperationException("The accepted angle cannot be deleted. Select another completed attempt first.");

        var image = await _assets.GetImageAsync(attempt.OutputArtifactId, cancellationToken);
        if (image is not null)
            await _assets.DeleteImageAsync(image.Id, cancellationToken);
        await _repository.DeleteAngleAttemptAsync(attempt.Id, cancellationToken);
    }

    public async Task RecordOverrideAsync(string buildId, CharacterIdentityAngleView view, string attemptId, string reason, string author, CancellationToken cancellationToken = default)
    {
        var angle = (await _repository.ListAnglesAsync(buildId, cancellationToken)).FirstOrDefault(a => a.View == view)
            ?? throw new InvalidOperationException($"Angle '{view}' has not been prepared.");
        var attempt = (await _repository.ListAngleAttemptsAsync(angle.Id, cancellationToken)).FirstOrDefault(a => a.Id == attemptId)
            ?? throw new InvalidOperationException($"Angle attempt '{attemptId}' was not found.");
        await _repository.RecordAngleAttemptOverrideAsync(attempt.Id, reason, author, cancellationToken);
    }

    /// <summary>
    /// Measures a produced angle image and applies the view's direction convention: a correct render keeps its
    /// measurement as evidence, a wrong-facing render is mirrored (the configured remedy for that view) or
    /// blocked with the measured reason — where the manual override is the user's way past it.
    ///
    /// The measurement is taken for every view (it is evidence the UI shows), but only the three-quarter views
    /// are asserted: a true profile yields no face mesh, so its direction stays the user's confirmation (D4).
    /// </summary>
    private async Task<CharacterIdentityAngleRecord> ApplyDirectionGateAsync(
        CharacterIdentityBuild build,
        CharacterIdentityAngleRecord record,
        CharacterIdentityAngleAttempt attempt,
        SceneAssetImage image,
        CancellationToken cancellationToken)
    {
        var settings = await _templates.ResolveSettingsAsync(null, cancellationToken);
        var measurement = await MeasureAsync(image, cancellationToken);
        attempt.MeasurementJson = JsonSerializer.Serialize(measurement, JsonOptions);
        var verdict = CharacterIdentityAngleYawGate.Evaluate(record.View, measurement, settings.AngleYawMinAbsPercent);
        if (verdict.Passed)
        {
            attempt.UpdatedUtc = DateTime.UtcNow;
            await _repository.UpsertAngleAttemptAsync(attempt, cancellationToken);
            return record;
        }

        attempt.Status = CharacterIdentityAngleStatus.Failed;
        attempt.FailureReason = verdict.BlockReason;
        attempt.UpdatedUtc = DateTime.UtcNow;
        await _repository.UpsertAngleAttemptAsync(attempt, cancellationToken);

        if (!RemedyEnabled(settings, record.View))
        {
            record.Status = CharacterIdentityAngleStatus.Failed;
            record.OutputArtifactId = image.Id;
            record.FailureReason = verdict.BlockReason;
            record.UpdatedUtc = DateTime.UtcNow;
            await _repository.UpsertAngleAsync(record, cancellationToken);
            return record;
        }

        // The remedy: mirror the wrong-facing render, which turns it into the side this view requires. The
        // mirror becomes its own attempt, marked mirror-derived, so the wrong render stays as evidence.
        await using var stream = OpenImage(image);
        var mirroredBytes = await _mirrorEngine.MirrorAsync(stream, cancellationToken);
        await using var mirroredStream = new MemoryStream(mirroredBytes);
        var mirrored = await _assets.AddDerivedImageAsync(
            image.AssetId,
            image.Id,
            MediaEditOperationKind.Mirror,
            $"{record.View}.png",
            mirroredStream,
            cancellationToken,
            CandidateBatchIdFor(build.Id, record.View));

        var attempts = await _repository.ListAngleAttemptsAsync(record.Id, cancellationToken);
        await _repository.UpsertAngleAttemptAsync(new CharacterIdentityAngleAttempt
        {
            AngleId = record.Id,
            AttemptNumber = attempts.Count + 1,
            InputArtifactId = image.Id,
            OutputArtifactId = mirrored.Id,
            Status = CharacterIdentityAngleStatus.Complete,
            MirrorDerived = true
        }, cancellationToken);

        record.InputArtifactId = image.Id;
        record.OutputArtifactId = mirrored.Id;
        record.Status = CharacterIdentityAngleStatus.Complete;
        record.MirrorDerived = true;
        record.FailureReason = null;
        record.UpdatedUtc = DateTime.UtcNow;
        await _repository.UpsertAngleAsync(record, cancellationToken);
        return record;
    }

    /// <summary>The configured remedy for one view: mirror a wrong-facing render into this view's side.</summary>
    private static bool RemedyEnabled(ReferenceWorkflowSettings settings, CharacterIdentityAngleView view)
        => view switch
        {
            CharacterIdentityAngleView.ThreeQuarterLeft => settings.DeriveByMirrorThreeQuarterLeft,
            CharacterIdentityAngleView.ThreeQuarterRight => settings.DeriveByMirrorThreeQuarterRight,
            CharacterIdentityAngleView.ProfileLeft => settings.DeriveByMirrorProfileLeft,
            CharacterIdentityAngleView.ProfileRight => settings.DeriveByMirrorProfileRight,
            _ => throw new InvalidOperationException($"Unsupported angle view '{view}'.")
        };

    private async Task<SceneAssetImage> RequireCompleteImageAsync(string imageId, CancellationToken cancellationToken)
    {
        var image = await _assets.GetImageAsync(imageId, cancellationToken)
            ?? throw new InvalidOperationException($"Angle image '{imageId}' was not found in the asset library.");
        if (image.Status != SceneAssetStatus.Complete)
            throw new InvalidOperationException($"Angle image '{imageId}' is not complete yet.");
        return image;
    }

    private async Task<CharacterIdentityEyeMeasurement> MeasureAsync(
        SceneAssetImage image, CancellationToken cancellationToken)
        => (await _measurements.MeasureFileAsync(ResolveImagePath(image), cancellationToken)).Measurement;

    private FileStream OpenImage(SceneAssetImage image)
        => File.OpenRead(ResolveImagePath(image));

    private string ResolveImagePath(SceneAssetImage image)
    {
        if (string.IsNullOrWhiteSpace(image.FileRelativePath))
            throw new InvalidOperationException($"Angle image '{image.Id}' has no stored file.");
        var absolute = Path.GetFullPath(Path.Combine(_persistence.SceneImageRoot, image.FileRelativePath));
        if (!File.Exists(absolute))
            throw new InvalidOperationException($"The angle image file was not found at '{absolute}'.");
        return absolute;
    }

    /// <summary>
    /// The image a view is produced from. The three-quarter views start at the approved canonical front; a profile
    /// prefers the ACCEPTED three-quarter on its own side, and falls back to the canonical front when that side has
    /// not been accepted yet.
    ///
    /// The fallback is not a convenience: the profile card offers an Upload and a prepared edit, and refusing both
    /// because a sibling view is unaccepted made the card a dead end — the operator's photo could not be uploaded at
    /// all and the UI said nothing on the card (2026-11-11, "Profile Left upload photo does not work, nothing
    /// happens"). A profile is also a legitimate edit of the front; the chain through the three-quarter is the
    /// preferred path for identity consistency, never a prerequisite for supplying an image.
    /// </summary>
    private static string ResolveSource(CharacterIdentityAngleView view, string canonical, IReadOnlyList<CharacterIdentityAngleRecord> angles)
    {
        if (view is CharacterIdentityAngleView.ThreeQuarterLeft or CharacterIdentityAngleView.ThreeQuarterRight)
            return canonical;
        var prior = view == CharacterIdentityAngleView.ProfileLeft
            ? CharacterIdentityAngleView.ThreeQuarterLeft
            : CharacterIdentityAngleView.ThreeQuarterRight;
        var accepted = angles.FirstOrDefault(a => a.View == prior && a.Status == CharacterIdentityAngleStatus.Accepted)?.OutputArtifactId;
        return string.IsNullOrWhiteSpace(accepted) ? canonical : accepted;
    }

    private static string PromptKey(CharacterIdentityAngleView view) => view switch
    {
        CharacterIdentityAngleView.ThreeQuarterLeft => "identity.angle.three-quarter",
        CharacterIdentityAngleView.ThreeQuarterRight => "identity.angle.three-quarter.right",
        CharacterIdentityAngleView.ProfileLeft => "identity.angle.profile",
        CharacterIdentityAngleView.ProfileRight => "identity.angle.profile.right",
        _ => throw new InvalidOperationException($"Unsupported angle view '{view}'.")
    };

}