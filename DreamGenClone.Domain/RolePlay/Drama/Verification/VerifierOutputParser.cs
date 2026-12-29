using System.Text;
using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama.Director;

namespace DreamGenClone.Domain.RolePlay.Drama.Verification;

/// <summary>
/// B-170 DATA-MODEL 8 <c>VerificationRecord.violations[]</c> / T-S2-37: parses the <c>DramaVerifier</c> response.
/// The model answers exactly one JSON object:
/// <code>{"violations":[{"agentId":"...","class":"Crossing|...","kind":"mustIncludeMissing|...","evidence":"..."}]}</code>
/// where <c>kind</c> is one of <see cref="VerificationKinds.Model"/>; the parser folds kind and evidence into the
/// record's evidence prefix (see <see cref="VerificationKinds"/>). A malformed or out-of-vocabulary response is a value
/// the client repairs, not an exception (Domain code has no recovery catches). There is no <c>pass</c> field: a pass is
/// an empty violation list, so a response can never assert both.
/// </summary>
public static class VerifierOutputParser
{
    public static IReadOnlyList<VerificationViolation>? Parse(
        string response,
        IReadOnlyList<string> renderingAgentIds,
        out string error)
    {
        ArgumentNullException.ThrowIfNull(renderingAgentIds);

        error = string.Empty;
        if (string.IsNullOrWhiteSpace(response))
        {
            error = "the verifier response is empty.";
            return null;
        }

        var json = ExtractJsonObject(response);
        if (json.Length == 0 || json[0] != '{')
        {
            error = "the verifier response is not a JSON object.";
            return null;
        }

        var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(json));
        if (!JsonDocument.TryParseValue(ref reader, out var document) || document is null)
        {
            error = "the verifier response is not valid JSON.";
            return null;
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                error = "the verifier response must be a JSON object.";
                return null;
            }

            if (!root.TryGetProperty("violations", out var violationsElement))
            {
                error = "the verifier response has no 'violations' array; answer with an empty array when nothing "
                    + "violates the contract.";
                return null;
            }

            if (violationsElement.ValueKind != JsonValueKind.Array)
            {
                error = "'violations' must be an array.";
                return null;
            }

            var violations = new List<VerificationViolation>();
            var errors = new List<string>();
            var index = 0;
            foreach (var item in violationsElement.EnumerateArray())
            {
                ReadViolation(item, index, renderingAgentIds, violations, errors);
                index++;
            }

            if (errors.Count > 0)
            {
                error = string.Join(" ", errors);
                return null;
            }

            return violations;
        }
    }

    private static void ReadViolation(
        JsonElement item,
        int index,
        IReadOnlyList<string> renderingAgentIds,
        List<VerificationViolation> violations,
        List<string> errors)
    {
        if (item.ValueKind != JsonValueKind.Object)
        {
            errors.Add($"violations[{index}] must be an object.");
            return;
        }

        var agentId = ReadString(item, "agentId");
        if (agentId is null)
        {
            errors.Add($"violations[{index}].agentId is required.");
            return;
        }

        var known = false;
        foreach (var candidate in renderingAgentIds)
        {
            if (string.Equals(candidate, agentId, StringComparison.Ordinal))
            {
                known = true;
                break;
            }
        }

        if (!known)
        {
            errors.Add($"violations[{index}].agentId '{agentId}' is not a rendering position of this step.");
            return;
        }

        var className = ReadString(item, "class");
        if (className is null)
        {
            errors.Add($"violations[{index}].class is required.");
            return;
        }

        if (!VerificationClasses.TryParse(className, out var parsedClass))
        {
            errors.Add(
                $"violations[{index}].class '{className}' is not one of: "
                + string.Join(", ", Enum.GetNames<VerificationClass>()) + ".");
            return;
        }

        var kindName = ReadString(item, "kind");
        if (kindName is null)
        {
            errors.Add($"violations[{index}].kind is required.");
            return;
        }

        var knownKind = false;
        foreach (var candidate in VerificationKinds.Model)
        {
            if (string.Equals(candidate, kindName, StringComparison.Ordinal))
            {
                knownKind = true;
                break;
            }
        }

        if (!knownKind)
        {
            errors.Add(
                $"violations[{index}].kind '{kindName}' is not one of: "
                + string.Join(", ", VerificationKinds.Model) + ".");
            return;
        }

        var evidence = ReadString(item, "evidence");
        if (string.IsNullOrWhiteSpace(evidence))
        {
            errors.Add($"violations[{index}].evidence is required (a short verbatim quote or one-line reason).");
            return;
        }

        // THE STAGING NEVER CONTRADICTS THE ACT (2026-12-07, session c645aadc step 8): the contract's "Staged:" clause is
        // a position/exposure statement, and a page that stages a different position is a contract contradiction. The
        // model reports the missed clause as a Commitment; promoting it to Staging lets the policy reject it (the
        // ordinary missed must-indlude stays AcceptWithDeviation). D-258 (2026-12-08, session a68df937 step 16): the
        // staging is several must-includes now, but only the short "Staged: <position>" clause starts with the marker;
        // the transition, control, body-naming and stay clauses do not, so a body-naming miss stays an ordinary
        // Commitment and cannot refuse an act whose position was staged.
        if (parsedClass == VerificationClass.Commitment
            && evidence.Contains("Staged:", StringComparison.OrdinalIgnoreCase))
        {
            parsedClass = VerificationClass.Staging;
        }

        // THE ENCOUNTER CONTINUES (D-238, 2026-12-08, session 1d4bfe43 step 21): the continuation clause is the beat's
        // continuity, not an ordinary missed must-include. Session step 21 cut back to the game-room card game and moved
        // the act to the guest room; the verifier reported the missed clause as a Commitment, the policy accepted it, and
        // the step committed. Promoting it to Continuity (RejectStep) makes the page repair instead of shipping.
        // D-307 (2026-12-11): the promotion is by the clause's "Continue:" PREFIX (the Staged: precedent), so the class is
        // reachable without the model quoting the whole sentence.
        if (parsedClass == VerificationClass.Commitment
            && evidence.Contains(ContractBuilder.ContinueClausePrefix, StringComparison.OrdinalIgnoreCase))
        {
            parsedClass = VerificationClass.Continuity;
        }

        violations.Add(new VerificationViolation(
            agentId,
            parsedClass,
            VerificationKinds.Evidence(kindName, evidence),
            ReadString(item, "renderQuote"),
            ReadString(item, "subjectAgentId"),
            ReadString(item, "stateQuote")));
    }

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
}
