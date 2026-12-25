using System.Diagnostics;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Domain.ModelManager;

namespace DreamGenClone.SessionHarness.Recording;

/// <summary>
/// Wraps every Generate/Stream call on <see cref="ICompletionClient"/>, recording one <see cref="RecordedCall"/> each.
/// Health probes pass through unrecorded. Exceptions are recorded with their message and rethrown unchanged.
/// </summary>
internal sealed class RecordingCompletionClient : ICompletionClient
{
    private readonly ICompletionClient _inner;
    private readonly ResolvedModelRoles _roles;
    private readonly CallLog _log;

    internal RecordingCompletionClient(ICompletionClient inner, ResolvedModelRoles roles, CallLog log)
    {
        _inner = inner;
        _roles = roles;
        _log = log;
    }

    public Task<string> GenerateAsync(string prompt, ResolvedModel resolved, CancellationToken cancellationToken = default)
        => RecordStringAsync(prompt.Length, resolved, streamed: false, () => _inner.GenerateAsync(prompt, resolved, cancellationToken));

    public Task<string> GenerateAsync(string systemMessage, string userMessage, ResolvedModel resolved, CancellationToken cancellationToken = default)
        => RecordStringAsync(systemMessage.Length + userMessage.Length, resolved, streamed: false, () => _inner.GenerateAsync(systemMessage, userMessage, resolved, cancellationToken));

    public Task<string> GenerateAsync(string systemMessage, string userMessage, ResolvedModel resolved, IReadOnlyList<string> stopSequences, CancellationToken cancellationToken = default)
        => RecordStringAsync(systemMessage.Length + userMessage.Length, resolved, streamed: false, () => _inner.GenerateAsync(systemMessage, userMessage, resolved, stopSequences, cancellationToken));

    public Task<string> StreamGenerateAsync(string prompt, ResolvedModel resolved, Func<string, Task> onChunk, CancellationToken cancellationToken = default)
        => RecordStringAsync(prompt.Length, resolved, streamed: true, () => _inner.StreamGenerateAsync(prompt, resolved, onChunk, cancellationToken));

    public Task<string> StreamGenerateAsync(string systemMessage, string userMessage, ResolvedModel resolved, Func<string, Task> onChunk, CancellationToken cancellationToken = default)
        => RecordStringAsync(systemMessage.Length + userMessage.Length, resolved, streamed: true, () => _inner.StreamGenerateAsync(systemMessage, userMessage, resolved, onChunk, cancellationToken));

    public Task<bool> CheckHealthAsync(string providerBaseUrl, int timeoutSeconds, string? decryptedApiKey, CancellationToken cancellationToken = default)
        => _inner.CheckHealthAsync(providerBaseUrl, timeoutSeconds, decryptedApiKey, cancellationToken);

    public Task<(bool Success, string Message)> CheckModelHealthAsync(string providerBaseUrl, string chatCompletionsPath, int timeoutSeconds, string? decryptedApiKey, string modelIdentifier, CancellationToken cancellationToken = default)
        => _inner.CheckModelHealthAsync(providerBaseUrl, chatCompletionsPath, timeoutSeconds, decryptedApiKey, modelIdentifier, cancellationToken);

    public Task<(string Content, string? Reasoning)> GenerateWithReasoningAsync(string prompt, ResolvedModel resolved, CancellationToken cancellationToken = default)
        => RecordReasoningAsync(prompt.Length, resolved, streamed: false, () => _inner.GenerateWithReasoningAsync(prompt, resolved, cancellationToken));

    public Task<(string Content, string? Reasoning)> GenerateWithReasoningAsync(string systemMessage, string userMessage, ResolvedModel resolved, CancellationToken cancellationToken = default)
        => RecordReasoningAsync(systemMessage.Length + userMessage.Length, resolved, streamed: false, () => _inner.GenerateWithReasoningAsync(systemMessage, userMessage, resolved, cancellationToken));

    public Task<(string Content, string? Reasoning)> StreamGenerateWithReasoningAsync(string prompt, ResolvedModel resolved, Func<string, Task> onChunk, CancellationToken cancellationToken = default)
        => RecordReasoningAsync(prompt.Length, resolved, streamed: true, () => _inner.StreamGenerateWithReasoningAsync(prompt, resolved, onChunk, cancellationToken));

    public Task<(string Content, string? Reasoning)> StreamGenerateWithReasoningAsync(string systemMessage, string userMessage, ResolvedModel resolved, Func<string, Task> onChunk, CancellationToken cancellationToken = default)
        => RecordReasoningAsync(systemMessage.Length + userMessage.Length, resolved, streamed: true, () => _inner.StreamGenerateWithReasoningAsync(systemMessage, userMessage, resolved, onChunk, cancellationToken));

    private async Task<string> RecordStringAsync(int promptChars, ResolvedModel resolved, bool streamed, Func<Task<string>> call)
    {
        var started = DateTimeOffset.UtcNow;
        var stopwatch = Stopwatch.StartNew();
        try
        {
            var result = await call().ConfigureAwait(false);
            stopwatch.Stop();
            _log.Add(NewCall(resolved, promptChars, result.Length, streamed, error: null, started, stopwatch.ElapsedMilliseconds));
            return result;
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _log.Add(NewCall(resolved, promptChars, 0, streamed, ex.Message, started, stopwatch.ElapsedMilliseconds));
            throw;
        }
    }

    private async Task<(string Content, string? Reasoning)> RecordReasoningAsync(int promptChars, ResolvedModel resolved, bool streamed, Func<Task<(string Content, string? Reasoning)>> call)
    {
        var started = DateTimeOffset.UtcNow;
        var stopwatch = Stopwatch.StartNew();
        try
        {
            var (content, reasoning) = await call().ConfigureAwait(false);
            stopwatch.Stop();
            _log.Add(NewCall(resolved, promptChars, content.Length + (reasoning?.Length ?? 0), streamed, error: null, started, stopwatch.ElapsedMilliseconds));
            return (content, reasoning);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _log.Add(NewCall(resolved, promptChars, 0, streamed, ex.Message, started, stopwatch.ElapsedMilliseconds));
            throw;
        }
    }

    private RecordedCall NewCall(ResolvedModel resolved, int promptChars, int responseChars, bool streamed, string? error, DateTimeOffset started, long durationMs)
        => new(Guid.NewGuid().ToString(), _roles.RoleOf(resolved), resolved.ModelIdentifier, resolved.ProviderName, durationMs, promptChars, responseChars, streamed, error, started);
}
