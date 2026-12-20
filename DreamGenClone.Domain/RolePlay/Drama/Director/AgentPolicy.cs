using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Random;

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
    /// <summary>
    /// D-458 (2026-12-18): the seeded uniform draw that breaks an equal-utility tie. Null for callers that do not run
    /// the seeded agent path (fixtures/previews): those keep the first-wins (catalog) order.
    /// </summary>
    decimal? Tiebreak = null,
    /// <summary>
    /// D-462 (2026-12-18): the act currently open in the encounter (its intimacy-step code), or null. The agents prefer
    /// continuing/escalating that act over switching to an unrelated one. This is a scene preference, not a ladder
    /// rank; the act's state/place/consent gates still decide eligibility.
    /// </summary>
    string? OpenActCode = null,
    /// <summary>
    /// D-476: the tone of the open act (the newest <c>act-register</c> kind), when one is recorded.
    /// </summary>
    string? OpenActRegister = null);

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

    /// <summary>D-462: the scene-aware preference for continuing the act already open (base or register).</summary>
    public const decimal OpenActContinuation = 1.25m;

    /// <summary>
    /// D-476 (operator, session c3bc9d81 step 6, 2026-12-19): a small preference for the same TONE as the open act. The
    /// register variants share the act code and the utility, so without this the D-458 tiebreak swaps a hungry tone for
    /// a hesitant one; the tone is not an escalation and the base/other registers stay legal. Preference, never exclusion.
    /// </summary>
    public const decimal RegisterContinuation = 1.10m;

    /// <summary>D-458: the RNG stream the equal-utility tiebreak draws come from; its own stream, never the selector's.</summary>
    public const string TiebreakStream = "director.agent-tiebreak";

    /// <summary>
    /// D-458 (operator, 2026-12-18: "seeded tiebreak"): the seeded uniform draw an agent uses to break an equal-utility
    /// tie. The caller passes the state's next index for <see cref="TiebreakStream"/> and journals the returned draw, so
    /// a replay reproduces it and the state's RNG counter advances like every other draw.
    /// </summary>
    public static RngDraw TiebreakDraw(ulong sessionSeed, long index)
    {
        if (index < 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Agent tiebreak: negative draw index {index}.");
        }

        var streamSeed = RandomStreams.StreamSeed(sessionSeed, TiebreakStream);
        var value = RandomStreams.Uniform(RandomStreams.Draw(streamSeed, index));
        return new RngDraw(TiebreakStream, index, value, "agent-tiebreak");
    }

    public static AgentProposal? Propose(
        AgentPolicyInput input,
        decimal managerBias = 1m,
        decimal threshold = DefaultThreshold)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (input.Candidates.Count == 0)
        {
            return null;
        }

        var urgency = Urgency(input);
        var tied = new List<(AgentCandidate Candidate, decimal Utility, decimal Urgency)>();
        foreach (var candidate in input.Candidates)
        {
            // §12: the manager's goal is a floor for a candidate that SERVES the encounter, so the encounter's urgency
            // (the intent's 0.70) is not outranked by the agent's own pursuit (the other's 0.83). The scheduler's filter
            // is still the guarantee; this is the tiebreaker where the non-act is still legal.
            var effectiveUrgency = candidate.ServesIntent && input.ManagerUrgency is { } managerUrgency
                ? Math.Max(urgency, managerUrgency)
                : urgency;
            // D-462 (2026-12-18): the ladder's start-rung factor is removed. The scene preference is the open act:
            // while an act is open, the agent prefers continuing/escalating that act (the base act or a register of it)
            // over switching to a different action. This is a preference, never an exclusion.
            var continuation = input.OpenActCode is { Length: > 0 } openCode
                && string.Equals(ActRungs.CodeOf(candidate.Entry.Payload), openCode, StringComparison.Ordinal)
                ? OpenActContinuation
                : 1m;
            // D-476: carry the open act's TONE as well as its code. The register variants are equal-utility tone
            // choices of the same act; without this the D-458 tiebreak flips hungry -> hesitant. Preference, not a gate.
            var registerContinuation = input.OpenActRegister is { Length: > 0 } openRegister
                && string.Equals(ActRungs.CodeOf(candidate.Entry.Payload), input.OpenActCode, StringComparison.Ordinal)
                && string.Equals(ContractBuilder.RegisterKindOf(candidate.Entry.Payload), openRegister, StringComparison.Ordinal)
                ? RegisterContinuation
                : 1m;
            var utility = Alignment(input, candidate)
                * effectiveUrgency
                * Feasibility(input, candidate)
                * managerBias
                * continuation
                * registerContinuation;
            if (tied.Count == 0 || utility > tied[0].Utility)
            {
                tied.Clear();
                tied.Add((candidate, utility, effectiveUrgency));
            }
            else if (utility == tied[0].Utility)
            {
                tied.Add((candidate, utility, effectiveUrgency));
            }
        }

        if (tied.Count == 0 || tied[0].Utility < threshold)
        {
            return null;
        }

        // D-458 (operator, 2026-12-18: "seeded tiebreak"): an equal-utility tie is broken by the seeded agent-tiebreak
        // draw, not by candidate order. The catalog is alphabetical, so the old first-wins loop made the first act win
        // every tie (session d568ec45 step 31: grind/kiss/neck/touch stayed tied across beats). A fixture/preview with no
        // draw keeps the first-wins order.
        var chosen = tied[0];
        if (tied.Count > 1 && input.Tiebreak is { } draw)
        {
            var index = Math.Clamp((int)Math.Floor(draw * tied.Count), 0, tied.Count - 1);
            chosen = tied[index];
        }

        return new AgentProposal(input.AgentId, chosen.Candidate, chosen.Utility, chosen.Urgency, input.Goal);
    }

    /// <summary>
    /// Act goal alignment. The finish is still the top; HIS acts (the ones that open his finish) stay ahead of HER acts,
    /// and the open-act continuation preference lives in <see cref="Propose"/> rather than in a rung rank. D-462: no
    /// act is preferred for having a higher ladder code; the higher-rung bonus is removed.
    /// </summary>
    private static decimal Alignment(AgentPolicyInput input, AgentCandidate candidate)
    {
        var storylet = candidate.Entry.Payload;
        var tags = storylet.Tags;
        var isFinish = tags.Contains("finish", StringComparer.Ordinal);
        var isAct = tags.Contains("ladder", StringComparer.Ordinal) || isFinish;
        var has = (string tag) => tags.Contains(tag, StringComparer.Ordinal);
        return input.Goal.Kind switch
        {
            // D-443/D-467: either side pursues. When an act is legal the other man's pursuit proposes an act, not only a
            // second approach; the finish remains above it, and the Feasibility risk discount still prices a public act.
            AgentGoals.PursueSex => isFinish ? 1.0m
                : isAct ? 1.10m
                : has("agenda:pursue") || has("agenda:opportunity") ? 0.85m
                : 0.15m,
            AgentGoals.OwnPleasure => isAct ? 0.90m
                : has("content:display") ? DisplayAlignment(input.Dimensions)
                : has("agenda:attention-seeking") ? 0.70m
                : has("agenda:conceal") ? 0.60m
                : 0.20m,
            _ => has("agenda:couple-time") || has("agenda:watchful") || has("agenda:confront")
                || has("agenda:encourage") || has("agenda:guard") || has("agenda:intimacy")
                || has("content:facilitate") || has("content:group") || has("content:watch")
                || has("content:boundary") ? 0.80m : 0.20m,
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
