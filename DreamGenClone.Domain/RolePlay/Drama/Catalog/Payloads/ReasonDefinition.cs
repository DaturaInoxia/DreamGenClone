namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>B-170 DATA-MODEL 3.2 <c>ReasonDefinition.progress</c>.</summary>
public sealed record ReasonProgress(string FactTypeId, string? Condition, string Amount);

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>ReasonDefinition</c>: a reason to transgress. CEL fields are the source text.
/// </summary>
public sealed record ReasonDefinition(
    string SubjectRole,
    string Entry,
    string Exit,
    IReadOnlyList<ReasonProgress> Progress,
    string? DriftPerHour,
    string CrossingSupport);
