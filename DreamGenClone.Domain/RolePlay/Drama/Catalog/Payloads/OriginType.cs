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
    IReadOnlyList<BackstoryFact> BackstoryFacts,
    /// <summary>
    /// D-619: the public, writer-facing one-line relationship note for a pair with this origin. The scene writer prompt
    /// renders the entry title plus this note; the technical Description above is never shown to the writer. Optional
    /// so existing payloads (and fixture construction sites) stay valid; a real session with a present origin pair and
    /// no note fails loudly at prompt build instead of falling back to the description.
    /// </summary>
    string? WriterNote = null);

/// <summary>
/// D-619: the writer-facing slice of one pinned <c>OriginType</c>: the entry's title and its authored public writer note.
/// Built by <c>DramaStepCatalogBuilder</c> from the pinned rows so <c>RelationshipContext</c> can render a relationship
/// section without ever reading the technical description or private state.
/// </summary>
public sealed record OriginWriterNote(string Id, string Title, string? WriterNote);
