using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;
using DreamGenClone.Tests.RolePlay.Drama;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// THE DIRECTOR STOPS LOOPING (D-048, D-049 — 2026-11-26). Session <c>12caf9d3</c> played EIGHT consecutive ladder beats
/// (19-26), and after beat 18 the husband was never bound again: twenty beats in which the page had two people in it and
/// the engine had two roles. Nothing in selection could see either, because the only history a beat received was a bag of
/// tags and a tension number. These proofs pin the two rules that make a run visible:
/// <list type="bullet">
/// <item><b>alternation</b> — no more than <see cref="StoryletSelector.AlternationRun"/> consecutive committed beats of
/// one act kind, while another kind is available to play;</item>
/// <item><b>principal rotation</b> — if the husband has been off the page for
/// <see cref="StoryletSelector.HusbandRotationBeats"/> beats he is due, while a beat that would bind him is available.</item>
/// </list>
/// Both rules are deliberately guarded: a night whose only drawable content is the kind that has just run, or a beat the
/// pack has nothing for the husband in, plays on rather than dying with <c>DRAMA-SEL-001</c>. The proofs pin the guard too,
/// because a rule that can empty the pool is a worse defect than the run it fixes.
/// </summary>
public sealed class SelectionAlternationTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";

    [Fact]
    public void Alternation_KeepsTheFourthBeat_WhenItIsTheOnlyKindThereIs()
    {
        // The pack has nothing else to play. The cap must NOT empty the pool: a fourth escalation beat is a worse night,
        // but a step that cannot select is no night at all.
        var outcome = Select(
            [Storylet("ladder.probe", tags: ["ladder", "agenda:intimacy"], roles: ["wife", "other"])],
            Recent(3, SceneThread.Escalation));

        var chosen = Assert.IsType<SelectionResult>(outcome.Result);
        Assert.Equal("ladder.probe", chosen.Storylet.Id);
        var only = Assert.Single(outcome.Report.Candidates);
        Assert.True(only.Eligible);
        Assert.DoesNotContain(StoryletSelector.AlternationFailurePrefix + SceneThread.Escalation, only.Failed);
    }

    [Fact]
    public void HusbandRotation_ForcesAHusbandBeat_WhenHeHasBeenOffThePage()
    {
        var outcome = Select(
            [
                Storylet("wife.solo-probe", tags: ["agenda:socialize"], roles: ["wife"]),
                Storylet("couple.probe", tags: ["agenda:socialize"], roles: ["wife", "husband"]),
            ],
            // Four beats, none of which put the husband on the page.
            SoloBeats(StoryletSelector.HusbandRotationBeats));

        var chosen = Assert.IsType<SelectionResult>(outcome.Result);
        Assert.Equal("couple.probe", chosen.Storylet.Id);
        Assert.Equal(Husband, chosen.Bindings[DramaRoles.Husband]);

        var solo = Assert.Single(outcome.Report.Candidates, candidate => candidate.StoryletId == "wife.solo-probe");
        Assert.False(solo.Eligible);
        Assert.Contains(StoryletSelector.HusbandDueFailure, solo.Failed);
    }

    [Fact]
    public void HusbandRotation_StopsAsking_OnceHeHasBeenBound()
    {
        var outcome = Select(
            [
                Storylet("wife.solo-probe", tags: ["agenda:socialize"], roles: ["wife"]),
                Storylet("couple.probe", tags: ["agenda:socialize"], roles: ["wife", "husband"]),
            ],
            [
                .. SoloBeats(StoryletSelector.HusbandRotationBeats - 1),
                new RecentBeat("couple.probe", SceneThread.Social, ["wife", "husband"]),
            ]);

        Assert.All(outcome.Report.Candidates, candidate => Assert.True(candidate.Eligible));
    }

    [Fact]
    public void HusbandRotation_DoesNotRefuseWhenNoCandidateCouldBindHim()
    {
        var outcome = Select(
            [Storylet("wife.solo-probe", tags: ["agenda:socialize"], roles: ["wife"])],
            Recent(StoryletSelector.HusbandRotationBeats, SceneThread.Social));

        var chosen = Assert.IsType<SelectionResult>(outcome.Result);
        Assert.Equal("wife.solo-probe", chosen.Storylet.Id);
        Assert.True(Assert.Single(outcome.Report.Candidates).Eligible);
    }

    [Fact]
    public void HusbandRotation_IgnoresAnOperatorControlledHusband()
    {
        // The player writes the husband: the engine has nothing to rotate to, and the rule must not refuse the night.
        var agents = Agents(husbandControl: AgentControl.Operator);
        var outcome = Select(
            [
                Storylet("wife.solo-probe", tags: ["agenda:socialize"], roles: ["wife"]),
                Storylet("couple.probe", tags: ["agenda:socialize"], roles: ["wife", "husband"]),
            ],
            Recent(StoryletSelector.HusbandRotationBeats, SceneThread.Social),
            agents);

        Assert.All(outcome.Report.Candidates, candidate => Assert.True(candidate.Eligible));
    }

    // ── D-036: nobody on stage is not a beat ────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// D-035/D-036 (measured twice in real nights: session <c>3a05e13a</c> steps 33 and 39, session <c>abe001ae</c> steps
    /// 34 and 43): a storylet whose every role is non-rendering stages nobody, so its beat renders nothing. It is refused
    /// by name while a beat that stages someone is available.
    /// </summary>
    [Fact]
    public void AStoryletThatStagesNobody_IsNotTheWholeOfABeat_WhileAnotherBeatCanRender()
    {
        var outcome = Select(
            [
                SilentStorylet("world.arrival"),
                Storylet("wife.solo-probe", tags: ["agenda:socialize"], roles: ["wife"]),
            ],
            recent: []);

        var chosen = Assert.IsType<SelectionResult>(outcome.Result);
        Assert.Equal("wife.solo-probe", chosen.Storylet.Id);

        var silent = Assert.Single(outcome.Report.Candidates, candidate => candidate.StoryletId == "world.arrival");
        Assert.False(silent.Eligible);
        Assert.Contains(StoryletSelector.SilentBeatFailure, silent.Failed);
    }

    /// <summary>
    /// The guard: when the night has NOTHING else to play, a silent beat still plays. A hole in the page is bad; a step
    /// that cannot select is worse, and the first attempt at this rule broke twenty-odd tests by refusing outright.
    /// </summary>
    [Fact]
    public void AStoryletThatStagesNobody_StillPlays_WhenItIsAllThereIs()
    {
        var outcome = Select([SilentStorylet("world.arrival")], recent: []);

        var chosen = Assert.IsType<SelectionResult>(outcome.Result);
        Assert.Equal("world.arrival", chosen.Storylet.Id);
        Assert.True(Assert.Single(outcome.Report.Candidates).Eligible);
    }

    /// <summary>A world storylet of the shape that produced the silent beats: real facts, no rendered role.</summary>
    private static StoryletEntry SilentStorylet(string id)
        => DramaFixtures.MakeStorylet(
            id,
            initiatorRole: null,
            world: true,
            preconditions: "true",
            tags: ["content:world"],
            // A real role so the binder can fill it — the point is that nobody is STAGED, not that nobody is bound.
            roles: [DramaFixtures.Role("wife", renders: false)],
            effects: [$"fact('scene-beat', {{code: '{id}'}}, channel: 'Public')"]);
    // ── helpers ───────────────────────────────────────────────────────────────────────────────────────────────────
    private static RecentBeat[] SoloBeats(int beats)
    {
        var recent = new RecentBeat[beats];
        for (var index = 0; index < beats; index++)
        {
            recent[index] = new RecentBeat("wife.solo-probe", SceneThread.Social, ["wife"]);
        }

        return recent;
    }

    [Fact]
        public void HusbandRotation_DoesNotUseAWorldBeatAsTheHusbandAlternativeInAnOpenEncounter()
        {
            // D-590: the closing arcs are world beats that bind a husband role. The open-encounter guard rejects them, so
            // rotation must not count one as the husband's available beat and exclude the only legal entry act.
            var cast = Agents();
            var state = DramaFixtures.State(agents: cast);
            var view = DramaFixtures.View(state);
            var entryAct = Storylet("act.gaze", tags: ["agenda:opportunity", "content:flirt"], roles: ["wife", "other"]);
            var closing = DramaFixtures.MakeStorylet(
                "closing.arc.affair.feelings",
                initiatorRole: null,
                world: true,
                tags: ["content:closing", "closing:feelings"],
                roles:
                [
                    DramaFixtures.Role("wife", order: 0),
                    DramaFixtures.Role("other", order: 1),
                    DramaFixtures.Role("husband", order: 2),
                ],
                location: DramaFixtures.LivingRoom);
            var storylets = new[] { entryAct, closing };
            var intentions = IntentionCalculator.Compute(cast, storylets, view);
            var scene = new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
        {
                OtherAgentId = Other,
                ActBudget = 2,
                ActsLanded = 0,
                OpenActCode = null,
            };

            var outcome = StoryletSelector.TrySelect(new SelectionRequest(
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
                11L,
                0,
                0,
                DramaFixtures.Locations(),
                scene,
                null,
                null,
                null,
                null,
                SoloBeats(StoryletSelector.HusbandRotationBeats),
                AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy(),
                FinishPolicy: DramaFixtures.FinishPolicy()));

            Assert.NotNull(outcome.Result);
            Assert.Equal("act.gaze", outcome.Result!.Storylet.Id);
            var act = Assert.Single(outcome.Report.Candidates, candidate => candidate.StoryletId == "act.gaze");
            Assert.True(act.Eligible);
            Assert.DoesNotContain(StoryletSelector.HusbandDueFailure, act.Failed);
        }

        [Fact]
        public void Alternation_DoesNotUseACoverSlipAsTheAlternativeInAnOpenEncounter()
        {
            // D-600 (session 1c4895ea step 8): open facade encounter at budget 1/2, open act 3b, expired escalation
            // thread, 3 consecutive escalation beats (cover.pair.take + 2 ladder beats), finishable act + warm-up act +
            // cover.pair.slip (preserved by D-580). ApplyFinishableLastAct removes the warm-up; ApplyAlternation must
            // NOT count cover.pair.slip as an open-encounter alternative and exclude the remaining finishable act,
            // because EnforceOpenEncounterHasAction rejects cover.pair.slip when no live conceal thread exists.
            var cast = AcceptingCast();
            var state = DramaFixtures.State(
                agents: cast,
                facts:
                [
                    DramaFixtures.MakeFact(
                        "open",
                        "scene-open",
                        clockMinute: 100,
                        args:
                        [
                            ("a", (object)Wife),
                            ("b", (object)Other),
                            ("scene", (object)1m),
                            ("encounter", (object)"enc:5:1"),
                            ("participants", (object)$"{Wife};{Other}"),
                        ]),
                    DramaFixtures.MakeFact("cover", "cover", clockMinute: 100, args: [("a", (object)Wife), ("b", (object)Other), ("kind", (object)"table"), ("scope", (object)"facade")]),
                ]);
            var view = DramaFixtures.View(state);
            var warmUp = DramaFixtures.MakeStorylet(
                "act.bare-skin",
                initiatorRole: "wife",
                tags: ["ladder", "agenda:intimacy"],
                roles: [DramaFixtures.Role("wife", order: 0), DramaFixtures.Role("other", order: 1)],
                effects: ["fact('intimacy-step', {a: wife, b: other, code: '2a', scene: world.scene.number}, channel: 'Public')"],
                location: DramaFixtures.LivingRoom);
            var finishable = DramaFixtures.MakeStorylet(
                "act.manual.him",
                initiatorRole: "wife",
                tags: ["ladder", "agenda:intimacy"],
                roles: [DramaFixtures.Role("wife", order: 0), DramaFixtures.Role("other", order: 1)],
                effects: ["fact('intimacy-step', {a: wife, b: other, code: '3c', scene: world.scene.number}, channel: 'Public')"],
                location: DramaFixtures.LivingRoom);
            var coverSlip = DramaFixtures.MakeStorylet(
                "cover.pair.slip",
                initiatorRole: "wife",
                tags: ["content:route", "agenda:conceal", "content:concealment"],
                roles: [DramaFixtures.Role("wife", order: 0), DramaFixtures.Role("other", order: 1)],
                location: DramaFixtures.LivingRoom);
            var storylets = new[] { warmUp, finishable, coverSlip };
            var intentions = IntentionCalculator.Compute(cast, storylets, view);
            var scene = OpenFacadeScene();
            var recent = new[]
            {
                new RecentBeat("cover.pair.take", SceneThread.Escalation, ["wife", "other"]),
                new RecentBeat("act.manual.her", SceneThread.Escalation, ["wife", "other"]),
                new RecentBeat("act.grind.her", SceneThread.Escalation, ["wife", "other"]),
            };

            var outcome = StoryletSelector.TrySelect(new SelectionRequest(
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
                8,
                11L,
                0,
                0,
                LocationsWithCover(),
                scene,
                null,
                null,
                SceneThreadState.None,
                null,
                recent,
                FinishMoves:
                [
                    new FinishMove("finish-locations", "On Tits", ["manual"], "nothing", 2, false, "him", null, null),
                ],
                Setup: DramaFixtures.Setup() with { MaxOtherMen = 1 },
                AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy(),
                FinishPolicy: DramaFixtures.FinishPolicy()));

            Assert.NotNull(outcome.Result);
            var manualHim = Assert.Single(outcome.Report.Candidates, candidate => candidate.StoryletId == "act.manual.him");
            Assert.True(manualHim.Eligible, string.Join(", ", manualHim.Failed));
            Assert.DoesNotContain(StoryletSelector.AlternationFailurePrefix + SceneThread.Escalation, manualHim.Failed);
            var bareSkin = Assert.Single(outcome.Report.Candidates, candidate => candidate.StoryletId == "act.bare-skin");
            Assert.False(bareSkin.Eligible);
            Assert.Contains("budget:must-end-finishable", bareSkin.Failed);
        }

        [Fact]
        public void Alternation_StillAlternatesInAnOpenEncounter_WhenAnAdmissibleActionOfAnotherKindExists()
        {
            // Positive control for D-600: when a different-kind candidate IS an admissible open-encounter action
            // (here a live conceal thread continuation), alternation still caps the 3-beat escalation run.
            var cast = AcceptingCast();
            var state = DramaFixtures.State(
                agents: cast,
                facts:
                [
                    DramaFixtures.MakeFact(
                        "open",
                        "scene-open",
                        clockMinute: 100,
                        args:
                        [
                            ("a", (object)Wife),
                            ("b", (object)Other),
                            ("scene", (object)1m),
                            ("encounter", (object)"enc:5:1"),
                            ("participants", (object)$"{Wife};{Other}"),
                        ]),
                    DramaFixtures.MakeFact("cover", "cover", clockMinute: 100, args: [("a", (object)Wife), ("b", (object)Other), ("kind", (object)"table"), ("scope", (object)"facade")]),
                ]);
            var view = DramaFixtures.View(state);
            var finishable = DramaFixtures.MakeStorylet(
                "act.manual.him",
                initiatorRole: "wife",
                tags: ["ladder", "agenda:intimacy"],
                roles: [DramaFixtures.Role("wife", order: 0), DramaFixtures.Role("other", order: 1)],
                effects: ["fact('intimacy-step', {a: wife, b: other, code: '3c', scene: world.scene.number}, channel: 'Public')"],
                location: DramaFixtures.LivingRoom);
            var coverSlip = DramaFixtures.MakeStorylet(
                "cover.pair.slip",
                initiatorRole: "wife",
                tags: ["content:route", "agenda:conceal", "content:concealment"],
                roles: [DramaFixtures.Role("wife", order: 0), DramaFixtures.Role("other", order: 1)],
                location: DramaFixtures.LivingRoom);
            var storylets = new[] { finishable, coverSlip };
            var intentions = IntentionCalculator.Compute(cast, storylets, view);
            var scene = OpenFacadeScene();
            var liveConceal = SceneThreadState.WithLive(
                new LiveSceneThread(SceneThread.Conceal, 1, Wife, Other, null, StartedAtStep: 7, BeatsInThread: 1));

            var outcome = StoryletSelector.TrySelect(new SelectionRequest(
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
                8,
                11L,
                0,
                0,
                LocationsWithCover(),
                scene,
                null,
                null,
                liveConceal,
                null,
                Recent(StoryletSelector.AlternationRun, SceneThread.Escalation),
                FinishMoves:
                [
                    new FinishMove("finish-locations", "On Tits", ["manual"], "nothing", 2, false, "him", null, null),
                ],
                Setup: DramaFixtures.Setup() with { MaxOtherMen = 1 },
                AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy(),
                FinishPolicy: DramaFixtures.FinishPolicy()));

            var chosen = Assert.IsType<SelectionResult>(outcome.Result);
            Assert.Equal("cover.pair.slip", chosen.Storylet.Id);
            var manualHim = Assert.Single(outcome.Report.Candidates, candidate => candidate.StoryletId == "act.manual.him");
            Assert.False(manualHim.Eligible);
            Assert.Contains(StoryletSelector.AlternationFailurePrefix + SceneThread.Escalation, manualHim.Failed);
        }

        [Fact]
        public void Alternation_StillAlternatesOutsideAnOpenEncounter()
        {
            var cast = Agents();
            var state = DramaFixtures.State(agents: cast);
            var view = DramaFixtures.View(state);
            var escalation = Storylet("om.pursue.probe", tags: ["agenda:pursue"], roles: ["wife", "other"]);
            var social = Storylet("couple.social.probe", tags: ["agenda:socialize"], roles: ["wife", "husband"]);
            var storylets = new[] { escalation, social };
            var intentions = IntentionCalculator.Compute(cast, storylets, view);

            var outcome = StoryletSelector.TrySelect(new SelectionRequest(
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
                5,
                11L,
                0,
                0,
                DramaFixtures.Locations(),
                SceneSelectionContext.None,
                null,
                null,
                null,
                null,
                Recent(StoryletSelector.AlternationRun, SceneThread.Escalation),
                AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy(),
                FinishPolicy: DramaFixtures.FinishPolicy()));

            var chosen = Assert.IsType<SelectionResult>(outcome.Result);
            Assert.Equal("couple.social.probe", chosen.Storylet.Id);
            var capped = Assert.Single(outcome.Report.Candidates, candidate => candidate.StoryletId == "om.pursue.probe");
            Assert.False(capped.Eligible);
            Assert.Contains(StoryletSelector.AlternationFailurePrefix + SceneThread.Escalation, capped.Failed);
        }

        [Fact]
        public void StatedIntention_DoesNotUseAWorldBeatAsTheAlternativeInAnOpenEncounter()
        {
            // D-600 sister guard: StatedIntention must read the same IsOpenEncounterActionCandidate predicate while
            // an encounter is open, so a world/closing beat binding the promised husband cannot exclude the pair's
            // only legal entry act and trigger DRAMA-SEL-002.
            var cast = Agents();
            var state = DramaFixtures.State(
                agents: cast,
                facts:
                [
                    DramaFixtures.MakeFact(
                        "test:intention",
                        StoryletSelector.IntentionFactType,
                        clockMinute: 10,
                        args:
                        [
                            ("a", (object)Wife),
                            ("b", (object)Husband),
                            ("what", (object)"she said she would talk to him next"),
                        ]),
                ]);
            var view = DramaFixtures.View(state);
            var entryAct = Storylet("act.gaze", tags: ["agenda:opportunity", "content:flirt"], roles: ["wife", "other"]);
            var closing = DramaFixtures.MakeStorylet(
                "closing.arc.affair.feelings",
                initiatorRole: null,
                world: true,
                tags: ["content:closing", "closing:feelings"],
                roles:
                [
                    DramaFixtures.Role("wife", order: 0),
                    DramaFixtures.Role("other", order: 1),
                    DramaFixtures.Role("husband", order: 2),
                ],
                location: DramaFixtures.LivingRoom);
            var storylets = new[] { entryAct, closing };
            var intentions = IntentionCalculator.Compute(cast, storylets, view);
            var scene = new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
            {
                OtherAgentId = Other,
                ActBudget = 2,
                ActsLanded = 0,
                OpenActCode = null,
            };

            var outcome = StoryletSelector.TrySelect(new SelectionRequest(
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
                11L,
                0,
                0,
                DramaFixtures.Locations(),
                scene,
                null,
                null,
                null,
                null,
                Recent(1, SceneThread.Social),
                AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy(),
                FinishPolicy: DramaFixtures.FinishPolicy()));

            var chosen = Assert.IsType<SelectionResult>(outcome.Result);
            Assert.Equal("act.gaze", chosen.Storylet.Id);
            var act = Assert.Single(outcome.Report.Candidates, candidate => candidate.StoryletId == "act.gaze");
            Assert.True(act.Eligible);
            Assert.DoesNotContain(StoryletSelector.IntentionFailure, act.Failed);
        }

        [Fact]
        public void StatedIntention_CountsAnS3HusbandSeamMoveAsTheAlternativeInAnOpenEncounter()
        {
            // D-621 R2-03: the shared IsOpenEncounterActionCandidate predicate now recognizes an S3Departure husband
            // move, so the D-600 stated-intention pass may use it as the open-encounter alternative and exclude a
            // non-addressing act. Before R2-03 the seam move was not counted, so the act stayed eligible.
            var act = Storylet("act.gaze", tags: ["agenda:opportunity", "content:flirt"], roles: ["wife", "other"]);
            var seam = S3SeamStorylet(bindWifeAndOther: true);
            var commitment = DramaFixtures.MakeFact(
                "test:intention",
                StoryletSelector.IntentionFactType,
                clockMinute: 10,
                args:
                [
                    ("a", (object)Wife),
                    ("b", (object)Husband),
                    ("what", (object)"she said she would talk to him next"),
                ]);

            var outcome = SelectS3([act, seam], Recent(1, SceneThread.Social), facts: [commitment]);

            var seamRow = Assert.Single(outcome.Report.Candidates, candidate => candidate.StoryletId == "facilitate.s3-seam");
            Assert.True(seamRow.Eligible, string.Join(",", seamRow.Failed));
            var actRow = Assert.Single(outcome.Report.Candidates, candidate => candidate.StoryletId == "act.gaze");
            Assert.Contains(StoryletSelector.IntentionFailure, actRow.Failed);
            Assert.Equal("facilitate.s3-seam", outcome.Result?.Storylet.Id);
        }

        [Fact]
        public void RecentRepeat_CountsAnS3HusbandSeamMoveAsTheAlternativeInAnOpenEncounter()
        {
            // D-621 R2-03: the D-590 recent-repeat pass sees the S3 seam move as the open-encounter alternative, so the
            // repeated act is excluded instead of staying drawable. Before R2-03 the alternative was not counted.
            var act = Storylet("act.gaze", tags: ["agenda:opportunity", "content:flirt"], roles: ["wife", "other"]);
            var seam = S3SeamStorylet(bindWifeAndOther: false);
            var recent = new[] { new RecentBeat("act.gaze", SceneThread.Social, ["wife", "other"]) };

            var outcome = SelectS3([act, seam], recent);

            var seamRow = Assert.Single(outcome.Report.Candidates, candidate => candidate.StoryletId == "facilitate.s3-seam");
            Assert.True(seamRow.Eligible, string.Join(",", seamRow.Failed));
            var actRow = Assert.Single(outcome.Report.Candidates, candidate => candidate.StoryletId == "act.gaze");
            Assert.Contains(StoryletSelector.RepeatFailure, actRow.Failed);
            Assert.Equal("facilitate.s3-seam", outcome.Result?.Storylet.Id);
        }

        [Fact]
        public void Alternation_CountsAnS3HusbandSeamMoveAsTheAlternativeInAnOpenEncounter()
        {
            // D-621 R2-03: the D-600 alternation pass counts the S3 seam move as a different-kind open-encounter
            // alternative, so the escalation run is capped. Before R2-03 it was not counted and the run continued.
            var ladder = S3LadderStorylet();
            var seam = S3SeamStorylet(bindWifeAndOther: false);

            var outcome = SelectS3([ladder, seam], Recent(StoryletSelector.AlternationRun, SceneThread.Escalation));

            var ladderRow = Assert.Single(outcome.Report.Candidates, candidate => candidate.StoryletId == "ladder.probe");
            Assert.False(ladderRow.Eligible);
            Assert.Contains(StoryletSelector.AlternationFailurePrefix + SceneThread.Escalation, ladderRow.Failed);
            Assert.Equal("facilitate.s3-seam", outcome.Result?.Storylet.Id);
        }

        [Fact]
        public void HusbandRotation_CountsAnS3HusbandSeamMoveAsTheHusbandAlternativeInAnOpenEncounter()
        {
            // D-621 R2-03: the D-590 husband-rotation pass counts the S3 seam move as the husband's open-encounter
            // alternative, so a non-husband beat is excluded while he is due. Before R2-03 he looked unbound.
            var ladder = S3LadderStorylet();
            var seam = S3SeamStorylet(bindWifeAndOther: false);

            var outcome = SelectS3([ladder, seam], SoloBeats(StoryletSelector.HusbandRotationBeats));

            var ladderRow = Assert.Single(outcome.Report.Candidates, candidate => candidate.StoryletId == "ladder.probe");
            Assert.False(ladderRow.Eligible);
            Assert.Contains(StoryletSelector.HusbandDueFailure, ladderRow.Failed);
            Assert.Equal("facilitate.s3-seam", outcome.Result?.Storylet.Id);
        }

        [Fact]
    public void StatedIntention_KeepsTheOnlyBeatThereIs()
    {
        // Nothing available binds the person the intention names: the night plays on rather than dying with DRAMA-SEL-001.
        var outcome = Select(
            [Storylet("ladder.probe", tags: ["ladder", "agenda:intimacy"], roles: ["wife", "other"])],
            Recent(1, SceneThread.Social),
            intentionTarget: Husband);

        Assert.IsType<SelectionResult>(outcome.Result);
    }

    [Fact]
    public void NoLiveIntention_ChangesNothing()
    {
        var outcome = Select(
            [
                Storylet("ladder.probe", tags: ["ladder", "agenda:intimacy"], roles: ["wife", "other"]),
                Storylet("facilitate.probe", tags: ["content:facilitate", "agenda:couple-time"], roles: ["wife", "husband"]),
            ],
            Recent(1, SceneThread.Social));

        var chosen = Assert.IsType<SelectionResult>(outcome.Result);
        Assert.NotNull(chosen.Storylet.Id);
    }

    [Fact]
    public void Repeat_KeepsTheBeat_WhenItIsTheOnlyThingTheNightCouldPlay()
    {
        var outcome = Select(
            [Storylet("husband.confront", tags: ["agenda:confront"], roles: ["wife", "husband"])],
            RecentWith("husband.confront"));

        Assert.IsType<SelectionResult>(outcome.Result);
    }

    [Fact]
    public void Repeat_WindowExpires()
    {
        // Chosen seven beats ago: outside the six-beat window, so it is playable again.
        var outcome = Select(
            [
                Storylet("husband.confront", tags: ["agenda:confront"], roles: ["wife", "husband"]),
                Storylet("facilitate.probe", tags: ["content:facilitate", "agenda:couple-time"], roles: ["wife", "husband"]),
            ],
            RecentWith("husband.confront", "facilitate.probe", "wife.sits", "ambient.rain", "bg.host", "om.claim", "ladder.1a"));

        Assert.IsType<SelectionResult>(outcome.Result);
        Assert.DoesNotContain(
            StoryletSelector.RepeatFailure,
            Assert.Single(outcome.Report.Candidates, candidate => candidate.StoryletId == "husband.confront").Failed);
    }

    private static RecentBeat[] RecentWith(params string[] storyletIds)
    {
        var recent = new RecentBeat[storyletIds.Length];
        for (var index = 0; index < storyletIds.Length; index++)
        {
            // The filler KIND is Escalation so the alternation cap never fires inside these proofs: the rule under test is
            // recency, and a kind collision would refuse a candidate for the wrong reason.
            recent[index] = new RecentBeat(storyletIds[index], SceneThread.Escalation, ["wife", "other"]);
        }

        return recent;
    }

    private static RecentBeat[] Recent(int beats, string kind)
    {
        var recent = new RecentBeat[beats];
        for (var index = 0; index < beats; index++)
        {
            recent[index] = new RecentBeat("beat." + index, kind, ["wife", "other"]);
        }

        return recent;
    }

    private static StoryletEntry Storylet(string id, IReadOnlyList<string> tags, IReadOnlyList<string> roles)
    {
        var roles_ = new List<StoryletRole>(roles.Count);
        for (var index = 0; index < roles.Count; index++)
        {
            roles_.Add(DramaFixtures.Role(roles[index], order: index));
        }

        return DramaFixtures.MakeStorylet(
            id,
            initiatorRole: roles[0],
            preconditions: "true",
            interest: "10",
            tags: tags,
            roles: roles_,
            location: DramaFixtures.LivingRoom);
    }

    /// <summary>D-621 R2-03: the S3 window — the encounter is open with an act already landed and a fresh departure cue.</summary>
    private static SceneSelectionContext S3Scene() =>
        new(IsOpen: true, PairTogether: true, GapActive: false)
        {
            Phase = EncounterPhase.Act,
            Encounter = new EncounterIdentity(1, true, 1),
            OtherAgentId = Other,
            ActKind = "private",
            ActBudget = 2,
            ActsLanded = 1,
            OpenActCode = "8f",
            ActFinishAllowed = true,
            FinishPending = false,
        };

    private static Fact DepartureCue() =>
        DramaFixtures.MakeFact(
            "test:departure",
            "observed-interaction",
            clockMinute: 10,
            args:
            [
                ("a", (object)Husband),
                ("b", (object)Wife),
                ("c", (object)Other),
                ("kind", (object)"departure"),
                ("loc", (object)DramaFixtures.LivingRoom),
            ]);

    private static StoryletEntry S3LadderStorylet() =>
        DramaFixtures.MakeStorylet(
            "ladder.probe",
            initiatorRole: "wife",
            preconditions: "true",
            interest: "10",
            tags: ["ladder", "agenda:intimacy"],
            roles: [DramaFixtures.Role("wife", order: 0), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '1g', scene: world.scene.number})"],
            contract: new StoryletContract([], [], "stop after the act", []));

    private static StoryletEntry S3SeamStorylet(bool bindWifeAndOther) =>
        DramaFixtures.MakeStorylet(
            "facilitate.s3-seam",
            initiatorRole: "husband",
            intentionPredicate: "agent(husband).need.attention >= 0",
            intentionStrength: "agent(husband).need.attention",
            preconditions: "true",
            tags: ["content:facilitate", "agenda:watchful"],
            roles: bindWifeAndOther
                ? [
                    DramaFixtures.Role("husband"),
                    DramaFixtures.Role("wife", order: 1, renders: false),
                    DramaFixtures.Role("other", order: 2, renders: false),
                ]
                : [DramaFixtures.Role("husband")],
            interest: "40");

    private static SelectionOutcome SelectS3(
        IReadOnlyList<StoryletEntry> storylets,
        IReadOnlyList<RecentBeat> recent,
        IReadOnlyList<Fact>? facts = null)
    {
        var cast = S3Agents();
        var stateFacts = new List<Fact>
        {
            DramaFixtures.MakeFact(
                "test:open",
                "scene-open",
                clockMinute: 10,
                args: [("a", (object)Wife), ("b", (object)Other), ("scene", (object)1m)]),
            DepartureCue(),
        };
        if (facts is not null)
        {
            stateFacts.AddRange(facts);
        }

        var state = DramaFixtures.State(agents: cast, facts: stateFacts);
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
            11L,
            0,
            0,
            DramaFixtures.Locations(),
            Scene: S3Scene(),
            Affair: new AffairContext(HasHusband: true, HusbandLocationId: DramaFixtures.LivingRoom),
            Setup: DramaFixtures.Setup(),
            Recent: recent,
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy(),
            FinishPolicy: DramaFixtures.FinishPolicy()));
    }

    private static SelectionOutcome Select(
        IReadOnlyList<StoryletEntry> storylets,
        IReadOnlyList<RecentBeat> recent,
        IReadOnlyList<AgentRuntime>? agents = null,
        string? intentionTarget = null)
    {
        var cast = agents ?? Agents();
        var state = DramaFixtures.State(agents: cast);
        if (intentionTarget is not null)
        {
            // B10: a live intention committed on the immediately previous step (step 2 sees step 1).
            state = DramaFixtures.State(
                agents: cast,
                facts:
                [
                    DramaFixtures.MakeFact(
                        "test:intention",
                        StoryletSelector.IntentionFactType,
                        clockMinute: 10,
                        args:
                        [
                            ("a", (object)Wife),
                            ("b", (object)intentionTarget),
                            ("what", (object)"she said she would push him first"),
                        ]),
                ]);
        }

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
            11L,
            0,
            0,
            DramaFixtures.Locations(),
            SceneSelectionContext.None,
            null,
            null,
            null,
            null,
            recent));
    }

    private static IReadOnlyList<AgentRuntime> Agents(AgentControl husbandControl = AgentControl.Engine) =>
    [
        DramaFixtures.Agent(Wife, "wife", location: DramaFixtures.LivingRoom),
        DramaFixtures.Agent(Other, "other", location: DramaFixtures.LivingRoom),
        DramaFixtures.Agent(Husband, "husband", location: DramaFixtures.LivingRoom, control: husbandControl),
    ];

    /// <summary>D-621 R2-03: the accepting cast plus the husband's compersion consent frame (Stag), so facilitate.* is not frame-excluded.</summary>
    private static IReadOnlyList<AgentRuntime> S3Agents()
    {
        var cast = AcceptingCast().ToList();
        for (var index = 0; index < cast.Count; index++)
        {
            if (!string.Equals(cast[index].Role, "husband", StringComparison.Ordinal))
            {
                continue;
            }

            var dims = new SortedDictionary<string, decimal>(cast[index].Dims, StringComparer.Ordinal)
            {
                ["disposition.compersion"] = 80m,
            };
            cast[index] = cast[index] with { Dims = dims };
        }

        return cast;
    }

    private static IReadOnlyList<AgentRuntime> AcceptingCast()
    {
        var target = DramaFixtures.Agent(Other, "other", location: DramaFixtures.LivingRoom);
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
        return
        [
            DramaFixtures.Agent(Wife, "wife", arousal: 80m, location: DramaFixtures.LivingRoom),
            target,
            DramaFixtures.Agent(Husband, "husband", location: DramaFixtures.LivingRoom),
        ];
    }

    private static SceneSelectionContext OpenFacadeScene() =>
        new(IsOpen: true, PairTogether: true, GapActive: false)
        {
            Encounter = new EncounterIdentity(1, true, 1),
            OtherAgentId = Other,
            ActBudget = 2,
            ActsLanded = 1,
            BeatsInScene = 3,
            OpenActCode = "3b",
            ActKind = "facade",
            ActFinishAllowed = true,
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
                LocationPolicy: EncounterLocationPolicy.CurrentOnly,
                RouteRequired: false,
                MayRouteToPrivate: true,
                PrivacyFloor: 0m,
                OpenSceneLocationId: DramaFixtures.LivingRoom,
                CurrentLocationId: DramaFixtures.LivingRoom,
                RouteDestinationId: null,
                RouteCompletedAtStep: null,
                EncounterId: EncounterId.ForOpening(5, 1),
                MaterialChangeSeq: 0,
                Axes: new EncounterAxes(
                    EncounterSetting.Public,
                    EncounterExposure.Covered,
                    EncounterHusbandRole.Outsider,
                    EncounterTime.Brief,
                    EncounterOrigin.Spontaneous,
                    EncounterOtherManBand.One),
                MaterialContext: "living-room|Public/Covered/Outsider/Brief/Spontaneous/One|becky;dean||table",
                FinishPolicy: EncounterFinishPolicy.AllActiveMenMustFinish,
                AllowPartialDepartureContinuation: true,
                Disposition: EncounterDisposition.Active),
        };

    private static IReadOnlyList<LocationDefinition> LocationsWithCover()
    {
        var zone = new CoverZone(
            "bar",
            "The bar",
            "bar",
            "waist",
            "opaque",
            "fixed",
            ["faces", "whole-body", "lap", "lower-body", "standing-grope"],
            "behind the bar",
            MaxCoveredParticipants: 2);

        return
        [
            new LocationDefinition(
                DramaFixtures.LivingRoom,
                "Living room",
                null,
                20m,
                [],
                "A long low room with the good sofa at one end.",
                UndressLimit: "none",
                Facilities: [],
                WalkIn: true,
                Surfaces: ["floor", "seat", "wall"],
                EncounterRisk: 20m,
                RiskNote: "Fixture public room.",
                CoverZones: [zone],
                Vantages: [new Vantage("husband-chair", "The chair", "chair", "seated", ["husband"], "the bar", "by the fire")],
                Sightlines: [new Sightline("chair-bar", "husband-chair", "bar", [], "partial", "the bar hides her hands")]),
            new LocationDefinition(
                DramaFixtures.Kitchen,
                "Kitchen",
                null,
                15m,
                [DramaFixtures.LivingRoom],
                "Bright, tiled, bottles in ranks on the counter.",
                UndressLimit: "none",
                Facilities: ["water"],
                WalkIn: true,
                Surfaces: ["counter", "floor", "wall"],
                EncounterRisk: 25m,
                RiskNote: "Fixture shared kitchen."),
        ];
    }
}
