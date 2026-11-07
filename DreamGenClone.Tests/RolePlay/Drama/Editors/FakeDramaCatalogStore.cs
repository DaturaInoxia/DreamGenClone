using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;

namespace DreamGenClone.Tests.RolePlay.Drama.Editors;

/// <summary>
/// In-memory <see cref="IDramaCatalogStore"/> that follows the SQLite store's versioning rules: history is ordered by
/// version, a current version is the highest version of an entry in its scope, and <see cref="EditAsync"/> appends
/// <c>current.Version + 1</c> with origin <c>Operator</c> while leaving every existing row untouched.
/// </summary>
internal sealed class FakeDramaCatalogStore : IDramaCatalogStore
{
    private static readonly DateTime Clock = new(2026, 11, 4, 0, 0, 0, DateTimeKind.Utc);

    private readonly List<DramaCatalogEntry> _entries = [];

    public void Add(DramaCatalogEntry entry) => _entries.Add(entry);

    /// <summary>Appends the next version of an entry with test provenance and the canonical payload as its hash.</summary>
    public DramaCatalogEntry AddCurrent(
        string kind,
        string entryId,
        string scope,
        string payloadJson,
        string title = "Test entry",
        DramaCatalogOrigin origin = DramaCatalogOrigin.ContentPack)
    {
        var version = NextVersion(kind, entryId, scope);
        var packVersion = origin == DramaCatalogOrigin.ContentPack ? "1.0" : null;
        var createdBy = origin == DramaCatalogOrigin.ContentPack ? "seeder:1.0" : "operator";
        var entry = new DramaCatalogEntry(
            kind,
            entryId,
            version,
            scope,
            DramaCatalogStatus.Active,
            origin,
            packVersion,
            title,
            "Test entry.",
            "[{\"type\":\"generated\",\"ref\":\"editor-test\"}]",
            payloadJson,
            ContentPackFormat.Sha256Hex(payloadJson),
            Clock.AddMinutes(version),
            createdBy);
        _entries.Add(entry);
        return entry;
    }

    public Task<DramaCatalogEntry?> GetCurrentAsync(string kind, string entryId, CancellationToken cancellationToken = default)
    {
        var current = _entries
            .Where(entry => string.Equals(entry.Kind, kind, StringComparison.Ordinal)
                && string.Equals(entry.EntryId, entryId, StringComparison.Ordinal))
            .OrderByDescending(entry => entry.Version)
            .ThenByDescending(entry => entry.CreatedUtc)
            .FirstOrDefault();
        return Task.FromResult(current);
    }

    public Task<IReadOnlyList<DramaCatalogEntry>> GetHistoryAsync(string kind, string entryId, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<DramaCatalogEntry> history = _entries
            .Where(entry => string.Equals(entry.Kind, kind, StringComparison.Ordinal)
                && string.Equals(entry.EntryId, entryId, StringComparison.Ordinal))
            .OrderBy(entry => entry.Version)
            .ToList();
        return Task.FromResult(history);
    }

    public Task<DramaCatalogEntry> EditAsync(DramaCatalogEntry newContent, CancellationToken cancellationToken = default)
    {
        var saved = newContent with
        {
            Version = NextVersion(newContent.Kind, newContent.EntryId, newContent.Scope),
            Status = DramaCatalogStatus.Active,
            Origin = DramaCatalogOrigin.Operator,
            PackVersion = null,
            CreatedUtc = Clock.AddMinutes(_entries.Count + 1),
            CreatedBy = "operator",
        };

        _entries.Add(saved);
        return Task.FromResult(saved);
    }

    public Task<DramaCatalogEntry> RetireAsync(string kind, string entryId, CancellationToken cancellationToken = default)
    {
        var current = _entries
            .Where(entry => string.Equals(entry.Kind, kind, StringComparison.Ordinal)
                && string.Equals(entry.EntryId, entryId, StringComparison.Ordinal))
            .OrderByDescending(entry => entry.Version)
            .FirstOrDefault()
            ?? throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"Kind='{kind}', EntryId='{entryId}': no entry to retire.");

        var retired = current with
        {
            Version = NextVersion(kind, entryId, current.Scope),
            Status = DramaCatalogStatus.Retired,
            Origin = DramaCatalogOrigin.Operator,
            PackVersion = null,
            CreatedUtc = Clock.AddMinutes(_entries.Count + 1),
            CreatedBy = "operator",
        };

        _entries.Add(retired);
        return Task.FromResult(retired);
    }

    public Task<IReadOnlyList<DramaCatalogEntry>> QueryAsync(
        string kind,
        string scope,
        DramaCatalogStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<DramaCatalogEntry> results = _entries
            .Where(entry => string.Equals(entry.Kind, kind, StringComparison.Ordinal)
                && string.Equals(entry.Scope, scope, StringComparison.Ordinal))
            .GroupBy(entry => entry.EntryId, StringComparer.Ordinal)
            .Select(group => group.OrderByDescending(entry => entry.Version).First())
            .Where(entry => status is null || entry.Status == status)
            .OrderBy(entry => entry.EntryId, StringComparer.Ordinal)
            .ToList();
        return Task.FromResult(results);
    }

    public Task<DramaSeedResult> SeedAsync(DramaCatalogEntry packEntry, CancellationToken cancellationToken = default)
        => throw new NotSupportedException("These tests do not seed; use AddCurrent.");

    private int NextVersion(string kind, string entryId, string scope)
    {
        var current = _entries
            .Where(entry => string.Equals(entry.Kind, kind, StringComparison.Ordinal)
                && string.Equals(entry.EntryId, entryId, StringComparison.Ordinal)
                && string.Equals(entry.Scope, scope, StringComparison.Ordinal))
            .OrderByDescending(entry => entry.Version)
            .FirstOrDefault();

        if (current is null)
        {
            return 1;
        }

        return current.Version + 1;
    }
}
