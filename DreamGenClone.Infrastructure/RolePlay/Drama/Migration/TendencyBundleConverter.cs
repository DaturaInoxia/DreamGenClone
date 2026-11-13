using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// CP-4: the nine deduplicated legacy theme families as <c>TendencyBundle</c> entries. A tendency biases the storylets
/// tagged with its family; it never makes one eligible. The legacy library holds version siblings and combination themes,
/// so the bundles are generated from <see cref="ThemeConversionCatalog"/> (one per distinct family) rather than from the
/// seventeen rows: carrying the siblings as separate tendencies would duplicate every concept and make the weights fight
/// themselves.
/// </summary>
public static class TendencyBundleConverter
{
    /// <summary>The small negative bias a family applies to the sibling it is most often confused with.</summary>
    private static readonly IReadOnlyDictionary<string, string> RivalByFamily =
        new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["exhibitionism"] = "theme:public-facade",
            ["brief-disappearance"] = "theme:public-facade",
            ["public-discovery"] = "theme:public-facade",
            ["public-facade"] = "theme:public-discovery",
            ["public-facade-exhibition"] = "theme:exhibitionism",
            ["ntr-open-world"] = "theme:brief-disappearance",
            ["threesome-exclusion"] = "theme:stag-vixen",
            ["stag-vixen"] = "theme:threesome-exclusion",
            ["wife-reawakening"] = "theme:exhibitionism",
        };

    public static async Task<IReadOnlyList<ContentPackEntry>> ConvertAsync(SqliteConnection connection, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(connection);
        await Task.Yield();

        var entries = new List<ContentPackEntry>(ThemeConversionCatalog.All.Count);
        foreach (var spec in ThemeConversionCatalog.All)
        {
            entries.Add(Bundle(spec));
        }

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    private static ContentPackEntry Bundle(ThemeConversionSpec spec)
    {
        var tagWeights = new List<TagWeight> { new(spec.Tag, 0.5m) };
        if (RivalByFamily.TryGetValue(spec.Family, out var rival))
        {
            tagWeights.Add(new TagWeight(rival, -0.3m));
        }

        var payload = new TendencyBundle(tagWeights, spec.Recognizers, spec.Distinction);

        return new ContentPackEntry(
            CatalogKinds.TendencyBundle,
            EntryId(spec.Family),
            "Global",
            spec.Label,
            spec.Description,
            MigrationCommon.Source(
                new SourceItem(
                    "legacy",
                    "RPThemes#" + spec.SourceThemeId,
                    "family " + spec.Family + "; used from " + string.Join(", ", spec.DedupedFrom)),
                new SourceItem("generated", "theme-conversion", "B-170 A-39 tendency bundle")),
            MigrationCommon.Serialize(payload));
    }

    /// <summary>
    /// The three S2 ids are part of existing scenario setups, so they keep their names; the six new families use the
    /// family name directly. No id carries a legacy version suffix.
    /// </summary>
    internal static string EntryId(string family)
        => family switch
        {
            "brief-disappearance" => "tendency.brief-disappearance",
            "public-facade" => "tendency.public-facade",
            "ntr-open-world" => "tendency.ntr-open-world",
            _ => "tendency." + family,
        };
}
