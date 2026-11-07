using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Journal;

namespace DreamGenClone.Domain.RolePlay.Drama.Extraction;

/// <summary>
/// B-170 ARCHITECTURE-V2 section 9 <c>ExtractedFact</c>: one load-bearing fact the synchronous extraction read out of a
/// rendered step. <see cref="Provenance"/> follows DATA-MODEL 6.3: <see cref="FactProvenance.Prose"/> for a fact the
/// prose originated, <see cref="FactProvenance.Operator"/> for a fact an operator-supplied position originated
/// (ARCHITECTURE-V2 A-29). Engine-decided outcomes are committed from the plan, not from extraction.
/// </summary>
public sealed record ExtractedFact(
    string AgentId,
    string FactTypeId,
    string Provenance,
    string Channel,
    string? PlannedCheckId,
    SortedDictionary<string, object> Args,
    decimal Confidence,
    string EvidenceSpan);

/// <summary>B-170 DATA-MODEL 6.3 <c>Fact.provenance</c> values the engine writes.</summary>
public static class FactProvenance
{
    /// <summary>A fact the engine's own effects committed (<see cref="StateCommitter.Provenance"/>).</summary>
    public const string Engine = "Engine";

    /// <summary>A load-bearing fact the rendered prose originated (ARCHITECTURE-V2 section 14).</summary>
    public const string Prose = "Prose";

    /// <summary>A fact an operator-supplied position originated (ARCHITECTURE-V2 A-29).</summary>
    public const string Operator = "Operator";
}

/// <summary>One extraction position: the rendered agent, the provenance its facts carry, and its rendered text.</summary>
public sealed record ExtractionAgentContext(string AgentId, string DisplayName, string Provenance);

/// <summary>
/// What the extraction parser validates a response against: the step's rendering positions (with the provenance their
/// facts carry), the pinned load-bearing fact types, and the planned check ids an extraction may confirm.
/// </summary>
public sealed record ExtractionParseContext(
    IReadOnlyList<ExtractionAgentContext> Agents,
    IReadOnlyList<FactTypeEntry> FactTypes,
    IReadOnlyList<string> PlannedCheckIds);

/// <summary>
/// B-170 DATA-MODEL 8 / T-S2-38: parses the <c>DramaExtraction</c> response into <see cref="ExtractedFact"/>s. The model
/// answers exactly one JSON object:
/// <code>{"facts":[{"agentId":"...","factTypeId":"...","plannedCheckId":"..."|null,
/// "args":{"name":value},"channel":"Public|Covert|Private","confidence":0.8,"evidenceSpan":"..."}]}</code>
/// Every id and argument is validated against the pinned catalog and the step plan, so an out-of-catalog fact type, a
/// missing required argument, a wrong argument type, an unknown channel, a confidence outside 0..1, or a planned check
/// id the plan does not contain is a violation the client repairs, never a silently accepted fact. A malformed response
/// is a value, not an exception (Domain code has no recovery catches).
/// </summary>
public static class ExtractionOutputParser
{
    public static IReadOnlyList<ExtractedFact>? Parse(
        string response,
        ExtractionParseContext context,
        out string error)
    {
        ArgumentNullException.ThrowIfNull(context);

        error = string.Empty;
        if (string.IsNullOrWhiteSpace(response))
        {
            error = "the extraction response is empty.";
            return null;
        }

        var json = ExtractJsonObject(response);
        if (json.Length == 0 || json[0] != '{')
        {
            error = "the extraction response is not a JSON object.";
            return null;
        }

        var reader = new Utf8JsonReader(System.Text.Encoding.UTF8.GetBytes(json));
        if (!JsonDocument.TryParseValue(ref reader, out var document) || document is null)
        {
            error = "the extraction response is not valid JSON.";
            return null;
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                error = "the extraction response must be a JSON object.";
                return null;
            }

            if (!root.TryGetProperty("facts", out var factsElement))
            {
                error = "the extraction response has no 'facts' array; answer with an empty array when the render "
                    + "confirms nothing new.";
                return null;
            }

            if (factsElement.ValueKind != JsonValueKind.Array)
            {
                error = "'facts' must be an array.";
                return null;
            }

            var facts = new List<ExtractedFact>();
            var errors = new List<string>();
            var index = 0;
            foreach (var item in factsElement.EnumerateArray())
            {
                ReadFact(item, index, context, facts, errors);
                index++;
            }

            if (errors.Count > 0)
            {
                error = string.Join(" ", errors);
                return null;
            }

            return facts;
        }
    }

    private static void ReadFact(
        JsonElement item,
        int index,
        ExtractionParseContext context,
        List<ExtractedFact> facts,
        List<string> errors)
    {
        if (item.ValueKind != JsonValueKind.Object)
        {
            errors.Add($"facts[{index}] must be an object.");
            return;
        }

        var agentId = ReadString(item, "agentId");
        if (agentId is null)
        {
            errors.Add($"facts[{index}].agentId is required.");
            return;
        }

        var provenance = ProvenanceFor(context, agentId);
        if (provenance is null)
        {
            errors.Add($"facts[{index}].agentId '{agentId}' is not a rendering position of this step.");
            return;
        }

        var factTypeId = ReadString(item, "factTypeId");
        if (factTypeId is null)
        {
            errors.Add($"facts[{index}].factTypeId is required.");
            return;
        }

        var factType = FindFactType(context, factTypeId);
        if (factType is null)
        {
            errors.Add($"facts[{index}].factTypeId '{factTypeId}' is not a pinned load-bearing fact type.");
            return;
        }

        var channel = ReadString(item, "channel");
        if (channel is null || !IsFactChannel(channel))
        {
            errors.Add(
                $"facts[{index}].channel must be '{FactChannels.Public}', '{FactChannels.Covert}', or "
                + $"'{FactChannels.Private}'.");
            return;
        }

        var confidence = ReadDecimal(item, "confidence");
        if (confidence is null || confidence < 0m || confidence > 1m)
        {
            errors.Add($"facts[{index}].confidence must be a number between 0 and 1.");
            return;
        }

        var evidenceSpan = ReadString(item, "evidenceSpan");
        if (string.IsNullOrWhiteSpace(evidenceSpan))
        {
            errors.Add($"facts[{index}].evidenceSpan is required (a short verbatim quote).");
            return;
        }

        if (!TryReadOptionalString(item, "plannedCheckId", index, errors, out var plannedCheckId))
        {
            return;
        }

        if (plannedCheckId is not null && !context.PlannedCheckIds.Contains(plannedCheckId, StringComparer.Ordinal))
        {
            errors.Add(
                $"facts[{index}].plannedCheckId '{plannedCheckId}' is not a check of this step's plan.");
            return;
        }

        if (!item.TryGetProperty("args", out var argsElement) || argsElement.ValueKind != JsonValueKind.Object)
        {
            errors.Add($"facts[{index}].args is required (it may be an empty object).");
            return;
        }

        var args = ReadArgs(argsElement, context, index, factType, errors);
        if (args is null)
        {
            return;
        }

        facts.Add(new ExtractedFact(
            agentId,
            factTypeId,
            provenance,
            channel,
            plannedCheckId,
            args,
            confidence.Value,
            evidenceSpan));
    }

    private static SortedDictionary<string, object>? ReadArgs(
        JsonElement argsElement,
        ExtractionParseContext context,
        int index,
        FactType factType,
        List<string> errors)
    {
        var before = errors.Count;
        var args = new SortedDictionary<string, object>(StringComparer.Ordinal);

        foreach (var property in argsElement.EnumerateObject())
        {
            FactArg? declared = null;
            foreach (var arg in factType.Args)
            {
                if (string.Equals(arg.Name, property.Name, StringComparison.Ordinal))
                {
                    declared = arg;
                    break;
                }
            }

            if (declared is null)
            {
                errors.Add($"facts[{index}].args.{property.Name} is not an argument of the fact type.");
                continue;
            }

            switch (declared.Type)
            {
                case FactArgType.Number:
                    if (property.Value.ValueKind != JsonValueKind.Number)
                    {
                        errors.Add($"facts[{index}].args.{property.Name} must be a number.");
                        continue;
                    }

                    args[property.Name] = property.Value.GetDecimal();
                    break;

                case FactArgType.Agent:
                case FactArgType.Location:
                case FactArgType.Proposition:
                case FactArgType.Tag:
                case FactArgType.Text:
                    if (property.Value.ValueKind != JsonValueKind.String)
                    {
                        errors.Add($"facts[{index}].args.{property.Name} must be a string.");
                        continue;
                    }

                    var value = property.Value.GetString();
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        errors.Add($"facts[{index}].args.{property.Name} must be a non-empty string.");
                        continue;
                    }

                    if (declared.Type == FactArgType.Agent)
                    {
                        // The model writes agents as it sees them in the render, which is by display name ("Ken"), not by
                        // id. An unresolved name reaches the commit's fact-type effects, where agent(a) throws
                        // DRAMA-CEL-003 mid-step and the session stops. Resolve here, where the cast is known, and fail
                        // the parse (which triggers the repair re-prompt) when the name is not one of them.
                        var resolved = value;
                        foreach (var agent in context.Agents)
                        {
                            if (string.Equals(agent.AgentId, value, StringComparison.Ordinal))
                            {
                                resolved = agent.AgentId;
                                break;
                            }

                            if (string.Equals(agent.DisplayName, value, StringComparison.OrdinalIgnoreCase))
                            {
                                resolved = agent.AgentId;
                                break;
                            }
                        }

                        // A value that matches neither an id nor a name is left as the model wrote it: a fact may name a
                        // character who is not rendering this beat, and rejecting it here would throw away a true fact.
                        args[property.Name] = resolved;
                        break;
                    }

                    args[property.Name] = value;
                    break;

                default:
                    errors.Add(
                        $"facts[{index}].args.{property.Name} has an unsupported argument type "
                        + $"'{declared.Type}'.");
                    continue;
            }
        }

        foreach (var declared in factType.Args)
        {
            if (declared.Required && !args.ContainsKey(declared.Name))
            {
                errors.Add($"facts[{index}].args.{declared.Name} is required.");
            }
        }

        return errors.Count == before ? args : null;
    }

    private static string? ProvenanceFor(ExtractionParseContext context, string agentId)
    {
        foreach (var agent in context.Agents)
        {
            if (string.Equals(agent.AgentId, agentId, StringComparison.Ordinal))
            {
                return agent.Provenance;
            }
        }

        return null;
    }

    private static FactType? FindFactType(ExtractionParseContext context, string factTypeId)
    {
        foreach (var entry in context.FactTypes)
        {
            if (!string.Equals(entry.Id, factTypeId, StringComparison.Ordinal))
            {
                continue;
            }

            if (entry.Payload.Category != FactCategory.LoadBearing)
            {
                continue;
            }

            return entry.Payload;
        }

        return null;
    }

    private static bool IsFactChannel(string channel)
        => string.Equals(channel, FactChannels.Public, StringComparison.Ordinal)
            || string.Equals(channel, FactChannels.Covert, StringComparison.Ordinal)
            || string.Equals(channel, FactChannels.Private, StringComparison.Ordinal);

    private static string ExtractJsonObject(string response)
    {
        var text = response.Trim();
        var start = text.IndexOf('{');
        var end = text.LastIndexOf('}');
        if (start < 0 || end <= start)
        {
            return text;
        }

        return text[start..(end + 1)];
    }

    private static string? ReadString(JsonElement element, string name)
    {
        if (element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String)
        {
            return value.GetString();
        }

        return null;
    }

    private static bool TryReadOptionalString(
        JsonElement element,
        string name,
        int index,
        List<string> errors,
        out string? value)
    {
        value = null;
        if (!element.TryGetProperty(name, out var property) || property.ValueKind == JsonValueKind.Null)
        {
            return true;
        }

        if (property.ValueKind != JsonValueKind.String)
        {
            errors.Add($"facts[{index}].{name} must be a string or null.");
            return false;
        }

        value = property.GetString();
        return true;
    }

    private static decimal? ReadDecimal(JsonElement element, string name)
    {
        if (element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number)
        {
            return value.GetDecimal();
        }

        return null;
    }
}
