using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Headless;
using DreamGenClone.Infrastructure.Configuration;
using DreamGenClone.Infrastructure.RolePlay.Drama.Persistence;
using Microsoft.Extensions.Options;

namespace DreamGenClone.SessionHarness.Headless;

/// <summary>
/// B-170 T-S2-44: the harness side of the headless simulator. It copies the source database, resolves the recipe's
/// catalog scopes from the copy, builds the starting state, and runs the pure <see cref="HeadlessSimulator"/> for the
/// requested number of sessions. Run <c>i</c> uses <c>seed + i</c>, so the same base seed always produces the same
/// report and a batch of runs explores different session seeds.
/// </summary>
internal static class HeadlessRunner
{
    internal static async Task<HeadlessBatchReport> RunAsync(
        string sourceDb,
        string recipePath,
        int runs,
        int maxSteps,
        ulong seed,
        CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceDb);
        ArgumentException.ThrowIfNullOrWhiteSpace(recipePath);
        if (runs <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(runs), runs, "runs must be positive.");
        }

        if (maxSteps <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxSteps), maxSteps, "maxSteps must be positive.");
        }

        if (!File.Exists(recipePath))
        {
            throw new FileNotFoundException($"Headless recipe not found: {recipePath}", recipePath);
        }

        var recipe = HeadlessRecipeLoader.Load(await File.ReadAllTextAsync(recipePath, ct).ConfigureAwait(false));
        var state = HeadlessRecipeLoader.BuildState(recipe);

        var root = Path.Combine(Path.GetTempPath(), $"drama-headless-{Guid.NewGuid():N}");
        var workingDb = Path.Combine(root, "session.db");
        try
        {
            var connectionString = await WorkingDatabase.CreateAsync(sourceDb, workingDb, ct).ConfigureAwait(false);
            var options = Options.Create(new PersistenceOptions { ConnectionString = connectionString });
            var catalog = await HeadlessCatalogLoader.LoadAsync(new DramaCatalogStore(options), recipe, ct).ConfigureAwait(false);

            var config = new HeadlessRunConfig(
                recipe.SessionId,
                recipe.ScenarioId,
                seed,
                maxSteps,
                state,
                catalog.Storylets,
                catalog.Recognizers,
                catalog.FactTypes,
                catalog.BoundaryRules,
                catalog.Tendencies,
                catalog.Rungs,
                catalog.DriftRules,
                catalog.Timeframe,
                catalog.Tempos,
                recipe.TempoId,
                recipe.Settings,
                recipe.LocationPrivacy,
                recipe.Locations,
                catalog.Setup,
                recipe.TendencyInfluenceCap,
                catalog.Engine.AdvanceResponse ?? throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    "Kind='EngineSettings', EntryId='engine' field 'advanceResponse': one authored verdict-floor row per act band is required; there is no code default."),
                catalog.EncounterPolicies,
                Activities: catalog.Setup.Activities,
                ActSituations: catalog.ActSituations,
                ActBudgetPolicies: catalog.ActBudgetPolicies,
                DirectorPolicy: catalog.Engine.RequireDirector(),
                PlacementPolicy: catalog.Engine.RequirePlacement(),
                FinishPolicy: catalog.Engine.RequireFinish(),
                PostEncounterPolicy: catalog.Engine.RequirePostEncounter(),
                PrivateTarget: catalog.Engine.RequirePrivateTarget(),
                AwarenessPolicy: catalog.Engine.RequireAwareness(),
                HusbandResponsePolicy: catalog.Engine.RequireHusbandResponse(),
                HusbandInterruptPolicy: catalog.Engine.RequireHusbandInterrupt(),
                RoutePolicy: catalog.Engine.RequireRoutes(),
                Reasons: catalog.Reasons);

            return HeadlessSimulator.RunBatch(config, runs);
        }
        finally
        {
            try
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, recursive: true);
                }
            }
            catch (IOException)
            {
                // Best-effort cleanup of the temporary database copy; the report is already in memory.
            }
        }
    }
}
