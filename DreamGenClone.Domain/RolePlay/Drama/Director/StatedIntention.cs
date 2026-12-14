using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// B10 (2026-11-28, session 4b579265) / D-161 T0.3 (2026-12-02): a STATED INTENTION the night owes the reader. Beat 8
/// ended with Becky saying she would choose - but after she had pushed him - and beat 9 never bound Ken, never staged the
/// push, and returned her to the other men. The intention is committed as an <c>intention</c> fact, and this record is
/// everything that fact said: who promised, what they promised, and the person it was promised to.
/// <para>
/// A notice is LIVE while it was committed on the immediately previous step: the promise is to the next beat, not to the
/// rest of the night. It is ADDRESSED by a beat only when the beat binds every agent the promise names - the declarer and
/// the person they promised. Binding the declarer alone is not addressing it: prose session <c>9373e52d</c> step 9 promised
/// "I'll be right behind you", and step 10 bound Ken in the living room for its own reasons while his wife was out at the
/// fire; the old record treated that as a discharge, so the break was never marked.
/// </para>
/// </summary>
public sealed record LiveCommitment(string AgentId, string What, string? AimedAtAgentId);

public static class StatedIntention
{
    /// <summary>The fact type a stated intention is committed as.</summary>
    public const string FactType = "intention";

    /// <summary>
    /// The newest live commitment, or null when there is none. "Live" means committed on the immediately previous step, so
    /// an intention older than one beat is no longer owed.
    /// </summary>
    public static LiveCommitment? Live(ICelState state, int stepIndex)
    {
        ArgumentNullException.ThrowIfNull(state);

        LiveCommitment? live = null;
        var newest = -1;
        foreach (var fact in state.AllFacts())
        {
            if (!string.Equals(fact.FactTypeId, FactType, StringComparison.Ordinal)
                || fact.StepIndex < stepIndex - 1
                || fact.StepIndex < newest)
            {
                continue;
            }

            if (!fact.Args.TryGetValue("a", out var who) || who is not string agentId || string.IsNullOrWhiteSpace(agentId))
            {
                continue;
            }

            var what = fact.Args.TryGetValue("what", out var declared) && declared is string words
                ? words
                : string.Empty;
            var aimedAt = fact.Args.TryGetValue("b", out var to) && to is string target && !string.IsNullOrWhiteSpace(target)
                ? target
                : null;

            live = new LiveCommitment(agentId, what, aimedAt);
            newest = fact.StepIndex;
        }

        return live;
    }

    /// <summary>The agent the newest live intention names, or null when there is none.</summary>
    public static string? Target(ICelState state, int stepIndex) => Live(state, stepIndex)?.AgentId;

    /// <summary>
    /// Every agent the commitment names: the declarer first, then the person it was promised to when it names one
    /// (ordinal, without duplicates). A beat addresses the commitment only when it binds all of them.
    /// </summary>
    public static IReadOnlyList<string> NamedAgents(LiveCommitment commitment)
    {
        ArgumentNullException.ThrowIfNull(commitment);

        var agents = new List<string>(2) { commitment.AgentId };
        if (commitment.AimedAtAgentId is not null
            && !string.Equals(commitment.AimedAtAgentId, commitment.AgentId, StringComparison.Ordinal))
        {
            agents.Add(commitment.AimedAtAgentId);
        }

        return agents;
    }

    /// <summary>
    /// Whether a beat whose bound agents are <paramref name="boundAgentIds"/> addresses the commitment. One rule for
    /// selection and for the contract: a beat addresses the promise only when it binds EVERY agent the promise names.
    /// </summary>
    public static bool Addresses(LiveCommitment commitment, IEnumerable<string> boundAgentIds)
    {
        ArgumentNullException.ThrowIfNull(commitment);
        ArgumentNullException.ThrowIfNull(boundAgentIds);

        var bound = new HashSet<string>(boundAgentIds, StringComparer.Ordinal);
        foreach (var agentId in NamedAgents(commitment))
        {
            if (!bound.Contains(agentId))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// The clause the next beat carries while the commitment is not addressed: it names what was promised and offers BOTH
    /// branches - keep it, or show the abandonment as a decision. A thread that simply stops reads as an error rather than
    /// as a choice, and forcing the promise to be kept would decide the character (I-14).
    /// </summary>
    public static string Clause(LiveCommitment commitment, string declarerName, string? aimedAtName)
    {
        ArgumentNullException.ThrowIfNull(commitment);

        var promise = string.IsNullOrWhiteSpace(commitment.What)
            ? "the promise they made last beat"
            : $"the promise they made last beat - \"{commitment.What}\"";
        var to = string.IsNullOrWhiteSpace(aimedAtName) ? string.Empty : $" to {aimedAtName}";

        return $"The intention {declarerName} declared last beat is NOT discharged in this one: {declarerName} made "
            + $"{promise}{to}. Show EITHER that it is kept (the beat stages it) OR that it is abandoned on the page - "
            + $"{declarerName} starts toward it and does not go, or chooses otherwise and says so - so the reader sees a "
            + "decision rather than a dropped thread.";
    }
}
