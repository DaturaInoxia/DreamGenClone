using System.Globalization;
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

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>Storylet.contract</c>.
/// <para>
/// <b><c>MustIncludeByRung</c> (added 2026-11-19, iteration 7).</b> Instructions that are correct at rung 2 can be WRONG at
/// rung 4: a ladder rung whose contract said "barely touching lips" was written at a tender register even when the
/// intensity rung was 4, because the writer follows the specific clause over the rung directive (measured on seeds
/// 20261118 and 7: rung 4, zero explicit terms). A storylet whose band spans several registers therefore declares its
/// must-include instructions PER RUNG, keyed by the resolved rung, and the contract builder uses the set for the rung it
/// actually renders at. <see cref="MustInclude"/> stays the fallback for a rung with no declared set, so a storylet that
/// does not declare any (every non-ladder family) behaves exactly as before.
/// </para>
/// </summary>
public sealed record StoryletContract(
    IReadOnlyList<string> MustInclude,
    IReadOnlyList<string> MustNot,
    string StopCondition,
    IReadOnlyList<CovertAction> CovertActions,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyDictionary<int, IReadOnlyList<string>>? MustIncludeByRung = null);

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
/// The values <see cref="Storylet.Relocation"/> accepts (added 2026-11-19). A relocation names a destination POLICY
/// rather than a place id, because the place is scenario data and a <c>Global</c> storylet (the escalation ladder) is
/// shared by every scenario: the ladder cannot name <c>guest-room</c> without becoming wrong in a scenario that has no
/// guest room.
/// <para>
/// <c>private</c>: the scene is the scenario's most private declared place
/// (<see cref="DreamGenClone.Domain.RolePlay.Drama.World.LocationMap.MostPrivate"/>), and the beat itself moves its
/// bound roles there (ARCHITECTURE-V2 section 16.1 rules 2-3). The plan records them as arrived, the committer applies the
/// movement with the beat, and the contract stages the walk, so the relocation is a visible event rather than a teleport.
/// </para>
/// </summary>
public static class StoryletRelocations
{
    /// <summary>The scene is the scenario's most private place and the beat takes its bound roles there.</summary>
    public const string Private = "private";
}

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>Storylet</c>: a situation. CEL fields are the source text (<c>string</c>).
/// <para>
/// <c>Interest</c> is a CEL expression evaluated per candidate under that candidate's role bindings. It accepts either
/// form in payload JSON: a number (<c>"interest": 8</c>, the constant form every non-ladder family keeps) or a string
/// (<c>"interest": "8 + (agent(wife).need.intimacy - 50) / 2"</c>). Both are normalised to the CEL source text, so the
/// constant form remains a valid (literal) expression everywhere.
/// </para>
/// <para>
/// <c>Location</c> is the optional declared scene (ARCHITECTURE-V2 section 16.1 rule 2): one of the scenario's
/// <c>locations</c>. Absent means the beat happens where its initiator is; a declared id the scenario does not define is
/// a named <c>DRAMA-CFG-002</c> failure, never a fallback. It is ignored when absent in serialized form, so an entry
/// without a declaration keeps the payload shape it had before the amendment.
/// </para>
/// <para>
/// <c>Relocation</c> is the optional declared destination POLICY (added 2026-11-19; see
/// <see cref="StoryletRelocations"/>): <c>"private"</c> means the beat happens in the scenario's most private declared
/// place and the beat itself takes its bound roles there. It is the scenario-relative form of <c>Location</c> for
/// content that is shared by every scenario, and it is mutually exclusive with <c>Location</c> (one beat has one
/// declared destination). Absent in serialized form when not declared, so an entry without one keeps its payload shape.
/// </para>
/// </summary>
public sealed record Storylet(
    StoryletInitiator Initiator,
    StoryletIntention? Intention,
    IReadOnlyList<StoryletRole> Roles,
    string Preconditions,
    [property: JsonConverter(typeof(StoryletInterestJsonConverter))]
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
    IReadOnlyList<string>? ClosesBasins,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? Location = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? Relocation = null,
    /// <summary>
    /// The beat's intimacy is exclusively between its two rendering roles (added 2026-11-19, iteration 7). The contract
    /// builder then names the pair in every rendering position's must-include ("in this beat the two are Becky and
    /// Dean"), so the writer cannot hand one of the parts to another present character. Measured defect: the ladder's
    /// rung bound <c>other</c> to Dean, the prose made the husband the lover, and the engine still committed the rung's
    /// fact. It is the prose-side half of that fix; the reconciler's pair rule (a fact for the staged pair only) is the
    /// state-side half.
    /// </summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    bool? ExclusivePair = null);

/// <summary>
/// W7 Option A payload converter for <see cref="Storylet.Interest"/>: accepts the constant form (a JSON number) or the
/// CEL form (a JSON string) and normalises both to CEL source text. A number is written back as a string so the
/// canonical payload never changes shape between the two authored forms. <see cref="Storylet.Interest"/> is the only
/// place this applies; every other CEL field is string-only.
/// </summary>
public sealed class StoryletInterestJsonConverter : JsonConverter<string>
{
    public override string Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return reader.TokenType switch
        {
            JsonTokenType.String when !string.IsNullOrWhiteSpace(reader.GetString())
                => reader.GetString()!,
            JsonTokenType.Number
                => reader.GetDecimal().ToString(CultureInfo.InvariantCulture),
            JsonTokenType.String
                => throw new JsonException("Storylet.interest must be a non-empty CEL expression or a number."),
            _ => throw new JsonException(
                $"Storylet.interest must be a number or a CEL expression string; found {reader.TokenType}."),
        };
    }

    public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options)
        => writer.WriteStringValue(value);
}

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
