using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.ModelManager;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Web.Application.RolePlay.Drama.Prompts;

namespace DreamGenClone.Tests.RolePlay.Drama.Llm;

/// <summary>
/// A completion client that replays recorded responses in order and records the prompts it received. The fixtures are
/// recorded-model answers in the shape the V1 fixtures use (<c>tools/drama-v1/fixtures</c>) and that the role prompt
/// templates require; no S2 live recording exists yet, so the fixture provenance is the template contract itself.
/// </summary>
internal sealed class ScriptedCompletionClient : ICompletionClient
{
    /// <summary>
    /// The answer the double gives the ONE shared scene render (ARCHITECTURE-V2 12.1a). The scene render runs before a
    /// step's position renders and is not one of the calls the scripts below answer, so it is served here without
    /// consuming a scripted response.
    /// </summary>
    internal const string SceneRender = "<public>The room holds its breath while the moment finds its shape.</public>";

    private readonly Queue<string> _responses;
    private readonly bool _repeatLast;
    private readonly string? _last;

    internal ScriptedCompletionClient(params string[] responses)
        : this(repeatLast: false, responses)
    {
    }

    /// <summary>A repeatable script: once the list runs out, the last response is served again.</summary>
    internal ScriptedCompletionClient(bool repeatLast, params string[] responses)
    {
        _responses = new Queue<string>(responses);
        _repeatLast = repeatLast;
        _last = responses.Length == 0 ? null : responses[^1];
    }

    /// <summary>
    /// A repeatable script whose prologue renders answer differently: when the prompt says this step IS the prologue,
    /// the prologue answer is served. A prologue establishes a whole scene, so a fixture's ordinary short beat text
    /// cannot satisfy its word target and its establishing clauses. It is a factory, not an overload: a
    /// <c>(bool, string)</c> overload would capture every existing <c>ScriptedCompletionClient(true, "answer")</c> call.
    /// </summary>
    internal static ScriptedCompletionClient WithPrologue(string prologue, bool repeatLast, params string[] responses)
    {
        var client = new ScriptedCompletionClient(repeatLast, responses);
        client.Prologue = prologue;
        return client;
    }

    /// <summary>
    /// A prologue script keyed by character display name, so each position render can answer with its own channels. The
    /// prologue position prompt names its character ("Character: Becky"), which is what selects the answer; the fallback
    /// covers a prologue prompt that names none.
    /// </summary>
    internal static ScriptedCompletionClient WithProloguePerCharacter(
        string fallbackPrologue,
        IReadOnlyDictionary<string, string> byCharacter,
        bool repeatLast,
        params string[] responses)
    {
        var client = new ScriptedCompletionClient(repeatLast, responses);
        client.Prologue = fallbackPrologue;
        client.PrologueByCharacter = byCharacter;
        return client;
    }

    internal string? Prologue { get; private set; }

    internal IReadOnlyDictionary<string, string>? PrologueByCharacter { get; private set; }

    /// <summary>An override for the shared scene render, so a test can script a long scene that carries the beat.</summary>
    internal string? SceneText { get; private set; }

    /// <summary>
    /// A per-pass scene script: each shared scene render consumes the next answer, so a repair re-render can be given a
    /// different (compliant) scene than the first pass. Falls back to <see cref="SceneText"/> / <see cref="SceneRender"/>
    /// once the script runs out.
    /// </summary>
    private readonly Queue<string> _scenes = new();

    /// <summary>Replaces the canned shared scene answer for this client (see <see cref="SceneRender"/>).</summary>
    internal void UseScene(string sceneText)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sceneText);
        SceneText = sceneText;
    }

    /// <summary>Scripts one shared scene answer per pass, in render order (a contradiction-repair test needs two).</summary>
    internal void UseScenes(params string[] scenes)
    {
        ArgumentNullException.ThrowIfNull(scenes);
        foreach (var scene in scenes)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(scene);
            _scenes.Enqueue(scene);
        }
    }

    internal int Calls { get; private set; }

    internal List<(string System, string User)> Requests { get; } = [];

    public Task<string> GenerateAsync(
        string systemMessage,
        string userMessage,
        ResolvedModel resolved,
        CancellationToken cancellationToken = default)
    {
        Calls++;
        Requests.Add((systemMessage, userMessage));

        if (systemMessage.StartsWith(DramaScenePromptBuilder.SceneTemplate, StringComparison.Ordinal))
        {
            if (_scenes.Count > 0)
            {
                return Task.FromResult(_scenes.Dequeue());
            }

            return Task.FromResult(SceneText ?? SceneRender);
        }

        if (PrologueByCharacter is not null
            && systemMessage.Contains("This is the prologue.", StringComparison.Ordinal))
        {
            foreach (var pair in PrologueByCharacter)
            {
                if (systemMessage.Contains("Character: " + pair.Key, StringComparison.Ordinal))
                {
                    return Task.FromResult(pair.Value);
                }
            }
        }

        if (Prologue is not null && systemMessage.Contains("This is the prologue.", StringComparison.Ordinal))
        {
            return Task.FromResult(Prologue);
        }

        if (_responses.Count == 0)
        {
            if (!_repeatLast || _last is null)
                {
                    throw new InvalidOperationException("The fixture script has no response left.");
                }

                return Task.FromResult(_last);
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

/// <summary>
/// A completion client that answers the first role call by throwing, so a test can prove an infrastructure fault is not
/// folded into the extraction's silence path (ARCHITECTURE-V2 section 14, amended 2026-11-10: only an unreadable ANSWER
/// is silenced; a broken call must still fail loudly).
/// </summary>
internal sealed class FaultingCompletionClient : ICompletionClient
{
    private readonly Exception _fault;

    internal FaultingCompletionClient(Exception fault) => _fault = fault;

    public Task<string> GenerateAsync(
        string systemMessage,
        string userMessage,
        ResolvedModel resolved,
        CancellationToken cancellationToken = default)
        => Task.FromException<string>(_fault);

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

/// <summary>
/// A test extraction answer that confirms every planned check the extraction request carries. Real extraction reads the
/// scene and confirms the branch the prose delivered; real-pack measurement tests do not script a model, so this double
/// stands in for that read. It is deliberately test-only: the product extraction still decides from the rendered prose.
/// <para>
/// A prologue step carries <c>prologueAspects</c> and has no checks, so <paramref name="prologueResponse"/> is returned
/// there (an aspect-coverage answer); every ordinary step gets one confirmed fact per planned check, with a fact type of
/// the check's own class and its required arguments filled from the check's subject.
/// </para>
/// </summary>
internal sealed class CheckConfirmingExtractionClient : ICompletionClient
{
    private readonly string _prologueResponse;
    private readonly Func<int, IReadOnlyList<string>>? _extraFacts;
    private readonly Func<int, string?>? _prologueByStep;
    private readonly Func<int, string?>? _extractionByStep;

    internal CheckConfirmingExtractionClient(
        string prologueResponse,
        Func<int, IReadOnlyList<string>>? extraFacts = null,
        Func<int, string?>? prologueByStep = null,
        Func<int, string?>? extractionByStep = null)
    {
        _prologueResponse = prologueResponse;
        _extraFacts = extraFacts;
        _prologueByStep = prologueByStep;
        _extractionByStep = extractionByStep;
    }

    public Task<string> GenerateAsync(
        string systemMessage,
        string userMessage,
        ResolvedModel resolved,
        CancellationToken cancellationToken = default)
    {
        if (systemMessage.StartsWith("You judge one claim", StringComparison.Ordinal))
        {
            // A prose-originated claim the tests inject is one the prose really shows; the adjudicator confirms it so the
            // configured class policy, not the gate, decides its fate.
            return Task.FromResult("{\"establishes\":true,\"reason\":\"the scene shows it\"}");
        }

        if (!systemMessage.StartsWith("You extract load-bearing facts", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("CheckConfirmingExtractionClient only answers the extraction role.");
        }

        return Task.FromResult(Confirm(userMessage));
    }

    private string Confirm(string userMessage)
    {
        var json = JsonObjectIn(userMessage);
        if (json is null)
        {
            return "{\"facts\":[]}";
        }

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        var step = root.TryGetProperty("stepIndex", out var stepIndex) && stepIndex.TryGetInt32(out var number)
            ? number
            : 0;

        // A test that needs an exact answer for one step (the prologue that reports a bare "left", for instance) can
        // override the whole response; null falls through to the confirmation/aspect logic below.
        if (_extractionByStep?.Invoke(step) is { } overridden)
        {
            return overridden;
        }

        if (root.TryGetProperty("prologueAspects", out var aspects)
            && aspects.ValueKind == JsonValueKind.Array
            && aspects.GetArrayLength() > 0)
        {
            return _prologueByStep?.Invoke(step) ?? _prologueResponse;
        }

        var positions = root.GetProperty("positions").EnumerateArray()
            .Select(position => position.GetProperty("agentId").GetString()!)
            .ToList();
        var firstLocationId = root.TryGetProperty("locations", out var locations)
            && locations.ValueKind == JsonValueKind.Array
            && locations.GetArrayLength() > 0
                ? locations[0].GetProperty("id").GetString()!
                : "beat";
        var factTypes = root.GetProperty("factTypes").EnumerateArray().ToList();
        var checks = root.GetProperty("checks").EnumerateArray().ToList();
        var facts = new List<string>(checks.Count);

        foreach (var check in checks)
        {
            var checkId = check.GetProperty("checkId").GetString()!;
            var subject = check.GetProperty("subjectAgentId").GetString()!;
            if (!positions.Contains(subject, StringComparer.Ordinal) && positions.Count > 0)
            {
                subject = positions[0];
            }

            var outcomeClass = check.GetProperty("class").GetString()!;
            var factType = default(JsonElement);
            foreach (var candidate in factTypes)
            {
                if (string.Equals(candidate.GetProperty("outcomeClass").GetString(), outcomeClass, StringComparison.Ordinal)
                    && Fillable(candidate, subject))
                {
                    factType = candidate;
                    break;
                }
            }

            if (factType.ValueKind != JsonValueKind.Object)
            {
                foreach (var candidate in factTypes)
                {
                    if (Fillable(candidate, subject))
                    {
                        factType = candidate;
                        break;
                    }
                }
            }

            if (factType.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            var args = new SortedDictionary<string, object>(StringComparer.Ordinal);
            foreach (var arg in factType.GetProperty("args").EnumerateArray())
            {
                if (!arg.GetProperty("required").GetBoolean())
                {
                    continue;
                }

                args[arg.GetProperty("name").GetString()!] = arg.GetProperty("type").GetString() switch
                {
                    "Agent" => subject,
                    "Number" => 0m,
                    "Location" => firstLocationId,
                    _ => "beat",
                };
            }

            facts.Add(JsonSerializer.Serialize(new
            {
                agentId = subject,
                factTypeId = factType.GetProperty("factTypeId").GetString(),
                plannedCheckId = checkId,
                args,
                channel = "Private",
                confidence = 0.9m,
                evidenceSpan = "the scene shows it",
            }, DramaJson.Options));
        }

        if (_extraFacts is not null && step > 0)
        {
            facts.AddRange(_extraFacts(step));
        }

        return "{\"facts\":[" + string.Join(",", facts) + "]}";
    }

    /// <summary>The first balanced JSON object in the message, ignoring braces inside quoted strings.</summary>
    private static string? JsonObjectIn(string text)
    {
        var start = text.IndexOf('{');
        if (start < 0)
        {
            return null;
        }

        var depth = 0;
        var inString = false;
        var escaped = false;
        for (var index = start; index < text.Length; index++)
        {
            var character = text[index];
            if (inString)
            {
                if (escaped)
                {
                    escaped = false;
                }
                else if (character == '\\')
                {
                    escaped = true;
                }
                else if (character == '"')
                {
                    inString = false;
                }

                continue;
            }

            switch (character)
            {
                case '"':
                    inString = true;
                    break;
                case '{':
                    depth++;
                    break;
                case '}':
                    depth--;
                    if (depth == 0)
                    {
                        return text[start..(index + 1)];
                    }

                    break;
            }
        }

        return null;
    }

    private static bool Fillable(JsonElement factType, string subject)
        => factType.TryGetProperty("args", out var args)
            && args.EnumerateArray().All(arg =>
                arg.GetProperty("type").GetString() is "Agent" or "Number" or "Location" or "Proposition"
                    or "Tag" or "Text");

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

/// <summary>
/// Resolves one expected <see cref="AppFunction"/> to a fixed model, or throws <see cref="ModelResolutionException"/> to
/// exercise the missing-Model-Manager-row path (<c>DRAMA-CFG-003</c>).
/// </summary>
internal sealed class FixedModelResolver : IModelResolutionService
{
    private readonly AppFunction _expected;
    private readonly bool _throwMissingRow;

    internal FixedModelResolver(AppFunction expected, bool throwMissingRow = false)
    {
        _expected = expected;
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

        if (function != _expected)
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
