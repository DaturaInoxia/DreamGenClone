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

    /// <summary>
    /// How many story minutes must pass after a rung before the next one may play. The night's steps are 10-30 minutes,
    /// so ten minutes is the smallest spacing that still keeps escalation off an every-ten-minute rhythm.
    /// </summary>
    private const int RungSpacingMinutes = 10;

    /// <summary>
    /// W7 Option A: the rung's interest is a CEL expression over the initiator's current need, not a constant, so rising
    /// pressure produces escalation instead of thinning the content. At <c>need.intimacy</c> 50 it is the authored floor
    /// of 8; 65 gives 15.5 and 80 gives 23. Below the floor it evaluates negative, which <see
    /// cref="DreamGenClone.Domain.RolePlay.Drama.Director.StoryletSelector"/> clamps to 0 (never negative). Every other
    /// family keeps its constant interest.
    /// </summary>
    private const string RungInterest = "8 + (agent(wife).need.intimacy - 50) / 2";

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
        var landed = $"fact('intimacy-step', {{a: wife, b: other, code: '{beat.BeatCode}'}}, channel: 'Private')";
        var attempted = $"fact('intimacy-attempt', {{a: wife, b: other, code: '{beat.BeatCode}'}}, channel: 'Private')";
        var checks = new List<StoryletCheck>();

        // W2: escalation must move state. The FactType carries the uniform base (arousal +2 / need.intimacy -1); this
        // is the depth-scaled part, because a FactType cannot read which rung landed. The depth is the stage number
        // (1..8, the leading digit of the beat code). With the base, a level-1 rung moves arousal +3 / need.intimacy -2
        // and a level-8 rung +10 / -5. Drift takes -2 arousal and +1 need.intimacy per story hour, so even the
        // shallowest rung more than offsets an hour of both; the need slope stays gentle because need.intimacy is the
        // ladder's own pressure signal (interest is need-keyed), so a steep decrement would starve later escalation.
        var depth = beat.StageNumber;
        var scaled = new[]
        {
            $"add(agent(wife).affect.arousal, {depth})",
            $"add(agent(wife).need.intimacy, -{(depth + 1) / 2})",
        };

        if (isCrossing)
        {
            // A crossing decides whether the rung lands. BOTH branches record something the ladder can read: the landed
            // branch writes the rung's intimacy-step, the flat branch writes intimacy-attempt, so a failed escalation is
            // still progress the next rung can gate on instead of leaving the chain with no fact at all. The state move
            // is scoped to the LANDED branch: a flat attempt advances the chain but does not satisfy the need, and the
            // FactType's base effect only fires on the landed fact either way.
            checks.Add(new StoryletCheck(
                "crossing",
                OutcomeClass.Crossing,
                Wife,
                "0.5",
                [
                    new StoryletOutcome("cross", [landed, .. scaled], new OutcomeContract(beat.Hints, []), false),
                    new StoryletOutcome("resist", [attempted], new OutcomeContract([], beat.Hints), false),
                ]));
        }

        // The pair has to be in the SAME PLACE: a ladder beat is a private encounter, and present(other) only means "on
        // stage" wherever that is, so it gated nothing. The next rung keys on the previous rung having been either LANDED
        // (intimacy-step) or ATTEMPTED (intimacy-attempt); a flat rung therefore advances the ladder instead of stalling
        // it, and the not-exists gates keep the SAME rung from firing again.
        var previous = previousBeatCode is null
            ? string.Empty
            : $" and (exists(fact('intimacy-step', {{a: wife, b: other, code: '{previousBeatCode}'}}))"
                + $" or exists(fact('intimacy-attempt', {{a: wife, b: other, code: '{previousBeatCode}'}})))";

        // Rung latency is STORY TIME, not a step cooldown: a per-storylet cooldown only blocks that exact id, so 1a, 1b,
        // 1c... each with their own cooldown would still chain every step. Requiring 30 minutes since the previous rung's
        // fact (landed or attempted) spaces the chain by the night's clock instead.
        var spacing = previousBeatCode is null
            ? string.Empty
            : $" and (since(fact('intimacy-step', {{a: wife, b: other, code: '{previousBeatCode}'}}), none: 9999) >= {RungSpacingMinutes}"
                + $" or since(fact('intimacy-attempt', {{a: wife, b: other, code: '{previousBeatCode}'}}), none: 9999) >= {RungSpacingMinutes})";

        var preconditions =
            $"together(wife, other){previous}{spacing}"
            + $" and not exists(fact('intimacy-step', {{a: wife, b: other, code: '{beat.BeatCode}'}}))"
            + $" and not exists(fact('intimacy-attempt', {{a: wife, b: other, code: '{beat.BeatCode}'}}))";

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
            Interest: RungInterest,
            Tags: ["ladder", "agenda:intimacy"],
            Checks: checks,
            // A rung with no crossing check always lands; only a crossing defers its fact to the outcome branch. The
            // scaled state move rides with the fact: top-level for an always-landing rung, in the landed branch for a
            // crossing one, so a flat attempt never lowers the need.
            Effects: isCrossing ? [] : [landed, .. scaled],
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
