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
/// <para>
/// <b>Iteration 10: the refusal NAMES what must not happen, per class and register.</b> The old attempt wording ("the
/// attempt is made and it goes nowhere") was vague enough that the writer staged the act anyway: four measured
/// DRAMA-EXT-001 deaths in iteration 9 (<c>wife.seek-attention</c>, <c>om.pursue</c>, <c>theme.exhibitionism.spark</c>,
/// and one retried run) all had that clause and three repair passes could not save them, and the ladder's refused
/// crossings died the same way until the ladder gave its own branch a text that named the act. The naming now lives HERE,
/// in one table, so every converter's refused branch names its class's act in the register the beat would have used. A
/// refusal names the act; it never repeats the register hints, and the branch carries no mirrored must-not, so the two
/// lists cannot contradict.
/// </para>
/// </summary>
public static class BranchWording
{
    /// <summary>Whether a class is an attempt (Crossing, Disclosure, Commitment) rather than a decided perception/presence.</summary>
    public static bool IsAttemptClass(OutcomeClass outcomeClass)
        => outcomeClass is OutcomeClass.Crossing or OutcomeClass.Disclosure or OutcomeClass.Commitment;

    /// <summary>
    /// The must-include a converter writes for a falls-flat branch of <paramref name="outcomeClass"/> at
    /// <paramref name="level"/> (the beat's content level, i.e. its band's floor).
    /// <paramref name="concealment"/> says whether the beat's landing branch commits a concealment
    /// (<c>hides-knows</c>): a concealment's non-landing branch is the noticing not happening WHILE the concealment
    /// holds, which is a different sentence from an ordinary perception's non-event. The attempt classes name the act
    /// they forbid, in the register of that level.
    /// <para>
    /// <b><paramref name="explainAway"/> (F-003 route 2, operator ruling 2026-11-29).</b> A missed PERCEPTION used to
    /// contract a FLAT NULL ("the moment passes unremarked"). The operator's rendering rule (prose methodology L045) is
    /// the opposite: oblivious is a perception filter, not a null — the reader must see the explain-away, the small story
    /// the man tells himself about why nothing is wrong. The flag is passed only for the husband's perception beats (the
    /// converter is its only caller), so "he" is the person the clause describes; a concealment keeps its own sentence,
    /// because there the concealment holding is the point.
    /// </para>
    /// </summary>
    public static string FallsFlatMustInclude(OutcomeClass outcomeClass, bool concealment, int level, bool explainAway = false)
        => outcomeClass switch
        {
            OutcomeClass.Perception => concealment
                ? "the noticing does not happen and the concealment holds"
                : explainAway
                    ? "the noticing does not happen: the moment passes and he explains it away - the small story he tells "
                        + "himself about why nothing is wrong. Do not write the noticing."
                    : "the noticing does not happen and the moment passes unremarked",
            OutcomeClass.Presence => "the character is not present and the move does not happen",
            OutcomeClass.Disclosure => level <= 2
                ? "The attempt IS made and it does not land: the words are not spoken - she does not say it, it stays "
                    + "unsaid, and the moment passes before the truth is on the table. Do not write the confession."
                : "The attempt IS made and it does not land: the words are not spoken - the admission does not come out, "
                    + "she swallows it, and the scene moves on with it still unsaid. Do not write the confession.",
            OutcomeClass.Commitment => "The attempt IS made and it does not land: the promise is not given - the words do "
                + "not come out, she does not agree, and nothing is promised. Do not write the commitment.",
            _ => CrossingRefusal(level),
        };

    /// <summary>
    /// The same must-include, with the concealment read from the LANDING branch's effects: the branch the beat was
    /// trying to reach is what names whether the beat is a concealment.
    /// </summary>
    public static string FallsFlatMustInclude(
        OutcomeClass outcomeClass,
        IReadOnlyList<string> landsEffects,
        int level,
        bool explainAway = false)
    {
        ArgumentNullException.ThrowIfNull(landsEffects);
        return FallsFlatMustInclude(outcomeClass, HidesKnowledge(landsEffects), level, explainAway);
    }

    /// <summary>
    /// A refused CROSSING names the physical act it forbids, in that content level's register (the same four registers
    /// the ladder's per-rung instruction sets use, so a rung-4 beat's refusal forbids what a rung-4 beat would have been).
    /// </summary>
    public static string CrossingRefusal(int level)
        => level switch
        {
            <= 2 => "The attempt IS made and it does not land: NO lips meet, NO mouth opens, NO hand goes under "
                + "clothing, NO body presses close enough to be a kiss - she stops it, turns her face away, or the "
                + "moment simply does not happen, and the scene ends with the distance between them intact. Do not write "
                + "the kiss or anything past it.",
            3 => "The attempt IS made and it does not land: NO button gives, NO strap slides, NO zip comes down, NO "
                + "bare skin is uncovered and NO hand goes under the cloth - she catches his wrist, or steps back, or the "
                + "moment does not happen, and the scene ends with them still dressed and the distance intact. Do not "
                + "write the touch or anything past it.",
            4 => "The attempt IS made and it does not land: NO hand goes between her legs, NO clothing comes off, NO "
                + "mouth or fingers reach the place the act would happen, and NO act is performed - she stops him before "
                + "it, or it does not happen, and the scene ends with the distance intact. Do not write the act.",
            _ => "The attempt IS made and it does not land: NO mouth, NO hand and NO body takes or is taken; the act "
                + "does not begin, does not continue and does not finish - she stops it, or it does not happen, and the "
                + "scene ends with the distance intact. Do not write the act.",
        };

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
