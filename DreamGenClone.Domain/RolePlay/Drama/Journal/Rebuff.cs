using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>
/// D-299 (2026-12-10): AN EXPLICIT APPROACH THAT FAILS ENDS THE APPROACH. The operator: *"a failed pursuit or proposition
/// ... should end the scene not just continue on to the next minute"* (the same request that produced the deferred
/// appointment, D-298). A refusal with no later appointment has no <c>secret-meeting</c> to hold a phase, so this fold
/// leaves a pair marker the selector reads: an <c>advance-refused</c> whose <c>beat</c> is
/// <see cref="ApproachBeat"/>, written only when the beat is one of the two EXPLICIT approaches and its check took the
/// non-landing branch. The deniable <c>om.flirt</c>/<c>om.leading-question</c> keep their ordinary refusal and do not end
/// the approach - that would chop the night into one-beat scenes.
/// </summary>
public static class Rebuff
{
    /// <summary>The <c>advance-refused</c> beat tag that marks an ended explicit approach.</summary>
    public const string ApproachBeat = "agenda:pursue:approach";

    /// <summary>The two explicit-approach storylets: the approach (<c>om.pursue</c>) and the ask (<c>om.proposition</c>).</summary>
    public static readonly IReadOnlyList<string> ApproachStorylets = ["om.pursue", "om.proposition"];

    /// <summary>How many beats the rebuffed phase holds after the refusal.</summary>
    public const int HoldBeats = 2;

    /// <summary>
    /// The pair marker a refused explicit approach commits, or none. The fact is an <c>advance-refused</c> with the
    /// distinct approach tag, so discovery/belief/arc logic that already reads a refusal keeps working unchanged. It is an
    /// <see cref="ExtractedFact"/> because the commit already builds those and assigns the fact id/clock at that seam.
    /// </summary>
    public static IReadOnlyList<ExtractedFact> Fold(StepPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);

        if (!ApproachStorylets.Contains(plan.StoryletId, StringComparer.Ordinal))
        {
            return [];
        }

        // Only a check that took the NON-LANDING branch is a refusal. The explicit approaches' landing id is `lands`.
        var refused = false;
        foreach (var check in plan.Checks)
        {
            if (string.Equals(check.OutcomeId, "falls-flat", StringComparison.Ordinal))
            {
                refused = true;
                break;
            }
        }

        if (!refused
            || !plan.RoleBindings.TryGetValue("other", out var other)
            || !plan.RoleBindings.TryGetValue("wife", out var wife)
            || string.IsNullOrWhiteSpace(other)
            || string.IsNullOrWhiteSpace(wife))
        {
            return [];
        }

        var args = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["a"] = other,
            ["b"] = wife,
            ["beat"] = ApproachBeat,
        };
        return
        [
            new ExtractedFact(
                other,
                "advance-refused",
                FactProvenance.Engine,
                "Private",
                null,
                args,
                1.0m,
                "an explicit approach failed"),
        ];
    }
}
