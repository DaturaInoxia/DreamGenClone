namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// REFUSAL-WEAR &amp; NEGLECT-CRACK (2026-11-22): the ONE expression of the resistance gate the two crossing families
/// (the temptation beats <c>wife.keep-distance[/.witnessed]</c> and the escalation ladder's crossing rungs) read.
/// <para>
/// <b>The base gate is unchanged.</b> Each family keeps its own band (<see cref="AgendaStoryletConverter"/> 0.55-0.90,
/// <see cref="LadderConverter"/> 0.40-0.80), because the two gates do different jobs: the temptation gate multiplies an
/// appetite (a partial gate is a partial probability and its band must stay wide), while the ladder's gate is an
/// ELIGIBILITY threshold plus an interest weight on a causal chain (a refusal there has to be a refusal).
/// </para>
/// <para>
/// <b>What this adds is the two state readings the operator named.</b>
/// <code>
/// gate_effective = clamp(base_gate
///                      + min(dyad(wife, other).refusalWear / 100 * 0.5, 0.45)
///                      + min(agent(wife).need.attentionDeficit / 100 * 0.2, 0.20), 0, 0.95)
/// </code>
/// <b>Wear</b> is the persistence half: every advance she refuses adds 6 (see
/// <c>DreamGenClone.Domain.RolePlay.Drama.Journal.BeatBookkeeping</c>), so a
/// night with three refusals reaches about +0.10, ten reaches about +0.30, and the term is capped at +0.45 (wear 90) so
/// the "wearing her down" path cannot become an open door on its own — the 0.95 ceiling is never crossed by it.
/// <b>Deficit</b> is the neglect half: the oblivious husband's inattention opens the same gate slowly and is capped at
/// +0.20. Both terms are additive on the BASE gate, not on each other, so the caps compose at most +0.65 and the sum is
/// still clamped to 0.95.
/// </para>
/// <para>
/// <b>Why one expression.</b> Before this file the two converters each wrote their own band arithmetic, and the ladder's
/// weight was also reused inside its crossing propensity. Duplicating the new terms in two places would let the two
/// families disagree about what "the same woman, the same night" means — the exact class of defect the ladder's own
/// documentation warns about ("one expression, so the gate and the weight cannot drift apart").
/// </para>
/// </summary>
internal static class ResistanceGate
{
    /// <summary>How much of the pair's wear reaches the gate: <c>wear / 100 * 0.5</c>.</summary>
    internal const string WearScale = "0.5";

    /// <summary>The most the wear term alone may add to a gate: +0.45, i.e. wear 90 of 100.</summary>
    internal const string WearCap = "0.45";

    /// <summary>How much of her attention deficit reaches the gate: <c>deficit / 100 * 0.2</c>.</summary>
    internal const string DeficitScale = "0.2";

    /// <summary>The most the deficit term alone may add: +0.20, reached at a full deficit (100).</summary>
    internal const string DeficitCap = "0.2";

    /// <summary>
    /// The gate's hard ceiling. A refusal alone can never cross it: the two terms above are capped at +0.45 and +0.20,
    /// and even a fully open base gate lands at 0.95 rather than 1.0.
    /// </summary>
    internal const string Ceiling = "0.95";

    /// <summary>The wear term, read on the role's dyad with the partner role.</summary>
    internal static string WearTerm(string role, string partner)
        => $"min(dyad({role}, {partner}).refusalWear / 100 * {WearScale}, {WearCap})";

    /// <summary>The neglect term, read on the wife's own accumulator.</summary>
    internal static string DeficitTerm(string role)
        => $"min(agent({role}).need.attentionDeficit / 100 * {DeficitScale}, {DeficitCap})";

    /// <summary>
    /// The effective gate: the family's own base (a CEL expression in [0, 1]) plus both state terms, clamped to
    /// <see cref="Ceiling"/>. Callers use it where they used their base gate — as a propensity multiplier for the
    /// temptation family, and as the interest weight plus the <c>&gt; 0</c> eligibility for the ladder.
    /// </summary>
    internal static string Apply(string baseGate, string role, string partner)
        => $"clamp(({baseGate}) + {WearTerm(role, partner)} + {DeficitTerm(role)}, 0, {Ceiling})";
}
