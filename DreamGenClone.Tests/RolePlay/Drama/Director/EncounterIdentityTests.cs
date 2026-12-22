using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-223 (2026-12-07, session 4b3599b7): the ONE encounter identity, derived from committed facts. The epoch is the
/// night's encounter ordinal (the count of committed <c>scene-open</c> facts) and is stable across a <c>scene-close</c>:
/// that stability is what stops the one-reaction round from emptying itself after the first close.
/// </summary>
public sealed class EncounterIdentityTests
{
    [Fact]
    public void TheEpoch_IsZeroBeforeTheFirstScene_AndTheNumberIsThePairs()
    {
        var context = SceneSelectionContext.For([], [Wife(), Other()], stepIndex: 1);

        Assert.NotNull(context);
        Assert.Equal(EncounterIdentity.None, context!.Encounter);
        Assert.False(context.Encounter.IsOpen);
    }

    [Fact]
    public void AnOpenScene_CarriesItsNumberAndEpoch()
    {
        var facts = new List<Fact>
        {
            Fact("scene-open", 1, ("a", "w"), ("b", "o"), ("scene", 1m)),
        };

        var context = SceneSelectionContext.For(facts, [Wife(), Other()], stepIndex: 3);

        Assert.NotNull(context);
        Assert.True(context!.Encounter.IsOpen);
        Assert.Equal(1, context.Encounter.Number);
        Assert.Equal(1, context.Encounter.Epoch);
    }

    [Fact]
    public void AnOpenV2Scene_CarriesItsDurableEncounterId()
    {
        var id = EncounterId.ForOpening(1, 1);
        var facts = new List<Fact>
        {
            Fact(
                "scene-open",
                1,
                (EncounterFrame.Args.Encounter, id.Value),
                ("a", "w"),
                ("b", "o"),
                ("scene", 1m)),
        };

        var context = SceneSelectionContext.For(facts, [Wife(), Other()], stepIndex: 2);

        Assert.NotNull(context);
        Assert.Equal(id, context!.EncounterId);
    }

    [Fact]
    public void AClosedScene_KeepsTheLastNumberAndTheSameEpoch()
    {
        // D-223's exact shape: the close ends the scene, not the encounter run. The epoch must NOT fall back to 0 here —
        // that fallback is what made the round's walk-back read "another scene" on the first beat after the close.
        var facts = new List<Fact>
        {
            Fact("scene-open", 1, ("a", "w"), ("b", "o"), ("scene", 1m)),
            Fact("scene-close", 4, ("a", "w"), ("b", "o"), ("reason", "interruption"), ("scene", 1m)),
        };

        var context = SceneSelectionContext.For(facts, [Wife(), Other()], stepIndex: 5);

        Assert.NotNull(context);
        Assert.False(context!.Encounter.IsOpen);
        Assert.Equal(1, context.Encounter.Number);
        Assert.Equal(1, context.Encounter.Epoch);
    }

    [Fact]
    public void TheNextScene_AdvancesTheEpoch()
    {
        var facts = new List<Fact>
        {
            Fact("scene-open", 1, ("a", "w"), ("b", "o"), ("scene", 1m)),
            Fact("scene-close", 4, ("a", "w"), ("b", "o"), ("reason", "interruption"), ("scene", 1m)),
            Fact("scene-open", 9, ("a", "w"), ("b", "o"), ("scene", 2m)),
        };

        var context = SceneSelectionContext.For(facts, [Wife(), Other()], stepIndex: 10);

        Assert.NotNull(context);
        Assert.True(context!.Encounter.IsOpen);
        Assert.Equal(2, context.Encounter.Number);
        Assert.Equal(2, context.Encounter.Epoch);
    }

    [Fact]
    public void Opening_MovesTheIdentityToTheSceneTheBeatStarts()
    {
        var closed = new EncounterIdentity(1, IsOpen: false, Epoch: 1);

        var opening = closed.Opening();

        Assert.Equal(2, opening.Number);
        Assert.True(opening.IsOpen);
        Assert.Equal(2, opening.Epoch);
    }

    private static AgentRuntime Wife() => DramaFixtures.Agent("w", DramaRoles.Wife);

    private static AgentRuntime Other() => DramaFixtures.Agent("o", DramaRoles.Other);

    private static Fact Fact(string type, int step, params (string Key, object Value)[] args)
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
