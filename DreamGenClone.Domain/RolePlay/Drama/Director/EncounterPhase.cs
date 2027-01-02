using DreamGenClone.Domain.RolePlay.Drama.Catalog;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// The encounter's phase, derived from committed facts only (ENCOUNTER-STATE-MACHINE-DESIGN §12). It is the manager's
/// goal as a state, not a beat list: the selector and the scheduler are its mechanics.
/// </summary>
public enum EncounterPhase
{
    /// <summary>No scene is open and no terminal finish is waiting for its aftermath: the warm-up/setup phase.</summary>
    None,

    /// <summary>
    /// D-298 (2026-12-09): a deferred appointment is pending. The approach is over and the clock is before its minute:
    /// the party/husband beats serve, the act/approach/route do not, and the appointment scene opens when the clock
    /// reaches the minute (or a scene opens). This is the phase the operator's "a later appointment should end the
    /// scene" needs - the pre-scene has no <c>scene-open</c> to close.
    /// </summary>
    Deferred,

    /// <summary>
    /// D-299 (2026-12-10): a refused explicit approach, with no later appointment. The approach is over for a couple of
    /// beats: the party/husband beats serve, the act/approach/route do not. Once the hold expires the pre-scene returns
    /// and the other man may try again.
    /// </summary>
    Rebuffed,

    /// <summary>A scene is open: the acts and their finish are the scene's own beats.</summary>
    Act,

    /// <summary>A terminal finish has landed and its resolve has not: the aftermath is due.</summary>
    Finished,

    /// <summary>The finish is resolved and the return is not: the return is due.</summary>
    Resolved,

    /// <summary>
    /// D-466 (2026-12-19): the return has landed and the night has not yet re-entered the next approach. The phase owns
    /// the composure and the regular-life/world beats, lets the wife take in that she got away with it, and ends at her
    /// realization. The next approach is a fresh pre-scene after the realization fact, never the old encounter's intent.
    /// </summary>
    PostEncounter,
}

/// <summary>
/// The manager's phase state for one step. <see cref="ActAvailable"/> is whether the candidate pool the agent actually
/// received contains an eligible act (ladder/finish); it is the switch the choice reads.
/// </summary>
public sealed record EncounterState(
    EncounterPhase Phase,
    bool ActAvailable,
    EncounterIntent Intent,
    string? WifeId = null,
    string? OtherId = null,
    int HeadStepIndex = 0,
    PostEncounterState? PostEncounter = null,
    IReadOnlySet<string>? DeferredOtherIds = null,
    IReadOnlySet<string>? RebuffedOtherIds = null);

/// <summary>
/// Whether a proposal SERVES the encounter in the current phase (ENCOUNTER-STATE-MACHINE-DESIGN §12.3). This is the
/// manager's <c>IntentMatch</c>: an act always serves; an interruption always serves; a non-act serves only when no act
/// is legal (the warm-up/setup) or it is the phase's aftermath (resolve/return). It is data, never a hard veto.
/// </summary>
public static class EncounterPhasePolicy
{
    /// <summary>D-466: a candidate that does not belong in the post-encounter window was filtered by the phase.</summary>
    public const string PostEncounterNotServingFailure = "post-encounter:not-serving";

    /// <summary>D-466: the other man is explicitly away for the return/compose (Settling) part.</summary>
    public const string PostCounterOtherManAwayFailure = "post-encounter:other-man-away";

    /// <summary>D-517: a solo wife world movement is not a post-encounter regular-life beat; the wife's post-encounter
    /// movement is the probe to her husband, not a step out for air/away.</summary>
    public const string PostCounterWifeAloneFailure = "post-encounter:wife-alone";

    /// <summary>D-466: the composure/read owns the first beat(s) of the post-encounter window.</summary>
    public const string PostEncounterSettleFailure = "post-encounter:settle-reserved";

    /// <summary>D-466: the regular life/timetable owns the beat before the realization.</summary>
    public const string PostEncounterWorldFailure = "post-encounter:world-reserved";

    /// <summary>D-466: the wife's realization owns the beat that leaves the post-encounter window.</summary>
    public const string PostEncounterRealizationFailure = "post-encounter:realization-reserved";

    public static bool Serves(AgentCandidate candidate, EncounterState state)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        ArgumentNullException.ThrowIfNull(state);

        var tags = candidate.Entry.Payload.Tags;
        // The display acts are the exhibitionism family's own sex act (the wife seducing); they serve the encounter
        // alongside the ladder/finish, so the phase filter cannot block the theme's own focus act.
        var isAct = tags.Contains("ladder", StringComparer.Ordinal)
            || tags.Contains("finish", StringComparer.Ordinal)
            || tags.Contains("content:display", StringComparer.Ordinal);
        var isStandalonePositionRoute = string.Equals(candidate.Entry.Id, StoryletSelector.CoverStarterId, StringComparison.Ordinal)
            || string.Equals(candidate.Entry.Id, "cover.pair.leave", StringComparison.Ordinal)
            || string.Equals(candidate.Entry.Id, "brief.slip-away.talk", StringComparison.Ordinal);
        var isInterruption = StoryletSelector.IsSceneInterruption(candidate.Entry)
            && !isStandalonePositionRoute;
        // D-195 (2026-12-07, session f92d5108): the other man's approach is the PRE-SCENE's own beat. The one-pager's
        // WarmUp lists the om/display/world cover beats as legal beside the first act; with an act legal, the pursuit
        // was filtered as phase:not-the-encounter on every beat (the journal's blocked list named om.flirt/om.pursue/
        // om.proposition/om.leading-question). Her flash is answerable by his pursuit (D-011/D-181), so the approach
        // serves in the pre-scene. In an open scene the acts are the encounter and the approach remains filtered.
        var isApproach = tags.Contains("agenda:pursue", StringComparer.Ordinal)
            || tags.Contains("agenda:opportunity", StringComparer.Ordinal);
        // D-467 (operator: the husband is a full participant, not only a condition): his arrangement / suggestion /
        // watch / join / stop beats are the husband's own actor commitments. They serve beside an available act instead
        // of being filtered as "non-act" traffic; the existing stag/group/facilitate/confront content is the menu.
        var isHusbandParticipant = string.Equals(candidate.Entry.Payload.Initiator.Role, DramaRoleNames.Husband, StringComparison.Ordinal)
            && (tags.Contains("content:facilitate", StringComparer.Ordinal)
                || tags.Contains("content:group", StringComparer.Ordinal)
                || tags.Contains("theme:stag-vixen", StringComparer.Ordinal)
                || tags.Contains("agenda:watchful", StringComparer.Ordinal)
                || tags.Contains("agenda:encourage", StringComparer.Ordinal)
                || tags.Contains("agenda:confront", StringComparer.Ordinal)
                || tags.Contains("agenda:guard", StringComparer.Ordinal)
                || tags.Contains("content:boundary", StringComparer.Ordinal)
                || tags.Contains("content:watch", StringComparer.Ordinal));
        // D-284 (2026-12-09): THE PAIR'S OWN ROUTE SERVES. The slip-away / private-room commitment is how the encounter
        // continues in a place that can hold it; a manager that blocked it because "the phase expects an act" would veto
        // the only route out of a scene whose place admits no finishable act (session 9e544698). It is not an act; the
        // manager's hard conditions still apply, and the selector only forces it when the scene cannot reach a finish.
        var isRelocationRoute = tags.Contains(StoryletSelector.RelocationTag, StringComparer.Ordinal)
            && !string.Equals(candidate.Entry.Id, "brief.slip-away.talk", StringComparison.Ordinal);
        var isPreEncounterRoute = isRelocationRoute
            || tags.Contains("content:route", StringComparer.Ordinal);
        var isEncounterEnd = tags.Contains(StoryletSelector.EncounterEndTag, StringComparer.Ordinal);
        var isResolve = tags.Contains(StoryletSelector.FinishResolveTag, StringComparer.Ordinal);
        var isReturn = tags.Contains(StoryletSelector.FinishReturnTag, StringComparer.Ordinal);

        var boundOtherIds = new List<string>(2);
        foreach (var (_, boundOtherId) in DramaRoles.OtherBindings(candidate.Bindings))
        {
            boundOtherIds.Add(boundOtherId);
        }

        if (boundOtherIds.Count > 0
            && ((state.DeferredOtherIds is { Count: > 0 } deferredIds && boundOtherIds.Any(deferredIds.Contains))
                || (state.RebuffedOtherIds is { Count: > 0 } rebuffedIds && boundOtherIds.Any(rebuffedIds.Contains))))
        {
            return ServesInApproachOver(candidate.Entry);
        }

        return state.Phase switch
        {
            // The pre-scene: an act serves always; the approach serves (the warm-up's seduction); any independent route
            // (cover, talk slip, willing slip, private room) serves; a non-act serves only while no act is legal.
            EncounterPhase.None => isAct || isHusbandParticipant || isInterruption || isApproach || isPreEncounterRoute || !state.ActAvailable,

            // The open scene: the act/finish, reserved non-finish encounter ends, and the scene's genuine interruptions
            // serve; only encounter relocation routes (willing slip / private room, never standalone cover or talk slip)
            // serve; with an act legal, the ordinary pool does not.
            EncounterPhase.Act => isAct || isEncounterEnd || isHusbandParticipant || isInterruption || isRelocationRoute || !state.ActAvailable,

            // The deferred appointment and the refused approach: the approach is over for the deferred/rebuffed man.
            // If per-man sets are supplied and this candidate binds only uninvolved men, pre-scene rules apply.
            EncounterPhase.Deferred or EncounterPhase.Rebuffed => boundOtherIds.Count > 0
                && (state.DeferredOtherIds is { Count: > 0 } || state.RebuffedOtherIds is { Count: > 0 })
                    ? (isAct || isHusbandParticipant || isInterruption || isApproach || isPreEncounterRoute || !state.ActAvailable)
                    : ServesInApproachOver(candidate.Entry),

            // The aftermath: the resolve (and the interruption that ends the scene) serves.
            EncounterPhase.Finished => isInterruption || isResolve,

            // The return.
            EncounterPhase.Resolved => isInterruption || isReturn,

            // D-466 + D-628 Pass 2: the post-encounter window. Before composure/read, only settle/world/realization
            // serve; once composed (or noticed), an uninvolved other man (!OtherMenAway) may pursue, route, or act
            // back-to-back while the closed encounter's man stays away.
            EncounterPhase.PostEncounter => ServesInPostEncounter(candidate.Entry)
                || (state.PostEncounter is { } post
                    && (post.Composed || post.Noticed)
                    && IsUninvolvedBackToBackCandidate(candidate.Entry, candidate.Bindings, post)),

            _ => false,
        };
    }

    public static bool IsUninvolvedBackToBackCandidate(
        StoryletEntry entry,
        IReadOnlyDictionary<string, string> bindings,
        PostEncounterState post)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(bindings);
        ArgumentNullException.ThrowIfNull(post);

        var tags = entry.Payload.Tags;
        var isBackToBackBeat = tags.Contains("ladder", StringComparer.Ordinal)
            || tags.Contains("finish", StringComparer.Ordinal)
            || tags.Contains("agenda:pursue", StringComparer.Ordinal)
            || tags.Contains("agenda:opportunity", StringComparer.Ordinal)
            || tags.Contains("om", StringComparer.Ordinal)
            || tags.Contains("content:route", StringComparer.Ordinal)
            || tags.Contains(StoryletSelector.RelocationTag, StringComparer.Ordinal)
            || tags.Contains("content:display", StringComparer.Ordinal);
        if (!isBackToBackBeat)
        {
            return false;
        }

        var hasOther = false;
        foreach (var (_, agentId) in DramaRoles.OtherBindings(bindings))
        {
            hasOther = true;
            if (post.IsOtherManAway(agentId))
            {
                return false;
            }
        }

        return hasOther;
    }

    /// <summary>
    /// D-466: what serves after the return and before the realization. This is deliberately an ALLOW list: the new
    /// approach (om/wife invitations, the display, the awakening acts, the public facade) does not belong here even
    /// though the pre-scene escalation rule would normally let an escalation beat through. The regular life is the
    /// couple/social beats and the world/timetable; the composure and conceal are the return's own beats; the
    /// realization is the exit.
    /// </summary>
    public static bool ServesInPostEncounter(StoryletEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        var tags = entry.Payload.Tags;
        if (tags.Contains("theme:public-facade", StringComparer.Ordinal))
        {
            return false;
        }

        if (tags.Contains("content:realization", StringComparer.Ordinal))
        {
            return true;
        }

        // D-517 (operator, 2026-12-20): the post-encounter regular-life window is the couple's ordinary life. The
        // wife's post-encounter movement is the probe to her husband; a solo wife world movement (the air/escape beat)
        // is not a regular-life beat of this window. The same beat remains ordinary outside the post-encounter phase.
        if (IsSoloWifeWorldMovement(entry)
            || tags.Contains("content:route", StringComparer.Ordinal))
        {
            return false;
        }

        if (SceneThread.IsWorldBeat(entry.Payload)
            || tags.Contains(StoryletSelector.ReturnSettleTag, StringComparer.Ordinal)
            || tags.Contains("content:concealment", StringComparer.Ordinal)
            || tags.Contains("agenda:conceal", StringComparer.Ordinal))
        {
            return true;
        }

        if (tags.Contains("agenda:couple-time", StringComparer.Ordinal)
            || tags.Contains("agenda:socialize", StringComparer.Ordinal)
            || tags.Contains("agenda:watchful", StringComparer.Ordinal)
            || StoryletSelector.IsSceneInterruption(entry))
        {
            return true;
        }

        return false;
    }

    /// <summary>
    /// D-478: any beat that binds the other man — agent-initiated or world/ambient — while he is away for the
    /// return/compose and the world/regular-life stage. D-466 had let world/ambient beats bring him back for the World;
    /// the operator's scope correction is that he is out for those few beats and returns with the next approach after
    /// the realization. The absence is a phase rule, never a permanent gap in the proposal pool.
    /// </summary>
    public static bool BindsTheOtherMan(StoryletEntry entry)
        => BindsRole(entry, DramaRoles.Other);

    /// <summary>D-517: a beat binds a role when its roles name it.</summary>
    public static bool BindsRole(StoryletEntry entry, string role)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return entry.Payload.Roles.Any(r => string.Equals(r.Name, role, StringComparison.Ordinal));
    }

    /// <summary>D-517: the world movement family (<c>world.movement.*</c>). A movement beat changes where a character
    /// is; the post-encounter phase reads it for the wife's solo movement and the other man's location.</summary>
    public static bool IsWorldMovement(StoryletEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return entry.Id.StartsWith("world.movement.", StringComparison.Ordinal);
    }

    /// <summary>D-517: a world movement beat that binds the wife but not her husband. In the post-encounter window the
    /// wife goes to her husband (the probe), not out on her own; <c>world.movement.wife-garden</c> is this family.</summary>
    public static bool IsSoloWifeWorldMovement(StoryletEntry entry)
        => IsWorldMovement(entry)
           && BindsRole(entry, DramaRoles.Wife)
           && !BindsRole(entry, DramaRoles.Husband);

    /// <summary>
    /// D-300 (2026-12-10): THE APPROACH-OVER LAW IS ONE RULE FOR THE SELECTOR AND THE DIRECTOR. Extracted from
    /// <see cref="Serves"/> so the selector - which runs alone in the headless/non-directed path - can refuse the same
    /// act/display/approach/route/finish beats in <see cref="EncounterPhase.Deferred"/> and
    /// <see cref="EncounterPhase.Rebuffed"/> that the director filters. The party/husband/interruption beats serve.
    /// </summary>
    public static bool ServesInApproachOver(StoryletEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        var tags = entry.Payload.Tags;
        var isAct = tags.Contains("ladder", StringComparer.Ordinal)
            || tags.Contains("finish", StringComparer.Ordinal)
            || tags.Contains("content:display", StringComparer.Ordinal);
        var isApproach = tags.Contains("agenda:pursue", StringComparer.Ordinal)
            || tags.Contains("agenda:opportunity", StringComparer.Ordinal);
        var isRoute = tags.Contains(StoryletSelector.RelocationTag, StringComparer.Ordinal)
            || tags.Contains("content:route", StringComparer.Ordinal);
        var isResolve = tags.Contains(StoryletSelector.FinishResolveTag, StringComparer.Ordinal);
        var isReturn = tags.Contains(StoryletSelector.FinishReturnTag, StringComparer.Ordinal);

        if (isRoute)
        {
            return false;
        }

        return StoryletSelector.IsSceneInterruption(entry)
            || (!isAct && !isApproach && !isResolve && !isReturn);
    }
}
