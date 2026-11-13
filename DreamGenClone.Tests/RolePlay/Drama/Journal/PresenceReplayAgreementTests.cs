using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Journal;

/// <summary>
/// FIX 1 regression, built from the live data of session <c>fe293606-e74b-4237-9143-37938f0d6a26</c> step 8. That step's
/// prose wrote two <c>moved</c> facts whose <c>loc</c> was the display name <c>"the garden"</c> while the scenario's ids
/// are <c>garden</c>; the committer refused both movements (<c>DRAMA-PRES-002</c>) and journaled exactly one move, the
/// declared <c>Dean → kitchen</c>. The snapshot at step 7 has Becky and Ken in the kitchen and Dean in the game room; the
/// snapshot at step 8 has all three in the kitchen. Replay must reproduce the recorded hash from the journaled delta
/// alone: the two <c>moved</c> facts are events, not movements, and re-deriving presence from them would put Becky in
/// "the garden" and land on a different hash.
/// </summary>
public sealed class PresenceReplayAgreementTests
{
    private const string Becky = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string Dean = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string Ken = "e5043e83-e414-4ced-9f79-239623df0ab3";

    [Fact]
    public void LiveStep8_TwoRejectedProseMoves_ReplaysToTheRecordedHash_AndNobodyFollowsThem()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(FixturePath()));
        var root = document.RootElement;
        var snapshotElement = root.GetProperty("snapshot");
        var step = root.GetProperty("step");

        var snapshot = JsonSerializer.Deserialize<DramaState>(
            snapshotElement.GetProperty("stateJson").GetString()!, DramaJson.Options)!;
        Assert.Equal(7, snapshot.StepIndex);
        Assert.Equal(snapshotElement.GetProperty("stateHash").GetString(), StateHasher.Compute(snapshot));

        var factsJson = step.GetProperty("factsJson").GetString()!;
        var deltasJson = step.GetProperty("deltasJson").GetString()!;
        var drawsJson = step.GetProperty("drawsJson").GetString()!;

        // The live shape: two prose-originated moves to the display name "the garden"...
        var facts = JsonSerializer.Deserialize<List<Fact>>(factsJson, DramaJson.Options)!;
        var proseMoves = facts
            .Where(fact => string.Equals(fact.FactTypeId, "moved", StringComparison.Ordinal))
            .ToList();
        Assert.Equal(2, proseMoves.Count);
        Assert.All(proseMoves, fact => Assert.Equal("the garden", fact.Args["loc"].ToString()));

        // ...and exactly one journaled move, the declared one (Dean was in the game room).
        var delta = DramaJournalDelta.Parse(deltasJson, 8);
        var declared = Assert.Single(delta.Moves);
        Assert.Equal(Dean, declared.AgentId);
        Assert.Equal("kitchen", declared.LocationId);

        var replay = JournalReplay.Apply(
            snapshot,
            7,
            [
                new JournalReplayStep(
                    8,
                    step.GetProperty("clockEnd").GetInt32(),
                    step.GetProperty("stateHashBefore").GetString(),
                    step.GetProperty("stateHashAfter").GetString(),
                    deltasJson,
                    factsJson,
                    drawsJson),
            ]);

        Assert.Equal(step.GetProperty("stateHashAfter").GetString(), replay.StateHash);
        Assert.Equal("kitchen", replay.State.Agents[Becky].LocationId);
        Assert.Equal("kitchen", replay.State.Agents[Ken].LocationId);
        Assert.Equal("kitchen", replay.State.Agents[Dean].LocationId);
        Assert.DoesNotContain(replay.State.Agents.Values, agent => agent.LocationId == "the garden");
    }

    private static string FixturePath()
        => Path.Combine(
            TestRepositoryRoot.Find(),
            "DreamGenClone.Tests",
            "RolePlay",
            "Drama",
            "Journal",
            "LegacyPayloads",
            "fe293606-step-8.json");
}
