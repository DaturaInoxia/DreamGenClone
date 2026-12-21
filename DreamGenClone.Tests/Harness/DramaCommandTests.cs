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
