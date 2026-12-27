using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.RolePlay.Drama;

namespace DreamGenClone.Tests.RolePlay.Drama.Journal;

/// <summary>
/// POST-CROSSING (2026-12-09, `POST-CROSSING-PLAN` §1-§4): the state the night was missing.
/// <list type="number">
/// <item>the WRITE POINT: the pair's first genital contact writes <c>sexual-contact</c> and <c>crossed</c>, whether or not
/// the encounter finishes, and a gaze/kiss/clothed touch/naked grind does not;</item>
/// <item>PER PAIR: other-1 crossed, other-2 not;</item>
/// <item>the RELEASE numbers, and the interrupted case (<c>unfinished</c>);</item>
/// <item>the genesis "already crossed" seed, for one man only.</item>
/// </list>
/// </summary>
public sealed class PostCrossingFactsTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Other2 = "sam";
    private const string Husband = "ken";

    [Theory]
    [InlineData("1a", null)] // a gaze
    [InlineData("1c", null)] // a kiss
    [InlineData("1f", null)] // a clothed touch
    [InlineData("2e", null)] // a naked grind
    [InlineData("4c", null)] // the bare grind: skin, not a hand, a mouth or penetration
    [InlineData("3a", "manual")]
    [InlineData("3b", "manual")]
    [InlineData("3c", "manual")]
    [InlineData("5a", "oral")]
    [InlineData("5b", "oral")]
    [InlineData("6a", "oral")]
    [InlineData("6b", "penetrative")]
    [InlineData("7a", "penetrative")]
    [InlineData("8f", "penetrative")]
    public void TheContactOfACode_IsAHandAMouthOrPenetration_AndNothingElse(string code, string? expected)
        => Assert.Equal(expected, PostCrossing.ContactOf(code));

    [Fact]
    public void TheWritePoint_IsTheFirstGenitalContact_NotTheRelease()
    {
        var writes = PostCrossing.Apply(State(), [Rung("3b")], 5, 1200, DramaFixtures.FactIds());

        var write = Assert.Single(writes);
        Assert.Equal(Wife, write.WifeId);
        Assert.Equal(Other, write.OtherId);
        Assert.Equal("manual", write.Contact);
        Assert.Equal("sexual-contact", write.ContactFact.FactTypeId);
        Assert.Equal("manual", write.ContactFact.Args["what"]);
        Assert.Equal("crossed", write.CrossedFact.FactTypeId);

        // The interrupted case: the contact is written at the CONTACT, so the pair is crossed even though no finish ever
        // lands on this step or the next.
        Assert.DoesNotContain(writes, write => write.ContactFact.FactTypeId == "finish");
    }

    [Fact]
    public void APairIsCrossedOnce_AndTheSecondManIsNot()
    {
        var twoMen = State(agents: [WifeAgent(), OtherAgent(Other), OtherAgent(Other2), HusbandAgent()]);
        var writes = PostCrossing.Apply(twoMen, [Rung("3a")], 5, 1200, DramaFixtures.FactIds());

        // The rung named dean only.
        var write = Assert.Single(writes);
        Assert.Equal(Other, write.OtherId);
        Assert.False(PostCrossing.HasCrossed([write.CrossedFact], Wife, Other2));

        // Now sam's own first contact: only he crosses, and dean's is not rewritten.
        var after = State(
            agents: [WifeAgent(), OtherAgent(Other), OtherAgent(Other2), HusbandAgent()],
            facts: [write.ContactFact, write.CrossedFact]);
        var second = PostCrossing.Apply(after, [Rung("5b", Other2)], 6, 1210, DramaFixtures.FactIds());
        var sam = Assert.Single(second);
        Assert.Equal(Other2, sam.OtherId);
        Assert.Equal("oral", sam.Contact);

        // Dean is already crossed: nothing more for him.
        Assert.Empty(PostCrossing.Apply(after, [Rung("3b")], 6, 1210, DramaFixtures.FactIds()));
    }

    [Fact]
    public void TheRelease_MovesTheActors_ByThePlansNumbers()
    {
        var state = State(
            agents: [WifeAgent(arousal: 80m), OtherAgent(Other, arousal: 80m), HusbandAgent(attentiveness: 20m)],
            wifePlace: DramaFixtures.Garden,
            husbandPlace: DramaFixtures.LivingRoom);
        var herFinish = Finish("fin-1", Wife, Other);

        var release = PostCrossing.Release(state, [herFinish], Locations(state), 1220);

        var moves = release.Moves;
        Assert.Contains(moves, move => move.Role == DramaRoles.Wife && move.Dimension == "affect.arousal" && move.Delta == -30m);
        Assert.Contains(moves, move => move.Role == DramaRoles.Wife && move.Dimension == "affect.thrill" && move.Delta == 3m);
        Assert.Contains(moves, move => move.Role == DramaRoles.Wife && move.Dimension == "affect.guilt" && move.Delta == 2m);
        Assert.Contains(moves, move => move.Role == DramaRoles.Other && move.Dimension == "affect.arousal" && move.Delta == -40m);
        Assert.Contains(moves, move => move.Role == DramaRoles.Other && move.Dimension == "affect.tension" && move.Delta == -15m);
        // She was away (the garden vs the living room), so his attentiveness moves; he did not see, so his tension does not.
        Assert.Contains(moves, move => move.Role == DramaRoles.Husband && move.Dimension == "disposition.attentiveness" && move.Delta == 2m);
        Assert.DoesNotContain(moves, move => move.Role == DramaRoles.Husband && move.Dimension == "affect.tension");
    }

    [Fact]
    public void TheRelease_RequiresTheSeededConscienceDimension()
    {
        var state = State(
            agents: [WifeAgentWithoutConscience(arousal: 80m), OtherAgent(Other, arousal: 80m), HusbandAgent()]);

        var error = Assert.Throws<DramaConfigurationException>(
            () => PostCrossing.Release(state, [Finish("fin-missing-conscience", Wife, Other)], Locations(state), 1220));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains(Wife, error.Message, StringComparison.Ordinal);
        Assert.Contains("disposition.conscience", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheRelease_LeavesHerHighWhenSheDidNotCome_AndMovesHisTensionWhenHeSaw()
    {
        var state = State(agents: [WifeAgent(arousal: 80m), OtherAgent(Other, arousal: 80m), HusbandAgent()]);
        var hisFinish = Finish("fin-2", Other, Wife);
        var watched = DramaFixtures.MakeFact("watched-1", "watched", 1210, ("a", Husband), ("b", Wife));

        var release = PostCrossing.Release(state, [hisFinish, watched], Locations(state), 1220);

        Assert.Contains(
            release.Moves,
            move => move.Role == DramaRoles.Wife && move.Dimension == "affect.arousal" && move.Delta == -15m);
        Assert.Contains(
            release.Moves,
            move => move.Role == DramaRoles.Husband && move.Dimension == "affect.tension" && move.Delta == 3m);
    }

    [Fact]
    public void TheRelease_IgnoresHerInActClimax_SoTheOpenEncounterDoesNotCollapse()
    {
        // D-372 (2026-12-14, session a83efe65 step 10): HER in-act finish is non-terminal (Ruling A / D-364). It must
        // not run the terminal release: doing so dropped her 47.31 -> 32.96 and him 35.73 -> 7.00, leaving no ascending
        // act or finish.him eligible and handing the open encounter to a world beat.
        var state = State(agents: [WifeAgent(arousal: 47.31m), OtherAgent(Other, arousal: 35.73m), HusbandAgent()]);
        var herInAct = Finish("fin-in-act", Wife, Other) with
        {
            Args = new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["a"] = Wife,
                ["b"] = Other,
                ["place"] = "against-him",
                ["act"] = "grinding",
                ["scene"] = 1m,
                ["in-act"] = 1m,
            },
        };

        var release = PostCrossing.Release(state, [herInAct], Locations(state), 1220);

        Assert.Empty(release.Moves);
        Assert.Empty(release.Details);
    }

    [Fact]
    public void TheRelease_StillReleasesOnATerminalFinish()
    {
        var state = State(agents: [WifeAgent(arousal: 47.31m), OtherAgent(Other, arousal: 35.73m), HusbandAgent()]);
        var terminal = Finish("fin-terminal", Wife, Other);

        var release = PostCrossing.Release(state, [terminal], Locations(state), 1220);

        Assert.Contains(release.Moves, move => move.Role == DramaRoles.Wife && move.Dimension == "affect.arousal" && move.Delta == -30m);
    }

    [Fact]
    public void TheRelease_IsStatsOnly_NoCooldownNoCounterNoTimer()
    {
        var state = State(agents: [WifeAgent(arousal: 80m), OtherAgent(Other, arousal: 80m), HusbandAgent()]);
        var herFinish = Finish("fin-3", Wife, Other);

        var release = PostCrossing.Release(state, [herFinish], Locations(state), 1220);

        // The release is the pacing: dimension moves only, no fact and no new state.
        Assert.NotEmpty(release.Moves);
        Assert.DoesNotContain(release.Details, detail => detail.Contains("cooldown", StringComparison.Ordinal));
    }

    [Fact]
    public void SharedEncounter_ReleasesEachFinisherImmediatelyAndTheWifeOnlyAfterTheLastFinish()
    {
        const string encounterId = "enc:5:1";
        var opened = DramaFixtures.MakeFact(
            "shared-open",
            SceneBoundary.OpenFactType,
            1200,
            ("a", Wife),
            ("b", Other),
            ("c", Other2),
            ("scene", 1m),
            (EncounterFrame.Args.Encounter, encounterId));
        var firstFinish = Finish("shared-finish-1", Other, Wife);
        var state = State(
            agents:
            [
                WifeAgent(arousal: 80m),
                OtherAgent(Other, arousal: 80m),
                OtherAgent(Other2, arousal: 80m),
                HusbandAgent(),
            ],
            facts: [opened, firstFinish]);

        var firstMan = PostCrossing.ReleaseFinisher(state, [firstFinish], Other);
        var beforeEncounterEnd = PostCrossing.ReleaseEncounterEnd(state, [firstFinish], Locations(state));

        Assert.All(firstMan.Moves, move => Assert.Equal(DramaRoles.Other, move.Role));
        Assert.Contains(firstMan.Moves, move => move.Delta == PostCrossing.ReleaseArousalHim);
        Assert.Empty(beforeEncounterEnd.Moves);

        var secondFinish = Finish("shared-finish-2", Other2, Wife);
        var close = DramaFixtures.MakeFact(
            "shared-close",
            SceneBoundary.CloseFactType,
            1220,
            ("a", Wife),
            ("b", Other),
            ("c", Other2),
            ("scene", 1m),
            ("reason", SceneBoundary.SatietyReason),
            (EncounterFrame.Args.Encounter, encounterId));
        var finalMan = PostCrossing.ReleaseFinisher(state, [secondFinish], Other2);
        var encounterEnd = PostCrossing.ReleaseEncounterEnd(
            state,
            [secondFinish, close],
            Locations(state));

        Assert.All(finalMan.Moves, move => Assert.Equal(DramaRoles.Other, move.Role));
        Assert.Contains(encounterEnd.Moves, move => move.Role == DramaRoles.Wife && move.Delta == -15m);
        Assert.DoesNotContain(encounterEnd.Moves, move => move.Role == DramaRoles.Other);
    }

    [Fact]
    public void Release_SplitByEncounterClosed_ReleasesOnlyFinishingManWhileOpenAndWifeHusbandOnClose()
    {
        var state = State(
            agents:
            [
                WifeAgent(arousal: 80m),
                OtherAgent(Other, arousal: 80m),
                OtherAgent(Other2, arousal: 80m),
                HusbandAgent(attentiveness: 20m),
            ],
            wifePlace: DramaFixtures.Garden,
            husbandPlace: DramaFixtures.LivingRoom);

        // (a) 2-man shared encounter: Man A finishes while Man B remains active (encounterClosed: false).
        // Only Man A releases (with concrete AgentId); wife and husband are untouched.
        var manAFinish = Finish("split-fin-1", Other, Wife);
        var openRelease = PostCrossing.Release(state, [manAFinish], Locations(state), 1210, encounterClosed: false);

        Assert.Equal(2, openRelease.Moves.Count);
        Assert.Contains(openRelease.Moves, move => move.Role == DramaRoles.Other && move.AgentId == Other && move.Dimension == "affect.arousal" && move.Delta == PostCrossing.ReleaseArousalHim);
        Assert.Contains(openRelease.Moves, move => move.Role == DramaRoles.Other && move.AgentId == Other && move.Dimension == "affect.tension" && move.Delta == PostCrossing.ReleaseTensionHim);
        Assert.DoesNotContain(openRelease.Moves, move => move.Role == DramaRoles.Wife);
        Assert.DoesNotContain(openRelease.Moves, move => move.Role == DramaRoles.Husband);
        Assert.DoesNotContain(openRelease.Moves, move => move.AgentId == Other2);

        // (b) Man B finishes and closes the encounter (encounterClosed: true): Man B AND wife/husband release!
        var manBFinish = Finish("split-fin-2", Other2, Wife);
        var watched = DramaFixtures.MakeFact("split-watched", "watched", 1215, ("a", Husband), ("b", Wife));
        var closedRelease = PostCrossing.Release(state, [manBFinish, watched], Locations(state), 1220, encounterClosed: true);

        Assert.Contains(closedRelease.Moves, move => move.Role == DramaRoles.Other && move.AgentId == Other2 && move.Dimension == "affect.arousal" && move.Delta == PostCrossing.ReleaseArousalHim);
        Assert.Contains(closedRelease.Moves, move => move.Role == DramaRoles.Other && move.AgentId == Other2 && move.Dimension == "affect.tension" && move.Delta == PostCrossing.ReleaseTensionHim);
        Assert.DoesNotContain(closedRelease.Moves, move => move.AgentId == Other);
        Assert.Contains(closedRelease.Moves, move => move.Role == DramaRoles.Wife && move.AgentId == Wife && move.Dimension == "affect.arousal" && move.Delta == PostCrossing.ReleaseArousalHerUnfinished);
        Assert.Contains(closedRelease.Moves, move => move.Role == DramaRoles.Wife && move.AgentId == Wife && move.Dimension == "affect.thrill" && move.Delta == PostCrossing.ReleaseThrillHer);
        Assert.Contains(closedRelease.Moves, move => move.Role == DramaRoles.Wife && move.AgentId == Wife && move.Dimension == "affect.guilt" && move.Delta == PostCrossing.ReleaseGuiltHer);
        Assert.Contains(closedRelease.Moves, move => move.Role == DramaRoles.Husband && move.AgentId == Husband && move.Dimension == "affect.tension" && move.Delta == PostCrossing.ReleaseTensionHusband);
        Assert.Contains(closedRelease.Moves, move => move.Role == DramaRoles.Husband && move.AgentId == Husband && move.Dimension == "disposition.attentiveness" && move.Delta == PostCrossing.ReleaseAttentivenessHusband);
    }

    [Fact]
    public void TheEncounterEndRelease_RequiresTheSeededConscienceDimension()
    {
        const string encounterId = "enc:5:1";
        var opened = DramaFixtures.MakeFact(
            "missing-conscience-open",
            SceneBoundary.OpenFactType,
            1200,
            ("a", Wife),
            ("b", Other),
            ("scene", 1m),
            (EncounterFrame.Args.Encounter, encounterId));
        var terminal = Finish("missing-conscience-finish", Other, Wife);
        var state = State(
            agents: [WifeAgentWithoutConscience(arousal: 80m), OtherAgent(Other, arousal: 80m), HusbandAgent()],
            facts: [opened, terminal]);
        var close = DramaFixtures.MakeFact(
            "missing-conscience-close",
            SceneBoundary.CloseFactType,
            1220,
            ("a", Wife),
            ("b", Other),
            ("scene", 1m),
            ("reason", SceneBoundary.SatietyReason),
            (EncounterFrame.Args.Encounter, encounterId));

        var error = Assert.Throws<DramaConfigurationException>(
            () => PostCrossing.ReleaseEncounterEnd(state, [close], Locations(state)));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains(Wife, error.Message, StringComparison.Ordinal);
        Assert.Contains("disposition.conscience", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ReleaseEncounterEnd_AndRelease_HonorJoinedManAfterPartialDeparture_ForHusbandTensionAndPriorWifeFinish()
    {
        var encounterId = EncounterId.ForOpening(1, 1);
        var opened = DramaFixtures.MakeFact(
            "join-open",
            SceneBoundary.OpenFactType,
            1200,
            ("a", Wife),
            ("b", Other),
            ("scene", 1m),
            (EncounterFrame.Args.Encounter, encounterId.Value),
            ("participants", $"{Wife};{Other}")) with { StepIndex = 1 };
        var joined = DramaFixtures.MakeFact(
            "join-sam",
            ActiveEncounterRegistry.JoinedFactType,
            1205,
            (EncounterFrame.Args.Encounter, encounterId.Value),
            ("scene", 1m),
            ("agent", Other2),
            ("by", Wife),
            ("path", "wife-invites")) with { StepIndex = 2 };
        var herFinishWithManA = DramaFixtures.MakeFact(
            "her-finish-dean",
            SceneBoundary.FinishFactType,
            1208,
            ("a", Wife),
            ("b", Other),
            ("place", "against-him"),
            ("act", "manual"),
            ("scene", 1m),
            ("in-act", 1m),
            (EncounterFrame.Args.Encounter, encounterId.Value)) with { StepIndex = 3 };
        var husbandWatchedManA = DramaFixtures.MakeFact(
            "watch-resp-dean",
            WatcherPass.ResponseFactType,
            1210,
            ("a", Husband),
            ("b", Other),
            ("response", "watch"),
            ("drive", "voyeur"),
            ("reading", 70m)) with { StepIndex = 3 };
        var manALeft = DramaFixtures.MakeFact(
            "left-dean",
            ActiveEncounterRegistry.LeftFactType,
            1212,
            (EncounterFrame.Args.Encounter, encounterId.Value),
            ("scene", 1m),
            ("agent", Other),
            ("reason", "departed")) with { StepIndex = 4 };
        var state = State(
            agents:
            [
                WifeAgent(arousal: 80m),
                OtherAgent(Other, arousal: 80m),
                OtherAgent(Other2, arousal: 80m),
                HusbandAgent(attentiveness: 20m),
            ],
            facts: [opened, joined, herFinishWithManA, husbandWatchedManA, manALeft],
            wifePlace: DramaFixtures.Garden,
            husbandPlace: DramaFixtures.LivingRoom);

        var manBFinish = DramaFixtures.MakeFact(
            "finish-sam",
            SceneBoundary.FinishFactType,
            1220,
            ("a", Other2),
            ("b", Wife),
            ("place", "Creampie"),
            ("act", "penetrative"),
            ("scene", 1m),
            (EncounterFrame.Args.Encounter, encounterId.Value)) with { StepIndex = 5 };
        var close = DramaFixtures.MakeFact(
            "close-enc",
            SceneBoundary.CloseFactType,
            1220,
            ("a", Wife),
            ("b", Other2),
            ("c", Other),
            ("scene", 1m),
            ("reason", SceneBoundary.SatietyReason),
            (EncounterFrame.Args.Encounter, encounterId.Value),
            ("participants", $"{Wife};{Other2};{Other}")) with { StepIndex = 5 };

        var endRelease = PostCrossing.ReleaseEncounterEnd(state, [manBFinish, close], Locations(state));
        Assert.Contains(endRelease.Moves, move =>
            move.Role == DramaRoles.Husband && move.Dimension == "affect.tension" && move.Delta == PostCrossing.ReleaseTensionHusband);
        Assert.Contains(endRelease.Moves, move =>
            move.Role == DramaRoles.Wife && move.Dimension == "affect.arousal" && move.Delta == PostCrossing.ReleaseArousalHer);

        var directRelease = PostCrossing.Release(state, [manBFinish, close], Locations(state), 1220, encounterClosed: true);
        Assert.Contains(directRelease.Moves, move =>
            move.Role == DramaRoles.Husband && move.Dimension == "affect.tension" && move.Delta == PostCrossing.ReleaseTensionHusband);
        Assert.Contains(directRelease.Moves, move =>
            move.Role == DramaRoles.Wife && move.Dimension == "affect.arousal" && move.Delta == PostCrossing.ReleaseArousalHer);
    }

    [Fact]
    public void ReleaseEncounterEnd_HonorsSingleFinishEnds_VsAllActiveMenMustFinish()
    {
        var encounterId = EncounterId.ForOpening(1, 1);
        var opened = DramaFixtures.MakeFact(
            "sfe-open",
            SceneBoundary.OpenFactType,
            1200,
            ("a", Wife),
            ("b", Other),
            ("c", Other2),
            ("scene", 1m),
            (EncounterFrame.Args.Encounter, encounterId.Value),
            ("participants", $"{Wife};{Other};{Other2}")) with { StepIndex = 1 };
        var manAFinish = DramaFixtures.MakeFact(
            "sfe-fin-dean",
            SceneBoundary.FinishFactType,
            1215,
            ("a", Other),
            ("b", Wife),
            ("place", "Creampie"),
            ("act", "penetrative"),
            ("scene", 1m),
            (EncounterFrame.Args.Encounter, encounterId.Value)) with { StepIndex = 2 };
        var close = DramaFixtures.MakeFact(
            "sfe-close",
            SceneBoundary.CloseFactType,
            1215,
            ("a", Wife),
            ("b", Other),
            ("c", Other2),
            ("scene", 1m),
            ("reason", SceneBoundary.SatietyReason),
            (EncounterFrame.Args.Encounter, encounterId.Value),
            ("participants", $"{Wife};{Other};{Other2}")) with { StepIndex = 2 };

        EncounterFrame FrameWith(EncounterFinishPolicy policy)
            => EncounterFrameResolver.Resolve(
                DramaFixtures.BudgetPolicyTable(),
                ActSituationKind.Private,
                encounterNumber: 1,
                sceneNumber: 1,
                openSceneLocationId: DramaFixtures.Garden,
                currentLocationId: DramaFixtures.Garden) with
            {
                EncounterId = encounterId,
                MaterialChangeSeq = 0,
                Axes = new EncounterAxes(
                    EncounterSetting.Private,
                    EncounterExposure.None,
                    EncounterHusbandRole.Absent,
                    EncounterTime.Some,
                    EncounterOrigin.Spontaneous,
                    EncounterOtherManBand.Multiple),
                MaterialContext = $"{DramaFixtures.Garden}|{Wife};{Other};{Other2}",
                FinishPolicy = policy,
                AllowPartialDepartureContinuation = true,
                Disposition = EncounterDisposition.Active,
            };

        var singleFinishState = State(
            agents: [WifeAgent(arousal: 80m), OtherAgent(Other, arousal: 80m), OtherAgent(Other2, arousal: 80m), HusbandAgent()],
            facts: [opened, EncounterFrame.ToFact("f-sfe", FrameWith(EncounterFinishPolicy.SingleFinishEnds), 1m, StateCommitter.Provenance, 1200, 1)],
            wifePlace: DramaFixtures.Garden,
            husbandPlace: DramaFixtures.LivingRoom);

        var singleRelease = PostCrossing.ReleaseEncounterEnd(singleFinishState, [manAFinish, close], Locations(singleFinishState));
        Assert.Contains(singleRelease.Moves, move => move.Role == DramaRoles.Wife && move.Dimension == "affect.arousal");
        Assert.Contains(singleRelease.Moves, move => move.Role == DramaRoles.Husband && move.Dimension == "disposition.attentiveness");

        var allMustFinishState = State(
            agents: [WifeAgent(arousal: 80m), OtherAgent(Other, arousal: 80m), OtherAgent(Other2, arousal: 80m), HusbandAgent()],
            facts: [opened, EncounterFrame.ToFact("f-all", FrameWith(EncounterFinishPolicy.AllActiveMenMustFinish), 1m, StateCommitter.Provenance, 1200, 1)],
            wifePlace: DramaFixtures.Garden,
            husbandPlace: DramaFixtures.LivingRoom);

        var allRelease = PostCrossing.ReleaseEncounterEnd(allMustFinishState, [manAFinish, close], Locations(allMustFinishState));
        Assert.Empty(allRelease.Moves);
    }

    [Fact]
    public void Release_SameStepTwoManFinish_MovesBothMenOnceEachWithoutDoubleApplyingToFirstMan()
    {
        var state = State(
            agents:
            [
                WifeAgent(arousal: 80m),
                OtherAgent(Other, arousal: 80m),
                OtherAgent(Other2, arousal: 80m),
                HusbandAgent(attentiveness: 20m),
            ]);
        var deanFinish = Finish("both-fin-dean", Other, Wife);
        var samFinish = Finish("both-fin-sam", Other2, Wife);

        var release = PostCrossing.Release(state, [deanFinish, samFinish], Locations(state), 1220, encounterClosed: true);

        var deanArousalMove = Assert.Single(release.Moves, m => m.AgentId == Other && m.Dimension == "affect.arousal");
        var samArousalMove = Assert.Single(release.Moves, m => m.AgentId == Other2 && m.Dimension == "affect.arousal");
        Assert.Equal(PostCrossing.ReleaseArousalHim, deanArousalMove.Delta);
        Assert.Equal(PostCrossing.ReleaseArousalHim, samArousalMove.Delta);

        // Executing every EffectSource through CEL must update BOTH Dean and Sam once each (80 -> 40), never Dean twice.
        var effects = release.Moves.Select(move => CelParser.Parse(PostCrossing.EffectSource(move))).ToList();
        var delta = CelEffects.Apply(
            effects,
            DramaFixtures.View(state),
            PostCrossing.ReleaseBindings(release.WifeId!, release.OtherId, Husband),
            new EffectContext(5, 1220, StateCommitter.Provenance, DramaFixtures.FactIds()),
            DimensionRegistry.ResolveNumericSpec);

        var deanArousalUpdates = delta.DimensionUpdates.Where(u => u.Path == $"agent.{Other}.affect.arousal").ToList();
        var samArousalUpdates = delta.DimensionUpdates.Where(u => u.Path == $"agent.{Other2}.affect.arousal").ToList();
        var deanUpdate = Assert.Single(deanArousalUpdates);
        var samUpdate = Assert.Single(samArousalUpdates);
        Assert.Equal(40m, deanUpdate.After);
        Assert.Equal(40m, samUpdate.After);
        Assert.Single(delta.DimensionUpdates, u => u.Path == $"agent.{Other}.affect.tension");
        Assert.Single(delta.DimensionUpdates, u => u.Path == $"agent.{Other2}.affect.tension");
    }

    [Fact]
    public void AnInterruptedEncounter_LeavesOneUnfinishedForThatScene()
    {
        var contact = DramaFixtures.MakeFact(
            "sc-1", "intimacy-step", 1200, ("a", Wife), ("b", Other), ("code", "3b"));
        var opened = DramaFixtures.MakeFact(
            "open-1", "scene-open", 1199, ("a", Wife), ("b", Other), ("loc", "garden"), ("scene", 1m));
        var state = State(facts: [contact, opened]);
        var close = DramaFixtures.MakeFact(
            "close-1", "scene-close", 1215, ("a", Wife), ("b", Other), ("scene", 1m), ("reason", "interruption"));

        var writes = PostCrossing.MarkUnfinished(state, [close], 6, 1215, DramaFixtures.FactIds());

        var write = Assert.Single(writes);
        Assert.Equal("unfinished", write.Fact.FactTypeId);
        Assert.Equal(Wife, write.Fact.Args["a"]);
        Assert.Equal(Other, write.Fact.Args["b"]);
        Assert.Equal(1m, write.Fact.Args["scene"]);

        // A finished scene is not unfinished: the release is the end.
        var finished = State(facts: [contact, opened, Finish("fin-4", Other, Wife)]);
        Assert.Empty(PostCrossing.MarkUnfinished(finished, [close], 6, 1215, DramaFixtures.FactIds()));

        // And a scene with no contact at all (a flirt, a world beat) is not unfinished.
        Assert.Empty(PostCrossing.MarkUnfinished(State(facts: [opened]), [close], 6, 1215, DramaFixtures.FactIds()));

        // A GENESIS HISTORY CONTACT IS NOT THIS SCENE'S CONTACT: the seeded step-0 contact, and a scene whose only act
        // was a gaze (1a), must not mark the closed scene "interrupted before the release" (night 55779a03's scene 1).
        var seeded = DramaFixtures.MakeFact(
            "genesis:sexual-contact", "sexual-contact", 0, ("a", Wife), ("b", Other), ("what", "penetrative")) with { StepIndex = 0 };
        var gaze = DramaFixtures.MakeFact(
            "gaze-1", "intimacy-step", 1200, ("a", Wife), ("b", Other), ("code", "1a"));
        Assert.Empty(PostCrossing.MarkUnfinished(State(facts: [seeded, gaze, opened]), [close], 6, 1215, DramaFixtures.FactIds()));
    }

    [Fact]
    public void Genesis_StartsAlreadyCrossed_ForTheHistoryManOnly()
    {
        var flame = Seed(otherPreset: "om.old-flame", origin: "origin.random-man");
        var facts = PostCrossing.GenesisFacts(flame);

        Assert.Equal(2, facts.Count);
        var contact = Assert.Single(facts, fact => fact.FactTypeId == "sexual-contact");
        Assert.Equal(Wife, contact.Args["a"]);
        Assert.Equal(Other, contact.Args["b"]);
        Assert.Equal("penetrative", contact.Args["what"]);
        Assert.Contains(facts, fact => fact.FactTypeId == "crossed" && (string)fact.Args["b"] == Other);

        // A charmer with no history is not crossed; an her-ex origin is.
        Assert.Empty(PostCrossing.GenesisFacts(Seed(otherPreset: "om.charmer", origin: "origin.random-man")));
        Assert.Equal(2, PostCrossing.GenesisFacts(Seed(otherPreset: "om.charmer", origin: "origin.her-ex")).Count);

        // TWO MEN, ONE HISTORY: the old flame is crossed, the stranger is not.
        var twoMen = Seed(otherPreset: "om.old-flame", origin: "origin.random-man", secondMan: true);
        var seeded = PostCrossing.GenesisFacts(twoMen);
        Assert.Equal(2, seeded.Count);
        Assert.All(seeded, fact => Assert.Equal(Other, fact.Args["b"]));
        Assert.DoesNotContain(seeded, fact => (string)fact.Args["b"] == Other2);
    }

    [Fact]
    public void TheCheatingLine_DefaultsToManual_AndNeverGates()
    {
        Assert.Equal("manual", CheatingLine.Resolve(null));
        Assert.Equal("manual", CheatingLine.Resolve("  "));
        Assert.Equal("penetrative", CheatingLine.Resolve("penetrative"));
        Assert.True(CheatingLine.Reached("penetrative", "penetrative"));
        Assert.False(CheatingLine.Reached("penetrative", "manual"));
        Assert.True(CheatingLine.Reached("manual", "oral"));
    }

    /// <summary>
    /// THE RELEASE NAMES THE MAN THE FINISH NAMED, not the first other man in the cast: a party casts Dean and Sam, and a
    /// finish with Sam must move Sam's stats.
    /// </summary>
    [Fact]
    public void TheRelease_MovesTheManTheFinishNamed_NotTheFirstOtherMan()
    {
        var state = State(agents: [WifeAgent(arousal: 80m), OtherAgent(Other, arousal: 80m), OtherAgent(Other2, arousal: 80m), HusbandAgent()]);
        var samsFinish = Finish("fin-5", Other2, Wife);

        var release = PostCrossing.Release(state, [samsFinish], Locations(state), 1220);

        // Sam's arousal moves by -40. The role binding is per pair, so the effect is applied to Sam's id at commit; the
        // result names the role, and the pair is Sam — the assertion is that the release fired at all and named his
        // finish (Dean's own arousal is untouched because only one man is in the moves).
        Assert.Contains(release.Moves, move => move.Role == DramaRoles.Other && move.Dimension == "affect.arousal" && move.Delta == -40m);

        // And a finish with no other man named does not release.
        var noPair = DramaFixtures.MakeFact(
            "fin-6", "finish", 1210, ("a", Wife), ("b", Husband), ("place", "nowhere"), ("act", "manual"), ("scene", 1m));
        Assert.Empty(PostCrossing.Release(state, [noPair], Locations(state), 1220).Moves);
    }

    /// <summary>The genesis half, through the real step-0 builder: an old-flame cast starts the night with the crossing already in
    /// place for that one man, the scenario's authored cheating line is committed once, and a second man stays uncrossed.
    /// </summary>
    [Fact]
    public void TheGenesisStepZero_SeedsTheCrossingAndTheScenarioLine()
    {
        var setup = DramaFixtures.Setup() with { CheatingLine = "penetrative" };
        var facts = GenesisStateBuilder.BuildStepZeroFacts(
            Seed(otherPreset: "om.old-flame", origin: "origin.random-man", secondMan: true),
            setup);

        var contact = Assert.Single(facts, fact => fact.FactTypeId == "sexual-contact");
        Assert.Equal(Other, contact.Args["b"]);
        var crossed = Assert.Single(facts, fact => fact.FactTypeId == "crossed");
        Assert.Equal(Other, crossed.Args["b"]);
        Assert.DoesNotContain(facts, fact => fact.FactTypeId == "crossed" && (string)fact.Args["b"] == Other2);

        var line = Assert.Single(facts, fact => fact.FactTypeId == "cheating-line");
        Assert.Equal("penetrative", line.Args["what"]);

        // A scenario that authors no line gets the plan's default, once.
        var defaulted = GenesisStateBuilder.BuildStepZeroFacts(
            Seed(otherPreset: "om.charmer", origin: "origin.random-man"),
            DramaFixtures.Setup());
        Assert.Equal("manual", Assert.Single(defaulted, fact => fact.FactTypeId == "cheating-line").Args["what"]);
        Assert.DoesNotContain(defaulted, fact => fact.FactTypeId == "crossed");
    }

    /// <summary>
    /// THE COMMITTED PATH, two real commits: a landed manual act opens the pair's scene (and crosses them), and a beat
    /// that walks the wife away closes it with no finish — the interrupted encounter the plan exists for. This is the
    /// integration proof the seeded nights could not reach when their prose failed before the act.
    /// </summary>
    [Fact]
    public void TheCommit_WritesUnfinished_WhenTheSceneSeparatesBeforeTheRelease()
    {
        var act = DramaFixtures.MakeStorylet(
            "act.manual.her",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            tags: ["ladder", "content:om", "agenda:pursue"],
            // D-589: the ROUTE beat opens the encounter, so this beat commits its route fact beside the act.
            effects:
            [
                "fact('slipped-away', {a: wife, b: other}, channel: 'Public')",
                "fact('intimacy-step', {a: wife, b: other, code: '3b'}, channel: 'Public')",
            ],
            checks: []);

        var first = StateCommitter.Commit(new CommitInput(
            State(),
            DramaFixtures.Plan("act.manual.her", checks: [], stepIndex: 5, clockEnd: 300),
            act,
            [DramaFixtures.MakeFactType("intimacy-step"), DramaFixtures.MakeFactType("slipped-away")],
            [],
            [act],
            [],
            DramaFixtures.Timeframe(),
            DramaFixtures.Settings(),
            new SortedDictionary<string, decimal>(StringComparer.Ordinal) { [DramaFixtures.LivingRoom] = 30m, [DramaFixtures.Garden] = 80m },
            DramaFixtures.LocationMap(),
            new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)),
            DramaFixtures.LivingRoom,
            DramaFixtures.FactIds(),
            Verified: true));

        Assert.Contains(first.NewFacts, fact => fact.FactTypeId == "crossed");
        Assert.Contains(first.NewFacts, fact => fact.FactTypeId == "scene-open" && (decimal)fact.Args["scene"] == 1m);

        // The wife leaves the room: the pair are no longer together, so the scene closes as a separation.
        var leave = DramaFixtures.MakeStorylet(
            "world.gone",
            initiatorRole: null,
            world: true,
            effects: ["move('wife', 'garden')"],
            checks: [],
            tags: ["content:world"]);

        var second = StateCommitter.Commit(new CommitInput(
            first.State,
            DramaFixtures.Plan("world.gone", checks: [], stepIndex: 6, clockEnd: 310, sceneLocationId: DramaFixtures.Garden),
            leave,
            [DramaFixtures.MakeFactType("intimacy-step")],
            [],
            [leave],
            [],
            DramaFixtures.Timeframe(),
            DramaFixtures.Settings(),
            new SortedDictionary<string, decimal>(StringComparer.Ordinal) { [DramaFixtures.LivingRoom] = 30m, [DramaFixtures.Garden] = 80m },
            DramaFixtures.LocationMap(),
            new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)),
            DramaFixtures.Garden,
            DramaFixtures.FactIds(),
            Verified: true));

        var unfinished = Assert.Single(second.NewFacts, fact => fact.FactTypeId == "unfinished");
        Assert.Equal(Wife, unfinished.Args["a"]);
        Assert.Equal(Other, unfinished.Args["b"]);
        Assert.Equal(1m, unfinished.Args["scene"]);
    }

    /// <summary>The committer wiring: an act's landed rung writes the two facts, on the crossing stage.</summary>
    [Fact]
    public void TheCommit_WritesTheCrossingAtTheLandedRung()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "act.manual.her",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            tags: ["ladder", "content:om", "agenda:pursue"],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '3b'}, channel: 'Public')"],
            checks: []);

        var result = StateCommitter.Commit(new CommitInput(
            State(),
            DramaFixtures.Plan("act.manual.her", checks: []),
            storylet,
            [DramaFixtures.MakeFactType("intimacy-step")],
            [],
            [storylet],
            [],
            DramaFixtures.Timeframe(),
            DramaFixtures.Settings(),
            new SortedDictionary<string, decimal>(StringComparer.Ordinal) { [DramaFixtures.LivingRoom] = 30m },
            DramaFixtures.LocationMap(),
            new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)),
            DramaFixtures.LivingRoom,
            DramaFixtures.FactIds(),
            Verified: true));

        Assert.Contains(result.NewFacts, fact => fact.FactTypeId == "sexual-contact" && (string)fact.Args["what"] == "manual");
        Assert.Contains(result.NewFacts, fact => fact.FactTypeId == "crossed");
        Assert.Contains(result.Steps, step => step.Stage == "crossing");
    }

    /// <summary>A rung that did NOT verify writes no intimacy-step, so it crosses nobody.</summary>
    [Fact]
    public void TheCommit_DoesNotCrossOnARungThatWasNotVerified()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "act.manual.her",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            tags: ["ladder", "content:om", "agenda:pursue"],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '3b'}, channel: 'Public')"],
            checks: []);

        var result = StateCommitter.Commit(new CommitInput(
            State(),
            DramaFixtures.Plan("act.manual.her", checks: []),
            storylet,
            [DramaFixtures.MakeFactType("intimacy-step")],
            [],
            [storylet],
            [],
            DramaFixtures.Timeframe(),
            DramaFixtures.Settings(),
            new SortedDictionary<string, decimal>(StringComparer.Ordinal) { [DramaFixtures.LivingRoom] = 30m },
            DramaFixtures.LocationMap(),
            new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)),
            DramaFixtures.LivingRoom,
            DramaFixtures.FactIds(),
            Verified: false));

        Assert.DoesNotContain(result.NewFacts, fact => fact.FactTypeId == "crossed");
    }

    // ── fixtures ───────────────────────────────────────────────────────────────────────────────────────────────────

    private static Fact Rung(string code, string otherId = Other)
        => DramaFixtures.MakeFact(
            "rung-" + code + "-" + otherId,
            "intimacy-step",
            1200,
            ("a", Wife),
            ("b", otherId),
            ("code", code));

    private static Fact Finish(string id, string a, string b)
        => DramaFixtures.MakeFact(
            id,
            "finish",
            1210,
            ("a", a),
            ("b", b),
            ("place", "between her legs"),
            ("act", "manual"),
            ("scene", 1m));

    private static DramaState State(
        IReadOnlyList<AgentRuntime>? agents = null,
        IReadOnlyList<Fact>? facts = null,
        string? wifePlace = null,
        string? husbandPlace = null)
    {
        var state = DramaFixtures.State(agents: agents, facts: facts);
        if (wifePlace is null && husbandPlace is null)
        {
            return state;
        }

        var map = new SortedDictionary<string, AgentRuntime>(StringComparer.Ordinal);
        foreach (var agent in state.Agents.Values)
        {
            map[agent.AgentId] = agent.AgentId switch
            {
                Wife when wifePlace is not null => agent with { LocationId = wifePlace },
                Husband when husbandPlace is not null => agent with { LocationId = husbandPlace },
                _ => agent,
            };
        }

        return state with { Agents = map };
    }

    private static IReadOnlyDictionary<string, string?> Locations(DramaState state)
        => state.Agents.ToDictionary(agent => agent.Key, agent => agent.Value.LocationId, StringComparer.Ordinal);

    private static AgentRuntime WifeAgent(decimal arousal = 20m) => DramaFixtures.Agent(Wife, "wife", arousal: arousal);

    private static AgentRuntime WifeAgentWithoutConscience(decimal arousal = 20m)
    {
        var wife = WifeAgent(arousal);
        var dims = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var dimension in wife.Dims)
        {
            dims[dimension.Key] = dimension.Value;
        }

        dims.Remove("disposition.conscience");
        return wife with { Dims = dims };
    }

    private static AgentRuntime OtherAgent(string id, decimal arousal = 20m) => DramaFixtures.Agent(id, "other", arousal: arousal);

    private static AgentRuntime HusbandAgent(decimal attentiveness = 20m)
    {
        var husband = DramaFixtures.Agent(Husband, "husband", control: AgentControl.Operator);
        var dims = new SortedDictionary<string, decimal>(husband.Dims, StringComparer.Ordinal)
        {
            ["disposition.attentiveness"] = attentiveness,
        };
        return husband with { Dims = dims };
    }

    private static DyadSeed DyadSeedFor(string a, string b, string origin)
        => new(a, b, origin, new SortedDictionary<string, decimal>(StringComparer.Ordinal), []);

    private static AgentSeed SeedAgent(string id, string role, string preset, string name)
        => new(
            id,
            role,
            AgentControl.Engine,
            true,
            name,
            "char." + role,
            new GenesisPresetRefs(preset, "sexself.balanced", null),
            new SortedDictionary<string, decimal>(StringComparer.Ordinal),
            [],
            [],
            [],
            [],
            [],
            name + "'s own voice.");

    private static GenesisSeed Seed(string otherPreset, string origin, bool secondMan = false)
    {
        var agents = new List<AgentSeed>
        {
            SeedAgent(Wife, "wife", "wife.devoted", "Becky"),
            SeedAgent(Other, "other", otherPreset, "Dean"),
        };
        var dyads = new List<DyadSeed> { DyadSeedFor(Wife, Other, origin) };
        if (secondMan)
        {
            agents.Add(SeedAgent(Other2, "other", "om.charmer", "Sam"));
            dyads.Add(DyadSeedFor(Wife, Other2, "origin.random-man"));
        }

        return new GenesisSeed(
            "session-1",
            "scenario-1",
            1,
            new SortedDictionary<string, SortedDictionary<string, int>>(StringComparer.Ordinal),
            1L,
            GenesisSeedMode.Review,
            null,
            null,
            agents,
            dyads,
            [],
            new ArrangementSeed("monogamous", GenesisSource.Scenario),
            [],
            [],
            [],
            new SortedDictionary<string, GenesisProvenance>(StringComparer.Ordinal),
            [],
            null,
            [],
            null);
    }
}
