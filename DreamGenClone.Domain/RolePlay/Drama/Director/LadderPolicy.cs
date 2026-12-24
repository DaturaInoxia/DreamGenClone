namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-462 (2026-12-18, operator: "the engine is still stuck on this act ladder concept, i want to just remove the whole
/// thing now"): the act ladder is removed as the selection/advancement model. This class survives only as the scene's
/// terminal-finish boundary: a terminal finish closes the scene; every act the act's own state/place/consent gates admit
/// is legal (repeat, lower band, same-rung register, lateral, after the old top). The rung codes remain act
/// identity/history for finish/staging/visibility until their removal in the next cut.
/// </summary>
public static class LadderPolicy
{
    /// <summary>
    /// D-462 (2026-12-18, operator: "the engine is still stuck on this act ladder concept, i want to just remove the
    /// whole thing now"): THE LADDER NO LONGER ORDERS OR ANTI-REPEATS ACTS. The only structural rule that survives is the
    /// scene's terminal-finish boundary: a scene a terminal finish closed refuses another act. Every act the act's own
    /// state/place/consent gates admit is legal, including a repeat, a lower band, a lateral move, a same-rung register,
    /// or a move after 8g. The finish is chosen by the encounter/finish state, not by a rung ceiling. The act codes
    /// remain act identity/history for finish/staging/visibility in this cut; they do not order the choice.
    /// </summary>
    /// <param name="candidateCode">The act's own intimacy-step code, or null when the beat writes no rung (kept for the API).</param>
    /// <param name="recordedCodes">Every intimacy-step/attempt code in this scene, in commit order (kept for the API; no
    /// ordering rule reads it now).</param>
    /// <param name="sceneFinished">True when a TERMINAL finish fact has already landed in this scene.</param>
    /// <param name="isFinish">True for a finish-family beat (kept for the API; finish legality is the finish gate's).</param>
    public static string? Deny(
        string? candidateCode,
        IEnumerable<string> recordedCodes,
        bool sceneFinished,
        bool isFinish)
    {
        ArgumentNullException.ThrowIfNull(recordedCodes);

        _ = candidateCode;
        _ = isFinish;
        return Deny(sceneFinished);
    }

    public static string? Deny(bool sceneFinished)
        => sceneFinished ? "ladder:closed-by-finish" : null;

    /// <summary>
    /// The earlier, strict-next-code signature, kept for the callers that still pass the implemented set. It delegates: the
    /// implemented set is no longer consulted, because any act the state admits is legal.
    /// </summary>
    public static string? Deny(
        string? candidateCode,
        IEnumerable<string> recordedCodes,
        bool sceneFinished,
        bool isFinish,
        IReadOnlyCollection<string> implementedCodes)
    {
        ArgumentNullException.ThrowIfNull(implementedCodes);
        return Deny(candidateCode, recordedCodes, sceneFinished, isFinish);
    }
}
