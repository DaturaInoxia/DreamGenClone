using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// Slice 2 actor leg: willingness weights/thresholds, bounded state/other-man terms, believed-presence/personality
/// husband caution, Open-vs-not, and the named failure for a missing configured dimension. Secret stance facts are not
/// read by the risk reader.
/// </summary>
public sealed class ExposureRiskTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";
    private const string Garden = "garden";
    private const string Kitchen = "kitchen";

    [Fact]
    public void CautiousWife_IsCappedLower_ThanAnUninhibitedWife()
    {
        var cautiousState = State(
            WifeFor(exhibitionism: 0m, libido: 50m, arousal: 60m, thrill: 0m, receptivity: 40m, boundary: 80m),
            HusbandAt(Kitchen, attentive: false),
            [SeenHusband()]);
        var uninhibitedState = State(
            WifeFor(exhibitionism: 80m, libido: 80m, arousal: 80m, thrill: 70m, receptivity: 70m, boundary: 30m),
            HusbandAt(Kitchen, attentive: false),
            [SeenHusband()]);
        var cautious = ExposureRisk.Of(
            View(cautiousState),
            DramaFixtures.ExposureRisk(),
            Garden,
            Wife,
            Other,
            Husband,
            openKnowledge: false);
        var uninhibited = ExposureRisk.Of(
            View(uninhibitedState),
            DramaFixtures.ExposureRisk(),
            Garden,
            Wife,
            Other,
            Husband,
            openKnowledge: false);

        Assert.True(cautious.ActorCap < uninhibited.ActorCap);
        Assert.True(uninhibited.WifeCap > cautious.WifeCap);
    }

    [Fact]
    public void WatchfulHusbandBelievedNear_CapsAtTwo_UnlessTheKnowledgeStateIsOpen()
    {
        var state = State(
            HusbandAt(Garden, attentive: true),
            []
        );
        var open = ExposureRisk.Of(
            View(state),
            DramaFixtures.ExposureRisk(),
            Garden,
            Wife,
            Other,
            Husband,
            openKnowledge: true);
        var notOpen = ExposureRisk.Of(
            View(state),
            DramaFixtures.ExposureRisk(),
            Garden,
            Wife,
            Other,
            Husband,
            openKnowledge: false);

        Assert.Equal(2, notOpen.HusbandCap);
        Assert.Equal(3, open.HusbandCap);
        Assert.Equal(3, open.ActorCap);
    }

    [Fact]
    public void HusbandAllowsAndSecretStance_AreNotOpen_AndDoNotChangeTheCap()
    {
        var baselineState = State(HusbandAt(Kitchen, attentive: false), [SeenHusband()]);
        var allowsState = State(HusbandAt(Kitchen, attentive: false), [SeenHusband(), PairFact("allows", "husband-allows")]);
        var secretState = State(HusbandAt(Kitchen, attentive: false), [SeenHusband(), PairFact("hidden", "hides-knows")]);
        var acceptedState = State(HusbandAt(Kitchen, attentive: false), [SeenHusband(), PairFact("accepted", "accepted")]);

        Assert.NotEqual(KnowledgeState.Open, SituationKnowledge.Of(allowsState.Facts, Husband, Wife));
        Assert.NotEqual(KnowledgeState.Open, SituationKnowledge.Of(secretState.Facts, Husband, Wife));
        Assert.Equal(KnowledgeState.Open, SituationKnowledge.Of(acceptedState.Facts, Husband, Wife));

        var baseline = Risk(baselineState);
        Assert.Equal(baseline.ActorCap, Risk(allowsState).ActorCap);
        Assert.Equal(baseline.ActorCap, Risk(secretState).ActorCap);
        Assert.Equal(3, Risk(acceptedState, openKnowledge: true).HusbandCap);
    }

    [Fact]
    public void MissingConfiguredDimension_FailsDramaConfig002()
    {
        var other = DramaFixtures.Agent(Other, "other", location: Garden);
        other.Dims.Remove("drive.pursuit");
        var state = DramaFixtures.State(
            agents: [WifeFor(80m, 80m, 80m, 70m, 70m, 30m), other, HusbandAt(Kitchen, attentive: false)],
            facts: [SeenHusband()]);
        var error = Assert.Throws<DramaConfigurationException>(() => ExposureRisk.Of(
            DramaFixtures.View(state),
            DramaFixtures.ExposureRisk(),
            Garden,
            Wife,
            Other,
            Husband,
            openKnowledge: false));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("drive.pursuit", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void NegativeStateBonusMaxTiers_FailsEvenWhenStateScoreIsBelowThreshold()
    {
        var state = State(
            WifeFor(exhibitionism: 0m, libido: 0m, arousal: 0m, thrill: 0m, receptivity: 0m, boundary: 0m),
            HusbandAt(Kitchen, attentive: false),
            [SeenHusband()]);
        var settings = WithStateBonus(
            maxTiers: -1,
            threshold: 1m,
            weights: new Dictionary<string, decimal> { ["affect.arousal"] = 1m });

        var error = Assert.Throws<DramaConfigurationException>(() => Risk(state, settings));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("exposureRisk.stateBonus.maxTiers", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(4)]
    public void ValidStateBonusMaxTiers_IsUsedUnchangedWhenThresholdIsMet(int maxTiers)
    {
        var state = State(
            WifeFor(exhibitionism: 0m, libido: 0m, arousal: 50m, thrill: 0m, receptivity: 0m, boundary: 0m),
            HusbandAt(Kitchen, attentive: false),
            [SeenHusband()]);
        var settings = WithStateBonus(
            maxTiers,
            threshold: 0m,
            weights: new Dictionary<string, decimal> { ["affect.arousal"] = 1m });

        Assert.Equal(maxTiers, Risk(state, settings).StateBonus);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(2)]
    public void InvalidOtherManMaxTierDelta_FailsDramaCfg002(int invalidDelta)
    {
        var state = State(
            WifeFor(exhibitionism: 80m, libido: 80m, arousal: 80m, thrill: 70m, receptivity: 70m, boundary: 30m),
            HusbandAt(Kitchen, attentive: false),
            [SeenHusband()]);
        var settings = DramaFixtures.ExposureRisk();
        settings = settings with
        {
            OtherMan = settings.OtherMan with { MaxTierDelta = invalidDelta },
        };

        var error = Assert.Throws<DramaConfigurationException>(() => Risk(state, settings));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("exposureRisk.otherMan.maxTierDelta", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0, 80, 0)]
    [InlineData(1, 80, 1)]
    [InlineData(1, 0, -1)]
    public void ValidOtherManMaxTierDelta_AppliesSignWithoutClamping(int maxTierDelta, int pursuit, int expectedDelta)
    {
        var other = DramaFixtures.Agent(Other, "other", location: Garden);
        other.Dims["drive.pursuit"] = pursuit;
        other.Dims["disposition.assertiveness"] = pursuit;
        other.Dims["disposition.discretion"] = pursuit == 0 ? 100m : 0m;
        var state = DramaFixtures.State(
            agents:
            [
                WifeFor(exhibitionism: 80m, libido: 80m, arousal: 80m, thrill: 70m, receptivity: 70m, boundary: 30m),
                other,
                HusbandAt(Kitchen, attentive: false),
            ],
            facts: [SeenHusband()]);
        var settings = DramaFixtures.ExposureRisk();
        settings = settings with
        {
            OtherMan = settings.OtherMan with { MaxTierDelta = maxTierDelta },
        };

        Assert.Equal(expectedDelta, Risk(state, settings).OtherManDelta);
    }

    private static ExposureRiskReading Risk(DramaState state, bool openKnowledge = false)
        => ExposureRisk.Of(
            DramaFixtures.View(state),
            DramaFixtures.ExposureRisk(),
            Garden,
            Wife,
            Other,
            Husband,
            openKnowledge);

    private static ExposureRiskReading Risk(
        DramaState state,
        ExposureRiskSettings settings,
        bool openKnowledge = false)
        => ExposureRisk.Of(
            DramaFixtures.View(state),
            settings,
            Garden,
            Wife,
            Other,
            Husband,
            openKnowledge);

    private static ExposureRiskSettings WithStateBonus(
        int maxTiers,
        decimal threshold,
        IReadOnlyDictionary<string, decimal> weights)
    {
        var settings = DramaFixtures.ExposureRisk();
        return settings with
        {
            StateBonus = settings.StateBonus with
            {
                MaxTiers = maxTiers,
                Threshold = threshold,
                Weights = weights
            }
        };
    }

    private static DramaState State(AgentRuntime husband, IReadOnlyList<Fact> facts)
        => State(WifeFor(80m, 80m, 80m, 70m, 70m, 30m), husband, facts);

    private static DramaState State(AgentRuntime wife, AgentRuntime husband, IReadOnlyList<Fact> facts)
        => DramaFixtures.State(
            agents: [wife, DramaFixtures.Agent(Other, "other", location: Garden), husband],
            facts: facts);

    private static StateCelView View(DramaState state) => DramaFixtures.View(state);

    private static AgentRuntime WifeFor(
        decimal exhibitionism,
        decimal libido,
        decimal arousal,
        decimal thrill,
        decimal receptivity,
        decimal boundary)
    {
        var wife = DramaFixtures.Agent(Wife, "wife", arousal: arousal, location: Garden);
        wife.Dims["disposition.exhibitionism"] = exhibitionism;
        wife.Dims["sex.libido"] = libido;
        wife.Dims["affect.thrill"] = thrill;
        wife.Dims["disposition.receptivity"] = receptivity;
        wife.Dims["disposition.boundaryFirmness"] = boundary;
        return wife;
    }

    private static AgentRuntime HusbandAt(string location, bool attentive)
    {
        var husband = DramaFixtures.Agent(Husband, "husband", location: location);
        husband.Dims["disposition.attentiveness"] = attentive ? 80m : 20m;
        husband.Dims["disposition.perceptiveness"] = attentive ? 80m : 40m;
        return husband;
    }

    private static Fact SeenHusband()
        => DramaFixtures.MakeFact("seen", "seen", 95, ("observer", Wife), ("target", Husband), ("loc", Kitchen));

    private static Fact PairFact(string id, string type)
        => DramaFixtures.MakeFact(id, type, 95, ("a", Wife), ("b", Husband));
}
