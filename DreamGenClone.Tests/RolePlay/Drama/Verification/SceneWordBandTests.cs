using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Tests.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.RolePlay.Drama.Prompts;

namespace DreamGenClone.Tests.RolePlay.Drama.Verification;

/// <summary>
/// FIX 2: the shared scene's word band. The live step <c>3bd4af41-0280-4ed4-a22d-7704073422b3:step:7:1</c> wrote 662
/// words against a contract of 200-400. The verifier rejected it against 170-460 - position zero's band widened by the
/// tolerance - while the scene carried MULTIPLE rendering positions and the close. The band therefore scales with the
/// positions the scene renders: <c>min = sum of position mins</c>, <c>max = sum of position maxes + close allowance</c>
/// (<see cref="ContractBuilder.SceneCloseAllowanceWords"/>), widened by the policy tolerance. ARCHITECTURE-V2 section 13
/// declares a word band but no scene formula and DATA-MODEL declares no close target, so the formula is recorded as a
/// design gap on that constant rather than presented as a specification.
/// </summary>
public sealed class SceneWordBandTests
{
    /// <summary>The band in words: a three-position scene of 600 words is inside it, a single-position one is over.</summary>
    [Fact]
    public void SceneWordBand_ScalesWithTheRenderingPositions()
    {
        var positions = ThreePositions();

        Assert.Equal(new WordRange(600, 1280), ContractBuilder.SceneWordBand(positions, tolerancePercent: 0));
        Assert.Equal(new WordRange(600, 1280), ContractBuilder.SceneWordTarget(positions));

        // One position: the same 200-400 target plus the close allowance, and 600 words is over it.
        Assert.Equal(new WordRange(200, 480), ContractBuilder.SceneWordBand([positions[0]], tolerancePercent: 0));
    }

    /// <summary>Acceptance: a 3-position scene of 600 words is inside its band.</summary>
    [Fact]
    public void ThreePositionScene_Of600Words_IsInsideItsBand()
    {
        var plans = ThreePositions();
        var scene = new PositionRender(DeterministicVerifier.SceneAgentId, "<public>" + Words(600) + "</public>");

        var violations = DeterministicVerifier.Verify(new DeterministicVerifyRequest(
            plans,
            Renders(plans),
            DramaVerifyFixtures.Presence(),
            [],
            DramaVerifyFixtures.Policy(),
            DramaVerifyFixtures.Format,
            scene,
            plans));

        Assert.DoesNotContain(violations, violation => violation.Class is VerificationClass.Tempo or VerificationClass.Style);
    }

    /// <summary>Acceptance: a single-position scene of 600 words is still over its band and still fails.</summary>
    [Fact]
    public void SinglePositionScene_Of600Words_IsStillOverAndStillFails()
    {
        var plans = new[] { Position("becky") };
        var scene = new PositionRender(DeterministicVerifier.SceneAgentId, "<public>" + Words(600) + "</public>");

        var violations = DeterministicVerifier.Verify(new DeterministicVerifyRequest(
            plans,
            Renders(plans),
            DramaVerifyFixtures.Presence(),
            [],
            DramaVerifyFixtures.Policy(),
            DramaVerifyFixtures.Format,
            scene,
            plans));

        var violation = Assert.Single(violations);
        Assert.Equal(VerificationClass.Tempo, violation.Class);
        Assert.StartsWith(VerificationKinds.StopOverrun + ": ", violation.Evidence, StringComparison.Ordinal);
        Assert.Contains("600 words runs past the tolerated band 200-480", violation.Evidence, StringComparison.Ordinal);
    }

    /// <summary>
    /// The scene PROMPT must state the same band the verifier enforces. This runs the real orchestrator with two
    /// rendering positions and a scene that overruns the scaled band, then compares the prompt's "Words:" line with the
    /// band in the deterministic violation the step journaled.
    /// </summary>
    [Fact]
    public async Task ScenePrompt_StatesTheSameBandTheVerifierEnforces()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "party.duet",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            interest: "30");

        await using var harness = await DramaStepHarness.CreateAsync(
            0,
            [storylet],
            DramaStepHarness.RenderText,
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText,
            // A4: a word-band overrun is REPAIRABLE now, so the scene is re-rendered once before the step decides. The extra
            // answer is the repair render; without it the fixture exhausts its script on the repair (not on the behaviour).
            DramaStepHarness.RenderText,
            DramaStepHarness.CloseText);

        // 1,500 words is past the two-position band (1-1320 at the harness tempo 1-500 and 20% tolerance).
        harness.Completion.UseScene("<public>" + DramaVerifyFixtures.Words(1500) + "</public>");

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        // D-059 / D-068 (2026-11-26): LENGTH NEVER FAILS A BEAT. The assertion used to be "a surviving overrun is withheld" (A4);
        // the audit night showed what that costs - seven renders of a prologue that was inside the target it had been printed -
        // so a length-only miss is now ACCEPTED with the measured count journaled as a deviation, and the band is stated once.
        Assert.True(result.Status == DramaStepStatus.Committed, $"status {result.Status}: {result.FailureCode} {result.FailureMessage}");
        Assert.DoesNotContain(VerificationKinds.StopOverrun, result.FailureMessage ?? string.Empty, StringComparison.Ordinal);

        // The property this fixture exists for: the band the PROMPT states is the band the VERIFIER reports, so the writer can
        // never be judged against a number it was not given.
        var scenePrompts = harness.Completion.Requests
            .Where(request => request.System.StartsWith(DramaScenePromptBuilder.SceneTemplate, StringComparison.Ordinal))
            .ToList();
        Assert.NotEmpty(scenePrompts);
        var stated = System.Text.RegularExpressions.Regex.Match(
            scenePrompts[0].User,
            @"Length: aim for about (\d+) words \(the scene stays acceptable from (\d+) to (\d+)\)");
        Assert.True(stated.Success, "the scene prompt states no length: " + scenePrompts[0].User);

        // Every attempt states the same numbers, and the range in the prompt is the range the verifier enforces.
        Assert.All(
            scenePrompts,
            prompt => Assert.Contains(
                $"from {stated.Groups[2].Value} to {stated.Groups[3].Value}",
                prompt.User,
                StringComparison.Ordinal));
        Assert.Contains(
            $"tolerated band {stated.Groups[2].Value}-{stated.Groups[3].Value}",
            Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId)).VerificationJson ?? string.Empty,
            StringComparison.Ordinal);
    }

    private static IReadOnlyList<PositionPlan> ThreePositions()
        => [Position("becky"), Position("dean"), Position("ken")];

    private static PositionPlan Position(string agentId)
        => DramaVerifyFixtures.Position(agentId, DramaVerifyFixtures.Contract(agentId, wordMin: 200, wordMax: 400));

    private static IReadOnlyList<PositionRender> Renders(IReadOnlyList<PositionPlan> plans)
        => [.. plans.Select(plan => new PositionRender(plan.AgentId, "<public>She waits.</public>"))];

    private static string Words(int count) => DramaVerifyFixtures.Words(count);
}
