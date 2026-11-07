using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.ModelManager;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Infrastructure.RolePlay.Drama.Llm;

namespace DreamGenClone.Tests.RolePlay.Drama.Genesis;

/// <summary>T-S2-27: recorded-fixture contract tests for the DramaGenesis client (valid, one repair, then GEN-009).</summary>
public sealed class DramaGenesisClientTests
{
    private const string ValidProposal = """
        {
          "origins": [
            { "a": "becky", "b": "dean", "originTypeId": "origin.husband-best-friend", "rationale": "They know each other from the party." }
          ],
          "backstory": [],
          "couples": [],
          "arrangement": { "id": "none", "rationale": "No arrangement." },
          "climate": "A quiet evening at the party."
        }
        """;

    private const string OutOfSetProposal = """
        {
          "origins": [
            { "a": "becky", "b": "dean", "originTypeId": "origin.not-in-catalog", "rationale": "Invented." }
          ],
          "backstory": [],
          "couples": [],
          "arrangement": { "id": "none", "rationale": "No arrangement." },
          "climate": "A quiet evening at the party."
        }
        """;

    [Fact]
    public async Task Propose_ValidFixture_ReturnsOneCall()
    {
        var request = BuildRequest();
        var completion = new ScriptedCompletionClient(ValidProposal);
        var client = new DramaGenesisClient(completion, new FixedModelResolver());

        var result = await client.ProposeAsync(request);

        Assert.Equal(1, result.Attempts);
        Assert.Empty(result.RepairedViolations);
        var call = Assert.Single(result.Calls);
        Assert.Equal("genesis", call.Purpose);
        Assert.Equal("DramaGenesis", call.Role);
        Assert.Equal(request.SessionId, call.SessionId);
        Assert.Equal(request.StepId, call.StepId);
        Assert.Equal(1, call.Attempt);
        Assert.Single(result.Proposal.Origins!);
        Assert.Equal("A quiet evening at the party.", result.Proposal.Climate);
    }

    [Fact]
    public async Task Propose_OutOfSetThenValid_DoesExactlyOneRepair()
    {
        var request = BuildRequest();
        var completion = new ScriptedCompletionClient(OutOfSetProposal, ValidProposal);
        var client = new DramaGenesisClient(completion, new FixedModelResolver());

        var result = await client.ProposeAsync(request);

        Assert.Equal(2, result.Attempts);
        Assert.Equal(2, completion.Calls);
        Assert.Equal(2, result.Calls.Count);
        Assert.Equal("genesis", result.Calls[0].Purpose);
        Assert.Equal("genesis-repair", result.Calls[1].Purpose);
        Assert.Contains(result.RepairedViolations, v => v.Contains("origin.not-in-catalog", StringComparison.Ordinal));
        Assert.Single(result.Proposal.Origins!);
        Assert.Equal("origin.husband-best-friend", result.Proposal.Origins![0].OriginTypeId);
    }

    [Fact]
    public async Task Propose_InvalidAfterOneRepair_ThrowsGen009()
    {
        var request = BuildRequest();
        var completion = new ScriptedCompletionClient(OutOfSetProposal, OutOfSetProposal);
        var client = new DramaGenesisClient(completion, new FixedModelResolver());

        var ex = await Assert.ThrowsAsync<DramaConfigurationException>(() => client.ProposeAsync(request));

        Assert.Equal("GEN-009", ex.Code);
        Assert.Equal(2, completion.Calls);
    }

    [Fact]
    public async Task Propose_MissingModelRow_ThrowsDramaCfg003()
    {
        var request = BuildRequest();
        var completion = new ScriptedCompletionClient(ValidProposal);
        var client = new DramaGenesisClient(completion, new FixedModelResolver(throwMissingRow: true));

        var ex = await Assert.ThrowsAsync<DramaConfigurationException>(() => client.ProposeAsync(request));

        Assert.Equal("DRAMA-CFG-003", ex.Code);
        Assert.Equal(0, completion.Calls);
    }

    private static DramaGenesisProposalRequest BuildRequest()
    {
        var input = GenesisTestData.Input(openPair: true);
        var draft = GenesisDraftBuilder.Build(input);
        return new DramaGenesisProposalRequest(
            input.SessionId,
            "genesis:" + input.SessionId,
            input.ScenarioId,
            input.SeedValue,
            draft.Seed,
            GenesisProposalContext.Create(input));
    }

    private sealed class ScriptedCompletionClient : ICompletionClient
    {
        private readonly Queue<string> _responses;

        public ScriptedCompletionClient(params string[] responses)
        {
            _responses = new Queue<string>(responses);
        }

        public int Calls { get; private set; }

        public Task<string> GenerateAsync(string systemMessage, string userMessage, ResolvedModel resolved, CancellationToken cancellationToken = default)
        {
            Calls++;
            if (_responses.Count == 0)
            {
                throw new InvalidOperationException("The fixture script has no response left.");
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

    private sealed class FixedModelResolver : IModelResolutionService
    {
        private readonly bool _throwMissingRow;

        public FixedModelResolver(bool throwMissingRow = false)
        {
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

            if (function != AppFunction.DramaGenesis)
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
}
