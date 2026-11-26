namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;

/// <summary>
/// S4 (SCENE-FRAMING DESIGN D.2/D.3): what a perception is WORTH. Before this type the confidence of a belief formed
/// from a fact was one of two constants — <c>0.9</c> for an Observable type and <c>0.6</c> for an Interpretive one — so
/// "he glimpsed something", "he heard something through the wall", "she gave an excuse that did not add up" and "the
/// blanket was not where it should have been" all produced the same number, and the pack's ladder was a ladder of WORDS
/// with a single confidence under it (AWARENESS-PROFILES-FIT section B).
/// <para>
/// The rule is one line: <b>a fact that records HOW it was perceived is scored from that</b>. Every evidence key is an
/// <see cref="FactArgType.Text"/> argument named <c>how</c> on the source fact, so a content beat and the extraction both
/// have one vocabulary to write against, and no new state or second evaluator is introduced.
/// </para>
/// <para>
/// <b>Every suspicion key scores BELOW a witnessed event</b> (<see cref="Observed"/>), and that ordering is the whole
/// difference between path (vi) and path (vii): a suspicion is not a discovery, so a husband who suspects keeps the story
/// going, and only a discovery closes the scene. The strongest evidence key (<c>found-evidence</c>) is still below
/// <see cref="Observed"/>, because a photograph is evidence ABOUT an event, not the event seen.
/// </para>
/// </summary>
public static class EvidenceScale
{
    /// <summary>The confidence of a belief formed from a fact whose type is Observable (a witnessed event).</summary>
    public const decimal Observed = 0.9m;

    /// <summary>The confidence of a belief formed from a fact whose type is Interpretive and that records no evidence.</summary>
    public const decimal Interpreted = 0.6m;

    /// <summary>
    /// The evidence vocabulary: the <c>how</c> argument's values, in descending order of what they prove. <c>saw</c> is
    /// a partial sighting (the glimpsed shape, the reflection in the mirror), <c>found-evidence</c> a photograph or a
    /// receipt, <c>cover-failure</c> a cover that was not where it should have been, <c>heard</c> a sound that is
    /// consistent with but does not prove the affair, <c>told</c> hearsay, and <c>excuse</c> a story that does not add up.
    /// </summary>
    public static readonly IReadOnlyList<string> Kinds =
    [
        "saw", "found-evidence", "cover-failure", "heard", "told", "excuse",
    ];

    /// <summary>The confidence each evidence key supports. Every value is strictly below <see cref="Observed"/>.</summary>
    public static readonly IReadOnlyDictionary<string, decimal> Confidence =
        new SortedDictionary<string, decimal>(StringComparer.Ordinal)
        {
            ["saw"] = 0.75m,
            ["found-evidence"] = 0.80m,
            ["cover-failure"] = 0.65m,
            ["heard"] = 0.55m,
            ["told"] = 0.50m,
            ["excuse"] = 0.35m,
        };

    /// <summary>
    /// The reading level each evidence key supports (DATA-MODEL: a belief's level, the knowledge ladder's rung). A
    /// glimpse or a piece of evidence is level 2 (close to knowing); a sound, hearsay or a bad story is level 1.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, int> Level =
        new SortedDictionary<string, int>(StringComparer.Ordinal)
        {
            ["saw"] = 2,
            ["found-evidence"] = 2,
            ["cover-failure"] = 1,
            ["heard"] = 1,
            ["told"] = 1,
            ["excuse"] = 1,
        };

    /// <summary>The evidence key a fact records in its optional <c>how</c> argument, or null when it records none.</summary>
    public static string? Of(Fact fact)
    {
        ArgumentNullException.ThrowIfNull(fact);
        if (fact.Args.TryGetValue(HowArgument, out var raw) && raw is string how
            && Kinds.Contains(how, StringComparer.Ordinal))
        {
            return how;
        }

        return null;
    }

    /// <summary>
    /// The confidence and level a belief formed from <paramref name="fact"/> carries. The fact's own evidence key wins
    /// when it records one; otherwise the fact type's observability decides exactly as it did before S4, so every
    /// existing type keeps the number it always produced.
    /// </summary>
    public static (decimal Confidence, int Level, string Source) Score(Fact fact, FactObservability? observability)
    {
        ArgumentNullException.ThrowIfNull(fact);
        var evidence = Of(fact);
        if (evidence is not null)
        {
            return (Confidence[evidence], Level[evidence], evidence);
        }

        return observability == FactObservability.Interpretive
            ? (Interpreted, 1, "interpretation")
            : (Observed, 2, "observation");
    }

    /// <summary>The argument name every evidence-carrying fact type declares.</summary>
    public const string HowArgument = "how";

    /// <summary>The evidence a near miss most often records: he heard them and saw nothing.</summary>
    public const string Heard = "heard";

    /// <summary>The evidence a discovery by sight records: the one near miss that closes a scene (S4's (vi)/(vii) rule).</summary>
    public const string Saw = "saw";
}
