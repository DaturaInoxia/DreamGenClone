using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.RolePlay.Drama;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// Slice 1: the wife's display risk/thrill is her belief about her husband's proximity and the personality she knows,
/// never the engine's omniscient truth or the husband's private knowledge/stance. The reader is display-only.
/// </summary>
public sealed class DisplayRiskTests
{
    private const string WifeId = "becky";
    private const string OtherId = "dean";
    private const string HusbandId = "ken";
    private static readonly DisplayRiskSettings Policy = DramaFixtures.DisplayRiskPolicy();

    [Fact]
    public void AnOpenNearbyHusband_RaisesHerBelievedRisk_AndTheBoundedThrill()
    {
        var reading = DisplayRisk.Of(State(), DramaFixtures.LivingRoom, WifeId, HusbandId, beatIndex: 2, Policy);

        Assert.True(reading.HusbandBelievedNear);
        Assert.Equal(Policy.BelievedNearThrillBonus, reading.ThrillBonus);
        Assert.True(reading.Risk > 0m);
    }

    [Fact]
    public void AConcealedHusband_SheCannotBelieveNear_AddsNoRisk()
    {
        var state = State(facts:
        [
            DramaFixtures.MakeFact("c1", "concealed", clockMinute: 100,
                ("agent", HusbandId), ("cover", "curtain")),
        ]);

        var reading = DisplayRisk.Of(state, DramaFixtures.LivingRoom, WifeId, HusbandId, beatIndex: 2, Policy);

        Assert.False(reading.HusbandBelievedNear);
        Assert.Equal(0m, reading.Risk);
        Assert.Equal(0m, reading.ThrillBonus);
    }

    [Fact]
    public void HiddenKnowledgeAndPrivateStance_DoNotChangeHerRisk()
    {
        var baseline = DisplayRisk.Of(State(), DramaFixtures.LivingRoom, WifeId, HusbandId, beatIndex: 2, Policy);
        var state = State(facts:
        [
            DramaFixtures.MakeFact("h1", "hides-knows", clockMinute: 100,
                ("a", HusbandId), ("b", WifeId)),
            DramaFixtures.MakeFact("k1", "knows-she-does-not", clockMinute: 100,
                ("a", HusbandId), ("b", WifeId)),
            DramaFixtures.MakeFact("w1", "watched", clockMinute: 100,
                ("a", HusbandId), ("b", WifeId)),
            DramaFixtures.MakeFact("s1", "husband-stance", clockMinute: 100,
                ("a", HusbandId), ("b", WifeId), ("stance", "watches")),
        ]);

        var after = DisplayRisk.Of(state, DramaFixtures.LivingRoom, WifeId, HusbandId, beatIndex: 2, Policy);

        Assert.Equal(baseline.Risk, after.Risk);
        Assert.Equal(baseline.ThrillBonus, after.ThrillBonus);
    }

    [Fact]
    public void HerLastKnownSighting_Counts_EvenWhenHisTrueLocationIsElsewhere()
    {
        var state = State(
            husbandLocation: DramaFixtures.Kitchen,
            facts:
            [
                DramaFixtures.MakeFact("seen-1", "seen", clockMinute: 100,
                    ("observer", WifeId), ("target", HusbandId), ("loc", DramaFixtures.LivingRoom)),
            ]);

        var reading = DisplayRisk.Of(state, DramaFixtures.LivingRoom, WifeId, HusbandId, beatIndex: 2, Policy);

        Assert.True(reading.HusbandBelievedNear);
        Assert.Equal(DramaFixtures.LivingRoom, reading.BelievedLocationId);
    }

    [Fact]
    public void HerKnownAttentiveness_ChangesTheRisk_NotTheBelievedPresence()
    {
        var attentive = DisplayRisk.Of(
            State(perceptiveness: 80m, attentiveness: 80m),
            DramaFixtures.LivingRoom,
            WifeId,
            HusbandId,
            beatIndex: 2,
            Policy);
        var oblivious = DisplayRisk.Of(
            State(perceptiveness: 0m, attentiveness: 0m),
            DramaFixtures.LivingRoom,
            WifeId,
            HusbandId,
            beatIndex: 2,
            Policy);

        Assert.True(attentive.HusbandBelievedNear);
        Assert.True(oblivious.HusbandBelievedNear);
        Assert.True(attentive.Risk > oblivious.Risk);
    }

    [Fact]
    public void MissingDisplayRiskSettings_FailsDramaCfg002()
    {
        var error = Assert.Throws<DramaConfigurationException>(
            () => DisplayRisk.Of(State(), DramaFixtures.LivingRoom, WifeId, HusbandId, beatIndex: 2, null!));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("displayRisk", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AuthoredDisplayRiskSettings_ControlFloorRisksAndThrillBonus()
    {
        var custom = new DisplayRiskSettings(
            KnownAttentiveFloor: 90m,
            AttentiveNearRisk: 2.5m,
            ObliviousNearRisk: 0.25m,
            BelievedNearThrillBonus: 3m);

        var belowFloor = DisplayRisk.Of(
            State(perceptiveness: 80m, attentiveness: 80m),
            DramaFixtures.LivingRoom,
            WifeId,
            HusbandId,
            beatIndex: 2,
            custom);
        var aboveFloor = DisplayRisk.Of(
            State(perceptiveness: 95m, attentiveness: 95m),
            DramaFixtures.LivingRoom,
            WifeId,
            HusbandId,
            beatIndex: 2,
            custom);

        Assert.False(belowFloor.HusbandKnownAttentive);
        Assert.Equal(0.25m, belowFloor.Risk);
        Assert.Equal(3m, belowFloor.ThrillBonus);
        Assert.True(aboveFloor.HusbandKnownAttentive);
        Assert.Equal(2.5m, aboveFloor.Risk);
        Assert.Equal(3m, aboveFloor.ThrillBonus);
    }

    private static DramaState State(
        string husbandLocation = DramaFixtures.LivingRoom,
        decimal perceptiveness = 80m,
        decimal attentiveness = 80m,
        IReadOnlyList<Fact>? facts = null)
    {
        var husband = DramaFixtures.Agent(HusbandId, "husband", location: husbandLocation);
        husband.Dims["disposition.perceptiveness"] = perceptiveness;
        husband.Dims["disposition.attentiveness"] = attentiveness;

        return DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent(WifeId, "wife"),
                DramaFixtures.Agent(OtherId, "other"),
                husband,
            ],
            dyads: [DramaFixtures.Dyad(WifeId, OtherId)],
            facts: facts,
            clockMinute: 120,
            stepIndex: 1);
    }
}
