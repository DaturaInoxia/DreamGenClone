using System.Text.Json;
using System.Text.Json.Serialization;

namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>BoundaryRule.scope</c>: <c>Global | { scenario: string } | { character: string }</c>.
/// </summary>
[JsonConverter(typeof(BoundaryScopeJsonConverter))]
public abstract record BoundaryScope;

/// <summary>The rule applies everywhere.</summary>
public sealed record GlobalBoundaryScope() : BoundaryScope;

/// <summary>The rule applies to one scenario.</summary>
public sealed record ScenarioBoundaryScope(string Scenario) : BoundaryScope;

/// <summary>The rule applies to one character.</summary>
public sealed record CharacterBoundaryScope(string Character) : BoundaryScope;

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>BoundaryRule</c>: a hard content boundary (always a filter, never a weight — I-06).
/// Exactly the field matching <see cref="BoundaryRule.Kind"/> is present.
/// <para>
/// <b>BOUNDARY-PROSE (2026-11-22).</b> A rule's <see cref="Tags"/> filter storylets at selection, but they say nothing
/// about the prose a writer renders. The two optional fields below are the rule's PROSE half, and every surface reads
/// them from this one payload: <see cref="Clause"/> is the must-not clause the contract states in words, and
/// <see cref="Lexicon"/> is the concrete term/phrase list the deterministic verifier and the extraction gate match.
/// A lexicon is no longer tied to <see cref="BoundaryKind.Lexicon"/>: a Tag rule may carry one too, so the tag filter and
/// the prose filter are the same rule instead of two unrelated mechanisms.
/// </para>
/// </summary>
/// <param name="Clause">
/// The prohibition in concrete words a writer and a verifier can act on, e.g. "any contact or kiss between two men; a
/// man's mouth on another man's mouth or body". Null for a rule that has no prose half (a pure tag/predicate filter).
/// </param>
/// <param name="Sex">
/// The PAIR constraint the rule's lexicon terms are judged under: <c>"same"</c> means a term only violates the rule when
/// it joins two participants of the same sex (the no-same-sex rule); <c>"opposite"</c> is its mirror; null means the term
/// is forbidden wherever it occurs (the pre-existing lexicon behaviour). The matcher is
/// <c>BoundaryProseMatcher</c>; the participants' sexes come from the session's cast roles (<c>BoundarySexes</c>).
/// </param>
public sealed record BoundaryRule(
    BoundaryScope Scope,
    BoundaryKind Kind,
    IReadOnlyList<string>? Tags,
    string? Predicate,
    IReadOnlyList<string>? Lexicon,
    string? Clause = null,
    string? Sex = null)
{
    /// <summary>The <see cref="Sex"/> value for a same-sex pair constraint.</summary>
    public const string SameSex = "same";

    /// <summary>The <see cref="Sex"/> value for an opposite-sex pair constraint.</summary>
    public const string OppositeSex = "opposite";
}

/// <summary>Shape-based JSON converter for the <see cref="BoundaryScope"/> union.</summary>
public sealed class BoundaryScopeJsonConverter : JsonConverter<BoundaryScope>
{
    public override BoundaryScope Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.String:
                return reader.GetString() switch
                {
                    "Global" => new GlobalBoundaryScope(),
                    var other => throw new JsonException($"Unknown boundary scope '{other}'. Expected 'Global' or an object."),
                };
            case JsonTokenType.StartObject:
                return ReadObjectScope(ref reader);
            default:
                throw new JsonException("Boundary scope must be 'Global' or an object with 'scenario' or 'character'.");
        }
    }

    public override void Write(Utf8JsonWriter writer, BoundaryScope value, JsonSerializerOptions options)
    {
        switch (value)
        {
            case GlobalBoundaryScope:
                writer.WriteStringValue("Global");
                break;
            case ScenarioBoundaryScope scenario:
                writer.WriteStartObject();
                writer.WriteString("scenario", scenario.Scenario);
                writer.WriteEndObject();
                break;
            case CharacterBoundaryScope character:
                writer.WriteStartObject();
                writer.WriteString("character", character.Character);
                writer.WriteEndObject();
                break;
            default:
                throw new JsonException($"Unknown boundary scope type '{value.GetType().Name}'.");
        }
    }

    private static BoundaryScope ReadObjectScope(ref Utf8JsonReader reader)
    {
        string? scenario = null;
        string? character = null;
        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.EndObject)
            {
                if (scenario is not null && character is not null)
                {
                    throw new JsonException("Boundary scope object must have exactly one of 'scenario' or 'character'.");
                }

                if (scenario is not null)
                {
                    return new ScenarioBoundaryScope(scenario);
                }

                if (character is not null)
                {
                    return new CharacterBoundaryScope(character);
                }

                throw new JsonException("Boundary scope object requires 'scenario' or 'character'.");
            }

            if (reader.TokenType != JsonTokenType.PropertyName)
            {
                continue;
            }

            switch (reader.GetString())
            {
                case "scenario":
                    reader.Read();
                    scenario = ReadStringValue(ref reader, "scenario");
                    break;
                case "character":
                    reader.Read();
                    character = ReadStringValue(ref reader, "character");
                    break;
            }
        }

        throw new JsonException("Unterminated boundary scope object.");
    }

    private static string ReadStringValue(ref Utf8JsonReader reader, string property)
    {
        if (reader.TokenType != JsonTokenType.String)
        {
            throw new JsonException($"Boundary scope '{property}' must be a string.");
        }

        var value = reader.GetString();
        if (value is null)
        {
            throw new JsonException($"Boundary scope '{property}' must be a string.");
        }

        return value;
    }
}
