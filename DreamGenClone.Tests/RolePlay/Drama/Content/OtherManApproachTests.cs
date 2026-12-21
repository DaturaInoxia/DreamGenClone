using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Seeding;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.FirstRun;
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
/// FIX 3 (the isolation guard's own soak measurement): Dean is the stranded principal after the husband fix. Across
/// 20 seeds x 40 beats, <c>DramaCastIsolated</c> fired 106 times for Dean in 14 of 20 runs, stranding him up to 13+
/// consecutive beats in the game room / garden / living room while the story played in the wife's room.
/// <para>
/// The other man's four beats whose point is that HE approaches HER (<c>om.pursue</c>, <c>om.claim</c>, <c>om.brag</c>,
/// <c>om.more-time</c>) now declare <c>move_to('other', 'wife')</c> and gate on
/// <c>present(other) and present(wife)</c> plus the existing prior-meeting fact. That is the SAME mechanism the husband
/// work introduced (<c>DeclaredMovements.GatherTarget</c>, the plan's <c>ArrivedAgentIds</c>, the contract's walk-in
/// clause), not a second one: the beat's scene resolves to her room, the plan records his arrival, and the contract
/// stages the approach.
/// </para>
/// <para>
/// The beats that are NOT about her stay <c>together</c>-gated: <c>om.befriend</c> is about the husband,
/// <c>om.socialize</c> is "be good company", and <c>om.back-off</c> is the beat where he keeps his distance.
/// <c>om.opportunity</c> already moved him and keeps its own travel-beat shape.
/// </para>
/// </summary>
public sealed class OtherManApproachTests
{
    private readonly ITestOutputHelper _output;

    public OtherManApproachTests(ITestOutputHelper output) => _output = output;

    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";
    private const string ScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";

    private const string ShapeStorylet = "test.shape.dean-stranded";
    private const string OffStageShapeStorylet = "test.shape.dean-offstage";

    private static readonly string[] OtherManApproachBeats =
    [
        "om.pursue",
        "om.pursue.patient",
        "om.claim",
        "om.claim.tender",
        "om.brag",
        "om.more-time",
    ];

    /// <summary>
    /// The stranded shape: Becky and Ken in the kitchen, Dean in the game room. Every other-man approach beat is
    /// ELIGIBLE (they were all 0 before the fix, because each was together-gated); the beats that are not about her stay
    /// gated by co-presence; and a wife who is off stage still makes the approach beats ineligible.
    /// </summary>
    [Fact(Skip = "D-132: retired-ladder fixture - loads ladder.1a; approach eligibility needs a current-act replacement")]
    public async Task DeanStrandedInTheGameRoom_MakesHisApproachBeatsEligible()
    {
        await using var db = await SeedRealPackAsync();
        await SeedStoryletAsync(db, ShapeStorylet, StrandedShape());
        await SeedStoryletAsync(db, OffStageShapeStorylet, OffStageShape());
        var live = await CreateSessionAsync(db, seed: 2301);
        var harness = live.Harness;

        Assert.Equal(DramaStepStatus.Committed, (await harness.Orchestrator.PlayStepAsync(
            DramaStepRequest.Continue(live.SessionId))).Status);
        var shape = await harness.Orchestrator.PlayStepAsync(Picked(live.SessionId, ShapeStorylet));
        Assert.True(shape.Status == DramaStepStatus.Committed, $"{shape.FailureCode}: {shape.FailureMessage}");
        var shaped = await harness.Replayer.ReplayToAsync(live.SessionId, shape.StepIndex);
        Assert.Equal("kitchen", shaped.State.Agents[BeckyAgent].LocationId);
        Assert.Equal("kitchen", shaped.State.Agents[KenAgent].LocationId);
        Assert.Equal("game-room", shaped.State.Agents[DeanAgent].LocationId);

        // One ordinary draw over the shaped state. The report is the eligibility the soak's stranded shape produced.
        var next = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(live.SessionId));
        Assert.True(next.Status == DramaStepStatus.Committed, $"{next.FailureCode}: {next.FailureMessage}");
        var report = await LoadEligibilityAsync(db, live.SessionId, next.StepIndex);

        _output.WriteLine("Dean-stuck eligibility: " + string.Join(
            "; ",
            OtherManApproachBeats.Concat(["om.socialize", "om.befriend", "om.back-off", "om.opportunity", "wife.keep-distance"])
                .Select(id =>
                {
                    var row = report.Candidates.Single(candidate => string.Equals(candidate.StoryletId, id, StringComparison.Ordinal));
                    return $"{id}={(row.Eligible ? "eligible" : "blocked [" + string.Join(",", row.Failed) + "]")}";
                })));

        foreach (var entryId in OtherManApproachBeats)
        {
            var row = report.Candidates.Single(candidate => string.Equals(candidate.StoryletId, entryId, StringComparison.Ordinal));
            Assert.True(
                row.Eligible,
                $"'{entryId}' must be eligible when the wife is in the kitchen and the other man is in the game room; failed "
                + $"[{string.Join(", ", row.Failed)}].");
        }

        // The judgment calls: not-about-her beats keep together(), om.opportunity keeps its apart-travel shape, and the
        // wife/other two-handers that are NOT escalation beats still need co-presence.
        foreach (var entryId in new[] { "om.socialize", "om.befriend", "om.back-off" })
        {
            var row = report.Candidates.Single(candidate => string.Equals(candidate.StoryletId, entryId, StringComparison.Ordinal));
            Assert.False(row.Eligible, $"'{entryId}' must stay together-gated.");
            Assert.Contains("preconditions", row.Failed);
        }

        // The TEMPTATION is no longer together-gated: it is the spark of the escalation curve and cannot be gated on the
        // co-presence it exists to create (session 3f322045: ineligible on 20 of 25 beats, so the ladder never started).
        // It is eligible while they are apart BECAUSE it declares the same gathering movement the approach beats do, so
        // the state still ends the beat with them in one room - the assertion is on the movement, not on a teleport.
        foreach (var entryId in new[] { "wife.keep-distance", "wife.keep-distance.witnessed" })
        {
            var row = report.Candidates.Single(candidate => string.Equals(candidate.StoryletId, entryId, StringComparison.Ordinal));
            Assert.Contains("present(other)", Storylet(entryId).Preconditions, StringComparison.Ordinal);
        }

        foreach (var entryId in new[] { "wife.keep-distance", "ladder.1a" })
        {
            Assert.Contains("move_to('other', 'wife')", Storylet(entryId).Effects);
        }

        Assert.True(
            report.Candidates.Single(candidate => candidate.StoryletId == "om.opportunity").Eligible,
            "om.opportunity closes the distance and must stay eligible while they are apart.");

        // The gate is not gone: an off-stage wife leaves the approach beats ineligible.
        var offStageLive = await CreateSessionAsync(db, seed: 2302);
        Assert.Equal(DramaStepStatus.Committed, (await offStageLive.Harness.Orchestrator.PlayStepAsync(
            DramaStepRequest.Continue(offStageLive.SessionId))).Status);
        Assert.Equal(DramaStepStatus.Committed, (await offStageLive.Harness.Orchestrator.PlayStepAsync(
            Picked(offStageLive.SessionId, OffStageShapeStorylet))).Status);
        var offStageState = await offStageLive.Harness.Replayer.ReplayToAsync(offStageLive.SessionId, 2);
        Assert.Null(offStageState.State.Agents[BeckyAgent].LocationId);

        foreach (var entryId in OtherManApproachBeats)
        {
            var failure = await Assert.ThrowsAsync<DramaConfigurationException>(() =>
                offStageLive.Harness.Orchestrator.PlayStepAsync(Picked(offStageLive.SessionId, entryId)));
            Assert.Equal("DRAMA-SEL-001", failure.Code);
            Assert.Contains(entryId, failure.Message, StringComparison.Ordinal);
            Assert.Contains("preconditions", failure.Message, StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// The arrival is the beat, not a teleport: playing <c>om.pursue</c> from the game room records the kitchen as the
    /// scene, lists Dean in the plan's <c>ArrivedAgentIds</c>, stages his contract with the walk-in, commits the movement,
    /// and writes it to the journaled delta. This is the husband mechanism, exercised through the other man's role.
    /// </summary>
    [Fact(Skip = "D-132: retired-ladder fixture - loads ladder.1a; approach eligibility needs a current-act replacement")]
    public async Task Pursue_FromTheGameRoom_StagesTheArrivalInTheKitchen()
    {
        await using var db = await SeedRealPackAsync();
        await SeedStoryletAsync(db, ShapeStorylet, StrandedShape());
        var live = await CreateSessionAsync(db, seed: 2303);
        var harness = live.Harness;

        Assert.Equal(DramaStepStatus.Committed, (await harness.Orchestrator.PlayStepAsync(
            DramaStepRequest.Continue(live.SessionId))).Status);
        Assert.Equal(DramaStepStatus.Committed, (await harness.Orchestrator.PlayStepAsync(
            Picked(live.SessionId, ShapeStorylet))).Status);

        var pursue = await harness.Orchestrator.PlayStepAsync(Picked(live.SessionId, "om.pursue"));
        Assert.True(pursue.Status == DramaStepStatus.Committed, $"{pursue.FailureCode}: {pursue.FailureMessage}");

        var step = (await db.Journal.LoadCommittedStepsAsync(live.SessionId))
            .Single(candidate => candidate.StepIndex == pursue.StepIndex);
        var plan = JsonSerializer.Deserialize<StepPlan>(step.PlanJson!, DramaJson.Options);
        Assert.NotNull(plan);
        Assert.Equal("kitchen", plan!.SceneLocationId);
        Assert.Contains(DeanAgent, plan.ArrivedAgentIds);
        Assert.DoesNotContain(BeckyAgent, plan.ArrivedAgentIds);

        var deanPosition = plan.Positions.Single(position => string.Equals(position.AgentId, DeanAgent, StringComparison.Ordinal));
        Assert.Contains(
            deanPosition.Contract.MustInclude,
            clause => clause.Contains("comes into this scene", StringComparison.Ordinal));
        var beckyPosition = plan.Positions.Single(position => string.Equals(position.AgentId, BeckyAgent, StringComparison.Ordinal));
        Assert.DoesNotContain(
            beckyPosition.Contract.MustInclude,
            clause => clause.Contains("comes into this scene", StringComparison.Ordinal));

        var issued = harness.Sink.Events.Single(record =>
            record.EventKind == "DramaContractIssued"
            && string.Equals(record.CorrelationId, pursue.StepId, StringComparison.Ordinal)
            && string.Equals(record.ActorName, DeanAgent, StringComparison.Ordinal));
        using (var metadata = JsonDocument.Parse(issued.MetadataJson))
        {
            Assert.Contains(
                "comes into this scene",
                metadata.RootElement.GetProperty("contract").GetString()!,
                StringComparison.Ordinal);
        }

        var replayed = await harness.Replayer.ReplayToAsync(live.SessionId, pursue.StepIndex);
        Assert.Equal("kitchen", replayed.State.Agents[DeanAgent].LocationId);
        using (var deltas = JsonDocument.Parse(step.DeltasJson!))
        {
            var moved = deltas.RootElement.GetProperty("moves").EnumerateArray()
                .Where(move => string.Equals(move.GetProperty("agentId").GetString(), DeanAgent, StringComparison.Ordinal))
                .ToList();
            Assert.Contains(moved, move => string.Equals(move.GetProperty("locationId").GetString(), "kitchen", StringComparison.Ordinal));
        }
    }

    // ── helpers ──────────────────────────────────────────────────────────────────────────────────────────────────────

    private static string Move(string agentId, string locationId) => $"move('{agentId}', '{locationId}')";

    /// <summary>
    /// STEP 1 - THE PARTY AS CONCURRENT ARENAS (2026-11-23): the shape beat records that the party HAD begun in one room
    /// before it scattered them. `scene-beat(world.join-the-party)` is the arrival beat's own no-repeat fact — the gate
    /// its `content:arrival` reservation reads — and `gathered` is the state the movement beats read.
    /// </summary>
    private static IReadOnlyList<string> PartyBegan() =>
    [
        "fact('scene-beat', {code: 'world.join-the-party'}, channel: 'Public')",
        "fact('gathered', {a: '" + BeckyAgent + "', b: '" + DeanAgent + "', c: '" + KenAgent + "'}, channel: 'Public')",
    ];

    private static IReadOnlyList<string> StrandedShape()
        =>
        [
            Move(BeckyAgent, "kitchen"),
            Move(KenAgent, "kitchen"),
            Move(DeanAgent, "game-room"),
            ..PartyBegan(),
        ];

    private static IReadOnlyList<string> OffStageShape()
        =>
        [
            Move(KenAgent, "kitchen"),
            Move(DeanAgent, "game-room"),
            "fact('left', {a: '" + BeckyAgent + "', loc: 'off-stage'}, channel: 'Public')",
        ];

    private static async Task<DramaTestDb> SeedRealPackAsync()
    {
        var db = await DramaTestDb.CreateAsync();
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        var seeder = new DramaContentSeeder(
            db.Catalog, db.PackState, db.PersistenceOptions, NullLogger<DramaContentSeeder>.Instance);
        await seeder.SeedAsync(packDirectory);
        return db;
    }

    /// <summary>One storylet's payload out of the shipped pack.</summary>
    private static Storylet Storylet(string entryId)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", entryId + ".md");
        var entry = DreamGenClone.Infrastructure.RolePlay.Drama.Catalog.ContentPackFormat.ReadEntry(
            File.ReadAllText(path));
        return JsonSerializer.Deserialize<Storylet>(entry.PayloadJson, DramaJson.Options)!;
    }

    private static async Task SeedStoryletAsync(DramaTestDb db, string storyletId, IReadOnlyList<string> effects)
    {
        var payload = DramaFixtures.MakeStorylet(
            storyletId,
            initiatorRole: "wife",
            roles: [DramaFixtures.Role("wife", order: 0, renders: true)],
            effects: effects,
            cooldown: new StoryletCooldown(1, null, new StoryletScope()));
        await db.Catalog.SeedAsync(new DramaCatalogEntry(
            CatalogKinds.Storylet,
            storyletId,
            0,
            "Global",
            DramaCatalogStatus.Active,
            DramaCatalogOrigin.ContentPack,
            "test-other-man-approach",
            storyletId,
            "A test beat that stages the stranded other man.",
            "[]",
            JsonSerializer.Serialize(payload.Payload, DramaJson.Options),
            "hash-Storylet-" + storyletId,
            DateTime.UtcNow,
            "seeder:test-other-man-approach"));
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
