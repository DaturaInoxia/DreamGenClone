using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// S4 theme coverage: the legacy library is deduplicated to nine families, each family has one tendency bundle and five
/// state-driven situations carrying the concepts of BuildUp, Committed, Approaching, Climax and Reset (the phase names
/// themselves are not carried), and the two scenarios offer all nine tendencies. This is the check that stops a version
/// sibling or a duplicate family from being carried twice.
/// </summary>
public sealed class ThemeConversionTests
{
    private static readonly string[] Families =
    [
        "exhibitionism",
        "brief-disappearance",
        "public-discovery",
        "public-facade",
        "public-facade-exhibition",
        "ntr-open-world",
        "threesome-exclusion",
        "stag-vixen",
        "wife-reawakening",
    ];

    private static readonly string[] StageCodes = ["spark", "pattern", "risk", "peak", "after"];

    [Fact]
    public void ThemePack_HasOneBundlePerDeduplicatedFamily()
    {
        var entries = LoadPack();
        var bundles = entries
            .Where(entry => entry.Kind == CatalogKinds.TendencyBundle)
            .ToList();

        Assert.Equal(9, bundles.Count);
        foreach (var family in Families)
        {
            var id = BundleId(family);
            var bundle = Assert.Single(bundles, entry => entry.EntryId == id);
            var payload = Assert.IsType<TendencyBundle>(bundle.Payload);
            Assert.Contains(payload.TagWeights, weight => weight.Tag == "theme:" + family);
            Assert.NotEmpty(payload.Recognizers);
            Assert.False(string.IsNullOrWhiteSpace(payload.ScenarioDistinction));
        }

        Assert.DoesNotContain(bundles, entry => entry.EntryId.Contains("-v2", StringComparison.Ordinal)
            || entry.EntryId.Contains("-v3", StringComparison.Ordinal)
            || entry.EntryId.Contains("-v4", StringComparison.Ordinal));
    }

    [Fact]
    public void ThemePack_HasFiveStateDrivenSituationsPerFamily_WithoutLegacyVersionIds()
    {
        var entries = LoadPack();
        var storylets = entries
            .Where(entry => entry.Kind == CatalogKinds.Storylet
                && entry.EntryId.StartsWith("theme.", StringComparison.Ordinal))
            .ToList();

        Assert.Equal(45, storylets.Count);
        foreach (var family in Families)
        {
            foreach (var code in StageCodes)
            {
                var id = "theme." + family + "." + code;
                var storylet = Assert.Single(storylets, entry => entry.EntryId == id);
                var payload = Assert.IsType<Storylet>(storylet.Payload);

                Assert.Contains("theme:" + family, payload.Tags);
                Assert.Contains(payload.Tags, tag => tag.StartsWith("agenda:", StringComparison.Ordinal));
                Assert.NotEmpty(payload.Contract.MustInclude);
                Assert.NotEmpty(payload.Contract.MustNot);
                Assert.DoesNotContain("phase", payload.Preconditions, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("stage", payload.Preconditions, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("arc", payload.Preconditions, StringComparison.OrdinalIgnoreCase);

                // Every family's first situation is state-gated; later ones read the family's own prior fact.
                if (code == "spark")
                {
                    Assert.Contains("agent(", payload.Preconditions, StringComparison.Ordinal);
                }
                else
                {
                    Assert.Contains("theme-step", payload.Preconditions, StringComparison.Ordinal);
                }
            }
        }

        Assert.DoesNotContain(storylets, entry => entry.EntryId.Contains("-v2", StringComparison.Ordinal)
            || entry.EntryId.Contains("-v3", StringComparison.Ordinal)
            || entry.EntryId.Contains("-v4", StringComparison.Ordinal));
    }

    [Fact]
    public void EveryScenarioOffersAllNineDeduplicatedTendencies()
    {
        var entries = LoadPack();
        var expected = Families
            .Select(BundleId)
            .Order(StringComparer.Ordinal)
            .ToList();

        foreach (var setup in entries.Where(entry => entry.Kind == CatalogKinds.ScenarioSetup))
        {
            var payload = Assert.IsType<ScenarioSetup>(setup.Payload);
            var actual = payload.Tendencies
                .Select(tendency => tendency.TendencyId)
                .Order(StringComparer.Ordinal)
                .ToList();

            Assert.Equal(expected, actual);
        }
    }

    [Fact]
    public void ThemePack_ContainsTheThemeStepFactType()
    {
        var entries = LoadPack();
        var fact = Assert.Single(entries, entry =>
            entry.Kind == CatalogKinds.FactType && entry.EntryId == "theme-step");
        var payload = Assert.IsType<FactType>(fact.Payload);

        Assert.Contains(payload.Args, arg => arg.Name == "theme");
        Assert.Contains(payload.Args, arg => arg.Name == "code");
    }

    private static string BundleId(string family)
        => family switch
        {
            "brief-disappearance" => "tendency.brief-disappearance",
            "public-facade" => "tendency.public-facade",
            "ntr-open-world" => "tendency.ntr-open-world",
            _ => "tendency." + family,
        };

    private static IReadOnlyList<CatalogEntryPayload> LoadPack()
    {
        var packDir = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        var entries = new List<CatalogEntryPayload>();
        foreach (var file in Directory.EnumerateFiles(packDir, "*.md", SearchOption.AllDirectories)
                     .Order(StringComparer.Ordinal))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            entries.Add(new CatalogEntryPayload(entry.Kind, entry.EntryId, entry.SourceJson, payload));
        }

        return entries;
    }
}
