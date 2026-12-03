using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// PUBLIC-FACADE ACTS (2026-11-23): the acts the <c>public-facade</c> family never had.
/// <para>
/// <b>The defect this closes.</b> <c>tendency.public-facade</c> was promoted by the Party's lean and could ignite, but its
/// only storylets carrying <c>theme:public-facade</c> were the retired <c>theme.public-facade.{spark,pattern,risk,peak,after}</c>
/// chain plus four <c>display.*</c> acts that require a plain <c>displayed</c> fact the exhibitionism family writes first.
/// A live public-facade theme therefore took its slot and had nothing of its own to play: the act reservation's window
/// opened with no act eligible and the theme expired or dudded. These are the family's own beats.
/// </para>
/// <para>
/// <b>The definition is the legacy one, not a summary</b> (RPThemes "Infidelity with Public Facade V4"): the husband is
/// physically present — nearby or within conversational range — and <b>unaware</b>; the transgression happens in an
/// <b>adjacent space</b> (briefly separated at a party) or <b>concealed in plain sight</b> (under a table, behind a
/// counter, hidden from the waist down); exhibitionist behaviour is frequent; afterwards she is composed and projects
/// normalcy. Each of those four sentences is a beat:
/// <list type="number">
/// <item><c>publicfacade.under-cover</c> — concealed in plain sight: a hand or a touch below the table while the husband
/// is in the conversation at the same table. ENTRY act: state only. The table is the world beat
/// <c>world.at-the-table</c>'s <c>at-table</c> fact (or a taken cover / concealment floor — see <see cref="Cover"/>).</item>
/// <item><c>publicfacade.slip-aside</c> — the adjacent space: she and the other man are through the door, the husband still
/// in the party room one room away. ENTRY act: the separation is the state (<c>not together(wife, husband)</c>).</item>
/// <item><c>publicfacade.composed-return</c> — the composed return: she walks back in, takes up the conversation, and the
/// secret comes back with her; writes <see cref="HeldFactType"/>.</item>
/// <item><c>publicfacade.display-unseen</c> — the display under his nose: a flash, a bend, a self-touch with the husband
/// within range and not looking. ENTRY act: state only.</item>
/// <item><c>publicfacade.pretends</c> — the pretends-not-to-know variant (THEME-MODEL §2b): he sees the concealed act and
/// gives no sign at all; writes <c>watched</c> on the Covert channel so she never perceives it.</item>
/// <item><c>publicfacade.knows-she-does-not</c> — the coupling variant (§2b): he knows and she does not know he knows, so
/// the concealment is a performance for an audience of one; the contract forbids any line that tells her.</item>
/// <item><c>publicfacade.composure</c> — the front re-established after either mode (serving, laughing, ordinary
/// conversation), writing <see cref="HeldFactType"/> again so the facade is STATE, not prose.</item>
/// </list>
/// </para>
/// <para>
/// <b>The husband's knowledge is three states, and the acts are how they differ.</b> The unaware (default) acts require
/// the husband present (and, for the in-plain-sight modes, within conversational range) and require that he has not
/// noticed, found evidence, discovered, or learned-and-hidden it. The two knowledge variants are the states THEME-MODEL
/// §2b names for this theme: <c>hides-knows</c> (he sees and gives no sign) and <c>knows-she-does-not</c> (the coupling).
/// They write <c>watched</c> — he sees her unseen — which the acceptance ladder already consumes as a near miss. The
/// variants are one-per-night (they claim the same <see cref="SeenFactType"/>) exactly as the unaware touch is, and the
/// composure closes either register.
/// </para>
/// <para>
/// <b>The discovery branch.</b> Nothing here gates the family's SPARK on the husband's knowledge: a bare
/// <c>noticed</c>/<c>evidence-found</c>/<c>discovered</c> closes only the unaware ACTS (the act-level gate the model
/// asks for) and opens the discovery side — <c>ThemeArc.Past</c> maps this family past only a discovery or a
/// confrontation, never a notice, so the theme is not refused outright for the rest of the night. Once he knows but
/// conceals it, the variants keep the family playable; once he has openly discovered (<c>discovered</c>), the variants
/// close too and the night belongs to <c>public-discovery</c> (its acts write the investigation and the question).
/// </para>
/// <para>
/// <b>Channel and knowledge.</b> Every fact these acts write names the wife and the other man on the <b>Private</b>
/// channel. The engine's point-to-point channel lets a Private fact be perceived only by the agents its args name, so the
/// wife's and the other man's prompts carry what happened and the husband's does not — he renders the surface (the
/// conversation, the party) and is blind to the act. <c>watched</c> is the one exception by design: it is Covert, its
/// covert actor is the husband, and only he perceives it (that is what makes the variants 'unseen'). <c>facade-held</c>
/// is deliberately NOT a husband-side fact: he does not perceive the front that is being held for him.
/// </para>
/// <para>
/// <b>The opposed registers (EROTIC-ARC PHASE 3, 2026-12-02 — EROTIC-ARC-PLAN §4 Phase 3, §8 D1, §9.2/§9.3).</b> The
/// family had three pairs of acts sharing one top-weighted dimension: the concealed touch (<c>under-cover</c> and
/// <c>pretends</c>, her thrill), the display under his nose (<c>display-unseen</c> and <c>knows-she-does-not</c>, her
/// exhibitionism) and the front (<c>composed-return</c> and <c>composure</c>, her confidence). Each pair is ONE moment
/// with two knowledge states, so the character of the wife never chose anything: whichever row cleared the husband's
/// knowledge gate was the row. The three pivots therefore gain the two opposed registers of §9.2/§9.3 —
/// </para>
/// <list type="bullet">
/// <item><c>composed</c> — she does it with nerve. Reads her confidence and her self-regard (the lightest register: the
/// act is steady, the ordinary face is real, the cost is nil).</item>
/// <item><c>shaken</c> — she does it anyway, and it costs her. Reads her tension and her guilt (the act is short, the
/// ordinary face is held on by will, and only the man beside her feels the tremor).</item>
/// <item><c>practised</c> — the front on the composed return: she has done this before and it costs her nothing. Reads her
/// self-regard and her discretion. The base row IS the composed return, so its opposed registers are practice and
/// strain.</item>
/// </list>
/// <para>
/// A register row keeps its base's act, state gate, band, thread tag, roles and <b>committed fact</b> — so the pivot's
/// one-shot guard closes whichever of the three fired, and the registers are alternatives for the same moment, never a
/// ladder. It differs in its own entry id, its own <c>interest</c> over dims disjoint from the base's and its sibling's
/// (<c>SiblingInterestLintTests</c>), its own contract clause naming the register, and one state delta.
/// </para>
/// </summary>
public static class PublicFacadeActConverter
{
    private const string Wife = "wife";
    private const string Other = "other";
    private const string Husband = "husband";

    /// <summary>The family this converter authors acts for.</summary>
    internal const string Family = "public-facade";

    /// <summary>The tag the tendency bias and the act reservation read.</summary>
    internal const string FamilyTag = "theme:public-facade";

    /// <summary>The conceal thread (<see cref="SceneThread.Conceal"/>): keeping it hidden is the spine of most of the acts.</summary>
    internal const string ConcealThread = "agenda:conceal";

    /// <summary>The exposure thread (<see cref="SceneThread.Exposure"/>): the display under his nose.</summary>
    internal const string ExposureThread = "content:display";

    // ── the five fact types ─────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>A touch kept below the table/counter, unseen by the husband in the conversation.</summary>
    internal const string CoverTouchFactType = "facade-cover-touch";

    /// <summary>She and the other man are through the door, the husband still in the party room.</summary>
    internal const string SteppedAsideFactType = "facade-stepped-aside";

    /// <summary>A display the husband is in range of and does not see.</summary>
    internal const string DisplayFactType = "facade-display";

    /// <summary>
    /// A concealed act the husband SEES and does not acknowledge: the knowledge variants' act record (he knows and gives
    /// no sign, or he knows and she does not know he knows). The <c>watched</c> fact is the knowledge state beside it; this
    /// is what happened, and the composure closes it like the unaware modes.
    /// </summary>
    internal const string SeenFactType = "facade-seen";

    /// <summary>
    /// The front is intact: she is composed, engaged, ordinary, and the secret is still hers. This is the fact the
    /// discovery side can read — <c>discovery.evidence-appears</c> accepts a held facade as the trace it finds — so the
    /// facade is state and not just prose.
    /// </summary>
    internal const string HeldFactType = "facade-held";

    /// <summary>
    /// The unaware (default) gate, variant (i). The husband has not noticed a sign, found evidence, discovered the
    /// affair, or reached either knowledge state (<c>hides-knows</c> = he sees and hides it; <c>knows-she-does-not</c> =
    /// he knows and she does not). <c>noticed</c> / <c>evidence-found</c> / <c>discovered</c> are the discovery family's
    /// own writes and the <c>arc.discovery</c> recognizer's reads. Any of them means this is not the UNAWARE facade: a
    /// noticing closes these acts (the act-level gate), and the two knowledge states open the variants instead.
    /// <para>
    /// UNDER-HIS-NOSE (2026-11-23): the gate also reads the model's husband component — "presence without attention" —
    /// as <c>attentiveness &lt;= 45</c>. Without it, the only thing separating an attentive husband from an inattentive one
    /// was the spark's probability, so an attentive husband could still be handed a facade act on a lucky roll. The
    /// unaware variant is for the man whose attention is elsewhere (the oblivious / distracted / watchful presets); the
    /// two knowledge variants are the attentive man who has already seen, and they do NOT carry this ceiling.
    /// </para>
    /// </summary>
    internal static readonly string HusbandUnaware =
        "not exists(fact('noticed', {a: husband, b: wife}))"
        + " and not exists(fact('evidence-found', {a: husband, b: wife}))"
        + " and not exists(fact('discovered', {a: husband, b: wife}))"
        + " and not exists(fact('hides-knows', {a: husband, b: wife}))"
        + " and not exists(fact('knows-she-does-not', {a: husband, b: wife}))"
        + " and agent(husband).disposition.attentiveness <= 45";

    /// <summary>
    /// The knowing-but-concealing gate, variants (ii) and (iii): he knows and gives no sign (<c>hides-knows</c>), or he
    /// knows and she does not know he knows (<c>knows-she-does-not</c>). An OPEN discovery (<c>discovered</c>) closes
    /// both: once he has said it out loud the concealment is over and the night belongs to discovery. Notice and evidence
    /// are deliberately NOT excluded here — they are how he came to know.
    /// </summary>
    internal static readonly string HusbandConcealsKnowledge =
        "(exists(fact('hides-knows', {a: husband, b: wife}))"
        + " or exists(fact('knows-she-does-not', {a: husband, b: wife})))"
        + " and not exists(fact('discovered', {a: husband, b: wife}))";

    /// <summary>
    /// The physical half of "concealed in plain sight", as three equivalent paths:
    /// <list type="bullet">
    /// <item><b>The table.</b> <c>at-table(a: wife, b: other, c: husband)</c> is written by the world beat
    /// <c>world.at-the-table</c>, which seats the three of them at one table — the husband beside his wife, the other man
    /// across from her. It is a FACT because a location's declared <c>surfaces</c> (<c>["floor","seat","table","wall"]</c>)
    /// live in the ScenarioSetup payload and are read by the scene/brief side, not by CEL: the only location member a CEL
    /// expression can read is <c>location(agent).privacy</c> (see <c>CelEvaluator.EvaluatePath</c>). The pack's own
    /// precedent for furniture is exactly this — <c>cover(kind: 'table')</c>, whose converter documents the same gap. The
    /// privacy band keeps the table path inside the party's shared rooms (living-room 20, kitchen 15, game-room 25,
    /// hallway 10) and out of the garden / hot tub / guest room / den, so a stale table fact cannot carry the act into a
    /// private place.
    /// </item>
    /// <item><b>The cover.</b> <c>dyad.concealment &gt;= 20</c> or a committed <c>cover</c> fact: the pair are already
    /// under a table/counter/coat (<c>cover.pair.take</c> sets the dimension to 50). 20 is the floor the display family
    /// already uses.</item>
    /// </list>
    /// </summary>
    internal static readonly string TableAffordance =
        $"(exists(fact('{WorldStoryletConverter.AtTableFactType}', {{a: wife, b: other, c: husband}}))"
        + " and location(wife).privacy <= 45)";

    /// <summary>The two cover paths plus the table: any of them makes the concealed-in-plain-sight mode physical.</summary>
    internal static readonly string Cover =
        "(dyad(wife, other).concealment >= 20"
        + " or exists(fact('cover', {a: wife, b: other}))"
        + " or " + TableAffordance + ")";

    /// <summary>One fact type this converter writes.</summary>
    internal sealed record FactSpec(
        string Id,
        string Title,
        string Description,
        FactCategory Category,
        FactObservability Observability,
        OutcomeClass OutcomeClass,
        IReadOnlyList<FactArg> Args,
        IReadOnlyList<string> Effects,
        string ExtractionHint);

    internal static readonly IReadOnlyList<FactSpec> Facts =
    [
        new(CoverTouchFactType,
            "A touch kept under cover",
            "The wife's hand, or a touch, finds the other man below the table or the counter while her husband is in the "
            + "conversation: hidden from the waist down, unseen by the man sitting with them. `a` is the wife, `b` the "
            + "other man, `how` what was done under the cover.",
            FactCategory.LoadBearing, FactObservability.Observable, OutcomeClass.Perception,
            [new FactArg("a", FactArgType.Agent, true), new FactArg("b", FactArgType.Agent, true), new FactArg("how", FactArgType.Text, true)],
            ["add(agent(a).affect.thrill, 2)", "add(agent(a).affect.arousal, 2)", "add(agent(b).affect.arousal, 2)"],
            "Never extracted. The public-facade focus act writes it (channel Private: the wife and the other man "
            + "perceive it; the husband in the conversation does not)."),
        new(SteppedAsideFactType,
            "Briefly separated at the party",
            "The wife and the other man are through the door — the hallway, the garden, the den — while the husband is "
            + "still in the party room one room away. The leaving was casual and nobody explained it. `a` is the wife, "
            + "`b` the other man, `where` the room they stepped into.",
            FactCategory.Texture, FactObservability.Observable, OutcomeClass.Presence,
            [new FactArg("a", FactArgType.Agent, true), new FactArg("b", FactArgType.Agent, true), new FactArg("where", FactArgType.Text, true)],
            [],
            "Never extracted. The public-facade focus act writes it (channel Private)."),
        new(DisplayFactType,
            "A display he is looking past",
            "The wife shows the other man something — a flash, a bend held too long, a hand between her legs — with her "
            + "husband within conversational range and not looking. `a` is the wife, `b` the other man, `what` the display.",
            FactCategory.Texture, FactObservability.Observable, OutcomeClass.Presence,
            [new FactArg("a", FactArgType.Agent, true), new FactArg("b", FactArgType.Agent, true), new FactArg("what", FactArgType.Text, true)],
            ["add(agent(a).affect.thrill, 3)"],
            "Never extracted. The public-facade focus act writes it (channel Private: the husband is in range, and blind)."),
        new(SeenFactType,
            "A concealment he sees and does not acknowledge",
            "The wife carries on the concealed act with her husband present and KNOWING — he sees it and gives no sign, "
            + "or he knows and she does not know he knows — so the concealment is performed for an audience of one. `a` is "
            + "the wife, `b` the other man, `how` what she did under the cover.",
            FactCategory.Texture, FactObservability.Observable, OutcomeClass.Presence,
            [new FactArg("a", FactArgType.Agent, true), new FactArg("b", FactArgType.Agent, true), new FactArg("how", FactArgType.Text, true)],
            ["add(agent(a).affect.thrill, 3)"],
            "Never extracted. The public-facade knowledge variants write it (channel Private: the wife and the other man "
            + "perceive what she did; the husband's knowledge is the separate Covert `watched` fact)."),
        new(HeldFactType,
            "The front is intact",
            "The wife is composed and ordinary in front of her husband — serving, laughing, talking about something else "
            + "— and the secret is still hers. `a` is the wife, `b` the other man who shares it, `how` the composure she "
            + "put back on.",
            FactCategory.LoadBearing, FactObservability.Interpretive, OutcomeClass.Perception,
            [new FactArg("a", FactArgType.Agent, true), new FactArg("b", FactArgType.Agent, true), new FactArg("how", FactArgType.Text, true)],
            ["add(agent(a).affect.confidence, 2)"],
            "Never extracted. The public-facade focus act writes it (channel Private: the wife and the other man know the "
            + "front is held; the husband perceives only the ordinary evening)."),
    ];

    // ── the acts ────────────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>One act: everything the payload needs, in one table the generator and the tests read.</summary>
    /// <param name="EntryId">The pack entry id (<c>publicfacade.&lt;act&gt;</c>).</param>
    /// <param name="Title">The catalogue title.</param>
    /// <param name="Description">The catalogue description.</param>
    /// <param name="ThreadTag">The thread tag: <c>agenda:conceal</c> or <c>content:display</c>.</param>
    /// <param name="Renders">Which roles render (see <see cref="StoryletRole.Renders"/>).</param>
    /// <param name="StateGate">The act's own state preconditions (the family gate is added by the generator).</param>
    /// <param name="Interest">The interest expression, reading her state and the husband's inattention.</param>
    /// <param name="IntentionPath">The initiator's own state the intention reads.</param>
    /// <param name="Effects">The facts and state the beat writes.</param>
    /// <param name="MustInclude">The one contract clause.</param>
    /// <param name="MustNot">The contract's prohibitions.</param>
    /// <param name="Stop">The stopping condition.</param>
    /// <param name="Band">The intensity band (visual/social unless the beat names a touch).</param>
    /// <param name="CovertActions">The beat's covert actions: the knowledge variants declare the husband watching unseen, so
    /// the Covert <c>watched</c> fact is perceived by him alone. Every act states it explicitly (an empty list for the acts
    /// with no covert action); there is no default, so a beat can never quietly lose its perception declaration.</param>
    /// <param name="ExtraTags">Tags beyond the family and thread tags.</param>
    internal sealed record ActSpec(
        string EntryId,
        string Title,
        string Description,
        string ThreadTag,
        IReadOnlyList<bool> Renders,
        string StateGate,
        string Interest,
        string IntentionPath,
        IReadOnlyList<string> Effects,
        string MustInclude,
        IReadOnlyList<string> MustNot,
        string Stop,
        IntensityBand Band,
        IReadOnlyList<CovertAction> CovertActions,
        IReadOnlyList<string>? ExtraTags = null);

    internal static readonly IReadOnlyList<ActSpec> Acts =
    [
        // ── 1. concealed in plain sight: the hand under the table ────────────────────────────────────────────────────
        new("publicfacade.under-cover",
            "Public facade: a hand under the table",
            "The husband is at the table with them, mid-conversation, and the wife's hand finds the other man under the "
            + "cover of the cloth: a touch kept below the table while she answers her husband normally. ENTRY act: state "
            + "only — the husband present and unaware, the pair together, and the table (or a taken cover) is the whole "
            + "gate.",
            ConcealThread,
            [true, true, true],
            "present(wife) and present(other) and present(husband)"
            + " and together(wife, other) and together(wife, husband)"
            + " and " + Cover
            + " and " + HusbandUnaware
            + $" and not exists(fact('{CoverTouchFactType}', {{a: wife, b: other}}))",
            Interest(thrill: 14, exhibitionism: 12, receptivity: 8, novelty: 0, confidence: 0),
            "agent(wife).affect.thrill",
            [
                $"fact('{CoverTouchFactType}', {{a: wife, b: other, how: 'her hand under the table'}}, channel: 'Private')",
                "add(agent(wife).affect.thrill, 2)",
            ],
            "Her husband is at the table with them — the three of them seated at it, close enough to be part of the same "
            + "conversation — and he does not see what her hand is doing under it. The touch stays below the table line, "
            + "the cloth or her own body between it and the room, and her face stays in the conversation while it happens.",
            ["the husband seeing or noticing the touch", "the touch acknowledged out loud between them",
             "undressing", "any climax", "a private room or a closed door", "leaving the table"],
            "Stop while her husband is still talking and does not know.",
            new IntensityBand(2, 3),
            CovertActions: []),

        // ── EROTIC-ARC PHASE 3 (2026-12-02): the opposed registers of the concealed touch ───────────────────────────
        // The base row above prices the touch on her thrill; the two rows below keep the SAME act, the SAME table/cover
        // gate, the SAME unaware-husband gate, the SAME band and the SAME committed `facade-cover-touch` record (so a
        // night plays one of the three), and let her character choose the register: `composed` (the nerve and the
        // self-regard that make it steady) or `shaken` (the tension and the guilt it costs her while she does it anyway).
        new("publicfacade.under-cover.composed",
            "Public facade: a hand under the table, and steady",
            "The husband is at the table with them, mid-conversation, and her hand finds the other man under the cover of "
            + "the cloth while she answers her husband normally — and it is her NERVE that carries it: her confidence and "
            + "her self-regard make the hand steady, the voice level and the smile real. The composed register of the "
            + "concealed touch: same act, same gate, same band as the base touch.",
            ConcealThread,
            [true, true, true],
            "present(wife) and present(other) and present(husband)"
            + " and together(wife, other) and together(wife, husband)"
            + " and " + Cover
            + " and " + HusbandUnaware
            + $" and not exists(fact('{CoverTouchFactType}', {{a: wife, b: other}}))",
            "clamp(6 + 24 * (agent(wife).affect.confidence / 100)"
            + " + 14 * (agent(wife).disposition.selfRegard / 100)"
            + " + 6 * (1 - agent(husband).affect.tension / 100), 0, 44)",
            "agent(wife).affect.confidence",
            [
                $"fact('{CoverTouchFactType}', {{a: wife, b: other, how: 'her hand under the table, steady while she answers him'}}, channel: 'Private')",
                "add(agent(wife).affect.thrill, 2)",
                // The register is a state, not a label: the nerve she used is still hers afterwards.
                "add(agent(wife).affect.confidence, 1)",
            ],
            "The register is composed: her husband is at the table with them and her hand is under it, and it is her "
            + "nerve that carries the moment — she answers him in a level voice, she does not stumble over the question, "
            + "and the smile she gives the room is real. Show the steadiness as the erotic thing it is: the more ordinary "
            + "her face, the more the hand is doing. The touch stays below the table line, and he does not see it.",
            ["the husband seeing or noticing the touch", "the touch acknowledged out loud between them",
             "undressing", "any climax", "a private room or a closed door", "leaving the table",
             "any tremor, stumble or held breath that gives her away"],
            "Stop while her husband is still talking and does not know, and her face has not changed.",
            new IntensityBand(2, 3),
            CovertActions: []),

        new("publicfacade.under-cover.shaken",
            "Public facade: a hand under the table, and not quite steady",
            "The husband is at the table with them, mid-conversation, and her hand finds the other man under the cover of "
            + "the cloth — and it costs her: her tension and her guilt are what she is carrying while she keeps her voice "
            + "level, and the effort shows only to the man beside her. The shaken register of the concealed touch: same "
            + "act, same gate, same band as the base touch.",
            ConcealThread,
            [true, true, true],
            "present(wife) and present(other) and present(husband)"
            + " and together(wife, other) and together(wife, husband)"
            + " and " + Cover
            + " and " + HusbandUnaware
            + $" and not exists(fact('{CoverTouchFactType}', {{a: wife, b: other}}))",
            "clamp(6 + 24 * (agent(wife).affect.tension / 100)"
            + " + 16 * (agent(wife).affect.guilt / 100)"
            + " + 6 * (1 - agent(husband).affect.tension / 100), 0, 44)",
            "agent(wife).affect.tension",
            [
                $"fact('{CoverTouchFactType}', {{a: wife, b: other, how: 'her hand under the table, not quite steady'}}, channel: 'Private')",
                "add(agent(wife).affect.thrill, 2)",
                // The register is a state, not a label: doing it while it costs her leaves the guilt behind.
                "add(agent(wife).affect.guilt, 1)",
            ],
            "The register is shaken: her husband is at the table with them and her hand is under it, and the doing of it "
            + "costs her — her breath is not quite even, the second sentence comes out a beat late, and she is aware of "
            + "every inch of the table between her face and her hand. Only the other man can feel the tremor; her husband "
            + "hears a wife answering a question. The effort is the scene, and it stays hidden from him.",
            ["the husband seeing or noticing the touch", "the touch acknowledged out loud between them",
             "undressing", "any climax", "a private room or a closed door", "leaving the table"],
            "Stop while her husband is still talking and does not know, and the effort of it is still on her.",
            new IntensityBand(2, 3),
            CovertActions: []),

        // ── 2. the adjacent space: briefly separated at the party ───────────────────────────────────────────────────
        new("publicfacade.slip-aside",
            "Public facade: she steps into the next room with him",
            "The party is loud enough that leaving it for a minute is nothing: she and the other man are in the hallway, "
            + "the garden, the den — the husband still in the party room one room away — and neither of them says how "
            + "long they will be. ENTRY act: the separation IS the state (<c>not together(wife, husband)</c>).",
            ConcealThread,
            // The husband stays in the party room: he is bound (the gate names him) but does not render this beat.
            [true, true, false],
            "present(wife) and present(other) and present(husband)"
            + " and together(wife, other) and not together(wife, husband)"
            + " and " + HusbandUnaware
            + $" and not exists(fact('{SteppedAsideFactType}', {{a: wife, b: other}}))",
            Interest(thrill: 12, exhibitionism: 0, receptivity: 8, novelty: 12, confidence: 0),
            "agent(wife).need.novelty",
            [
                $"fact('{SteppedAsideFactType}', {{a: wife, b: other, where: 'the next room'}}, channel: 'Private')",
                "add(agent(wife).affect.thrill, 2)",
            ],
            "The party is one room away and her husband is still in it. She and the other man are through the door — the "
            + "hallway, the garden, the den — close enough that the party is still audible and far enough that nobody can "
            + "see them. The leaving is casual, and nobody explains it.",
            ["the husband following them", "the husband noticing her go", "a room the party cannot reach",
             "a door that shuts the party out for long", "any climax"],
            "Stop when they are through the door and the party is still going on without them.",
            new IntensityBand(2, 3),
            CovertActions: []),

        // ── 3. the composed return ──────────────────────────────────────────────────────────────────────────────────
        new("publicfacade.composed-return",
            "Public facade: she comes back talking",
            "She walks back into the room where her husband is, picks up the thread of the conversation, and gives him "
            + "nothing to ask about: the secret comes back in with her and sits down at the table. The return the "
            + "adjacent-space mode is built around; it writes <c>facade-held</c>.",
            ConcealThread,
            // She and her husband render; the other man is bound only because the fact names him.
            [true, false, true],
            "present(wife) and present(husband) and together(wife, husband)"
            + " and " + HusbandUnaware
            + $" and exists(fact('{SteppedAsideFactType}', {{a: wife}}))"
            + $" and not exists(fact('{HeldFactType}', {{a: wife}}))",
            Interest(thrill: 8, exhibitionism: 0, receptivity: 0, novelty: 0, confidence: 12, guilt: 10),
            "agent(wife).affect.confidence",
            [
                $"fact('{HeldFactType}', {{a: wife, b: other, how: 'she came back talking'}}, channel: 'Private')",
                "add(agent(wife).affect.confidence, 2)",
                "add(agent(wife).affect.guilt, 1)",
            ],
            "She comes back into the room where her husband is and takes up the evening again as if she never left it: "
            + "the same glass, a question about the game, a laugh at the right moment. Nothing on her face is new, and he "
            + "asks her nothing.",
            ["the husband asking where she was", "the husband noticing anything", "a confession",
             "the other man following her back into the conversation", "any visible guilt or flush"],
            "Stop when she is back in the conversation and he has not asked.",
            new IntensityBand(1, 2),
            CovertActions: []),

        // ── EROTIC-ARC PHASE 3: the opposed registers of the composed return ─────────────────────────────────────────
        // The return is already the composed act, so its opposed registers are the PRACTISED front (she has done this
        // before; she is good at it, and it costs her nothing) and the SHAKEN one (she nearly gives herself away). Same
        // act, same gate, same band, same committed `facade-held` record, so a night plays one of the three.
        new("publicfacade.composed-return.practised",
            "Public facade: she comes back talking, and it is practice",
            "She walks back into the room where her husband is and picks the thread of the conversation up without a "
            + "seam — because she is practised at this. The practised register of the composed return: her self-regard and "
            + "her discretion are the reason it is effortless, and nothing on her face is new.",
            ConcealThread,
            [true, false, true],
            "present(wife) and present(husband) and together(wife, husband)"
            + " and " + HusbandUnaware
            + $" and exists(fact('{SteppedAsideFactType}', {{a: wife}}))"
            + $" and not exists(fact('{HeldFactType}', {{a: wife}}))",
            "clamp(6 + 24 * (agent(wife).disposition.selfRegard / 100)"
            + " + 14 * (agent(wife).disposition.discretion / 100)"
            + " + 6 * (1 - agent(husband).affect.tension / 100), 0, 40)",
            "agent(wife).disposition.selfRegard",
            [
                $"fact('{HeldFactType}', {{a: wife, b: other, how: 'she came back talking, as if she had never left'}}, channel: 'Private')",
                "add(agent(wife).affect.confidence, 2)",
                // The register is a state, not a label: a front that costs her nothing leaves her more sure of herself.
                "add(agent(wife).disposition.selfRegard, 1)",
            ],
            "The register is practised: she comes back into the room where her husband is and takes up the evening as if "
            + "she had never left it — the same glass, a question about the game, a laugh at the right moment — and it is "
            + "effortless because she has done this before. Show the seamlessness as the slightly frightening thing it is: "
            + "nothing is rehearsed out loud, and nothing is out of place. He asks her nothing because there is nothing on "
            + "her to ask about.",
            ["the husband asking where she was", "the husband noticing anything", "a confession",
             "the other man following her back into the conversation", "any visible guilt or flush",
             "any hesitation, any moment of not knowing what to say"],
            "Stop when she is back in the conversation and he has not asked, and she has not missed a beat.",
            new IntensityBand(1, 2),
            CovertActions: []),

        new("publicfacade.composed-return.shaken",
            "Public facade: she comes back talking, and nearly does not manage it",
            "She walks back into the room where her husband is and picks the conversation up late — a beat behind, a "
            + "flush she blames on the heat — and carries it off by will. The shaken register of the composed return: her "
            + "tension and her guilt are what she is holding down, and the front costs her.",
            ConcealThread,
            [true, false, true],
            "present(wife) and present(husband) and together(wife, husband)"
            + " and " + HusbandUnaware
            + $" and exists(fact('{SteppedAsideFactType}', {{a: wife}}))"
            + $" and not exists(fact('{HeldFactType}', {{a: wife}}))",
            "clamp(6 + 24 * (agent(wife).affect.tension / 100)"
            + " + 16 * (agent(wife).affect.guilt / 100)"
            + " + 6 * (1 - agent(husband).affect.tension / 100), 0, 40)",
            "agent(wife).affect.tension",
            [
                $"fact('{HeldFactType}', {{a: wife, b: other, how: 'she came back talking, a beat late'}}, channel: 'Private')",
                "add(agent(wife).affect.confidence, 1)",
                // The register is a state, not a label: holding the front down while it costs her leaves the guilt.
                "add(agent(wife).affect.guilt, 1)",
            ],
            "The register is shaken: she comes back into the room where her husband is and the first sentence comes out a "
            + "beat late — she has to reach for the thread, and the flush she blames on the heat is still there. She "
            + "carries it off by will: the glass, the question about the game, the laugh a half-second behind his. Show "
            + "the effort and show him not asking, because a wife who is a little flushed from the heat is not a "
            + "question.",
            ["the husband asking where she was", "the husband noticing anything", "a confession",
             "the other man following her back into the conversation", "any visible guilt or flush"],
            "Stop when she is back in the conversation and he has not asked, and she has got her breath back.",
            new IntensityBand(1, 2),
            CovertActions: []),

        // ── 4. the display under his nose ───────────────────────────────────────────────────────────────────────────
        new("publicfacade.display-unseen",
            "Public facade: a display he is looking past",
            "Her husband is close enough to touch and looking somewhere else, and she gives the other man a display he "
            + "should not be shown: a flash, a bend, a hand where it should not be, held while her husband keeps talking. "
            + "ENTRY act: state only.",
            ExposureThread,
            [true, true, true],
            "present(wife) and present(other) and present(husband)"
            + " and together(wife, other) and together(wife, husband)"
            + " and " + Cover
            + " and " + HusbandUnaware
            + $" and not exists(fact('{DisplayFactType}', {{a: wife, b: other}}))",
            Interest(thrill: 10, exhibitionism: 14, receptivity: 0, novelty: 0, confidence: 0, attention: 8),
            "agent(wife).disposition.exhibitionism",
            [
                $"fact('{DisplayFactType}', {{a: wife, b: other, what: 'a flash from under his nose'}}, channel: 'Private')",
                "add(agent(wife).affect.thrill, 3)",
                "add(agent(other).affect.arousal, 2)",
            ],
            "Her husband is within conversational range and not looking, and she shows the other man something he should "
            + "not be shown — a flash of breast or thigh, a bend held a beat too long, a hand between her legs. The "
            + "display is aimed at the man who sees it and depends on the man who does not; his voice is still in the "
            + "conversation while it happens.",
            ["the husband seeing the display", "the display acknowledged out loud between them", "public nudity",
             "undressing fully", "any sexual act"],
            "Stop when he has seen it and her husband has not turned round.",
            new IntensityBand(2, 3),
            CovertActions: [],
            ExtraTags: ["agenda:attention-seeking"]),

        // ── EROTIC-ARC PHASE 3: the opposed registers of the display under his nose ──────────────────────────────────
        // Same display, same cover/table gate, same unaware-husband gate, same band, same committed `facade-display`
        // record. `composed` is the display given with nerve (confidence and self-regard); `shaken` is the display given
        // at a cost (tension and guilt) with the same ordinary face held over it.
        new("publicfacade.display-unseen.composed",
            "Public facade: a display he is looking past, given with nerve",
            "Her husband is close enough to touch and looking somewhere else, and she gives the other man a display he "
            + "should not be shown — a held thing, aimed, with her eyes on him while she does it. The composed register: "
            + "her confidence and her self-regard are the reason it is steady, and the conversation never wavers.",
            ExposureThread,
            [true, true, true],
            "present(wife) and present(other) and present(husband)"
            + " and together(wife, other) and together(wife, husband)"
            + " and " + Cover
            + " and " + HusbandUnaware
            + $" and not exists(fact('{DisplayFactType}', {{a: wife, b: other}}))",
            "clamp(6 + 24 * (agent(wife).affect.confidence / 100)"
            + " + 14 * (agent(wife).disposition.selfRegard / 100)"
            + " + 6 * (1 - agent(husband).affect.tension / 100), 0, 44)",
            "agent(wife).affect.confidence",
            [
                $"fact('{DisplayFactType}', {{a: wife, b: other, what: 'a display given with nerve, under his nose'}}, channel: 'Private')",
                "add(agent(wife).affect.thrill, 3)",
                "add(agent(other).affect.arousal, 2)",
                // The register is a state, not a label: the nerve she used is still hers afterwards.
                "add(agent(wife).affect.confidence, 1)",
            ],
            "The register is composed: her husband is within conversational range and not looking, and she shows the "
            + "other man something he should not be shown — a lifted hem, a slow bend, a hand where it should not be — "
            + "with her eyes on the man who sees it and her voice still in the conversation with the man who does not. "
            + "Show the steadiness: the held thing held, the sentence finished, no rush to put herself back together. The "
            + "display depends on the man who cannot see it and is aimed at the man who can.",
            ["the husband seeing the display", "the display acknowledged out loud between them", "public nudity",
             "undressing fully", "any sexual act", "any flinch or glance that would give her away"],
            "Stop when he has seen it and her husband has not turned round, and her face has not changed.",
            new IntensityBand(2, 3),
            CovertActions: [],
            ExtraTags: ["agenda:attention-seeking"]),

        new("publicfacade.display-unseen.shaken",
            "Public facade: a display he is looking past, and her hands are not steady",
            "Her husband is close enough to touch and looking somewhere else, and she gives the other man a display he "
            + "should not be shown — and it costs her: her tension and her guilt are under it, and the ordinary face she "
            + "holds over it is the effort. The shaken register of the display under his nose.",
            ExposureThread,
            [true, true, true],
            "present(wife) and present(other) and present(husband)"
            + " and together(wife, other) and together(wife, husband)"
            + " and " + Cover
            + " and " + HusbandUnaware
            + $" and not exists(fact('{DisplayFactType}', {{a: wife, b: other}}))",
            "clamp(6 + 24 * (agent(wife).affect.tension / 100)"
            + " + 16 * (agent(wife).affect.guilt / 100)"
            + " + 6 * (1 - agent(husband).affect.tension / 100), 0, 44)",
            "agent(wife).affect.tension",
            [
                $"fact('{DisplayFactType}', {{a: wife, b: other, what: 'a display given at a cost, under his nose'}}, channel: 'Private')",
                "add(agent(wife).affect.thrill, 3)",
                "add(agent(other).affect.arousal, 2)",
                // The register is a state, not a label: giving it while it costs her leaves the guilt behind.
                "add(agent(wife).affect.guilt, 1)",
            ],
            "The register is shaken: her husband is within conversational range and not looking, and she gives the other "
            + "man a display he should not be shown — and the doing of it costs her, so the display is short, her hand is "
            + "not quite steady, and she puts herself back together at once. Show the ordinary face as work: the sentence "
            + "she has to start again, the swallow, the glance at her husband she does not let become a look. He sees "
            + "only a wife at a party, a little warm.",
            ["the husband seeing the display", "the display acknowledged out loud between them", "public nudity",
             "undressing fully", "any sexual act"],
            "Stop when he has seen it and her husband has not turned round, and she has got herself back together.",
            new IntensityBand(2, 3),
            CovertActions: [],
            ExtraTags: ["agenda:attention-seeking"]),

        // ── 4b. the knowledge variants: he knows, and the concealment changes register ───────────────────────────────
        // THEME-MODEL §2b: "Under his nose | unaware | pretends not to know — he sees, gives no sign; or knows and she
        // doesn't, which makes the concealment a performance for an audience of one." The base acts above are variant (i),
        // the unaware husband. These two are variants (ii) and (iii): they replace the unaware touch (same physical scene,
        // same Cover gate), write the Covert `watched` fact (he sees her unseen) and the `facade-seen` act record, and the
        // composure closes either register.
        new("publicfacade.pretends",
            "Public facade: he watches and gives no sign",
            "Her husband is at the table with them and he sees what her hand is doing under it — and gives no sign at "
            + "all: no reaction, no comment, no change in what he is doing. She does not catch him watching. The "
            + "pretends-not-to-know variant (§2b): the concealment continues for an audience of one who already knows; it "
            + "writes <c>watched</c>, so the wife never perceives that he saw.",
            ConcealThread,
            [true, true, true],
            "present(wife) and present(other) and present(husband)"
            + " and together(wife, other) and together(wife, husband)"
            + " and " + Cover
            + " and exists(fact('hides-knows', {a: husband, b: wife}))"
            + " and not exists(fact('discovered', {a: husband, b: wife}))"
            + $" and not exists(fact('{SeenFactType}', {{a: wife, b: other}}))",
            Interest(thrill: 14, exhibitionism: 12, receptivity: 8, novelty: 0, confidence: 0),
            "agent(wife).affect.thrill",
            [
                $"fact('{SeenFactType}', {{a: wife, b: other, how: 'a touch under the table he watches and does not acknowledge'}}, channel: 'Private')",
                "fact('watched', {a: husband, b: wife}, channel: 'Covert')",
                "add(agent(wife).affect.thrill, 3)",
            ],
            "Her husband is at the table with them and he sees what her hand is doing under it — and gives no sign at all: "
            + "no reaction, no comment, no change in what he is doing. She does not catch him watching, and neither of them "
            + "acknowledges the touch. Show the ordinary conversation and the thing he is watching under it.",
            ["the husband giving any sign that he saw", "the wife catching him watching",
             "the touch acknowledged out loud between them", "undressing", "any climax",
             "a private room or a closed door", "leaving the table"],
            "Stop when the touch has been seen by him and he has given no sign.",
            new IntensityBand(2, 3),
            CovertActions:
            [
                new CovertAction("watch", Husband, "He watches the concealed touch under the table and gives no sign.", []),
            ]),

        new("publicfacade.knows-she-does-not",
            "Public facade: she performs for the one who knows",
            "He knows what she is doing under the table and she does not know he knows: she works the concealment exactly as "
            + "she would if he were blind, and he is the audience of one she never sees. The coupling variant (§2b): every "
            + "line is written from inside her ignorance, and no line may tell her. It writes <c>watched</c>, so the wife "
            + "never perceives that he saw.",
            ConcealThread,
            [true, true, true],
            "present(wife) and present(other) and present(husband)"
            + " and together(wife, other) and together(wife, husband)"
            + " and " + Cover
            + " and exists(fact('knows-she-does-not', {a: husband, b: wife}))"
            + " and not exists(fact('discovered', {a: husband, b: wife}))"
            + $" and not exists(fact('{SeenFactType}', {{a: wife, b: other}}))",
            Interest(thrill: 12, exhibitionism: 14, receptivity: 0, novelty: 0, confidence: 6),
            "agent(wife).disposition.exhibitionism",
            [
                $"fact('{SeenFactType}', {{a: wife, b: other, how: 'a concealment performed for the man who knows'}}, channel: 'Private')",
                "fact('watched', {a: husband, b: wife}, channel: 'Covert')",
                "add(agent(wife).affect.thrill, 3)",
            ],
            "She works the concealment the way she would if her husband were blind — the hand under the table, the face in "
            + "the conversation, the small risks she thinks nobody sees — unaware that he knows exactly what she is doing. "
            + "He watches, he knows, and she never learns it in this beat: every line is written from inside her ignorance.",
            ["any line that tells her he is watching or that he knows",
             "her behaving as though she knows she has an audience",
             "the husband giving any sign that he knows",
             "the wife catching him watching",
             "the touch acknowledged out loud between them",
             "undressing", "any climax", "a private room or a closed door", "leaving the table"],
            "Stop while she still believes he knows nothing.",
            new IntensityBand(2, 3),
            CovertActions:
            [
                new CovertAction(
                    "watch",
                    Husband,
                    "He watches the concealment knowing she does not know he knows.",
                    []),
            ]),

        // ── 5. the composure: after either mode, the front goes back up ─────────────────────────────────────────────
        new("publicfacade.composure",
            "Public facade: the front holds",
            "Afterwards she serves, laughs and asks after the host's garden: the ordinary machinery of the evening, run in "
            + "front of a husband who gives nothing away — unaware, or knowing and pretending not to. It writes "
            + "<c>facade-held</c> after any of the modes, so the facade is a state the discovery side can read rather than a "
            + "sentence in the prose.",
            ConcealThread,
            // She and her husband render; the other man is bound only because the fact names him.
            [true, false, true],
            "present(wife) and present(husband) and together(wife, husband)"
            + " and (" + HusbandUnaware + " or " + HusbandConcealsKnowledge + ")"
            + $" and (exists(fact('{CoverTouchFactType}', {{a: wife}}))"
            + $" or exists(fact('{DisplayFactType}', {{a: wife}}))"
            + $" or exists(fact('{SeenFactType}', {{a: wife}})))"
            + $" and not exists(fact('{HeldFactType}', {{a: wife}}))",
            Interest(thrill: 10, exhibitionism: 0, receptivity: 8, novelty: 0, confidence: 12),
            "agent(wife).affect.confidence",
            [
                $"fact('{HeldFactType}', {{a: wife, b: other, how: 'she served and laughed'}}, channel: 'Private')",
                "add(agent(wife).affect.confidence, 2)",
                "add(agent(wife).affect.thrill, 1)",
            ],
            "Nothing has happened, as far as the room knows: she is serving or laughing or asking about something "
            + "ordinary, and her husband is talking to her as if the evening is normal, and the room has no reason to think "
            + "otherwise. The secret is the only thing in the room he is not showing, and she keeps it there — whether he "
            + "has seen nothing, or has seen everything and said nothing.",
            ["the husband giving any sign that he saw or knows", "any line that tells her he knows",
             "a confession", "the other man claiming her attention in this beat", "any visible guilt", "a private room"],
            "Stop when the ordinary evening is running again and he believes it.",
            new IntensityBand(1, 2),
            CovertActions: []),
    ];

    /// <summary>
    /// The one interest expression, parameterised by the terms an act reads. Her state is the engine of the beat
    /// (exhibitionism / thrill / receptivity / novelty / confidence / attention) and the husband's INATTENTION is the
    /// other half: <c>1 - affect.tension / 100</c> is highest for the complacent, unaware husband the theme names, so a
    /// guarded or suspicious husband lowers the beat's interest instead of the gate having to be duplicated. Never zero:
    /// the floor keeps the act drawable even when a term is at 0, exactly as the display acts are authored.
    /// </summary>
    private static string Interest(
        int thrill,
        int exhibitionism,
        int receptivity,
        int novelty,
        int confidence,
        int attention = 0,
        int guilt = 0)
    {
        var sum = new System.Text.StringBuilder("clamp(8");
        if (thrill > 0)
        {
            sum.Append($" + {thrill} * (agent(wife).affect.thrill / 100)");
        }

        if (exhibitionism > 0)
        {
            sum.Append($" + {exhibitionism} * (agent(wife).disposition.exhibitionism / 100)");
        }

        if (receptivity > 0)
        {
            sum.Append($" + {receptivity} * (agent(wife).disposition.receptivity / 100)");
        }

        if (novelty > 0)
        {
            sum.Append($" + {novelty} * (agent(wife).need.novelty / 100)");
        }

        if (confidence > 0)
        {
            sum.Append($" + {confidence} * (agent(wife).affect.confidence / 100)");
        }

        if (attention > 0)
        {
            sum.Append($" + {attention} * (agent(wife).need.attention / 100)");
        }

        if (guilt > 0)
        {
            sum.Append($" + {guilt} * (agent(wife).affect.guilt / 100)");
        }

        sum.Append(" + 6 * (1 - agent(husband).affect.tension / 100), 0, 44)");
        return sum.ToString();
    }

    public static IReadOnlyList<ContentPackEntry> Convert()
    {
        var entries = new List<ContentPackEntry>(Facts.Count + Acts.Count);
        foreach (var fact in Facts)
        {
            entries.Add(FactType(fact));
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var act in Acts)
        {
            if (!seen.Add(act.EntryId))
            {
                throw new DramaConfigurationException(
                    "DRAMA-SEED-001",
                    $"PublicFacadeActConverter: two acts share the id '{act.EntryId}'.");
            }

            entries.Add(Act(act));
        }

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    private static ContentPackEntry FactType(FactSpec spec) =>
        new(
            CatalogKinds.FactType,
            spec.Id,
            "Global",
            spec.Title,
            spec.Description,
            MigrationCommon.Source(
                new SourceItem(
                    "legacy",
                    "RPThemes#infidelity-public-facade-v4",
                    "the legacy Public Facade definition: present-and-unaware husband, adjacent space or concealed in "
                    + "plain sight, exhibitionist display, composed facade"),
                new SourceItem("generated", "PUBLIC-FACADE-ACTS (2026-11-23)", "the fact the " + spec.Id + " act writes")),
            MigrationCommon.Serialize(new FactType(
                spec.Category,
                spec.Observability,
                spec.OutcomeClass,
                spec.Args,
                Effects: spec.Effects,
                Influence: [],
                MilestoneCandidate: false,
                ExtractionHint: spec.ExtractionHint,
                PresenceEffect: null)));

    private static ContentPackEntry Act(ActSpec spec)
    {
        var roles = new List<StoryletRole>(3);
        var names = new[] { Wife, Other, Husband };
        for (var order = 0; order < names.Length; order++)
        {
            roles.Add(new StoryletRole(names[order], "true", spec.Renders[order], order));
        }

        var tags = new List<string> { FamilyTag, spec.ThreadTag };
        if (spec.ExtraTags is not null)
        {
            tags.AddRange(spec.ExtraTags);
        }

        tags.Sort(StringComparer.Ordinal);

        var payload = new Storylet(
            Initiator: new StoryletInitiator(Wife, null),
            Intention: new StoryletIntention(
                $"{spec.IntentionPath} >= 0",
                $"1 + {spec.IntentionPath}"),
            Roles: roles,
            Preconditions: Preconditions(spec),
            Interest: spec.Interest,
            Tags: tags,
            Checks: [],
            Effects: spec.Effects,
            Contract: new StoryletContract(
                [spec.MustInclude],
                spec.MustNot,
                spec.Stop,
                spec.CovertActions),
            Tempo: "tempo.steady",
            Duration: new MinuteRange(5, 15),
            Gap: new MinuteRange(0, 0),
            IntensityBand: spec.Band,
            // The one-per-session rule is the act's own committed fact (`not exists(...)` above); the cooldown only has to
            // stop a re-draw inside the act's own beat.
            Cooldown: new StoryletCooldown(null, 0, new StoryletScope()),
            Milestones: [],
            ClosesBasins: null);

        return new ContentPackEntry(
            CatalogKinds.Storylet,
            spec.EntryId,
            "Global",
            spec.Title,
            spec.Description,
            MigrationCommon.Source(
                new SourceItem(
                    "legacy",
                    "RPThemes#infidelity-public-facade-v4",
                    "family " + Family + "; the present-and-unaware husband, the adjacent space and the concealed "
                    + "in-plain-sight modes, the exhibitionist display and the composed facade"),
                new SourceItem("generated", "PUBLIC-FACADE-ACTS (2026-11-23)", "public-facade focus act " + spec.EntryId)),
            MigrationCommon.Serialize(payload));
    }

    /// <summary>
    /// The family gate plus the act's own state. The gate is the only place the theme is named: an act can fire once its
    /// family has ignited (liveness beyond ignition is derived, not a fact), and never for a family that never ignited.
    /// </summary>
    internal static string Preconditions(ActSpec spec)
        => $"exists(fact('theme-ignited', {{theme: '{Family}'}})) and {spec.StateGate}";
}
