using System.Text.Json;
using System.Text.Json.Serialization;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Rendering;

/// <summary>
/// B-170 DATA-MODEL 8/9.2: the readable prose of one committed step, journaled as <c>DramaSteps.RendersJson</c>.
/// <para>
/// ARCHITECTURE-V2 12.1a: the shared scene render is the step's only writer of the public channel, and every engine
/// position's record carries that same scene text. Writing the position records verbatim therefore writes the scene once
/// per position and makes every reader print it once per position. This payload stores the scene ONCE at the root; each
/// position keeps only the material it alone owns (its covert segments, its private monologue, and the journaled calls
/// that produced it).
/// </para>
/// <para>
/// D-192 (2026-12-05): <see cref="Summary"/> is the close call's output, and it is a RECAP, not the story. The story is
/// the scene and the positions; the summary is rendered as its own actor line after them. It is stored here so the
/// journal holds the whole step, but it is never appended to the narrative passage.
/// </para>
/// <para>
/// <see cref="PositionProse.Public"/> exists only when a position's public text is its OWN: an operator position's input
/// (ARCHITECTURE-V2 12.3: operator text is public by default) or a position's own render public when the scene render
/// produced no text. An engine position whose public is the shared scene carries no <c>public</c> at all, so nothing that
/// is actually used is lost and the scene is never repeated. Operator text is never dropped, even when it happens to be
/// identical to the scene.
/// </para>
/// </summary>
public sealed record StepProse(
    string Scene,
    IReadOnlyList<PositionProse> Positions,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Summary)
{
    /// <summary>
    /// The diagnostic a malformed payload read fails with. DATA-MODEL 12: <c>DRAMA-CFG-002</c> is "required field missing
    /// or invalid"; a journaled payload is read strictly, never repaired with a default.
    /// </summary>
    public const string MalformedCode = "DRAMA-CFG-002";

    /// <summary>
    /// Builds the payload from the step's accepted position records and its summary. <paramref name="scene"/> is the
    /// shared scene public the render pass produced (empty when that render did not parse); <paramref name="planPositions"/>
    /// are the step plan's positions, which tell an operator position (whose public is its own text) from an engine
    /// position (whose public is the shared scene).
    /// </summary>
    public static StepProse From(
        string scene,
        IReadOnlyList<PositionPlan> planPositions,
        IReadOnlyList<RenderRecord> renders,
        string? summary)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(planPositions);
        ArgumentNullException.ThrowIfNull(renders);

        if (renders.Count == 0)
        {
            throw new DramaConfigurationException(
                MalformedCode,
                "A step prose payload requires at least one position; RendersJson is only written for a step that "
                + "rendered a position.");
        }

        if (summary is not null && string.IsNullOrWhiteSpace(summary))
        {
            throw new DramaConfigurationException(
                MalformedCode,
                "A step prose payload's summary cannot be empty; a summary that exists carries the recap of the beat.");
        }

        var positions = new List<PositionProse>(renders.Count);
        var agentIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var render in renders)
        {
            if (render is null)
            {
                throw new DramaConfigurationException(
                    MalformedCode,
                    "A step prose payload requires a render record for every position.");
            }

            if (string.IsNullOrWhiteSpace(render.AgentId))
            {
                throw new DramaConfigurationException(
                    MalformedCode,
                    "A step prose payload requires the rendered agent id of every position.");
            }

            if (!agentIds.Add(render.AgentId))
            {
                throw new DramaConfigurationException(
                    MalformedCode,
                    $"A step prose payload cannot journal two positions for agent '{render.AgentId}'.");
            }

            var isOperator = IsOperator(planPositions, render.AgentId);

            // An engine position's public IS the shared scene, so only an own public that differs from the scene is kept.
            // An operator position's public is always its own text, even when it happens to read exactly like the scene.
            string? ownPublic = null;
            if (!string.IsNullOrWhiteSpace(render.Public)
                && (isOperator || !string.Equals(render.Public, scene, StringComparison.Ordinal)))
            {
                ownPublic = render.Public;
            }

            positions.Add(new PositionProse(render.AgentId, ownPublic, render.Covert, render.Private, render.CallIds));
        }

        return new StepProse(scene, positions, summary);
    }

    /// <summary>The payload as it is journaled: camelCase, no indentation, null public/summary omitted (DATA-MODEL 0).</summary>
    public string ToJson() => JsonSerializer.Serialize(this, DramaJson.Options);

    /// <summary>
    /// Reads a journaled payload strictly. <paramref name="context"/> names the step the payload belongs to so the
    /// diagnostic identifies the row. Every missing or mistyped field is <c>DRAMA-CFG-002</c>: a reader never substitutes
    /// a default for a payload it cannot read (I-01).
    /// <para>
    /// A payload with a top-level <c>renders</c> array and no <c>scene</c> property is the previous stored version (one
    /// <c>RenderRecord</c> per position, the shared scene repeated as every engine position's public). It is read by
    /// <see cref="ParseLegacy"/> so rows written before the scene-once payload stay viewable; a payload that carries
    /// neither shape, or both, is malformed.
    /// </para>
    /// </summary>
    public static StepProse Parse(string json, string context)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(context);

        if (string.IsNullOrWhiteSpace(json))
        {
            throw new DramaConfigurationException(
                MalformedCode,
                $"{context}: RendersJson is empty; the step's prose payload is required.");
        }

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json);
        }
        catch (JsonException exception)
        {
            throw new DramaConfigurationException(
                MalformedCode,
                $"{context}: RendersJson is not valid JSON ({exception.Message}).");
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                throw Malformed(context, "the payload is not a JSON object");
            }

            var hasRenders = root.TryGetProperty("renders", out var renders);
            var hasScene = root.TryGetProperty("scene", out _);
            if (hasRenders && hasScene)
            {
                throw Malformed(context, "the payload carries both 'renders' and 'scene'; its version is ambiguous");
            }

            if (hasRenders)
            {
                if (renders.ValueKind != JsonValueKind.Array)
                {
                    throw Malformed(context, "'renders' is not a JSON array");
                }

                return ParseLegacy(renders, root, context);
            }

            return ParseSceneOnce(root, context);
        }
    }

    private static StepProse ParseSceneOnce(JsonElement root, string context)
    {
        var scene = RequiredString(root, "scene", context);
        var positionsElement = RequiredArray(root, "positions", context);
        var positionCount = positionsElement.GetArrayLength();
        if (positionCount == 0)
        {
            throw Malformed(context, "the payload has no position");
        }

        var positions = new List<PositionProse>(positionCount);
        var agentIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var element in positionsElement.EnumerateArray())
        {
            if (element.ValueKind != JsonValueKind.Object)
            {
                throw Malformed(context, "a 'positions' entry is not a JSON object");
            }

            var agentId = RequiredString(element, "agentId", context);
            if (string.IsNullOrWhiteSpace(agentId))
            {
                throw Malformed(context, "a position has an empty 'agentId'");
            }

            if (!agentIds.Add(agentId))
            {
                throw Malformed(context, $"two positions name agent '{agentId}'");
            }

            var ownPublic = OptionalNonBlankString(element, "public", context);
            var covert = ParseCovert(element, context);
            var privateText = RequiredString(element, "private", context);
            var callIds = ParseCallIds(element, context);
            positions.Add(new PositionProse(agentId, ownPublic, covert, privateText, callIds));
        }

        // D-192 (2026-12-05): new rows write `summary`; a row written before the rename carries `close`. The old close
        // was the narrative's final paragraph, so reading it as the summary is the honest upgrade for existing sessions.
        var summary = OptionalNonBlankString(root, "summary", context)
            ?? OptionalNonBlankString(root, "close", context);
        return new StepProse(scene, positions, summary);
    }

    /// <summary>
    /// Reads the previous stored payload, <c>{ "renders": RenderRecord[], "close": string? }</c>, which predates the
    /// scene-once shape. Backward compatibility for data we already wrote — not a configuration fallback: an
    /// unrecognisable or incomplete legacy payload is still <c>DRAMA-CFG-002</c>. ARCHITECTURE-V2 12.1a made the scene the
    /// only writer of the public channel, so the old rows carry the same scene text as every engine position's public;
    /// the first render's public becomes the scene and a render keeps its public only when it differs (the operator, or a
    /// step whose scene render produced no text).
    /// </summary>
    private static StepProse ParseLegacy(JsonElement renders, JsonElement root, string context)
    {
        var renderCount = renders.GetArrayLength();
        if (renderCount == 0)
        {
            throw Malformed(context, "the legacy payload has no render");
        }

        var first = renders[0];
        if (first.ValueKind != JsonValueKind.Object)
        {
            throw Malformed(context, "a 'renders' entry is not a JSON object");
        }

        var scene = RequiredString(first, "public", context);

        var positions = new List<PositionProse>(renderCount);
        var agentIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var element in renders.EnumerateArray())
        {
            if (element.ValueKind != JsonValueKind.Object)
            {
                throw Malformed(context, "a 'renders' entry is not a JSON object");
            }

            var agentId = RequiredString(element, "agentId", context);
            if (string.IsNullOrWhiteSpace(agentId))
            {
                throw Malformed(context, "a legacy render has an empty 'agentId'");
            }

            if (!agentIds.Add(agentId))
            {
                throw Malformed(context, $"two legacy renders name agent '{agentId}'");
            }

            var renderPublic = RequiredString(element, "public", context);
            string? ownPublic = null;
            if (!string.IsNullOrWhiteSpace(renderPublic)
                && !string.Equals(renderPublic, scene, StringComparison.Ordinal))
            {
                ownPublic = renderPublic;
            }

            var covert = ParseCovert(element, context);
            var privateText = RequiredString(element, "private", context);
            var callIds = ParseCallIds(element, context);
            positions.Add(new PositionProse(agentId, ownPublic, covert, privateText, callIds));
        }

        // The old writer serialized a null close as JSON null, so a legacy null means "no summary" here. A current
        // payload may also carry `summary`; it wins over the legacy `close` when both exist.
        var summary = OptionalNullableString(root, "close", context)
            ?? OptionalNonBlankString(root, "summary", context);
        return new StepProse(scene, positions, summary);
    }

    private static IReadOnlyList<CovertSegment> ParseCovert(JsonElement position, string context)
    {
        var array = RequiredArray(position, "covert", context);
        var segments = new List<CovertSegment>(array.GetArrayLength());
        foreach (var item in array.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                throw Malformed(context, "a 'covert' entry is not a JSON object");
            }

            var actionId = RequiredString(item, "actionId", context);
            var text = RequiredString(item, "text", context);
            segments.Add(new CovertSegment(actionId, text));
        }

        return segments;
    }

    private static IReadOnlyList<string> ParseCallIds(JsonElement position, string context)
    {
        var array = RequiredArray(position, "callIds", context);
        var callIds = new List<string>(array.GetArrayLength());
        foreach (var item in array.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String)
            {
                throw Malformed(context, "a 'callIds' entry is not a JSON string");
            }

            var callId = item.GetString();
            if (string.IsNullOrWhiteSpace(callId))
            {
                throw Malformed(context, "a 'callIds' entry is empty");
            }

            callIds.Add(callId);
        }

        return callIds;
    }

    private static JsonElement RequiredArray(JsonElement element, string property, string context)
    {
        if (!element.TryGetProperty(property, out var value))
        {
            throw Malformed(context, $"missing '{property}'");
        }

        if (value.ValueKind != JsonValueKind.Array)
        {
            throw Malformed(context, $"'{property}' is not a JSON array");
        }

        return value;
    }

    private static string RequiredString(JsonElement element, string property, string context)
    {
        if (!element.TryGetProperty(property, out var value))
        {
            throw Malformed(context, $"missing '{property}'");
        }

        if (value.ValueKind != JsonValueKind.String)
        {
            throw Malformed(context, $"'{property}' is not a JSON string");
        }

        var text = value.GetString();
        if (text is null)
        {
            throw Malformed(context, $"'{property}' is not a JSON string");
        }

        return text;
    }

    private static string? OptionalNonBlankString(JsonElement element, string property, string context)
    {
        if (!element.TryGetProperty(property, out var value))
        {
            return null;
        }

        if (value.ValueKind != JsonValueKind.String)
        {
            throw Malformed(context, $"'{property}' is not a JSON string");
        }

        var text = value.GetString();
        if (string.IsNullOrWhiteSpace(text))
        {
            throw Malformed(context, $"'{property}' is empty; an omitted value is the only way to say it is absent");
        }

        return text;
    }

    /// <summary>
    /// A present string value, with JSON <c>null</c> treated as absent. Only the legacy reader accepts null: the old
    /// writer serialized a null close as <c>"close": null</c>, while the scene-once writer omits a null summary.
    /// </summary>
    private static string? OptionalNullableString(JsonElement element, string property, string context)
    {
        if (!element.TryGetProperty(property, out var value))
        {
            return null;
        }

        if (value.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        if (value.ValueKind != JsonValueKind.String)
        {
            throw Malformed(context, $"'{property}' is not a JSON string");
        }

        var text = value.GetString();
        if (string.IsNullOrWhiteSpace(text))
        {
            throw Malformed(context, $"'{property}' is empty; an omitted value is the only way to say it is absent");
        }

        return text;
    }

    private static bool IsOperator(IReadOnlyList<PositionPlan> planPositions, string agentId)
    {
        foreach (var position in planPositions)
        {
            if (string.Equals(position.AgentId, agentId, StringComparison.Ordinal))
            {
                return position.Control == AgentControl.Operator;
            }
        }

        throw new DramaConfigurationException(
            MalformedCode,
            $"A step prose payload names rendered agent '{agentId}', which is not a position of the step plan; the "
            + "payload and the plan disagree.");
    }

    private static DramaConfigurationException Malformed(string context, string detail)
        => new(MalformedCode, $"{context}: RendersJson is malformed ({detail}).");
}

/// <summary>
/// One position's own material in a <see cref="StepProse"/>. <see cref="Public"/> is <c>null</c> for an engine position
/// whose public is the shared scene; it carries the operator's own text or a position's own public when the scene render
/// produced none. <see cref="CallIds"/> names the journaled <c>DramaLlmCalls</c> that produced the position (empty for an
/// operator position, which is not a model call).
/// </summary>
public sealed record PositionProse(
    string AgentId,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Public,
    IReadOnlyList<CovertSegment> Covert,
    string Private,
    IReadOnlyList<string> CallIds);
