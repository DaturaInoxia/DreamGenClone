using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.ModelManager;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay;

namespace DreamGenClone.SessionHarness.Drama;

/// <summary>Which Drama role a scripted answer belongs to.</summary>
internal enum DramaScriptRole
{
    Genesis,
    Render,
    Verifier,
    Close,
    Extraction,
}

/// <summary>
/// B-170 T-S2-62: the deterministic completion client of the offline <c>drama --scripted</c> path. It replaces the model
/// for one Drama role and answers from a fixed script, so an auto-play run is reproducible and never touches the
/// network. The genesis answer is derived from the open pairs and allowed origin ids in the prompt (the schema is fixed
/// by <c>GenesisPromptTemplate</c>), so it also works on a session that still needs genesis.
/// <para>
/// The render answer uses the seeded fixture's <c>public</c> channel tag. It is deliberately short and neutral: contract
/// deviations are accepted by the fixture VerifierPolicy instead of failing a step that never called a real model.
/// </para>
/// </summary>
internal sealed class DramaScriptedCompletionClient : ICompletionClient
{
    private const string RenderAnswer =
        "<public>The room settles into a careful quiet while the moment holds between them.</public>";

    /// <summary>
    /// The prologue's scene is checked against the scenario's establishing clauses, so the scripted answer must carry
    /// their terms rather than the short beat line. Style/Tempo remain deviations the verifier accepts.
    /// </summary>
    private const string PrologueRenderAnswer =
        "<public>The party has only just started in the house, and the people who are staying the night are already "
        + "settling into the room they were given. Becky and Dean and Ken are together in the place that will hold the "
        + "evening before anything happens between them. The world around it is the house and its garden, and the span is "
        + "an evening, a night, and a morning. The relationship between Becky and Ken is the kind that already knows the "
        + "shape of the other person without needing to look, and there is no exchange between them yet: nothing is said "
        + "that the other answers. This does not advance anything; it establishes what is already true and changes "
        + "nothing.</public>";

    private const string CloseAnswer =
        "The room holds its breath while the moment settles between them.";

    private const string VerifierAnswer = "{\"violations\":[]}";

    private const string ExtractionAnswer = "{\"facts\":[]}";

    private const string ClimateAnswer =
        "A quiet party with old friends and one unresolved history.";

    private readonly DramaScriptRole _role;

    internal DramaScriptedCompletionClient(DramaScriptRole role)
    {
        _role = role;
    }

    internal int Calls { get; private set; }

    private static bool IsPrologueScene(string systemMessage)
        => systemMessage.Contains("You write one moment of a live drama as a single scene", StringComparison.Ordinal)
            && systemMessage.Contains("This step IS the prologue", StringComparison.Ordinal);

    public Task<string> GenerateAsync(
        string systemMessage,
        string userMessage,
        ResolvedModel resolved,
        CancellationToken cancellationToken = default)
    {
        Calls++;
        var answer = _role switch
        {
            DramaScriptRole.Genesis => BuildGenesisAnswer(userMessage),
            DramaScriptRole.Render => IsPrologueScene(systemMessage) ? PrologueRenderAnswer : RenderAnswer,
            DramaScriptRole.Verifier => VerifierAnswer,
            DramaScriptRole.Close => CloseAnswer,
            DramaScriptRole.Extraction => ExtractionAnswer,
            _ => throw new InvalidOperationException($"Unknown scripted Drama role '{_role}'."),
        };

        return Task.FromResult(answer);
    }

    public Task<string> GenerateAsync(string prompt, ResolvedModel resolved, CancellationToken cancellationToken = default)
        => throw new NotSupportedException("The scripted Drama path only answers system/user completions.");

    public Task<string> StreamGenerateAsync(string prompt, ResolvedModel resolved, Func<string, Task> onChunk, CancellationToken cancellationToken = default)
        => throw new NotSupportedException("The scripted Drama path does not stream.");

    public Task<string> StreamGenerateAsync(string systemMessage, string userMessage, ResolvedModel resolved, Func<string, Task> onChunk, CancellationToken cancellationToken = default)
        => throw new NotSupportedException("The scripted Drama path does not stream.");

    public Task<bool> CheckHealthAsync(string providerBaseUrl, int timeoutSeconds, string? decryptedApiKey, CancellationToken cancellationToken = default)
        => throw new NotSupportedException("Health checks are not part of the scripted Drama path.");

    public Task<(bool Success, string Message)> CheckModelHealthAsync(string providerBaseUrl, string chatCompletionsPath, int timeoutSeconds, string? decryptedApiKey, string modelIdentifier, CancellationToken cancellationToken = default)
        => throw new NotSupportedException("Health checks are not part of the scripted Drama path.");

    public Task<(string Content, string? Reasoning)> GenerateWithReasoningAsync(string prompt, ResolvedModel resolved, CancellationToken cancellationToken = default)
        => throw new NotSupportedException("The scripted Drama path does not use reasoning completions.");

    public Task<(string Content, string? Reasoning)> GenerateWithReasoningAsync(string systemMessage, string userMessage, ResolvedModel resolved, CancellationToken cancellationToken = default)
        => throw new NotSupportedException("The scripted Drama path does not use reasoning completions.");

    public Task<(string Content, string? Reasoning)> StreamGenerateWithReasoningAsync(string prompt, ResolvedModel resolved, Func<string, Task> onChunk, CancellationToken cancellationToken = default)
        => throw new NotSupportedException("The scripted Drama path does not stream.");

    public Task<(string Content, string? Reasoning)> StreamGenerateWithReasoningAsync(string systemMessage, string userMessage, ResolvedModel resolved, Func<string, Task> onChunk, CancellationToken cancellationToken = default)
        => throw new NotSupportedException("The scripted Drama path does not stream.");

    /// <summary>
    /// Builds a valid <c>GenesisProposal</c> from the prompt's own open pairs and allowed origin ids. The response shape is
    /// fixed by <c>GenesisPromptTemplate.SystemPrompt</c>.
    /// </summary>
    private static string BuildGenesisAnswer(string userMessage)
    {
        var start = userMessage.IndexOf('{');
        var end = userMessage.LastIndexOf('}');
        if (start < 0 || end <= start)
        {
            throw new InvalidOperationException("The scripted genesis path could not find the draft JSON in the prompt.");
        }

        using var document = JsonDocument.Parse(userMessage[start..(end + 1)]);
        var root = document.RootElement;

        var allowedOrigins = new List<string>();
        if (root.TryGetProperty("allowedOrigins", out var allowed) && allowed.ValueKind == JsonValueKind.Array)
        {
            foreach (var origin in allowed.EnumerateArray())
            {
                var id = origin.GetString();
                if (!string.IsNullOrWhiteSpace(id))
                {
                    allowedOrigins.Add(id);
                }
            }
        }

        var origins = new List<object>();
        if (root.TryGetProperty("openPairs", out var pairs) && pairs.ValueKind == JsonValueKind.Array)
        {
            foreach (var pair in pairs.EnumerateArray())
            {
                if (allowedOrigins.Count == 0)
                {
                    throw new InvalidOperationException(
                        "The scripted genesis path has an open pair but the scenario declares no allowed origin type.");
                }

                origins.Add(new
                {
                    a = pair.GetProperty("a").GetString(),
                    b = pair.GetProperty("b").GetString(),
                    originTypeId = allowedOrigins[0],
                    rationale = "The scenario's permitted origin for this pair.",
                });
            }
        }

        return JsonSerializer.Serialize(new
        {
            origins,
            backstory = Array.Empty<object>(),
            couples = Array.Empty<object>(),
            climate = ClimateAnswer,
        });
    }
}

/// <summary>
/// Resolves every Drama <see cref="AppFunction"/> to one fixed offline model. Any other function fails fast: the
/// scripted path must never look like it configured a model it does not have.
/// </summary>
internal sealed class DramaScriptedModelResolver : IModelResolutionService
{
    public Task<ResolvedModel> ResolveAsync(
        AppFunction function,
        string? sessionModelId = null,
        double? sessionTemperature = null,
        double? sessionTopP = null,
        int? sessionMaxTokens = null,
        CancellationToken cancellationToken = default)
    {
        if (!function.ToString().StartsWith("Drama", StringComparison.Ordinal))
        {
            throw new ModelResolutionException($"The scripted Drama path has no model for function '{function}'.");
        }

        return Task.FromResult(new ResolvedModel(
            "http://localhost:1234",
            "/v1/chat/completions",
            30,
            null,
            "scripted-drama",
            0.4,
            0.9,
            2000,
            "ScriptedProvider",
            false));
    }

    public Task<ResolvedModel> ResolveImagePromptModelAsync(string? sessionOverrideId = null, CancellationToken cancellationToken = default)
        => throw new NotSupportedException("The scripted Drama path has no image model.");

    public Task<ResolvedImageModel> ResolveImageModelAsync(string? sessionOverrideId = null, CancellationToken cancellationToken = default)
        => throw new NotSupportedException("The scripted Drama path has no image model.");

    public Task<ResolvedIdentityImageModel> ResolveIdentityImageModelAsync(string? sessionOverrideId = null, CancellationToken cancellationToken = default)
        => throw new NotSupportedException("The scripted Drama path has no image model.");

    public Task<ResolvedImageModel> ResolveImageModelByIdAsync(string modelId, CancellationToken cancellationToken = default)
        => throw new NotSupportedException("The scripted Drama path has no image model.");

    public Task<ResolvedIdentityImageModel> ResolveIdentityImageModelByIdAsync(string modelId, CancellationToken cancellationToken = default)
        => throw new NotSupportedException("The scripted Drama path has no image model.");

    public Task<IReadOnlyList<SceneImageModelChoice>> ListSceneImageModelsAsync(bool identityCapableOnly, CancellationToken cancellationToken = default)
        => throw new NotSupportedException("The scripted Drama path has no image model.");
}
