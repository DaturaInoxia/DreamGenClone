using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Tests.RolePlay.Drama.Orchestration;

namespace DreamGenClone.Tests.RolePlay.Drama.World;

/// <summary>
/// ARCHITECTURE-V2 section 16.1 (amended 2026-11-10): the beat's recorded location and presence.
/// <list type="bullet">
/// <item>Rule 1: every step plan records its scene location, journaled and reused by the prompts, the verifier and the
/// replay.</item>
/// <item>Rule 2: a storylet may declare its location and an unknown declaration fails by name.</item>
/// <item>Rule 3: every bound role must be co-present, so a role elsewhere makes the storylet ineligible.</item>
/// <item>Rule 4: prose movement (moved / arrived / left) applies to agent locations, and an unknown or unreachable place
/// is refused with a named reason that moves nobody.</item>
/// <item>Rule 5: the verifier rejects a scene that stages a bound role away from the recorded location.</item>
/// </list>
/// These are the acceptance tests for the defect measured on session <c>2922374f</c>: three characters kept
/// <c>guest-room</c> in state for twelve beats while the prose moved them around the house.
/// </summary>
public sealed class BeatLocationTests
{
    // ---------------------------------------------------------------- rule 2: declared location

    [Fact]
    public void DeclaredLocation_ThatTheScenarioDoesNotDefine_FailsByName()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "storylet.attic",
            roles: [DramaFixtures.Role("wife")],
            location: "attic");

        var ex = Assert.Throws<DramaConfigurationException>(() => Select(storylet, DramaFixtures.DefaultAgents()));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("storylet.attic", ex.Message, StringComparison.Ordinal);
        Assert.Contains("attic", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void DeclaredLocation_IsTheRecordedScene_WhenEveryBoundRoleIsThere()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "storylet.by-the-sink",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            location: DramaFixtures.Kitchen);

        var result = Select(
            storylet,
            [
                DramaFixtures.Agent("becky", "wife", location: DramaFixtures.Kitchen),
                DramaFixtures.Agent("dean", "other", location: DramaFixtures.Kitchen),
            ]);

        var chosen = Assert.IsType<SelectionResult>(result.Result);
        Assert.Equal(DramaFixtures.Kitchen, chosen.SceneLocationId);
    }

    // ---------------------------------------------------------------- rule 3: co-presence

    [Fact]
    public void BoundRoleElsewhere_MakesTheStoryletIneligible_AndNeverTeleportsThemIn()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "storylet.alone-with-him",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)]);

        var result = Select(
            storylet,
            [
                DramaFixtures.Agent("becky", "wife", location: DramaFixtures.LivingRoom),
                DramaFixtures.Agent("dean", "other", location: DramaFixtures.Kitchen),
            ]);

        Assert.Null(result.Result);
        var candidate = Assert.Single(result.Report.Candidates);
        Assert.False(candidate.Eligible);
        Assert.Contains("presence:other", candidate.Failed);
    }

    [Fact]
    public void DeclaredLocationWithTheInitiatorElsewhere_IsIneligible()
    {
        // The storylet says the beat happens in the kitchen, but its initiator is in the living room: the scene would
        // stage her somewhere she is not (the exact shape of the measured defect, now ineligible rather than staged).
        var storylet = DramaFixtures.MakeStorylet(
            "storylet.by-the-sink",
            roles: [DramaFixtures.Role("wife")],
            location: DramaFixtures.Kitchen);

        var result = Select(storylet, [DramaFixtures.Agent("becky", "wife", location: DramaFixtures.LivingRoom)]);

        Assert.Null(result.Result);
        Assert.Contains("presence:wife", Assert.Single(result.Report.Candidates).Failed);
    }

    [Fact]
    public void DeclaredMovement_BringsAMissingRoleIntoTheScene_InsteadOfTeleportingIt()
    {
        // world.gather's shape: the beat declares move_to for the other roles, so the scene gathers where the wife is
        // and her declared arrival is part of the beat, not a silent catch-up (ARCHITECTURE-V2 section 16.1 rule 3).
        var storylet = DramaFixtures.MakeStorylet(
            "world.gather",
            initiatorRole: null,
            world: true,
            preconditions: "true",
            roles:
            [
                DramaFixtures.Role("wife", renders: false, order: 0),
                DramaFixtures.Role("other", renders: false, order: 1),
            ],
            effects: ["move_to('other', 'wife')"]);

        var result = Select(
            storylet,
            [
                DramaFixtures.Agent("becky", "wife", location: DramaFixtures.LivingRoom),
                DramaFixtures.Agent("dean", "other", location: DramaFixtures.Kitchen),
            ]);

        var chosen = Assert.IsType<SelectionResult>(result.Result);
        Assert.Equal(DramaFixtures.LivingRoom, chosen.SceneLocationId);
        Assert.Equal(["dean"], chosen.ArrivedAgentIds);
    }

    // ---------------------------------------------------------------- rule 1 + rule 4: prose movement end to end

    [Fact]
    public async Task ProseMove_AppliesToState_AndTheNextBeatHappensWhereTheyWent()
    {
        const string moving = "They take their glasses through to the kitchen.";
        await using var harness = await DramaStepHarness.CreateAsync(
            maxRepairs: 0,
            storylets: [JourneyBeat("beat.one"), JourneyBeat("beat.two")],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            Moved("becky", "becky", DramaFixtures.Kitchen, moving),
            Established,
            DramaStepHarness.CloseText,
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText);
        // The extraction grounds a claim in the READER-VISIBLE public prose, so the scene carries the line the fact quotes.
        harness.Completion.UseScenes(
            "<public>The evening thins. " + moving + "</public>",
            "<public>She stays in the kitchen for a while, then the next moment finds them again.</public>");

        var first = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);
        Assert.True(first.Status == DramaStepStatus.Committed, $"{first.FailureCode}: {first.FailureMessage}");

        var afterFirst = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, 2);
        Assert.Equal(DramaFixtures.Kitchen, afterFirst.State.Agents["becky"].LocationId);

        var second = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);
        Assert.True(second.Status == DramaStepStatus.Committed, $"{second.FailureCode}: {second.FailureMessage}");

        var steps = await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId);
        var secondPlan = JsonSerializer.Deserialize<StepPlan>(steps[^1].PlanJson!, DramaJson.Options);
        Assert.NotNull(secondPlan);
        Assert.Equal(DramaFixtures.Kitchen, secondPlan!.SceneLocationId);

        // Rule 1: the journaled plan carries the place, so "where did this beat happen?" is answerable from the journal.
        var firstPlan = JsonSerializer.Deserialize<StepPlan>(steps[^2].PlanJson!, DramaJson.Options);
        Assert.Equal(DramaFixtures.LivingRoom, firstPlan!.SceneLocationId);
        using var planJson = JsonDocument.Parse(steps[^2].PlanJson!);
        Assert.Equal(
            DramaFixtures.LivingRoom,
            planJson.RootElement.GetProperty("sceneLocationId").GetString());
    }

    [Fact]
    public async Task ProseMoveWrittenAsALabel_MovesTheAgent_AndTheNextBeatHappensWhereTheyWent()
    {
        // FIX 2: prose names a place the way people do ("The Kitchen"); the scenario's id is "kitchen". The extractor
        // resolves the label through the pinned vocabulary, the committer applies the one declared move, and the fact
        // itself records the id - so the next beat's scene resolution and replay see the same address.
        const string moving = "They take their glasses through to the kitchen.";
        await using var harness = await DramaStepHarness.CreateAsync(
            maxRepairs: 0,
            storylets: [JourneyBeat("beat.one"), JourneyBeat("beat.two")],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            Moved("becky", "becky", "The Kitchen", moving),
            Established,
            DramaStepHarness.CloseText,
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText);
        harness.Completion.UseScenes(
            "<public>The evening thins. " + moving + "</public>",
            "<public>She stays in the kitchen for a while, then the next moment finds them again.</public>");

        var first = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);
        Assert.True(first.Status == DramaStepStatus.Committed, $"{first.FailureCode}: {first.FailureMessage}");

        var afterFirst = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, 2);
        Assert.Equal(DramaFixtures.Kitchen, afterFirst.State.Agents["becky"].LocationId);

        var steps = await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId);
        using var facts = JsonDocument.Parse(steps[^1].FactsJson!);
        var moved = Assert.Single(
            facts.RootElement.EnumerateArray().Where(fact =>
                string.Equals(fact.GetProperty("factTypeId").GetString(), "moved", StringComparison.Ordinal)));
        Assert.Equal(
            DramaFixtures.Kitchen,
            moved.GetProperty("args").GetProperty("loc").GetString());

        var second = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);
        Assert.True(second.Status == DramaStepStatus.Committed, $"{second.FailureCode}: {second.FailureMessage}");

        steps = await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId);
        var secondPlan = JsonSerializer.Deserialize<StepPlan>(steps[^1].PlanJson!, DramaJson.Options);
        Assert.NotNull(secondPlan);
        Assert.Equal(DramaFixtures.Kitchen, secondPlan!.SceneLocationId);
    }

    [Fact]
    public async Task ProseMoveToTheHedgeMaze_IsDiscardedWithANamedReason_AndMovesNobody()
    {
        const string moving = "They go out into the hedge maze.";
        await using var harness = await DramaStepHarness.CreateAsync(
            maxRepairs: 0,
            storylets: [JourneyBeat("beat.one")],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            Moved("becky", "becky", "the hedge maze", moving),
            Established,
            DramaStepHarness.CloseText);
        harness.Completion.UseScene("<public>The party noise follows them. " + moving + "</public>");

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);
        Assert.True(result.Status == DramaStepStatus.Committed, $"{result.FailureCode}: {result.FailureMessage}");

        var replay = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, 2);
        Assert.Equal(DramaFixtures.LivingRoom, replay.State.Agents["becky"].LocationId);

        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));
        if (step.VerificationJson is null || !step.VerificationJson.Contains("presenceRejections\":[", StringComparison.Ordinal))
        {
            Assert.Fail("VERIFY: " + step.VerificationJson);
        }
        using var verification = JsonDocument.Parse(step.VerificationJson!);
        var rejection = Assert.Single(
            verification.RootElement.GetProperty("presenceRejections").EnumerateArray().ToList());
        Assert.Equal("becky", rejection.GetProperty("agentId").GetString());
        Assert.Equal("DRAMA-PRES-002", rejection.GetProperty("code").GetString());
        Assert.Contains("hedge maze", rejection.GetProperty("reason").GetString()!, StringComparison.Ordinal);

        using var deltas = JsonDocument.Parse(step.DeltasJson!);
        Assert.Equal(0, deltas.RootElement.GetProperty("moves").GetArrayLength());
    }

    [Fact]
    public async Task ProseMoveToAnUnknownPlace_IsDiscardedWithANamedReason_AndMovesNobody()
    {
        const string moving = "They go out onto the landing.";
        await using var harness = await DramaStepHarness.CreateAsync(
            maxRepairs: 0,
            storylets: [JourneyBeat("beat.one")],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            Moved("becky", "becky", "landing", moving),
            Established,
            DramaStepHarness.CloseText);
        harness.Completion.UseScene("<public>The party noise follows them. " + moving + "</public>");

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);
        Assert.True(result.Status == DramaStepStatus.Committed, $"{result.FailureCode}: {result.FailureMessage}");

        var replay = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, 2);
        Assert.Equal(DramaFixtures.LivingRoom, replay.State.Agents["becky"].LocationId);

        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));
        if (step.VerificationJson is null || !step.VerificationJson.Contains("presenceRejections\":[", StringComparison.Ordinal))
        {
            Assert.Fail("VERIFY: " + step.VerificationJson);
        }
        using var verification = JsonDocument.Parse(step.VerificationJson!);
        var rejection = Assert.Single(
            verification.RootElement.GetProperty("presenceRejections").EnumerateArray().ToList());
        Assert.Equal("becky", rejection.GetProperty("agentId").GetString());
        Assert.Equal("DRAMA-PRES-002", rejection.GetProperty("code").GetString());
        Assert.Contains("landing", rejection.GetProperty("reason").GetString()!, StringComparison.Ordinal);

        using var deltas = JsonDocument.Parse(step.DeltasJson!);
        Assert.Equal(0, deltas.RootElement.GetProperty("moves").GetArrayLength());
    }


    [Fact]
    public async Task TenBeatJourney_EndsWhereTheProsePutPeople_AndEveryBeatRecordsItsPlace()
    {
        // Ten beats: Becky goes to the kitchen on beat 3, comes back on beat 6, and Dean is already there on beat 9.
        // Each extraction answer is the prose's movement; the plan must record the place and the state must follow it.
        var responses = new List<string>();
        var scene = new List<string>();
        for (var beat = 1; beat <= 10; beat++)
        {
            var extraction = beat switch
            {
                3 => Moved("becky", "becky", DramaFixtures.Kitchen, "She takes the empty glasses through to the kitchen."),
                6 => Moved("becky", "becky", DramaFixtures.LivingRoom, "She comes back through with a fresh bottle."),
                9 => Moved("becky", "dean", DramaFixtures.Kitchen, "Dean follows her out to the kitchen."),
                _ => DramaStepHarness.ExtractionEmpty,
            };

            // The extraction grounds every claim in the reader-visible public prose, so a moving beat's scene carries
            // the line its fact quotes.
            var movement = beat switch
            {
                3 => " She takes the empty glasses through to the kitchen.",
                6 => " She comes back through with a fresh bottle.",
                9 => " Dean follows her out to the kitchen.",
                _ => string.Empty,
            };

            responses.Add(DramaStepHarness.RenderText);
            responses.Add(DramaStepHarness.VerifierPass);
            responses.Add(extraction);
            if (beat is 3 or 6 or 9)
            {
                // A prose-originated claim is adjudicated once (ARCHITECTURE-V2 section 14): the adjudicator answers
                // "the passage shows this event", which is what a real extraction of these scenes would get.
                responses.Add(Established);
            }

            responses.Add(DramaStepHarness.CloseText);
            scene.Add("<public>The house is warm and the party moves around them, beat " + beat + "." + movement + "</public>");
        }

        await using var harness = await DramaStepHarness.CreateAsync(
            maxRepairs: 0,
            storylets:
            [
                JourneyBeat("beat.even"),
                JourneyBeat("beat.odd", cooldownSteps: 0, tags: ["agenda:socialize", "beat:odd"]),
            ],
            responses.ToArray());
        harness.Completion.UseScenes([.. scene]);

        for (var beat = 0; beat < 10; beat++)
        {
            var step = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);
            Assert.True(step.Status == DramaStepStatus.Committed, $"beat {beat + 1}: {step.FailureCode}: {step.FailureMessage}");
        }

        var steps = await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId);
        Assert.Equal(10, steps.Count);

        var places = new List<string>();
        foreach (var step in steps)
        {
            var plan = JsonSerializer.Deserialize<StepPlan>(step.PlanJson!, DramaJson.Options);
            Assert.NotNull(plan);
            places.Add(plan!.SceneLocationId);
        }

        // A prose move takes effect at the END of the beat that shows it, so the plan records where the beat begins:
        // beats 1-3 are in the living room (beat 3 ends with her in the kitchen), beats 4-6 in the kitchen (beat 6 ends
        // back in the living room), and beats 7-10 in the living room (beat 9 ends with Dean in the kitchen).
        Assert.Equal(DramaFixtures.LivingRoom, places[0]);
        Assert.Equal(DramaFixtures.LivingRoom, places[2]);
        Assert.Equal(DramaFixtures.Kitchen, places[3]);
        Assert.Equal(DramaFixtures.Kitchen, places[5]);
        Assert.Equal(DramaFixtures.LivingRoom, places[6]);
        Assert.Equal(DramaFixtures.LivingRoom, places[9]);

        // The state this run ends in matches the prose, and the guest-room freeze shape (everyone pinned in one room
        // for every snapshot) is gone: the cast occupies more than one place during the run.
        var finalState = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, steps[^1].StepIndex);
        Assert.Equal(DramaFixtures.LivingRoom, finalState.State.Agents["becky"].LocationId);
        Assert.Equal(DramaFixtures.Kitchen, finalState.State.Agents["dean"].LocationId);

        var occupied = new SortedSet<string>(StringComparer.Ordinal);
        for (var index = 0; index < steps.Count; index++)
        {
            var replay = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, steps[index].StepIndex);
            foreach (var agent in replay.State.Agents.Values)
            {
                Assert.NotNull(agent.LocationId);
                occupied.Add($"{agent.AgentId}@{agent.LocationId}");
            }
        }

        Assert.True(
            occupied.Select(pair => pair[(pair.IndexOf('@') + 1)..]).Distinct(StringComparer.Ordinal).Count() > 1,
            "every agent stayed in one place for the whole run, which is the guest-room freeze this amendment fixes.");
    }

    // ---------------------------------------------------------------- rule 5: verifier

    [Fact]
    public void Verifier_RejectsASceneThatStagesABoundRoleAwayFromTheRecordedLocation()
    {
        var plan = DramaVerifyFixtures.Plan(
            positions: [DramaVerifyFixtures.Position("becky", DramaVerifyFixtures.Contract("becky"))]);
        var request = new DeterministicVerifyRequest(
            plan.Positions,
            [new PositionRender("becky", "<public>She waits by the window.</public>")],
            [
                new AgentPresence("becky", "Becky", true),
                new AgentPresence("ken", "Ken", false),
            ],
            [],
            DramaVerifyFixtures.Policy(),
            DramaVerifyFixtures.Format,
            Scene: new PositionRender(DeterministicVerifier.SceneAgentId, "<public>Becky waits by the window and watches the door.</public>"),
            ScenePositions: plan.Positions,
            BoundAgentIds: ["becky", "ken"],
            SceneLocationId: DramaFixtures.LivingRoom);

        var violations = DeterministicVerifier.Verify(request);

        var offStage = Assert.Single(violations, violation => violation.Class == VerificationClass.Presence);
        Assert.StartsWith(VerificationKinds.RoleOffStage + ":", offStage.Evidence, StringComparison.Ordinal);
        Assert.Contains("ken", offStage.Evidence, StringComparison.Ordinal);
        Assert.Contains(DramaFixtures.LivingRoom, offStage.Evidence, StringComparison.Ordinal);
    }

    // ---------------------------------------------------------------- helpers

    /// <summary>The adjudicator's answer for a prose claim the passage really shows (ARCHITECTURE-V2 section 14).</summary>
    private const string Established = """{"establishes":true,"reason":"the passage shows it happening"}""";

    private static StoryletEntry JourneyBeat(
        string id,
        int cooldownSteps = 60,
        IReadOnlyList<string>? tags = null)
        => DramaFixtures.MakeStorylet(
            id,
            roles: [DramaFixtures.Role("wife")],
            tags: tags ?? ["agenda:socialize"],
            cooldown: new StoryletCooldown(null, cooldownSteps, new StoryletScope()));

    private static string Moved(string reportingAgent, string movedAgent, string location, string evidence)
        => """
            {"facts":[
              {"agentId":"REPORTER","factTypeId":"moved","plannedCheckId":null,
               "args":{"a":"MOVED","loc":"LOCATION"},"channel":"Public","confidence":0.9,
               "evidenceSpan":"EVIDENCE"}
            ]}
            """.Replace("REPORTER", reportingAgent, StringComparison.Ordinal)
            .Replace("MOVED", movedAgent, StringComparison.Ordinal)
            .Replace("LOCATION", location, StringComparison.Ordinal)
            .Replace("EVIDENCE", evidence, StringComparison.Ordinal);

    private static SelectionOutcome Select(StoryletEntry storylet, IReadOnlyList<AgentRuntime> agents)
    {
        var state = DramaFixtures.State(agents: agents);
        var view = DramaFixtures.View(state);
        var intentions = IntentionCalculator.Compute(agents, [storylet], view);

        return StoryletSelector.TrySelect(new SelectionRequest(
            [storylet],
            agents,
            intentions,
            view,
            state.Cooldowns,
            [],
            [],
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            null,
            1,
            42UL,
            0,
            0,
            DramaFixtures.Locations()));
    }
}
