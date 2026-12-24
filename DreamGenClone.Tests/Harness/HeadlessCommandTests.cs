using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.SessionHarness;
using DreamGenClone.SessionHarness.Headless;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama;
using DreamGenClone.Tests.RolePlay.Drama.NoScript;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;

namespace DreamGenClone.Tests.Harness;

/// <summary>
/// B-170 T-S2-44: the <c>headless</c> command's temp-database path. The source database carries the Party pack's catalog
/// rows, the recipe carries the genesis-equivalent state, and the same seed must produce the same report byte for byte.
/// </summary>
public sealed class HeadlessCommandTests
{
    private static readonly JsonSerializerOptions ReportJson = new(DramaJson.Options) { WriteIndented = false };

    [Fact]
    public void HeadlessCommand_ParsesAllRequiredOptions()
    {
        var command = Assert.IsType<HeadlessCommand>(HarnessCommandLine.Parse(Args(
            "headless",
            "--source-db", "party.db",
            "--recipe", "party.json",
            "--runs", "3",
            "--max-steps", "12",
            "--seed", "424242")));

        Assert.Equal("party.db", command.SourceDb);
        Assert.Equal("party.json", command.Recipe);
        Assert.Equal(3, command.Runs);
        Assert.Equal(12, command.MaxSteps);
        Assert.Equal(424242UL, command.Seed);
    }

    [Theory]
    [InlineData("--source-db")]
    [InlineData("--recipe")]
    [InlineData("--runs")]
    [InlineData("--max-steps")]
    [InlineData("--seed")]
    public void HeadlessCommand_MissingRequiredOption_Throws(string missing)
    {
        var args = new List<string>
        {
            "headless",
            "--source-db", "party.db",
            "--recipe", "party.json",
            "--runs", "3",
            "--max-steps", "12",
            "--seed", "424242",
        };

        var index = args.IndexOf(missing);
        args.RemoveAt(index);
        args.RemoveAt(index);

        var ex = Assert.Throws<HarnessUsageException>(() => HarnessCommandLine.Parse(args.ToArray()));
        Assert.Contains(missing, ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HeadlessRunner_WiresPersistedDirectorAndPlacementPolicies()
    {
        var pack = PartyPack.Build();
        await using var db = await DramaTestDb.CreateAsync();
        await SeedCatalogAsync(db, pack);

        var recipePath = db.DbPath + ".recipe.json";
        try
        {
            await File.WriteAllTextAsync(recipePath, JsonSerializer.Serialize(BuildRecipe(pack), DramaJson.Options));

            var first = await HeadlessRunner.RunAsync(db.DbPath, recipePath, runs: 1, maxSteps: 4, seed: 424242UL, CancellationToken.None);
            var second = await HeadlessRunner.RunAsync(db.DbPath, recipePath, runs: 1, maxSteps: 4, seed: 424242UL, CancellationToken.None);

            Assert.Equal(1, first.Runs);
            Assert.NotEmpty(Assert.Single(first.Reports).Steps);
            Assert.Equal(
                JsonSerializer.Serialize(first, ReportJson),
                JsonSerializer.Serialize(second, ReportJson));
        }
        finally
        {
            if (File.Exists(recipePath))
            {
                File.Delete(recipePath);
            }
        }
    }

    private static async Task SeedCatalogAsync(DramaTestDb db, PartyPack pack)
    {
        var seeds = pack.SeedEntries
            .Select(seed => seed.Payload is IntensityRung rung
                ? seed with { Payload = rung with { SpeechExplicitnessCeiling = Math.Min(rung.Rung - 1, 3) } }
                : seed)
            .ToList();
        var enginePath = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "EngineSettings", "engine.md");
        var engineEntry = ContentPackFormat.ReadEntry(File.ReadAllText(enginePath));
        var engine = PayloadSchemaValidator.Validate(engineEntry.Kind, engineEntry.EntryId, engineEntry.PayloadJson);
        seeds.Add(new HeadlessCatalogSeed(CatalogKinds.EngineSettings, "engine", "Global", engine));

        var validLocations = pack.Setup.Locations
            .Select(location => location with
            {
                Surfaces = ["floor", "seat"],
                Facilities = [],
                UndressLimit = "full",
                Sound = "muffled",
                WalkIn = true,
                Opportunity = location.Opportunity ?? "some",
                OwnerRole = string.Equals(location.Id, DramaFixtures.Garden, StringComparison.Ordinal) ? "none" : "shared",
                EncounterRisk = location.EncounterRisk ?? 25m,
            })
            .ToList();
        seeds.Add(new HeadlessCatalogSeed(
            CatalogKinds.ScenarioSetup,
            PartyPack.ScenarioId,
            "Global",
            pack.Setup with { Locations = validLocations }));

        foreach (var (id, payload) in DramaFixtures.BudgetPolicies())
        {
            seeds.Add(new HeadlessCatalogSeed(CatalogKinds.ActBudgetPolicy, id, "Global", payload));
        }

        foreach (var (id, payload) in DramaFixtures.BudgetPolicyPackets())
        {
            seeds.Add(new HeadlessCatalogSeed(CatalogKinds.ActBudgetPolicyPacket, id, "Global", payload));
        }

        foreach (var (id, payload) in DramaFixtures.EncounterPolicies())
        {
            seeds.Add(new HeadlessCatalogSeed(CatalogKinds.EncounterPolicy, id, "Global", payload));
        }

        foreach (var seed in seeds)
        {
            var payloadJson = JsonSerializer.Serialize(seed.Payload, DramaJson.Options);
            var entry = new DramaCatalogEntry(
                seed.Kind,
                seed.EntryId,
                0,
                seed.Scope,
                DramaCatalogStatus.Active,
                DramaCatalogOrigin.ContentPack,
                "test",
                seed.EntryId,
                "T-S2-44 test entry",
                "[]",
                payloadJson,
                ContentPackFormat.Sha256Hex(payloadJson),
                new DateTime(2026, 11, 4, 0, 0, 0, DateTimeKind.Utc),
                "test");

            await db.Catalog.SeedAsync(entry);
        }
    }

    private static HeadlessRecipe BuildRecipe(PartyPack pack)
    {
        var state = pack.InitialState;
        var initial = new HeadlessInitialState(
            state.StepIndex,
            state.Clock.Minute,
            state.Agents.Values.ToList(),
            state.Dyads.Values.ToList(),
            state.Couples.Values.ToList(),
            state.Reasons.Values.ToList(),
            state.Beliefs.Values.ToList(),
            [],
            [],
            state.Cooldowns
                .Select(pair => new HeadlessCooldown(pair.Key, pair.Value.UntilMinute, pair.Value.UntilStep))
                .ToList(),
            state.Arrangement);

        return new HeadlessRecipe(
            PartyPack.ScenarioId,
            PartyPack.SessionId,
            PartyPack.TempoId,
            PartyPack.TimeframeId,
            PartyPack.LocationDefinitions(),
            PartyPack.TendencyInfluenceCap,
            pack.LocationPrivacy,
            pack.Settings,
            initial);
    }

    private static string[] Args(params string[] args) => args;
}
