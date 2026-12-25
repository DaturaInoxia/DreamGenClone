using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.ModelManager;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Web.Application.RolePlay.Drama.Prompts;

namespace DreamGenClone.Tests.RolePlay.Drama.Llm;

/// <summary>
/// A CONTRACT-AWARE SCRIPTED ANSWER (2026-11-28). The double used to return one fixed string regardless of what the prompt
/// asked for, so any beat whose contract wanted more words or a hidden action could never pass a sweep: three times a
/// measurement failed on the FIXTURE rather than the engine (`publicfacade.*` in rounds 1 and 6, `display.pretends` in
/// round 16), each time as `wordBandMissed: 250 words is below the tolerated band 510-1472` plus `covertActionMissing`.
/// <para>
/// These helpers make the scripted answer obey the contract it is answering, and only where it would otherwise be rejected:
/// the scene is padded up to the printed band's floor, and the planned covert action ids are emitted when the prompt names
/// them. A scripted answer that already satisfies its prompt is returned untouched, so no existing fixture changes shape.
/// </para>
/// </summary>
internal static class ContractAware
{
    /// <summary>Neutral filler, used only to reach a band the scripted text is under. It names nobody and forbids nothing.</summary>
    private static readonly string[] Filler =
    [
        "The room takes its time and nobody hurries it.",
        "Outside, the party goes on without them for another minute.",
        "Nothing is said for a while, and then something is.",
        "The light does not change, and the moment does not either.",
        "Someone shifts their weight and the floor answers quietly.",
        "It goes on a little longer than either of them expected.",
    ];

    /// <summary>Pads a scene to the floor of the band its prompt prints (<c>Words: min-max</c>).</summary>
    internal static string PadToBand(string text, string prompt)
    {
        var (min, max) = Band(prompt, "Words: ");
        return min <= 0 ? text : PadPublic(text, min, max);
    }

    /// <summary>Pads a position's <c>&lt;private&gt;</c> segment to the private target its prompt prints.</summary>
    internal static string PadPrivate(string text, string prompt)
    {
        var (min, max) = Band(prompt, "Private words: ");
        if (min <= 0)
        {
            return text;
        }

        var open = text.IndexOf("<private>", StringComparison.Ordinal);
        var close = text.IndexOf("</private>", StringComparison.Ordinal);
        if (open < 0 || close < open)
        {
            return text;
        }

        var start = open + "<private>".Length;
        var body = text[start..close];
        if (Words(body) >= min)
        {
            return text;
        }

        var padded = new System.Text.StringBuilder(body);
        foreach (var line in Chorus(min, max, Words(body)))
        {
            padded.Append(' ').Append(line);
        }

        return text[..start] + padded + text[close..];
    }

    /// <summary>
    /// Emits one <c>&lt;covert id="…"&gt;</c> segment per PLANNED covert action id the prompt lists, when the scripted text
    /// carries none. A prompt that says "NO hidden action" lists no id, so nothing is added — which is what keeps a covert
    /// segment from becoming an `unknownCovertAction`.
    /// </summary>
    internal static string EmitPlannedCovert(string text, string prompt)
    {
        const string marker = "Allowed covert action ids: ";
        var at = prompt.IndexOf(marker, StringComparison.Ordinal);
        if (at < 0 || text.Contains("<covert", StringComparison.Ordinal))
        {
            return text;
        }

        var lineEnd = prompt.IndexOf('\n', at);
        var ids = prompt[(at + marker.Length)..(lineEnd < 0 ? prompt.Length : lineEnd)];
        var segments = new System.Text.StringBuilder();
        foreach (var raw in ids.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var id = raw.Trim(' ', '.', '\r');
            if (id.Length == 0)
            {
                continue;
            }

            segments.Append("<covert id=\"").Append(id).Append("\">a hidden thing they do not name</covert>");
        }

        return segments.Length == 0 ? text : text + segments;
    }

    private static string PadPublic(string text, int min, int max)
    {
        var open = text.IndexOf("<public>", StringComparison.Ordinal);
        var close = text.IndexOf("</public>", StringComparison.Ordinal);
        if (open < 0 || close < open)
        {
            return text;
        }

        var start = open + "<public>".Length;
        var body = text[start..close];
        if (Words(body) >= min)
        {
            return text;
        }

        var padded = new System.Text.StringBuilder(body);
        foreach (var line in Chorus(min, max, Words(body)))
        {
            padded.Append(' ').Append(line);
        }

        return text[..start] + padded + text[close..];
    }

    private static IEnumerable<string> Chorus(int min, int max, int current)
    {
        var index = 0;
        var words = current;
        while (words < min && index < 400)
        {
            var line = Filler[index % Filler.Length];
            var lineWords = Words(line);
            if (max > 0 && words + lineWords > max)
            {
                yield break;
            }

            words += lineWords;
            index++;
            yield return line;
        }
    }

    private static (int Min, int Max) Band(string prompt, string label)
    {
        var at = prompt.IndexOf(label, StringComparison.Ordinal);
        if (at < 0)
        {
            return (0, 0);
        }

        var start = at + label.Length;
        var end = prompt.IndexOf('\n', start);
        // The prompt prints "<label> min-max - explanation", so the numbers are the FIRST two digit runs; parsing the
        // rest of the line as the maximum would silently read 0 on every real prompt.
        var spec = prompt[start..(end < 0 ? prompt.Length : end)];
        var numbers = new List<int>(2);
        var scan = 0;
        while (scan < spec.Length && numbers.Count < 2)
        {
            if (!char.IsDigit(spec[scan]))
            {
                scan++;
                continue;
            }

            var from = scan;
            while (scan < spec.Length && char.IsDigit(spec[scan]))
            {
                scan++;
            }

            if (int.TryParse(spec[from..scan], out var value))
            {
                numbers.Add(value);
            }
        }

        return numbers.Count == 2 ? (numbers[0], numbers[1]) : (0, 0);
    }

    private static int Words(string text)
        => text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
}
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
    private readonly Dictionary<string, string> _lastByPurpose = new(StringComparer.Ordinal);

    /// <summary>
    /// THE EXTRACTION DOUBLE ANSWERS AGAIN (D-034/D-045, 2026-11-28, operator-approved). A beat runs the prose gate twice -
    /// once for the scene inside the repair loop, once for scene + close after the close renders - so every fixture would
    /// otherwise need one more scripted extraction answer per beat: nine construction sites and forty hand-counted queues
    /// that say nothing about behaviour. When the script has no response left for an EXTRACTION call, the last extraction
    /// answer is repeated, which in these fixtures reads as "the close adds no fact the scene did not already state".
    /// <para>
    /// This is the fixture only. The COST of the second pass is measured where it belongs - on a real night, in the call
    /// count - and is exactly what the operator accepted.
    /// </para>
    /// </summary>
    internal bool RepeatLastExtractionAnswer { get; set; }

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

    /// <summary>
    /// The extraction prompt's own opening line, the double's only way to tell an extraction call from a render, a verifier or
    /// a close: <see cref="ResolvedModel"/> carries no function, so the fixtures distinguish by what was asked.
    /// </summary>
    private static string? ExtractionPurposeOf(string systemMessage)
    {
        if (systemMessage.Contains("You extract load-bearing facts from one rendered step", StringComparison.Ordinal))
        {
            return "extraction";
        }

        // The adjudication prompt is the extraction model's SECOND call for the same beat (a prose-originated claim it
        // reports), and a fixture's script answers it too. It is a different answer, so it gets its own slot: repeating the
        // adjudication answer for an extraction call would hand the parser the wrong JSON.
        return systemMessage.Contains("You judge one claim about a passage of role-play prose", StringComparison.Ordinal)
            ? "adjudication"
            : null;
    }

    internal int Calls { get; private set; }

    internal List<(string System, string User)> Requests { get; } = [];

    internal List<IReadOnlyList<string>> StopSequences { get; } = [];

    public Task<string> GenerateAsync(
        string systemMessage,
        string userMessage,
        ResolvedModel resolved,
        IReadOnlyList<string> stopSequences,
        CancellationToken cancellationToken = default)
    {
        StopSequences.Add(stopSequences);
        return GenerateAsync(systemMessage, userMessage, resolved, cancellationToken);
    }

    public Task<string> GenerateAsync(
        string systemMessage,
        string userMessage,
        ResolvedModel resolved,
        CancellationToken cancellationToken = default)
    {
        Calls++;
        Requests.Add((systemMessage, userMessage));

        // The scene system is the SceneTemplate with {{OPENING_RULE}} substituted (the continuation vs the
        // establishing rule), so it does not START with the template constant. Match the template's own stable body
        // sentence instead: a position, verifier, close or extraction prompt does not carry it.
        if (systemMessage.Contains("You write one moment of a live drama as a single scene", StringComparison.Ordinal))
        {
            var scene = _scenes.Count > 0 ? _scenes.Dequeue() : SceneText ?? SceneRender;
            return Task.FromResult(ContractAware.PadToBand(scene, userMessage));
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

        if (_responses.Count == 0
            && RepeatLastExtractionAnswer
            && ExtractionPurposeOf(systemMessage) is { } purpose
            && _lastByPurpose.TryGetValue(purpose, out var lastExtraction))
        {
            return Task.FromResult(lastExtraction);
        }

        if (_responses.Count == 0)
        {
            if (!_repeatLast || _last is null)
                {
                    throw new InvalidOperationException("The fixture script has no response left.");
                }

                // A repeatable script is the same answer, and it still has to obey the contract it is answering: a
                // 40-beat sweep serves `_last` for every beat after the script runs out, which is exactly where the
                // band and the covert segment matter (2026-11-28).
                if (ExtractionPurposeOf(systemMessage) is { } lastPurpose)
                {
                    _lastByPurpose[lastPurpose] = _last;
                }

                return Task.FromResult(
                    ContractAware.EmitPlannedCovert(ContractAware.PadPrivate(_last, userMessage), userMessage));
        }

        var scripted = _responses.Dequeue();
        if (ExtractionPurposeOf(systemMessage) is { } scriptedPurpose)
        {
            _lastByPurpose[scriptedPurpose] = scripted;
        }

        return Task.FromResult(ContractAware.EmitPlannedCovert(ContractAware.PadPrivate(scripted, userMessage), userMessage));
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
