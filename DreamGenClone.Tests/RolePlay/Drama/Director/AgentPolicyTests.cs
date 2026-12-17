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
    public void TheOtherMan_ProposesTheAct_WhenItIsAvailable()
    {
        var input = new AgentPolicyInput(
            Other,
            DramaRoleNames.Other,
            AgentGoals.ForRole(DramaRoleNames.Other),
            [Candidate("om.pursue"), Candidate("act.oral.him")],
            Dimensions(("drive.pursuit", 80m), ("need.sexual", 70m), ("disposition.riskTolerance", 70m)));

        var proposal = AgentPolicy.Propose(input);

        Assert.NotNull(proposal);
        Assert.Equal("act.oral.him", proposal.Candidate.Entry.Id);
        Assert.Equal(AgentGoals.PursueSex, proposal.Goal.Kind);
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
    /// (three beats of `act.gaze` while the exhibitionism theme was live and the display family was its focus).
    /// </summary>
    [Fact]
    public void TheExhibitionistWife_ProposesHerDisplay_OverTheLadderAct()
    {
        var input = new AgentPolicyInput(
            Wife,
            DramaRoleNames.Wife,
            AgentGoals.ForRole(DramaRoleNames.Wife),
            [Candidate("act.gaze"), Candidate("display.kneel")],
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

    /// <summary>D-389: the frame's start-rung preference ranks the ladder acts; a legal display remains the entry and
    /// the exhibitionist wife still proposes it.</summary>
    [Fact]
    public void TheExhibitionistWife_WithTheFramesStateStartRung_StillProposesHerDisplay()
    {
        var input = new AgentPolicyInput(
            Wife,
            DramaRoleNames.Wife,
            AgentGoals.ForRole(DramaRoleNames.Wife),
            [Candidate("act.gaze"), Candidate("display.kneel") with { ServesIntent = true }],
            Dimensions(
                ("affect.arousal", 25m),
                ("need.climax", 75m),
                ("disposition.exhibitionism", 99m),
                ("disposition.riskTolerance", 81m)),
            ManagerUrgency: 1m,
            StartRung: StartRungMode.State,
            StateBand: 1);

        var proposal = AgentPolicy.Propose(input);

        Assert.NotNull(proposal);
        Assert.Equal("display.kneel", proposal.Candidate.Entry.Id);
        Assert.True(proposal.Utility > 0.85m, $"the display must outrank the other man's 0.85 court; got {proposal.Utility}");
    }

    /// <summary>The other side of the same rule: a wife with little exhibitionism still reaches for the act, not the show.</summary>
    [Fact]
    public void TheReservedWife_WithTheFramesStateStartRung_StillProposesTheLadderAct()
    {
        var input = new AgentPolicyInput(
            Wife,
            DramaRoleNames.Wife,
            AgentGoals.ForRole(DramaRoleNames.Wife),
            [Candidate("act.gaze"), Candidate("display.kneel")],
            Dimensions(
                ("affect.arousal", 25m),
                ("need.climax", 75m),
                ("disposition.exhibitionism", 20m),
                ("disposition.riskTolerance", 81m)),
            StartRung: StartRungMode.State,
            StateBand: 1);

        var proposal = AgentPolicy.Propose(input);

        Assert.NotNull(proposal);
        Assert.Equal("act.gaze", proposal.Candidate.Entry.Id);
    }

    [Fact]
    public void TheReservedWife_ProposesTheLadderAct_OverTheDisplay()
    {
        var input = new AgentPolicyInput(
            Wife,
            DramaRoleNames.Wife,
            AgentGoals.ForRole(DramaRoleNames.Wife),
            [Candidate("act.gaze"), Candidate("display.kneel")],
            Dimensions(
                ("affect.arousal", 25m),
                ("need.climax", 75m),
                ("disposition.exhibitionism", 20m),
                ("disposition.riskTolerance", 81m)));

        var proposal = AgentPolicy.Propose(input);

        Assert.NotNull(proposal);
        Assert.Equal("act.gaze", proposal.Candidate.Entry.Id);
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

        var gaze = new AgentProposal(Other, Candidate("act.gaze"), 0.5m, 0.5m, AgentGoals.ForRole(DramaRoleNames.Other));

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
