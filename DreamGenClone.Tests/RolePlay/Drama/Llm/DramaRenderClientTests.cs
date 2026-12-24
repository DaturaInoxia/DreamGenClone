using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Infrastructure.RolePlay.Drama.Llm;

namespace DreamGenClone.Tests.RolePlay.Drama.Llm;

/// <summary>
/// T-S2-36: recorded-fixture contract tests for the DramaRender client — a parsed render, the channel-format failures
/// the caller repairs, and the missing-Model-Manager-row failure.
/// </summary>
public sealed class DramaRenderClientTests
{
    private const string ValidRender = """
        <public>She leans in and holds his gaze across the table while the game goes on around them and nobody notices.</public>
        <covert id="touch">her fingertips find his knee beneath the table</covert>
        <private>her pulse is loud in her ears</private>
        """;

    private const string Untagged = "She leans in, but never opens a channel tag.";

    private const string CovertWithoutId = "<public>She leans in.</public><covert>no id here</covert>";

    [Fact]
    public async Task Render_ValidFixture_ReturnsParsedRecordAndJournalReadyCall()
    {
        var completion = new ScriptedCompletionClient(ValidRender);
        var client = new DramaRenderClient(completion, new FixedModelResolver(AppFunction.DramaRender));

        var result = await client.RenderAsync(Prompt());

        var rendered = Assert.IsType<RenderCallResult.Rendered>(result);
        Assert.Equal("becky", rendered.Record.AgentId);
        Assert.StartsWith("She leans in", rendered.Record.Public, StringComparison.Ordinal);
        var covert = Assert.Single(rendered.Record.Covert);
        Assert.Equal("touch", covert.ActionId);
        Assert.Equal("her pulse is loud in her ears", rendered.Record.Private);
        Assert.Equal(rendered.Call.CallId, Assert.Single(rendered.Record.CallIds));

        Assert.Equal("DramaRender", rendered.Call.Role);
        Assert.Equal("render", rendered.Call.Purpose);
        Assert.Equal(1, rendered.Call.Attempt);
        Assert.Equal("session-1", rendered.Call.SessionId);
        Assert.Equal("step-1", rendered.Call.StepId);
        Assert.Equal(ValidRender, rendered.Call.ResponseText);
        Assert.Contains("becky", rendered.Call.ParsedJson!, StringComparison.Ordinal);
        Assert.Single(rendered.Calls);
        Assert.Equal(1, completion.Calls);
    }

    [Fact]
    public async Task Render_UntaggedOutput_ReturnsTypedParseFailureWithTheCall()
    {
        var completion = new ScriptedCompletionClient(Untagged);
        var client = new DramaRenderClient(completion, new FixedModelResolver(AppFunction.DramaRender));

        var result = await client.RenderAsync(Prompt());

        var failed = Assert.IsType<RenderCallResult.ParseFailed>(result);
        Assert.Contains(failed.Errors, error => error.Code == "CH-001");
        Assert.Single(failed.Errors, error => error.Code == "CH-004");
        Assert.Equal(Untagged, failed.RawText);
        Assert.Equal("render", failed.Call.Purpose);
        Assert.Contains("errors", failed.Call.ParsedJson!, StringComparison.Ordinal);
        Assert.Single(failed.Calls);
    }

    [Fact]
    public async Task Render_CovertWithoutId_ReturnsCh005ParseFailure()
    {
        var completion = new ScriptedCompletionClient(CovertWithoutId);
        var client = new DramaRenderClient(completion, new FixedModelResolver(AppFunction.DramaRender));

        var result = await client.RenderAsync(Prompt());

        var failed = Assert.IsType<RenderCallResult.ParseFailed>(result);
        Assert.Contains(failed.Errors, error => error.Code == "CH-005");
    }

    [Fact]
    public async Task Render_UsesTheConfiguredChannelFormat()
    {
        var format = new DreamGenClone.Domain.RolePlay.Drama.Rendering.ChannelFormat("pub", "cov", "priv");
        var completion = new ScriptedCompletionClient(
            "<pub>She leans in.</pub><cov id=\"touch\">her knee presses his</cov><priv>she smiles</priv>");
        var client = new DramaRenderClient(completion, new FixedModelResolver(AppFunction.DramaRender));

        var result = await client.RenderAsync(Prompt(format));

        var rendered = Assert.IsType<RenderCallResult.Rendered>(result);
        Assert.Equal("She leans in.", rendered.Record.Public);
        Assert.Equal("touch", Assert.Single(rendered.Record.Covert).ActionId);
        Assert.Equal("she smiles", rendered.Record.Private);
    }

    [Fact]
    public async Task Render_MissingModelRow_ThrowsDramaCfg003WithoutCallingTheModel()
    {
        var completion = new ScriptedCompletionClient(ValidRender);
        var client = new DramaRenderClient(completion, new FixedModelResolver(AppFunction.DramaRender, throwMissingRow: true));

        var ex = await Assert.ThrowsAsync<DramaConfigurationException>(() => client.RenderAsync(Prompt()));

        Assert.Equal("DRAMA-CFG-003", ex.Code);
        Assert.Equal(0, completion.Calls);
    }

    private static RenderRequest Prompt(
        DreamGenClone.Domain.RolePlay.Drama.Rendering.ChannelFormat? format = null)
        => new(
            "session-1",
            "step-1",
            "becky",
            "You are Becky. Answer with tagged channels only.",
            "Write the moment where your hand comes to rest on the felt.",
            "You sit at the green table with Dean; Ken is across the room.",
            format ?? DramaVerifyFixtures.Format);
}
