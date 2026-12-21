namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>B-170 DATA-MODEL 3.2 <c>IntensityRung.directives</c>.</summary>
public sealed record IntensityDirectives(string Scene, string Prose, string Voice, string Tone, string Focus, string Heat);

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>IntensityRung</c>: heat directives for one rung (rungs are 1..n, unique).
/// </summary>
public sealed record IntensityRung(
    int Rung,
    string Label,
    IntensityDirectives Directives,
    IReadOnlyList<string> RulesOfThumb,
    IReadOnlyList<string> Avoid,
    string ImageNarrativePhase,
    /// <summary>
    /// D-437 (§0 ruling 1): the explicit-dialogue ceiling this rung sets (X0-X3). Authored per rung in the pack — the
    /// ruled map is 1=X0, 2=X1, 3=X1, 4=X2, 5=X3 — and required by the validator, so the cap is data, never a code
    /// literal. Volume is never rung-capped.
    /// </summary>
    int? SpeechExplicitnessCeiling = null);
