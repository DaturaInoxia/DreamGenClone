namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// POST-CROSSING (2026-12-09, `POST-CROSSING-PLAN` §3): THE CROSSING CHANGES THE ACTORS, NOT THE RULES.
/// <para>
/// Once a pair has crossed, the other man no longer needs to find out whether she wants him and she no longer needs to
/// guard: his COURTSHIP moves (the deniable line, the pursuit, the leading question, the proposition) keep existing but
/// lose their pull, and the DIRECT moves (assume / ask plainly / hover) and her INVITATIONS (the display as invitation,
/// the whisper, already waiting) gain it. This is a utility shift driven by a fact — a multiplier on the candidate's
/// existing interest — and never a gate, a removal, a phase or a new pipeline.
/// </para>
/// <para>
/// D-555 (2026-12-25): the sets are extended to both sides of the courtship and to the deliberate display family — her
/// mirror flirts (wife.flirt / wife.leading-question / wife.lead / wife.pursue.patient / wife.proposition) and the
/// non-ladder pre-encounter flirts (act.gaze* / act.hand-brush*) fade with his, and the deliberate display family
/// (display.* except the three wife-unaware variants, plus wife.performs-for-him) is an invitation, not a question.
/// The shift is carried on <c>EligibilityCandidate.CrossingBias</c> so the live agent utility (AgentPolicy.Propose)
/// applies the same multiplier the selector applies to interest; acts stay in no set (multiplier 1).
/// </para>
/// <para>
/// The court and the direct moves are named here by entry id rather than by a tag, because they are the plan's own
/// named entries and the pack's tag vocabulary has no "courtship" class; an unknown id simply never matches, and the
/// shift does nothing. The multipliers are the documented starting values from the plan's §3 ("lose their pull" /
/// "gain it"): the exact numbers are an operator-ruling detail, so they live in one place and are named in DECISIONS.
/// </para>
/// </summary>
public static class CrossingUtility
{
    /// <summary>The courtship moves: real beats, with less pull after the pair has crossed (both sides; D-555).</summary>
    public static readonly IReadOnlyList<string> CourtshipIds =
    [
        "om.flirt",
        "om.pursue",
        "om.pursue.patient",
        "om.leading-question",
        "om.proposition",
        "wife.flirt",
        "wife.leading-question",
        "wife.lead",
        "wife.pursue.patient",
        "wife.proposition",
        "brief.slip-away.talk",
        "act.gaze",
        "act.gaze.hesitant",
        "act.gaze.hungry",
        "act.gaze.performative",
        "act.gaze.other",
        "act.gaze.other.hesitant",
        "act.gaze.other.hungry",
        "act.gaze.other.performative",
        "act.hand-brush",
        "act.hand-brush.hesitant",
        "act.hand-brush.hungry",
        "act.hand-brush.performative",
        "act.hand-brush.other",
        "act.hand-brush.other.hesitant",
        "act.hand-brush.other.hungry",
        "act.hand-brush.other.performative",
    ];

    /// <summary>The other man's direct moves: he no longer has to test her, so these gain.</summary>
    public static readonly IReadOnlyList<string> DirectIds =
    [
        "om.assumes",
        "om.asks-again",
        "om.hovers",
    ];

    /// <summary>Her invitation beats: the deliberate display family, the whisper, already waiting (D-555).</summary>
    public static readonly IReadOnlyList<string> InvitationIds =
    [
        "wife.invites",
        "wife.meet-me",
        "wife.waiting",
        "wife.performs-for-him",
        "display.bend",
        "display.bend.daring",
        "display.down-blouse",
        "display.flash.ass",
        "display.flash.pussy",
        "display.flash.tits",
        "display.kneel",
        "display.kneel.daring",
        "display.knows-she-does-not",
        "display.multi-viewer",
        "display.pretends",
        "display.reach-up",
        "display.self-touch",
        "display.unaware",
        "display.upskirt",
        "display.upskirt.daring",
        "display.upskirt.showpussy",
    ];

    /// <summary>How much of its interest a courtship move keeps for a crossed pair.</summary>
    public const decimal CourtshipMultiplier = 0.35m;

    /// <summary>How much a direct move / an invitation gains for a crossed pair.</summary>
    public const decimal DirectMultiplier = 1.5m;

    /// <summary>The multiplier for a beat id, or 1 (no shift) when the beat is not part of the plan's named sets.</summary>
    public static decimal MultiplierFor(string storyletId)
    {
        if (CourtshipIds.Contains(storyletId, StringComparer.Ordinal))
        {
            return CourtshipMultiplier;
        }

        if (DirectIds.Contains(storyletId, StringComparer.Ordinal) || InvitationIds.Contains(storyletId, StringComparer.Ordinal))
        {
            return DirectMultiplier;
        }

        return 1m;
    }
}
