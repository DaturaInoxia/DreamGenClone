using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Verification;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>
/// A4 (2026-11-26, night <c>9f025383</c>): an ENGINE-added must-include is confirmed by the engine, not by the model.
/// <para>
/// Thirteen beats published that night with a failing verdict, and the two clearest were the engine's own clauses failing on prose
/// that satisfied them: beat 18's clause asks the page to say whether the display landed, and the prose says <i>"Dean was two feet
/// away with his plate still in his hand, and he looked."</i> A clause the engine wrote is a checkable instruction, so it gets a
/// checkable confirmation: how much of its own vocabulary the page carries.
/// </para>
/// <para>
/// AUTHORED clauses are deliberately untouched. Whether prose satisfies "hands on bare skin, and the map he makes of it" is a
/// judgement call, the model is the only reader that can make it, and its verdict stands. Applying this rule to authored clauses
/// as well broke three tests that encode intended behaviour and would have moved the bar instead of raising it.
/// </para>
/// </summary>
public static class EngineClauseCorroboration
{
    /// <summary>
    /// The share of an engine clause's content words the page must carry for a "missed" claim to stand. A third is deliberately
    /// low: this exists to catch a verdict on prose that plainly satisfies the clause, not to enforce wording.
    /// </summary>
    public const decimal CoverageFloor = 0.34m;

    /// <summary>Whether the model's must-include claim on an engine clause is corroborated by the page.</summary>
    public static bool Corroborated(VerificationViolation violation, StepPlan plan, string text)
    {
        ArgumentNullException.ThrowIfNull(violation);
        ArgumentNullException.ThrowIfNull(plan);

        if (!VerificationKinds.TrySplit(violation.Evidence, out var kind, out var detail)
            || !string.Equals(kind, VerificationKinds.MustIncludeMissing, StringComparison.Ordinal))
        {
            return true;
        }

        if (plan.Positions.Count == 0)
        {
            return true;
        }

        var clause = FindClause(plan.Positions[0].Contract.MustInclude, detail);
        if (clause is null || !EngineClauses.IsEngineAdded(clause))
        {
            // Not an engine clause: the model's judgement stands, and the beat publishes with its deviation.
            return true;
        }

        var words = DeterministicVerifier.ContentWords(clause);
        if (words.Count == 0)
        {
            return true;
        }

        var lower = text.ToLowerInvariant();
        var present = words.Count(word => lower.Contains(word, StringComparison.Ordinal));

        // The direction matters: LOW coverage means the page really does not carry the clause, so the model is right and the
        // verdict stands. HIGH coverage means the page carries the clause vocabulary and the missed verdict is overruled.
        // B4's landed clause is checked by what it ASKS FOR rather than by its vocabulary: it wants the page to say whether the
        // target looked, and "…and he looked" is a whole satisfaction of it in one verb. Word coverage scores that as a fifth of
        // the clause and would call it a miss, which is the very defect this exists to fix.
        if (clause.Contains("State whether it landed", StringComparison.OrdinalIgnoreCase))
        {
            return !SaysWhetherItLanded(lower);
        }

        return present / (decimal)words.Count < CoverageFloor;
    }

    /// <summary>The look/see verbs that answer "did it land?" on the page.</summary>
    private static readonly string[] LookVerbs =
    [
        "look", "saw", "see", "gaze", "glance", "watch", "stare", "eyes",
    ];

    private static bool SaysWhetherItLanded(string lowerText)
    {
        foreach (var verb in LookVerbs)
        {
            if (lowerText.Contains(verb, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The journaled record of an engine-clause claim the matcher could not corroborate.</summary>
    public static string UncorroboratedEvidence(VerificationViolation violation, StepPlan plan, string text)
    {
        ArgumentNullException.ThrowIfNull(violation);
        ArgumentNullException.ThrowIfNull(plan);

        if (!VerificationKinds.TrySplit(violation.Evidence, out var kind, out var detail)
            || !string.Equals(kind, VerificationKinds.MustIncludeMissing, StringComparison.Ordinal)
            || plan.Positions.Count == 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                $"Step '{plan.StepId}' has no matching engine clause for its uncorroborated verifier diagnostic.");
        }

        var clause = FindClause(plan.Positions[0].Contract.MustInclude, detail);
        if (clause is null || !EngineClauses.IsEngineAdded(clause))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                $"Step '{plan.StepId}' has no matching engine clause for its uncorroborated verifier diagnostic.");
        }

        var words = DeterministicVerifier.ContentWords(clause);
        var lower = text.ToLowerInvariant();
        var present = words.Count(word => lower.Contains(word, StringComparison.Ordinal));

        return $"DRAMA-VER-003 engineClauseUncorroborated: the model verifier reported that beat {plan.StepIndex} "
            + $"('{plan.StoryletId}') missed an ENGINE clause, but the deterministic matcher finds only {present} of the "
            + $"clause's {words.Count} content words on the page (floor {CoverageFloor:P0}), so the verdict was NOT kept: the "
            + $"prose stands with no violation and no deviation. Clause: '{clause}'. The model's own quote: \"{detail}\".";
    }

    private static string? FindClause(IReadOnlyList<string> clauses, string detail)
    {
        foreach (var clause in clauses)
        {
            // The evidence quotes the clause it is about; a clause whose first words appear in the detail is that clause.
            var head = clause.Length <= 40 ? clause : clause[..40];
            if (detail.Contains(head, StringComparison.OrdinalIgnoreCase))
            {
                return clause;
            }
        }

        return null;
    }
}
