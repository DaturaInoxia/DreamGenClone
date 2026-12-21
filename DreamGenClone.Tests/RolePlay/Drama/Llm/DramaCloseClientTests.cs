using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Infrastructure.RolePlay.Drama.Llm;

namespace DreamGenClone.Tests.RolePlay.Drama.Llm;

/// <summary>T-S2-36: recorded-fixture contract tests for the DramaClose client.</summary>
public sealed class DramaCloseClientTests
{
    private const string ValidClose =
        "  The game goes on around her, and only the felt knows how still her hand has gone.  ";

    [Fact]
    public async Task Close_ValidFixture_ReturnsTrimmedTextAndJournalReadyCall()
    {
        var completion = new ScriptedCompletionClient(ValidClose);
        var client = new DramaCloseClient(completion, new FixedModelResolver(AppFunction.DramaNarrativeClose));

        var result = await client.CloseAsync(Prompt());

        Assert.Equal(
            "The game goes on around her, and only the felt knows how still her hand has gone.",
            result.Text);
        Assert.Equal("DramaNarrativeClose", result.Call.Role);
        Assert.Equal("close", result.Call.Purpose);
        Assert.Equal(1, result.Call.Attempt);
        Assert.Equal("session-1", result.Call.SessionId);
        Assert.Equal("step-1", result.Call.StepId);
        Assert.Equal("TestProvider", result.Call.ProviderName);
        Assert.Single(result.Calls);
        Assert.Equal(1, completion.Calls);
    }

    [Fact]
    public async Task Close_EmptyText_ThrowsDramaCfg002()
    {
        var completion = new ScriptedCompletionClient("   ");
        var client = new DramaCloseClient(completion, new FixedModelResolver(AppFunction.DramaNarrativeClose));

        var ex = await Assert.ThrowsAsync<DramaConfigurationException>(() => client.CloseAsync(Prompt()));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
    }

    [Fact]
    public async Task Close_MissingModelRow_ThrowsDramaCfg003WithoutCallingTheModel()
    {
        var completion = new ScriptedCompletionClient(ValidClose);
        var client = new DramaCloseClient(
            completion,
            new FixedModelResolver(AppFunction.DramaNarrativeClose, throwMissingRow: true));

        var ex = await Assert.ThrowsAsync<DramaConfigurationException>(() => client.CloseAsync(Prompt()));

        Assert.Equal("DRAMA-CFG-003", ex.Code);
        Assert.Equal(0, completion.Calls);
    }

    private static CloseRequest Prompt()
        => new(
            "session-1",
            "step-1",
            "You write the reader-facing close of a scene. One paragraph, past tense.",
            "Close the moment where her hand rests on the felt.");
}
