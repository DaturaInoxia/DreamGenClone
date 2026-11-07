namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>B-170 DATA-MODEL 3.2 <c>FactType.args</c>: one named, typed argument of a fact.</summary>
public sealed record FactArg(string Name, FactArgType Type, bool Required);

/// <summary>B-170 DATA-MODEL 3.2 <c>FactType.influence</c>: effects applied only to a named perceiver.</summary>
public sealed record FactInfluence(string Perceiver, IReadOnlyList<string> Effects);

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>FactType</c>: a fact schema, its effects, and its perceiver-scoped influence.
/// CEL fields are the source text (<c>string</c>).
/// </summary>
public sealed record FactType(
    FactCategory Category,
    OutcomeClass? OutcomeClass,
    IReadOnlyList<FactArg> Args,
    IReadOnlyList<string> Effects,
    IReadOnlyList<FactInfluence> Influence,
    bool MilestoneCandidate,
    string ExtractionHint);
