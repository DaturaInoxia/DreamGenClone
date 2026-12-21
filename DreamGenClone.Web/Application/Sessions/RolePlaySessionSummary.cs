using System.Text.Json;
using System.Text.Json.Serialization;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Domain.RolePlay;

namespace DreamGenClone.Web.Application.Sessions;

/// <summary>
/// The list-page projection of a role-play session. It carries only what a session row renders:
/// identity, status, counts, and the small display summaries. The full interaction transcript is
/// counted but never materialized, so listing sessions stays cheap even when a few sessions hold
/// tens of megabytes of history.
/// </summary>
public sealed class RolePlaySessionSummary
{
    public string Id { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public RolePlayEngineKind EngineKind { get; set; } = RolePlayEngineKind.Legacy;

    public RolePlaySessionStatus Status { get; set; } = RolePlaySessionStatus.NotStarted;

    public string? ScenarioId { get; set; }

    public string PersonaName { get; set; } = "You";

    public string PersonaRole { get; set; } = "Unknown";

    public DateTime ModifiedAt { get; set; }

    public List<SessionThemeSelection> SessionThemeSelections { get; set; } = [];

    public List<RolePlayCharacterPerspective> CharacterPerspectives { get; set; } = [];

    /// <summary>
    /// Counted from the payload's <c>interactions</c> array without deserializing the interactions.
    /// </summary>
    [JsonPropertyName("interactions")]
    [JsonConverter(typeof(InteractionCountConverter))]
    public int InteractionCount { get; set; }

    /// <summary>
    /// Character roles are not stored on the session payload; they are rebuilt from the V2
    /// adaptive-state snapshot rows. Read through <see cref="ISessionService.GetRolePlaySessionSummariesAsync"/>.
    /// </summary>
    [JsonIgnore]
    public Dictionary<string, string> CharacterRoles { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Character encounter-profile ids, loaded from the V2 adaptive state. The persona profile is
    /// keyed <c>__persona__</c>.
    /// </summary>
    [JsonIgnore]
    public Dictionary<string, string> CharacterEncounterProfileIds { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

/// <summary>
/// Reads the length of a JSON array of objects without allocating anything for the elements.
/// </summary>
internal sealed class InteractionCountConverter : JsonConverter<int>
{
    public override int Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
        {
            return 0;
        }

        if (reader.TokenType != JsonTokenType.StartArray)
        {
            throw new JsonException($"Expected an array for the interactions payload but found {reader.TokenType}.");
        }

        var count = 0;
        var arrayDepth = reader.CurrentDepth;
        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.StartObject && reader.CurrentDepth == arrayDepth + 1)
            {
                count++;
            }
            else if (reader.TokenType == JsonTokenType.EndArray && reader.CurrentDepth == arrayDepth)
            {
                break;
            }
        }

        return count;
    }

    public override void Write(Utf8JsonWriter writer, int value, JsonSerializerOptions options)
        => writer.WriteNumberValue(value);
}
