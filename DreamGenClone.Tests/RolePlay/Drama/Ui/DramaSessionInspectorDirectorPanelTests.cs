using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Components.Pages;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.RolePlay.Drama.Journal;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DreamGenClone.Tests.RolePlay.Drama.Ui;

/// <summary>
/// PART 1 acceptance: the session inspector renders the Director panel from a REAL journaled session (the same temp
/// SQLite harness the orchestrator tests use, with the real orchestrator, journal, replay and repair loop). No JSON is
/// asserted here: the panel must surface the engine's decision in readable rows, and a step whose candidates failed must
/// show the failed predicates.
/// </summary>
public sealed class DramaSessionInspectorDirectorPanelTests
{
    private static readonly string PagePath = Path.Combine(
        TestRepositoryRoot.Find(), "DreamGenClone.Web", "Components", "Pages", "DramaSessionInspector.razor");

    [Fact]
    public async Task Inspector_RendersTheDirectorPanelFromARealJournaledSession()
    {
        await using var harness = await PlayOneStepAsync();

        var html = await RenderInspectorAsync(harness);

        // The panel itself, and the storylet the selector drew.
        Assert.Contains("data-testid=\"director-panel\"", html, StringComparison.Ordinal);
        Assert.Contains("party.kiss", html, StringComparison.Ordinal);
        Assert.Contains("chosen", html, StringComparison.Ordinal);

        // Every salience term the selector journaled, with the salience product. The values are the candidate's real
        // terms: intention 50 x interest 10 x envelope fit 1 x tendency bias 1 = salience 500.
        Assert.Contains("Intention strength", html, StringComparison.Ordinal);
        Assert.Contains("Interest", html, StringComparison.Ordinal);
        Assert.Contains("Envelope fit", html, StringComparison.Ordinal);
        Assert.Contains("Tendency bias", html, StringComparison.Ordinal);
        Assert.Contains("Salience", html, StringComparison.Ordinal);
        Assert.Contains("<td>50</td>", html, StringComparison.Ordinal);
        Assert.Contains("<td>10</td>", html, StringComparison.Ordinal);
        Assert.Contains("<td><strong>500</strong></td>", html, StringComparison.Ordinal);

        // The place the beat committed in and the people who were staged there.
        Assert.Contains("Place", html, StringComparison.Ordinal);
        Assert.Contains("living-room", html, StringComparison.Ordinal);
        Assert.Contains("Staged", html, StringComparison.Ordinal);
        Assert.Contains("becky", html, StringComparison.Ordinal);

        // The contract's resolved decision for the check the plan resolved. The quotes are static markup, not values.
        Assert.Contains("Resolved outcome", html, StringComparison.Ordinal);
        Assert.Contains("check '<strong>kiss</strong>'", html, StringComparison.Ordinal);
        Assert.Contains("class Crossing", html, StringComparison.Ordinal);
        Assert.Contains("branch '<strong>cross</strong>'", html, StringComparison.Ordinal);
        Assert.Contains("explicit anatomy", html, StringComparison.Ordinal);

        // The check's own row: class, subject, propensity and draw.
        Assert.Contains("propensity", html, StringComparison.Ordinal);
        Assert.Contains("draw", html, StringComparison.Ordinal);

        // The extraction answered silence for a planned LANDING branch, so the engine committed the step and withheld
        // the branch: the panel must show both the withheld outcome and the deviation's code.
        Assert.Contains("Withheld effects and deviations", html, StringComparison.Ordinal);
        Assert.Contains("withheldOutcome", html, StringComparison.Ordinal);
        Assert.Contains("unconfirmedWithheld", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Inspector_ShowsIneligibleCandidatesAndTheirFailedReasons()
    {
        await using var harness = await PlayOneStepAsync();

        var html = await RenderInspectorAsync(harness);

        // The precondition-failed storylet is gathered as a candidate and must be visible as ineligible, with the
        // predicate name the selector journaled - the "why not" that explains a night of unrelated beats.
        Assert.Contains("party.blocked", html, StringComparison.Ordinal);
        Assert.Contains("ineligible", html, StringComparison.Ordinal);
        Assert.Contains("preconditions", html, StringComparison.Ordinal);
    }

    [Fact]
    public void Inspector_StillHostsTheDirectorPanelPerStep()
    {
        // No bUnit harness exists in this project, so the wiring is also pinned in source: every step card renders the
        // panel with the state's display names, and the raw JSON views stay below it.
        var source = File.ReadAllText(PagePath);

        Assert.Contains("<DirectorPanel Step=\"step\" DisplayNames=\"@_displayNames\" />", source, StringComparison.Ordinal);
        Assert.Contains("_displayNames = DisplayNames(_state);", source, StringComparison.Ordinal);
        Assert.Contains("Eligibility — why this beat", source, StringComparison.Ordinal);
    }

    [Fact]
    public void Builder_MissingJournalColumns_ShowDashesInsteadOfFailing()
    {
        // The genesis row (and any step from before a column existed) carries no plan, eligibility, renders, facts or
        // verification. The panel must degrade to "-", not throw while the inspector renders.
        var step = new DramaStepRecord(
            "step-0",
            DramaStepHarness.SessionId,
            0,
            1,
            DramaStepStatus.Committed,
            DramaStepKind.Genesis,
            null,
            "{}",
            null,
            null,
            null,
            "[]",
            null,
            null,
            null,
            null,
            0,
            0,
            null,
            null,
            null,
            null,
            DateTime.UtcNow);

        var view = DirectorPanelViewBuilder.Build(step);

        Assert.Null(view.StoryletId);
        Assert.Null(view.SceneLocationId);
        Assert.Empty(view.Candidates);
        Assert.Empty(view.Staged);
        Assert.Empty(view.Contracts);
        Assert.Empty(view.Checks);
        Assert.Empty(view.Facts);
        Assert.Empty(view.WithheldOutcomes);
        Assert.Empty(view.Deviations);
        Assert.Empty(view.Violations);
        Assert.Empty(view.PresenceRejections);
        Assert.Null(view.ExtractionUnusableCode);
        Assert.Null(view.ExtractionUnusableReason);
    }

    /// <summary>
    /// One real step over the temp-SQLite harness: two social storylets are gathered, one is precondition-blocked, and the
    /// other resolves a landing check whose extraction is silent, so the committed step carries a withheld outcome and a
    /// deviation as well as its plan and eligibility report.
    /// </summary>
    private static async Task<DramaStepHarness> PlayOneStepAsync()
    {
        var harness = await DramaStepHarness.CreateAsync(
            maxRepairs: 0,
            [CheckedStorylet(), BlockedStorylet()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            // D-039 (2026-11-26): the checked storylet's outcome LANDED, so the prose gate re-asks an empty extraction
            // exactly once. The extra answer keeps the script in step with the engine's own call sequence; the panel's
            // content assertions are untouched.
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText);

        try
        {
            var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);
            Assert.Equal(DramaStepStatus.Committed, result.Status);
            return harness;
        }
        catch
        {
            await harness.DisposeAsync();
            throw;
        }
    }

    /// <summary>A beat whose crossing check always lands (propensity 1), so an empty extraction withholds its branch.</summary>
    private static StoryletEntry CheckedStorylet()
        => DramaFixtures.MakeStorylet(
            "party.kiss",
            roles: [DramaFixtures.Role("wife")],
            tags: ["agenda:socialize"],
            interest: "10",
            checks:
            [
                DramaFixtures.Check(
                    "kiss",
                    outcomeClass: OutcomeClass.Crossing,
                    propensity: "1",
                    outcomes: [DramaFixtures.Outcome("cross"), DramaFixtures.Outcome("resist")]),
            ],
            contract: new StoryletContract([], ["explicit anatomy"], "stop at the touch", []),
            effects: ["add(agent(wife).need.attention, 5)"]);

    /// <summary>A gathered candidate the state does not satisfy, so the report carries a named failed predicate.</summary>
    private static StoryletEntry BlockedStorylet()
        => DramaFixtures.MakeStorylet(
            "party.blocked",
            roles: [DramaFixtures.Role("wife")],
            preconditions: "false",
            tags: ["agenda:socialize"],
            interest: "50");

    private static async Task<string> RenderInspectorAsync(DramaStepHarness harness)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IDramaSessionStore>(harness.Db.Sessions);
        services.AddSingleton<IDramaJournalStore>(harness.Db.Journal);
        services.AddSingleton(harness.Replayer);
        services.AddSingleton<NavigationManager>(new TestNavigationManager());

        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());

        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
            {
                [nameof(DramaSessionInspector.SessionId)] = DramaStepHarness.SessionId,
            });

            var output = await renderer.RenderComponentAsync<DramaSessionInspector>(parameters);
            return output.ToHtmlString();
        });
    }

    /// <summary>The inspector only injects NavigationManager for its page link; a static renderer needs one registered.</summary>
    private sealed class TestNavigationManager : NavigationManager
    {
        internal TestNavigationManager() => Initialize("http://localhost/", "http://localhost/");

        protected override void NavigateToCore(string uri, bool forceLoad)
        {
        }
    }
}
