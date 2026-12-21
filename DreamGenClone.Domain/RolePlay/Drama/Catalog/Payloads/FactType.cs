namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>FactType.args</c>: one named, typed argument of a fact.
/// <para>
/// B1b (D-161, 2026-12-02): <see cref="Values"/> declares the authored set a <see cref="FactArgType.Tag"/> may hold. It is
/// nullable and omitted from the payload when absent, so every existing fact type keeps its exact shape. The set exists
/// because a Tag with no vocabulary drifts: <c>intention.horizon</c> was documented <c>this-beat</c>/<c>next-beat</c> and
/// the extractor wrote <c>tonight</c>, <c>now</c> and <c>immediate</c> in the same session.
/// </para>
/// </summary>
public sealed record FactArg(
    string Name,
    FactArgType Type,
    bool Required,
    [property: System.Text.Json.Serialization.JsonIgnore(
        Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<string>? Values = null);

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
/// <para>
/// <b><c>GenesisProposable</c> (GENESIS-PROPOSABLE, 2026-11-24).</b> Genesis may propose only the fact types that describe
/// a character's HISTORY — how a man comes across, what the marriage has been like, what she has wanted — never the
/// engine's own bookkeeping (<c>lovers-before</c>, <c>theme-window</c>, <c>theme-ignited</c>, <c>betrayal-act</c>,
/// <c>group-scene</c>, <c>facade-*</c>, …) and never an in-scene event the extraction model or a storylet writes. The
/// flag defaults to false, so every engine-written and every in-scene type is filtered out of the proposal surface
/// without an edit; the handful of history types opt in where they are generated. The serializer omits a false value, so
/// the 137 existing payloads that do not opt in keep their exact shape. <c>PayloadSchemaValidator</c> refuses a
/// proposable type that names no character (no Agent argument <c>a</c> or <c>b</c>) or that declares a presence effect:
/// history does not move anybody.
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
    PresenceEffect? PresenceEffect = null,
    [property: System.Text.Json.Serialization.JsonIgnore(
        Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    bool GenesisProposable = false);
