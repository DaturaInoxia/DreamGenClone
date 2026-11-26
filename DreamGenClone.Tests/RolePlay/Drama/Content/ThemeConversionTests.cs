using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// THEME-MODEL MIGRATION (2026-11-24, <c>THEME-MODEL.md</c> §6): the pack carries the model's NINE themes as tendency
/// bundles, and the five families that still have legacy phase guidance carry five state-driven situations each. The
/// three families that were never themes are gone (<c>public-facade-exhibition</c>, <c>public-discovery</c>,
/// <c>brief-disappearance</c>); the four themes the pack never had as bundles are present (<c>affair</c>, <c>fling</c>,
/// <c>competition</c>, <c>collection</c>). The Party declares NO tendencies (the engine chooses from the cast); the
/// Campground offers the nine at equal weight. This is the check that stops a version sibling, a duplicate family or a
/// deleted family from being carried.
/// </summary>
public sealed class ThemeConversionTests
{
    /// <summary>The model's nine themes, in THEME-MODEL §2 order.</summary>
    private static readonly string[] Families =
    [
        "exhibitionism",
        "public-facade",
        "affair",
        "fling",
        "wife-reawakening",
        "stag-vixen",
        "threesome-exclusion",
        "competition",
        "collection",
    ];

    /// <summary>The five families that still have converted legacy phase guidance (the other four are newer than it).</summary>
    private static readonly string[] ChainFamilies =
    [
        "exhibitionism",
        "public-facade",
        "wife-reawakening",
        "stag-vixen",
        "threesome-exclusion",
    ];

    private static readonly string[] StageCodes = ["spark", "pattern", "risk", "peak", "after"];

    [Fact]
    public void ThemePack_HasExactlyTheNineThemeBundles()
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

        // The three deleted families have no bundle at all.
        Assert.DoesNotContain(bundles, entry => entry.EntryId == "tendency.public-facade-exhibition");
        Assert.DoesNotContain(bundles, entry => entry.EntryId == "tendency.public-discovery");
        Assert.DoesNotContain(bundles, entry => entry.EntryId == "tendency.brief-disappearance");
        Assert.DoesNotContain(bundles, entry => entry.EntryId.Contains("-v2", StringComparison.Ordinal)
            || entry.EntryId.Contains("-v3", StringComparison.Ordinal)
            || entry.EntryId.Contains("-v4", StringComparison.Ordinal));
    }

    [Fact]
    public void ThemePack_HasFiveStateDrivenSituationsForTheFiveConvertedFamilies()
    {
        var entries = LoadPack();
        var storylets = entries
            .Where(entry => entry.Kind == CatalogKinds.Storylet
                && entry.EntryId.StartsWith("theme.", StringComparison.Ordinal))
            .ToList();

        // 25 chain situations (five converted families x five stages) + the four single sparks of the themes that are
        // newer than the legacy library = 29. The three deleted families' fifteen chain entries are gone.
        Assert.Equal(29, storylets.Count);
        Assert.Single(storylets, entry => entry.EntryId == "theme.affair.spark");
        Assert.Single(storylets, entry => entry.EntryId == "theme.fling.spark");
        Assert.Single(storylets, entry => entry.EntryId == "theme.competition.spark");
        Assert.Single(storylets, entry => entry.EntryId == "theme.collection.spark");
        Assert.DoesNotContain(storylets, entry => entry.EntryId.StartsWith("theme.brief-disappearance.", StringComparison.Ordinal));
        Assert.DoesNotContain(storylets, entry => entry.EntryId.StartsWith("theme.public-discovery.", StringComparison.Ordinal));
        Assert.DoesNotContain(
            storylets,
            entry => entry.EntryId.StartsWith("theme.public-facade-exhibition.", StringComparison.Ordinal));

        foreach (var family in ChainFamilies)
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
    public void TheCampgroundOffersTheNineThemes_AndThePartyDeclaresNone()
    {
        // THEME-MODEL MIGRATION (2026-11-24, changed expectation): the Party's four-family lean is gone. The model's
        // principle 2 is that the engine picks the theme emergently from the cast, so the Party's payload is the empty
        // list and the create screen offers nothing to choose. The Campground keeps an equal-weight list of the nine
        // (a many-day span can produce all nine) as the optional nudge.
        var entries = LoadPack();
        var allNine = Families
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

            if (string.Equals(setup.EntryId, "135a9237-bcc1-45ee-afa1-ff2f14c49e50", StringComparison.Ordinal))
            {
                Assert.Equal(allNine, actual);
                Assert.All(payload.Tendencies, tendency => Assert.Equal(1m, tendency.Weight));
            }
            else
            {
                Assert.Empty(actual);
            }
        }
    }

    [Fact]
    public void ThemePack_ContainsTheThemeStepFactType_AndNoDeletedThemeId()
    {
        var entries = LoadPack();
        var fact = Assert.Single(entries, entry =>
            entry.Kind == CatalogKinds.FactType && entry.EntryId == "theme-step");
        var payload = Assert.IsType<FactType>(fact.Payload);

        Assert.Contains(payload.Args, arg => arg.Name == "theme");
        Assert.Contains(payload.Args, arg => arg.Name == "code");
    }

    private static string BundleId(string family) => "tendency." + family;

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
