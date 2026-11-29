namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-122 change 5 (2026-11-28): THE LADDER IS MONOTONIC INSIDE A SCENE, AND A FINISH CLOSES IT. The recorded rung is the anchor; the
/// next act must be exactly the next CODE (2a -> 2b), never the same one, never a lower one, never a skip. Once a finish has landed
/// in the scene, no act or finish may play again until a new scene-open. When the act at the next rung is not eligible there is no
/// fallback to a lower rung - the scene plays a non-act beat - which is what produced the oscillation 2a -> 1g -> 2e -> 2b in session
/// 65f7ef4d.
/// </summary>
public static class LadderPolicy
{
    /// <summary>
    /// The reason a candidate act is not allowed, or null when it is the next rung (or not on the ladder at all).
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

        // OPENING A SCENE: with nothing recorded, the whole 1x WARM-UP FAMILY may open - the acts are one register there (look,
        // hand-brush, hold, kiss, neck, touch through cloth, grinding through cloth), and demanding 1a specifically would make the
        // gaze the only legal first beat of every scene. From the first recorded rung onward the step is exactly one code.
        if (anchor is null)
        {
            return ActRungs.IndexOf(candidateCode) is >= 0 and <= 6
                ? null
                : "ladder:not-next (anchor none, expected a 1x warm-up act)";
        }

        var expected = ActRungs.NextAfter(anchor);
        return string.Equals(candidateCode, expected, StringComparison.Ordinal)
            ? null
            : $"ladder:not-next (anchor {anchor}, expected {expected ?? "the top"})";
    }
}
