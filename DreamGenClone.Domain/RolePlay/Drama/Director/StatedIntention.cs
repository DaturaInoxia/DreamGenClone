using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// B10 (2026-11-28, session 4b579265): a STATED INTENTION. Beat 8 ended with Becky saying she would choose - but after she had
/// pushed him - and beat 9 never bound Ken, never staged the push, and returned her to the other men. The intention is committed
/// as an <c>intention</c> fact, and this class is the one place that answers "what does the night owe the reader right now".
/// <para>
/// A notice is LIVE while it was committed on the immediately previous step: the promise is to the next beat, not to the rest of
/// the night. Selection prefers a beat that binds the person it names; when no such beat exists the next beat must show the
/// intention ABANDONED on the page, which is the clause <see cref="AbandonClause"/> supplies.
/// </para>
/// </summary>
public static class StatedIntention
{
    /// <summary>The fact type a stated intention is committed as.</summary>
    public const string FactType = "intention";

    /// <summary>
    /// The agent the newest live intention names, or null when there is none. "Live" means committed on the immediately previous
    /// step, so an intention older than one beat is no longer owed.
    /// </summary>
    public static string? Target(ICelState state, int stepIndex)
    {
        ArgumentNullException.ThrowIfNull(state);

        string? target = null;
        var newest = -1;
        foreach (var fact in state.AllFacts())
        {
            if (!string.Equals(fact.FactTypeId, FactType, StringComparison.Ordinal)
                || fact.StepIndex < stepIndex - 1
                || fact.StepIndex < newest)
            {
                continue;
            }

            if (fact.Args.TryGetValue("b", out var who) && who is string agentId && !string.IsNullOrWhiteSpace(agentId))
            {
                target = agentId;
                newest = fact.StepIndex;
            }
        }

        return target;
    }

    /// <summary>
    /// The clause the next beat carries when nothing available can discharge the intention. It names the abandonment as the
    /// thing the page must stage, because a thread that simply stops reads as an error rather than as a choice.
    /// </summary>
    public static string AbandonClause(string name)
        => $"The intention that {name} declared last beat is NOT discharged in this one: show it being abandoned on the page - "
            + $"{name} starts toward it and does not go, or chooses otherwise and says so - so the reader sees a decision rather "
            + "than a dropped thread.";
}
