using DreamGenClone.Domain.RolePlay.Drama;

namespace DreamGenClone.Application.RolePlay.Drama;

/// <summary>B-170 DATA-MODEL section 2.1: a catalog version's lifecycle status.</summary>
public enum DramaCatalogStatus
{
    Active,
    Retired,
}

/// <summary>B-170 DATA-MODEL section 2.1: who authored a catalog version.</summary>
public enum DramaCatalogOrigin
{
    ContentPack,
    Operator,
}

/// <summary>
/// B-170 DATA-MODEL section 2.1: one immutable catalog version. The primary key is
/// (<see cref="Kind"/>, <see cref="EntryId"/>, <see cref="Version"/>); a version is never mutated —
/// editing writes <c>Version + 1</c> with <see cref="DramaCatalogOrigin.Operator"/>.
/// </summary>
public sealed record DramaCatalogEntry(
    string Kind,
    string EntryId,
    int Version,
    string Scope,
    DramaCatalogStatus Status,
    DramaCatalogOrigin Origin,
    string? PackVersion,
    string Title,
    string Description,
    string SourceJson,
    string PayloadJson,
    string PayloadHash,
    DateTime CreatedUtc,
    string CreatedBy);

/// <summary>B-170 DATA-MODEL section 2.1 seeder rule (R-5) outcome.</summary>
public enum DramaSeedOutcome
{
    /// <summary><c>(Kind, EntryId)</c> was absent; a version 1 row was inserted.</summary>
    Inserted,
    /// <summary>Current was <c>ContentPack</c> with a different <c>PayloadHash</c>; a new version was inserted.</summary>
    Upgraded,
    /// <summary>Current was <c>ContentPack</c> with the same <c>PayloadHash</c>; nothing changed.</summary>
    Unchanged,
    /// <summary>Current was <c>Operator</c>; the pack entry was skipped and must be reported.</summary>
    SkippedOperatorEdited,
}

/// <summary>The outcome of a seeder attempt plus the entry it refers to (new, current, or skipped).</summary>
public sealed record DramaSeedResult(DramaSeedOutcome Outcome, DramaCatalogEntry? Entry);

/// <summary>B-170 DATA-MODEL section 2.2: content-pack bookkeeping, one row for <c>drama-core</c>.</summary>
public sealed record DramaContentPackState(
    string PackId,
    string PackVersion,
    string PackHash,
    DateTime AppliedUtc,
    string ReportJson);

/// <summary>
/// B-170 DATA-MODEL section 2.1: persistence for <c>DramaCatalogEntries</c>. Implemented by
/// <c>DramaCatalogStore</c> in the Infrastructure layer; the seeder (T-S2-15) and resolver (T-S2-16)
/// consume this port.
/// </summary>
public interface IDramaCatalogStore
{
    /// <summary>
    /// The highest version of <c>(Kind, EntryId)</c>, or <c>null</c> when absent. The returned entry is
    /// usable for a new session only when its <see cref="DramaCatalogEntry.Status"/> is
    /// <see cref="DramaCatalogStatus.Active"/>.
    /// </summary>
    Task<DramaCatalogEntry?> GetCurrentAsync(string kind, string entryId, CancellationToken cancellationToken = default);

    /// <summary>Every version of <c>(Kind, EntryId)</c>, oldest first.</summary>
    Task<IReadOnlyList<DramaCatalogEntry>> GetHistoryAsync(string kind, string entryId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Operator edit: writes a new immutable version with <see cref="DramaCatalogOrigin.Operator"/> and
    /// <see cref="DramaCatalogStatus.Active"/>. When <c>(Kind, EntryId)</c> is absent this creates version 1;
    /// otherwise it writes <c>current.Version + 1</c>. <paramref name="newContent"/> supplies only
    /// <c>Kind</c>, <c>EntryId</c>, <c>Scope</c>, <c>Title</c>, <c>Description</c>, <c>SourceJson</c>,
    /// <c>PayloadJson</c>, and <c>PayloadHash</c>; every versioning column is recomputed by the store.
    /// </summary>
    Task<DramaCatalogEntry> EditAsync(DramaCatalogEntry newContent, CancellationToken cancellationToken = default);

    /// <summary>
    /// Operator retire: writes a new version with <see cref="DramaCatalogStatus.Retired"/> copying the
    /// current payload. Throws <see cref="DramaConfigurationException"/> (<c>DRAMA-CFG-001</c>) when
    /// <c>(Kind, EntryId)</c> is absent; is a no-op when the current version is already retired.
    /// </summary>
    Task<DramaCatalogEntry> RetireAsync(string kind, string entryId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Scope query over the <c>(Kind, Scope, Status)</c> index. When <paramref name="status"/> is omitted it
    /// returns every version for the scope; results are ordered by <c>EntryId</c> then <c>Version</c>
    /// descending.
    /// </summary>
    Task<IReadOnlyList<DramaCatalogEntry>> QueryAsync(
        string kind,
        string scope,
        DramaCatalogStatus? status = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Seeder rule R-5 (DATA-MODEL 2.1): insert when <c>(Kind, EntryId)</c> is absent; insert a new version
    /// when the current version is <see cref="DramaCatalogOrigin.ContentPack"/> and the
    /// <c>PayloadHash</c> differs; skip and report when the current version is
    /// <see cref="DramaCatalogOrigin.Operator"/>. The seeder never updates or deletes rows.
    /// </summary>
    Task<DramaSeedResult> SeedAsync(DramaCatalogEntry packEntry, CancellationToken cancellationToken = default);
}
