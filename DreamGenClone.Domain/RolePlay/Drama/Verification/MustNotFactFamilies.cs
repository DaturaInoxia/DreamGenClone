namespace DreamGenClone.Domain.RolePlay.Drama.Verification;

/// <summary>
/// D-315 (2026-12-11, session `6b17084d` step 14): a must-not clause names what the beat must not SHOW, and some clauses
/// name a fact family rather than a phrase. The watcher contracts say "a discovery of the affair"; the extraction wrote
/// `discovered {a: Ken, b: Becky, what: him inside her}` with the evidence "stopped cold at the open side of the pergola".
/// Every content word of the clause is absent from that evidence, so the lexical matcher missed it and the discovery was
/// committed as a prose addition over the clause it violates.
/// <para>
/// The family match is deliberately narrow: only a clause that carries the family's subject words and a fact whose type
/// is the family's realization. The lexical match remains for every other clause.
/// </para>
/// <para>
/// D-611 (2026-12-30, session `eab04ca0` step 7): the touch family is body-region aware. A cover clause that forbids an
/// upper-body touch ("do not touch or cup the breast or expose an upper-body contact") does not bind a fact whose evidence
/// is a clearly lower-body touch ("settled flat on the front of Dean's trousers") — the clause allows the lower body, so
/// the touch is permitted, not prohibited. The match is suppressed only when the clause forbids the upper body AND the
/// fact is clearly lower body and not upper body; a general touch clause (no body region named) and a fact whose region
/// is unknown still match, so genuinely prohibited touch is preserved.
/// </para>
/// </summary>
public static class MustNotFactFamilies
{
    private sealed record Family(string[] Subjects, string[] FactTypes);

    private static readonly IReadOnlyDictionary<string, Family> Families =
        new Dictionary<string, Family>(StringComparer.Ordinal)
        {
            ["discovery"] = new(
                ["discovery", "discover", "discovered", "learns", "learning"],
                ["discovered", "found-out"]),
            ["confession"] = new(
                ["confession", "confess", "confessed"],
                ["confessed"]),
            ["touch"] = new(
                ["touch", "touching", "touched"],
                ["forbidden-touch"]),
        };

    private static readonly string[] UpperBodyTerms =
        ["breast", "breasts", "chest", "torso", "bust", "nipple", "nipples"];

    private static readonly string[] LowerBodyTerms =
        ["arse", "ass", "crotch", "thigh", "thighs", "leg", "legs", "lap", "waist", "back",
         "trousers", "front", "knee", "knees", "hip", "hips", "bottom", "rear", "buttock", "buttocks"];

    /// <summary>
    /// True when the clause's subject is realized by the fact type: the clause carries one of the family's subject words
    /// and the fact type is one of the family's realizations. For the touch family the match is body-region aware (D-611):
    /// a clause forbidding an upper-body touch does not bind a clearly lower-body fact.
    /// </summary>
    public static bool Matches(IReadOnlyCollection<string> clauseWords, string factTypeId, string clauseText, string factEvidence)
    {
        ArgumentNullException.ThrowIfNull(clauseWords);
        ArgumentException.ThrowIfNullOrWhiteSpace(factTypeId);

        foreach (var family in Families.Values)
        {
            if (!family.FactTypes.Contains(factTypeId, StringComparer.Ordinal))
            {
                continue;
            }

            if (!family.Subjects.Any(subject => clauseWords.Contains(subject, StringComparer.OrdinalIgnoreCase)))
            {
                continue;
            }

            if (string.Equals(factTypeId, "forbidden-touch", StringComparison.Ordinal)
                && IsLowerBodyFactAgainstUpperBodyClause(clauseText, factEvidence))
            {
                return false;
            }

            return true;
        }

        return false;
    }

    /// <summary>
    /// D-611: true when the clause forbids an upper-body touch and the fact's evidence is a clearly lower-body touch that
    /// is not also an upper-body touch. A clause that names no body region, or a fact whose region is unknown or includes
    /// the upper body, is left to match.
    /// </summary>
    private static bool IsLowerBodyFactAgainstUpperBodyClause(string? clauseText, string? factEvidence)
    {
        if (string.IsNullOrWhiteSpace(clauseText) || string.IsNullOrWhiteSpace(factEvidence))
        {
            return false;
        }

        bool clauseForbidsUpper = ContainsAny(clauseText, UpperBodyTerms);
        if (!clauseForbidsUpper)
        {
            return false;
        }

        bool factIsUpper = ContainsAny(factEvidence, UpperBodyTerms);
        if (factIsUpper)
        {
            return false;
        }

        return ContainsAny(factEvidence, LowerBodyTerms);
    }

    private static bool ContainsAny(string text, string[] terms)
        => terms.Any(term => text.Contains(term, StringComparison.OrdinalIgnoreCase));
}