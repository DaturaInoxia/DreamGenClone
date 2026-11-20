namespace DreamGenClone.Domain.RolePlay.Drama.Catalog;

/// <summary>What an <c>add</c>/<c>set</c> effect does at a dimension bound (DATA-MODEL 3.2 <c>DimensionDefinition.overflow</c>).</summary>
public enum Overflow
{
    Clamp,
    Reject,
}

/// <summary>B-170 DATA-MODEL 3.2: the numeric contract of one dimension (bounds, commit precision, overflow behavior).</summary>
public sealed record NumericSpec(decimal Min, decimal Max, int Precision, Overflow Overflow);

/// <summary>B-170 DATA-MODEL section 5.1 / B-193 section 3: the S2 dimension registry (path -> type + rights).</summary>
public static class DimensionRegistry
{
    // Agent dimensions (all Number).
    private static readonly HashSet<string> AgentDims = new(StringComparer.Ordinal)
    {
        "need.attention", "need.intimacy", "need.sexual", "need.validation", "need.novelty", "need.security",
        "disposition.warmth", "disposition.impulseControl", "disposition.assertiveness", "disposition.selfRegard",
        "disposition.conscience", "disposition.guiltProneness", "disposition.discretion", "disposition.riskTolerance",
        "disposition.attentiveness", "disposition.perceptiveness", "disposition.jealousy", "disposition.exhibitionism",
        "disposition.voyeurism", "disposition.compersion", "disposition.receptivity", "disposition.boundaryFirmness",
        "disposition.attachment", "disposition.possessiveness", "disposition.sociability", "disposition.manipulativeness",
        "drive.pursuit", "drive.persistence", "sex.libido",
        "appeal",
        "affect.arousal", "affect.guilt", "affect.thrill", "affect.tension", "affect.jealousy", "affect.intoxication", "affect.confidence",
        "circ.financialDependence", "circ.workLoad",
    };

    // Dyad dimensions (all Number).
    private static readonly HashSet<string> DyadDims = new(StringComparer.Ordinal)
    {
        "trust", "closeness", "attraction", "resentment", "power", "commitment", "love", "respect", "rivalry",
        "familiarity", "access", "friction", "stakes",
    };

    /// <summary>
    /// DATA-MODEL 4.2: the four symmetric dyad dimensions. They are stored under the ordinal-sorted pair key, so a
    /// read must resolve them by that key rather than by the requested direction (<c>StateCelView.DyadDimension</c>).
    /// This is the one list; <c>GenesisDimensions.SymmetricDyadDimensions</c> aliases it.
    /// </summary>
    public static readonly IReadOnlyList<string> SymmetricDyadDimensions = new[]
    {
        "familiarity", "access", "friction", "stakes",
    };

    /// <summary>True when <paramref name="dimension"/> is a symmetric dyad dimension (DATA-MODEL 4.2).</summary>
    public static bool IsSymmetricDyadDimension(string dimension)
        => SymmetricDyadDimensions.Contains(dimension, StringComparer.Ordinal);

    /// <summary>Roots whose paths are read-only (world.clock.*, session.*) — V-010.</summary>
    public static bool IsReadOnlyRoot(string root)
        => root is "world" or "session";

    /// <summary>Roots that are only valid inside Storylet interest — V-003.</summary>
    public static bool IsInterestOnlyRoot(string root) => root == "recent";

    /// <summary>Roots that are only valid inside arc recognizers and closing storylets — V-003.</summary>
    public static bool IsRecognizerOnlyRoot(string root) => root == "arc";

    /// <summary>Resolves a root + dimension path to its type, or returns null when the path is unknown (V-001).</summary>
    public static CelType? Resolve(string root, IReadOnlyList<string> members)
    {
        var path = string.Join('.', members);
        return root switch
        {
            "agent" => AgentDims.Contains(path) ? CelType.Number : null,
            "dyad" => DyadDims.Contains(path) ? CelType.Number : null,
            "couple" => path == "intimacy.type" ? CelType.Enum : path is "intimacy.frequency" or "intimacy.variety" or "intimacy.initiativeBalance" or "intimacy.satisfaction" ? CelType.Number : null,
            "reason" => path is "progress" ? CelType.Number : path is "active" ? CelType.Bool : null,
            "belief" => path is "confidence" or "level" ? CelType.Number : path is "value" ? CelType.Bool : null,
            "location" => path == "privacy" ? CelType.Number : null,
            "world" => path is "clock.minute" or "clock.hour" or "clock.day" ? CelType.Number : null,
            "session" => path is "crossingPropensityScale" or "tendencyInfluence" ? CelType.Number : null,
            "cast" => path == "role" ? CelType.Object : null,
            "recent" => path == "tension" ? CelType.Number : path == "tag" ? CelType.Bool : null,
            "arc" => path == "milestone.achieved" ? CelType.Bool : null,
            _ => null,
        };
    }

    /// <summary>
    /// The numeric contract for a path that an <c>set</c>/<c>add</c> effect may write, or null when the path is not a
    /// writable number (V-010 read-only roots, and non-numeric paths, resolve to null). S2 seeds every writable number
    /// to 0-100, precision 2, overflow Clamp.
    /// </summary>
    public static NumericSpec? ResolveNumericSpec(string root, IReadOnlyList<string> members)
    {
        var path = string.Join('.', members);
        var writable = root switch
        {
            "agent" => AgentDims.Contains(path),
            "dyad" => DyadDims.Contains(path),
            "couple" => path is "intimacy.frequency" or "intimacy.variety" or "intimacy.initiativeBalance" or "intimacy.satisfaction",
            "reason" => path == "progress",
            "location" => path == "privacy",
            _ => false,
        };

        return writable ? new NumericSpec(0m, 100m, 2, Overflow.Clamp) : null;
    }
}

/// <summary>The type of a resolved CEL path or literal.</summary>
public enum CelType
{
    Number,
    Bool,
    String,
    Enum,
    List,
    Object,
}
