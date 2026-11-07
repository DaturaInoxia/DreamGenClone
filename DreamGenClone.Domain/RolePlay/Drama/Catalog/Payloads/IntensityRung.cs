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
    string ImageNarrativePhase);
