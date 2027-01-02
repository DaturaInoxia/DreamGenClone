using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-168 (2026-12-03, operator-approved): the agent policy, the urgency scheduler with one reaction per round, and the
/// manager's hard-condition veto. These are the pure decisions; the pack supplies the candidates and the weights.
/// </summary>
public sealed class AgentPolicyTests
{
    private const string Wife = "becky";
    private const string Husband = "ken";
    private const string Other = "dean";
    private static readonly DirectorPolicySettings Policy = DramaFixtures.DirectorPolicy();

    [Fact]
    public void TheOtherMan_ProposesTheAct_AfterAnAcceptedAdvance()
    {
        var input = new AgentPolicyInput(
            Other,
            DramaRoleNames.Other,
            AgentGoals.ForRole(DramaRoleNames.Other),
            [Candidate("om.pursue"), Candidate("act.kiss.other")],
            Dimensions(("drive.pursuit", 80m), ("need.sexual", 70m), ("disposition.riskTolerance", 70m)),
            Policy,
            MayPreferAct: true);

        var proposal = AgentPolicy.Propose(input);

        Assert.NotNull(proposal);
        Assert.Equal("act.kiss.other", proposal.Candidate.Entry.Id);
        Assert.Equal(AgentGoals.PursueSex, proposal.Goal.Kind);
    }

    [Theory]
    [InlineData("other")]
    [InlineData("other2")]
    [InlineData("other3")]
    public void EveryOtherManSlot_PursuesSexTargetingTheWife(string role)
    {
        var goal = AgentGoals.ForRole(role);

        Assert.Equal(AgentGoals.PursueSex, goal.Kind);
        Assert.Equal(DramaRoleNames.Wife, goal.TargetRole);
    }

    [Fact]
    public void OtherManPoolRoles_ReceiveEqualProposalUtility()
    {
        var candidate = Candidate("om.pursue");
        var dimensions = Dimensions(("drive.pursuit", 70m), ("need.sexual", 70m));

        var other = AgentPolicy.Propose(new AgentPolicyInput(
            Other,
            "other",
            AgentGoals.ForRole("other"),
            [candidate],
            dimensions,
            Policy));
        var other2 = AgentPolicy.Propose(new AgentPolicyInput(
            "sam",
            "other2",
            AgentGoals.ForRole("other2"),
            [candidate],
            dimensions,
            Policy));

        Assert.NotNull(other);
        Assert.NotNull(other2);
        Assert.Equal(other.Utility, other2.Utility);
    }

    [Fact]
    public void TheOtherMan_KeepsTheOverture_BeforeAnAcceptedAdvance()
    {
        var input = new AgentPolicyInput(
            Other,
            DramaRoleNames.Other,
            AgentGoals.ForRole(DramaRoleNames.Other),
            [Candidate("om.pursue"), Candidate("act.kiss.other")],
            Dimensions(("drive.pursuit", 80m), ("need.sexual", 70m), ("disposition.riskTolerance", 70m)),
            Policy,
            MayPreferAct: false);

        var proposal = AgentPolicy.Propose(input);

        Assert.NotNull(proposal);
        Assert.Equal("om.pursue", proposal.Candidate.Entry.Id);
    }

    [Fact]
    public void ThePerManActPreference_PricesTheBoundManNotTheScenePair()
    {
        var input = new AgentPolicyInput(
            Other,
            DramaRoleNames.Other,
            AgentGoals.ForRole(DramaRoleNames.Other),
            [Candidate("om.pursue"), Candidate("act.kiss.other")],
            Dimensions(("drive.pursuit", 80m), ("need.sexual", 70m), ("disposition.riskTolerance", 70m)),
            Policy,
            MayPreferAct: false,
            MayPreferActByOther: new Dictionary<string, bool>(StringComparer.Ordinal)
            {
                [Other] = true,
                ["sam"] = false,
            });

        var proposal = AgentPolicy.Propose(input);

        Assert.NotNull(proposal);
        Assert.Equal("act.kiss.other", proposal.Candidate.Entry.Id);
    }

    [Fact]
    public void ThePerManActPreference_DoesNotLeakFromAnotherMan()
    {
        var input = new AgentPolicyInput(
            Other,
            DramaRoleNames.Other,
            AgentGoals.ForRole(DramaRoleNames.Other),
            [Candidate("om.pursue"), Candidate("act.kiss.other")],
            Dimensions(("drive.pursuit", 80m), ("need.sexual", 70m), ("disposition.riskTolerance", 70m)),
            Policy,
            MayPreferAct: false,
            MayPreferActByOther: new Dictionary<string, bool>(StringComparer.Ordinal)
            {
                [Other] = false,
                ["sam"] = true,
            });

        var proposal = AgentPolicy.Propose(input);

        Assert.NotNull(proposal);
        Assert.Equal("om.pursue", proposal.Candidate.Entry.Id);
    }

    [Fact]
    public void TheWife_ProposesHerOwnPleasure_WhenAroused()
    {
        var input = new AgentPolicyInput(
            Wife,
            DramaRoleNames.Wife,
            AgentGoals.ForRole(DramaRoleNames.Wife),
            [Candidate("act.oral.him"), Candidate("wife.conceal")],
            Dimensions(("affect.arousal", 70m), ("need.climax", 60m), ("disposition.riskTolerance", 50m)),
            Policy);

        var proposal = AgentPolicy.Propose(input);

        Assert.NotNull(proposal);
        Assert.Equal("act.oral.him", proposal.Candidate.Entry.Id);
        Assert.Equal(AgentGoals.OwnPleasure, proposal.Goal.Kind);
    }

    /// <summary>
    /// D-182 (2026-12-04, operator: "Becky should be proposing the Display in this situation"): an exhibitionist wife's
    /// own pleasure IS the display, so it must outrank the generic ladder act she kept proposing on session 9726c493
    /// (three beats of `act.kiss` while the exhibitionism theme was live and the display family was its focus).
    /// </summary>
    [Fact]
    public void TheExhibitionistWife_ProposesHerDisplay_OverTheLadderAct()
    {
        var input = new AgentPolicyInput(
            Wife,
            DramaRoleNames.Wife,
            AgentGoals.ForRole(DramaRoleNames.Wife),
            [Candidate("act.kiss"), Candidate("display.kneel")],
            Dimensions(
                ("affect.arousal", 25m),
                ("need.climax", 75m),
                ("disposition.exhibitionism", 99m),
                ("disposition.riskTolerance", 81m)),
            Policy);

        var proposal = AgentPolicy.Propose(input);

        Assert.NotNull(proposal);
        Assert.Equal("display.kneel", proposal.Candidate.Entry.Id);
        Assert.Equal(AgentGoals.OwnPleasure, proposal.Goal.Kind);
    }

    /// <summary>
    /// D-522: continuity is a preference among acts, not a multiplier that overrides the actor's state in an act vs
    /// display choice. The exhibitionist wife's display base is already higher than the open act's base; the D-519
    /// continuity may not lift the act over it.
    /// </summary>
    [Fact]
    public void TheOpenActContinuity_DoesNotOverrideABetterAlignedDisplay()
    {
        var input = new AgentPolicyInput(
            Wife,
            DramaRoleNames.Wife,
            AgentGoals.ForRole(DramaRoleNames.Wife),
            [Candidate("act.kiss"), Candidate("display.kneel")],
            Dimensions(
                ("affect.arousal", 25m),
                ("need.climax", 75m),
                ("disposition.exhibitionism", 99m),
                ("disposition.riskTolerance", 81m)),
            Policy,
            OpenActCode: "1c");

        var proposal = AgentPolicy.Propose(input);

        Assert.NotNull(proposal);
        Assert.Equal("display.kneel", proposal.Candidate.Entry.Id);
    }

    /// <summary>
    /// D-522: the other side of the rule. When the act is the better-aligned choice, the open act still gets the
    /// continuation preference (the D-519 protection is preserved).
    /// </summary>
    [Fact]
    public void TheOpenActContinuity_StillAppliesWhenTheActIsTheBetterAlignedChoice()
    {
        var input = new AgentPolicyInput(
            Wife,
            DramaRoleNames.Wife,
            AgentGoals.ForRole(DramaRoleNames.Wife),
            [Candidate("act.kiss"), Candidate("display.kneel")],
            Dimensions(
                ("affect.arousal", 60m),
                ("need.climax", 60m),
                ("disposition.exhibitionism", 0m),
                ("disposition.riskTolerance", 90m)),
            Policy with { MaxOpenActContinuationBeats = 1 },
            OpenActCode: "1c");

        var proposal = AgentPolicy.Propose(input);
        var withoutContinuation = AgentPolicy.Propose(input with { OpenActCode = null });

        Assert.NotNull(proposal);
        Assert.NotNull(withoutContinuation);
        Assert.Equal("act.kiss", proposal.Candidate.Entry.Id);
        Assert.True(proposal.Utility > withoutContinuation.Utility);
    }

    /// <summary>
    /// D-462/D-518: the open act stays the scene's continuity. A different legal act is still eligible, but the
    /// continuation preference means the agent does not randomly restart the same act under another action every beat.
    /// </summary>
    [Fact]
    public void TheOpenAct_IsPreferred_OverADifferentAct_WithoutExcludingIt()
    {
        var input = new AgentPolicyInput(
            Wife,
            DramaRoleNames.Wife,
            AgentGoals.ForRole(DramaRoleNames.Wife),
            [Candidate("act.touch.clothed"), Candidate("act.hold")],
            Dimensions(
                ("affect.arousal", 60m),
                ("need.climax", 60m),
                ("disposition.riskTolerance", 60m)),
            Policy with { MaxOpenActContinuationBeats = 1 },
            OpenActCode: "1f");

        var openAct = AgentPolicy.Propose(input);
        var withoutContinuation = AgentPolicy.Propose(input with { OpenActCode = null });

        Assert.NotNull(openAct);
        Assert.NotNull(withoutContinuation);
        Assert.Equal("act.touch.clothed", openAct.Candidate.Entry.Id);
        Assert.Equal("act.touch.clothed", withoutContinuation.Candidate.Entry.Id);
        Assert.True(openAct.Utility > withoutContinuation.Utility);
        Assert.True(AgentPolicy.Propose(
            input with { OpenActCode = "9x" })!.Utility
            < openAct.Utility);
    }

    /// <summary>
    /// D-476/D-518: the open act's tone is continuity too. Register variants stay legal, but the current tone is
    /// preferred so the same beat does not flip from hungry to hesitant at random.
    /// </summary>
    [Fact]
    public void TheOpenActRegister_IsPreferred_WithoutExcludingOtherTones()
    {
        var input = new AgentPolicyInput(
            Other,
            DramaRoleNames.Other,
            AgentGoals.ForRole(DramaRoleNames.Other),
            [
                Candidate("act.touch.clothed.other.hesitant"),
                Candidate("act.touch.clothed.other.hungry"),
                Candidate("act.touch.clothed.other"),
            ],
            Dimensions(
                ("drive.pursuit", 60m),
                ("affect.arousal", 60m),
                ("need.sexual", 60m),
                ("disposition.riskTolerance", 60m)),
            Policy with { MaxOpenActContinuationBeats = 1 },
            OpenActCode: "1f",
            OpenActRegister: "hungry");

        var proposal = AgentPolicy.Propose(input);

        Assert.NotNull(proposal);
        Assert.Equal("act.touch.clothed.other.hungry", proposal.Candidate.Entry.Id);
    }

    [Fact]
    public void OpenActContinuation_AppliesWhenOpenActBeatsWithinPersistedCap()
    {
        var kiss = Candidate("act.kiss") with { Interest = 40m };
        var bareSkin = Candidate("act.bare-skin") with { Interest = 80m };
        var input = new AgentPolicyInput(
            Wife,
            DramaRoleNames.Wife,
            AgentGoals.ForRole(DramaRoleNames.Wife),
            [kiss, bareSkin],
            Dimensions(
                ("affect.arousal", 70m),
                ("need.climax", 70m),
                ("disposition.exhibitionism", 0m),
                ("disposition.riskTolerance", 80m)),
            Policy with { MaxOpenActContinuationBeats = 1 },
            OpenActCode: "1c",
            OpenActBeats: 1);

        var proposal = AgentPolicy.Propose(input);

        Assert.NotNull(proposal);
        Assert.Equal("act.kiss", proposal.Candidate.Entry.Id);
    }

    [Fact]
    public void OpenActContinuation_TurnsOffPastPersistedCap_AndHigherInterestActWins()
    {
        var kiss = Candidate("act.kiss") with { Interest = 40m };
        var bareSkin = Candidate("act.bare-skin") with { Interest = 65m };
        var breast = Candidate("act.breast") with { Interest = 85m };
        var input = new AgentPolicyInput(
            Wife,
            DramaRoleNames.Wife,
            AgentGoals.ForRole(DramaRoleNames.Wife),
            [kiss, bareSkin, breast],
            Dimensions(
                ("affect.arousal", 70m),
                ("need.climax", 70m),
                ("disposition.exhibitionism", 0m),
                ("disposition.riskTolerance", 80m)),
            Policy with { MaxOpenActContinuationBeats = 1 },
            OpenActCode: "1c",
            OpenActBeats: 2);

        var proposal = AgentPolicy.Propose(input);

        Assert.NotNull(proposal);
        Assert.Equal("act.breast", proposal.Candidate.Entry.Id);

        // D-522 preserved: authored Interest scaling stays within [0.95, 1.00] and never lifts an act over a
        // better-aligned display.
        var withDisplay = AgentPolicy.Propose(new AgentPolicyInput(
            Wife,
            DramaRoleNames.Wife,
            AgentGoals.ForRole(DramaRoleNames.Wife),
            [kiss, bareSkin, Candidate("display.kneel")],
            Dimensions(
                ("affect.arousal", 25m),
                ("need.climax", 75m),
                ("disposition.exhibitionism", 99m),
                ("disposition.riskTolerance", 81m)),
            Policy with { MaxOpenActContinuationBeats = 1 },
            OpenActCode: "1c",
            OpenActBeats: 2));

        Assert.NotNull(withDisplay);
        Assert.Equal("display.kneel", withDisplay.Candidate.Entry.Id);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(-1)]
    public void MissingOrNegativeMaxOpenActContinuationBeats_FailsDramaCfg002(int? invalidCap)
    {
        var invalidPolicy = Policy with { MaxOpenActContinuationBeats = invalidCap };
        var input = new AgentPolicyInput(
            Wife,
            DramaRoleNames.Wife,
            AgentGoals.ForRole(DramaRoleNames.Wife),
            [Candidate("act.kiss")],
            Dimensions(
                ("affect.arousal", 60m),
                ("need.climax", 60m),
                ("disposition.riskTolerance", 60m)),
            invalidPolicy,
            OpenActCode: "1c",
            OpenActBeats: 1);

        var error = Assert.Throws<DramaConfigurationException>(() => AgentPolicy.Propose(input));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("maxOpenActContinuationBeats", error.Message, StringComparison.Ordinal);
    }

    /// <summary>D-462: with the start-rung preference removed, a legal display is still the entry and the exhibitionist
    /// wife still proposes it.</summary>
    [Fact]
    public void TheExhibitionistWife_StillProposesHerDisplay()
    {
        var input = new AgentPolicyInput(
            Wife,
            DramaRoleNames.Wife,
            AgentGoals.ForRole(DramaRoleNames.Wife),
            [Candidate("act.kiss"), Candidate("display.kneel") with { ServesIntent = true }],
            Dimensions(
                ("affect.arousal", 25m),
                ("need.climax", 75m),
                ("disposition.exhibitionism", 99m),
                ("disposition.riskTolerance", 81m)),
            Policy,
            ManagerUrgency: 1m);

        var proposal = AgentPolicy.Propose(input);

        Assert.NotNull(proposal);
        Assert.Equal("display.kneel", proposal.Candidate.Entry.Id);
        Assert.True(proposal.Utility > 0.85m, $"the display must outrank the other man's 0.85 court; got {proposal.Utility}");
    }

    /// <summary>D-462: the other side of the same rule, with no start-rung preference: a wife with little exhibitionism
    /// still reaches for the act, not the show.</summary>
    [Fact]
    public void TheReservedWife_StillProposesTheAct()
    {
        var input = new AgentPolicyInput(
            Wife,
            DramaRoleNames.Wife,
            AgentGoals.ForRole(DramaRoleNames.Wife),
            [Candidate("act.kiss"), Candidate("display.kneel")],
            Dimensions(
                ("affect.arousal", 25m),
                ("need.climax", 75m),
                ("disposition.exhibitionism", 20m),
                ("disposition.riskTolerance", 81m)),
            Policy);

        var proposal = AgentPolicy.Propose(input);

        Assert.NotNull(proposal);
        Assert.Equal("act.kiss", proposal.Candidate.Entry.Id);
    }

    [Fact]
    public void TheReservedWife_ProposesTheLadderAct_OverTheDisplay()
    {
        var input = new AgentPolicyInput(
            Wife,
            DramaRoleNames.Wife,
            AgentGoals.ForRole(DramaRoleNames.Wife),
            [Candidate("act.kiss"), Candidate("display.kneel")],
            Dimensions(
                ("affect.arousal", 25m),
                ("need.climax", 75m),
                ("disposition.exhibitionism", 20m),
                ("disposition.riskTolerance", 81m)),
            Policy);

        var proposal = AgentPolicy.Propose(input);

        Assert.NotNull(proposal);
        Assert.Equal("act.kiss", proposal.Candidate.Entry.Id);
    }

    [Fact]
    public void AnAgentBelowTheThreshold_ProposesNothing()    {
        var input = new AgentPolicyInput(
            Other,
            DramaRoleNames.Other,
            AgentGoals.ForRole(DramaRoleNames.Other),
            [Candidate("om.pursue")],
            Dimensions(("drive.pursuit", 0m), ("need.sexual", 0m)),
            Policy);

        Assert.Null(AgentPolicy.Propose(input));
    }

    [Fact]
    public void MissingDirectorPolicy_FailsDramaCfg002()
    {
        var input = new AgentPolicyInput(
            Other,
            DramaRoleNames.Other,
            AgentGoals.ForRole(DramaRoleNames.Other),
            [Candidate("om.pursue")],
            Dimensions(("drive.pursuit", 70m), ("need.sexual", 70m)),
            Policy: null!);

        var error = Assert.Throws<DramaConfigurationException>(() => AgentPolicy.Propose(input));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("director", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void AuthoredDirectorPolicy_DrivesHusbandUtilitiesDisplayAlignmentAndUrgencyBounds()
    {
        var custom = new DirectorPolicySettings(
            HusbandAlignedUtility: 0.95m,
            HusbandUnalignedUtility: 0.25m,
            HusbandWatchingScale: 0.30m,
            HusbandFacilitateOpenScale: 0.25m,
            HusbandFacilitateCovertScale: 0.30m,
            HusbandParticipatingScale: 0.25m,
            HusbandCoupleScale: 0.20m,
            HusbandConfrontScale: 0.20m,
            HusbandMaxUtility: 1.0m,
            DisplayBaseUtility: 0.50m,
            DisplayExhibitionismScale: 0.40m,
            DisplayMinUtility: 0.55m,
            DisplayMaxUtility: 0.80m,
            UrgencyMin: 0.20m,
            UrgencyMax: 0.60m,
            MaxOpenActContinuationBeats: 1,
            RecentActFamilyWindow: 8,
            RecentActFamilyPenalty: 0.75m,
            RecentActFamilyPenaltyFloor: 0.40m,
            ActBandFitSpread: 0.03m,
            ActBandFitFloor: 0.79m,
            RecentRouteOpenerDamping: 0.50m,
            HesitantMaxWifeArousal: 70m);

        var husbandAligned = AgentPolicy.Propose(new AgentPolicyInput(
            Husband,
            DramaRoleNames.Husband,
            AgentGoals.ForRole(DramaRoleNames.Husband),
            [Candidate("husband.check-in")],
            Dimensions(("disposition.attentiveness", 100m), ("need.attention", 100m), ("disposition.attachment", 0m)),
            custom));
        Assert.NotNull(husbandAligned);
        Assert.Equal(0.60m, husbandAligned!.Urgency);
        Assert.Equal(0.95m * 0.60m, husbandAligned.Utility);

        var wifeDisplay = AgentPolicy.Propose(new AgentPolicyInput(
            Wife,
            DramaRoleNames.Wife,
            AgentGoals.ForRole(DramaRoleNames.Wife),
            [Candidate("display.kneel")],
            Dimensions(("affect.arousal", 100m), ("need.climax", 100m), ("disposition.exhibitionism", 100m)),
            custom));
        Assert.NotNull(wifeDisplay);
        Assert.Equal(0.80m * 0.60m, wifeDisplay!.Utility);
    }

    [Theory]
    [InlineData("husband.watchful", "watching")]
    [InlineData("stag.propose", "facilitate-open")]
    [InlineData("facilitate.give-the-room", "facilitate-covert")]
    [InlineData("group.watches-them", "participating")]
    [InlineData("husband.couple-time", "couple")]
    [InlineData("husband.confront", "confront")]
    public void HusbandStanceFamilies_ScaleOnTheirDimensions(string candidateId, string family)
    {
        // D-613: each family's aligned base scales on the dimension that family's beats already read.
        var scale = family switch
        {
            "watching" => Policy.HusbandWatchingScale,
            "facilitate-open" => Policy.HusbandFacilitateOpenScale,
            "facilitate-covert" => Policy.HusbandFacilitateCovertScale,
            "participating" => Policy.HusbandParticipatingScale,
            "couple" => Policy.HusbandCoupleScale,
            _ => Policy.HusbandConfrontScale,
        };

        decimal Aligned(double dim)
        {
            var input = new AgentPolicyInput(
                Husband,
                DramaRoleNames.Husband,
                AgentGoals.ForRole(DramaRoleNames.Husband),
                [Candidate(candidateId)],
                StanceDimensions(family, (decimal)dim),
                Policy);
            var proposal = AgentPolicy.Propose(input);
            Assert.NotNull(proposal);
            return proposal!.Utility / 0.50m;   // urgency is 0.50m with attentiveness = need.attention = 50m
        }

        var low = Aligned(0);
        var high = Aligned(50);
        Assert.Equal(Policy.HusbandAlignedUtility, low);
        Assert.Equal(
            Math.Min(Policy.HusbandAlignedUtility + (scale * 0.50m), Policy.HusbandMaxUtility),
            high);
        Assert.True(high > low);
    }

    [Fact]
    public void HusbandMostSpecificMatch_ContentTagOutranksAgendaTag()
    {
        // facilitate.* carries content:facilitate AND agenda:watchful: it scales on covert facilitating
        // (encouragement/compersion), not on watching (voyeurism).
        var dims = Dimensions(
            ("disposition.attentiveness", 50m),
            ("need.attention", 50m),
            ("disposition.voyeurism", 0m),
            ("disposition.encouragement", 50m),
            ("disposition.compersion", 50m));
        var proposal = AgentPolicy.Propose(new AgentPolicyInput(
            Husband,
            DramaRoleNames.Husband,
            AgentGoals.ForRole(DramaRoleNames.Husband),
            [Candidate("facilitate.give-the-room")],
            dims,
            Policy));
        Assert.NotNull(proposal);
        Assert.Equal(
            (Policy.HusbandAlignedUtility + (Policy.HusbandFacilitateCovertScale * 0.50m)) * 0.50m,
            proposal!.Utility);

        // group.watches-them carries content:group AND agenda:intimacy: it scales on participating (compersion).
        var groupDims = Dimensions(
            ("disposition.attentiveness", 50m),
            ("need.attention", 50m),
            ("disposition.compersion", 50m));
        var groupProposal = AgentPolicy.Propose(new AgentPolicyInput(
            Husband,
            DramaRoleNames.Husband,
            AgentGoals.ForRole(DramaRoleNames.Husband),
            [Candidate("group.watches-them")],
            groupDims,
            Policy));
        Assert.NotNull(groupProposal);
        Assert.Equal(
            (Policy.HusbandAlignedUtility + (Policy.HusbandParticipatingScale * 0.50m)) * 0.50m,
            groupProposal!.Utility);
    }

    [Fact]
    public void HusbandStagJoins_ScalesOnParticipatingNotOpenFacilitation()
    {
        // stag.joins carries content:facilitate + agenda:encourage (which would resolve facilitating-open), but the
        // operator map puts the join in participating: compersion. At encouragement 100 / compersion 0 the two families
        // give different values, so the assertion discriminates.
        var dims = Dimensions(
            ("disposition.attentiveness", 50m),
            ("need.attention", 50m),
            ("disposition.encouragement", 100m),
            ("disposition.compersion", 0m));
        var proposal = AgentPolicy.Propose(new AgentPolicyInput(
            Husband,
            DramaRoleNames.Husband,
            AgentGoals.ForRole(DramaRoleNames.Husband),
            [Candidate("stag.joins")],
            dims,
            Policy));
        Assert.NotNull(proposal);
        Assert.Equal(Policy.HusbandAlignedUtility * 0.50m, proposal!.Utility);
    }

    [Fact]
    public void HusbandCovertScale_ExceedsOpenScale()
    {
        var dims = Dimensions(
            ("disposition.attentiveness", 50m),
            ("need.attention", 50m),
            ("disposition.encouragement", 40m),
            ("disposition.compersion", 40m));
        var covert = AgentPolicy.Propose(new AgentPolicyInput(
            Husband,
            DramaRoleNames.Husband,
            AgentGoals.ForRole(DramaRoleNames.Husband),
            [Candidate("facilitate.give-the-room")],
            dims,
            Policy));
        var open = AgentPolicy.Propose(new AgentPolicyInput(
            Husband,
            DramaRoleNames.Husband,
            AgentGoals.ForRole(DramaRoleNames.Husband),
            [Candidate("stag.propose")],
            dims,
            Policy));
        Assert.NotNull(covert);
        Assert.NotNull(open);
        Assert.Equal(
            (Policy.HusbandAlignedUtility + (Policy.HusbandFacilitateCovertScale * 0.40m)) * 0.50m,
            covert!.Utility);
        Assert.Equal(
            (Policy.HusbandAlignedUtility + (Policy.HusbandFacilitateOpenScale * 0.40m)) * 0.50m,
            open!.Utility);
        Assert.True(covert.Utility > open.Utility);
    }

    [Fact]
    public void HusbandUnalignedBranch_StillReturnsUnalignedUtility()
    {
        var dims = Dimensions(
            ("disposition.attentiveness", 100m),
            ("need.attention", 100m),
            ("disposition.voyeurism", 100m),
            ("disposition.compersion", 100m),
            ("disposition.encouragement", 100m),
            ("disposition.attachment", 100m),
            ("disposition.assertiveness", 100m),
            ("disposition.humiliation", 100m));
        var proposal = AgentPolicy.Propose(new AgentPolicyInput(
            Husband,
            DramaRoleNames.Husband,
            AgentGoals.ForRole(DramaRoleNames.Husband),
            [Candidate("husband.games")],
            dims,
            Policy));
        Assert.NotNull(proposal);
        Assert.Equal(0.20m, proposal!.Utility);   // urgency is 1.0; dims do not lift an unaligned beat
    }

    [Fact]
    public void HusbandIntimacyOnlyCandidate_ScoresUnaligned()
    {
        // D-613: the old flat list's agenda:intimacy is no longer an aligned tag (no husband-initiated carrier uses it
        // alone); a candidate aligned only by it must score the unaligned 0.20.
        var entry = DramaFixtures.MakeStorylet("husband.intimacy-only", initiatorRole: "husband", tags: ["agenda:intimacy"]);
        var candidate = new AgentCandidate(
            entry,
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            50m,
            50m,
            100m);
        var dims = Dimensions(
            ("disposition.attentiveness", 100m),
            ("need.attention", 100m),
            ("disposition.voyeurism", 100m),
            ("disposition.compersion", 100m),
            ("disposition.encouragement", 100m),
            ("disposition.attachment", 100m),
            ("disposition.assertiveness", 100m),
            ("disposition.humiliation", 100m));
        var proposal = AgentPolicy.Propose(new AgentPolicyInput(
            Husband,
            DramaRoleNames.Husband,
            AgentGoals.ForRole(DramaRoleNames.Husband),
            [candidate],
            dims,
            Policy));
        Assert.NotNull(proposal);
        Assert.Equal(0.20m, proposal!.Utility);
    }

    [Theory]
    [InlineData("husband.watchful", "disposition.voyeurism")]
    [InlineData("stag.propose", "disposition.compersion")]
    [InlineData("facilitate.give-the-room", "disposition.encouragement")]
    [InlineData("group.watches-them", "disposition.compersion")]
    [InlineData("husband.couple-time", "disposition.attachment")]
    [InlineData("husband.confront", "disposition.humiliation")]
    public void MissingStanceDimension_FailsDramaCfg002(string candidateId, string missing)
    {
        var dims = new SortedDictionary<string, decimal>(StringComparer.Ordinal)
        {
            ["disposition.attentiveness"] = 50m,
            ["need.attention"] = 50m,
            ["disposition.voyeurism"] = 50m,
            ["disposition.compersion"] = 50m,
            ["disposition.encouragement"] = 50m,
            ["disposition.attachment"] = 50m,
            ["disposition.assertiveness"] = 50m,
            ["disposition.humiliation"] = 50m,
        };
        dims.Remove(missing);

        var error = Assert.Throws<DramaConfigurationException>(() => AgentPolicy.Propose(new AgentPolicyInput(
            Husband,
            DramaRoleNames.Husband,
            AgentGoals.ForRole(DramaRoleNames.Husband),
            [Candidate(candidateId)],
            dims,
            Policy)));
        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains(missing, error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("affect.arousal", "act.kiss")]
    [InlineData("need.climax", "act.kiss")]
    [InlineData("disposition.riskTolerance", "act.kiss")]
    [InlineData("disposition.exhibitionism", "display.kneel")]
    public void MissingRequiredDimension_FailsExplicitly(string missing, string candidate)
    {
        var dimensions = new SortedDictionary<string, decimal>(StringComparer.Ordinal)
        {
            ["affect.arousal"] = 60m,
            ["need.climax"] = 60m,
            ["disposition.riskTolerance"] = 60m,
            ["disposition.exhibitionism"] = 60m,
        };
        dimensions.Remove(missing);
        var input = new AgentPolicyInput(
            Wife,
            DramaRoleNames.Wife,
            AgentGoals.ForRole(DramaRoleNames.Wife),
            [Candidate(candidate)],
            dimensions,
            Policy);

        var error = Assert.Throws<DramaConfigurationException>(() => AgentPolicy.Propose(input));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains(missing, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void D459_RecentActFamilyPenalty_SteersAwayFromAnotherGrindCode_AfterContinuationEnds()
    {
        var dimensions = Dimensions(("affect.arousal", 70m), ("need.climax", 60m), ("disposition.riskTolerance", 70m));
        var candidates = new[]
        {
            Candidate("act.grind.bare"),         // 2e -> grinding
            Candidate("act.grind.through-cloth"), // 1g -> grinding
            Candidate("act.oral.him"),            // 5b -> oral
        };

        var proposal = AgentPolicy.Propose(new AgentPolicyInput(
            Wife,
            DramaRoleNames.Wife,
            AgentGoals.ForRole(DramaRoleNames.Wife),
            candidates,
            dimensions,
            Policy,
            OpenActCode: "2e",
            OpenActBeats: 2,
            DurationIntent: DurationIntentKind.Lingering,
            RecentActFamilyCounts: new Dictionary<string, int>(StringComparer.Ordinal) { ["grinding"] = 2 }));

        Assert.NotNull(proposal);
        Assert.Equal("act.oral.him", proposal!.Candidate.Entry.Id);
    }

    [Fact]
    public void D459_ActiveContinuation_StillWinsOverRecentFamilyPenalty()
    {
        var dimensions = Dimensions(("affect.arousal", 70m), ("need.climax", 60m), ("disposition.riskTolerance", 70m));
        var candidates = new[]
        {
            Candidate("act.grind.bare"), // 2e -> active open act
            Candidate("act.oral.him"),  // 5b -> unplayed
        };

        var proposal = AgentPolicy.Propose(new AgentPolicyInput(
            Wife,
            DramaRoleNames.Wife,
            AgentGoals.ForRole(DramaRoleNames.Wife),
            candidates,
            dimensions,
            Policy with { MaxOpenActContinuationBeats = 1 },
            OpenActCode: "2e",
            OpenActBeats: 1,
            DurationIntent: DurationIntentKind.Lingering,
            RecentActFamilyCounts: new Dictionary<string, int>(StringComparer.Ordinal) { ["grinding"] = 1 }));

        Assert.NotNull(proposal);
        Assert.Equal("act.grind.bare", proposal!.Candidate.Entry.Id);
    }

    [Fact]
    public void D597_PenetrativePositions_UsePerPositionKeys_SoPen1CanFlowToPen2_WhileGrindingRemainsGrouped()
    {
        Assert.Equal("grinding", AgentPolicy.ActFamilyKey("4c"));
        Assert.Equal("grinding", AgentPolicy.ActFamilyKey("2e"));
        Assert.Equal("oral", AgentPolicy.ActFamilyKey("5b"));
        Assert.Equal("oral", AgentPolicy.ActFamilyKey("5a"));
        Assert.Equal("6b", AgentPolicy.ActFamilyKey("6b"));
        Assert.Equal("7a", AgentPolicy.ActFamilyKey("7a"));

        var dimensions = Dimensions(("drive.pursuit", 85m), ("affect.arousal", 85m), ("need.sexual", 85m), ("disposition.riskTolerance", 80m));
        var candidates = new[]
        {
            Candidate("act.penetrative.missionary"), // 6b -> already landed
            Candidate("act.penetrative.behind"),     // 7a -> fresh position
        };

        var proposal = AgentPolicy.Propose(new AgentPolicyInput(
            Other,
            DramaRoleNames.Other,
            AgentGoals.ForRole(DramaRoleNames.Other),
            candidates,
            dimensions,
            Policy,
            MayPreferAct: true,
            DurationIntent: DurationIntentKind.Lingering,
            RecentActFamilyCounts: new Dictionary<string, int>(StringComparer.Ordinal) { ["6b"] = 1 }));

        Assert.NotNull(proposal);
        Assert.Equal("act.penetrative.behind", proposal!.Candidate.Entry.Id);
    }

    [Fact]
    public void D226_UrgentQuickie_OpensHigh_WhileLingeringCool_OpensLower_AndLingeringHeated_OpensHigher()
    {
        var candidates = new[]
        {
            Candidate("act.kiss"),                   // 1c -> band 1
            Candidate("act.manual.him"),             // 3a -> band 3
            Candidate("act.oral.him"),               // 5b -> band 5
            Candidate("act.penetrative.missionary"), // 6b -> band 6
        };

        var cool = Dimensions(("affect.arousal", 30m), ("need.climax", 20m), ("disposition.riskTolerance", 70m));
        var heated = Dimensions(("affect.arousal", 95m), ("need.climax", 90m), ("disposition.riskTolerance", 70m));

        var urgent = AgentPolicy.Propose(new AgentPolicyInput(
            Wife, DramaRoleNames.Wife, AgentGoals.ForRole(DramaRoleNames.Wife),
            candidates, cool, Policy, DurationIntent: DurationIntentKind.Urgent));
        var lingeringCool = AgentPolicy.Propose(new AgentPolicyInput(
            Wife, DramaRoleNames.Wife, AgentGoals.ForRole(DramaRoleNames.Wife),
            candidates, cool, Policy, DurationIntent: DurationIntentKind.Lingering));
        var lingeringHeated = AgentPolicy.Propose(new AgentPolicyInput(
            Wife, DramaRoleNames.Wife, AgentGoals.ForRole(DramaRoleNames.Wife),
            candidates, heated, Policy, DurationIntent: DurationIntentKind.Lingering));

        Assert.Equal("act.penetrative.missionary", urgent!.Candidate.Entry.Id);
        Assert.Equal("act.manual.him", lingeringCool!.Candidate.Entry.Id);
        Assert.Equal("act.penetrative.missionary", lingeringHeated!.Candidate.Entry.Id);
    }

    [Fact]
    public void D558_ActRegistersLatestKind_IgnoresPriorEncounterRegister_WhenScopedToEncounterOpenStep()
    {
        var facts = new[]
        {
            new DreamGenClone.Domain.RolePlay.Drama.State.Fact(
                "f1",
                "act-register",
                new SortedDictionary<string, object>(StringComparer.Ordinal) { ["a"] = Wife, ["b"] = Other, ["kind"] = "hesitant" },
                "engine", "Private", true, 13, 13, false, null, null),
            new DreamGenClone.Domain.RolePlay.Drama.State.Fact(
                "f2",
                "act-register",
                new SortedDictionary<string, object>(StringComparer.Ordinal) { ["a"] = Wife, ["b"] = Other, ["kind"] = "hungry" },
                "engine", "Private", true, 25, 25, false, null, null),
        };

        var encounterAt22 = EncounterId.ForOpening(22, 4);
        Assert.Equal(22, encounterAt22.OpenedAtStep);
        Assert.Null(ActRegisters.LatestKind([facts[0]], Wife, Other, encounterAt22.OpenedAtStep));
        Assert.Equal("hungry", ActRegisters.LatestKind(facts, Wife, Other, encounterAt22.OpenedAtStep));
    }

    [Fact]
    public void TheScheduler_PlaysTheHighestUtility_AndSkipsAnAgentWhoAlreadyActed()
    {
        var dealer = new AgentProposal(Other, Candidate("om.pursue"), 0.9m, 0.8m, AgentGoals.ForRole(DramaRoleNames.Other));
        var wife = new AgentProposal(Wife, Candidate("act.oral.him"), 0.5m, 0.6m, AgentGoals.ForRole(DramaRoleNames.Wife));

        Assert.Equal(Other, TurnScheduler.Next([dealer, wife], [])!.AgentId);
        Assert.Equal(Wife, TurnScheduler.Next([dealer, wife], [Other])!.AgentId);
        Assert.Null(TurnScheduler.Next([dealer], [Other]));
    }

    [Fact]
    public void TheLegalityEvaluator_HasNoSoftPrivacyOrCastUnmet_AndAllowsTheActAndTheSlipAway()
    {
        var intent = new EncounterIntent(
            "encounter",
            DramaRoleNames.Other,
            "finish",
            "concealed",
            1m,
            [EncounterManager.Privacy, EncounterManager.CastExclusive]);
        var state = new EncounterState(EncounterPhase.Act, ActAvailable: true, intent);

        var act = Candidate("act.grind.bare");
        var slip = Candidate("brief.slip-away");

        Assert.Equal(
            new EncounterVerdict(true, null, null, true, null),
            EncounterLegalityEvaluator.EvaluateIntentMatch(act, state));
        Assert.Equal(
            new EncounterVerdict(true, null, null, true, null),
            EncounterLegalityEvaluator.EvaluateIntentMatch(slip, state));
    }

    /// <summary>
    /// D-176 / D-527 Phase 3: phase intent matching allows a low-band act without soft privacy unmet conditions.
    /// </summary>
    [Fact]
    public void TheLegalityEvaluator_AllowsAGaze_WithIntentMatch()
    {
        var intent = new EncounterIntent(
            "encounter",
            DramaRoleNames.Other,
            "finish",
            "concealed",
            1m,
            [EncounterManager.Privacy]);
        var state = new EncounterState(EncounterPhase.Act, ActAvailable: true, intent);

        var gaze = Candidate("act.kiss");

        Assert.Equal(
            new EncounterVerdict(true, null, null, true, null),
            EncounterLegalityEvaluator.EvaluateIntentMatch(gaze, state));
    }

    /// <summary>
    /// D-187 / D-527 Phase 3: phase intent matching evaluates phase service cleanly; live exposure/cover gates live on
    /// <see cref="EncounterLegalityEvaluator.EvaluateExposureAndRoute"/> and <see cref="EncounterLegalityEvaluator.EvaluateSharedCover"/>.
    /// </summary>
    [Fact]
    public void TheLegalityEvaluator_AllowsLowBandActs_WithoutSoftCastUnmet()
    {
        var intent = new EncounterIntent(
            "encounter",
            DramaRoleNames.Other,
            "finish",
            "concealed",
            1m,
            [EncounterManager.CastExclusive]);
        var state = new EncounterState(EncounterPhase.Act, ActAvailable: true, intent);

        var kiss = Candidate("act.kiss");
        var hold = Candidate("act.hold");

        Assert.Equal(
            new EncounterVerdict(true, null, null, true, null),
            EncounterLegalityEvaluator.EvaluateIntentMatch(kiss, state));
        Assert.Equal(
            new EncounterVerdict(true, null, null, true, null),
            EncounterLegalityEvaluator.EvaluateIntentMatch(hold, state));
    }

    /// <summary>
    /// D-458 (operator, 2026-12-18: "seeded tiebreak"): two candidates with the same utility are separated by the
    /// seeded draws, not by the catalog's alphabetical order (session d568ec45 step 31: the tied kiss/neck/touch/grind
    /// stayed tied across beats and the first one always won). A caller with no draw (a fixture/preview) keeps the old
    /// first-wins order.
    /// </summary>
    [Fact]
    public void AnEqualUtilityTie_IsBrokenByTheSeededDraw()
    {
        var candidates = new[] { Candidate("act.kiss"), Candidate("act.neck") };
        var dimensions = Dimensions(("affect.arousal", 70m), ("need.climax", 60m), ("disposition.riskTolerance", 50m));
        AgentProposal? At(decimal? draw) => AgentPolicy.Propose(new AgentPolicyInput(
            Wife,
            DramaRoleNames.Wife,
            AgentGoals.ForRole(DramaRoleNames.Wife),
            candidates,
            dimensions,
            Policy,
            Tiebreak: draw));

        var first = At(0.00m);
        var second = At(0.99m);
        Assert.Equal("act.kiss", first!.Candidate.Entry.Id);
        Assert.Equal("act.neck", second!.Candidate.Entry.Id);
        Assert.Equal(first.Utility, second.Utility);
        Assert.Equal("act.kiss", At(null)!.Candidate.Entry.Id);
    }

    [Fact]
    public void TheAgentTiebreakDraw_IsSeededPerStreamAndIndex()
    {
        Assert.Equal("director.agent-tiebreak", AgentPolicy.TiebreakStream);
        var first = AgentPolicy.TiebreakDraw(42UL, 0);
        var again = AgentPolicy.TiebreakDraw(42UL, 0);
        var next = AgentPolicy.TiebreakDraw(42UL, 1);
        Assert.Equal(AgentPolicy.TiebreakStream, first.StreamName);
        Assert.Equal("agent-tiebreak", first.Purpose);
        Assert.Equal(0, first.Index);
        Assert.Equal(first.Value, again.Value);
        Assert.NotEqual(first.Value, next.Value);
        Assert.True(first.Value >= 0m && first.Value < 1m);
    }

    [Fact]
    public void TheWife_PrefersHigherPartnerArousal_WhileEqualPartnerArousalStillTiesCleanly()
    {
        var deanCandidate = Candidate("act.grind.bare") with
        {
            Bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                [DramaRoleNames.Wife] = Wife,
                [DramaRoleNames.Husband] = Husband,
                [DramaRoleNames.Other] = Other,
            },
            PartnerArousal = 25.5m,
        };
        var samCandidate = Candidate("act.grind.bare") with
        {
            Bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                [DramaRoleNames.Wife] = Wife,
                [DramaRoleNames.Husband] = Husband,
                [DramaRoleNames.Other] = "sam",
            },
            PartnerArousal = 31.65m,
        };
        var dimensions = Dimensions(
            ("affect.arousal", 70m),
            ("need.climax", 60m),
            ("disposition.exhibitionism", 0m),
            ("disposition.riskTolerance", 70m));

        var proposal = AgentPolicy.Propose(new AgentPolicyInput(
            Wife,
            DramaRoleNames.Wife,
            AgentGoals.ForRole(DramaRoleNames.Wife),
            [deanCandidate, samCandidate],
            dimensions,
            Policy,
            Tiebreak: 0.00m));

        Assert.NotNull(proposal);
        Assert.Equal("sam", proposal!.Candidate.Bindings[DramaRoleNames.Other]);

        var baseline = AgentPolicy.Propose(new AgentPolicyInput(
            Wife,
            DramaRoleNames.Wife,
            AgentGoals.ForRole(DramaRoleNames.Wife),
            [Candidate("act.grind.bare")],
            dimensions,
            Policy));
        Assert.NotNull(baseline);
        Assert.Equal(baseline!.Utility, proposal.Utility);

        var equalDean = deanCandidate with { PartnerArousal = 31.65m };
        var tiedFirst = AgentPolicy.Propose(new AgentPolicyInput(
            Wife,
            DramaRoleNames.Wife,
            AgentGoals.ForRole(DramaRoleNames.Wife),
            [equalDean, samCandidate],
            dimensions,
            Policy,
            Tiebreak: 0.00m));
        var tiedSecond = AgentPolicy.Propose(new AgentPolicyInput(
            Wife,
            DramaRoleNames.Wife,
            AgentGoals.ForRole(DramaRoleNames.Wife),
            [equalDean, samCandidate],
            dimensions,
            Policy,
            Tiebreak: 0.99m));

        Assert.NotNull(tiedFirst);
        Assert.NotNull(tiedSecond);
        Assert.Equal(Other, tiedFirst!.Candidate.Bindings[DramaRoleNames.Other]);
        Assert.Equal("sam", tiedSecond!.Candidate.Bindings[DramaRoleNames.Other]);
        Assert.Equal(tiedFirst.Utility, tiedSecond.Utility);
    }

    [Fact]
    public void TheWife_MixedMissingPartnerArousal_FailsFastWithDramaCfg002()
    {
        var deanCandidate = Candidate("act.grind.bare") with
        {
            Bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                [DramaRoleNames.Wife] = Wife,
                [DramaRoleNames.Husband] = Husband,
                [DramaRoleNames.Other] = Other,
            },
            PartnerArousal = 25.5m,
        };
        var missingArousalSam = Candidate("act.grind.bare") with
        {
            Bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                [DramaRoleNames.Wife] = Wife,
                [DramaRoleNames.Husband] = Husband,
                [DramaRoleNames.Other] = "sam",
            },
            PartnerArousal = null,
        };
        var dimensions = Dimensions(
            ("affect.arousal", 70m),
            ("need.climax", 60m),
            ("disposition.exhibitionism", 0m),
            ("disposition.riskTolerance", 70m));

        var ex = Assert.Throws<DramaConfigurationException>(() => AgentPolicy.Propose(new AgentPolicyInput(
            Wife,
            DramaRoleNames.Wife,
            AgentGoals.ForRole(DramaRoleNames.Wife),
            [deanCandidate, missingArousalSam],
            dimensions,
            Policy)));
        Assert.Equal("DRAMA-CFG-002", ex.Code);
    }

    [Fact]
    public void TheCrossingBias_ScalesTheLiveUtility_SoTheCrossedCourtMovesLoseTheirPull()
    {
        var court = Candidate("om.flirt") with { CrossingBias = CrossingUtility.CourtshipMultiplier };
        var direct = Candidate("om.assumes") with { CrossingBias = CrossingUtility.DirectMultiplier };
        var dimensions = Dimensions(("drive.pursuit", 80m), ("need.sexual", 70m), ("disposition.riskTolerance", 70m));

        var proposal = AgentPolicy.Propose(new AgentPolicyInput(
            Other,
            DramaRoleNames.Other,
            AgentGoals.ForRole(DramaRoleNames.Other),
            [court, direct],
            dimensions,
            Policy));

        Assert.NotNull(proposal);
        Assert.Equal("om.assumes", proposal.Candidate.Entry.Id);

        var courtOnly = AgentPolicy.Propose(new AgentPolicyInput(
            Other,
            DramaRoleNames.Other,
            AgentGoals.ForRole(DramaRoleNames.Other),
            [court],
            dimensions,
            Policy));
        var uncrossed = AgentPolicy.Propose(new AgentPolicyInput(
            Other,
            DramaRoleNames.Other,
            AgentGoals.ForRole(DramaRoleNames.Other),
            [Candidate("om.flirt")],
            dimensions,
            Policy));
        Assert.NotNull(courtOnly);
        Assert.NotNull(uncrossed);
        Assert.Equal(uncrossed.Utility * CrossingUtility.CourtshipMultiplier, courtOnly.Utility);
    }

    private static AgentCandidate Candidate(string entryId)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", entryId + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        var storylet = Assert.IsType<Storylet>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            [DramaRoleNames.Wife] = Wife,
            [DramaRoleNames.Husband] = Husband,
            [DramaRoleNames.Other] = Other,
        };
        return new AgentCandidate(new StoryletEntry(entry.EntryId, 1, storylet), bindings, 50m, 50m, 100m);
    }

    private static IReadOnlyDictionary<string, decimal> Dimensions(params (string Path, decimal Value)[] values)
    {
        var result = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var (path, value) in values)
        {
            result[path] = value;
        }

        return result;
    }

    private static IReadOnlyDictionary<string, decimal> StanceDimensions(string family, decimal dim)
    {
        var values = new List<(string Path, decimal Value)>
        {
            ("disposition.attentiveness", 50m),
            ("need.attention", 50m),
        };
        switch (family)
        {
            case "watching":
                values.Add(("disposition.voyeurism", dim));
                break;
            case "facilitate-open":
            case "facilitate-covert":
                values.Add(("disposition.encouragement", dim));
                values.Add(("disposition.compersion", dim));
                break;
            case "participating":
                values.Add(("disposition.compersion", dim));
                break;
            case "couple":
                values.Add(("disposition.attachment", dim));
                break;
            case "confront":
                values.Add(("disposition.assertiveness", dim));
                values.Add(("disposition.humiliation", dim));
                break;
        }

        return Dimensions(values.ToArray());
    }
}
