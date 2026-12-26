using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-568: the facade-voice reader. The facade conversation is a pure read over three committed surfaces — the
/// encounter frame, the bound-agent role, and the facade-scoped room cover — and never carries its own state.
/// <para>
/// The rulings it implements (D568-FACADE-VOICE-CONVERSATION-PLAN.md):
/// <list type="bullet">
/// <item><b>R1</b> — the conversation is ordinary small talk at the character's own normal volume; the vocal band is
/// not lowered. This class decides only <see cref="Active"/>, never the band.</item>
/// <item><b>R2/R3/R4</b> — Layer B is whispered dirty talk (X2 vocabulary, 2 fragments per speaker per beat); those
/// amounts belong to the planner's authored ceilings, not to this reader.</item>
/// <item><b>R5</b> — scope is covered facades only: frame Public + Covered, the D-549 reading. Exposed public facades
/// are unchanged. <see cref="DrawCondition"/> is that reading.</item>
/// <item><b>R6</b> — live cover: facade voice is active while the facade-scoped cover is in force; leaving cover
/// restores the ordinary D-437 climb, retaking facade cover can resume it. An ordinary private-room cover is not
/// facade cover, so <see cref="CoverHolds"/> reads <see cref="FacadeCover.IsFacadeScopedCover"/>, never
/// <see cref="FacadeCover.HasCoverInForce"/> (D-521: the room cover is state; D-523: facade-scoped covers are marked
/// with the <c>scope</c> argument; D-540: a left-behind cover is recorded with the <c>left</c> cover-change word).</item>
/// <item><b>R7</b> — the non-spoken channel (breath, body sound, prose) carries the act's weight and is untouched by
/// this reader.</item>
/// <item><b>R8</b> — participants: wife + every bound other man (including joiners); the husband only when bound and
/// <see cref="EncounterHusbandRole.Participant"/>; outsider/known-watcher husbands and background roles keep ordinary
/// speech. <see cref="AppliesTo"/> is that rule.</item>
/// </list>
/// No fallbacks and no defaults: a flagged mode without a bound wife fails <c>DRAMA-CFG-003</c>, a flagged
/// continuation without a frame fails <c>DRAMA-CFG-003</c>, and a null frame on the opening beat is simply not the
/// facade voice (D-544 governs the opening-beat exemption, not a missing configuration).
/// </para>
/// </summary>
public static class FacadeVoice
{
    /// <summary>
    /// R5 (D-549): the facade-voice draw condition is the frame reading Public + Covered. A null frame or a legacy
    /// frame without policy axes is not a covered facade — false, never a substituted reading.
    /// </summary>
    public static bool DrawCondition(EncounterFrame? frame)
        => frame?.Axes is { } axes
            && axes.Setting == EncounterSetting.Public
            && axes.Exposure == EncounterExposure.Covered;

    /// <summary>
    /// R8: the binding-slot role eligibility. The caller always passes a bound agent's role, so an unbound agent is
    /// never presented here. Wife and every other-man pool role (<c>other</c>, <c>other2</c>, …) qualify; the husband
    /// qualifies only when the frame binds him as <see cref="EncounterHusbandRole.Participant"/> — outsider,
    /// known-watcher and absent husbands keep ordinary speech.
    /// </summary>
    public static bool AppliesTo(EncounterFrame? frame, string? role)
    {
        if (!DrawCondition(frame))
        {
            return false;
        }

        if (string.Equals(role, DramaRoles.Wife, StringComparison.Ordinal)
            || DramaRoles.IsOtherMan(role))
        {
            return true;
        }

        return string.Equals(role, DramaRoles.Husband, StringComparison.Ordinal)
            && frame!.Axes!.HusbandRole == EncounterHusbandRole.Participant;
    }

    /// <summary>
    /// R6 (D-521/D-523/D-540): the live facade cover. True when the bound wife and at least one bound other man share
    /// a currently active facade-scoped cover, read through <see cref="FacadeCover.IsFacadeScopedCover"/> — never
    /// through <see cref="FacadeCover.HasCoverInForce"/>, which would also accept an ordinary private-room cover.
    /// A flagged mode with no bound wife is a configuration failure: <c>DRAMA-CFG-003</c>, no default wife.
    /// </summary>
    public static bool CoverHolds(
        IReadOnlyList<Fact> facts,
        string wifeId,
        IReadOnlyList<string> otherManIds)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(otherManIds);

        if (string.IsNullOrWhiteSpace(wifeId))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                "The facade voice requires a bound wife for the encounter; the mode is flagged but no wife is bound. "
                + "No default is substituted.");
        }

        foreach (var otherId in otherManIds)
        {
            if (FacadeCover.IsFacadeScopedCover(facts, wifeId, otherId))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The single decision: is the facade voice active for this speaker on this beat?
    /// <list type="bullet">
    /// <item>An unflagged mode never speaks the facade voice (R1: the ordinary conversation is the baseline).</item>
    /// <item>Opening beat (D-544): require a Public+Covered frame (R5) and an eligible role (R8), then true — the
    /// room cover makes the opening act legal before the cover fact commits. A missing frame or ineligible role is
    /// not the facade voice, so false.</item>
    /// <item>Continuation: a flagged mode without a frame fails <c>DRAMA-CFG-003</c> (the frame is required, never
    /// defaulted); a non-facade frame or an ineligible role is false; otherwise the live-cover result
    /// <paramref name="facadeCoverHolds"/> decides (R6).</item>
    /// </list>
    /// </summary>
    public static bool Active(
        SpeechMode mode,
        EncounterFrame? frame,
        string? role,
        bool facadeCoverHolds,
        bool isOpeningBeat)
    {
        ArgumentNullException.ThrowIfNull(mode);

        if (!mode.FacadeVoice)
        {
            return false;
        }

        if (isOpeningBeat)
        {
            return DrawCondition(frame) && AppliesTo(frame, role);
        }

        if (frame is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                $"Speech mode for agent '{mode.AgentId}' is flagged for the facade voice but the continuation beat "
                + "has no encounter frame. Encounter frames are required; no default is substituted.");
        }

        if (!DrawCondition(frame) || !AppliesTo(frame, role))
        {
            return false;
        }

        return facadeCoverHolds;
    }
}