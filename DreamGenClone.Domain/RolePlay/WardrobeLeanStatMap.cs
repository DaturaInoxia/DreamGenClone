namespace DreamGenClone.Domain.RolePlay;

/// <summary>
/// D-166 (operator ruling 2026-12-03): the ONE place the wardrobe lean's stat vocabulary meets the Drama state's
/// dimension vocabulary.
/// <para>
/// A <see cref="WardrobeLeanRule"/> names a stat the way the RP profile does (<c>SelfRespect</c>,
/// <c>Exhibitionism</c>), while a Drama genesis seed carries <c>disposition.selfRegard</c> and
/// <c>disposition.exhibitionism</c>. Before this map existed the evaluator looked the rule's name up VERBATIM, so every
/// seeded rule missed and the lean was silently always <see cref="WardrobeLeanMatch.None"/> (observed on session
/// <c>ada39f9f</c>: exhibitionism 94.52 matched nothing and the outfit fell back to wardrobe link order).
/// </para>
/// <para>
/// Only exact same-concept pairs are mapped. A rule whose stat has no Drama dimension (the seeded <c>Desire</c> rules:
/// the state carries <c>affect.arousal</c>/<c>need.sexual</c>, not a single "Desire") still does not match — that is the
/// documented absence, and inventing an equivalence here would steer clothing on a guessed number.
/// </para>
/// </summary>
public static class WardrobeLeanStatMap
{
    /// <summary>Drama dimension name → the stat name a lean rule may use. Both spellings resolve.</summary>
    public static readonly IReadOnlyDictionary<string, string> DimensionToStatName =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            // The canonical SelfRespect stat, carried by the Drama state as self-regard.
            ["disposition.selfRegard"] = "SelfRespect",
            // BehaviouralDimensionCatalog.AllDimensionNames member, carried under disposition.
            ["disposition.exhibitionism"] = "Exhibitionism",
        };

    /// <summary>
    /// The lean evaluator's stat map for one seed agent: every dimension under its own name, plus the canonical alias
    /// for the pairs above, rounded the same way the rest of genesis rounds dimensions.
    /// </summary>
    public static SortedDictionary<string, int> FromDimensions(IReadOnlyDictionary<string, decimal> dimensions)
    {
        ArgumentNullException.ThrowIfNull(dimensions);

        var values = new SortedDictionary<string, int>(StringComparer.Ordinal);
        foreach (var pair in dimensions)
        {
            values[pair.Key] = (int)decimal.Round(pair.Value, MidpointRounding.AwayFromZero);
        }

        foreach (var pair in DimensionToStatName)
        {
            if (values.TryGetValue(pair.Key, out var value))
            {
                values[pair.Value] = value;
            }
        }

        return values;
    }
}
