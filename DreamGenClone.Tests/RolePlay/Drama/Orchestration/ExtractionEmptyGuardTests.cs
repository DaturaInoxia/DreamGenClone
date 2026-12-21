using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Orchestration;

/// <summary>
/// D-039 (2026-11-26): an EMPTY extraction on a beat the page owed an event is a failure, not a silence.
/// <para>
/// The measured defect is session <c>12caf9d3</c>: the extractor answered a content-rich beat with a readable
/// <c>{"facts": []}</c>, the engine committed it, and nothing anywhere said the state might be missing what the page
/// staged. The guard is: on a beat whose LANDED outcome carried a clause, an empty answer is re-asked EXACTLY ONCE with
/// that clause named in the prompt, and a second empty answer commits the plan's own effects with a named, counted
/// <c>DRAMA-EXT-018 extractionEmpty</c> deviation.
/// </para>
/// <para>
/// The negative control matters as much as the guard: a beat with nothing to land (no checks, so no landed clause) is
/// silence by design — "the moment passes unremarked" — and must never spend a second extraction call on it.
/// </para>
/// </summary>
public sealed class ExtractionEmptyGuardTests
{
    /// <summary>
    /// A beat whose Crossing check lands and whose landed branch carries a clause: the page was told to render something,
    /// so an empty extraction is the miss the guard exists for.
    /// </summary>
    [Fact]
    public async Task AnEmptyExtractionOnALandedBeat_IsReAskedOnce_ThenCommitsWithANamedDeviation()
    {
        await using var harness = await DramaStepHarness.CreateAsync(
            maxRepairs: 0,
            storylets: [LandedBeat()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            // First answer: readable, and empty.
            DramaStepHarness.ExtractionEmpty,
            // The ONE re-ask the guard makes — it names the clause in the prompt.
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText);

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        Assert.True(
            result.Status == DramaStepStatus.Committed,
            $"{result.FailureCode}: {result.FailureMessage}");

        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));
        using var verification = JsonDocument.Parse(step.VerificationJson!);

        // The deviation is COMMITTED (reconciliation.deviations), which is where the transcript, the analyser and the
        // Director panel read it, and it carries its own code so a per-night tally can count it.
        var evidence = verification.RootElement
            .GetProperty("reconciliation")
            .GetProperty("deviations")
            .EnumerateArray()
            .Select(deviation => deviation.GetProperty("evidence").GetString())
            .ToList();
        Assert.Contains(evidence, line => line is not null
            && line.StartsWith(ProseDeviationCodes.ExtractionEmpty, StringComparison.Ordinal));
        Assert.Contains(evidence, line => line is not null && line.Contains("extractionEmpty", StringComparison.Ordinal));

        // The clause the beat owed is quoted in the record, so an operator can see WHAT was missed without the prompt.
        Assert.Contains(evidence, line => line is not null && line.Contains("She holds his gaze", StringComparison.Ordinal));
    }

    /// <summary>
    /// The negative control: a beat that decides nothing the page had to show. An empty answer is correct here, and the
    /// guard must not spend a second call on it.
    /// </summary>
    [Fact]
    public async Task AnEmptyExtractionOnABeatWithNothingToLand_IsNotReAsked()
    {
        await using var harness = await DramaStepHarness.CreateAsync(
            maxRepairs: 0,
            storylets: [QuietBeat()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText);

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        Assert.True(
            result.Status == DramaStepStatus.Committed,
            $"{result.FailureCode}: {result.FailureMessage}");

        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));
        using var verification = JsonDocument.Parse(step.VerificationJson!);

        var deviations = verification.RootElement
            .GetProperty("reconciliation")
            .GetProperty("deviations")
            .EnumerateArray()
            .Select(deviation => deviation.GetProperty("evidence").GetString())
            .ToList();
        Assert.DoesNotContain(deviations, line => line is not null
            && line.Contains(ProseDeviationCodes.ExtractionEmpty, StringComparison.Ordinal));
    }

    /// <summary>One crossing whose decided branch is the landing one, with a clause the writer had to render.</summary>
    private static StoryletEntry LandedBeat()
        => DramaFixtures.MakeStorylet(
            "wife.advance",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("husband", order: 1, renders: false)],
            tags: ["agenda:advance"],
            checks:
            [
                DramaFixtures.Check(
                    "beat",
                    subjectRole: "wife",
                    outcomeClass: OutcomeClass.Crossing,
                    propensity: "1",
                    outcomes:
                    [
                        // A clause whose terms are on the fixed render text, so the verifier has nothing to miss: this
                        // test is about the EXTRACTION guard, not about the writer.
                        DramaFixtures.Outcome("lands", mustInclude: ["She holds his gaze"]),
                        DramaFixtures.Outcome("falls-flat", mustInclude: ["the attempt is made and it goes nowhere"]),
                    ]),
            ]);

    /// <summary>One beat that resolves no check: there is nothing the page owed, so an empty answer is correct.</summary>
    private static StoryletEntry QuietBeat()
        => DramaFixtures.MakeStorylet(
            "wife.sits-quietly",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("husband", order: 1, renders: false)],
            tags: ["agenda:socialize"]);
}
