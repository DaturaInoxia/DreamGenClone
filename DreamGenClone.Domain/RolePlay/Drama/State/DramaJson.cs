using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace DreamGenClone.Domain.RolePlay.Drama.State;

/// <summary>
/// B-170 DATA-MODEL section 0: the single shared JSON options for canonical Drama serialization — camelCase, no
/// indentation, enums as strings. Dictionary key order is owned by the state types (<c>SortedDictionary</c> with an
/// ordinal comparer), not by these options, so the state hash is independent of insertion order.
/// </summary>
public static class DramaJson
{
    public static readonly JsonSerializerOptions Options = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false,
            DictionaryKeyPolicy = null,
        };

        options.Converters.Add(new JsonStringEnumConverter());

        // The public JsonSerializerOptions.GetTypeInfo requires an explicit resolver; the reflection resolver is what the
        // serializer already uses implicitly, so this only makes the metadata readable (the serialized output is unchanged).
        options.TypeInfoResolver = new DefaultJsonTypeInfoResolver();
        return options;
    }
}
