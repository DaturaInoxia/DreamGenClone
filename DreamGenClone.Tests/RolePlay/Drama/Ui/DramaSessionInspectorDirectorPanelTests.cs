using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Components.Pages;
using DreamGenClone.Components.Shared.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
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
        Assert.Null(view.StoryletDescription);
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
    /// The committed step a resolution test reads: a plan that names a storylet and a stage, one sighting fact whose
    /// arguments carry the ids the journal actually writes (agent ids and a place id), and a verification record whose
    /// deviation and presence-rejection notes carry an agent id each (operator request 2026-12-02: every id the panel
    /// prints is the operator's value).
    /// </summary>
    private static DramaStepRecord StepWithIds()
    {
        var fact = new Fact(
            "f1:1",
            "seen",
            new SortedDictionary<string, object>
            {
                ["observer"] = "agent-a",
                ["target"] = "agent-b",
                ["loc"] = "living-room",
            },
            "Engine",
            "Private",
            true,
            19,
            1,
            false,
            null,
            null);

        var verification = """
        {
          "reconciliation": {
            "deviations": [ { "agentId": "agent-a", "evidence": "mustIncludeMissing: the close paragraph never names the act" } ],
            "violations": [],
            "withheldOutcomes": []
          },
          "presenceRejections": [
            { "code": "presence", "agentId": "agent-b", "factTypeId": "seen", "reason": "the pair was apart" }
          ]
        }
        """;

        return new DramaStepRecord(
            "step-1",
            DramaStepHarness.SessionId,
            1,
            1,
            DramaStepStatus.Committed,
            DramaStepKind.Moment,
            null,
            "{}",
            """
            {"stepId":"step-1","stepIndex":1,"clockStart":0,"clockEnd":19,"storyletId":"act.bare-skin",
            "storyletVersion":1,"sceneLocationId":"living-room","arrivedAgentIds":[],"roleBindings":{},
            "checks":[],"positions":[],"rung":1,"tempoId":"tempo.steady","draws":[]}
            """,
            null,
            null,
            "[]",
            null,
            verification,
            JsonSerializer.Serialize(new[] { fact }, DramaJson.Options),
            null,
            0,
            19,
            null,
            null,
            null,
            null,
            DateTime.UtcNow);
    }

    /// <summary>
    /// One journal step where the manager's original pick was a legal gaze and the final played storylet was the routed
    /// slip. The panel must show both and say why, never present the slip as the proposed beat.
    /// </summary>
    private static DramaStepRecord StepWithRoutedPick()
        => new(
            "step-1",
            DramaStepHarness.SessionId,
            2,
            2,
            DramaStepStatus.Committed,
            DramaStepKind.Moment,
            null,
            "{}",
            """
            {"stepId":"step-2","stepIndex":2,"clockStart":19,"clockEnd":34,
             "storyletId":"brief.slip-away","storyletVersion":1,"sceneLocationId":"living-room",
             "arrivedAgentIds":[],"roleBindings":{},"checks":[],"positions":[],"rung":1,
             "tempoId":"tempo.steady","draws":[],
             "agentDirection":{"proposals":[{"agentId":"agent-wife","goal":"own-pleasure","storyletId":"act.gaze",
             "utility":2.01,"urgency":1}],"chosenAgentId":"agent-wife","chosenStoryletId":"act.gaze",
             "managerAllowed":true,"unmet":["alone"],"note":"routed the unmet alone via brief.slip-away"}}
            """,
            null,
            null,
            "[]",
            null,
            null,
            "[]",
            null,
            0,
            34,
            null,
            null,
            null,
            null,
            DateTime.UtcNow);

    [Fact]
    public void Builder_ResolvesTheStoryletDescriptionAndTheFactIdsIntoOperatorValues()
    {
        // The panel's reader is the operator (request 2026-12-02): a fact's agent arguments print the display names the
        // state gives them, its place argument prints the setup's authored label, and the storylet row carries the
        // pinned entry's own description beside its id.
        var step = StepWithIds();

        var view = DirectorPanelViewBuilder.Build(
            step,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["agent-a"] = "Becky",
                ["agent-b"] = "Dean",
            },
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["act.bare-skin"] = "One act, one beat: hands on bare skin.",
            },
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["living-room"] = "Living and Dining Room",
            });

        Assert.Equal("act.bare-skin", view.StoryletId);
        Assert.Equal("One act, one beat: hands on bare skin.", view.StoryletDescription);

        var seen = Assert.Single(view.Facts, candidate => candidate.FactTypeId == "seen");
        Assert.Contains("observer=Becky", seen.Arguments, StringComparison.Ordinal);
        Assert.Contains("target=Dean", seen.Arguments, StringComparison.Ordinal);
        Assert.Contains("loc=Living and Dining Room", seen.Arguments, StringComparison.Ordinal);
        Assert.DoesNotContain("agent-a", seen.Arguments, StringComparison.Ordinal);
        Assert.DoesNotContain("agent-b", seen.Arguments, StringComparison.Ordinal);

        // The verification notes' agent prefixes resolve too: the deviation and the presence rejection name the
        // character, never the raw agent id.
        var deviation = Assert.Single(view.Deviations);
        Assert.Equal("mustIncludeMissing", deviation.Code);
        Assert.Equal("Becky: the close paragraph never names the act", deviation.Detail);
        var rejection = Assert.Single(view.PresenceRejections);
        Assert.Equal("presence", rejection.Code);
        Assert.Equal("Dean (seen): the pair was apart", rejection.Detail);
    }

    [Fact]
    public async Task Panel_PrintsOperatorValuesInEverySection_NoRawAgentOrPlaceIds()
    {
        // The rendered panel (operator request 2026-12-02): the place row, the truth block and the facts print the
        // setup's authored labels; every agent id the sections carry prints the state's display name, and the raw
        // agent-id parentheses are gone from the truth block and the contract rows. No raw agent id or place id
        // survives anywhere in the panel's HTML.
        var step = StepWithIds();
        var html = await RenderPanelAsync(
            step,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["agent-a"] = "Becky",
                ["agent-b"] = "Dean",
            },
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["act.bare-skin"] = "One act, one beat: hands on bare skin.",
            },
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["living-room"] = "Living and Dining Room",
            });

        Assert.Contains("One act, one beat: hands on bare skin.", html, StringComparison.Ordinal);
        Assert.Contains("at Living and Dining Room", html, StringComparison.Ordinal);
        Assert.Contains("loc=Living and Dining Room", html, StringComparison.Ordinal);
        Assert.Contains("Becky: the close paragraph never names the act", html, StringComparison.Ordinal);
        Assert.Contains("Dean (seen): the pair was apart", html, StringComparison.Ordinal);
        Assert.DoesNotContain("living-room", html, StringComparison.Ordinal);
        Assert.DoesNotContain("agent-a", html, StringComparison.Ordinal);
        Assert.DoesNotContain("agent-b", html, StringComparison.Ordinal);
    }

    /// <summary>Renders the shared Director panel directly, with the host lookups a caller passes.</summary>
    private static async Task<string> RenderPanelAsync(
        DramaStepRecord step,
        IReadOnlyDictionary<string, string> displayNames,
        IReadOnlyDictionary<string, string> storyletDescriptions,
        IReadOnlyDictionary<string, string> locationLabels)
    {
        var services = new ServiceCollection();
        services.AddLogging();

        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());

        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
            {
                [nameof(DirectorPanel.Step)] = step,
                [nameof(DirectorPanel.DisplayNames)] = displayNames,
                [nameof(DirectorPanel.StoryletDescriptions)] = storyletDescriptions,
                [nameof(DirectorPanel.LocationLabels)] = locationLabels,
            });

            var output = await renderer.RenderComponentAsync<DirectorPanel>(parameters);
            return output.ToHtmlString();
        });
    }

    [Fact]
    public void Panel_ShowsThePlannerRouteReason_WhenTheManagerUnmetListIsEmpty()
    {
        var original = StepWithRoutedPick();
        var step = original with
        {
            PlanJson = original.PlanJson!
                .Replace("\"unmet\":[\"alone\"]", "\"unmet\":[]", StringComparison.Ordinal)
                .Replace(
                    "routed the unmet alone via brief.slip-away",
                    "routed exposure:bare-contact-not-allowed-here via brief.slip-away to garden",
                    StringComparison.Ordinal),
        };

        var view = DirectorPanelViewBuilder.Build(
            step,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["agent-wife"] = "Becky",
            },
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["act.gaze"] = "She looks at him.",
                ["brief.slip-away"] = "They slip away.",
            });

        Assert.Equal(
            "Routed because exposure:bare-contact-not-allowed-here via brief.slip-away to garden",
            view.AgentDirection!.RouteReason);
    }

    [Fact]
    public async Task Panel_ShowsTheOriginalPickAndTheFinalPlayedStoryletSeparately_WithTheRouteReason()
    {
        var step = StepWithRoutedPick();

        var view = DirectorPanelViewBuilder.Build(
            step,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["agent-wife"] = "Becky",
            },
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["act.gaze"] = "She looks at him.",
                ["brief.slip-away"] = "They slip away.",
            });

        Assert.Equal("brief.slip-away", view.StoryletId);
        Assert.NotNull(view.AgentDirection);
        Assert.Equal("act.gaze", view.AgentDirection!.ChosenStoryletId);
        Assert.Equal("Routed because alone (someone else can see)", view.AgentDirection.RouteReason);

        var html = await RenderPanelAsync(
            step,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["agent-wife"] = "Becky",
            },
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["act.gaze"] = "She looks at him.",
                ["brief.slip-away"] = "They slip away.",
            },
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["living-room"] = "Living and Dining Room",
            });

        Assert.Contains("Played storylet", html, StringComparison.Ordinal);
        Assert.Contains("Original pick", html, StringComparison.Ordinal);
        Assert.Contains("act.gaze", html, StringComparison.Ordinal);
        Assert.Contains("brief.slip-away", html, StringComparison.Ordinal);
        Assert.Contains("Routed because alone (someone else can see)", html, StringComparison.Ordinal);
    }

    [Fact]
    public void Builder_WithoutTheCatalogLookups_KeepsTheJournalRaw()
    {
        // The inspector renders the panel with the state's display names and no catalog: the agents resolve, the place
        // id stays exactly as the journal wrote it, and the storylet row shows the id alone - never a guessed value.
        var step = StepWithIds();

        var view = DirectorPanelViewBuilder.Build(
            step,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["agent-a"] = "Becky",
                ["agent-b"] = "Dean",
            });

        Assert.Null(view.StoryletDescription);

        var seen = Assert.Single(view.Facts, candidate => candidate.FactTypeId == "seen");
        Assert.Contains("observer=Becky", seen.Arguments, StringComparison.Ordinal);
        Assert.Contains("loc=living-room", seen.Arguments, StringComparison.Ordinal);

        // The notes' agent prefixes resolve through the display names the inspector already passes; only the place
        // stays raw, because the inspector carries no location labels.
        Assert.Equal("Becky: the close paragraph never names the act", Assert.Single(view.Deviations).Detail);
        Assert.Equal("Dean (seen): the pair was apart", Assert.Single(view.PresenceRejections).Detail);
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
