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

    private static readonly string PlayBarPath = Path.Combine(
        TestRepositoryRoot.Find(), "DreamGenClone.Web", "Components", "Shared", "Drama", "DramaPlayBar.razor");

    private static string ReadPlayBar() => File.ReadAllText(PlayBarPath);

    private static string ReadPlayBarMarkup()
    {
        var source = ReadPlayBar();
        var codeStart = source.IndexOf("@code", StringComparison.Ordinal);
        Assert.True(codeStart > 0, "DramaPlayBar must keep its logic in an @code block (razor style reference).");
        return source[..codeStart];
    }

    private static int CountOccurrences(string text, string value)
    {
        var count = 0;
        var index = 0;
        while ((index = text.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += value.Length;
        }

        return count;
    }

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
        Assert.Contains("DramaAutoPlay.RunAsync(Drama, sessionId, count)", source, StringComparison.Ordinal);
    }

    [Fact]
    public void DramaWorkspace_ThePlayBarIsTheSharedComponentAtTheTopAndTheBottom()
    {
        var markup = ReadMarkup();

        // One bar component, two placements (operator request 2026-11-25): both bind the same host state, so a change
        // made in either bar is the change both bars show, and each placement carries its own element ids.
        Assert.Equal(2, CountOccurrences(markup, "<DramaPlayBar"));
        foreach (var placement in new[] { "drama-granularity", "drama-granularity-bottom" })
        {
            Assert.Contains($"GranularityId=\"{placement}\"", markup, StringComparison.Ordinal);
        }

        foreach (var placement in new[] { "drama-autoplay-count", "drama-autoplay-count-bottom" })
        {
            Assert.Contains($"CountId=\"{placement}\"", markup, StringComparison.Ordinal);
        }

        // Both instances read and write the same state: the Detail choice and the typed beat count, the same events.
        Assert.Equal(2, CountOccurrences(markup, "Granularity=\"_granularity\""));
        Assert.Equal(2, CountOccurrences(markup, "GranularityChanged=\"SetGranularity\""));
        Assert.Equal(2, CountOccurrences(markup, "AutoPlayCountText=\"_autoPlayCountText\""));
        Assert.Equal(2, CountOccurrences(markup, "AutoPlayCountTextChanged=\"OnAutoPlayCountTextChanged\""));
        Assert.Equal(2, CountOccurrences(markup, "PlayStep=\"PlayStepAsync\""));
        Assert.Equal(2, CountOccurrences(markup, "AutoPlay=\"AutoPlayAsync\""));
    }

    [Fact]
    public void DramaPlayBar_IsTheBarTheWorkspaceShowsTwice()
    {
        var markup = ReadPlayBarMarkup();

        // The Detail select for the NEXT beat only, Play step, and Auto-Play with the operator's typed beat count.
        Assert.Contains(">Detail</label>", markup, StringComparison.Ordinal);
        Assert.Contains("Applies to the next beat only", markup, StringComparison.Ordinal);
        Assert.Contains("Play step", markup, StringComparison.Ordinal);
        Assert.Contains("Auto-Play", markup, StringComparison.Ordinal);

        // The count is the operator's typed number (operator request 2026-11-25): the box is the count's only source,
        // an invalid box disables the button and says why, and it goes through CommittedTextInput so typing into it is
        // safe while a step renders (the caret rule).
        Assert.Contains(">Beats</label>", markup, StringComparison.Ordinal);
        Assert.Contains("<CommittedTextInput", markup, StringComparison.Ordinal);
        Assert.Contains("type=\"number\"", markup, StringComparison.Ordinal);
        Assert.Contains("min=\"1\"", markup, StringComparison.Ordinal);
        Assert.Contains("Live=\"@AutoPlayCountText\"", markup, StringComparison.Ordinal);
        Assert.Contains("LiveChanged=\"AutoPlayCountTextChanged\"", markup, StringComparison.Ordinal);
        Assert.Contains("Auto-Play runs this many beats.", markup, StringComparison.Ordinal);
        Assert.Contains("Enter a whole number of beats (1 or more).", markup, StringComparison.Ordinal);
        Assert.Contains("disabled=\"@(!CanPlay || !AutoPlayCountValid)\"", markup, StringComparison.Ordinal);
    }

    [Fact]
    public void DramaPlayBar_TheDetailSelectFailsFastAndNeverDefaults()
    {
        var source = ReadPlayBar();

        // The select's value comes from the options the bar itself renders, so anything else is a bug in the bar and
        // is reported - not silently played as the old fallback default.
        Assert.Contains("Enum.TryParse", source, StringComparison.Ordinal);
        Assert.Contains("not a DramaGranularity value", source, StringComparison.Ordinal);
        Assert.DoesNotContain("nameof(DramaGranularity.Normal)", source, StringComparison.Ordinal);
    }

    [Fact]
    public void DramaWorkspace_AutoPlayRunsTheBeatsTheOperatorTypesInTheNumberBox()
    {
        var source = ReadPage();

        // The host owns the count: it starts at 12, it is the count's only source, and an unparseable box disables
        // Auto-Play instead of running with a substituted number.
        Assert.Contains("private string _autoPlayCountText = \"12\";", source, StringComparison.Ordinal);
        Assert.Contains("AutoPlayCountValid=\"@(_autoPlayCount is not null)\"", source, StringComparison.Ordinal);
        Assert.Contains("_autoPlayCount is not { } count", source, StringComparison.Ordinal);
        Assert.DoesNotContain("_autoPlayCount ??", source, StringComparison.Ordinal);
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
        // transcript's own formatter, and reuses the shared DirectorPanel component the inspect page renders. The panel
        // also receives the page's loaded catalog surfaces (operator request 2026-12-02, extended 2026-12-19): the
        // pinned storylets' descriptions AND titles and the setup's place labels, so the Storylet row names the beat
        // and the facts list prints the operator's values instead of raw agent and place ids; the thread classifier
        // stays on so every flow the step journaled is one click away.
        Assert.Contains("_stepsByStepIndex", source, StringComparison.Ordinal);
        Assert.Contains("DramaTranscriptBuilder.ClockSpan(step, _catalog.Timeframe)", source, StringComparison.Ordinal);
        Assert.Contains("<DirectorPanel Step=\"infoStep\"", source, StringComparison.Ordinal);
        Assert.Contains("DisplayNames=\"@_displayNames\"", source, StringComparison.Ordinal);
        Assert.Contains("StoryletDescriptions=\"@_storyletDescriptions\"", source, StringComparison.Ordinal);
        Assert.Contains("StoryletTitles=\"@_storyletTitles\"", source, StringComparison.Ordinal);
        Assert.Contains("LocationLabels=\"@_locationLabels\"", source, StringComparison.Ordinal);
        Assert.Contains("ShowThread=\"true\"", source, StringComparison.Ordinal);
    }

    [Fact]
    public void DramaWorkspace_TheBeatMarkerNamesTheBeatStorylet()
    {
        var source = ReadPage();
        var markup = ReadMarkup();

        // Operator request 2026-12-19: the top line of every beat names the storylet that beat ran, from the same
        // committed rows and plan parse the transcript was built from, with the authored title resolved from the pinned
        // catalog. The raw id stays out of the main page; it is the step details popup's identifier surface.
        Assert.Contains("_beatStorylets", source, StringComparison.Ordinal);
        Assert.Contains("BeatStorylets(steps, _storyletTitles, _storyletDescriptions)", source, StringComparison.Ordinal);
        Assert.Contains("DramaTranscriptBuilder.DeserializePlan", source, StringComparison.Ordinal);
        Assert.Contains("Storylet:</span>", markup, StringComparison.Ordinal);
        Assert.Contains("@beatStorylet.Title", markup, StringComparison.Ordinal);

        // The ending offer names its closing storylet through the same titles map.
        Assert.Contains("EndingStoryletLabel(offer)", markup, StringComparison.Ordinal);
    }

    [Fact]
    public void DramaWorkspace_TheStepDetailsPopupCountsTheStepsWordsAndStaysCompact()
    {
        var markup = IdentifierMarkup();
        var source = ReadPage();
        var css = File.ReadAllText(CssPath);

        // The word count sits below the status (operator request 2026-12-02) and is the step's own committed prose -
        // the transcript builder's count of the same reader text the transcript renders, never a re-derived number.
        var statusIndex = markup.IndexOf(">Status<", StringComparison.Ordinal);
        var wordsIndex = markup.IndexOf(">Words<", StringComparison.Ordinal);
        Assert.True(statusIndex >= 0, "The popup must keep its Status row.");
        Assert.True(wordsIndex > statusIndex, "The popup's Words row must come after its Status row.");
        Assert.Contains("@_infoWords", markup, StringComparison.Ordinal);
        Assert.Contains("DramaTranscriptBuilder.WordCount(step)", source, StringComparison.Ordinal);

        // The identifier rows stay one line high so the committed director view below them is reachable.
        Assert.Contains("rw-info-grid drama-info-grid", markup, StringComparison.Ordinal);
        Assert.Contains(".drama-info-grid .rw-info-row", css, StringComparison.Ordinal);
    }

    [Fact]
    public void DramaWorkspace_PlayStepAndEndStory_ShowInfrastructureErrorsInsteadOfKillingTheCircuit()
    {
        var source = ReadPage();
        foreach (var signature in new[] { "private async Task PlayStepAsync()", "private async Task EndStoryAsync()" })
        {
            var start = source.IndexOf(signature, StringComparison.Ordinal);
            Assert.True(start >= 0, $"DramaWorkspace must keep {signature}.");
            var end = source.IndexOf("\n    private ", start + signature.Length, StringComparison.Ordinal);
            Assert.True(end > start, $"Could not find the end of {signature}.");
            var body = source[start..end];

            // Session 9f3b8f38: a Basalt transport failure during PlayStep escaped the component and killed the Blazor
            // circuit. Both step-playing actions keep an infrastructure failure on the page with the same DRAMA-APP-001
            // surface AutoPlay already uses; the session stays at its last committed step for a retry.
            Assert.Contains("catch (Exception ex) when (ex is not OperationCanceledException)", body, StringComparison.Ordinal);
            Assert.Contains("SetFailure(\"DRAMA-APP-001\", ex.Message)", body, StringComparison.Ordinal);
        }
    }
}
