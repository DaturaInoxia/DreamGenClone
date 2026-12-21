using System.Diagnostics;
using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.ModelManager;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Llm;

/// <summary>
/// B-193 8.1 steps 6-7 / B-170 DATA-MODEL 7: the <c>DramaGenesis</c> role client. It resolves the function's Model
/// Manager row through <see cref="IModelResolutionService"/> (a missing row is <c>DRAMA-CFG-003</c>), sends the genesis
/// prompt, parses the GenesisProposal JSON, validates it against the allowed sets, and on a violation performs exactly
/// one repair re-prompt carrying the violations. A proposal that is still invalid throws <c>GEN-009</c>. Every call is
/// returned as a journal-ready <see cref="DramaLlmCallRecord"/> (purpose <c>genesis</c> / <c>genesis-repair</c>).
/// </summary>
public sealed class DramaGenesisClient : IDramaGenesisClient
{
    private const string Role = nameof(AppFunction.DramaGenesis);
    private const string GenesisPurpose = "genesis";
    private const string RepairPurpose = "genesis-repair";

    private readonly ICompletionClient _completion;
    private readonly IModelResolutionService _models;

    public DramaGenesisClient(ICompletionClient completion, IModelResolutionService models)
    {
        _completion = completion;
        _models = models;
    }

    public async Task<DramaGenesisProposalResult> ProposeAsync(
        DramaGenesisProposalRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var resolved = await ResolveModelAsync(cancellationToken);
        var calls = new List<DramaLlmCallRecord>(2);

        var first = await CallAsync(
            request,
            resolved,
            GenesisPromptTemplate.BuildUserPrompt(request),
            GenesisPurpose,
            1,
            cancellationToken);
        calls.Add(first.Call);

        var proposal = GenesisProposalParser.Parse(first.Content, out var parseError);
        var violations = new List<string>();
        if (parseError is not null)
        {
            violations.Add(parseError);
        }
        else
        {
            violations.AddRange(GenesisProposalValidator.Validate(request.Context, proposal));
        }

        if (violations.Count == 0)
        {
            return new DramaGenesisProposalResult(proposal!, calls, 1, []);
        }

        var repaired = await CallAsync(
            request,
            resolved,
            GenesisPromptTemplate.BuildRepairPrompt(request, first.Content, violations),
            RepairPurpose,
            2,
            cancellationToken);
        calls.Add(repaired.Call);

        var repairedProposal = GenesisProposalParser.Parse(repaired.Content, out var repairedError);
        var remaining = new List<string>();
        if (repairedError is not null)
        {
            remaining.Add(repairedError);
        }
        else
        {
            remaining.AddRange(GenesisProposalValidator.Validate(request.Context, repairedProposal));
        }

        if (remaining.Count > 0)
        {
            throw new DramaConfigurationException(
                "GEN-009",
                "The DramaGenesis proposal is still outside the allowed sets after one repair: "
                + string.Join(" | ", remaining));
        }

        return new DramaGenesisProposalResult(repairedProposal!, calls, 2, violations);
    }

    private async Task<ResolvedModel> ResolveModelAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await _models.ResolveAsync(AppFunction.DramaGenesis, cancellationToken: cancellationToken);
        }
        catch (ModelResolutionException ex)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                $"The Model Manager row for '{AppFunction.DramaGenesis}' is missing or unusable: {ex.Message}");
        }
    }

    private async Task<(string Content, DramaLlmCallRecord Call)> CallAsync(
        DramaGenesisProposalRequest request,
        ResolvedModel resolved,
        string userMessage,
        string purpose,
        int attempt,
        CancellationToken cancellationToken)
    {
        var requestJson = JsonSerializer.Serialize(new
        {
            system = GenesisPromptTemplate.SystemPrompt,
            user = userMessage,
            temperature = resolved.Temperature,
            topP = resolved.TopP,
            maxTokens = resolved.MaxTokens,
            thinking = resolved.ThinkingMode.ToString(),
        }, DramaJson.Options);

        var stopwatch = Stopwatch.StartNew();
        var content = await _completion.GenerateAsync(
            GenesisPromptTemplate.SystemPrompt,
            userMessage,
            resolved,
            cancellationToken);
        stopwatch.Stop();

        var parsed = GenesisProposalParser.Parse(content, out _);
        var parsedJson = parsed is null ? null : JsonSerializer.Serialize(parsed, DramaJson.Options);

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
            parsedJson,
            (int)stopwatch.ElapsedMilliseconds,
            DateTime.UtcNow,
            null);

        return (content, record);
    }
}
