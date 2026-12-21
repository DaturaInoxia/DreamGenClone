using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-466 (2026-12-19): the post-encounter window and the re-entry first slice. The window is the return/compose, the
/// regular life/timetable, the wife's realization that she got away with it, then a FRESH pre-scene whose intent is
/// rebuilt from the real knowledge state. The tests pin the phase, the serial/exit, the world cap lift, the phase's
/// allow-list and the stat-driven mode difference; the content is pinned in PostEncounterContentTests.
/// </summary>
public sealed class PostEncounterTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";

    [Fact]
    public void ThePostEncounterPhase_StartsOnTheReturn_AndExitsAtTheWifeRealization()
    {
        var facts = new List<Fact>
        {
            F("f-1", "crossed", 900, 9, ("a", Wife), ("b", Other)),
            F("f-2", "intimacy-step", 1000, 11, ("a", Wife), ("code", "1c")),
            F("f-3", "intimacy-step", 1020, 12, ("a", Wife), ("code", "3a")),
            F("f-4", "hides-knows", 1100, 10, ("a", Husband), ("b", Wife)),
            F("f-5", "aftermath", 1200, 13, ("a", Wife), ("kind", "return")),
        };
        var pre = SceneSelectionContext.For(facts, Agents(wifeArousal: 58.77m), stepIndex: 14);
        Assert.NotNull(pre);
        Assert.Equal(EncounterPhase.PostEncounter, pre!.Phase);
        var state = Assert.IsType<PostEncounterState>(pre.PostEncounter);
        Assert.True(state.Active);
        Assert.Equal(PostEncounterStage.Settling, state.Stage);
        Assert.Equal(13, state.ReturnStep);
        Assert.False(state.Composed);
        Assert.False(state.Noticed);
        Assert.False(state.WorldWindow);
        Assert.False(state.GotAwayWithIt);
        Assert.Equal(KnowledgeState.Secret, state.Knowledge);
        Assert.Equal(SceneStance.Watches, state.Stance);
        Assert.True(state.HidesKnows);
        Assert.Equal(2, state.LandedRungs);
        Assert.True(state.Crossed);
        Assert.True(state.OtherManAway);
        Assert.False(state.ModeArmed);
        Assert.Equal("aftermath", state.AftermathIntent.Goal);
        Assert.Equal("settle", state.AftermathIntent.Outcome);

        // D-478: the world/regular-life window is plural, and the other man stays away through it. One generic world
        // beat keeps the Settling stage; the second opens the World stage; he is still away, and the wife is still in
        // her ordinary evening until the realization.
        var worldFacts = new List<Fact>(facts)
        {
            F("f-6", "noticed", 1300, 14, ("a", Husband), ("b", Wife)),
            F("f-7", "scene-beat", 1400, 17, ("code", "world.background-conversation")),
            // One world.movement beat writes joined-activity and scene-beat (run 1 f06fe161 step 15); it is ONE beat.
            F("f-7b", "joined-activity", 1400, 17, ("activity", "the terrace")),
        };
        var world = SceneSelectionContext.For(worldFacts, Agents(wifeArousal: 58.77m), stepIndex: 18);
        Assert.NotNull(world);
        Assert.Equal(EncounterPhase.PostEncounter, world!.Phase);
        var worldState = Assert.IsType<PostEncounterState>(world.PostEncounter);
        Assert.True(worldState.Active);
        Assert.Equal(PostEncounterStage.Settling, worldState.Stage);
        Assert.False(worldState.WorldWindow);
        Assert.True(worldState.OtherManAway);
        Assert.True(worldState.Noticed);

        var secondWorldFacts = new List<Fact>(worldFacts)
        {
            F("f-8", "scene-beat", 1410, 18, ("code", "world.background-conversation")),
        };
        var secondWorld = SceneSelectionContext.For(secondWorldFacts, Agents(wifeArousal: 58.77m), stepIndex: 19);
        Assert.NotNull(secondWorld);
        var secondWorldState = Assert.IsType<PostEncounterState>(secondWorld!.PostEncounter);
        Assert.Equal(PostEncounterStage.World, secondWorldState.Stage);
        Assert.True(secondWorldState.WorldWindow);
        Assert.True(secondWorldState.OtherManAway);

        // The realization is the exit. It is stat-dependent/generic and writes only got-away; the first slice's
        // difference uses the EXISTING non-mode stats, PostCrossing, exhibitionism/stag, display/direct/invitation.
        // The 1.23 arousal shortfall to wife-reawakening is recorded, not closed (the mode is not armed here).
        var realizedFacts = new List<Fact>(secondWorldFacts)
        {
            F("f-9", "got-away", 1500, 20, ("a", Wife), ("what", "she got away with it")),
        };
        var realized = SceneSelectionContext.For(realizedFacts, Agents(wifeArousal: 58.77m), stepIndex: 21);
        Assert.NotNull(realized);
        Assert.Equal(EncounterPhase.None, realized!.Phase);
        var realizedState = Assert.IsType<PostEncounterState>(realized.PostEncounter);
        Assert.False(realizedState.Active);
        Assert.Equal(PostEncounterStage.Realized, realizedState.Stage);
        Assert.False(realizedState.OtherManAway);
        Assert.True(realizedState.GotAwayWithIt);
        Assert.False(realizedState.ModeArmed);
        Assert.False(SituationModes.WifeReawakening(
            realizedState.WifeArousal,
            realizedState.WifeThrill,
            realizedState.WifeStandards,
            realizedState.LandedRungs));
        Assert.True(SituationModes.ArousalFloor - realizedState.WifeArousal > 1m);
        Assert.Equal(KnowledgeState.Secret, realizedState.Knowledge);
        Assert.Equal(SceneStance.Watches, realizedState.Stance);
        Assert.Equal("aftermath", realizedState.AftermathIntent.Goal);
        Assert.True(realizedState.ExhibitionismLive);
        Assert.Equal(ConsentFrame.Stag, realizedState.ConsentFrame);
    }

    [Fact]
    public void ThePostEncounterIntent_IsNotTheClosedEncounter_AndTheKnowledgeIsReal()
    {
        var facts = new List<Fact>
        {
            F("f-1", "crossed", 900, 9, ("a", Wife), ("b", Other)),
            F("f-2", "hides-knows", 1100, 10, ("a", Husband), ("b", Wife)),
            F("f-3", "aftermath", 1200, 13, ("a", Wife), ("kind", "return")),
        };
        var scene = SceneSelectionContext.For(facts, Agents(wifeArousal: 58.77m), stepIndex: 14);
        Assert.NotNull(scene);
        var post = Assert.IsType<PostEncounterState>(scene!.PostEncounter);

        // The phase's intent has left the old goal. The state carries the real Secret/Watches knowledge, not the old
        // hardcoded Unaware reading the orchestrator carried; D-467 retired the separate next-intent projection.
        Assert.Equal("aftermath", post.AftermathIntent.Goal);
        Assert.Equal("settle", post.AftermathIntent.Outcome);
        Assert.Equal(KnowledgeState.Secret, post.Knowledge);
        Assert.Equal(KnowledgeState.Secret, post.Terms.Knowledge);
        Assert.Equal(SceneStance.Watches, post.Terms.Stance);
    }

    [Fact]
    public void ThePostEncounterPhase_DoesNotRealizeAfterOneRegularLifeCoupleTime()
    {
        // D-478 follow-up (run 4 c91c4c20: compose 12 -> husband.couple-time 13 -> wife.realizes 14). The couple-time
        // is a regular-life beat (thread-start social); the compose's thread-start conceal is not a world beat. One
        // regular-life beat is not the two-beat post-compose window.
        var facts = new List<Fact>
        {
            F("f-1", "crossed", 900, 9, ("a", Wife), ("b", Other)),
            F("f-2", "hides-knows", 1100, 10, ("a", Husband), ("b", Wife)),
            F("f-3", "aftermath", 1200, 13, ("a", Wife), ("kind", "return")),
            F("f-4", "returned-composed", 1250, 14, ("a", Wife), ("b", Husband), ("what", "composed")),
            F("f-5", "thread-start", 1250, 14, ("a", Wife), ("b", Husband), ("kind", "conceal"), ("scene", 0)),
            F("f-6", "advance-refused", 1260, 15, ("a", Husband), ("b", Wife), ("beat", "agenda:couple-time"), ("scene", 0)),
            F("f-7", "thread-start", 1260, 15, ("a", Wife), ("b", Husband), ("kind", "social"), ("scene", 0)),
        };

        var scene = SceneSelectionContext.For(facts, Agents(wifeArousal: 58.77m), stepIndex: 16);
        Assert.NotNull(scene);
        var post = Assert.IsType<PostEncounterState>(scene!.PostEncounter);
        Assert.True(post.Active);
        Assert.True(post.Composed);
        Assert.False(post.WorldWindow);
        Assert.True(post.OtherManAway);
    }

    [Fact]
    public void ThePostEncounterPhase_ReservesTheNextWorldBeat_InsteadOfRealizingAfterOneCoupleTime()
    {
        // D-479 phase proof (run 4 c91c4c20): with one regular-life couple-time after the compose, the phase must keep
        // the realization out and reserve the next world/regular-life beat.
        var world = DramaFixtures.MakeStorylet(
            "world.regular",
            initiatorRole: null,
            world: true,
            tags: ["content:world"],
            preconditions: "true",
            roles: [DramaFixtures.Role("wife")]);
        var realization = DramaFixtures.MakeStorylet(
            "wife.realizes",
            initiatorRole: "wife",
            tags: ["content:realization", "agenda:aftermath"],
            preconditions: "true",
            roles: [DramaFixtures.Role("wife")]);
        var facts = new List<Fact>
        {
            F("f-1", "crossed", 900, 9, ("a", Wife), ("b", Other)),
            F("f-2", "hides-knows", 1100, 10, ("a", Husband), ("b", Wife)),
            F("f-3", "aftermath", 1200, 13, ("a", Wife), ("kind", "return")),
            F("f-4", "returned-composed", 1250, 14, ("a", Wife), ("b", Husband), ("what", "composed")),
            F("f-5", "thread-start", 1250, 14, ("a", Wife), ("b", Husband), ("kind", "conceal"), ("scene", 0)),
            F("f-6", "advance-refused", 1260, 15, ("a", Husband), ("b", Wife), ("beat", "agenda:couple-time"), ("scene", 0)),
            F("f-7", "thread-start", 1260, 15, ("a", Wife), ("b", Husband), ("kind", "social"), ("scene", 0)),
        };
        var scene = Scene(facts, stepIndex: 16);
        var outcome = Select([world, realization], facts, stepIndex: 16, scene: scene);

        Assert.Equal("world.regular", outcome.Result!.Storylet.Id);
        Assert.False(CandidateEligible(outcome, "wife.realizes"));
        Assert.Contains("post-encounter:world-reserved", CandidateFailure(outcome, "wife.realizes"));
    }

    [Fact]
    public void ThePostEncounterPhase_ServesTheComposeRegularLifeAndRealization_ButNotTheNextApproach()
    {
        var state = new EncounterState(EncounterPhase.PostEncounter, ActAvailable: true, Intent([]));

        Assert.True(EncounterPhasePolicy.Serves(Candidate("wife.composes"), state));
        Assert.True(EncounterPhasePolicy.Serves(Candidate("world.at-the-table"), state));
        Assert.True(EncounterPhasePolicy.Serves(Candidate("wife.realizes"), state));
        Assert.True(EncounterPhasePolicy.Serves(Candidate("wife.conceal"), state));
        Assert.True(EncounterPhasePolicy.Serves(Candidate("husband.covers"), state));
        Assert.True(EncounterPhasePolicy.Serves(Candidate("wife.couple-time"), state));

        Assert.False(EncounterPhasePolicy.Serves(Candidate("om.assumes"), state));
        Assert.False(EncounterPhasePolicy.Serves(Candidate("wife.invites"), state));
        Assert.False(EncounterPhasePolicy.Serves(Candidate("display.flash.ass"), state));
        Assert.False(EncounterPhasePolicy.Serves(Candidate("publicfacade.pretends"), state));
        Assert.False(EncounterPhasePolicy.Serves(Candidate("act.gaze"), state));
    }

    [Fact]
    public void AfterRealization_BothSidesApproachContentServesInTheNormalPreScene_AndNoProjectionIsSet()
    {
        var state = new EncounterState(EncounterPhase.None, ActAvailable: true, Intent([]));

        Assert.True(EncounterPhasePolicy.Serves(Candidate("wife.proposition"), state));
        Assert.True(EncounterPhasePolicy.Serves(Candidate("om.proposition"), state));
        Assert.True(EncounterPhasePolicy.Serves(Candidate("wife.flirt"), state));
        Assert.True(EncounterPhasePolicy.Serves(Candidate("om.flirt"), state));
    }

    [Fact]
    public void TheHusbandParticipantBeats_ServeBesideAnAvailableAct()
    {
        var state = new EncounterState(EncounterPhase.None, ActAvailable: true, Intent([]));

        foreach (var id in new[]
        {
            "facilitate.arrange-to-watch",
            "stag.ask-her",
            "stag.joins",
            "group.husband-joins",
            "husband.confront",
            "husband.boundary-assert",
        })
        {
            Assert.True(EncounterPhasePolicy.Serves(Candidate(id), state), id + " must serve as the husband's own beat");
        }
    }

    [Fact]
    public void AfterRealization_ThePhaseIsNone_SoThePostWindowCannotLoop()
    {
        var ctx = SceneSelectionContext.For(
            [
                F("f-1", "crossed", 900, 9, ("a", Wife), ("b", Other)),
                F("f-2", "aftermath", 1000, 10, ("a", Wife), ("kind", "return")),
                F("f-3", "returned-composed", 1100, 11, ("a", Wife)),
                F("f-4", "scene-beat", 1200, 12, ("code", "world.background-conversation")),
                F("f-5", "got-away", 1300, 13, ("a", Wife), ("what", "she got away with it")),
            ],
            Agents(wifeArousal: 58.77m),
            stepIndex: 14);
        Assert.NotNull(ctx);
        Assert.Equal(EncounterPhase.None, ctx!.Phase);
        Assert.False(ctx.PostEncounter!.Active);
        Assert.True(ctx.PostEncounter.GotAwayWithIt);
    }

    [Fact]
    public void ThePostEncounterWindow_IsPerEncounter_TheSecondReturnReopensIt()
    {
        // D-482 (run 5 d1b959b3): encounter 1's window ran return 13 -> compose 14 -> world 15/16 -> got-away 17.
        // Encounter 2 finished at 27 and resolved at 28. The old got-away is history; the second return must open a
        // second window of its own.
        var facts = new List<Fact>
        {
            F("r-1", "aftermath", 1200, 13, ("a", Wife), ("kind", "return")),
            F("r-2", "returned-composed", 1250, 14, ("a", Wife), ("b", Husband), ("what", "composed")),
            F("r-3", "scene-beat", 1300, 15, ("code", "world.movement.wife-garden")),
            F("r-4", "scene-beat", 1310, 16, ("code", "world.movement.husband-cards")),
            F("r-5", "got-away", 1320, 17, ("a", Wife), ("what", "she got away with it")),
            F("r-6", "noticed", 1400, 22, ("a", Husband), ("b", Wife)),
            F("r-7", "scene-open", 1450, 23, ("a", Wife), ("b", Other), ("loc", "living-room"), ("scene", 3m)),
            F("r-8", "finish", 1500, 27, ("a", Other), ("b", Wife), ("place", "On Tits"), ("scene", 3m)),
            F("r-9", "scene-close", 1500, 27, ("a", Wife), ("b", Other), ("reason", "satiety"), ("scene", 3m)),
            F("r-10", "finish-resolved", 1510, 28, ("a", Wife), ("b", Other), ("how", "leave")),
        };

        // The second finish is resolved and its return is due; the first window's realized state must not already
        // close the second window.
        var resolved = SceneSelectionContext.For(facts, Agents(wifeArousal: 58.77m), stepIndex: 29);
        Assert.NotNull(resolved);
        Assert.Equal(EncounterPhase.Resolved, resolved!.Phase);
        Assert.True(resolved.FinishReturnPending);

        // The second return lands at 29: the window reopens on it.
        var secondWindowFacts = new List<Fact>(facts)
        {
            F("r-11", "aftermath", 1520, 29, ("a", Wife), ("kind", "return")),
        };
        var secondWindow = SceneSelectionContext.For(secondWindowFacts, Agents(wifeArousal: 58.77m), stepIndex: 30);
        Assert.NotNull(secondWindow);
        Assert.Equal(EncounterPhase.PostEncounter, secondWindow!.Phase);
        var state = Assert.IsType<PostEncounterState>(secondWindow.PostEncounter);
        Assert.True(state.Active);
        Assert.Equal(PostEncounterStage.Settling, state.Stage);
        Assert.Equal(29, state.ReturnStep);
        Assert.False(state.Composed);
        Assert.False(state.Noticed);
        Assert.False(state.WorldWindow);
        Assert.False(state.GotAwayWithIt);
        Assert.True(state.OtherManAway);

        // Its own compose (30), its own two world beats (31/32), then its own realization (33).
        var composeFacts = new List<Fact>(secondWindowFacts)
        {
            F("r-12", "returned-composed", 1530, 30, ("a", Wife), ("b", Husband), ("what", "composed")),
            F("r-13", "thread-start", 1530, 30, ("a", Wife), ("b", Husband), ("kind", "conceal"), ("scene", 0)),
        };
        var composedState = Assert.IsType<PostEncounterState>(
            SceneSelectionContext.For(composeFacts, Agents(wifeArousal: 58.77m), stepIndex: 31)!.PostEncounter);
        Assert.True(composedState.Active);
        Assert.True(composedState.Composed);
        Assert.False(composedState.Noticed);
        Assert.False(composedState.WorldWindow);

        var worldFacts = new List<Fact>(composeFacts)
        {
            F("r-14", "scene-beat", 1540, 31, ("code", "world.movement.wife-garden")),
            F("r-15", "scene-beat", 1550, 32, ("code", "world.movement.husband-cards")),
        };
        var worldState = Assert.IsType<PostEncounterState>(
            SceneSelectionContext.For(worldFacts, Agents(wifeArousal: 58.77m), stepIndex: 33)!.PostEncounter);
        Assert.True(worldState.Active);
        Assert.Equal(PostEncounterStage.World, worldState.Stage);
        Assert.True(worldState.WorldWindow);
        Assert.True(worldState.OtherManAway);

        var realizedFacts = new List<Fact>(worldFacts)
        {
            F("r-16", "got-away", 1560, 33, ("a", Wife), ("what", "she got away with it")),
        };
        var realized = SceneSelectionContext.For(realizedFacts, Agents(wifeArousal: 58.77m), stepIndex: 34);
        Assert.NotNull(realized);
        Assert.Equal(EncounterPhase.None, realized!.Phase);
        var realizedState = Assert.IsType<PostEncounterState>(realized.PostEncounter);
        Assert.False(realizedState.Active);
        Assert.Equal(PostEncounterStage.Realized, realizedState.Stage);
        Assert.True(realizedState.GotAwayWithIt);
        Assert.False(realizedState.OtherManAway);
    }

    [Fact]
    public void ThePostEncounterPhase_ReservesTheCompose_ThenTheWorld_ThenTheRealization_AndBlocksTheApproach()
    {
        var settle = DramaFixtures.MakeStorylet(
            "wife.composes",
            initiatorRole: "wife",
            tags: ["content:return-settle", "agenda:conceal"],
            preconditions: "true",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("husband", order: 1)]);
        var world = DramaFixtures.MakeStorylet(
            "world.regular",
            initiatorRole: null,
            world: true,
            tags: ["content:world"],
            preconditions: "true",
            roles: [DramaFixtures.Role("wife")]);
        var realization = DramaFixtures.MakeStorylet(
            "wife.realizes",
            initiatorRole: "wife",
            tags: ["content:realization", "agenda:aftermath"],
            preconditions: "exists(fact('scene-beat', {}))",
            roles: [DramaFixtures.Role("wife")]);
        var pursuit = DramaFixtures.MakeStorylet(
            "om.assumes",
            initiatorRole: "other",
            intentionPredicate: "agent(other).need.attention > 0",
            intentionStrength: "agent(other).need.attention",
            tags: ["agenda:pursue"],
            preconditions: "true",
            roles: [DramaFixtures.Role("other"), DramaFixtures.Role("wife", order: 1)]);
        var display = DramaFixtures.MakeStorylet(
            "display.kneel",
            initiatorRole: "wife",
            tags: ["content:display", "agenda:attention-seeking"],
            preconditions: "true",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)]);
        var facade = DramaFixtures.MakeStorylet(
            "publicfacade.pretends",
            initiatorRole: "wife",
            tags: ["agenda:conceal", "theme:public-facade"],
            preconditions: "true",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1), DramaFixtures.Role("husband", order: 2)]);
        var covers = DramaFixtures.MakeStorylet(
            "husband.covers",
            initiatorRole: "husband",
            intentionPredicate: "agent(husband).need.attention > 0",
            intentionStrength: "agent(husband).need.attention",
            tags: ["agenda:conceal"],
            preconditions: "true",
            roles: [DramaFixtures.Role("husband"), DramaFixtures.Role("wife", order: 1), DramaFixtures.Role("other", order: 2)]);
        var storylets = new[] { settle, world, realization, pursuit, display, facade, covers };

        // 1. No compose result yet: the composure owns the beat; the world/realization wait and the next approach is out.
        var settleFacts = new List<Fact>
        {
            F("s-1", "crossed", 900, 9, ("a", Wife), ("b", Other)),
            F("s-2", "hides-knows", 1100, 10, ("a", Husband), ("b", Wife)),
            F("s-3", "aftermath", 1200, 13, ("a", Wife), ("kind", "return")),
        };
        var settleScene = Scene(settleFacts, stepIndex: 14);
        var settleOutcome = Select(storylets, settleFacts, stepIndex: 14, scene: settleScene);
        Assert.Equal("wife.composes", settleOutcome.Result!.Storylet.Id);
        Assert.Contains("post-encounter:settle-reserved", CandidateFailure(settleOutcome, "world.regular"));
        Assert.Contains("post-encounter:other-man-away", CandidateFailure(settleOutcome, "husband.covers"));
        Assert.False(CandidateEligible(settleOutcome, "om.assumes"));
        Assert.False(CandidateEligible(settleOutcome, "publicfacade.pretends"));

        // 2. The husband has noticed (the composure fell flat) and there is no world beat yet: the regular life owns it.
        var worldFacts = new List<Fact>(settleFacts)
        {
            F("s-4", "noticed", 1300, 14, ("a", Husband), ("b", Wife)),
        };
        var worldScene = Scene(worldFacts, stepIndex: 15);
        var worldOutcome = Select(storylets, worldFacts, stepIndex: 15, scene: worldScene);
        Assert.Equal("world.regular", worldOutcome.Result!.Storylet.Id);
        Assert.Contains("post-encounter:world-reserved", CandidateFailure(worldOutcome, "wife.composes"));
        Assert.Contains("post-encounter:other-man-away", CandidateFailure(worldOutcome, "husband.covers"));
        Assert.False(CandidateEligible(worldOutcome, "om.assumes"));

        // 3. One generic world beat is not enough (D-478): the second world beat still owns the beat; the other man is
        // still away through the World stage. The single step writes two world facts (joined-activity + scene-beat);
        // that is still ONE beat.
        var tableFacts = new List<Fact>(worldFacts)
        {
            F("s-5", "scene-beat", 1400, 17, ("code", "world.background-conversation")),
            F("s-5b", "joined-activity", 1400, 17, ("activity", "the terrace")),
        };
        var tableScene = Scene(tableFacts, stepIndex: 18);
        Assert.True(tableScene.PostEncounter!.OtherManAway);
        var tableOutcome = Select(storylets, tableFacts, stepIndex: 18, scene: tableScene);
        Assert.Equal("world.regular", tableOutcome.Result!.Storylet.Id);
        Assert.Contains("post-encounter:world-reserved", CandidateFailure(tableOutcome, "wife.realizes"));
        Assert.Contains("post-encounter:other-man-away", CandidateFailure(tableOutcome, "husband.covers"));
        Assert.False(CandidateEligible(tableOutcome, "om.assumes"));
        Assert.False(CandidateEligible(tableOutcome, "publicfacade.pretends"));

        // 4. With the second world beat landed, the realization owns the exit; the other man is still away until the
        // realization returns him for the next approach.
        var secondWorldFacts = new List<Fact>(tableFacts)
        {
            F("s-6", "scene-beat", 1410, 18, ("code", "world.background-conversation")),
        };
        var secondWorldScene = Scene(secondWorldFacts, stepIndex: 19);
        Assert.True(secondWorldScene.PostEncounter!.OtherManAway);
        var secondWorldOutcome = Select(storylets, secondWorldFacts, stepIndex: 19, scene: secondWorldScene);
        Assert.Equal("wife.realizes", secondWorldOutcome.Result!.Storylet.Id);
        Assert.Contains("post-encounter:realization-reserved", CandidateFailure(secondWorldOutcome, "world.regular"));
        Assert.Contains("post-encounter:realization-reserved", CandidateFailure(secondWorldOutcome, "wife.composes"));
        Assert.Contains("post-encounter:other-man-away", CandidateFailure(secondWorldOutcome, "husband.covers"));
        Assert.False(CandidateEligible(secondWorldOutcome, "om.assumes"));
        Assert.False(CandidateEligible(secondWorldOutcome, "publicfacade.pretends"));
    }

    [Fact]
    public void InThePostEncounterWindow_TheSoloWifeWorldMovementIsExcluded_ButTheRegularLifeBeatServes()
    {
        // D-517: the wife's solo air/escape movement is not a post-encounter regular-life beat. The world window keeps
        // the ordinary regular-life beat instead; the same beat is not filtered outside the post-encounter phase.
        var wifeAir = DramaFixtures.MakeStorylet(
            "world.movement.wife-garden",
            initiatorRole: null,
            world: true,
            tags: ["content:world"],
            preconditions: "true",
            interest: "100",
            roles: [DramaFixtures.Role("wife")]);
        var regular = DramaFixtures.MakeStorylet(
            "world.regular",
            initiatorRole: null,
            world: true,
            tags: ["content:world"],
            preconditions: "true",
            interest: "10",
            roles: [DramaFixtures.Role("wife")]);
        var facts = new List<Fact>
        {
            F("s-1", "crossed", 900, 9, ("a", Wife), ("b", Other)),
            F("s-2", "hides-knows", 1100, 10, ("a", Husband), ("b", Wife)),
            F("s-3", "aftermath", 1200, 13, ("a", Wife), ("kind", "return")),
            F("s-4", "noticed", 1300, 14, ("a", Husband), ("b", Wife)),
        };
        var scene = Scene(facts, stepIndex: 15);
        var outcome = Select([wifeAir, regular], facts, stepIndex: 15, scene: scene);

        Assert.Equal("world.regular", outcome.Result!.Storylet.Id);
        Assert.Contains(
            EncounterPhasePolicy.PostCounterWifeAloneFailure,
            CandidateFailure(outcome, "world.movement.wife-garden"));

        // The rule is a post-encounter rule: before the return, the solo wife world beat still serves its ordinary
        // pre-scene world role.
        var pre = new EncounterState(EncounterPhase.None, ActAvailable: false, Intent([]));
        Assert.True(EncounterPhasePolicy.Serves(Candidate("world.movement.wife-garden"), pre));
    }

    [Fact]
    public void InThePostEncounterWindow_AWorldMovementAtTheOtherMansLocationIsExcluded()
    {
        // D-478/D-517: the other man is away through the world window; a world movement staged where he is must not
        // carry the wife to him. A non-movement regular-life beat at the same place is left to the world window.
        var otherPlace = DramaFixtures.MakeStorylet(
            "world.movement.other-place",
            initiatorRole: null,
            world: true,
            tags: ["content:world"],
            preconditions: "true",
            interest: "100",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("husband", order: 1)],
            location: "living-room");
        var regular = DramaFixtures.MakeStorylet(
            "world.regular",
            initiatorRole: null,
            world: true,
            tags: ["content:world"],
            preconditions: "true",
            interest: "10",
            roles: [DramaFixtures.Role("wife")]);
        var facts = new List<Fact>
        {
            F("s-1", "crossed", 900, 9, ("a", Wife), ("b", Other)),
            F("s-2", "hides-knows", 1100, 10, ("a", Husband), ("b", Wife)),
            F("s-3", "aftermath", 1200, 13, ("a", Wife), ("kind", "return")),
            F("s-4", "noticed", 1300, 14, ("a", Husband), ("b", Wife)),
        };
        var scene = Scene(facts, stepIndex: 15);
        var outcome = Select([otherPlace, regular], facts, stepIndex: 15, scene: scene);

        Assert.Equal("world.regular", outcome.Result!.Storylet.Id);
        Assert.Contains(
            EncounterPhasePolicy.PostCounterOtherManAwayFailure,
            CandidateFailure(outcome, "world.movement.other-place"));
    }

    [Fact]
    public void ThePostEncounterWindow_SelectsTheWifeHusbandProbe_WhenTheOtherManIsAway()
    {
        // D-517: the proper replacement is the wife going to her husband and reading him, not the solo air beat.
        var probe = Entry("world.movement.wife-husband-probe");
        var facts = new List<Fact>
        {
            F("p-1", "crossed", 900, 9, ("a", Wife), ("b", Other)),
            F("p-2", "hides-knows", 1100, 10, ("a", Husband), ("b", Wife)),
            F("p-3", "aftermath", 1200, 13, ("a", Wife), ("kind", "return")),
            F("p-4", "noticed", 1300, 14, ("a", Husband), ("b", Wife)),
        };
        // The other man is away from the wife/husband's room, as D-478 requires for the world window.
        var agents = Agents(wifeArousal: 58.77m)
            .Select(agent => string.Equals(agent.Role, DramaRoles.Other, StringComparison.Ordinal)
                ? agent with { LocationId = "garden" }
                : agent)
            .ToList();
        var scene = SceneSelectionContext.For(facts, agents, stepIndex: 15)
            ?? throw new InvalidOperationException("the fixture has no wife/other pair");
        var outcome = Select([probe], facts, stepIndex: 15, scene: scene, agents: agents);

        Assert.Equal("world.movement.wife-husband-probe", outcome.Result!.Storylet.Id);
        Assert.True(CandidateEligible(outcome, "world.movement.wife-husband-probe"));

        // The post-encounter allow-list itself refuses the solo wife movement and admits the couple probe.
        Assert.False(EncounterPhasePolicy.ServesInPostEncounter(Entry("world.movement.wife-garden")));
        Assert.True(EncounterPhasePolicy.ServesInPostEncounter(probe));
    }

    [Fact]
    public void TheAgentDirector_BlocksAgentBeatsThatBindTheOtherMan_WhileHeIsAway()
    {
        var wifeComposes = DramaFixtures.MakeStorylet(
            "wife.composes",
            initiatorRole: "wife",
            tags: ["content:return-settle", "agenda:conceal"],
            preconditions: "true",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("husband", order: 1)]);
        var husbandCovers = DramaFixtures.MakeStorylet(
            "husband.covers",
            initiatorRole: "husband",
            intentionPredicate: "agent(husband).need.attention > 0",
            intentionStrength: "agent(husband).need.attention",
            tags: ["agenda:conceal"],
            preconditions: "true",
            roles: [DramaFixtures.Role("husband"), DramaFixtures.Role("wife", order: 1), DramaFixtures.Role("other", order: 2)]);
        var agents = Agents(wifeArousal: 58.77m);
        var candidates = new[]
        {
            CandidateFor("wife.composes", salience: 100m),
            CandidateFor("husband.covers", salience: 100m),
        };
        var input = new AgentTurnInput(
            [wifeComposes, husbandCovers],
            candidates,
            agents,
            PlaceUndressLimit: "full",
            CoLocatedAgentIds: [Wife, Other, Husband],
            Intent: EncounterIntentBuilder.PostEncounter(),
            Phase: EncounterPhase.PostEncounter,
            OtherManAway: true);

        var blocked = AgentDirector.Decide(input);
        Assert.Contains(
            blocked.Blocked ?? [],
            item => item.StoryletId == "husband.covers"
                && item.Condition == EncounterPhasePolicy.PostCounterOtherManAwayFailure);
        Assert.DoesNotContain(blocked.Proposals, proposal => proposal.Candidate.Entry.Id == "husband.covers");

        // The absence is temporary: when the flag is off the agent phase no longer blocks the beat.
        var free = AgentDirector.Decide(input with { OtherManAway = false });
        Assert.DoesNotContain(
            free.Blocked ?? [],
            item => item.StoryletId == "husband.covers"
                && item.Condition == EncounterPhasePolicy.PostCounterOtherManAwayFailure);
    }

    [Fact]
    public void InThePostEncounterWindow_ALiveConcealThread_NoLongerCapsTheWorldBeat()
    {
        var world = DramaFixtures.MakeStorylet(
            "world.regular",
            initiatorRole: null,
            world: true,
            tags: ["content:ambient"],
            preconditions: "true",
            interest: "10",
            roles: [DramaFixtures.Role("wife")]);
        var facts = new List<Fact>
        {
            F("w-1", "crossed", 900, 9, ("a", Wife), ("b", Other)),
            F("w-2", "hides-knows", 1100, 10, ("a", Husband), ("b", Wife)),
            F("w-3", "aftermath", 1200, 13, ("a", Wife), ("kind", "return")),
        };
        var scene = Scene(facts, stepIndex: 14);
        Assert.Equal(EncounterPhase.PostEncounter, scene.Phase);
        var threads = new SceneThreadState(
            new LiveSceneThread(SceneThread.Conceal, 1, Wife, Other, Husband, 1, SceneThread.MinBeats),
            null);

        var outcome = Select([world], facts, stepIndex: 14, scene: scene, threads: threads);
        Assert.NotNull(outcome.Result);
        var row = outcome.Result!.Thread!.Candidates.Single(candidate => candidate.StoryletId == "world.regular");
        Assert.Equal("world", row.Decision);
        Assert.Equal(SceneThread.PostEncounterWorldCap, row.InterestMultiplier);
        var candidate = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "world.regular");
        Assert.Equal(10m * SceneThread.PostEncounterWorldCap, candidate.Interest);
    }

    private static bool CandidateEligible(SelectionOutcome outcome, string id)
        => outcome.Report.Candidates.Single(candidate => candidate.StoryletId == id).Eligible;

    private static string CandidateFailure(SelectionOutcome outcome, string id)
        => outcome.Report.Candidates.Single(candidate => candidate.StoryletId == id).Failed
            .Aggregate(string.Empty, (all, failure) => all + "|" + failure);

    private static Fact F(string id, string type, int clock, int step, params (string Key, object Value)[] args)
        => new(
            id,
            type,
            new SortedDictionary<string, object>(
                args.ToDictionary(arg => arg.Key, arg => arg.Value, StringComparer.Ordinal),
                StringComparer.Ordinal),
            "Engine",
            "Public",
            true,
            clock,
            step,
            false,
            null,
            null);

    private static IReadOnlyList<AgentRuntime> Agents(decimal wifeArousal)
    {
        var agents = DramaFixtures.DefaultAgents().ToList();
        for (var i = 0; i < agents.Count; i++)
        {
            var agent = agents[i];
            if (string.Equals(agent.Role, DramaRoles.Wife, StringComparison.Ordinal))
            {
                var dims = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal)
                {
                    ["affect.arousal"] = wifeArousal,
                    ["affect.thrill"] = 59m,
                    ["affect.confidence"] = 48m,
                    ["affect.guilt"] = 14.92m,
                    ["affect.tension"] = 74.47m,
                    ["disposition.standards"] = 24.06m,
                    ["disposition.exhibitionism"] = 82.84m,
                    ["disposition.boundaryFirmness"] = 5.71m,
                    ["need.sexual"] = 50m,
                    ["need.attention"] = 53.53m,
                    ["need.validation"] = 50m,
                    ["betrayalGravity"] = 40m,
                };
                agents[i] = agent with { Dims = dims };
            }
            else if (string.Equals(agent.Role, DramaRoles.Husband, StringComparison.Ordinal))
            {
                var dims = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal)
                {
                    ["disposition.compersion"] = 66.15m,
                    ["disposition.humiliation"] = 0m,
                    ["disposition.attentiveness"] = 49.31m,
                    ["disposition.perceptiveness"] = 50m,
                };
                agents[i] = agent with { Dims = dims };
            }
        }

        return agents;
    }

    private static SceneSelectionContext Scene(IReadOnlyList<Fact> facts, int stepIndex)
        => SceneSelectionContext.For(facts, Agents(wifeArousal: 58.77m), stepIndex)
            ?? throw new InvalidOperationException("the fixture has no wife/other pair");

    private static SelectionOutcome Select(
        IReadOnlyList<StoryletEntry> storylets,
        IReadOnlyList<Fact> facts,
        int stepIndex,
        SceneSelectionContext? scene = null,
        SceneThreadState? threads = null,
        IReadOnlyList<AgentRuntime>? agents = null)
    {
        agents ??= Agents(wifeArousal: 58.77m);
        var state = DramaFixtures.State(agents: agents, facts: facts, stepIndex: stepIndex);
        var view = DramaFixtures.View(state);
        var intentions = IntentionCalculator.Compute(agents, storylets, view);

        return StoryletSelector.TrySelect(new SelectionRequest(
            storylets,
            agents,
            intentions,
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            [],
            [],
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            null,
            stepIndex,
            42UL,
            0,
            0,
            DramaFixtures.Locations(),
            Scene: scene,
            Threads: threads));
    }

    private static EncounterIntent Intent(IReadOnlyList<string> conditions) =>
        new("encounter", "other", "finish", "concealed", 0.7m, conditions);

    private static EligibilityCandidate CandidateFor(string id, decimal salience)
        => new(
            id,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = Wife,
                ["other"] = Other,
                ["husband"] = Husband,
            },
            Eligible: true,
            Failed: [],
            IntentionStrength: 50m,
            Interest: 50m,
            EnvelopeFit: 1m,
            TendencyBias: 1m,
            Salience: salience,
            FailedClauses: []);

    private static AgentCandidate Candidate(string id)
    {
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["wife"] = Wife,
            ["other"] = Other,
            ["husband"] = Husband,
        };

        return new AgentCandidate(Entry(id), bindings, Interest: 50m, IntentionStrength: 50m, Salience: 100m);
    }

    private static StoryletEntry Entry(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        var storylet = Assert.IsType<Storylet>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
        return new StoryletEntry(entry.EntryId, 1, storylet);
    }
}
