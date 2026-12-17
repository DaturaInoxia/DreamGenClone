using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-379 S3 (2026-12-15): the encounter frame's <see cref="StartRungMode"/> is a ranking preference on the eligible acts,
/// never a gate or a script. The four authored modes read differently (design §6):
/// Any leaves the state weighting alone; State prefers the band the current state opens; Low prefers lower bands;
/// High prefers higher state-admitted bands. The act's own gates still decide what is legal, and the frame's budget and
/// finish permission are untouched by the preference.
/// </summary>
public sealed class StartRungPreferenceTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";

    [Fact]
    public void StartRung_Any_State_Low_High_RankTheEligibleBandsDifferently()
    {
        var storylets = new List<StoryletEntry>
        {
            Act("act.band-two", "2a"),
            Act("act.band-five", "5a"),
            Act("act.band-eight", "8f"),
        };

        var any = Select(storylets, StartRungMode.Any);
        var anyTwo = Salience(any, "act.band-two");
        var anyFive = Salience(any, "act.band-five");
        var anyEight = Salience(any, "act.band-eight");
        Assert.Equal(anyTwo, anyFive);
        Assert.Equal(anyFive, anyEight);

        var state = Select(storylets, StartRungMode.State);
        var stateTwo = Salience(state, "act.band-two");
        var stateFive = Salience(state, "act.band-five");
        var stateEight = Salience(state, "act.band-eight");
        // State prefers the deepest band the state opens (band 8 here); the lower admitted bands keep their own weight.
        Assert.True(stateEight > stateFive, "State mode prefers the state-opened band");
        Assert.Equal(stateTwo, stateFive);

        var low = Select(storylets, StartRungMode.Low);
        Assert.True(Salience(low, "act.band-two") > Salience(low, "act.band-five"));
        Assert.True(Salience(low, "act.band-five") > Salience(low, "act.band-eight"));

        var high = Select(storylets, StartRungMode.High);
        Assert.True(Salience(high, "act.band-eight") > Salience(high, "act.band-five"));
        Assert.True(Salience(high, "act.band-five") > Salience(high, "act.band-two"));

        // One shared rule: the exact factors the modes own, with every factor positive (never a gate).
        Assert.Equal(1m, StartRungRanking.Factor(StartRungMode.Any, "5a"));
        Assert.Equal(1m + StartRungRanking.StateFrontierBoost, StartRungRanking.Factor(StartRungMode.State, "8f", stateBand: 8));
        Assert.Equal(1m, StartRungRanking.Factor(StartRungMode.State, "5a", stateBand: 8));
        Assert.True(StartRungRanking.Factor(StartRungMode.Low, "2a") > StartRungRanking.Factor(StartRungMode.Low, "8f"));
        Assert.True(StartRungRanking.Factor(StartRungMode.High, "8f") > StartRungRanking.Factor(StartRungMode.High, "2a"));
        Assert.Throws<DreamGenClone.Domain.RolePlay.Drama.DramaConfigurationException>(
            () => StartRungRanking.Factor((StartRungMode)99, "5a"));
    }

    [Fact]
    public void DirectorPolicy_ReadsTheFramesStartRungPreference()
    {
        // The same one shared helper ranks the director's proposal: with no preference the higher rung's own alignment
        // wins; Low flips the actor to the lower band; High keeps the higher band on top with more weight.
        var low = new AgentCandidate(Act("act.band-two", "2a"), Bindings(), Interest: 50m, IntentionStrength: 50m, Salience: 100m);
        var high = new AgentCandidate(Act("act.band-eight", "8f"), Bindings(), Interest: 50m, IntentionStrength: 50m, Salience: 100m);
        var dims = new SortedDictionary<string, decimal>(StringComparer.Ordinal)
        {
            ["drive.pursuit"] = 80m,
            ["need.sexual"] = 70m,
            ["disposition.riskTolerance"] = 70m,
        };

        AgentProposal? Propose(StartRungMode? mode) => AgentPolicy.Propose(new AgentPolicyInput(
            Other,
            DramaRoleNames.Other,
            AgentGoals.ForRole(DramaRoleNames.Other),
            [low, high],
            dims,
            StartRung: mode,
            StateBand: 8));

        Assert.Equal("act.band-eight", Propose(mode: null)!.Candidate.Entry.Id);
        Assert.Equal("act.band-eight", Propose(StartRungMode.Any)!.Candidate.Entry.Id);
        Assert.Equal("act.band-two", Propose(StartRungMode.Low)!.Candidate.Entry.Id);
        Assert.Equal("act.band-eight", Propose(StartRungMode.High)!.Candidate.Entry.Id);
    }

    [Fact]
    public void Brief_HighStart_PreservesBudgetAndFinish()
    {
        var storylets = new List<StoryletEntry>
        {
            Act("act.band-two", "2a"),
            Act("act.band-eight", "8f"),
        };
        var frame = BriefFrame(StartRungMode.High);
        var outcome = Select(storylets, frame, actsLanded: 0, openActCode: null, finishStorylet: null);

        Assert.NotNull(outcome.Result);
        Assert.True(Salience(outcome, "act.band-eight") > Salience(outcome, "act.band-two"));
        Assert.Equal("act.band-eight", outcome.Result!.Storylet.Id);
        // The brief is still 2 acts with the cell's finish permission; the start preference did not touch either.
        Assert.Equal(2, frame.ActBudget);
        Assert.True(frame.FinishAllowed);
        Assert.Equal(2, outcome.Result.Budget!.ActBudget);
        Assert.True(outcome.Result.Budget!.FinishAllowed);
        Assert.False(outcome.Result.Budget!.Spent);
    }

    [Fact]
    public void Private_LowStart_BuildsGradually()
    {
        var storylets = new List<StoryletEntry>
        {
            Act("act.band-two", "2a"),
            Act("act.band-eight", "8f"),
        };
        var frame = PrivateFrame(StartRungMode.Low);
        var outcome = Select(storylets, frame, actsLanded: 0, openActCode: null, finishStorylet: null);

        Assert.NotNull(outcome.Result);
        Assert.True(Salience(outcome, "act.band-two") > Salience(outcome, "act.band-eight"));
        Assert.Equal("act.band-two", outcome.Result!.Storylet.Id);
        Assert.Equal(3, frame.ActBudget);
        Assert.True(frame.FinishAllowed);
        Assert.Equal(3, outcome.Result.Budget!.ActBudget);
        Assert.True(outcome.Result.Budget!.FinishAllowed);
    }

    [Fact]
    public void StartRungMode_DoesNotBypassStateLegality()
    {
        var illegalHigh = Act("act.band-eight", "8f", preconditions: "false");
        var legalLow = Act("act.band-two", "2a");
        var outcome = Select(
            [illegalHigh, legalLow],
            BriefFrame(StartRungMode.High),
            actsLanded: 0,
            openActCode: null,
            finishStorylet: null);

        var high = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.band-eight");
        Assert.False(high.Eligible, string.Join(",", high.Failed));
        Assert.Contains("preconditions", high.Failed);
        Assert.Equal(0m, high.Salience);
        Assert.Equal("act.band-two", outcome.Result!.Storylet.Id);
    }

    [Fact]
    public void HighStart_StillReachesTerminalFinish_AndIncludesTheD382Regression()
    {
        var storylets = new List<StoryletEntry>
        {
            Act("act.band-eight", "8f"),
            Finish("finish.manual.her"),
        };
        var frame = BriefFrame(StartRungMode.High);

        // The opening beat of the Brief under High: the high act is the start, and the budget is not spent (2 acts).
        var start = Select(storylets, frame, actsLanded: 0, openActCode: null, finishStorylet: "finish.manual.her");
        Assert.Equal("act.band-eight", start.Result!.Storylet.Id);
        Assert.False(start.Result.Budget!.Spent);
        Assert.False(start.Result.Budget!.FinishPromoted);

        // The spent Brief: the promoted finish must own the beat (D-382: the finish is preserved BEFORE the open-act
        // ladder suppression), even under the High start preference. The lateral high act must not loop.
        var spent = Select(storylets, frame, actsLanded: 2, openActCode: "8f", finishStorylet: "finish.manual.her");
        Assert.Equal("finish.manual.her", spent.Result!.Storylet.Id);
        Assert.True(spent.Result.Budget!.FinishPromoted);
        var finish = spent.Report.Candidates.Single(candidate => candidate.StoryletId == "finish.manual.her");
        Assert.True(finish.Eligible);
        Assert.True(finish.Salience > 0m);
        var act = spent.Report.Candidates.Single(candidate => candidate.StoryletId == "act.band-eight");
        Assert.Contains("finish:reserved-for-the-encounter", act.Failed);
        Assert.False(act.Eligible);
    }

    // ── the fixtures ────────────────────────────────────────────────────────────────────────────────────────────────

    private static StoryletEntry Act(string id, string code, string preconditions = "true")
        => DramaFixtures.MakeStorylet(
            id,
            tags: ["ladder", "agenda:pursue"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            preconditions: preconditions,
            interest: "100",
            effects: [$"fact('intimacy-step', {{a: wife, b: other, code: '{code}', scene: world.scene.number}})"],
            contract: new StoryletContract([], [], "stop at the act", []));

    private static StoryletEntry Finish(string id)
        => DramaFixtures.MakeStorylet(
            id,
            tags: ["finish", "finish-him", "finish-renderer", "agenda:intimacy"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            preconditions: "true",
            interest: "10");

    private static EncounterFrame BriefFrame(StartRungMode mode)
        => EncounterFrameResolver.Resolve(
                DramaFixtures.BudgetPolicyTable(),
                ActSituationKind.Brief,
                encounterNumber: 1,
                sceneNumber: 1,
                openSceneLocationId: DramaFixtures.Garden,
                currentLocationId: DramaFixtures.Garden)
            with { StartRungMode = mode };

    private static EncounterFrame PrivateFrame(StartRungMode mode)
        => EncounterFrameResolver.Resolve(
                DramaFixtures.BudgetPolicyTable(),
                ActSituationKind.Private,
                encounterNumber: 1,
                sceneNumber: 1,
                openSceneLocationId: DramaFixtures.Garden,
                currentLocationId: DramaFixtures.Garden)
            with { StartRungMode = mode };

    private static SelectionOutcome Select(
        IReadOnlyList<StoryletEntry> storylets,
        StartRungMode mode)
        => Select(
            storylets,
            BriefFrame(mode),
            actsLanded: 0,
            openActCode: null,
            finishStorylet: null);

    private static SelectionOutcome Select(
        IReadOnlyList<StoryletEntry> storylets,
        EncounterFrame frame,
        int actsLanded,
        string? openActCode,
        string? finishStorylet)
    {
        var finishPending = finishStorylet is not null && actsLanded >= frame.ActBudget;
        var agents = new List<AgentRuntime>
        {
            DramaFixtures.Agent(Wife, "wife", arousal: 70m, location: DramaFixtures.Garden),
            DramaFixtures.Agent(Other, "other", arousal: 60m, location: DramaFixtures.Garden),
            DramaFixtures.Agent(Husband, "husband", location: DramaFixtures.Kitchen),
        };
        var facts = new List<Fact>
        {
            DramaFixtures.MakeFact("open", "scene-open", 100,
                ("a", Wife), ("b", Other), ("loc", DramaFixtures.Garden), ("scene", 1m)),
        };
        var state = DramaFixtures.State(agents: agents, facts: facts, clockMinute: 110, stepIndex: 2);
        var view = DramaFixtures.View(state);
        var scene = new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
        {
            Encounter = new EncounterIdentity(1, true, 1),
            BeatsInScene = 1,
            LadderDepth = 0,
            ActKind = frame.SituationKind.ToString().ToLowerInvariant(),
            ActBudget = frame.ActBudget,
            ActFinishAllowed = frame.FinishAllowed,
            ActsLanded = actsLanded,
            OpenActCode = openActCode,
            FinishPending = finishPending,
            Frame = frame,
            StartRung = frame.StartRungMode,
        };

        return StoryletSelector.TrySelect(new SelectionRequest(
            storylets,
            agents,
            IntentionCalculator.Compute(agents, storylets, view),
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            Array.Empty<BoundaryRuleEntry>(),
            Array.Empty<TendencyBundleEntry>(),
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            PickedStoryletId: null,
            2,
            1UL,
            0,
            0,
            DramaFixtures.Locations(),
            scene));
    }

    private static decimal Salience(SelectionOutcome outcome, string storyletId)
        => outcome.Report.Candidates.Single(candidate => candidate.StoryletId == storyletId).Salience;

    private static SortedDictionary<string, string> Bindings()
        => new(StringComparer.Ordinal)
        {
            ["wife"] = Wife,
            ["other"] = Other,
        };
}
