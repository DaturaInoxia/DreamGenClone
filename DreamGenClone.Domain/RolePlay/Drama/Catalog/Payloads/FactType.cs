namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>B-170 DATA-MODEL 3.2 <c>FactType.args</c>: one named, typed argument of a fact.</summary>
public sealed record FactArg(string Name, FactArgType Type, bool Required);

/// <summary>B-170 DATA-MODEL 3.2 <c>FactType.influence</c>: effects applied only to a named perceiver.</summary>
public sealed record FactInfluence(string Perceiver, IReadOnlyList<string> Effects);

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>FactType</c>: a fact schema, its effects, and its perceiver-scoped influence.
/// CEL fields are the source text (<c>string</c>).
/// <para>
/// <see cref="Observability"/> is the amended 2026-11-10 field (ARCHITECTURE-V2 section 14): every fact type declares
/// whether it names an event prose can show (<see cref="FactObservability.Observable"/>) or a reading of a scene
/// (<see cref="FactObservability.Interpretive"/>). It is nullable with no default so a payload that omits it cannot
/// silently be classified by the enum's zero value: <c>PayloadSchemaValidator</c> requires it by name, and every
/// converter classifies its types explicitly.
/// </para>
/// <para>
/// <see cref="PresenceEffect"/> is the amended 2026-11-10 world-model field (ARCHITECTURE-V2 section 16.1 rule 4): a
/// presence fact type declares whether it moves, arrives or departs its <c>a</c>, so the committer applies the fact to
/// agent locations on the same path as a <c>MoveUpdate</c>. It is nullable and absent for types that move nobody;
/// <c>PayloadSchemaValidator</c> requires it to be coherent with the type's category and outcome class when it is
/// declared, and the serializer omits it when absent so an undeclared type's payload shape does not change.
/// </para>
/// </summary>
public sealed record FactType(
    FactCategory Category,
    FactObservability? Observability,
    OutcomeClass? OutcomeClass,
    IReadOnlyList<FactArg> Args,
    IReadOnlyList<string> Effects,
    IReadOnlyList<FactInfluence> Influence,
    bool MilestoneCandidate,
    string ExtractionHint,
    [property: System.Text.Json.Serialization.JsonIgnore(
        Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    PresenceEffect? PresenceEffect = null);
