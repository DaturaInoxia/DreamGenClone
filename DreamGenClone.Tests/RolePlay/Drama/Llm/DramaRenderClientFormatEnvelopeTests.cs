using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Infrastructure.RolePlay.Drama.Llm;
using Xunit;

namespace DreamGenClone.Tests.RolePlay.Drama.Llm;

/// <summary>
/// Basalt/the OpenAI-compatible client removes the matched stop sequence from the returned content. The render client
/// stops a position at its private closing tag and the scene at its public closing tag, restores that tag before the
/// channel parser, and repeats the format rule at the end of the prompt after any SCENE SO FAR block.
/// </summary>
public sealed class DramaRenderClientFormatEnvelopeTests
{
    private static readonly ChannelFormat Format = new("public", "covert", "private");

    [Fact]
    public async Task PositionRender_StopsAtPrivateTag_AndRestoresTheStrippedClosingTag()
    {
        var scripted = new ScriptedCompletionClient("<public>the room</public>\n<private>I want this.");
        var client = new DramaRenderClient(scripted, new FixedModelResolver(AppFunction.DramaRender));

        var result = await client.RenderAsync(new RenderRequest(
            "session", "step:1", "agent", "system", "user prompt", "view", Format, IsScene: false));

        var rendered = Assert.IsType<RenderCallResult.Rendered>(result);
        Assert.Equal("I want this.", rendered.Record.Private);
        Assert.EndsWith("</private>", rendered.Call.ResponseText, StringComparison.Ordinal);
        Assert.Equal(["</private>"], scripted.StopSequences[^1]);
        Assert.Contains("FORMAT CHECK", scripted.Requests[^1].User, StringComparison.Ordinal);
        Assert.Contains("</private>", scripted.Requests[^1].User, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SceneRender_StopsAtPublicTag_AndRestoresTheStrippedClosingTag()
    {
        var scripted = new ScriptedCompletionClient("<public>The room holds its breath.");
        var client = new DramaRenderClient(scripted, new FixedModelResolver(AppFunction.DramaRender));

        var result = await client.RenderAsync(new RenderRequest(
            "session", "step:1", "scene", "system", "user prompt", "view", Format, IsScene: true));

        var rendered = Assert.IsType<RenderCallResult.Rendered>(result);
        Assert.Equal("The room holds its breath.", rendered.Record.Public);
        Assert.EndsWith("</public>", rendered.Call.ResponseText, StringComparison.Ordinal);
        Assert.Equal(["</public>"], scripted.StopSequences[^1]);
        Assert.Contains("FORMAT CHECK", scripted.Requests[^1].User, StringComparison.Ordinal);
        Assert.Contains("</public>", scripted.Requests[^1].User, StringComparison.Ordinal);
    }
}
