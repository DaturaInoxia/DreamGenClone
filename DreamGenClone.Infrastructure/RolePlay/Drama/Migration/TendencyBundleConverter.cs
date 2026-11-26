using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// THEME-MODEL MIGRATION (2026-11-24): the NINE themes as <c>TendencyBundle</c> entries. A tendency biases the storylets
/// tagged with its family; it never makes one eligible.
/// <para>
/// <b>One bundle per theme.</b> The bundles are generated from <see cref="ThemeBundleCatalog"/>, the one table that holds
/// the model's label, definition, recognizers and <c>scenarioDistinction</c> for all nine. The legacy library's version
/// siblings and combination families are gone, and the three families that were not themes are gone with them:
/// <c>public-facade-exhibition</c> (the combo), <c>public-discovery</c> (the branch) and <c>brief-disappearance</c>
/// (a mode of <c>public-facade</c>). The four renamed themes keep their legacy entry ids for stability; only the four
/// themes the pack never had as bundles gain new ids.
/// </para>
/// <para>
/// <b>No lean is generated here.</b> A scenario's tendency list is an optional scenario declaration, not something the
/// bundle table decides. The Party declares none (the engine chooses the theme from the cast); the Campground declares the
/// nine at equal weight. <see cref="ScenarioConversionSpecs"/> owns both.
/// </para>
/// </summary>
public static class TendencyBundleConverter
{
    public static async Task<IReadOnlyList<ContentPackEntry>> ConvertAsync(SqliteConnection connection, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(connection);
        await Task.Yield();

        var entries = new List<ContentPackEntry>(ThemeBundleCatalog.All.Count);
        foreach (var spec in ThemeBundleCatalog.All)
        {
            entries.Add(Bundle(spec));
        }

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    private static ContentPackEntry Bundle(ThemeBundleSpec spec)
    {
        var tagWeights = new List<TagWeight> { new("theme:" + spec.Family, 0.5m) };
        if (spec.Rival is not null)
        {
            tagWeights.Add(new TagWeight("theme:" + spec.Rival, -0.3m));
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
                    "RPThemes#theme-model-2026-11-24",
                    "theme " + spec.Family + " (THEME-MODEL.md §1-§2 and §6)"),
                new SourceItem("generated", "theme-conversion", "B-170 THEME-MODEL migration: nine themes")),
            MigrationCommon.Serialize(payload));
    }

    /// <summary>
    /// The bundle id is <c>tendency.&lt;family&gt;</c> for every theme. The four renamed themes keep the ids the pack and
    /// stored setups already use (<c>tendency.public-facade</c>, <c>tendency.wife-reawakening</c>,
    /// <c>tendency.stag-vixen</c>, <c>tendency.threesome-exclusion</c>): the label is the model's name, the id is a
    /// stable handle. Only the four new themes get new ids, and they follow the same rule.
    /// </summary>
    internal static string EntryId(string family) => "tendency." + family;
}
