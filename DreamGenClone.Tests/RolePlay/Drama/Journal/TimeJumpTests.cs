using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.World;

namespace DreamGenClone.Tests.RolePlay.Drama.Journal;

/// <summary>
/// D-309 (2026-12-10): every jump is visible. A declared skip, montage or clamp commits a <c>time-jump</c>, and so does a
/// draw that somehow passed its band; an ordinary in-band draw is not a jump.
/// </summary>
public sealed class TimeJumpTests
{
    [Fact]
    public void ADeclaredSkip_WritesTheJump()
    {
        var plan = DramaFixtures.Plan("party.smalltalk") with
        {
            Time = new BeatTime(300, 10, 30, TimeSource.Skip, null, 300),
        };

        var fact = Assert.Single(TimeJump.Fold(plan));

        Assert.Equal("time-jump", fact.FactTypeId);
        Assert.Equal("skip", fact.Args["reason"]);
        Assert.Equal(300m, fact.Args["minutes"]);
        Assert.Equal("10-30", fact.Args["band"]);
        Assert.Equal("becky", fact.Args["a"]);
        Assert.Equal("dean", fact.Args["b"]);
    }

    [Fact]
    public void ADrawInsideTheBand_WritesNothing()
    {
        var plan = DramaFixtures.Plan("party.smalltalk") with
        {
            Time = new BeatTime(20, 10, 30, TimeSource.Draw),
        };

        Assert.Empty(TimeJump.Fold(plan));
    }

    [Fact]
    public void AnOverBandDraw_WritesTheJump()
    {
        var plan = DramaFixtures.Plan("party.smalltalk") with
        {
            Time = new BeatTime(40, 10, 30, TimeSource.Draw),
        };

        var fact = Assert.Single(TimeJump.Fold(plan));
        Assert.Equal("over-band", fact.Args["reason"]);
    }
}
