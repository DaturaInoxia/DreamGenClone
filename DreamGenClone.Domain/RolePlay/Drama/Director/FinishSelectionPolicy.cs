using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-465 (2026-12-18, operator: "if a model was asked to finish this scene it likely would have been cum on hand or
/// mouth … the facial is meant for an intense ending"; session 707bef99 step 10): the finish-selection gate and the
/// wife's heat seam.
/// <para>
/// The finish beat is the wife's scene; she is the initiator. The heat is read from HER <see cref="RungContext"/> — her
/// arousal, guilt and tension, the pair's current-scene intimacy-step count, and the recorded scene privacy — and never
/// from the <c>finish.him</c> storylet's <c>other</c> initiator. <see cref="IntensityExecutor.Heat"/> remains the
/// engine's intensity formula; this class only applies it to the finish menu.
/// </para>
/// <para>
/// <b>Knobs.</b> <see cref="IntenseWifeHeatThreshold"/> is the single 0-1 threshold (0.65); the intense moves are the
/// content entries marked <c>Intense: yes</c> in <c>finish-locations</c> (the three facial entries and the Pearl
/// Necklace). The act-progression gate is the content's <c>Acts:</c> lists — facial/pearl follow only oral or
/// penetrative; manual and grinding were removed. To relax or remove the heat gate, edit this class (or the content
/// <c>Intense:</c> flags); it is not embedded in the act selector or the finish move's tier.
/// </para>
/// </summary>
public static class FinishSelectionPolicy
{
    /// <summary>
    /// D-465: the wife-heat threshold for an intense finish (facial / Pearl Necklace). 0.65 is a starting point, chosen to
    /// sit above a first-time handjob/oral state and below an established oral/penetrative one; retune with the
    /// <see cref="IntensityExecutor.Heat"/> inputs (privacy, arousal, current-scene intimacy steps, guilt, tension).
    /// </summary>
    public const decimal IntenseWifeHeatThreshold = 0.65m;

    /// <summary>
    /// D-465: the WIFE's scene heat, 0-1. Actor = wife, partner = the other man, privacy = the recorded scene's authored
    /// privacy. The heat reads her arousal/guilt/tension and the pair's current-scene <c>intimacy-step</c> count; it is
    /// the same <see cref="IntensityExecutor.Heat"/> the beat uses for its rung.
    /// </summary>
    public static decimal WifeHeat(ICelState state, IReadOnlyList<AgentRuntime> agents, decimal scenePrivacy)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(agents);

        AgentRuntime? wife = null;
        AgentRuntime? other = null;
        foreach (var agent in agents)
        {
            if (string.Equals(agent.Role, "wife", StringComparison.Ordinal))
            {
                wife = agent;
            }
            else if (other is null && DramaRoles.IsOtherMan(agent.Role))
            {
                other = agent;
            }
        }

        if (wife is null || other is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-FINISH-001",
                "The finish heat needs the wife/other pair; the cast has no such pair, so the wife's RungContext cannot be "
                + "read. The finish-selection gate has no default.");
        }

        var context = IntensityExecutor.ReadContext(state, wife.AgentId, other.AgentId, scenePrivacy);
        return IntensityExecutor.Heat(context);
    }

    /// <summary>
    /// True when this move may be offered at the wife's current heat. The non-intense moves (hand, mouth, body) are always
    /// unaffected; the intense moves (content <c>Intense: yes</c>) require the threshold.
    /// </summary>
    public static bool Allows(FinishMove move, decimal wifeHeat)
    {
        ArgumentNullException.ThrowIfNull(move);
        return !move.Intense || wifeHeat >= IntenseWifeHeatThreshold;
    }

    /// <summary>
    /// The D-465 finish menu: the act-family/limit/dominance-permitted moves, then the wife-heat gate. No draw and no
    /// tier weighting; the model/agent chooser chooses from this list and the engine validates its key against it.
    /// </summary>
    public static IReadOnlyList<FinishMove> PermittedMoves(FinishMoveRequest request, decimal wifeHeat)
    {
        ArgumentNullException.ThrowIfNull(request);
        return FinishMoveSelector.Permitted(request)
            .Where(move => Allows(move, wifeHeat))
            .ToList();
    }

    /// <summary>
    /// D-465: validate the chooser's key against the heat-gated menu and build the recorded choice. The menu must be the
    /// one <see cref="PermittedMoves"/> produced; a key outside it (including an intense move below the threshold, or a
    /// move the act family / her limits excluded) is a loud <c>DRAMA-FINISH-001</c>, never a fallback to the tier draw.
    /// </summary>
    public static FinishChoice ChoiceFor(
        FinishMoveRequest request,
        IReadOnlyList<FinishMove> allowed,
        string chosenKey)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(allowed);
        ArgumentException.ThrowIfNullOrWhiteSpace(chosenKey);
        var chosen = allowed.FirstOrDefault(move => string.Equals(move.Key, chosenKey, StringComparison.Ordinal))
            ?? throw new DramaConfigurationException(
                "DRAMA-FINISH-001",
                $"The finish chooser returned '{chosenKey}', which is not in the allowed menu: "
                + string.Join(", ", allowed.Select(move => move.Key)) + ".");
        return FinishMoveSelector.ChoiceFor(request, chosen);
    }
}
