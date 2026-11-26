using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.SessionHarness;
using DreamGenClone.SessionHarness.Headless;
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
    public async Task HeadlessCommand_SameSeedProducesTheSameReport()
    {
        var db = await DramaTestDb.CreateAsync();
        var recipePath = Path.Combine(Path.GetTempPath(), $"drama-headless-recipe-{Guid.NewGuid():N}.json");

        try
        {
            var pack = PartyPack.Build();
            await SeedCatalogAsync(db, pack);
            await File.WriteAllTextAsync(recipePath, JsonSerializer.Serialize(BuildRecipe(pack), DramaJson.Options));

            var first = await HeadlessRunner.RunAsync(
                db.DbPath, recipePath, runs: 3, maxSteps: 12, seed: 424242UL, CancellationToken.None);
            var second = await HeadlessRunner.RunAsync(
                db.DbPath, recipePath, runs: 3, maxSteps: 12, seed: 424242UL, CancellationToken.None);

            Assert.Equal(3, first.Reports.Count);
            Assert.All(first.Reports, report => Assert.NotEmpty(report.Steps));

            // The plan is treated as rendered: the storylet's planned milestones are committed by the run.
            Assert.All(first.Reports, report =>
                Assert.True(report.Steps.Any(step => step.Milestones.Count > 0), "a run committed no planned milestone fact."));

            Assert.True(first.Reports.Any(report => report.Completed), "at least one headless run must reach Completed.");
            Assert.All(first.Reports.Where(report => report.Completed), report => Assert.NotEmpty(report.BasinsReached));

            Assert.Equal(JsonSerializer.Serialize(first, ReportJson), JsonSerializer.Serialize(second, ReportJson));

            var otherSeed = await HeadlessRunner.RunAsync(
                db.DbPath, recipePath, runs: 3, maxSteps: 12, seed: 424243UL, CancellationToken.None);
            Assert.NotEqual(JsonSerializer.Serialize(first, ReportJson), JsonSerializer.Serialize(otherSeed, ReportJson));
        }
        finally
        {
            await db.DisposeAsync();
            if (File.Exists(recipePath))
            {
                File.Delete(recipePath);
            }
        }
    }

    private static async Task SeedCatalogAsync(DramaTestDb db, PartyPack pack)
    {
        foreach (var seed in pack.SeedEntries)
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
            state.Arcs,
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
