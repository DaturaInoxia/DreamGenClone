using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-158 (2026-12-01, operator ruling (c)): the post-finish state. The opening floor itself was RETIRED by ruling 2
/// (operator, 2026-12-06: "lower than last scene allowed"); this class keeps the refractory twin and the closed-scene
/// reads (why it closed, the deepest code it reached, the beats since his finish). The selector no longer applies a floor.
/// </summary>
public sealed class D158PostFinishTests
{
    // â”€â”€ The refractory is the finish renderer's own number â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public void TheRefractory_TakesItsNumbersFromTheFinishRenderersAuthoredGate()
    {
        // One truth: the selector's act-level window is the finish renderer's authored expression, not a second constant.
        var text = File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "Storylet", "finish.him.md")).Replace("\\u0027", "'", StringComparison.Ordinal);
        Assert.Contains(
            "beats_since(fact('finish', {a: other}), none: 9999) >= clamp(9 - 0.07 * agent(other).sex.recovery, 2, 8)",
            text,
            StringComparison.Ordinal);

        // The helper evaluates the persisted EngineSettings.finish refractory policy (floor 2, ceiling 8, slope 0.07, base 9).
        var settings = DramaFixtures.FinishPolicy();
        Assert.Equal(8m, FinishRefractory.BeatsOf(0m, settings));
        Assert.Equal(7.6m, FinishRefractory.BeatsOf(20m, settings));
        Assert.Equal(2m, FinishRefractory.BeatsOf(100m, settings));
        Assert.Equal(2m, FinishRefractory.BeatsOf(1000m, settings));

        // Custom authored values change the window with no hardcoded bounds.
        var custom = new FinishSettings(0.65m, RefractoryBase: 12m, RefractoryRecoverySlope: 0.1m, RefractoryMinBeats: 3m, RefractoryMaxBeats: 10m);
        Assert.Equal(10m, FinishRefractory.BeatsOf(0m, custom));
        Assert.Equal(9m, FinishRefractory.BeatsOf(30m, custom));
        Assert.Equal(3m, FinishRefractory.BeatsOf(100m, custom));

        var missing = Assert.Throws<DramaConfigurationException>(() => FinishRefractory.BeatsOf(20m, null!));
        Assert.Equal("DRAMA-CFG-002", missing.Code);

        var partial = new FinishSettings(0.65m);
        var missingField = Assert.Throws<DramaConfigurationException>(() => FinishRefractory.BeatsOf(20m, partial));
        Assert.Equal("DRAMA-CFG-002", missingField.Code);
        Assert.Contains("refractoryBase", missingField.Message, StringComparison.Ordinal);
    }

    // â”€â”€ The opening rule â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    // The D-158 opening floor was retired by ruling 2 (2026-12-06); a new scene may start lower than the last one.

    // â”€â”€ What the selector reads from the closed scene â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public void TheClosedScene_ReportsItsReasonAnchorAndBeatsSinceHisFinish()
    {
        var wife = DramaFixtures.Agent("w", DramaRoles.Wife);
        var other = DramaFixtures.Agent("o", DramaRoles.Other);
        var facts = new List<Fact>
        {
            MakeFact("scene-open", 1, ("a", "w"), ("b", "o"), ("scene", 1)),
            MakeFact("intimacy-step", 2, ("a", "w"), ("b", "o"), ("code", "1g"), ("scene", 1)),
            MakeFact("finish", 3, ("a", "o"), ("b", "w"), ("scene", 1)),
            MakeFact("scene-close", 3, ("a", "w"), ("b", "o"), ("reason", "declared"), ("scene", 1)),
        };

        var context = SceneSelectionContext.ForLegacy(facts, [wife, other], stepIndex: 4, DramaFixtures.PostEncounterPolicy());

        Assert.NotNull(context);
        Assert.False(context!.IsOpen);
        Assert.True(context.PairTogether);
        Assert.Equal("declared", context.LastCloseReason);
        Assert.Equal("1g", context.LastClosedAnchorCode);
        Assert.Equal("o", context.FinishedOtherId);
        Assert.Equal(0m, context.BeatsSinceHisFinish);
    }

    [Fact]
    public void ASeparationClose_LeavesNoFloorToCarry()
    {
        var wife = DramaFixtures.Agent("w", DramaRoles.Wife);
        var other = DramaFixtures.Agent("o", DramaRoles.Other);
        var facts = new List<Fact>
        {
            MakeFact("scene-open", 1, ("a", "w"), ("b", "o"), ("scene", 1)),
            MakeFact("intimacy-step", 2, ("a", "w"), ("b", "o"), ("code", "1g"), ("scene", 1)),
            MakeFact("scene-close", 3, ("a", "w"), ("b", "o"), ("reason", "separation"), ("scene", 1)),
        };

        var context = SceneSelectionContext.ForLegacy(facts, [wife, other], stepIndex: 4, DramaFixtures.PostEncounterPolicy());

        Assert.NotNull(context);
        Assert.Equal("separation", context!.LastCloseReason);
        Assert.Null(context.BeatsSinceHisFinish);
    }

    [Fact]
    public void OpeningGate_RequiresFinishPolicyAndEnforcesAuthoredRefractoryWindow()
    {
        var wife = DramaFixtures.Agent("w", DramaRoles.Wife);
        var other = DramaFixtures.Agent("o", DramaRoles.Other);
        other.Dims["sex.recovery"] = 50m;
        var facts = new List<Fact>
        {
            MakeFact("advance-accepted", 1, ("a", "w"), ("b", "o"), ("what", "touch")),
            MakeFact("scene-open", 1, ("a", "w"), ("b", "o"), ("scene", 1)),
            MakeFact("intimacy-step", 2, ("a", "w"), ("b", "o"), ("code", "3a"), ("scene", 1)),
            MakeFact("finish", 3, ("a", "o"), ("b", "w"), ("scene", 1)),
            MakeFact("scene-close", 3, ("a", "w"), ("b", "o"), ("reason", "satiety"), ("scene", 1)),
            MakeFact("finish-resolved", 4, ("a", "w"), ("b", "o"), ("how", "leave")),
            MakeFact("aftermath", 5, ("a", "w"), ("kind", "return")),
            MakeFact("got-away", 6, ("a", "w"), ("what", "got away")),
        };

        var act = DramaFixtures.MakeStorylet(
            "act.manual.her",
            initiatorRole: "wife",
            tags: ["ladder", "agenda:pursue"],
            preconditions: "true",
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '3a'}, channel: 'Public')"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)]);
        var agents = new[] { wife, other };
        var state = DramaFixtures.State(agents: agents, facts: facts, stepIndex: 7);
        var view = DramaFixtures.View(state);
        var scene = SceneSelectionContext.ForLegacy(facts, agents, stepIndex: 7, DramaFixtures.PostEncounterPolicy())!;
        Assert.Equal(3m, scene.BeatsSinceHisFinish);

        SelectionRequest Build(FinishSettings? finishPolicy) => new(
            [act],
            agents,
            IntentionCalculator.Compute(agents, [act], view),
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            [],
            [],
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            null,
            7,
            42UL,
            0,
            0,
            DramaFixtures.Locations(),
            Scene: scene,
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy(),
            FinishPolicy: finishPolicy);

        var missing = Assert.Throws<DramaConfigurationException>(() => StoryletSelector.TrySelect(Build(null)));
        Assert.Equal("DRAMA-CFG-002", missing.Code);
        Assert.Contains("EngineSettings.finish", missing.Message, StringComparison.Ordinal);

        // With recovery=50 and pack settings (9 - 0.07*50 = 5.5 beats), 3 beats since finish is still inside refractory.
        var blocked = StoryletSelector.TrySelect(Build(DramaFixtures.FinishPolicy()));
        var candidate = Assert.Single(blocked.Report.Candidates);
        Assert.False(candidate.Eligible);
        Assert.Contains(candidate.Failed, failure => failure.StartsWith("ladder:aftermath", StringComparison.Ordinal));
    }

    // â”€â”€ Helpers â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private static Fact MakeFact(string type, int step, params (string Key, object Value)[] args)
    {
        var sorted = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (key, value) in args)
        {
            sorted[key] = value;
        }

        return new Fact(
            $"{type}:{step}",
            type,
            sorted,
            "Engine",
            "Private",
            Truth: true,
            ClockMinute: step * 10,
            StepIndex: step,
            IsMilestone: false,
            PlannedCheckId: null,
            EvidenceSpan: null);
    }
}


