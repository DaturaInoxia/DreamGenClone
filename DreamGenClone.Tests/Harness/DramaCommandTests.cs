using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.SessionHarness;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.FirstRun;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;

namespace DreamGenClone.Tests.Harness;

/// <summary>
/// T-S2-62: the offline half of the <c>drama</c> harness command. It parses as a first-class command, runs an auto-play
/// over a temp database with the deterministic fake completion client, prints the G2 report, and returns a non-zero exit
/// when a session cannot start or play.
/// </summary>
public sealed class DramaCommandTests
{
    [Fact]
    public async Task OfflineDrama_RunOverTempDb_PrintsTheG2ReportAndCompletes()
    {
        await using var fixture = await FirstRunFixture.CreateAsync(autoAcceptGenesis: false);
        var outDir = NewOutputDirectory();

        try
        {
            var command = new DramaCommand(fixture.Db.DbPath, FirstRunFixture.SessionId, 1, 6, Scripted: true, Out: outDir);
            var writer = new StringWriter();

            var exit = await HarnessCommands.RunDramaAsync(
                TestRepositoryRoot.Find(),
                command,
                CancellationToken.None,
                writer);

            Assert.Equal(0, exit);
            var json = writer.ToString();
            Assert.False(string.IsNullOrWhiteSpace(json));

            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            Assert.Equal("drama", root.GetProperty("command").GetString());
            Assert.Equal(FirstRunFixture.SessionId, root.GetProperty("sessionId").GetString());
            Assert.True(root.GetProperty("scripted").GetBoolean());
            Assert.Equal(1, root.GetProperty("requestedRuns").GetInt32());

            var runs = root.GetProperty("runs");
            Assert.Equal(1, runs.GetArrayLength());
            var run = runs[0];
            Assert.Equal(0, run.GetProperty("runIndex").GetInt32());
            Assert.True(run.GetProperty("completed").GetBoolean());
            Assert.False(run.GetProperty("crashed").GetBoolean());
            Assert.True(run.GetProperty("transcriptProjected").GetBoolean());
            Assert.True(run.GetProperty("replayMatches").GetBoolean());
            Assert.True(run.GetProperty("genesisStepPresent").GetBoolean());
            // Completion is the timeline's end now, so the offline scripted night takes three played steps:
            // prologue, moment, closing (the fixture's night is 30 minutes long).
            Assert.Equal(3, run.GetProperty("steps").GetInt32());
            Assert.True(run.GetProperty("turns").GetInt32() >= 2);
            Assert.True(run.GetProperty("interactions").GetInt32() >= 3);
            Assert.True(run.GetProperty("stateHashes").GetArrayLength() >= 3);

            var checks = root.GetProperty("checks");
            foreach (var key in new[]
                     {
                         "g2-2-autorun-completion",
                         "g2-3-outcomes",
                         "g2-4-boundaries",
                         "g2-5-replay",
                         "g2-9-genesis",
                     })
            {
                Assert.True(checks.TryGetProperty(key, out var check), $"The report is missing G2 check '{key}'.");
                Assert.False(string.IsNullOrWhiteSpace(check.GetProperty("label").GetString()));
                Assert.True(check.GetProperty("passed").ValueKind is JsonValueKind.True or JsonValueKind.False);
            }

            Assert.True(checks.GetProperty("g2-2-autorun-completion").GetProperty("passed").GetBoolean());
            Assert.True(checks.GetProperty("g2-4-boundaries").GetProperty("passed").GetBoolean());
            Assert.True(checks.GetProperty("g2-5-replay").GetProperty("passed").GetBoolean());
            Assert.True(checks.GetProperty("g2-9-genesis").GetProperty("passed").GetBoolean());

            Assert.True(File.Exists(Path.Combine(outDir, "report.json")));
        }
        finally
        {
            TryDelete(outDir);
        }
    }

    [Fact]
    public async Task OfflineDrama_TwoRuns_UseDistinctSessionSeeds()
    {
        await using var fixture = await FirstRunFixture.CreateAsync(autoAcceptGenesis: false);
        var outDir = NewOutputDirectory();

        try
        {
            var command = new DramaCommand(
                fixture.Db.DbPath,
                FirstRunFixture.SessionId,
                Runs: 2,
                MaxSteps: 6,
                Scripted: true,
                Out: outDir);
            var writer = new StringWriter();

            var exit = await HarnessCommands.RunDramaAsync(
                TestRepositoryRoot.Find(),
                command,
                CancellationToken.None,
                writer);

            Assert.True(exit == 0, writer.ToString());
            using var document = JsonDocument.Parse(writer.ToString());
            var runs = document.RootElement.GetProperty("runs");
            Assert.Equal(2, runs.GetArrayLength());

            var seeds = new HashSet<long>();
            foreach (var run in runs.EnumerateArray())
            {
                Assert.True(run.GetProperty("completed").GetBoolean());
                Assert.True(run.GetProperty("genesisStepPresent").GetBoolean());
                seeds.Add(run.GetProperty("seed").GetInt64());
            }

            Assert.Equal(2, seeds.Count);
        }
        finally
        {
            TryDelete(outDir);
        }
    }

    [Fact]
    public async Task Drama_UnplayableSession_ReturnsNonZeroAndReportsTheCrash()
    {
        await using var db = await DramaTestDb.CreateAsync();
        var now = DateTime.UtcNow;
        var settings = new SessionSettings(
            [],
            0m,
            1m,
            new IntensitySettings(1, 5, null),
            new SortedDictionary<string, AgentControl>(StringComparer.Ordinal),
            "none",
            GenesisMode.Review,
            false);
        await db.Sessions.UpsertSessionAsync(new DramaSessionRecord(
            "failing-session",
            FirstRunFixture.ScenarioId,
            DramaSessionStatus.Genesis,
            7,
            "{}",
            JsonSerializer.Serialize(settings, DramaJson.Options),
            -1,
            null,
            -1,
            null,
            now,
            now));

        var outDir = NewOutputDirectory();
        try
        {
            var command = new DramaCommand(db.DbPath, "failing-session", 1, 4, Scripted: true, Out: outDir);
            var writer = new StringWriter();

            var exit = await HarnessCommands.RunDramaAsync(
                TestRepositoryRoot.Find(),
                command,
                CancellationToken.None,
                writer);

            Assert.NotEqual(0, exit);
            using var document = JsonDocument.Parse(writer.ToString());
            var runs = document.RootElement.GetProperty("runs");
            Assert.Equal(1, runs.GetArrayLength());
            var run = runs[0];
            Assert.True(run.GetProperty("crashed").GetBoolean());
            Assert.False(run.GetProperty("completed").GetBoolean());
            Assert.Contains("genesis", run.GetProperty("error").GetString()!, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            TryDelete(outDir);
        }
    }

    private static string NewOutputDirectory()
        => Path.Combine(Path.GetTempPath(), $"drama-harness-command-{Guid.NewGuid():N}");

    private static void TryDelete(string directory)
    {
        try
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
        catch (IOException)
        {
            // A leftover temp directory never fails the test; the run already produced its report.
        }
    }
}
