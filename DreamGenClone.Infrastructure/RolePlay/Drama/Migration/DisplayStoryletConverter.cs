using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// The display acts (2026-11-21; Slice 1 rework 2026-12-15): Exhibitionism's focus beats, and the <c>displayed</c> fact
/// they write.
/// <para>
/// <b>The fact.</b> <c>displayed(a=wife, b=other, what=&lt;act&gt;, deniability=&lt;plain|deniable|unmistakable&gt;,
/// aim=&lt;direct|incidental&gt;)</c> is written on the <b>Private</b> channel and names exactly the wife and the OTHER
/// MAN. It is the wife's offer to him, not a blindness claim: the husband's side is a separate display witness decision
/// (perception, knowledge, response) resolved by <c>DisplayWitness</c>. The display no longer encodes "the husband must
/// not see it" as a universal rule; the Private channel only keeps the <c>displayed</c> fact itself out of his history.
/// </para>
/// <para>
/// <b>The state chain.</b> Deniability is not a phase or a counter: each act's precondition reads the earlier acts'
/// committed <c>displayed</c> facts. A <c>plain</c> act can be the first; a <c>deniable</c> act needs a plain display
/// first; an <c>unmistakable</c> act needs a deniable one. Every act also refuses to repeat its own <c>what</c>, so the
/// chain is monotone across the night. The facts are the whole record — no stage variable exists.
/// </para>
/// <para>
/// <b>The entry acts (2026-11-22 night; Slice 1 2026-12-15).</b> The two <c>plain</c> acts are the family's ENTRY acts,
/// and their whole gate is state: the wife and the other man are present and co-located (the husband is not required for
/// these sixteen rows), the place is private enough or they are concealed, and SHE is in the band that makes an
/// exhibition plausible — <c>disposition.exhibitionism &gt;= 40</c> or <c>affect.thrill &gt;= 45</c>. No prior
/// <c>displayed</c> fact is read, so the first display can fire from a standing start; every later act reads an earlier
/// deniability fact (the chain above) and cannot precede it. The numbers exist because the measured live night drew the
/// same beats for every preset: without a her-side threshold an entry act is equally eligible for a reserved wife and an
/// exhibitionist, so the preset never showed. Genesis seeds <c>affect.thrill</c> at 30, which is why the alternative floor
/// is 45 rather than 30 — a 30 floor would let every preset through on the opening beat and the gate would be decorative.
/// </para>
/// <para>
/// <b>The three knowledge variants (EXHIBITIONISM COMPLETE, 2026-11-23; Slice 1 2026-12-15).</b> THEME-MODEL §2b names
/// the combination that changes an exhibition: a husband who is unaware, one who pretends not to know, and one who knows
/// while she does not know he knows. These three rows are the only display rows that require the husband, because he is
/// their premise: <c>display.unaware</c> (<c>attentiveness &lt;= 39</c>), <c>display.pretends</c> (<c>hides-knows</c>
/// present, or an attentive husband — <c>attentiveness &gt;= 40</c>) and <c>display.knows-she-does-not</c>
/// (<c>knows-she-does-not</c> present; she performs for an audience of one she does not know is there). The response
/// itself is resolved by <c>DisplayWitness</c>, not by a storylet <c>watched</c> effect or a covert action.
/// </para>
/// <para>
/// <b>Visual only.</b> Every act is a display aimed at one man; the effects carry no touch fact and the contract forbids
/// physical contact. The acts are promoted by <c>tendency.exhibitionism</c>'s +0.5 <c>theme:exhibitionism</c> weight
/// (the ordinary tag-sum bias), and they keep full interest inside an open scene while their theme is live because they
/// carry the family's <c>theme:</c> tag.
/// </para>
/// <para>
/// <b>The opposed registers (EROTIC-ARC PHASE 3, 2026-12-02 — EROTIC-ARC-PLAN §4 Phase 3, §8 D1, §9.1/§9.2).</b> All
/// twelve acts priced the same dim (<c>wife.disposition.exhibitionism</c>), so HER character decided how likely a display
/// was and nothing decided <i>whether she meant it</i> — which is the erotic question every incidental display turns on.
/// Three pivots get their two opposed registers: <c>display.kneel</c> (the plain entry), <c>display.bend</c> and
/// <c>display.upskirt</c> (the incidental deniable stage, where "an accident" and "a dare" are the same movement):
/// </para>
/// <list type="bullet">
/// <item><c>.unaware</c> — she does not register what she is showing. Reads her INATTENTION (and the drink), not her
/// exhibitionism: the display is given without being aimed.</item>
/// <item><c>.daring</c> — she shows it to be seen. Reads her thrill and her self-regard: the display is aimed and
/// enjoyed.</item>
/// </list>
/// <para>
/// A register row keeps the base's act (<c>what</c>), deniability, aim, chain gate, band, roles and tags; it
/// differs in its own entry id, its own <c>interest</c> over dims disjoint from the base's and its sibling's, its own
/// contract clause naming the register, and one state delta. The pivot's repeat guards are generated from this table, so
/// the base and its registers are ALTERNATIVES for the same moment: once any of them has committed <c>displayed</c> for
/// this display, the pivot is closed for the night.
/// </para>
/// </summary>
public static class DisplayStoryletConverter
{
    internal const string FactTypeId = "displayed";

    private const string Wife = "wife";
    private const string Other = "other";
    private const string Husband = "husband";

    /// <summary>The tag every display act carries, so the exhibitionism bundle promotes it.</summary>
    internal const string ExhibitionTag = "theme:exhibitionism";

    /// <summary>The tag that marks a focus act (not a theme stage entry).</summary>
    internal const string DisplayTag = "content:display";

    /// <summary>Slice 1: every generated display row participates in the display witness/response seam.</summary>
    internal const string WitnessTag = "display:witness";

    internal const string KnowledgeUnawareTag = "display:knowledge-unaware";
    internal const string KnowledgePretendsTag = "display:knowledge-pretends";
    internal const string KnowledgeKnowsSheDoesNotTag = "display:knowledge-knows-she-does-not";
    internal const string ExplicitNudityTag = "display:explicit-nudity";

    /// <summary>The deniability values, in the order the chain climbs.</summary>
    internal const string Plain = "plain";
    internal const string Deniable = "deniable";
    internal const string Unmistakable = "unmistakable";

    /// <summary>The aim values: shown to him on purpose, or a display he happens to be able to see.</summary>
    internal const string Direct = "direct";
    internal const string Incidental = "incidental";

    /// <summary>
    /// The entry acts' state band: an exhibition needs the place private enough (or the pair covered) AND her in a state
    /// that makes showing him plausible. <see cref="EntryExhibitionismFloor"/> is the preset-facing number (the
    /// exhibitionist / swinger / uninhibited presets seed 60-100); <see cref="EntryThrillFloor"/> is the slower path for a
    /// wife who was not authored exhibitionist — genesis seeds thrill at 30, so 45 is crossed only after the night has
    /// already thrilled her. Both numbers are reported in the decisions record with the preset ranges they select.
    /// </summary>
    internal const decimal EntryExhibitionismFloor = 40m;

    internal const decimal EntryThrillFloor = 45m;

    /// <summary>The cover/privacy floor every display act shares (state, not furniture).</summary>
    internal const decimal PrivacyFloor = 20m;

    internal const decimal ConcealmentFloor = 20m;

    /// <summary>
    /// The husband-side split of ONE axis (D-032, 2026-11-28): <c>display.unaware</c> reads his INATTENTION
    /// (<c>attentiveness &lt;= 39</c>) and <c>display.pretends</c> reads his ATTENTION (<c>attentiveness &gt;= 40</c>).
    /// The two rows are complements, so a husband can never be both "he did not see it" and "he saw it and gave no
    /// sign" on the same beat, and the attentive husband can pretend the FIRST time he sees — before any knowledge fact
    /// exists. The arm is carried at this converter because it was hand-edited into the generated entry once and then
    /// regenerated away (commit 671450d3; the D-149 pattern).
    /// </summary>
    internal const decimal AttentiveHusbandFloor = 40m;

    /// <summary>
    /// The <c>unaware</c> register's interest (EROTIC-ARC PHASE 3): the display is given without being registered. The
    /// top-weighted dim is her INATTENTION (negated, so the less she is attending the likelier the row), then the drink;
    /// the base's own exhibitionism, the other man's arousal and the pair's concealment stay as low terms so the row is
    /// still the promoted display act and still reads whether he is in a position to see it.
    /// </summary>
    internal const string UnawareInterest =
        "clamp(4 + 24 * (1 - agent(wife).disposition.attentiveness / 100)"
        + " + 14 * (agent(wife).affect.intoxication / 100)"
        + " + 8 * (agent(wife).disposition.exhibitionism / 100)"
        + " + 6 * (agent(other).affect.arousal / 100)"
        + " + 4 * (dyad(wife, other).concealment / 100), 0, 44)";

    /// <summary>
    /// The <c>daring</c> register's interest: the display is aimed and enjoyed. The top-weighted dim is her thrill, then
    /// her self-regard — §9.1's <c>daring</c> ("done to see what it provokes") read on her.
    /// </summary>
    internal const string DaringInterest =
        "clamp(4 + 24 * (agent(wife).affect.thrill / 100)"
        + " + 16 * (agent(wife).disposition.selfRegard / 100)"
        + " + 8 * (agent(wife).disposition.exhibitionism / 100)"
        + " + 6 * (agent(other).affect.arousal / 100)"
        + " + 4 * (dyad(wife, other).concealment / 100), 0, 44)";

    /// <summary>
    /// The upskirt chain's top rung: the bare pussy she prepared for. The top-weighted dim is her self-regard (the
    /// decision to take the panties off before the beat), then her thrill, his arousal and the cover. It is disjoint from
    /// the base's exhibitionism, the unaware row's inattention and the daring row's thrill.
    /// </summary>
    internal const string ShowPussyInterest =
        "clamp(4 + 28 * (agent(wife).disposition.selfRegard / 100)"
        + " + 14 * (agent(wife).affect.thrill / 100)"
        + " + 8 * (agent(wife).disposition.exhibitionism / 100)"
        + " + 12 * (agent(other).affect.arousal / 100)"
        + " + 8 * (dyad(wife, other).concealment / 100), 0, 44)";

    /// <param name="ExtraGate">A knowledge/state term the act adds to the shared precondition. The three knowledge
    /// variants use it for the husband's side of the display: the unaware variant reads his inattention, the pretends
    /// variant reads <c>(hides-knows OR attentiveness &gt;= 40)</c> — the recorded knowledge or the attentive first
    /// sighting — and the knows-she-does-not variant reads the coupling fact.</param>
    /// <param name="RequiresHusband">True only for the three explicit knowledge situations (unaware / pretends /
    /// knows-she-does-not). The other sixteen rows are legal without him and carry no husband role.</param>
    /// <param name="KnowledgeTag">The display-owned knowledge-mode tag the witness seam reads. Null for the sixteen
    /// rows that resolve from the live state.</param>
    /// <param name="ExplicitNudity">True for the rows that show bare breasts, ass or genitals. The CEL precondition
    /// carries the display-owned visible-audience predicate; this is not the encounter exposure policy.</param>
    /// <param name="Register">EROTIC-ARC PHASE 3: the register this row names, or null for the pivot's base row. The
    /// register is the row's OWN id suffix (<c>display.bend.unaware</c>) and the <c>what</c> its <c>displayed</c> fact
    /// records, so a night's facts say HOW the display was given.</param>
    /// <param name="Interest">The register's own interest expression (null: the family formula every base act uses). Its
    /// top-weighted dimension must be disjoint from the base's and its sibling's — <c>SiblingInterestLintTests</c>.</param>
    /// <param name="ExtraEffects">The register's own state delta, appended to the base act's effects.</param>
    internal sealed record DisplayActSpec(
        string Act,
        string Title,
        string Deniability,
        string Aim,
        string Description,
        string MustInclude,
        IReadOnlyList<string> ExtraThemeTags,
        string? ExtraGate = null,
        bool RequiresHusband = false,
        string? KnowledgeTag = null,
        bool ExplicitNudity = false,
        string? Register = null,
        string? Interest = null,
        IReadOnlyList<string>? ExtraEffects = null);

    /// <summary>
    /// The pack entry id of a row below <c>display.</c>: the act, plus the register when the row is a register variant
    /// (<c>kneel</c>, <c>kneel.unaware</c>). It is also the <c>what</c> the row's <c>displayed</c> fact records, so the
    /// committed fact names the register.
    /// </summary>
    internal static string EntryIdOf(DisplayActSpec spec)
        => spec.Register is null ? spec.Act : spec.Act + "." + spec.Register;

    /// <summary>
    /// The eighteen rows: the nine chain acts, the three knowledge variants (EXHIBITIONISM COMPLETE, 2026-11-23) and the
    /// six opposed-register rows of the three pivot displays (EROTIC-ARC PHASE 3, 2026-12-02). A register row repeats its
    /// base's <see cref="DisplayActSpec.Act"/>, so the pivot's guards and chain stage are shared. The order is the chain's
    /// documentary order (plain entry, deniable middle, unmistakable top), not a selection order: eligibility is the
    /// committed facts, never the list position.
    /// </summary>
    internal static readonly IReadOnlyList<DisplayActSpec> All =
    [
        new("kneel", "She kneels where he can look", Plain, Direct,
            "She kneels near the other man, near enough to be looked at, and lets him look: the neckline falls open "
            + "and shows him the tops of her breasts; the hem rides up the outside of her thigh, and she does not "
            + "pull either back. The register is plain — not a flash and not quite an accident: she never arranges the "
            + "view, and it could have been only the way she knelt.",
            "The register is plain: she kneels near him, near enough to be looked at, and lets him look — the "
            + "neckline falls open and shows him the tops of her breasts; the hem rides up the outside of her "
            + "thigh, so there is something concrete for him to look at, and she does not tug the top or the skirt back "
            + "into place. It could have been only the way she knelt, and it is aimed at him; no one touches anyone.",
            []),
        new("reach-up", "Reaching up, her top lifts", Plain, Incidental,
            "She reaches up for something and her top lifts, baring her midriff and the underside of her breasts to the "
            + "other man.",
            "She reaches up for something and her top lifts, baring her midriff and the underside of her breasts; the "
            + "other man is the one who can see it.",
            []),
        new("down-blouse", "The view down her blouse", Deniable, Incidental,
            "She leans and lets her blouse fall open so the other man can see down it: a display she can pass off as an "
            + "accident.",
            "She leans and her blouse falls open so the other man can see down it; she could call it an accident.",
            [ExhibitionTag, "theme:public-facade"]),
        new("bend", "She bends in front of him", Deniable, Incidental,
            "She bends at the waist in front of the other man, offering the line of her body and her ass: a display that "
            + "could be ordinary.",
            "She bends at the waist in front of him, offering the line of her body and her ass; it could be an ordinary "
            + "movement.",
            [ExhibitionTag, "theme:public-facade"]),
        new("upskirt", "A glimpse under her skirt", Deniable, Incidental,
            "She shifts and lets her skirt ride up so that the other man catches a flash of her panties: a glimpse she "
            + "could deny.",
            "The register is deniable: she shifts and her skirt rides up so the other man catches a flash of her panties — "
            + "the edge of the fabric, the crease of her thigh — and it could have been the way she sat; she does not look "
            + "down.",
            [ExhibitionTag, "theme:public-facade"]),
        new("flash.ass", "She shows him her ass", Deniable, Direct,
            "She turns and lifts her dress or bends so the other man sees her bare ass: a deliberate display aimed at him.",
            "She turns and lifts her dress, or bends and lets it ride, so the other man sees her bare ass; it is aimed at "
            + "him.",
            [ExhibitionTag, "theme:public-facade"],
            ExplicitNudity: true),
        new("flash.tits", "She shows him her breasts", Unmistakable, Direct,
            "She opens or lifts her top and shows the other man her bare breasts: a deliberate flash held long enough for "
            + "him to see.",
            "She opens or lifts her top and shows him her bare breasts, holding it long enough for him to see.",
            [ExhibitionTag],
            ExplicitNudity: true),
        new("flash.pussy", "She shows him her pussy", Unmistakable, Direct,
            "She lifts her skirt or opens her legs so the other man can see her bare pussy: a deliberate, unmistakable "
            + "display held for him.",
            "She lifts her skirt or opens her legs so he can see her bare pussy, and holds it for him; it cannot be read "
            + "as anything else.",
            [ExhibitionTag],
            ExplicitNudity: true),
        new("self-touch", "She touches herself for him", Unmistakable, Direct,
            "She touches herself where the other man can see — a hand between her legs or on her breast — unmistakably for "
            + "him.",
            "She touches herself where he can see, a hand between her legs or on her breast, unmistakably for him; no one "
            + "touches her.",
            [ExhibitionTag]),

        // ── EXHIBITIONISM COMPLETE (2026-11-23, THEME-MODEL §2b): the three knowledge variants. ───────────────────────
        // They are DENIABLE acts, so the plain/deniable/unmistakable chain is unchanged: the first display is still the
        // plain entry (display.kneel / display.reach-up), and a knowledge variant is a later display the husband's state
        // changes the meaning of, never a replacement front door.

        // (i) Husband unaware: present, his attention elsewhere, the display concealed from him. This is the base
        // display's own case made explicit as a variational act — every original display act is also variant (i).
        new("unaware", "He does not see it", Deniable, Incidental,
            "She displays for the other man while the husband is present but absorbed elsewhere: his attention is on the "
            + "room, the phone or the conversation, and the display is concealed from him by the moment itself.",
            "She shows the other man something she would not show in front of her husband; the display is for him and is "
            + "never announced.",
            [ExhibitionTag],
            ExtraGate: "agent(husband).disposition.attentiveness <= 39",
            RequiresHusband: true,
            KnowledgeTag: KnowledgeUnawareTag),

        // (ii) He pretends not to know: he sees, and gives no sign. `hides-knows` is the pack's existing pretence fact,
        // and the SAME axis `display.unaware` reads opens the variant on his attention: an attentive husband can pretend
        // the FIRST time he sees, before any knowledge has been recorded (D-032, 2026-11-28). The arm lives HERE, at the
        // converter, because it was hand-added to the generated entry once and then regenerated away (commit 671450d3,
        // 2026-12-01) - the D-149 pattern. `display.pretends` and `display.unaware` split one axis (>= 40 / <= 39), so
        // the two variants cannot both be true for the same husband.
        new("pretends", "He watches and gives no sign", Deniable, Direct,
            "She displays in the husband's sight, believing him unaware or not looking; he sees everything and his face "
            + "does not change. She never catches him watching.",
            "She displays for the other man and for the room; the display is aimed at him and the room sees only the "
            + "surface. She does not notice who is watching her.",
            [ExhibitionTag],
            ExtraGate: "(exists(fact('hides-knows', {a: husband, b: wife}))"
                + $" or agent(husband).disposition.attentiveness >= {(int)AttentiveHusbandFloor})",
            RequiresHusband: true,
            KnowledgeTag: KnowledgePretendsTag),

        // (iii) He knows and she does not know he knows: her display becomes a performance for an audience of one she
        // does not know is there. The contract forbids telling her, in any line.
        new("knows-she-does-not", "A performance for an audience she does not know", Deniable, Direct,
            "She displays as though she were unseen, or to the other man alone, while the husband watches from inside the "
            + "room and knows what she is; she does not know that he knows, so the display is given to an audience of one "
            + "she does not know is there.",
            "She performs the display for the room and for the other man; the display is aimed at him and is never "
            + "announced. She never learns who else is watching in this beat.",
            [ExhibitionTag],
            ExtraGate: "exists(fact('knows-she-does-not', {a: husband, b: wife}))",
            RequiresHusband: true,
            KnowledgeTag: KnowledgeKnowsSheDoesNotTag),

        // ── EROTIC-ARC PHASE 3 (2026-12-02): the OPPOSED REGISTERS of the three pivot displays. ───────────────────
        // Same act, same deniability stage, same chain fact, same band, same sightline, same roles and tags: the row
        // differs only in HOW she shows it — `unaware` (she does not register what she is giving him) and `daring` (she
        // shows it to be seen). The top-weighted dims are disjoint from the base's (exhibitionism) and from each other's,
        // and the pivot's repeat guards (Preconditions) close every row of the pivot once one of them has committed, so
        // the three are alternatives for the same moment.

        // The plain entry: she kneels. Unaware = the place she happens to be, not an offer.
        // D (2026-12-10): the KNEEL PIVOT is the family's first display, and its husband side is a DECISION (`Perception`
        // on his awareness pair) rather than the authored blindness. The pivot's three registers are alternatives for the
        // same moment, so whichever one the night gives, the husband's seeing is the check's to say - the other eight acts
        // keep their authored blindness until the slice is extended.
        new("kneel", "She kneels, not knowing what it gives him", Plain, Direct,
            "She kneels near the other man because that is where the evening put her, and the neckline falls, the skirt "
            + "settles, her knees part — a display she never registers giving. The register is unaware: her inattention, "
            + "not her exhibitionism, is the reason.",
            "The register is unaware: she kneels near him because that is where she happens to be, and her attention is "
            + "somewhere else entirely — the conversation, her glass, the song — while the angle of her body gives the "
            + "other man more than she knows. The page shows the display from his side and never lets her check it: she "
            + "does not arrange herself, does not look to see whether he looked, and would be surprised to be told.",
            [],
            Register: "unaware",
            Interest: UnawareInterest,
            ExtraEffects: ["add(agent(wife).affect.arousal, 1)"]),

        // The plain entry: she kneels. Daring = she kneels where he can look, and knows it.
        new("kneel", "She kneels where he will look", Plain, Direct,
            "She kneels near the other man and stays there, the neckline deliberately left as it is, so that he has to "
            + "look. The register is daring: the display is aimed, and her thrill and self-regard are the reason.",
            "The register is daring: she kneels near him and makes the angle a decision — the neckline left as it falls, "
            + "the weight shifted onto the hip that shows the line of her thigh, the glance she gives him and does not "
            + "take back. She knows he is looking, she wants him to, and she does not once pretend it was the way she "
            + "knelt. No one touches anyone.",
            [],
            Register: "daring",
            Interest: DaringInterest,
            ExtraEffects: ["add(agent(wife).disposition.selfRegard, 1)"]),

        // The deniable incident: she bends. Unaware = a bend that is only a bend, and the view is his.
        new("bend", "She bends, and does not think of the view", Deniable, Incidental,
            "She bends at the waist to reach something and her dress pulls up the back of her thighs — a view she gives "
            + "him without noticing it. The register is unaware: the bend is real work, and her attention is on the thing "
            + "she is picking up.",
            "The register is unaware: she bends at the waist for a real reason — a glass, a dropped lighter, the thing "
            + "that rolled under the table — and the dress pulls up the back of her thighs, and she does not think about "
            + "it, or about who is behind her. Show the work, not the pose: her hand busy, her weight forward, her "
            + "attention on the object; and show the view arrive on him with no help from her.",
            [ExhibitionTag, "theme:public-facade"],
            Register: "unaware",
            Interest: UnawareInterest,
            ExtraEffects: ["add(agent(wife).affect.arousal, 1)"]),

        // The deniable incident: she bends. Daring = she bends to be seen, and holds it a beat.
        new("bend", "She bends, and holds the view for him", Deniable, Incidental,
            "She bends at the waist in front of the other man and stays down a beat longer than the thing she is picking "
            + "up needs, her dress riding up the backs of her thighs. The register is daring: the bend is for him, and her "
            + "thrill and self-regard are the reason.",
            "The register is daring: she bends at the waist and holds it — the thing she is reaching for needs no more "
            + "than a second, and she takes three, letting the dress ride and the line of her body be looked at. If he "
            + "says nothing she does not rescue him from it, and if the room moves she is the last to straighten. The "
            + "innocent reading is still available to her, and she is not the one who needs it.",
            [ExhibitionTag, "theme:public-facade"],
            Register: "daring",
            Interest: DaringInterest,
            ExtraEffects: ["add(agent(wife).disposition.selfRegard, 1)"]),

        // The deniable incident: she shifts and her skirt rides. Unaware = it happens to her.
        new("upskirt", "Her skirt rides up, and she does not notice", Deniable, Incidental,
            "She shifts on the seat and her skirt rides up so that the other man sees the bare inside of her thigh, and "
            + "she carries on talking. The register is unaware: she has not looked down, and the glimpse is his, not hers.",
            "The register is unaware: she shifts on the seat, tucks one leg under her, leans forward for her drink — "
            + "ordinary movements, made because she is comfortable — and the skirt rides up and stays up, giving him the "
            + "bare inside of her thigh, and she does not look down and does not know. No panties are shown: the view is "
            + "only her thigh. Show her talking, absorbed, at ease; show the glimpse arrive without her handing it over; "
            + "and let only he notice.",
            [ExhibitionTag, "theme:public-facade"],
            Register: "unaware",
            Interest: UnawareInterest,
            ExtraEffects: ["add(agent(wife).affect.arousal, 1)"]),

        // The deniable incident: she shifts and her skirt rides. Daring = she gives him the glimpse, and knows it.
        new("upskirt", "She gives him the glimpse under her skirt", Deniable, Incidental,
            "She shifts and lets her skirt ride up her thigh and stay there, so that the other man can see her "
            + "panties — black lace, the front pulled taut — and she does not pull the hem back down. The register is "
            + "daring: the glimpse is a gift she knows she is making, and her thrill and self-regard are the reason.",
            "The register is daring: she shifts in her seat and lets the skirt ride up until it is bunched at her hip "
            + "and the black lace of her panties is showing, the front pulled taut across her and damp at the crotch; "
            + "she does not pull the hem back down. She opens her knees a finger's width, holds his eyes while he looks, "
            + "and lets the conversation go on around the thing she has given him — his words stop and his gaze drops "
            + "to her lap and stays there. The glimpse was for the man who saw it.",
            [ExhibitionTag, "theme:public-facade"],
            Register: "daring",
            Interest: DaringInterest,
            ExtraEffects: ["add(agent(wife).disposition.selfRegard, 1)"]),

        // EROTIC-ARC PHASE 3, the upskirt chain's FOURTH rung (operator ruling 2026-12-04: "display.flash.pussy is the
        // one" was the old top; the operator then asked for this entry as the chain's top). It is not a register of the
        // upskirt pivot: it is the NEXT rung, so it reads one of the three panty facts (not "the pivot's alternatives") and
        // is mutually exclusive with the direct flash.pussy at the same unmistakable rung. The first three stay
        // alternatives for the first reveal (operator: "agree with 2").
        new("upskirt.showpussy", "Nothing under the skirt", Unmistakable, Direct,
            "She has prepared for this: her panties are already gone, and when she lets the skirt ride up there is "
            + "nothing between him and her bare pussy. The register is unmistakable — she holds it for him, and he knows "
            + "she did it on purpose.",
            "The register is unmistakable: she has prepared for this — she may have taken her panties off before the "
            + "beat (in the bathroom, under the table, or while he was not looking), and now she lets the skirt ride up "
            + "and shows him her bare pussy. There is nothing under the skirt; she holds it for him long enough to be "
            + "seen, and he knows it is on purpose: no accident, no 'could have been the way I sat'. No one touches "
            + "anyone.",
            [ExhibitionTag, "theme:public-facade"],
            ExtraGate: "(exists(fact('displayed', {a: wife, b: other, what: 'upskirt'})) or "
                + "exists(fact('displayed', {a: wife, b: other, what: 'upskirt.unaware'})) or "
                + "exists(fact('displayed', {a: wife, b: other, what: 'upskirt.daring'})))",
            ExplicitNudity: true,
            Interest: ShowPussyInterest,
            ExtraEffects: ["add(agent(wife).disposition.selfRegard, 1)"]),
    ];

    public static IReadOnlyList<ContentPackEntry> Convert()
    {
        var entries = new List<ContentPackEntry>(All.Count + 2)
        {
            FactType(),
            DisplayResponseFactType(),
        };

        foreach (var spec in All)
        {
            entries.Add(Act(spec));
        }

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    /// <summary>The <c>displayed</c> fact: one visual act, aimed at one man, with how deniable it is.</summary>
    private static ContentPackEntry FactType() =>
        new(
            CatalogKinds.FactType,
            FactTypeId,
            "Global",
            "A display for one man",
            "A visual display the wife makes for the OTHER MAN: she shows him a part of her body or a deliberate view. "
            + "`a` is the wife, `b` the other man, `what` the act, `deniability` one of plain / deniable / unmistakable, "
            + "and `aim` direct or incidental. The Private channel gives it to the wife and the other man; the husband's "
            + "knowledge of the display is recorded separately by the display-response witness.",
            MigrationCommon.Source(new SourceItem(
                "generated",
                "DISPLAY-ACTS (operator request 2026-11-21)",
                "the exhibitionism focus fact; written on the Private channel so only the wife and the other man perceive it")),
            MigrationCommon.Serialize(new FactType(
                FactCategory.Texture,
                FactObservability.Observable,
                OutcomeClass.Presence,
                [
                    new FactArg("a", FactArgType.Agent, true),
                    new FactArg("b", FactArgType.Agent, true),
                    new FactArg("what", FactArgType.Text, true),
                    new FactArg("deniability", FactArgType.Text, true),
                    new FactArg("aim", FactArgType.Text, true),
                ],
                Effects: [],
                Influence: [],
                MilestoneCandidate: false,
                ExtractionHint: "Never extracted. The display acts write it on the Private channel: the wife and the other "
                    + "man perceive it. The husband's own perception/response is a separate display-response fact.",
                PresenceEffect: null)));

    /// <summary>
    /// The display witness's engine bookkeeping: what the husband perceived, what he knew, and how he responded. It
    /// names only the husband so the wife cannot read his knowledge from it; the panel and the state read the record.
    /// </summary>
    private static ContentPackEntry DisplayResponseFactType() =>
        new(
            CatalogKinds.FactType,
            "display-response",
            "Global",
            "The husband's display response",
            "The display witness's record of the husband's side of a display: `a` is the husband, `what` the display "
            + "storylet, `perception` sees/misses, `knowledge` miss/explains-away/knows, `response` one of misses, "
            + "explains-away, pretends, thrills, does-not-care, confront-later or participate-later, `drive` the reading "
            + "that decided it, `reading` its value, and `risk`/`thrill` the wife's believed-proximity reading.",
            MigrationCommon.Source(new SourceItem(
                "generated",
                "DISPLAY EXPOSURE Slice 1 (2026-12-15)",
                "the display witness's own response record; written on the Private channel with only the husband named")),
            MigrationCommon.Serialize(new FactType(
                FactCategory.Texture,
                FactObservability.Observable,
                OutcomeClass.Perception,
                [
                    new FactArg("a", FactArgType.Agent, true),
                    new FactArg("what", FactArgType.Text, true),
                    new FactArg("perception", FactArgType.Text, true),
                    new FactArg("knowledge", FactArgType.Text, true),
                    new FactArg("response", FactArgType.Text, true),
                    new FactArg("drive", FactArgType.Text, true),
                    new FactArg("reading", FactArgType.Number, true),
                    new FactArg("risk", FactArgType.Number, true),
                    new FactArg("thrill", FactArgType.Number, true),
                ],
                Effects: [],
                Influence: [],
                MilestoneCandidate: false,
                ExtractionHint: "Never extracted. The engine writes the husband's display perception, knowledge and "
                    + "response; the fact names only the husband, so the wife does not perceive his side of it.",
                PresenceEffect: null)));

    private static IReadOnlyList<StoryletRole> RolesOf(DisplayActSpec spec)
    {
        var roles = new List<StoryletRole>
        {
            new(Wife, "true", true, 0),
            new(Other, "true", true, 1),
        };
        // The three knowledge situations require the husband as their premise. The other sixteen are legal alone with
        // the other man; the witness seam appends an openly-nearby husband when he is there.
        if (spec.RequiresHusband)
        {
            roles.Add(new StoryletRole(Husband, "true", true, 2));
        }

        return roles;
    }

    private static ContentPackEntry Act(DisplayActSpec spec)
    {
        var payload = new Storylet(
            Initiator: new StoryletInitiator(Wife, null),
            Intention: new StoryletIntention(
                "agent(wife).disposition.exhibitionism >= 0",
                "agent(wife).disposition.exhibitionism"),
            Roles: RolesOf(spec),
            Preconditions: Preconditions(spec),
            Interest: spec.Interest
                ?? "clamp(6 + 14 * (agent(wife).disposition.exhibitionism / 100)"
                + " + 10 * (agent(other).affect.arousal / 100)"
                + " + 8 * (agent(other).need.attention / 100)"
                + " + 6 * (dyad(wife, other).concealment / 100), 0, 44)",
            Tags: Tags(spec),
            // The display's husband side is the witness seam's resolved decision, not a storylet check. The content
            // carries the knowledge premises; the seam appends the response contract.
            Checks: [],
            Effects: Effects(spec),
            Contract: new StoryletContract(
                [spec.MustInclude],
                MustNot(spec),
                "Stop when the other man has seen the display and it has passed; nothing follows it in this beat.",
                []),
            Tempo: "tempo.steady",
            Duration: new MinuteRange(5, 15),
            Gap: new MinuteRange(0, 0),
            IntensityBand: new IntensityBand(1, 3),
            Cooldown: new StoryletCooldown(null, 2, new StoryletScope()),
            Milestones: [],
            ClosesBasins: null);

        return new ContentPackEntry(
            CatalogKinds.Storylet,
            "display." + EntryIdOf(spec),
            "Global",
            "Display: " + spec.Title,
            spec.Description,
            MigrationCommon.Source(new SourceItem(
                "generated",
                "DISPLAY-ACTS (operator request 2026-11-21)",
                "exhibitionism focus act " + EntryIdOf(spec)
                + (spec.Register is null ? string.Empty : "; EROTIC-ARC PHASE 3 register '" + spec.Register + "'"))),
            MigrationCommon.Serialize(payload));
    }

    /// <summary>
    /// The state chain and the physical precondition, in one expression: present/together with the target, the husband
    /// present only for the three knowledge rows, a private or covered place, the earlier deniability fact this act
    /// requires, the display-owned explicit-nudity audience bound, and no repeat of this act.
    /// </summary>
    private static string Preconditions(DisplayActSpec spec)
    {
        var preconditions = "present(wife) and present(other) and together(wife, other)";
        if (spec.RequiresHusband)
        {
            preconditions += " and present(husband)";
        }

        preconditions += $" and (location(wife).privacy >= {(int)PrivacyFloor}"
            + $" or dyad(wife, other).concealment >= {(int)ConcealmentFloor})";

        if (spec.ExplicitNudity)
        {
            // DISPLAY-ONLY safety bound: bare breasts/ass/genitals cannot be shown in front of any visibly present
            // person other than the husband. It is not the encounter exposure policy and has no route.
            preconditions += " and display_safe_audience(wife, other)";
        }

        var required = spec.Deniability switch
        {
            Deniable => Plain,
            Unmistakable => Deniable,
            _ => null,
        };
        if (required is not null)
        {
            // The chain is the committed facts, never a phase or a stage index: a deniable act needs a plain display
            // first, an unmistakable act needs a deniable one.
            preconditions += $" and count(fact('{FactTypeId}', {{a: wife, b: other, deniability: '{required}'}})) >= 1";
        }
        else
        {
            // ENTRY ACTS (2026-11-22 night): the first display reads NO displayed fact, only her state — the two plain
            // acts are the chain's entry and must be reachable from a standing start. Without this term every preset is
            // equally eligible and the measured night played the same beats whatever the character presets.
            preconditions += $" and (agent(wife).disposition.exhibitionism >= {(int)EntryExhibitionismFloor}"
                + $" or agent(wife).affect.thrill >= {(int)EntryThrillFloor})";
        }

        if (spec.ExtraGate is not null)
        {
            // The knowledge variant's husband-side gate. It is a state read like the rest: his inattention for (i), the
            // pretence fact for (ii), the coupling fact for (iii).
            preconditions += " and " + spec.ExtraGate;
        }

        // One showing of each display per session: the chain climbs instead of repeating the same display. EROTIC-ARC
        // PHASE 3: the guards are the whole PIVOT's committed facts — the base act and its opposed registers — so a night
        // plays one of them, never two, and the register rows are alternatives for the same moment rather than a ladder.
        foreach (var sibling in All.Where(row => string.Equals(row.Act, spec.Act, StringComparison.Ordinal)))
        {
            preconditions += $" and not exists(fact('{FactTypeId}', {{a: wife, b: other, what: '{EntryIdOf(sibling)}'}}))";
        }

        // THE UPSKIRT CHAIN (operator ruling 2026-12-04). The three panty rows are alternatives for the first reveal;
        // the bare-pussy top is the NEXT rung, not a fourth alternative. Once it fires the panty rows close, and the two
        // bare-pussy acts (the upskirt route and the direct flash) are alternatives at the unmistakable rung.
        if (string.Equals(spec.Act, "upskirt", StringComparison.Ordinal))
        {
            preconditions += $" and not exists(fact('{FactTypeId}', {{a: wife, b: other, what: 'upskirt.showpussy'}}))";
        }
        else if (string.Equals(spec.Act, "upskirt.showpussy", StringComparison.Ordinal))
        {
            preconditions += $" and not exists(fact('{FactTypeId}', {{a: wife, b: other, what: 'flash.pussy'}}))";
        }
        else if (string.Equals(spec.Act, "flash.pussy", StringComparison.Ordinal))
        {
            preconditions += $" and not exists(fact('{FactTypeId}', {{a: wife, b: other, what: 'upskirt.showpussy'}}))";
        }

        return preconditions;
    }

    /// <summary>
    /// The act's effects: the Private <c>displayed</c> fact (the wife and the other man perceive it), her thrill and
    /// arousal, his arousal, and the register's own state delta. The husband's perception and response are committed by
    /// the display witness seam, never by a storylet <c>watched</c> effect.
    /// </summary>
    private static IReadOnlyList<string> Effects(DisplayActSpec spec)
    {
        var effects = new List<string>(5)
        {
            $"fact('{FactTypeId}', {{a: wife, b: other, what: '{EntryIdOf(spec)}', deniability: '{spec.Deniability}', "
            + $"aim: '{spec.Aim}'}}, channel: 'Private')",
            "add(agent(wife).affect.thrill, 5)",
            "add(agent(wife).affect.arousal, 1)",
            "add(agent(other).affect.arousal, 4)",
            "add(dyad(wife, other).attraction, 2)",
        };

        if (spec.ExtraEffects is not null)
        {
            // The register's own state delta: HOW the display was given is carried into the night beside it.
            effects.AddRange(spec.ExtraEffects);
        }

        return effects;
    }

    /// <summary>
    /// The contract's must-not list. The sixteen optional rows carry no husband-blindness clause: the witness seam's
    /// position decides whether he missed, explained it away, pretended, thrilled, did not care, or would confront or
    /// join later. The three knowledge rows keep their own premise: unaware forbids his sight, pretends forbids a sign,
    /// and knows-she-does-not forbids telling her or behaving as if she knows. Every row keeps the display's own
    /// no-contact, no-public-nudity and no-stranger constraints.
    /// </summary>
    private static IReadOnlyList<string> MustNot(DisplayActSpec spec)
    {
        var mustNot = new List<string>
        {
            "physical contact between her and the other man",
        };

        if (spec.KnowledgeTag == KnowledgeUnawareTag)
        {
            mustNot.Add("the husband seeing the display");
        }
        else if (spec.KnowledgeTag == KnowledgePretendsTag || spec.KnowledgeTag == KnowledgeKnowsSheDoesNotTag)
        {
            mustNot.Add("the husband giving any sign that he saw");
            mustNot.Add("the wife catching him watching");
        }

        if (spec.KnowledgeTag == KnowledgeKnowsSheDoesNotTag)
        {
            mustNot.Add("any line that tells her he is watching or that he knows");
            mustNot.Add("her behaving as though she knows she has an audience");
        }

        mustNot.Add("the display acknowledged out loud between them");
        mustNot.Add("public nudity");
        mustNot.Add("a stranger watching");
        return mustNot;
    }

    /// <summary>True for the chain's entry act: a plain display reads no earlier <c>displayed</c> fact.</summary>
    internal static bool IsEntry(DisplayActSpec spec) => string.Equals(spec.Deniability, Plain, StringComparison.Ordinal);

    private static IReadOnlyList<string> Tags(DisplayActSpec spec)
    {
        var tags = new List<string>
        {
            ExhibitionTag,
            DisplayTag,
            WitnessTag,
            "agenda:attention-seeking",
        };
        if (spec.KnowledgeTag is not null)
        {
            tags.Add(spec.KnowledgeTag);
        }

        if (spec.ExplicitNudity)
        {
            tags.Add(ExplicitNudityTag);
        }

        foreach (var tag in spec.ExtraThemeTags)
        {
            if (!tag.Equals(ExhibitionTag, StringComparison.Ordinal) && !tags.Contains(tag, StringComparer.Ordinal))
            {
                tags.Add(tag);
            }
        }

        tags.Sort(StringComparer.Ordinal);
        return tags;
    }
}
