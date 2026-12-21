using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.RolePlay.Drama;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-447/D-508: formal acceptance must be engine-authored and from different actors; a band-1 immediate touch/kiss
/// act remains its own accepted path. A display answer is not pair acceptance and leaves the other man's own overture
/// owed before contact can open.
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
    public void DisplayAnswerTaken_IsOwed_NotAccepted()
    {
        var facts = new[]
        {
            DramaFixtures.MakeFact("f1", "displayed", 0, ("a", Wife), ("b", Other), ("what", "kneel")),
            DramaFixtures.MakeFact("f2", "display-answered", 0, ("a", Wife), ("b", Other), ("what", "kneel"), ("how", "taken")),
        };

        Assert.Equal(
            AcceptedAdvanceGate.DisplayResponseFailure,
            AcceptedAdvanceGate.Fail(facts, Wife, Other, Act("2a")));
    }

    [Fact]
    public void DisplayAnswerTaken_ThenOtherMansOverture_AllowsTheActPath()
    {
        var facts = new[]
        {
            DramaFixtures.MakeFact("f1", "displayed", 0, ("a", Wife), ("b", Other), ("what", "kneel")),
            DramaFixtures.MakeFact("f2", "display-answered", 0, ("a", Wife), ("b", Other), ("what", "kneel"), ("how", "taken")),
            DramaFixtures.MakeFact(
                "f3", DisplayResponseState.AdvanceStartedFactType, 1,
                ("a", Other), ("b", Wife),
                ("kind", DisplayResponseState.Formal), ("beat", "om.proposition")) with { StepIndex = 2 },
        };

        // The display is no longer the blocker; this higher act still needs its own accepted-advance path.
                Assert.Equal(
                    AcceptedAdvanceGate.NoAcceptedAdvance,
                    AcceptedAdvanceGate.Fail(facts, Wife, Other, Act("2a")));
                Assert.Null(AcceptedAdvanceGate.Fail(facts, Wife, Other, Act("1c")));
    }

    [Fact]
    public void DisplayAnswerRefused_IsNotAcceptance()
    {
        var facts = new[]
        {
            DramaFixtures.MakeFact("f1", "displayed", 0, ("a", Wife), ("b", Other), ("what", "kneel")),
            DramaFixtures.MakeFact("f2", "display-answered", 0, ("a", Wife), ("b", Other), ("what", "kneel"), ("how", "refused")),
        };

        Assert.Equal(
            AcceptedAdvanceGate.NoAcceptedAdvance,
            AcceptedAdvanceGate.Fail(facts, Wife, Other, Act("2a")));
    }

    [Fact]
    public void DisplayAnswerTaken_DoesNotBypassAnEstablishedPair()
    {
        var facts = new[]
        {
            DramaFixtures.MakeFact("f0", "crossed", 0, ("a", Wife), ("b", Other)),
            DramaFixtures.MakeFact("f1", "displayed", 0, ("a", Wife), ("b", Other), ("what", "kneel")),
            DramaFixtures.MakeFact("f2", "display-answered", 0, ("a", Wife), ("b", Other), ("what", "kneel"), ("how", "taken")),
        };

        Assert.Equal(
            AcceptedAdvanceGate.DisplayResponseFailure,
            AcceptedAdvanceGate.Fail(facts, Wife, Other, Act("2a")));
    }

        [Fact]
        public void AnOlderAcceptedAdvance_DoesNotSatisfyALaterDisplayDebt()
        {
            var accepted = new[]
            {
                DramaFixtures.MakeFact("f0", "asked", 0, ("a", Other), ("b", Wife)) with { StepIndex = 1 },
                DramaFixtures.MakeFact("f1", "desire-spoken", 0, ("a", Wife), ("b", Other)) with { StepIndex = 1 },
                DramaFixtures.MakeFact("f2", "crossed", 0, ("a", Wife), ("b", Other)),
            };
            Assert.True(AcceptedAdvanceGate.HasAccepted(accepted, Wife, Other));

            var displayed = new[]
            {
                accepted[0], accepted[1], accepted[2],
                DramaFixtures.MakeFact("f3", "displayed", 0, ("a", Wife), ("b", Other), ("what", "kneel")) with { StepIndex = 5 },
                DramaFixtures.MakeFact(
                    "f4", DisplayResponseState.DisplayAnsweredFactType, 0,
                    ("a", Wife), ("b", Other), ("what", "kneel"), ("how", "taken")) with { StepIndex = 5 },
            };
            Assert.False(AcceptedAdvanceGate.HasAccepted(displayed, Wife, Other));

            var answered = new List<Fact>(displayed)
            {
                DramaFixtures.MakeFact(
                    "f5", DisplayResponseState.AdvanceStartedFactType, 0,
                    ("a", Other), ("b", Wife),
                    ("kind", DisplayResponseState.Overture), ("beat", "om.flirt")) with { StepIndex = 6 },
            };
            Assert.True(AcceptedAdvanceGate.HasAccepted(answered, Wife, Other));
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
