namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>DimensionDefinition</c>: the declaration of one state path — its owner, type, bounds,
/// overflow behavior, and the validator scopes allowed to write it. Numeric fields are <c>decimal</c>.
/// </summary>
public sealed record DimensionDefinition(
    string Path,
    DimensionOwner Owner,
    DimensionType Type,
    decimal? Min,
    decimal? Max,
    int? Precision,
    IReadOnlyList<string>? EnumValues,
    bool? Symmetric,
    Overflow Overflow,
    IReadOnlyList<WriteContext> WritableBy,
    string Label,
    string Help,
    string Example);
