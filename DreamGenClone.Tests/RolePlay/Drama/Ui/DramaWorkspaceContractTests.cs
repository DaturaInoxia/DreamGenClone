using DreamGenClone.Tests.Architecture;
using DreamGenClone.Web.Application.RolePlay;

namespace DreamGenClone.Tests.RolePlay.Drama.Ui;

/// <summary>
/// T-S2-58 workspace contract. The project has no bUnit harness, so the page's wiring is pinned in source: it is the
/// <see cref="RolePlayRoutes.DramaWorkspace"/> route, it plays through <see cref="DreamGenClone.Application.RolePlay.Drama.IDramaSessionService"/>,
/// its auto-play runs the bounded <c>DramaAutoPlay</c> loop, it renders the journal transcript through the shared
/// <c>TranscriptEntryView</c>, it shows a failed step's diagnostic code and message, and its markup never displays a
/// raw session, agent, step, or catalog id.
/// </summary>
public sealed class DramaWorkspaceContractTests
{
    private static readonly string PagePath = Path.Combine(
        TestRepositoryRoot.Find(), "DreamGenClone.Web", "Components", "Pages", "DramaWorkspace.razor");

    private static string ReadPage() => File.ReadAllText(PagePath);

    private static string ReadMarkup()
    {
        var source = ReadPage();
        var codeStart = source.IndexOf("@code", StringComparison.Ordinal);
        Assert.True(codeStart > 0, "DramaWorkspace must keep its logic in an @code block (razor style reference).");
        return source[..codeStart];
    }

    [Fact]
    public void DramaWorkspace_IsTheDramaSessionRoute()
    {
        var source = ReadPage();

        Assert.Contains($"@page \"{RolePlayRoutes.DramaWorkspace}\"", source, StringComparison.Ordinal);
        Assert.Contains("@rendermode InteractiveServer", source, StringComparison.Ordinal);
    }

    [Fact]
    public void DramaWorkspace_PlaysThroughTheSessionServiceAndTheBoundedAutoPlayLoop()
    {
        var source = ReadPage();

        Assert.Contains("@inject IDramaSessionService Drama", source, StringComparison.Ordinal);
        Assert.Contains("Drama.PlayStepAsync(sessionId, _granularity)", source, StringComparison.Ordinal);
        Assert.Contains("drama-granularity", source, StringComparison.Ordinal);
        Assert.Contains("Applies to the next beat only", source, StringComparison.Ordinal);
        Assert.Contains("DramaAutoPlay.RunAsync(Drama, sessionId, _autoPlaySteps)", source, StringComparison.Ordinal);
        Assert.Contains("Auto-play @_autoPlaySteps steps", source, StringComparison.Ordinal);
    }

    [Fact]
    public void DramaWorkspace_RendersTheJournalTranscriptThroughTheSharedEntryView()
    {
        var source = ReadPage();

        Assert.Contains("@inject IDramaJournalStore DramaJournal", source, StringComparison.Ordinal);
        Assert.Contains("DramaJournal.LoadStepsAsync(sessionId)", source, StringComparison.Ordinal);
        Assert.Contains("DramaJournal.LoadLatestSnapshotAsync(sessionId)", source, StringComparison.Ordinal);
        // The step's journaled prose is read through DramaTranscriptBuilder, which shows the shared scene once per step.
        Assert.Contains("DramaTranscriptBuilder.Build(committedSteps, head, catalog.Timeframe)", source, StringComparison.Ordinal);
        Assert.Contains("<TranscriptEntryView Entry=\"@entry\" />", source, StringComparison.Ordinal);
    }

    [Fact]
    public void DramaWorkspace_ShowsAFailedStepsCodeAndMessage()
    {
        var source = ReadPage();

        Assert.Contains("DramaStepStatus.Failed", source, StringComparison.Ordinal);
        Assert.Contains("result.FailureCode", source, StringComparison.Ordinal);
        Assert.Contains("result.FailureMessage", source, StringComparison.Ordinal);
        Assert.Contains("failedStep.FailureCode", source, StringComparison.Ordinal);
        Assert.Contains("failedStep.FailureMessage", source, StringComparison.Ordinal);
        Assert.Contains("_journalFailureCode", source, StringComparison.Ordinal);
        Assert.Contains("_journalFailureMessage", source, StringComparison.Ordinal);
        Assert.Contains("drama-failure-code", ReadMarkup(), StringComparison.Ordinal);
    }

    [Fact]
    public void DramaWorkspace_ShowsTheCastLocationsFromTheCommittedState()
    {
        var source = ReadPage();
        var markup = ReadMarkup();

        Assert.Contains("LoadPlaces(catalog, head)", source, StringComparison.Ordinal);
        Assert.Contains("_scenePlaces", source, StringComparison.Ordinal);
        Assert.Contains("_castPlaces", source, StringComparison.Ordinal);
        Assert.Contains("Where everyone is", markup, StringComparison.Ordinal);
    }

    [Fact]
    public void DramaWorkspace_MarkupDoesNotDisplayRawIds()
    {
        var markup = ReadMarkup();

        Assert.DoesNotContain("SessionId", markup, StringComparison.Ordinal);
        Assert.DoesNotContain("ScenarioId", markup, StringComparison.Ordinal);
        Assert.DoesNotContain("AgentId", markup, StringComparison.Ordinal);
        Assert.DoesNotContain("EntryId", markup, StringComparison.Ordinal);
        Assert.DoesNotContain("StepId", markup, StringComparison.Ordinal);
        Assert.DoesNotContain(".Id", markup, StringComparison.Ordinal);

        // The only url that carries the session id is the existing debug page link; it is navigation, not display.
        Assert.Contains("RolePlayRoutes.GetDebug(sessionId)", ReadPage(), StringComparison.Ordinal);
    }
}
