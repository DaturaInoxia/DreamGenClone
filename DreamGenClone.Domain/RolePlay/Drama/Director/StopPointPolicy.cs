using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-123 A3 (2026-11-28, operator ruling): THE ACT PERMITS, THE PLAN CHOOSES. An act that declares <c>finish-in-act</c> is saying it
/// CAN finish; it does not make every one of its beats a climax. The plan turns the permission into a decision, and only for a beat
/// that can actually be the one:
/// <list type="bullet">
/// <item>the act must permit it (a stop-at-act act never finishes here);</item>
/// <item>this scene must not already have a finish - D-121's one-finish rule, read at PLAN time so the decision is journaled rather
/// than inferred after the prose;</item>
/// <item>and she must be at the top of the encounter. Below that the same act plays as stop-at-act.</item>
/// </list>
/// </summary>
public static class StopPointPolicy
{
    /// <summary>The arousal at or above which a permitting act's beat is the one that runs to the finish.</summary>
    public const decimal FinishArousal = 85m;

    public static string Decide(string? actStopPoint, bool sceneAlreadyFinished, decimal? wifeArousal)
    {
        if (!string.Equals(actStopPoint, StoryletStopPoints.FinishInAct, StringComparison.Ordinal))
        {
            return StoryletStopPoints.StopAtAct;
        }

        if (sceneAlreadyFinished)
        {
            return StoryletStopPoints.StopAtAct;
        }

        return wifeArousal is >= FinishArousal
            ? StoryletStopPoints.FinishInAct
            : StoryletStopPoints.StopAtAct;
    }
}
