using DreamGenClone.Domain.RolePlay.Drama.Cel;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// EMERGENT-SELECTION (2026-11-23, THEME-MODEL §1 principle 3): one theme's spark formula as two CEL readings and their
/// product. A spark's probability is the WIFE score multiplied by the HUSBAND score, so neither side alone can produce a
/// theme: her exhibitionism with no inattention, or his inattention with no exhibitionism, is a zero.
/// <para>
/// <b>Why CEL and not arithmetic in code.</b> The operator asked for the exact expression ("Report the exact CEL"). Writing
/// the two halves as catalog-style CEL strings means the formula the journal prints is the formula that was evaluated,
/// the whole expression is visible in one line, and a test can pin it verbatim. The engine only multiplies the two scores
/// and clamps the result (see <see cref="ThemeIgnition.Probability"/>).
/// </para>
/// <para>
/// <b>Every family is final.</b> THEME-MODEL MIGRATION (2026-11-24) held the model's NINE themes; the operator ruling of
/// 2026-12-06 restores <c>brief-disappearance</c> as its own theme (the private-space rendezvous), so the table holds the
/// model's NINE plus that family. The two legacy families that were never themes have no formula at all —
/// <c>public-discovery</c> is the branch and <c>public-facade-exhibition</c> was the deleted combo — so the pool is every
/// bundle, and a family absent from the session's tendency list is still tested (the empty list changes the probability
/// by the small nudge only).
/// </para>
/// </summary>
/// <param name="Family">The <c>theme:&lt;family&gt;</c> family the formula belongs to.</param>
/// <param name="WifeCel">The wife's half, a CEL number in 0..1, evaluated with the roles bound.</param>
/// <param name="HusbandCel">The husband's half, a CEL number in 0..1, evaluated with the roles bound. Presence is part of
/// this expression: an absent husband scores 0, because the theme cannot exist without him.</param>
/// <param name="Provisional">True while the formula is a slice placeholder; false once the family's own slice lands.</param>
/// <param name="Note">What the formula implements and which slice owns it.</param>
/// <param name="ReadsOther">
/// True when a half reads <c>agent(other)</c> — theme 5's "a skilled lover" is the first. The ignition pass requires the
/// other man to be bound before it evaluates such a half, so a spark whose cast lacks him scores 0 instead of throwing.
/// </param>
public sealed record SparkFormula(
    string Family,
    string WifeCel,
    string HusbandCel,
    bool Provisional,
    string Note,
    bool ReadsOther = false,
    /// <summary>
    /// MULTIPLE OTHER MEN (2026-11-23): true when a half reads the SECOND pool slot (<c>agent(other2)</c> or a dyad
    /// between the two men). The ignition pass then needs two distinct suitors bound, so a competition spark on a
    /// one-other-man cast scores 0 instead of throwing.
    /// </summary>
    bool ReadsSecondOther = false,
    /// <summary>
    /// SPARK CALIBRATION (2026-11-24): the family's multiplicative prior in the calibrated probability,
    /// <c>p = clamp(Prior * SparkProductScale * W * H * nudge, 0, ceiling)</c>. It is a family-level scale, not a
    /// cast reading and not a tendency: it compensates for a family whose terms are flat or zero at genesis (the
    /// affair's lying/suspicion history, the exhibitionism/facade overlap), and it is why the matrix's intended
    /// family clears the catch threshold without any session knowing the theme in advance. 1 is the neutral prior.
    /// </summary>
    decimal Prior = 1m)
{
    /// <summary>The wife's score on this spark for the state and the beat's role bindings.</summary>
    public decimal WifeScore(ICelState view, IReadOnlyDictionary<string, object> bindings)
        => SparkFormulas.Evaluate(Family, nameof(WifeCel), WifeCel, view, bindings);

    /// <summary>The husband's score on this spark for the state and the beat's role bindings.</summary>
    public decimal HusbandScore(ICelState view, IReadOnlyDictionary<string, object> bindings)
        => SparkFormulas.Evaluate(Family, nameof(HusbandCel), HusbandCel, view, bindings);
}

/// <summary>
/// The per-family spark formula table (THEME-MODEL §1 principle 3, §2; EMERGENT-SELECTION slice 1, 2026-11-23).
/// <para>
/// <b>The product is the rule.</b> <see cref="ThemeIgnition.Probability"/> computes
/// <c>clamp(SparkProductScale * W * H * (1 + SparkTendencyNudge * T), 0, SparkProbabilityCeiling)</c>. With W or H at zero
/// the probability is exactly zero, whatever the tendency list says — the tendency is a nudge of at most ±15% on the
/// product, never an enabler.
/// </para>
/// <para>
/// <b>Theme 1, Exhibitionism (final for this slice).</b>
/// <list type="bullet">
/// <item>wife = <c>clamp(0.40·exhibitionism/100 + 0.35·thrill/100 + 0.25·selfRegard/100, 0, 1)</c> — the model's
/// "exhibitionism, thrill, self-regard".</item>
/// <item>husband = <c>present(husband) ? clamp(1 - attentiveness/100, 0, 1) : 0</c> — the model's "inattention — present,
/// not looking". The presence term is part of the husband half, so an absent husband is zero rather than a separate gate
/// that would let a tendency-only spark through.</item>
/// </list>
/// </para>
/// <para>
/// <b>Calibration (SPARK CALIBRATION, 2026-11-24).</b> The deterministic matrix
/// (<c>ThemeCalibrationMatrixTests</c>) ranked the wrong family top on five measured casts. The fix is three things and
/// nothing else: (1) the per-theme TERM WEIGHTS below (whose signature dimension dominates each wife half), (2) one
/// dimension substitution in Awakening (guilt for receptivity — a devoted wife cannot rank on a formula whose every term
/// rises with the uninhibited wife) and one MAX in Competition (the model's "unawareness OR amusement"), and (3) a
/// per-family <see cref="SparkFormula.Prior"/> that scales the probability. The expression is still the product of the
/// two halves and the small tendency nudge: <c>p = clamp(Prior * SparkProductScale * W * H * (1 + 0.15*T), 0, ceiling)</c>.
/// A prior is a FAMILY scale, never a cast reading: it cannot resurrect a zero half, and an empty tendency list is still
/// factor 1. The matrix's assertions pin every intended family at rank 1-2 and above the catch threshold, the control
/// below it, and no family above 0.70.
/// </para>
/// <para>
/// <b>The nine.</b> Each formula is the model's two sides for the theme, expressed with the dimensions the pack owns. The
/// one exception the model names — Awakening, where his neglect is the CAUSE — is still written as a product because the
/// husband's half is the cause term; the awakening acts prove that he then becomes irrelevant (none of them reads him).
/// </para>
/// </summary>
public static class SparkFormulas
{
    /// <summary>THEME-MODEL theme 1: Exhibitionism.</summary>
    public const string Exhibitionism = "exhibitionism";

    /// <summary>THEME-MODEL theme 8: Competition — two or more suitors courting her, none chosen.</summary>
    public const string Competition = "competition";

    /// <summary>THEME-MODEL theme 9: The Collection — she has more than one lover and juggles them.</summary>
    public const string Collection = "collection";

    private const string Inattention = "(present(husband) ? clamp(1 - agent(husband).disposition.attentiveness / 100, 0, 1) : 0)";

    /// <summary>
    /// The table, in THEME-MODEL's nine-theme order. The nine shipped families are all present — one formula per theme —
    /// and a family the pack can ignite always has one.
    /// </summary>
    private static readonly IReadOnlyList<SparkFormula> Table =
    [
        new(
            Exhibitionism,
            "clamp(0.50 * agent(wife).disposition.exhibitionism / 100"
            + " + 0.30 * agent(wife).affect.thrill / 100"
            + " + 0.20 * agent(wife).disposition.selfRegard / 100, 0, 1)",
            Inattention,
            Provisional: false,
            Note: "THEME-MODEL theme 1, complete: her exhibitionism/thrill/self-regard x his inattention while present.",
            Prior: 1.20m),

        // THEME-MODEL theme 2: Under his nose. Wife = nerve, thrill, appetite for danger; husband = presence without
        // attention. AUDITED AND FINAL (UNDER-HIS-NOSE, 2026-11-23): the provisional formula already read the model's
        // three wife terms with the pack's closest dimensions — `boundaryFirmness` inverted is the nerve reading (what she
        // will risk), `affect.thrill` the thrill, and `riskTolerance` the appetite for danger — and the husband's half is
        // presence multiplied by inattention (`attentiveness` is the "whether he notices at all" reading of THEME-MODEL
        // §2b). The model supplies no numeric weights, so none were invented: the 45/35/20 split puts the weight on the
        // nerve term (it is the theme's defining number) and the audit changed no term. The one correction is the status:
        // the placeholder is now the family's own formula. The exact CEL is pinned by ThemeIgnitionTests.
        new(
            "public-facade",
            "clamp(0.40 * (100 - agent(wife).disposition.boundaryFirmness) / 100"
            + " + 0.35 * agent(wife).affect.thrill / 100"
            + " + 0.25 * agent(wife).disposition.riskTolerance / 100, 0, 1)",
            Inattention,
            Provisional: false,
            Note: "THEME-MODEL theme 2, complete: her nerve (boundaryFirmness inverted) / thrill / appetite for danger "
                + "(riskTolerance) x his presence without attention (attentiveness inverted while present).",
            Prior: 0.70m),

        // Brief disappearance (operator ruling 2026-12-06): its own theme — the private-space rendezvous. The couple
        // slips away from the party to a private room while the husband stays at the party; the acts are the slip-away,
        // the return, the lie and the mark. Wife = nerve/thrill/manipulativeness (the legacy brief-disappearance formula);
        // husband = presence and inattention (a party he is not watching).
        new(
            "brief-disappearance",
            "clamp(0.45 * (100 - agent(wife).disposition.boundaryFirmness) / 100"
            + " + 0.30 * agent(wife).affect.thrill / 100"
            + " + 0.25 * agent(wife).disposition.manipulativeness / 100, 0, 1)",
            "(present(husband) ? clamp(0.25 + 0.75 * (1 - agent(husband).disposition.attentiveness / 100), 0, 1) : 0)",
            Provisional: false,
            Note: "Brief disappearance (the private-space rendezvous): her nerve / thrill / manipulativeness x his "
                + "presence and inattention (the party, not the room).",
            Prior: 1.00m),

        // THEME-MODEL theme 3: The Affair. Wife = appetite + willingness to lie, and the habit of it; husband = his
        // absence or his inattention, and his suspicion if it grows. AUDITED AND FINAL (THE AFFAIR, 2026-11-23).
        //
        // The provisional formula was the brief-disappearance family's (nerve/thrill/manipulativeness x an attenuated
        // presence reading) and it was provisional for the reason the model gives: theme 3 is not "she slips away", it
        // is "they have done it before — prior intimacy, a routine, an excuse that already works". The family the theme
        // is built on is `affair`, and its two sides are:
        //   * appetite — `need.sexual`, the model's "appetite" read as the pack's sexual appetite (the same word themes
        //     1/2/6/7 read as `affect.thrill`; here appetite for HIM, not for the risk, so the need is the honest number),
        //   * willingness to lie — `disposition.manipulativeness`,
        //   * the HABIT of it — `count(fact('lied', {a: wife, b: husband})) / 2`, capped at 1: every lie she has already
        //     told him is practice. A fact, not a dimension, because "the habit of it" is a history and the pack keeps
        //     histories in facts.
        // His half:
        //   * absence — the pack does not record it as a state; its readable form is the man who is not attending
        //     (`attentiveness` inverted), which is also the body of the model's "or his inattention",
        //   * his suspicion — `affect.jealousy` (the affect, not the disposition: this is tonight's suspicion, not the
        //     kind of man he is) — and
        //   * the suspicion the night has grown — `count(fact('suspected', {a: husband, b: wife})) / 3`, capped at 1. It
        //     is the one term that MOVES during the night, and it is the model's "and his suspicion if it grows".
        // No `present(husband)` guard: the Affair's husband may be away (THEME-MODEL §2b, the two lives she is leading), so his half
        // is read wherever he is.
        new(
            "affair",
            "clamp(0.45 * agent(wife).need.sexual / 100"
            + " + 0.35 * agent(wife).disposition.manipulativeness / 100"
            + " + 0.20 * min(count(fact('lied', {a: wife, b: husband})) / 2, 1), 0, 1)",
            "clamp(0.55 * (1 - agent(husband).disposition.attentiveness / 100)"
            + " + 0.25 * agent(husband).affect.jealousy / 100"
            + " + 0.20 * min(count(fact('suspected', {a: husband, b: wife})) / 3, 1), 0, 1)",
            Provisional: false,
            Note: "THEME-MODEL theme 3, complete: her appetite / willingness to lie / the habit of lying x his "
                + "inattention / his suspicion / the suspicion the night has accumulated. No presence guard: absence is "
                + "a mode of the affair.",
            Prior: 1.85m),

        // THEME-MODEL theme 4: The Fling. Wife = freedom, novelty, disinhibition; husband = "present, absent, or
        // indifferent — he isn't what makes it possible". AUDITED AND FINAL (THE FLING, 2026-11-23).
        //   * freedom — `disposition.riskTolerance` (she is free to take it),
        //   * novelty — `need.novelty` (this man has never been hers),
        //   * disinhibition — `disposition.impulseControl` inverted (what stops her holding back).
        // His half is the ONLY fuel that does not read `present(husband)`: an absent husband is the strongest form of a
        // man who is not watching, so absence scores like inattention instead of zero. That is the model's own husband
        // component ("present, absent, or indifferent — he isn't what makes it possible") and the operator's correction
        // ("at a party he is occupied, looking the other way, or not there yet"). A man who is both attentive and jealous
        // still scores 0: the fling cannot happen in front of him, and that is the wife-half-times-husband-half rule.
        new(
            "fling",
            "clamp(0.40 * agent(wife).need.novelty / 100"
            + " + 0.30 * agent(wife).disposition.riskTolerance / 100"
            + " + 0.30 * (100 - agent(wife).disposition.impulseControl) / 100, 0, 1)",
            "(0.85 * (1 - agent(husband).disposition.attentiveness / 100)"
            + " + 0.15 * (1 - agent(husband).affect.jealousy / 100))",
            Provisional: false,
            Note: "THEME-MODEL theme 4, complete: her freedom / novelty / disinhibition x his not-watching (inattention "
                + "and indifference; absence is the strongest form of it, so there is no presence guard).",
            Prior: 1.00m),

        // THEME-MODEL theme 5: Awakening. Wife = receptivity + a skilled lover, then SELF-REINFORCING; husband = neglect as
        // the CAUSE. AUDITED AND FINAL (AWAKENING COMPLETE, 2026-11-23). The provisional formula read
        // receptivity/boundaryFirmness/thrill, which is a "willing to cross" reading, not the model's: awakening is not a
        // risk taken, it is a transformation caused by good sex. The final wife half reads the four numbers the model's
        // sentence names or implies:
        //   * receptivity — she is open to it (unchanged, the model's first word),
        //   * the lover's SKILL — the mean of his `sex.oralSkill` and `sex.sexualConfidence`, the two body/technique
        //     numbers genesis projects for every man. This is what "a skilled lover" can mean in this pack: the skill is
        //     not a preset label (om.experienced is a personality region), so a term on the preset name would be a brand,
        //     and the technique attributes are the pack's own reading of it.
        //   * (100 - standards) — the SELF-REINFORCING term: as the drift lowers her selectivity, the next night's spark
        //     is more likely, which is how one good lover becomes the next one.
        //   * need.climax — "then self-reinforcing": a woman who needs her own orgasm more is closer to taking one.
        // The husband's half is neglect, and it reads it where the engine records it: his INATTENTION while present and the
        // neglect deficit SHE has accumulated (`need.attentionDeficit`, the NEGLECT-CRACK accumulator). The model says his
        // component is the cause and he then becomes irrelevant; the wife-reawakening acts prove that second half — none of
        // them reads him at all. The husband's half keeps `present(husband)` because neglect needs him there to be neglect
        // (the pack's own spark precondition also requires him present), and a sanctioned/humiliation gate is NOT added:
        // theme 5 is not theme 6 or 7, and his wants are not its cause.
        // SPARK CALIBRATION (2026-11-24): the first wife term is her GUILT, not her receptivity. The measured matrix
        // showed the old receptivity term ranked a drifting or uninhibited wife ABOVE the devoted wife on the awakening
        // spark (every existing term — receptivity, (100 - standards), need.climax — rises with the uninhibited wife, and
        // the lover's skill is a constant), so the devoted archetype could never rank on its own theme by any weighting.
        // Guilt is the good wife's resistance: the wall the skilled lover breaks through. It is high for the devoted
        // wife (92.5) and low for the uninhibited one (5), and it is the model's "a good wife crosses" read in the pack's
        // numbers. The lover's skill, the loosening standards and her need stay the other three terms.
        new(
            "wife-reawakening",
            "clamp(0.40 * agent(wife).disposition.guiltProneness / 100"
            + " + 0.20 * (agent(other).sex.oralSkill + agent(other).sex.sexualConfidence) / 200"
            + " + 0.20 * (100 - agent(wife).disposition.standards) / 100"
            + " + 0.20 * agent(wife).need.climax / 100, 0, 1)",
            "(present(husband) ? clamp(0.85 * (1 - agent(husband).disposition.attentiveness / 100)"
            + " + 0.15 * agent(wife).need.attentionDeficit / 100, 0, 1) : 0)",
            Provisional: false,
            Note: "THEME-MODEL theme 5, complete: her guilt (the wall the lover breaks through) / the lover's skill / her "
                + "loosening standards / her need to come x his neglect (inattention + her accumulated neglect deficit), "
                + "while he is present. The self-reinforcing term is (100 - standards): the drift makes the next spark "
                + "likelier. CALIBRATED (2026-11-24): the receptivity term became guilt so the devoted wife ranks on her "
                + "own theme; the prior is 0.82 so the same wife does not outrank every other cast.",
            ReadsOther: true,
            Prior: 0.82m),

        // THEME-MODEL theme 6: Stag. Wife = openness, trust, appetite; husband = compersion + encouragement.
        // AUDITED AND FINAL (STAG COMPLETE, 2026-11-23). The provisional formula read receptivity/thrill/self-regard; the
        // audit against THEME-MODEL §2 #6 and §2b replaces the third term and the reading, not the shape:
        //   * openness   = disposition.receptivity (what she is open to tonight),
        //   * trust      = dyad(wife, husband).love — the marriage dyad's own number. The model's word is trust, and the
        //                  pack has a `trust` dimension, but for the COUPLE dyad genesis seeds `love` (from the marriage
        //                  preset) and leaves `trust` at 0 in every session, so a trust term would be a constant zero and
        //                  not "what the pack actually has". Love is the seeded reading of the same side of the marriage:
        //                  she can do this because of what is between them.
        //   * appetite   = affect.thrill.
        // The husband's half is the model's compersion + encouragement unchanged (the provisional terms were already
        // right). Humiliation is NOT a term here — that is theme 7's half, and the acts enforce the boundary instead.
        new(
            "stag-vixen",
            "clamp(0.15 * dyad(wife, husband).love / 100"
            + " + 0.45 * agent(wife).disposition.receptivity / 100"
            + " + 0.40 * agent(wife).affect.thrill / 100, 0, 1)",
            "(present(husband) ? clamp(0.70 * agent(husband).disposition.compersion / 100"
            + " + 0.30 * agent(husband).disposition.encouragement / 100, 0, 1) : 0)",
            Provisional: false,
            Note: "THEME-MODEL theme 6, complete: her openness (receptivity) / the marriage's love / appetite (thrill) x his "
                + "compersion + encouragement. CALIBRATED (2026-11-24): the marriage love term is 0.15, not 0.40 — it is a "
                + "near-constant across the six marriage presets and made a devoted wife in a warm marriage look like a "
                + "stag wife; her receptivity and his compersion are the discriminators. Prior 0.77 keeps the control's "
                + "warm, attentive couple below the catch threshold.",
            Prior: 0.77m),

        // THEME-MODEL theme 7: Cuckold. Wife = assertiveness/coldness/appetite for power; husband = humiliation desire.
        // AUDITED AND FINAL (CUCKOLD COMPLETE, 2026-11-23). The provisional formula's wife half was already the model's
        // three terms read with the pack's numbers — assertiveness, coldness (warmth inverted) and appetite (thrill) — and
        // the audit changed no wife term. The husband half had a second term the model does not give theme 7:
        // `(1 - attentiveness)`, which is theme 1's and theme 2's "whether he notices at all", not humiliation. A husband
        // who merely looks away would have scored as a humiliated one. Theme 7's husband component is humiliation desire
        // and nothing else, so the half is exactly `humiliation / 100` while he is present. The dominance boundary between
        // themes 6 and 7 (stag requires humiliation < compersion, cuckold humiliation >= compersion) is NOT a term of
        // this spark: the model's two sides stay pure, and the boundary is enforced by the arc gate (ThemeArc's dominance
        // clause) and by every act's own gate.
        new(
            "threesome-exclusion",
            "clamp(0.50 * agent(wife).disposition.assertiveness / 100"
            + " + 0.30 * (100 - agent(wife).disposition.warmth) / 100"
            + " + 0.20 * agent(wife).affect.thrill / 100, 0, 1)",
            "(present(husband) ? clamp(agent(husband).disposition.humiliation / 100, 0, 1) : 0)",
            Provisional: false,
            Note: "THEME-MODEL theme 7, complete: her assertiveness / coldness / appetite (thrill) x his humiliation "
                + "desire, while he is present. Prior 0.95: cuckold already outranks its field; the prior only keeps it "
                + "below a guaranteed pick.",
            Prior: 0.95m),

        // THEME-MODEL theme 8: Competition. THEME-MODEL §2 #8 and §4: two or three men courting her at once — she has not
        // chosen. Her side is appetite, attention need and INDECISION; his side is unawareness or amusement (a husband who
        // notices and is jealous may intervene, but that is a state reading, not the theme's fuel).
        //   * appetite     — need.sexual (she wants one of them),
        //   * attention    — need.attention (being courted is the point),
        //   * indecision   — how CLOSE the two suitors' attractions are to her: 1 when they are equal, 0 when one is 50+
        //                    points ahead. It is computed from the two dyads, which is why the spark needs BOTH men bound.
        // His half is presence x (inattention + amusement): the husband present and not attending, or present and pleased
        // by the chase. No absence guard: the theme must be possible with him in the house, and the operator's rule is
        // that it must not depend on him being away.
        new(
            "competition",
            "clamp(0.30 * agent(wife).need.sexual / 100"
            + " + 0.20 * agent(wife).need.attention / 100"
            + " + 0.25 * (1 - min(abs(dyad(wife, other).attraction - dyad(wife, other2).attraction) / 50, 1))"
            + " + 0.15 * agent(wife).disposition.boundaryFirmness / 100"
            + " + 0.10 * agent(wife).drive.pursuit / 100, 0, 1)",
            "(present(husband) ? clamp(max(0.95 * (1 - agent(husband).disposition.attentiveness / 100),"
            + " 0.45 * agent(husband).disposition.compersion / 100), 0, 1) : 0)",
            Provisional: false,
            Note: "THEME-MODEL theme 8, complete: her appetite / attention need / indecision (the two suitors' attractions "
                + "close together) / the boundary she keeps them at / her own pursuit x his unawareness or amusement while "
                + "present. Needs both other men bound. CALIBRATED (2026-11-24): the wife half is 0.30/0.20/0.25/0.15/0.10 "
                + "with `boundaryFirmness` and `drive.pursuit` replacing part of the flat appetite/attention terms, because "
                + "the curious two-suitor cast's p must clear the catch bar while the reserved/awakening/affair casts keep "
                + "their intended rank 1; prior 0.72. The husband half remains a MAX (the model's 'unawareness OR "
                + "amusement'), not a sum; a sum let an oblivious husband's tiny compersion drag the theme below every "
                + "concealment family.",
            ReadsOther: true,
            ReadsSecondOther: true,
            Prior: 0.72m),

        // THEME-MODEL theme 9: The Collection. THEME-MODEL §2 #9: she has more than one lover and juggles them; the spark's
        // two sides are her APPETITE, NERVE and ORGANISATIONAL COLDNESS, and the husband's UNAWARENESS or HELPLESS
        // KNOWLEDGE (he knows and cannot stop it). The formula is the model's two sides read with the pack's numbers:
        //   * appetite      — need.sexual (she wants more than one),
        //   * nerve         — boundaryFirmness inverted (what she will risk; the same reading theme 2 uses),
        //   * coldness      — disposition.manipulativeness (the organisational half: she can keep two lives separate),
        //   * his unawareness — attentiveness inverted while present (the classic oblivious husband),
        //   * his helplessness — assertiveness inverted while present (he has noticed and cannot stop it).
        // The two husband terms are a MAX, not a sum: "unaware" and "knows and cannot stop it" are alternatives of the
        // same side, and summing them would let a husband who is neither score like one who is both. It reads BOTH pool
        // slots (the two lovers), so a one-suitor cast scores zero — level proof (f).
        new(
            Collection,
            "clamp(0.40 * agent(wife).need.sexual / 100"
            + " + 0.30 * (100 - agent(wife).disposition.boundaryFirmness) / 100"
            + " + 0.30 * agent(wife).disposition.manipulativeness / 100, 0, 1)",
            "(present(husband) ? clamp(max(0.55 * (1 - agent(husband).disposition.attentiveness / 100),"
            + " 0.45 * (1 - agent(husband).disposition.assertiveness / 100)), 0, 1) : 0)",
            Provisional: false,
            Note: "THEME-MODEL theme 9, complete: her appetite (need.sexual) / nerve (boundaryFirmness inverted) / "
                + "organisational coldness (manipulativeness) x his unawareness or helpless knowledge while present. "
                + "Needs both other men bound.",
            ReadsOther: true,
            ReadsSecondOther: true,
            Prior: 0.95m),

        // THEME-MODEL MIGRATION (2026-11-24): the discovery family and the legacy composite are GONE from this table, not
        // replaced. Discovery is the branch where the husband finds out (THEME-MODEL §1 principle 4), so it is not a spark
        // at all; display + concealment in one night is themes 1 and 2, so the composite was deleted rather than kept as a
        // third thing. The nine formulas above are every family the pack can ignite.
    ];

    /// <summary>The formula a family that is not in the table falls back to: a generic her-attention x his-inattention
    /// placeholder, still a product of both sides. It keeps an unknown family from being a zero or an exception.</summary>
    public static readonly SparkFormula Generic = new(
        "generic",
        "clamp(agent(wife).need.attention / 100, 0, 1)",
        Inattention,
        Provisional: true,
        Note: "PROVISIONAL generic fallback for a family with no table entry: her attention x his inattention.");

    /// <summary>
    /// The parsed form of every spark expression this static helper has seen. It is CONCURRENT because a selection is not
    /// the only caller in the process: the Web app plays sessions side by side, and the whole test suite runs in
    /// parallel, so two beats can reach this cache at once. A plain Dictionary here was measured corrupting itself
    /// ("Operations that change non-concurrent collections must have exclusive access", 2026-11-25) and aborting a
    /// selection with an InvalidOperationException in the middle of a night.
    /// </summary>
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, CelExpression> Parsed =
        new(StringComparer.Ordinal);

    private static readonly IReadOnlyDictionary<string, SparkFormula> ByFamily = BuildByFamily();

    /// <summary>Every formula this slice implements, ordinal by family (the report and the tests read it).</summary>
    public static IReadOnlyList<SparkFormula> All
    {
        get
        {
            var families = new List<string>(ByFamily.Keys);
            families.Sort(StringComparer.Ordinal);
            var formulas = new List<SparkFormula>(families.Count);
            foreach (var family in families)
            {
                formulas.Add(ByFamily[family]);
            }

            return formulas;
        }
    }

    /// <summary>The formula for a family, or the generic product fallback for a family the table does not name.</summary>
    public static SparkFormula For(string? family)
        => family is not null && ByFamily.TryGetValue(family, out var formula) ? formula : Generic;

    /// <summary>
    /// Evaluates one formula half against the beat's state and role bindings. The result must be numeric; valid numbers
    /// are clamped to 0..1. Missing state and malformed expressions are not swallowed.
    /// </summary>
    internal static decimal Evaluate(
        string family, string field, string cel, ICelState view, IReadOnlyDictionary<string, object> bindings)
    {
        var expression = Parsed.GetOrAdd(cel, CelParser.Parse);

        var value = CelEvaluator.Evaluate(expression, view, bindings);
        if (value is not decimal number)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"spark formula family '{family}' field '{field}' expression '{cel}' must return a number, " +
                $"but returned '{(value is null ? "null" : value.GetType().Name)}'.");
        }

        if (number < 0m)
        {
            return 0m;
        }

        return number > 1m ? 1m : number;
    }

    private static IReadOnlyDictionary<string, SparkFormula> BuildByFamily()
    {
        var byFamily = new SortedDictionary<string, SparkFormula>(StringComparer.Ordinal);
        foreach (var formula in Table)
        {
            if (!byFamily.TryAdd(formula.Family, formula))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"spark formula: family '{formula.Family}' is registered twice.");
            }
        }

        return byFamily;
    }
}
