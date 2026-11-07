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
            Rungs());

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
            Rungs());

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
                Rungs()));

        Assert.Equal("DRAMA-CFG-001", ex.Code);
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
                Rungs()));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
    }

    private static IReadOnlyList<IntensityRungEntry> Rungs()
        =>
        [
            Rung(1),
            Rung(2),
            Rung(3),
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
