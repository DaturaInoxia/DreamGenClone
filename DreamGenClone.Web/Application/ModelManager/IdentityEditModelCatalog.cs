using DreamGenClone.Application.ModelManager;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Web.Application.RolePlay;

namespace DreamGenClone.Web.Application.ModelManager;

/// <summary>
/// Resolves the editor checkpoint list for a face-only identity pass from the SAME configuration the render reads:
/// <see cref="IImageEditorModelResolver"/> decides which editor rows are callable at all, and the row's own declared
/// and qualified strategies decide whether it can carry a face.
/// </summary>
public sealed class IdentityEditModelCatalog : IIdentityEditModelCatalog
{
    private readonly IImageEditorModelResolver _editorModels;
    private readonly IRegisteredModelRepository _models;

    public IdentityEditModelCatalog(
        IImageEditorModelResolver editorModels,
        IRegisteredModelRepository models)
    {
        _editorModels = editorModels;
        _models = models;
    }

    public async Task<IdentityEditModelCatalogResult> DescribeAsync(
        string? sourceModelId,
        CancellationToken cancellationToken = default)
    {
        var candidates = await ListCandidatesAsync(cancellationToken);
        if (candidates.Count == 0)
            return IdentityEditModelCatalogResult.Empty;

        var source = await LoadSourceAsync(sourceModelId, cancellationToken);
        var paired = source is null
            ? null
            : candidates.FirstOrDefault(candidate => NamesTheSameArtifact(candidate.Model, source.Artifact));

        var ordered = paired is null
            ? candidates.Select(candidate => candidate.Choice).ToList()
            : [paired.Choice, .. candidates
                .Where(candidate => !string.Equals(candidate.Choice.ModelId, paired.Choice.ModelId, StringComparison.Ordinal))
                .Select(candidate => candidate.Choice)];

        return new IdentityEditModelCatalogResult(
            ordered,
            paired?.Choice.ModelId,
            paired?.Choice.DisplayName,
            source?.Model.Id,
            source?.Model.DisplayName);
    }

    public async Task<ResolvedImageEditorModel> ResolveAsync(
        string? requestedModelId,
        string? sourceModelId,
        CancellationToken cancellationToken = default)
    {
        var described = await DescribeAsync(sourceModelId, cancellationToken);
        var chosen = string.IsNullOrWhiteSpace(requestedModelId)
            ? described.DefaultModelId
            : requestedModelId.Trim();

        // No identity-capable row is configured, so there is nothing to choose between: keep the configured editor
        // default and let the carryability proof name what the chosen model is missing. Refusing here instead would
        // turn a configuration gap into "identity is broken".
        if (string.IsNullOrWhiteSpace(chosen))
            return await _editorModels.ResolveAsync(cancellationToken);

        if (!described.Choices.Any(choice => string.Equals(choice.ModelId, chosen, StringComparison.Ordinal)))
        {
            var offered = described.Choices.Count == 0
                ? "none are configured"
                : string.Join(", ", described.Choices.Select(choice => $"'{choice.DisplayName}'"));
            throw new ModelResolutionException(
                $"Image editor model '{chosen}' cannot run a face-only identity pass. Identity travels as a REFERENCE "
                + $"IMAGE, so the editor row must declare a qualified '{ReferenceStrategyResolver.IdentityNativeMultiReference}' "
                + "identity strategy and must not carry a camera-angle adapter. Identity-capable checkpoints: "
                + offered + ". Choose one of those in the Identity stage.");
        }

        return await _editorModels.ResolveByIdAsync(chosen, cancellationToken);
    }

    /// <summary>
    /// Every callable editor row that can actually carry a face reference. The picker and the enqueue boundary read
    /// this one list, so "offered" can never exceed "executable".
    /// </summary>
    private async Task<List<Candidate>> ListCandidatesAsync(CancellationToken cancellationToken)
    {
        var listed = await _editorModels.ListImageEditorModelsAsync(cancellationToken);
        var candidates = new List<Candidate>(listed.Count);
        foreach (var choice in listed)
        {
            // A camera-angle adapter is a different job: it re-orbits the camera around a subject, and running it on a
            // face correction would move the very frame the pass is required to preserve.
            if (choice.SupportsMultiAngleCamera)
                continue;

            // No native-reference identity strategy means no reference images reach the graph, and a face that never
            // reaches the sampler cannot be transferred. The 2511/Rapid-AIO/Remix editors declare exactly this.
            var carriesReferenceImages = choice.QualifiedStrategies.Any(strategy =>
                string.Equals(strategy, QwenImage21ModelSettings.ReferenceStrategy, StringComparison.OrdinalIgnoreCase));
            if (!carriesReferenceImages)
                continue;

            var model = await _models.GetByIdAsync(choice.ModelId, cancellationToken);
            if (model is null)
                continue;

            candidates.Add(new Candidate(choice, model));
        }

        return candidates;
    }

    private async Task<SourceRow?> LoadSourceAsync(string? sourceModelId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(sourceModelId))
            return null;

        var model = await _models.GetByIdAsync(sourceModelId.Trim(), cancellationToken);
        if (model is null)
            return null;

        // A GENERATION row names its artifact in the qualification it was measured against; an EDITOR row names it in
        // its configured editor artifacts. Both are configured data, so a source that is itself a previous identity or
        // finish attempt (created by an editor row) still pairs, which is what makes a second identity pass on a
        // corrected image default to the checkpoint that corrected it.
        var artifact = FirstConfigured(
            model.ImageEditorDiffusionModel,
            QwenImage21ModelSettings.TryResolveQualifiedUnetName(model));

        return artifact is null ? null : new SourceRow(model, artifact);
    }

    private static bool NamesTheSameArtifact(RegisteredModel editor, string artifact)
    {
        var editorArtifact = FirstConfigured(editor.ImageEditorDiffusionModel);
        return editorArtifact is not null
               && string.Equals(editorArtifact, artifact, StringComparison.OrdinalIgnoreCase);
    }

    private static string? FirstConfigured(params string?[] values)
        => values.Select(value => value?.Trim())
            .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));

    private sealed record Candidate(SceneImageModelChoice Choice, RegisteredModel Model);

    private sealed record SourceRow(RegisteredModel Model, string Artifact);
}
