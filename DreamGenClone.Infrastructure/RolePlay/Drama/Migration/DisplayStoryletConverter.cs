using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// The display acts (2026-11-21): Exhibitionism's missing focus beats, and the <c>displayed</c> fact they write.
/// <para>
/// <b>The fact.</b> <c>displayed(a=wife, b=other, what=&lt;act&gt;, deniability=&lt;plain|deniable|unmistakable&gt;,
/// aim=&lt;direct|incidental&gt;)</c> is written on the <b>Private</b> channel and names exactly the wife and the other man.
/// Private is the engine's point-to-point channel: <c>ViewBuilder.Perceives</c> lets a Private fact be perceived only by
/// the agents its args name, so the wife's and the other man's prompts carry the display and the husband's does not — he
/// is present in the scene, and blind to the act. That is the existing believed-presence/concealment machinery, not a new
/// one: the fact never enters his <c>PerceivedHistory</c> and no <c>seen</c> sighting writes the act into his belief. The
/// <c>cover</c>/<c>dyad.concealment</c> state is the physical half (the table, the angle, the dark at the edge of the
/// room), read as a precondition; the Private channel is the knowledge half.
/// </para>
/// <para>
/// <b>The state chain.</b> Deniability is not a phase or a counter: each act's precondition reads the earlier acts'
/// committed <c>displayed</c> facts. A <c>plain</c> act can be the first; a <c>deniable</c> act needs a plain display
/// first; an <c>unmistakable</c> act needs a deniable one. Every act also refuses to repeat its own <c>what</c>, so the
/// chain is monotone across the night. The facts are the whole record — no stage variable exists.
/// </para>
/// <para>
/// <b>The entry acts (2026-11-22 night).</b> The two <c>plain</c> acts are the family's ENTRY acts, and their whole gate is
/// state: the three are present and the pair co-located, the place is private enough or they are concealed, and SHE is in
/// the band that makes an exhibition plausible — <c>disposition.exhibitionism &gt;= 40</c> or
/// <c>affect.thrill &gt;= 45</c>. No prior <c>displayed</c> fact is read, so the first display can fire from a standing
/// start; every later act reads an earlier deniability fact (the chain above) and cannot precede it. The numbers exist
/// because the measured live night drew the same beats for every preset: without a her-side threshold an entry act is
/// equally eligible for a reserved wife and an exhibitionist, so the preset never showed. Genesis seeds
/// <c>affect.thrill</c> at 30, which is why the alternative floor is 45 rather than 30 — a 30 floor would let every preset
/// through on the opening beat and the gate would be decorative.
/// </para>
/// <para>
/// <b>The three knowledge variants (EXHIBITIONISM COMPLETE, 2026-11-23).</b> THEME-MODEL §2b names the combination that
/// changes an exhibition: a husband who is unaware, one who pretends not to know, and one who knows while she does not know
/// he knows. The original nine acts are all variant (i) — the Private <c>displayed</c> fact never reaches him. The slice
/// adds one act per case at the DENIABLE stage, so the plain entry acts remain the chain's only front door:
/// <c>display.unaware</c> (he is present and absorbed elsewhere, <c>attentiveness &lt;= 39</c>), <c>display.pretends</c>
/// (<c>hides-knows</c> present, OR an attentive husband — <c>attentiveness &gt;= 40</c>, the complement of the unaware
/// row's axis, so he sees and gives no sign the first time too) and <c>display.knows-she-does-not</c>
/// (<c>knows-she-does-not</c>
/// present: she performs for an audience of one she does not know is there, and the contract forbids telling her). The two
/// seeing variants write <c>watched</c> on the Covert channel with the husband as the beat's covert actor, so he is its
/// only perceiver; the unaware variant never writes it.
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
/// A register row keeps the base's act (<c>what</c>), deniability, aim, chain gate, band, sightline, roles and tags; it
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

    /// <summary>
    /// D (2026-12-10, operator ruling after session `b7ed8b7b`): THE HUSBAND'S SIDE OF A DISPLAY IS DECIDED, NOT FORBIDDEN.
    /// The base family hard-coded his blindness into the contract ("the husband seeing the display" as a must-not), so a
    /// watchful, perceptive husband could never see a display and the preset changed nothing about the night. A row that
    /// carries this decision attaches a Perception check on him instead: the propensity is the awareness pair the C2
    /// ruling named (<c>perceptiveness</c> and <c>attentiveness</c>), and the branches carry the two honest outcomes -
    /// he sees it and gives no sign, or the moment passes and he explains it away. The blindness clause moves into the
    /// failing branch, so neither outcome is forbidden and neither is assumed.
    /// <para>
    /// The <c>lands</c> branch writes <c>watched</c> on the Covert channel. The row declares no covert action, so the fact
    /// has no perceiver: it records the sighting for the state and the journal, and no prompt of hers can read it. Giving
    /// the branch its own covert action is a later schema change (a per-outcome <c>covertActions</c>), named in the
    /// backlog item.
    /// </para>
    /// </summary>
    internal sealed record DisplayHusbandPerception(
        string Propensity,
        IReadOnlyList<string> LandsMustInclude,
        IReadOnlyList<string> LandsMustNot,
        IReadOnlyList<string> FallsFlatMustInclude,
        IReadOnlyList<string> FallsFlatMustNot,
        IReadOnlyList<string> LandsEffects);

    /// <summary>
    /// The decision the marked rows share: the C2 awareness pair (the AVERAGE — a display is a co-located sighting, not an
    /// act of vigilance, so the product the watchful beat uses would under-state every husband who is simply in the room),
    /// and the two branch contracts. The landed clause and the pretence prohibitions are the proven `display.pretends`
    /// wording; the failing clause is the explain-away D-032/F-003 requires, never the flat null.
    /// </summary>
    internal static readonly DisplayHusbandPerception HusbandSeesOrMisses = new(
        "clamp((agent(husband).disposition.perceptiveness / 100"
        + " + agent(husband).disposition.attentiveness / 100) / 2, 0, 1)",
        LandsMustInclude:
        [
            "The husband sees the display and gives no sign at all: no reaction, no comment, no change in what he is "
            + "doing. She does not notice him looking, and neither of them acknowledges it.",
        ],
        LandsMustNot:
        [
            "the husband giving any sign that he saw",
            "the wife catching him watching",
            "the display acknowledged out loud between them",
        ],
        FallsFlatMustInclude:
        [
            "the noticing does not happen: the moment passes and he explains it away - the small story he tells himself "
            + "about why nothing is wrong. Do not write the noticing.",
        ],
        FallsFlatMustNot:
        [
            "the husband seeing the display",
            "the husband registering, approving or allowing the display",
        ],
        LandsEffects: ["fact('watched', {a: husband, b: wife}, channel: 'Covert')"]);

    /// <param name="ExtraGate">A knowledge/state term the act adds to the shared precondition. The three EXHIBITIONISM
    /// COMPLETE variants use it for the husband's side of the display: the unaware variant reads his inattention, the
    /// pretends variant reads <c>(hides-knows OR attentiveness &gt;= 40)</c> — the recorded knowledge or the attentive
    /// first sighting — and the knows-she-does-not variant reads the coupling fact.</param>
    /// <param name="HusbandSees">True for the variants where he DOES see the display and gives no sign. It changes the
    /// contract (he is watching, she must not learn it) and adds the <c>watched</c> fact on the Covert channel, with the
    /// beat's husband covert action as its perceiver.</param>
    /// <param name="Knowledge">The knowledge variant this act expresses, or null for the original display acts (which are
    /// all the "he is unaware" case: the Private <c>displayed</c> fact never reaches him).</param>
    /// <param name="Perception">D: the row's husband-side is a DECISION — a Perception check on his awareness pair, with the
    /// seeing and the explain-away as its two branches. Null for the rows that keep the authored blindness (the base
    /// family and its registers other than the kneel pivot).</param>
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
        bool HusbandSees = false,
        string? Knowledge = null,
        string? Register = null,
        string? Interest = null,
        IReadOnlyList<string>? ExtraEffects = null,
        DisplayHusbandPerception? Perception = null);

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
            [],
            Perception: HusbandSeesOrMisses),
        new("reach-up", "Reaching up, her top lifts", Plain, Incidental,
            "She reaches up for something and her top lifts, baring her midriff and the underside of her breasts to the "
            + "other man while the husband is not looking.",
            "She reaches up for something and her top lifts, baring her midriff and the underside of her breasts; the "
            + "other man is the one who can see it, and the husband is not looking.",
            []),
        new("down-blouse", "The view down her blouse", Deniable, Incidental,
            "She leans and lets her blouse fall open so the other man can see down it: a display she can pass off as an "
            + "accident.",
            "She leans and her blouse falls open so the other man can see down it; she could call it an accident, and the "
            + "husband does not see it.",
            [ExhibitionTag, "theme:public-facade"]),
        new("bend", "She bends in front of him", Deniable, Incidental,
            "She bends at the waist in front of the other man, offering the line of her body and her ass: a display that "
            + "could be ordinary.",
            "She bends at the waist in front of him, offering the line of her body and her ass; it could be an ordinary "
            + "movement, and the husband's attention is elsewhere.",
            [ExhibitionTag, "theme:public-facade"]),
        new("upskirt", "A glimpse under her skirt", Deniable, Incidental,
            "She shifts and lets her skirt ride up so that the other man catches a flash of her panties: a glimpse she "
            + "could deny.",
            "The register is deniable: she shifts and her skirt rides up so the other man catches a flash of her panties — "
            + "the edge of the fabric, the crease of her thigh — and it could have been the way she sat; she does not look "
            + "down, and the husband does not look.",
            [ExhibitionTag, "theme:public-facade"]),
        new("flash.ass", "She shows him her ass", Deniable, Direct,
            "She turns and lifts her dress or bends so the other man sees her bare ass: a deliberate display aimed at him.",
            "She turns and lifts her dress, or bends and lets it ride, so the other man sees her bare ass; it is aimed at "
            + "him and the husband does not see it.",
            [ExhibitionTag, "theme:public-facade"]),
        new("flash.tits", "She shows him her breasts", Unmistakable, Direct,
            "She opens or lifts her top and shows the other man her bare breasts: a deliberate flash held long enough for "
            + "him to see.",
            "She opens or lifts her top and shows him her bare breasts, holding it long enough for him to see; the husband "
            + "is turned away and does not see it.",
            [ExhibitionTag]),
        new("flash.pussy", "She shows him her pussy", Unmistakable, Direct,
            "She lifts her skirt or opens her legs so the other man can see her bare pussy: a deliberate, unmistakable "
            + "display held for him.",
            "She lifts her skirt or opens her legs so he can see her bare pussy, and holds it for him; it cannot be read "
            + "as anything else, and the husband does not see it.",
            [ExhibitionTag]),
        new("self-touch", "She touches herself for him", Unmistakable, Direct,
            "She touches herself where the other man can see — a hand between her legs or on her breast — unmistakably for "
            + "him.",
            "She touches herself where he can see, a hand between her legs or on her breast, unmistakably for him; no one "
            + "touches her, and the husband does not see it.",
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
            "She shows the other man something she would not show in front of her husband, and the husband is present but "
            + "looking at something else; the display stays hidden from him and is never announced.",
            [ExhibitionTag],
            ExtraGate: "agent(husband).disposition.attentiveness <= 39",
            HusbandSees: false,
            Knowledge: "unaware"),

        // (ii) He pretends not to know: he sees, and gives no sign. `hides-knows` is the pack's existing pretence fact,
        // and the SAME axis `display.unaware` reads opens the variant on his attention: an attentive husband can pretend
        // the FIRST time he sees, before any knowledge has been recorded (D-032, 2026-11-28). The arm lives HERE, at the
        // converter, because it was hand-added to the generated entry once and then regenerated away (commit 671450d3,
        // 2026-12-01) - the D-149 pattern. `display.pretends` and `display.unaware` split one axis (>= 40 / <= 39), so
        // the two variants cannot both be true for the same husband.
        new("pretends", "He watches and gives no sign", Deniable, Direct,
            "She displays in the husband's sight, believing him unaware or not looking; he sees everything and his face "
            + "does not change. She never catches him watching.",
            "The husband sees the display and gives no sign at all: no reaction, no comment, no change in what he is "
            + "doing. She does not notice him looking, and neither of them acknowledges it.",
            [ExhibitionTag],
            ExtraGate: "(exists(fact('hides-knows', {a: husband, b: wife}))"
                + $" or agent(husband).disposition.attentiveness >= {(int)AttentiveHusbandFloor})",
            HusbandSees: true,
            Knowledge: "pretends"),

        // (iii) He knows and she does not know he knows: her display becomes a performance for an audience of one she
        // does not know is there. The contract forbids telling her, in any line.
        new("knows-she-does-not", "A performance for an audience she does not know", Deniable, Direct,
            "She displays as though she were unseen, or to the other man alone, while the husband watches from inside the "
            + "room and knows what she is; she does not know that he knows, so the display is given to an audience of one "
            + "she does not know is there.",
            "She performs the display for the room and for the other man, unaware that her husband is the audience: he "
            + "watches, he knows, and she never learns it in this beat. Every line is written from inside her ignorance.",
            [ExhibitionTag],
            ExtraGate: "exists(fact('knows-she-does-not', {a: husband, b: wife}))",
            HusbandSees: true,
            Knowledge: "knows-she-does-not"),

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
            ExtraEffects: ["add(agent(wife).affect.arousal, 1)"],
            Perception: HusbandSeesOrMisses),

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
            ExtraEffects: ["add(agent(wife).disposition.selfRegard, 1)"],
            Perception: HusbandSeesOrMisses),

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
            + "to her lap and stays there. If her husband turns towards her, the skirt is flat again by the time he "
            + "looks; the glimpse was for the man who saw it.",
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
            + "seen, and he knows it is on purpose: no accident, no 'could have been the way I sat'. The husband does "
            + "not see it; no one touches anyone.",
            [ExhibitionTag, "theme:public-facade"],
            ExtraGate: "(exists(fact('displayed', {a: wife, b: other, what: 'upskirt'})) or "
                + "exists(fact('displayed', {a: wife, b: other, what: 'upskirt.unaware'})) or "
                + "exists(fact('displayed', {a: wife, b: other, what: 'upskirt.daring'})))",
            Interest: ShowPussyInterest,
            ExtraEffects: ["add(agent(wife).disposition.selfRegard, 1)"]),
    ];

    public static IReadOnlyList<ContentPackEntry> Convert()
    {
        var entries = new List<ContentPackEntry>(All.Count + 1)
        {
            FactType(),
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
            "A visual display the wife makes for the other man: she shows him a part of her body or a deliberate view, "
            + "and the husband present in the same room does not perceive it. `a` is the wife, `b` the other man, `what` "
            + "the act, `deniability` one of plain / deniable / unmistakable, and `aim` direct or incidental.",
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
                    + "man perceive it, the husband present in the room does not.",
                PresenceEffect: null)));

    private static ContentPackEntry Act(DisplayActSpec spec)
    {
        var payload = new Storylet(
            Initiator: new StoryletInitiator(Wife, null),
            Intention: new StoryletIntention(
                "agent(wife).disposition.exhibitionism >= 0",
                "agent(wife).disposition.exhibitionism"),
            Roles:
            [
                new StoryletRole(Wife, "true", true, 0),
                new StoryletRole(Other, "true", true, 1),
                // The husband RENDERS: his prompt is the measure of the blindness. The Private fact never enters his
                // PerceivedHistory, so his position is written from what he can actually see (the surface, not the act).
                new StoryletRole(Husband, "true", true, 2),
            ],
            Preconditions: Preconditions(spec),
            Interest: spec.Interest
                ?? "clamp(6 + 14 * (agent(wife).disposition.exhibitionism / 100)"
                + " + 10 * (agent(other).affect.arousal / 100)"
                + " + 8 * (agent(other).need.attention / 100)"
                + " + 6 * (dyad(wife, other).concealment / 100), 0, 44)",
            Tags: Tags(spec),
            Checks: spec.Perception is { } perception ? [HusbandPerceptionCheck(perception)] : [],
            Effects: Effects(spec),
            Contract: new StoryletContract(
                [spec.MustInclude],
                MustNot(spec),
                "Stop when the display has been seen by him and has passed; nothing follows it in this beat.",
                // The husband's covert action is what makes `watched` his alone: the Covert channel's perceivers are the
                // beat's covert actors, so the wife never reads the fact in her prompt and the prose cannot tell her.
                spec.HusbandSees
                    ? [new CovertAction("watch", Husband, "He watches the display without giving a sign.", [])]
                    : []),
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
    /// The state chain and the physical precondition, in one expression:
    /// present/together with the target, the husband present (the blindness is the Private channel), a private or
    /// covered place, the earlier deniability fact this act requires, and no repeat of this act.
    /// </summary>
    private static string Preconditions(DisplayActSpec spec)
    {
        var preconditions = "present(wife) and present(other) and together(wife, other) and present(husband)"
            + $" and (location(wife).privacy >= {(int)PrivacyFloor} or dyad(wife, other).concealment >= {(int)ConcealmentFloor})";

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
    /// The act's effects: the Private <c>displayed</c> fact (the wife and the other man perceive it; the husband does
    /// not), her thrill and arousal, his arousal — plus, for the two variants where he SEES, the <c>watched</c> fact on
    /// the Covert channel. `watched` is written only when he saw unseen, which is exactly the two <see cref="DisplayActSpec.HusbandSees"/>
    /// variants; the unaware variant never writes it.
    /// </summary>
    private static IReadOnlyList<string> Effects(DisplayActSpec spec)
    {
        var capacity = 4;
        if (spec.HusbandSees)
        {
            capacity = 5;
        }

        var effects = new List<string>(capacity)
        {
            $"fact('{FactTypeId}', {{a: wife, b: other, what: '{EntryIdOf(spec)}', deniability: '{spec.Deniability}', "
            + $"aim: '{spec.Aim}'}}, channel: 'Private')",
            "add(agent(wife).affect.thrill, 3)",
            "add(agent(wife).affect.arousal, 1)",
            "add(agent(other).affect.arousal, 2)",
        };

        if (spec.ExtraEffects is not null)
        {
            // The register's own state delta: HOW the display was given is carried into the night beside it.
            effects.AddRange(spec.ExtraEffects);
        }

        if (spec.HusbandSees)
        {
            effects.Add("fact('watched', {a: husband, b: wife}, channel: 'Covert')");
        }

        return effects;
    }

    /// <summary>
    /// D: the row's husband-side check. <c>lands</c> is the first outcome (the engine takes it when the draw is below the
    /// propensity, so it is the seeing), <c>falls-flat</c> the explain-away. The two branch contracts replace the family's
    /// authored blindness on his position; the top-level contract stays neutral so the scene and her position never state
    /// his perception either way.
    /// </summary>
    private static StoryletCheck HusbandPerceptionCheck(DisplayHusbandPerception perception) => new(
        "beat",
        OutcomeClass.Perception,
        Husband,
        perception.Propensity,
        [
            new StoryletOutcome(
                "lands",
                perception.LandsEffects,
                new OutcomeContract(perception.LandsMustInclude, perception.LandsMustNot),
                false),
            new StoryletOutcome(
                "falls-flat",
                [],
                new OutcomeContract(perception.FallsFlatMustInclude, perception.FallsFlatMustNot),
                false),
        ]);

    /// <summary>
    /// The contract's must-not list. The unaware case forbids the husband seeing the display; the two seeing variants
    /// invert it — he DOES see, so the prohibition moves to any sign from him, and the knows-she-does-not variant also
    /// forbids every line that would tell her he is watching or that he knows.
    /// <para>
    /// D (2026-12-10): a row whose husband side is DECIDED (<see cref="DisplayActSpec.Perception"/>) carries the
    /// blindness clause in its failing branch only, never at the top level — the top-level must-not is seeded into every
    /// position, so leaving it there would forbid the very sighting the landed branch requires.
    /// </para>
    /// </summary>
    private static IReadOnlyList<string> MustNot(DisplayActSpec spec)
    {
        var mustNot = new List<string>
        {
            "physical contact between her and the other man",
        };

        if (!spec.HusbandSees && spec.Perception is null)
        {
            mustNot.Add("the husband seeing the display");
        }
        else
        {
            mustNot.Add("the husband giving any sign that he saw");
            mustNot.Add("the wife catching him watching");
        }

        if (string.Equals(spec.Knowledge, "knows-she-does-not", StringComparison.Ordinal))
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
        var tags = new List<string> { ExhibitionTag, DisplayTag, "agenda:attention-seeking" };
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
