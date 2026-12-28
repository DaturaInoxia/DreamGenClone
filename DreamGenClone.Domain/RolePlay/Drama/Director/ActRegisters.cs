using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-122 (2026-11-28, operator refinement): THE REGISTER COMES FROM THE FAMILY, NOT THE BAND. Clamping a <c>2e</c> act's ceiling to
/// rung 2 fixed the overrun but made the prose tame, because rung 2's own text is "playful flirting, suggestive subtext" and a naked
/// grinding act cannot be written from it. Splitting the two inputs is the fix: the CEILING is the code's number (the act may not
/// climb past itself) and the REGISTER is the code's family (what the prose is allowed to say). One input each, so the ceiling
/// cannot make the beat tame and the register cannot make it overrun.
/// <para>
/// The five rows are the operator's table, verbatim.
/// </para>
/// </summary>
public static class ActRegisters
{
    /// <summary>The register text for an intimacy-step code (<c>2e</c> -> the 2x row), or null when the code is not one.</summary>
    public static string? RegisterOf(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return null;
        }

        var digit = code.Trim()[0];
        return digit switch
        {
            '1' => Nearness,
            '2' => Touching,
            '3' => HandAndMouth,
            '4' => ActNamed,
            '5' or '6' or '7' or '8' => Penetration,
            _ => null,
        };
    }

    /// <summary>
    /// D-476 (operator, session c3bc9d81 step 6, 2026-12-19): the tone of the most recent act-register fact for the pair.
    /// The register variants (hesitant/hungry/performative) are tone choices of the same act code, not a progression,
    /// so the D-462 open-act continuation has to carry this tone as well as the code. Null when no register act has
    /// been recorded for the pair; the base acts write no act-register fact.
    /// <para>
    /// D-558 (2026-12-27): when <paramref name="minStepIndex"/> is supplied (the current encounter's opening step),
    /// earlier encounters' <c>act-register</c> facts are ignored so a prior encounter's tone never leaks into a fresh
    /// encounter.
    /// </para>
    /// </summary>
    public static string? LatestKind(
        IReadOnlyList<Fact> facts,
        string wifeId,
        string otherId,
        int? minStepIndex = null)
    {
        ArgumentNullException.ThrowIfNull(facts);

        Fact? newest = null;
        foreach (var fact in facts)
        {
            if ((minStepIndex is { } floor && fact.StepIndex < floor)
                || !string.Equals(fact.FactTypeId, "act-register", StringComparison.Ordinal)
                || !DyadHistory.Names(fact, wifeId, otherId))
            {
                continue;
            }

            if (newest is null || fact.StepIndex >= newest.StepIndex)
            {
                newest = fact;
            }
        }

        return newest is not null
            && newest.Args.TryGetValue("kind", out var value)
            && value is string kind
                ? kind
                : null;
    }

    /// <summary>1x - nearness, warmth, breath, the body not yet touched.</summary>
    public const string Nearness =
        "nearness, warmth, breath, the body not yet touched";

    /// <summary>2x - explicit touching: the body seen and taken through cloth or skin, no penetration.</summary>
    public const string Touching =
        "explicit touching: the body seen and taken through cloth or skin, no penetration";

    /// <summary>3x - hand and mouth, explicit, the act named.</summary>
    public const string HandAndMouth =
        "hand and mouth, explicit, the act named";

    /// <summary>4x - the act named, the rhythm and the noise of it.</summary>
    public const string ActNamed =
        "the act named, the rhythm and the noise of it";

    /// <summary>5x-8x - penetration, explicit.</summary>
    public const string Penetration =
        "penetration, explicit";
}
