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
/// ARCHITECTURE-V2 section 16.1 rule 4 (amended 2026-11-10, second amendment): a departure with no destination is a
/// departure from the room, not from the story.
/// <para>
/// THE DEFECT (measured, session <c>3b52193b-96f6-4dd5-a29e-4a307195c101</c>): the prologue's prose said the pair left
/// the room and went up, extraction reported <c>left</c> with no <c>loc</c>, and the old rule read that as "off stage".
/// Becky and Ken were <c>LocationId</c> null from step 2 onward, 82 of about 116 candidates failed eligibility with
/// <c>presence:scene</c>, and nine of twelve committed beats were <c>ambient.*</c>/<c>world.*</c> because nothing else
/// could be cast. No error, no warning: a party of ghosts.
/// </para>
/// <para>
/// These tests drive the REAL pack through the REAL orchestrator with the same deterministic doubles the soak uses. The
/// live prologue is replayed verbatim (its extraction answer reports a bare <c>left</c> for Becky and Ken); an
/// equivalent OFF-STAGE state is produced with the explicit <c>loc: "off-stage"</c> signal, and the two eligibility
/// reports are compared.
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
        var live = await CreateSessionAsync(db, seed: 1313, left: LeftWithNoDestination);
        var harness = live.Harness;

        var prologue = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(live.SessionId));
        Assert.True(
            prologue.Status == DramaStepStatus.Committed,
            $"{prologue.FailureCode}: {prologue.FailureMessage}");

        var afterPrologue = await harness.Replayer.ReplayToAsync(live.SessionId, prologue.StepIndex);
        Assert.Equal("guest-room", afterPrologue.State.Agents[BeckyAgent].LocationId);
        Assert.Equal("guest-room", afterPrologue.State.Agents[KenAgent].LocationId);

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

        // The next beat's eligibility report is the live shape's answer: a cast beat binding the principals is
        // selectable again, and the bare departure left no role off stage for it.
        var next = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(live.SessionId));
        Assert.True(next.Status == DramaStepStatus.Committed, $"{next.FailureCode}: {next.FailureMessage}");
        var report = await LoadEligibilityAsync(db, live.SessionId, next.StepIndex);
        Assert.NotEmpty(CastCandidates(report));
        Assert.Contains(
            CastCandidates(report),
            candidate => candidate.Bindings.Values.Contains(BeckyAgent, StringComparer.Ordinal)
                || candidate.Bindings.Values.Contains(KenAgent, StringComparer.Ordinal));
    }

    /// <summary>
    /// The eligibility measurement: the same post-prologue shape with the two principals OFF STAGE (the old inferred
    /// state, produced here with the explicit off-stage destination) against the live case's fixed state. The report
    /// prints the eligible counts and the <c>presence:*</c> failure counts for both.
    /// </summary>
    [Fact]
    public async Task FixedState_HasCastStoryletsEligible_WhereTheEquivalentOffStageStateDoesNot()
    {
        await using var db = await SeedRealPackAsync();

        var fixedState = await CreateSessionAsync(db, seed: 1313, left: LeftWithNoDestination);
        var prologueFixed = await fixedState.Harness.Orchestrator.PlayStepAsync(
            DramaStepRequest.Continue(fixedState.SessionId));
        Assert.True(prologueFixed.Status == DramaStepStatus.Committed, prologueFixed.FailureMessage);
        var fixedBeat = await fixedState.Harness.Orchestrator.PlayStepAsync(
            DramaStepRequest.Continue(fixedState.SessionId));
        Assert.True(fixedBeat.Status == DramaStepStatus.Committed, fixedBeat.FailureMessage);
        var fixedReport = await LoadEligibilityAsync(db, fixedState.SessionId, fixedBeat.StepIndex);

        var offStageState = await CreateSessionAsync(db, seed: 1313, left: ExplicitOffStage);
        var prologueOffStage = await offStageState.Harness.Orchestrator.PlayStepAsync(
            DramaStepRequest.Continue(offStageState.SessionId));
        Assert.True(prologueOffStage.Status == DramaStepStatus.Committed, prologueOffStage.FailureMessage);
        var offStageReplay = await offStageState.Harness.Replayer.ReplayToAsync(
            offStageState.SessionId,
            prologueOffStage.StepIndex);
        Assert.Null(offStageReplay.State.Agents[BeckyAgent].LocationId);
        Assert.Null(offStageReplay.State.Agents[KenAgent].LocationId);
        var offStageBeat = await offStageState.Harness.Orchestrator.PlayStepAsync(
            DramaStepRequest.Continue(offStageState.SessionId));
        Assert.True(offStageBeat.Status == DramaStepStatus.Committed, offStageBeat.FailureMessage);
        var offStageReport = await LoadEligibilityAsync(db, offStageState.SessionId, offStageBeat.StepIndex);

        var fixedCounts = Summarize(fixedReport);
        var offStageCounts = Summarize(offStageReport);

        // The acceptance's before/after record.
        _output.WriteLine("after the fix (live prologue, bare left): " + fixedCounts);
        _output.WriteLine("equivalent off-stage state (explicit left, no fix): " + offStageCounts);

        // The comparison this suite exists for: a run after the fix has the principals and the cast beats again.
        Assert.True(
            fixedCounts.CastEligible > offStageCounts.CastEligible,
            $"cast storylets eligible: fixed {fixedCounts.CastEligible} vs off-stage {offStageCounts.CastEligible}"
            + Environment.NewLine + fixedCounts + Environment.NewLine + offStageCounts);
        Assert.True(
            fixedCounts.PresenceFailures < offStageCounts.PresenceFailures,
            $"presence failures: fixed {fixedCounts.PresenceFailures} vs off-stage {offStageCounts.PresenceFailures}");
        Assert.True(fixedCounts.Eligible > offStageCounts.Eligible);
        Assert.Contains(offStageReport.Candidates, candidate =>
            candidate.Failed.Any(failure => failure.StartsWith("presence:", StringComparison.Ordinal)));
    }

    /// <summary>
    /// The guard that should have caught the live defect: a commit that leaves EVERY principal off stage (here only the
    /// background host remains) is never silent. The step still commits (an ending may legitimately empty the stage),
    /// but it emits a warning <c>DramaCastOffStage</c> naming the principals and journals the deviation under the seeded
    /// Presence policy.
    /// </summary>
    [Fact]
    public async Task CommitThatLeavesOnlyBackgroundCast_EmitsCastOffStageWarning_AndStillCommits()
    {
        const string sceneLine = "leave a room without explaining it";
        var extraction = new CheckConfirmingExtractionClient(
            FirstRunFixture.AspectExtraction(FirstRunFixture.PrologueAspectCodes),
            extractionByStep: step => step == 1
                ? Facts(
                    Left("becky", "off-stage", sceneLine),
                    Left("ken", "off-stage", sceneLine),
                    Left("dean", "off-stage", sceneLine))
                : null);

        await using var harness = await FirstRunFixture.CreateAsync(
            autoAcceptGenesis: false,
            extractionCompletion: extraction);
        await SeedLeftFactTypeAsync(harness.Db);
        await harness.Service.AutoAcceptGenesisAsync(FirstRunFixture.SessionId);

        var prologue = await harness.Orchestrator.PlayStepAsync(FirstRunFixture.SessionId);

        // Never a step failure: all principals off stage is legitimate at the very end of a story.
        Assert.True(
            prologue.Status == DramaStepStatus.Committed,
            $"{prologue.FailureCode}: {prologue.FailureMessage}");

        var step = (await harness.Db.Journal.LoadCommittedStepsAsync(FirstRunFixture.SessionId))
            .Single(candidate => candidate.StepIndex == prologue.StepIndex);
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
        }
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
        Func<string, string, string> left)
    {
        var scenario = new Scenario
        {
            Id = ScenarioId,
            Characters =
            [
                new Character { Id = BeckyAgent, Name = "Becky" },
                new Character { Id = DeanAgent, Name = "Dean" },
                new Character { Id = KenAgent, Name = "Ken", IsPersona = true },
            ],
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
            extractionByStep: step => step == 1
                ? FirstRunFixture.AspectExtraction(
                    FirstRunFixture.PrologueAspectCodes,
                    left(BeckyAgent, "leave a room without explaining it"),
                    left(KenAgent, "leave a room without explaining it"))
                : null);
        var harness = FirstRunFixture.BuildService(
            db,
            genesisProposal: PackSeedingTests.RealGenesisProposal,
            extractionCompletion: extraction,
            projectorOverride: new NoOpProjector());
        await harness.Service.AutoAcceptGenesisAsync(created.SessionId);
        return new RealSession(db, created.SessionId, harness);
    }

    private static string LeftWithNoDestination(string agentId, string evidence)
        => Left(agentId, destination: null, evidence);

    private static string ExplicitOffStage(string agentId, string evidence)
        => Left(agentId, "off-stage", evidence);

    private static string Left(string agentId, string? destination, string evidence)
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
                factTypeId = "left",
                plannedCheckId = (string?)null,
                args,
                channel = "Public",
                confidence = 0.9m,
                evidenceSpan = evidence,
            },
            DramaJson.Options);
    }

    private static string Facts(params string[] facts) => "{\"facts\":[" + string.Join(",", facts) + "]}";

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
