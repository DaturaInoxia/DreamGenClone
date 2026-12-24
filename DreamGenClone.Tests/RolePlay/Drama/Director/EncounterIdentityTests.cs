using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-223 (2026-12-07, session 4b3599b7): the ONE encounter identity, derived from committed facts. The epoch is the
/// night's encounter ordinal (the count of committed <c>scene-open</c> facts) and is stable across a <c>scene-close</c>:
/// that stability is what stops the one-reaction round from emptying itself after the first close.
/// </summary>
public sealed class EncounterIdentityTests
{
    [Theory]
    [InlineData(0, 1)]
    [InlineData(12, 3)]
    [InlineData(int.MaxValue, int.MaxValue)]
    public void DurableEncounterId_RoundTripsWithoutChangingPersistedShape(int openingStep, int sceneNumber)
    {
        var id = EncounterId.ForOpening(openingStep, sceneNumber);
        var plan = DramaFixtures.Plan("party.smalltalk") with { EncounterId = id };
        var json = JsonSerializer.Serialize(plan, DramaJson.Options);
        using var document = JsonDocument.Parse(json);

        Assert.Equal($"{{\"value\":\"{id.Value}\"}}", document.RootElement.GetProperty("encounterId").GetRawText());
        var restored = JsonSerializer.Deserialize<StepPlan>(json, DramaJson.Options);

        Assert.NotNull(restored);
        Assert.Equal(id, restored.EncounterId);
        Assert.Equal(json, JsonSerializer.Serialize(restored, DramaJson.Options));
    }

    [Fact]
    public void HistoricalPlanWithoutDurableEncounterId_RoundTripsWithoutInventingOne()
    {
        var json = JsonSerializer.Serialize(DramaFixtures.Plan("party.smalltalk"), DramaJson.Options);
        using var document = JsonDocument.Parse(json);
        Assert.False(document.RootElement.TryGetProperty("encounterId", out _));

        var restored = JsonSerializer.Deserialize<StepPlan>(json, DramaJson.Options);

        Assert.NotNull(restored);
        Assert.Null(restored.EncounterId);
        Assert.Equal(json, JsonSerializer.Serialize(restored, DramaJson.Options));
    }

    [Theory]
    [InlineData("enc:01:1")]
    [InlineData("enc:1:01")]
    [InlineData("enc:-1:1")]
    [InlineData("enc:1:0")]
    [InlineData("enc:2147483648:1")]
    [InlineData("enc:1:2147483648")]
    [InlineData("ENC:1:1")]
    [InlineData("enc:1")]
    [InlineData(" enc:1:1")]
    [InlineData("enc:1:1 ")]
    public void DurableEncounterId_DeserializationUsesTheCanonicalParseContract(string value)
    {
        var json = JsonSerializer.Serialize(new { value }, DramaJson.Options);
        var parseError = Assert.Throws<DramaConfigurationException>(() => EncounterId.Parse(value));
        var jsonError = Assert.Throws<DramaConfigurationException>(
            () => JsonSerializer.Deserialize<EncounterId>(json, DramaJson.Options));

        Assert.Equal("DRAMA-CFG-003", jsonError.Code);
        Assert.Equal(parseError.Message, jsonError.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void DurableEncounterId_EmptyValuesFailTheParseContract(string value)
    {
        var json = JsonSerializer.Serialize(new { value }, DramaJson.Options);

        Assert.Throws<ArgumentException>(() => JsonSerializer.Deserialize<EncounterId>(json, DramaJson.Options));
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"value\":null}")]
    [InlineData("{\"value\":123}")]
    [InlineData("\"enc:1:1\"")]
    [InlineData("{\"value\":\"enc:1:1\",\"value\":\"enc:2:1\"}")]
    public void DurableEncounterId_MalformedShapeFailsExplicitly(string json)
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<EncounterId>(json, DramaJson.Options));
    }

    [Fact]
    public void TheEpoch_IsZeroBeforeTheFirstScene_AndTheNumberIsThePairs()
    {
        var context = SceneSelectionContext.For([], [Wife(), Other()], stepIndex: 1, DramaFixtures.PostEncounterPolicy());

        Assert.NotNull(context);
        Assert.Equal(EncounterIdentity.None, context!.Encounter);
        Assert.False(context.Encounter.IsOpen);
    }

    [Fact]
    public void AnOpenScene_CarriesItsNumberAndEpoch()
    {
        var facts = new List<Fact>
        {
            Fact("scene-open", 1, ("a", "w"), ("b", "o"), ("scene", 1m)),
        };

        var context = SceneSelectionContext.ForLegacy(facts, [Wife(), Other()], stepIndex: 3, DramaFixtures.PostEncounterPolicy());

        Assert.NotNull(context);
        Assert.True(context!.Encounter.IsOpen);
        Assert.Equal(1, context.Encounter.Number);
        Assert.Equal(1, context.Encounter.Epoch);
    }

    [Fact]
    public void AnOpenV2Scene_CarriesItsDurableEncounterId()
    {
        var id = EncounterId.ForOpening(1, 1);
        var facts = new List<Fact>
        {
            Fact(
                "scene-open",
                1,
                (EncounterFrame.Args.Encounter, id.Value),
                ("a", "w"),
                ("b", "o"),
                ("scene", 1m)),
        };

        var context = SceneSelectionContext.For(facts, [Wife(), Other()], stepIndex: 2, DramaFixtures.PostEncounterPolicy());

        Assert.NotNull(context);
        Assert.Equal(id, context!.EncounterId);
    }

    [Fact]
    public void AClosedScene_KeepsTheLastNumberAndTheSameEpoch()
    {
        // D-223's exact shape: the close ends the scene, not the encounter run. The epoch must NOT fall back to 0 here —
        // that fallback is what made the round's walk-back read "another scene" on the first beat after the close.
        var facts = new List<Fact>
        {
            Fact("scene-open", 1, ("a", "w"), ("b", "o"), ("scene", 1m)),
            Fact("scene-close", 4, ("a", "w"), ("b", "o"), ("reason", "interruption"), ("scene", 1m)),
        };

        var context = SceneSelectionContext.ForLegacy(facts, [Wife(), Other()], stepIndex: 5, DramaFixtures.PostEncounterPolicy());

        Assert.NotNull(context);
        Assert.False(context!.Encounter.IsOpen);
        Assert.Equal(1, context.Encounter.Number);
        Assert.Equal(1, context.Encounter.Epoch);
    }

    [Fact]
    public void TheNextScene_AdvancesTheEpoch()
    {
        var facts = new List<Fact>
        {
            Fact("scene-open", 1, ("a", "w"), ("b", "o"), ("scene", 1m)),
            Fact("scene-close", 4, ("a", "w"), ("b", "o"), ("reason", "interruption"), ("scene", 1m)),
            Fact("scene-open", 9, ("a", "w"), ("b", "o"), ("scene", 2m)),
        };

        var context = SceneSelectionContext.ForLegacy(facts, [Wife(), Other()], stepIndex: 10, DramaFixtures.PostEncounterPolicy());

        Assert.NotNull(context);
        Assert.True(context!.Encounter.IsOpen);
        Assert.Equal(2, context.Encounter.Number);
        Assert.Equal(2, context.Encounter.Epoch);
    }

    [Fact]
    public void Opening_MovesTheIdentityToTheSceneTheBeatStarts()
    {
        var closed = new EncounterIdentity(1, IsOpen: false, Epoch: 1);

        var opening = closed.Opening();

        Assert.Equal(2, opening.Number);
        Assert.True(opening.IsOpen);
        Assert.Equal(2, opening.Epoch);
    }

    private static AgentRuntime Wife() => DramaFixtures.Agent("w", DramaRoles.Wife);

    private static AgentRuntime Other() => DramaFixtures.Agent("o", DramaRoles.Other);

    private static Fact Fact(string type, int step, params (string Key, object Value)[] args)
    {
        var sorted = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (key, value) in args)
        {
            sorted[key] = value;
        }

        return new Fact(
            $"{type}:{step}",
            type,
            sorted,
            "Engine",
            "Private",
            Truth: true,
            ClockMinute: step * 10,
            StepIndex: step,
            IsMilestone: false,
            PlannedCheckId: null,
            EvidenceSpan: null);
    }
}
