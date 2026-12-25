using System.Diagnostics;
using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.ModelManager;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Llm;

/// <summary>
/// B-170 ARCHITECTURE-V2 section 19.1 / T-S2-36: the <c>DramaRender</c> role client. It resolves the function's Model
/// Manager row through <see cref="IModelResolutionService"/> (a missing row is <c>DRAMA-CFG-003</c>), makes exactly one
/// call with the position prompt the prompt builder assembled, parses the channelled answer with
/// <see cref="ChannelParser"/> into a DATA-MODEL 8 <see cref="RenderRecord"/>, and returns the journal-ready
/// <see cref="DramaLlmCallRecord"/>. A channel-format failure is the typed
/// <see cref="RenderCallResult.ParseFailed"/> member, which still carries the call: the repair loop re-renders the
/// position with the violations quoted (ARCHITECTURE-V2 section 13), so this client never repairs on its own and the
/// repair limit stays in one place.
/// </summary>
public sealed class DramaRenderClient : IDramaRenderClient
{
    private const string Role = nameof(AppFunction.DramaRender);
    private const string Purpose = "render";

    private readonly ICompletionClient _completion;
    private readonly IModelResolutionService _models;

    public DramaRenderClient(ICompletionClient completion, IModelResolutionService models)
    {
        _completion = completion;
        _models = models;
    }

    public async Task<RenderCallResult> RenderAsync(RenderRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Format);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.AgentId);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.SystemMessage);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.UserMessage);

        var resolved = await ResolveModelAsync(cancellationToken);

        // Basalt (and every OpenAI-compatible provider) supports a per-request stop sequence. The render envelope ends
        // on one tag: the scene render on its public tag, a position render on its private tag. The provider omits the
        // matched stop string from the returned content, so the closing tag is restored below before ChannelParser sees
        // it. This closes the envelope after the last tag; the model cannot append untagged scene prose after it.
        var stopTag = request.IsScene ? request.Format.PublicTag : request.Format.PrivateTag;
        var stopSequences = new[] { $"</{stopTag}>" };
        var userMessage = request.UserMessage + FinalFormatReminder(request);

        var requestJson = JsonSerializer.Serialize(new
        {
            system = request.SystemMessage,
            user = userMessage,
            channelFormat = new
            {
                publicTag = request.Format.PublicTag,
                covertTag = request.Format.CovertTag,
                privateTag = request.Format.PrivateTag,
            },
            temperature = resolved.Temperature,
            topP = resolved.TopP,
            maxTokens = resolved.MaxTokens,
            thinking = resolved.ThinkingMode.ToString(),
            stop = stopSequences,
        }, DramaJson.Options);

        var stopwatch = Stopwatch.StartNew();
        var content = await _completion.GenerateAsync(
            request.SystemMessage,
            userMessage,
            resolved,
            stopSequences,
            cancellationToken);
        stopwatch.Stop();

        var normalizedContent = RestoreStoppedClosingTag(content, stopTag);
        var callId = Guid.NewGuid().ToString("N");
        var parse = ChannelParser.Parse(normalizedContent, request.Format);

        if (parse is ChannelParseResult.Fail failure)
        {
            var errorsJson = JsonSerializer.Serialize(new
            {
                errors = failure.Errors.Select(error => new { code = error.Code, message = error.Message }),
            }, DramaJson.Options);

            var failedCall = new DramaLlmCallRecord(
                callId,
                request.SessionId,
                request.StepId,
                Role,
                Purpose,
                1,
                resolved.ModelIdentifier,
                resolved.ProviderName,
                requestJson,
                normalizedContent,
                errorsJson,
                (int)stopwatch.ElapsedMilliseconds,
                DateTime.UtcNow,
                null);

            return new RenderCallResult.ParseFailed(failure.Errors, normalizedContent, failedCall);
        }

        var channels = ((ChannelParseResult.Ok)parse).Channels;
        var record = RenderRecord.From(request.AgentId, channels, [callId]);
        var parsedJson = JsonSerializer.Serialize(record, DramaJson.Options);

        var call = new DramaLlmCallRecord(
            callId,
            request.SessionId,
            request.StepId,
            Role,
            Purpose,
            1,
            resolved.ModelIdentifier,
            resolved.ProviderName,
            requestJson,
            normalizedContent,
            parsedJson,
            (int)stopwatch.ElapsedMilliseconds,
            DateTime.UtcNow,
            null);

        return new RenderCallResult.Rendered(record, normalizedContent, call);
    }

    /// <summary>
    /// The format rule is repeated at the end of the user message, after any SCENE SO FAR block the orchestrator appended.
    /// Local models otherwise treat the last scene text as something to continue and emit untagged prose after the
    /// channel envelope; the earlier OUTPUT FORMAT section is a long way back in a 6k+ token prompt.
    /// </summary>
    private static string FinalFormatReminder(RenderRequest request)
    {
        var format = request.Format;
        return request.IsScene
            ? $"\n\nFORMAT CHECK: Return exactly one <{format.PublicTag}>...</{format.PublicTag}> segment and nothing else. "
                + $"Do not write any text before <{format.PublicTag}> or after </{format.PublicTag}>."
            : $"\n\nFORMAT CHECK: Return exactly the channel segments the OUTPUT FORMAT section defines - one "
                + $"<{format.PublicTag}> segment, any allowed <{format.CovertTag}> segments, and one "
                + $"<{format.PrivateTag}> segment, in that order - and nothing else. Do not write text before the first "
                + $"tag, between segments, or after </{format.PrivateTag}>. Do not continue or rewrite the SCENE SO FAR "
                + $"text; end your response with </{format.PrivateTag}>.";
    }

    /// <summary>
    /// OpenAI-compatible providers remove the matched stop sequence from the returned content. Restore that closing
    /// tag when the model emitted the opening tag but the provider stripped the closing one. Without the stop sequence
    /// a compliant response already carries its closing tag and this is a no-op; a response that never opened the tag
    /// is left untouched for ChannelParser to reject by name.
    /// </summary>
    private static string RestoreStoppedClosingTag(string content, string tagName)
    {
        var opening = $"<{tagName}>";
        var closing = $"</{tagName}>";
        return content.Contains(opening, StringComparison.Ordinal)
            && !content.Contains(closing, StringComparison.Ordinal)
                ? content + closing
                : content;
    }

    private async Task<ResolvedModel> ResolveModelAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await _models.ResolveAsync(AppFunction.DramaRender, cancellationToken: cancellationToken);
        }
        catch (ModelResolutionException ex)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                $"The Model Manager row for '{AppFunction.DramaRender}' is missing or unusable: {ex.Message}");
        }
    }
}
