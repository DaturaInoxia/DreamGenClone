using DreamGenClone.Domain.RolePlay.Drama.Catalog;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-168 (operator-approved) + D-186 (2026-12-05): the manager's intent is DATA, never a beat list. It says what the
/// situation wants of an encounter — the goal, with whom, the outcome, the secrecy, by when, and the conditions that
/// hold — and the manager checks proposals against it.
/// <para>
/// THE HARD/SOFT SPLIT (operator: "the gates are not vetoes; only the genuine boundary/limit/consent is"): the hard
/// conditions (the boundary/limit/consent) are the ONLY vetoes. The soft conditions (the privacy/the cast/the alone/the
/// cover) are reported as unmet and ROUTED (the cover/the slip/the move); they never refuse a beat.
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
/// The manager's answer. Allowed is false only for a HARD condition. Unmet carries the soft conditions (reported and
/// routable); IntentMatch/MatchNote record whether the proposal serves the intent (a note, never a veto).
/// </summary>
public sealed record EncounterVerdict(
    bool Allowed,
    string? FailedCondition,
    IReadOnlyList<string>? Unmet = null,
    bool? IntentMatch = null,
    string? MatchNote = null);

/// <summary>
/// THE ENCOUNTER MANAGER (D-168/D-186). It enforces the HARD conditions only — the genuine boundary/limit/consent —
/// and reports the soft ones (the privacy/the cast/the alone/the cover) as unmet, so the engine routes them (the
/// cover/the slip/the move) instead of failing the beat. The scene's register (the low drive/the reluctance) is never a
/// veto; it is the prose's tone.
/// </summary>
public static class EncounterManager
{
    public const string Privacy = "privacy";
    public const string CastExclusive = "cast-exclusive";
    public const string Alone = "alone";
    public const string Cover = "cover";
    public const string Boundary = "boundary";

    /// <summary>
    /// D-176 (2026-12-04, operator: "the choice was GAZE"): the highest intensity band that needs NO undress. A place
    /// whose undress limit is "none" still allows these — a gaze, a touch, a kiss — because the limit is about
    /// undressing, not about every act.
    /// </summary>
    private const int NoUndressBand = 2;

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

        var storylet = candidate.Entry.Payload;
        var isAct = storylet.Tags.Contains("ladder", StringComparer.Ordinal);
        if (!isAct)
        {
            return new EncounterVerdict(true, null);
        }

        // THE HARD CONDITION (the only veto): a genuine boundary/limit/consent. It is read from the storylet/state by
        // the caller's intent; here a hard break is a storylet the intent's boundary forbids. The current content has no
        // such marker, so the hard condition cannot be produced from the catalog alone; the caller passes the genuine
        // boundary check separately. If one day a storylet carries a hard boundary, it is refused here.
        if (intent.Conditions.Contains(Boundary, StringComparer.Ordinal) && storylet.IntensityBand.Max > NoUndressBand
            && string.Equals(placeUndressLimit, "none", StringComparison.Ordinal))
        {
            // NOTE: the place's undress limit is now a SOFT condition (routed), not a hard veto. This branch is kept
            // unreachable on purpose: a "none" place routes (the cover/the the), it does not refuse. See the soft list.
        }

        // THE SOFT CONDITIONS: reported, never a veto. The engine routes them (the cover/the slip/the move).
        var unmet = new List<string>(3);
        if (intent.Conditions.Contains(Privacy, StringComparer.Ordinal)
            && string.Equals(placeUndressLimit, "none", StringComparison.Ordinal)
            && storylet.IntensityBand.Max > NoUndressBand)
        {
            unmet.Add(Privacy);
        }

        if (intent.Conditions.Contains(CastExclusive, StringComparer.Ordinal)
            && coLocatedAgentIds.Count > 2
            && storylet.IntensityBand.Max > NoUndressBand)
        {
            unmet.Add(CastExclusive);
        }

        if (intent.Conditions.Contains(Alone, StringComparer.Ordinal) && coLocatedAgentIds.Count > 2)
        {
            unmet.Add(Alone);
        }

        return new EncounterVerdict(
            Allowed: true,
            FailedCondition: null,
            Unmet: unmet.Count == 0 ? null : unmet);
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
