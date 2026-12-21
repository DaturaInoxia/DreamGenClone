using System.Diagnostics;
using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.ModelManager;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Llm;

/// <summary>
/// B-170 ARCHITECTURE-V2 section 19.1 / T-S2-36: the <c>DramaNarrativeClose</c> role client. It resolves the function's
/// Model Manager row through <see cref="IModelResolutionService"/> (a missing row is <c>DRAMA-CFG-003</c>), makes
/// exactly one call with the close prompt the prompt builder assembled from the omniscient view, and returns the
/// reader-facing text with the journal-ready <see cref="DramaLlmCallRecord"/>. The close has no channel format
/// (DATA-MODEL 9.2: one narrative paragraph), so there is nothing to parse; the boundary check on the close belongs to
/// the step orchestrator (ARCHITECTURE-V2 section 7 stage 8).
/// </summary>
public sealed class DramaCloseClient : IDramaCloseClient
{
    private const string Role = nameof(AppFunction.DramaNarrativeClose);
    private const string Purpose = "close";

    private readonly ICompletionClient _completion;
    private readonly IModelResolutionService _models;

    public DramaCloseClient(ICompletionClient completion, IModelResolutionService models)
    {
        _completion = completion;
        _models = models;
    }

    public async Task<CloseCallResult> CloseAsync(CloseRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.SystemMessage);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.UserMessage);

        var resolved = await ResolveModelAsync(cancellationToken);

        var requestJson = JsonSerializer.Serialize(new
        {
            system = request.SystemMessage,
            user = request.UserMessage,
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

        var text = content.Trim();
        if (text.Length == 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"The {nameof(AppFunction.DramaNarrativeClose)} model returned an empty reader close for step "
                + $"'{request.StepId}'; the reader transcript requires one paragraph (DATA-MODEL 9.2).");
        }

        var call = new DramaLlmCallRecord(
            Guid.NewGuid().ToString("N"),
            request.SessionId,
            request.StepId,
            Role,
            Purpose,
            1,
            resolved.ModelIdentifier,
            resolved.ProviderName,
            requestJson,
            content,
            JsonSerializer.Serialize(new { text }, DramaJson.Options),
            (int)stopwatch.ElapsedMilliseconds,
            DateTime.UtcNow,
            null);

        return new CloseCallResult(text, call);
    }

    private async Task<ResolvedModel> ResolveModelAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await _models.ResolveAsync(AppFunction.DramaNarrativeClose, cancellationToken: cancellationToken);
        }
        catch (ModelResolutionException ex)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                $"The Model Manager row for '{AppFunction.DramaNarrativeClose}' is missing or unusable: {ex.Message}");
        }
    }
}
