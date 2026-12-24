using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Web.Application.RolePlay;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// Pins the LoRA trigger-token placement the render handler applies before building the H3 graph. The fal realism
/// adapter requires its token at the START of the prompt; without it the LoRA contributes nothing, so a silent miss is
/// a render that ignores an adapter the operator paid for.
/// </summary>
public sealed class SceneVideoPromptTriggersTests
{
    private const string Prompt =
        "subject_definitions:\n<Picture 1> ([Shot 1] first frame): fully_preserved - the referenced content.\n";

    private static ResolvedSceneLora Lora(string fileName, string? trigger) =>
        new(fileName, 0.8, Purpose: null, TriggerToken: trigger);

    [Fact]
    public void Apply_NoLoras_ReturnsThePromptByteIdentical()
    {
        Assert.Throws<ArgumentNullException>(() => SceneVideoPromptTriggers.Apply(Prompt, null!));
        Assert.Equal(Prompt, SceneVideoPromptTriggers.Apply(Prompt, []));
    }

    [Fact]
    public void Apply_LorasWithoutTriggers_ReturnThePromptByteIdentical()
    {
        var loras = new[] { Lora("softer.safetensors", null), Lora("sexytime.safetensors", "   ") };

        Assert.Equal(Prompt, SceneVideoPromptTriggers.Apply(Prompt, loras));
    }

    [Fact]
    public void Apply_PlacesTheTokenAtTheVeryStart()
    {
        var result = SceneVideoPromptTriggers.Apply(Prompt, [Lora("h3-realism-people.safetensors", "r34l1sm")]);

        Assert.Equal("r34l1sm " + Prompt, result);
    }

    [Fact]
    public void Apply_DeduplicatesTheSameTokenAcrossTheStack()
    {
        var loras = new[]
        {
            Lora("a.safetensors", "r34l1sm"),
            Lora("b.safetensors", "R34L1SM")
        };

        var result = SceneVideoPromptTriggers.Apply(Prompt, loras);

        Assert.Equal("r34l1sm " + Prompt, result);
    }

    [Fact]
    public void Apply_KeepsStackOrder()
    {
        var loras = new[] { Lora("first.safetensors", "firsttok"), Lora("second.safetensors", "secondtok") };

        Assert.Equal("firsttok secondtok " + Prompt, SceneVideoPromptTriggers.Apply(Prompt, loras));
    }

    [Fact]
    public void Apply_LeavesAPromptThatAlreadyOpensWithTheToken()
    {
        var prefixed = "r34l1sm " + Prompt;

        Assert.Equal(prefixed, SceneVideoPromptTriggers.Apply(prefixed, [Lora("realism.safetensors", "r34l1sm")]));
    }

    [Fact]
    public void Apply_DoesNotConfuseALongerWordForTheToken()
    {
        var prompt = "r34l1smx looks like the token but is not " + Prompt;

        Assert.Equal("r34l1sm " + prompt, SceneVideoPromptTriggers.Apply(prompt, [Lora("realism.safetensors", "r34l1sm")]));
    }
}
