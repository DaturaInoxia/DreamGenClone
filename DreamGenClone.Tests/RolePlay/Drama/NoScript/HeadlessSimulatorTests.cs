using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Headless;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;

namespace DreamGenClone.Tests.RolePlay.Drama.NoScript;

public sealed class HeadlessSimulatorTests
{
    [Fact]
    public void CommitPreparation_WithoutSelection_ReportsTheOriginalEligibilityFailure()
    {
        var candidate = new EligibilityCandidate("blocked", new Dictionary<string, string>(), false,
            ["preconditions"], 0m, 0m, 0m, 0m, 0m, []);
        var outcome = new SelectionOutcome(null, new EligibilityReport([candidate], null));
        var plan = new DramaStepPlan(outcome, [], null, [new RngDraw("decision", 4, 0.4m, "test")]);
        var expected = Assert.Throws<DramaConfigurationException>(() => StoryletSelector.RequireResult(outcome));

        var error = Assert.Throws<DramaConfigurationException>(() => plan.CommitPreparation);

        Assert.Equal("DRAMA-SEL-001", error.Code);
        Assert.Equal(expected.Message, error.Message);
        Assert.Contains("'blocked' failed [preconditions]", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void CommitPreparation_UsesTheSelectedBindingsAndExactDraws()
    {
        var storylet = DramaFixtures.MakeStorylet("selected");
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal) { ["wife"] = "becky" };
        var report = new EligibilityReport([], storylet.Id);
        var draws = new[] { new RngDraw("selection", 2, 0.2m, "test"), new RngDraw("decision", 4, 0.4m, "test") };
        var selected = new SelectionResult(storylet, bindings, 1m, [], report, draws, "garden", []);
        var plan = new DramaStepPlan(new SelectionOutcome(selected, report), [], null,
            [new RngDraw("different", 7, 0.7m, "test")]);

        var preparation = plan.CommitPreparation;

        Assert.Equal(storylet.Id, preparation.StoryletId);
        Assert.Same(bindings, preparation.RoleBindings);
        Assert.Same(draws, preparation.Draws);
    }

    [Fact]
    public void LiveHeadlessRun_RejectsLegacyHistoryAndMissingPolicyRatherThanGuessing()
    {
        var config = NoScriptChecksTests.Config(1);
        Assert.Equal("DRAMA-CFG-002", Assert.Throws<DramaConfigurationException>(
            () => HeadlessSimulator.Run(config with { EncounterPolicies = null! })).Code);
        var missingPrivateTarget = Assert.Throws<DramaConfigurationException>(
            () => HeadlessSimulator.Run(config with { PrivateTarget = null }));
        Assert.Equal("DRAMA-CFG-002", missingPrivateTarget.Code);
        Assert.Contains("EngineSettings.privateTarget", missingPrivateTarget.Message, StringComparison.Ordinal);
        var legacy = DramaFixtures.MakeFact("legacy-open", SceneBoundary.OpenFactType,
            args: [("a", "becky"), ("b", "dean"), ("scene", 1m)]) with { StepIndex = 0 };
        Assert.Equal("DRAMA-CFG-003", Assert.Throws<DramaConfigurationException>(
            () => HeadlessSimulator.Run(config with
            {
                InitialState = config.InitialState with { Facts = [.. config.InitialState.Facts, legacy] },
            })).Code);
    }

    [Fact]
    public void OpeningAndContinuation_CommitOneDurableIdentityAndTheAuthoredPolicy()
    {
        var config = NoScriptChecksTests.Config(1);
        var act = DramaFixtures.MakeStorylet("test.kiss",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            cooldown: new(null, 0, new DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.StoryletScope()),
            effects: ["fact('slipped-away', {a: wife, b: other}, channel: 'Private')", "fact('intimacy-step', {a: wife, b: other, code: '1c'}, channel: 'Private')"]);
        var agents = config.InitialState.Agents.ToDictionary(pair => pair.Key, pair =>
            pair.Key is "becky" or "dean" ? pair.Value with { LocationId = "garden" } : pair.Value,
            StringComparer.Ordinal);
        var report = HeadlessSimulator.Run(config with
        {
            InitialState = config.InitialState with
            {
                Agents = new(agents, StringComparer.Ordinal),
            },
            Storylets = [act],
            MaxSteps = 2,
        });

        Assert.True(report.Stalls.Count == 0, System.Text.Json.JsonSerializer.Serialize(report.Stalls));
        Assert.Equal(2, report.Steps.Count);
        var first = report.Steps[0];
        var id = EncounterId.ForOpening(first.StepIndex, 1);
        Assert.Equal(id, first.EncounterId);
        var frame = Assert.IsType<EncounterFrame>(first.EncounterFrame);
        var policy = config.EncounterPolicies.Resolve(frame.Axes!);
        Assert.Equal(id, frame.EncounterId);
        Assert.Equal(policy.Id, frame.PolicyId);
        Assert.Equal(policy.ActBudget, frame.ActBudget);
        Assert.Equal(policy.FinishPolicy, frame.FinishPolicy);
        Assert.Equal(id, report.Steps[1].EncounterId);
        Assert.Equal(frame, report.Steps[1].EncounterFrame);
    }

    [Theory]
    [InlineData("other", true)]
    [InlineData("wife", false)]
    public void ProductionCommit_StampsIntimacyAndBothFinishKindsBeforeTheNextLiveRead(
        string terminalActor, bool closes)
    {
        var config = NoScriptChecksTests.Config(1);
        var state = config.InitialState with
        {
            Agents = new(config.InitialState.Agents.ToDictionary(pair => pair.Key, pair =>
                pair.Key is "becky" or "dean" ? pair.Value with { LocationId = "garden" } : pair.Value,
                StringComparer.Ordinal), StringComparer.Ordinal),
        };
        var beats = new[]
        {
            DramaFixtures.MakeStorylet("test.intimacy",
                effects: ["fact('slipped-away', {a: wife, b: other}, channel: 'Private')", "fact('intimacy-step', {a: wife, b: other, code: '1c'}, channel: 'Private')"]),
            DramaFixtures.MakeStorylet("test.in-act-finish"),
            DramaFixtures.MakeStorylet("test.terminal-finish", tags: ["finish"],
                effects: [$"fact('finish', {{a: {terminalActor}, b: {(terminalActor == "other" ? "wife" : "other")}}}, channel: 'Private')"]),
        };
        var recent = new RecentBeatWindow(0m, new HashSet<string>());
        var nextFactId = DramaFixtures.FactIds();
        var expectedId = EncounterId.ForOpening(state.StepIndex + 1, 1);
        foreach (var beat in beats)
        {
            var step = state.StepIndex + 1;
            var scene = SceneSelectionContext.For(state.Facts, state.Agents.Values.ToList(), step, DramaFixtures.PostEncounterPolicy())!;
            var context = new EncounterPolicyContext(config.EncounterPolicies, config.Setup, state,
                config.Settings, config.LocationPrivacy, recent);
            var plan = DramaFixtures.Plan(beat.Id, stepIndex: step, clockStart: state.Clock.Minute,
                clockEnd: state.Clock.Minute + 1, sceneLocationId: "garden");
            var opening = !scene.IsOpen;
            var encounter = opening ? scene.Encounter.Opening() : scene.Encounter;
            var pending = DramaStepPlanner.ResolvePendingFrame(beat, plan.RoleBindings, scene, context,
                encounter.Number, "garden", false);
            var id = opening ? EncounterId.ForOpening(step, encounter.Number) : scene.EncounterId;
            Assert.NotNull(id);
            Assert.Equal(expectedId, id);
            plan = plan with
            {
                StepId = $"step-{step}",
                Encounter = encounter,
                EncounterId = id,
                EncounterFrame = pending,
                MaxOtherMen = config.Setup.MaxOtherMen,
            };
            IReadOnlyList<Fact> extracted = beat.Id == "test.in-act-finish"
                ? [DramaFixtures.MakeFact("prose-finish", SceneBoundary.FinishFactType,
                    args: [("a", "becky"), ("b", "dean"), (FinishTerminal.InActArgument, 1m)])
                    with { StepIndex = step, Provenance = "Prose" }]
                : [];
            Assert.All(extracted, fact => Assert.False(fact.Args.ContainsKey(EncounterFrame.Args.Encounter)));
            var committed = DramaStepPlanner.PrepareCommit(
                DramaStepPlanner.PrepareScheduledCommit(beat, plan),
                new CommitInput(state, plan, beat, [.. config.FactTypes, DramaFixtures.MakeFactType("finish")],
                    [], beats, [], config.Timeframe,
                    config.Settings, config.LocationPrivacy, LocationMap.From(config.Locations), recent,
                    "garden", nextFactId, EncounterPolicyContext: context), extracted);
            var produced = Assert.Single(committed.NewFacts.Where(fact =>
                fact.FactTypeId is SceneBoundary.IntimacyStepFactType or SceneBoundary.FinishFactType));
            Assert.Equal(id.Value, produced.Args[EncounterFrame.Args.Encounter]);
            Assert.Equal((decimal)encounter.Number, produced.Args["scene"]);
            Assert.Equal(beat.Id == "test.in-act-finish", FinishTerminal.IsInAct(produced));
            state = committed.State;
            var pair = SceneBoundary.PairState(state.Facts, "becky", "dean", state.StepIndex);
            var nextScene = SceneSelectionContext.For(state.Facts, state.Agents.Values.ToList(), step + 1, DramaFixtures.PostEncounterPolicy())!;
            Assert.Equal(beat.Id != "test.terminal-finish" || !closes, pair.IsOpen);
            Assert.Equal(pair.IsOpen, nextScene.IsOpen);
        }
        Assert.Single(state.Facts.Where(fact => fact.FactTypeId == SceneBoundary.OpenFactType));
        Assert.Equal(closes ? 1 : 0, state.Facts.Count(fact => fact.FactTypeId == SceneBoundary.CloseFactType));
    }

    [Fact]
    public void HeadlessFinishBeat_UsesDeterministicSeededFinishChooser_AndRecordsFinishChoiceDraw()
    {
        var config = NoScriptChecksTests.Config(17UL);
        var act = DramaFixtures.MakeStorylet("test.oral",
            tags: ["ladder", "agenda:intimacy"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            preconditions: "not exists(fact('intimacy-step', {a: wife, b: other, code: '5a'}))",
            cooldown: new(null, 0, new DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.StoryletScope()),
            // D-590: the ROUTE beat opens the encounter, so this beat carries the route fact beside its act.
            effects:
            [
                "fact('slipped-away', {a: wife, b: other}, channel: 'Private')",
                "fact('intimacy-step', {a: wife, b: other, code: '5a'}, channel: 'Private')",
            ]);
        var finish = DramaFixtures.MakeStorylet("finish.him",
            initiatorRole: "other",
            intentionPredicate: "agent(other).affect.arousal >= 0",
            intentionStrength: "50",
            preconditions: "exists(fact('intimacy-step', {a: wife, b: other, code: '5a'}))",
            tags: ["finish", "finish-him", "finish-renderer", "agenda:intimacy"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            cooldown: new(null, 0, new DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.StoryletScope()),
            effects: []);

        var finishMoves = new[]
        {
            new FinishMove(FinishVocabulary.HisListId, "In Mouth", ["oral"], "oral", 2, false, "Asks", null, null, Intense: false, Description: "In her mouth."),
            new FinishMove(FinishVocabulary.HisListId, "On Chest", ["oral"], "oral", 1, false, "Asks", null, null, Intense: false, Description: "Across her chest."),
            new FinishMove(FinishVocabulary.HisListId, "On Face", ["oral"], "oral", 3, true, "Leads", null, "Wet", Intense: true, Description: "Across her face."),
        };

        var agents = config.InitialState.Agents.ToDictionary(pair => pair.Key, pair =>
        {
            var agent = pair.Key is "becky" or "dean" ? pair.Value with { LocationId = "garden" } : pair.Value;
            var dims = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal)
            {
                ["affect.arousal"] = 85m,
                ["affect.thrill"] = 70m,
                ["disposition.selfRegard"] = 60m,
                ["disposition.assertiveness"] = pair.Key == "dean" ? 80m : 40m,
                ["sex.ejaculationIntensity"] = 70m,
            };
            return agent with { Dims = dims };
        }, StringComparer.Ordinal);

        var runConfig = config with
        {
            InitialState = config.InitialState with
            {
                Agents = new(agents, StringComparer.Ordinal),
            },
            Storylets = [act, finish],
            FactTypes = [.. config.FactTypes, DramaFixtures.MakeFactType("finish")],
            FinishMoves = finishMoves,
            MaxSteps = 2,
        };

        var first = HeadlessSimulator.Run(runConfig);
        var second = HeadlessSimulator.Run(runConfig);

        Assert.Empty(first.Stalls);
        Assert.Equal(2, first.Steps.Count);
        Assert.Equal("test.oral", first.Steps[0].StoryletId);
        Assert.Equal("finish.him", first.Steps[1].StoryletId);

        var finishStep = first.Steps[1];
        Assert.NotNull(finishStep.Finish);
        var finishDraw = Assert.Single(finishStep.Draws, draw => draw.StreamName == DramaStepPlanner.FinishChoiceStream);
        Assert.Equal(finishStep.StepIndex, finishDraw.Index);
        Assert.Contains(finishMoves, move => move.Key == finishStep.Finish!.Move.Key);

        // Deterministic replay: identical seed produces byte-identical choice, draw, and state hash.
        Assert.Equal(first.FinalStateHash, second.FinalStateHash);
        Assert.Equal(finishStep.Finish!.Move.Key, second.Steps[1].Finish!.Move.Key);
        Assert.Equal(finishDraw, Assert.Single(second.Steps[1].Draws, draw => draw.StreamName == DramaStepPlanner.FinishChoiceStream));
    }

    [Fact]
    public void ResolveFinishForStep_WhenNonHerFinishRendererResolvesNoMoveRequest_ThrowsDramaCfg004()
    {
        var config = NoScriptChecksTests.Config(17UL);
        var finishHim = DramaFixtures.MakeStorylet("finish.him",
            initiatorRole: "other",
            tags: ["finish", "finish-him", "finish-renderer", "agenda:intimacy"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: []);
        var finishHer = DramaFixtures.MakeStorylet("finish.her",
            initiatorRole: "wife",
            tags: ["finish", "finish-her", "finish-renderer", "agenda:intimacy"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: []);
        var finishMoves = new[]
        {
            new FinishMove(FinishVocabulary.HisListId, "In Mouth", ["oral"], "oral", 2, false, "Asks", null, null, Intense: false, Description: "In her mouth."),
        };

        var agents = config.InitialState.Agents.Values.Select(agent =>
        {
            var dims = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal)
            {
                ["affect.arousal"] = 85m,
                ["affect.thrill"] = 70m,
                ["disposition.selfRegard"] = 60m,
                ["disposition.assertiveness"] = 70m,
                ["sex.ejaculationIntensity"] = 70m,
            };
            return agent with { LocationId = "garden", Dims = dims };
        }).ToList();
        var state = config.InitialState with
        {
            Agents = new SortedDictionary<string, AgentRuntime>(agents.ToDictionary(a => a.AgentId, StringComparer.Ordinal), StringComparer.Ordinal),
            Facts = [],
        };
        var view = DramaFixtures.View(state);
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            [DramaRoles.Wife] = "becky",
            [DramaRoles.Other] = "dean",
        };

        // Non-her finish renderer with no open act -> no permitted move -> MUST throw DRAMA-CFG-004!
        var ex = Assert.Throws<DramaConfigurationException>(() => HeadlessSimulator.ResolveFinishForStep(
            finishHim,
            bindings,
            state.Facts,
            agents,
            view,
            config.Locations,
            "garden",
            finishMoves,
            config.FinishPolicy,
            config.SessionSeed,
            stepIndex: 2));
        Assert.Equal("DRAMA-CFG-004", ex.Code);

        // Non-her finish renderer whose owner move list is empty (finishRequest is null) -> MUST throw DRAMA-CFG-004 naming storylet!
        var herOnlyMoves = new[]
        {
            new FinishMove(FinishVocabulary.HerListId, "On His Face", ["oral"], "oral", 2, false, "Asks", null, null, Intense: false, Description: "On his face."),
        };
        var emptyOwnerEx = Assert.Throws<DramaConfigurationException>(() => HeadlessSimulator.ResolveFinishForStep(
            finishHim,
            bindings,
            state.Facts,
            agents,
            view,
            config.Locations,
            "garden",
            herOnlyMoves,
            config.FinishPolicy,
            config.SessionSeed,
            stepIndex: 2));
        Assert.Equal("DRAMA-CFG-004", emptyOwnerEx.Code);
        Assert.Contains("finish.him", emptyOwnerEx.Message, StringComparison.Ordinal);

        // Missing finisher binding on non-her finish renderer -> MUST also throw DRAMA-CFG-004!
        var missingManBindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            [DramaRoles.Wife] = "becky",
        };
        var missingEx = Assert.Throws<DramaConfigurationException>(() => HeadlessSimulator.ResolveFinishForStep(
            finishHim,
            missingManBindings,
            state.Facts,
            agents,
            view,
            config.Locations,
            "garden",
            finishMoves,
            config.FinishPolicy,
            config.SessionSeed,
            stepIndex: 2));
        Assert.Equal("DRAMA-CFG-004", missingEx.Code);

        // finish-her renderer without a move request does NOT throw DRAMA-CFG-004.
        var (herChoice, herEffects, herDraw) = HeadlessSimulator.ResolveFinishForStep(
            finishHer,
            bindings,
            state.Facts,
            agents,
            view,
            config.Locations,
            "garden",
            finishMoves,
            config.FinishPolicy,
            config.SessionSeed,
            stepIndex: 2);
        Assert.Null(herChoice);
        Assert.Empty(herEffects);
        Assert.Null(herDraw);
    }

    [Fact]
    public void StepPlannerOrdersParticipantsByScenarioCastAndRejectsUnlistedAgents()
    {
        var pack = PartyPack.Build();
        var agents = pack.InitialState.Agents.Values.Reverse().ToList();

        var ordered = DramaStepPlanner.OrderParticipants(pack.Setup, agents);

        Assert.Equal(new[] { "becky", "ken", "dean", "host" }, ordered.Select(agent => agent.AgentId));
        Assert.Throws<DramaConfigurationException>(() =>
            DramaStepPlanner.OrderParticipants(pack.Setup, agents.Append(
                DramaFixtures.Agent("unlisted", "guest", attention: 0m, arousal: 0m)).ToList()));
    }
}
