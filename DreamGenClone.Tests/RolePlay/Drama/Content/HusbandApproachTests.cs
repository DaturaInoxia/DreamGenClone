using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Infrastructure.RolePlay.Drama.Seeding;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.FirstRun;
using DreamGenClone.Tests.RolePlay.Drama.Llm;
using DreamGenClone.Tests.RolePlay.Drama.Orchestration;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.Scenarios;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit.Abstractions;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// FIX 1 (live session <c>3d22aa48-7547-45a9-8260-8ee5f7d883b3</c>): the husband's approach beats close the distance
/// themselves. Ken stood at <c>hallway</c> at every snapshot from step 2 to step 12 while every husband beat required
/// <c>together(husband, wife)</c>, so the eligibility report at step 6 contained ZERO eligible husband storylets and the
/// party went on around him.
/// <para>
/// The four beats that are ABOUT reaching her (<c>husband.check-in</c>, <c>husband.watchful</c>,
/// <c>husband.confront</c>, <c>husband.couple-time</c>) now declare <c>move_to('husband', 'wife')</c> and gate on
/// <c>present(husband) and present(wife)</c> (ARCHITECTURE-V2 section 16.1 rule 3). This drives the REAL pack through the
/// REAL orchestrator with the soak's deterministic doubles: the live shape is staged (Becky + Dean in the kitchen, Ken in
/// the hallway), the beats are eligible, and playing one stages Ken in the kitchen with the plan recording that he
/// arrived. A wife who is off stage or whose room the scenario does not declare leaves them ineligible.
/// </para>
/// </summary>
public sealed class HusbandApproachTests
{
    private readonly ITestOutputHelper _output;

    public HusbandApproachTests(ITestOutputHelper output)
    {
        _output = output;
    }

    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    // MULTIPLE OTHER MEN (2026-11-23): the Party casts a second other man. Every shaped state in this file moves him
    // out of the room the shape empties, so the isolation strand the file measures is still Ken's alone.
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";
    private const string ScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";

    private const string ShapeStorylet = "test.shape.live";
    private const string IdleStorylet = "test.idle";
    private const string OffStageShapeStorylet = "test.shape.offstage";
    private const string OffMapShapeStorylet = "test.shape.offmap";

    private static readonly string[] HusbandApproachBeats =
    [
        "husband.check-in",
        "husband.watchful",
        "husband.confront",
        "husband.couple-time",
    ];

    /// <summary>
    /// The live shape and its answer. In the shaped state Ken is on stage and alone in the hallway while Becky and Dean
    /// share the kitchen: every husband approach beat is ELIGIBLE (it was 0 in the live step-6 report), and a husband
    /// beat that was NOT given a declared movement (<c>husband.encourage</c>) is still gated by co-presence.
    /// </summary>
    [Fact]
    public async Task LiveStrandedShape_MakesTheHusbandApproachBeatsEligible()
    {
        await using var db = await SeedRealPackAsync();
        // The shaped beat also lands the evidence husband.confront is now held to: a confrontation needs something to
        // confront (the 2026-11-18 confession gate - session 3f322045 confronted an affair nobody had begun).
        await SeedStoryletAsync(
            db,
            ShapeStorylet,
            [
                Move(BeckyAgent, "kitchen"),
                Move(DeanAgent, "kitchen"),
                Move(KenAgent, "hallway"),
                ..PartyBegan(),
                "fact('desire-spoken', {a: '4a3e7417-119a-4a86-a1b0-2284f9032d0b', b: 'a9e0782a-137e-4016-8e9c-d99fdc16a94e'}, channel: 'Private')",
            ]);
        var live = await CreateSessionAsync(db, seed: 2201);
        var harness = live.Harness;

        var prologue = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(live.SessionId));
        Assert.Equal(DramaStepStatus.Committed, prologue.Status);

        var shape = await harness.Orchestrator.PlayStepAsync(Picked(live.SessionId, ShapeStorylet));
        Assert.True(shape.Status == DramaStepStatus.Committed, $"{shape.FailureCode}: {shape.FailureMessage}");
        var shaped = await harness.Replayer.ReplayToAsync(live.SessionId, shape.StepIndex);
        Assert.Equal("hallway", shaped.State.Agents[KenAgent].LocationId);
        Assert.Equal("kitchen", shaped.State.Agents[BeckyAgent].LocationId);
        Assert.Equal("kitchen", shaped.State.Agents[DeanAgent].LocationId);

        // One ordinary draw over the shaped state; the report is what the live step-6 eligibility report was.
        var next = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(live.SessionId));
        Assert.True(next.Status == DramaStepStatus.Committed, $"{next.FailureCode}: {next.FailureMessage}");
        var report = await LoadEligibilityAsync(db, live.SessionId, next.StepIndex);

        _output.WriteLine("live shape eligibility: " + string.Join(
            "; ",
            HusbandApproachBeats.Select(id =>
            {
                var row = report.Candidates.Single(candidate => string.Equals(candidate.StoryletId, id, StringComparison.Ordinal));
                return $"{id}={(row.Eligible ? "eligible" : "blocked [" + string.Join(",", row.Failed) + "]")}";
            })));

        foreach (var entryId in HusbandApproachBeats)
        {
            var row = report.Candidates.Single(candidate => string.Equals(candidate.StoryletId, entryId, StringComparison.Ordinal));

            // COHESION STAGE 1, defect 4 (2026-11-22): husband.confront is one of the beats that PRESUME an affair and now
            // requires a CROSSING (an intimacy-step at 1c or deeper) rather than a pre-touch rung. This shaped state has
            // no intimacy at all, so confront is correctly ineligible here; its movement no longer makes it a free
            // approach beat. The other three approach beats are still eligible on co-presence alone.
            if (string.Equals(entryId, "husband.confront", StringComparison.Ordinal))
            {
                Assert.False(row.Eligible);
                Assert.Contains("preconditions", row.Failed);
                continue;
            }

            Assert.True(
                row.Eligible,
                $"'{entryId}' must be eligible when the wife is in the kitchen and the husband is in the hallway; failed "
                + $"[{string.Join(", ", row.Failed)}].");
        }

        // The control: husband.encourage keeps together(), so it cannot fire while he is in another room. That is the
        // judgment call recorded in the converter, and it is what keeps this from being "every husband beat teleports".
        var encourage = report.Candidates.Single(candidate =>
            string.Equals(candidate.StoryletId, "husband.encourage", StringComparison.Ordinal));
        Assert.False(encourage.Eligible);
        Assert.Contains("preconditions", encourage.Failed);
    }

    /// <summary>
    /// The arrival is part of the beat, not a silent teleport. Playing <c>husband.check-in</c> in the live shape records
    /// the kitchen as the scene, lists Ken in the plan's <c>ArrivedAgentIds</c>, stages his contract with the walk-in,
    /// commits the movement to the state, and writes the movement to the journaled delta.
    /// </summary>
    [Fact]
    public async Task CheckIn_FromTheHallway_StagesTheArrivalInTheKitchen()
    {
        await using var db = await SeedRealPackAsync();
        await SeedStoryletAsync(db, ShapeStorylet, [Move(BeckyAgent, "kitchen"), Move(DeanAgent, "kitchen"), Move(KenAgent, "hallway"), ..PartyBegan()]);
        var live = await CreateSessionAsync(db, seed: 2202);
        var harness = live.Harness;

        Assert.Equal(DramaStepStatus.Committed, (await harness.Orchestrator.PlayStepAsync(
            DramaStepRequest.Continue(live.SessionId))).Status);
        Assert.Equal(DramaStepStatus.Committed, (await harness.Orchestrator.PlayStepAsync(
            Picked(live.SessionId, ShapeStorylet))).Status);

        var checkIn = await harness.Orchestrator.PlayStepAsync(Picked(live.SessionId, "husband.check-in"));
        Assert.True(checkIn.Status == DramaStepStatus.Committed, $"{checkIn.FailureCode}: {checkIn.FailureMessage}");

        var step = (await db.Journal.LoadCommittedStepsAsync(live.SessionId))
            .Single(candidate => candidate.StepIndex == checkIn.StepIndex);
        var plan = JsonSerializer.Deserialize<StepPlan>(step.PlanJson!, DramaJson.Options);
        Assert.NotNull(plan);
        Assert.Equal("kitchen", plan!.SceneLocationId);
        Assert.Contains(KenAgent, plan.ArrivedAgentIds);
        Assert.DoesNotContain(BeckyAgent, plan.ArrivedAgentIds);

        var kenPosition = plan.Positions.Single(position => string.Equals(position.AgentId, KenAgent, StringComparison.Ordinal));
        Assert.Contains(
            kenPosition.Contract.MustInclude,
            clause => clause.Contains("comes into this scene", StringComparison.Ordinal));
        var beckyPosition = plan.Positions.Single(position => string.Equals(position.AgentId, BeckyAgent, StringComparison.Ordinal));
        Assert.DoesNotContain(
            beckyPosition.Contract.MustInclude,
            clause => clause.Contains("comes into this scene", StringComparison.Ordinal));

        // The scene render was issued the arrival as part of the beat, not as a state the writer has to assume.
        var issued = harness.Sink.Events.Single(record =>
            record.EventKind == "DramaContractIssued"
            && string.Equals(record.CorrelationId, checkIn.StepId, StringComparison.Ordinal)
            && string.Equals(record.ActorName, KenAgent, StringComparison.Ordinal));
        using (var metadata = JsonDocument.Parse(issued.MetadataJson))
        {
            Assert.Contains("comes into this scene", metadata.RootElement.GetProperty("contract").GetString()!, StringComparison.Ordinal);
        }

        // The movement commits with the beat: he is in the kitchen now, and the journal's moves delta says so.
        var replayed = await harness.Replayer.ReplayToAsync(live.SessionId, checkIn.StepIndex);
        Assert.Equal("kitchen", replayed.State.Agents[KenAgent].LocationId);
        using (var deltas = JsonDocument.Parse(step.DeltasJson!))
        {
            var moved = deltas.RootElement.GetProperty("moves").EnumerateArray()
                .Where(move => string.Equals(move.GetProperty("agentId").GetString(), KenAgent, StringComparison.Ordinal))
                .ToList();
            Assert.Contains(moved, move => string.Equals(move.GetProperty("locationId").GetString(), "kitchen", StringComparison.Ordinal));
        }
    }

    /// <summary>
    /// The gate is not gone: both principals must be ON stage and the wife's place must be one the scenario declares.
    /// An off-stage wife fails the precondition; a wife in an undeclared room fails <c>presence:scene</c> (the scene
    /// resolver refuses to stage a beat at an address the world model does not know).
    /// </summary>
    [Fact]
    public async Task WifeOffStageOrOffMap_LeavesTheHusbandBeatsIneligible()
    {
        await using var db = await SeedRealPackAsync();
        await SeedStoryletAsync(
            db,
            OffStageShapeStorylet,
            [Move(DeanAgent, "kitchen"), Move(KenAgent, "hallway"), DepartOffStage(BeckyAgent)]);
        await SeedStoryletAsync(
            db,
            OffMapShapeStorylet,
            [Move(BeckyAgent, "landing"), Move(DeanAgent, "kitchen"), Move(KenAgent, "hallway")]);

        var offStage = await CreateSessionAsync(db, seed: 2203);
        Assert.Equal(DramaStepStatus.Committed, (await offStage.Harness.Orchestrator.PlayStepAsync(
            DramaStepRequest.Continue(offStage.SessionId))).Status);
        Assert.Equal(DramaStepStatus.Committed, (await offStage.Harness.Orchestrator.PlayStepAsync(
            Picked(offStage.SessionId, OffStageShapeStorylet))).Status);
        var offStageState = await offStage.Harness.Replayer.ReplayToAsync(offStage.SessionId, 2);
        Assert.Null(offStageState.State.Agents[BeckyAgent].LocationId);

        var offStageFailure = await Assert.ThrowsAsync<DramaConfigurationException>(() =>
            offStage.Harness.Orchestrator.PlayStepAsync(Picked(offStage.SessionId, "husband.check-in")));
        Assert.Equal("DRAMA-SEL-001", offStageFailure.Code);
        Assert.Contains("husband.check-in", offStageFailure.Message, StringComparison.Ordinal);
        Assert.Contains("preconditions", offStageFailure.Message, StringComparison.Ordinal);

        var offMap = await CreateSessionAsync(db, seed: 2204);
        Assert.Equal(DramaStepStatus.Committed, (await offMap.Harness.Orchestrator.PlayStepAsync(
            DramaStepRequest.Continue(offMap.SessionId))).Status);
        Assert.Equal(DramaStepStatus.Committed, (await offMap.Harness.Orchestrator.PlayStepAsync(
            Picked(offMap.SessionId, OffMapShapeStorylet))).Status);
        var offMapState = await offMap.Harness.Replayer.ReplayToAsync(offMap.SessionId, 2);
        Assert.Equal("landing", offMapState.State.Agents[BeckyAgent].LocationId);

        foreach (var entryId in new[] { "husband.check-in", "husband.watchful", "husband.confront" })
        {
            var failure = await Assert.ThrowsAsync<DramaConfigurationException>(() =>
                offMap.Harness.Orchestrator.PlayStepAsync(Picked(offMap.SessionId, entryId)));
            Assert.Equal("DRAMA-SEL-001", failure.Code);
            Assert.Contains(entryId, failure.Message, StringComparison.Ordinal);
            Assert.Contains("presence:scene", failure.Message, StringComparison.Ordinal);

            // The pick did not commit, so the shape survives for the next assertion.
            var state = await offMap.Harness.Replayer.ReplayToAsync(offMap.SessionId, 2);
            Assert.Equal("landing", state.State.Agents[BeckyAgent].LocationId);
        }
    }

    /// <summary>
    /// FIX 2 acceptance, the stranded half: a principal who stays present-but-alone for MORE than the guard's threshold
    /// emits <c>DramaCastIsolated</c> naming him and the room, the step still commits, and the deviation is journaled
    /// under the Presence policy. Four consecutive isolated beats cross the threshold of three.
    /// </summary>
    [Fact]
    public async Task PrincipalAloneForFourBeats_EmitsTheIsolationWarning_AndStillCommits()
    {
        await using var db = await SeedRealPackAsync();
        await SeedStoryletAsync(db, ShapeStorylet, [Move(BeckyAgent, "kitchen"), Move(DeanAgent, "kitchen"), Move(KenAgent, "hallway"), ..PartyBegan()]);
        await SeedStoryletAsync(db, IdleStorylet, []);
        var live = await CreateSessionAsync(db, seed: 2205);
        var harness = live.Harness;

        Assert.Equal(DramaStepStatus.Committed, (await harness.Orchestrator.PlayStepAsync(
            DramaStepRequest.Continue(live.SessionId))).Status);

        // Beat 1 of the strand: the shape itself. Beats 2-4 are idle beats that move nobody.
        var last = await harness.Orchestrator.PlayStepAsync(Picked(live.SessionId, ShapeStorylet));
        Assert.True(last.Status == DramaStepStatus.Committed, $"{last.FailureCode}: {last.FailureMessage}");
        for (var beat = 0; beat < 3; beat++)
        {
            last = await harness.Orchestrator.PlayStepAsync(Picked(live.SessionId, IdleStorylet));
            Assert.True(last.Status == DramaStepStatus.Committed, $"{last.FailureCode}: {last.FailureMessage}");
        }

        // E1 (2026-12-01): with two other men a second isolated principal can warn in the same step; the claim here is
        // about the HUSBAND, so the assertion is on his event, not on "the only event".
        var warning = Assert.Single(
            harness.Sink.Events.Where(record => record.EventKind == "DramaCastIsolated"),
            record => record.MetadataJson!.Contains(KenAgent, StringComparison.Ordinal));
        Assert.Equal("Warning", warning.Severity);
        Assert.Equal(last.StepId, warning.CorrelationId);
        using (var metadata = JsonDocument.Parse(warning.MetadataJson))
        {
            var agents = metadata.RootElement.GetProperty("agents").EnumerateArray().ToList();
            // E1 (2026-12-01): the Party now has TWO other men, so a man can be isolated too; this beat is about the
            // HUSBAND, so the assertion names his entry instead of requiring him to be the only one.
            var agent = Assert.Single(agents, entry => entry.GetProperty("agentId").GetString() == KenAgent);
            Assert.Equal(KenAgent, agent.GetProperty("agentId").GetString());
            Assert.Equal("Ken", agent.GetProperty("displayName").GetString());
            Assert.Equal("hallway", agent.GetProperty("locationId").GetString());
            Assert.Equal("Hallway", agent.GetProperty("locationLabel").GetString());
            Assert.Equal(4, agent.GetProperty("consecutiveBeats").GetInt32());
            Assert.False(agent.GetProperty("atLeast").GetBoolean());
            Assert.Equal(3, metadata.RootElement.GetProperty("thresholdBeats").GetInt32());
            Assert.True(metadata.RootElement.GetProperty("countedAsDeviation").GetBoolean());
        }

        Assert.Contains("Ken", warning.Summary, StringComparison.Ordinal);
        Assert.Contains("Hallway", warning.Summary, StringComparison.Ordinal);

        // The step committed and the warning is a journaled deviation, exactly like the cast-off-stage guard.
        var step = (await db.Journal.LoadCommittedStepsAsync(live.SessionId))
            .Single(candidate => candidate.StepIndex == last.StepIndex);
        using var verification = JsonDocument.Parse(step.VerificationJson!);
        var deviation = verification.RootElement
            .GetProperty("reconciliation")
            .GetProperty("deviations")
            .EnumerateArray()
            .Single(candidate => candidate.GetProperty("evidence").GetString()!
                .StartsWith("castIsolated:", StringComparison.Ordinal)
                && string.Equals(candidate.GetProperty("agentId").GetString(), KenAgent, StringComparison.Ordinal));
        Assert.Equal(KenAgent, deviation.GetProperty("agentId").GetString());
        Assert.Equal(nameof(VerificationClass.Presence), deviation.GetProperty("class").GetString());
        Assert.Equal(nameof(VerifierAction.AcceptWithDeviation), deviation.GetProperty("policy").GetString());
        Assert.Contains("Hallway", deviation.GetProperty("evidence").GetString()!, StringComparison.Ordinal);
    }

    /// <summary>
    /// FIX 2 acceptance, the rejoining half: when Fix 1 brings him to her, the strand ends and the warning never fires.
    /// The same live shape, but the third beat is <c>husband.check-in</c>, which stages Ken in the kitchen; the beats
    /// after it find all three principals together.
    /// </summary>
    [Fact]
    public async Task PrincipalWhoRejoinsThroughTheApproachBeat_DoesNotEmitTheWarning()
    {
        await using var db = await SeedRealPackAsync();
        await SeedStoryletAsync(db, ShapeStorylet, [Move(BeckyAgent, "kitchen"), Move(DeanAgent, "kitchen"), Move(KenAgent, "hallway"), ..PartyBegan()]);
        await SeedStoryletAsync(db, IdleStorylet, []);
        var live = await CreateSessionAsync(db, seed: 2206);
        var harness = live.Harness;

        Assert.Equal(DramaStepStatus.Committed, (await harness.Orchestrator.PlayStepAsync(
            DramaStepRequest.Continue(live.SessionId))).Status);
        Assert.Equal(DramaStepStatus.Committed, (await harness.Orchestrator.PlayStepAsync(
            Picked(live.SessionId, ShapeStorylet))).Status);
        var checkIn = await harness.Orchestrator.PlayStepAsync(Picked(live.SessionId, "husband.check-in"));
        Assert.True(checkIn.Status == DramaStepStatus.Committed, $"{checkIn.FailureCode}: {checkIn.FailureMessage}");
        for (var beat = 0; beat < 3; beat++)
        {
            var idle = await harness.Orchestrator.PlayStepAsync(Picked(live.SessionId, IdleStorylet));
            Assert.True(idle.Status == DramaStepStatus.Committed, $"{idle.FailureCode}: {idle.FailureMessage}");
        }

        // E1 (2026-12-01): Sam may still be isolated in another room; the claim is about the HUSBAND, who rejoined her.
        Assert.DoesNotContain(
            harness.Sink.Events.Where(record => record.EventKind == "DramaCastIsolated"),
            record => record.MetadataJson!.Contains(KenAgent, StringComparison.Ordinal));
        var state = await harness.Replayer.ReplayToAsync(live.SessionId, 6);
        Assert.Equal("kitchen", state.State.Agents[KenAgent].LocationId);
        Assert.Equal("kitchen", state.State.Agents[BeckyAgent].LocationId);
    }

    // ── helpers ──────────────────────────────────────────────────────────────────────────────────────────────────────

    private static string Move(string agentId, string locationId) => $"move('{agentId}', '{locationId}')";

    /// <summary>
    /// STEP 1 - THE PARTY AS CONCURRENT ARENAS (2026-11-23): the shape beat records that the party HAD begun in one room
    /// before it scattered them. `scene-beat(world.join-the-party)` is the arrival beat's own no-repeat fact — the gate
    /// its `content:arrival` reservation reads — and `gathered` is the state the movement beats read. Without them the
    /// first ordinary draw would be the arrival, and the "stranded after the party began" shape this file measures could
    /// not exist.
    /// </summary>
    private static IReadOnlyList<string> PartyBegan() =>
    [
        "fact('scene-beat', {code: 'world.join-the-party'}, channel: 'Public')",
        "fact('gathered', {a: '" + BeckyAgent + "', b: '" + DeanAgent + "', c: '" + KenAgent + "'}, channel: 'Public')",
    ];

    /// <summary>An engine-authored exit; PROSE may not take a principal off stage (ARCHITECTURE-V2 16.1 rule 4).</summary>
    private static string DepartOffStage(string agentId)
        => "fact('left', {a: '" + agentId + "', loc: 'off-stage'}, channel: 'Public')";

    private static async Task<DramaTestDb> SeedRealPackAsync()
    {
        var db = await DramaTestDb.CreateAsync();
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        var seeder = new DramaContentSeeder(
            db.Catalog, db.PackState, db.PersistenceOptions, NullLogger<DramaContentSeeder>.Instance);
        await seeder.SeedAsync(packDirectory);
        await PartySetupFixture.SeedPlacesAsync(db, ScenarioId);
        return db;
    }

    /// <summary>
    /// Seeds one test storylet INTO the real pack before the session pins its catalog. It binds the wife (a rendering
    /// position unless <paramref name="renders"/> is false, in which case the beat is a time skip) and declares
    /// <paramref name="effects"/>; a one-minute cooldown lets an idle beat be picked beat after beat while beats advance
    /// the clock by more than a minute.
    /// </summary>
    private static async Task SeedStoryletAsync(
        DramaTestDb db,
        string storyletId,
        IReadOnlyList<string> effects,
        bool renders = true)
    {
        var payload = DramaFixtures.MakeStorylet(
            storyletId,
            initiatorRole: "wife",
            roles: [DramaFixtures.Role("wife", order: 0, renders: renders)],
            effects: effects,
            cooldown: new StoryletCooldown(1, null, new StoryletScope()));
        await db.Catalog.SeedAsync(new DramaCatalogEntry(
            CatalogKinds.Storylet,
            storyletId,
            0,
            "Global",
            DramaCatalogStatus.Active,
            DramaCatalogOrigin.ContentPack,
            "test-husband-approach",
            storyletId,
            "A test beat that stages the live shape.",
            "[]",
            JsonSerializer.Serialize(payload.Payload, DramaJson.Options),
            "hash-Storylet-" + storyletId,
            DateTime.UtcNow,
            "seeder:test-husband-approach"));
    }

    private static async Task<RealSession> CreateSessionAsync(DramaTestDb db, long seed)
    {
        var scenario = new Scenario
        {
            Id = ScenarioId,
            Characters =
            [
                new Character { Id = BeckyAgent, Name = "Becky" },
                new Character { Id = DeanAgent, Name = "Dean" },
                new Character { Id = KenAgent, Name = "Ken", IsPersona = true },
            
                
                new Character { Id = "28d673b0-88ce-4932-a99e-65c5b4957412", Name = "Sam" },],
        };
        var options = await DramaSessionCreation.LoadOptionsAsync(db.Catalog, scenario);
        var settings = DramaSessionCreation.BuildSettings(
            options,
            options.TendencyInfluence.Value,
            options.CrossingPropensityScale.Value,
            options.IntensityFloor.Value,
            options.IntensityCeiling.Value,
            intensityPin: null,
            options.Tendencies,
            options.AgentControl,
            KenAgent,
            arrangement: "none",
            GenesisMode.AutoAccept,
            autoPlay: false);

        var sessions = new SessionService(db.PersistenceOptions, NullLogger<SessionService>.Instance);
        var created = await DramaSessionCreation.CreateAsync(
            sessions, db.Sessions, ScenarioId, "The Party", KenAgent, "Ken", settings, seed);

        var harness = FirstRunFixture.BuildService(
            db,
            genesisProposal: PackSeedingTests.RealGenesisProposal,
            extractionScript: FirstRunFixture.PrologueThenOrdinaryExtraction,
            projectorOverride: new NoOpProjector());
        await harness.Service.AutoAcceptGenesisAsync(created.SessionId);
        return new RealSession(db, created.SessionId, harness);
    }

    private static DramaStepRequest Picked(string sessionId, string storyletId)
        => new(
            sessionId,
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            storyletId);

    private static async Task<EligibilityReport> LoadEligibilityAsync(
        DramaTestDb db,
        string sessionId,
        int stepIndex)
    {
        var steps = await db.Journal.LoadStepsAsync(sessionId);
        var step = steps.Single(candidate => candidate.StepIndex == stepIndex
            && candidate.Status == DramaStepStatus.Committed
            && candidate.EligibilityJson is not null);
        return JsonSerializer.Deserialize<EligibilityReport>(step.EligibilityJson!, DramaJson.Options)!;
    }

    private sealed record RealSession(DramaTestDb Db, string SessionId, FirstRunHarness Harness);

    private sealed class NoOpProjector : IDramaStepProjector
    {
        public Task<DramaProjectionResult> ProjectAsync(
            DramaProjectionRequest request,
            CancellationToken cancellationToken = default)
            => Task.FromResult(DramaProjectionResult.Projected(null));
    }
}
