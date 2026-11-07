using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using Microsoft.Data.Sqlite;
using Range = DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.Range;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// CP-6 (G): the 15 <c>OriginType</c> entries (B-193 DESIGN-SPEC section 5, O-13). Each row is a dyad origin with start
/// ranges (bands Low 10-30, Mid 35-65, High 70-90), the discovery channels it can leak through, and the off-screen
/// relations it implies. The values are pure (no database read), so the converter is deterministic.
/// </summary>
public static class OriginTypeConverter
{
    private static readonly Range Low = new(10m, 30m);
    private static readonly Range LowMid = new(10m, 65m);
    private static readonly Range Mid = new(35m, 65m);
    private static readonly Range MidHigh = new(35m, 90m);
    private static readonly Range High = new(70m, 90m);
    private static readonly Range None = new(0m, 0m);

    public static async Task<IReadOnlyList<ContentPackEntry>> ConvertAsync(SqliteConnection connection, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(connection);
        await Task.Yield();
        return Convert();
    }

    /// <summary>The deterministic entry set (exposed for the tests that assert the values directly).</summary>
    public static IReadOnlyList<ContentPackEntry> Convert()
    {
        var entries = new List<ContentPackEntry>
        {
            Entry(
                "origin.husband-best-friend",
                "Husband's best friend",
                new OriginRanges(High, High, High, High, High, null),
                ["husband-direct", "mutual-friends"],
                []),
            Entry(
                "origin.husband-acquaintance",
                "Husband's acquaintance",
                new OriginRanges(Mid, Low, Mid, Mid, Low, null),
                ["mutual-friends"],
                []),
            Entry(
                "origin.husband-new-friend",
                "Husband's new friend",
                new OriginRanges(Mid, Low, Mid, Mid, Mid, null),
                ["husband-direct"],
                []),
            Entry(
                "origin.wife-friend",
                "The wife's friend",
                new OriginRanges(High, High, Mid, Mid, Low, null),
                ["her-friends"],
                []),
            Entry(
                "origin.wife-acquaintance",
                "The wife's acquaintance",
                new OriginRanges(Low, Mid, Low, Low, Low, null),
                ["mutual-acquaintances"],
                []),
            Entry(
                "origin.wife-coworker",
                "The wife's coworker",
                new OriginRanges(High, MidHigh, High, Low, Low, null),
                ["coworkers"],
                []),
            Entry(
                "origin.friends-husband",
                "A friend of both",
                new OriginRanges(Mid, Mid, High, Mid, Mid, null),
                ["his-wife", "mutual-friends"],
                [new ImpliedRelation("His wife", "her-friend")]),
            Entry(
                "origin.random-man",
                "A random man",
                new OriginRanges(Low, None, Low, None, None, null),
                ["witnesses-present"],
                []),
            Entry(
                "origin.neighbor",
                "The neighbour",
                new OriginRanges(High, Mid, Mid, Mid, Low, null),
                ["neighbors", "sightlines"],
                []),
            Entry(
                "origin.her-ex",
                "Her ex",
                new OriginRanges(LowMid, High, High, Low, Low, null),
                ["old-friends"],
                []),
            Entry(
                "origin.her-boss",
                "Her boss",
                new OriginRanges(High, Mid, High, Low, Low, High),
                ["coworkers"],
                []),
            Entry(
                "origin.husband-boss-coworker",
                "The husband's boss's coworker",
                new OriginRanges(Mid, LowMid, High, Mid, Low, High),
                ["husband-workplace"],
                []),
            Entry(
                "origin.club-acquaintance",
                "A club acquaintance",
                new OriginRanges(Mid, Mid, Low, Low, None, null),
                ["club-members"],
                []),
            Entry(
                "origin.service-worker",
                "A service worker",
                new OriginRanges(High, Low, Low, Low, None, null),
                ["schedule", "neighbors"],
                []),
            Entry(
                "origin.family-friend",
                "A family friend",
                new OriginRanges(Mid, Mid, High, MidHigh, Mid, null),
                ["family"],
                []),
        };

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    private static ContentPackEntry Entry(
        string id,
        string title,
        OriginRanges ranges,
        IReadOnlyList<string> channels,
        IReadOnlyList<ImpliedRelation> implied)
    {
        var payload = new OriginType(
            Ranges: ranges,
            DiscoveryChannels: channels,
            ImpliedRelations: implied,
            BackstoryFacts: []);

        return new ContentPackEntry(
            CatalogKinds.OriginType,
            id,
            "Global",
            title,
            $"B-193 section 5 origin type '{id}': access {Band(ranges.Access)}, familiarity "
            + $"{Band(ranges.Familiarity)}, stakes {Band(ranges.Stakes)}; leaks through "
            + $"{string.Join(", ", channels)}.",
            MigrationCommon.Source(new SourceItem("generated", "B-193-DESIGN-SPEC.md", "section 5 " + id)),
            MigrationCommon.Serialize(payload));
    }

    private static string Band(Range range)
    {
        if (range.Min == 0m && range.Max == 0m)
        {
            return "none";
        }

        return range.Min switch
        {
            10m when range.Max == 30m => "low",
            10m when range.Max == 65m => "low-mid",
            35m when range.Max == 65m => "mid",
            35m when range.Max == 90m => "mid-high",
            70m when range.Max == 90m => "high",
            _ => $"{range.Min}-{range.Max}",
        };
    }
}
