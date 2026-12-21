using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// CUCKOLD COMPLETE (2026-11-23, THEME-MODEL §2 #7 and §2b): theme 7's acts — the whole family, moved here from
/// HUSBAND-DISPOSITION's humiliation half and completed with the forms the model names.
/// <para>
/// <b>What the theme is.</b> She takes another man and <b>excludes</b> him: made to watch, wait, listen, serve or be told
/// afterwards. The exclusion is the theme, and it is structural wherever the model makes it structural: the waiting and
/// listening acts require the husband <b>present and not in the room</b> (<c>present(husband)</c> and
/// <c>not together(husband, wife)</c> while <c>together(wife, other)</c> holds), so a husband in the hall is excluded by
/// the state the act can fire in, not by a sentence the writer may or may not produce. No group is needed: five of the
/// three of the acts bind only the couple, and the purest form — her with the other man, her husband waiting in the hall — is the
/// two-room, three-person shape with no third in the room.
/// </para>
/// <para>
/// <b>The register is his humiliation AND his compersion.</b> The pack's old bands read humiliation alone (26-55 mild,
/// 56-100 extreme) and made the extreme register "earned" by a committed mild act. That stays, and it gains the second
/// term the model gives the theme: the <b>net</b> desire to be degraded, <c>humiliation - compersion</c>. A man at
/// humiliation 70 whose compersion is 60 is grateful for her pleasure, so his humiliation stays at comparison, waiting and
/// thanks; the same humiliation with compersion 10 is a man who wants the denial, the dismissal and the service. The mild
/// acts therefore keep the 26 floor with no ceiling (the register is earned from below), and the extreme acts require
/// <c>humiliation &gt;= 56</c> AND <c>humiliation - compersion &gt;= 30</c>. The expression is a state reading: no phase,
/// no step index, no beat order.
/// </para>
/// <para>
/// <b>The boundary with theme 6, and the knowledge variants.</b> Every act requires
/// <c>humiliation &gt;= compersion</c> (the exact negation of every stag act's <c>humiliation &lt; compersion</c>), so no
/// state can satisfy both act tables; <c>ThemeArc</c> adds the same comparison as the family's ignition gate, so the two
/// themes cannot both be the night's reason. The knowledge is the model's coupling, not an inference:
/// <list type="bullet">
/// <item><b>Deliberate</b> — she knows he knows: every register act requires <c>encouragement-known{a: husband, b: wife}</c>
/// (she has been told he wants it). The family has its own writer for it — <c>humiliate.admit-it</c>, his confession,
/// which no other beat needs to precede.</item>
/// <item><b>Accidental</b> — she does <b>not</b> know he knows: <c>humiliate.told-blind</c> requires
/// <c>knows-she-does-not{a: husband, b: wife}</c> and no <c>encouragement-known</c> (the disclosure supersedes the
/// blindness, so the two variants can never be playable together). A contract is static, so the accidental telling is its
/// own act: this one's <c>mustNot</c> forbids every line that would tell her, and the facts it writes are the same
/// <c>humiliation</c> register record, never a knowledge fact.</item>
/// </list>
/// </para>
/// <para>
/// <b>Facts.</b> <c>humiliation{a, b, kind, what}</c> is reused for the register record (the brief's "humiliated",
/// "made-to-wait" and "told-after" are its <c>what</c> values), and one type is new: <c>excluded{a, b, how}</c>, the
/// structural exclusion (<c>hall</c> / <c>door</c> / <c>no-touch</c> / <c>dismissed</c>). <c>exclusion-felt</c> could not
/// be reused: it is an EXTRACTED feeling ("the scene shows his reaction"), and the brief's point is that the exclusion is
/// decided, not guessed. Every new fact has a consumer outside its writer: <c>excluded</c> is the gate of
/// <c>humiliate.tell-him</c> (he can only be told what he was kept from), the <c>humiliation</c> record is the earned
/// gate of the extreme register and <c>arc.sanctioned</c>'s <c>husband-humiliated</c> milestone, and
/// <c>encouragement-known</c> is the deliberate knowledge gate of every register act.
/// </para>
/// </summary>
public static class CuckoldActConverter
{
    private const string Wife = "wife";
    private const string Other = "other";
    private const string Husband = "husband";

    internal const string Family = "threesome-exclusion";

    /// <summary>The family's own pack prefix: every act's entry id starts here (and the humiliation family's ids are kept).</summary>
    internal const string Prefix = "humiliate";

    /// <summary>The fact type the family's exclusion acts write: the structural exclusion, not the extracted feeling.</summary>
    internal const string ExcludedFactType = "excluded";

    // ── shared gate vocabulary: one place, so every act states the same boundary ────────────────────────────────────

    /// <summary>The family gate: the theme whose live slot reserves these beats.</summary>
    internal const string ThemeGate = "exists(fact('theme-ignited', {theme: 'threesome-exclusion'}))";

    /// <summary>
    /// The boundary with theme 6, at the ACT: his humiliation DOMINATES his compersion. It is the exact negation of every
    /// stag act's clause, so one state can satisfy one family's act table and never both.
    /// </summary>
    internal const string Dominance =
        "agent(husband).disposition.humiliation >= agent(husband).disposition.compersion";

    /// <summary>The mild register's floor: comparison, waiting and thanks are open to every cuckold husband at 26.</summary>
    internal const string MildRegister = "agent(husband).disposition.humiliation >= 26";

    /// <summary>
    /// The extreme register: the dimension's top band AND a net desire of at least 30 over the pleasure her pleasure gives
    /// him. The compersion term is what a humiliation-only band could not say — a grateful husband at the same humiliation
    /// stays in the mild register.
    /// </summary>
    internal const string ExtremeRegister =
        "agent(husband).disposition.humiliation >= 56"
        + " and (agent(husband).disposition.humiliation - agent(husband).disposition.compersion) >= 30";

    /// <summary>The extreme register is earned: a committed mild humiliation in this session comes first.</summary>
    internal const string ExtremeEarned = "exists(fact('humiliation', {b: husband, kind: 'mild'}))";

    /// <summary>Deliberate knowledge: she has been told he wants it, so she knows he knows.</summary>
    internal const string Disclosure = "exists(fact('encouragement-known', {a: husband, b: wife}))";

    /// <summary>
    /// Accidental knowledge: he knows and she does not know he knows, and she has NOT been told since. The disclosure
    /// supersedes the blindness, so this and <see cref="Disclosure"/> can never both hold.
    /// </summary>
    internal const string Blind =
        "(exists(fact('knows-she-does-not', {a: husband, b: wife}))"
        + " and not exists(fact('encouragement-known', {a: husband, b: wife})))";

    /// <summary>Her willingness: this is her act, so it is her assertiveness and her own yes — a boundary she asserted stops it.</summary>
    internal const string WifeWilling =
        "agent(wife).disposition.assertiveness >= 30"
        + " and not exists(fact('boundary-asserted', {a: wife, scene: world.scene.number}))";

    /// <summary>The arrangement is in play: he facilitated it, something has happened, or a desire is on the record.</summary>
    internal const string ArrangementInPlay =
        "(exists(fact('facilitated', {a: husband}))"
        + " or exists(fact('intimacy-step', {a: wife, b: other}))"
        + " or exists(fact('desire-spoken', {a: wife, b: other}))"
        + " or exists(fact('wife-desire-others', {a: wife, b: other})))";

    /// <summary>
    /// The same arrangement clause for the told-after forms, which bind only the couple: their preconditions may not name
    /// <c>other</c>, because no other man is bound to the beat (a binding the gate cannot read is a DRAMA-CEL-003 at
    /// selection, not a low score). The patterns are the wife-only halves of the same facts, so the claim is the same —
    /// something has happened with her, a desire of hers is on the record, or he made it happen.
    /// </summary>
    internal const string ArrangementInPlayDuo =
        "(exists(fact('facilitated', {a: husband}))"
        + " or exists(fact('intimacy-step', {a: wife}))"
        + " or exists(fact('desire-spoken', {a: wife}))"
        + " or exists(fact('wife-desire-others', {a: wife})))";

    /// <summary>The encounter with the other man is under way: the extreme forms happen DURING it.</summary>
    internal const string EncounterUnderWay = "exists(fact('intimacy-step', {a: wife, b: other}))";

    /// <summary>The same, for the couple-only told-after forms (see <see cref="ArrangementInPlayDuo"/>).</summary>
    internal const string EncounterCommitted = "exists(fact('intimacy-step', {a: wife}))";

    /// <summary>All three in the room: the forms where he is present and excluded by a rule, not by distance.</summary>
    internal const string RoomOfThree =
        "present(husband) and present(wife) and present(other)"
        + " and together(husband, wife) and together(wife, other)";

    /// <summary>
    /// The structural exclusion of the waiting and listening forms: he is PRESENT and in a different place from the two of
    /// them, who are together. This is the brief's "the exclusion is structural" — a husband inside the room cannot make
    /// either act eligible.
    /// </summary>
    internal const string HusbandOutside =
        "present(husband) and present(wife) and present(other)"
        + " and together(wife, other) and not together(husband, wife)";

    /// <summary>The told-after forms: the two of them alone, in one room, with no third bound to the beat.</summary>
    internal const string CoupleAlone = "present(husband) and present(wife) and together(husband, wife)";

    // ── the one new fact type ───────────────────────────────────────────────────────────────────────────────────────

    internal sealed record FactSpec(
        string Id,
        string Title,
        string Description,
        FactCategory Category,
        FactObservability Observability,
        OutcomeClass OutcomeClass,
        IReadOnlyList<FactArg> Args,
        string ExtractionHint);

    internal static readonly IReadOnlyList<FactSpec> Facts =
    [
        new(ExcludedFactType,
            "He was kept out of it",
            "The husband was structurally excluded from what his wife and the other man had: he was present and not in the "
            + "room (the hall, the far side of the door), he was in the room and not allowed to touch, or he was sent out. "
            + "`a` is the wife (the one who decided it), `b` the husband, `how` which exclusion (`hall` / `door` / "
            + "`no-touch` / `dismissed`). It records the STRUCTURE the beat staged, not his feelings: `exclusion-felt` is "
            + "the extracted reaction, and `no-exclusion` (the stag join) is its opposite.",
            FactCategory.LoadBearing, FactObservability.Observable, OutcomeClass.Perception,
            [
                new FactArg("a", FactArgType.Agent, true),
                new FactArg("b", FactArgType.Agent, true),
                new FactArg("how", FactArgType.Text, true),
            ],
            "Never extracted. The cuckold family's exclusion acts write it on the Public channel (all three witness it): "
            + "humiliate.wait-in-the-hall (how=hall), humiliate.listen-at-the-door (how=door), humiliate.watch-not-touch "
            + "(how=no-touch) and humiliate.watch-and-dismiss (how=dismissed). It is the gate of humiliate.tell-him. Not "
            + "the extracted feeling exclusion-felt, and not the stag join's no-exclusion."),
    ];

    /// <summary>The four <c>how</c> values the fact's vocabulary allows, one per writing act.</summary>
    internal static readonly IReadOnlyList<string> ExclusionKinds = ["hall", "door", "no-touch", "dismissed"];

    // ── the act specs ───────────────────────────────────────────────────────────────────────────────────────────────

    internal sealed record ActSpec(
        string Act,
        string Title,
        string Description,
        /// <summary>The act's initiator role (one role per beat; the register acts are hers, the admission is his).</summary>
        string Initiator,
        IReadOnlyList<string> Roles,
        IReadOnlyList<string> NonRendering,
        /// <summary>The structural presence clause: room of three, husband outside, or the couple alone.</summary>
        string Presence,
        /// <summary>The knowledge clause: <see cref="Disclosure"/>, <see cref="Blind"/>, or null for the admission.</summary>
        string? Knowledge,
        /// <summary>The register clause: <see cref="MildRegister"/>, <see cref="ExtremeRegister"/>, or null outside the split.</summary>
        string? Register,
        /// <summary>Any further state term (may be empty).</summary>
        string ExtraGate,
        string Interest,
        string IntentionPath,
        IReadOnlyList<string> Effects,
        /// <summary>The one committed fact the act never repeats (the `not exists` guard).</summary>
        string OwnGuard,
        string MustInclude,
        IReadOnlyList<string> MustNot,
        string StopCondition,
        IntensityBand Band,
        /// <summary>The content thread tags (`content:*` + one `agenda:*`); the family tag is added by the builder.</summary>
        IReadOnlyList<string> ThreadTags,
        /// <summary>The scene-thread kind the act's tags declare (documented here and asserted by the tests).</summary>
        string Thread);

    internal static readonly IReadOnlyList<ActSpec> Acts =
    [
        // ── the disclosure: his confession is what makes her knowledge real ─────────────────────────────────────────
        new("admit-it",
            "He tells her he wants it",
            "He says it to her, with no other man there: that he wants to be left out of it — to wait, to listen, to be "
                + "sent away — and that it is what he wants rather than something he is putting up with. This is the "
                + "family's own disclosure: it is the beat that tells her, so the deliberate register becomes playable.",
            Husband, [Husband, Wife], [],
            CoupleAlone,
            Knowledge: null,
            Register: null,
            ExtraGate: "not exists(fact('encouragement-known', {a: husband, b: wife}))",
            Interest: "clamp(10 + 26 * (agent(husband).disposition.humiliation / 100)"
                + " + 10 * (1 - agent(husband).disposition.compersion / 100)"
                + " + 8 * (1 - agent(husband).disposition.encouragement / 100), 0, 48)",
            IntentionPath: "agent(husband).disposition.humiliation",
            Effects:
            [
                "fact('facilitated', {a: husband, b: 'wife', what: 'admit-it', mode: 'asked'}, channel: 'Private')",
                // The ONE fact the deliberate acts read: she learns he wants it, so she knows he knows.
                "fact('encouragement-known', {a: husband, b: wife}, channel: 'Private')",
                "add(agent(husband).affect.tension, 4)",
                "add(agent(husband).affect.arousal, 3)",
                "add(agent(wife).affect.arousal, 2)",
                "add(agent(wife).affect.tension, 2)",
                "add(agent(wife).affect.guilt, -2)",
            ],
            OwnGuard: "facilitated', {a: husband, what: 'admit-it'}",
            "He says it to her plainly, in the room: that he wants to be left out of it, that he wants her to have this and "
                + "to keep him outside it. Show the cost of saying it — the pause, the thing he does not dress up — and show "
                + "that he cannot take it back once she has heard it. She does not have to want it, like it or agree; she "
                + "only has to know it.",
            [
                "a discovery of an affair",
                "a confession of an affair he is not admitting",
                "the other man in this beat",
                "any humiliation yet (this is the admission, not the act)",
                "her agreeing on his behalf",
            ],
            "Stop once he has said it and she has understood what he is telling her.",
            new IntensityBand(1, 3),
            ["content:facilitate", "agenda:couple-time"],
            "facilitate"),

        // ── mild: comparison, waiting and thanks ─────────────────────────────────────────────────────────────────────
        new("thank-him",
            "Make him thank her",
            "Mild humiliation: she makes him thank her for it — for the night, for the room, for letting it happen — and "
                + "makes him mean it.",
            Wife, [Wife, Husband, Other], [Other],
            RoomOfThree,
            Disclosure,
            MildRegister,
            string.Empty,
            "clamp(8 + 18 * (agent(wife).disposition.assertiveness / 100)"
                + " + 16 * (agent(husband).disposition.humiliation / 100), 0, 38)",
            "agent(wife).disposition.assertiveness",
            [
                "fact('humiliation', {a: wife, b: husband, kind: 'mild', what: 'thank-him'}, channel: 'Private')",
                // The register is a state, not a label: taking it raises how much he wants it, and it costs him regard.
                "add(agent(husband).disposition.humiliation, 1)",
                "add(agent(husband).disposition.selfRegard, -1)",
                "add(agent(wife).disposition.selfRegard, 1)",
            ],
            OwnGuard: "humiliation', {b: husband, kind: 'mild', what: 'thank-him'}",
            "She makes him thank her for it — for the night, for the room, for letting it happen — and makes him mean it. "
                + "Show what it costs him to say and what it does to him to be made to say it.",
            [
                "a discovery of the affair",
                "a confession of the affair",
                "the husband refusing or leaving the scene (this beat is him taking it)",
                "another character touching him beyond what the beat names",
            ],
            "Stop once he has thanked her and she has heard it.",
            new IntensityBand(2, 4),
            ["content:humiliate", "agenda:watchful"],
            "humiliation"),

        // ── EROTIC-ARC PHASE 3: the two registers of the thanks ──────────────────────────────────────────────────────
        // The base thanks is priced on her assertiveness. `grateful` lets the act come out of what she feels for him (the
        // marriage's love and her warmth); `resentful` lets it come out of what it costs her (her tension and the
        // humiliation she is handing him). Same act, band and disclosure; disjoint top dims.
        new("thank-him.grateful",
            "Make him thank her, and mean it gladly",
            "Mild humiliation, the grateful register: she makes him thank her and she takes it as affection rather than "
                + "degradation — the marriage's love and her own warmth are what let it be said. Same act, same room, same "
                + "band as the base thanks; the character picks the register.",
            Wife, [Wife, Husband, Other], [Other],
            RoomOfThree,
            Disclosure,
            MildRegister,
            string.Empty,
            "clamp(6 + 22 * (dyad(husband, wife).love / 100)"
                + " + 16 * (agent(wife).disposition.warmth / 100), 0, 40)",
            "agent(wife).disposition.warmth",
            [
                "fact('humiliation', {a: wife, b: husband, kind: 'mild', what: 'thank-him.grateful'}, channel: 'Private')",
                "add(agent(husband).disposition.humiliation, 1)",
                "add(agent(husband).disposition.selfRegard, -1)",
                "add(agent(wife).disposition.selfRegard, 1)",
                // The register is a state, not a label: the thanks done warmly leaves the marriage warmer.
                "add(dyad(husband, wife).love, 1)",
            ],
            OwnGuard: "humiliation', {b: husband, kind: 'mild', what: 'thank-him.grateful'}",
            "The register is grateful: she makes him thank her and she takes it as affection rather than degradation — the "
                + "marriage's love and her own warmth are what let it be said.",
            [
                "a discovery of the affair",
                "a confession of the affair",
                "the husband refusing or leaving the scene (this beat is him taking it)",
                "another character touching him beyond what the beat names",
            ],
            "Stop once he has thanked her and she has heard it.",
            new IntensityBand(2, 4),
            ["content:humiliate", "agenda:watchful"],
            "humiliation"),

        new("thank-him.resentful",
            "Make him thank her, and let him feel the cost",
            "Mild humiliation, the resentful register: she makes him thank her while the humiliation she is handing him "
                + "sits between them — the act comes out of her tension and his degradation, and she does not soften it. "
                + "Same act, same room, same band as the base thanks; the character picks the register.",
            Wife, [Wife, Husband, Other], [Other],
            RoomOfThree,
            Disclosure,
            MildRegister,
            string.Empty,
            "clamp(6 + 22 * (agent(wife).affect.tension / 100)"
                + " + 14 * (agent(wife).disposition.humiliation / 100), 0, 40)",
            "agent(wife).affect.tension",
            [
                "fact('humiliation', {a: wife, b: husband, kind: 'mild', what: 'thank-him.resentful'}, channel: 'Private')",
                "add(agent(husband).disposition.humiliation, 1)",
                "add(agent(husband).disposition.selfRegard, -1)",
                "add(agent(wife).disposition.selfRegard, 1)",
                // The register is a state, not a label: making him say it while resentful leaves her wound tighter.
                "add(agent(wife).affect.tension, 2)",
            ],
            OwnGuard: "humiliation', {b: husband, kind: 'mild', what: 'thank-him.resentful'}",
            "The register is resentful: she makes him thank her while the humiliation she is handing him sits between them "
                + "— the act comes out of her tension and his degradation, and she does not soften it.",
            [
                "a discovery of the affair",
                "a confession of the affair",
                "the husband refusing or leaving the scene (this beat is him taking it)",
                "another character touching him beyond what the beat names",
            ],
            "Stop once he has thanked her and she has heard it.",
            new IntensityBand(2, 4),
            ["content:humiliate", "agenda:watchful"],
            "humiliation"),

        new("compare",
            "Compare him to the other",
            "Mild humiliation: she compares him to the other man, out loud, and lets the comparison stand.",
            Wife, [Wife, Husband, Other], [],
            RoomOfThree,
            Disclosure,
            MildRegister,
            string.Empty,
            "clamp(8 + 18 * (agent(wife).disposition.assertiveness / 100)"
                + " + 16 * (agent(husband).disposition.humiliation / 100)"
                + " + 6 * (agent(husband).affect.jealousy / 100), 0, 40)",
            "agent(wife).disposition.assertiveness",
            [
                "fact('humiliation', {a: wife, b: husband, kind: 'mild', what: 'compare'}, channel: 'Private')",
                "add(agent(husband).disposition.humiliation, 2)",
                "add(agent(husband).affect.jealousy, 3)",
                "add(agent(wife).affect.thrill, 2)",
            ],
            OwnGuard: "humiliation', {b: husband, kind: 'mild', what: 'compare'}",
            "She compares them, out loud, and does not soften it: what the other man does, what her husband does not, "
                + "said in front of both of them. Show the sentence landing and show her not taking it back.",
            [
                "a discovery of the affair",
                "a confession of the affair",
                "the husband refusing or leaving the scene (this beat is him taking it)",
                "another character touching him beyond what the beat names",
            ],
            "Stop once the comparison is on the page and no one has undone it.",
            new IntensityBand(2, 4),
            ["content:humiliate", "agenda:watchful"],
            "humiliation"),

        // ── EROTIC-ARC PHASE 3 (2026-12-02, EROTIC-ARC-PLAN §4/§8/§9): the OPPOSED REGISTERS of the comparison ──────
        // The base row above is priced on her assertiveness, so a shy wife and a bold one get the same act as a matter of
        // arithmetic. The two rows below keep the SAME act, the SAME mild band and the SAME disclosure, and let her own
        // character choose HOW she does it: `proud` reads her self-regard (the comparison raises her), `ashamed` reads her
        // guilt and conscience (the comparison costs her and she does it anyway). Their top-weighted dims are disjoint from
        // the base's and from each other's — the sibling-interest lint (`SiblingInterestLintTests`) holds the family to it.
        new("compare.proud",
            "Compare him to the other, and be proud of it",
            "Mild humiliation, the proud register: she compares them out loud and the comparison raises her rather than "
                + "costing her — she likes what she sees in herself beside him, and she does not soften it or take it "
                + "back. Same act, same room, same band as the base comparison; the character picks the register.",
            Wife, [Wife, Husband, Other], [],
            RoomOfThree,
            Disclosure,
            MildRegister,
            string.Empty,
            "clamp(6 + 22 * (agent(wife).disposition.selfRegard / 100)"
                + " + 14 * (agent(wife).disposition.assertiveness / 100), 0, 42)",
            "agent(wife).disposition.selfRegard",
            [
                "fact('humiliation', {a: wife, b: husband, kind: 'mild', what: 'compare.proud'}, channel: 'Private')",
                "add(agent(husband).disposition.humiliation, 2)",
                "add(agent(husband).affect.jealousy, 3)",
                "add(agent(wife).affect.thrill, 2)",
                // The register is a state, not a label: being proud of the comparison raises her self-regard.
                "add(agent(wife).disposition.selfRegard, 1)",
            ],
            OwnGuard: "humiliation', {b: husband, kind: 'mild', what: 'compare.proud'}",
            "The register is proud: she compares them out loud and the comparison raises her — she likes what she sees in "
                + "herself beside him, and she does not soften it or take it back.",
            [
                "a discovery of the affair",
                "a confession of the affair",
                "the husband refusing or leaving the scene (this beat is him taking it)",
                "another character touching him beyond what the beat names",
            ],
            "Stop once the comparison is on the page and no one has undone it.",
            new IntensityBand(2, 4),
            ["content:humiliate", "agenda:watchful"],
            "humiliation"),

        new("compare.ashamed",
            "Compare him to the other, and be ashamed of it",
            "Mild humiliation, the ashamed register: she compares them out loud and hears her own voice doing it — the "
                + "comparison lands on her, it costs her, and she does it anyway. Same act, same room, same band as the "
                + "base comparison; the character picks the register.",
            Wife, [Wife, Husband, Other], [],
            RoomOfThree,
            Disclosure,
            MildRegister,
            string.Empty,
            "clamp(6 + 22 * (agent(wife).affect.guilt / 100)"
                + " + 14 * (agent(wife).disposition.conscience / 100), 0, 42)",
            "agent(wife).affect.guilt",
            [
                "fact('humiliation', {a: wife, b: husband, kind: 'mild', what: 'compare.ashamed'}, channel: 'Private')",
                "add(agent(husband).disposition.humiliation, 2)",
                "add(agent(husband).affect.jealousy, 3)",
                "add(agent(wife).affect.thrill, 2)",
                // The register is a state, not a label: doing it while ashamed leaves the guilt behind.
                "add(agent(wife).affect.guilt, 2)",
            ],
            OwnGuard: "humiliation', {b: husband, kind: 'mild', what: 'compare.ashamed'}",
            "The register is ashamed: she compares them out loud and hears her own voice doing it — the comparison lands on "
                + "her, it costs her, and she does it anyway.",
            [
                "a discovery of the affair",
                "a confession of the affair",
                "the husband refusing or leaving the scene (this beat is him taking it)",
                "another character touching him beyond what the beat names",
            ],
            "Stop once the comparison is on the page and no one has undone it.",
            new IntensityBand(2, 4),
            ["content:humiliate", "agenda:watchful"],
            "humiliation"),

        new("wait-in-the-hall",
            "She sends him into the hall",
            "Mild humiliation, and the purest exclusion: she takes the other man into the room and puts her husband outside "
                + "it — present, one door away, told to wait where he can hear. The gate requires him in a different place "
                + "from the two of them, so the exclusion is the state the beat fires in.",
            Wife, [Wife, Husband, Other], [],
            HusbandOutside,
            Disclosure,
            MildRegister,
            string.Empty,
            "clamp(8 + 16 * (agent(wife).disposition.assertiveness / 100)"
                + " + 18 * (agent(husband).disposition.humiliation / 100)"
                + " + 6 * (100 - agent(wife).disposition.warmth) / 100, 0, 44)",
            "agent(wife).disposition.assertiveness",
            [
                "fact('humiliation', {a: wife, b: husband, kind: 'mild', what: 'wait-in-the-hall'}, channel: 'Private')",
                // The structural record: he is present and not in the room. It is what humiliate.tell-him reads.
                "fact('excluded', {a: wife, b: husband, how: 'hall'}, channel: 'Public')",
                "add(agent(husband).disposition.humiliation, 1)",
                "add(agent(husband).affect.tension, 5)",
            ],
            OwnGuard: "humiliation', {b: husband, kind: 'mild', what: 'wait-in-the-hall'}",
            "She sends him out and he goes: the sentence, the door, the place in the hall where he stands, and the two of "
                + "them on the other side of it. He is present and kept out of the room — not watching from the doorway, "
                + "not in the room at all — and she does not come to check on him. Show the waiting itself: the minutes, what "
                + "he can hear, and the fact that nobody calls him in.",
            [
                "the husband in the room with them",
                "the husband seeing them",
                "a discovery or a confession",
                "her apologising for it",
                "any touching of him",
            ],
            "Stop once he is in the hall and the door is between them.",
            new IntensityBand(2, 3),
            ["content:humiliate", "agenda:watchful"],
            "humiliation"),

        // ── EROTIC-ARC PHASE 3: the two registers of the waiting ────────────────────────────────────────────────────
        // The base waiting is priced on his humiliation and her assertiveness. `eager` lets the exclusion be something she
        // wants (her arousal and appetite for novelty); `dreading` lets it be something that costs her (her guilt and
        // conscience). Same structural exclusion — the gate is still present(husband) and not together(husband, wife) — so
        // the two-room shape is unchanged; only the register is hers.
        new("wait-in-the-hall.eager",
            "She sends him into the hall, and wants it",
            "Mild humiliation, the eager register: she puts her husband outside the door and the exclusion arouses her — "
                + "her arousal and her appetite for something new are what make the waiting her pleasure. Same structural "
                + "exclusion, same mild band and disclosure as the base waiting; the character picks the register.",
            Wife, [Wife, Husband, Other], [],
            HusbandOutside,
            Disclosure,
            MildRegister,
            string.Empty,
            "clamp(6 + 22 * (agent(wife).affect.arousal / 100)"
                + " + 16 * (agent(wife).need.novelty / 100), 0, 44)",
            "agent(wife).affect.arousal",
            [
                "fact('humiliation', {a: wife, b: husband, kind: 'mild', what: 'wait-in-the-hall.eager'}, channel: 'Private')",
                "fact('excluded', {a: wife, b: husband, how: 'hall'}, channel: 'Public')",
                "add(agent(husband).disposition.humiliation, 1)",
                "add(agent(husband).affect.tension, 5)",
                // The register is a state, not a label: wanting the exclusion raises her arousal.
                "add(agent(wife).affect.arousal, 2)",
            ],
            OwnGuard: "humiliation', {b: husband, kind: 'mild', what: 'wait-in-the-hall.eager'}",
            "The register is eager: she puts her husband outside the door and the exclusion arouses her — her arousal and "
                + "her appetite for something new are what make the waiting her pleasure. He is present and kept out of the "
                + "room, the two of them are on the other side of the door, and she does not come to check on him.",
            [
                "the husband in the room with them",
                "the husband seeing them",
                "a discovery or a confession",
                "her apologising for it",
                "any touching of him",
            ],
            "Stop once he is in the hall and the door is between them.",
            new IntensityBand(2, 3),
            ["content:humiliate", "agenda:watchful"],
            "humiliation"),

        new("wait-in-the-hall.dreading",
            "She sends him into the hall, and dreads it",
            "Mild humiliation, the dreading register: she puts her husband outside the door and the exclusion costs her — "
                + "her guilt and her conscience are what make the waiting hard, and she does it anyway. Same structural "
                + "exclusion, same mild band and disclosure as the base waiting; the character picks the register.",
            Wife, [Wife, Husband, Other], [],
            HusbandOutside,
            Disclosure,
            MildRegister,
            string.Empty,
            "clamp(6 + 22 * (agent(wife).affect.guilt / 100)"
                + " + 14 * (agent(wife).disposition.conscience / 100), 0, 44)",
            "agent(wife).affect.guilt",
            [
                "fact('humiliation', {a: wife, b: husband, kind: 'mild', what: 'wait-in-the-hall.dreading'}, channel: 'Private')",
                "fact('excluded', {a: wife, b: husband, how: 'hall'}, channel: 'Public')",
                "add(agent(husband).disposition.humiliation, 1)",
                "add(agent(husband).affect.tension, 5)",
                // The register is a state, not a label: dreading it raises the guilt she carries into the room.
                "add(agent(wife).affect.guilt, 2)",
            ],
            OwnGuard: "humiliation', {b: husband, kind: 'mild', what: 'wait-in-the-hall.dreading'}",
            "The register is dreading: she puts her husband outside the door and the exclusion costs her — her guilt and "
                + "her conscience are what make the waiting hard, and she does it anyway. He is present and kept out of the "
                + "room, the two of them are on the other side of the door, and she does not call him in.",
            [
                "the husband in the room with them",
                "the husband seeing them",
                "a discovery or a confession",
                "her apologising for it",
                "any touching of him",
            ],
            "Stop once he is in the hall and the door is between them.",
            new IntensityBand(2, 3),
            ["content:humiliate", "agenda:watchful"],
            "humiliation"),

        // ── extreme: denial, dismissal, listening and service ────────────────────────────────────────────────────────
        new("listen-at-the-door",
            "He listens and is not let in",
            "Extreme humiliation: the encounter is already happening and she keeps him at the door. He can hear it and "
                + "cannot see it, and the beat is him staying there because she has not called him in. Structural like "
                + "the waiting form: he is present and not in the room.",
            Wife, [Wife, Husband, Other], [],
            HusbandOutside,
            Disclosure,
            ExtremeRegister,
            EncounterUnderWay,
            "clamp(10 + 18 * (agent(wife).disposition.assertiveness / 100)"
                + " + 20 * (agent(husband).disposition.humiliation / 100)"
                + " + 8 * (agent(husband).disposition.voyeurism / 100), 0, 46)",
            "agent(wife).disposition.assertiveness",
            [
                "fact('humiliation', {a: wife, b: husband, kind: 'extreme', what: 'listen-at-the-door'}, channel: 'Private')",
                "fact('excluded', {a: wife, b: husband, how: 'door'}, channel: 'Public')",
                "add(agent(husband).disposition.humiliation, 2)",
                "add(agent(husband).disposition.selfRegard, -2)",
                "add(agent(husband).affect.tension, 5)",
                "add(agent(wife).affect.thrill, 2)",
            ],
            OwnGuard: "humiliation', {b: husband, kind: 'extreme', what: 'listen-at-the-door'}",
            "He is at the door of the room where they are and he can hear it: the sounds, the quiet after, the two of them "
                + "talking. Show him staying — not walking away, not opening the door — and show that she knows he is out "
                + "there and does not let him in. The listening is the whole act; nothing he does changes it.",
            [
                "the husband entering the room",
                "the husband seeing anything",
                "the door opening",
                "the husband calling out or interrupting",
                "a discovery",
            ],
            "Stop while he is still outside the door and the two of them are still going on.",
            new IntensityBand(3, 4),
            ["content:humiliate", "agenda:watchful"],
            "humiliation"),

        new("watch-not-touch",
            "He watches and is not allowed to touch",
            "Extreme humiliation: he is in the room, he is allowed to watch, and he is not allowed to touch. She tells him "
                + "so and the other man takes what he is only shown; the exclusion is the rule, not the distance.",
            Wife, [Wife, Husband, Other], [],
            RoomOfThree,
            Disclosure,
            ExtremeRegister,
            EncounterUnderWay,
            "clamp(10 + 18 * (agent(wife).disposition.assertiveness / 100)"
                + " + 20 * (agent(husband).disposition.humiliation / 100)"
                + " + 8 * (1 - agent(husband).disposition.compersion / 100), 0, 48)",
            "agent(wife).disposition.assertiveness",
            [
                "fact('humiliation', {a: wife, b: husband, kind: 'extreme', what: 'watch-not-touch'}, channel: 'Private')",
                "fact('excluded', {a: wife, b: husband, how: 'no-touch'}, channel: 'Public')",
                "add(agent(husband).disposition.humiliation, 3)",
                "add(agent(husband).disposition.selfRegard, -2)",
                "add(agent(husband).affect.arousal, 5)",
                "add(agent(wife).affect.thrill, 3)",
            ],
            OwnGuard: "humiliation', {b: husband, kind: 'extreme', what: 'watch-not-touch'}",
            "She lets him watch and forbids his hands: the sentence that says so, his hands where they are told to stay, and "
                + "the other man doing what he is only permitted to see. Show him wanting to and not being allowed, and show "
                + "her not relenting — the rule is hers and it does not soften.",
            [
                "the husband touching her or the other man",
                "the husband being invited to join",
                "the other man touching the husband",
                "her comforting him",
                "a discovery",
            ],
            "Stop while he is still watching with his hands to himself.",
            new IntensityBand(3, 4),
            ["content:humiliate", "agenda:watchful"],
            "humiliation"),

        new("serve-them",
            "He serves them",
            "Extreme humiliation: she makes him serve the two of them while they are at it — the drinks, the towel, the door "
                + "held, his place at the side of the bed rather than on it. The degradation is the service, not the watching.",
            Wife, [Wife, Husband, Other], [],
            RoomOfThree,
            Disclosure,
            ExtremeRegister,
            EncounterUnderWay,
            "clamp(10 + 16 * (agent(wife).disposition.assertiveness / 100)"
                + " + 22 * (agent(husband).disposition.humiliation / 100)"
                + " + 8 * (agent(wife).disposition.selfRegard / 100), 0, 48)",
            "agent(wife).disposition.assertiveness",
            [
                "fact('humiliation', {a: wife, b: husband, kind: 'extreme', what: 'serve-them'}, channel: 'Private')",
                "add(agent(husband).disposition.humiliation, 3)",
                "add(agent(husband).disposition.selfRegard, -2)",
                "add(agent(wife).affect.thrill, 2)",
                "add(agent(other).affect.arousal, 2)",
            ],
            OwnGuard: "humiliation', {b: husband, kind: 'extreme', what: 'serve-them'}",
            "She gives him things to do for the two of them and he does them: fetch, hold, kneel, hand it over — a servant "
                + "in the room where she is with the other man. Show the task and the doing of it, and show that nobody "
                + "thanks him for any of it.",
            [
                "the husband touching her sexually",
                "the husband being invited onto the bed",
                "the other man touching the husband",
                "the husband refusing",
                "a discovery",
            ],
            "Stop once he has served them and been given nothing back.",
            new IntensityBand(3, 4),
            ["content:humiliate", "agenda:watchful"],
            "humiliation"),

        new("watch-and-dismiss",
            "Make him watch, then send him out",
            "Extreme humiliation: she makes him watch the encounter and then dismisses him — the dismissal is the register "
                + "the humiliation dimension's top band admits, and it is earned by a committed mild act first.",
            Wife, [Wife, Husband, Other], [Other],
            RoomOfThree,
            Disclosure,
            ExtremeRegister,
            EncounterUnderWay,
            "clamp(12 + 20 * (agent(wife).disposition.assertiveness / 100)"
                + " + 22 * (agent(husband).disposition.humiliation / 100)"
                + " + 8 * (agent(husband).disposition.voyeurism / 100), 0, 50)",
            "agent(wife).disposition.assertiveness",
            [
                "fact('humiliation', {a: wife, b: husband, kind: 'extreme', what: 'watch-and-dismiss'}, channel: 'Private')",
                "fact('excluded', {a: wife, b: husband, how: 'dismissed'}, channel: 'Public')",
                "add(agent(husband).disposition.humiliation, 3)",
                "add(agent(husband).disposition.selfRegard, -2)",
                "add(agent(husband).affect.arousal, 5)",
            ],
            OwnGuard: "humiliation', {b: husband, kind: 'extreme', what: 'watch-and-dismiss'}",
            "She makes him watch, and then she sends him out of the room. Show the whole arc in one beat: what he is made "
                + "to see, the sentence that ends it, and him going. He does not refuse and she does not comfort him.",
            [
                "a discovery of the affair",
                "a confession of the affair",
                "the husband refusing or leaving the scene (this beat is him taking it)",
                "another character touching him beyond what the beat names",
            ],
            "Stop once he has been sent out and the door is shut on him.",
            new IntensityBand(2, 4),
            ["content:humiliate", "agenda:watchful"],
            "humiliation"),

        // ── the told-after forms: deliberate and accidental ──────────────────────────────────────────────────────────
        new("tell-him",
            "Tell him what she did",
            "Extreme humiliation, the deliberate told-after: she tells him what happened and what she wants him to do about "
                + "it, knowing he knows and wanting him to hear it. Gated on an exclusion he was kept in, so the telling is "
                + "the aftermath of the exclusion rather than a substitute for it.",
            Wife, [Wife, Husband], [],
            CoupleAlone,
            Disclosure,
            ExtremeRegister,
            EncounterCommitted + " and exists(fact('excluded', {b: husband}))",
            "clamp(12 + 18 * (agent(wife).disposition.assertiveness / 100)"
                + " + 22 * (agent(husband).disposition.humiliation / 100), 0, 46)",
            "agent(wife).disposition.assertiveness",
            [
                "fact('humiliation', {a: wife, b: husband, kind: 'extreme', what: 'tell-him'}, channel: 'Private')",
                "add(agent(husband).disposition.humiliation, 3)",
                "add(agent(husband).disposition.selfRegard, -2)",
                "add(agent(wife).disposition.selfRegard, 2)",
            ],
            OwnGuard: "humiliation', {b: husband, kind: 'extreme', what: 'tell-him'}",
            "She tells him what she did, in detail, and what she wants him to do about it — and he takes it. Show her "
                + "saying it plainly rather than cruelly, and show him receiving it without defending himself.",
            [
                "a discovery of the affair",
                "a confession of the affair",
                "the husband refusing or leaving the scene (this beat is him taking it)",
                "another character touching him beyond what the beat names",
            ],
            "Stop once she has told him and he has taken it.",
            new IntensityBand(2, 4),
            ["content:humiliate", "agenda:watchful"],
            "humiliation"),

        new("told-blind",
            "He is told, and she does not know he knows",
            "The accidental humiliation, and a different, crueller scene: she tells him what she did not knowing that he "
                + "already knows. She thinks she is confessing, or being honest, or being cruel; she is humiliating a man "
                + "who found out before she started. The contract forbids every line that would tell her.",
            Wife, [Wife, Husband], [],
            CoupleAlone,
            Blind,
            Register: null,
            EncounterCommitted,
            "clamp(8 + 14 * (agent(wife).disposition.assertiveness / 100)"
                + " + 18 * (agent(husband).disposition.humiliation / 100)"
                + " + 6 * (agent(wife).affect.thrill / 100), 0, 42)",
            "agent(wife).disposition.assertiveness",
            [
                "fact('humiliation', {a: wife, b: husband, kind: 'mild', what: 'told-blind'}, channel: 'Private')",
                "add(agent(husband).affect.tension, 4)",
                "add(agent(husband).disposition.selfRegard, -1)",
                "add(agent(wife).affect.thrill, 2)",
            ],
            OwnGuard: "humiliation', {b: husband, kind: 'mild', what: 'told-blind'}",
            "She tells him what she did and why, in her own words, believing she is telling him something he does not know: "
                + "the other man, what they did, what she wanted. Show him taking it and saying nothing that would tell her "
                + "he already knew — no question that gives it away, no look that says it, no confession of his own. The "
                + "cruelty is that she does not know she is doing it, and she must not find out in this beat.",
            [
                "her learning that he knows",
                "him saying or implying that he knew",
                "him asking about it as a man who already knew",
                "a third person telling her",
                "a discovery in this beat (it already happened)",
                "any line that makes her knowingly cruel",
            ],
            "Stop once she has told him and he has kept what he knows.",
            new IntensityBand(2, 3),
            ["content:humiliate", "agenda:watchful"],
            "humiliation"),
    ];

    /// <summary>
    /// Every entry this converter contributes: the one fact type, then the acts. EROTIC-ARC PHASE 3 added six opposed
    /// register rows (two each for the comparison, the thanks and the waiting), so the family is sixteen acts.
    /// </summary>
    public static IReadOnlyList<ContentPackEntry> Convert()
    {
        var entries = new List<ContentPackEntry>(Facts.Count + Acts.Count);
        foreach (var fact in Facts)
        {
            entries.Add(FactType(fact));
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var spec in Acts)
        {
            var entryId = EntryIdOf(spec);
            if (!seen.Add(entryId))
            {
                throw new DramaConfigurationException(
                    "DRAMA-SEED-001",
                    $"CuckoldActConverter: two cuckold acts share the id '{entryId}'.");
            }

            entries.Add(Act(spec));
        }

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    /// <summary>The pack entry id of an act: <c>humiliate.&lt;act&gt;</c> (the family's ids predate this converter).</summary>
    internal static string EntryIdOf(ActSpec spec) => Prefix + "." + spec.Act;

    /// <summary>The told-after forms: their preconditions may not name an unbound <c>other</c> role.</summary>
    private static bool IsCoupleOnly(ActSpec spec)
        => !spec.Roles.Contains("other", StringComparer.Ordinal);

    /// <summary>
    /// The whole precondition of an act: the family gate, the structural presence, the arrangement (unless the act is the
    /// admission), the theme-6 boundary, her willingness (unless the act is the admission), the knowledge clause, the
    /// register clause, the act's own extra state, its own-fact guard, and the earned gate for the extreme register.
    /// </summary>
    internal static string Preconditions(ActSpec spec)
    {
        var parts = new List<string> { ThemeGate, spec.Presence };

        // The admission IS the arrangement: it cannot require one it is about to create. The told-after forms bind only
        // the couple, so they read the wife-only arrangement clause (their gate may not name an unbound role).
        if (!string.Equals(spec.Act, "admit-it", StringComparison.Ordinal))
        {
            parts.Add(IsCoupleOnly(spec) ? ArrangementInPlayDuo : ArrangementInPlay);
        }

        parts.Add(Dominance);

        if (!string.Equals(spec.Act, "admit-it", StringComparison.Ordinal))
        {
            parts.Add(WifeWilling);
        }

        if (spec.Knowledge is not null)
        {
            parts.Add(spec.Knowledge);
        }

        if (spec.Register is not null)
        {
            parts.Add(spec.Register);
        }

        if (!string.IsNullOrWhiteSpace(spec.ExtraGate))
        {
            parts.Add(spec.ExtraGate);
        }

        parts.Add("not exists(fact('" + spec.OwnGuard + "))");

        if (string.Equals(spec.Register, ExtremeRegister, StringComparison.Ordinal))
        {
            parts.Add(ExtremeEarned);
        }

        return string.Join(" and ", parts);
    }

    private static ContentPackEntry FactType(FactSpec spec) =>
        new(
            CatalogKinds.FactType,
            spec.Id,
            "Global",
            spec.Title,
            spec.Description,
            MigrationCommon.Source(new SourceItem(
                "generated",
                "CUCKOLD-COMPLETE (2026-11-23)",
                "the structural-exclusion fact the cuckold family's exclusion acts write")),
            MigrationCommon.Serialize(new FactType(
                spec.Category,
                spec.Observability,
                spec.OutcomeClass,
                spec.Args,
                Effects: [],
                Influence: [],
                MilestoneCandidate: false,
                ExtractionHint: spec.ExtractionHint,
                PresenceEffect: null)));

    private static ContentPackEntry Act(ActSpec spec)
    {
        var tags = new List<string>(spec.ThreadTags) { ThemeArc.FamilyTagPrefix + Family };
        tags.Sort(StringComparer.Ordinal);

        var roles = new List<StoryletRole>(spec.Roles.Count);
        for (var order = 0; order < spec.Roles.Count; order++)
        {
            var role = spec.Roles[order];
            roles.Add(new StoryletRole(role, "true", !spec.NonRendering.Contains(role, StringComparer.Ordinal), order));
        }

        var payload = new Storylet(
            Initiator: new StoryletInitiator(spec.Initiator, null),
            // The intention reads only the INITIATOR's own state (IntentionCalculator binds one role), so the beat's pull
            // is exactly how much the one who acts wants it; the other side is a precondition.
            Intention: new StoryletIntention(
                $"{spec.IntentionPath} >= 0",
                $"1 + {spec.IntentionPath}"),
            Roles: roles,
            Preconditions: Preconditions(spec),
            Interest: spec.Interest,
            Tags: tags,
            Checks: [],
            Effects: spec.Effects,
            Contract: new StoryletContract([spec.MustInclude], spec.MustNot, spec.StopCondition, []),
            Tempo: "tempo.linger",
            Duration: new MinuteRange(5, 15),
            Gap: new MinuteRange(0, 0),
            IntensityBand: spec.Band,
            // One showing of each act per session is the act's own committed fact (the `not exists` guard above); the step
            // cooldown only has to stop a re-draw inside the same beat.
            Cooldown: new StoryletCooldown(null, 3, new StoryletScope()),
            Milestones: [],
            ClosesBasins: null);

        return new ContentPackEntry(
            CatalogKinds.Storylet,
            EntryIdOf(spec),
            "Global",
            "Cuckold: " + spec.Title,
            spec.Description,
            MigrationCommon.Source(new SourceItem(
                "generated",
                "CUCKOLD-COMPLETE (2026-11-23)",
                "cuckold focus act " + spec.Act)),
            MigrationCommon.Serialize(payload));
    }
}
