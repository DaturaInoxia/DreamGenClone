namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>
/// B-170 ARCHITECTURE-V2 section 14: the vocabulary of the withheld set a step carries to the committer
/// (<see cref="CommitInput.WithheldOutcomeCheckIds"/>). One set, two kinds of key:
/// <list type="bullet">
/// <item>A <b>planned check id</b> names a branch whose effects are withheld because the extraction did not confirm it
/// (A8-01; the journal writes the key with no prefix).</item>
/// <item>A <b>fact-type key</b> (<see cref="FactPrefix"/>) names a prose-originated load-bearing claim whose own effects
/// are withheld because its type is <c>Interpretive</c> and the plan did not decide it (section 14, amended
/// 2026-11-10). One key per fact type is exact: every plan-less prose claim of one type carries the same withholding
/// decision, because observability is a property of the type, and a plan-confirmed claim of the same type never reaches
/// the committed-prose list (the plan's own branch commits it).</item>
/// </list>
/// Shared by the reconciler's journaling, the orchestrator that builds the set, and the committer that applies it, so
/// there is exactly one place the two kinds of key are spelled.
/// </summary>
public static class WithheldOutcomeKeys
{
    /// <summary>The prefix of a withheld prose claim's key.</summary>
    public const string FactPrefix = "fact:";

    /// <summary>The withheld-set key of the plan-less prose claims of <paramref name="factTypeId"/>.</summary>
    public static string Fact(string factTypeId) => FactPrefix + factTypeId;

    /// <summary>True when <paramref name="key"/> names a withheld prose claim rather than a planned check.</summary>
    public static bool IsFact(string key) => key.StartsWith(FactPrefix, StringComparison.Ordinal);
}
