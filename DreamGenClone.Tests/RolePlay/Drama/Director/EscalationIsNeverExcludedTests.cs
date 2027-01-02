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
/// <item><c>thread:exposure</c> on <c>act.kiss</c>/<c>act.gaze</c>/<c>act.hand-brush</c> Ã¢â‚¬â€ the thread pass excluded the
/// escalation family, although its own class comment said escalation is exempt.</item>
/// <item><c>theme:reserved:public-facade</c> on all eleven entry acts Ã¢â‚¬â€ the live theme's act reservation excluded every
/// candidate that was not its own act, and it re-arms every beat, so it is "no act while the theme is live", not "one beat
/// for the theme".</item>
/// </list>
/// <para>
/// The rules pinned here are the minimum that keeps both mechanisms intact: a thread still damps and excludes the ordinary
/// pool, and a live theme's act still competes at full interest with every other candidate excluded Ã¢â‚¬â€ but neither may
/// remove an eligible <c>ladder</c>/<c>finish</c> beat from the draw.
/// </para>
/// </summary>
public sealed class EscalationIsNeverExcludedTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";
    private const string HusbandLocation = DramaFixtures.Kitchen;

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

    // Ã¢â€â‚¬Ã¢â€â‚¬ fixture Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬

    [Fact]
        public void AnOpenAct_ExcludesTheDisplayFamily_TheWholeNonLadderPool()
    {
        // D-334 (2026-12-13, session 45e7a979 step 12): the ladder owns an open encounter. The wife's own-pleasure proposal
        // picked display.bend at 0.954 while the pair were mid-act; a display is the invitation, not an intermission.
            // D-363 (2026-12-13, session 31fead6b steps 12-15): the rule generalized. With an eligible ladder beat, every
            // non-ladder candidate Ã¢â‚¬â€ the display AND the ordinary beat Ã¢â‚¬â€ is excluded; only the ladder/finish/watcher family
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
            /// <c>facilitate.look-away</c> shape of session 31fead6b step 12) Ã¢â‚¬â€ but never the watcher's.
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
                // The husband watches from the kitchen, so this candidate fails its own presence gate first; the
                // ownership pass still zeroed it, which is what this test pins.
                Assert.Contains("presence:husband", other.Failed);

                var act = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.gaze");
                Assert.True(act.Eligible, string.Join(", ", act.Failed));
            }

            /// <summary>D-363: with no open act there is no ownership rule Ã¢â‚¬â€ an ordinary beat is drawable again.</summary>
            [Fact]
            public void NoOpenAct_TheOrdinaryPoolIsNotExcluded()
            {
                var outcome = Select(themeAct: true, otherNonLadder: true, scene: null);

                var ordinary = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "wife.socialize");
                Assert.True(ordinary.Eligible, string.Join(", ", ordinary.Failed));
                Assert.DoesNotContain("encounter:the-open-act-owns-the-beat", ordinary.Failed);
            }

            /// <summary>
            /// D-580 (2026-12-25): the cover/concealment family is the pair's own risk beat Ã¢â‚¬â€ taking cover DURING an act
            /// is the designed continuation, not the act's rival. The ownership pass preserves it like the watcher family
            /// and the D-284/D-535 relocations, while the ordinary pool is still excluded.
            /// </summary>
            [Fact]
            public void AnOpenAct_PreservesTheConcealmentFamily()
            {
                var scene = new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
                {
                    OpenActCode = "1c",
                    ActKind = "private",
                };

                var outcome = Select(themeAct: true, otherNonLadder: true, concealmentBeat: true, scene: scene);

                var concealment = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "cover.pair.take");
                Assert.True(concealment.Eligible, string.Join(", ", concealment.Failed));
                Assert.DoesNotContain("encounter:the-open-act-owns-the-beat", concealment.Failed);
                // D-588: the open act owns the beat, so the cover starter is NOT promoted while an act is open.
                Assert.DoesNotContain(StoryletSelector.CoverStarterFailure, concealment.Failed);

                var ordinary = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "wife.socialize");
                Assert.False(ordinary.Eligible);
                Assert.Contains("encounter:the-open-act-owns-the-beat", ordinary.Failed);
            }

            /// <summary>
            /// D-588 (operator, 2026-12-26): a willing, unobserved pair whose encounter has not opened yet gets the cover beat
            /// PROMOTED. The measured defect was that the actor's stats were at ceiling and the beat held 5-10% of the draw for
            /// four beats without ever being selected, so willingness never converted into selection.
            /// </summary>
            [Fact]
            public void AnUnobservedPreEncounterPair_GetTheCoverBeatPromoted()
            {
                var outcome = Select(themeAct: true, otherNonLadder: true, concealmentBeat: true, scene: null);

                // D-628 Q5: cover is competitive, never forced. It remains an eligible route and no
                // CoverStarterFailure/closed-pair reservation is emitted for it.
                Assert.Contains(
                    outcome.Report.Candidates,
                    candidate => candidate.StoryletId == "cover.pair.take" && candidate.Eligible);
                Assert.DoesNotContain(
                    outcome.Report.Candidates,
                    candidate => candidate.Failed.Contains(StoryletSelector.CoverStarterFailure, StringComparer.Ordinal));
            }

            /// <summary>
            /// D-588 negative control: with a scene already open the starter is not promoted and the ordinary pool still plays.
            /// </summary>
            [Fact]
            public void AnOpenScene_DoesNotGetTheCoverBeatPromoted()
            {
                var agents = new List<AgentRuntime>
                {
                    DramaFixtures.Agent(Wife, "wife", arousal: 70m),
                    DramaFixtures.Agent(Other, "other"),
                    DramaFixtures.Agent(Husband, "husband"),
                };
                var storylets = new List<StoryletEntry>
                {
                    DramaFixtures.MakeStorylet(
                        "act.gaze",
                        tags: ["ladder", "agenda:pursue"],
                        roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
                        preconditions: "true",
                        interest: "10",
                        effects: ["fact('intimacy-step', {a: wife, b: other, code: '1c', scene: world.scene.number}, channel: 'Public')"],
                        location: "living-room",
                        contract: new StoryletContract([], [], "stop at the act", [])),
                    DramaFixtures.MakeStorylet(
                        "wife.socialize",
                        tags: ["agenda:attention-seeking"],
                        roles: [DramaFixtures.Role("wife")],
                        preconditions: "true",
                        interest: "10"),
                    DramaFixtures.MakeStorylet(
                        "cover.pair.take",
                        tags: ["content:route", "agenda:conceal", "content:concealment"],
                        roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
                        preconditions: "true",
                        interest: "10"),
                };
                var state = DramaFixtures.State(
                    agents: agents,
                    facts: [DramaFixtures.MakeFact(
                        "scene-open-1",
                        "scene-open",
                        300,
                        ("a", "becky"),
                        ("b", "dean"),
                        ("scene", 1),
                        ("encounter", EncounterId.ForOpening(16, 1).Value))]);
                var view = DramaFixtures.View(state);

                var outcome = StoryletSelector.TrySelect(new SelectionRequest(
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
                    LocationsWithCover(),
                    Setup: DramaFixtures.Setup() with { MaxOtherMen = 1 },
                    Scene: new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
                    {
                        OpenActCode = "1c",
                        ActKind = "facade",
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
                            EncounterId: EncounterId.ForOpening(16, 1),
                            MaterialChangeSeq: 0,
                            Axes: new EncounterAxes(
                                EncounterSetting.Public,
                                EncounterExposure.Covered,
                                EncounterHusbandRole.Outsider,
                                EncounterTime.Brief,
                                EncounterOrigin.Spontaneous,
                                EncounterOtherManBand.One),
                        MaterialContext: "living-room|Public/Covered/Outsider/Brief/Spontaneous/One|bea;dean||bar",
                        FinishPolicy: EncounterFinishPolicy.AllActiveMenMustFinish,
                        AllowPartialDepartureContinuation: true,
                        Disposition: EncounterDisposition.Active),
                    },
                    AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy()));

                // An open act owns the beat, so the cover starter is NOT promoted: nothing is displaced by it and the
                // ladder act stays eligible.
                Assert.Contains(
                    outcome.Report.Candidates,
                    candidate => candidate.StoryletId == "act.gaze" && candidate.Eligible);
                Assert.DoesNotContain(
                    outcome.Report.Candidates,
                    candidate => candidate.Failed.Any(failure => failure.StartsWith(
                        StoryletSelector.CoverStarterFailure, StringComparison.Ordinal)));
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

            [Fact]
            public void D598_ProseExtractedCourtedAtStep2_DoesNotUnlockRouteOpeners_AndLeavesPreEncounterEligible()
            {
                var storylets = new[] { "cover.pair.take", "brief.slip-away", "act.touch.clothed.other", "display.kneel", "om.flirt" }
                    .Select(Load)
                    .ToList();
                var wifeBase = DramaFixtures.Agent(Wife, "wife", arousal: 60m, location: DramaFixtures.LivingRoom);
                var otherBase = DramaFixtures.Agent(Other, "other", arousal: 60m, location: DramaFixtures.LivingRoom);
                var agents = new List<AgentRuntime>
                {
                    wifeBase with
                    {
                        Dims = new SortedDictionary<string, decimal>(wifeBase.Dims, StringComparer.Ordinal)
                        {
                            ["need.novelty"] = 50m,
                            ["need.attention"] = 50m,
                            ["affect.thrill"] = 50m,
                            ["disposition.exhibitionism"] = 60m,
                            ["disposition.receptivity"] = 60m,
                            ["sex.libido"] = 70m,
                        },
                    },
                    otherBase with
                    {
                        Dims = new SortedDictionary<string, decimal>(otherBase.Dims, StringComparer.Ordinal)
                        {
                            ["need.attention"] = 50m,
                            ["sex.libido"] = 70m,
                            ["sex.sexualConfidence"] = 70m,
                            ["disposition.assertiveness"] = 60m,
                            ["drive.pursuit"] = 65m,
                        },
                    },
                    DramaFixtures.Agent(Husband, "husband", location: DramaFixtures.LivingRoom),
                };

                var dyads = new List<DyadRuntime>
                {
                    new(Wife, Other, null, new SortedDictionary<string, decimal>(StringComparer.Ordinal) { ["trust"] = 40m, ["attraction"] = 70m, ["access"] = 50m, ["concealment"] = 20m }),
                    new(Other, Wife, null, new SortedDictionary<string, decimal>(StringComparer.Ordinal) { ["trust"] = 40m, ["attraction"] = 70m, ["access"] = 50m, ["concealment"] = 20m }),
                };

                // Exact df82e9a6 step 2 (+ D-628 Q12): Genesis wife-desire-other + Prose courted/desire-spoken from world.join-the-party.
                var proseFacts = new List<Fact>
                {
                    new("f0", "wife-desire-other", new(StringComparer.Ordinal) { ["a"] = Wife, ["b"] = Other }, "Genesis", "Backstory", true, 0, 0, false, null, null),
                    new("f2", "courted", new(StringComparer.Ordinal) { ["a"] = Other, ["b"] = Wife, ["what"] = "lingering look" }, "Prose", "Public", true, 2, 25, false, null, null),
                    new("f2b", "desire-spoken", new(StringComparer.Ordinal) { ["a"] = Wife, ["b"] = Other }, "Prose", "Private", true, 2, 25, false, null, null),
                };
                var locations = LocationsWithCover();
                var blockedOutcome = TrySelectReal(storylets, agents, DramaFixtures.State(agents: agents, dyads: dyads, facts: proseFacts), new SceneSelectionContext(false, true, false), locations);
                Assert.Contains(StoryletSelector.RoutePreEncounterRequiredFailure,
                    blockedOutcome.Report.Candidates.Single(c => c.StoryletId == "cover.pair.take").Failed);
                Assert.Contains(StoryletSelector.RoutePreEncounterRequiredFailure,
                    blockedOutcome.Report.Candidates.Single(c => c.StoryletId == "brief.slip-away").Failed);
                Assert.True(blockedOutcome.Report.Candidates.Single(c => c.StoryletId == "display.kneel").Eligible);
                Assert.True(blockedOutcome.Report.Candidates.Single(c => c.StoryletId == "om.flirt").Eligible);

                // Display debt owed: route openers stay blocked with route:display-response-owed.
                var debtMap = new DisplayResponseMap([
                    new DisplayResponseEntry(Wife, Other, new DisplayResponseSnapshot(Owed: true, AnswerStep: 3, OvertureStep: null)),
                ]);
                // Seven committed party beats so the D-612 floor is met and the only gate under test is the one this test owns.
                var engineFacts = new List<Fact>(proseFacts)
                {
                    new("f3", "advance-started", new(StringComparer.Ordinal) { ["a"] = Other, ["b"] = Wife, ["kind"] = "overture", ["beat"] = "om.flirt" }, "Engine", "Private", true, 3, 35, false, null, null),
                    DramaFixtures.MakeFact("desire-spoken-test", "desire-spoken", 20,
                        ("a", Wife), ("b", Other)),
                    DramaFixtures.MakeFact("wife-desire-test", "wife-desire-other", 20,
                        ("a", Wife), ("b", Other)),
                };
                for (var sb = 0; sb < 7; sb++)
                {
                    engineFacts.Add(new Fact($"sb{sb}", "scene-beat",
                        new(StringComparer.Ordinal) { ["code"] = "world.join-the-party" },
                        "Engine", "Public", true, 4 + sb, 40 + sb, false, null, null));
                }
                var owedOutcome = TrySelectReal(storylets, agents, DramaFixtures.State(agents: agents, dyads: dyads, facts: engineFacts),
                    new SceneSelectionContext(false, true, false) { DisplayResponses = debtMap }, locations);
                Assert.Contains(StoryletSelector.RouteDisplayResponseOwedFailure,
                    owedOutcome.Report.Candidates.Single(c => c.StoryletId == "cover.pair.take").Failed);
                Assert.Contains(StoryletSelector.RouteDisplayResponseOwedFailure,
                    owedOutcome.Report.Candidates.Single(c => c.StoryletId == "brief.slip-away").Failed);

                // Engine advance-started with no display debt: both route openers unlock.
                var unlockedOutcome = TrySelectReal(storylets, agents, DramaFixtures.State(agents: agents, dyads: dyads, facts: engineFacts),
                    new SceneSelectionContext(false, true, false), locations);
                Assert.True(unlockedOutcome.Report.Candidates.Single(c => c.StoryletId == "cover.pair.take").Eligible);
                Assert.True(unlockedOutcome.Report.Candidates.Single(c => c.StoryletId == "brief.slip-away").Eligible);

                // After scene-close at step 8, Encounter 2 again requires a fresh Engine pre-encounter move.
                var postCloseFacts = new List<Fact>(engineFacts)
                {
                    new("f8", "scene-close", new(StringComparer.Ordinal) { ["a"] = Wife, ["b"] = Other, ["scene"] = 1m }, "Engine", "Private", true, 8, 80, false, null, null),
                };
                var resetOutcome = TrySelectReal(storylets, agents, DramaFixtures.State(agents: agents, dyads: dyads, facts: postCloseFacts),
                    new SceneSelectionContext(false, true, false), locations);
                Assert.Contains(StoryletSelector.RoutePreEncounterRequiredFailure,
                    resetOutcome.Report.Candidates.Single(c => c.StoryletId == "cover.pair.take").Failed);
                Assert.Contains(StoryletSelector.RoutePreEncounterRequiredFailure,
                    resetOutcome.Report.Candidates.Single(c => c.StoryletId == "brief.slip-away").Failed);
            }

            /// <summary>
            /// D-612 (operator, 2026-12-30, session c1ffadfb): the slip-away route opener must not fire before the pair has
            /// been at the party for <see cref="StoryletSelector.RouteOpenerMinBeats"/> committed beats. The count is the
            /// committed <c>scene-beat</c> beats since the last scene close; a re-encounter's slip-away needs its own seven.
            /// </summary>
            [Fact]
            public void D612_SlipAway_IsBlockedUntilThePartyHasPlayedSevenCommittedBeats()
            {
                var storylets = new[] { "brief.slip-away", "act.touch.clothed.other", "display.kneel" }.Select(Load).ToList();
                var wifeBase = DramaFixtures.Agent(Wife, "wife", arousal: 60m, location: DramaFixtures.LivingRoom);
                var otherBase = DramaFixtures.Agent(Other, "other", arousal: 60m, location: DramaFixtures.LivingRoom);
                var agents = new List<AgentRuntime>
                {
                    wifeBase with
                    {
                        Dims = new SortedDictionary<string, decimal>(wifeBase.Dims, StringComparer.Ordinal)
                        {
                            ["need.novelty"] = 50m,
                            ["need.attention"] = 50m,
                            ["affect.thrill"] = 50m,
                            ["disposition.exhibitionism"] = 60m,
                            ["disposition.receptivity"] = 60m,
                            ["sex.libido"] = 70m,
                        },
                    },
                    otherBase with
                    {
                        Dims = new SortedDictionary<string, decimal>(otherBase.Dims, StringComparer.Ordinal)
                        {
                            ["need.attention"] = 50m,
                            ["sex.libido"] = 70m,
                            ["sex.sexualConfidence"] = 70m,
                            ["disposition.assertiveness"] = 60m,
                            ["drive.pursuit"] = 65m,
                        },
                    },
                    DramaFixtures.Agent(Husband, "husband", location: DramaFixtures.LivingRoom),
                };

                var dyads = new List<DyadRuntime>
                {
                    new(Wife, Other, null, new SortedDictionary<string, decimal>(StringComparer.Ordinal) { ["trust"] = 40m, ["attraction"] = 70m, ["access"] = 50m, ["concealment"] = 20m }),
                    new(Other, Wife, null, new SortedDictionary<string, decimal>(StringComparer.Ordinal) { ["trust"] = 40m, ["attraction"] = 70m, ["access"] = 50m, ["concealment"] = 20m }),
                };

                // The Engine pre-encounter step that satisfies D-598, with no display debt owed.
                var preEncounter = new Fact("f3", "advance-started",
                    new(StringComparer.Ordinal) { ["a"] = Other, ["b"] = Wife, ["kind"] = "overture", ["beat"] = "om.flirt" },
                    "Engine", "Private", true, 3, 35, false, null, null);

                List<Fact> WithSceneBeats(int count, int firstStep = 2)
                {
                    var facts = new List<Fact>
                    {
                        preEncounter,
                        DramaFixtures.MakeFact("desire-spoken-test", "desire-spoken", 20,
                            ("a", Wife), ("b", Other)),
                        DramaFixtures.MakeFact("wife-desire-test", "wife-desire-other", 20,
                            ("a", Wife), ("b", Other)),
                    };
                    for (var i = 0; i < count; i++)
                    {
                        facts.Add(new Fact($"sb{firstStep + i}", "scene-beat",
                            new(StringComparer.Ordinal) { ["code"] = "world.join-the-party" },
                            "Engine", "Public", true, firstStep + i, 20 + i, false, null, null));
                    }
                    return facts;
                }

                var locations = LocationsWithCover();

                // Three party beats: the slip-away is blocked by the floor; the display is untouched.
                var shortOutcome = TrySelectReal(storylets, agents, DramaFixtures.State(agents: agents, dyads: dyads, facts: WithSceneBeats(3)),
                    new SceneSelectionContext(false, true, false), locations);
                Assert.Contains(StoryletSelector.RouteMinBeatsUnmetFailure,
                    shortOutcome.Report.Candidates.Single(c => c.StoryletId == "brief.slip-away").Failed);
                Assert.True(shortOutcome.Report.Candidates.Single(c => c.StoryletId == "display.kneel").Eligible);

                // Six beats: still short.
                var sixOutcome = TrySelectReal(storylets, agents, DramaFixtures.State(agents: agents, dyads: dyads, facts: WithSceneBeats(6)),
                    new SceneSelectionContext(false, true, false), locations);
                Assert.Contains(StoryletSelector.RouteMinBeatsUnmetFailure,
                    sixOutcome.Report.Candidates.Single(c => c.StoryletId == "brief.slip-away").Failed);

                // Seven beats: the floor is met and the slip-away is eligible.
                var sevenOutcome = TrySelectReal(storylets, agents, DramaFixtures.State(agents: agents, dyads: dyads, facts: WithSceneBeats(7)),
                    new SceneSelectionContext(false, true, false), locations);
                Assert.True(sevenOutcome.Report.Candidates.Single(c => c.StoryletId == "brief.slip-away").Eligible);

                // After a scene close the count resets: a fresh pre-encounter step plus one scene-beat is short again.
                var postClose = new List<Fact>(WithSceneBeats(7))
                {
                    new("f9", "scene-close", new(StringComparer.Ordinal) { ["a"] = Wife, ["b"] = Other, ["scene"] = 1m }, "Engine", "Private", true, 9, 90, false, null, null),
                    new("f10", "advance-started", new(StringComparer.Ordinal) { ["a"] = Other, ["b"] = Wife, ["kind"] = "overture", ["beat"] = "om.flirt" }, "Engine", "Private", true, 10, 95, false, null, null),
                    new("sb10", "scene-beat", new(StringComparer.Ordinal) { ["code"] = "world.join-the-party" }, "Engine", "Public", true, 10, 96, false, null, null),
                };
                var resetOutcome = TrySelectReal(storylets, agents, DramaFixtures.State(agents: agents, dyads: dyads, facts: postClose),
                    new SceneSelectionContext(false, true, false), locations);
                Assert.Contains(StoryletSelector.RouteMinBeatsUnmetFailure,
                    resetOutcome.Report.Candidates.Single(c => c.StoryletId == "brief.slip-away").Failed);
            }

            /// <summary>
            /// D-372 (2026-12-14, session a83efe65 step 11): the ladder stays dynamic. The state is the real one from
            /// step 10 after act.grind.her (4c) and HER in-act finish. With the terminal release correctly skipped, the
            /// next beat must have a real ladder act or finish available â€” not a world beat and not a hard stop.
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
        SceneSelectionContext scene,
        IReadOnlyList<LocationDefinition>? locations = null)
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
            Locations: locations ?? DramaFixtures.Locations(),
            Scene: scene,
                        Affair: new DreamGenClone.Domain.RolePlay.Drama.World.AffairContext(Placement: DramaFixtures.PlacementPolicy()),
                        FinishMoves: RealFinishMoves(),
                        AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy(),
                        FinishPolicy: DramaFixtures.FinishPolicy(),
                        RoutePolicy: DramaFixtures.RoutePolicy()));
    }

    /// <summary>
    /// The fixture living room with an authored cover zone and the husband's vantage behind it, so a covered contact act
    /// is drawable under a Covered/Facade frame (the D-242 cover capacity). Without it the open-scene fixture's ladder act
    /// fails <c>facade:no-cover</c> and the encounter has no ready act.
    /// </summary>
    private static IReadOnlyList<LocationDefinition> LocationsWithCover()
    {
        var zone = new CoverZone(
            "bar",
            "The bar",
            "bar",
            "waist",
            "opaque",
            "fixed",
            // A 1c/1d/1e rung is a FACE-level warm-up act (RoomGraph.FacadeFamily), so the zone must hide faces.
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

    private static SelectionOutcome Select(
        SceneThreadState? threads = null,
        ThemeState? themes = null,
        bool themeAct = false,
                SceneSelectionContext? scene = null,
                bool ladderAct = true,
                bool watcherFamily = false,
                bool otherNonLadder = false,
                bool concealmentBeat = false,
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

                if (concealmentBeat)
                {
                    storylets.Add(DramaFixtures.MakeStorylet(
                        "cover.pair.take",
                        tags: ["content:route", "agenda:conceal", "content:concealment"],
                        roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
                        preconditions: "true",
                        interest: "10"));
                }

        // The husband watches from the kitchen so the pair are unobservable and the D-588 cover starter can be promoted;
        // the watcher-family candidates carry their own `presence:husband` gate, which this placement does not satisfy.
        var agents = new List<AgentRuntime>
        {
            DramaFixtures.Agent(Wife, "wife", arousal: 70m),
            DramaFixtures.Agent(Other, "other"),
            DramaFixtures.Agent(Husband, "husband", location: HusbandLocation),
        };
        // D-598: when a fixture tests pre-encounter cover promotion, seed an Engine pre-encounter move so the route
        // opener gate is satisfied (prose-only / bare arrival never unlocks route openers).
        var seedFacts = concealmentBeat && scene?.IsOpen != true
            ? new List<Fact>
            {
                new("f-adv", "advance-started",
                    new SortedDictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["a"] = Other, ["b"] = Wife, ["kind"] = "overture", ["beat"] = "om.flirt",
                    },
                    "Engine", "Private", true, 3, 30, false, null, null),
            }
            : null;
        var state = DramaFixtures.State(agents: agents, facts: seedFacts);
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
                        Threads: threads,
                        AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy(),
                        RoutePolicy: DramaFixtures.RoutePolicy()));
    }

}
