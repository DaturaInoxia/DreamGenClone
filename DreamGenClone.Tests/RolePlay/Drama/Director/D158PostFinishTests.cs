using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-158 (2026-12-01, operator ruling (c)): a finished encounter keeps a floor. The selector's opening gate reads three
/// pieces of the closed scene â€” why it closed, the deepest code it reached, and how many beats have passed since his finish
/// â€” and this class pins the policy, the refractory twin, and the fact reads the gate depends on.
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

        // The helper evaluates the same clamp: floor 2, ceiling 8, slope 0.07 from a base of 9.
        Assert.Equal(8m, FinishRefractory.BeatsOf(0m));
        Assert.Equal(7.6m, FinishRefractory.BeatsOf(20m));
        Assert.Equal(2m, FinishRefractory.BeatsOf(100m));
        Assert.Equal(2m, FinishRefractory.BeatsOf(1000m));
    }

    // â”€â”€ The opening rule â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Theory]
    [InlineData("1a", "1g", true)]   // below the closed encounter's anchor: refused
    [InlineData("1g", "1g", true)]   // the same code again: refused (a repeat, not a new encounter)
    [InlineData("2a", "1g", false)]  // above it: allowed
    public void OpeningBelowOrAtTheClosedEncountersAnchor_IsRefused(string candidate, string anchor, bool refused)
    {
        var verdict = LadderPolicy.DenyOpening(candidate, anchor, isFinish: false);
        if (refused)
        {
            Assert.NotNull(verdict);
            Assert.StartsWith("ladder:", verdict, StringComparison.Ordinal);
            Assert.Contains(anchor, verdict, StringComparison.Ordinal);
        }
        else
        {
            Assert.Null(verdict);
        }
    }

    [Fact]
    public void AnOpeningWithNoFloor_OrAFinish_IsLeftToItsOwnGate()
    {
        Assert.Null(LadderPolicy.DenyOpening("1a", null, isFinish: false));
        Assert.Null(LadderPolicy.DenyOpening(null, "1g", isFinish: false));
        Assert.Null(LadderPolicy.DenyOpening("1a", "1g", isFinish: true));
    }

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

        var context = SceneSelectionContext.For(facts, [wife, other], stepIndex: 4);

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

        var context = SceneSelectionContext.For(facts, [wife, other], stepIndex: 4);

        Assert.NotNull(context);
        Assert.Equal("separation", context!.LastCloseReason);
        Assert.Null(context.BeatsSinceHisFinish);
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


