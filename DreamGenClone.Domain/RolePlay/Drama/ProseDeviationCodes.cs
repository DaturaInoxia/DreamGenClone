namespace DreamGenClone.Domain.RolePlay.Drama;

/// <summary>
/// The named codes a COMMITTED prose deviation carries (SESSION SURVIVAL, 2026-11-22). They are the classes a step may
/// absorb instead of failing once the repair budget is spent, and they are the keys the per-session deviation counts are
/// reported under, so a sweep can say which class a night's prose/plan seams belonged to.
/// </summary>
public static class ProseDeviationCodes
{
    /// <summary>The plan refused a branch and the prose showed its outcome; the plan's decision commits (DRAMA-EXT-010).</summary>
    public const string RefusedOutcome = "DRAMA-EXT-010";

    /// <summary>
    /// A prose fact contradicted a plan-DECIDED crossing/outcome in a non-refusal shape (a check-subject binding or a
    /// confession carried by the wrong beat); the plan's decision commits and the prose fact is rejected (DRAMA-EXT-011).
    /// </summary>
    public const string ProseContradiction = "DRAMA-EXT-011";

    /// <summary>
    /// The prose carried a phrase a must-not clause forbids. The plan's step commits and the forbidden claim is NOT
    /// committed (DRAMA-VER-002). Raised by the verifier's must-not verdict and by the reconciler's must-not fact.
    /// </summary>
    public const string MustNot = "DRAMA-VER-002";

    /// <summary>
    /// The prose recorded an act a hard boundary rule forbids (BOUNDARY-PROSE, 2026-11-22). The extraction claim is
    /// refused and journaled; the step commits with the plan's own facts. Raised by the extraction gate
    /// (<c>BoundaryFactGate</c>) before reconciliation.
    /// </summary>
    public const string BoundaryViolated = "DRAMA-EXT-017";

    /// <summary>
    /// The extractor returned a READABLE answer with no facts at all on a beat whose landed outcome owed the page an
    /// event — after one targeted re-ask that named the clause. The step commits the plan's own effects and this
    /// deviation records that the state may be missing what the page staged (D-039, 2026-11-26; DRAMA-EXT-018).
    /// </summary>
    public const string ExtractionEmpty = "DRAMA-EXT-018";

    /// <summary>
    /// The reader's closing paragraph staged the moment somewhere the beat is not and the scene never named (D-034/D-029,
    /// 2026-11-27; DRAMA-STG-021). The plan's facts stand; the record is that the page moved on the state.
    /// </summary>
    public const string CloseRelocation = "DRAMA-STG-021";

    /// <summary>
    /// The SCENE staged the beat somewhere the plan never named (D-029, 2026-11-28; DRAMA-STG-022). The plan keeps its own
    /// place and the next beat is placed from it; the record is that the page and the map disagree.
    /// </summary>
    public const string SceneRelocation = "DRAMA-STG-022";

    /// <summary>The code-bearing committed classes, in a fixed reporting order.</summary>
    public static readonly IReadOnlyList<string> Committed =
        [RefusedOutcome, ProseContradiction, MustNot, BoundaryViolated, ExtractionEmpty, CloseRelocation, SceneRelocation];
}
