using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>
/// Ruling A (operator, 2026-12-06): *"if the prose has an orgasm fine it can and should be recorded, it should not
/// finish the act."* A <c>finish</c> fact is therefore decided by its <c>in-act</c> argument, not by its type:
/// <list type="bullet">
/// <item><b>terminal</b> — the planned finish (the finish beat, a <c>finish-in-act</c> plan, or a prose finish on a
/// finish beat). It closes the encounter, opens the resolve and ends the ladder.</item>
/// <item><b>non-terminal / in-act</b> — a prose orgasm on a stop-at-act beat. The page is the record and the fact is
/// committed, but the act and the encounter continue: it must not close the ladder, close the scene, or trigger the
/// resolve.</item>
/// </list>
/// The readers that mean "the encounter has finished" (the selector's ladder gate, the resolve reservation, the
/// finish-pending reservation) ask <see cref="IsInAct"/> and ignore a non-terminal record. The refractory and the
/// record itself still see it: he did come, and the page says so.
/// </summary>
public static class FinishTerminal
{
    /// <summary>The argument the orchestrator adds to a prose finish kept on a stop-at-act ladder beat (<c>1</c>).</summary>
    public const string InActArgument = "in-act";

    /// <summary>True when this finish is a prose orgasm recorded inside the act, not the encounter's terminal finish.</summary>
    public static bool IsInAct(Fact fact)
    {
        ArgumentNullException.ThrowIfNull(fact);

        return fact.Args.TryGetValue(InActArgument, out var value)
            && value is decimal number
            && number != 0m;
    }
}
