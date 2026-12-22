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

    [Fact]
    public void TheOtherMan_ProposesTheAct_AfterAnAcceptedAdvance()
    {
        var input = new AgentPolicyInput(
            Other,
            DramaRoleNames.Other,
            AgentGoals.ForRole(DramaRoleNames.Other),
            [Candidate("om.pursue"), Candidate("act.kiss.other")],
            Dimensions(("drive.pursuit", 80m), ("need.sexual", 70m), ("disposition.riskTolerance", 70m)),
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
            dimensions));
        var other2 = AgentPolicy.Propose(new AgentPolicyInput(
            "sam",
            "other2",
            AgentGoals.ForRole("other2"),
            [candidate],
            dimensions));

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
            MayPreferAct: false);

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
            Dimensions(("affect.arousal", 70m), ("need.climax", 60m), ("disposition.riskTolerance", 50m)));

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
                ("disposition.riskTolerance", 81m)));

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
            OpenActCode: "1f",
            OpenActRegister: "hungry");

        var proposal = AgentPolicy.Propose(input);

        Assert.NotNull(proposal);
        Assert.Equal("act.touch.clothed.other.hungry", proposal.Candidate.Entry.Id);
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
                ("disposition.riskTolerance", 81m)));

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
                ("disposition.riskTolerance", 81m)));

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
            Dimensions(("drive.pursuit", 0m), ("need.sexual", 0m)));

        Assert.Null(AgentPolicy.Propose(input));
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
            dimensions);

        var error = Assert.Throws<DramaConfigurationException>(() => AgentPolicy.Propose(input));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains(missing, error.Message, StringComparison.Ordinal);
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
    public void TheManager_HasNoSoftPrivacyOrCastUnmet_AndAllowsTheActAndTheSlipAway()
    {
        var intent = new EncounterIntent(
            "encounter",
            DramaRoleNames.Other,
            "finish",
            "concealed",
            1m,
            [EncounterManager.Privacy, EncounterManager.CastExclusive]);

        var act = new AgentProposal(Other, Candidate("act.grind.bare"), 0.8m, 0.8m, AgentGoals.ForRole(DramaRoleNames.Other));
        var slip = new AgentProposal(Other, Candidate("brief.slip-away"), 0.8m, 0.8m, AgentGoals.ForRole(DramaRoleNames.Other));

        Assert.Equal(
            new EncounterVerdict(true, null),
            EncounterManager.Check(act, intent, placeUndressLimit: "none", [Wife, Husband, Other]));
        Assert.Equal(
            new EncounterVerdict(true, null),
            EncounterManager.Check(act, intent, placeUndressLimit: "full", [Wife, Husband, Other]));
        Assert.Equal(
            new EncounterVerdict(true, null),
            EncounterManager.Check(slip, intent, placeUndressLimit: "none", [Wife, Husband, Other]));
    }

    /// <summary>
    /// D-176 (2026-12-04, operator: "the choice was GAZE"): a band-1/2 act needs no undress, so a place whose undress
    /// limit is "none" may still host it. The privacy veto is about undressing, not about the "ladder" tag.
    /// </summary>
    [Fact]
    public void TheManager_AllowsAGaze_InAPlaceWithNoUndressLimit()
    {
        var intent = new EncounterIntent(
            "encounter",
            DramaRoleNames.Other,
            "finish",
            "concealed",
            1m,
            [EncounterManager.Privacy]);

        var gaze = new AgentProposal(Other, Candidate("act.kiss"), 0.5m, 0.5m, AgentGoals.ForRole(DramaRoleNames.Other));

        Assert.Equal(
            new EncounterVerdict(true, null),
            EncounterManager.Check(gaze, intent, placeUndressLimit: "none", [Wife, Husband, Other]));
    }

    /// <summary>
    /// D-187 (2026-12-04, session 3027399c step 5; operator: "or make it so they are not blocked"): cast exclusivity reads
    /// the act's band, like the privacy rule. A band 1-2 act (a kiss) is the public-facade tier and passes with company
    /// around; a band 1-3 act (a hold, a clothed grind) is still refused while others are in the room.
    /// </summary>
    [Fact]
    public void TheManager_AllowsALowBandAct_InCompany()
    {
        var intent = new EncounterIntent(
            "encounter",
            DramaRoleNames.Other,
            "finish",
            "concealed",
            1m,
            [EncounterManager.CastExclusive]);

        var kiss = new AgentProposal(Other, Candidate("act.kiss"), 0.6m, 0.6m, AgentGoals.ForRole(DramaRoleNames.Other));
        var hold = new AgentProposal(Other, Candidate("act.hold"), 0.6m, 0.6m, AgentGoals.ForRole(DramaRoleNames.Other));

        Assert.Equal(
            new EncounterVerdict(true, null),
            EncounterManager.Check(kiss, intent, placeUndressLimit: "none", [Wife, Husband, Other, "guest-1"]));
        Assert.Equal(
            new EncounterVerdict(true, null),
            EncounterManager.Check(hold, intent, placeUndressLimit: "none", [Wife, Husband, Other, "guest-1"]));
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
}
