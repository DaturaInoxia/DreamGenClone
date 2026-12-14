using DreamGenClone.Web.Application.RolePlay.Drama.Prompts;

namespace DreamGenClone.Tests.RolePlay.Drama.Prompts;

/// <summary>
/// THE LEGACY SYSTEM PREAMBLE (2026-12-04, operator: "the first thing ... is the System prompt and section that
/// describes what the sections are for at the top"). Both prompt classes open with the writer identity, the no-same-sex
/// HARD CONSTRAINT, the build/release guidance and the section-priority legend — the legacy's exact structure.
/// </summary>
public sealed class PromptPreambleTests
{
    [Fact]
    public void TheScenePrompt_OpensWithTheLegacySystemPreamble()
    {
        var template = DramaScenePromptBuilder.SceneTemplate;

        Assert.StartsWith(
            "You are an expert creative writer specializing in immersive erotic fiction.",
            template,
            StringComparison.Ordinal);
        Assert.Contains("HARD CONSTRAINT — No same-sex content", template, StringComparison.Ordinal);
        Assert.Contains("This prompt contains labeled sections. Use them with this priority", template, StringComparison.Ordinal);
        Assert.Contains("- The CONTRACT — the beat's direction", template, StringComparison.Ordinal);
        Assert.Contains("- STYLE — prose quality, voice, heat and the word target", template, StringComparison.Ordinal);
    }

    [Fact]
    public void ThePositionPrompt_OpensWithTheLegacySystemPreamble()
    {
        var template = DramaPromptBuilder.RendererTemplate;

        Assert.StartsWith(
            "You are an expert creative writer specializing in immersive erotic fiction.",
            template.TrimStart(),
            StringComparison.Ordinal);
        Assert.Contains("Write in the assigned character's voice, perspective, and emotional state.", template, StringComparison.Ordinal);
        Assert.Contains("HARD CONSTRAINT — No same-sex content", template, StringComparison.Ordinal);
        Assert.Contains("This prompt contains labeled sections. Use them with this priority", template, StringComparison.Ordinal);
        Assert.Contains("Never use another agent's private material.", template, StringComparison.Ordinal);
    }
}
