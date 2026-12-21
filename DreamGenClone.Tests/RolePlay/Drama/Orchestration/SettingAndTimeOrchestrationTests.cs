using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.RolePlay.Drama;
using DreamGenClone.Tests.RolePlay.Drama.Llm;
using DreamGenClone.Web.Application.RolePlay.Drama.Prompts;

namespace DreamGenClone.Tests.RolePlay.Drama.Orchestration;

/// <summary>
/// A5-01/A5-02 at the orchestrator seam: the prompts the step actually sends — not a hand-built request — carry the
/// scenario's setting anchor and the state clock. The prologue is step 1; every played moment is step 2 or later, so the
/// "party has just begun" statement and "it is 19:22" are in the scene render and in every position render.
/// </summary>
public sealed class SettingAndTimeOrchestrationTests
{
    private const string Anchor =
        "A small party in a house; the evening is just beginning and the couple has just arrived.";

    private const string RendererPrefix = "You render exactly one character's present moment";

    /// <summary>Every scene/render request actually sent carries the setting anchor and the exact clock line.</summary>
    private static void AssertRenderPromptsCarry(ScriptedCompletionClient completion, string clockLine)
    {
        var scenePrompts = completion.Requests
            .Where(request => request.System.StartsWith(DramaScenePromptBuilder.SceneTemplate, StringComparison.Ordinal))
            .ToList();
        var positionPrompts = completion.Requests
            .Where(request => request.System.Contains(RendererPrefix, StringComparison.Ordinal))
            .ToList();

        Assert.NotEmpty(scenePrompts);
        Assert.NotEmpty(positionPrompts);

        foreach (var prompt in scenePrompts.Concat(positionPrompts))
        {
            var text = prompt.System + "\n" + prompt.User;
            Assert.Contains(clockLine, text, StringComparison.Ordinal);
            Assert.Contains(Anchor, text, StringComparison.Ordinal);
            Assert.Contains("## " + SettingAndTime.Heading, text, StringComparison.Ordinal);
        }
    }
}
