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
/// Legacy encounter condition label constants retained for reading historical journals (D-178 panel).
/// Live pre-pick legality and phase intent matching are owned by <see cref="EncounterLegalityEvaluator"/> (D-527 Phase 3).
/// </summary>
public static class EncounterManager
{
    // Legacy journal labels (D-178 panel): historical rows may carry these conditions; the current evaluator does not
    // produce them and the live exposure gate does not read them.
    public const string Privacy = "privacy";
    public const string CastExclusive = "cast-exclusive";
    public const string Cover = "cover";
    public const string Boundary = "boundary";
}
