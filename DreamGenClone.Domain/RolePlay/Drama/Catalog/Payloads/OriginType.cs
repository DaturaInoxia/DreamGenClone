namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>B-170 DATA-MODEL 3.2 <c>OriginType.ranges</c>.</summary>
public sealed record OriginRanges(
    Range Access,
    Range Familiarity,
    Range Stakes,
    Range? TrustWithHusband,
    Range? ClosenessWithHusband,
    Range? Power);

/// <summary>B-170 DATA-MODEL 3.2 <c>OriginType.impliedRelations</c> (off-screen backstory people).</summary>
public sealed record ImpliedRelation(string Label, string Relation);

/// <summary>B-170 DATA-MODEL 3.2 <c>OriginType.backstoryFacts</c> (e.g. prior intimacy for 'her ex').</summary>
public sealed record BackstoryFact(string FactTypeId, SortedDictionary<string, object> Args);

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>OriginType</c>: a dyad origin (B-193 section 5).
/// </summary>
public sealed record OriginType(
    OriginRanges Ranges,
    IReadOnlyList<string> DiscoveryChannels,
    IReadOnlyList<ImpliedRelation> ImpliedRelations,
    IReadOnlyList<BackstoryFact> BackstoryFacts);
