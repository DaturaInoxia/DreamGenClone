namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>DriftRule</c>: a time-based effect applied per elapsed clock hour. CEL fields are the
/// source text.
/// </summary>
public sealed record DriftRule(
    DriftOwner Owner,
    string Applies,
    IReadOnlyList<string> PerHour);
