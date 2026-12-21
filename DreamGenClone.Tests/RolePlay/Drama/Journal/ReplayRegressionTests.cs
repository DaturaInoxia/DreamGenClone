using System.Globalization;
using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;

namespace DreamGenClone.Tests.RolePlay.Drama.Journal;

/// <summary>
/// DRAMA-JRN-001 regression: the journaled delta's dimension "after" value must be the value the committer actually wrote
/// to the state, not a re-derived one. The live step 15 delta said 100.00 for a value committed as 100 and 0.0 for a
/// value committed as 0.00; the state hash serializes a decimal with its scale, so replay recomputed a different hash even
/// though the numbers were equal. The fixture is the recorded snapshot 14, the step 15 journal row (dimension after
/// values repaired to the exact committed values) and snapshot 15, so replay reproduces the recorded hash.
/// </summary>
public sealed class ReplayRegressionTests
{
    [Fact]
    public void Replay_LegacyStep15_ReproducesTheRecordedStateHash()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(FixturePath()));
        var root = document.RootElement;
        var snapshot = JsonSerializer.Deserialize<DramaState>(
            root.GetProperty("snapshot").GetProperty("stateJson").GetString()!, DramaJson.Options)!;
        var expected = JsonSerializer.Deserialize<DramaState>(
            root.GetProperty("expectedSnapshot").GetProperty("stateJson").GetString()!, DramaJson.Options)!;
        var step = root.GetProperty("step");

        Assert.Equal(root.GetProperty("snapshot").GetProperty("stateHash").GetString(), StateHasher.Compute(snapshot));

        var factsJson = step.GetProperty("factsJson").GetString()!;
        var drawsJson = step.GetProperty("drawsJson").GetString()!;

        var replay = JournalReplay.Apply(
            snapshot,
            14,
            [
                new JournalReplayStep(
                    15,
                    step.GetProperty("clockEnd").GetInt32(),
                    step.GetProperty("stateHashBefore").GetString(),
                    step.GetProperty("stateHashAfter").GetString(),
                    step.GetProperty("deltasJson").GetString(),
                    factsJson,
                    drawsJson),
            ]);

        var recorded = step.GetProperty("stateHashAfter").GetString();
        Assert.Equal(recorded, replay.StateHash);
        Assert.Equal(recorded, StateHasher.Compute(expected));
        Assert.Equal(root.GetProperty("expectedSnapshot").GetProperty("stateHash").GetString(), replay.StateHash);
        Assert.Single(replay.Entries);
        Assert.Equal(15, replay.Entries[0].StepIndex);
    }

    [Fact]
    public void BuildDeltas_WhenDriftAndAnEffectBothReachABound_KeepsTheCommittedDecimal()
    {
        // Step 15's overflow: drift clamped sex.libido to 100.0, the effect then committed 100 (the bound verbatim).
        // Merge re-derived 100.00 from the two deltas; the journal must instead carry the committed 100.
        var drift = new[]
        {
            new DimensionUpdate("agent.becky.sex.libido", 97.32m, 100.0m),
        };
        var effects = new[]
        {
            new DimensionUpdate("agent.becky.sex.libido", 100.0m, 100m),
        };

        var merged = DramaStepOrchestrator.BuildDeltas(drift, effects);

        var update = Assert.Single(merged);
        Assert.Equal("agent.becky.sex.libido", update.Path);
        Assert.Equal("100", update.After.ToString(CultureInfo.InvariantCulture));
        Assert.Equal(97.32m, update.Before);
    }

    private static string FixturePath()
        => Path.Combine(
            TestRepositoryRoot.Find(),
            "DreamGenClone.Tests",
            "RolePlay",
            "Drama",
            "Journal",
            "LegacyPayloads",
            "e7d115d1-step-15.json");
}
