using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;

namespace DreamGenClone.Tests.RolePlay.Drama.World;

/// <summary>
/// The clock advances by the storylet's own scene duration plus any gap declared before the beat (TIME-TEMPO-GRANULARITY
/// sections 3 and 4). Tempo is narrative speed and carries no minutes, so nothing here reads a <c>TempoBounds</c> at all -
/// the signature is what makes that true, and these tests pin the behaviour that replaced the old band-and-jitter rule.
/// </summary>
public sealed class WorldAdvancerTests
{
    private const ulong Seed = 0x5EEDUL;

    [Theory]
    [InlineData(0.00)]
    [InlineData(0.10)]
    [InlineData(0.25)]
    [InlineData(0.50)]
    [InlineData(0.75)]
    [InlineData(0.99)]
    public void Advance_StaysInsideTheSceneDuration(double draw)
    {
        var scene = DramaFixtures.Duration(10, 40);

        var minutes = WorldAdvancer.AdvanceMinutes(scene, DramaFixtures.NoGap, (decimal)draw);

        Assert.InRange(minutes, scene.Min, scene.Max);
    }

    [Fact]
    public void Advance_GapAddsToTheSceneDuration()
    {
        var scene = DramaFixtures.Duration(10, 10);
        var gap = new DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.MinuteRange(60, 60);

        var minutes = WorldAdvancer.AdvanceMinutes(scene, gap, 0.5m);

        Assert.Equal(70, minutes);
    }

    /// <summary>
    /// The acceptance case for step 7: a season-long scenario is reached by the GAPS between beats, not by stretching the
    /// beats themselves. Scenes stay short in both; only the elisions differ.
    /// </summary>
    [Fact]
    public void Advance_TheSameShortScenes_ReachANightAndASeasonAlike()
    {
        var scene = DramaFixtures.Duration(15, 15);
        var night = DramaFixtures.Timeframe(spanMinutes: 960);
        var season = DramaFixtures.Timeframe(spanMinutes: 130_000);

        // Ten beats with no gap: a night is nearly over, a season has barely started.
        Assert.Equal(150, TotalMinutes(scene, DramaFixtures.NoGap, night, beats: 10));
        Assert.Equal(150, TotalMinutes(scene, DramaFixtures.NoGap, season, beats: 10));

        // Ten beats with a two-day elision each: the season is reached, the night cannot be.
        var elision = new DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.MinuteRange(2880, 2880);
        Assert.Equal(WorldAdvancer.EndMinute(night), TotalMinutes(scene, elision, night, beats: 10));
        Assert.Equal(28_950, TotalMinutes(scene, elision, season, beats: 10));
    }

    private static int TotalMinutes(
        DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.MinuteRange scene,
        DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.MinuteRange gap,
        DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.TimeframeProfile timeframe,
        int beats)
    {
        var clock = new WorldClock(WorldAdvancer.StartMinute(timeframe));

        for (var i = 0; i < beats; i++)
        {
            if (clock.Minute >= WorldAdvancer.EndMinute(timeframe))
            {
                break;
            }

            clock = WorldAdvancer.Advance(clock, "tempo.steady", scene, gap, timeframe, 0x5EEDUL, i, "advance").ClockEnd;
        }

        return clock.Minute;
    }

    [Fact]
    public void Advance_DrawVariesTheDuration_ButNeverLeavesIt()
    {
        var scene = DramaFixtures.Duration(10, 40);
        var timeframe = DramaFixtures.Timeframe();
        var seen = new HashSet<int>();
        var clock = new WorldClock(WorldAdvancer.StartMinute(timeframe));

        for (long index = 0; index < 8; index++)
        {
            var advance = WorldAdvancer.Advance(clock, "tempo.steady", scene, DramaFixtures.NoGap, timeframe, Seed, index, "advance");

            Assert.InRange(advance.AdvanceMinutes, scene.Min, scene.Max);
            Assert.Equal(clock.Minute + advance.AdvanceMinutes, advance.ClockEnd.Minute);
            seen.Add(advance.AdvanceMinutes);
            clock = advance.ClockEnd;
        }

        Assert.True(seen.Count > 1, "the world.jitter stream must vary the duration inside the declared range");
    }

    [Fact]
    public void Advance_StopsAtTheTimelineEnd()
    {
        var scene = DramaFixtures.Duration(240, 480);
        var timeframe = DramaFixtures.Timeframe(spanMinutes: 120);
        var clock = new WorldClock(WorldAdvancer.StartMinute(timeframe) + 60);

        var advance = WorldAdvancer.Advance(clock, "tempo.push", scene, DramaFixtures.NoGap, timeframe, Seed, 0, "advance");

        Assert.Equal(WorldAdvancer.EndMinute(timeframe), advance.ClockEnd.Minute);
        Assert.Equal(60, advance.AdvanceMinutes);
        Assert.True(advance.ReachedTimelineEnd);
    }

    [Fact]
    public void Advance_OvernightStepCrossesMidnight()
    {
        var timeframe = DramaFixtures.Timeframe();
        var scene = DramaFixtures.Duration(360, 360);
        var clock = new WorldClock(280);

        var advance = WorldAdvancer.Advance(clock, "tempo.push", scene, DramaFixtures.NoGap, timeframe, Seed, 0, "overnight");

        Assert.True(advance.CrossesMidnight);
        Assert.Equal(0, WorldAdvancer.InstantOf(timeframe, clock).DayIndex);
        Assert.Equal(1, WorldAdvancer.InstantOf(timeframe, advance.ClockEnd).DayIndex);
        Assert.Equal(280 + 360, advance.ClockEnd.Minute);
    }

    [Fact]
    public void Advance_ThrowsWhenTheClockIsAtTheTimelineEnd()
    {
        var timeframe = DramaFixtures.Timeframe(spanMinutes: 60);
        var clock = new WorldClock(WorldAdvancer.EndMinute(timeframe));

        var ex = Assert.Throws<DramaConfigurationException>(
            () => WorldAdvancer.Advance(clock, "tempo.steady", DramaFixtures.Duration(), DramaFixtures.NoGap, timeframe, Seed, 0, "advance"));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
    }

    [Theory]
    [InlineData(-1, 20, 0, 0)]
    [InlineData(60, 30, 0, 0)]
    [InlineData(0, 0, -5, 5)]
    [InlineData(0, 0, 30, 10)]
    public void Advance_ThrowsOnAnInvalidDurationOrGap(int sceneMin, int sceneMax, int gapMin, int gapMax)
    {
        var scene = new DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.MinuteRange(sceneMin, sceneMax);
        var gap = new DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.MinuteRange(gapMin, gapMax);

        var ex = Assert.Throws<DramaConfigurationException>(
            () => WorldAdvancer.Advance(new WorldClock(300), "tempo.bad", scene, gap, DramaFixtures.Timeframe(), Seed, 0, "advance"));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
    }

    [Fact]
    public void Advance_RecordsTheAdvanceDraw()
    {
        var advance = WorldAdvancer.Advance(
            new WorldClock(300),
            "tempo.steady",
            DramaFixtures.Duration(),
            DramaFixtures.NoGap,
            DramaFixtures.Timeframe(),
            Seed,
            3,
            "advance");

        Assert.Equal(WorldAdvancer.JitterStream, advance.Draw.StreamName);
        Assert.Equal("world.jitter", advance.Draw.StreamName);
        Assert.Equal(3L, advance.Draw.Index);
        Assert.Equal("advance", advance.Draw.Purpose);
        Assert.InRange(advance.Draw.Value, 0m, 0.9999999999999999999999999999m);
        Assert.Equal("tempo.steady", advance.TempoId);
    }

    [Fact]
    public void Advance_IsDeterministicForTheSameSeedAndIndex()
    {
        var first = WorldAdvancer.Advance(new WorldClock(300), "tempo.steady", DramaFixtures.Duration(), DramaFixtures.NoGap, DramaFixtures.Timeframe(), Seed, 2, "advance");
        var second = WorldAdvancer.Advance(new WorldClock(300), "tempo.steady", DramaFixtures.Duration(), DramaFixtures.NoGap, DramaFixtures.Timeframe(), Seed, 2, "advance");

        Assert.Equal(first.Draw, second.Draw);
        Assert.Equal(first.ClockEnd, second.ClockEnd);
    }

    [Fact]
    public void StartAndEndMinute_AreStoryMinutesFromTheSessionStart()
    {
        var timeframe = DramaFixtures.Timeframe(startMinuteOfDay: 1140, spanMinutes: 900);

        Assert.Equal(0, WorldAdvancer.StartMinute(timeframe));
        Assert.Equal(900, WorldAdvancer.EndMinute(timeframe));
        Assert.Equal(new StoryInstant(0, 1140, 19), WorldAdvancer.InstantOf(timeframe, new WorldClock(0)));
        Assert.Equal(new StoryInstant(1, 0, 0), WorldAdvancer.InstantOf(timeframe, new WorldClock(300)));
    }

    [Fact]
    public void KeyOf_PublishesTheClockPathsWorldStoryletsRead()
    {
        var key = WorldAdvancer.KeyOf(new WorldClock(300));

        Assert.Equal(300, key.Minute);
        Assert.Equal(5, key.Hour);
        Assert.Equal(0, key.Day);
        Assert.Equal(300, key.MinuteOfDay);
    }

    [Fact]
    public void ClockKeyedWorldStorylets_KeepsOnlyWorldStoryletsWhosePreconditionsReadTheClock()
    {
        var clockKeyed = DramaFixtures.MakeStorylet(
            "world.bedtime",
            initiatorRole: null,
            world: true,
            preconditions: "world.clock.hour >= 23");
        var stateKeyed = DramaFixtures.MakeStorylet(
            "world.arrival",
            initiatorRole: null,
            world: true,
            preconditions: "present('dean')");
        var character = DramaFixtures.MakeStorylet(
            "wife.socialize",
            preconditions: "world.clock.minute > 0");

        var keyed = WorldAdvancer.ClockKeyedWorldStorylets([clockKeyed, stateKeyed, character]);

        Assert.Single(keyed);
        Assert.Equal("world.bedtime", keyed[0].Id);
        Assert.True(WorldAdvancer.IsWorldInitiated(clockKeyed.Payload));
        Assert.False(WorldAdvancer.IsWorldInitiated(character.Payload));
        Assert.True(WorldAdvancer.IsClockKeyed(clockKeyed.Payload));
        Assert.False(WorldAdvancer.IsClockKeyed(stateKeyed.Payload));
    }
}
