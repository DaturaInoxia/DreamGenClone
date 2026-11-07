using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.ModelManager;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay;

namespace DreamGenClone.Tests.RolePlay.Drama.Llm;

/// <summary>
/// A completion client that replays recorded responses in order and records the prompts it received. The fixtures are
/// recorded-model answers in the shape the V1 fixtures use (<c>tools/drama-v1/fixtures</c>) and that the role prompt
/// templates require; no S2 live recording exists yet, so the fixture provenance is the template contract itself.
/// </summary>
internal sealed class ScriptedCompletionClient : ICompletionClient
{
    private readonly Queue<string> _responses;
    private readonly bool _repeatLast;
    private readonly string? _last;

    internal ScriptedCompletionClient(params string[] responses)
        : this(repeatLast: false, responses)
    {
    }

    /// <summary>A repeatable script: once the list runs out, the last response is served again.</summary>
    internal ScriptedCompletionClient(bool repeatLast, params string[] responses)
    {
        _responses = new Queue<string>(responses);
        _repeatLast = repeatLast;
        _last = responses.Length == 0 ? null : responses[^1];
    }

    internal int Calls { get; private set; }

    internal List<(string System, string User)> Requests { get; } = [];

    public Task<string> GenerateAsync(
        string systemMessage,
        string userMessage,
        ResolvedModel resolved,
        CancellationToken cancellationToken = default)
    {
        Calls++;
        Requests.Add((systemMessage, userMessage));
        if (_responses.Count == 0)
        {
            if (!_repeatLast || _last is null)
                {
                    throw new InvalidOperationException("The fixture script has no response left.");
                }

                return Task.FromResult(_last);
        }

        return Task.FromResult(_responses.Dequeue());
    }

    public Task<string> GenerateAsync(string prompt, ResolvedModel resolved, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    public Task<string> StreamGenerateAsync(string prompt, ResolvedModel resolved, Func<string, Task> onChunk, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    public Task<string> StreamGenerateAsync(string systemMessage, string userMessage, ResolvedModel resolved, Func<string, Task> onChunk, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    public Task<bool> CheckHealthAsync(string providerBaseUrl, int timeoutSeconds, string? decryptedApiKey, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    public Task<(bool Success, string Message)> CheckModelHealthAsync(string providerBaseUrl, string chatCompletionsPath, int timeoutSeconds, string? decryptedApiKey, string modelIdentifier, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    public Task<(string Content, string? Reasoning)> GenerateWithReasoningAsync(string prompt, ResolvedModel resolved, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    public Task<(string Content, string? Reasoning)> GenerateWithReasoningAsync(string systemMessage, string userMessage, ResolvedModel resolved, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    public Task<(string Content, string? Reasoning)> StreamGenerateWithReasoningAsync(string prompt, ResolvedModel resolved, Func<string, Task> onChunk, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    public Task<(string Content, string? Reasoning)> StreamGenerateWithReasoningAsync(string systemMessage, string userMessage, ResolvedModel resolved, Func<string, Task> onChunk, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();
}

/// <summary>
/// Resolves one expected <see cref="AppFunction"/> to a fixed model, or throws <see cref="ModelResolutionException"/> to
/// exercise the missing-Model-Manager-row path (<c>DRAMA-CFG-003</c>).
/// </summary>
internal sealed class FixedModelResolver : IModelResolutionService
{
    private readonly AppFunction _expected;
    private readonly bool _throwMissingRow;

    internal FixedModelResolver(AppFunction expected, bool throwMissingRow = false)
    {
        _expected = expected;
        _throwMissingRow = throwMissingRow;
    }

    public Task<ResolvedModel> ResolveAsync(
        AppFunction function,
        string? sessionModelId = null,
        double? sessionTemperature = null,
        double? sessionTopP = null,
        int? sessionMaxTokens = null,
        CancellationToken cancellationToken = default)
    {
        if (_throwMissingRow)
        {
            throw new ModelResolutionException($"No model configured for function '{function}'.");
        }

        if (function != _expected)
        {
            throw new ModelResolutionException($"Unexpected function '{function}'.");
        }

        return Task.FromResult(new ResolvedModel(
            "http://localhost:1234",
            "/v1/chat/completions",
            30,
            null,
            "deepseek-flash",
            0.4,
            0.9,
            2000,
            "TestProvider",
            false));
    }

    public Task<ResolvedModel> ResolveImagePromptModelAsync(string? sessionOverrideId = null, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    public Task<ResolvedImageModel> ResolveImageModelAsync(string? sessionOverrideId = null, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    public Task<ResolvedIdentityImageModel> ResolveIdentityImageModelAsync(string? sessionOverrideId = null, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    public Task<ResolvedImageModel> ResolveImageModelByIdAsync(string modelId, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    public Task<ResolvedIdentityImageModel> ResolveIdentityImageModelByIdAsync(string modelId, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    public Task<ResolvedImageModel> ResolveImagePromptGenerationModelAsync(SceneImagePromptStyle promptStyle, string? preferredModelId, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    public Task<IReadOnlyList<SceneImageModelChoice>> ListSceneImageModelsAsync(bool identityCapableOnly, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();
}
