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
    int HeadStepIndex = 0);

/// <summary>
/// Whether a proposal SERVES the encounter in the current phase (ENCOUNTER-STATE-MACHINE-DESIGN §12.3). This is the
/// manager's <c>IntentMatch</c>: an act always serves; an interruption always serves; a non-act serves only when no act
/// is legal (the warm-up/setup) or it is the phase's aftermath (resolve/return). It is data, never a hard veto.
/// </summary>
public static class EncounterPhasePolicy
{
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
        var isInterruption = StoryletSelector.IsSceneInterruption(candidate.Entry);
        // D-195 (2026-12-07, session f92d5108): the other man's approach is the PRE-SCENE's own beat. The one-pager's
        // WarmUp lists the om/display/world cover beats as legal beside the first act; with an act legal, the pursuit
        // was filtered as phase:not-the-encounter on every beat (the journal's blocked list named om.flirt/om.pursue/
        // om.proposition/om.leading-question). Her flash is answerable by his pursuit (D-011/D-181), so the approach
        // serves in the pre-scene. In an open scene the acts are the encounter and the approach remains filtered.
        var isApproach = tags.Contains("agenda:pursue", StringComparer.Ordinal)
            || tags.Contains("agenda:opportunity", StringComparer.Ordinal);
        // D-284 (2026-12-09): THE PAIR'S OWN ROUTE SERVES. The slip-away / private-room commitment is how the encounter
        // continues in a place that can hold it; a manager that blocked it because "the phase expects an act" would veto
        // the only route out of a scene whose place admits no finishable act (session 9e544698). It is not an act; the
        // manager's hard conditions still apply, and the selector only forces it when the scene cannot reach a finish.
        var isRoute = tags.Contains(StoryletSelector.RelocationTag, StringComparer.Ordinal);
        var isResolve = tags.Contains(StoryletSelector.FinishResolveTag, StringComparer.Ordinal);
        var isReturn = tags.Contains(StoryletSelector.FinishReturnTag, StringComparer.Ordinal);

        return state.Phase switch
        {
            // The pre-scene: an act serves always; the approach serves (the warm-up's seduction); the route serves (the
            // pair may go somewhere private before the act); a non-act serves only while no act is legal.
            EncounterPhase.None => isAct || isInterruption || isApproach || isRoute || !state.ActAvailable,

            // The open scene: the act/finish and the scene's genuine interruptions serve; the route serves (it is the
            // escalation's own move); with an act legal, the ordinary pool does not.
            EncounterPhase.Act => isAct || isInterruption || isRoute || !state.ActAvailable,

            // The deferred appointment and the refused approach: the approach is over. The party/husband beats serve; the
            // act, the approach, the route and the finish families do not. A scene interruption still serves.
            EncounterPhase.Deferred or EncounterPhase.Rebuffed => ServesInApproachOver(candidate.Entry),

            // The aftermath: the resolve (and the interruption that ends the scene) serves.
            EncounterPhase.Finished => isInterruption || isResolve,

            // The return.
            EncounterPhase.Resolved => isInterruption || isReturn,

            _ => false,
        };
    }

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
        var isRoute = tags.Contains(StoryletSelector.RelocationTag, StringComparer.Ordinal);
        var isResolve = tags.Contains(StoryletSelector.FinishResolveTag, StringComparer.Ordinal);
        var isReturn = tags.Contains(StoryletSelector.FinishReturnTag, StringComparer.Ordinal);

        return StoryletSelector.IsSceneInterruption(entry)
            || (!isAct && !isApproach && !isRoute && !isResolve && !isReturn);
    }
}
