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
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// COHESION STAGE 1 + 2 (2026-11-22): the scene thread — one kind per scene at a time, committed as
/// <c>thread-start</c>/<c>thread-continue</c>/<c>thread-resolve</c> facts, read back from the fact list, and priced in
/// selection. These tests pin the mapping table, the minimum life, the reader (cap, resolve, scene close), the change
/// planner, the two selection numbers (3x continue, 2x resolve, 0.35x world, the mismatch exclusion), and the escalation
/// reservation's ceiling bound.
/// </summary>
public sealed class SceneThreadTests
{
    [Theory]
    [InlineData("humiliate.compare", SceneThread.Humiliation)]
    [InlineData("facilitate.give-the-room", SceneThread.Facilitate)]
    [InlineData("ladder.1a", SceneThread.Escalation)]
    [InlineData("ladder.5a", SceneThread.Escalation)]
    [InlineData("finish.him", SceneThread.Escalation)]
    [InlineData("wife.keep-distance", SceneThread.Escalation)]
    [InlineData("wife.keep-distance.witnessed", SceneThread.Escalation)]
    [InlineData("om.pursue", SceneThread.Escalation)]
    [InlineData("om.opportunity", SceneThread.Escalation)]
    [InlineData("om.claim", SceneThread.Escalation)]
    [InlineData("om.more-time", SceneThread.Escalation)]
    [InlineData("frame.cover.take", SceneThread.Conceal)]
    [InlineData("frame.near.miss", SceneThread.Conceal)]
    [InlineData("cover.pair.take", SceneThread.Escalation)]
    [InlineData("cover.pair.slip", SceneThread.Conceal)]
    [InlineData("conceal.watcher.take", SceneThread.Watch)]
    [InlineData("husband.confront", SceneThread.Conflict)]
    [InlineData("husband.watchful", SceneThread.Watch)]
    [InlineData("wife.couple-time", SceneThread.Social)]
    [InlineData("wife.socialize", SceneThread.Social)]
    [InlineData("display.bend", SceneThread.Exposure)]
    // D-186's idle beats (pack 1.9.42): the kinds that make them usable in the blocked situations.
    [InlineData("husband.look-for-wife", SceneThread.Watch)]
    [InlineData("husband.hears-something", SceneThread.Watch)]
    [InlineData("husband.settle-in", SceneThread.Social)]
    [InlineData("om.read-the-room", SceneThread.Escalation)]
    [InlineData("om.follow-her", SceneThread.Escalation)]
    public void MappingTable_DerivesTheKindFromTagsAndTheFrameIdPrefixes(string entryId, string expected)
        => Assert.Equal(expected, SceneThread.KindOf(LoadStorylet(entryId)));

    [Theory]
    [InlineData("world.arrival")]
    [InlineData("ambient.music")]
    [InlineData("closing.arc.affair.unnamed")]
    [InlineData("bg.games")]
    [InlineData("om.back-off")]
    [InlineData("ambient.time-pass")]
    [InlineData("world.activity-moves")]
    [InlineData("frame.camera.plant")]
    [InlineData("frame.camera.found")]
    public void UnthreadedBeats_HaveNoKind(string entryId)
        => Assert.Null(SceneThread.KindOf(LoadStorylet(entryId)));

    /// <summary>
    /// D-188 (2026-12-04, operator): an exposure thread is the one kind the rest of the room can END. The other man's
    /// pursuit (Escalation — `om.pursue`/`om.opportunity`/`om.claim` already map there), his confrontation and the
    /// husband seeing it may interrupt her display; an ordinary social beat still cannot.
    /// </summary>
    [Fact]
    public void AnExposureThread_CanBeInterruptedByAPursuit_AConfrontation_OrAWatch()
    {
        Assert.True(SceneThread.CanInterrupt(SceneThread.Escalation, SceneThread.Exposure));
        Assert.True(SceneThread.CanInterrupt(SceneThread.Conflict, SceneThread.Exposure));
        Assert.True(SceneThread.CanInterrupt(SceneThread.Watch, SceneThread.Exposure));
        Assert.False(SceneThread.CanInterrupt(SceneThread.Social, SceneThread.Exposure));
        Assert.False(SceneThread.CanInterrupt(SceneThread.Exposure, SceneThread.Social));
    }

    [Fact]
    public void AWorldBeat_IsCappedButNeverExcluded()
    {
        var world = LoadStorylet("world.arrival");
        Assert.True(SceneThread.IsWorldBeat(world.Payload));

        var ordinary = LoadStorylet("om.pursue");
        Assert.False(SceneThread.IsWorldBeat(ordinary.Payload));
    }

    /// <summary>
    /// 2026-12-08 (operator, session deabdb94): a scene-frame beat (a phone, the noise, the last guest) is world texture,
    /// not the husband's watch. It must not start/continue a thread and must never exclude the ladder.
    /// </summary>
    [Fact]
    public void ASceneFrameBeat_IsWorldTexture_NotTheWatchThread()
    {
        var phone = Synthetic(
            "frame.window.shrinks.phone",
            ["content:frame", "agenda:frame"],
            ["wife", "other"],
            world: true);

        Assert.Null(SceneThread.KindOf(phone));
        Assert.True(SceneThread.IsWorldBeat(phone.Payload));
        Assert.Null(SceneThread.PlanChange(SceneThreadState.None, SceneThread.KindOf(phone)));
    }

    /// <summary>
    /// 2026-12-08 (operator): the husband watching secretly is a concurrent lane, not the scene's subject. A live watch
    /// thread must never exclude an eligible ladder act; the watch keeps its own beats and the encounter continues.
    /// </summary>
    [Fact]
    public void ALiveWatchThread_DoesNotExcludeTheLadder()
    {
        var ladder = Synthetic(
            "ladder.1b",
            ["ladder", "agenda:intimacy"],
            ["wife", "other"],
            interest: "10",
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '1b', scene: world.scene.number}, channel: 'Private')"]);
        // The actual watcher family, not a generic watch beat: session 1d0db7c5's `conceal.watcher.take` carried the
        // concealment tags and was mapped to Conceal, so its live thread excluded the ladder. The id rule makes it the
        // husband's watch lane; the D-241 exemption then lets the ladder survive.
        var watch = Synthetic(
            "conceal.watcher.take.reluctant",
            ["content:concealment", "agenda:conceal"],
            ["wife", "other"],
            interest: "100");
        var scene = new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
        {
            BeatsInScene = 2,
        };

        var outcome = Select(
            [ladder, watch],
            scene,
            stateForThread: StateFor(SceneThread.Watch, beat: 2));

        var rung = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "ladder.1b");
        Assert.True(rung.Eligible, string.Join(",", rung.Failed));
        Assert.DoesNotContain(SceneThread.MismatchFailurePrefix + SceneThread.Watch, rung.Failed);
        Assert.True(rung.Salience > 0m, "the ladder must stay drawable while the watch is live");
    }

    [Fact]
    public void ALiveWatchThread_DoesNotExcludeTheCameraLane()
    {
        var camera = Synthetic(
            "frame.camera.plant",
            ["content:frame", "agenda:watchful", "content:camera"],
            ["wife", "other"],
            interest: "100");
        var scene = new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
        {
            BeatsInScene = 2,
        };

        var outcome = Select([camera], scene, stateForThread: StateFor(SceneThread.Watch, beat: 2));

        var row = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "frame.camera.plant");
        Assert.True(row.Eligible, string.Join(",", row.Failed));
        Assert.DoesNotContain(SceneThread.MismatchFailurePrefix + SceneThread.Watch, row.Failed);
        Assert.Equal(100m, row.Interest);
    }

    [Fact]
    public void LadderCrossing_KeepsTheEscalationThread_WhicheverWayTheCrossingGoes()
    {
        var ladder = LoadStorylet("ladder.1c");
        var check = Assert.Single(ladder.Payload.Checks);
        Assert.Equal(OutcomeClass.Crossing, check.Class);
        var landed = new ResolvedCheck("crossing", check.Class, "becky", new PropensityTerms(0.5m, 1m, 0.5m), 0.1m, check.Outcomes[0].Id);
        var refused = landed with { OutcomeId = check.Outcomes[1].Id };

        // STAGE 2: the landed/refused refinement is gone. A rung is escalation either way, so a landing can never resolve
        // the escalation thread and start an "intimacy" one (the measured churn).
        Assert.Equal(SceneThread.Escalation, SceneThread.KindOf(ladder.Payload, ladder.Id, [landed]));
        Assert.Equal(SceneThread.Escalation, SceneThread.KindOf(ladder.Payload, ladder.Id, [refused]));
        Assert.Equal(SceneThread.Escalation, SceneThread.KindOf(ladder.Payload, ladder.Id, []));

        // The finish is the same thread: it is the END of the escalation, not a different one.
        var finish = LoadStorylet("finish.him");
        Assert.Equal(SceneThread.Escalation, SceneThread.KindOf(finish.Payload, finish.Id, []));
    }

    [Fact]
    public void Relations_DeclareEscalationResolvesSocial_AndConflictResolvesConceal()
    {
        Assert.True(SceneThread.CanInterrupt(SceneThread.Escalation, SceneThread.Social));
        Assert.True(SceneThread.CanInterrupt(SceneThread.Conflict, SceneThread.Conceal));
        Assert.True(SceneThread.CanInterrupt(SceneThread.Humiliation, SceneThread.Humiliation));
        Assert.True(SceneThread.CanInterrupt(SceneThread.Escalation, SceneThread.Escalation));

        // Nothing resolves the escalation thread: the spine ends by its own cap or its scene closing.
        Assert.False(SceneThread.CanInterrupt(SceneThread.Humiliation, SceneThread.Escalation));
        Assert.False(SceneThread.CanInterrupt(SceneThread.Exposure, SceneThread.Escalation));

        // A neighbour kind is not an interruption: this is the table the exclusion reads.
        Assert.False(SceneThread.CanInterrupt(SceneThread.Escalation, SceneThread.Humiliation));
        Assert.False(SceneThread.CanInterrupt(SceneThread.Watch, SceneThread.Humiliation));
        Assert.False(SceneThread.CanInterrupt(SceneThread.Social, SceneThread.Escalation));
    }

    [Fact]
    public void Read_StartContinueResolveAndTheFourBeatCap()
    {
        var start = ThreadFact("t1", SceneThread.StartFactType, "humiliation", step: 2, scene: 1);
        var next = ThreadFact("t2", SceneThread.ContinueFactType, "humiliation", step: 3, scene: 1);

        var live = SceneThread.Read([start, next], 4);
        Assert.NotNull(live.Live);
        Assert.Equal(SceneThread.Humiliation, live.Live!.Kind);
        Assert.Equal(2, live.Live.StartedAtStep);
        Assert.Equal(2, live.Live.BeatsInThread);

        // Four committed beats is the cap: at step 6 the thread started at step 2 has spent beats 2,3,4,5.
        var capped = SceneThread.Read([start, next], 6);
        Assert.Null(capped.Live);
        Assert.Equal(SceneThreadState.CapReason, capped.EndReason);

        var stillLive = SceneThread.Read([start, next], 5);
        Assert.NotNull(stillLive.Live);
    }

    [Fact]
    public void MinimumLife_TwoBeats_BeforeABeatMayResolveTheThread()
    {
        // A thread that started on the beat being planned's immediate predecessor has served ONE beat: too young.
        var young = SceneThread.Read([ThreadFact("t1", SceneThread.StartFactType, "social", step: 4, scene: 1)], 5);
        Assert.NotNull(young.Live);
        Assert.Equal(1, young.Live!.BeatsInThread);
        Assert.False(SceneThread.CanResolve(young));

        // A beat of a DIFFERENT kind may not end it yet: the change starts the new kind and writes no resolve.
        var early = SceneThread.PlanChange(young, SceneThread.Escalation);
        Assert.NotNull(early);
        Assert.Equal(SceneThread.Escalation, early!.StartKind);
        Assert.Null(early.ResolveKind);
        var earlyEffects = SceneThread.Effects(young, Synthetic("ladder.1b", ["ladder"], ["wife", "other"]), Bindings(), []);
        Assert.Single(earlyEffects);
        Assert.Contains("fact('thread-start'", earlyEffects[0], StringComparison.Ordinal);
        Assert.DoesNotContain("thread-resolve", earlyEffects[0], StringComparison.Ordinal);

        // One committed beat later the thread has served its minimum: the same beat now genuinely ends it.
        var mature = SceneThread.Read(
            [ThreadFact("t1", SceneThread.StartFactType, "social", step: 4, scene: 1), ThreadFact("t2", SceneThread.ContinueFactType, "social", step: 5, scene: 1)],
            6);
        Assert.NotNull(mature.Live);
        Assert.Equal(2, mature.Live!.BeatsInThread);
        Assert.True(SceneThread.CanResolve(mature));

        var interrupting = SceneThread.PlanChange(mature, SceneThread.Escalation);
        Assert.NotNull(interrupting);
        Assert.Equal(SceneThread.Social, interrupting!.ResolveKind);

        // And a beat of the SAME kind never resolves, however mature the thread is.
        Assert.Null(SceneThread.PlanChange(mature, SceneThread.Social));
    }

    [Fact]
    public void AThread_SpansAtLeastThreeBeats_AcrossALadderProgression()
    {
        // FIX 1's proof. The measured stage-1 journal alternated pressure/intimacy on every landed rung, so a thread
        // never spanned three beats. Driven here beat by beat through the real planner: one start, then continues, with
        // ONE start fact and no resolve — and the rung that LANDS on beat 3 is still the same thread.
        var bindings = Bindings();
        var ladderOneA = LoadStorylet("ladder.1a");
        var ladderOneC = LoadStorylet("ladder.1c");
        var ladderTwoA = LoadStorylet("ladder.2a");
        var crossing = Assert.Single(ladderOneC.Payload.Checks);
        var landed = new ResolvedCheck(
            "crossing", crossing.Class, "becky", new PropensityTerms(0.5m, 1m, 0.5m), 0.1m, crossing.Outcomes[0].Id);

        var facts = new List<Fact>();
        var step = 3;

        // Beat 1: the rung starts the escalation thread.
        var state = SceneThread.Read(facts, step);
        Assert.Null(state.Live);
        var first = SceneThread.Effects(state, ladderOneA, bindings, []);
        Assert.Contains("fact('thread-start'", Assert.Single(first), StringComparison.Ordinal);
        facts.Add(ThreadFact("t1", SceneThread.StartFactType, SceneThread.Escalation, step, 1));
        step++;

        // Beat 2: the next rung continues it.
        state = SceneThread.Read(facts, step);
        Assert.NotNull(state.Live);
        var second = SceneThread.Effects(state, ladderOneC, bindings, [landed]);
        Assert.Contains("fact('thread-continue'", Assert.Single(second), StringComparison.Ordinal);
        facts.Add(ThreadFact("t2", SceneThread.ContinueFactType, SceneThread.Escalation, step, 1));
        step++;

        // Beat 3: the next rung continues it too — this is the beat stage 1 resolved and restarted.
        state = SceneThread.Read(facts, step);
        Assert.NotNull(state.Live);
        Assert.Equal(SceneThread.Escalation, state.Live!.Kind);
        var third = SceneThread.Effects(state, ladderTwoA, bindings, []);
        Assert.Contains("fact('thread-continue'", Assert.Single(third), StringComparison.Ordinal);
        facts.Add(ThreadFact("t3", SceneThread.ContinueFactType, SceneThread.Escalation, step, 1));
        step++;

        // The journal: exactly one start, two continues, zero resolves, and the thread is still the same one.
        Assert.Single(facts.Where(fact => fact.FactTypeId == SceneThread.StartFactType));
        Assert.Equal(2, facts.Count(fact => fact.FactTypeId == SceneThread.ContinueFactType));
        Assert.Empty(facts.Where(fact => fact.FactTypeId == SceneThread.ResolveFactType));

        var final = SceneThread.Read(facts, step);
        Assert.NotNull(final.Live);
        Assert.Equal(SceneThread.Escalation, final.Live!.Kind);
        Assert.Equal(3, final.Live.BeatsInThread);
    }

    [Fact]
    public void Read_ABeatResolveEndsTheThread_AndASceneCloseEndsItToo()
    {
        var start = ThreadFact("t1", SceneThread.StartFactType, "pressure", step: 2, scene: 1);
        var resolve = ThreadFact("t2", SceneThread.ResolveFactType, "pressure", step: 3, scene: 1, reason: "beat");

        var resolved = SceneThread.Read([start, resolve], 4);
        Assert.Null(resolved.Live);
        Assert.Equal(SceneThreadState.BeatReason, resolved.EndReason);

        var close = Fact(
            "c1",
            "scene-close",
            4,
            [("a", (object)"becky"), ("b", (object)"dean"), ("scene", (object)1m), ("reason", (object)"separation")]);
        var closed = SceneThread.Read([start, close], 5);
        Assert.Null(closed.Live);
        Assert.Equal(SceneThreadState.SceneReason, closed.EndReason);
    }

    [Fact]
    public void Read_AWatcherReturned_EndsTheWatch_ButNotAnotherThread()
    {
        var start = ThreadFact("w1", SceneThread.StartFactType, SceneThread.Watch, step: 7, scene: 1);
        var cont = ThreadFact("w2", SceneThread.ContinueFactType, SceneThread.Watch, step: 12, scene: 1);
        var returned = Fact("r1", SceneThread.WatcherReturnedFactType, 13, [("a", (object)"ken")]);

        var watch = SceneThread.Read([start, cont, returned], 15);
        Assert.Null(watch.Live);
        Assert.Equal(SceneThreadState.BeatReason, watch.EndReason);

        // The watcher's return is the end of the watch, not of an unrelated thread that was live at the same time.
        var socialStart = ThreadFact("s1", SceneThread.StartFactType, SceneThread.Social, step: 12, scene: 1);
        var social = SceneThread.Read([socialStart, returned], 15);
        Assert.NotNull(social.Live);
        Assert.Equal(SceneThread.Social, social.Live!.Kind);
    }

    [Fact]
    public void Read_AWatchStartedInTheWatcherReturnStep_DoesNotReopenTheWatch()
    {
        // D-477 (session c3bc9d81 steps 13/15): the return beat writes watcher-returned and starts a fresh watch thread
        // in the same step (its agenda:watchful tag). The watch is over; the start must not leave the D-466 compose
        // blocked on thread:watch.
        var returned = Fact("r1", SceneThread.WatcherReturnedFactType, 13, [("a", (object)"ken")]);
        var restart = ThreadFact("w1", SceneThread.StartFactType, SceneThread.Watch, step: 13, scene: 0);

        var read = SceneThread.Read([returned, restart], 15);

        Assert.Null(read.Live);
    }

    [Fact]
    public void PlanChange_ContinuesTheSameKind_ResolvesADifferentOne_AndStartsFromNothing()
    {
        var live = StateFor("humiliation", beat: 2);

        Assert.Null(SceneThread.PlanChange(live, SceneThread.Humiliation));
        Assert.True(SceneThread.Continues(live, SceneThread.Humiliation));

        var interrupting = SceneThread.PlanChange(live, SceneThread.Escalation);
        Assert.NotNull(interrupting);
        Assert.Equal(SceneThread.Escalation, interrupting!.StartKind);
        Assert.Equal(SceneThread.Humiliation, interrupting.ResolveKind);

        var fresh = SceneThread.PlanChange(SceneThreadState.None, SceneThread.Watch);
        Assert.NotNull(fresh);
        Assert.Equal(SceneThread.Watch, fresh!.StartKind);
        Assert.Null(fresh.ResolveKind);

        // A kindless world beat changes nothing.
        Assert.Null(SceneThread.PlanChange(live, null));
    }

    [Fact]
    public void Effects_WriteTheJournaledFacts_WithTheBoundParticipants()
    {
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["wife"] = "becky",
            ["other"] = "dean",
            ["husband"] = "ken",
        };
        var humiliate = Synthetic("humiliate.x", ["content:humiliate"], ["wife", "husband", "other"]);

        var startEffects = SceneThread.Effects(SceneThreadState.None, humiliate, bindings, []);
        var startFact = Assert.Single(startEffects);
        Assert.Contains("fact('thread-start'", startFact, StringComparison.Ordinal);
        Assert.Contains("kind: 'humiliation'", startFact, StringComparison.Ordinal);
        Assert.Contains("a: 'becky', b: 'dean', c: 'ken'", startFact, StringComparison.Ordinal);

        var live = new SceneThreadState(new LiveSceneThread(SceneThread.Humiliation, 1, "becky", "dean", "ken", 2, 1), null);
        var continueEffects = SceneThread.Effects(live, humiliate, bindings, []);
        var continueFact = Assert.Single(continueEffects);
        Assert.Contains("fact('thread-continue'", continueFact, StringComparison.Ordinal);

        // A ladder rung interrupting a MATURE social thread resolves it and starts the escalation thread.
        var ladder = Synthetic(
            "ladder.1c",
            ["ladder", "agenda:intimacy"],
            ["wife", "other"],
            checks:
            [
                new StoryletCheck("crossing", OutcomeClass.Crossing, "wife", "0.5",
                    [new StoryletOutcome("cross", [], new OutcomeContract([], []), false),
                     new StoryletOutcome("resist", [], new OutcomeContract([], []), false)]),
            ]);
        var landed = new ResolvedCheck("crossing", OutcomeClass.Crossing, "becky", new PropensityTerms(0.5m, 1m, 0.5m), 0.1m, "cross");
        var social = new SceneThreadState(new LiveSceneThread(SceneThread.Social, 1, "becky", "dean", null, 2, SceneThread.MinBeats), null);
        var switchEffects = SceneThread.Effects(social, ladder, bindings, [landed]);
        Assert.Equal(2, switchEffects.Count);
        Assert.Contains("fact('thread-resolve'", switchEffects[0], StringComparison.Ordinal);
        Assert.Contains("kind: 'social'", switchEffects[0], StringComparison.Ordinal);
        Assert.Contains("fact('thread-start'", switchEffects[1], StringComparison.Ordinal);
        Assert.Contains("kind: 'escalation'", switchEffects[1], StringComparison.Ordinal);

        // A landed rung is the SAME kind as the rung before it: it continues, it never resolves and restarts.
        var escalation = new SceneThreadState(new LiveSceneThread(SceneThread.Escalation, 1, "becky", "dean", null, 2, 2), null);
        var continued = SceneThread.Effects(escalation, ladder, bindings, [landed]);
        Assert.Contains("fact('thread-continue'", Assert.Single(continued), StringComparison.Ordinal);
    }

    [Fact]
    public void Selector_ThreadBias_RewardsTheOwnKind_CapsTheWorld_AndExcludesTheNeighbour()
    {
        // D-275's consent-frame gate keys on the `humiliate.` id family. This test measures thread pricing, so use an id
        // outside that family deliberately; the consent gate owns its own tests.
        var humiliation = Synthetic("humiliation.x", ["content:humiliate", "agenda:watchful"], ["wife", "husband", "other"]);
        var pressure = Synthetic("wife.keep-distance", ["agenda:keep-distance"], ["wife", "other"]);
        var ladder = Synthetic("ladder.9z", ["ladder", "agenda:intimacy"], ["wife", "other"]);
        // The world row RENDERS (2026-11-27, D-036): a storylet that stages nobody is no longer a candidate while a beat
        // that stages someone is available, and this test is about the thread cap on the world row, not about rendering.
        var world = DramaFixtures.MakeStorylet(
            "world.x",
            initiatorRole: null,
            world: true,
            tags: ["content:ambient"],
            roles: [DramaFixtures.Role("wife", renders: true)]);

        var outcome = Select([humiliation, pressure, ladder, world], stateForThread: StateFor("humiliation", beat: 2));

        var own = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "humiliation.x");
        Assert.True(own.Eligible, string.Join(",", own.Failed));
        Assert.Equal(10m * SceneThread.ContinueInterestMultiplier, own.Interest);
        Assert.Equal(500m * SceneThread.ContinueInterestMultiplier, own.Salience);

        var neighbour = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "wife.keep-distance");
        Assert.False(neighbour.Eligible);
        Assert.Contains(SceneThread.MismatchFailurePrefix + SceneThread.Humiliation, neighbour.Failed);

        var worldRow = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "world.x");
        Assert.True(worldRow.Eligible);
        Assert.Equal(10m * SceneThread.WorldInterestCap, worldRow.Interest);

        // STAGE 2 → 2026-11-29 (session 368f2886): the escalation family is NO LONGER a neighbour. Stage 2 made it one,
        // on the reasoning that "the reservation still guarantees the ladder its share" — but the reservation only runs
        // inside an OPEN scene, and no scene can open without a first act. The measured night was the proof: 40 beats, all
        // 29 acts evaluated every beat, the ladder excluded by `thread:exposure` on the beats where it fit, and ZERO acts
        // drawn, so no scene, so no finish. A narrative thread may decide what the scene is about; it may not make the
        // physical escalation unplayable. Pinned by `EscalationIsNeverExcludedTests`.
        var ladderRow = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "ladder.9z");
        Assert.True(ladderRow.Eligible, string.Join(",", ladderRow.Failed));
        Assert.DoesNotContain(SceneThread.MismatchFailurePrefix + SceneThread.Humiliation, ladderRow.Failed);
    }

    [Fact]
    public void Selector_ThreadBias_GivesAResolvingBeatDoubleInterest()
    {
        // conflict RESOLVES conceal: a confrontation can win the beat that ends the hiding.
        var confront = Synthetic("husband.confront", ["agenda:confront"], ["wife", "husband"]);
        var outcome = Select([confront], stateForThread: StateFor(SceneThread.Conceal, beat: 2));

        var row = outcome.Report.Candidates.Single();
        Assert.True(row.Eligible, string.Join(",", row.Failed));
        Assert.Equal(10m * SceneThread.ResolveInterestMultiplier, row.Interest);
    }

    [Fact]
    public void AFinishResolveBeat_SurvivesALiveEscalationThread_AndIsReserved()
    {
        // Session abb4649d step 43: the pounding finish started an escalation thread, every resolve beat was excluded
        // with `thread:escalation`, and a live theme beat took the beat. The aftermath is the scene's own end, so the
        // finish-resolve reservation now runs before the thread/theme passes and excludes the theme.
        var resolve = Synthetic(
            "finishresolve.body.clean",
            ["finish-resolve", "content:finish-resolve", "agenda:aftermath"],
            ["wife", "other"],
            interest: "92");
        var theme = Synthetic(
            "reawaken.attention-lands",
            ["theme:wife-reawakening", "agenda:attention-seeking"],
            ["wife", "other"],
            interest: "29");
        var scene = new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
        {
            FinishUnresolved = true,
            FinishPlace = "Creampie",
        };
        var themes = ThemeState.None with
        {
            Live = [new LiveTheme("wife-reawakening", ThemeSlot.Dominant, "scene-transforming", 1, "ignited", 1)],
        };

        var outcome = Select(
            [resolve, theme],
            scene,
            stateForThread: StateFor(SceneThread.Escalation, beat: 2),
            themes: themes);

        var row = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "finishresolve.body.clean");
        Assert.True(row.Eligible, string.Join(",", row.Failed));
        Assert.Equal("finishresolve.body.clean", outcome.Result!.Storylet.Id);
        var themeRow = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "reawaken.attention-lands");
        Assert.False(themeRow.Eligible, string.Join(",", themeRow.Failed));
    }

    [Fact]
    public void Selector_NoThreadState_IsThePreThreadSelector()
    {
        // As above: the thread test uses the content tag, not the consent-gated id prefix.
        var humiliation = Synthetic("humiliation.x", ["content:humiliate", "agenda:watchful"], ["wife", "husband", "other"]);
        var pressure = Synthetic("wife.keep-distance", ["agenda:keep-distance"], ["wife", "other"]);

        var outcome = Select([humiliation, pressure]);

        Assert.All(outcome.Report.Candidates, candidate => Assert.True(candidate.Eligible, string.Join(",", candidate.Failed)));
        Assert.All(outcome.Report.Candidates, candidate => Assert.Equal(10m, candidate.Interest));
    }

    [Fact]
    public void EveryThirdBeat_KeepsTheWholeLegalActMenu()
    {
        var ladder = Synthetic("ladder.1b", ["ladder", "agenda:intimacy"], ["wife", "other"], interest: "10");
        var watch = Synthetic("frame.camera.plant", ["content:frame", "agenda:watchful"], ["wife", "other"], interest: "100");

        var third = Select(
            [ladder, watch],
            new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false) { BeatsInScene = 3 });

        var rung = third.Report.Candidates.Single(candidate => candidate.StoryletId == "ladder.1b");
        Assert.True(rung.Eligible, string.Join(",", rung.Failed));
        var interruption = third.Report.Candidates.Single(candidate => candidate.StoryletId == "frame.camera.plant");
        Assert.True(interruption.Eligible, string.Join(",", interruption.Failed));
        Assert.DoesNotContain(StoryletSelector.EscalationReservedFailure, interruption.Failed);
        Assert.Equal(100m, interruption.Interest);
    }

    [Fact]
    public void EveryThirdBeat_KeepsTheWholeLegalMenu_AtAndBelowTheBandCeiling()
    {
        // D-518: the old every-third-beat escalation reservation forced a single rung and excluded every other candidate.
        // Both below and at the band ceiling the whole legal menu now stays in the draw.
        var ladder = Synthetic("ladder.5b", ["ladder", "agenda:intimacy"], ["wife", "other"], interest: "10");
        var watch = Synthetic("frame.camera.plant", ["content:frame", "agenda:watchful"], ["wife", "other"], interest: "100");

        var deep = Select(
            [ladder, watch],
            new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
            {
                BeatsInScene = 6,
                LadderDepth = 5,
            });

        var rung = deep.Report.Candidates.Single(candidate => candidate.StoryletId == "ladder.5b");
        Assert.True(rung.Eligible, string.Join(",", rung.Failed));
        Assert.Equal(10m, rung.Interest);
        var interruption = deep.Report.Candidates.Single(candidate => candidate.StoryletId == "frame.camera.plant");
        Assert.True(interruption.Eligible, string.Join(",", interruption.Failed));
        Assert.DoesNotContain(StoryletSelector.EscalationReservedFailure, interruption.Failed);
        Assert.Equal(100m, interruption.Interest);

        var below = Select(
            [ladder, watch],
            new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
            {
                BeatsInScene = 6,
                LadderDepth = 4,
            });
        var belowRung = below.Report.Candidates.Single(candidate => candidate.StoryletId == "ladder.5b");
        var belowInterruption = below.Report.Candidates.Single(candidate => candidate.StoryletId == "frame.camera.plant");
        Assert.True(belowRung.Eligible, string.Join(",", belowRung.Failed));
        Assert.True(belowInterruption.Eligible, string.Join(",", belowInterruption.Failed));
        Assert.DoesNotContain(StoryletSelector.EscalationReservedFailure, belowRung.Failed);
        Assert.DoesNotContain(StoryletSelector.EscalationReservedFailure, belowInterruption.Failed);
        Assert.Equal(10m, belowRung.Interest);
        Assert.Equal(100m, belowInterruption.Interest);
    }

    [Fact]
    public void Finish_CanWinOnceTheLadderIsAtTheBandCeiling()
    {
        // At/above the band the finish keeps FinishAtCeilingInterestMultiplier x its interest and the whole legal menu
        // remains drawable. D-518 removed the old every-third-beat rung reservation; finish-at-ceiling still scales
        // only finishes and does not exclude the rung or any other legal act.
        var ladder = Synthetic("ladder.5b", ["ladder", "agenda:intimacy"], ["wife", "other"], interest: "10");
        var finish = Synthetic("finish.grinding", ["finish", "agenda:intimacy"], ["wife", "other"], interest: "10");

        var deep = Select(
            [ladder, finish],
            new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
            {
                BeatsInScene = 6,
                LadderDepth = 5,
            });

        var finishRow = deep.Report.Candidates.Single(candidate => candidate.StoryletId == "finish.grinding");
        Assert.True(finishRow.Eligible, string.Join(",", finishRow.Failed));
        Assert.Equal(10m * StoryletSelector.FinishAtCeilingInterestMultiplier, finishRow.Interest);
        Assert.DoesNotContain(StoryletSelector.EscalationReservedFailure, finishRow.Failed);
        var rung = deep.Report.Candidates.Single(candidate => candidate.StoryletId == "ladder.5b");

        // It is not merely eligible: it out-weighs the rung and wins most draws, so the sweep is not one lucky seed.
        Assert.True(finishRow.Salience > rung.Salience, $"finish {finishRow.Salience} <= rung {rung.Salience}");
        var wins = 0;
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var outcome = Select(
                [ladder, finish],
                new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
                {
                    BeatsInScene = 6,
                    LadderDepth = 5,
                },
                seed: seed);
            if (string.Equals(outcome.Result!.Storylet.Id, "finish.grinding", StringComparison.Ordinal))
            {
                wins++;
            }
        }

        Assert.True(wins >= 12, $"the finish won {wins} of 20 deep draws (bar >= 12)");

        // D-518: below the ceiling too, the finish and the rung both stay in the draw; the old single-candidate reservation is gone.
        var below = Select(
            [ladder, finish],
            new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
            {
                BeatsInScene = 6,
                LadderDepth = 4,
            });
        var belowRung = below.Report.Candidates.Single(candidate => candidate.StoryletId == "ladder.5b");
        var belowFinish = below.Report.Candidates.Single(candidate => candidate.StoryletId == "finish.grinding");
        Assert.True(belowRung.Eligible, string.Join(",", belowRung.Failed));
        Assert.True(belowFinish.Eligible, string.Join(",", belowFinish.Failed));
        Assert.DoesNotContain(StoryletSelector.EscalationReservedFailure, belowRung.Failed);
        Assert.DoesNotContain(StoryletSelector.EscalationReservedFailure, belowFinish.Failed);
        Assert.Equal(10m, belowFinish.Interest);
    }

    [Fact]
    public void D593_LiveConcealThread_InAnOpenEncounter_DoesNotExcludeEscalationActs()
    {
        // D-593 (session 96fee7d5 beat 15): inside an open encounter, a live Conceal thread (e.g., from frame.near.miss
        // or cover.pair.slip) must never lock eligible ladder acts out with `thread:conceal`.
        var act = Synthetic(
            "act.touch.clothed",
            ["ladder", "agenda:intimacy"],
            ["wife", "other"],
            interest: "40",
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '1f', scene: world.scene.number}, channel: 'Private')"]);
        var slip = Synthetic("cover.pair.slip", ["content:route", "agenda:conceal", "content:concealment"], ["wife", "other"], interest: "12");
        var scene = new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
        {
            BeatsInScene = 1,
            ActBudget = 2,
            ActsLanded = 0,
            Phase = EncounterPhase.Act,
            Frame = new EncounterFrame(
                EncounterNumber: 1,
                SceneNumber: 1,
                SituationKind: ActSituationKind.Facade,
                DurationIntent: DurationIntentKind.Urgent,
                PolicyId: "policy.public.covered.brief",
                ActBudget: 2,
                FinishAllowed: true,
                BudgetReason: "test",
                StartRungMode: StartRungMode.Any,
                LocationPolicy: EncounterLocationPolicy.RouteIfNeeded,
                RouteRequired: false,
                MayRouteToPrivate: true,
                PrivacyFloor: 0m,
                OpenSceneLocationId: DramaFixtures.LivingRoom,
                CurrentLocationId: DramaFixtures.LivingRoom,
                RouteDestinationId: null,
                RouteCompletedAtStep: null,
                EncounterId: EncounterId.ForOpening(14, 1),
                MaterialChangeSeq: 0,
                Axes: new EncounterAxes(
                    EncounterSetting.Public,
                    EncounterExposure.Covered,
                    EncounterHusbandRole.Outsider,
                    EncounterTime.Brief,
                    EncounterOrigin.Spontaneous,
                    EncounterOtherManBand.One),
                MaterialContext: "living-room|Public/Covered/Outsider/Brief/Spontaneous/One|wife;other||sofa",
                FinishPolicy: EncounterFinishPolicy.AllActiveMenMustFinish,
                AllowPartialDepartureContinuation: true,
                Disposition: EncounterDisposition.Active),
        };

        var outcome = Select(
            [act, slip],
            scene,
            stateForThread: StateFor(SceneThread.Conceal, beat: 1),
            agents:
            [
                DramaFixtures.Agent("becky", "wife", arousal: 50),
                DramaFixtures.Agent("dean", "other"),
                DramaFixtures.Agent("ken", "husband", location: "kitchen"),
            ],
            setup: DramaFixtures.Setup() with { MaxOtherMen = 1 },
            extraFacts:
            [
                DramaFixtures.MakeFact(
                    "f-open",
                    "scene-open",
                    1200,
                    ("a", "becky"),
                    ("b", "dean"),
                    ("encounter", "enc:14:1"),
                    ("loc", DramaFixtures.LivingRoom),
                    ("participants", "becky;dean"),
                    ("scene", 1m)),
                DramaFixtures.MakeFact(
                    "f-cover",
                    "cover",
                    1200,
                    ("a", "becky"),
                    ("b", "dean"),
                    ("kind", "table"),
                    ("scope", "facade")),
            ]);

        var actRow = outcome.Report.Candidates.Single(c => c.StoryletId == "act.touch.clothed");
        Assert.True(actRow.Eligible, string.Join(", ", actRow.Failed));
        Assert.DoesNotContain("thread:conceal", actRow.Failed);
    }

    [Theory]
    [InlineData("1a", 1)]
    [InlineData("5a", 5)]
    [InlineData("8g", 8)]
    [InlineData("attempted", 0)]
    [InlineData(null, 0)]
    public void LadderDepth_IsTheDeepestLandedRungsOrdinal(string? code, int expected)
        => Assert.Equal(expected, SceneSelectionContext.LadderRungOf(code));

    private static StoryletEntry LoadStorylet(string entryId)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(RetiredStorylets.PathFor(entryId)));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return new StoryletEntry(entry.EntryId, 1, Assert.IsType<Storylet>(payload));
    }

    /// <summary>
    /// §12 (session 2d7b6513 step 26): before any scene is open, an eligible act means the ordinary social pool is not
    /// the beat. The pre-scene stand-down excludes the ordinary candidate; the act is what the selector draws.
    /// </summary>
    [Fact]
    public void APreSceneActAvailable_ExcludesTheOrdinaryPool_AndLeavesTheAct()
    {
        // The stand-down is triggered by a REAL act eligible in the pre-scene; a rung-writing effect and an accepting
        // target keep this fixture's act on that side of the D-513 response gate.
        var act = Synthetic(
            "ladder.1a",
            ["ladder", "agenda:intimacy"],
            ["wife", "other"],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '1a', scene: world.scene.number}, channel: 'Private')"]);
        var ordinary = Synthetic("wife.socialize", ["agenda:socialize"], ["wife"]);
        var target = DramaFixtures.Agent("dean", "other");
        target = target with
        {
            Dims = new SortedDictionary<string, decimal>(target.Dims, StringComparer.Ordinal)
            {
                ["sex.libido"] = 100m,
                ["affect.arousal"] = 100m,
                ["disposition.conscience"] = 0m,
                ["disposition.boundaryFirmness"] = 0m,
                ["affect.guilt"] = 0m,
            },
        };
        var agents = new List<AgentRuntime>
        {
            DramaFixtures.Agent("becky", "wife", arousal: 20),
            target,
        };

        var outcome = Select(
            [act, ordinary],
            new SceneSelectionContext(IsOpen: false, PairTogether: true, GapActive: false)
            {
                Phase = EncounterPhase.None,
            },
            agents: agents);

        var actRow = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "ladder.1a");
        var ordinaryRow = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "wife.socialize");
        Assert.True(actRow.Eligible, $"act failed [{string.Join(",", actRow.Failed)}]");
        Assert.False(ordinaryRow.Eligible, $"ordinary failed [{string.Join(",", ordinaryRow.Failed)}]; act eligible {actRow.Eligible}");
        Assert.Contains(StoryletSelector.SceneContinuityFailure, ordinaryRow.Failed);
        Assert.Equal("ladder.1a", outcome.Result!.Storylet.Id);
    }

    /// <summary>
    /// 2026-12-06 regression (session 8b4584cf step 9): a rung-writing STORY fact is not the act. `fling.first-time`
    /// writes `intimacy-step 2b` but carries no ladder/finish tag and no warmth gate; when the pre-scene stand-down was
    /// triggered by any rung writer, it excluded the whole `om.*` family and left the ungated story fact as the only
    /// eligible beat — the wife proposed it at the 0.20 policy floor and the encounter opened at 2b. The pre-scene
    /// trigger is the GATED act, so the story fact and the flirt both stay candidates.
    /// </summary>
    [Fact]
    public void APreSceneRungWritingStoryFact_DoesNotTriggerTheStandDown_ThatWouldSilenceTheFlirt()
    {
        var storyFact = Synthetic(
            "fling.first-time",
            ["agenda:intimacy", "theme:fling"],
            ["wife", "other"],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '2b'}, channel: 'Private')"]);
        var flirt = Synthetic("om.flirt", ["agenda:pursue"], ["other", "wife"]);

        var outcome = Select(
            [storyFact, flirt],
            new SceneSelectionContext(IsOpen: false, PairTogether: true, GapActive: false)
            {
                Phase = EncounterPhase.None,
            });

        var flirtRow = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "om.flirt");
        Assert.True(flirtRow.Eligible, string.Join(",", flirtRow.Failed));
        Assert.DoesNotContain(StoryletSelector.SceneContinuityFailure, flirtRow.Failed);
    }

    /// <summary>
    /// The same trigger rule for the wife's display: `content:display` is a sex act for pricing and for the KEEP-SET,
    /// but a display does not open the encounter, so in the pre-scene it must not silence the pursuit it exists to
    /// invite (the "she displays and he pursues" shape, D-181/D-182).
    /// </summary>
    [Fact]
    public void APreSceneDisplay_DoesNotTriggerTheStandDown_ThatWouldSilenceTheFlirt()
    {
        var display = Synthetic("display.kneel", ["agenda:attention-seeking", "content:display"], ["wife", "other"]);
        var flirt = Synthetic("om.flirt", ["agenda:pursue"], ["other", "wife"]);

        var outcome = Select(
            [display, flirt],
            new SceneSelectionContext(IsOpen: false, PairTogether: true, GapActive: false)
            {
                Phase = EncounterPhase.None,
            });

        var flirtRow = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "om.flirt");
        Assert.True(flirtRow.Eligible, string.Join(",", flirtRow.Failed));
        Assert.DoesNotContain(StoryletSelector.SceneContinuityFailure, flirtRow.Failed);
    }

    [Fact]
    public void ThreadReport_RecordsTheClassifierAndTheExcludedCandidate()
    {
        var flirt = Synthetic(
            "wife.flirt",
            ["content:flirt", "agenda:attention-seeking", "agenda:opportunity"],
            ["wife", "other"],
            interest: "20");
        var social = Synthetic(
            "wife.social",
            ["agenda:attention-seeking"],
            ["wife", "other"],
            interest: "20");

        var outcome = Select([flirt, social], stateForThread: StateFor(SceneThread.Escalation, beat: 2));

        var report = Assert.IsType<ThreadSelectionReport>(outcome.Result!.Thread);
        Assert.Equal(SceneThread.Escalation, report.LiveKind);
        Assert.Equal(1, report.LiveScene);
        Assert.Equal(1, report.LiveStartedAtStep);
        Assert.Equal(2, report.LiveBeats);

        var flirtRow = report.Candidates.Single(candidate => candidate.StoryletId == "wife.flirt");
        Assert.Equal(SceneThread.Escalation, flirtRow.Kind);
        Assert.Equal("continue", flirtRow.Decision);
        Assert.True(flirtRow.EligibleBefore);
        Assert.True(flirtRow.EligibleAfter);
        Assert.Equal(3m, flirtRow.InterestMultiplier);

        var socialRow = report.Candidates.Single(candidate => candidate.StoryletId == "wife.social");
        Assert.Equal(SceneThread.Social, socialRow.Kind);
        Assert.Equal("excluded", socialRow.Decision);
        Assert.Equal("thread:escalation", socialRow.Reason);
        Assert.True(socialRow.EligibleBefore);
        Assert.False(socialRow.EligibleAfter);
    }

    private static StoryletEntry Synthetic(
        string id,
        IReadOnlyList<string> tags,
        IReadOnlyList<string> roles,
        IReadOnlyList<StoryletCheck>? checks = null,
        bool world = false,
        string interest = "10",
        IReadOnlyList<string>? effects = null)
        => DramaFixtures.MakeStorylet(
            id,
            initiatorRole: world ? null : "wife",
            world: world,
            interest: interest,
            tags: tags,
            checks: checks,
            effects: effects,
            roles: [.. roles.Select((role, index) => DramaFixtures.Role(role, order: index))]);

    private static SceneThreadState StateFor(string kind, int beat)
        => new(new LiveSceneThread(kind, 1, "becky", "dean", "ken", 1, beat), null);

    private static Fact ThreadFact(string id, string factType, string kind, int step, decimal scene, string? reason = null)
        => Fact(
            id,
            factType,
            step,
            [("a", (object)"becky"), ("b", (object)"dean"), ("kind", (object)kind), ("scene", (object)scene)],
            reason);

    private static Fact Fact(string id, string factType, int step, (string Key, object Value)[] args, string? reason = null)
    {
        var values = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var arg in args)
        {
            values[arg.Key] = arg.Value;
        }

        if (reason is not null)
        {
            values["reason"] = reason;
        }

        return new Fact(id, factType, values, "Engine", "Private", true, 1200, step, false, null, null);
    }

    private static SortedDictionary<string, string> Bindings()
        => new(StringComparer.Ordinal)
        {
            ["wife"] = "becky",
            ["other"] = "dean",
            ["husband"] = "ken",
        };

    private static SelectionOutcome Select(
        IReadOnlyList<StoryletEntry> storylets,
        SceneSelectionContext? scene = null,
        SceneThreadState? stateForThread = null,
        ThemeState? themes = null,
        ulong seed = 42UL,
        IReadOnlyList<AgentRuntime>? agents = null,
        ScenarioSetup? setup = null,
        IReadOnlyList<Fact>? extraFacts = null)
    {
        var cast = agents ?? new List<AgentRuntime>
        {
            DramaFixtures.Agent("becky", "wife", arousal: 20),
            DramaFixtures.Agent("dean", "other"),
            DramaFixtures.Agent("ken", "husband"),
        };
        // D-513 fixture maintenance: these tests measure thread pricing/exclusions, not the accepted-advance gate.
        // Give the pair an established path so the D-513 response gate does not decide the outcome, and carry the
        // required authored policy so an act that does need its response evaluated has one.
        var facts = new List<Fact>
        {
            DramaFixtures.MakeFact("f-crossed", "crossed", 1200, ("a", "becky"), ("b", "dean")),
        };
        if (extraFacts is not null)
        {
            facts.AddRange(extraFacts);
        }

        var state = DramaFixtures.State(
            agents: cast,
            facts: facts);
        var view = DramaFixtures.View(state);
        var intentions = IntentionCalculator.Compute(cast, storylets, view);

        return StoryletSelector.TrySelect(new SelectionRequest(
            storylets,
            cast,
            intentions,
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            Array.Empty<BoundaryRuleEntry>(),
            Array.Empty<TendencyBundleEntry>(),
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            null,
            2,
            seed,
            0,
            0,
            DramaFixtures.Locations(),
            scene ?? SceneSelectionContext.None,
            null,
            themes,
            stateForThread,
            Setup: setup,
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy()));
    }
}
