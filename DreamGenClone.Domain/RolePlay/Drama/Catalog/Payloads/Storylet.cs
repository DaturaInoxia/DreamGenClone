using System.Text.Json;
using System.Text.Json.Serialization;

namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>Storylet.initiator</c>: <c>{ role: string } | { world: true }</c>. Exactly one of
/// <c>Role</c> (a character initiator) or <c>World == true</c> is present; <c>world: false</c> is invalid.
/// </summary>
public sealed record StoryletInitiator(string? Role, bool? World);

/// <summary>B-170 DATA-MODEL 3.2 <c>Storylet.intention</c> (required unless the initiator is <c>World</c>).</summary>
public sealed record StoryletIntention(string Predicate, string Strength);

/// <summary>B-170 DATA-MODEL 3.2 <c>Storylet.roles</c>.</summary>
public sealed record StoryletRole(string Name, string Eligibility, bool Renders, int Order);

/// <summary>B-170 DATA-MODEL 3.2 <c>Storylet.checks[].outcomes[].contract</c>.</summary>
public sealed record OutcomeContract(IReadOnlyList<string> MustInclude, IReadOnlyList<string> MustNot);

/// <summary>B-170 DATA-MODEL 3.2 <c>Storylet.checks[].outcomes</c>.</summary>
public sealed record StoryletOutcome(string Id, IReadOnlyList<string> Effects, OutcomeContract Contract, bool EndsEncounter);

/// <summary>B-170 DATA-MODEL 3.2 <c>Storylet.checks</c>.</summary>
public sealed record StoryletCheck(string Id, OutcomeClass Class, string SubjectRole, string Propensity, IReadOnlyList<StoryletOutcome> Outcomes);

/// <summary>B-170 DATA-MODEL 3.2 <c>Storylet.contract.covertActions[].noticing</c>.</summary>
public sealed record Noticing(string Observer, string Propensity);

/// <summary>B-170 DATA-MODEL 3.2 <c>Storylet.contract.covertActions</c>.</summary>
public sealed record CovertAction(string Id, string ActorRole, string Description, IReadOnlyList<Noticing> Noticing);

/// <summary>B-170 DATA-MODEL 3.2 <c>Storylet.contract</c>.</summary>
public sealed record StoryletContract(
    IReadOnlyList<string> MustInclude,
    IReadOnlyList<string> MustNot,
    string StopCondition,
    IReadOnlyList<CovertAction> CovertActions);

/// <summary>B-170 DATA-MODEL 3.2 <c>Storylet.cooldown.scope</c>: <c>Storylet | Binding | { tag: string }</c>.</summary>
[JsonConverter(typeof(CooldownScopeJsonConverter))]
public abstract record CooldownScope;

/// <summary>Suppress the storylet globally.</summary>
public sealed record StoryletScope() : CooldownScope;

/// <summary>Suppress the storylet for the current role binding.</summary>
public sealed record BindingScope() : CooldownScope;

/// <summary>Suppress every storylet sharing a tag.</summary>
public sealed record TagScope(string Tag) : CooldownScope;

/// <summary>B-170 DATA-MODEL 3.2 <c>Storylet.cooldown</c> (at least one of <c>minutes</c> / <c>steps</c>).</summary>
public sealed record StoryletCooldown(int? Minutes, int? Steps, CooldownScope Scope);

/// <summary>B-170 DATA-MODEL 3.2 <c>Storylet.intensityBand</c>.</summary>
public sealed record IntensityBand(int Min, int Max);

/// <summary>B-170 DATA-MODEL 3.2 <c>Storylet.milestones</c>.</summary>
public sealed record StoryletMilestone(string RecognizerId, string MilestoneId, string? OnOutcome);

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>Storylet</c>: a situation. CEL fields are the source text (<c>string</c>).
/// </summary>
public sealed record Storylet(
    StoryletInitiator Initiator,
    StoryletIntention? Intention,
    IReadOnlyList<StoryletRole> Roles,
    string Preconditions,
    string Interest,
    IReadOnlyList<string> Tags,
    IReadOnlyList<StoryletCheck> Checks,
    IReadOnlyList<string> Effects,
    StoryletContract Contract,
    string Tempo,
    MinuteRange Duration,
    MinuteRange Gap,
    IntensityBand IntensityBand,
    StoryletCooldown Cooldown,
    IReadOnlyList<StoryletMilestone> Milestones,
    IReadOnlyList<string>? ClosesBasins);

/// <summary>Shape-based JSON converter for the <see cref="CooldownScope"/> union.</summary>
public sealed class CooldownScopeJsonConverter : JsonConverter<CooldownScope>
{
    public override CooldownScope Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return reader.TokenType switch
        {
            JsonTokenType.String => reader.GetString() switch
            {
                "Storylet" => new StoryletScope(),
                "Binding" => new BindingScope(),
                var other => throw new JsonException($"Unknown cooldown scope '{other}'. Expected 'Storylet', 'Binding', or an object with 'tag'."),
            },
            JsonTokenType.StartObject => ReadTagScope(ref reader),
            _ => throw new JsonException("Cooldown scope must be 'Storylet', 'Binding', or an object with 'tag'."),
        };
    }

    public override void Write(Utf8JsonWriter writer, CooldownScope value, JsonSerializerOptions options)
    {
        switch (value)
        {
            case StoryletScope:
                writer.WriteStringValue("Storylet");
                break;
            case BindingScope:
                writer.WriteStringValue("Binding");
                break;
            case TagScope tag:
                writer.WriteStartObject();
                writer.WriteString("tag", tag.Tag);
                writer.WriteEndObject();
                break;
            default:
                throw new JsonException($"Unknown cooldown scope type '{value.GetType().Name}'.");
        }
    }

    private static TagScope ReadTagScope(ref Utf8JsonReader reader)
    {
        string? tag = null;
        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.EndObject)
            {
                if (tag is null)
                {
                    throw new JsonException("Cooldown tag scope requires a 'tag' string.");
                }

                return new TagScope(tag);
            }

            if (reader.TokenType == JsonTokenType.PropertyName && reader.GetString() == "tag")
            {
                reader.Read();
                if (reader.TokenType != JsonTokenType.String)
                {
                    throw new JsonException("Cooldown tag scope 'tag' must be a string.");
                }

                tag = reader.GetString();
            }
        }

        throw new JsonException("Unterminated cooldown tag scope object.");
    }
}
