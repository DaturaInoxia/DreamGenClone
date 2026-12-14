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
using ArcRecognizerPayload = DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.ArcRecognizer;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// ARCHITECTURE-V2 section 16.1 rule 4 (amended 2026-11-10, second and fourth amendments): a departure with no
/// destination is a departure from the room, not from the story, and PROSE may not take a principal off stage at all.
/// <para>
/// THE FIRST DEFECT (measured, session <c>3b52193b-96f6-4dd5-a29e-4a307195c101</c>): the prologue's prose said the pair
/// left the room and went up, extraction reported <c>left</c> with no <c>loc</c>, and the old rule read that as "off
/// stage". Becky and Ken were <c>LocationId</c> null from step 2 onward, 82 of about 116 candidates failed eligibility
/// with <c>presence:scene</c>, and nine of twelve committed beats were <c>ambient.*</c>/<c>world.*</c> because nothing
/// else could be cast. No error, no warning: a party of ghosts.
/// </para>
/// <para>
/// THE BLOCKER (measured, session <c>a227cf3b-e60d-42de-aabc-7a9c8884655c</c>): step 13's extraction reported
/// <c>moved {a: Becky, loc: "off-stage"}</c> and <c>moved {a: Ken, loc: "off-stage"}</c> with provenance <c>Prose</c>.
/// From step 14 to the end Becky and Ken were <c>LocationId</c> null, Dean was in the game room, and every remaining beat
/// was <c>world.*</c>/<c>bg.*</c>: ten beats of background activity because no character storylet could be cast. The
/// extraction prompt had offered <c>off-stage</c> as the way to express a real exit, so the extractor used it. That
/// offer is gone, and the committer refuses a prose-originated off-stage destination for a principal
/// (<c>DRAMA-PRES-007</c>): nobody moves, the fact still commits, and the refusal is journaled like every other
/// <c>DRAMA-PRES-*</c> rejection. An engine/effect-authored exit still works, and a background character may still leave
/// the page.
/// </para>
/// <para>
/// These tests drive the REAL pack through the REAL orchestrator with the same deterministic doubles the soak uses.
/// </para>
/// </summary>
public sealed class DepartureStarvationTests
{
    private readonly ITestOutputHelper _output;

    public DepartureStarvationTests(ITestOutputHelper output)
    {
        _output = output;
    }

    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";
    private const string ScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";
    private const string TestGuardArcId = "test.guard.arc";

    /// <summary>
    /// THE live case, before the fix: the prologue's extraction says both principals <c>left</c> with no destination.
    /// The old rule inferred off stage, so step 2 found nobody to cast. After the fix the bare departure moves nobody:
    /// Becky and Ken stay where the prologue put them, the movement is refused as <c>DRAMA-PRES-006</c>, and the next
    /// beat can stage them.
    /// </summary>
    [Fact]
    public async Task PrologueThatSaysLeftWithNoDestination_LeavesThePrincipalsWhereTheyWere_AndTheNextBeatCastsThem()
    {
        await using var db = await SeedRealPackAsync();
        var live = await CreateSessionAsync(db, seed: 1313, fact: LeftWithNoDestination);
        var harness = live.Harness;

        var prologue = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(live.SessionId));
        Assert.True(
            prologue.Status == DramaStepStatus.Committed,
            $"{prologue.FailureCode}: {prologue.FailureMessage}");

        var afterPrologue = await harness.Replayer.ReplayToAsync(live.SessionId, prologue.StepIndex);
        // STEP 1 — THE PARTY AS CONCURRENT ARENAS (2026-11-23): the prologue is the DOORSTEP now, so the couple stays in
        // the hall instead of the guest room. The assertion's claim is unchanged — the principals stay exactly where the
        // prologue put them, and the bare departure moved nobody — only the authored start place moved.
        Assert.Equal("hallway", afterPrologue.State.Agents[BeckyAgent].LocationId);
        Assert.Equal("hallway", afterPrologue.State.Agents[KenAgent].LocationId);

        // The prose movement was refused by name, not silently ignored, and the fact itself still committed.
        var step = (await db.Journal.LoadCommittedStepsAsync(live.SessionId))
            .Single(candidate => candidate.StepIndex == prologue.StepIndex);
        using (var verification = JsonDocument.Parse(step.VerificationJson!))
        {
            var rejections = verification.RootElement.GetProperty("presenceRejections");
            Assert.Equal(2, rejections.GetArrayLength());
            Assert.All(
                rejections.EnumerateArray(),
                rejection => Assert.Equal("DRAMA-PRES-006", rejection.GetProperty("code").GetString()));
        }

        // The next beat's eligibility report is the live shape's answer. STEP 1 - THE PARTY AS CONCURRENT ARENAS
        // (2026-11-23): the arrival owns the next ordinary beat (its `content:arrival` reservation), so the claim is that
        // the ARRIVAL is eligible — the principals can be staged — and that a cast beat binding them is displaced by
        // `arrival:reserved` alone, i.e. fully eligible and waiting one beat.
        var next = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(live.SessionId));
        Assert.True(next.Status == DramaStepStatus.Committed, $"{next.FailureCode}: {next.FailureMessage}");
        var report = await LoadEligibilityAsync(db, live.SessionId, next.StepIndex);
        var arrival = Assert.Single(
            report.Candidates, candidate => string.Equals(candidate.StoryletId, "world.join-the-party", StringComparison.Ordinal));
        Assert.True(arrival.Eligible, "the arrival beat must be eligible once the principals are on stage: "
            + string.Join(",", arrival.Failed));
        Assert.Contains(
            report.Candidates,
            candidate => candidate.Failed.Count == 1
                && string.Equals(candidate.Failed[0], StoryletSelector.ArrivalReservedFailure, StringComparison.Ordinal)
                && (candidate.Bindings.Values.Contains(BeckyAgent, StringComparer.Ordinal)
                    || candidate.Bindings.Values.Contains(KenAgent, StringComparer.Ordinal)));
    }

    /// <summary>
    /// THE blocker, measured live: the extraction reports <c>moved {a: Becky, loc: "off-stage"}</c> and the same for Ken,
    /// both with <c>Prose</c> provenance. The committer refuses both movements as <c>DRAMA-PRES-007</c>, so the two
    /// principals stay where the prologue put them, the facts still commit, and the next beat can cast them. The
    /// eligible-cast count printed here is the "after" number; the live session's step-14 report is the "before" (0).
    /// </summary>
    [Fact]
    public async Task PrologueThatSaysMovedOffStage_LeavesThePrincipalsWhereTheyWere_AndTheNextBeatCastsThem()
    {
        await using var db = await SeedRealPackAsync();
        var live = await CreateSessionAsync(db, seed: 1313, fact: Moved);
        var harness = live.Harness;

        var prologue = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(live.SessionId));
        Assert.True(
            prologue.Status == DramaStepStatus.Committed,
            $"{prologue.FailureCode}: {prologue.FailureMessage}");

        var afterPrologue = await harness.Replayer.ReplayToAsync(live.SessionId, prologue.StepIndex);
        // STEP 1 — THE PARTY AS CONCURRENT ARENAS (2026-11-23): the doorstep prologue puts them in the hall; the
        // principals still stay exactly where the prologue put them (the off-stage claim was refused).
        Assert.Equal("hallway", afterPrologue.State.Agents[BeckyAgent].LocationId);
        Assert.Equal("hallway", afterPrologue.State.Agents[KenAgent].LocationId);

        // The prose movement was refused by name, not silently ignored, and the fact itself still committed.
        var step = (await db.Journal.LoadCommittedStepsAsync(live.SessionId))
            .Single(candidate => candidate.StepIndex == prologue.StepIndex);
        using (var verification = JsonDocument.Parse(step.VerificationJson!))
        {
            var rejections = verification.RootElement.GetProperty("presenceRejections");
            Assert.Equal(2, rejections.GetArrayLength());
            Assert.All(
                rejections.EnumerateArray(),
                rejection => Assert.Equal("DRAMA-PRES-007", rejection.GetProperty("code").GetString()));
        }

        // The committed facts still carry the prose claim (the prose happened; only its address was refused).
        var committedFacts = await db.Journal.LoadFactsAsync(live.SessionId);
        Assert.Equal(2, committedFacts.Count(fact =>
            string.Equals(fact.FactTypeId, "moved", StringComparison.Ordinal)
            && string.Equals(fact.Provenance, "Prose", StringComparison.Ordinal)));

        // The next beat's eligibility report is the live shape's answer. STEP 1 - THE PARTY AS CONCURRENT ARENAS
        // (2026-11-23): the next ordinary beat is the ARRIVAL (the `content:arrival` reservation owns the beat until the
        // three have been in one room), so the claim is stronger and exact — the arrival is ELIGIBLE (the principals are
        // on stage and can be staged), and a cast beat binding Becky is displaced by `arrival:reserved` ONLY, i.e. it was
        // fully eligible and is waiting for the next beat. Before the fix the live step-14 state had 0 cast-eligible
        // storylets at all.
        var next = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(live.SessionId));
        Assert.True(next.Status == DramaStepStatus.Committed, $"{next.FailureCode}: {next.FailureMessage}");
        var report = await LoadEligibilityAsync(db, live.SessionId, next.StepIndex);
        var counts = Summarize(report);
        _output.WriteLine("after the fix (live moved/off-stage prologue, refused): " + counts);
        var arrival = Assert.Single(
            report.Candidates, candidate => string.Equals(candidate.StoryletId, "world.join-the-party", StringComparison.Ordinal));
        Assert.True(arrival.Eligible, "the arrival beat must be eligible once the principals are on stage: "
            + string.Join(",", arrival.Failed));
        Assert.Contains(
            report.Candidates,
            candidate => candidate.Failed.Count == 1
                && string.Equals(candidate.Failed[0], StoryletSelector.ArrivalReservedFailure, StringComparison.Ordinal)
                && (candidate.Bindings.Values.Contains(BeckyAgent, StringComparer.Ordinal)
                    || candidate.Bindings.Values.Contains(KenAgent, StringComparer.Ordinal)));
    }

    /// <summary>
    /// The every-principal case is kept: a commit that leaves EVERY principal off stage (here only the background host
    /// remains) is never silent. The exit is ENGINE-authored here - a storylet's own effect takes all three principals
    /// off stage - because the fourth amendment forbids PROSE from doing it. That also proves the engine/effect path
    /// still works. The step still commits (an ending may legitimately empty the stage), emits
    /// <c>DramaCastOffStage</c> naming the principals, and journals the deviation under the seeded Presence policy.
    /// </summary>
    [Fact]
    public async Task EngineAuthoredExitOfEveryPrincipal_EmitsCastOffStageWarning_AndStillCommits()
    {
        await using var harness = await FirstRunFixture.CreateAsync(
            autoAcceptGenesis: false,
            extractionCompletion: new CheckConfirmingExtractionClient(
                FirstRunFixture.AspectExtraction(FirstRunFixture.PrologueAspectCodes)));
        await SeedLeftFactTypeAsync(harness.Db);
        await SeedGuardStoryletAsync(
            harness.Db,
            "test.evacuate.all",
            FirstRunFixture.RecognizerId,
            "living-room",
            DepartOffStage("becky"),
            DepartOffStage("ken"),
            DepartOffStage("dean"));
        await harness.Service.AutoAcceptGenesisAsync(FirstRunFixture.SessionId);

        var prologue = await harness.Orchestrator.PlayStepAsync(FirstRunFixture.SessionId);
        Assert.True(
            prologue.Status == DramaStepStatus.Committed,
            $"{prologue.FailureCode}: {prologue.FailureMessage}");

        var evacuation = await harness.Orchestrator.PlayStepAsync(Picked(
            FirstRunFixture.SessionId,
            "test.evacuate.all"));
        Assert.True(
            evacuation.Status == DramaStepStatus.Committed,
            $"{evacuation.FailureCode}: {evacuation.FailureMessage}");

        var step = (await harness.Db.Journal.LoadCommittedStepsAsync(FirstRunFixture.SessionId))
            .Single(candidate => candidate.StepIndex == evacuation.StepIndex);
        var replay = await harness.Replayer.ReplayToAsync(FirstRunFixture.SessionId, step.StepIndex);
        Assert.All(
            new[] { "becky", "dean", "ken" },
            agent => Assert.Null(replay.State.Agents[agent].LocationId));

        // Only the background cast remains: the host is still in the room and is not one of the agents the guard names.
        Assert.Equal("living-room", replay.State.Agents["host"].LocationId);

        // The warning is a debug event, severity Warning, naming every principal that is off stage.
        var warning = Assert.Single(harness.Sink.Events, record => record.EventKind == "DramaCastOffStage");
        Assert.Equal("Warning", warning.Severity);
        using (var metadata = JsonDocument.Parse(warning.MetadataJson))
        {
            var agents = metadata.RootElement.GetProperty("agents")
                .EnumerateArray()
                .Select(agent => agent.GetProperty("agentId").GetString())
                .ToList();
            Assert.Equal(new[] { "becky", "ken", "dean" }, agents);
            Assert.True(metadata.RootElement.GetProperty("countedAsDeviation").GetBoolean());
        }

        // The seeded Presence policy is AcceptWithDeviation, so the guard is counted as a deviation, not a violation.
        using (var verification = JsonDocument.Parse(step.VerificationJson!))
        {
            var deviations = verification.RootElement
                .GetProperty("reconciliation")
                .GetProperty("deviations")
                .EnumerateArray()
                .Where(deviation => deviation.GetProperty("evidence").GetString()!
                    .StartsWith("castOffStage:", StringComparison.Ordinal))
                .ToList();
            var deviation = Assert.Single(deviations);
            Assert.Equal(nameof(VerificationClass.Presence), deviation.GetProperty("class").GetString());
            Assert.Equal(nameof(VerifierAction.AcceptWithDeviation), deviation.GetProperty("policy").GetString());
            Assert.Contains("every principal character is off stage", deviation.GetProperty("evidence").GetString()!);
        }
    }

    /// <summary>
    /// THE widened guard, on the REAL pack: the dangerous shape is not the empty stage but a principal the story
    /// depends on leaving it. A storylet's own effect takes Becky (and only Becky) off stage while an active arc is bound
    /// to her; the warning fires and names her, with Dean and Ken still on stage - the live session's shape.
    /// </summary>
    [Fact(Skip = "arc removal: the widened arc-bound cast guard no longer receives committed arcs")]
    public async Task ActiveArcBoundPrincipalOffStage_EmitsCastOffStageWarning_AndNamesHer()
    {
        await using var db = await SeedRealPackAsync();
        await SeedGuardArcAsync(db);
        await SeedGuardStoryletAsync(
            db,
            "test.evacuate.becky",
            TestGuardArcId,
            // STEP 1 - THE PARTY AS CONCURRENT ARENAS (2026-11-23): the prologue opens in the HALL now (the doorstep),
            // so the evacuation storylet declares the place the wife actually starts in.
            "hallway",
            DepartOffStage(BeckyAgent));
        var live = await CreateSessionAsync(db, seed: 1313, fact: null);
        var harness = live.Harness;

        var prologue = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(live.SessionId));
        Assert.True(prologue.Status == DramaStepStatus.Committed, prologue.FailureMessage);

        var evacuation = await harness.Orchestrator.PlayStepAsync(Picked(live.SessionId, "test.evacuate.becky"));
        Assert.True(
            evacuation.Status == DramaStepStatus.Committed,
            $"{evacuation.FailureCode}: {evacuation.FailureMessage}");

        var step = (await db.Journal.LoadCommittedStepsAsync(live.SessionId))
            .Single(candidate => candidate.StepIndex == evacuation.StepIndex);
        var replay = await harness.Replayer.ReplayToAsync(live.SessionId, evacuation.StepIndex);
        Assert.Null(replay.State.Agents[BeckyAgent].LocationId);
        Assert.NotNull(replay.State.Agents[KenAgent].LocationId);
        Assert.NotNull(replay.State.Agents[DeanAgent].LocationId);

        // ARC REMOVAL (2026-12-04): the arc the guard depended on is no longer part of DramaState (the orchestrator
        // passes an empty arc list to CastPresence), so this assertion has no source. The off-stage/on-stage reads above
        // still describe the committed state.

        var warning = Assert.Single(harness.Sink.Events, record => record.EventKind == "DramaCastOffStage");
        Assert.Equal("Warning", warning.Severity);
        using var metadata = JsonDocument.Parse(warning.MetadataJson);
        var named = metadata.RootElement.GetProperty("agents")
            .EnumerateArray()
            .Select(agent => agent.GetProperty("agentId").GetString())
            .ToList();
        Assert.Equal(new[] { BeckyAgent }, named);
        Assert.True(metadata.RootElement.GetProperty("countedAsDeviation").GetBoolean());

        // The all-principals case did NOT fire here: only one principal left the stage.
        using var verification = JsonDocument.Parse(step.VerificationJson!);
        var evidence = verification.RootElement
            .GetProperty("reconciliation")
            .GetProperty("deviations")
            .EnumerateArray()
            .Select(deviation => deviation.GetProperty("evidence").GetString()!)
            .Single(text => text.StartsWith("castOffStage:", StringComparison.Ordinal));
        Assert.Contains("bound to an active arc", evidence, StringComparison.Ordinal);
        Assert.DoesNotContain("every principal", evidence, StringComparison.Ordinal);
    }

    /// <summary>
    /// Seeds the pack's <c>left</c> fact type (Depart) into the in-code first-run fixture, before genesis pins the
    /// catalog, so the guard test drives the same presence effect the real pack declares.
    /// </summary>
    private static async Task SeedLeftFactTypeAsync(DramaTestDb db)
    {
        var payload = JsonSerializer.Serialize(
            new FactType(
                FactCategory.LoadBearing,
                FactObservability.Observable,
                OutcomeClass.Presence,
                [new FactArg("a", FactArgType.Agent, true), new FactArg("loc", FactArgType.Location, false)],
                [],
                [],
                true,
                "A character leaves; 'off-stage' is the explicit exit.",
                PresenceEffect: PresenceEffect.Depart),
            DramaJson.Options);
        await db.Catalog.SeedAsync(new DramaCatalogEntry(
            CatalogKinds.FactType,
            "left",
            0,
            "Global",
            DramaCatalogStatus.Active,
            DramaCatalogOrigin.ContentPack,
            "first-run-fixture",
            "left",
            "A character leaves.",
            "[]",
            payload,
            "hash-FactType-left",
            DateTime.UtcNow,
            "seeder:first-run-fixture"));
    }

    // ── the real pack and its doubles ────────────────────────────────────────────────────────────────────────────────

    private static async Task<DramaTestDb> SeedRealPackAsync()
    {
        var db = await DramaTestDb.CreateAsync();
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        var seeder = new DramaContentSeeder(
            db.Catalog, db.PackState, db.PersistenceOptions, NullLogger<DramaContentSeeder>.Instance);
        await seeder.SeedAsync(packDirectory);
        return db;
    }

    /// <summary>Creates one Party session with the same cast and settings the live sessions use.</summary>
    private static async Task<RealSession> CreateSessionAsync(
        DramaTestDb db,
        long seed,
        Func<string, string, string>? fact)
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

        var extraction = new CheckConfirmingExtractionClient(
            FirstRunFixture.AspectExtraction(FirstRunFixture.PrologueAspectCodes),
            extractionByStep: step => step == 1 && fact is not null
                ? FirstRunFixture.AspectExtraction(
                    FirstRunFixture.PrologueAspectCodes,
                    fact(BeckyAgent, "leave a room without explaining it"),
                    fact(KenAgent, "leave a room without explaining it"))
                : null);
        var harness = FirstRunFixture.BuildService(
            db,
            genesisProposal: PackSeedingTests.RealGenesisProposal,
            extractionCompletion: extraction,
            projectorOverride: new NoOpProjector());
        await harness.Service.AutoAcceptGenesisAsync(created.SessionId);
        return new RealSession(db, created.SessionId, harness);
    }

    /// <summary>The original live shape: a prose-originated <c>left</c> fact with no destination (fact type Depart).</summary>
    private static string LeftWithNoDestination(string agentId, string evidence)
        => Fact(agentId, "left", destination: null, evidence);

    /// <summary>One prose-originated <c>moved</c> fact, the live blocker's shape (fact type Move).</summary>
    private static string Moved(string agentId, string evidence)
        => Fact(agentId, "moved", "off-stage", evidence);

    /// <summary>One engine-authored <c>left</c> effect that takes the given agent off stage (fact type Depart).</summary>
    private static string DepartOffStage(string agentId)
        => "fact('left', {a: '" + agentId + "', loc: 'off-stage'}, channel: 'Public')";

    private static string Fact(string agentId, string factTypeId, string? destination, string evidence)
    {
        var args = new SortedDictionary<string, object>(StringComparer.Ordinal) { ["a"] = agentId };
        if (destination is not null)
        {
            args["loc"] = destination;
        }

        return JsonSerializer.Serialize(
            new
            {
                agentId,
                factTypeId,
                plannedCheckId = (string?)null,
                args,
                channel = "Public",
                confidence = 0.9m,
                evidenceSpan = evidence,
            },
            DramaJson.Options);
    }

    /// <summary>The forced-storylet request (the steer path), so the engine-authored exit is deterministic.</summary>
    private static DramaStepRequest Picked(string sessionId, string storyletId)
        => new(
            sessionId,
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            storyletId);

    /// <summary>
    /// Seeds the test's own arc recognizer INTO the real pack: one role, one milestone. A storylet's declared milestone
    /// then creates an ACTIVE instance bound to every agent the role accepts, which is what "the story depends on them"
    /// means at the commit boundary.
    /// </summary>
    private static async Task SeedGuardArcAsync(DramaTestDb db)
    {
        var payload = JsonSerializer.Serialize(
            new ArcRecognizerPayload(
                [new ArcRole("wife", "true")],
                [new Milestone("engaged", "they engaged", false, "true")],
                null,
                [
                    new Basin("kept", "kept", "ending.kept", "false", []),
                    new Basin("left", "left", "ending.left", "false", []),
                ],
                new UnnamedBasin("nothing happened", ["closing:unnamed"])),
            DramaJson.Options);
        await db.Catalog.SeedAsync(new DramaCatalogEntry(
            CatalogKinds.ArcRecognizer,
            TestGuardArcId,
            0,
            "Global",
            DramaCatalogStatus.Active,
            DramaCatalogOrigin.ContentPack,
            "test-guard",
            TestGuardArcId,
            "A test recognizer with one always-bound role.",
            "[]",
            payload,
            "hash-ArcRecognizer-" + TestGuardArcId,
            DateTime.UtcNow,
            "seeder:test-guard"));
    }

    /// <summary>
    /// Seeds a world storylet whose own effects take the named agents off stage and whose declared milestone creates an
    /// active arc instance. Its exit is Engine-authored, so the fourth amendment does not refuse it.
    /// </summary>
    private static async Task SeedGuardStoryletAsync(
        DramaTestDb db,
        string storyletId,
        string recognizerId,
        string locationId,
        params string[] effects)
    {
        var payload = DramaFixtures.MakeStorylet(
            storyletId,
            initiatorRole: "wife",
            world: false,
            roles: [DramaFixtures.Role("wife")],
            tags: ["agenda:socialize"],
            effects: effects,
            milestones: [new StoryletMilestone(recognizerId, "engaged", null)],
            cooldown: new StoryletCooldown(null, 1, new StoryletScope()),
            location: locationId);
        await db.Catalog.SeedAsync(new DramaCatalogEntry(
            CatalogKinds.Storylet,
            storyletId,
            0,
            "Global",
            DramaCatalogStatus.Active,
            DramaCatalogOrigin.ContentPack,
            "test-guard",
            storyletId,
            "A test beat that declares its own exit.",
            "[]",
            JsonSerializer.Serialize(payload.Payload, DramaJson.Options),
            "hash-Storylet-" + storyletId,
            DateTime.UtcNow,
            "seeder:test-guard"));
    }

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

    private static IReadOnlyList<EligibilityCandidate> CastCandidates(EligibilityReport report)
        => report.Candidates
            .Where(candidate => candidate.Eligible && IsCastStorylet(candidate.StoryletId))
            .ToList();

    /// <summary>
    /// A cast storylet is one that stages the scenario's people: not the world's clock beats, not the ambient floor,
    /// not a background-only beat, and not a closing. The live defect emptied the stage of exactly this set.
    /// </summary>
    private static bool IsCastStorylet(string storyletId)
        => !storyletId.StartsWith("ambient.", StringComparison.Ordinal)
            && !storyletId.StartsWith("world.", StringComparison.Ordinal)
            && !storyletId.StartsWith("closing.", StringComparison.Ordinal)
            && !storyletId.StartsWith("bg.", StringComparison.Ordinal);

    private static Counts Summarize(EligibilityReport report)
    {
        var eligible = 0;
        var castEligible = 0;
        var presenceFailures = 0;
        foreach (var candidate in report.Candidates)
        {
            if (candidate.Eligible)
            {
                eligible++;
                if (IsCastStorylet(candidate.StoryletId))
                {
                    castEligible++;
                }
            }

            if (candidate.Failed.Any(failure => failure.StartsWith("presence:", StringComparison.Ordinal)))
            {
                presenceFailures++;
            }
        }

        return new Counts(report.Candidates.Count, eligible, castEligible, presenceFailures);
    }

    /// <summary>One eligibility report's counts; its ToString is the before/after line the acceptance reports.</summary>
    private sealed record Counts(int Candidates, int Eligible, int CastEligible, int PresenceFailures)
    {
        public override string ToString()
            => $"candidates {Candidates}  eligible {Eligible}  cast eligible {CastEligible}  presence:* failures {PresenceFailures}";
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
