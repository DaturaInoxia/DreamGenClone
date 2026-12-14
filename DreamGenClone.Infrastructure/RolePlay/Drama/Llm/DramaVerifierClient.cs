using System.Diagnostics;
using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.ModelManager;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Llm;

/// <summary>
/// B-170 ARCHITECTURE-V2 section 13 / T-S2-37: the <c>DramaVerifier</c> role client. It resolves the function's Model
/// Manager row through <see cref="IModelResolutionService"/> (a missing row is <c>DRAMA-CFG-003</c>), makes one batched
/// call over every rendering position, parses the answer with <see cref="VerifierOutputParser"/>, and returns the
/// violation list with evidence plus every journal-ready <see cref="DramaLlmCallRecord"/>. An unusable answer is
/// re-asked exactly once with the problems quoted; an answer that is still unusable is <c>DRAMA-VER-001</c>, because no
/// step can commit without a verdict (ARCHITECTURE-V2 section 7 stage 7).
/// </summary>
public sealed class DramaVerifierClient : IDramaVerifierClient
{
    private const string Role = nameof(AppFunction.DramaVerifier);
    private const string VerifyPurpose = "verifier";
    private const string RepairPurpose = "verifier-repair";

    private readonly ICompletionClient _completion;
    private readonly IModelResolutionService _models;

    public DramaVerifierClient(ICompletionClient completion, IModelResolutionService models)
    {
        _completion = completion;
        _models = models;
    }

    public async Task<VerifierCallResult> VerifyAsync(VerifierRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Positions);
        ArgumentNullException.ThrowIfNull(request.Checks);

        if (request.Positions.Count == 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Step '{request.StepId}' has no rendering position; there is nothing for the verifier to judge.");
        }

        var resolved = await ResolveModelAsync(cancellationToken);
        var agentIds = new List<string>(request.Positions.Count + 1);
        foreach (var position in request.Positions)
        {
            agentIds.Add(position.AgentId);
        }

        // The scene is not a plan position, but the beat's scene contract is judged on it, so the model must be allowed to
        // attribute a violation to the scene. This is unconditional (2026-12-13, session 0b4c33f8 step 19 attempt 2): a
        // verifier answer that named the scene while the request carried no rendered scene prose was declared unusable,
        // the repair repeated it, and the step died with DRAMA-VER-001 instead of committing or repairing.
        agentIds.Add(DeterministicVerifier.SceneAgentId);

        var calls = new List<DramaLlmCallRecord>(2);

        var first = await CallAsync(
            request,
            resolved,
            VerifierPromptTemplate.BuildUserPrompt(request),
            VerifyPurpose,
            1,
            cancellationToken);
        calls.Add(first.Call);

        var violations = VerifierOutputParser.Parse(first.Content, agentIds, out var error);
        if (violations is not null)
        {
            return new VerifierCallResult(WardrobeContinuityFilter.DropAdjustmentNotes(violations), calls, 1);
        }

        var problems = new List<string> { error };

        var repaired = await CallAsync(
            request,
            resolved,
            VerifierPromptTemplate.BuildRepairPrompt(request, first.Content, problems),
            RepairPurpose,
            2,
            cancellationToken);
        calls.Add(repaired.Call);

        var repairedViolations = VerifierOutputParser.Parse(repaired.Content, agentIds, out var repairedError);
        if (repairedViolations is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-VER-001",
                $"The {nameof(AppFunction.DramaVerifier)} answer stayed unusable after one repair: {repairedError}"
                + " A step cannot commit without a verdict (ARCHITECTURE-V2 section 7 stage 7).");
        }

        return new VerifierCallResult(WardrobeContinuityFilter.DropAdjustmentNotes(repairedViolations), calls, 2);
    }

    private async Task<ResolvedModel> ResolveModelAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await _models.ResolveAsync(AppFunction.DramaVerifier, cancellationToken: cancellationToken);
        }
        catch (ModelResolutionException ex)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                $"The Model Manager row for '{AppFunction.DramaVerifier}' is missing or unusable: {ex.Message}");
        }
    }

    private async Task<(string Content, DramaLlmCallRecord Call)> CallAsync(
        VerifierRequest request,
        ResolvedModel resolved,
        string userMessage,
        string purpose,
        int attempt,
        CancellationToken cancellationToken)
    {
        var requestJson = JsonSerializer.Serialize(new
        {
            system = VerifierPromptTemplate.SystemPrompt,
            user = userMessage,
            temperature = resolved.Temperature,
            topP = resolved.TopP,
            maxTokens = resolved.MaxTokens,
            thinking = resolved.ThinkingMode.ToString(),
        }, DramaJson.Options);

        var stopwatch = Stopwatch.StartNew();
        var content = await _completion.GenerateAsync(
            VerifierPromptTemplate.SystemPrompt,
            userMessage,
            resolved,
            cancellationToken);
        stopwatch.Stop();

        var record = new DramaLlmCallRecord(
            Guid.NewGuid().ToString("N"),
            request.SessionId,
            request.StepId,
            Role,
            purpose,
            attempt,
            resolved.ModelIdentifier,
            resolved.ProviderName,
            requestJson,
            content,
            null,
            (int)stopwatch.ElapsedMilliseconds,
            DateTime.UtcNow,
            null);

        return (content, record);
    }
}
