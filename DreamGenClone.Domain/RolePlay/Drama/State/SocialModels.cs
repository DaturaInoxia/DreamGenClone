using System.Text.Json.Serialization;

namespace DreamGenClone.Domain.RolePlay.Drama.State;

/// <summary>B-170 DATA-MODEL section 4: who drives an agent (the engine auto-plays it, or the operator controls it).</summary>
public enum AgentControl
{
    Engine,
    Operator,
}

/// <summary>B-170 DATA-MODEL section 4.1: one agent's runtime state.</summary>
public sealed record AgentRuntime(
    string AgentId,
    string Role,
    AgentControl Control,
    bool Principal,
    string DisplayName,
    string? CharacterDefinitionId,
    string? LocationId,
    SortedDictionary<string, decimal> Dims,
    SortedDictionary<string, string> Enums,
    IReadOnlyList<string> Desires,
    IReadOnlyList<string> Fantasies,
    IReadOnlyList<Limit> Limits,
    IReadOnlyList<string> Attractions,
    IReadOnlyList<string> TraitTags);

/// <summary>A hard or soft limit (DATA-MODEL 4.1: <c>limits: { tag, hard }[]</c>).</summary>
public sealed record Limit(string Tag, bool Hard);

/// <summary>B-170 DATA-MODEL section 4.2: directed dyad dimensions (symmetric dims under the ordinal-sorted key).</summary>
public sealed record DyadRuntime(
    string A,
    string B,
    string? OriginTypeId,
    SortedDictionary<string, decimal> Dims);

/// <summary>B-170 DATA-MODEL section 4.2 / B-193 section 3.3: the couple between two agents.</summary>
public sealed record CoupleRuntime(
    string A,
    string B,
    string Type,
    decimal Frequency,
    decimal Variety,
    decimal InitiativeBalance,
    SortedDictionary<string, decimal> Satisfaction);

/// <summary>B-170 DATA-MODEL section 4.3: a reason track per agent.</summary>
public sealed record ReasonTrack(
    string AgentId,
    string ReasonId,
    decimal Progress,
    bool Active);

/// <summary>B-170 DATA-MODEL section 4.3 / D-514: a truth-valued belief (level 0..2) with optional concrete evidence.</summary>
public sealed record Belief(
    string HolderId,
    string PropositionKey,
    bool BelievedValue,
    decimal Confidence,
    int Level,
    string? AboutAgentId,
    string Pretence,
    string? SourceFactId,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? Evidence = null);

/// <summary>B-170 DATA-MODEL section 4.3: a descriptive arc instance (never read by selection).</summary>
public sealed record ArcInstance(
    string InstanceId,
    string RecognizerId,
    SortedDictionary<string, string> Bindings,
    int Episode,
    SortedDictionary<string, string> Milestones,
    string? Basin);
