using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-122 (2026-11-28): AN ACT'S CEILING IS ITS OWN CODE. Session 65f7ef4d beat 13 printed <c>Heat ceiling: rung 3</c> with rung-3
/// style text on a <c>2a</c> act, because the plan resolved the beat inside the act's authored BAND ([2,4]) rather than at the act's
/// own code. The writer obeyed the style and landed 3a/4a/5a. The plan now clamps a ladder act to its code's number.
/// </summary>
public sealed class ActRungCeilingTests
{
    [Theory]
    [InlineData("act.bare-skin", 2)]      // 2a - the regression case
    [InlineData("act.hold", 1)]           // 1e
    [InlineData("act.manual.him", 3)]     // 3a
    [InlineData("act.penetrative.behind", 7)] // 7a
    public void ALadderAct_CeilingIsItsOwnCode(string id, int expected)
    {
        Assert.Equal(expected, ActRungs.CeilingOf(Payload(id)));
    }

    [Fact]
    public void AFinish_HasNoCeiling_BecauseFinishingIsTheTopOfTheLadder()
    {
        Assert.Null(ActRungs.CeilingOf(Payload("finish.penetrative.her"))) ;
    }

    [Fact]
    public void ANonActBeat_HasNoCeiling()
    {
        Assert.Null(ActRungs.CeilingOf(Payload("wife.keep-distance")));
        Assert.Null(ActRungs.CeilingOf(Payload("world.join-the-party")));
    }

    private static Storylet Payload(string id)
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(directory, id + ".md")));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return Assert.IsType<Storylet>(payload);
    }

    /// <summary>
    /// D-122 operator refinement (2026-11-28): THE REGISTER COMES FROM THE FAMILY, NOT THE BAND. A `2e` act clamped to rung 2 must
    /// still be written as explicit touching - rung 2's own text ("playful flirting, suggestive subtext") is what made the prose
    /// tame in night e3dd3480. Ceiling and register are one input each.
    /// </summary>
    [Theory]
    [InlineData("act.hold", "1e", ActRegisters.Nearness)]
    [InlineData("act.grind.naked", "2e", ActRegisters.Touching)]
    [InlineData("act.manual.him", "3a", ActRegisters.HandAndMouth)]
    [InlineData("act.grind.her", "4c", ActRegisters.ActNamed)]
    [InlineData("act.oral.him", "5b", ActRegisters.Penetration)]
    [InlineData("act.penetrative.behind", "7a", ActRegisters.Penetration)]
    [InlineData("act.penetrative.ride", "8d", ActRegisters.Penetration)]
    public void TheRegisterIsTheCodesFamily_NotTheClampedRung(string id, string code, string expected)
    {
        var payload = Payload(id);

        Assert.Equal(code, ActRungs.CodeOf(payload));
        Assert.Equal(expected, ActRegisters.RegisterOf(ActRungs.CodeOf(payload)));
    }

    [Fact]
    public void AFinishAndANonAct_HaveNoRegister()
    {
        Assert.Null(ActRungs.CodeOf(Payload("finish.penetrative.her")));
        Assert.Null(ActRegisters.RegisterOf(ActRungs.CodeOf(Payload("wife.keep-distance"))));
    }
}
