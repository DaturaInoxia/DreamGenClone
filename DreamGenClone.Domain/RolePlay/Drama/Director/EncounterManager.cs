using DreamGenClone.Domain.RolePlay.Drama.Catalog;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-168 (operator-approved) + D-186 (2026-12-05): the manager's intent is DATA, never a beat list. It says what the
/// situation wants of an encounter — the goal, with whom, the outcome, the secrecy, by when, and the conditions that
/// hold — and the manager checks proposals against it.
/// <para>
/// THE HARD/SOFT SPLIT (operator: "the gates are not vetoes; only the genuine boundary/limit/consent is"): the hard
/// conditions (the boundary/limit/consent) are the ONLY vetoes. The old soft privacy/cast/cover conditions are retired
/// (D-385): the live exposure gate and the shared route planner own those needs from authored metadata and the live
/// context, so the manager reports no soft unmet.
/// </para>
/// </summary>
public sealed record EncounterIntent(
    string Goal,
    string WithRole,
    string Outcome,
    string Secrecy,
    decimal Urgency,
    IReadOnlyList<string> Conditions);

/// <summary>
/// The manager's answer. Allowed is false only for a HARD condition. <c>Unmet</c> remains on the record for reading
/// historical journals; the current manager no longer produces soft unmet (D-385). IntentMatch/MatchNote record
/// whether the proposal serves the intent (a note, never a veto).
/// </summary>
public sealed record EncounterVerdict(
    bool Allowed,
    string? FailedCondition,
    IReadOnlyList<string>? Unmet = null,
    bool? IntentMatch = null,
    string? MatchNote = null);

/// <summary>
/// THE ENCOUNTER MANAGER (D-168/D-186; soft conditions retired by D-385). It enforces the HARD conditions only — the
/// genuine boundary/limit/consent. The old soft privacy/cast/cover conditions were intensity-band proxies; the authored
/// exposure metadata, the live place/actor gate, and `ExposureRoutePlanner` now own them. The scene's register (the low
/// drive/the reluctance) is never a veto; it is the prose's tone.
/// </summary>
public static class EncounterManager
{
    // Legacy journal labels (D-178 panel): historical rows may carry these conditions; the current manager does not
    // produce them and the live exposure gate does not read them.
    public const string Privacy = "privacy";
    public const string CastExclusive = "cast-exclusive";
    public const string Cover = "cover";
    public const string Boundary = "boundary";

    public static EncounterVerdict Check(
        AgentProposal proposal,
        EncounterIntent intent,
        string placeUndressLimit,
        IReadOnlyCollection<string> coLocatedAgentIds)
    {
        ArgumentNullException.ThrowIfNull(proposal);

        return Check(proposal.Candidate, intent, placeUndressLimit, coLocatedAgentIds);
    }

    /// <summary>
    /// D-177 (2026-12-04, operator: "why would manager pick something it would veto why not just not pick it in the
    /// first place"): the candidate-level check. The director filters with THIS before it proposes.
    /// </summary>
    public static EncounterVerdict Check(
        AgentCandidate candidate,
        EncounterIntent intent,
        string placeUndressLimit,
        IReadOnlyCollection<string> coLocatedAgentIds)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        ArgumentNullException.ThrowIfNull(intent);
        ArgumentNullException.ThrowIfNull(coLocatedAgentIds);

        // D-385: the soft privacy/cast/cover conditions are retired. The manager's hard condition is the genuine
        // boundary/limit/consent, checked through the boundary rules at the caller; it never produces soft unmet.
        return new EncounterVerdict(
            Allowed: true,
            FailedCondition: null,
            Unmet: null);
    }

    /// <summary>
    /// §12 (ENCOUNTER-STATE-MACHINE-DESIGN): the manager's phase check. The hard conditions are unchanged (the only
    /// veto); the new part is <see cref="EncounterVerdict.IntentMatch"/> for EVERY proposal, act or not, so the scheduler
    /// can drop a non-act while an act is legal (the proposition/seduction/world as the encounter's beat).
    /// </summary>
    public static EncounterVerdict Check(
        AgentCandidate candidate,
        EncounterState state,
        string placeUndressLimit,
        IReadOnlyCollection<string> coLocatedAgentIds)
    {
        ArgumentNullException.ThrowIfNull(state);

        var verdict = Check(candidate, state.Intent, placeUndressLimit, coLocatedAgentIds);
        var serves = EncounterPhasePolicy.Serves(candidate, state);
        return verdict with
        {
            IntentMatch = serves,
            MatchNote = serves ? null : $"this beat does not serve the {state.Phase} phase",
        };
    }
}
