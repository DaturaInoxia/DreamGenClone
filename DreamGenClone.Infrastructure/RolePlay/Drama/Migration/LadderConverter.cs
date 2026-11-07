using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// CP-2 (D): the per-pair escalation ladder (CONTENT-S2 section 3.3). Each legacy <c>ClimaxBeatEntries</c> row becomes
/// one <c>ladder.&lt;code&gt;</c> storylet: its preconditions read the pair's previous <c>intimacy-step</c> fact (never a
/// count, A-41), the crossing-check beats carry a two-outcome check, the hints become the must-include, and the storylet
/// emits the beat's own <c>intimacy-step</c> fact. <c>MinTurnsBeforeAdvance</c> and <c>NextBeatCode</c> are not used.
/// </summary>
public static class LadderConverter
{
    private const string Wife = "wife";
    private const string Other = "other";

    // CONTENT-S2 3.3: the beats whose check is a crossing.
    private static readonly HashSet<string> CrossingBeats = new(StringComparer.Ordinal)
    {
        "1c", "2b", "2d", "3a", "3b", "5a", "5b", "8b",
    };

    private sealed record BeatRow(string BeatCode, int StageNumber, string StageName, string SubBeatName, IReadOnlyList<string> Hints);

    public static async Task<IReadOnlyList<ContentPackEntry>> ConvertAsync(SqliteConnection connection, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(connection);

        var beats = await LoadAsync(connection, ct).ConfigureAwait(false);
        if (beats.Count == 0)
        {
            return [];
        }

        var entries = new List<ContentPackEntry>(beats.Count);
        for (var index = 0; index < beats.Count; index++)
        {
            entries.Add(Storylet(beats[index], index == 0 ? null : beats[index - 1].BeatCode));
        }

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    private static async Task<List<BeatRow>> LoadAsync(SqliteConnection connection, CancellationToken ct)
    {
        var rows = new List<BeatRow>();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT BeatCode, StageNumber, StageName, SubBeatName, HintsJson FROM ClimaxBeatEntries ORDER BY StageNumber, BeatCode";
        await using var reader = await command.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await reader.ReadAsync(ct).ConfigureAwait(false))
        {
            var hints = ParseHints(reader.GetString(4), reader.GetString(0));
            rows.Add(new BeatRow(reader.GetString(0), reader.GetInt32(1), reader.GetString(2), reader.GetString(3), hints));
        }

        return rows;
    }

    private static IReadOnlyList<string> ParseHints(string hintsJson, string beatCode)
    {
        List<string>? hints;
        try
        {
            hints = JsonSerializer.Deserialize<List<string>>(hintsJson, DramaJson.Options);
        }
        catch (JsonException ex)
        {
            throw new DramaConfigurationException(
                "DRAMA-SEED-001",
                $"LadderConverter: ClimaxBeatEntries#{beatCode} has invalid HintsJson: {ex.Message}");
        }

        if (hints is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-SEED-001",
                $"LadderConverter: ClimaxBeatEntries#{beatCode} HintsJson must be a JSON array of strings.");
        }

        return hints;
    }

    private static ContentPackEntry Storylet(BeatRow beat, string? previousBeatCode)
    {
        var isCrossing = CrossingBeats.Contains(beat.BeatCode);
        var checks = new List<StoryletCheck>();
        if (isCrossing)
        {
            checks.Add(new StoryletCheck(
                "crossing",
                OutcomeClass.Crossing,
                Wife,
                "0.5",
                [
                    new StoryletOutcome("cross", [], new OutcomeContract(beat.Hints, []), false),
                    new StoryletOutcome("resist", [], new OutcomeContract([], beat.Hints), false),
                ]));
        }

        var preconditions = previousBeatCode is null
            ? "true"
            : $"exists(fact('intimacy-step', {{a: wife, b: other, code: '{previousBeatCode}'}}))";

        var rung = RungOf(beat.StageNumber);
        var payload = new Storylet(
            Initiator: new StoryletInitiator(Wife, null),
            Intention: new StoryletIntention("agent(wife).need.intimacy > 0", "agent(wife).need.intimacy"),
            Roles:
            [
                new StoryletRole(Wife, "true", true, 0),
                new StoryletRole(Other, "agent(other).disposition.receptivity >= 0", true, 1),
            ],
            Preconditions: preconditions,
            Interest: "10",
            Tags: ["ladder", "agenda:intimacy"],
            Checks: checks,
            Effects: [$"fact('intimacy-step', {{a: wife, b: other, code: '{beat.BeatCode}'}}, channel: 'Private')"],
            Contract: new StoryletContract(beat.Hints, [], "Stop when the beat is complete.", []),
            Tempo: "tempo.steady",
            Duration: new MinuteRange(15, 40),
            Gap: new MinuteRange(0, 0),
            IntensityBand: new IntensityBand(rung, rung),
            Cooldown: new StoryletCooldown(null, 1, new StoryletScope()),
            Milestones: [],
            ClosesBasins: null);

        return new ContentPackEntry(
            CatalogKinds.Storylet,
            "ladder." + beat.BeatCode,
            "Global",
            $"{beat.StageName}: {beat.SubBeatName}",
            $"Escalation beat {beat.BeatCode} ({beat.StageName} / {beat.SubBeatName}).",
            MigrationCommon.Source(MigrationCommon.Legacy("ClimaxBeatEntries", beat.BeatCode, beat.SubBeatName)),
            MigrationCommon.Serialize(payload));
    }

    private static int RungOf(int stageNumber)
    {
        if (stageNumber >= 8)
        {
            return 5;
        }

        if (stageNumber >= 6)
        {
            return 4;
        }

        if (stageNumber >= 4)
        {
            return 3;
        }

        if (stageNumber >= 3)
        {
            return 2;
        }

        return 1;
    }
}
