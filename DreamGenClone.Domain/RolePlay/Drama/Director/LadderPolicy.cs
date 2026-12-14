namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// THE LADDER IS A GUIDE, NOT A SCRIPT (2026-11-29, operator clarification; Ruling B 2026-12-06; D-226 2026-12-07).
/// <para>
/// It orders a scene: a typical encounter moves from nearness to skin to hand and mouth to penetration, and the codes
/// exist so the writer has the whole picture and so an inhibited character's stats keep her out of acts she is not
/// comfortable with (every act carries its own arousal/boundary gate — that gate, not the code order, is the comfort
/// rule).
/// </para>
/// <para>
/// <b>D-213 (operator, 2026-12-07).</b> the ladder's explicitness movement is SAME BAND (lateral variety within a tier). A
/// SAME-BAND move is lateral, not down, even when the individual code sorts lower:
/// oral.her -> oral.him -> oral.mutual and lap -> behind -> bend over -> prone. D-226 retired the old band-jump gate:
/// any higher band the state admits is legal (a quickie may start at 5). D-361 (2026-12-13) refuses only a LOWER band —
/// the ladder does not go back down. Only the immediate exact act is anti-repeated, and the act's own gate decides
/// whether she would. <b>At the authored top rung there is no next act: the finish is next.</b>
/// </para>
/// <para>
/// <b>D-226 (operator, 2026-12-07).</b> *"It does not have to start at 1, it can start at 5. It can start anywhere."*
/// The act budget and the starting rung are one parameter: a 2-beat budget is an urgent quickie and may start at a high
/// rung; a 6/8 starts low and climbs slowly. D-213's band gate (the "next band only" jump denial and the first-act-band-1
/// OpeningGate check) is retired; the climb is a state trend, not a rung counter.
/// </para>
/// </summary>
public static class LadderPolicy
{
    /// <summary>
    /// The reason a candidate act is not allowed, or null when it is legal. Ruling B: any code is legal except the
    /// code just played (the immediate next beat cannot repeat it); a lower code is legal. A finish still closes the
    /// ladder, and a scene a finish closed refuses every act.
    /// </summary>
    /// <param name="candidateCode">The act's own intimacy-step code (2e), or null when the beat writes no rung.</param>
    /// <param name="recordedCodes">Every intimacy-step/attempt code recorded in THIS scene, in commit order.</param>
    /// <param name="sceneFinished">True when a TERMINAL finish fact has already landed in this scene.</param>
    /// <param name="isFinish">True for a finish-family beat.</param>
    public static string? Deny(
        string? candidateCode,
        IEnumerable<string> recordedCodes,
        bool sceneFinished,
        bool isFinish)
    {
        ArgumentNullException.ThrowIfNull(recordedCodes);

        if (sceneFinished)
        {
            return "ladder:closed-by-finish";
        }

        if (isFinish)
        {
            // A finish is the top of the ladder; its own preconditions decide whether it may play.
            return null;
        }

        if (string.IsNullOrWhiteSpace(candidateCode))
        {
            return null;
        }

        // RULING B (2026-12-06): the next beat cannot repeat the act just played; a lower rung is legal.
        var last = default(string);
        foreach (var code in recordedCodes)
        {
            if (!string.IsNullOrWhiteSpace(code))
            {
                last = code;
            }
        }

        // THE TOP RUNG HANDS TO THE FINISH (operator, session 4f7e9d76): 8g has no next act. Once it has landed, no
        // further act is legal — the finish is the only continuation. This is a structural ladder rule, not a salience
        // choice; SceneBudget promotes that finish through the same FinishPending path as the spent budget.
        foreach (var code in recordedCodes)
        {
            if (ActRungs.IsTop(code))
            {
                return "ladder:at-top";
            }
        }

        // D-213 + D-226 + D-361: SAME BAND is lateral (the whole tier is available), and any HIGHER band the state
        // admits is legal (D-226 removed the old band-jump gate); only a LOWER band is refused (D-361). The deepest band
        // reached is the floor, so a lateral move can never be used to walk back down.
        var deepestBand = 0;
        foreach (var code in recordedCodes)
        {
            if (ActRungs.BandOf(code) is int band && band > deepestBand)
            {
                deepestBand = band;
            }
        }

        if (candidateCode is not null
            && ActRungs.BandOf(candidateCode) is int candidateBand
            && deepestBand > 0
            && candidateBand < deepestBand)
        {
            return "ladder:down";
        }

        if (last is not null && string.Equals(candidateCode, last, StringComparison.Ordinal))
        {
            return $"ladder:repeat (last {last})";
        }

        // D-226 (2026-12-07, operator): the OPENING has no band gate - "it does not have to start at 1, it can start at 5.
        // It can start anywhere." The first act of a scene uses the state directly (OpeningGate, not this method). The
        // anti-repeat above is the only ordering rule that applies when there is no prior band in this scene.
        return null;
    }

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
