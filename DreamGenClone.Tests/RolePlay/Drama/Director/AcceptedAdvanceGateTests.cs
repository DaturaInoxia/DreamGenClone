using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Tests.RolePlay.Drama;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-447: the universal A+B gate is replaced by accepted-advance paths. A plan is no longer a gate input; formal
/// acceptance must be engine-authored and from different actors; a display answer taken and a band-1 immediate
/// touch/kiss act are the other accepted paths.
/// </summary>
public sealed class AcceptedAdvanceGateTests
{
    private const string Wife = "becky";
    private const string Other = "dean";

    [Fact]
    public void NoAcceptedAdvance_BlocksAHigherOpeningAct()
    {
        Assert.Equal(
            AcceptedAdvanceGate.NoAcceptedAdvance,
            AcceptedAdvanceGate.Fail([], Wife, Other, Act("2a")));
    }

    [Fact]
    public void FormalAcceptance_WithoutAPlan_Passes()
    {
        var facts = new[]
        {
            DramaFixtures.MakeFact("f1", "asked", 0, ("a", Other), ("b", Wife)),
            DramaFixtures.MakeFact("f2", "desire-spoken", 0, ("a", Wife), ("b", Other)),
        };

        Assert.Null(AcceptedAdvanceGate.Fail(facts, Wife, Other, Act("2a")));
    }

    [Fact]
    public void ProseExtractedAsked_IsNotAFormalOffer()
    {
        var facts = new[]
        {
            DramaFixtures.MakeFact("f1", "asked", 0, ("a", Other), ("b", Wife)) with { Provenance = "Prose" },
            DramaFixtures.MakeFact("f2", "desire-spoken", 0, ("a", Wife), ("b", Other)),
        };

        Assert.Equal(
            AcceptedAdvanceGate.NoAcceptedAdvance,
            AcceptedAdvanceGate.Fail(facts, Wife, Other, Act("2a")));
    }

    [Fact]
    public void WifeFormalPropositionLandedPair_IsTheAcceptedAdvance()
    {
        var facts = new[]
        {
            DramaFixtures.MakeFact("f1", "asked", 0, ("a", Wife), ("b", Other)),
            DramaFixtures.MakeFact("f2", "desire-spoken", 0, ("a", Wife), ("b", Other)),
        };

        Assert.Null(AcceptedAdvanceGate.Fail(facts, Wife, Other, Act("2a")));
    }

    [Fact]
    public void DesireSpokenFromADifferentStep_IsNotThisAsksAcceptance()
    {
        var facts = new[]
        {
            DramaFixtures.MakeFact("f1", "asked", 0, ("a", Other), ("b", Wife)) with { StepIndex = 5 },
            DramaFixtures.MakeFact("f2", "desire-spoken", 0, ("a", Wife), ("b", Other)) with { StepIndex = 4 },
        };

        Assert.Equal(
            AcceptedAdvanceGate.NoAcceptedAdvance,
            AcceptedAdvanceGate.Fail(facts, Wife, Other, Act("2a")));
    }

    [Fact]
    public void DisplayAnswerTaken_Passes()
    {
        var facts = new[]
        {
            DramaFixtures.MakeFact("f1", "displayed", 0, ("a", Wife), ("b", Other), ("what", "kneel")),
            DramaFixtures.MakeFact("f2", "display-answered", 0, ("a", Wife), ("b", Other), ("how", "taken")),
        };

        Assert.Null(AcceptedAdvanceGate.Fail(facts, Wife, Other, Act("2a")));
    }

    [Fact]
    public void DisplayAnswerRefused_IsNotAcceptance()
    {
        var facts = new[]
        {
            DramaFixtures.MakeFact("f1", "displayed", 0, ("a", Wife), ("b", Other), ("what", "kneel")),
            DramaFixtures.MakeFact("f2", "display-answered", 0, ("a", Wife), ("b", Other), ("how", "refused")),
        };

        Assert.Equal(
            AcceptedAdvanceGate.NoAcceptedAdvance,
            AcceptedAdvanceGate.Fail(facts, Wife, Other, Act("2a")));
    }

    [Fact]
    public void BandOneTouchOrKissAct_IsItsOwnImmediateAdvance()
    {
        Assert.Null(AcceptedAdvanceGate.Fail([], Wife, Other, Act("1c")));
        Assert.Null(AcceptedAdvanceGate.Fail([], Wife, Other, Act("1f")));
    }

    [Fact]
    public void PlanAlone_IsNotAnAcceptedAdvance()
    {
        var facts = new[]
        {
            DramaFixtures.MakeFact("f1", "secret-meeting", 0, ("a", Wife), ("b", Other), ("place", "upstairs")),
        };

        Assert.Equal(
            AcceptedAdvanceGate.NoAcceptedAdvance,
            AcceptedAdvanceGate.Fail(facts, Wife, Other, Act("2a")));
    }

    [Theory]
    [InlineData("crossed")]
    [InlineData("lovers-before")]
    public void EstablishedPairs_AreExempt(string factType)
    {
        var facts = new[]
        {
            DramaFixtures.MakeFact("f1", factType, 0, ("a", Wife), ("b", Other)),
        };

        Assert.Null(AcceptedAdvanceGate.Fail(facts, Wife, Other, Act("2a")));
    }

    [Fact]
    public void FormalAcceptance_CanNameThePairInEitherOrder()
    {
        var facts = new[]
        {
            DramaFixtures.MakeFact("f1", "asked", 0, ("a", Wife), ("b", Other)),
            DramaFixtures.MakeFact("f2", "desire-spoken", 0, ("a", Other), ("b", Wife)),
        };

        Assert.Null(AcceptedAdvanceGate.Fail(facts, Wife, Other, Act("2a")));
    }

    private static Storylet Act(string code)
        => DramaFixtures.MakeStorylet(
            "test.act." + code,
            effects:
            [
                $"fact('intimacy-step', {{a: wife, b: other, code: '{code}', scene: 0}}, channel: 'Private')",
            ]).Payload;
}
