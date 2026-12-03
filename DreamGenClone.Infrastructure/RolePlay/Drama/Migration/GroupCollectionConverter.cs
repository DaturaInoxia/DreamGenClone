using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// STEP 8 (2026-11-23, THEME-MODEL §2 theme 9 and the "Group is not a theme — it is a scene shape" paragraph): GROUP
/// SCENES and THE COLLECTION, complete.
/// <para>
/// <b>The two shapes, and why they are different.</b> A GROUP beat stages three principals IN ONE ROOM and renders all
/// three (it declares <c>groupScene</c>), so the contract names every participant and every participant pair and the
/// commit stage writes who was present. A COLLECTION beat is two separate one-on-one situations in one night: at most one
/// other man is in her room, the second man is on stage and elsewhere, and no act writes group contact. Juggling is a
/// sequence of pairs, not a group.
/// </para>
/// <para>
/// <b>The husband is an optional participant, by STATE.</b> Three modes, each gated on his own numbers, never on a theme
/// id:
/// <list type="bullet">
/// <item><b>participant</b> — <c>group.husband-joins</c>: his compersion and encouragement are above his humiliation and
/// the thresholds, so he joins the two of them (the wife + other + husband group).</item>
/// <item><b>excluded observer</b> — <c>group.husband-waits</c>: his humiliation is at or above his compersion and over
/// the threshold, and he is present but NOT in the room; the act writes <c>excluded</c> (how: watched) and the beat is
/// the three of them in the room with him outside it.</item>
/// <item><b>absent</b> — the five core group acts: the gate only requires that he is NOT in the room
/// (<c>not together(husband, wife)</c>), which is true whether he is elsewhere in the house or off stage. He is not a
/// participant in those beats at all.</item>
/// </list>
/// The husband role is non-rendering in the absent-mode acts, so his not being in the room is not a placement failure.
/// </para>
/// <para>
/// <b>The same-sex boundary.</b> <c>group.watches-them</c> (she watches the two men with each other) is the one act that
/// stages contact between the two men, so it carries the boundary rules' own tags (<c>same-sex</c>, <c>gay</c>). The
/// selection-time tag filter is the boundary system's existing mechanism: when a rule with those tags applies, the act is
/// INELIGIBLE by the rule's name (<c>boundary:boundary.no-same-sex</c>), before any gate is evaluated. With the shipped
/// globally-scoped rules it is therefore never eligible; if the operator scopes or removes the rule, the act becomes
/// eligible whenever its other gates hold. That is the boundary working as designed, not the act being dead content.
/// </para>
/// </summary>
public static class GroupCollectionConverter
{
    private const string Wife = "wife";
    private const string Other = "other";
    private const string Other2 = "other2";
    private const string Husband = "husband";

    internal const string GroupFamily = "group";
    internal const string CollectionFamily = "collection";
    internal const string CollectionTag = "theme:collection";

    // ── the group family's state readings (one place, so every act agrees) ──────────────────────────────────────────

    /// <summary>
    /// The group SHAPE is not a theme (THEME-MODEL §2), so no act is gated on a <c>group</c> theme. It is gated on the
    /// four themes that can escalate into a group: Stag, Cuckold, Awakening and Competition. The husband's participation
    /// is NOT read here — that decision is his numbers, per act.
    /// </summary>
    internal const string GroupLive =
        "(exists(fact('theme-ignited', {theme: 'stag-vixen'}))"
        + " or exists(fact('theme-ignited', {theme: 'threesome-exclusion'}))"
        + " or exists(fact('theme-ignited', {theme: 'wife-reawakening'}))"
        + " or exists(fact('theme-ignited', {theme: 'competition'})))";

    /// <summary>She and both men, in one room. The group's three in the room; the husband is not one of them.</summary>
    internal const string ThreeInTheRoom =
        "present(wife) and present(other) and present(other2) and together(wife, other) and together(wife, other2)";

    /// <summary>The husband is NOT in the room: he is elsewhere in the house or off stage. Absent-mode gate.</summary>
    internal const string HusbandNotInTheRoom = "not together(husband, wife)";

    /// <summary>Any group act is underway (the family's own record; the "after" and the follow-up beats read it).</summary>
    internal const string GroupUnderway = "exists(fact('group-act', {a: wife}))";

    /// <summary>The encounter has begun with either man: the state a later group act reads, never a named predecessor.</summary>
    internal const string EncounterBegun =
        "(exists(fact('intimacy-step', {a: wife, b: other})) or exists(fact('intimacy-step', {a: wife, b: other2})))";

    /// <summary>Stag joining: his compersion beats his humiliation and clears the thresholds. STATE, not theme.</summary>
    internal const string StagJoining =
        "present(husband) and present(other) and present(wife)"
        + " and together(wife, husband) and together(wife, other)"
        + " and agent(husband).disposition.compersion >= agent(husband).disposition.humiliation"
        + " and agent(husband).disposition.compersion >= 55 and agent(husband).disposition.encouragement >= 35"
        // D-044 (restored at the source 2026-12-01): a participant joins only after a beat in which he DECIDED to -
        // the same acceptance gate stag.joins carries. The pack had lost it; the group test is the design proof.
        + " and exists(fact('accepted', {a: husband, b: wife}))"
        // D-156 (2026-12-01): the group is also HIS to accept - the other man answered the couple's proposition and
        // his answer was yes. The shared gate lives in StagActConverter so the whole sanctioned family spells it one way.
        + " and " + StagActConverter.OfferAccepted;

    /// <summary>Cuckold exclusion: his humiliation beats his compersion and clears the threshold. STATE, not theme.</summary>
    internal const string CuckoldExclusion =
        "present(husband) and present(wife) and present(other) and present(other2)"
        + " and together(wife, other) and together(wife, other2) and not together(husband, wife)"
        + " and agent(husband).disposition.humiliation >= agent(husband).disposition.compersion"
        + " and agent(husband).disposition.humiliation >= 26";

    // ── the collection family's state readings ──────────────────────────────────────────────────────────────────────

    internal const string CollectionLive = "exists(fact('theme-ignited', {theme: 'collection'}))";

    /// <summary>Both lovers are on stage; only ONE of them is ever in her room.</summary>
    internal const string BothMenPresent = "present(other) and present(other2)";

    /// <summary>At least one lover is established: a juggling beat has happened with one of them.</summary>
    internal const string OneLoverEstablished =
        "(exists(fact('collection-step', {a: wife, b: other})) or exists(fact('collection-step', {a: wife, b: other2})))";

    /// <summary>Both lovers are established: she has been with each of them, which is what "the collection" means.</summary>
    internal const string BothLoversEstablished =
        "exists(fact('collection-step', {a: wife, b: other})) and exists(fact('collection-step', {a: wife, b: other2}))";

    /// <summary>The group-contact prohibitions the COLLECTION family carries: two lovers, never one group scene.</summary>
    internal static readonly IReadOnlyList<string> NoGroupContact =
    [
        "both other men in an intimate act with her at once",
        "a threesome or any group act",
        "contact between the two other men",
        "the beat staged as her being with both men at the same time",
    ];

    /// <summary>The four group prohibitions that keep a group beat from becoming an undifferentiated mass.</summary>
    internal static readonly IReadOnlyList<string> NoMergedBody =
    [
        "a fourth person in the room taking part",
        "the husband stepping into the room",
        "two of the three treated as one body",
        "one man's act with her given to the other man",
    ];

    // ── fact types ───────────────────────────────────────────────────────────────────────────────────────────────────

    internal sealed record FactSpec(
        string Id,
        string Title,
        string Description,
        FactCategory Category,
        FactObservability Observability,
        OutcomeClass OutcomeClass,
        IReadOnlyList<FactArg> Args,
        string ExtractionHint);

    private static FactArg Agent(string name) => new(name, FactArgType.Agent, true);

    private static FactArg Text(string name) => new(name, FactArgType.Text, true);

    internal static readonly IReadOnlyList<FactSpec> Facts =
    [
        new("group-scene",
            "The room held all of them",
            "The engine's record of WHO WAS IN THE ROOM for a three-principal beat: `a` is the wife, `b` and `c` the men "
            + "the beat staged with her, in the beat's declared participant order. Written at commit for every group beat "
            + "from the plan's bindings and the room they are actually in, so a group beat journals its presence even "
            + "when the prose never says the names. The scene boundary reads it to open ONE encounter for the group.",
            FactCategory.LoadBearing, FactObservability.Observable, OutcomeClass.Presence,
            [Agent("a"), Agent("b"), Agent("c")],
            "Never extracted. The engine writes it for a group beat from the plan's bindings and the committed room."),
        new("group-act",
            "She took more than one at once",
            "The family's own record of a group act: `a` is the wife, `b` and `c` the men, `what` the form (she took "
            + "two, she directed them, she was between them, she watched them, the after). One record per act; the "
            + "family's later beats read it as the encounter being underway.",
            FactCategory.LoadBearing, FactObservability.Observable, OutcomeClass.Crossing,
            [Agent("a"), Agent("b"), Agent("c"), Text("what")],
            "Extracted when the scene clearly stages her with BOTH men at once and the act is theirs together: one "
            + "record, never one per man."),
        new("collection-step",
            "She saw one of them",
            "One juggling beat of the collection: she was with ONE man while the OTHER was elsewhere in her life. `a` is "
            + "the wife, `b` the man she was with, `c` the man she was not, `what` the form (one then the other, the "
            + "favourite). The record the other collection acts read: two of them, one per lover, is what 'the "
            + "collection' means.",
            FactCategory.LoadBearing, FactObservability.Observable, OutcomeClass.Crossing,
            [Agent("a"), Agent("b"), Agent("c"), Text("what")],
            "Extracted when she is with one of the two men and the other is deliberately kept elsewhere: one record for "
            + "the man in the room."),
        new("kept-apart",
            "She kept them from meeting",
            "She organised the two men so they never met: different rooms, different nights, different stories. `a` is "
            + "the wife, `b` the man she is with, `c` the other man, `what` the arrangement. The record the near-meet "
            + "beat is built on.",
            FactCategory.LoadBearing, FactObservability.Observable, OutcomeClass.Perception,
            [Agent("a"), Agent("b"), Agent("c"), Text("what")],
            "Never extracted. The collection family's keeping-apart act writes it."),
        new("found-out",
            "One of them found out about the other",
            "One lover learned that the other exists: a message seen, a name said wrong, a friend who talks. `a` is the "
            + "man who found out, `b` the wife, `c` the other man, `what` how he found out. The record the playing-them "
            + "act reads.",
            FactCategory.LoadBearing, FactObservability.Observable, OutcomeClass.Perception,
            [Agent("a"), Agent("b"), Agent("c"), Text("what")],
            "Extracted when one of the two men clearly learns about the other in her presence."),
        new("played",
            "She played one against the other",
            "She used what one knows against the other: a comparison, a threat, a promise, a jealousy she stoked on "
            + "purpose. `a` is the wife, `b` the man she is working on, `c` the man she uses, `what` the play. The record "
            + "the calm keeping-apart phase ends on.",
            FactCategory.LoadBearing, FactObservability.Observable, OutcomeClass.Perception,
            [Agent("a"), Agent("b"), Agent("c"), Text("what")],
            "Never extracted. The collection family's playing-them act writes it."),
        new("favourite",
            "She had a favourite",
            "She preferred one of them, and it shaped how she handled the other. `a` is the wife, `b` the favourite, `c` "
            + "the one who is not, `what` the preference. The reading the playing-them act uses.",
            FactCategory.Texture, FactObservability.Observable, OutcomeClass.Perception,
            [Agent("a"), Agent("b"), Agent("c"), Text("what")],
            "Never extracted. The collection family's favourite act writes it."),
        new("near-meet",
            "The night one nearly met the other",
            "The two lovers came close to meeting — the same party, the same corridor, one arriving as the other left — "
            + "and she stopped it. `a` is the wife, `b` the man she was with, `c` the man who nearly arrived, `what` how "
            + "close it came. The reading the playing-them act uses.",
            FactCategory.Texture, FactObservability.Observable, OutcomeClass.Perception,
            [Agent("a"), Agent("b"), Agent("c"), Text("what")],
            "Extracted when she visibly manages a near-meeting between the two men."),
    ];

    // ── the collection spark ────────────────────────────────────────────────────────────────────────────────────────

    private const string CollectionSparkId = "theme.collection.spark";

    // SPARK PRESENCE FIX (2026-11-24): the four presence clauses were removed; the lover-established history gate stays.
    // The acts keep the co-presence they need and the capability gate refuses a family with no playable/expected act.
    private const string CollectionSparkPreconditions =
        "exists(fact('lovers-before', {a: wife, b: other}))"
        + " or exists(fact('lovers-before', {a: wife, b: other2}))"
        + " or exists(fact('intimacy-step', {a: wife, b: other}))"
        + " or exists(fact('intimacy-step', {a: wife, b: other2}))";

    private static ContentPackEntry CollectionSpark() => Entry(
        CollectionSparkId,
        "The Collection: she has more than one lover and juggles them",
        "She has more than one lover and keeps them: one man in the room, the other in her life, and the two never meet. "
            + "The theme's wife half is appetite, nerve and organisational coldness; its husband half is his unawareness "
            + "or his helpless knowledge. It is not a threesome — the men are separate, and no beat puts her with both at "
            + "once — and it is not Competition, where she has chosen neither.",
        new Storylet(
            Initiator: new StoryletInitiator(Wife, null),
            Intention: new StoryletIntention("agent(wife).need.sexual >= 0", "agent(wife).need.sexual"),
            Roles:
            [
                new StoryletRole(Wife, "true", true, 0),
                new StoryletRole(Other, "true", true, 1),
                new StoryletRole(Other2, "true", true, 2),
                new StoryletRole(Husband, "true", true, 3),
            ],
            Preconditions: CollectionSparkPreconditions,
            Interest: "7",
            Tags: ["agenda:pursue", "content:theme", CollectionTag],
            Checks: [],
            Effects: [],
            Contract: new StoryletContract(
                [
                    "One of her lovers is in the room with her and the other exists in her life; the night is the "
                        + "juggling, not a group scene.",
                    "The two men are kept separate: neither knows the other is in the house unless the beat says so.",
                ],
                NoGroupContact,
                "Stop when both men's places in her night are established and neither has met the other.",
                []),
            Tempo: "tempo.steady",
            Duration: new MinuteRange(15, 30),
            Gap: new MinuteRange(0, 0),
            IntensityBand: new IntensityBand(1, 3),
            Cooldown: new StoryletCooldown(null, 3, new StoryletScope()),
            Milestones: [],
            ClosesBasins: null,
            ThemeClass: "scene-transforming",
            ThemeStage: "spark",
            ThemeCondition: "She has more than one lover and is keeping the two apart."));

    // ── the acts ────────────────────────────────────────────────────────────────────────────────────────────────────

    internal sealed record ActSpec(
        string Act,
        string Title,
        string Description,
        string Initiator,
        IReadOnlyList<string> Roles,
        IReadOnlyList<string> NonRendering,
        IReadOnlyList<string> GroupParticipants,
        string StateGate,
        string Interest,
        string IntentionPath,
        IReadOnlyList<string> Effects,
        string MustInclude,
        IReadOnlyList<string> MustNot,
        string StopCondition,
        IReadOnlyList<string> Tags);

    /// <summary>
    /// THE CHEATING GRADIENT (2026-11-23): each group and collection act's authored betrayal weight and act words.
    /// <para>
    /// <b>Group acts are HIGHER than the same act with one man</b> (the operator's explicit "group acts higher"): the
    /// mildest group act, bringing the second man in, is 55 - between oral and intercourse; watching two men is 85; and
    /// every core group sex act is 90-95, above the 80 of intercourse. None of them is justifiable ("it was only a
    /// handjob" has no analogue for a room of three), so the self-justification is unavailable for the whole group family
    /// and the guilt lands in full.
    /// </para>
    /// <para>
    /// <b>The collection is juggling, not a room of three</b>, so its weights sit where its actual acts sit: keeping two
    /// men apart and a near meeting are 15-20 (organising and lying), one lover finding out 20, playing them 25, and the
    /// two acts that stage intimacy with one man 40-45. Below 80, so every collection act carries her self-justification -
    /// which is exactly the rationalisation a woman keeping two lovers tells herself.
    /// </para>
    /// </summary>
    private sealed record BetrayalAuthoring(int Gravity, string What);

    private static readonly IReadOnlyDictionary<string, BetrayalAuthoring> BetrayalById =
        new SortedDictionary<string, BetrayalAuthoring>(StringComparer.Ordinal)
        {
            // ── group: always higher than the same act with one man ──────────────────────────────────────────────
            ["group.gathers-them"] = new(55, "bringing a second man in"),
            ["group.takes-two"] = new(95, "a group act"),
            ["group.directs-them"] = new(92, "a group act"),
            ["group.between-them"] = new(92, "a group act"),
            ["group.watches-them"] = new(85, "watching two men together"),
            ["group.after"] = new(90, "the after of a group act"),
            ["group.husband-joins"] = new(95, "her husband joining the group act"),
            ["group.husband-waits"] = new(92, "her husband kept outside the group act"),

            // ── the collection: juggling two lovers, one man at a time ────────────────────────────────────────────
            ["collect.sees-one-then-the-other"] = new(40, "juggling two lovers"),
            ["collect.keeps-them-apart"] = new(15, "keeping two lovers apart"),
            ["collect.one-finds-out"] = new(20, "a lover finding out about the other"),
            ["collect.favourite"] = new(45, "favouring one lover"),
            ["collect.near-meet"] = new(20, "the two lovers nearly meeting"),
            ["collect.plays-them"] = new(25, "playing the lovers against each other"),

            // ── EROTIC-ARC PHASE 3 registers: the SAME act and the SAME weight as their base ─────────────────────
            ["group.gathers-them.hungry"] = new(55, "bringing a second man in"),
            ["group.gathers-them.hesitant"] = new(55, "bringing a second man in"),
            ["group.takes-two.bold"] = new(95, "a group act"),
            ["group.takes-two.swept"] = new(95, "a group act"),
            ["group.directs-them.dominant"] = new(92, "a group act"),
            ["group.directs-them.yielding"] = new(92, "a group act"),
            ["collect.keeps-them-apart.practised"] = new(15, "keeping two lovers apart"),
            ["collect.keeps-them-apart.guilty"] = new(15, "keeping two lovers apart"),
            ["collect.plays-them.cruel"] = new(25, "playing the lovers against each other"),
            ["collect.plays-them.playful"] = new(25, "playing the lovers against each other"),
        };

    /// <summary>One act's authored weight, or a conversion error naming the act (no act may ship unweighted).</summary>
    private static BetrayalAuthoring BetrayalOf(ActSpec spec)
    {
        if (BetrayalById.TryGetValue(spec.Act, out var authoring))
        {
            return authoring;
        }

        throw new DramaConfigurationException(
            "DRAMA-SEED-001",
            $"GroupCollectionConverter: act '{spec.Act}' has no authored betrayal weight. The cheating gradient authors one "
            + "for every group/collection act; a missing weight is a conversion error, not a zero.");
    }

    internal static readonly IReadOnlyList<ActSpec> Acts =    [
        // ── group: her at the centre, two men ─────────────────────────────────────────────────────────────────────
        new("group.gathers-them",
            "She brings the second man in",
            "The move before the group: one man is with her and the second is somewhere else in the house. She goes to "
            + "him, or sends for him, and brings him back — the beat is the gathering, and the three are in one room when "
            + "it ends.",
            Wife, [Wife, Other, Other2, Husband], [Husband],
            [Wife, Other, Other2],
            GroupLive + " and present(wife) and present(other) and present(other2)"
                + " and together(wife, other) and not together(wife, other2)"
                + " and " + HusbandNotInTheRoom,
            "clamp(14 + 22 * (agent(wife).disposition.assertiveness / 100)"
                + " + 16 * (agent(wife).need.sexual / 100)"
                // E3 (2026-12-01): each man's own stats - the second man has to want to come in.
                + " + 10 * (agent(other2).drive.pursuit / 100), 0, 52)",
            "agent(wife).need.sexual",
            [
                "move_to('other2', 'wife')",
                "fact('group-act', {a: wife, b: other, c: other2, what: 'brought-them-together'}, channel: 'Private')",
                "add(agent(wife).affect.thrill, 3)",
                "add(agent(other2).affect.arousal, 2)",
            ],
            "She brings the second man to the one she already has: show her deciding to, the walk or the message that "
            + "fetches him, and the moment the three of them are in the same room. The beat ends with all three there.",
            [.. NoMergedBody, "her taking one man into another room instead of bringing him in", "a fourth person"],
            "Stop when the three are in one room and the door is shut.",
            ["agenda:intimacy", "content:group"]),

        new("group.takes-two",
            "She takes two",
            "The group act itself: her at the centre and both men with her at once. Each pair is its own — what she does "
            + "with one man is not done with, or given to, the other — and the beat is the first time the room holds all "
            + "three.",
            Wife, [Wife, Other, Other2, Husband], [Husband],
            [Wife, Other, Other2],
            GroupLive + " and " + ThreeInTheRoom + " and " + HusbandNotInTheRoom
                + " and not exists(fact('group-act', {a: wife, what: 'takes-two'}))",
            "clamp(18 + 26 * (agent(wife).need.sexual / 100)"
                + " + 14 * (100 - agent(wife).disposition.boundaryFirmness) / 100"
                // E3 (2026-12-01): the men's own arousal, not only hers.
                + " + 8 * ((agent(other).affect.arousal + agent(other2).affect.arousal) / 200), 0, 56)",
            "agent(wife).need.sexual",
            [
                "fact('intimacy-step', {a: wife, b: other, code: 'group-2a'}, channel: 'Private')",
                "fact('intimacy-step', {a: wife, b: other2, code: 'group-2b'}, channel: 'Private')",
                "fact('group-act', {a: wife, b: other, c: other2, what: 'takes-two'}, channel: 'Private')",
                "add(agent(wife).affect.thrill, 4)",
                "add(dyad(wife, other).attraction, 1)",
                "add(dyad(wife, other2).attraction, 1)",
            ],
            "She has both men at once, and the page must keep them TWO: each man's hands, his place, his part, and what "
            + "she does with one she does not do with the other in the same movement. Show her at the centre of it, "
            + "choosing between them from moment to moment.",
            [.. NoMergedBody, "both men touching each other", "the beat written as one man with two bodies"],
            "Stop when both men have been with her in the same room and neither has been merged into the other.",
            ["agenda:intimacy", "content:group"]),

        new("group.directs-them",
            "She directs them",
            "She runs the room: who goes where, who waits, who touches her and how. The positions are hers to give, and "
            + "each man gets his own instruction.",
            Wife, [Wife, Other, Other2, Husband], [Husband],
            [Wife, Other, Other2],
            GroupLive + " and " + ThreeInTheRoom + " and " + HusbandNotInTheRoom + " and " + EncounterBegun
                + " and not exists(fact('group-act', {a: wife, what: 'directs-them'}))",
            "clamp(14 + 26 * (agent(wife).disposition.assertiveness / 100)"
                + " + 14 * (agent(wife).need.climax / 100)"
                + " + 8 * ((agent(other).affect.arousal + agent(other2).affect.arousal) / 200), 0, 54)",
            "agent(wife).disposition.assertiveness",
            [
                "fact('intimacy-step', {a: wife, b: other, code: 'group-direct-a'}, channel: 'Private')",
                "fact('intimacy-step', {a: wife, b: other2, code: 'group-direct-b'}, channel: 'Private')",
                "fact('group-act', {a: wife, b: other, c: other2, what: 'directs-them'}, channel: 'Private')",
                "add(agent(wife).need.climax, 4)",
                "add(agent(other).affect.arousal, 2)",
                "add(agent(other2).affect.arousal, 2)",
            ],
            "She tells each man what to do, and the instructions are different and specific: one is told to wait, one is "
            + "told to move, one is told where to put his hands. Both men obey her in their own way, and what she asks of "
            + "one is not what she asks of the other.",
            [.. NoMergedBody, "one man giving the orders", "both men doing the same thing"],
            "Stop when both men are doing what she told them and she is still the one deciding.",
            ["agenda:intimacy", "content:group"]),

        new("group.between-them",
            "She is between them",
            "The group's physical centre: one man at her back, one in front, and she is the place the two of them meet. "
            + "Each pair is its own; the men are joined through her and not to each other.",
            Wife, [Wife, Other, Other2, Husband], [Husband],
            [Wife, Other, Other2],
            GroupLive + " and " + ThreeInTheRoom + " and " + HusbandNotInTheRoom + " and " + EncounterBegun
                + " and not exists(fact('group-act', {a: wife, what: 'between-them'}))",
            "clamp(16 + 24 * (agent(wife).need.sexual / 100)"
                + " + 12 * (agent(wife).affect.arousal / 100)"
                + " + 8 * ((agent(other).affect.arousal + agent(other2).affect.arousal) / 200), 0, 54)",
            "agent(wife).affect.arousal",
            [
                "fact('intimacy-step', {a: wife, b: other, code: 'group-between-a'}, channel: 'Private')",
                "fact('intimacy-step', {a: wife, b: other2, code: 'group-between-b'}, channel: 'Private')",
                "fact('group-act', {a: wife, b: other, c: other2, what: 'between-them'}, channel: 'Private')",
                "add(agent(wife).affect.arousal, 4)",
                "add(agent(wife).affect.thrill, 2)",
            ],
            "She is between the two men: one at her back, one in front, her body the place they meet. The contact is "
            + "between her and each of them — the two men are not touching each other — and the page must keep both "
            + "bodies distinct and her in the middle of them.",
            [.. NoMergedBody, "the two men touching each other", "her written as a gap between two men rather than a "
                + "participant"],
            "Stop when she is physically between them and both of them are with her.",
            ["agenda:intimacy", "content:group"]),

        new("group.watches-them",
            "She watches the two men together",
            "She steps back and makes them the act: the two men with each other while she watches, directs or enjoys it. "
            + "This is the group's one same-sex beat, so the boundary rules' tags are on it: when a rule forbids it, the "
            + "beat is ineligible.",
            Wife, [Wife, Other, Other2, Husband], [Husband],
            [Wife, Other, Other2],
            GroupLive + " and " + ThreeInTheRoom + " and " + HusbandNotInTheRoom + " and " + EncounterBegun
                + " and not exists(fact('group-act', {a: wife, what: 'watches-them'}))",
            "clamp(8 + 24 * (agent(wife).disposition.exhibitionism / 100)"
                + " + 16 * (agent(wife).disposition.manipulativeness / 100)"
                + " + 12 * (dyad(other, other2).attraction / 100)"
                + " + 6 * ((agent(other).disposition.assertiveness + agent(other2).disposition.assertiveness) / 200), 0, 48)",
            "agent(wife).affect.thrill",
            [
                "fact('intimacy-step', {a: other, b: other2, code: 'group-watch'}, channel: 'Private')",
                "fact('group-act', {a: wife, b: other, c: other2, what: 'watches-them'}, channel: 'Private')",
                "add(agent(wife).affect.thrill, 5)",
                "add(dyad(other, other2).attraction, 4)",
            ],
            "She is not in the act: she watches the two men with each other, and the page must stage that contact "
            + "between them while she is the one it is for. Her part is the watching — what she says, where she sits, "
            + "what she makes them do next.",
            [.. NoMergedBody, "her joining the two men's contact", "the two men's contact staged as if she were not there"],
            "Stop when the two men's contact has been on the page and she has answered it.",
            ["agenda:intimacy", "content:group", "same-sex", "gay"]),

        new("group.after",
            "The after",
            "The beat after the group act: the three of them in the room afterwards, the choices that follow (who stays, "
            + "who is sent away, what she says to each of them), and the state the night is left in.",
            Wife, [Wife, Other, Other2, Husband], [Husband],
            [Wife, Other, Other2],
            GroupLive + " and " + ThreeInTheRoom + " and " + HusbandNotInTheRoom + " and " + GroupUnderway
                + " and not exists(fact('group-act', {a: wife, what: 'after'}))",
            "clamp(8 + 18 * (agent(wife).need.attention / 100)"
                + " + 12 * (agent(wife).affect.confidence / 100), 0, 40)",
            "agent(wife).need.attention",
            [
                "fact('group-act', {a: wife, b: other, c: other2, what: 'after'}, channel: 'Private')",
                "add(agent(wife).affect.confidence, 2)",
                "add(agent(other).affect.tension, 2)",
                "add(agent(other2).affect.tension, 2)",
            ],
            "The act is over and the room has to settle: the three of them in the aftermath, what each of them does "
            + "next, and what she decides for them. No new intimacy is begun here — this is the accounting.",
            [.. NoMergedBody, "a new act beginning", "the beat skipping straight to the next room"],
            "Stop when the three of them have answered what just happened and she has decided who stays.",
            ["agenda:intimacy", "content:group"]),

        // ── the husband as an OPTIONAL participant, by state ─────────────────────────────────────────────────────
        new("group.husband-joins",
            "Her husband joins them",
            "The Stag shape: his numbers make him a participant, and he joins her and the other man as the second man "
            + "of the group. He is not a witness here — he is one of the two.",
            Husband, [Wife, Other, Husband], [],
            [Wife, Other, Husband],
            GroupLive + " and " + StagJoining
                + " and not exists(fact('group-act', {a: wife, what: 'husband-joins'}))",
            "clamp(12 + 20 * (agent(husband).disposition.compersion / 100)"
                + " + 14 * (agent(wife).need.sexual / 100)"
                + " + 8 * (agent(other).affect.arousal / 100), 0, 52)",
            "agent(husband).disposition.compersion",
            [
                "fact('intimacy-step', {a: wife, b: other, code: 'group-join-other'}, channel: 'Private')",
                "fact('intimacy-step', {a: wife, b: husband, code: 'group-join-husband'}, channel: 'Private')",
                "fact('group-act', {a: wife, b: other, c: husband, what: 'husband-joins'}, channel: 'Private')",
                "add(agent(husband).affect.arousal, 4)",
                "add(dyad(husband, other).trust, 2)",
            ],
            "Her husband is IN this, not watching it: he takes his own part with her beside the other man, and the two "
            + "men do not touch each other. Show him choosing it and her receiving him, and keep his part distinct from "
            + "the other man's.",
            [
                "a fourth person in the room taking part",
                "the husband watching from outside the room",
                "two of the three treated as one body",
                "the two men touching each other",
            ],
            "Stop when he has taken his own part with her and all three are still in the room.",
            ["agenda:intimacy", "content:group"]),

        new("group.husband-waits",
            "Her husband waits outside the room",
            "The Cuckold shape: his numbers make the exclusion the point. The three of them are in the room and he is "
            + "present but kept out of it — on the other side of the door, told to wait, able to hear — and the act "
            + "records the exclusion.",
            Wife, [Wife, Other, Other2, Husband], [],
            [Wife, Other, Other2],
            GroupLive + " and " + CuckoldExclusion
                + " and not exists(fact('group-act', {a: wife, what: 'husband-waits'}))",
            "clamp(12 + 22 * (agent(wife).disposition.assertiveness / 100)"
                + " + 16 * (agent(husband).disposition.humiliation / 100), 0, 50)",
            "agent(wife).disposition.assertiveness",
            [
                "fact('excluded', {a: wife, b: husband, how: 'watched'}, channel: 'Public')",
                "fact('intimacy-step', {a: wife, b: other, code: 'group-wait-a'}, channel: 'Private')",
                "fact('intimacy-step', {a: wife, b: other2, code: 'group-wait-b'}, channel: 'Private')",
                "fact('group-act', {a: wife, b: other, c: other2, what: 'husband-waits'}, channel: 'Private')",
                "add(agent(husband).affect.tension, 6)",
                "add(agent(husband).disposition.humiliation, 1)",
            ],
            "Her husband is NOT in the room: he is on the other side of the door, present and kept out of it, and the "
            + "beat must not put him inside or give him a view. The three in the room are her and the two men, and the "
            + "page must be able to hear him out there.",
            [
                "a fourth person in the room taking part",
                "the husband given a part",
                "two of the three treated as one body",
                "the husband brought inside the room",
            ],
            "Stop when the three in the room have gone on without him and he is still outside it.",
            ["agenda:intimacy", "content:group"]),

        // ── the collection: two lovers, separate beats, no group scene ─────────────────────────────────────────
        new("collect.sees-one-then-the-other",
            "She sees one, then arranges the other",
            "One lover is in the room and the other is in her night: the beat stages the first and arranges the second — "
            + "a message, a time, a door — so the page carries both men while only one of them is with her.",
            Wife, [Wife, Other, Other2], [Other2], [],
            CollectionLive + " and present(wife) and present(other) and present(other2) and together(wife, other)"
                + " and not together(other2, wife)"
                + " and not exists(fact('collection-step', {a: wife, what: 'one-then-the-other'}))",
            "clamp(14 + 22 * (agent(wife).need.sexual / 100)"
                + " + 12 * (agent(wife).disposition.manipulativeness / 100), 0, 46)",
            "agent(wife).need.sexual",
            [
                "fact('intimacy-step', {a: wife, b: other, code: 'collect-one'}, channel: 'Private')",
                "fact('collection-step', {a: wife, b: other, c: other2, what: 'one-then-the-other'}, channel: 'Private')",
                "add(dyad(wife, other).attraction, 2)",
                "add(agent(wife).need.attention, 2)",
            ],
            "She is with ONE man and arranging the other: show the one in the room and, on the page, the message or the "
            + "time or the door that brings the second man later. The two men are never in the room together and the beat "
            + "does not put her with both.",
            [.. NoGroupContact, "both men in the room", "her telling the man in the room about the other"],
            "Stop when the one man has been with her and the other is expected.",
            ["agenda:pursue", "content:collection", CollectionTag]),

        new("collect.keeps-them-apart",
            "She keeps them apart",
            "The organising: different rooms, different nights, different stories about where she has been. The two men "
            + "are on stage and she makes sure they are nowhere near each other.",
            Wife, [Wife, Other, Other2], [Other2], [],
            CollectionLive + " and present(wife) and present(other) and present(other2) and together(wife, other)"
                + " and not together(other2, wife) and not together(other, other2)"
                + " and " + OneLoverEstablished + " and not exists(fact('found-out', {a: other, b: wife}))"
                + " and not exists(fact('found-out', {a: other2, b: wife}))"
                + " and not exists(fact('kept-apart', {a: wife}))"
                + " and not exists(fact('played', {a: wife}))",
            "clamp(10 + 20 * (agent(wife).disposition.manipulativeness / 100)"
                + " + 14 * (agent(wife).disposition.assertiveness / 100), 0, 42)",
            "agent(wife).disposition.manipulativeness",
            [
                "fact('kept-apart', {a: wife, b: other, c: other2, what: 'kept-apart'}, channel: 'Private')",
                "add(agent(wife).affect.tension, 2)",
                "add(agent(other2).affect.tension, 2)",
            ],
            "She manages the two men's distance: a story about where she was, a room changed, a night moved. Show the "
            + "organisation — the lie is practical, not romantic — and keep the second man out of the room.",
            [.. NoGroupContact, "the two men meeting in this beat", "her telling either man the truth about the other"],
            "Stop when the two men are safely apart and she has done something to keep them so.",
            ["agenda:pursue", "content:collection", CollectionTag]),

        new("collect.one-finds-out",
            "One of them finds out about the other",
            "The leak: one of her lovers learns that the other exists — a message seen, a name said wrong, a friend who "
            + "talks — and she has to hold it.",
            Wife, [Wife, Other, Other2], [Other2], [],
            CollectionLive + " and present(wife) and present(other) and present(other2) and together(wife, other)"
                + " and " + OneLoverEstablished
                + " and not exists(fact('found-out', {a: other, b: wife}))"
                + " and not exists(fact('found-out', {a: other2, b: wife}))",
            "clamp(10 + 18 * (agent(wife).affect.tension / 100)"
                + " + 16 * (agent(other).affect.jealousy / 100), 0, 44)",
            "agent(wife).disposition.manipulativeness",
            [
                "fact('found-out', {a: other, b: wife, c: other2, what: 'found-out'}, channel: 'Public')",
                "add(agent(other).affect.jealousy, 4)",
                "add(agent(wife).affect.tension, 3)",
            ],
            "One of the two men learns about the other in her presence: the message he was not meant to see, the name "
            + "that slipped, the friend who said too much. The other man is not in the room and the beat is the "
            + "moment of the finding out, not a confrontation between the men.",
            [.. NoGroupContact, "the two men confronting each other", "her confessing everything calmly"],
            "Stop when one of them knows about the other and she has had to answer for it.",
            ["agenda:pursue", "content:collection", CollectionTag]),

        new("collect.favourite",
            "She has a favourite",
            "One of the two is favoured and she acts on it: more time, more warmth, a preference she admits to herself or "
            + "to him. The other is kept, not chosen — this is not a choice between them.",
            Wife, [Wife, Other, Other2], [Other2], [],
            CollectionLive + " and present(wife) and present(other) and present(other2)"
                + " and together(wife, other) and " + BothLoversEstablished
                + " and not exists(fact('favourite', {a: wife}))",
            "clamp(12 + 20 * (dyad(wife, other).attraction / 100)"
                + " + 14 * (agent(wife).need.sexual / 100), 0, 44)",
            "agent(wife).need.sexual",
            [
                "fact('favourite', {a: wife, b: other, c: other2, what: 'favourite'}, channel: 'Private')",
                "fact('intimacy-step', {a: wife, b: other, code: 'collect-favourite'}, channel: 'Private')",
                "add(dyad(wife, other).attraction, 3)",
                "add(agent(other2).affect.tension, 2)",
            ],
            "She gives one man more than the other, and she knows it: a longer night, a different register, a thing she "
            + "does not do with the second. Show the preference as hers, not as a choice — she is keeping them both.",
            [.. NoGroupContact, "her choosing one and dismissing the other", "both men in the room"],
            "Stop when the preference has been acted on and the other man is still in her life.",
            ["agenda:pursue", "content:collection", CollectionTag]),

        new("collect.near-meet",
            "The night one nearly meets the other",
            "It nearly comes apart: the same party, the same corridor, one arriving as the other leaves. She sees it "
            + "coming and stops it, and both men go on not knowing.",
            Wife, [Wife, Other, Other2], [Other2], [],
            CollectionLive + " and present(wife) and present(other) and present(other2) and together(wife, other)"
                + " and not together(other2, wife) and not together(other, other2)"
                + " and exists(fact('kept-apart', {a: wife}))"
                + " and not exists(fact('near-meet', {a: wife}))",
            "clamp(10 + 22 * (agent(wife).affect.thrill / 100)"
                + " + 14 * (agent(wife).affect.tension / 100), 0, 44)",
            "agent(wife).affect.tension",
            [
                "fact('near-meet', {a: wife, b: other, c: other2, what: 'nearly-met'}, channel: 'Public')",
                "add(agent(wife).affect.thrill, 4)",
                "add(agent(wife).affect.tension, 4)",
            ],
            "The two men nearly meet — the same room, the same corridor, one arriving as the other leaves — and she "
            + "stops it with a word, a door, a lie. Both men are on stage and only ONE is with her; the other comes "
            + "close and does not arrive.",
            [.. NoGroupContact, "the two men actually meeting", "her leaving with both of them"],
            "Stop when the near-meeting has been turned and the two men still do not know about each other.",
            ["agenda:pursue", "content:collection", CollectionTag]),

        new("collect.plays-them",
            "She plays them against each other",
            "She uses what she knows: the one who found out is told a little, the favourite is dangled, the other is "
            + "made jealous on purpose. The juggling becomes an instrument.",
            Wife, [Wife, Other, Other2], [Other2], [],
            CollectionLive + " and present(wife) and present(other) and present(other2) and together(wife, other)"
                + " and not together(other2, wife)"
                + " and (exists(fact('found-out', {a: other, b: wife}))"
                + " or exists(fact('found-out', {a: other2, b: wife})))"
                + " and (exists(fact('favourite', {a: wife})) or exists(fact('near-meet', {a: wife})))"
                + " and not exists(fact('played', {a: wife}))",
            "clamp(12 + 22 * (agent(wife).disposition.manipulativeness / 100)"
                + " + 16 * (agent(wife).disposition.assertiveness / 100), 0, 48)",
            "agent(wife).disposition.manipulativeness",
            [
                "fact('played', {a: wife, b: other, c: other2, what: 'played-them'}, channel: 'Private')",
                "add(agent(other).affect.jealousy, 3)",
                "add(agent(other2).affect.tension, 3)",
                "add(agent(wife).affect.confidence, 2)",
            ],
            "She works one man against the other: what the favourite gets, what the jealous one is told, what a name "
            + "does when she says it. Both men are on stage and only one is with her; show the play as hers and the two "
            + "men as separate.",
            [.. NoGroupContact, "the two men in the room together", "her losing control of the play"],
            "Stop when she has made one man's knowledge of the other work for her.",
            ["agenda:pursue", "content:collection", CollectionTag]),
    ];

    // ── EROTIC-ARC PHASE 3 (2026-12-02): the opposed registers of the five pivots ──────────────────────────────────

    /// <summary>
    /// The opposed registers of the five group/collection pivots (EROTIC-ARC-PLAN §4 Phase 3, §8 D1/D2, §9.1/§9.2).
    /// <para>
    /// Each pair is a REGISTER of its base act, not a new rung: the row is the base's <see cref="ActSpec"/> with its own id
    /// (<c>group.directs-them.dominant</c>), its own interest over dims whose TOP weight is disjoint from the base's and its
    /// sibling's, and one state delta. Everything else — the presence gate, the <c>group-act</c> <c>what</c>, the D-044
    /// acceptance / three-in-the-room preconditions, the roles, the group participants, the band, the tags, the must-not
    /// list and the betrayal weight — is the base's, because the row IS the same beat at the same moment. The effects'
    /// committed fact is unchanged, so the base's one-shot guard (<c>not exists(group-act {what})</c> /
    /// <c>not exists(kept-apart)</c> / <c>not exists(played)</c>) closes whichever of the pivot fired: the rows are
    /// ALTERNATIVES, never a ladder. (<c>group.gathers-them</c> is the one base with no one-shot guard of its own — its
    /// rows share its committed <c>what</c> exactly as the base does, so no downstream read changes.)
    /// </para>
    /// </summary>
    internal static readonly IReadOnlyList<ActSpec> Registers = BuildRegisters();

    private static IReadOnlyList<ActSpec> BuildRegisters()
    {
        var byAct = Acts.ToDictionary(spec => spec.Act, StringComparer.Ordinal);
        return
        [
            // ── group.directs-them: she runs the room because she expects to be obeyed, or because she is caring ────
            Register(byAct["group.directs-them"], "dominant",
                "Direct them, and take the obedience as her due",
                "The dominant register: the same room, the same instructions, the same three in it as the base "
                    + "directing — she runs them from her own assurance rather than from the act, and the obedience is "
                    + "what she expects.",
                "clamp(6 + 24 * (agent(wife).disposition.selfRegard / 100)"
                    + " + 16 * (agent(wife).disposition.assertiveness / 100), 0, 54)",
                "add(agent(wife).disposition.selfRegard, 1)",
                "The register is dominant: she runs the room from her own assurance rather than from the act — the "
                    + "instructions are hers because she expects to be obeyed, and she takes the obedience as her due."),
            Register(byAct["group.directs-them"], "yielding",
                "Direct them, and make the directing care",
                "The yielding register: the same room, the same instructions, the same three in it as the base "
                    + "directing — she runs them by looking after them, and the room is arranged for their pleasure as "
                    + "much as hers.",
                "clamp(6 + 24 * (agent(wife).disposition.warmth / 100)"
                    + " + 16 * (agent(wife).disposition.conscience / 100), 0, 54)",
                "add(agent(wife).disposition.warmth, 1)",
                "The register is yielding: she directs them, but the directing is care — she sends one man where he will "
                    + "be happiest and keeps the other close, and the room is run for their pleasure as much as hers."),

            // ── group.takes-two: she takes them as a dare, or is taken by the room ───────────────────────────────────
            Register(byAct["group.takes-two"], "bold",
                "Take two, as a dare",
                "The bold register: the same group act, the same room of three, the same committed record as the base "
                    + "takes-two — the decision is made before either man can weigh it.",
                "clamp(6 + 24 * (agent(wife).affect.thrill / 100)"
                    + " + 16 * (agent(wife).disposition.selfRegard / 100), 0, 56)",
                "add(agent(wife).affect.thrill, 2)",
                "The register is bold: she takes them both the way she takes a dare — the decision is made before either "
                    + "man can weigh it, and she does not look to them for permission."),
            Register(byAct["group.takes-two"], "swept",
                "Take two, because the room sweeps her",
                "The swept register: the same group act, the same room of three, the same committed record as the base "
                    + "takes-two — she is taken by it rather than taking it.",
                "clamp(6 + 26 * (agent(wife).affect.arousal / 100)"
                    + " + 16 * (agent(wife).need.sexual / 100), 0, 56)",
                "add(agent(wife).affect.arousal, 2)",
                "The register is swept: she is taken by it rather than taking it — the room and the two men arrive on her "
                    + "and she stops deciding, her body answering before she has chosen anything."),

            // ── group.gathers-them: she fetches the second man out of appetite, or against her conscience ────────────
            Register(byAct["group.gathers-them"], "hungry",
                "Bring the second man in, hungry for it",
                "The hungry register: the same gathering, the same walk or message that fetches him, the same committed "
                    + "record as the base gather — she wants the new man in the room.",
                "clamp(6 + 24 * (agent(wife).need.novelty / 100)"
                    + " + 16 * (agent(wife).affect.arousal / 100), 0, 52)",
                "add(agent(wife).affect.arousal, 2)",
                "The register is hungry: she fetches the second man because she wants the new one in the room — the "
                    + "gathering is appetite, not arrangement, and she does not pretend otherwise to herself."),
            Register(byAct["group.gathers-them"], "hesitant",
                "Bring the second man in, and hate the bringing",
                "The hesitant register: the same gathering, the same walk or message that fetches him, the same committed "
                    + "record as the base gather — she goes to the door anyway, and the going costs her.",
                "clamp(6 + 24 * (agent(wife).disposition.conscience / 100)"
                    + " + 16 * (agent(wife).affect.guilt / 100), 0, 52)",
                "add(agent(wife).affect.guilt, 2)",
                "The register is hesitant: she fetches him and hates the fetching — she goes to the door anyway, but the "
                    + "page shows the pause on the stairs and the thing she tells herself before she opens it."),

            // ── collect.keeps-them-apart: practised coldness, or a conscience that notices ──────────────────────────
            Register(byAct["collect.keeps-them-apart"], "practised",
                "Keep them apart, as a skill she has used before",
                "The practised register: the same keeping-apart, the same two men on stage and one kept elsewhere, the "
                    + "same committed record as the base — the story is ready before the question.",
                "clamp(6 + 24 * (agent(wife).disposition.discretion / 100)"
                    + " + 16 * (agent(wife).disposition.manipulativeness / 100), 0, 42)",
                "add(agent(wife).disposition.discretion, 1)",
                "The register is practised: keeping them apart is a skill she has used before — the story is ready before "
                    + "the question, the rooms are chosen in advance, and nothing about it is improvised."),
            Register(byAct["collect.keeps-them-apart"], "guilty",
                "Keep them apart, and feel the lie",
                "The guilty register: the same keeping-apart, the same two men on stage and one kept elsewhere, the same "
                    + "committed record as the base — the lie is practical, and it costs her to notice how easy it is.",
                "clamp(6 + 24 * (agent(wife).disposition.conscience / 100)"
                    + " + 16 * (agent(wife).affect.guilt / 100), 0, 42)",
                "add(agent(wife).affect.guilt, 2)",
                "The register is guilty: she keeps them apart and it costs her — the lie is practical, and the page shows "
                    + "her noticing how easy it has become."),

            // ── collect.plays-them: cruelty, or a game she enjoys ───────────────────────────────────────────────────
            Register(byAct["collect.plays-them"], "cruel",
                "Play them, and mean the pain",
                "The cruel register: the same play, the same two men on stage and one worked against the other, the same "
                    + "committed record as the base — the point is what the play costs the man it lands on.",
                "clamp(6 + 24 * (agent(wife).affect.tension / 100)"
                    + " + 16 * (agent(wife).disposition.manipulativeness / 100), 0, 48)",
                "add(agent(other2).affect.tension, 2)",
                "The register is cruel: she plays them because she can, and the point is the pain — she says the thing "
                    + "that will land, and she watches it land."),
            Register(byAct["collect.plays-them"], "playful",
                "Play them, and enjoy the game",
                "The playful register: the same play, the same two men on stage and one worked against the other, the same "
                    + "committed record as the base — the jealousy she stirs is a joke she is in on.",
                "clamp(6 + 24 * (agent(wife).disposition.warmth / 100)"
                    + " + 16 * (agent(wife).affect.thrill / 100), 0, 48)",
                "add(agent(wife).affect.thrill, 2)",
                "The register is playful: the play is a game she enjoys — light, quick, and almost kind, with the "
                    + "jealousy she stirs treated as a joke she is in on."),
        ];
    }

    /// <summary>
    /// One register row of a base act: the base's whole spec (presence/one-shot gate, committed <c>what</c>, roles, group
    /// participants, band, tags, must-not list, stop condition, intention path and betrayal weight) with a new id, its own
    /// interest, one register state delta and a contract clause naming the register. Generated rows, per D1; the base act
    /// is never re-authored.
    /// </summary>
    private static ActSpec Register(
        ActSpec baseSpec,
        string register,
        string title,
        string description,
        string interest,
        string extraEffect,
        string registerClause)
        => baseSpec with
        {
            Act = baseSpec.Act + "." + register,
            Title = title,
            Description = description,
            Interest = interest,
            Effects = [.. baseSpec.Effects, extraEffect],
            MustInclude = baseSpec.MustInclude + " " + registerClause,
        };

    public static IReadOnlyList<ContentPackEntry> Convert()
    {
        var acts = new List<ActSpec>(Acts.Count + Registers.Count);
        acts.AddRange(Acts);
        acts.AddRange(Registers);

        var entries = new List<ContentPackEntry>(Facts.Count + 1 + acts.Count);
        foreach (var fact in Facts)
        {
            entries.Add(FactType(fact));
        }

        entries.Add(CollectionSpark());

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var spec in acts)
        {
            if (!seen.Add(spec.Act))
            {
                throw new DramaConfigurationException(
                    "DRAMA-SEED-001",
                    $"GroupCollectionConverter: two acts share the id '{spec.Act}'.");
            }

            entries.Add(Act(spec));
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
            MigrationCommon.Source(new SourceItem(
                "generated",
                "GROUP SCENES / THE COLLECTION (2026-11-23)",
                "the fact the group/collection families write and read")),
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
        var tags = new List<string>(spec.Tags);
        tags.Sort(StringComparer.Ordinal);

        var roles = new List<StoryletRole>(spec.Roles.Count);
        for (var order = 0; order < spec.Roles.Count; order++)
        {
            var role = spec.Roles[order];
            roles.Add(new StoryletRole(role, "true", !spec.NonRendering.Contains(role, StringComparer.Ordinal), order));
        }

        var isGroup = spec.GroupParticipants.Count > 0;
        var betrayal = BetrayalOf(spec);

        // THE CHEATING GRADIENT: below the sex threshold the act's contract REQUIRES the prose to show her telling
        // herself it is not really cheating (the same clause the ladder's below-sex rungs carry). The group family is
        // entirely above 80, so it carries no such clause and the guilt lands.
        var mustInclude = new List<string> { spec.MustInclude };
        if (BetrayalGravity.JustificationAvailable(betrayal.Gravity))
        {
            mustInclude.Add(BetrayalGravity.JustificationClause);
        }

        var payload = new Storylet(
            Initiator: new StoryletInitiator(spec.Initiator, null),
            Intention: new StoryletIntention(
                $"{spec.IntentionPath} >= 0",
                $"1 + {spec.IntentionPath}"),
            Roles: roles,
            Preconditions: spec.StateGate,
            Interest: spec.Interest,
            Tags: tags,
            Checks: [],
            Effects: spec.Effects,
            Contract: new StoryletContract(
                mustInclude,
                spec.MustNot,
                spec.StopCondition,
                []),
            Tempo: "tempo.steady",
            Duration: new MinuteRange(5, 20),
            Gap: new MinuteRange(0, 0),
            IntensityBand: new IntensityBand(1, 5),
            // One showing of each act per session is enforced by the act's own committed fact; the step cooldown only
            // has to stop a re-draw inside the same beat.
            Cooldown: new StoryletCooldown(null, 3, new StoryletScope()),
            Milestones: [],
            ClosesBasins: null,
            GroupScene: isGroup ? true : null,
            GroupParticipants: isGroup ? spec.GroupParticipants : null,
            // THE CHEATING GRADIENT: the act's authored weight and words (group higher than the same act with one man;
            // the collection at its own act's level). The commit-stage pass records it and lands the guilt.
            BetrayalGravity: betrayal.Gravity,
            BetrayalWhat: betrayal.What);

        return Entry(
            spec.Act,
            (isGroup ? "Group: " : "The Collection: ") + spec.Title,
            spec.Description,
            payload);
    }

    private static ContentPackEntry Entry(string id, string title, string description, Storylet payload) =>
        new(
            CatalogKinds.Storylet,
            id,
            "Global",
            title,
            description,
            MigrationCommon.Source(new SourceItem(
                "generated",
                "GROUP SCENES / THE COLLECTION (2026-11-23)",
                "the group/collection family's " + (id == CollectionSparkId ? "spark" : "act " + id))),
            MigrationCommon.Serialize(payload));
}
