using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;

namespace DreamGenClone.Tests.RolePlay.Drama.Orchestration;

/// <summary>
/// D-465: the finish chooser receives the same first-time/repeat private directives the writer contract will carry.
/// The finish selection is a second model call before the contract, so losing this context would make a first-time
/// handjob look like a repeat. No separate hard first-finish history gate is added.
/// </summary>
public sealed class FinishChoiceFirstTimeTests
{
    [Fact]
    public void FirstTimeNote_CarriesTheFirstWithThisManAndFirstCheatingDirectives()
    {
        var note = DramaStepOrchestrator.FirstTimeNoteFor(true, true);

        Assert.NotNull(note);
        Assert.Contains("This is the first time with this man", note!, StringComparison.Ordinal);
        Assert.Contains("This is the first time she has cheated", note!, StringComparison.Ordinal);
    }

    [Fact]
    public void FirstTimeNote_CarriesTheRepeatDirectivesWhenTheFlagsAreFalse()
    {
        var note = DramaStepOrchestrator.FirstTimeNoteFor(false, false);

        Assert.NotNull(note);
        Assert.Contains("She has been with this man before", note!, StringComparison.Ordinal);
        Assert.Contains("She has cheated before", note!, StringComparison.Ordinal);
        Assert.DoesNotContain("This is the first time with this man", note!, StringComparison.Ordinal);
    }

    [Fact]
    public void FirstTimeNote_IsNullWhenTheHistoryIsUnknown()
    {
        Assert.Null(DramaStepOrchestrator.FirstTimeNoteFor(null, null));
    }
}
