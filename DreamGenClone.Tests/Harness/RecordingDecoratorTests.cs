using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.ModelManager;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.SessionHarness.Recording;

namespace DreamGenClone.Tests.Harness;

public sealed class RecordingDecoratorTests
{
    private static ResolvedModel Model(string id = "model-1", string provider = "test-provider")
        => new("https://example.test", "/v1/chat", 30, null, id, 0.7, 0.9, 4096, provider, false);

    [Fact]
    public async Task ResolvedModel_IsTaggedAndRecordedWithItsRole()
    {
        var roles = new ResolvedModelRoles();
        var resolution = new RecordingModelResolutionService(new FakeResolution(_ => Model()), roles);
        var log = new CallLog();
        var client = new RecordingCompletionClient(new FakeCompletion(_ => "ok"), roles, log);

        var model = await resolution.ResolveAsync(AppFunction.RolePlayGeneration);
        await client.GenerateAsync("hello", model);

        var call = Assert.Single(log.Snapshot());
        Assert.Equal(AppFunction.RolePlayGeneration.ToString(), call.Role);
        Assert.Equal("model-1", call.ModelIdentifier);
        Assert.Equal("test-provider", call.ProviderName);
        Assert.Equal(5, call.PromptChars);
        Assert.Equal(2, call.ResponseChars);
        Assert.False(call.Streamed);
        Assert.Null(call.Error);
    }

    [Fact]
    public async Task WithCopiedModel_IsRecordedAsUnattributed()
    {
        var roles = new ResolvedModelRoles();
        var resolution = new RecordingModelResolutionService(new FakeResolution(_ => Model()), roles);
        var log = new CallLog();
        var client = new RecordingCompletionClient(new FakeCompletion(_ => "ok"), roles, log);

        var model = await resolution.ResolveAsync(AppFunction.RolePlayGeneration);
        var copy = model with { ModelIdentifier = "model-2" };
        await client.GenerateAsync("x", copy);

        var call = Assert.Single(log.Snapshot());
        Assert.Equal("Unattributed", call.Role);
    }

    [Fact]
    public async Task Error_IsRecordedAndRethrown()
    {
        var roles = new ResolvedModelRoles();
        var log = new CallLog();
        var client = new RecordingCompletionClient(new FakeCompletion(_ => throw new InvalidOperationException("boom")), roles, log);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => client.GenerateAsync("x", Model()));

        Assert.Equal("boom", ex.Message);
        var call = Assert.Single(log.Snapshot());
        Assert.Equal("boom", call.Error);
        Assert.Equal("Unattributed", call.Role);
    }

    [Fact]
    public async Task Streaming_IsRecordedAsStreamed()
    {
        var roles = new ResolvedModelRoles();
        var log = new CallLog();
        var client = new RecordingCompletionClient(new FakeCompletion(_ => "streamed"), roles, log);

        await client.StreamGenerateAsync("p", Model(), _ => Task.CompletedTask);

        var call = Assert.Single(log.Snapshot());
        Assert.True(call.Streamed);
        Assert.Equal("streamed".Length, call.ResponseChars);
    }

    [Fact]
    public async Task HealthChecks_AreNotRecorded()
    {
        var roles = new ResolvedModelRoles();
        var log = new CallLog();
        var client = new RecordingCompletionClient(new FakeCompletion(_ => "ok"), roles, log);

        var ok = await client.CheckHealthAsync("https://x", 5, null);

        Assert.True(ok);
        Assert.Empty(log.Snapshot());
    }

    [Fact]
    public async Task CallLogSnapshot_IsAStableCopy()
    {
        var roles = new ResolvedModelRoles();
        var log = new CallLog();
        var client = new RecordingCompletionClient(new FakeCompletion(_ => "a"), roles, log);

        await client.GenerateAsync("x", Model());
        var snapshot = log.Snapshot();
        await client.GenerateAsync("y", Model());

        Assert.Single(snapshot);
        Assert.Equal(2, log.Snapshot().Count);
    }

    private sealed class FakeResolution : IModelResolutionService
    {
        private readonly Func<AppFunction, ResolvedModel> _resolve;

        public FakeResolution(Func<AppFunction, ResolvedModel> resolve) => _resolve = resolve;

        public Task<ResolvedModel> ResolveAsync(AppFunction function, string? sessionModelId = null, double? sessionTemperature = null, double? sessionTopP = null, int? sessionMaxTokens = null, CancellationToken cancellationToken = default)
            => Task.FromResult(_resolve(function));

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

        public Task<IReadOnlyList<SceneImageModelChoice>> ListSceneImageModelsAsync(bool identityCapableOnly, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }

    private sealed class FakeCompletion : ICompletionClient
    {
        private readonly Func<string, string> _generate;

        public FakeCompletion(Func<string, string> generate) => _generate = generate;

        public Task<string> GenerateAsync(string prompt, ResolvedModel resolved, CancellationToken cancellationToken = default)
            => Task.FromResult(_generate(prompt));

        public Task<string> GenerateAsync(string systemMessage, string userMessage, ResolvedModel resolved, CancellationToken cancellationToken = default)
            => Task.FromResult(_generate(systemMessage + userMessage));

        public Task<string> StreamGenerateAsync(string prompt, ResolvedModel resolved, Func<string, Task> onChunk, CancellationToken cancellationToken = default)
            => Task.FromResult(_generate(prompt));

        public Task<string> StreamGenerateAsync(string systemMessage, string userMessage, ResolvedModel resolved, Func<string, Task> onChunk, CancellationToken cancellationToken = default)
            => Task.FromResult(_generate(systemMessage + userMessage));

        public Task<bool> CheckHealthAsync(string providerBaseUrl, int timeoutSeconds, string? decryptedApiKey, CancellationToken cancellationToken = default)
            => Task.FromResult(true);

        public Task<(bool Success, string Message)> CheckModelHealthAsync(string providerBaseUrl, string chatCompletionsPath, int timeoutSeconds, string? decryptedApiKey, string modelIdentifier, CancellationToken cancellationToken = default)
            => Task.FromResult((true, "ok"));

        public Task<(string Content, string? Reasoning)> GenerateWithReasoningAsync(string prompt, ResolvedModel resolved, CancellationToken cancellationToken = default)
            => Task.FromResult<(string Content, string? Reasoning)>((_generate(prompt), null));

        public Task<(string Content, string? Reasoning)> GenerateWithReasoningAsync(string systemMessage, string userMessage, ResolvedModel resolved, CancellationToken cancellationToken = default)
            => Task.FromResult<(string Content, string? Reasoning)>((_generate(systemMessage + userMessage), null));

        public Task<(string Content, string? Reasoning)> StreamGenerateWithReasoningAsync(string prompt, ResolvedModel resolved, Func<string, Task> onChunk, CancellationToken cancellationToken = default)
            => Task.FromResult<(string Content, string? Reasoning)>((_generate(prompt), null));

        public Task<(string Content, string? Reasoning)> StreamGenerateWithReasoningAsync(string systemMessage, string userMessage, ResolvedModel resolved, Func<string, Task> onChunk, CancellationToken cancellationToken = default)
            => Task.FromResult<(string Content, string? Reasoning)>((_generate(systemMessage + userMessage), null));
    }
}
