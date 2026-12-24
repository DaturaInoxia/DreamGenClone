using System.Reflection;
using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;

namespace DreamGenClone.Tests.RolePlay.Drama.Journal;

/// <summary>
/// B-170 T-S2-40 / ARCHITECTURE-V2 section 15: retry prose keeps the plan and the draws and only re-renders the prose;
/// retry step withdraws the attempt and draws new values. Both keep the superseded attempt in the journal.
/// </summary>
public sealed class DramaRetryTests
{
    private const string RetryRender = "<public>He answers with a slow smile and lets the silence work for him.</public>";
    private const string RetryClose = "The moment turns, and the room seems to lean in with it.";

    [Fact]
    public void RetryPlanReader_PreservesDurableEncounterIdentityAndPlanBytes()
    {
        var id = EncounterId.ForOpening(1, 1);
        var plan = DramaFixtures.Plan("party.smalltalk", stepIndex: 2) with { EncounterId = id };
        var json = JsonSerializer.Serialize(plan, DramaJson.Options);
        var reader = typeof(DramaStepOrchestrator).GetMethod(
            "DeserializePlan", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.NotNull(reader);

        var restored = Assert.IsType<StepPlan>(reader.Invoke(null, [json, 2]));

        Assert.Equal(id, restored.EncounterId);
        Assert.Equal(json, JsonSerializer.Serialize(restored, DramaJson.Options));
    }

    [Fact]
    public async Task RetryProse_KeepsThePlanAndDraws_AndOnlyReRendersTheProse()
    {
        await using var harness = await CreateLiveHarnessAsync(
            0,
            [DramaStepHarness.SmallTalk()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText,
            RetryRender,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            RetryClose);

        var first = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);
        var superseded = Assert.Single(
            await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));

        var retried = await harness.Orchestrator.RetryProseAsync(DramaStepHarness.SessionId, 2);

        Assert.Equal(DramaStepStatus.Committed, retried.Status);
        Assert.Equal(2, retried.StepIndex);
        Assert.NotEqual(first.StepId, retried.StepId);

        // The outcome does not change: same plan, same draws, no prose fact in either attempt.
        Assert.Equal(first.StateHashAfter, retried.StateHashAfter);

        var rows = await harness.Db.Journal.LoadStepsAsync(DramaStepHarness.SessionId);
        Assert.Equal(2, rows.Count);
        var old = Assert.Single(rows, row => row.Attempt == 1);
        var replacement = Assert.Single(rows, row => row.Attempt == 2);

        Assert.Equal(DramaStepStatus.Truncated, old.Status);
        Assert.Equal(DramaStepStatus.Committed, replacement.Status);
        Assert.Equal(superseded.PlanJson, replacement.PlanJson);
        Assert.Equal(superseded.DrawsJson, replacement.DrawsJson);

        // Only the prose moved: the render and the close are the new ones, and the calls are journaled for the new
        // attempt. The RenderRecord's public is now the shared scene's (ARCHITECTURE-V2 12.1a), so the position's new
        // prose is asserted on the journaled DramaRender call rather than on RendersJson.
        Assert.NotNull(replacement.RendersJson);
        Assert.DoesNotContain("holds his gaze", replacement.RendersJson!, StringComparison.Ordinal);
        var calls = await harness.Db.Journal.LoadLlmCallsAsync(DramaStepHarness.SessionId);
        var rerendered = calls.Where(call =>
            string.Equals(call.StepId, replacement.StepId, StringComparison.Ordinal)
            && string.Equals(call.Role, "DramaRender", StringComparison.Ordinal));
        Assert.Contains(rerendered, call => call.ResponseText.Contains("slow smile", StringComparison.Ordinal));
        Assert.NotNull(replacement.VerificationJson);

        // scene + render + verifier + close + extraction for the replacement attempt.
        Assert.Equal(5, await CountCallsAsync(harness, replacement.StepId));

        var head = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));
        Assert.Equal(replacement.StepId, head.StepId);
        var session = await harness.Db.Sessions.GetSessionAsync(DramaStepHarness.SessionId);
        Assert.NotNull(session);
        Assert.Equal(2, session!.HeadStepIndex);
        Assert.Equal(replacement.StateHashAfter, session.HeadStateHash);
    }

    [Fact]
    public async Task RetryProse_WithRecognizedArcs_JournalsFinalStateArcsAndReplaysCleanly()
    {
        var storylet = DramaStepHarness.SmallTalk() with
        {
            Payload = DramaStepHarness.SmallTalk().Payload with
            {
                Milestones =
                [
                    new DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.StoryletMilestone("arc.attention", "warmed", null),
                ],
            },
        };
        var recognizer = DramaFixtures.MakeRecognizer(
            "arc.attention",
            roles: [new DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.ArcRole("wife", "true")],
            milestones:
            [
                new DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.Milestone(
                    "warmed",
                    "warmed",
                    false,
                    "agent(wife).need.attention >= 55"),
            ],
            basins:
            [
                new DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.Basin(
                    "noticed",
                    "noticed",
                    "ending.noticed",
                    "agent(wife).need.attention >= 55",
                    ["closing:noticed"]),
                new DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.Basin(
                    "quiet",
                    "quiet",
                    "ending.quiet",
                    "agent(wife).need.attention < 0",
                    ["closing:quiet"]),
            ]);
        var head = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", "wife", characterDefinitionId: "char.becky"),
                DramaFixtures.Agent("dean", "other", characterDefinitionId: "char.dean"),
                DramaFixtures.Agent("ken", "husband", control: AgentControl.Operator, characterDefinitionId: "char.ken"),
            ],
            dyads: [DramaFixtures.Dyad("becky", "dean")],
            clockMinute: 0,
            stepIndex: 1);

        await using var harness = await DramaStepHarness.CreateWithStateAndRecognizersAsync(
            0,
            [storylet],
            [recognizer],
            head,
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText,
            RetryRender,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            RetryClose);

        var first = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);
        var retried = await harness.Orchestrator.RetryProseAsync(DramaStepHarness.SessionId, 2);

        Assert.Equal(DramaStepStatus.Committed, retried.Status);
        Assert.Equal(first.StateHashAfter, retried.StateHashAfter);

        var replacement = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));
        Assert.NotNull(replacement.DeltasJson);
        Assert.Contains("\"arcs\"", replacement.DeltasJson!, StringComparison.Ordinal);

        var replayed = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, 2);
        Assert.Equal(retried.StateHashAfter, replayed.StateHash);
        Assert.NotNull(replayed.State.Arcs);
        Assert.Equal("noticed", Assert.Single(replayed.State.Arcs!).Basin);
    }

    [Fact]
    public async Task RetryStep_DrawsNewValues_AndKeepsBothAttempts()
    {
        await using var harness = await CreateLiveHarnessAsync(
            0,
            [DramaStepHarness.SmallTalk()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText,
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText);

        var first = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);
        var superseded = Assert.Single(
            await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));

        var retried = await harness.Orchestrator.RetryStepAsync(DramaStepHarness.SessionId, 2)
            .WaitAsync(TimeSpan.FromSeconds(15));

        Assert.Equal(DramaStepStatus.Committed, retried.Status);
        Assert.Equal(2, retried.StepIndex);
        Assert.NotEqual(first.StepId, retried.StepId);

        var rows = await harness.Db.Journal.LoadStepsAsync(DramaStepHarness.SessionId);
        Assert.Equal(2, rows.Count);
        var old = Assert.Single(rows, row => row.Attempt == 1);
        var replacement = Assert.Single(rows, row => row.Attempt == 2);

        Assert.Equal(DramaStepStatus.Truncated, old.Status);
        Assert.Equal(DramaStepStatus.Committed, replacement.Status);
        Assert.Equal(superseded.StepId, old.StepId);

        // The attempt number is mixed into the draw seed, so the retried step draws new values.
        Assert.NotEqual(superseded.DrawsJson, replacement.DrawsJson);
        Assert.NotEqual(superseded.StateHashAfter, replacement.StateHashAfter);

        var head = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));
        Assert.Equal(replacement.StepId, head.StepId);
        var session = await harness.Db.Sessions.GetSessionAsync(DramaStepHarness.SessionId);
        Assert.NotNull(session);
        Assert.Equal(2, session!.HeadStepIndex);
        Assert.Equal(replacement.StateHashAfter, session.HeadStateHash);
    }

    [Fact]
    public async Task RetryProse_GenesisStep_IsRejected()
    {
        await using var harness = await CreateLiveHarnessAsync(
            0,
            [DramaStepHarness.SmallTalk()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText);

        await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        var exception = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => harness.Orchestrator.RetryProseAsync(DramaStepHarness.SessionId, 0));

        Assert.Equal("DRAMA-CFG-002", exception.Code);
    }

    [Fact]
    public async Task VersionOne_CannotPlayOrRetry_ButReplayIsUnchanged()
    {
        await using var harness = await CreateLiveHarnessAsync(
            0, [DramaStepHarness.SmallTalk()],
            DramaStepHarness.RenderText, DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty, DramaStepHarness.CloseText);
        await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);
        var before = await harness.Db.Sessions.GetSessionAsync(DramaStepHarness.SessionId);
        var rowsBefore = await harness.Db.Journal.LoadStepsAsync(DramaStepHarness.SessionId);
        var replayBefore = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, 2);
        await harness.Db.Sessions.UpsertSessionAsync(before! with { EngineSchemaVersion = 1 });

        foreach (var action in new Func<Task>[]
        {
            () => harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId),
            () => harness.Orchestrator.RetryStepAsync(DramaStepHarness.SessionId, 2),
            () => harness.Orchestrator.RetryProseAsync(DramaStepHarness.SessionId, 2),
        })
        {
            var error = await Assert.ThrowsAsync<DramaConfigurationException>(action);
            Assert.Equal("DRAMA-MIG-001", error.Code);
        }

        var after = await harness.Db.Sessions.GetSessionAsync(DramaStepHarness.SessionId);
        var rowsAfter = await harness.Db.Journal.LoadStepsAsync(DramaStepHarness.SessionId);
        var replayAfter = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, 2);
        Assert.Equal(before!.HeadStepIndex, after!.HeadStepIndex);
        Assert.Equal(rowsBefore, rowsAfter);
        Assert.Equal(replayBefore.StateHash, replayAfter.StateHash);
    }

    private static async Task<DramaStepHarness> CreateLiveHarnessAsync(
        int maxRepairs, IReadOnlyList<StoryletEntry> storylets, params string[] responses)
    {
        var harness = await DramaStepHarness.CreateAsync(maxRepairs, storylets, responses);
        var session = await harness.Db.Sessions.GetSessionAsync(DramaStepHarness.SessionId);
        await harness.Db.Sessions.UpsertSessionAsync(session! with { EngineSchemaVersion = 2 });
        return harness;
    }

    private static async Task<int> CountCallsAsync(DramaStepHarness harness, string stepId)
    {
        await using var connection = harness.Db.OpenConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM DramaLlmCalls WHERE StepId = $stepId;";
        command.Parameters.AddWithValue("$stepId", stepId);
        return Convert.ToInt32(await command.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture);
    }
}
