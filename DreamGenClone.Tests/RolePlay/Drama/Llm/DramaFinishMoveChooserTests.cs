using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Infrastructure.RolePlay.Drama.Llm;

namespace DreamGenClone.Tests.RolePlay.Drama.Llm;

/// <summary>
/// D-465: the model/agent finish choice. The chooser is one isolated seam over the existing DramaRender model row; its
/// answer must be a key from the allowed, heat-filtered menu, and the first-time directive must reach its prompt. An
/// invalid answer returns an error with its call record and never falls back to the D-219 tier draw.
/// </summary>
public sealed class DramaFinishMoveChooserTests
{
    private const string FirstTimeSentinel = "THIS IS THE FIRST TIME WITH THIS MAN - chooser context sentinel.";

    [Fact]
    public async Task Choose_ValidKey_ReturnsItAndJournalsAFinishChoiceCall()
    {
        var completion = new CapturingCompletionClient("{\"move\":\"On Hand\"}");
        var chooser = new DramaFinishMoveChooser(completion, new FixedModelResolver(AppFunction.DramaRender));

        var result = await chooser.ChooseAsync(Request("On Hand", "On Ground"));

        Assert.Null(result.Error);
        Assert.Equal("On Hand", result.MoveKey);
        Assert.Equal("DramaRender", result.Call.Role);
        Assert.Equal("finish-choice", result.Call.Purpose);
        Assert.Equal("step-1", result.Call.StepId);
        Assert.Contains(FirstTimeSentinel, result.Call.RequestJson!, StringComparison.Ordinal);
        Assert.Contains("On Hand", result.Call.RequestJson!, StringComparison.Ordinal);
        Assert.Contains("On Ground", result.Call.RequestJson!, StringComparison.Ordinal);
        Assert.Contains("wife is the scene", result.Call.RequestJson!, StringComparison.Ordinal);
        Assert.Single(completion.Requests);
    }

    [Fact]
    public async Task Choose_KeyOutsideTheAllowedMenu_ReturnsAnError_NoTierFallback()
    {
        var completion = new CapturingCompletionClient("{\"move\":\"On Face\"}");
        var chooser = new DramaFinishMoveChooser(completion, new FixedModelResolver(AppFunction.DramaRender));

        var result = await chooser.ChooseAsync(Request("On Hand", "On Ground"));

        Assert.Null(result.MoveKey);
        Assert.NotNull(result.Error);
        Assert.Contains("not in the allowed menu", result.Error!, StringComparison.Ordinal);
        Assert.NotNull(result.Call);
        Assert.Equal("finish-choice", result.Call.Purpose);
    }

    [Fact]
    public async Task Choose_FirstTimeDirectiveAndManualFamilies_AreInThePrompt()
    {
        var completion = new CapturingCompletionClient("{\"move\":\"On Ground\"}");
        var chooser = new DramaFinishMoveChooser(completion, new FixedModelResolver(AppFunction.DramaRender));

        var result = await chooser.ChooseAsync(Request("On Hand", "On Ground"));

        Assert.Null(result.Error);
        Assert.Equal("On Ground", result.MoveKey);
        var (system, user) = Assert.Single(completion.Requests);
        Assert.Contains("wife is the scene's initiator", system, StringComparison.Ordinal);
        Assert.Contains(FirstTimeSentinel, user, StringComparison.Ordinal);
        Assert.Contains("First time with this man: True", user, StringComparison.Ordinal);
        Assert.Contains("Open act: 3a (family: manual)", user, StringComparison.Ordinal);
        Assert.Contains("- On Hand:", user, StringComparison.Ordinal);
        Assert.Contains("- On Ground:", user, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Choose_EmptyAllowedMenu_ThrowsTheNamedConfigurationError()
    {
        var chooser = new DramaFinishMoveChooser(
            new CapturingCompletionClient("{\"move\":\"On Hand\"}"),
            new FixedModelResolver(AppFunction.DramaRender));
        var request = new FinishMoveChoiceRequest(
            "session-1",
            "step-1",
            "finish.him",
            "3a",
            "manual",
            false,
            0.2m,
            40m,
            30m,
            40m,
            40m,
            60m,
            30m,
            false,
            [],
            true,
            true,
            FirstTimeSentinel,
            [],
            "The wife is the scene's initiator.");

        var error = await Assert.ThrowsAsync<DramaConfigurationException>(() => chooser.ChooseAsync(request));

        Assert.Equal("DRAMA-FINISH-002", error.Code);
    }

    private static FinishMoveChoiceRequest Request(params string[] allowed)
        => new(
            "session-1",
            "step-1",
            "finish.him",
            "3a",
            "manual",
            false,
            0.20m,
            40m,
            30m,
            40m,
            40m,
            60m,
            30m,
            false,
            ["on-face"],
            true,
            true,
            FirstTimeSentinel,
            allowed.Select(key => new FinishMoveOption(
                key,
                key == "On Hand" ? "Finishes on her hand." : "Finishes on the ground.",
                ["manual"],
                "nothing",
                1,
                false,
                null,
                false)).ToList(),
            "The wife is the scene's initiator; the open act is a handjob.");

    /// <summary>The two client methods the chooser uses are real; the rest of the interface is never reached here.</summary>
    private sealed class CapturingCompletionClient(string response) : ICompletionClient
    {
        public List<(string System, string User)> Requests { get; } = [];

        public Task<string> GenerateAsync(
            string systemMessage,
            string userMessage,
            ResolvedModel resolved,
            CancellationToken cancellationToken = default)
        {
            Requests.Add((systemMessage, userMessage));
            return Task.FromResult(response);
        }

        public Task<string> GenerateAsync(string prompt, ResolvedModel resolved, CancellationToken cancellationToken = default)
            => Task.FromResult(response);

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
}
