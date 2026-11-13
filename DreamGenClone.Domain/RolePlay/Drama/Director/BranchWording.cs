using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// What a resolved branch's wording may say, per outcome class. ONE table so the contract builder (the playable clause)
/// and the content converters (the branch's must-include) cannot drift into contradicting each other.
/// <para>
/// Only an ATTEMPT class (Crossing, Disclosure, Commitment) is an attempt: the character tries to do something and the
/// dice decide whether it lands, so a non-landing branch must say the attempt IS made and fails (live DRAMA-VER-001:
/// "the attempt lands on nobody" was satisfied by writing no attempt at all).
/// </para>
/// <para>
/// Perception and Presence are not attempts, and the attempt framing told the writer the opposite of what the dice
/// decided. A Perception branch decides whether the perceiver notices: a non-landing branch means the perceiver does NOT
/// notice and the concealment holds (live DRAMA-VER-001, step <c>12b950c7-71e9-4ccd-ae77-dc666afee88d:step:2:1</c>:
/// the wife concealed and nothing showed, which is the correct scene the old contract rejected). A Presence branch
/// decides whether the character is present or moved: a non-landing branch means the character is absent and the move
/// simply does not happen - no failed attempt of theirs to show. "Attempt" wording therefore appears in neither class's
/// contract.
/// </para>
/// </summary>
public static class BranchWording
{
    /// <summary>Whether a class is an attempt (Crossing, Disclosure, Commitment) rather than a decided perception/presence.</summary>
    public static bool IsAttemptClass(OutcomeClass outcomeClass)
        => outcomeClass is OutcomeClass.Crossing or OutcomeClass.Disclosure or OutcomeClass.Commitment;

    /// <summary>
    /// The must-include a converter writes for a falls-flat branch of <paramref name="outcomeClass"/>.
    /// <paramref name="concealment"/> says whether the beat's landing branch commits a concealment
    /// (<c>hides-knows</c>): a concealment's non-landing branch is the noticing not happening WHILE the concealment
    /// holds, which is a different sentence from an ordinary perception's non-event. The attempt classes keep the
    /// wording that stops "nothing happens" from satisfying the branch.
    /// </summary>
    public static string FallsFlatMustInclude(OutcomeClass outcomeClass, bool concealment)
        => outcomeClass switch
        {
            OutcomeClass.Perception => concealment
                ? "the noticing does not happen and the concealment holds"
                : "the noticing does not happen and the moment passes unremarked",
            OutcomeClass.Presence => "the character is not present and the move does not happen",
            _ => "the attempt is made and it goes nowhere",
        };

    /// <summary>
    /// The same must-include, with the concealment read from the LANDING branch's effects: the branch the beat was
    /// trying to reach is what names whether the beat is a concealment.
    /// </summary>
    public static string FallsFlatMustInclude(OutcomeClass outcomeClass, IReadOnlyList<string> landsEffects)
    {
        ArgumentNullException.ThrowIfNull(landsEffects);
        return FallsFlatMustInclude(outcomeClass, HidesKnowledge(landsEffects));
    }

    /// <summary>Whether a branch's effects commit a <c>hides-knows</c> fact (the character knows and hides it).</summary>
    public static bool HidesKnowledge(IReadOnlyList<string> effects)
    {
        ArgumentNullException.ThrowIfNull(effects);
        foreach (var effect in effects)
        {
            if (effect is not null && effect.Contains("fact('hides-knows'", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }
}
