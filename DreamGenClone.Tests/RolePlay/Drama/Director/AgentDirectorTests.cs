using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-168: the director bridge â€” the selector's eligible report becomes per-agent proposals, the scheduler plays the
/// highest, the manager vetoes hard conditions. The agents decide; the selector resolves.
/// </summary>
public sealed class AgentDirectorTests
{
    private const string Wife = "becky";
    private const string Husband = "ken";
    private const string Other = "dean";
    private static readonly DirectorPolicySettings Policy = DramaFixtures.DirectorPolicy();

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Journal_RecordsTheTurnDisplay_AndKeepsViewerResponsesSeparate(bool hasDisplay)
    {
        var display = hasDisplay
            ? new DisplayResponseSnapshot(true, AnswerStep: 3, How: "taken", DisplayWhat: "kneel")
            : null;
        var responses = new DisplayResponseMap([
            new DisplayResponseEntry(Wife, Other, new DisplayResponseSnapshot(false, AnswerStep: 7)),
        ]);
        var turn = AgentDirector.Decide(new AgentTurnInput(
            [], [], [], "full", [], Intent([]), Policy, DisplayResponse: display, DisplayResponses: responses));
        Func<AgentTurn, IReadOnlySet<string>?, DisplayResponseMap?, AgentTurnJournal> journalTurn =
            AgentDirector.Journal;

        var journal = journalTurn(turn, null, responses);

        Assert.Same(display, turn.Display);
        Assert.Same(turn.Display, journal.DisplayResponse);
        Assert.Same(responses, journal.DisplayResponses);
    }

    [Fact]
    public void TheDirector_PlaysTheOtherMansProposal_WhenItOutranksTheWifes()
    {
        var turn = AgentDirector.Decide(new AgentTurnInput(
            [Entry("om.pursue"), Entry("wife.conceal")],
            [Candidate("om.pursue", ("other", Other)), Candidate("wife.conceal", ("wife", Wife))],
            [
                Agent(Wife, "wife", ("affect.arousal", 20m), ("need.climax", 0m)),
                Agent(Other, "other", ("drive.pursuit", 80m), ("need.sexual", 70m)),
                Agent(Husband, "husband", ("disposition.attentiveness", 50m)),
            ],
            PlaceUndressLimit: "full",
            CoLocatedAgentIds: [Wife, Other],
            Intent([EncounterManager.Privacy]),
            Policy));

        Assert.NotNull(turn.Proposal);
        Assert.Equal("om.pursue", turn.Proposal.Candidate.Entry.Id); // the wife's conceal is the only other candidate
        Assert.Equal(Other, turn.Proposal.AgentId);
        Assert.True(turn.Verdict?.Allowed);
    }

    [Fact]
    public void APlanRoute_ProposedByARoundActedAgent_PlaysOnTheCompleteRoundReset()
    {
        var turn = AgentDirector.Decide(
            new AgentTurnInput(
                [Entry("brief.slip-away")],
                [Candidate("brief.slip-away", ("wife", Wife), ("other", Other))],
                [
                    Agent(Wife, "wife", ("affect.arousal", 40m), ("need.climax", 30m)),
                    Agent(Other, "other", ("drive.pursuit", 70m)),
                    Agent(Husband, "husband", ("disposition.attentiveness", 50m)),
                ],
                PlaceUndressLimit: "full",
                CoLocatedAgentIds: [Wife, Other],
                Intent: Intent([EncounterManager.Privacy]),
                Policy: Policy,
                Phase: EncounterPhase.None,
                RoutePolicy: DramaFixtures.RoutePolicy()),
            new HashSet<string>([Wife], StringComparer.Ordinal));

        Assert.NotNull(turn.Proposal);
        Assert.Equal("brief.slip-away", turn.Proposal!.Candidate.Entry.Id);
        Assert.Equal(Wife, turn.Proposal.AgentId);
    }

    [Fact]
    public void AnAgentWhoAlreadyActed_DoesNotPlayAgainThisRound()
    {
        var input = new AgentTurnInput(
            [Entry("om.pursue"), Entry("wife.conceal")],
            [Candidate("om.pursue", ("other", Other)), Candidate("wife.conceal", ("wife", Wife))],
            [
                Agent(Wife, "wife", ("affect.arousal", 10m), ("need.climax", 0m)),
                Agent(Other, "other", ("drive.pursuit", 80m), ("need.sexual", 70m)),
                Agent(Husband, "husband", ("disposition.attentiveness", 50m)),
            ],
            PlaceUndressLimit: "full",
            CoLocatedAgentIds: [Wife, Other],
            Intent([EncounterManager.Privacy]),
            Policy);

        var turn = AgentDirector.Decide(input, new HashSet<string>([Other], StringComparer.Ordinal));

        Assert.NotEqual(Other, turn.Proposal?.AgentId);
    }

    /// <summary>
    /// D-195 (2026-12-07, session f92d5108): the pre-scene is the warm-up. The other man's proposition is an
    /// <c>agenda:pursue</c> beat (his approach) and is priced beside the legal act; it is no longer filtered as
    /// <c>phase:not-the-encounter</c>. The scheduler then plays the higher utility (the pursuit in this setup, which is
    /// the operator's wanted "his flirt" after her flash). The old Â§12.3 rule blocked it; the one-pager's WarmUp lists
    /// the om cover beats as legal other beats.
    /// </summary>
    [Fact]
    public void AnAvailableAct_DoesNotBlockThePursuit_InThePreScene()
    {
        var turn = AgentDirector.Decide(new AgentTurnInput(
            [Entry("act.grind.bare"), Entry("om.proposition")],
            [
                Candidate("act.grind.bare", ("other", Other), ("wife", Wife)),
                Candidate("om.proposition", ("other", Other), ("wife", Wife)),
            ],
            [
                Agent(Wife, "wife", ("affect.arousal", 80m), ("need.climax", 0m), ("disposition.riskTolerance", 50m)),
                Agent(Other, "other", ("drive.pursuit", 80m), ("need.sexual", 70m), ("need.attention", 80m)),
                Agent(Husband, "husband", ("disposition.attentiveness", 50m)),
            ],
            PlaceUndressLimit: "full",
            CoLocatedAgentIds: [Wife, Other],
            Intent([EncounterManager.Privacy]),
            Policy,
            Phase: EncounterPhase.None));

        Assert.NotNull(turn.Proposal);
        Assert.Contains(
            turn.Proposals,
            proposal => proposal.Candidate.Entry.Id == "om.proposition");
        Assert.DoesNotContain(
            turn.Blocked ?? [],
            blocked => blocked.StoryletId == "om.proposition" && blocked.Condition == "phase:not-the-encounter");
    }

    /// <summary>
    /// The exhibitionism theme's own display is a sex act (the wife seducing), not a non-act to be filtered. With both a
    /// display and the ladder gaze legal, her policy (D-182 alignment) proposes the display, and the manager does not
    /// block it.
    /// </summary>
    [Fact]
    public void TheExhibitionistWife_ProposesHerDisplay_WhenTheActIsLegal()
    {
        var turn = AgentDirector.Decide(new AgentTurnInput(
            [Entry("display.kneel"), Entry("act.gaze")],
            [
                Candidate("display.kneel", ("wife", Wife), ("other", Other)),
                Candidate("act.gaze", ("wife", Wife), ("other", Other)),
            ],
            [
                Agent(Wife, "wife", ("disposition.exhibitionism", 90m), ("affect.arousal", 60m), ("need.climax", 80m),
                    ("disposition.riskTolerance", 50m)),
                Agent(Other, "other", ("drive.pursuit", 60m), ("need.sexual", 50m)),
                Agent(Husband, "husband", ("disposition.attentiveness", 15m)),
            ],
            PlaceUndressLimit: "full",
            CoLocatedAgentIds: [Wife, Other],
            Intent([EncounterManager.Privacy]),
            Policy,
            Phase: EncounterPhase.None));

        Assert.NotNull(turn.Proposal);
        Assert.Equal("display.kneel", turn.Proposal.Candidate.Entry.Id);
    }

    /// <summary>
    /// 2026-12-07 (session efa0d961): the pre-scene is the warm-up. The wife's display is the ENTRY and must not make a
    /// ladder/finish act "available" (ActAvailable), or the whole non-act pool - the other man's pursuit included - is
    /// filtered as phase:not-the-encounter. With no ladder act legal, his pursuit is priced; the display still outranks
    /// it in the pre-scene (D-182), but it is a real proposal rather than a filtered one.
    /// </summary>
    [Fact]
    public void TheOtherMansPursuit_IsPricedBesideTheWifesDisplay_WhenNoActIsLegal()
    {
        var turn = AgentDirector.Decide(new AgentTurnInput(
            [Entry("display.kneel"), Entry("om.pursue")],
            [
                Candidate("display.kneel", ("wife", Wife), ("other", Other)),
                Candidate("om.pursue", ("other", Other), ("wife", Wife)),
            ],
            [
                Agent(Wife, "wife", ("disposition.exhibitionism", 90m), ("affect.arousal", 60m), ("need.climax", 80m)),
                Agent(Other, "other", ("drive.pursuit", 60m), ("need.sexual", 50m)),
                Agent(Husband, "husband", ("disposition.attentiveness", 15m)),
            ],
            PlaceUndressLimit: "full",
            CoLocatedAgentIds: [Wife, Other],
            Intent([EncounterManager.Privacy]),
            Policy,
            Phase: EncounterPhase.None));

        Assert.Contains(turn.Proposals, proposal =>
            proposal.AgentId == Other && proposal.Candidate.Entry.Id == "om.pursue");
        Assert.Equal("display.kneel", turn.Proposal!.Candidate.Entry.Id);
    }

    /// <summary>
    /// 2026-12-07 (session efa0d961): once the wife's entry display has been used in the encounter, it is not offered
    /// again (the display is the invitation, not the loop); the other man's pursuit is then the beat.
    /// </summary>
    [Fact]
    public void TheOtherMansPursuit_IsChosen_OnceTheEncountersDisplayIsConsumed()
    {
        var turn = AgentDirector.Decide(
            new AgentTurnInput(
                [Entry("display.kneel"), Entry("om.pursue")],
                [
                    Candidate("display.kneel", ("wife", Wife), ("other", Other)),
                    Candidate("om.pursue", ("other", Other), ("wife", Wife)),
                ],
                [
                    Agent(Wife, "wife", ("disposition.exhibitionism", 90m), ("affect.arousal", 60m), ("need.climax", 80m)),
                    Agent(Other, "other", ("drive.pursuit", 60m), ("need.sexual", 50m)),
                    Agent(Husband, "husband", ("disposition.attentiveness", 15m)),
                ],
                PlaceUndressLimit: "full",
                CoLocatedAgentIds: [Wife, Other],
                Intent([EncounterManager.Privacy]),
                Policy,
                Phase: EncounterPhase.None),
            displayConsumedFamilies: new HashSet<string>(StringComparer.Ordinal) { "kneel" });

        Assert.NotNull(turn.Proposal);
        Assert.Equal("om.pursue", turn.Proposal.Candidate.Entry.Id);
        Assert.Equal(Other, turn.Proposal.AgentId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("fact('displayed', {what: '   '})")]
    public void ADisplayWithoutAFamily_IsNotSuppressedByAnEmptyFamilySentinel(string? effect)
    {
        var entry = Entry("display.kneel");
        entry = entry with { Payload = entry.Payload with { Effects = effect is null ? [] : [effect] } };
        var turn = AgentDirector.Decide(
            new AgentTurnInput(
                [entry],
                [Candidate(entry.Id, ("wife", Wife), ("other", Other))],
                [Agent(Wife, "wife", ("disposition.exhibitionism", 90m), ("affect.arousal", 60m), ("need.climax", 80m))],
                PlaceUndressLimit: "full",
                CoLocatedAgentIds: [Wife, Other],
                Intent([EncounterManager.Privacy]),
                Policy),
            displayConsumedFamilies: new HashSet<string>(StringComparer.Ordinal) { string.Empty });

        Assert.Equal(entry.Id, turn.Proposal?.Candidate.Entry.Id);
    }

    /// <summary>
    /// 2026-12-07 (session efa0d961): with the display consumed, the wife proposes the ladder act - the warm-up becomes
    /// the encounter (ENCOUNTER-MODEL-ONE-PAGE: WarmUp = the cover, Open = the acts).
    /// </summary>
    [Fact]
    public void TheWifesDisplay_IsConsumed_AndHerLadderActIsProposed()
    {
        var turn = AgentDirector.Decide(
            new AgentTurnInput(
                [Entry("display.kneel"), Entry("act.gaze")],
                [
                    Candidate("display.kneel", ("wife", Wife), ("other", Other)),
                    Candidate("act.gaze", ("wife", Wife), ("other", Other)),
                ],
                [
                    Agent(Wife, "wife", ("disposition.exhibitionism", 90m), ("affect.arousal", 60m), ("need.climax", 80m)),
                    Agent(Other, "other", ("drive.pursuit", 60m), ("need.sexual", 50m)),
                    Agent(Husband, "husband", ("disposition.attentiveness", 15m)),
                ],
                PlaceUndressLimit: "full",
                CoLocatedAgentIds: [Wife, Other],
                Intent([EncounterManager.Privacy]),
                Policy,
                Phase: EncounterPhase.None),
            displayConsumedFamilies: new HashSet<string>(StringComparer.Ordinal) { "kneel" });

        Assert.NotNull(turn.Proposal);
        Assert.Equal("act.gaze", turn.Proposal.Candidate.Entry.Id);
    }

    /// <summary>
    /// D-195 (2026-12-07, session f92d5108): the pre-scene is the warm-up. With a ladder act legal, the other man's
    /// approach used to be filtered as phase:not-the-encounter on every beat (the journal's blocked list named his whole
    /// om family). The one-pager's WarmUp lists the om cover beats beside the first act, and her flash is answerable by
    /// his pursuit (D-011/D-181), so the approach serves in the pre-scene.
    /// </summary>
    [Fact]
    public void TheOtherMansPursuit_ServesInThePreScene_EvenWhenAnActIsLegal()
    {
        var turn = AgentDirector.Decide(new AgentTurnInput(
            [Entry("display.kneel"), Entry("act.gaze"), Entry("om.pursue")],
            [
                Candidate("display.kneel", ("wife", Wife), ("other", Other)),
                Candidate("act.gaze", ("wife", Wife), ("other", Other)),
                Candidate("om.pursue", ("other", Other), ("wife", Wife)),
            ],
            [
                Agent(Wife, "wife", ("disposition.exhibitionism", 90m), ("affect.arousal", 60m), ("need.climax", 80m)),
                Agent(Other, "other", ("drive.pursuit", 60m), ("need.sexual", 50m)),
                Agent(Husband, "husband", ("disposition.attentiveness", 15m)),
            ],
            PlaceUndressLimit: "full",
            CoLocatedAgentIds: [Wife, Other],
            Intent([EncounterManager.Privacy]),
            Policy,
            Phase: EncounterPhase.None));

        Assert.Contains(turn.Proposals, proposal =>
            proposal.AgentId == Other && proposal.Candidate.Entry.Id == "om.pursue");
        Assert.DoesNotContain(turn.Blocked ?? [], blocked => blocked.Condition == "phase:not-the-encounter");
    }

    /// <summary>
    /// D-508: D-294's category precedence is removed. With one scheduler, the higher-utility pursuit beats the wife's
    /// lower-utility act; the act is not hand-picked simply because it is a ladder act. The opening gate, not the
    /// scheduler, is what withholds contact while a display answer leaves an overture owed.
    /// </summary>
    [Fact]
    public void AAffordanceAct_DoesNotOutrankTheOtherMansHigherUtilityPursuit()
    {
        var turn = AgentDirector.Decide(new AgentTurnInput(
            [Entry("act.kiss"), Entry("om.pursue")],
            [
                Candidate("act.kiss", ("wife", Wife), ("other", Other)),
                Candidate("om.pursue", ("other", Other), ("wife", Wife)),
            ],
            [
                Agent(Wife, "wife", ("affect.arousal", 30m), ("need.climax", 60m), ("disposition.riskTolerance", 50m)),
                Agent(Other, "other", ("drive.pursuit", 100m), ("need.sexual", 100m)),
                Agent(Husband, "husband", ("disposition.attentiveness", 15m)),
            ],
            PlaceUndressLimit: "full",
            CoLocatedAgentIds: [Wife, Other],
            Intent([EncounterManager.Privacy]),
            Policy,
            Phase: EncounterPhase.None));

        Assert.Equal("om.pursue", turn.Proposal?.Candidate.Entry.Id);
        Assert.Contains(turn.Proposals, proposal => proposal.Candidate.Entry.Id == "act.kiss");
    }

    /// <summary>
    /// D-364 (2026-12-14, session 6064da8e step 9): the selector's open-act ownership suppresses a watcher catch-up in the
    /// report (Salience 0) while leaving it Eligible for diagnosis. The manager must read DRAWABLE candidates only:
    /// otherwise it proposes the suppressed follow and the pin bypasses the open encounter's ownership.
    /// </summary>
    [Fact]
    public void ASuppressedWatcherCatchUp_IsNotAManagerCandidate_WhileTheActIsOpen()
    {
        var turn = AgentDirector.Decide(new AgentTurnInput(
            [Entry("act.gaze"), Entry("conceal.watcher.follow")],
            [
                Candidate("act.gaze", ("wife", Wife), ("other", Other)),
                Candidate("conceal.watcher.follow", ("husband", Husband), ("wife", Wife), ("other", Other))
                    with { Salience = 0m },
            ],
            [
                Agent(Wife, "wife", ("affect.arousal", 70m), ("need.climax", 80m)),
                Agent(Other, "other", ("drive.pursuit", 100m), ("need.sexual", 100m)),
                Agent(Husband, "husband", ("affect.tension", 80m)),
            ],
            PlaceUndressLimit: "full",
            CoLocatedAgentIds: [Wife, Other, Husband],
            Intent([EncounterManager.Privacy]),
            Policy,
            Phase: EncounterPhase.Act));

        Assert.Equal("act.gaze", turn.Proposal?.Candidate.Entry.Id);
        Assert.DoesNotContain(turn.Proposals, proposal => proposal.Candidate.Entry.Id == "conceal.watcher.follow");
    }

    /// <summary>
    /// D-298 (2026-12-09): in the deferred phase the filter is inverted - the husband's couple beat is what serves, and the
    /// other man's pursuit is blocked as phase:not-the-encounter. This is the "the appointment ends the approach" shape.
    /// </summary>
    [Fact]
    public void InTheDeferredPhase_TheHusbandsCoupleBeatIsChosen_AndThePursuitIsBlocked()
    {
        var turn = AgentDirector.Decide(new AgentTurnInput(
            [Entry("husband.check-in"), Entry("om.pursue")],
            [
                Candidate("husband.check-in", ("husband", Husband), ("wife", Wife)),
                Candidate("om.pursue", ("other", Other), ("wife", Wife)),
            ],
            [
                Agent(Wife, "wife", ("affect.arousal", 20m)),
                Agent(Other, "other", ("drive.pursuit", 100m), ("need.sexual", 100m)),
                Agent(Husband, "husband", ("disposition.attentiveness", 80m), ("need.attention", 80m)),
            ],
            PlaceUndressLimit: "full",
            CoLocatedAgentIds: [Wife, Other],
            Intent([EncounterManager.Privacy]),
            Policy,
            Phase: EncounterPhase.Deferred));

        Assert.Equal("husband.check-in", turn.Proposal?.Candidate.Entry.Id);
        Assert.Contains(
            turn.Blocked ?? [],
            blocked => blocked.StoryletId == "om.pursue" && blocked.Condition == "phase:not-the-encounter");
    }

    /// <summary>
    /// D-195 (2026-12-07, session f92d5108 step 4): when every proposer has already acted this round, the round is
    /// complete. The scheduler used to return no proposal, and the orchestrator fell through to the selector's baseline
    /// draw (act.hand-brush played while the wife's act.gaze 0.818 was a real proposal). The round now resets and the
    /// highest proposal plays.
    /// </summary>
    [Fact]
    public void TheScheduler_ResetsTheRound_WhenEveryProposerHasActed()
    {
        var turn = AgentDirector.Decide(
            new AgentTurnInput(
                [Entry("display.kneel"), Entry("act.gaze")],
                [
                    Candidate("display.kneel", ("wife", Wife), ("other", Other)),
                    Candidate("act.gaze", ("wife", Wife), ("other", Other)),
                ],
                [
                    Agent(Wife, "wife", ("disposition.exhibitionism", 90m), ("affect.arousal", 60m), ("need.climax", 80m)),
                    Agent(Other, "other", ("drive.pursuit", 60m), ("need.sexual", 50m)),
                    Agent(Husband, "husband", ("disposition.attentiveness", 15m)),
                ],
                PlaceUndressLimit: "full",
                CoLocatedAgentIds: [Wife, Other],
                Intent([EncounterManager.Privacy]),
                Policy,
                Phase: EncounterPhase.None),
            agentsActedThisRound: new HashSet<string>([Wife], StringComparer.Ordinal));

        Assert.NotNull(turn.Proposal);
        Assert.Equal("display.kneel", turn.Proposal.Candidate.Entry.Id);
    }

    /// <summary>
    /// D-520 (session 0a0ccf43): while the taken display owes the other man's response, ordinary `om.pursue` is not an
    /// answer. The only legal response is an eligible overture that writes `advance-started` (om.flirt here), so the
    /// debt cannot sit unpaid behind gaze/pursuit beats.
    /// </summary>
    [Fact]
    public void DisplayDebtOwed_TheOtherManProposesTheOverture_NotOrdinaryPursuit()
    {
        var turn = AgentDirector.Decide(new AgentTurnInput(
            [Entry("om.pursue"), Entry("om.flirt")],
            [
                Candidate("om.pursue", ("other", Other), ("wife", Wife)),
                Candidate("om.flirt", ("other", Other), ("wife", Wife)),
            ],
            [
                Agent(Wife, "wife", ("affect.arousal", 80m), ("need.climax", 80m)),
                Agent(Other, "other", ("drive.pursuit", 80m), ("need.sexual", 70m), ("need.attention", 80m)),
                Agent(Husband, "husband", ("disposition.attentiveness", 50m)),
            ],
            PlaceUndressLimit: "full",
            CoLocatedAgentIds: [Wife, Other],
            Intent([EncounterManager.Privacy]),
            Policy,
            Phase: EncounterPhase.None,
            DisplayResponse: new DisplayResponseSnapshot(true, AnswerStep: 3, How: "taken", DisplayWhat: "kneel"),
            DisplayResponses: new DisplayResponseMap([new DisplayResponseEntry(
                Wife, Other, new DisplayResponseSnapshot(true, AnswerStep: 3, How: "taken", DisplayWhat: "kneel"))])),
            agentsActedThisRound: new HashSet<string>(StringComparer.Ordinal));

        Assert.NotNull(turn.Proposal);
        Assert.Equal("om.flirt", turn.Proposal!.Candidate.Entry.Id);
        Assert.Equal(Other, turn.Proposal.AgentId);
    }

    [Fact]
    public void DisplayDebtOwed_AnotherViewersOvertureIsNotAProposal()
    {
        var original = Entry("om.flirt");
        var mismatched = original with
        {
            Payload = original.Payload with
            {
                Effects = ["fact('advance-started', {a: other2, b: wife}, channel: 'Private')"],
                Checks = [],
            },
        };
        var turn = AgentDirector.Decide(new AgentTurnInput(
            [mismatched],
            [Candidate("om.flirt", ("other", Other), ("other2", "sam"), ("wife", Wife))],
            [
                Agent(Wife, "wife", ("affect.arousal", 80m), ("need.climax", 80m)),
                Agent(Other, "other", ("drive.pursuit", 80m), ("need.sexual", 70m), ("need.attention", 80m)),
                Agent(Husband, "husband", ("disposition.attentiveness", 50m)),
            ],
            PlaceUndressLimit: "full",
            CoLocatedAgentIds: [Wife, Other],
            Intent([EncounterManager.Privacy]),
            Policy,
            Phase: EncounterPhase.None,
            DisplayResponses: new DisplayResponseMap([new DisplayResponseEntry(
                Wife, Other, new DisplayResponseSnapshot(true, AnswerStep: 3, How: "taken", DisplayWhat: "kneel"))])),
            agentsActedThisRound: new HashSet<string>(StringComparer.Ordinal));

        Assert.DoesNotContain(turn.Proposals, proposal => proposal.AgentId == Other);
    }

    /// <summary>
    /// D-520: if no response overture is eligible, ordinary pursuit is not a hidden fallback. The other man makes no
    /// proposal and the existing no-proposal path must choose another legal beat rather than leave a fake answer.
    /// </summary>
    [Fact]
    public void DisplayDebtOwed_WhenNoOvertureIsEligible_TheOtherManDoesNotSubstituteOrdinaryPursuit()
    {
        var turn = AgentDirector.Decide(new AgentTurnInput(
            [Entry("om.pursue")],
            [Candidate("om.pursue", ("other", Other), ("wife", Wife))],
            [
                Agent(Wife, "wife", ("affect.arousal", 80m), ("need.climax", 80m)),
                Agent(Other, "other", ("drive.pursuit", 80m), ("need.sexual", 70m), ("need.attention", 80m)),
                Agent(Husband, "husband", ("disposition.attentiveness", 50m)),
            ],
            PlaceUndressLimit: "full",
            CoLocatedAgentIds: [Wife, Other],
            Intent([EncounterManager.Privacy]),
            Policy,
            Phase: EncounterPhase.None,
            DisplayResponse: new DisplayResponseSnapshot(true, AnswerStep: 3, How: "taken", DisplayWhat: "kneel"),
            DisplayResponses: new DisplayResponseMap([new DisplayResponseEntry(
                Wife, Other, new DisplayResponseSnapshot(true, AnswerStep: 3, How: "taken", DisplayWhat: "kneel"))])),
            agentsActedThisRound: new HashSet<string>(StringComparer.Ordinal));

        Assert.Null(turn.Proposal);
        Assert.DoesNotContain(turn.Proposals, proposal => proposal.AgentId == Other);
    }

    /// <summary>
    /// D-520: the round cannot remove the other man's answer. With the wife round-excluded and the other man still
    /// owing the response, the overture remains the proposal when she has already acted.
    /// </summary>
    [Fact]
    public void DisplayDebtOwed_WhenTheWifeHasActed_TheOtherManStillProposesTheOverture()
    {
        var turn = AgentDirector.Decide(
            new AgentTurnInput(
                [Entry("om.pursue"), Entry("om.flirt")],
                [
                    Candidate("om.pursue", ("other", Other), ("wife", Wife)),
                    Candidate("om.flirt", ("other", Other), ("wife", Wife)),
                ],
                [
                    Agent(Wife, "wife", ("affect.arousal", 80m), ("need.climax", 80m)),
                    Agent(Other, "other", ("drive.pursuit", 80m), ("need.sexual", 70m), ("need.attention", 80m)),
                    Agent(Husband, "husband", ("disposition.attentiveness", 50m)),
                ],
                PlaceUndressLimit: "full",
                CoLocatedAgentIds: [Wife, Other],
                Intent([EncounterManager.Privacy]),
                Policy,
                Phase: EncounterPhase.None,
                DisplayResponse: new DisplayResponseSnapshot(true, AnswerStep: 3, How: "taken", DisplayWhat: "kneel"),
                DisplayResponses: new DisplayResponseMap([new DisplayResponseEntry(
                    Wife, Other, new DisplayResponseSnapshot(true, AnswerStep: 3, How: "taken", DisplayWhat: "kneel"))])),
            agentsActedThisRound: new HashSet<string>([Wife], StringComparer.Ordinal));

        Assert.NotNull(turn.Proposal);
        Assert.Equal("om.flirt", turn.Proposal!.Candidate.Entry.Id);
        Assert.Equal(Other, turn.Proposal.AgentId);
    }

    [Fact]
    public void MissingDirectorPolicy_FailsDramaCfg002()
    {
        var error = Assert.Throws<DramaConfigurationException>(
            () => AgentDirector.Decide(new AgentTurnInput([], [], [], "full", [], Intent([]), null!)));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("director", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(Other)]
    [InlineData("sam")]
    public void DisplayDebt_NullMatchingResponse_FailsInsteadOfProposingOrdinaryPursuit(string viewerId)
    {
        var map = new DisplayResponseMap([new DisplayResponseEntry(Wife, viewerId, null!)]);

        var error = Assert.Throws<DramaConfigurationException>(
            () => AgentDirector.Decide(DisplayDebtInput(map, viewerId)));

        Assert.Equal("DRAMA-CFG-003", error.Code);
        Assert.Contains($"wife '{Wife}'", error.Message, StringComparison.Ordinal);
        Assert.Contains($"viewer '{viewerId}'", error.Message, StringComparison.Ordinal);
        Assert.Contains("Response", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DisplayDebt_AbsentOrClearedViewerResponse_PreservesOrdinaryPursuit(bool hasResponse)
    {
        var entries = new List<DisplayResponseEntry>
        {
            new(Wife, "sam", new DisplayResponseSnapshot(true)),
        };
        if (hasResponse)
        {
            entries.Add(new DisplayResponseEntry(
                Wife, Other, new DisplayResponseSnapshot(
                    false, AnswerStep: 3, How: "taken", DisplayWhat: "kneel",
                    OvertureStep: 4, OvertureBeat: "om.flirt")));
        }

        var turn = AgentDirector.Decide(DisplayDebtInput(new DisplayResponseMap(entries), Other));

        Assert.Equal("om.pursue", turn.Proposal?.Candidate.Entry.Id);
        Assert.Equal(Other, turn.Proposal?.AgentId);
    }

    private static AgentTurnInput DisplayDebtInput(DisplayResponseMap map, string viewerId)
        => new(
            [Entry("om.pursue")],
            [Candidate("om.pursue", ("other", viewerId), ("wife", Wife))],
            [
                Agent(Wife, "wife", ("affect.arousal", 80m), ("need.climax", 80m)),
                Agent(viewerId, "other", ("drive.pursuit", 80m), ("need.sexual", 70m), ("need.attention", 80m)),
                Agent(Husband, "husband", ("disposition.attentiveness", 50m)),
            ],
            PlaceUndressLimit: "full",
            CoLocatedAgentIds: [Wife, viewerId],
            Intent([EncounterManager.Privacy]),
            Policy,
            DisplayResponses: map);

    [Theory]
    [InlineData(true, Other, null)]
    [InlineData(false, Other, null)]
    [InlineData(true, "sam", null)]
    [InlineData(true, Other, "facilitate.ask-for-it")]
    [InlineData(true, Other, "facilitate.give-the-room")]
    [InlineData(true, Other, "facilitate.look-away")]
    public void PositionedReadyPair_ComposesObservationInsteadOfAnotherWatchOrDisplay(
        bool contactEligible, string positionedPartner, string? husbandAction)
    {
        var contact = Candidate("act.touch.clothed.other", ("wife", Wife), ("other", Other)) with
        {
            Eligible = contactEligible,
        };
        var entries = new List<StoryletEntry>
        {
            Entry("act.touch.clothed.other"), Entry("husband.watchful"), Entry("display.kneel"),
        };
        var candidates = new List<EligibilityCandidate>
        {
            contact, Candidate("husband.watchful", ("husband", Husband), ("wife", Wife)),
            Candidate("display.kneel", ("wife", Wife), ("other", Other)),
        };
        if (husbandAction is not null)
        {
            entries.Add(Entry(husbandAction));
            candidates.Add(Candidate(husbandAction, ("husband", Husband), ("wife", Wife), ("other", Other)));
        }
        var input = new AgentTurnInput(
            entries, candidates,
            [
                Agent(Wife, "wife", ("disposition.exhibitionism", 90m), ("affect.arousal", 60m), ("need.climax", 80m)),
                Agent(Other, "other", ("drive.pursuit", 80m), ("need.sexual", 70m), ("need.attention", 80m),
                    ("disposition.riskTolerance", 50m)),
                Agent(Husband, "husband", ("disposition.attentiveness", 100m), ("disposition.voyeurism", 100m),
                    ("need.attention", 80m), ("disposition.riskTolerance", 50m)),
            ],
            "full", [Wife, Other], Intent([]), Policy,
            PositionedOtherIds: new HashSet<string>([positionedPartner], StringComparer.Ordinal));

        var turn = AgentDirector.Decide(input);
        if (contactEligible && positionedPartner == Other)
        {
            if (husbandAction is null)
            {
                Assert.Equal("act.touch.clothed.other", turn.Proposal?.Candidate.Entry.Id);
            }
            Assert.Contains(turn.Blocked!, blocked => blocked.StoryletId == "husband.watchful");
            Assert.Contains(turn.Blocked!, blocked => blocked.StoryletId == "display.kneel");
        }
        else
        {
            Assert.DoesNotContain(turn.Blocked!, blocked => blocked.Condition == "positioned-pair:contact-ready");
        }
        if (husbandAction is not null)
        {
            Assert.DoesNotContain(turn.Blocked!, blocked =>
                blocked.StoryletId == husbandAction && blocked.Condition == "positioned-pair:contact-ready");
        }
    }

    private static EncounterIntent Intent(IReadOnlyList<string> conditions) =>
        new("encounter", "other", "finish", "concealed", 1m, conditions);

    private static StoryletEntry Entry(string entryId)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", entryId + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        var storylet = Assert.IsType<Storylet>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
        return new StoryletEntry(entry.EntryId, 1, storylet);
    }

    private static EligibilityCandidate Candidate(string entryId, params (string Role, string AgentId)[] bindings)
    {
        var map = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var (role, agentId) in bindings)
        {
            map[role] = agentId;
        }

        return new EligibilityCandidate(
            StoryletId: entryId,
            Bindings: map,
            Eligible: true,
            Failed: [],
            IntentionStrength: 50m,
            Interest: 50m,
            EnvelopeFit: 1m,
            TendencyBias: 1m,
            Salience: 100m,
            FailedClauses: []);
    }

    private static AgentRuntime Agent(string agentId, string role, params (string Path, decimal Value)[] dims)
    {
        var values = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var (path, value) in dims)
        {
            values[path] = value;
        }

        // D-613: the husband's stance utility reads these dims; fixtures that do not pass them get neat defaults so the
        // policy's missing-dimension guard does not throw.
        if (role == DramaRoleNames.Husband)
        {
            foreach (var dim in new[]
            {
                "disposition.voyeurism", "disposition.compersion", "disposition.encouragement",
                "disposition.attachment", "disposition.assertiveness", "disposition.humiliation", "sex.libido",
            })
            {
                values.TryAdd(dim, 50m);
            }
        }

        return new AgentRuntime(
            agentId,
            role,
            AgentControl.Engine,
            Principal: true,
            DisplayName: agentId,
            CharacterDefinitionId: null,
            LocationId: "living-room",
            Dims: values,
            Enums: new SortedDictionary<string, string>(StringComparer.Ordinal),
            Desires: [],
            Fantasies: [],
            Limits: [],
            Attractions: [],
            TraitTags: []);
    }
}
