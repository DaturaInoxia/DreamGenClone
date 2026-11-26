using DreamGenClone.Tests.Architecture;
using DreamGenClone.Web.Application.RolePlay;

namespace DreamGenClone.Tests.RolePlay.Drama.Ui;

/// <summary>
/// T-S2-58 workspace contract. The project has no bUnit harness, so the page's wiring is pinned in source: it is the
/// <see cref="RolePlayRoutes.DramaWorkspace"/> route, it plays through <see cref="DreamGenClone.Application.RolePlay.Drama.IDramaSessionService"/>,
/// its auto-play runs the bounded <c>DramaAutoPlay</c> loop, it renders the journal transcript through the shared
/// <c>TranscriptEntryView</c>, it shows a failed step's diagnostic code and message, and its main page never displays a
/// raw session, agent, step, or catalog id. The step details popup is the one identifier surface (operator request
/// 2026-11-24): every transcript line carries the legacy workspace's right-hand button bar, and its Info button opens a
/// popup with the step's journal ids and committed director view, so the operator can direct an agent at a specific step.
/// </summary>
public sealed class DramaWorkspaceContractTests
{
    private static readonly string PagePath = Path.Combine(
        TestRepositoryRoot.Find(), "DreamGenClone.Web", "Components", "Pages", "DramaWorkspace.razor");

    private static readonly string CssPath = Path.Combine(
        TestRepositoryRoot.Find(), "DreamGenClone.Web", "wwwroot", "css", "drama-workspace.css");

    /// <summary>
    /// The razor comment that opens the page's identifier surface. Everything before it must keep naming beats and
    /// people; everything after it is the step details popup and may display the raw journal ids.
    /// </summary>
    private const string IdentifierSurfaceMarker = "IDENTIFIER SURFACE";

    private static string ReadPage() => File.ReadAllText(PagePath);

    private static string ReadMarkup()
    {
        var source = ReadPage();
        var codeStart = source.IndexOf("@code", StringComparison.Ordinal);
        Assert.True(codeStart > 0, "DramaWorkspace must keep its logic in an @code block (razor style reference).");
        return source[..codeStart];
    }

    private static string MainMarkupOnly()
    {
        var markup = ReadMarkup();
        var marker = markup.IndexOf(IdentifierSurfaceMarker, StringComparison.Ordinal);
        Assert.True(
            marker > 0,
            "DramaWorkspace must carry the IDENTIFIER SURFACE marker comment where its step details popup begins.");
        return markup[..marker];
    }

    private static string IdentifierMarkup()
    {
        var markup = ReadMarkup();
        var marker = markup.IndexOf(IdentifierSurfaceMarker, StringComparison.Ordinal);
        Assert.True(
            marker > 0,
            "DramaWorkspace must carry the IDENTIFIER SURFACE marker comment where its step details popup begins.");
        return markup[marker..];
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
    public void DramaWorkspace_TheMainPageNamesBeatsAndPeopleNeverRawIds()
    {
        var markup = MainMarkupOnly();

        Assert.DoesNotContain("SessionId", markup, StringComparison.Ordinal);
        Assert.DoesNotContain("ScenarioId", markup, StringComparison.Ordinal);
        Assert.DoesNotContain("AgentId", markup, StringComparison.Ordinal);
        Assert.DoesNotContain("EntryId", markup, StringComparison.Ordinal);
        Assert.DoesNotContain("StepId", markup, StringComparison.Ordinal);
        Assert.DoesNotContain(".Id", markup, StringComparison.Ordinal);

        // The only url that carries the session id is the existing debug page link; it is navigation, not display.
        Assert.Contains("RolePlayRoutes.GetDebug(sessionId)", ReadPage(), StringComparison.Ordinal);
    }

    [Fact]
    public void DramaWorkspace_TheStepDetailsPopupIsTheIdentifierSurface()
    {
        var markup = IdentifierMarkup();

        Assert.Contains("Step ID", markup, StringComparison.Ordinal);
        Assert.Contains("Session ID", markup, StringComparison.Ordinal);
        Assert.Contains("rw-info-value-mono", markup, StringComparison.Ordinal);
        Assert.Contains("@infoStep.StepId", markup, StringComparison.Ordinal);
        Assert.Contains("@infoStep.SessionId", markup, StringComparison.Ordinal);
        Assert.Contains("CopyStepIdentifiersAsync", markup, StringComparison.Ordinal);
    }

    [Fact]
    public void DramaWorkspace_ShowsTheStepButtonBarOnTheRightOfEveryTranscriptLine()
    {
        var source = ReadPage();

        Assert.Contains("drama-step-toolbar", source, StringComparison.Ordinal);
        Assert.Contains("ShowStepInfo(line)", source, StringComparison.Ordinal);
        Assert.Contains("CloseStepInfo", source, StringComparison.Ordinal);

        // The bar is revealed like the legacy interaction toolbar: on hover or keyboard focus, and its buttons reuse
        // the rw-toolbar-btn styles the roleplay workspace already styles globally.
        var css = File.ReadAllText(CssPath);
        Assert.Contains(".drama-transcript-line:hover .drama-step-toolbar", css, StringComparison.Ordinal);
        Assert.Contains(".drama-transcript-line:focus-within .drama-step-toolbar", css, StringComparison.Ordinal);
    }

    [Fact]
    public void DramaWorkspace_TheStepDetailsPopupShowsTheInspectPagesDirectorView()
    {
        var source = ReadPage();

        // The popup resolves the line's step from the committed rows already loaded, formats its clock span with the
        // transcript's own formatter, and reuses the shared DirectorPanel component the inspect page renders.
        Assert.Contains("_stepsByStepIndex", source, StringComparison.Ordinal);
        Assert.Contains("DramaTranscriptBuilder.ClockSpan(step, _catalog.Timeframe)", source, StringComparison.Ordinal);
        Assert.Contains("<DirectorPanel Step=\"infoStep\" DisplayNames=\"@_displayNames\" />", source, StringComparison.Ordinal);
    }
}
