using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// THE LADDER IS THE SPINE (2026-11-29): two selector passes could each exclude an ELIGIBLE act, and between them they
/// starved the act chain for a whole night.
/// <para>
/// Measured in session <c>368f2886-64bc-4c7d-9952-2dfbc1d0131b</c> (40 beats, The Party, seed 51): all 29 act candidates
/// were evaluated on every beat, were eligible on one beat, and were **drawable on none**. The journal's own failure
/// strings name the two passes below:
/// </para>
/// <list type="bullet">
/// <item><c>thread:exposure</c> on <c>act.kiss</c>/<c>act.gaze</c>/<c>act.hand-brush</c> â€” the thread pass excluded the
/// escalation family, although its own class comment said escalation is exempt.</item>
/// <item><c>theme:reserved:public-facade</c> on all eleven entry acts â€” the live theme's act reservation excluded every
/// candidate that was not its own act, and it re-arms every beat, so it is "no act while the theme is live", not "one beat
/// for the theme".</item>
/// </list>
/// <para>
/// The rules pinned here are the minimum that keeps both mechanisms intact: a thread still damps and excludes the ordinary
/// pool, and a live theme's act still competes at full interest with every other candidate excluded â€” but neither may
/// remove an eligible <c>ladder</c>/<c>finish</c> beat from the draw.
/// </para>
/// </summary>
public sealed class EscalationIsNeverExcludedTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";

    /// <summary>With no scene open, a live thread of another kind must not exclude an eligible act (it may still exclude the ordinary pool).</summary>
    [Fact]
    public void ALiveSceneThread_NeverExcludesAnEligibleAct()
    {
        var outcome = Select(
            threads: new SceneThreadState(
                new LiveSceneThread("exposure", 1, Wife, Other, null, StartedAtStep: 2, BeatsInThread: 2),
                EndReason: null));

        var act = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.gaze");
        Assert.True(act.Eligible, $"the act must survive the thread: [{string.Join(", ", act.Failed)}]");
        Assert.DoesNotContain(SceneThread.MismatchFailurePrefix + "exposure", act.Failed);
        Assert.True(act.Salience > 0m, "an eligible act must be drawable, not merely admitted");

        // The ordinary pool is still the thread's to exclude: that is what the pass is for.
        var ordinary = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "wife.socialize");
        Assert.False(ordinary.Eligible);
        Assert.Contains(SceneThread.MismatchFailurePrefix + "exposure", ordinary.Failed);
    }

    /// <summary>
    /// With no scene open, a live theme's reservation must not exclude an eligible act. The theme's own act still keeps
    /// the beat's other candidates out, and it is still the reason the reservation is recorded.
    /// </summary>
    [Fact]
    public void ALiveThemeReservation_NeverExcludesAnEligibleAct()
    {
        var themes = new ThemeState(
            [
                new LiveTheme("public-facade", ThemeSlot.Dominant, "scene-transforming", IgnitedStep: 2, Stage: "spark", LastStageStep: 2),
            ],
            new SortedDictionary<string, int>(StringComparer.Ordinal),
            [],
            StepIndex: 8);

        var outcome = Select(
            themes: themes,
            themeAct: true,
            displayWritesFact: false,
            // The display is a public-facade act; the shape gate makes it eligible only in a facade scene (Quick).
            scene: new SceneSelectionContext(IsOpen: false, PairTogether: true, GapActive: false) { ActKind = "facade" });

        var act = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.gaze");
        Assert.True(act.Eligible, $"the act must survive the theme reservation: [{string.Join(", ", act.Failed)}]");
        Assert.DoesNotContain(ThemeArc.ReservedFailure("public-facade"), act.Failed);
        Assert.True(act.Salience > 0m, "an eligible act must be drawable, not merely admitted");

        var ordinary = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "wife.socialize");
        Assert.True(ordinary.Eligible);
        Assert.DoesNotContain(ThemeArc.ReservedFailure("public-facade"), ordinary.Failed);

                // D-180: the reservation reserves the ACT SLOT, not the whole beat. The non-ladder display stays eligible;
                        // what the reservation takes is the reserved act slot, not the ordinary pool.
                        var themeAct = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "display.kneel");
                        Assert.True(themeAct.Eligible, string.Join(", ", themeAct.Failed));
                        Assert.DoesNotContain(ThemeArc.ReservedFailure("public-facade"), themeAct.Failed);
    }

    // â”€â”€ fixture â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
        public void AnOpenAct_ExcludesTheDisplayFamily_TheWholeNonLadderPool()
    {
        // D-334 (2026-12-13, session 45e7a979 step 12): the ladder owns an open encounter. The wife's own-pleasure proposal
        // picked display.bend at 0.954 while the pair were mid-act; a display is the invitation, not an intermission.
            // D-363 (2026-12-13, session 31fead6b steps 12-15): the rule generalized. With an eligible ladder beat, every
            // non-ladder candidate â€” the display AND the ordinary beat â€” is excluded; only the ladder/finish/watcher family
            // stays. The older per-family rule's "a non-display beat must remain drawable" is superseded.
        var scene = new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
        {
            OpenActCode = "1c",
                ActKind = "private",
        };

        var outcome = Select(themeAct: true, displayWritesFact: true, scene: scene);

        var display = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "display.kneel");
        Assert.False(display.Eligible);
        Assert.Contains(StoryletSelector.DisplayInEncounterFailure, display.Failed);
            Assert.DoesNotContain("facade:no-cover", display.Failed);

            var ordinary = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "wife.socialize");
            Assert.False(ordinary.Eligible);
            Assert.Contains("encounter:the-open-act-owns-the-beat", ordinary.Failed);

            var act = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.gaze");
            Assert.True(act.Eligible, string.Join(", ", act.Failed));
        }

        /// <summary>
            /// D-363: the watcher's own response/hiding family is the one non-ladder family the open encounter keeps. The rule
            /// excludes every OTHER non-ladder candidate, including the faction beat that used to slip through (the
            /// <c>facilitate.look-away</c> shape of session 31fead6b step 12) â€” but never the watcher's.
            /// </summary>
            [Fact]
            public void AnOpenAct_KeepsTheWatcherFamily_AndExcludesTheRestOfThePool()
            {
                var scene = new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
        {
                    OpenActCode = "1c",
                    ActKind = "private",
                };

                var outcome = Select(themeAct: true, watcherFamily: true, otherNonLadder: true, scene: scene);

                foreach (var id in new[] { "watch.join", "conceal.watcher.follow" })
                {
                    var kept = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == id);
                    Assert.DoesNotContain("encounter:the-open-act-owns-the-beat", kept.Failed);
                }

                var other = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "world.facilitate-look-away");
                Assert.False(other.Eligible);
                Assert.Contains("encounter:the-open-act-owns-the-beat", other.Failed);

                var act = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.gaze");
                Assert.True(act.Eligible, string.Join(", ", act.Failed));
            }

            /// <summary>D-363: with no open act there is no ownership rule â€” an ordinary beat is drawable again.</summary>
            [Fact]
            public void NoOpenAct_TheOrdinaryPoolIsNotExcluded()
            {
                var outcome = Select(themeAct: true, otherNonLadder: true, scene: null);

                var ordinary = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "wife.socialize");
                Assert.True(ordinary.Eligible, string.Join(", ", ordinary.Failed));
                Assert.DoesNotContain("encounter:the-open-act-owns-the-beat", ordinary.Failed);
            }

            /// <summary>
            /// D-372 (2026-12-14, session a83efe65 step 11): the old "does not empty the pool" fallback let a world beat
            /// take the encounter's beat after a bad state transition. That is superseded. A watcher's own beat does not
            /// count as an act either: with no eligible ladder act or finish, the open encounter must fail explicitly.
            /// </summary>
            [Fact]
            public void AnOpenAct_WithNoEligibleLadderBeat_OrFinish_FailsExplicitly()
            {
                var scene = new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
                {
                    OpenActCode = "1c",
                    ActKind = "private",
                    ActBudget = 8,
                    ActsLanded = 3,
                };

                var ex = Assert.Throws<DramaConfigurationException>(
                    () => Select(ladderAct: false, themeAct: true, otherNonLadder: true, scene: scene));

                Assert.Equal("DRAMA-SEL-002", ex.Code);
                Assert.Contains(StoryletSelector.OpenEncounterNoActFailure, ex.Message, StringComparison.Ordinal);
                Assert.Contains("act '1c'", ex.Message, StringComparison.Ordinal);
                Assert.Contains("3/8", ex.Message, StringComparison.Ordinal);
            }

            /// <summary>
            /// D-374 (2026-12-14, session 4f7e9d76 step 13): 8g is the top rung. The next beat must be the finish,
            /// even though the act budget still has units left.
            /// </summary>
            [Fact]
            public void AtTheTopRung_TheFinishOwnsTheBeat_AndNoWorldBeatDoes()
            {
                var ids = new[]
                {
                    "act.oral.her", "act.oral.him", "act.penetrative.lap",
                    "act.penetrative.pounding", "finish.him", "finish.her",
                    "wife.socialize",
                };
                var storylets = ids.Select(Load).ToList();
                var facts = new List<Fact>
                {
                    DramaFixtures.MakeFact("open", "scene-open", args:
                        [("a", (object)Wife), ("b", (object)Other), ("scene", (object)1m)]),
                    DramaFixtures.MakeFact("act-8g", "intimacy-step", args:
                        [("a", (object)Wife), ("b", (object)Other), ("code", (object)"8g"), ("scene", (object)1m)]),
                };
                var wife = DramaFixtures.Agent(Wife, "wife", arousal: 100m, location: DramaFixtures.Garden);
                var other = DramaFixtures.Agent(Other, "other", arousal: 60m, location: DramaFixtures.Garden);
                var agents = new List<AgentRuntime>
                {
                    wife with
                    {
                        Dims = new SortedDictionary<string, decimal>(wife.Dims, StringComparer.Ordinal)
                        {
                            ["disposition.boundaryFirmness"] = 0.58m,
                            ["disposition.conscience"] = 73.79m,
                            ["affect.thrill"] = 78m,
                        },
                    },
                    other,
                    DramaFixtures.Agent(Husband, "husband", location: DramaFixtures.LivingRoom),
                };
                var state = DramaFixtures.State(agents: agents, facts: facts);
                var scene = new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
                {
                    Encounter = new EncounterIdentity(1, true, 1),
                    OpenActCode = "8g",
                    ActKind = "brief",
                    ActBudget = 8,
                    ActsLanded = 6,
                    BeatsInScene = 6,
                    LadderDepth = 8,
                    FinishPending = true,
                };

                var outcome = TrySelectReal(storylets, agents, state, scene);

                var report = string.Join(
                    " | ",
                    outcome.Report.Candidates.Select(candidate =>
                        $"{candidate.StoryletId}:{candidate.Eligible}:{string.Join(",", candidate.Failed)}"));
                Assert.True(outcome.Result is not null, report);
                Assert.Equal("finish.him", outcome.Result!.Storylet.Id);
                Assert.DoesNotContain("world", outcome.Result.Storylet.Id, StringComparison.Ordinal);
            }

            /// <summary>
            /// D-372 (2026-12-14, session a83efe65 step 11): the ladder stays dynamic. The state is the real one from
            /// step 10 after act.grind.her (4c) and HER in-act finish. With the terminal release correctly skipped, the
            /// next beat must have a real ladder act or finish available — not a world beat and not a hard stop.
            /// </summary>
            [Fact]
            public void AfterHerInActFinish_TheRealStateStillHasALadderActOrFinish()
            {
                var ids = new[]
                {
                    "act.oral.her", "act.oral.him", "act.oral.mutual",
                    "act.penetrative.lap", "act.penetrative.missionary",
                    "finish.him", "finish.her",
                    "wife.socialize",
                };
                var storylets = ids.Select(Load).ToList();
                var facts = new List<Fact>
                {
                    DramaFixtures.MakeFact("open", "scene-open", args:
                        [("a", (object)Wife), ("b", (object)Other), ("scene", (object)1m)]),
                    DramaFixtures.MakeFact("act-4c", "intimacy-step", args:
                        [("a", (object)Wife), ("b", (object)Other), ("code", (object)"4c"), ("scene", (object)1m)]),
                };
                var wife = DramaFixtures.Agent(Wife, "wife", arousal: 47.31m, location: DramaFixtures.Garden);
                var other = DramaFixtures.Agent(Other, "other", arousal: 35.73m, location: DramaFixtures.Garden);
                var agents = new List<AgentRuntime>
                {
                    // The state at the end of act.grind.her when the terminal release is NOT applied to her in-act
                    // climax. With the old release, her 47.31 -> 32.96 and his 35.73 -> 7.00 blocked every ladder act
                    // and finish.him (his intention requires >= 10). Lower rungs are D-361 `ladder:down`; the immediate
                    // 4c is `ladder:repeat`, so the real finish must be available instead.
                    wife with
                    {
                        Dims = new SortedDictionary<string, decimal>(wife.Dims, StringComparer.Ordinal)
                        {
                            ["disposition.boundaryFirmness"] = 0.58m,
                            ["disposition.conscience"] = 73.79m,
                            ["affect.thrill"] = 52m,
                        },
                    },
                    other with
                    {
                        Dims = new SortedDictionary<string, decimal>(other.Dims, StringComparer.Ordinal)
                        {
                            ["disposition.assertiveness"] = 50m,
                        },
                    },
                    DramaFixtures.Agent(Husband, "husband", location: DramaFixtures.LivingRoom),
                };
                var state = DramaFixtures.State(agents: agents, facts: facts);
                var scene = new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
                {
                    Encounter = new EncounterIdentity(1, true, 1),
                    OpenActCode = "4c",
                    ActKind = "brief",
                    ActBudget = 8,
                    ActsLanded = 3,
                    BeatsInScene = 3,
                    LadderDepth = 4,
                    FinishPending = false,
                };

                var outcome = TrySelectReal(storylets, agents, state, scene);

                var report = string.Join(
                    " | ",
                    outcome.Report.Candidates.Select(candidate =>
                        $"{candidate.StoryletId}:{candidate.Eligible}:{string.Join(",", candidate.Failed)}:{candidate.IntentionStrength}"));
                Assert.True(outcome.Result is not null, report);
                Assert.DoesNotContain("world", outcome.Result!.Storylet.Id, StringComparison.Ordinal);
                // The ladder is dynamic: whichever real act or finish the state admits may take the beat. At this
                // post-grind state, finish.him is the eligible continuation (his 35.73 >= 10); the old release made it
                // 7.00 and produced the no-act/world-beat failure instead.
                Assert.Contains(
                    outcome.Report.Candidates,
                    candidate => candidate.Eligible && candidate.StoryletId == "finish.him");
                Assert.Contains(
                    outcome.Report.Candidates,
                    candidate => candidate.Eligible
                        && (candidate.StoryletId.StartsWith("act.", StringComparison.Ordinal)
                            || candidate.StoryletId.StartsWith("finish.", StringComparison.Ordinal)));
            }

    private static StoryletEntry Load(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return new StoryletEntry(
            entry.EntryId,
            1,
            Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson)));
    }

    private static IReadOnlyList<FinishMove> RealFinishMoves()
    {
        var moves = new List<FinishMove>();
        foreach (var listId in new[] { FinishVocabulary.HisListId, FinishVocabulary.HerListId })
        {
            var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Vocabulary", listId + ".md");
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
            var vocabulary = Assert.IsType<Vocabulary>(
                PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
            moves.AddRange(FinishVocabulary.Parse(vocabulary));
        }

        return moves;
    }

    private static SelectionOutcome TrySelectReal(
        IReadOnlyList<StoryletEntry> storylets,
        IReadOnlyList<AgentRuntime> agents,
        DramaState state,
        SceneSelectionContext scene)
    {
        var view = DramaFixtures.View(state);
        return StoryletSelector.TrySelect(new SelectionRequest(
            storylets,
            agents,
            IntentionCalculator.Compute(agents, storylets, view),
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            [],
            [],
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            PickedStoryletId: null,
            StepIndex: 11,
            SessionSeed: 42UL,
            SelectDrawIndex: 0,
            TiebreakDrawIndex: 0,
            Locations: DramaFixtures.Locations(),
            Scene: scene,
            FinishMoves: RealFinishMoves()));
    }

    private static SelectionOutcome Select(
        SceneThreadState? threads = null,
        ThemeState? themes = null,
        bool themeAct = false,
                SceneSelectionContext? scene = null,
                bool ladderAct = true,
                bool watcherFamily = false,
                bool otherNonLadder = false,
                bool displayWritesFact = false)
    {
        var act = DramaFixtures.MakeStorylet(
            "act.gaze",
            tags: ["ladder", "agenda:pursue"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            preconditions: "true",
            interest: "10",
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '1a', scene: world.scene.number})"],
            contract: new StoryletContract([], [], "stop at the act", []));

        var ordinary = DramaFixtures.MakeStorylet(
            "wife.socialize",
            tags: ["agenda:attention-seeking"],
            roles: [DramaFixtures.Role("wife")],
            preconditions: "true",
            interest: "10");

        var display = DramaFixtures.MakeStorylet(
            "display.kneel",
            tags: ["theme:public-facade", "agenda:display"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            preconditions: "true",
            interest: "10",
            // D-334: a display is recognised by the `displayed` effect it writes (DisplayFamilies reads it there), so the
                        // D-363 fixture carries the real shape. The baseline theme-reservation test leaves it off so its simple
                        // theme act keeps its original classification.
                        effects: displayWritesFact
                            ? ["fact('displayed', {a: wife, b: other, what: 'kneel', deniability: 'plain'})"]
                            : []);

        var storylets = new List<StoryletEntry>();
                if (ladderAct)
                {
                    storylets.Add(act);
                }

                storylets.Add(ordinary);
        if (themeAct)
        {
            storylets.Add(display);
        }

                if (watcherFamily)
                {
                    storylets.Add(DramaFixtures.MakeStorylet(
                        "watch.join",
                        tags: ["agenda:watch"],
                        roles: [DramaFixtures.Role("husband")],
                        preconditions: "true",
                        interest: "10"));
                    storylets.Add(DramaFixtures.MakeStorylet(
                        "conceal.watcher.follow",
                        tags: ["agenda:watch"],
                        roles: [DramaFixtures.Role("husband")],
                        preconditions: "true",
                        interest: "10"));
                }

                if (otherNonLadder)
                {
                    storylets.Add(DramaFixtures.MakeStorylet(
                        "world.facilitate-look-away",
                        tags: ["agenda:facilitate"],
                        roles: [DramaFixtures.Role("husband")],
                        preconditions: "true",
                        interest: "10"));
                }

        var agents = new List<AgentRuntime>
        {
            DramaFixtures.Agent(Wife, "wife", arousal: 70m),
            DramaFixtures.Agent(Other, "other"),
            DramaFixtures.Agent(Husband, "husband"),
        };
        var state = DramaFixtures.State(agents: agents);
        var view = DramaFixtures.View(state);

        return StoryletSelector.TrySelect(new SelectionRequest(
            storylets,
            agents,
            IntentionCalculator.Compute(agents, storylets, view),
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            Array.Empty<BoundaryRuleEntry>(),
            Array.Empty<TendencyBundleEntry>(),
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            PickedStoryletId: null,
            8,
            42UL,
            0,
            0,
            DramaFixtures.Locations(),
            // NO SCENE OPEN: this is the bootstrap case the night measured. The in-scene behaviour (the ladder excluded by
            // the theme, the thread holding its kind) is unchanged and covered by ThemeLivenessTests / SceneThreadTests.
            Scene: scene,
            Themes: themes,
            Threads: threads));
    }
}
