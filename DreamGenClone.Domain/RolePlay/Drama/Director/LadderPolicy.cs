namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// THE LADDER IS A GUIDE, NOT A SCRIPT (2026-11-29, operator clarification).
/// <para>
/// It orders a scene: a typical encounter moves from nearness to skin to hand and mouth to penetration, and the codes exist
/// so the writer has the whole picture and so an inhibited character's stats keep her out of acts she is not comfortable
/// with (every act carries its own arousal/boundary gate — that gate, not the code order, is the comfort rule).
/// </para>
/// <para>
/// <b>What was wrong.</b> The engine had turned the guide into a straitjacket: exactly the next code, no skips. That is how
/// "she showed him her pussy" was answered by "his mouth on your breast" instead of "you take him in your hand" — the
/// answer's code (3a) was not the next code (2d). The operator's model: the ladder orders, the stats decide.
/// </para>
/// <para>
/// <b>The rule now.</b> Inside a scene an act may be ANY code at or above the deepest one recorded in that scene — a skip
/// forward is legal, a jump back is not (going back reads as a reset, the oscillation session 65f7ef4d measured), and the
/// same code twice in one scene is not (that is the repeat the cooldown also suppresses). A finish still closes the ladder,
/// and a scene a finish closed refuses every act.
/// </para>
/// </summary>
public static class LadderPolicy
{
    /// <summary>
    /// The reason a candidate act is not allowed, or null when it is legal (a code at or above the scene's deepest recorded
    /// code), or not on the ladder at all.
    /// </summary>
    /// <param name="candidateCode">The act's own intimacy-step code (2e), or null when the beat writes no rung.</param>
    /// <param name="recordedCodes">Every intimacy-step code recorded in THIS scene.</param>
    /// <param name="sceneFinished">True when a finish fact has already landed in this scene.</param>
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

        var anchor = default(string);
        var anchorIndex = -1;
        foreach (var code in recordedCodes)
        {
            var index = ActRungs.IndexOf(code);
            if (index > anchorIndex)
            {
                anchorIndex = index;
                anchor = code;
            }
        }

        // OPENING A SCENE: any act may open it. The ladder is the ORDER INSIDE a scene, not a gate on its first beat.
        if (anchor is null)
        {
            return null;
        }

        var candidateIndex = ActRungs.IndexOf(candidateCode);
        if (candidateIndex < 0)
        {
            return null;
        }

        if (candidateIndex == anchorIndex)
        {
            return $"ladder:repeat (anchor {anchor})";
        }

        if (candidateIndex < anchorIndex)
        {
            return $"ladder:backwards (anchor {anchor})";
        }

        // Forward, however far: the act's OWN gate is what decides whether she would, and that gate is its precondition.
        return null;
    }

    /// <summary>
    /// D-158 (2026-12-01, operator ruling (c)): the rule for the beat that OPENS a scene. A finished encounter carries a
    /// floor while the pair stay together: the new scene may start at or above the code the encounter reached, never below
    /// it — a reset to foreplay after sex (session b08d5e8d: finish at step 10, scene 2 opened at undressing 39 minutes
    /// later, scene 3 at a first look 28 minutes after that). <paramref name="anchorCode"/> is that floor; null means there
    /// is none (the pair separated, the day turned, or the last close was not a declared one) and any code may open, exactly
    /// as before.
    /// </summary>
    public static string? DenyOpening(string? candidateCode, string? anchorCode, bool isFinish)
    {
        // A finish has no code and its own precondition (the refractory) decides whether it may play.
        if (isFinish)
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(candidateCode) || string.IsNullOrWhiteSpace(anchorCode))
        {
            return null;
        }

        var candidate = ActRungs.IndexOf(candidateCode);
        var anchor = ActRungs.IndexOf(anchorCode);
        if (candidate < 0 || anchor < 0)
        {
            return null;
        }

        if (candidate == anchor)
        {
            return $"ladder:repeat (anchor {anchorCode})";
        }

        if (candidate < anchor)
        {
            return $"ladder:backwards (anchor {anchorCode})";
        }

        return null;
    }

    /// <summary>
    /// The earlier, strict-next-code signature, kept for the callers that still pass the implemented set. It delegates: the
    /// implemented set is no longer consulted, because a skip forward is legal.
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
