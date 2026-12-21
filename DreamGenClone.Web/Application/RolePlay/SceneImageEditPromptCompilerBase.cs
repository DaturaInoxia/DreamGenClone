using System.Text;
using System.Text.Json;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Editing;
using DreamGenClone.Web.Application.RolePlay.ImageStep;

namespace DreamGenClone.Web.Application.RolePlay;

/// <summary>
/// Shared body of the versioned vision-to-edit-instruction compilers. The two concrete compilers differ ONLY in
/// the graph kind they serve and the <see cref="CompilerSystemPromptVersion"/> they stamp; the schema, the response
/// contract, the parsing and the terminal-state normalisation are one implementation so the 2511 and Qwen-Image-2.1
/// paths cannot drift apart by accident.
///
/// <para>
/// B135-008 N2: the single <c>QwenSceneImageEditPromptCompiler</c> served every editor graph. It was not 2.1-aware —
/// one instruction text for a <c>MergedCheckpoint</c> (2511) editor and a <c>QwenImage21Native</c> (2.1) editor that
/// have different capability envelopes. This base is the shared contract; each subclass owns its own instruction
/// text and version. The 2.1 content itself lands in N3.
/// </para>
/// </summary>
public abstract class SceneImageEditPromptCompilerBase : ISceneImageEditPromptCompiler
{
    public const string SchemaVersion = "scene-image-edit-compiler-v1";
    public const string ResponseSchemaName = "scene_image_edit_compilation";

    /// <summary>The per-compiler system-prompt version, persisted on an attempt so the attempt names which compiler ran.</summary>
    protected abstract string CompilerSystemPromptVersion { get; }

    /// <summary>
    /// Whether this compiler's instruction needs the preservation sentence appended from its structured
    /// <c>preserve</c> list.
    ///
    /// <para>
    /// False by default, because the 2511 instruction asks the model to state what it keeps in its own prose and
    /// appending a second sentence would say it twice. The Qwen-Image-2.1 instruction turned that job over to the data
    /// (v5, 2026-10-15) precisely because the model skipped it there; this flag is what keeps the two edit compilers
    /// honest about which of them the model's prose is trusted for.
    /// </para>
    /// </summary>
    protected virtual bool AppendsPreservationClause => false;

    /// <summary>
    /// The instruction text for this compiler's editor graph. The default is the 2511 (ordered-reference) text;
    /// the Qwen-Image-2.1 compiler overrides this in N3 with its own content.
    /// </summary>
    protected virtual string BuildSystemMessage() => QwenEditInstruction;

    private const string QwenEditInstruction = """
        You are a vision-grounded compiler for Qwen Image Edit. Inspect the supplied source image and compile the user's request into one concise edit instruction.

        Observe only visible facts needed to satisfy the request. Identify targets with visible locators such as clothing, position, laterality, or nearby objects. When multiple people are visible, give every person a distinct target key and location-qualified locator using image-relative placement (for example, "woman on image left" and "man on image right"), plus visible appearance or clothing. For every visible person, also record their head direction as headView using exactly one of: front, three_quarter_left, three_quarter_right, profile_left, profile_right. Do not invent names, relationships, hidden anatomy, unseen details, or story facts.

        The user's request is authoritative. If they ask to add, remove, or alter a specific visible thing — clothing, an accessory such as glasses, an object (including moving or repositioning it), pose (looking another way, standing, lowering the head, opening the mouth), framing or zoom, or facial expression — compile that change directly. Never reject a request merely because it changes a category named in the preservation list.

        A requested change describes the state the image should have after the edit, not a state you must already see. Confirm only that the target the request refers to is visible; never require the requested change itself to be present in the source. The source showing the old state is the reason to edit. For example, for "the man is looking down" with a visible man who is currently looking to the side, compile the edit and return ready — never return invalid because he is not yet looking down, and never describe the request as contradicting the image.

        Preserve only what the request did not ask to change: the location and surroundings, the subject's identity, and any unaffected people. When a request changes framing or moves an object, keep the surrounding location and identity intact while applying the change.

        Requests may name a subjective, emotional, or physiological state — happy, angry, surprised, in pain, aroused, ecstatic, mid orgasm, and similar. These are valid expression and pose edits. Never test whether such a state is visible in the source and never return invalid because it cannot be confirmed from the current image. Compile them into concrete visible cues in the compiled prompt, such as brow shape, eye openness, gaze direction, mouth shape, jaw tension, head angle, skin flush, sweat, and muscle tension.

        Return clarification_required only when the target is ambiguous (more than one visible candidate matches the request) or two different readings of the request would change different visible things. Return invalid only when the request is genuinely impossible or self-contradictory (for example, two mutually exclusive outcomes), when the target the request refers to is not visible in the source at all, or when the content is clearly harmful or illegal. The source not already showing the requested change is never a reason for clarification_required or invalid. This editor is used for private, consensual adult fictional scenes; do not refuse an edit merely because it is sexual or adult in nature when the target and change are visible and feasible. Never guess a ready edit.

        Ready instructions must be direct and feasible, describe only the requested change, and state the specific things to keep unchanged (usually the setting and identity). For a multi-person edit, repeat the location-qualified target in the compiled prompt so an image editor can distinguish the people without character names. Return only JSON matching the supplied schema. Do not use markdown fences or explanatory text.
        """;

    private static readonly HashSet<string> RootFields = new(StringComparer.Ordinal)
    {
        "schemaVersion", "status", "sourceSummary", "targets", "requestedChanges", "preserve",
        "clarificationQuestion", "invalidReason", "compiledPrompt"
    };

    public SceneImageEditCompilerMessages BuildMessages(SceneImageEditCompilerContext context)
    {
        if (string.IsNullOrWhiteSpace(context.RawIntent))
            throw new ArgumentException("A non-empty edit intent is required.", nameof(context));
        if (context.ClarificationHistory.Any(item => string.IsNullOrWhiteSpace(item)))
            throw new ArgumentException("Clarification history cannot contain empty entries.", nameof(context));

        var user = new StringBuilder();
        user.AppendLine("Raw edit intent:");
        user.AppendLine(context.RawIntent.Trim());
        if (context.ClarificationHistory.Count > 0)
        {
            user.AppendLine();
            user.AppendLine("Prior clarification answers:");
            foreach (var answer in context.ClarificationHistory)
                user.AppendLine($"- {answer.Trim()}");
        }

        if (context.Region is { } region)
        {
            user.AppendLine();
            user.AppendLine(RegionConfinementClause(region));
        }

        if (context.Outpaint is { } outpaint)
        {
            user.AppendLine();
            user.AppendLine(OutpaintClause(outpaint));
        }

        return new SceneImageEditCompilerMessages(
            SchemaVersion,
            CompilerSystemPromptVersion,
            BuildSystemMessage(),
            user.ToString().TrimEnd(),
            ResponseSchemaName,
            CreateResponseSchema());
    }

    /// <summary>
    /// The confinement clause a region run's compiled prompt carries (B135-008 N5): the rectangle in frame-relative
    /// percent, plus the instruction to change only inside it and hold everything outside at input fidelity. A
    /// non-region run carries none, so the instruction and the mask can never disagree.
    /// </summary>
    private static string RegionConfinementClause(MediaEditRegionOperation region) => region.ConfinementClause();

    /// <summary>
    /// The geometry clause an outpaint run's compiled prompt carries (CASE-24): the frame grows by the operator's
    /// percent toward one edge and only the newly revealed strip is generated. An outpaint changes no existing
    /// person or object, so the compiler is told to return ready with an EMPTY targets list.
    /// </summary>
    private static string OutpaintClause(MediaEditOutpaintOperation outpaint)
        => $"This edit extends the canvas outward (an outpaint): the frame grows {outpaint.Percent:0.#}% toward the "
            + $"{outpaint.Direction.ToString().ToLowerInvariant()}. Generate only the newly revealed strip and hold the "
            + "existing area at input fidelity. An outpaint changes no existing person or object, so return status "
            + "ready with an empty targets list, one requestedChanges entry naming the extension, and a preserve list "
            + "naming what must stay continuous (background, lighting, style).";

    public SceneImageEditCompilationResult Parse(
        string rawResponse, int imageWidth = 0, int imageHeight = 0, MediaEditRegionOperation? region = null)
    {
        if (string.IsNullOrWhiteSpace(rawResponse))
            throw new InvalidOperationException("Scene image edit compiler returned empty output.");

        try
        {
            using var document = JsonDocument.Parse(rawResponse);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                throw new InvalidOperationException("Scene image edit compiler response root must be an object.");

            var properties = root.EnumerateObject().ToList();
            if (properties.Count != RootFields.Count || properties.Any(property => !RootFields.Contains(property.Name)))
                throw new InvalidOperationException("Scene image edit compiler response has unknown, missing, or duplicate root fields.");

            var schemaVersion = RequiredString(root, "schemaVersion");
            if (!string.Equals(schemaVersion, SchemaVersion, StringComparison.Ordinal))
                throw new InvalidOperationException($"Scene image edit compiler response uses unsupported schema '{schemaVersion}'.");

            var status = RequiredString(root, "status") switch
            {
                "ready" => SceneImageEditCompilationResultStatus.Ready,
                "clarification_required" => SceneImageEditCompilationResultStatus.ClarificationRequired,
                "invalid" => SceneImageEditCompilationResultStatus.Invalid,
                _ => throw new InvalidOperationException("Scene image edit compiler response has an unknown status.")
            };

            var result = new SceneImageEditCompilationResult
            {
                SchemaVersion = schemaVersion,
                Status = status,
                SourceSummary = RequiredString(root, "sourceSummary"),
                Targets = ParseTargets(Required(root, "targets"), imageWidth, imageHeight),
                RequestedChanges = ParseStringArray(Required(root, "requestedChanges"), "requestedChanges"),
                Preserve = ParseStringArray(Required(root, "preserve"), "preserve"),
                ClarificationQuestion = OptionalString(root, "clarificationQuestion"),
                InvalidReason = OptionalString(root, "invalidReason"),
                CompiledPrompt = OptionalString(root, "compiledPrompt")
            };

            NormalizeTerminalState(result, region);
            return result;
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException("Scene image edit compiler returned malformed JSON.", ex);
        }
    }

    /// <summary>
    /// The response schema. Shared by both compilers in N2; the 2.1 compiler may widen it in N3 when its canvas/aspect
    /// contract lands.
    /// </summary>
    protected virtual JsonElement CreateResponseSchema()
    {
        using var document = JsonDocument.Parse("""
                        {
                            "type": "object",
                            "additionalProperties": false,
                            "required": ["schemaVersion", "status", "sourceSummary", "targets", "requestedChanges", "preserve", "clarificationQuestion", "invalidReason", "compiledPrompt"],
                            "properties": {
                                "schemaVersion": { "const": "scene-image-edit-compiler-v1" },
                                "status": { "enum": ["ready", "clarification_required", "invalid"] },
                                "sourceSummary": { "type": "string", "minLength": 1 },
                                "targets": {
                                    "type": "array",
                                    "items": {
                                        "type": "object",
                                        "additionalProperties": false,
                                        "required": ["key", "visibleLocator", "region"],
                                        "properties": {
                                            "key": { "type": "string", "minLength": 1 },
                                            "visibleLocator": { "type": "string", "minLength": 1 },
                                            "headView": { "enum": ["front", "three_quarter_left", "three_quarter_right", "profile_left", "profile_right"] },
                                            "region": {
                                                "anyOf": [
                                                    { "type": "null" },
                                                    {
                                                        "type": "object",
                                                        "additionalProperties": false,
                                                        "required": ["x", "y", "width", "height"],
                                                        "properties": {
                                                            "x": { "type": "number", "minimum": 0, "maximum": 1 },
                                                            "y": { "type": "number", "minimum": 0, "maximum": 1 },
                                                            "width": { "type": "number", "exclusiveMinimum": 0, "maximum": 1 },
                                                            "height": { "type": "number", "exclusiveMinimum": 0, "maximum": 1 }
                                                        }
                                                    }
                                                ]
                                            }
                                        }
                                    }
                                },
                                "requestedChanges": { "type": "array", "items": { "type": "string", "minLength": 1 } },
                                "preserve": { "type": "array", "items": { "type": "string", "minLength": 1 } },
                                "clarificationQuestion": { "type": ["string", "null"] },
                                "invalidReason": { "type": ["string", "null"] },
                                "compiledPrompt": { "type": ["string", "null"] }
                            }
                        }
            """);
        return document.RootElement.Clone();
    }

    /// <summary>
    /// Normalizes the terminal result so the declared status is authoritative, then validates that
    /// the status's essential field is present. Vision models frequently emit an empty string
    /// instead of null for unused terminal fields (for example <c>"compiledPrompt": ""</c>), or
    /// populate a second terminal field; those formatting slips are discarded deterministically
    /// rather than failing the whole compilation. Nothing is fabricated: if the essential field for
    /// the declared status is missing, the parse still fails.
    /// </summary>
    private void NormalizeTerminalState(SceneImageEditCompilationResult result, MediaEditRegionOperation? region)
    {
        switch (result.Status)
        {
            case SceneImageEditCompilationResultStatus.Ready:
                // A whole-frame edit or an outpaint has no discrete target, so an empty targets list is valid; what
                // makes the result executable is the named change, what to keep, and the compiled instruction.
                if (result.RequestedChanges.Count == 0 || result.Preserve.Count == 0
                    || string.IsNullOrWhiteSpace(result.CompiledPrompt))
                    throw new InvalidOperationException(
                        "A ready compiler result requires changes, preservation, and a compiled prompt; "
                        + "targets may be empty for a whole-frame or outpaint edit.");
                RequireProseInstruction(result.CompiledPrompt);

                // A REGION is the application's half of the instruction, like preservation: the rectangle is a fact
                // the operator drew, not something the vision model is trusted to restate. Appended here, where the
                // compiled prompt becomes the revision, so it ALWAYS appears in "the prompt after compiled" - the
                // operator reads the same geometry the mask will enforce, and a region run can never be mistaken for
                // a whole-frame one. (N5 put the clause only in the compiler's input, which is why it appeared
                // sometimes and not others, depending on the model's prose.)
                if (region is not null
                    && !result.CompiledPrompt!.Contains(region.ConfinementClause(), StringComparison.Ordinal))
                {
                    result.CompiledPrompt = $"{result.CompiledPrompt!.TrimEnd()} {region.ConfinementClause()}";
                }

                // The preservation sentence is the APPLICATION's half of the instruction, not the model's: it is built
                // from `preserve` — which this same check already requires to be non-empty — so what is held at input
                // fidelity cannot depend on the model remembering to say it. Appended here, where the compiled prompt
                // becomes the instruction, so the stored revision carries it and the operator reads the same text the
                // editor will. Opt-in per compiler: the 2511 instruction states preservation in its own prose, and
                // adding a second sentence there would say it twice.
                if (AppendsPreservationClause)
                {
                    result.CompiledPrompt = EditInstructionPreservation.AppendPreservation(
                        result.CompiledPrompt!, result.Preserve);
                }

                result.ClarificationQuestion = null;
                result.InvalidReason = null;
                break;
            case SceneImageEditCompilationResultStatus.ClarificationRequired:
                if (string.IsNullOrWhiteSpace(result.ClarificationQuestion))
                    throw new InvalidOperationException("A clarification compiler result requires a clarification question and no executable prompt.");
                result.CompiledPrompt = null;
                result.InvalidReason = null;
                break;
            case SceneImageEditCompilationResultStatus.Invalid:
                if (string.IsNullOrWhiteSpace(result.InvalidReason))
                    throw new InvalidOperationException("An invalid compiler result requires an invalid reason and no executable prompt.");
                result.CompiledPrompt = null;
                result.ClarificationQuestion = null;
                break;
            default:
                throw new InvalidOperationException("Scene image edit compiler response has a non-terminal status.");
        }
    }

    /// <summary>
    /// Envelope field names that never belong in a compiled instruction. Their presence means the model wrote the
    /// response object into the <c>compiledPrompt</c> value instead of the instruction it was asked for.
    /// </summary>
    private static readonly string[] EnvelopeFieldNames =
    [
        "\"schemaVersion\"", "\"compiledPrompt\"", "\"requestedChanges\"", "\"invalidReason\""
    ];

    /// <summary>
    /// The compiled prompt is the only text the image editor receives, and it is sent verbatim, so it must be a
    /// prose instruction. A local vision model sometimes answers with the whole response envelope (or another JSON
    /// object) inside the field; that is not an instruction, and persisting it would ask the editor to render
    /// JSON. It is refused here — explicitly, with the cause named — rather than silently passed through.
    /// </summary>
    private static void RequireProseInstruction(string compiledPrompt)
    {
        var trimmed = compiledPrompt.Trim();
        if (IsJsonObjectOrArray(trimmed)
            || EnvelopeFieldNames.Any(field => trimmed.Contains(field, StringComparison.Ordinal)))
        {
            throw new InvalidOperationException(
                "A ready compiler result must carry a prose instruction in 'compiledPrompt', but the model returned "
                + "a serialized response envelope or JSON object instead. The compiled prompt is sent to the image "
                + "editor verbatim, so it is refused rather than persisted. Re-run the compilation; if it repeats, "
                + "the model configured for the edit-prompt compiler is not following the response contract.");
        }
    }

    /// <summary>
    /// True only when the text actually parses as a JSON object or array, so an instruction that merely opens with a
    /// bracket is still prose. A truncated envelope fails to parse but is caught by the field-name check.
    /// </summary>
    private static bool IsJsonObjectOrArray(string trimmed)
    {
        if (!trimmed.StartsWith('{') && !trimmed.StartsWith('['))
            return false;
        try
        {
            using var document = JsonDocument.Parse(trimmed);
            return document.RootElement.ValueKind is JsonValueKind.Object or JsonValueKind.Array;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static List<SceneImageEditTarget> ParseTargets(JsonElement element, int imageWidth, int imageHeight)
    {
        if (element.ValueKind != JsonValueKind.Array)
            throw new InvalidOperationException("Compiler targets must be an array.");

        var targets = new List<SceneImageEditTarget>();
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var value in element.EnumerateArray())
        {
            if (value.ValueKind != JsonValueKind.Object)
                throw new InvalidOperationException("A compiler target must be an object.");
            var properties = value.EnumerateObject().ToList();
            if (properties.Count is < 3 or > 4 || properties.Any(property => property.Name is not ("key" or "visibleLocator" or "region" or "headView")))
                throw new InvalidOperationException("A compiler target has unknown, missing, or duplicate fields.");

            var key = RequiredString(value, "key");
            if (!keys.Add(key))
                throw new InvalidOperationException("Compiler target keys must be unique.");
            targets.Add(new SceneImageEditTarget
            {
                Key = key,
                VisibleLocator = RequiredString(value, "visibleLocator"),
                Region = ParseRegion(Required(value, "region"), imageWidth, imageHeight),
                HeadView = ParseHeadView(value)
            });
        }
        return targets;
    }

    private static SceneImageReferenceFaceView? ParseHeadView(JsonElement value)
    {
        if (!value.TryGetProperty("headView", out var headView) || headView.ValueKind == JsonValueKind.Null)
            return null;
        if (headView.ValueKind != JsonValueKind.String)
            throw new InvalidOperationException("Compiler target headView must be a string or null.");
        return headView.GetString() switch
        {
            "front" => SceneImageReferenceFaceView.Front,
            "three_quarter_left" => SceneImageReferenceFaceView.ThreeQuarterLeft,
            "three_quarter_right" => SceneImageReferenceFaceView.ThreeQuarterRight,
            "profile_left" => SceneImageReferenceFaceView.ProfileLeft,
            "profile_right" => SceneImageReferenceFaceView.ProfileRight,
            _ => throw new InvalidOperationException("Compiler target headView has an unknown head-direction token.")
        };
    }

    private static SceneImageEditTargetRegion? ParseRegion(JsonElement element, int imageWidth, int imageHeight)
    {
        if (element.ValueKind == JsonValueKind.Null)
            return null;
        if (element.ValueKind != JsonValueKind.Object)
            throw new InvalidOperationException("Compiler target region must be an object or null.");
        var properties = element.EnumerateObject().ToList();
        if (properties.Count != 4 || properties.Any(property => property.Name is not ("x" or "y" or "width" or "height")))
            throw new InvalidOperationException("Compiler target region has unknown, missing, or duplicate fields.");

        var x = RequiredNumber(element, "x");
        var y = RequiredNumber(element, "y");
        var width = RequiredNumber(element, "width");
        var height = RequiredNumber(element, "height");

        // Local backends (LM Studio / llama.cpp) do not enforce the schema's numeric bounds, so a
        // vision model can emit PIXEL coordinates (e.g. x=690, width=720 on a 1024px image) instead
        // of normalized 0..1 fractions. Convert pixels to normalized using the known source image
        // dimensions, then clamp into the valid [0,1] range. Without dimensions we fail fast on
        // pixel-scale values rather than guessing.
        if (x > 1 || y > 1 || width > 1 || height > 1)
        {
            if (imageWidth <= 0 || imageHeight <= 0)
                throw new InvalidOperationException("Compiler target region is pixel-scale, but no source image dimensions were provided to normalize it.");
            x = Math.Clamp(x / imageWidth, 0.0, 1.0);
            y = Math.Clamp(y / imageHeight, 0.0, 1.0);
            width = Math.Clamp(width / imageWidth, 0.0, 1.0 - x);
            height = Math.Clamp(height / imageHeight, 0.0, 1.0 - y);
        }

        var region = new SceneImageEditTargetRegion { X = x, Y = y, Width = width, Height = height };
        if (region.X < 0 || region.Y < 0 || region.Width <= 0 || region.Height <= 0
            || region.X + region.Width > 1.000000001 || region.Y + region.Height > 1.000000001)
            throw new InvalidOperationException("Compiler target region must be normalized and contained within the image.");
        return region;
    }

    private static List<string> ParseStringArray(JsonElement element, string name)
    {
        if (element.ValueKind != JsonValueKind.Array)
            throw new InvalidOperationException($"Compiler {name} must be an array.");
        var values = new List<string>();
        var distinct = new HashSet<string>(StringComparer.Ordinal);
        foreach (var value in element.EnumerateArray())
        {
            if (value.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(value.GetString()))
                throw new InvalidOperationException($"Compiler {name} entries must be non-empty strings.");
            var text = value.GetString()!.Trim();
            if (!distinct.Add(text))
                throw new InvalidOperationException($"Compiler {name} entries must be unique.");
            values.Add(text);
        }
        return values;
    }

    private static JsonElement Required(JsonElement parent, string name) => parent.TryGetProperty(name, out var value)
        ? value : throw new InvalidOperationException($"Compiler response requires '{name}'.");

    private static string RequiredString(JsonElement parent, string name)
    {
        var value = Required(parent, name);
        if (value.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(value.GetString()))
            throw new InvalidOperationException($"Compiler response requires non-empty string '{name}'.");
        return value.GetString()!.Trim();
    }

    private static string? OptionalString(JsonElement parent, string name)
    {
        var value = Required(parent, name);
        if (value.ValueKind == JsonValueKind.Null)
            return null;
        if (value.ValueKind == JsonValueKind.String)
            return string.IsNullOrWhiteSpace(value.GetString()) ? null : value.GetString()!.Trim();
        throw new InvalidOperationException($"Compiler response field '{name}' must be a non-empty string or null.");
    }

    private static double RequiredNumber(JsonElement parent, string name)
    {
        var value = Required(parent, name);
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetDouble(out var number) || double.IsNaN(number) || double.IsInfinity(number))
            throw new InvalidOperationException($"Compiler response requires finite number '{name}'.");
        return number;
    }
}
