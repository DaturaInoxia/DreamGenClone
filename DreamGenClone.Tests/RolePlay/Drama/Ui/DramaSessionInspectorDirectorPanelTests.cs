using System.Text.Json;
using System.Text.Json.Nodes;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Components.Pages;
using DreamGenClone.Components.Shared.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.RolePlay.Drama.Journal;
using DreamGenClone.Web.Application.Scenarios;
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

    private static readonly string PanelPath = Path.Combine(
        TestRepositoryRoot.Find(), "DreamGenClone.Web", "Components", "Shared", "Drama", "DirectorPanel.razor");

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
    public async Task Inspector_RendersCollapsedSectionsAndThePrincipalsFirst()
    {
        await using var harness = await PlayOneStepAsync();

        var html = await RenderInspectorAsync(harness);

        // The cast table starts expanded; the wardrobe and the facts start collapsed (operator request 2026-12-19).
        Assert.Contains("<details class=\"mb-3\" open>", html, StringComparison.Ordinal);
        Assert.Contains("Cast and state", html, StringComparison.Ordinal);
        Assert.Contains("Wardrobe — recorded state of dress", html, StringComparison.Ordinal);
        Assert.Contains("Facts in state", html, StringComparison.Ordinal);
        Collapsed(html, "<summary class=\"h6\">Wardrobe");
        Collapsed(html, "<summary class=\"h6\">Facts in state");

        // The principals lead the table in the session's own order: wife, other man, husband.
        var wife = html.IndexOf("<td>wife</td>", StringComparison.Ordinal);
        var other = html.IndexOf("<td>other</td>", StringComparison.Ordinal);
        var husband = html.IndexOf("<td>husband</td>", StringComparison.Ordinal);
        Assert.True(wife >= 0 && other > wife && husband > other,
            $"Expected the cast table to lead with wife/other/husband; found wife@{wife}, other@{other}, husband@{husband}.");

        // The step card's own sections render as collapsed details, and the header's storylet resolves through the
        // harness catalog (whose titles equal the ids, so the header keeps the id alone).
        Collapsed(html, "<summary>What was decided");
        Assert.Contains("storylet <strong>", html, StringComparison.Ordinal);
        Assert.Contains("Theme and timetable — the night board's record for this beat", html, StringComparison.Ordinal);
    }

    [Fact]
    public void Inspector_StillHostsTheDirectorPanelPerStep()
    {
        // No bUnit harness exists in this project, so the wiring is also pinned in source: every step card renders the
        // panel with the state's display names AND the page's loaded catalog surfaces (the storylets' titles and
        // descriptions, the setup's place labels), the thread classifier stays on, and the raw JSON views stay below it.
        var source = File.ReadAllText(PagePath);

        Assert.Contains("<DirectorPanel Step=\"step\"", source, StringComparison.Ordinal);
        Assert.Contains("DisplayNames=\"@_displayNames\"", source, StringComparison.Ordinal);
        Assert.Contains("StoryletDescriptions=\"@_storyletDescriptions\"", source, StringComparison.Ordinal);
        Assert.Contains("StoryletTitles=\"@_storyletTitles\"", source, StringComparison.Ordinal);
        Assert.Contains("LocationLabels=\"@_locationLabels\"", source, StringComparison.Ordinal);
        Assert.Contains("ShowThread=\"true\"", source, StringComparison.Ordinal);
        Assert.Contains("_displayNames = DisplayNames(_state);", source, StringComparison.Ordinal);
        Assert.Contains("Eligibility — why this beat", source, StringComparison.Ordinal);

        // D-444: the shared panel now carries the thread-classifier section, switched on for the inspect page.
        var panel = File.ReadAllText(PanelPath);
        Assert.Contains("Thread classifier", panel, StringComparison.Ordinal);
        Assert.Contains("ShowThread", panel, StringComparison.Ordinal);
        Assert.Contains("Round decision", panel, StringComparison.Ordinal);
        Assert.Contains("round-excluded", panel, StringComparison.Ordinal);
        // D-446: the advance response path is surfaced on the shared panel.
        Assert.Contains("Advance response", panel, StringComparison.Ordinal);
    }

    [Fact]
    public void Inspector_CollapsesEverySectionAndLeadsTheCastWithThePrincipals()
    {
        // Operator request 2026-12-19: every section of the state and of each step is collapsible and starts collapsed,
        // the cast table leads with the wife/other man/husband principals, and each step card carries the night
        // board's theme/timetable record for that beat.
        var source = File.ReadAllText(PagePath);

        // The cast table is the one section that starts expanded; the wardrobe and the facts start collapsed.
        Assert.Contains("Cast and state", source, StringComparison.Ordinal);
        Assert.Contains("<details class=\"mb-3\" open>", source, StringComparison.Ordinal);
        Assert.Contains("Wardrobe — recorded state of dress", source, StringComparison.Ordinal);
        Assert.Contains("<summary class=\"h6\">Facts in state", source, StringComparison.Ordinal);
        Assert.Contains("_state.Agents.Values.OrderBy(PrincipalOrder)", source, StringComparison.Ordinal);
        Assert.Contains("LocationLabel(agent.LocationId)", source, StringComparison.Ordinal);

        // The step card's own sections are details too, collapsed by default: the night-board record, the decided
        // prose, the recap, and the withheld notice.
        Assert.Contains("Theme and timetable — the night board's record for this beat", source, StringComparison.Ordinal);
        Assert.Contains("<DramaBeatBlock Beat=\"@beat\" />", source, StringComparison.Ordinal);
        Assert.Contains("<summary>What was decided — the prose each position rendered</summary>", source, StringComparison.Ordinal);
        Assert.Contains("<summary>Summary — the close call's recap</summary>", source, StringComparison.Ordinal);
        Assert.Contains("<summary>Effects withheld from this beat</summary>", source, StringComparison.Ordinal);

        // Every id the page prints resolves: the step header's storylet, the scenario row, the ending events.
        Assert.Contains("StoryletTitleOrId(storylet)", source, StringComparison.Ordinal);
        Assert.Contains("@(_scenarioName ?? _record.ScenarioId)", source, StringComparison.Ordinal);
        Assert.Contains("EndingStoryletName(", source, StringComparison.Ordinal);
        Assert.Contains("ArgsResolved(fact.Args)", source, StringComparison.Ordinal);
    }

    [Fact]
    public void Builder_ProjectsTheThreadClassifierReport()
    {
        var step = StepWithIds() with
        {
            PlanJson = """
            {"stepId":"step-1","stepIndex":1,"clockStart":0,"clockEnd":19,"storyletId":"wife.flirt",
             "storyletVersion":1,"sceneLocationId":"living-room","arrivedAgentIds":[],"roleBindings":{},
             "checks":[],"positions":[],"rung":1,"tempoId":"tempo.steady","draws":[],
             "thread":{
               "liveKind":"escalation","liveScene":1,"liveStartedAtStep":1,"liveBeats":2,
               "canResolve":true,"escapeHatch":false,
               "candidates":[
                 {"storyletId":"wife.flirt","kind":"escalation","decision":"continue","reason":null,
                  "eligibleBefore":true,"salienceBefore":100,"eligibleAfter":true,"salienceAfter":300,
                  "interestMultiplier":3},
                 {"storyletId":"wife.social","kind":"social","decision":"excluded","reason":"thread:escalation",
                  "eligibleBefore":true,"salienceBefore":100,"eligibleAfter":false,"salienceAfter":0,
                  "interestMultiplier":null}
               ]}}
            """,
        };

        var view = DirectorPanelViewBuilder.Build(step);

        var thread = Assert.IsType<DirectorThreadView>(view.Thread);
        Assert.Equal("escalation", thread.LiveKind);
        Assert.Equal(2, thread.LiveBeats);
        Assert.True(thread.CanResolve);
        Assert.Equal("wife.social", thread.Candidates[0].StoryletId);
        Assert.Equal("social", thread.Candidates[0].Kind);
        Assert.Equal("excluded", thread.Candidates[0].Decision);
        Assert.Equal("thread:escalation", thread.Candidates[0].Reason);
        Assert.False(thread.Candidates[0].EligibleAfter);

        var flirt = Assert.Single(thread.Candidates, candidate => candidate.StoryletId == "wife.flirt");
        Assert.Equal("escalation", flirt.Kind);
        Assert.Equal("continue", flirt.Decision);
        Assert.Equal(3m, flirt.InterestMultiplier);
    }

    [Fact]
    public void Builder_ProjectsTheAdvanceResponsePath()
    {
        var step = StepWithIds() with
        {
            PlanJson = """
            {"stepId":"step-1","stepIndex":1,"clockStart":0,"clockEnd":19,"storyletId":"wife.proposition",
             "storyletVersion":1,"sceneLocationId":"living-room","arrivedAgentIds":[],"roleBindings":{},
             "checks":[],"positions":[],"rung":1,"tempoId":"tempo.steady","draws":[],
             "advanceResponse":{
               "storyletId":"wife.proposition","kind":"formal",
               "initiatorAgentId":"becky","initiatorRole":"wife",
               "targetAgentId":"dean","targetRole":"other",
               "verdict":"defer","willingness":0.33,"appointmentMinute":360,
               "mustInclude":["The target defers the proposition."],"mustNot":[],"effects":[]}}
            """,
        };

        var view = DirectorPanelViewBuilder.Build(
            step,
            new Dictionary<string, string> { ["becky"] = "Becky", ["dean"] = "Dean" });

        var advance = Assert.IsType<DirectorAdvanceResponseView>(view.Advance);
        Assert.Equal("wife.proposition", advance.StoryletId);
        Assert.Equal("formal", advance.Kind);
        Assert.Equal("Becky", advance.InitiatorDisplayName);
        Assert.Equal("Dean", advance.TargetDisplayName);
        Assert.Equal("defer", advance.Verdict);
        Assert.Equal(360, advance.AppointmentMinute);
    }

    [Fact]
    public void Builder_ProjectsTheDisplayResponseDebt()
    {
        var step = StepWithIds() with
        {
            PlanJson = """
            {"stepId":"step-1","stepIndex":4,"clockStart":0,"clockEnd":19,"storyletId":"om.flirt",
             "storyletVersion":1,"sceneLocationId":"living-room","arrivedAgentIds":[],"roleBindings":{},
             "checks":[],"positions":[],"rung":1,"tempoId":"tempo.steady","draws":[],
             "agentDirection":{
               "proposals":[],
               "chosenAgentId":"dean","chosenStoryletId":"om.flirt","managerAllowed":true,
               "displayResponse":{"owed":true,"answerStep":3,"how":"taken","displayWhat":"kneel",
                                  "overtureStep":null,"overtureBeat":null}
             }}
            """,
        };

        var view = DirectorPanelViewBuilder.Build(step);
        var display = Assert.IsType<DirectorDisplayResponseView>(view.DisplayResponse);
        Assert.True(display.Owed);
        Assert.Equal("taken", display.How);
        Assert.Equal(3, display.AnswerStep);
        Assert.Equal("kneel", display.DisplayWhat);
        Assert.Null(display.OvertureStep);

        var clearedPlan = JsonSerializer.Deserialize<JsonObject>(step.PlanJson)!;
        var displayed = clearedPlan["agentDirection"]!["displayResponse"]!;
        displayed["owed"] = false;
        displayed["overtureStep"] = 4;
        displayed["overtureBeat"] = "om.flirt";
        var cleared = StepWithIds() with { PlanJson = clearedPlan.ToJsonString() };
        var clearedView = Assert.IsType<DirectorDisplayResponseView>(
            DirectorPanelViewBuilder.Build(cleared).DisplayResponse);
        Assert.False(clearedView.Owed);
        Assert.Equal(4, clearedView.OvertureStep);
        Assert.Equal("om.flirt", clearedView.OvertureBeat);
    }

    [Fact]
    public void Builder_ProjectsHistoricalAndRecordedBlockedCandidates()
    {
        const string plan = """
            {"stepId":"step-1","stepIndex":1,"clockStart":0,"clockEnd":19,"storyletId":"om.flirt",
             "storyletVersion":1,"sceneLocationId":"living-room","arrivedAgentIds":[],"roleBindings":{},
             "checks":[],"positions":[],"rung":1,"tempoId":"tempo.steady","draws":[],
             "agentDirection":{"proposals":[],"chosenAgentId":null,"chosenStoryletId":null,"managerAllowed":null}}
            """;
        var historical = StepWithIds() with { PlanJson = plan };
        var oldDirection = Assert.IsType<DirectorAgentDirectionView>(DirectorPanelViewBuilder.Build(historical).AgentDirection);
        Assert.Empty(oldDirection.Blocked);

        var json = JsonNode.Parse(plan)!;
        json["agentDirection"]!["blocked"] = JsonNode.Parse(
            """[{"agentId":"agent-wife","storyletId":"wife.flirt","condition":"too-far"}]""");
        var recorded = historical with { PlanJson = json.ToJsonString() };
        var direction = Assert.IsType<DirectorAgentDirectionView>(DirectorPanelViewBuilder.Build(recorded).AgentDirection);
        var blocked = Assert.Single(direction.Blocked);
        Assert.Equal("agent-wife", blocked.AgentId);
        Assert.Equal("wife.flirt", blocked.StoryletId);
        Assert.Equal("too-far", blocked.Condition);
    }

    [Theory]
    [InlineData("PlanJson")]
    [InlineData("VerificationJson")]
    public void Builder_ReportsMalformedJournalJsonWithStepAndColumn(string column)
    {
        var step = StepWithIds() with { StepIndex = 42 };
        step = column switch
        {
            "PlanJson" => step with { PlanJson = "{" },
            "VerificationJson" => step with { VerificationJson = "{" },
            _ => throw new ArgumentOutOfRangeException(nameof(column), column, null),
        };

        var error = Assert.Throws<DramaConfigurationException>(() => DirectorPanelViewBuilder.Build(step));

        Assert.Equal("DRAMA-JRN-001", error.Code);
        Assert.Contains("Step 42 column " + column, error.Message);
    }

    [Fact]
    public void Builder_MarksTheHigherScoringProposalRoundExcludedAndTheSelectedOne()
    {
        var step = StepWithIds() with
        {
            PlanJson = """
            {"stepId":"step-1","stepIndex":4,"clockStart":0,"clockEnd":19,"storyletId":"om.flirt",
             "storyletVersion":1,"sceneLocationId":"living-room","arrivedAgentIds":[],"roleBindings":{},
             "checks":[],"positions":[],"rung":1,"tempoId":"tempo.steady","draws":[],
             "agentDirection":{
               "proposals":[
                 {"agentId":"agent-wife","goal":"own-pleasure","storyletId":"display.bend","utility":0.99556,"urgency":1},
                 {"agentId":"agent-other","goal":"pursue-sex","storyletId":"om.flirt","utility":0.85,"urgency":1},
                 {"agentId":"agent-husband","goal":"his-agenda","storyletId":"discovery.someone-notices.suspicious",
                  "utility":0.8,"urgency":1}
               ],
               "chosenAgentId":"agent-other","chosenStoryletId":"om.flirt","managerAllowed":true,
               "note":"re-selected the director's pick","roundActed":["agent-wife"]
             }}
            """,
        };

        var direction = Assert.IsType<DirectorAgentDirectionView>(
            DirectorPanelViewBuilder.Build(step).AgentDirection);

        Assert.False(direction.RoundReset);
        var wife = Assert.Single(direction.Proposals, proposal => proposal.AgentId == "agent-wife");
        Assert.True(wife.RoundExcluded);
        Assert.False(wife.Selected);
        var other = Assert.Single(direction.Proposals, proposal => proposal.AgentId == "agent-other");
        Assert.True(other.Selected);
        Assert.False(other.RoundExcluded);
        var husband = Assert.Single(direction.Proposals, proposal => proposal.AgentId == "agent-husband");
        Assert.False(husband.RoundExcluded);
        Assert.False(husband.Selected);
    }

    [Fact]
    public void Builder_MarksTheCompleteRoundResetInsteadOfRoundExcluded()
    {
        var step = StepWithIds() with
        {
            PlanJson = """
            {"stepId":"step-1","stepIndex":5,"clockStart":0,"clockEnd":19,"storyletId":"om.leading-question",
             "storyletVersion":1,"sceneLocationId":"living-room","arrivedAgentIds":[],"roleBindings":{},
             "checks":[],"positions":[],"rung":1,"tempoId":"tempo.steady","draws":[],
             "agentDirection":{
               "proposals":[
                 {"agentId":"agent-wife","goal":"own-pleasure","storyletId":"brief.slip-away","utility":0.6,"urgency":1},
                 {"agentId":"agent-other","goal":"pursue-sex","storyletId":"om.leading-question","utility":0.85,"urgency":1}
               ],
               "chosenAgentId":"agent-other","chosenStoryletId":"om.leading-question","managerAllowed":true,
               "roundActed":["agent-wife","agent-other"]
             }}
            """,
        };

        var direction = Assert.IsType<DirectorAgentDirectionView>(
            DirectorPanelViewBuilder.Build(step).AgentDirection);

        Assert.True(direction.RoundReset);
        Assert.All(direction.Proposals, proposal => Assert.False(proposal.RoundExcluded));
        Assert.True(Assert.Single(direction.Proposals, proposal => proposal.AgentId == "agent-other").Selected);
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
            var session = await harness.Db.Sessions.GetSessionAsync(DramaStepHarness.SessionId);
            await harness.Db.Sessions.UpsertSessionAsync(session! with { EngineSchemaVersion = 2 });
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

    /// <summary>
    /// Asserts the <c>&lt;details&gt;</c> element that opens directly before the given summary carries no <c>open</c>
    /// attribute — the section starts collapsed (operator request 2026-12-19).
    /// </summary>
    private static void Collapsed(string html, string summaryText)
    {
        var summaryIndex = html.IndexOf(summaryText, StringComparison.Ordinal);
        Assert.True(summaryIndex > 0, $"Expected the summary '{summaryText}' to render.");
        var detailsIndex = html.LastIndexOf("<details", summaryIndex, StringComparison.Ordinal);
        Assert.True(detailsIndex >= 0, $"Expected a details element before '{summaryText}'.");
        Assert.DoesNotContain(" open", html[detailsIndex..summaryIndex], StringComparison.Ordinal);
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
        // The inspector reads the session's scenario name and its pinned catalog (the storylets' titles and
        // descriptions, the setup's place labels, the night board) through the same services the workspace uses, so
        // the renderer registers the same graph the page consumes.
        services.AddSingleton<IScenarioService>(new RolePlayTestFactory.NullScenarioService());
        services.AddSingleton(new DreamGenClone.Web.Application.RolePlay.Drama.Orchestration.DramaStepCatalogBuilder(harness.Catalog));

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

    [Fact]
    public async Task BuilderAndPanel_RenderD527EncounterAxesParticipantsPolicyAdvanceResponsesDisplayMapAndObserverContext()
    {
        var names = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["wife-id"] = "Becky",
            ["dean-id"] = "Dean",
            ["sam-id"] = "Sam",
            ["marcus-id"] = "Marcus",
            ["ken-id"] = "Ken",
        };

        var planJson = """
            {"stepId":"step-9","stepIndex":9,"clockStart":120,"clockEnd":135,
             "storyletId":"group.takes-two","storyletVersion":1,"sceneLocationId":"guest-room",
             "arrivedAgentIds":[],
             "roleBindings":{"wife":"wife-id","other":"dean-id","other2":"sam-id","husband":"ken-id"},
             "checks":[],
             "positions":[
               {"agentId":"wife-id","control":"Engine","kind":"Scene","contract":{"agentId":"wife-id","mustInclude":[],"mustNot":[],"stopCondition":"done","tempoId":"tempo.steady","intensityCeiling":4,"wordTarget":{"min":100,"max":200},"covertActionIds":[],"noticedActionIds":[],"boundaryRuleIds":[]}},
               {"agentId":"ken-id","control":"Engine","kind":"WatcherPov","contract":{"agentId":"ken-id","mustInclude":[],"mustNot":[],"stopCondition":"watch","tempoId":"tempo.steady","intensityCeiling":4,"wordTarget":{"min":100,"max":200},"covertActionIds":[],"noticedActionIds":[],"boundaryRuleIds":[]}}
             ],
             "rung":2,"tempoId":"tempo.steady","draws":[],
             "encounterId":{"value":"enc:9:1"},
             "maxOtherMen":3,
             "encounterFrame":{
               "encounterNumber":1,"sceneNumber":1,"situationKind":"Private","durationIntent":"Ordinary",
               "policyId":"policy.private.some.shared","actBudget":5,"finishAllowed":true,
               "budgetReason":"shared private encounter","startRungMode":"State","locationPolicy":"CurrentOnly",
               "routeRequired":false,"mayRouteToPrivate":false,"privacyFloor":67,
               "openSceneLocationId":"guest-room","currentLocationId":"guest-room",
               "routeDestinationId":null,"routeCompletedAtStep":null,
               "encounterId":{"value":"enc:9:1"},"materialChangeSeq":0,
               "axes":{"setting":"Private","exposure":"None","husbandRole":"Absent","time":"Some","origin":"Planned","otherManBand":"Multiple"},
               "materialContext":"guest-room|Private/None/Absent/Some/Planned/Multiple",
               "finishPolicy":"AllActiveMenMustFinish","allowPartialDepartureContinuation":true,"disposition":"Active"
             },
             "advanceResponse":{
               "storyletId":"group.takes-two","kind":"act",
               "initiatorAgentId":"wife-id","initiatorRole":"wife",
               "targetAgentId":"dean-id","targetRole":"other",
               "verdict":"accept","willingness":0.92,"appointmentMinute":null,
               "mustInclude":[],"mustNot":[],"effects":[],
               "additionalTargets":[
                 {"targetAgentId":"sam-id","targetRole":"other2","verdict":"compromise","willingness":0.61,"mustInclude":[],"mustNot":[],"effects":[]}
               ]
             },
             "agentDirection":{
               "proposals":[],"chosenAgentId":"wife-id","chosenStoryletId":"group.takes-two","managerAllowed":true,
               "displayResponses":{"entries":[
                 {"wifeId":"wife-id","viewerId":"dean-id","response":{"owed":true,"answerStep":6,"how":"taken","displayWhat":"kneel","overtureStep":null,"overtureBeat":null}},
                 {"wifeId":"wife-id","viewerId":"sam-id","response":{"owed":false,"answerStep":7,"how":"taken","displayWhat":"kneel","overtureStep":8,"overtureBeat":"om.flirt"}}
               ]}
             }}
            """;

        var facts = new[]
        {
            new Fact("f-fin", "finish", new SortedDictionary<string, object> { ["a"] = "dean-id", ["b"] = "wife-id", ["encounter"] = "enc:9:1" }, "Engine", "Private", true, 130, 9, false, null, null),
            new Fact("f-left", "encounter-left", new SortedDictionary<string, object> { ["agent"] = "marcus-id", ["encounter"] = "enc:9:1" }, "Engine", "Private", true, 132, 9, false, null, null),
            new Fact("f-conc", "concealed", new SortedDictionary<string, object> { ["agent"] = "ken-id", ["cover"] = "hall-door" }, "Engine", "Private", true, 125, 9, false, null, null),
        };

        var step = StepWithIds() with
        {
            StepIndex = 9,
            PlanJson = planJson,
            FactsJson = JsonSerializer.Serialize(facts, DramaJson.Options),
            VerificationJson = null,
        };

        var view = DirectorPanelViewBuilder.Build(
            step,
            names,
            new Dictionary<string, string> { ["group.takes-two"] = "She takes two." },
            new Dictionary<string, string> { ["guest-room"] = "Guest Room" });

        // 1. Matched EncounterPolicy + 5 EncounterAxes.
        var policy = Assert.IsType<DirectorEncounterPolicyView>(view.EncounterPolicy);
        Assert.Equal("policy.private.some.shared", policy.PolicyId);
        Assert.Equal(5, policy.ActBudget);
        Assert.True(policy.FinishAllowed);
        Assert.Equal("AllActiveMenMustFinish", policy.FinishPolicy);
        Assert.Equal("Active", policy.Disposition);
        var axes = Assert.IsType<DirectorEncounterAxesView>(policy.Axes);
        Assert.Equal("Private", axes.Setting);
        Assert.Equal("None", axes.Exposure);
        Assert.Equal("Absent", axes.HusbandRole);
        Assert.Equal("Some", axes.Time);
        Assert.Equal("Planned", axes.Origin);
        Assert.Equal("Multiple", axes.OtherManBand);

        // 2. EncounterParticipantSet (active / finished / departed men + husband role).
        var participants = Assert.IsType<DirectorEncounterParticipantsView>(view.EncounterParticipants);
        Assert.Equal("Becky", participants.WifeDisplayName);
        Assert.Equal(["Sam"], participants.ActiveOtherMen.Select(p => p.DisplayName).ToArray());
        Assert.Equal(["Dean"], participants.FinishedOtherMen.Select(p => p.DisplayName).ToArray());
        Assert.Equal(["Marcus"], participants.DepartedOtherMen.Select(p => p.DisplayName).ToArray());
        Assert.Equal("Absent", participants.HusbandRole);
        Assert.Equal(3, participants.MaxOtherMen);

        // 3. AdvanceResponses[] (multi-target).
        Assert.NotNull(view.AdvanceResponses);
        Assert.Equal(2, view.AdvanceResponses!.Count);
        Assert.Equal("Dean", view.AdvanceResponses[0].TargetDisplayName);
        Assert.Equal("accept", view.AdvanceResponses[0].Verdict);
        Assert.Equal("Sam", view.AdvanceResponses[1].TargetDisplayName);
        Assert.Equal("compromise", view.AdvanceResponses[1].Verdict);

        // 4. DisplayResponseMap (per-viewer).
        Assert.NotNull(view.DisplayResponses);
        Assert.Equal(2, view.DisplayResponses!.Count);
        Assert.True(view.DisplayResponses[0].Owed);
        Assert.Equal("Dean", view.DisplayResponses[0].ViewerDisplayName);
        Assert.False(view.DisplayResponses[1].Owed);
        Assert.Equal("Sam", view.DisplayResponses[1].ViewerDisplayName);
        Assert.Equal("om.flirt", view.DisplayResponses[1].OvertureBeat);

        // 5. ObserverContext truth (concealed watcher).
        var observer = Assert.IsType<DirectorObserverContextView>(view.ObserverContext);
        Assert.Equal(["Ken"], observer.Observers.Select(o => o.DisplayName).ToArray());

        // 6. Rendered HTML contains all D-527 surfaces and zero raw agent IDs.
        var html = await RenderPanelAsync(
            step,
            names,
            new Dictionary<string, string> { ["group.takes-two"] = "She takes two." },
            new Dictionary<string, string> { ["guest-room"] = "Guest Room" });

        Assert.Contains("data-testid=\"director-encounter-policy\"", html, StringComparison.Ordinal);
        Assert.Contains("policy.private.some.shared", html, StringComparison.Ordinal);
        Assert.Contains("AllActiveMenMustFinish", html, StringComparison.Ordinal);
        Assert.Contains("Private / None", html, StringComparison.Ordinal);
        Assert.Contains("data-testid=\"director-encounter-participants\"", html, StringComparison.Ordinal);
        Assert.Contains("data-testid=\"director-advance-responses\"", html, StringComparison.Ordinal);
        Assert.Contains("data-testid=\"director-display-response-map\"", html, StringComparison.Ordinal);
        Assert.Contains("data-testid=\"director-observer-context\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("wife-id", html, StringComparison.Ordinal);
        Assert.DoesNotContain("dean-id", html, StringComparison.Ordinal);
        Assert.DoesNotContain("sam-id", html, StringComparison.Ordinal);
        Assert.DoesNotContain("marcus-id", html, StringComparison.Ordinal);
        Assert.DoesNotContain("ken-id", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BuilderAndPanel_KeepHistoricalPreD527PlanCleanWithoutErrors()
    {
        var step = StepWithIds();
        var view = DirectorPanelViewBuilder.Build(step);

        Assert.Null(view.EncounterPolicy);
        Assert.Null(view.EncounterParticipants);
        Assert.Empty(view.AdvanceResponses!);
        Assert.Empty(view.DisplayResponses!);
        Assert.Null(view.ObserverContext);

        var html = await RenderPanelAsync(
            step,
            new Dictionary<string, string>(),
            new Dictionary<string, string>(),
            new Dictionary<string, string>());

        Assert.Contains("data-testid=\"director-panel\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-testid=\"director-encounter-policy\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-testid=\"director-observer-context\"", html, StringComparison.Ordinal);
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
