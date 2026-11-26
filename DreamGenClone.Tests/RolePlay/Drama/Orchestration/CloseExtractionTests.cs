using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;

namespace DreamGenClone.Tests.RolePlay.Drama.Orchestration;

/// <summary>
/// D-034/D-045 (2026-11-28): the close is mined as its OWN document and its facts are MERGED into the beat's verdict.
/// <para>
/// The first implementation re-extracted scene + close and REPLACED the verdict; a second sample of the model can omit what
/// the first found, and measured against a control night it recorded 8 escalation facts where the control recorded 11.
/// </para>
/// <para>
/// The script gives both extraction calls the SAME answer on purpose: grounding decides which call may accept it (a fact
/// whose evidence span is not in the document it came from is discarded), so the proofs do not depend on the order the
/// harness consumes its positional queue.
/// </para>
/// </summary>
public sealed class CloseExtractionTests
{
    private const string SceneGroundedFact =
        """{"facts":[{"agentId":"becky","factTypeId":"confided","args":{"a":"becky","b":"ken"},"channel":"Public","confidence":0.85,"evidenceSpan":"the moment finds its shape"}]}""";

    private const string CloseGroundedFact =
        """{"facts":[{"agentId":"becky","factTypeId":"confided","args":{"a":"becky","b":"ken"},"channel":"Public","confidence":0.85,"evidenceSpan":"the moment settles between them"}]}""";

    private const string Adjudication = """{"establishes":true}""";

    [Fact]
    public async Task AFactOnlyTheClosingParagraphStates_Commits()
    {
        var (verification, deviations) = await PlayAsync(CloseGroundedFact);

        var matching = deviations.Where(deviation => deviation.Contains("confided", StringComparison.Ordinal)).ToList();
        Assert.True(matching.Count == 1, $"expected one confided deviation, got {matching.Count}. VERIFICATION={verification}");
        Assert.Contains("settles between them", matching[0], StringComparison.Ordinal);
    }

    [Fact]
    public async Task AFactOnlyTheSceneStates_SurvivesACloseThatSaysNothingAboutIt()
    {
        var (verification, deviations) = await PlayAsync(SceneGroundedFact);

        var matching = deviations.Where(deviation => deviation.Contains("confided", StringComparison.Ordinal)).ToList();
        Assert.True(matching.Count == 1, $"expected one confided deviation, got {matching.Count}. VERIFICATION={verification}");
        Assert.Contains("finds its shape", matching[0], StringComparison.Ordinal);
    }

    /// <summary>Plays one beat with the close extraction ON and returns the step's verification JSON and its deviations.</summary>
    private static async Task<(string Verification, IReadOnlyList<string> Deviations)> PlayAsync(string facts)
    {
        await using var harness = await DramaStepHarness.CreateWithCloseExtractionAsync(
            0,
            [QuietBeat()],
            [ConfidedFactType()],
            DramaStepHarness.RenderText,     // the position render
            DramaStepHarness.VerifierPass,   // the verifier
            facts,                           // the scene extraction
            Adjudication,                    // its adjudication
            DramaStepHarness.CloseText,      // the close render
            facts,                           // the close own extraction
            Adjudication,                    // its adjudication
            facts,                           // spare
            Adjudication);

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);
        Assert.Equal(DramaStepStatus.Committed, result.Status);

        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));
        using var verification = JsonDocument.Parse(step.VerificationJson!);
        var deviations = verification.RootElement.GetProperty("reconciliation").GetProperty("deviations");
        return (step.VerificationJson!, [.. deviations.EnumerateArray().Select(deviation => deviation.GetProperty("evidence").GetString()!)]);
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
}
