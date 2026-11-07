using DreamGenClone.Application.ModelManager;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay;

namespace DreamGenClone.SessionHarness.Recording;

/// <summary>Tags each <see cref="ResolvedModel"/> it returns with the AppFunction that resolved it.</summary>
internal sealed class RecordingModelResolutionService : IModelResolutionService
{
    private readonly IModelResolutionService _inner;
    private readonly ResolvedModelRoles _roles;

    internal RecordingModelResolutionService(IModelResolutionService inner, ResolvedModelRoles roles)
    {
        _inner = inner;
        _roles = roles;
    }

    public async Task<ResolvedModel> ResolveAsync(
        AppFunction function,
        string? sessionModelId = null,
        double? sessionTemperature = null,
        double? sessionTopP = null,
        int? sessionMaxTokens = null,
        CancellationToken cancellationToken = default)
    {
        var model = await _inner.ResolveAsync(function, sessionModelId, sessionTemperature, sessionTopP, sessionMaxTokens, cancellationToken)
            .ConfigureAwait(false);
        _roles.Tag(model, function.ToString());
        return model;
    }

    public Task<ResolvedModel> ResolveImagePromptModelAsync(string? sessionOverrideId = null, CancellationToken cancellationToken = default)
        => _inner.ResolveImagePromptModelAsync(sessionOverrideId, cancellationToken);

    public Task<ResolvedImageModel> ResolveImageModelAsync(string? sessionOverrideId = null, CancellationToken cancellationToken = default)
        => _inner.ResolveImageModelAsync(sessionOverrideId, cancellationToken);

    public Task<ResolvedIdentityImageModel> ResolveIdentityImageModelAsync(string? sessionOverrideId = null, CancellationToken cancellationToken = default)
        => _inner.ResolveIdentityImageModelAsync(sessionOverrideId, cancellationToken);

    public Task<ResolvedImageModel> ResolveImageModelByIdAsync(string modelId, CancellationToken cancellationToken = default)
        => _inner.ResolveImageModelByIdAsync(modelId, cancellationToken);

    public Task<ResolvedIdentityImageModel> ResolveIdentityImageModelByIdAsync(string modelId, CancellationToken cancellationToken = default)
        => _inner.ResolveIdentityImageModelByIdAsync(modelId, cancellationToken);

    public Task<ResolvedImageModel> ResolveImagePromptGenerationModelAsync(SceneImagePromptStyle promptStyle, string? preferredModelId, CancellationToken cancellationToken = default)
        => _inner.ResolveImagePromptGenerationModelAsync(promptStyle, preferredModelId, cancellationToken);

    public Task<IReadOnlyList<SceneImageModelChoice>> ListSceneImageModelsAsync(bool identityCapableOnly, CancellationToken cancellationToken = default)
        => _inner.ListSceneImageModelsAsync(identityCapableOnly, cancellationToken);

    public Task<ResolvedVideoModel> ResolveVideoModelAsync(string? modelId = null, CancellationToken cancellationToken = default)
        => _inner.ResolveVideoModelAsync(modelId, cancellationToken);

    public Task<IReadOnlyList<SceneImageModelChoice>> ListSceneVideoModelsAsync(CancellationToken cancellationToken = default)
        => _inner.ListSceneVideoModelsAsync(cancellationToken);
}
