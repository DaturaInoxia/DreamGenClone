using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Prompts;

namespace DreamGenClone.Tests.RolePlay.Drama.Orchestration;

/// <summary>
/// D-169 (2026-12-04): the WRITER prompt gains the band lexicon through the real step path, not only in the builder's unit
/// test. The harness catalog carries the shipped vocabulary and the head state the fixture agents hold, so this is the
/// wiring proof: catalog load → <c>DimensionBandLexicon.Notes</c> → the scene prompt the render client receives.
/// </summary>
public sealed class DimensionBandPromptWiringTests
{
    [Fact]
    public async Task ScenePrompt_CarriesTheBandWordsForTheRenderingPositionsAgent()
    {
        await using var harness = await DramaStepHarness.CreateAsync(
            maxRepairs: 0,
            [DramaStepHarness.SmallTalk()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText);

        var step = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);
        Assert.True(step.Status != DramaStepStatus.Failed, step.FailureCode + ": " + step.FailureMessage);

        var scene = Assert.Single(
            harness.Completion.Requests,
            request => request.System.Contains("single scene that everyone present", StringComparison.Ordinal));
        var section = Section(scene.User, "## " + DramaScenePromptBuilder.StateInWordsHeading);
        Assert.Contains(DramaScenePromptBuilder.DimensionBandPurpose, section, StringComparison.Ordinal);

        // The fixture wife's authored state: need.climax 50 (mid) and boundaryFirmness 30 (low - the trait's unguarded
        // band, not the upright reading). A dimension she does not carry (need.sexual) is skipped, never defaulted.
        Assert.Contains("- Need to come - urgent:", section, StringComparison.Ordinal);
        Assert.Contains("- Boundary firmness (low means almost no boundary) - no boundary left:", section, StringComparison.Ordinal);
        Assert.DoesNotContain("need.sexual", section, StringComparison.Ordinal);
        Assert.DoesNotContain(section, character => char.IsDigit(character));
    }

    /// <summary>The block sits beside the state it words, before the contract: the writer reads register, then the decision.</summary>
    [Fact]
    public async Task ScenePrompt_PlacesTheBandWordsBesideTheState()
    {
        await using var harness = await DramaStepHarness.CreateAsync(
            maxRepairs: 0,
            [DramaStepHarness.SmallTalk()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText);

        var step = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);
        Assert.True(step.Status != DramaStepStatus.Failed, step.FailureCode + ": " + step.FailureMessage);

        var scene = Assert.Single(
            harness.Completion.Requests,
            request => request.System.Contains("single scene that everyone present", StringComparison.Ordinal));

        var state = scene.User.IndexOf("## STATE RIGHT NOW", StringComparison.Ordinal);
        var words = scene.User.IndexOf("## " + DramaScenePromptBuilder.StateInWordsHeading, StringComparison.Ordinal);
        var contract = scene.User.IndexOf("\n## CONTRACT", StringComparison.Ordinal);

        Assert.True(state >= 0, "the scene prompt carries no STATE RIGHT NOW section");
        Assert.True(words > state, "the band block must follow the state it words");
        Assert.True(contract > words, "the band block must precede the contract");
    }

    /// <summary>The text after <paramref name="heading"/> up to the next section heading.</summary>
    private static string Section(string prompt, string heading)
    {
        var start = prompt.IndexOf(heading, StringComparison.Ordinal);
        Assert.True(start >= 0, $"the prompt carries no '{heading}' section");
        var rest = prompt[(start + heading.Length)..];
        var end = rest.IndexOf("\n## ", StringComparison.Ordinal);
        return end < 0 ? rest : rest[..end];
    }
}
