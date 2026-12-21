using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// AWAKENING COMPLETE (2026-11-23, THEME-MODEL §2 #5 and "Awakening's transformation — what actually moves"): theme 5's
/// own acts — the five beats that make the transformation visible as something SHE does.
/// <para>
/// <b>What was missing.</b> The family had three focus acts (<c>reawaken.attention-lands</c>,
/// <c>reawaken.detail-remembered</c>, <c>reawaken.first-admission</c>), and all three are about being SEEN: attention
/// landing, a detail remembered, the first admission in words. None of them is the awakening itself, which the operator
/// defines as a transformation: <i>she initiates rather than allows; she asks for what she wants; she seeks a stranger;
/// she directs him to come; she offers to make him come</i>. These five acts are exactly those, all wife-initiated, in
/// the ladder order the model names (one good lover &#8594; she wants it again &#8594; she initiates &#8594; she takes a
/// stranger). Two men at once are a different slice and every act here binds exactly one other man.
/// </para>
/// <para>
/// <b>The three missing dimensions are the gates.</b> <c>disposition.standards</c> (her selectivity), <c>need.climax</c>
/// (her need to come) and <c>need.toGive</c> (her need to make a man come) did not exist before this slice. Each act reads
/// at least one of them at its authored band edge, so the acts are not merely <i>allowed</i> by the drift — they become
/// eligible BECAUSE the drift moved her:
/// <list type="bullet">
/// <item><c>awaken.initiates</c> — <c>need.sexual &gt;= 55</c> (above her seeded baseline of 50, so a night that moved
/// her has crossed it);</item>
/// <item><c>awaken.asks-for-it</c> — <c>need.climax &gt;= 34</c> (her own pleasure is out of the low band);</item>
/// <item><c>awaken.offers-to-give</c> — <c>need.toGive &gt;= 34</c> (giving is out of the low band);</item>
/// <item><c>awaken.seeks-a-stranger</c> — <c>standards &lt;= 66</c> (she is no longer holding out for only certain men)
/// and <c>need.novelty &gt;= 50</c>;</item>
/// <item><c>awaken.directs-him</c> — <c>need.climax &gt;= 50</c> (the middle of the want band) with the encounter already
/// under way in this scene.</item>
/// </list>
/// </para>
/// <para>
/// <b>Facts: one new type and one reuse, each with a consumer outside its writer.</b> The five acts all write
/// <c>initiative-taken{a, b, what}</c> — one fact type with the form in <c>what</c> (<c>first-move</c>,
/// <c>asks-for-her</c>, <c>offers-to-give</c>, <c>stranger</c>), the same shape as <c>humiliation{kind, what}</c> and
/// <c>displayed{what, ...}</c> — because the pack's one honest statement is "she took the initiative, and this is the form
/// it took". The consumer chain is the ladder itself: <c>first-move</c> is the gate of <c>asks-for-it</c> and
/// <c>offers-to-give</c>; those two facts and <c>stranger</c> are the alternatives in <c>directs-him</c>'s gate. The last
/// act writes the existing <c>shared-pleasure</c>, whose consumer is the awakening drift itself
/// (<see cref="DreamGenClone.Domain.RolePlay.Drama.Journal.AwakeningDrift"/> reads a
/// <c>shared-pleasure</c> fact with a man who is not her husband as a good encounter): the top rung of the ladder is the
/// beat that permanently moves her. <c>initiative-taken</c> is LoadBearing/Observable like <c>attention-taken</c>; a
/// <c>shared-pleasure</c> with her lover is Public.
/// </para>
/// <para>
/// <b>The stranger rule is in the gate.</b> <c>awaken.seeks-a-stranger</c> requires that the dyad has <b>no prior
/// intimacy</b>: <c>not exists(fact('intimacy-step', {a: wife, b: other}))</c>, read session-scoped because the pack has
/// no per-dyad "before tonight" read (THEME-MODEL §5 records that limitation). "Stranger" therefore means exactly what the
/// model means here: the first time with this man, no history to fall back on. On a second night with the same cast the
/// gate is closed — the same man is no longer a stranger — while the other four acts, which only need the drift, are
/// open. The other man is not a stranger merely because the roles are newly bound.
/// </para>
/// <para>
/// <b>Arenas, not places.</b> Every gate reads presence and co-location only: no room id, no clock, no retired beat, no
/// group shape. The acts are reachable anywhere the Party can put the pair, in any order.
/// </para>
/// </summary>
public static class AwakeningActConverter
{
    private const string Wife = "wife";
    private const string Other = "other";

    internal const string Family = "wife-reawakening";

    /// <summary>The tag every act carries: the family whose live slot reserves it.</summary>
    internal const string FamilyTag = "theme:wife-reawakening";

    // ── the two fact types ────────────────────────────────────────────────────────────────────────────────────────

    internal const string InitiativeTakenFactType = "initiative-taken";
    internal const string AwakeningDriftFactType = "awakening-drift";

    /// <summary>One fact type this converter writes: id, category, observability, outcome class, args, hint.</summary>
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
        new(InitiativeTakenFactType,
            "She took the initiative",
            "The wife moved first, and this is the form it took: she started it (`first-move`), she said what she wanted "
            + "(`asks-for-her`), she offered to be the one who gives (`offers-to-give`), or she chose a man who was a "
            + "stranger (`stranger`). `a` is the wife, `b` the other man, `what` the form. One honest record of the "
            + "transformation's acts, not a second copy of each act's prose.",
            FactCategory.LoadBearing, FactObservability.Observable, OutcomeClass.Perception,
            [
                new FactArg("a", FactArgType.Agent, true),
                new FactArg("b", FactArgType.Agent, true),
                new FactArg("what", FactArgType.Text, true),
            ],
            "Never extracted. The wife-reawakening acts write it on the Public channel (both of them witness her "
            + "initiative); the same family's later acts read it."),
        new(AwakeningDriftFactType,
            "The awakening moved her",
            "A good encounter permanently rewrote her numbers. `a` is the wife, `b` the man who was not her husband, "
            + "`trigger` is `her-finish` (a landed finish of hers at or above the strong tier) or `shared-pleasure`, "
            + "`intensity` is her finish's intensity (0 for a shared pleasure), `day` is the elapsed clock day, `scene` "
            + "the scene it happened in and `ordinal` how many good encounters that day this was (1-3; the fourth moves "
            + "nothing). Engine bookkeeping: no character perceives it.",
            FactCategory.Texture, FactObservability.Observable, OutcomeClass.Perception,
            [
                new FactArg("a", FactArgType.Agent, true),
                new FactArg("b", FactArgType.Agent, true),
                new FactArg("trigger", FactArgType.Text, true),
                new FactArg("intensity", FactArgType.Number, true),
                new FactArg("day", FactArgType.Number, true),
                new FactArg("scene", FactArgType.Number, true),
                new FactArg("ordinal", FactArgType.Number, true),
            ],
            "Never extracted. The engine writes it at commit (channel Backstory) after a good encounter; the "
            + "wife-reawakening acts and the report read it, no character perceives it."),
    ];

    // ── the shared gates ─────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>The family gate: the acts can only fire while theme 5 holds a live slot.</summary>
    internal const string FamilyGate = "exists(fact('theme-ignited', {theme: 'wife-reawakening'}))";

    /// <summary>The pair, co-located. Presence only: no room, no clock, no group shape.</summary>
    internal const string Pair = "present(wife) and present(other) and together(wife, other)";

    /// <summary>The stranger rule: no prior intimacy in THIS dyad.</summary>
    internal const string NoPriorIntimacy = "not exists(fact('intimacy-step', {a: wife, b: other}))";

    /// <summary>The encounter is under way in the current scene (the last act is part of it, not a first touch).</summary>
    internal const string EncounterUnderWayInScene =
        "exists(fact('intimacy-step', {a: wife, b: other, scene: world.scene.number}))";

    // ── the act specs ─────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>One act: everything the payload needs, so the generator and the tests read ONE table.</summary>
    internal sealed record ActSpec(
        string Act,
        string Title,
        string Description,
        /// <summary>The act's own state gate; the family gate and the pair are prepended by the generator.</summary>
        string StateGate,
        string Interest,
        string IntentionPath,
        IReadOnlyList<string> Effects,
        string MustInclude,
        IReadOnlyList<string> MustNot,
        string StopCondition,
        IntensityBand Band);

    /// <summary>
    /// The five acts, plus EROTIC-ARC PHASE 3's four opposed registers of the two that are about her asking and
    /// directing. Eligibility is the committed facts and the dimensions; the order is the ladder, not a sequence.
    /// </summary>
    internal static readonly IReadOnlyList<ActSpec> Acts =
    [
        // ── rung 1: she initiates rather than allows ────────────────────────────────────────────────────────────
        new("initiates",
            "She initiates",
            "She moves first: her hand, her mouth, a word said before he has said anything. Not a permission she grants "
            + "and not an answer to his — she is the one who starts it, and she knows it.",
            // Her need has moved above her seeded baseline (50): the drift is what makes this her act rather than a
            // reaction. 55 is one night's two good encounters away (the drift adds 4 each), not a band edge invented for
            // the test — the band edges are 33/67 and this is the smallest step that makes the SECOND night different.
            "agent(wife).need.sexual >= 55"
                + " and not exists(fact('initiative-taken', {a: wife, b: other, what: 'first-move'}))",
            "clamp(8 + 20 * (agent(wife).need.sexual / 100)"
                + " + 12 * (agent(wife).affect.arousal / 100)"
                + " + 8 * (1 - agent(wife).disposition.boundaryFirmness / 100), 0, 42)",
            "agent(wife).need.sexual",
            [
                "fact('initiative-taken', {a: wife, b: other, what: 'first-move'}, channel: 'Public')",
                "add(agent(wife).affect.thrill, 2)",
                // Her own initiative is its own answer to the guilt the concealment families charge: the act is hers,
                // and the drift has already lowered what she would once have felt about it.
                "add(agent(wife).affect.guilt, -1)",
                "add(agent(other).affect.arousal, 2)",
            ],
            "She is the one who moves first — her hand, her mouth, a word said before he has said anything — and it is "
            + "wanted, not permitted. Show her deciding to do it, not him asking; show the moment she closes the distance "
            + "as hers.",
            [
                "him initiating or asking first",
                "undressing",
                "a full sexual act",
                "any group or third person",
            ],
            "Stop once she has started it and he has answered.",
            new IntensityBand(2, 3)),

        // ── rung 2a: she asks for what she wants ─────────────────────────────────────────────────────────────────
        new("asks-for-it",
            "She asks for what she wants",
            "She says what she wants done to her — not a hint, not a permission, the thing itself. It is the first time "
            + "in this night she has asked for her own pleasure in words.",
            "agent(wife).need.climax >= 34"
                + " and exists(fact('initiative-taken', {a: wife, b: other, what: 'first-move'}))"
                + " and not exists(fact('initiative-taken', {a: wife, b: other, what: 'asks-for-her'}))",
            "clamp(8 + 20 * (agent(wife).need.climax / 100)"
                + " + 10 * (agent(wife).affect.arousal / 100)"
                + " + 6 * (agent(wife).affect.confidence / 100), 0, 40)",
            "agent(wife).need.climax",
            [
                "fact('initiative-taken', {a: wife, b: other, what: 'asks-for-her'}, channel: 'Public')",
                "add(agent(wife).affect.confidence, 2)",
                "add(agent(wife).affect.arousal, 2)",
            ],
            "She asks for it in words: what she wants, where, how long. Not a hint and not a request for permission — "
            + "the thing itself, said plainly, and she does not take it back when he hears it.",
            [
                "him guessing instead of her asking",
                "undressing",
                "a full sexual act",
                "any group or third person",
            ],
            "Stop when the words are out and he has heard them.",
            new IntensityBand(2, 3)),

        // ── rung 2b: she offers to make him come ─────────────────────────────────────────────────────────────────
        new("offers-to-give",
            "She offers to make him come",
            "She offers before he asks: her mouth, her hand, the promise of it. Giving him pleasure has become its own "
            + "appetite, not a thing she does because he wants it.",
            "agent(wife).need.toGive >= 34"
                + " and exists(fact('initiative-taken', {a: wife, b: other, what: 'first-move'}))"
                + " and not exists(fact('initiative-taken', {a: wife, b: other, what: 'offers-to-give'}))",
            "clamp(8 + 22 * (agent(wife).need.toGive / 100)"
                + " + 10 * (agent(wife).affect.arousal / 100)"
                + " + 6 * (agent(wife).affect.confidence / 100), 0, 42)",
            "agent(wife).need.toGive",
            [
                "fact('initiative-taken', {a: wife, b: other, what: 'offers-to-give'}, channel: 'Public')",
                "add(agent(wife).affect.arousal, 2)",
                "add(agent(wife).affect.thrill, 2)",
                "add(agent(other).affect.arousal, 3)",
            ],
            "She offers it before he asks: her mouth, her hand, the promise of it, in her own words. Show that giving "
            + "him this is what she wants — the appetite is hers, and the offer is not a favour she is doing him.",
            [
                "him having to ask first",
                "undressing",
                "any group or third person",
                "her doing it as a duty",
            ],
            "Stop once the offer is made and he has answered it.",
            new IntensityBand(2, 3)),

        // ── rung 3: she takes a stranger ──────────────────────────────────────────────────────────────────────────
        new("seeks-a-stranger",
            "She seeks a stranger",
            "She chooses the man she does not know: no history, nothing to fall back on, nobody who could tell her "
            + "husband her name. Her standards have come down far enough that the stranger is acceptable.",
            // The stranger rule, in the gate: this dyad has NO prior intimacy. The drift has also brought her
            // selectivity below the top band, which is what makes a stranger acceptable in the first place.
            "agent(wife).disposition.standards <= 66"
                + " and agent(wife).need.novelty >= 50"
                + " and " + NoPriorIntimacy
                + " and not exists(fact('initiative-taken', {a: wife, b: other, what: 'stranger'}))",
            "clamp(8 + 22 * (100 - agent(wife).disposition.standards) / 100"
                + " + 14 * (agent(wife).need.novelty / 100)"
                + " + 8 * (agent(wife).affect.thrill / 100), 0, 44)",
            "agent(wife).need.novelty",
            [
                "fact('initiative-taken', {a: wife, b: other, what: 'stranger'}, channel: 'Public')",
                "add(agent(wife).affect.thrill, 3)",
                "add(agent(wife).need.novelty, 2)",
            ],
            "She chooses the man she does not know: no history between them, nothing to fall back on, nobody who could "
            + "tell her husband her name. Show her deciding that the not-knowing is part of what she wants, and show the "
            + "stranger being a stranger — he does not know her either.",
            [
                "him already being a friend or a lover",
                "undressing",
                "a full sexual act in this beat",
                "any group or third person",
                "her husband being told or finding out",
            ],
            "Stop once she has chosen him and they both know what it is.",
            new IntensityBand(2, 3)),

        // ── rung 4: she directs him to come ───────────────────────────────────────────────────────────────────────
        new("directs-him",
            "She directs him to come",
            "She tells him: now, like this, for me. The encounter is already under way and she is the one deciding when "
            + "it ends — and it ends with both of them feeling it.",
            "agent(wife).need.climax >= 50"
                + " and (exists(fact('initiative-taken', {a: wife, b: other, what: 'asks-for-her'}))"
                + " or exists(fact('initiative-taken', {a: wife, b: other, what: 'offers-to-give'}))"
                + " or exists(fact('initiative-taken', {a: wife, b: other, what: 'stranger'})))"
                + " and " + EncounterUnderWayInScene
                + " and not exists(fact('shared-pleasure', {a: wife, b: other}))",
            "clamp(10 + 22 * (agent(wife).need.climax / 100)"
                + " + 12 * (agent(wife).affect.arousal / 100)"
                + " + 8 * (agent(wife).disposition.assertiveness / 100), 0, 46)",
            "agent(wife).need.climax",
            [
                // The good encounter itself: the awakening drift reads this fact (a shared pleasure with a man who is not
                // her husband) and moves her permanently. The act is the rung that pays for the next night's acts.
                "fact('shared-pleasure', {a: wife, b: other}, channel: 'Public')",
                "add(agent(wife).affect.confidence, 3)",
                "add(agent(other).affect.thrill, 2)",
            ],
            "She directs it: now, like this, for me. The encounter is already under way and she is the one who decides "
            + "when it ends; it ends with both of them feeling it, and she does not look away from what she asked for.",
            [
                "him deciding when it ends",
                "any group or third person",
                "her husband in the room",
                "a fade before either of them feels it",
            ],
            "Stop when he has come by her direction and both of them have felt it land.",
            new IntensityBand(3, 4)),

        // ── EROTIC-ARC PHASE 3 (2026-12-02, EROTIC-ARC-PLAN §8 D2): the opposed registers ────────────────────────────
        // `awaken.asks-for-it` and `awaken.directs-him` were each priced on her need.climax, so her appetite decided how
        // likely the rung was and nothing decided WHY she said it: `ashamed` (she asks and hears herself asking) versus
        // `certain` (she asks because it is hers to ask for); `tender` (she directs him for him, as care) versus
        // `commanding` (she directs him because she is the one deciding). Same act, same gate (the base's own committed
        // record still closes the pivot), same band and tags; only the reading, one state delta and the register's
        // contract sentence differ.
        new("asks-for-it.ashamed",
            "She asks for what she wants, and hears herself",
            "She says what she wants done to her — and hears her own voice doing it. The ashamed register: her guilt and "
            + "her conscience are the reason the words cost her, and she almost takes them back.",
            "agent(wife).need.climax >= 34"
                + " and exists(fact('initiative-taken', {a: wife, b: other, what: 'first-move'}))"
                + " and not exists(fact('initiative-taken', {a: wife, b: other, what: 'asks-for-her'}))",
            "clamp(6 + 22 * (agent(wife).affect.guilt / 100)"
                + " + 14 * (agent(wife).disposition.conscience / 100), 0, 40)",
            "agent(wife).affect.guilt",
            [
                "fact('initiative-taken', {a: wife, b: other, what: 'asks-for-her'}, channel: 'Public')",
                "add(agent(wife).affect.confidence, 2)",
                "add(agent(wife).affect.arousal, 2)",
                // The register is a state, not a label: asking for it against her own conscience leaves the guilt behind.
                "add(agent(wife).affect.guilt, 1)",
            ],
            "She asks for it in words — what she wants, where, how long — and the register is ashamed: she hears her own "
            + "voice saying it and the words cost her, and she almost takes them back when he hears. Not a hint and not "
            + "a request for permission; the thing itself, said badly, and she does not withdraw it.",
            [
                "him guessing instead of her asking",
                "undressing",
                "a full sexual act",
                "any group or third person",
            ],
            "Stop when the words are out and he has heard them.",
            new IntensityBand(2, 3)),

        new("asks-for-it.certain",
            "She asks for what she wants, because it is hers to ask",
            "She says what she wants done to her — plainly, and without apology. The certain register: her self-regard "
            + "and her assertiveness are the reason the asking is not a confession.",
            "agent(wife).need.climax >= 34"
                + " and exists(fact('initiative-taken', {a: wife, b: other, what: 'first-move'}))"
                + " and not exists(fact('initiative-taken', {a: wife, b: other, what: 'asks-for-her'}))",
            "clamp(6 + 22 * (agent(wife).disposition.selfRegard / 100)"
                + " + 14 * (agent(wife).disposition.assertiveness / 100), 0, 40)",
            "agent(wife).disposition.selfRegard",
            [
                "fact('initiative-taken', {a: wife, b: other, what: 'asks-for-her'}, channel: 'Public')",
                "add(agent(wife).affect.confidence, 2)",
                "add(agent(wife).affect.arousal, 2)",
                // The register is a state, not a label: asking for it and being answered is proof of the ground she stands on.
                "add(agent(wife).affect.confidence, 1)",
            ],
            "She asks for it in words — what she wants, where, how long — and the register is certain: it is hers to ask "
            + "for, and she says it as a thing she expects to be answered. Not a hint and not a request for permission: "
            + "the thing itself, plainly, and she waits for him to do it.",
            [
                "him guessing instead of her asking",
                "undressing",
                "a full sexual act",
                "any group or third person",
            ],
            "Stop when the words are out and he has heard them.",
            new IntensityBand(2, 3)),

        new("directs-him.tender",
            "She directs him to come, for him",
            "She tells him: now, like this, for me — and the directing is care. The tender register: her warmth and what "
            + "she wants from him are the reason she is running the ending for both of them.",
            "agent(wife).need.climax >= 50"
                + " and (exists(fact('initiative-taken', {a: wife, b: other, what: 'asks-for-her'}))"
                + " or exists(fact('initiative-taken', {a: wife, b: other, what: 'offers-to-give'}))"
                + " or exists(fact('initiative-taken', {a: wife, b: other, what: 'stranger'})))"
                + " and " + EncounterUnderWayInScene
                + " and not exists(fact('shared-pleasure', {a: wife, b: other}))",
            "clamp(6 + 22 * (agent(wife).disposition.warmth / 100)"
                + " + 14 * (agent(wife).need.intimacy / 100), 0, 42)",
            "agent(wife).disposition.warmth",
            [
                "fact('shared-pleasure', {a: wife, b: other}, channel: 'Public')",
                "add(agent(wife).affect.confidence, 3)",
                "add(agent(other).affect.thrill, 2)",
                // The register is a state, not a label: being the one who gives him the ending brings her closer to him.
                "add(agent(wife).need.intimacy, 1)",
            ],
            "She directs it — now, like this, for me — and the register is tender: the commands are care, she watches his "
            + "face for what he needs, and she is giving him the ending as much as taking hers. The encounter ends with "
            + "both of them feeling it, and she does not look away from what she asked for.",
            [
                "him deciding when it ends",
                "any group or third person",
                "her husband in the room",
                "a fade before either of them feels it",
            ],
            "Stop when he has come by her direction and both of them have felt it land.",
            new IntensityBand(3, 4)),

        new("directs-him.commanding",
            "She directs him to come, because she is the one deciding",
            "She tells him: now, like this, for me — and the directing is command. The commanding register: her "
            + "self-regard and her manipulativeness are the reason the encounter ends when she says it does.",
            "agent(wife).need.climax >= 50"
                + " and (exists(fact('initiative-taken', {a: wife, b: other, what: 'asks-for-her'}))"
                + " or exists(fact('initiative-taken', {a: wife, b: other, what: 'offers-to-give'}))"
                + " or exists(fact('initiative-taken', {a: wife, b: other, what: 'stranger'})))"
                + " and " + EncounterUnderWayInScene
                + " and not exists(fact('shared-pleasure', {a: wife, b: other}))",
            "clamp(6 + 22 * (agent(wife).disposition.selfRegard / 100)"
                + " + 14 * (agent(wife).disposition.manipulativeness / 100), 0, 42)",
            "agent(wife).disposition.selfRegard",
            [
                "fact('shared-pleasure', {a: wife, b: other}, channel: 'Public')",
                "add(agent(wife).affect.confidence, 3)",
                "add(agent(other).affect.thrill, 2)",
                // The register is a state, not a label: being obeyed is its own charge.
                "add(agent(wife).disposition.selfRegard, 1)",
            ],
            "She directs it — now, like this, for me — and the register is commanding: it is an order, and she watches "
            + "him obey it. The encounter ends when she says it does, and she is the one who decides what he is allowed "
            + "to do on the way there. Both of them feel it land, and she does not pretend she was not the one holding it.",
            [
                "him deciding when it ends",
                "any group or third person",
                "her husband in the room",
                "a fade before either of them feels it",
            ],
            "Stop when he has come by her direction and both of them have felt it land.",
            new IntensityBand(3, 4)),
    ];

    /// <summary>Every entry this converter contributes: the two fact types, then the nine acts.</summary>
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
                    $"AwakeningActConverter: two awakening acts share the id '{entryId}'.");
            }

            entries.Add(Act(spec));
        }

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    /// <summary>The pack entry id of an act: <c>awaken.&lt;act&gt;</c>.</summary>
    internal static string EntryIdOf(ActSpec spec) => "awaken." + spec.Act;

    /// <summary>The family gate plus the pair plus the act's own state, in that order.</summary>
    internal static string Preconditions(ActSpec spec)
        => FamilyGate + " and " + Pair + " and " + spec.StateGate;

    private static ContentPackEntry FactType(FactSpec spec) =>
        new(
            CatalogKinds.FactType,
            spec.Id,
            "Global",
            spec.Title,
            spec.Description,
            MigrationCommon.Source(new SourceItem(
                "generated",
                "AWAKENING COMPLETE (2026-11-23)",
                "the fact the awakening family writes (" + spec.Id + ")")),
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
        var tags = new List<string> { FamilyTag, "agenda:intimacy" };
        tags.Sort(StringComparer.Ordinal);

        var payload = new Storylet(
            Initiator: new StoryletInitiator(Wife, null),
            Intention: new StoryletIntention(
                $"{spec.IntentionPath} >= 0",
                $"1 + {spec.IntentionPath}"),
            Roles:
            [
                new StoryletRole(Wife, "true", true, 0),
                new StoryletRole(Other, "true", true, 1),
            ],
            Preconditions: Preconditions(spec),
            Interest: spec.Interest,
            Tags: tags,
            Checks: [],
            Effects: spec.Effects,
            Contract: new StoryletContract(
                [spec.MustInclude],
                spec.MustNot,
                spec.StopCondition,
                []),
            Tempo: "tempo.steady",
            Duration: new MinuteRange(5, 20),
            Gap: new MinuteRange(0, 0),
            IntensityBand: spec.Band,
            // One showing of each act per session is the act's own committed fact (the `not exists` guards above); the
            // step cooldown only has to stop a re-draw inside the same beat.
            Cooldown: new StoryletCooldown(null, 3, new StoryletScope()),
            Milestones: [],
            ClosesBasins: null,
            ExclusivePair: true);

        return new ContentPackEntry(
            CatalogKinds.Storylet,
            EntryIdOf(spec),
            "Global",
            "Awakening: " + spec.Title,
            spec.Description,
            MigrationCommon.Source(new SourceItem(
                "generated",
                "AWAKENING COMPLETE (2026-11-23)",
                "wife-reawakening act " + spec.Act)),
            MigrationCommon.Serialize(payload));
    }
}
