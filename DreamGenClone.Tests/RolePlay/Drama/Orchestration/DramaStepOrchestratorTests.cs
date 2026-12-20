using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Components.Shared;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Llm;
using DreamGenClone.Tests.RolePlay.Drama.Genesis;
using DreamGenClone.Tests.RolePlay.Drama.Llm;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.RolePlay.Drama.Journal;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;

namespace DreamGenClone.Tests.RolePlay.Drama.Orchestration;

/// <summary>
/// T-S2-39: the 13-stage step orchestrator over the temp-SQLite persistence pattern and a small in-memory catalog. Every
/// LLM role is the real Infrastructure client driven by a <see cref="ScriptedCompletionClient"/> (the
/// <c>DramaLlmDoubles</c> pattern), so the tests exercise rendering, verification, the reader close, and extraction as
/// the pipeline actually calls them.
/// </summary>
public sealed class DramaStepOrchestratorTests
{
    private const string SessionId = "session-1";
    private const string ScenarioId = "the-party";
    private const string RenderText = "<public>She holds his gaze across the table and says nothing at all.</public>";
    private const string CloseText = "The room holds its breath while the moment settles between them.";
    private const string VerifierPass = "{\"violations\":[]}";
    private const string ExtractionEmpty = "{\"facts\":[]}";

    [Fact]
    public async Task PlayStep_EqualSalienceTie_IsDrawnByTheWeightedSelectorAndReplayable()
    {
        await using var harness = await Harness.CreateAsync(
            maxRepairs: 0,
            [SmallTalk(), DramaStepHarness.AltSmallTalk()],
            RenderText,
            VerifierPass,
            ExtractionEmpty,
            CloseText);

        var result = await harness.Orchestrator.PlayStepAsync(SessionId);
        Assert.Equal(DramaStepStatus.Committed, result.Status);

        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(SessionId));
        Assert.Contains("\"purpose\":\"select\"", step.DrawsJson, StringComparison.Ordinal);
        Assert.NotNull(step.PlanJson);

        var plan = JsonSerializer.Deserialize<StepPlan>(step.PlanJson!, DramaJson.Options);
        Assert.NotNull(plan);
        Assert.Contains(plan!.StoryletId, new[] { "party.smalltalk", "party.smalltalk.alt" }, StringComparer.Ordinal);

        var eligibility = JsonSerializer.Deserialize<EligibilityReport>(step.EligibilityJson!, DramaJson.Options);
        Assert.Equal(plan.StoryletId, eligibility!.Drawn);

        var replay = await new DramaReplayer(harness.Db.Journal).ReplayToAsync(SessionId, step.StepIndex);
        Assert.Equal(step.StateHashAfter, replay.StateHash);
    }

    /// <summary>
    /// 2026-12-11 (session 9ca16636): two circuits - or a double-clicked Auto-Play - called PlayStepAsync on the same
    /// session, both read the same head, both planned the same step index, and the second insert hit
    /// <c>UNIQUE constraint failed: DramaSteps.SessionId, DramaSteps.StepIndex</c>, which escaped the component and
    /// killed the Blazor circuit ("An unhandled error has occurred. Reload"). The per-session step gate serializes the
    /// calls: the second waits, reads the advanced head, and plays the NEXT step - two committed steps, no duplicate.
    /// </summary>
    [Fact]
    public async Task TwoConcurrentPlaySteps_AreSerialized_AndDoNotDuplicateTheStep()
    {
        await using var harness = await Harness.CreateAsync(
            maxRepairs: 0,
            [SmallTalk(), DramaStepHarness.AltSmallTalk()],
            // The scripted client replays one answer per role call; the second step needs its own four.
            RenderText,
            VerifierPass,
            ExtractionEmpty,
            CloseText,
            RenderText,
            VerifierPass,
            ExtractionEmpty,
            CloseText);

        var first = harness.Orchestrator.PlayStepAsync(SessionId);
        var second = harness.Orchestrator.PlayStepAsync(SessionId);
        var results = await Task.WhenAll(first, second);

        Assert.All(results, result => Assert.Equal(DramaStepStatus.Committed, result.Status));
        var steps = (await harness.Db.Journal.LoadCommittedStepsAsync(SessionId))
            .OrderBy(step => step.StepIndex)
            .ToList();
        Assert.Equal(2, steps.Count);
        // Two DISTINCT consecutive steps, never the same index twice (the harness's prologue is the step before these).
        Assert.Equal(steps[0].StepIndex + 1, steps[1].StepIndex);
    }

    /// <summary>
    /// D-223 (2026-12-07): the plan records THE encounter identity the selection ran in. The round and the inspector read
    /// this record, never the bound pair's <c>brief.sceneNumber</c> (which is the husband-wife pair's number on a husband
    /// beat). Before the night's first scene the identity is the zero one.
    /// </summary>
    [Fact]
    public async Task PlayStep_RecordsTheEncounterIdentity_FromTheSelectionContext()
    {
        await using var harness = await DramaStepHarness.CreateAsync(
            maxRepairs: 0,
            [DramaStepHarness.SmallTalk()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText);

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);
        Assert.Equal(DramaStepStatus.Committed, result.Status);

        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));
        var plan = JsonSerializer.Deserialize<StepPlan>(step.PlanJson!, DramaJson.Options);
        Assert.NotNull(plan);
        Assert.NotNull(plan!.Encounter);
        Assert.False(plan.Encounter!.IsOpen);
        Assert.Equal(0, plan.Encounter.Number);
        Assert.Equal(0, plan.Encounter.Epoch);
    }

    [Fact]
    public async Task PlayStep_ExtractionWithOneInvalidFact_CommitsTheRestAndJournalsTheDiscard()
    {
        const string extractionWithDiscard = """
            {"facts":[
              {"agentId":"becky","factTypeId":"saw","plannedCheckId":null,
               "args":{"a":"becky","b":"dean"},"channel":"Public","confidence":0.6,
               "evidenceSpan":"She holds his gaze"},
              {"agentId":"becky","factTypeId":"saw","plannedCheckId":null,
               "args":{"a":true,"b":"dean"},"channel":"Public","confidence":0.6,
               "evidenceSpan":"She holds his gaze"}
            ]}
            """;
        const string confirmed = """{"establishes": true, "reason": "the passage shows it"}""";

        await using var harness = await DramaStepHarness.CreateAsync(
            maxRepairs: 0,
            [DramaStepHarness.SmallTalk()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            extractionWithDiscard,
            confirmed,
            DramaStepHarness.CloseText);

        // The claim's evidence must be in the reader-visible scene: a position's raw <public> is discarded at commit and
        // is no longer extraction evidence (S1-2).
        harness.Completion.UseScene("<public>She holds his gaze across the table and says nothing at all.</public>");

        var result = await harness.Orchestrator.PlayStepAsync(SessionId);
        Assert.Equal(DramaStepStatus.Committed, result.Status);

        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(SessionId));
        using var verification = JsonDocument.Parse(step.VerificationJson!);
        var discarded = verification.RootElement.GetProperty("extraction").GetProperty("discarded");
        var discard = Assert.Single(discarded.EnumerateArray());
        Assert.Equal("saw", discard.GetProperty("factTypeId").GetString());
        var reason = discard.GetProperty("reason").GetString()!;
        Assert.Contains("saw", reason, StringComparison.Ordinal);
        Assert.Contains("args.a", reason, StringComparison.Ordinal);
        Assert.Contains("boolean", reason, StringComparison.Ordinal);

        using var facts = JsonDocument.Parse(step.FactsJson!);
        var committed = facts.RootElement.EnumerateArray()
            .Where(fact => fact.GetProperty("factTypeId").GetString() == "saw")
            .ToList();
        var committedFact = Assert.Single(committed);
        Assert.Equal("becky", committedFact.GetProperty("args").GetProperty("a").GetString());

        // The discard is a decision about the response, not state: the same journal replays to the same state hash,
        // twice, and the invalid claim never appears in the replayed state.
        var replay = await harness.Replayer.ReplayToAsync(SessionId, step.StepIndex);
        var replayAgain = await harness.Replayer.ReplayToAsync(SessionId, step.StepIndex);
        Assert.Equal(step.StateHashAfter, replay.StateHash);
        Assert.Equal(replay.StateHash, replayAgain.StateHash);
        Assert.DoesNotContain(
            replay.State.Facts,
            fact => string.Equals(fact.FactTypeId, "saw", StringComparison.Ordinal) && !(fact.Args["a"] is string));
    }

    [Fact]
    public async Task PlayStep_CommittedStep_AdvancesHeadAndJournalsOneStep()
    {
        await using var harness = await Harness.CreateAsync(
            maxRepairs: 0,
            [SmallTalk()],
            RenderText,
            VerifierPass,
            ExtractionEmpty,
            CloseText);

        var result = await harness.Orchestrator.PlayStepAsync(SessionId);

        Assert.Equal(DramaStepStatus.Committed, result.Status);
        Assert.Equal(2, result.StepIndex);
        Assert.Equal(DramaStepKind.Moment, result.Kind);
        Assert.False(result.SessionCompleted);
        // The projection turn is named after the step index, and the fixtures start after the played prologue (step 1).
        Assert.Equal("turn-2", result.ProjectionTurnId);

        var session = await harness.Db.Sessions.GetSessionAsync(SessionId);
        Assert.NotNull(session);
        Assert.Equal(2, session!.HeadStepIndex);
        Assert.Equal(DramaSessionStatus.Running, session.Status);
        Assert.Equal(result.StateHashAfter, session.HeadStateHash);

        var committed = await harness.Db.Journal.LoadCommittedStepsAsync(SessionId);
        var step = Assert.Single(committed);
        Assert.Equal(2, step.StepIndex);
        Assert.Equal(1, step.Attempt);
        Assert.Equal(DramaStepKind.Moment, step.Kind);
        Assert.NotNull(step.PlanJson);
        Assert.NotNull(step.IntentionsJson);
        Assert.NotNull(step.EligibilityJson);
        Assert.NotNull(step.DeltasJson);
        Assert.NotNull(step.RendersJson);
        Assert.NotNull(step.VerificationJson);
        Assert.Null(step.FailureJson);

        var snapshot = await harness.Db.Journal.LoadLatestSnapshotAsync(SessionId);
        Assert.NotNull(snapshot);
        Assert.Equal(2, snapshot!.StepIndex);
        Assert.Equal(step.StateHashAfter, snapshot.StateHash);

        var head = JsonSerializer.Deserialize<DramaState>(snapshot.StateJson, DramaJson.Options);
        Assert.NotNull(head);
        Assert.True(head!.Clock.Minute > 0, "stage 0 must advance the clock before the step commits.");
        Assert.Equal(2, head.StepIndex);

        // TIME-SYSTEM-DESIGN section 4.1 (D-006 Phase A): the beat journals its elapsed minutes, the band they were drawn
        // inside, the source that chose them and the declared skip (none here), so the clock's movement is a decision on
        // the record and never an unexplained jump. `draw` is the pre-existing mechanism Phase A records without changing.
        var plan = JsonDocument.Parse(step.PlanJson!).RootElement;
        var time = plan.GetProperty("time");
        Assert.Equal(head.Clock.Minute - step.ClockStart!.Value, time.GetProperty("elapsedMinutes").GetInt32());
        Assert.Equal("Draw", time.GetProperty("source").GetString());
        Assert.True(
            time.GetProperty("bandMax").GetInt32() >= time.GetProperty("bandMin").GetInt32(),
            "the recorded band must be a real band: min <= max.");
        Assert.Equal(0, time.GetProperty("skipMinutes").GetInt32());
        Assert.Equal(JsonValueKind.Null, time.GetProperty("cue").ValueKind);

        Assert.Contains(harness.Sink.Events, e => e.EventKind == "DramaStepCommitted");

        // scene + render + verifier + close + extraction.
        Assert.Equal(5, await CountCallsAsync(harness.Db, step.StepId));
    }

    [Fact]
    public async Task PlayStep_VerifyThrowsLeavesStateUnchangedAndJournalsFailedStepWithTheCode()
    {
        await using var harness = await Harness.CreateAsync(
            maxRepairs: 0,
            [SmallTalk()],
            RenderText,
            "not a verifier answer",
            "still not a verifier answer");

        var ex = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => harness.Orchestrator.PlayStepAsync(SessionId));
        Assert.Equal("DRAMA-VER-001", ex.Code);

        await AssertStateUnchangedAsync(harness);
        var failed = Assert.Single(await harness.Db.Journal.LoadStepsAsync(SessionId));
        Assert.Equal(DramaStepStatus.Failed, failed.Status);
        Assert.Contains("DRAMA-VER-001", failed.FailureJson, StringComparison.Ordinal);
        Assert.Null(failed.StateHashAfter);
        Assert.Contains(harness.Sink.Events, e => e.EventKind == "DramaStepFailed");
    }

    [Fact]
    public async Task PlayStep_FormatFailureThenValidRender_RepairsAndCommits()
    {
        await using var harness = await Harness.CreateAsync(
            maxRepairs: 2,
            [SmallTalk()],
            "no channel tags at all",
            RenderText,
            VerifierPass,
            ExtractionEmpty,
            CloseText);

        var result = await harness.Orchestrator.PlayStepAsync(SessionId);

        Assert.Equal(DramaStepStatus.Committed, result.Status);
        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(SessionId));
        Assert.NotNull(step.VerificationJson);
        using var verification = JsonDocument.Parse(step.VerificationJson!);
        Assert.Equal(2, verification.RootElement.GetProperty("attempts").GetArrayLength());

        // 1 scene + 2 renders + 1 verifier + 1 close + 1 extraction.
        Assert.Equal(6, await CountCallsAsync(harness.Db, step.StepId));
    }

    [Fact]
    public async Task PlayStep_RejectPolicy_JournalsFailedStepAndKeepsState()
    {
        var crossingViolation =
            "{\"violations\":[{\"agentId\":\"becky\",\"class\":\"Crossing\",\"kind\":\"mustIncludeMissing\","
            + "\"evidence\":\"the position did not render the planned crossing\"}]}";

        await using var harness = await Harness.CreateAsync(
            maxRepairs: 0,
            [SmallTalk()],
            RenderText,
            crossingViolation);

        var result = await harness.Orchestrator.PlayStepAsync(SessionId);

        Assert.Equal(DramaStepStatus.Failed, result.Status);
        Assert.Equal("DRAMA-VER-001", result.FailureCode);
        await AssertStateUnchangedAsync(harness);

        var failed = Assert.Single(await harness.Db.Journal.LoadStepsAsync(SessionId));
        Assert.Equal(DramaStepStatus.Failed, failed.Status);
        Assert.Contains("DRAMA-VER-001", failed.FailureJson, StringComparison.Ordinal);

        // scene + render + verifier.
        Assert.Equal(3, await CountCallsAsync(harness.Db, failed.StepId));
    }

    [Fact]
    public async Task PlayStep_OperatorPosition_IsNeverRenderedByTheEngine()
    {
        const string operatorText = "He leans against the doorframe and says nothing at all.";

        await using var harness = await Harness.CreateAsync(
            maxRepairs: 0,
            [Confide()],
            RenderText,
            VerifierPass,
            ExtractionEmpty,
            CloseText);

        var result = await harness.Orchestrator.PlayStepAsync(new DramaStepRequest(
            SessionId,
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["ken"] = operatorText },
            null));

        Assert.Equal(DramaStepStatus.Committed, result.Status);

        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(SessionId));
        using var renders = JsonDocument.Parse(step.RendersJson!);
        var root = renders.RootElement;

        // The journal payload stores the shared scene ONCE at the root (ARCHITECTURE-V2 12.1a); a position record carries
        // its own public only when it is not the scene, which is the operator position's text here.
        Assert.Equal("The room holds its breath while the moment finds its shape.", root.GetProperty("scene").GetString());
        var records = root.GetProperty("positions");
        Assert.Equal(2, records.GetArrayLength());

        JsonElement? operatorRecord = null;
        foreach (var record in records.EnumerateArray())
        {
            if (string.Equals(record.GetProperty("agentId").GetString(), "ken", StringComparison.Ordinal))
            {
                operatorRecord = record;
                continue;
            }

            Assert.False(
                record.TryGetProperty("public", out _),
                "an engine position's public is the shared scene, so it must not be repeated on the position record.");
        }

        Assert.True(operatorRecord.HasValue, "the operator position must still be journaled as a position record.");
        Assert.Equal(operatorText, operatorRecord!.Value.GetProperty("public").GetString());
        Assert.Equal(0, operatorRecord.Value.GetProperty("callIds").GetArrayLength());

        // The request's operator text is the journaled input the retry path replays (DRAMA-JRN-001 input round-trip).
        using var input = JsonDocument.Parse(step.InputJson);
        Assert.Equal(
            operatorText,
            input.RootElement.GetProperty("operatorPositions").GetProperty("ken").GetString());

        var renderPrompts = 0;
        foreach (var request in harness.Completion.Requests)
        {
            if (request.System.Contains("You render exactly one character", StringComparison.Ordinal))
            {
                renderPrompts++;
            }
        }

        Assert.Equal(1, renderPrompts);
    }

    [Fact]
    public async Task PlayStep_OperatorPositionWithoutText_IsStillDramaConfiguration002()
    {
        await using var harness = await Harness.CreateAsync(
            maxRepairs: 0,
            [Confide()],
            RenderText,
            VerifierPass,
            ExtractionEmpty,
            CloseText);

        var exception = await Assert.ThrowsAsync<DramaConfigurationException>(() =>
            harness.Orchestrator.PlayStepAsync(new DramaStepRequest(
                SessionId,
                new SortedDictionary<string, string>(StringComparer.Ordinal),
                null)));

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains("operator", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(
            await harness.Db.Journal.LoadCommittedStepsAsync(SessionId),
            step => step.Status == DramaStepStatus.Committed);
    }

    /// <summary>
    /// The observed duplication (session bfb5b3a8): a two-position step journaled the shared scene once per position, so
    /// the reader printed it once per character. The payload now stores it once, and the transcript the workspace builds
    /// from that payload shows it once and attributes each position's private material to its own character.
    /// </summary>
    [Fact]
    public async Task PlayStep_TwoPositions_JournalsTheSceneOnceAndKeepsEachPositionsPrivateMaterial()
    {
        const string beckyRender =
            "<public>Becky's own account of the beat.</public><private>She wonders whether he noticed the ring.</private>";
        const string deanRender =
            "<public>Dean's own account of the beat.</public><private>He decides not to say anything yet.</private>";
        const string sceneText = "The room holds its breath while the moment finds its shape.";

        await using var harness = await Harness.CreateAsync(
            maxRepairs: 0,
            [Duo()],
            beckyRender,
            deanRender,
            VerifierPass,
            ExtractionEmpty,
            CloseText);

        var result = await harness.Orchestrator.PlayStepAsync(SessionId);
        Assert.Equal(DramaStepStatus.Committed, result.Status);

        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(SessionId));
        using var payload = JsonDocument.Parse(step.RendersJson!);
        var root = payload.RootElement;

        // One scene at the root, and no engine position repeats it: the old "renders" array is gone.
        Assert.False(root.TryGetProperty("renders", out _));
        Assert.Equal(sceneText, root.GetProperty("scene").GetString());
        var positions = root.GetProperty("positions");
        Assert.Equal(2, positions.GetArrayLength());
        foreach (var position in positions.EnumerateArray())
        {
            Assert.False(position.TryGetProperty("public", out _));
        }

        var transcript = DramaTranscriptBuilder.Build([step], harness.Head, DramaFixtures.Timeframe());
        var entries = transcript
            .Where(line => line.Entry is not null)
            .Select(line => line.Entry!)
            .ToList();

        // (a) the scene text appears in exactly one entry: the step's narrative paragraph.
        var sceneEntries = entries
            .Where(entry => entry.Segments.Any(segment => segment.Text.Contains(sceneText, StringComparison.Ordinal)))
            .ToList();
        var sceneEntry = Assert.Single(sceneEntries);
        Assert.Equal(TranscriptEntryKind.Narrative, sceneEntry.Kind);

        // (b) each position's private text still appears, in the entry attributed to that character.
        foreach (var position in positions.EnumerateArray())
        {
            var agentId = position.GetProperty("agentId").GetString();
            var privateText = position.GetProperty("private").GetString();
            Assert.False(string.IsNullOrWhiteSpace(privateText), "the fixture must journal a private channel per position.");

            var entry = Assert.Single(entries, candidate => string.Equals(candidate.ActorName, agentId, StringComparison.Ordinal));
            Assert.Contains(
                entry.Segments,
                segment => segment.Style == TranscriptSegmentStyle.Private
                    && string.Equals(segment.Text, privateText, StringComparison.Ordinal));
        }
    }

    [Fact]
    public async Task PlayStep_ClosingStep_MarksTheSessionCompleted()
    {
        var closing = Closing();
        var completion = new Completion(
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            closing.Id);

        await using var harness = await Harness.CreateAsync(
            maxRepairs: 0,
            [SmallTalk(), closing],
            completion,
            RenderText,
            VerifierPass,
            ExtractionEmpty,
            CloseText);

        var result = await harness.Orchestrator.PlayStepAsync(SessionId);

        Assert.Equal(DramaStepStatus.Committed, result.Status);
        Assert.Equal(DramaStepKind.Closing, result.Kind);
        Assert.True(result.SessionCompleted);

        var session = await harness.Db.Sessions.GetSessionAsync(SessionId);
        Assert.NotNull(session);
        Assert.Equal(DramaSessionStatus.Completed, session!.Status);
        Assert.Equal(2, session.HeadStepIndex);
        Assert.Contains(closing.Id, session.CompletionJson!, StringComparison.Ordinal);

        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(SessionId));
        Assert.Equal(DramaStepKind.Closing, step.Kind);
        Assert.Equal(step.ClockStart, step.ClockEnd);
    }

    [Fact]
    public async Task PlayToEnd_ClosingScheduled_StopsAtCompleted()
    {
        var closing = Closing();
        var completion = new Completion(
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            closing.Id);

        await using var harness = await Harness.CreateAsync(
            maxRepairs: 0,
            [SmallTalk(), closing],
            completion,
            RenderText,
            VerifierPass,
            ExtractionEmpty,
            CloseText);

        var result = await harness.Orchestrator.PlayToEndAsync(SessionId, maxSteps: 5);

        Assert.True(result.Completed);
        Assert.False(result.LimitReached);
        Assert.Null(result.FailedStep);
        Assert.Single(result.Steps);
        Assert.True(result.Steps[0].SessionCompleted);
    }

    private static async Task AssertStateUnchangedAsync(Harness harness)
    {
        var session = await harness.Db.Sessions.GetSessionAsync(SessionId);
        Assert.NotNull(session);
        Assert.Equal(1, session!.HeadStepIndex);
        Assert.Equal(DramaSessionStatus.Ready, session.Status);
        Assert.Empty(await harness.Db.Journal.LoadCommittedStepsAsync(SessionId));

        var snapshot = await harness.Db.Journal.LoadLatestSnapshotAsync(SessionId);
        Assert.NotNull(snapshot);
        Assert.Equal(1, snapshot!.StepIndex);
        Assert.Equal(StateHasher.Compute(harness.Head), snapshot.StateHash);
    }

    private static async Task<int> CountCallsAsync(DramaTestDb db, string stepId)
    {
        await using var connection = db.OpenConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM DramaLlmCalls WHERE StepId = $stepId;";
        command.Parameters.AddWithValue("$stepId", stepId);
        return Convert.ToInt32(await command.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture);
    }

    private static StoryletEntry SmallTalk()
        => DramaFixtures.MakeStorylet(
            "party.smalltalk",
            roles: [DramaFixtures.Role("wife")],
            tags: ["agenda:socialize", "content:flirt"],
            interest: "10");

    private static StoryletEntry Confide()
        => DramaFixtures.MakeStorylet(
            "party.confide",
            roles: [DramaFixtures.Role("wife", order: 0), DramaFixtures.Role("husband", order: 1)],
            tags: ["agenda:socialize"],
            interest: "10");

    /// <summary>Two ENGINE positions (wife and other-man), so a step renders two characters in the same scene.</summary>
    private static StoryletEntry Duo()
        => DramaFixtures.MakeStorylet(
            "party.duo",
            roles: [DramaFixtures.Role("wife", order: 0), DramaFixtures.Role("other-man", order: 1)],
            tags: ["agenda:socialize"],
            interest: "10");

    private static StoryletEntry Closing()
        => DramaFixtures.MakeStorylet(
            "closing.the-party",
            initiatorRole: null,
            world: true,
            preconditions: "true",
            roles: [DramaFixtures.Role("wife")],
            tags: ["content:closing"],
            interest: "10",
            closesBasins: ["arc.party:unnamed"],
            cooldown: new StoryletCooldown(null, 1, new StoryletScope()));

    internal sealed class Harness : IAsyncDisposable
    {
        private Harness(
            DramaTestDb db,
            ScriptedCompletionClient completion,
            RecordingDebugSink sink,
            RecordingProjector projector,
            DramaStepOrchestrator orchestrator,
            DramaState head)
        {
            Db = db;
            Completion = completion;
            Sink = sink;
            Projector = projector;
            Orchestrator = orchestrator;
            Head = head;
        }

        internal DramaTestDb Db { get; }

        internal ScriptedCompletionClient Completion { get; }

        internal RecordingDebugSink Sink { get; }

        internal RecordingProjector Projector { get; }

        internal DramaStepOrchestrator Orchestrator { get; }

        internal DramaState Head { get; }

        internal static async Task<Harness> CreateAsync(
            int maxRepairs,
            IReadOnlyList<StoryletEntry> storylets,
            params string[] responses)
            => await CreateAsync(maxRepairs, storylets, null, responses);

        internal static async Task<Harness> CreateAsync(
            int maxRepairs,
            IReadOnlyList<StoryletEntry> storylets,
            Completion? completion,
            params string[] responses)
            => await CreateCoreAsync(
                maxRepairs,
                storylets,
                completion,
                _ => new RecordingProjector(),
                DramaProjectionPolicy.Default,
                responses);

        /// <summary>
        /// T-S2-41: the projection seam under test. The caller supplies a factory because the harness owns the temp
        /// database the real <c>CompatibilityProjector</c> must read and write.
        /// </summary>
        internal static async Task<Harness> CreateWithProjectorAsync(
            int maxRepairs,
            IReadOnlyList<StoryletEntry> storylets,
            Func<DramaTestDb, IDramaStepProjector> projectorFactory,
            params string[] responses)
            => await CreateCoreAsync(
                maxRepairs,
                storylets,
                null,
                projectorFactory,
                DramaProjectionPolicy.Default,
                responses);

        /// <summary>
        /// The projection seam with an explicit drain policy, so a test can exercise a timeout or a retry budget without
        /// waiting the production 30s/attempt.
        /// </summary>
        internal static async Task<Harness> CreateWithProjectorAndPolicyAsync(
            int maxRepairs,
            IReadOnlyList<StoryletEntry> storylets,
            Func<DramaTestDb, IDramaStepProjector> projectorFactory,
            DramaProjectionPolicy projectionPolicy,
            params string[] responses)
            => await CreateCoreAsync(maxRepairs, storylets, null, projectorFactory, projectionPolicy, responses);

        private static async Task<Harness> CreateCoreAsync(
            int maxRepairs,
            IReadOnlyList<StoryletEntry> storylets,
            Completion? completion,
            Func<DramaTestDb, IDramaStepProjector> projectorFactory,
            DramaProjectionPolicy projectionPolicy,
            params string[] responses)
        {
            var db = await DramaTestDb.CreateAsync();
            var completionClient = new ScriptedCompletionClient(responses);
            var sink = new RecordingDebugSink();
            var recordingProjector = new RecordingProjector();
            var projector = projectorFactory(db);
            var model = new FixedModelResolver(AppFunction.DramaRender);

            var render = new DramaRenderClient(completionClient, model);
            var verifier = new DramaVerifierClient(completionClient, new FixedModelResolver(AppFunction.DramaVerifier));
            var close = new DramaCloseClient(completionClient, new FixedModelResolver(AppFunction.DramaNarrativeClose));
            var extraction = new DramaExtractionClient(completionClient, new FixedModelResolver(AppFunction.DramaExtraction));
            var repairLoop = new RepairLoop(render, verifier, sink);
            var catalog = BuildCatalog(maxRepairs, storylets);

            var head = DramaFixtures.State(
                agents: DefaultAgents(),
                dyads: [DramaFixtures.Dyad("becky", "dean")],
                clockMinute: 0,
                // The prologue is step 1 of every session and establishes only, so these fixtures start from "genesis
                // plus the played prologue": head step 1, first played moment step 2.
                stepIndex: 1,
                completion: completion);

            await db.Journal.WriteSnapshotAsync(head);

            var now = DateTime.UtcNow;
            var session = new DramaSessionRecord(
                SessionId,
                ScenarioId,
                DramaSessionStatus.Ready,
                42L,
                "{}",
                JsonSerializer.Serialize(DramaFixtures.Settings(), DramaJson.Options),
                1,
                StateHasher.Compute(head),
                1,
                null,
                now,
                now);
            await db.Sessions.UpsertSessionAsync(session);

            // B-193 section 8.2 / I-19: the step prompt states the genesis-selected preset, so the fixture carries an
            // accepted seed for the head state it fabricates (the preset descriptions live in BuildCatalog).
            await db.Sessions.UpsertSeedAsync(new DramaGenesisSeedRecord(
                SessionId,
                GenesisSeedStatus.Accepted,
                DreamGenClone.Application.RolePlay.Drama.GenesisSeedMode.AutoAccept,
                JsonSerializer.Serialize(GenesisDraftBuilder.Build(GenesisTestData.Input()).Seed, DramaJson.Options),
                "[]",
                "Harness",
                now,
                null,
                now,
                now));

            var orchestrator = new DramaStepOrchestrator(
                db.Sessions,
                db.Journal,
                new DramaReplayer(db.Journal),
                new DramaStepCatalogBuilder(catalog),
                close,
                extraction,
                repairLoop,
                projector,
                sink,
                projectionPolicy);

            return new Harness(db, completionClient, sink, recordingProjector, orchestrator, head);
        }

        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }

    private static IReadOnlyList<AgentRuntime> DefaultAgents()
        =>
        [
            DramaFixtures.Agent("becky", "wife", characterDefinitionId: "char.becky"),
            DramaFixtures.Agent("dean", "other-man", characterDefinitionId: "char.dean"),
            DramaFixtures.Agent("ken", "husband", control: AgentControl.Operator, characterDefinitionId: "char.ken"),
        ];

    private static InMemoryDramaCatalogStore BuildCatalog(int maxRepairs, IReadOnlyList<StoryletEntry> storylets)
    {
        var catalog = new InMemoryDramaCatalogStore();
        catalog.AddPayload(CatalogKinds.EngineSettings, "engine", "Global", BuildEngineSettings());
        catalog.AddPayload(CatalogKinds.VerifierPolicy, "verifier.default", "Global", BuildVerifierPolicy(maxRepairs));
        catalog.AddPayload(CatalogKinds.TimeframeProfile, "timeframe.the-party", "Global", DramaFixtures.Timeframe());
        catalog.AddPayload(CatalogKinds.WritingStyle, "style.sultry", "Global", BuildWritingStyle());
        catalog.AddPayload(CatalogKinds.TempoBounds, "tempo.steady", "Global", new TempoBounds(TempoMode.Scene, new WordRange(1, 500)));

        // S2: the authored pacing table.
        foreach (var (id, payload) in DramaFixtures.PacingBudgets())
        {
            catalog.AddPayload(CatalogKinds.PacingBudget, id, "Global", payload);
        }

        // D-142: the scene-kind table.
        foreach (var (id, payload) in DramaFixtures.ActSituations())
        {
            catalog.AddPayload(CatalogKinds.ActSituation, id, "Global", payload);
        }

        // D-379/D-379B: the budget policy's cells and per-kind packets (the load requires all four packets).
        foreach (var (id, payload) in DramaFixtures.BudgetPolicies())
        {
            catalog.AddPayload(CatalogKinds.ActBudgetPolicy, id, "Global", payload);
        }

        foreach (var (id, payload) in DramaFixtures.BudgetPolicyPackets())
        {
            catalog.AddPayload(CatalogKinds.ActBudgetPolicyPacket, id, "Global", payload);
        }

        for (var rung = 1; rung <= 5; rung++)
        {
            catalog.AddPayload(
                CatalogKinds.IntensityRung,
                "rung." + rung,
                "Global",
                new IntensityRung(
                    rung,
                    "Rung " + rung,
                    new IntensityDirectives("scene", "prose", "voice", "tone", "focus", "heat"),
                    ["keep it grounded"],
                    ["purple prose"],
                    "Committed",
                    // D-437 (§0 ruling 1): the rung's authored explicit-dialogue ceiling — the ruled map 1=X0, 2=X1,
                    // 3=X1, 4=X2, 5=X3, required by the validator, never inferred.
                    SpeechExplicitnessCeiling: rung switch
                    {
                        1 => 0,
                        2 or 3 => 1,
                        4 => 2,
                        _ => 3,
                    }));
        }

        catalog.AddPayload(CatalogKinds.ScenarioSetup, ScenarioId, "Scenario:" + ScenarioId, BuildScenarioSetup(storylets[0].Id));

        foreach (var entry in storylets)
        {
            catalog.AddPayload(CatalogKinds.Storylet, entry.Id, "Global", entry.Payload);
        }

        foreach (var (id, voice) in new[]
        {
            ("char.becky", "becky's voice is warm and watchful"),
            ("char.dean", "dean's voice is easy and amused"),
            ("char.ken", "ken's voice is quiet and deliberate"),
        })
        {
            catalog.AddPayload(CatalogKinds.CharacterDefinition, id, "Global", BuildCharacterDefinition(id, voice));
        }

        // B-193 section 8.2: the preset entries the accepted fixture seed references (see CreateCoreAsync).
        foreach (var id in new[] { "wife.devoted", "husband.caring", "om.charmer", "bg.host" })
        {
            catalog.AddPayload(
                CatalogKinds.CharacterPreset,
                id,
                "Global",
                new CharacterPreset(PresetLayer.Personality, [], [], null, null, null, null, null, null, null));
        }

        catalog.AddPayload(
            CatalogKinds.CharacterPreset,
            "sexself.balanced",
            "Global",
            new CharacterPreset(PresetLayer.SexualSelf, [], [], null, null, null, null, null, null, null));

        return catalog;
    }

    private static EngineSettings BuildEngineSettings()
        => new(
            SnapshotEveryK: 1,
            PromptRetentionSteps: 100,
            SuggestionsTopK: 3,
            TendencyInfluenceCap: 0.5m,
            GenesisClickSpread: 5m,
            MaxRepairsGenesis: 1,
            SectionBudgets: new SectionBudgets(20000, 20000, 20000, 20000, 20000, 20000, 20000, 20000, 20000, 20000, 2000),
            ChannelFormat: new DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.ChannelFormat("public", "covert", "private"),
            ModelSeeds: [],
            AutoPlay: new AutoPlay(5),
            SessionDefaults: new SessionDefaults(0m, 1m, 1, 5, GenesisMode.Review), CloseExtraction: false,
        Commitments: CommitmentFixtures.Settings, ExposureRisk: DramaFixtures.ExposureRisk());

    private static VerifierPolicy BuildVerifierPolicy(int maxRepairs)
        => new(
            maxRepairs,
            new SortedDictionary<string, VerifierAction>(StringComparer.Ordinal)
            {
                ["Crossing"] = VerifierAction.RejectStep,
                ["Disclosure"] = VerifierAction.RejectStep,
                ["Perception"] = VerifierAction.RejectStep,
                ["Commitment"] = VerifierAction.RejectStep,
                ["Presence"] = VerifierAction.AcceptWithDeviation,
                ["Style"] = VerifierAction.AcceptWithDeviation,
                ["Tempo"] = VerifierAction.AcceptWithDeviation,
                ["Format"] = VerifierAction.RejectStep,
                ["Leak"] = VerifierAction.RejectStep,
                ["Boundary"] = VerifierAction.RejectStep,
                ["WardrobeContinuity"] = VerifierAction.RejectStep,
            },
            new DeterministicVerifierSettings(20, true, true));

    private static WritingStyle BuildWritingStyle()
        => new(["keep the prose tactile"], "third", "past", ["purple prose"]);

    private static ScenarioSetup BuildScenarioSetup(string openingStoryletId)
        => new(
            TimeframeId: "timeframe.the-party",
            WritingStyleId: "style.sultry",
            Cast:
            [
                new CastMember("becky", "becky", "char.becky", "wife", CastControl.Engine, true, []),
                new CastMember("dean", "dean", "char.dean", "other-man", CastControl.Engine, true, []),
                new CastMember("ken", "ken", "char.ken", "husband", CastControl.OperatorChoice, true, []),
            ],
            Pairs: [],
            Couples: [],
            Arrangement: "monogamous",
            Locations:
            [
                new LocationDefinition(
                    "living-room", "Living room", null, 30m, [], "A room used by the tests.",
                    Surfaces: ["floor", "seat", "wall"],
                    UndressLimit: "partial",
                    Facilities: [],
                    Sound: "muffled",
                    WalkIn: true,
                    Opportunity: "some",
                    OwnerRole: "shared"),
                new LocationDefinition(
                    "kitchen", "Kitchen", null, 60m, [], "A room used by the tests.",
                    Surfaces: ["counter", "floor", "wall"],
                    UndressLimit: "none",
                    Facilities: ["water"],
                    Sound: "carries",
                    WalkIn: true,
                    Opportunity: "brief",
                    OwnerRole: "shared"),
            ],
            StartPresence:
            [
                new Presence("becky", "living-room"),
                new Presence("dean", "living-room"),
                new Presence("ken", "living-room"),
            ],
            OpeningStoryletIds: [openingStoryletId],
            Tendencies: [],
            BoundaryRuleIds: [],
            SessionDefaults: null,
            SettingAnchor: "A small party in a house; the evening is just beginning and the couple has just arrived.",
            // The prologue is derived from the setup on every catalog load, so a fixture setup needs its premise and the
            // authored opening the prologue must establish.
            Premise: new ScenarioPremise(
                "A small party of friends and co-workers, staying the night.",
                "A house with a garden and a hot tub.",
                "An evening, a night, and a morning."),
            OpeningTitle: "Arrival",
            OpeningText: "The couple has just arrived at the party house, and the party has not started yet.",
            Environments:
            [
                new ScenarioEnvironment("party", "The party", "high", "critical", "long", "true"),
            ],
            DefaultEnvironmentId: "party");

    private static CharacterDefinition BuildCharacterDefinition(string id, string voice)
        => new(
            new CharacterIdentity(CharacterIdentitySource.ScenarioCharacter, id),
            new CharacterPresets(BuildPreset(), BuildPreset(), null),
            null,
            [],
            [],
            voice,
            Description: null,
            PhysicalAttributes: null,
            BaseStats: null,
            // D-437 (§0 ruling 3): the catalog validator requires every cast member's authored speech profile — a
            // fixture character authors one real profile within the bands, never a default the loader infers.
            SpeechProfile: new SpeechProfile(2, 5, 1, 3, SpeechHusbandReference.Mention));

    private static PresetOptions BuildPreset()
        => new([new PresetOption("preset.default", 1m)]);

    internal sealed class RecordingDebugSink : IRolePlayDebugEventSink
    {
        public List<RolePlayDebugEventRecord> Events { get; } = [];

        public Task WriteAsync(RolePlayDebugEventRecord record, CancellationToken cancellationToken = default)
        {
            Events.Add(record);
            return Task.CompletedTask;
        }
    }

    internal sealed class RecordingProjector : IDramaStepProjector
    {
        public Task<DramaProjectionResult> ProjectAsync(
            DramaProjectionRequest request,
            CancellationToken cancellationToken = default)
            => Task.FromResult(DramaProjectionResult.Projected("turn-" + request.StepIndex));
    }
}

/// <summary>
/// The small in-memory catalog fixture: it holds one active version per <c>(kind, scope, entryId)</c> and implements the
/// scope query the step catalog builder reads. Only the query surface is implemented; the editor/seeder methods are not
/// part of the orchestrator's contract.
/// </summary>
internal sealed class InMemoryDramaCatalogStore : IDramaCatalogStore
{
    private readonly List<DramaCatalogEntry> _entries = [];

    public void AddPayload<T>(string kind, string entryId, string scope, T payload)
        => AddPayloadJson(kind, entryId, scope, JsonSerializer.Serialize(payload, DramaJson.Options));

    public void AddPayloadJson(string kind, string entryId, string scope, string payloadJson)
    {
        _entries.Add(new DramaCatalogEntry(
            kind,
            entryId,
            1,
            scope,
            DramaCatalogStatus.Active,
            DramaCatalogOrigin.ContentPack,
            "test-pack",
            entryId,
            "test entry",
            "{\"source\":[\"test\"]}",
            payloadJson,
            "hash-" + entryId,
            DateTime.UtcNow,
            "test"));
    }

    public Task<DramaCatalogEntry?> GetCurrentAsync(string kind, string entryId, CancellationToken cancellationToken = default)
    {
        var current = Current(kind, entryId, null);
        return Task.FromResult(current);
    }

    public Task<IReadOnlyList<DramaCatalogEntry>> GetHistoryAsync(string kind, string entryId, CancellationToken cancellationToken = default)
    {
        var history = new List<DramaCatalogEntry>();
        foreach (var entry in _entries)
        {
            if (string.Equals(entry.Kind, kind, StringComparison.Ordinal)
                && string.Equals(entry.EntryId, entryId, StringComparison.Ordinal))
            {
                history.Add(entry);
            }
        }

        history.Sort((left, right) => left.Version.CompareTo(right.Version));
        return Task.FromResult<IReadOnlyList<DramaCatalogEntry>>(history);
    }

    public Task<DramaCatalogEntry> EditAsync(DramaCatalogEntry newContent, CancellationToken cancellationToken = default)
        => throw new NotSupportedException("The orchestrator tests do not edit the catalog.");

    public Task<DramaCatalogEntry> RetireAsync(string kind, string entryId, CancellationToken cancellationToken = default)
        => throw new NotSupportedException("The orchestrator tests do not retire catalog entries.");

    public Task<IReadOnlyList<DramaCatalogEntry>> QueryAsync(
        string kind,
        string scope,
        DramaCatalogStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var result = new List<DramaCatalogEntry>();
        var ids = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var entry in _entries)
        {
            if (string.Equals(entry.Kind, kind, StringComparison.Ordinal)
                && string.Equals(entry.Scope, scope, StringComparison.Ordinal))
            {
                ids.Add(entry.EntryId);
            }
        }

        foreach (var id in ids)
        {
            var current = Current(kind, id, scope);
            if (current is null)
            {
                continue;
            }

            if (status is not null && current.Status != status)
            {
                continue;
            }

            result.Add(current);
        }

        return Task.FromResult<IReadOnlyList<DramaCatalogEntry>>(result);
    }

    public Task<DramaSeedResult> SeedAsync(DramaCatalogEntry packEntry, CancellationToken cancellationToken = default)
        => throw new NotSupportedException("The orchestrator tests do not seed the catalog.");

    private DramaCatalogEntry? Current(string kind, string entryId, string? scope)
    {
        DramaCatalogEntry? current = null;
        foreach (var entry in _entries)
        {
            if (!string.Equals(entry.Kind, kind, StringComparison.Ordinal)
                || !string.Equals(entry.EntryId, entryId, StringComparison.Ordinal))
            {
                continue;
            }

            if (scope is not null && !string.Equals(entry.Scope, scope, StringComparison.Ordinal))
            {
                continue;
            }

            if (current is null || entry.Version > current.Version)
            {
                current = entry;
            }
        }

        return current;
    }
}

