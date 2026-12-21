using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;

namespace DreamGenClone.Tests.RolePlay.Drama.Orchestration;

/// <summary>
/// D-192 (2026-12-05): the close call writes the step's SUMMARY, a recap. It is not story prose, so it is not extracted,
/// boundary-checked or relocation-checked: the old D-034/D-045 close extraction is retired. A fact that exists only in
/// the summary is not a fact of the beat.
/// </summary>
public sealed class SummaryIsNotExtractedTests
{
    private const string SceneGroundedFact =
        """{"facts":[{"agentId":"becky","factTypeId":"confided","args":{"a":"becky","b":"ken"},"channel":"Public","confidence":0.85,"evidenceSpan":"the moment finds its shape"}]}""";

    private const string SummaryGroundedFact =
        """{"facts":[{"agentId":"becky","factTypeId":"confided","args":{"a":"becky","b":"ken"},"channel":"Public","confidence":0.85,"evidenceSpan":"the moment settles between them"}]}""";

    private const string Adjudication = """{"establishes":true}""";

    [Fact]
    public async Task AFactOnlyTheSummaryStates_IsNotCommitted()
    {
        await using var harness = await DramaStepHarness.CreateWithCloseExtractionAsync(
            0,
            [QuietBeat()],
            [ConfidedFactType()],
            DramaStepHarness.RenderText,     // the position render
            DramaStepHarness.VerifierPass,   // the verifier
            SceneGroundedFact,               // the scene extraction: one fact
            Adjudication,                    // its adjudication
            DramaStepHarness.CloseText,      // the summary render
            SummaryGroundedFact,             // the old close-extraction answer: must not be consumed
            Adjudication,
            SummaryGroundedFact,
            Adjudication);

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);
        Assert.Equal(DramaStepStatus.Committed, result.Status);

        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));
        var prose = StepProse.Parse(step.RendersJson!, "step");
        Assert.Equal(DramaStepHarness.CloseText, prose.Summary);

        // The summary is stored and displayed, but it writes no fact: only the scene's one `confided` is committed.
        Assert.Equal(1, (step.FactsJson ?? string.Empty).Split("\"confided\"").Length - 1);
    }

    private static StoryletEntry QuietBeat()
        => DramaFixtures.MakeStorylet(
            "wife.sits-quietly",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("husband", order: 1, renders: false)],
            tags: ["agenda:socialize"],
            location: DramaFixtures.LivingRoom);

    private static FactTypeEntry ConfidedFactType()
        => DramaFixtures.MakeFactType(
            "confided",
            effects: ["add(agent(a).affect.tension, 3)"],
            influence: [],
            outcomeClass: OutcomeClass.Disclosure,
            observability: FactObservability.Observable);

    [Fact]
    public async Task AFailedSummary_DoesNotFailTheStep()
    {
        await using var harness = await DramaStepHarness.CreateWithCloseAsync(
            0,
            [QuietBeat()],
            [ConfidedFactType()],
            new ThrowingCloseClient(),
            DramaClosePolicy.Default,
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            SceneGroundedFact,
            Adjudication);

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);
        Assert.Equal(DramaStepStatus.Committed, result.Status);

        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));
        Assert.Null(StepProse.Parse(step.RendersJson!, "step").Summary);
    }

    [Fact]
    public async Task ATimedOutSummary_DoesNotFailTheStep()
    {
        await using var harness = await DramaStepHarness.CreateWithCloseAsync(
            0,
            [QuietBeat()],
            [ConfidedFactType()],
            new HangingCloseClient(),
            new DramaClosePolicy(0.01),
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            SceneGroundedFact,
            Adjudication);

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);
        Assert.Equal(DramaStepStatus.Committed, result.Status);

        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));
        Assert.Null(StepProse.Parse(step.RendersJson!, "step").Summary);
    }

    private sealed class ThrowingCloseClient : IDramaCloseClient
    {
        public Task<CloseCallResult> CloseAsync(CloseRequest request, CancellationToken cancellationToken = default)
            => throw new DramaConfigurationException("DRAMA-SUM-002", "summary unavailable");
    }

    private sealed class HangingCloseClient : IDramaCloseClient
    {
        public async Task<CloseCallResult> CloseAsync(CloseRequest request, CancellationToken cancellationToken = default)
        {
            await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
            throw new DramaConfigurationException("DRAMA-SUM-002", "unreachable");
        }
    }
}
