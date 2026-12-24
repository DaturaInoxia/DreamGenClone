using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;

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

    /// <summary>D-135: a fact the accepted genesis seed wrote at step 0 (the character's starting wardrobe).</summary>
    public const string Genesis = "Genesis";
}

/// <summary>One extraction position: the rendered agent, the provenance its facts carry, and its rendered text.</summary>
public sealed record ExtractionAgentContext(string AgentId, string DisplayName, string Provenance);

/// <summary>
/// What the extraction parser validates a response against: the step's rendering positions (with the provenance their
/// facts carry), the pinned load-bearing fact types, the planned check ids an extraction may confirm, and the scenario's
/// location vocabulary. <see cref="Locations"/> lets a <c>loc</c> argument written as a label ("The Garden") be stored as
/// the authored id ("garden"); a written place that resolves ambiguously or not at all is deliberately left as written so
/// the presence stage can reject it with its named code (the claim itself still commits).
/// <para>
/// <see cref="Cast"/> is every OTHER agent in the session (id + display name), used only to resolve an agent argument the
/// prose names by display name. A fact about a beat may legitimately name someone the beat did not give a rendering
/// position to - session <c>840bd051</c> step 17 committed a <c>ladder.1a</c> beat staged for Becky and Dean whose prose
/// named Ken watching, and the extractor wrote <c>forbidden-touch(a="Ken")</c>, which reached the commit's fact-type
/// effects and threw <c>DRAMA-CEL-003 agent 'Ken' does not exist</c> mid-step. Resolution covers the whole cast; the
/// provenance a fact carries is still the rendering position's, so an agent outside the positions cannot launder it.
/// </para>
/// </summary>
public sealed record ExtractionParseContext(
    IReadOnlyList<ExtractionAgentContext> Agents,
    IReadOnlyList<FactTypeEntry> FactTypes,
    IReadOnlyList<string> PlannedCheckIds,
    IReadOnlyList<string>? PrologueAspectCodes = null,
    IReadOnlyList<LocationDefinition>? Locations = null,
    IReadOnlyList<ExtractionAgentContext>? Cast = null);

/// <summary>
/// One extracted fact the parser refused, with the reason it was refused. Extraction facts are claims about prose that
/// is already written; a malformed claim is discarded and journaled rather than allowed to fail the step. The record
/// names the fact (type, agent) and the exact problem, so the discard is diagnosable from the journal.
/// </summary>
public sealed record ExtractionDiscard(
    int? Index,
    string? AgentId,
    string? FactTypeId,
    string Reason);

/// <summary>The parser's accepted facts plus every per-fact claim it discarded, each with its reason.</summary>
public sealed record ExtractionParseResult(
    IReadOnlyList<ExtractedFact> Facts,
    IReadOnlyList<ExtractionDiscard> Discarded);

/// <summary>
/// B-170 DATA-MODEL 8 / T-S2-38: parses the <c>DramaExtraction</c> response into <see cref="ExtractedFact"/>s. The model
/// answers exactly one JSON object:
/// <code>{"facts":[{"agentId":"...","factTypeId":"...","plannedCheckId":"..."|null,
/// "args":{"name":value},"channel":"Public|Covert|Private","confidence":0.8,"evidenceSpan":"..."}]}</code>
/// The envelope must be readable: a response that is not JSON, has no <c>facts</c> array, or names nothing the parser can
/// use is a whole-response failure the client repairs. A single malformed fact inside a readable response is different:
/// it is a claim, so it is discarded with the fact type, the argument, and the source in its reason, and the other facts
/// continue. A wrong argument type is therefore never a silent acceptance and never a step failure.
/// </summary>
public static class ExtractionOutputParser
{
    public static ExtractionParseResult? Parse(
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
        JsonDocument? document;
        try
        {
            if (!JsonDocument.TryParseValue(ref reader, out document) || document is null)
            {
                error = "the extraction response is not valid JSON.";
                return null;
            }
        }
        catch (JsonException ex)
        {
            error = $"the extraction response is not valid JSON: {ex.Message}";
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
            var discarded = new List<ExtractionDiscard>();
            var index = 0;
            foreach (var item in factsElement.EnumerateArray())
            {
                ReadFact(item, index, context, facts, discarded);
                index++;
            }

            return new ExtractionParseResult(facts, discarded);
        }
    }

    private static void ReadFact(
        JsonElement item,
        int index,
        ExtractionParseContext context,
        List<ExtractedFact> facts,
        List<ExtractionDiscard> discarded)
    {
        var errors = new List<string>();
        string? agentId = null;
        string? factTypeId = null;
        var fact = ReadFactCore(item, index, context, errors, ref agentId, ref factTypeId);
        if (fact is not null)
        {
            facts.Add(fact);
            return;
        }

        discarded.Add(new ExtractionDiscard(
            index,
            agentId,
            factTypeId,
            errors.Count > 0 ? string.Join(" ", errors) : "the fact could not be read."));
    }

    private static ExtractedFact? ReadFactCore(
        JsonElement item,
        int index,
        ExtractionParseContext context,
        List<string> errors,
        ref string? agentId,
        ref string? factTypeId)
    {
        if (item.ValueKind != JsonValueKind.Object)
        {
            errors.Add($"facts[{index}] must be an object.");
            return null;
        }

        agentId = ReadString(item, "agentId");
        if (agentId is null)
        {
            errors.Add($"facts[{index}].agentId is required.");
            return null;
        }

        var provenance = ProvenanceFor(context, agentId);
        if (provenance is null)
        {
            errors.Add($"facts[{index}].agentId '{agentId}' is not a rendering position of this step.");
            return null;
        }

        var source = string.Equals(provenance, FactProvenance.Operator, StringComparison.Ordinal)
            ? "operator extraction"
            : "prose extraction";

        factTypeId = ReadString(item, "factTypeId");
        if (factTypeId is null)
        {
            errors.Add($"facts[{index}].factTypeId is required (source: {source}).");
            return null;
        }

        var factType = FindFactType(context, factTypeId);
        if (factType is null)
        {
            errors.Add(
                $"facts[{index}].factTypeId '{factTypeId}' is not a pinned load-bearing fact type (source: {source}).");
            return null;
        }

        var channel = ReadString(item, "channel");
        if (channel is null || !IsFactChannel(channel))
        {
            errors.Add(
                $"facts[{index}].channel must be '{FactChannels.Public}', '{FactChannels.Covert}', or "
                + $"'{FactChannels.Private}'.");
            return null;
        }

        var confidence = ReadDecimal(item, "confidence");
        if (confidence is null || confidence < 0m || confidence > 1m)
        {
            errors.Add($"facts[{index}].confidence must be a number between 0 and 1.");
            return null;
        }

        var evidenceSpan = ReadString(item, "evidenceSpan");
        if (string.IsNullOrWhiteSpace(evidenceSpan))
        {
            errors.Add($"facts[{index}].evidenceSpan is required (a short verbatim quote).");
            return null;
        }

        if (!TryReadOptionalString(item, "plannedCheckId", index, errors, out var plannedCheckId))
        {
            return null;
        }

        if (plannedCheckId is not null && !context.PlannedCheckIds.Contains(plannedCheckId, StringComparer.Ordinal))
        {
            errors.Add(
                $"facts[{index}].plannedCheckId '{plannedCheckId}' is not a check of this step's plan.");
            return null;
        }

        if (!item.TryGetProperty("args", out var argsElement) || argsElement.ValueKind != JsonValueKind.Object)
        {
            errors.Add($"facts[{index}].args is required (it may be an empty object).");
            return null;
        }

        var args = ReadArgs(argsElement, context, index, factType, factTypeId, source, errors);
        if (args is null)
        {
            return null;
        }

        if (string.Equals(factTypeId, PrologueAspectProgress.FactTypeId, StringComparison.Ordinal))
        {
            var code = args.TryGetValue(PrologueAspectProgress.CodeArg, out var codeValue) ? codeValue as string : null;
            if (string.IsNullOrWhiteSpace(code))
            {
                errors.Add(
                    $"facts[{index}].args.{PrologueAspectProgress.CodeArg} is required for a "
                    + $"'{PrologueAspectProgress.FactTypeId}' fact.");
                return null;
            }

            if (context.PrologueAspectCodes is null
                || !context.PrologueAspectCodes.Contains(code, StringComparer.Ordinal))
            {
                errors.Add(
                    $"facts[{index}].args.{PrologueAspectProgress.CodeArg} '{code}' is not a declared prologue aspect of "
                    + "this step.");
                return null;
            }
        }

        return new ExtractedFact(
            agentId,
            factTypeId,
            provenance,
            channel,
            plannedCheckId,
            args,
            confidence.Value,
            evidenceSpan);
    }

    private static SortedDictionary<string, object>? ReadArgs(
        JsonElement argsElement,
        ExtractionParseContext context,
        int index,
        FactType factType,
        string factTypeId,
        string source,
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
                errors.Add(
                    $"facts[{index}].args.{property.Name} is not an argument of fact type '{factTypeId}' "
                    + $"(source: {source}).");
                continue;
            }

            switch (declared.Type)
            {
                case FactArgType.Number:
                    if (property.Value.ValueKind != JsonValueKind.Number)
                    {
                        errors.Add(
                            $"facts[{index}].args.{property.Name} of fact type '{factTypeId}' (source: {source}) "
                            + $"must be a number ({FactArgs.DataModelSection}); got {FactArgs.Describe(property.Value)}.");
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
                        errors.Add(
                            $"facts[{index}].args.{property.Name} of fact type '{factTypeId}' (source: {source}) "
                            + $"must be a string; got {FactArgs.Describe(property.Value)}. {FactArgs.DataModelSection} "
                            + "allows a string or decimal fact argument only.");
                        continue;
                    }

                    var value = property.Value.GetString();
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        errors.Add(
                            $"facts[{index}].args.{property.Name} of fact type '{factTypeId}' (source: {source}) "
                            + "must be a non-empty string.");
                        continue;
                    }

                    if (declared.Type == FactArgType.Agent)
                    {
                        // The model writes agents as it sees them in the render, which is by display name ("Ken"), not by
                        // id. An unresolved name reaches the commit's fact-type effects, where agent(a) throws
                        // DRAMA-CEL-003 mid-step and the session stops. Resolve here against the rendering positions AND
                        // the rest of the cast: a fact may name someone the beat staged no position for (Ken watching a
                        // ladder beat staged for Becky and Dean). A name that matches neither is left as the model wrote
                        // it and the commit refuses that FACT with a named journal entry (StateCommitter), never the step.
                        var byPosition = ResolveAgent(value, context.Agents);
                        var resolved = byPosition;
                        if (resolved is null)
                        {
                            resolved = ResolveAgent(value, context.Cast);
                        }

                        args[property.Name] = resolved is null ? value : resolved;
                        break;
                    }

                    if (declared.Type == FactArgType.Location)
                    {
                        // The prompt lists the scenario's location ids and labels, but the model may still answer with
                        // the label it read in the prose ("The Garden"). Resolve it here to the authored id so the
                        // journaled fact carries the same address the state does. An unknown or ambiguous written
                        // place is left as written on purpose: the fact is a true event and still commits, and the
                        // presence stage refuses only its MOVEMENT with the named DRAMA-PRES code, exactly as it did
                        // for the live step whose prose said "the garden" before the vocabulary existed.
                        var resolution = LocationVocabulary.Resolve(value, context.Locations);
                        args[property.Name] = resolution.Resolved ? resolution.LocationId! : value;
                        break;
                    }

                    if (declared.Type == FactArgType.Tag
                        && declared.Values is { Count: > 0 }
                        && !declared.Values.Contains(value!, StringComparer.Ordinal))
                    {
                        // B1b (D-161, 2026-12-02): a Tag with an authored set rejects anything outside it, so a bad claim
                        // is DISCARDED with a named reason instead of reaching the commit and throwing mid-step. The
                        // documented intention horizons were once free text and the extractor wrote "tonight" and "now".
                        errors.Add(
                            $"facts[{index}].args.{property.Name} of fact type '{factTypeId}' (source: {source}) must be "
                            + $"one of {string.Join(", ", declared.Values)}; got '{value}'.");
                        continue;
                    }

                    args[property.Name] = value;
                    break;

                default:
                    errors.Add(
                        $"facts[{index}].args.{property.Name} of fact type '{factTypeId}' (source: {source}) has an "
                        + $"unsupported argument type '{declared.Type}'.");
                    continue;
            }
        }

        foreach (var declared in factType.Args)
        {
            if (declared.Required && !args.ContainsKey(declared.Name))
            {
                errors.Add(
                    $"facts[{index}].args.{declared.Name} of fact type '{factTypeId}' (source: {source}) is required.");
            }
        }

        return errors.Count == before ? args : null;
    }

    /// <summary>
    /// Resolves a written agent reference to an agent id: an exact id wins, then a display name. Returns null when the
    /// list does not know the value at all, so the caller can try the next source of truth (positions, then the cast)
    /// before leaving the model's word as written.
    /// </summary>
    private static string? ResolveAgent(string value, IReadOnlyList<ExtractionAgentContext>? agents)
    {
        if (agents is null)
        {
            return null;
        }

        foreach (var agent in agents)
        {
            if (string.Equals(agent.AgentId, value, StringComparison.Ordinal))
            {
                return agent.AgentId;
            }
        }

        foreach (var agent in agents)
        {
            if (string.Equals(agent.DisplayName, value, StringComparison.OrdinalIgnoreCase))
            {
                return agent.AgentId;
            }
        }

        return null;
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

/// <summary>
/// The commit gate for extracted fact arguments. <see cref="ExtractionOutputParser"/> already refuses a declared
/// argument of the wrong JSON kind, but <see cref="ExtractedFact"/> is a public record: a different implementation of
/// <c>IDramaExtractionClient</c> could hand one over with a boolean, a <see cref="JsonElement"/>, or a null. Every fact
/// is checked here before reconciliation and commit, and an invalid one is discarded as a claim with a reason naming
/// the fact type, the argument, and the source - the same discard path as an ungrounded or refused prose claim.
/// </summary>
public static class ExtractionFactArgs
{
    public static IReadOnlyList<ExtractedFact> Validate(
        IReadOnlyList<ExtractedFact> facts,
        ICollection<ExtractionDiscard> discarded)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(discarded);

        var accepted = new List<ExtractedFact>(facts.Count);
        foreach (var fact in facts)
        {
            var args = new SortedDictionary<string, object>(StringComparer.Ordinal);
            string? reason = null;
            foreach (var pair in fact.Args)
            {
                if (!FactArgs.TryNormalise(pair.Value, out var value, out var observed))
                {
                    reason =
                        $"fact type '{fact.FactTypeId}' for agent '{fact.AgentId}' was discarded: arg '{pair.Key}' is "
                        + $"{observed}; {FactArgs.DataModelSection} allows a string or decimal fact argument only "
                        + "(source: extraction).";
                    break;
                }

                args[pair.Key] = value;
            }

            if (reason is not null)
            {
                discarded.Add(new ExtractionDiscard(null, fact.AgentId, fact.FactTypeId, reason));
                continue;
            }

            accepted.Add(fact with { Args = args });
        }

        return accepted;
    }
}
