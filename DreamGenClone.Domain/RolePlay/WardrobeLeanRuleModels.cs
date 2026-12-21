namespace DreamGenClone.Domain.RolePlay;

/// <summary>How a lean rule compares the character's current value against the rule's threshold.</summary>
public enum WardrobeLeanComparison
{
    /// <summary>The value is at or below the threshold — the "low state" pole.</summary>
    AtOrBelow = 1,

    /// <summary>The value is at or above the threshold — the "high state" pole.</summary>
    AtOrAbove = 2
}

/// <summary>
/// One configured stat→garment lean rule (B-196 D11): when a character of <see cref="TargetRole"/> currently sits at
/// <see cref="Comparison"/>/<see cref="Threshold"/> on <see cref="StatName"/>, the RP lean prefers the garments whose
/// <see cref="WardrobeGarmentHint"/> mask intersects <see cref="PreferHints"/>.
/// </summary>
/// <remarks>
/// Persisted, role-scoped, UI-editable — never a hardcoded stat→garment mapping. <see cref="StatName"/> is a canonical
/// adaptive stat (<c>AdaptiveStatCatalog.CanonicalStatNames</c>) or a behavioral dimension
/// (<c>BehavioralDimensionCatalog.AllDimensionNames</c>); an unknown name is refused at write AND read time.
/// </remarks>
public sealed class WardrobeLeanRule
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>The role the rule applies to: Wife, Husband, OtherMan, or Any (matches every role).</summary>
    public string TargetRole { get; set; } = "Any";

    public string StatName { get; set; } = string.Empty;

    public WardrobeLeanComparison Comparison { get; set; } = WardrobeLeanComparison.AtOrBelow;

    /// <summary>0–100.</summary>
    public int Threshold { get; set; }

    public WardrobeGarmentHint PreferHints { get; set; } = WardrobeGarmentHint.None;

    public int SortOrder { get; set; }

    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// The character state one evaluation reads: the canonical stats and the drifting encounter dimensions, exactly as the
/// runtime snapshot carries them. A stat the rules reference but this state does not carry makes that rule NOT match —
/// it never fabricates a value.
/// </summary>
/// <param name="Role">
/// The character's narrative role, normalized by the caller. Null/blank means no role is recorded: no role-scoped rule
/// matches, and nothing is guessed.
/// </param>
/// <param name="CanonicalStats">The five canonical adaptive stats by name.</param>
/// <param name="EncounterStats">
/// The character's runtime encounter dimensions by name, or null when none are recorded — the documented absence: a
/// dimension rule does not match, and no neutral value is fabricated.
/// </param>
public sealed record WardrobeLeanCharacterState(
    string? Role,
    IReadOnlyDictionary<string, int> CanonicalStats,
    IReadOnlyDictionary<string, int>? EncounterStats);

/// <summary>
/// The result of one lean evaluation: the preferred hint mask AND the stats that produced it, so the prompt's lean
/// line can quote the character's real values instead of asserting a lean with no stated basis.
/// </summary>
/// <param name="PreferredHints">The union of the matching rules' preferred hints.</param>
/// <param name="MatchedStats">
/// The stats the matching rules evaluated, by name with the character's real value, deduplicated by name in rule
/// order. Empty when no rule matched.
/// </param>
public sealed record WardrobeLeanMatch(
    WardrobeGarmentHint PreferredHints,
    IReadOnlyList<WardrobeLeanStatValue> MatchedStats)
{
    public static readonly WardrobeLeanMatch None = new(WardrobeGarmentHint.None, []);
}

/// <summary>One stat a matching rule evaluated, with the character's real value.</summary>
public sealed record WardrobeLeanStatValue(string StatName, int Value);

/// <summary>
/// The pure evaluator for the stat-driven wardrobe lean (B-196 §4.4). No I/O, no clock, no randomness: rules in,
/// character state in, the lean out.
/// </summary>
public static class WardrobeLeanRuleEvaluator
{
    /// <summary>
    /// Evaluates the rules against one character's state. Rules for other roles are skipped; a rule whose stat the
    /// state does not carry does not match; matching rules UNION their preferred hints. An empty rule set or no match
    /// yields <see cref="WardrobeLeanMatch.None"/> — the lean is off, which is a valid configuration, not a failure.
    /// </summary>
    public static WardrobeLeanMatch EvaluateDetailed(
        IReadOnlyList<WardrobeLeanRule> rules,
        WardrobeLeanCharacterState state)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(state);

        var mask = WardrobeGarmentHint.None;
        var matched = new List<WardrobeLeanStatValue>();
        var matchedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var rule in rules)
        {
            if (!MatchesRole(rule, state.Role))
            {
                continue;
            }

            if (!TryResolveValue(rule, state, out var value))
            {
                continue;
            }

            if (Satisfies(rule, value))
            {
                mask |= rule.PreferHints;
                if (matchedNames.Add(rule.StatName))
                {
                    matched.Add(new WardrobeLeanStatValue(rule.StatName, value));
                }
            }
        }

        return new WardrobeLeanMatch(mask, matched);
    }

    /// <summary>The preferred hint mask only — the shape the Studio pre-fill reads.</summary>
    public static WardrobeGarmentHint Evaluate(
        IReadOnlyList<WardrobeLeanRule> rules,
        WardrobeLeanCharacterState state)
        => EvaluateDetailed(rules, state).PreferredHints;

    /// <summary>True when the rule's role matches the character's, with "Any" matching every role.</summary>
    public static bool MatchesRole(WardrobeLeanRule rule, string role)
    {
        ArgumentNullException.ThrowIfNull(rule);
        if (string.IsNullOrWhiteSpace(role))
        {
            // A character with no recorded role has no role to match: no rule applies, and nothing is guessed —
            // the same honest non-match an absent encounter dimension gets.
            return false;
        }

        var normalizedRuleRole = NormalizeRole(rule.TargetRole);
        return string.Equals(normalizedRuleRole, "Any", StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalizedRuleRole, NormalizeRole(role), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Role normalization shared with the behavioral-dimension catalog: "The Other Man" / "Other Man" / "OtherMan" are
    /// one key. Local to this evaluator so the lean does not depend on a StoryAnalysis type for its own matching.
    /// Callers pass a non-blank role (<see cref="MatchesRole"/> guards that); a blank rule role normalizes to a value
    /// no character matches, which the read-time validation refuses before evaluation.
    /// </summary>
    public static string NormalizeRole(string role)
    {
        var trimmed = role.Trim();
        return trimmed.Equals("Other Man", StringComparison.OrdinalIgnoreCase)
            || trimmed.Equals("The Other Man", StringComparison.OrdinalIgnoreCase)
            ? "OtherMan"
            : trimmed;
    }

    private static bool TryResolveValue(
        WardrobeLeanRule rule,
        WardrobeLeanCharacterState state,
        out int value)
    {
        value = 0;
        if (state.CanonicalStats.TryGetValue(rule.StatName, out var canonical))
        {
            value = canonical;
            return true;
        }

        if (state.EncounterStats is { } encounterStats
            && encounterStats.TryGetValue(rule.StatName, out var encounter))
        {
            value = encounter;
            return true;
        }

        // The character's role does not carry this dimension (a Husband has no Exhibitionism), or no dimensions are
        // recorded at all: the rule does not match. Never fabricate a neutral value — a guessed 50 would silently
        // steer the lean.
        return false;
    }

    private static bool Satisfies(WardrobeLeanRule rule, int value) => rule.Comparison switch
    {
        WardrobeLeanComparison.AtOrBelow => value <= rule.Threshold,
        WardrobeLeanComparison.AtOrAbove => value >= rule.Threshold,
        _ => throw new InvalidOperationException($"'{rule.Comparison}' is not a wardrobe lean comparison.")
    };
}
