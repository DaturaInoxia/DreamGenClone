using System.Text;
using System.Text.Json;

namespace DreamGenClone.Domain.RolePlay.Drama.Genesis;

/// <summary>
/// DATA-MODEL 7: parses the genesis LLM response into a <see cref="GenesisProposal"/>. It uses the non-throwing
/// <see cref="JsonDocument"/> reader path so malformed JSON is a value the client can repair, not an exception (Domain
/// code has no recovery catches). Unknown fields are ignored; wrong types become validation violations in
/// <see cref="GenesisProposalValidator"/>.
/// </summary>
public static class GenesisProposalParser
{
    public static GenesisProposal? Parse(string response, out string? error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(response))
        {
            error = "the response is empty.";
            return null;
        }

        var json = ExtractJsonObject(response);
        if (json.Length == 0 || json[0] != '{')
        {
            error = "the response is not a JSON object.";
            return null;
        }

        var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(json));
        if (!JsonDocument.TryParseValue(ref reader, out var document) || document is null)
        {
            error = "the response is not valid JSON.";
            return null;
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                error = "the response must be a JSON object.";
                return null;
            }

            var errors = new List<string>();
            var origins = ReadOrigins(root, errors);
            var backstory = ReadBackstory(root, errors);
            var couples = ReadCouples(root, errors);
            var arrangement = ReadArrangement(root);
            var climate = ReadString(root, "climate");

            if (errors.Count > 0)
            {
                error = string.Join(" ", errors);
                return null;
            }

            return new GenesisProposal(origins, backstory, couples, arrangement, climate);
        }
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

    private static IReadOnlyList<GenesisProposalOrigin>? ReadOrigins(JsonElement root, List<string> errors)
    {
        if (!root.TryGetProperty("origins", out var value))
        {
            return null;
        }

        if (value.ValueKind != JsonValueKind.Array)
        {
            errors.Add("origins must be an array.");
            return null;
        }

        var result = new List<GenesisProposalOrigin>();
        var index = 0;
        foreach (var item in value.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                errors.Add($"origins[{index}] must be an object.");
                index++;
                continue;
            }

            result.Add(new GenesisProposalOrigin(
                ReadRequiredString(item, "a"),
                ReadRequiredString(item, "b"),
                ReadRequiredString(item, "originTypeId"),
                ReadString(item, "rationale")));
            index++;
        }

        return result;
    }

    private static IReadOnlyList<GenesisProposalBackstory>? ReadBackstory(JsonElement root, List<string> errors)
    {
        if (!root.TryGetProperty("backstory", out var value))
        {
            return null;
        }

        if (value.ValueKind != JsonValueKind.Array)
        {
            errors.Add("backstory must be an array.");
            return null;
        }

        var result = new List<GenesisProposalBackstory>();
        var index = 0;
        foreach (var item in value.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                errors.Add($"backstory[{index}] must be an object.");
                index++;
                continue;
            }

            SortedDictionary<string, object>? args = null;
            if (item.TryGetProperty("args", out var argsValue) && argsValue.ValueKind == JsonValueKind.Object)
            {
                args = ReadArgs(argsValue, "backstory[" + index + "].args", errors);
            }

            result.Add(new GenesisProposalBackstory(
                ReadRequiredString(item, "factTypeId"),
                args!,
                ReadString(item, "rationale")));
            index++;
        }

        return result;
    }

    private static IReadOnlyList<GenesisProposalCouple>? ReadCouples(JsonElement root, List<string> errors)
    {
        if (!root.TryGetProperty("couples", out var value))
        {
            return null;
        }

        if (value.ValueKind != JsonValueKind.Array)
        {
            errors.Add("couples must be an array.");
            return null;
        }

        var result = new List<GenesisProposalCouple>();
        var index = 0;
        foreach (var item in value.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                errors.Add($"couples[{index}] must be an object.");
                index++;
                continue;
            }

            result.Add(new GenesisProposalCouple(
                ReadRequiredString(item, "a"),
                ReadRequiredString(item, "b"),
                ReadRequiredString(item, "type"),
                ReadString(item, "rationale")));
            index++;
        }

        return result;
    }

    private static GenesisProposalArrangement? ReadArrangement(JsonElement root)
    {
        if (!root.TryGetProperty("arrangement", out var value) || value.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        return new GenesisProposalArrangement(
            ReadRequiredString(value, "id"),
            ReadString(value, "rationale"));
    }

    private static SortedDictionary<string, object> ReadArgs(JsonElement args, string field, List<string> errors)
    {
        var result = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var property in args.EnumerateObject())
        {
            switch (property.Value.ValueKind)
            {
                case JsonValueKind.String:
                    result[property.Name] = property.Value.GetString()!;
                    break;
                case JsonValueKind.Number:
                    result[property.Name] = property.Value.GetDecimal();
                    break;
                case JsonValueKind.True:
                    result[property.Name] = true;
                    break;
                case JsonValueKind.False:
                    result[property.Name] = false;
                    break;
                default:
                    errors.Add($"{field}.{property.Name} must be a string, number, or boolean.");
                    break;
            }
        }

        return result;
    }

    private static string ReadRequiredString(JsonElement element, string name)
    {
        var value = ReadString(element, name);
        if (value is null)
        {
            return string.Empty;
        }

        return value;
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

