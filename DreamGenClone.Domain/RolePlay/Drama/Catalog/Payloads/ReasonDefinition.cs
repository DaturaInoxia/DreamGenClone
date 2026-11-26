namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>B-170 DATA-MODEL 3.2 <c>ReasonDefinition.progress</c>.</summary>
public sealed record ReasonProgress(string FactTypeId, string? Condition, string Amount);

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>ReasonDefinition</c>: a reason to transgress. CEL fields are the source text.
/// <para>
/// 2026-11-23: <c>crossingSupport</c> is REMOVED (operator decision). No engine code ever read it — the crossing checks
/// read the state dimensions through the resistance gate — so it was a dead config field that only made the editor and
/// the payloads claim a mechanism the engine did not have.
/// </para>
/// </summary>
public sealed record ReasonDefinition(
    string SubjectRole,
    string Entry,
    string Exit,
    IReadOnlyList<ReasonProgress> Progress,
    string? DriftPerHour);
