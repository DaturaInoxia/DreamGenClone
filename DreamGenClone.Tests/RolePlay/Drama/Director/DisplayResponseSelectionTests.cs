using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.RolePlay.Drama;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-508: after a taken display, every physical contact path is withheld until the other man's own overture. The test
/// covers both ladder contact and a non-ladder beat with an outcome-effect intimacy-step.
/// </summary>
public sealed class DisplayResponseSelectionTests
{
    [Fact]
    public void RecordedStep4Shape_TheRoundAndTheDebtLeaveTheOtherMansOverture()
    {
        var storylets = new[]
        {
            Act("act.grind.through-cloth.other.hesitant"),
            Overture("om.flirt"),
            HusbandNotice("discovery.someone-notices.suspicious"),
            WifeOverture("display.bend.daring"),
        };
        var candidates = new[]
        {
            Candidate(storylets[0], "act.grind.through-cloth.other.hesitant", ("other", "dean"), ("wife", "becky")),
            Candidate(storylets[1], "om.flirt", ("other", "dean"), ("wife", "becky")),
            Candidate(storylets[2], "discovery.someone-notices.suspicious", ("husband", "ken"), ("wife", "becky")),
            Candidate(storylets[3], "display.bend.daring", ("wife", "becky"), ("other", "dean")),
        };
        var agents = new[]
        {
            DramaFixtures.Agent("becky", "wife", arousal: 90m),
            DramaFixtures.Agent("dean", "other", arousal: 90m),
            DramaFixtures.Agent("ken", "husband", control: AgentControl.Operator),
        };
        var intent = new EncounterIntent(
            "encounter", "other", "finish", "concealed", 1m,
            [EncounterManager.Privacy]);

        var selection = Select(
                    storylets,
                    [Displayed(step: 3), Answer("taken", step: 3)]);
                var act = selection.Report.Candidates.Single(
                    candidate => candidate.StoryletId == "act.grind.through-cloth.other.hesitant");
                Assert.False(act.Eligible);
                Assert.Contains(AdvanceMatrix.DisplayDebtFailurePrefix + "dean", act.Failed);

                // The director receives only the drawable candidates the selector admitted, so the ineligible act is absent.
                var drawable = selection.Report.Candidates
                    .Where(candidate => candidate.Eligible && candidate.Salience > 0m)
                    .ToList();
                var turn = AgentDirector.Decide(
            new AgentTurnInput(
                storylets,
                        drawable,
                agents,
                PlaceUndressLimit: "full",
                CoLocatedAgentIds: ["becky", "dean", "ken"],
                Intent: intent,
                Policy: DramaFixtures.DirectorPolicy(),
                Phase: EncounterPhase.None,
                DisplayResponse: new DisplayResponseSnapshot(true, AnswerStep: 3, How: "taken", DisplayWhat: "kneel"),
                DisplayResponses: new DisplayResponseMap([new DisplayResponseEntry(
                    "becky", "dean", new DisplayResponseSnapshot(true, AnswerStep: 3, How: "taken", DisplayWhat: "kneel"))])),
            agentsActedThisRound: new HashSet<string>(["becky"], StringComparer.Ordinal));

        Assert.NotNull(turn.Proposal);
        Assert.Equal("om.flirt", turn.Proposal!.Candidate.Entry.Id);
                Assert.Equal("dean", turn.Proposal.AgentId);
                Assert.Contains(turn.Proposals, proposal => proposal.AgentId == "becky");
                Assert.DoesNotContain(
                    turn.Proposals,
                    proposal => proposal.Candidate.Entry.Id == "act.grind.through-cloth.other.hesitant");
    }
    [Fact]
    public void TakenDisplay_BlocksLadderContact_ButLeavesOvertureEligible()
    {
        var result = Select(
            [Act("act.kiss.other"), Overture("om.flirt")],
            [Displayed(step: 2), Answer("taken", step: 2)]);

        var act = result.Report.Candidates.Single(candidate => candidate.StoryletId == "act.kiss.other");
        var flirt = result.Report.Candidates.Single(candidate => candidate.StoryletId == "om.flirt");

        Assert.False(act.Eligible);
        Assert.Contains(AdvanceMatrix.DisplayDebtFailurePrefix + "dean", act.Failed);
        Assert.True(flirt.Eligible);
    }

    [Fact]
        public void TakenDisplay_UnderALiveWatch_TheRequiredOvertureSurvivesTheThread()
        {
            var storylets = new[] { Act("act.kiss.other"), Overture("om.flirt") };
            var facts = new List<Fact> { Displayed(step: 2), Answer("taken", step: 2) };
            var cast = DramaFixtures.DefaultAgents();
            var state = DramaFixtures.State(agents: cast, facts: facts, clockMinute: 300, stepIndex: 3);
            var watch = new SceneThreadState(
                new LiveSceneThread(SceneThread.Watch, 1, "ken", "becky", "dean", StartedAtStep: 2, BeatsInThread: 1),
                null);
            var request = new SelectionRequest(
                storylets,
                cast,
                IntentionCalculator.Compute(cast, storylets, DramaFixtures.View(state)),
                DramaFixtures.View(state),
                new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
                [],
                [],
                DramaFixtures.Settings(),
                1m,
                new IntensityWindow(1, 5),
                DramaFixtures.ScenarioId,
                null,
                3,
                42UL,
                0,
                0,
                DramaFixtures.Locations(),
                Scene: new SceneSelectionContext(false, true, false)
                {
                    Phase = EncounterPhase.None,
                    ActKind = "private",
                },
                Threads: watch,
                AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy());

            var result = StoryletSelector.TrySelect(request);
            var flirt = result.Report.Candidates.Single(candidate => candidate.StoryletId == "om.flirt");

            Assert.True(flirt.Eligible, $"[{string.Join(", ", flirt.Failed)}]");
            Assert.DoesNotContain(SceneThread.MismatchFailurePrefix + SceneThread.Watch, flirt.Failed);
            Assert.Equal(SceneThread.Escalation, SceneThread.KindOf(storylets[1]));
            Assert.NotNull(result.Result);
            Assert.NotNull(result.Result!.Thread);
            var overtureThread = result.Result.Thread!.Candidates.Single(candidate => candidate.StoryletId == "om.flirt");
            Assert.Equal("watch-lane", overtureThread.Decision);
        }

        [Fact]
        public void TakenDisplay_UnderALiveWatch_TheOvertureClearsTheDebtForContact()
        {
            var storylets = new[] { Act("act.kiss.other"), Overture("om.flirt") };
            var facts = new List<Fact>
            {
                Displayed(step: 2),
                Answer("taken", step: 2),
                Started(step: 3),
            };
            var cast = DramaFixtures.DefaultAgents();
            var state = DramaFixtures.State(agents: cast, facts: facts, clockMinute: 300, stepIndex: 4);
            var watch = new SceneThreadState(
                new LiveSceneThread(SceneThread.Watch, 1, "ken", "becky", "dean", StartedAtStep: 2, BeatsInThread: 2),
                null);
            var request = new SelectionRequest(
                storylets,
                cast,
                IntentionCalculator.Compute(cast, storylets, DramaFixtures.View(state)),
                DramaFixtures.View(state),
                new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
                [],
                [],
                DramaFixtures.Settings(),
                1m,
                new IntensityWindow(1, 5),
                DramaFixtures.ScenarioId,
                null,
                4,
                42UL,
                0,
                0,
                DramaFixtures.Locations(),
                Scene: new SceneSelectionContext(false, true, false)
                {
                    Phase = EncounterPhase.None,
                    ActKind = "private",
                },
                Threads: watch,
                AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy());

            var result = StoryletSelector.TrySelect(request);
            var act = result.Report.Candidates.Single(candidate => candidate.StoryletId == "act.kiss.other");
            var flirt = result.Report.Candidates.Single(candidate => candidate.StoryletId == "om.flirt");

            Assert.False(DisplayResponseState.Read(facts, "becky", "dean").Owed);
            Assert.True(act.Eligible, $"[{string.Join(", ", act.Failed)}]");
            // D-563 (2026-12-25): the pair's own lead-up survives a live watch, so the display-clearing overture stays
            // eligible after the debt is cleared (it used to be thread-excluded); the act is legal too.
            Assert.True(flirt.Eligible, $"[{string.Join(", ", flirt.Failed)}]");
            Assert.DoesNotContain(SceneThread.MismatchFailurePrefix + SceneThread.Watch, flirt.Failed);
        }

        /// <summary>
        /// D-563 (2026-12-25, session 5e1e9345): under a live watch the pair's own lead-up — his overture and direct
        /// move, her display — stays eligible, the same lead-up the first encounter has. (The other-viewer scope is
        /// pinned by StoryletSelectorTests.LiveWatch_AnotherViewersOvertureIsNotTheInitiatorsWatchLane.)
        /// </summary>
        [Fact]
        public void LiveWatch_KeepsThePairsLeadUpBeats()
        {
            var storylets = new[]
            {
                Act("act.kiss.other"),
                Overture("om.flirt"),
                Direct("om.assumes"),
                WifeOverture("display.bend.daring"),
            };
            var result = SelectUnderWatch(storylets, []);
            foreach (var id in new[] { "act.kiss.other", "om.flirt", "om.assumes", "display.bend.daring" })
            {
                var row = result.Report.Candidates.Single(candidate => candidate.StoryletId == id);
                Assert.True(row.Eligible, $"{id}: [{string.Join(", ", row.Failed)}]");
                Assert.DoesNotContain(SceneThread.MismatchFailurePrefix + SceneThread.Watch, row.Failed);
            }
        }

        [Fact]
    public void LaterOverture_AllowsContactAgain()
    {
        var result = Select(
            [Act("act.kiss.other"), Overture("om.flirt")],
            [Displayed(step: 2), Answer("taken", step: 2), Started(step: 3)]);

        var act = result.Report.Candidates.Single(candidate => candidate.StoryletId == "act.kiss.other");
        Assert.True(act.Eligible, $"[{string.Join(", ", act.Failed)}]");
    }

    /// <summary>
    /// D-560 (2026-12-25, session 5e1e9345): the display-clearing overture's act preference is scene-scoped like the
    /// accepted advance — it holds inside the scene and ends at the scene close, so the next encounter's opening is led
    /// by the pair's lead-up again. The scope is the overture step: an answer from an earlier scene cleared by a new
    /// overture in this scene still grants it.
    /// </summary>
    [Fact]
    public void DisplayClearingOverture_WithinTheScene_KeepsTheActPreference()
    {
        var facts = new[] { Displayed(step: 2), Answer("taken", step: 2), Started(step: 3) };
        var scene = SceneSelectionContext.For(
            facts, DramaFixtures.DefaultAgents(), stepIndex: 4, DramaFixtures.PostEncounterPolicy());

        Assert.NotNull(scene);
        Assert.True(scene!.MayPreferAct);
    }

    [Fact]
    public void SceneClose_ResetsTheDisplayClearingActPreference()
    {
        var facts = new[]
        {
            Open(step: 1), Displayed(step: 2), Answer("taken", step: 2), Started(step: 3), Close(step: 5),
        };
        var scene = SceneSelectionContext.For(
            facts, DramaFixtures.DefaultAgents(), stepIndex: 6, DramaFixtures.PostEncounterPolicy());

        Assert.NotNull(scene);
        Assert.False(scene!.MayPreferAct);
    }

    [Fact]
    public void OvertureAfterAClose_StillGrantsTheActPreference()
    {
        var facts = new[]
        {
            Open(step: 1), Displayed(step: 2), Answer("taken", step: 2), Close(step: 4), Started(step: 6),
        };
        var scene = SceneSelectionContext.For(
            facts, DramaFixtures.DefaultAgents(), stepIndex: 7, DramaFixtures.PostEncounterPolicy());

        Assert.NotNull(scene);
        Assert.True(scene!.MayPreferAct);
    }

    [Fact]
    public void PerManActPreference_KeepsTheAcceptedAdvanceMan_WhenTheScenePairIsTheOtherMan()
    {
        const string sam = "20655e1e-d6d4-4c9e-82bb-4186d6ca6a83";
        const string dean = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
        var agents = new[]
        {
            DramaFixtures.Agent("becky", "wife"),
            DramaFixtures.Agent(dean, "other"),
            DramaFixtures.Agent(sam, "other"),
            DramaFixtures.Agent("ken", "husband"),
        };
        var facts = new[]
        {
            DramaFixtures.MakeFact("f-display", "displayed", 2,
                ("a", "becky"), ("b", dean), ("what", "kneel")) with { StepIndex = 2 },
            DramaFixtures.MakeFact("f-answer", "display-answered", 2,
                ("a", "becky"), ("b", dean), ("what", "kneel"), ("how", "taken")) with { StepIndex = 2 },
            DramaFixtures.MakeFact("f-started", DisplayResponseState.AdvanceStartedFactType, 3,
                ("a", dean), ("b", "becky"),
                ("kind", DisplayResponseState.Overture), ("beat", "om.flirt")) with { StepIndex = 3 },
        };

        var scene = SceneSelectionContext.For(facts, agents, stepIndex: 4, DramaFixtures.PostEncounterPolicy());

        Assert.NotNull(scene);
        // The scene pair is the agentId-first Sam; the accepted advance is Dean's.
        Assert.Equal(sam, scene!.OtherAgentId);
        Assert.False(scene.MayPreferAct);
        Assert.True(scene.MayPreferActByOther![dean]);
        Assert.False(scene.MayPreferActByOther[sam]);
    }

    [Fact]
    public void OutcomeEffectContact_CannotBypassTheGate()
    {
        var entry = ContactFromOutcome("om.touch");
        var facts = new[] { Displayed(step: 2), Answer("taken", step: 2) };
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["wife"] = "becky",
            ["other"] = "dean",
        };
        Assert.True(DisplayResponseState.Read(facts, "becky", "dean").Owed);
        Assert.Equal(
            AdvanceMatrix.DisplayDebtFailurePrefix + "dean",
            AdvanceMatrix.DisplayDebtFailure(entry, bindings, facts));
        var result = Select([entry], facts);

        var touch = result.Report.Candidates.Single(candidate => candidate.StoryletId == "om.touch");
        Assert.False(touch.Eligible);
        Assert.Contains(AdvanceMatrix.DisplayDebtFailurePrefix + "dean", touch.Failed);
    }

    [Fact]
    public void NoDisplay_SpontaneousContact_IsStillLegal()
    {
        var result = Select([Act("act.kiss.other")], []);

        Assert.True(result.Report.Candidates.Single().Eligible, $"[{string.Join(", ", result.Report.Candidates.Single().Failed)}]");
    }

    [Fact]
    public void PhysicalContact_ReadsTopLevelAndOutcomeEffects()
    {
        Assert.True(PhysicalContact.IsContact(Act("act.kiss.other").Payload));
        Assert.True(PhysicalContact.IsContact(ContactFromOutcome("om.touch").Payload));
        Assert.Equal(AdvanceResponse.Act, AdvanceResponse.KindOf(ContactFromOutcome("om.touch").Payload));
        Assert.Equal("1f", ActRungs.CodeOf(ContactFromOutcome("om.touch").Payload));
        Assert.False(PhysicalContact.IsContact(Overture("om.flirt").Payload));
    }

    /// <summary>
    /// D-513 (session 4f9d522b step 12): an open-scene ladder act is not selected and then refused. Its own target
    /// response is an eligibility input, so a refusing target leaves the act ineligible and selection can continue.
    /// </summary>
    [Fact]
    public void OpenSceneAct_WithANonAcceptingTarget_IsIneligible()
    {
        var refusing = WithDims(
            DramaFixtures.Agent("becky", "wife", arousal: 0m),
            ("sex.libido", 0m),
            ("disposition.conscience", 100m),
            ("disposition.boundaryFirmness", 100m),
            ("affect.guilt", 100m),
            ("disposition.receptivity", 0m),
            ("need.attention", 0m));
        var cast = new[]
        {
            refusing,
            WithDims(
                DramaFixtures.Agent("dean", "other", arousal: 75m),
                ("sex.libido", 85m),
                ("drive.pursuit", 80m),
                ("need.attention", 70m)),
            DramaFixtures.Agent("ken", "husband", control: AgentControl.Operator),
        };
        var act = DramaFixtures.MakeStorylet(
            "act.penetrative.standing",
            initiatorRole: "other",
            intentionPredicate: "agent(other).drive.pursuit > 0",
            intentionStrength: "agent(other).drive.pursuit",
            tags: ["ladder", "agenda:intimacy"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '7b', scene: world.scene.number}, channel: 'Private')"]);
        var state = DramaFixtures.State(
            agents: cast,
            dyads: [DramaFixtures.Dyad("becky", "dean", attraction: 30m)],
            clockMinute: 300,
            stepIndex: 3);
        var request = new SelectionRequest(
            [act],
            cast,
            IntentionCalculator.Compute(cast, [act], DramaFixtures.View(state)),
            DramaFixtures.View(state),
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            [],
            [],
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 8),
            DramaFixtures.ScenarioId,
            null,
            3,
            42UL,
            0,
            0,
            DramaFixtures.Locations(),
            Scene: new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
            {
                Phase = EncounterPhase.Act,
                ActKind = "private",
            },
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy());

        var result = StoryletSelector.TrySelect(request);
        var candidate = result.Report.Candidates.Single();

        Assert.False(candidate.Eligible);
        Assert.Contains(
            candidate.Failed,
            failure => failure.StartsWith(AdvanceMatrix.ResponseFailurePrefix, StringComparison.Ordinal));
        Assert.Null(result.Result);
    }

    private static AgentRuntime WithDims(AgentRuntime agent, params (string Key, decimal Value)[] dims)
    {
        var copy = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal);
        foreach (var (key, value) in dims)
        {
            copy[key] = value;
        }

        return agent with { Dims = copy };
    }

    private static SelectionOutcome Select(IReadOnlyList<StoryletEntry> storylets, IReadOnlyList<Fact> facts)
    {
        var cast = DramaFixtures.DefaultAgents();
        var state = DramaFixtures.State(agents: cast, facts: facts, clockMinute: 300, stepIndex: 3);
        var view = DramaFixtures.View(state);
        var request = new SelectionRequest(
            storylets,
            cast,
            IntentionCalculator.Compute(cast, storylets, view),
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            [],
            [],
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            null,
            3,
            42UL,
            0,
            0,
            DramaFixtures.Locations(),
            Scene: new SceneSelectionContext(false, true, false)
            {
                Phase = EncounterPhase.None,
                ActKind = "private",
            },
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy());
        return StoryletSelector.TrySelect(request);
    }

    private static StoryletEntry Act(string id)
        => DramaFixtures.MakeStorylet(
            id,
            initiatorRole: "other",
                        intentionPredicate: "agent(other).need.attention > 0",
                        intentionStrength: "agent(other).need.attention",
            preconditions: "true",
            interest: "10",
            tags: ["ladder", "agenda:intimacy"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '1c', scene: world.scene.number}, channel: 'Private')"]);

    private static StoryletEntry Overture(string id)
        => DramaFixtures.MakeStorylet(
            id,
            initiatorRole: "other",
                        intentionPredicate: "agent(other).need.attention > 0",
                        intentionStrength: "agent(other).need.attention",
            preconditions: "true",
            interest: "10",
            tags: ["agenda:pursue", "content:flirt"],
                roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
                effects: ["fact('advance-started', {a: other, b: wife, kind: 'overture', beat: 'om.flirt'}, channel: 'Private')"]);

    private static StoryletEntry ContactFromOutcome(string id)
        => DramaFixtures.MakeStorylet(
            id,
            initiatorRole: "other",
                        intentionPredicate: "agent(other).need.attention > 0",
                        intentionStrength: "agent(other).need.attention",
            preconditions: "true",
            interest: "10",
            tags: ["agenda:pursue", "content:om"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            checks:
            [
                new StoryletCheck(
                    "reaction",
                    OutcomeClass.Crossing,
                    "wife",
                    "0.5",
                    [
                        new StoryletOutcome(
                            "lands",
                            ["fact('intimacy-step', {a: wife, b: other, code: '1f', scene: world.scene.number}, channel: 'Private')"],
                            new OutcomeContract([], []),
                            false),
                    ]),
            ]);

    private static Fact Displayed(int step)
        => DramaFixtures.MakeFact(
            "f-display", "displayed", step,
            ("a", "becky"), ("b", "dean"), ("what", "kneel")) with { StepIndex = step };

    private static Fact Answer(string how, int step)
        => DramaFixtures.MakeFact(
            "f-answer", "display-answered", step,
            ("a", "becky"), ("b", "dean"), ("what", "kneel"), ("how", how)) with { StepIndex = step };

    private static StoryletEntry HusbandNotice(string id)
        => DramaFixtures.MakeStorylet(
            id,
            initiatorRole: "husband",
            intentionPredicate: "agent(husband).disposition.attentiveness > 0",
            intentionStrength: "agent(husband).disposition.attentiveness",
            preconditions: "true",
            interest: "10",
            tags: ["agenda:watchful"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("husband", order: 1)]);

    private static StoryletEntry WifeOverture(string id)
        => DramaFixtures.MakeStorylet(
            id,
            initiatorRole: "wife",
            preconditions: "true",
            interest: "10",
            tags: ["content:display", "agenda:attention-seeking"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)]);

    private static EligibilityCandidate Candidate(
        StoryletEntry entry,
        string storyletId,
        params (string Role, string AgentId)[] bindings)
    {
        var map = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var (role, agentId) in bindings)
        {
            map[role] = agentId;
        }

        return new EligibilityCandidate(
            storyletId,
            map,
            Eligible: true,
            Failed: [],
            IntentionStrength: 50m,
            Interest: 50m,
            EnvelopeFit: 1m,
            TendencyBias: 1m,
            Salience: 100m,
            FailedClauses: []);
    }

    private static Fact Started(int step)
        => DramaFixtures.MakeFact(
            "f-started", DisplayResponseState.AdvanceStartedFactType, step,
            ("a", "dean"), ("b", "becky"),
            ("kind", DisplayResponseState.Overture), ("beat", "om.flirt")) with { StepIndex = step };

    private static Fact Open(int step)
        => DramaFixtures.MakeFact(
            "f-open", "scene-open", step,
            ("a", "becky"), ("b", "dean"), ("encounter", "enc:1:1"), ("loc", "living-room"), ("scene", 1m)) with { StepIndex = step };

    private static Fact Close(int step)
        => DramaFixtures.MakeFact(
            "f-close", "scene-close", step,
            ("a", "becky"), ("b", "dean"), ("encounter", "enc:1:1"), ("reason", "satiety"), ("scene", 1m)) with { StepIndex = step };

    /// <summary>D-563: a direct move (om.assumes / om.asks-again / om.hovers): the man's own move to the pair.</summary>
    private static StoryletEntry Direct(string id)
        => DramaFixtures.MakeStorylet(
            id,
            initiatorRole: "other",
            intentionPredicate: "agent(other).need.attention > 0",
            intentionStrength: "agent(other).need.attention",
            preconditions: "true",
            interest: "10",
            tags: ["agenda:pursue", "content:om"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)]);

    private static SelectionOutcome SelectUnderWatch(IReadOnlyList<StoryletEntry> storylets, IReadOnlyList<Fact> facts)
    {
        var cast = DramaFixtures.DefaultAgents();
        var state = DramaFixtures.State(agents: cast, facts: facts, clockMinute: 300, stepIndex: 3);
        var watch = new SceneThreadState(
            new LiveSceneThread(SceneThread.Watch, 1, "ken", "becky", "dean", StartedAtStep: 2, BeatsInThread: 1),
            null);
        var request = new SelectionRequest(
            storylets,
            cast,
            IntentionCalculator.Compute(cast, storylets, DramaFixtures.View(state)),
            DramaFixtures.View(state),
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            [],
            [],
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            null,
            3,
            42UL,
            0,
            0,
            DramaFixtures.Locations(),
            Scene: new SceneSelectionContext(false, true, false)
            {
                Phase = EncounterPhase.None,
                ActKind = "private",
            },
            Threads: watch,
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy());
        return StoryletSelector.TrySelect(request);
    }
}