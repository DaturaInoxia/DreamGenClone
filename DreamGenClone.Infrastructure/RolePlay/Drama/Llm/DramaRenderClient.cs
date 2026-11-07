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

        var requestJson = JsonSerializer.Serialize(new
        {
            system = request.SystemMessage,
            user = request.UserMessage,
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
        }, DramaJson.Options);

        var stopwatch = Stopwatch.StartNew();
        var content = await _completion.GenerateAsync(
            request.SystemMessage,
            request.UserMessage,
            resolved,
            cancellationToken);
        stopwatch.Stop();

        var callId = Guid.NewGuid().ToString("N");
        var parse = ChannelParser.Parse(content, request.Format);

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
                content,
                errorsJson,
                (int)stopwatch.ElapsedMilliseconds,
                DateTime.UtcNow,
                null);

            return new RenderCallResult.ParseFailed(failure.Errors, content, failedCall);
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
            content,
            parsedJson,
            (int)stopwatch.ElapsedMilliseconds,
            DateTime.UtcNow,
            null);

        return new RenderCallResult.Rendered(record, content, call);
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
