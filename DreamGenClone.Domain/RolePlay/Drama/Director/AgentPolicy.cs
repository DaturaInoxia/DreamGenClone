using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-168 (2026-12-03, operator-approved): an agent's goal. The other man's goal is sex with the wife; the wife's is
/// her own satisfaction (and not being caught); the husband's is his agenda. The goal is authored content in time
/// (weights in the pack); this type is only the identity of the goal, never a beat.
/// </summary>
public sealed record AgentGoal(string Kind, string? TargetRole);

/// <summary>The three goals the first pass implements. The pack supplies the weights and the dimensions they read.</summary>
public static class AgentGoals
{
    public const string PursueSex = "pursue-sex";
    public const string OwnPleasure = "own-pleasure";
    public const string HisAgenda = "his-agenda";

    public static AgentGoal ForRole(string role) => role switch
    {
        DramaRoleNames.Other => new AgentGoal(PursueSex, DramaRoleNames.Wife),
        DramaRoleNames.Wife => new AgentGoal(OwnPleasure, DramaRoleNames.Other),
        DramaRoleNames.Husband => new AgentGoal(HisAgenda, DramaRoleNames.Wife),
        _ => new AgentGoal(HisAgenda, null),
    };
}

/// <summary>A role name, kept here so the policy does not depend on the payload role list.</summary>
public static class DramaRoleNames
{
    public const string Wife = "wife";
    public const string Husband = "husband";
    public const string Other = "other";
}

/// <summary>One eligible storylet for one agent, with the numbers the selector already computed for it.</summary>
public sealed record AgentCandidate(
    StoryletEntry Entry,
    SortedDictionary<string, string> Bindings,
    decimal Interest,
    decimal IntentionStrength,
    decimal Salience,
    bool ServesIntent = false);

/// <summary>
/// One agent's turn: who it is, its goal, the candidate storylets it could take, and its own dimensions (the caller
/// snapshots them; the policy never reads the world directly, so a missing dimension is the caller's failure, not a
/// silent fallback here).
/// </summary>
public sealed record AgentPolicyInput(
    string AgentId,
    string Role,
    AgentGoal Goal,
    IReadOnlyList<AgentCandidate> Candidates,
    IReadOnlyDictionary<string, decimal> Dimensions,
    decimal? ManagerUrgency = null,
    /// <summary>D-379 S3: the frame's start-rung preference (null when no frame is assembled — a fixture/preview).</summary>
    StartRungMode? StartRung = null,
    /// <summary>D-379 S3: the deepest band the current eligible pool opens, read only by State mode.</summary>
    int StateBand = 0);

/// <summary>What an agent decided: one storylet, its utility and urgency, and the goal it served.</summary>
public sealed record AgentProposal(
    string AgentId,
    AgentCandidate Candidate,
    decimal Utility,
    decimal Urgency,
    AgentGoal Goal);

/// <summary>
/// THE AGENT POLICY (D-168). Pure: the agent's own goal and dimensions, the candidates it can take, and the manager's
/// bias. It returns one proposal or null (the agent chooses to do nothing). It never sees the whole story.
/// <para>
/// utility = goal-alignment × urgency × feasibility × manager bias. Feasibility is a risk reading against the agent's
/// risk tolerance for acts (a public act is harder for a cautious agent); the world's eligibility has already removed
/// the illegal actions, so this is preference, not law.
/// </para>
/// </summary>
public static class AgentPolicy
{
    /// <summary>An agent below this utility would rather do nothing than act.</summary>
    public const decimal DefaultThreshold = 0.15m;

    public static AgentProposal? Propose(
        AgentPolicyInput input,
        decimal managerBias = 1m,
        decimal threshold = DefaultThreshold)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (input.StartRung is { } startMode)
        {
            StartRungRanking.EnsureDefined(startMode);
        }

        if (input.Candidates.Count == 0)
        {
            return null;
        }

        var urgency = Urgency(input);
        // D-389: the frame's start-rung preference ranks the LADDER acts. A legal display is the encounter's entry, not
        // a rung; when the agent has a display candidate, the preference may not suppress it (the D-182 own-pleasure
        // alignment decides the display vs ladder choice). The preference resumes when no display is offered.
        var hasDisplay = input.Candidates.Any(candidate =>
            candidate.Entry.Payload.Tags.Contains("content:display", StringComparer.Ordinal));
        AgentProposal? best = null;
        foreach (var candidate in input.Candidates)
        {
            // §12: the manager's goal is a floor for a candidate that SERVES the encounter, so the encounter's urgency
            // (the intent's 0.70) is not outranked by the agent's own pursuit (the other's 0.83). The scheduler's filter
            // is still the guarantee; this is the tiebreaker where the non-act is still legal.
            var effectiveUrgency = candidate.ServesIntent && input.ManagerUrgency is { } managerUrgency
                ? Math.Max(urgency, managerUrgency)
                : urgency;
            // D-379 S3: the frame's start-rung preference ranks the acts by band through the one shared helper. It is a
            // multiplier on the utility, never an exclusion; a non-act has no band and keeps factor 1.
            var startRung = hasDisplay
                ? 1m
                : StartRungRanking.FactorOrOne(
                    input.StartRung,
                    ActRungs.CodeOf(candidate.Entry.Payload),
                    input.StateBand);
            var utility = Alignment(input, candidate)
                * effectiveUrgency
                * Feasibility(input, candidate)
                * managerBias
                * startRung;
            if (best is null || utility > best.Utility)
            {
                best = new AgentProposal(input.AgentId, candidate, utility, effectiveUrgency, input.Goal);
            }
        }

        return best is not null && best.Utility >= threshold ? best : null;
    }

    /// <summary>
    /// FINISH PROGRESSION (2026-12-03, probe `4fea8329`): the act IS the goal, so the ladder advances. HIS acts (the ones
    /// that open his finish) outrank HER acts at the same rung, and the higher rung outranks the lower; the finish itself
    /// is the top. A flat alignment let the scheduler sample the ladder and wander into her acts without ever opening his
    /// finish.
    /// </summary>
    private static decimal Alignment(AgentPolicyInput input, AgentCandidate candidate)
    {
        var storylet = candidate.Entry.Payload;
        var tags = storylet.Tags;
        var isFinish = tags.Contains("finish", StringComparer.Ordinal);
        var isAct = tags.Contains("ladder", StringComparer.Ordinal) || isFinish;
        var rung = SceneSelectionContext.LadderRungOf(ActRungs.CodeOf(storylet));
        var his = isFinish
            || candidate.Entry.Id.Contains(".him", StringComparison.Ordinal)
            || candidate.Entry.Id.Contains("penetrative", StringComparison.Ordinal);
        var her = !his && candidate.Entry.Id.Contains(".her", StringComparison.Ordinal);
        var has = (string tag) => tags.Contains(tag, StringComparer.Ordinal);
        return input.Goal.Kind switch
        {
            AgentGoals.PursueSex => isFinish ? 1.0m
                : isAct ? Math.Min(0.98m, (his ? 0.86m : her ? 0.80m : 0.82m) + (rung * 0.02m))
                : has("agenda:pursue") || has("agenda:opportunity") ? 0.85m
                : 0.15m,
            AgentGoals.OwnPleasure => isAct ? Math.Min(1.0m, 0.90m + (rung * 0.01m))
                : has("content:display") ? DisplayAlignment(input.Dimensions)
                : has("agenda:attention-seeking") ? 0.70m
                : has("agenda:conceal") ? 0.60m
                : 0.20m,
            _ => has("agenda:couple-time") || has("agenda:watchful") || has("agenda:confront") ? 0.80m : 0.20m,
        };
    }

    /// <summary>
    /// D-182 (2026-12-04, operator: "Becky should be proposing the Display in this situation"): for the wife, showing
    /// herself to the other man IS her own pleasure when she is an exhibitionist. The display used to align at a flat 0.70
    /// against a ladder act's 0.90+, so her policy never proposed one — on session `9726c493` she proposed `act.gaze` on
    /// three consecutive beats while the display family was the theme's own focus. The alignment now rises with her own
    /// exhibitionism: 0.70 at 0, 1.00 at 100, crossing the ladder's 0.90 at the engine's HIGH edge (67). A missing
    /// dimension leaves the base 0.70 — no boost, never a guessed 100.
    /// </summary>
    private static decimal DisplayAlignment(IReadOnlyDictionary<string, decimal> dims)
    {
        var exhibitionism = dims.TryGetValue("disposition.exhibitionism", out var value) ? value : 0m;
        return Math.Clamp(0.70m + (0.30m * (exhibitionism / 100m)), 0.70m, 1.0m);
    }

    private static decimal Urgency(AgentPolicyInput input)
    {
        var dims = input.Dimensions;
        decimal Read(string path) => dims.TryGetValue(path, out var value) ? value : 0m;
        var raw = input.Goal.Kind switch
        {
            AgentGoals.PursueSex => Math.Max(Read("drive.pursuit"), Read("need.sexual")),
            AgentGoals.OwnPleasure => Math.Max(Read("affect.arousal"), Read("need.climax")),
            _ => Math.Max(Read("disposition.attentiveness"), Read("need.attention")),
        };
        return Math.Clamp(raw / 100m, 0m, 1m);
    }

    private static decimal Feasibility(AgentPolicyInput input, AgentCandidate candidate)
    {
        var payload = candidate.Entry.Payload;
        if (!payload.Tags.Contains("ladder", StringComparer.Ordinal))
        {
            return 1m;
        }

        // A public act is harder for an agent with low risk tolerance; a risk-taker barely discounts it.
        var risk = input.Dimensions.TryGetValue("disposition.riskTolerance", out var value) ? value : 50m;
        return 0.5m + (risk / 200m);
    }
}
