using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// CP-4 (G): the three S2 tendency bundles (CONTENT-S2 section 3.12). Each biases storylet tags toward one tendency
/// family and names the arc recognizer it leans into; the session picks a tendency and its weight (bounded by
/// <c>EngineSettings.tendencyInfluenceCap</c>). A tendency biases, it never scripts.
/// </summary>
public static class TendencyBundleConverter
{
    private sealed record TendencySpec(
        string Id,
        string Description,
        IReadOnlyList<TagWeight> TagWeights,
        IReadOnlyList<string> Recognizers,
        string Distinction);

    private static readonly IReadOnlyList<TendencySpec> Specs =
    [
        new("tendency.brief-disappearance",
            "A brief, secret affair that ends before anyone knows.",
            [
                new TagWeight("tendency:brief-disappearance", 0.5m),
                new TagWeight("tendency:public-facade", -0.3m),
            ],
            ["arc.affair"],
            "The affair is short and concealed: the pair escalate, cross, and then it stops - no discovery, no arrangement."),
        new("tendency.public-facade",
            "The couple keeps up appearances while something happens underneath.",
            [
                new TagWeight("tendency:public-facade", 0.5m),
                new TagWeight("tendency:brief-disappearance", -0.3m),
            ],
            ["arc.discovery"],
            "The surface stays intact while the husband grows aware; the story tilts toward suspicion and discovery."),
        new("tendency.ntr-open-world",
            "An open, sanctioned arrangement.",
            [
                new TagWeight("tendency:ntr-open-world", 0.5m),
                new TagWeight("tendency:brief-disappearance", -0.3m),
            ],
            ["arc.sanctioned"],
            "The arrangement is brought into the open; the husband knows and may become part of it."),
    ];

    public static async Task<IReadOnlyList<ContentPackEntry>> ConvertAsync(SqliteConnection connection, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(connection);
        await Task.Yield();

        var entries = new List<ContentPackEntry>(Specs.Count);
        foreach (var spec in Specs)
        {
            entries.Add(Bundle(spec));
        }

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    private static ContentPackEntry Bundle(TendencySpec spec)
    {
        var payload = new TendencyBundle(spec.TagWeights, spec.Recognizers, spec.Distinction);

        return new ContentPackEntry(
            CatalogKinds.TendencyBundle,
            spec.Id,
            "Global",
            spec.Id,
            spec.Description,
            MigrationCommon.Source(new SourceItem("generated", "CONTENT-S2.md", "section 3.12 " + spec.Id)),
            MigrationCommon.Serialize(payload));
    }
}
