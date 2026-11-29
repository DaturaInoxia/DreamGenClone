using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Seeding;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using Microsoft.Extensions.Logging.Abstractions;

namespace DreamGenClone.Tests.RolePlay.Drama.Seeding;

/// <summary>
/// D-085 (2026-11-27): THE PACK'S SCENARIO-SCOPED KINDS WERE NEVER SEEDED. A real session failed with
/// `DRAMA-CFG-001 ... the scenario has no Drama setup`, and the dev database held ZERO `ScenarioSetup` rows while
/// `content/drama/ScenarioSetup/` shipped two. `EngineSettings` and `TimeframeProfile` were absent too - the three kinds whose
/// entries live at scenario or global scope rather than in a beat family.
/// <para>
/// The seeder read all 676 files and reported them accounted for, so the loss was silent: whatever the reason, a pack that ships
/// a kind the seeder drops is a pack that cannot start a session. This test seeds the real pack into a clean database and demands
/// every kind present in the content directory be present in the catalog.
/// </para>
/// </summary>
public sealed class ScenarioScopedKindsSeededTests
{
    [Fact]
    public async Task EveryKindInTheContentDirectory_ReachesTheCatalog()
    {
        await using var db = await DramaTestDb.CreateAsync();
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        var seeder = new DramaContentSeeder(
            db.Catalog,
            db.PackState,
            db.PersistenceOptions,
            NullLogger<DramaContentSeeder>.Instance);

        await seeder.SeedAsync(packDirectory);

        // What the pack ships, by kind, from the files themselves.
        var expectedKinds = Directory.EnumerateDirectories(packDirectory)
            .Where(directory => Directory.EnumerateFiles(directory, "*.md").Any())
            .Select(directory => Path.GetFileName(directory))
            .Where(kind => !string.Equals(kind, "working", StringComparison.Ordinal))
            .OrderBy(kind => kind, StringComparer.Ordinal)
            .ToList();

        var seededKinds = new List<string>();
        foreach (var kind in expectedKinds)
        {
            // The store requires a scope; a kind is seeded if it appears at global scope OR at a scenario scope.
            var global = await db.Catalog.QueryAsync(kind, "Global", DramaCatalogStatus.Active, CancellationToken.None);
            var scoped = await db.Catalog.QueryAsync(
                kind,
                "Scenario:a3f6e87d-a6b0-4161-9888-efec7db35039",
                DramaCatalogStatus.Active,
                CancellationToken.None);
            if (global.Count > 0 || scoped.Count > 0)
            {
                seededKinds.Add(kind);
            }
        }

        var missing = expectedKinds.Except(seededKinds, StringComparer.Ordinal).ToList();
        Assert.True(
            missing.Count == 0,
            "these content kinds were not seeded at all: " + string.Join(", ", missing));

        // And the specific one the session could not find.
        var setups = await db.Catalog.QueryAsync(
            CatalogKinds.ScenarioSetup,
            "Scenario:a3f6e87d-a6b0-4161-9888-efec7db35039",
            DramaCatalogStatus.Active,
            CancellationToken.None);
        Assert.Single(setups);
    }
}
