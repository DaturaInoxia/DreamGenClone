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

    /// <summary>
    /// True when the clause's subject is realized by the fact type: the clause carries one of the family's subject words
    /// and the fact type is one of the family's realizations.
    /// </summary>
    public static bool Matches(IReadOnlyCollection<string> clauseWords, string factTypeId)
    {
        ArgumentNullException.ThrowIfNull(clauseWords);
        ArgumentException.ThrowIfNullOrWhiteSpace(factTypeId);

        foreach (var family in Families.Values)
        {
            if (!family.FactTypes.Contains(factTypeId, StringComparer.Ordinal))
            {
                continue;
            }

            if (family.Subjects.Any(subject => clauseWords.Contains(subject, StringComparer.OrdinalIgnoreCase)))
            {
                return true;
            }
        }

        return false;
    }
}
