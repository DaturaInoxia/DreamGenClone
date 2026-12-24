using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.RolePlay.Drama;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-527: per-act consent is evaluated against each candidate binding; join and display answers never become blanket
/// permission for another act.
/// </summary>
public sealed class AcceptedAdvanceGateTests
{
    private const string Wife = "becky";
    private const string Other = "dean";

    [Fact]
    public void ActConsentIsNotReplacedByPairAcceptanceGate()
    {
        Assert.Null(AcceptedAdvanceGate.Fail([], Wife, Other, Act("2a")));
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
    public void ActGateDoesNotReadProseFormalOffer()
    {
        var facts = new[]
        {
            DramaFixtures.MakeFact("f1", "asked", 0, ("a", Other), ("b", Wife)) with { Provenance = "Prose" },
            DramaFixtures.MakeFact("f2", "desire-spoken", 0, ("a", Wife), ("b", Other)),
        };

        Assert.Null(AcceptedAdvanceGate.Fail(facts, Wife, Other, Act("2a")));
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
    public void ActGateDoesNotConflateAFormalAskWithPerActConsent()
    {
        var facts = new[]
        {
            DramaFixtures.MakeFact("f1", "asked", 0, ("a", Other), ("b", Wife)) with { StepIndex = 5 },
            DramaFixtures.MakeFact("f2", "desire-spoken", 0, ("a", Wife), ("b", Other)) with { StepIndex = 4 },
        };

        Assert.Null(AcceptedAdvanceGate.Fail(facts, Wife, Other, Act("2a")));
    }

    [Fact]
    public void DisplayAnswerTaken_IsNotAnAcceptedPairAdvance()
    {
        var facts = new[]
        {
            DramaFixtures.MakeFact("f1", "displayed", 0, ("a", Wife), ("b", Other), ("what", "kneel")),
            DramaFixtures.MakeFact("f2", "display-answered", 0, ("a", Wife), ("b", Other), ("what", "kneel"), ("how", "taken")),
        };

        Assert.Null(AdvanceResponse.LatestVerdict(facts, Wife, Other));
        Assert.False(AcceptedAdvanceGate.HasAccepted(facts, Wife, Other));
    }

    [Fact]
    public void JoinAccept_DoesNotGrantConsentToALaterAct()
    {
        var join = DramaFixtures.MakeFact(
            "f-join",
            AdvanceResponse.FactType,
            0,
            ("a", Other),
            ("b", Wife),
            ("kind", AdvanceResponse.Join),
            ("beat", "group.invite-join"),
            ("verdict", AdvanceResponse.Accept),
            ("score", 0.9m));

        Assert.Null(AdvanceResponse.LatestVerdict([join], Wife, Other));
        Assert.False(AcceptedAdvanceGate.HasAccepted([join], Wife, Other));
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

        Assert.Null(AcceptedAdvanceGate.Fail(facts, Wife, Other, Act("2a")));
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

        Assert.Null(AcceptedAdvanceGate.Fail(facts, Wife, Other, Act("2a")));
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

        Assert.Null(AcceptedAdvanceGate.Fail(facts, Wife, Other, Act("2a")));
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
    public void BandOneActStillUsesTheCandidateSpecificConsentPath()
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

        Assert.Null(AcceptedAdvanceGate.Fail(facts, Wife, Other, Act("2a")));
    }

    [Fact]
    public void GenesisBackstoryEstablishedPair_DoesNotCountAsLiveAcceptedAdvanceForPlanNeeded()
    {
        var backstoryOnly = new[]
        {
            DramaFixtures.MakeFact("g0", "lovers-before", 0, ("a", Wife), ("b", Other)) with { StepIndex = 0 },
            DramaFixtures.MakeFact("g1", "crossed", 0, ("a", Wife), ("b", Other)) with { StepIndex = 0 },
        };

        Assert.False(AcceptedAdvanceGate.HasAccepted(backstoryOnly, Wife, Other));
        Assert.Null(AcceptedAdvanceGate.Fail(backstoryOnly, Wife, Other, Act("2a")));
    }

    [Fact]
    public void ClosedEncounterAdvance_DoesNotTriggerPlanNeededBeforeNextOverture()
    {
        var facts = new[]
        {
            DramaFixtures.MakeFact(
                "a1",
                AdvanceResponse.FactType,
                10,
                ("a", Other),
                ("b", Wife),
                ("kind", AdvanceResponse.Formal),
                ("verdict", AdvanceResponse.Accept)) with { StepIndex = 3 },
            DramaFixtures.MakeFact("c1", "scene-close", 30, ("a", Wife), ("b", Other), ("scene", 1m)) with { StepIndex = 8 },
        };

        Assert.False(AcceptedAdvanceGate.HasAccepted(facts, Wife, Other));

        var afterNewAdvance = facts.Append(
            DramaFixtures.MakeFact(
                "a2",
                AdvanceResponse.FactType,
                40,
                ("a", Other),
                ("b", Wife),
                ("kind", AdvanceResponse.Formal),
                ("verdict", AdvanceResponse.Accept)) with { StepIndex = 9 }).ToList();

        Assert.True(AcceptedAdvanceGate.HasAccepted(afterNewAdvance, Wife, Other));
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
