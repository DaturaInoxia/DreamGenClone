using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

public sealed class IntensityExecutorTests
{
    private static readonly TimeframeProfile Timeframe = DramaFixtures.Timeframe(
        spanMinutes: 900,
        envelope:
        [
            new IntensityEnvelopePoint(0m, 0.33m, 2),
            new IntensityEnvelopePoint(0.33m, 1m, 5),
        ]);

    [Theory]
    [InlineData(100, 2)]
    [InlineData(301, 5)]
    [InlineData(900, 5)]
    public void EnvelopeCeiling_ReadsTheWindowCoveringTheClock(int offset, int expected)
    {
        var clock = offset;

        Assert.Equal(expected, IntensityExecutor.EnvelopeCeiling(Timeframe, clock));
    }

    [Fact]
    public void EnvelopeCeiling_ThrowsWhenNoWindowCoversTheClock()
    {
        var timeframe = DramaFixtures.Timeframe(spanMinutes: 900, envelope: [new IntensityEnvelopePoint(0m, 0.11m, 2)]);

        var ex = Assert.Throws<DramaConfigurationException>(
            () => IntensityExecutor.EnvelopeCeiling(timeframe, 200));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
    }

    [Theory]
    [InlineData(1, 5, 2, 1, 2)]
    [InlineData(1, 5, 400, 1, 5)]
    [InlineData(4, 5, 100, 2, 2)]
    public void PermittedWindow_IsCappedByTheEnvelopeAndTheOperatorCeiling(
        int floor,
        int ceiling,
        int offset,
        int expectedFloor,
        int expectedCeiling)
    {
        var clock = offset;
        var window = IntensityExecutor.PermittedWindow(Timeframe, clock, DramaFixtures.Settings(floor: floor, ceiling: ceiling).Intensity);

        Assert.Equal(expectedFloor, window.Floor);
        Assert.Equal(expectedCeiling, window.Ceiling);
    }

    [Theory]
    [InlineData(3, 400, 3)]
    [InlineData(4, 100, 2)]
    public void PermittedWindow_PinsTheRung_CappedByTheEnvelope(int pin, int offset, int expected)
    {
        var clock = offset;
        var window = IntensityExecutor.PermittedWindow(
            Timeframe,
            clock,
            DramaFixtures.Settings(floor: 1, ceiling: 5, pin: pin).Intensity);

        Assert.Equal(expected, window.Floor);
        Assert.Equal(expected, window.Ceiling);
    }

    [Fact]
    public void Resolve_CapsTheBandTopAtTheEnvelopeCeiling()
    {
        var clock = 100;
        var decision = IntensityExecutor.Resolve(
            Timeframe,
            clock,
            DramaFixtures.Settings(floor: 1, ceiling: 5).Intensity,
            new IntensityBand(2, 5),
            Rungs(),
            FullyCharged);

        Assert.Equal(2, decision.Rung);
        Assert.Equal("rung.2", decision.Definition.Label);
        Assert.Equal(2, decision.Window.Ceiling);
    }

    [Fact]
    public void Resolve_NeverExceedsTheStoryletBand()
    {
        var clock = 400;
        var decision = IntensityExecutor.Resolve(
            Timeframe,
            clock,
            DramaFixtures.Settings(floor: 1, ceiling: 5).Intensity,
            new IntensityBand(1, 2),
            Rungs(),
            FullyCharged);

        Assert.Equal(2, decision.Rung);
    }

    [Fact]
    public void Resolve_ThrowsWhenTheChosenRungHasNoDefinition()
    {
        var clock = 400;

        var ex = Assert.Throws<DramaConfigurationException>(
            () => IntensityExecutor.Resolve(
                Timeframe,
                clock,
                DramaFixtures.Settings(floor: 1, ceiling: 5).Intensity,
                new IntensityBand(4, 4),
                // A catalog with a hole where rung 4 should be: the resolved rung has no definition.
                [Rung(1), Rung(2), Rung(3), Rung(5)],
                Neutral));

        Assert.Equal("DRAMA-CFG-001", ex.Code);
    }

    /// <summary>Every A-41 input at its hottest: aroused, established, alone, unconflicted. <c>heat = 1</c>.</summary>
    private static readonly RungContext FullyCharged = new(Privacy: 100m, Arousal: 100m, IntimacySteps: 3, Guilt: 0m, Tension: 0m);

    /// <summary>A party in a crowded room: the situation the old rule always read as "the top of the band".</summary>
    private static readonly RungContext Neutral = new(Privacy: 25m, Arousal: 25m, IntimacySteps: 0, Guilt: 10m, Tension: 25m);

    /// <summary>The measured "charged state": arousal 60, two prior rungs, a private room, modest guilt and tension.</summary>
    private static readonly RungContext Charged = new(Privacy: 75m, Arousal: 60m, IntimacySteps: 2, Guilt: 15m, Tension: 40m);

    [Fact]
    public void Heat_RisesWithArousalPrivacyAndHistory_AndFallsWithInhibitingAffect()
    {
        var neutral = IntensityExecutor.Heat(Neutral);

        // Arousal alone.
        var aroused = IntensityExecutor.Heat(Neutral with { Arousal = 80m });
        Assert.True(aroused > neutral, $"arousal did not raise heat: {neutral} -> {aroused}");

        // Privacy alone.
        var privateRoom = IntensityExecutor.Heat(Neutral with { Privacy = 90m });
        Assert.True(privateRoom > neutral, $"privacy did not raise heat: {neutral} -> {privateRoom}");

        // The pair's intimacy history alone.
        var history = IntensityExecutor.Heat(Neutral with { IntimacySteps = 2 });
        Assert.True(history > neutral, $"intimacy history did not raise heat: {neutral} -> {history}");

        // Inhibiting affect (guilt, then tension) lowers it.
        var guilty = IntensityExecutor.Heat(Neutral with { Guilt = 90m });
        var tense = IntensityExecutor.Heat(Neutral with { Tension = 90m });
        Assert.True(guilty < neutral, $"guilt did not lower heat: {neutral} -> {guilty}");
        Assert.True(tense < neutral, $"tension did not lower heat: {neutral} -> {tense}");

        // The charged state is hotter than the party, and the extremes are 0 and 1.
        Assert.True(IntensityExecutor.Heat(Charged) > neutral);
        Assert.Equal(0m, IntensityExecutor.Heat(new RungContext(0m, 0m, 0, 100m, 100m)));
        Assert.Equal(1m, IntensityExecutor.Heat(FullyCharged));
    }

    [Fact]
    public void Resolve_SelectsTheRungFromTheSituation_NotFromTheTopOfTheBand()
    {
        // Band 2..5 at clock 400 (the envelope permits 5) - the state decides where in the band the moment sits.
        var neutral = IntensityExecutor.Resolve(
            Timeframe,
            400,
            DramaFixtures.Settings(floor: 1, ceiling: 5).Intensity,
            new IntensityBand(2, 5),
            Rungs(),
            Neutral);

        var charged = IntensityExecutor.Resolve(
            Timeframe,
            400,
            DramaFixtures.Settings(floor: 1, ceiling: 5).Intensity,
            new IntensityBand(2, 5),
            Rungs(),
            Charged);

        // Before A-41 both of these were 5 (the top of the band, capped by the envelope).
        Assert.Equal(3, neutral.Rung);
        Assert.Equal(4, charged.Rung);
        Assert.True(charged.Rung > neutral.Rung, $"charged rung {charged.Rung} did not exceed neutral {neutral.Rung}");
    }

    [Fact]
    public void Resolve_StillCapsAChargedRungAtTheEnvelopeCeiling()
    {
        // Clock 100 permits rung 2 only; a fully charged state cannot spend more than the envelope allows.
        var decision = IntensityExecutor.Resolve(
            Timeframe,
            100,
            DramaFixtures.Settings(floor: 1, ceiling: 5).Intensity,
            new IntensityBand(1, 5),
            Rungs(),
            FullyCharged);

        Assert.Equal(2, decision.Rung);
        Assert.Equal(2, decision.Window.Ceiling);
    }

    [Fact]
    public void Resolve_LeavesADegenerateBandAlone()
    {
        // Every ladder rung is authored as a single rung (the rung IS the code's depth); heat cannot move it.
        var cold = IntensityExecutor.Resolve(
            Timeframe,
            400,
            DramaFixtures.Settings(floor: 1, ceiling: 5).Intensity,
            new IntensityBand(3, 3),
            Rungs(),
            Neutral);

        var hot = IntensityExecutor.Resolve(
            Timeframe,
            400,
            DramaFixtures.Settings(floor: 1, ceiling: 5).Intensity,
            new IntensityBand(3, 3),
            Rungs(),
            FullyCharged);

        Assert.Equal(3, cold.Rung);
        Assert.Equal(3, hot.Rung);
    }

    [Theory]
    [InlineData(1, 4, 1, 4, 1.0)]
    [InlineData(1, 4, 1, 2, 0.5)]
    [InlineData(1, 2, 3, 5, 0.0)]
    public void EnvelopeFit_IsThePermittedShareOfTheBand(int bandMin, int bandMax, int floor, int ceiling, double expected)
    {
        var fit = IntensityExecutor.EnvelopeFit(new IntensityBand(bandMin, bandMax), new IntensityWindow(floor, ceiling));

        Assert.Equal((decimal)expected, fit);
    }

    [Theory]
    [InlineData(0, 2)]
    [InlineData(3, 2)]
    public void Resolve_ThrowsOnAnInvalidBand(int bandMin, int bandMax)
    {
        var ex = Assert.Throws<DramaConfigurationException>(
            () => IntensityExecutor.Resolve(
                Timeframe,
                400,
                DramaFixtures.Settings().Intensity,
                new IntensityBand(bandMin, bandMax),
                Rungs(),
                FullyCharged));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
    }

    private static IReadOnlyList<IntensityRungEntry> Rungs()
        =>
        [
            Rung(1),
            Rung(2),
            Rung(3),
            Rung(4),
            Rung(5),
        ];

    private static IntensityRungEntry Rung(int rung)
        => new(
            rung,
            new IntensityRung(
                rung,
                $"rung.{rung}",
                new IntensityDirectives("scene", "prose", "voice", "tone", "focus", "heat"),
                [],
                [],
                "BuildUp"));
}
