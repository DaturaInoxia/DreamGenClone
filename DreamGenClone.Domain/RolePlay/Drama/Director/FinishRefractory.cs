namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-158 (2026-12-01, operator ruling (c)): how many BEATS must pass after HIS finish before an encounter may start
/// again. The value is his recovery — the one already authored in the finish renderer's own gate
/// (<c>beats_since(fact('finish', {a: other}), none: 9999) &gt;= clamp(9 - 0.07 * agent(other).sex.recovery, 2, 8)</c>,
/// <c>content/drama/Storylet/finish.him.md</c>): this is the C# twin of that expression, so the act-level refractory and the
/// finish-level one cannot disagree about a man. <c>FinishRefractoryTests</c> reads the renderer's own precondition and pins
/// the two to the same numbers; if the content expression moves, that test fails.
/// </summary>
public static class FinishRefractory
{
    /// <summary>The beat window after a finish for a man with this <c>sex.recovery</c> reading.</summary>
    public static decimal BeatsOf(decimal recovery) => Math.Clamp(9m - 0.07m * recovery, 2m, 8m);
}
