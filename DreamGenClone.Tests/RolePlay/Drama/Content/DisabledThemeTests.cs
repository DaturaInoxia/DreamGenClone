using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-087 (2026-11-27): AWAKENING IS OFF, AND THE PACK IS WHERE THAT LIVES. Retirement used to be per-entry and DB-local, so a
/// fresh database re-seeded the pack and brought the theme back (D-065). Awakening is the one theme whose design rewrites her
/// numbers permanently, and the operator does not want it available. The bundle now declares <c>"disabled": true</c>, which
/// removes its family from the theme weight table - and the weight table is what the spark pool reads, so no spark of that
/// family can be collected and no night can ignite it.
/// </summary>
public sealed class DisabledThemeTests
{
    [Fact]
    public void Awakening_ContributesNoWeight()
    {
        var weights = Weights();

        Assert.False(
            weights.ContainsKey("wife-reawakening"),
            "a disabled theme must have no entry in the theme weight table; families found: "
            + string.Join(", ", weights.Keys));

        // And the themes that ARE on still carry weight, so the flag is not a blanket zero.
        Assert.True(weights.ContainsKey("fling"));
        Assert.True(weights["fling"] > 0m);
    }

    [Fact]
    public void Awakening_IsTheOnlyDisabledTheme()
    {
        var disabled = Bundles().Where(bundle => bundle.Payload.Disabled).Select(bundle => bundle.Id).ToList();

        Assert.Equal(["tendency.wife-reawakening"], disabled);
    }

    [Fact]
    public void AThemeWithoutWeight_IsNeverCollectedAsASparkFamily()
    {
        // The selector skips a spark whose family has no entry in the table, so the disabled family cannot ignite even though
        // its spark storylet still exists in the pack. This pins the contract between the two: every enabled family with a spark
        // must have a weight, and the disabled one must not.
        var weights = Weights();
        var sparkFamilies = SparkFamilies();

        Assert.Contains("fling", sparkFamilies);
        Assert.Contains("fling", weights.Keys);
        Assert.Contains("wife-reawakening", sparkFamilies);
        Assert.DoesNotContain("wife-reawakening", weights.Keys);
    }

    private static IReadOnlyDictionary<string, decimal> Weights()
    {
        var bundles = Bundles();
        var settings = new SessionSettings(
            bundles.Select(bundle => new TendencySetting(bundle.Id, 1m)).ToList(),
            TendencyInfluence: 0.5m,
            CrossingPropensityScale: 1m,
            Intensity: new IntensitySettings(1, 5, null),
            AgentControl: new SortedDictionary<string, AgentControl>(StringComparer.Ordinal),
            Arrangement: "none",
            GenesisMode: GenesisMode.AutoAccept,
            AutoPlay: false);

        return ThemeIgnition.ThemeWeights(bundles, settings);
    }

    private static IReadOnlyList<TendencyBundleEntry> Bundles()
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "TendencyBundle");
        var bundles = new List<TendencyBundleEntry>();
        foreach (var file in Directory.EnumerateFiles(directory, "*.md").Order(StringComparer.Ordinal))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            bundles.Add(new TendencyBundleEntry(entry.EntryId, Assert.IsType<TendencyBundle>(payload)));
        }

        return bundles;
    }

    private static IReadOnlySet<string> SparkFamilies()
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        var families = new HashSet<string>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(directory, "theme.*.spark.md"))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            if (payload is Storylet storylet && ThemeIgnition.FamilyOf(storylet) is { } family)
            {
                families.Add(family);
            }
        }

        return families;
    }
}
