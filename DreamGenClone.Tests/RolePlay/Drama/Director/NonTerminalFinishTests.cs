using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// Ruling A (operator, 2026-12-06): a prose orgasm is recorded, but it does not finish the act. The fact carries
/// <c>in-act: 1</c>; the terminal readers (the resolve/return reservation here) ignore it, while the record and the
/// refractory still see it. The next beat remains a sex act.
/// </summary>
public sealed class NonTerminalFinishTests
{
    [Fact]
    public void FinishTerminal_ReadsTheInActArgument()
    {
        var terminal = MakeFact("finish", 2, ("a", "o"), ("b", "w"), ("place", "Creampie"), ("scene", 1));
        var inAct = MakeFact("finish", 2, ("a", "o"), ("b", "w"), ("place", "Creampie"), ("scene", 1), ("in-act", 1m));

        Assert.False(FinishTerminal.IsInAct(terminal));
        Assert.True(FinishTerminal.IsInAct(inAct));
    }

    [Fact]
    public void AnInActFinish_DoesNotTriggerTheResolveReservation()
    {
        var context = ContextFor(inAct: true);

        Assert.True(context.IsOpen);
        Assert.False(context.FinishUnresolved);
        Assert.False(context.FinishReturnPending);
    }

    [Fact]
    public void ATerminalFinish_TriggersTheResolveReservation()
    {
        var context = ContextFor(inAct: false);

        Assert.True(context.IsOpen);
        Assert.True(context.FinishUnresolved);
    }

    private static SceneSelectionContext ContextFor(bool inAct)
    {
        var wife = DramaFixtures.Agent("w", DramaRoles.Wife);
        var other = DramaFixtures.Agent("o", DramaRoles.Other);
        var finish = inAct
            ? MakeFact("finish", 2, ("a", "o"), ("b", "w"), ("place", "Creampie"), ("scene", 1), ("in-act", 1m))
            : MakeFact("finish", 2, ("a", "o"), ("b", "w"), ("place", "Creampie"), ("scene", 1));
        var facts = new List<Fact>
        {
            MakeFact("scene-open", 1, ("a", "w"), ("b", "o"), ("scene", 1)),
            MakeFact("intimacy-step", 1, ("a", "w"), ("b", "o"), ("code", "3a"), ("scene", 1)),
            finish,
        };

        var context = SceneSelectionContext.ForLegacy(facts, [wife, other], stepIndex: 3, DramaFixtures.PostEncounterPolicy());
        Assert.NotNull(context);
        return context!;
    }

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
