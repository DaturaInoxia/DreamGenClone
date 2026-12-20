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
/// D-465: the production finish-move chooser. It uses the existing creative model row (<c>AppFunction.DramaRender</c>)
/// for one explicit, structured pre-writer choice; no new Model Manager row is introduced. The model receives the
/// permitted, heat-filtered menu and the scene context (the wife is the initiator; the first-time directive is in the
/// prompt), and returns one allowed key. An invalid/missing key is returned as an error with its call record; the
/// orchestrator journals the call and fails loudly. There is no tier-draw fallback here or in the beat.
/// </summary>
public sealed class DramaFinishMoveChooser : IFinishMoveChooser
{
    private const string Role = nameof(AppFunction.DramaRender);
    private const string Purpose = "finish-choice";

    private readonly ICompletionClient _completion;
    private readonly IModelResolutionService _models;

    public DramaFinishMoveChooser(ICompletionClient completion, IModelResolutionService models)
    {
        _completion = completion;
        _models = models;
    }

    public async Task<FinishMoveChoiceResult> ChooseAsync(
        FinishMoveChoiceRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Allowed.Count == 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-FINISH-002",
                "The finish-move chooser was given an empty allowed menu; the finish selection must not run without a "
                + "permitted landing.");
        }

        var system = BuildSystemMessage();
        var user = BuildUserMessage(request);
        var resolved = await ResolveModelAsync(cancellationToken);

        var requestJson = JsonSerializer.Serialize(new
        {
            system,
            user,
            temperature = resolved.Temperature,
            topP = resolved.TopP,
            maxTokens = resolved.MaxTokens,
            thinking = resolved.ThinkingMode.ToString(),
        }, DramaJson.Options);

        var stopwatch = Stopwatch.StartNew();
        var content = await _completion.GenerateAsync(system, user, resolved, cancellationToken);
        stopwatch.Stop();

        var (key, error, parsedJson) = Parse(content, request);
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
            parsedJson,
            (int)stopwatch.ElapsedMilliseconds,
            DateTime.UtcNow,
            null);

        return new FinishMoveChoiceResult(key, error, call);
    }

    private static string BuildSystemMessage()
        => "You are the finish-move chooser for a Drama RP beat. The wife is the scene's initiator; the wife initiates "
           + "everything. The allowed finish moves have already been filtered by the act progression, her limits and the "
           + "wife-heat gate. Choose exactly ONE key from the ALLOWED list. Do not invent a key, do not choose a move that "
           + "is absent, do not write prose, and do not explain. Return only a JSON object of the form "
           + "{\"move\":\"<exact allowed key>\"}. A handjob's ordinary hand or mouth finish is a natural choice; a facial or "
           + "pearl necklace is an intense landing and is only in the list when the act and her heat admitted it.";

    private static string BuildUserMessage(FinishMoveChoiceRequest request)
    {
        var lines = new List<string>
        {
            $"Step: {request.StepId}. Storylet: {request.StoryletId}.",
            $"Open act: {request.OpenActCode ?? "(none)"} (family: {request.OpenActFamily}); finish-in-act: {request.FinishInAct}.",
            $"Wife heat (her IntensityExecutor.Heat at the recorded scene): {request.WifeHeat:0.####} (0-1).",
            $"Wife state: arousal {request.WifeArousal:0.##}, thrill {request.WifeThrill:0.##}, self-regard {request.WifeSelfRegard:0.##}, assertiveness {request.WifeAssertiveness:0.##}.",
            $"His state: assertiveness {request.HisAssertiveness:0.##}, ejaculation intensity {request.HisEjaculationIntensity:0.##}; dominance override: {request.DominanceOverride}.",
            $"Her limits: {(request.HerLimits.Count == 0 ? "(none)" : string.Join(", ", request.HerLimits))}",
            $"First time with this man: {request.FirstTimeWithThisMan?.ToString() ?? "unknown"}; first time cheating: {request.FirstTimeCheating?.ToString() ?? "unknown"}.",
        };

        if (!string.IsNullOrWhiteSpace(request.FirstTimeNote))
        {
            lines.Add(request.FirstTimeNote!);
        }

        if (!string.IsNullOrWhiteSpace(request.SceneContext))
        {
            lines.Add(request.SceneContext);
        }

        lines.Add("ALLOWED finish moves (choose exactly one key):");
        foreach (var option in request.Allowed)
        {
            var flags = new List<string>();
            if (option.Intense)
            {
                flags.Add("intense");
            }

            if (option.Submission)
            {
                flags.Add("submission");
            }

            if (option.Facial is { Length: > 0 } face)
            {
                flags.Add("face:" + face);
            }

            var suffix = flags.Count == 0 ? "" : " [" + string.Join(", ", flags) + "]";
            lines.Add($"- {option.Key}: {option.Description}{suffix}");
        }

        lines.Add("Return only the JSON object.");
        return string.Join("\n", lines);
    }

    private static (string? Key, string? Error, string? ParsedJson) Parse(string content, FinishMoveChoiceRequest request)
    {
        var text = content.Trim();
        if (text.Length == 0)
        {
            return (null, "The finish-move chooser returned an empty answer.", JsonSerializer.Serialize(new { move = (string?)null, error = "empty" }, DramaJson.Options));
        }

        try
        {
            var first = text.IndexOf('{');
            var last = text.LastIndexOf('}');
            if (first < 0 || last <= first)
            {
                return (null, "The finish-move chooser did not return a JSON object.", JsonSerializer.Serialize(new { move = (string?)null, error = "not-json" }, DramaJson.Options));
            }

            using var document = JsonDocument.Parse(text[first..(last + 1)]);
            if (document.RootElement.ValueKind != JsonValueKind.Object
                || !document.RootElement.TryGetProperty("move", out var moveElement)
                || moveElement.ValueKind != JsonValueKind.String)
            {
                return (null, "The finish-move chooser did not return a string 'move' key.", JsonSerializer.Serialize(new { move = (string?)null, error = "no-move" }, DramaJson.Options));
            }

            var rawKey = moveElement.GetString();
            var option = request.Allowed.FirstOrDefault(candidate =>
                string.Equals(candidate.Key, rawKey, StringComparison.OrdinalIgnoreCase));
            if (option is null)
            {
                var error = $"The finish-move chooser returned '{rawKey}', which is not in the allowed menu: "
                    + string.Join(", ", request.Allowed.Select(candidate => candidate.Key)) + ".";
                return (null, error, JsonSerializer.Serialize(new { move = rawKey, error }, DramaJson.Options));
            }

            return (option.Key, null, JsonSerializer.Serialize(new { move = option.Key }, DramaJson.Options));
        }
        catch (JsonException error)
        {
            return (null, "The finish-move chooser's answer was not valid JSON: " + error.Message,
                JsonSerializer.Serialize(new { move = (string?)null, error = "invalid-json" }, DramaJson.Options));
        }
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
                $"The Model Manager row for '{AppFunction.DramaRender}' is missing or unusable for the finish-move chooser: "
                + ex.Message);
        }
    }
}
