using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// THE AFFAIR AND THE FLING (2026-11-23, THEME-MODEL §2 #3/#4 and §3): themes 3 and 4 — the same situation seen from
/// different dyad histories.
/// <para>
/// <b>The one state that separates them.</b> <c>lovers-before{a: wife, b: other}</c> (see
/// <c>Journal/DyadHistory</c>): the Fling's four acts all require that it is ABSENT, the Affair's five all require that
/// it is PRESENT, and the two sparks' preconditions are exact negations of one another. No cast can be both, no night can
/// be both, and the difference between the two themes is not a line of prose — it is a fact about the couple's past.
/// </para>
/// <para>
/// <b>The Fling (theme 4).</b> The first time with this man: no history, no routine, nothing to fall back on. Wife
/// component: freedom, novelty, disinhibition; husband component: present, absent, or indifferent — he isn't what makes
/// it possible (an absent husband scores like an inattentive one, which is why the spark's half has no
/// <c>present(husband)</c> guard). Its four acts are the model's four: <b>the approach</b>, <b>the first time</b>, <b>the
/// morning after that means nothing (or everything)</b>, and <b>the decision not to tell</b>. The first-time act's
/// contract carries the first-time framing as a <c>mustNot</c>: the prose may not read as an established affair, because
/// the whole theme is that nothing is established.
/// </para>
/// <para>
/// <b>The Affair (theme 3).</b> They have done it before: prior intimacy, a routine, an excuse that already works. Wife
/// component: appetite, willingness to lie, the habit of it; husband component: his absence or his inattention, and his
/// suspicion if it grows. Its five acts are the model's five: <b>meeting again</b> (a routine), <b>the cover story</b>
/// (the <c>alibi</c> fact — what she tells him, and whether it holds), <b>the near-miss where the excuse is tested</b>,
/// <b>the familiarity that gives them away</b>, and <b>the double life at home</b>. The alibi is not decoration: the
/// suspicion pass (<c>Journal/AffairSuspicion</c>) reads it, and evidence that contradicts it — the near-miss's own
/// <c>alibi-doubted</c>, the discovery family's <c>evidence-found</c> and <c>asked</c>, a second cover story — writes
/// <c>suspected</c>, which the acceptance ladder consumes. The third contradiction is the pattern, and the pattern is
/// what opens the discovery branch.
/// </para>
/// <para>
/// <b>Neither theme needs the husband away.</b> The operator's correction (THEME-MODEL §3): at a party he is occupied,
/// looking the other way, or not there yet. No gate in either family reads a location, a clock, an arena or a step; the
/// two that need him (the cover story, the double life, the decision not to tell) need him PRESENT and in the room,
/// because those acts are about telling him something, and the rest work whether he is in the house or not.
/// </para>
/// </summary>
public static class AffairFlingActConverter
{
    internal const string Wife = "wife";
    internal const string Other = "other";
    internal const string Husband = "husband";

    internal const string AffairFamily = "affair";
    internal const string FlingFamily = "fling";

    /// <summary>The cover story's fact type: what she tells him, and (by being tested) whether it holds.</summary>
    internal const string AlibiFactType = "alibi";

    /// <summary>The per-dyad history fact the two themes are separated by (written by genesis and by DyadHistory).</summary>
    internal const string LoversBeforeFactType = "lovers-before";

    // ── the one history reading, in the two directions ──────────────────────────────────────────────────────────────

    /// <summary>The dyad HAS a past: the Affair's whole family gate.</summary>
    internal const string History = "exists(fact('lovers-before', {a: wife, b: other}))";

    /// <summary>The dyad has NO past: the Fling's whole family gate (the exact negation of <see cref="History"/>).</summary>
    internal const string NoHistory = "not exists(fact('lovers-before', {a: wife, b: other}))";

    /// <summary>
    /// The same two readings for the acts that bind only the couple. A gate may not name an unbound role (DRAMA-CEL-003 at
    /// selection, the CUCKOLD release's C-10): the cover story, the near-miss, the double life and the decision not to tell
    /// are beats with no third position, so they read the WIFE-ONLY halves of the same facts — `lovers-before` is always
    /// written `a: wife`, so the wife-only pattern is the same statement, not a weaker one.
    /// </summary>
    internal const string HistoryDuo = "exists(fact('lovers-before', {a: wife}))";

    /// <summary>The wife-only absence: the couple-only fling act's history gate (see <see cref="HistoryDuo"/>).</summary>
    internal const string NoHistoryDuo = "not exists(fact('lovers-before', {a: wife}))";

    /// <summary>The live family gate every act of a family carries.</summary>
    internal static string ThemeGate(string family) => "exists(fact('theme-ignited', {theme: '" + family + "'}))";

    /// <summary>The pair are in one place, both on stage: the physical floor of every act of either family.</summary>
    internal const string PairTogether = "present(wife) and present(other) and together(wife, other)";

    /// <summary>The couple are in one place, both on stage: the acts that tell him something.</summary>
    internal const string CoupleTogether = "present(wife) and present(husband) and together(husband, wife)";

    /// <summary>All three in one room: the familiarity that gives them away is seen.</summary>
    internal const string RoomOfThree =
        "present(husband) and present(wife) and present(other)"
        + " and together(husband, wife) and together(wife, other)";

    // ── facts ───────────────────────────────────────────────────────────────────────────────────────────────────────

    internal sealed record FactSpec(
        string Id,
        string Title,
        string Description,
        FactCategory Category,
        FactObservability Observability,
        OutcomeClass? OutcomeClass,
        IReadOnlyList<FactArg> Args,
        string ExtractionHint);

    internal static readonly IReadOnlyList<FactSpec> Facts =
    [
        new(AlibiFactType,
            "The cover story",
            "What she tells her husband when he asks where she was: the story the affair runs on. `a` is the wife (the "
            + "one whose account it is), `b` the husband (the one who is told), `what` the story itself. It is the fact "
            + "the suspicion loop reads: evidence that contradicts this story (`evidence-found`, `asked`, a second, "
            + "different cover story) writes a `suspected`, and the third contradiction turns the pattern into record. "
            + "Not a mention of where she was, and not a lie about something that does not matter.",
            FactCategory.LoadBearing, FactObservability.Observable, OutcomeClass.Disclosure,
            [
                new FactArg("a", FactArgType.Agent, true),
                new FactArg("b", FactArgType.Agent, true),
                new FactArg("what", FactArgType.Text, true),
            ],
            "She gives her husband a false account of where she was or who she was with, in answer to his question: a "
            + "story the affair needs him to believe. Not a mention of her evening, and not a lie about something that "
            + "does not matter."),

        new(LoversBeforeFactType,
            "They were lovers before tonight",
            "The dyad's history: these two have been with each other before the night the story is telling. `a` is the "
            + "wife, `b` the other man. It is the fact that separates the Fling from the Affair — the Fling's acts "
            + "refuse it, the Affair's acts require it — and it is never perceived in prose: it is written at genesis by "
            + "the other-man profile (an old flame; the wife's ex) and at commit once a dyad's intimacy belongs to an "
            + "earlier day. Not an intimacy in this session, which is `intimacy-step`.",
            FactCategory.Texture, FactObservability.Observable, null,
            [
                new FactArg("a", FactArgType.Agent, true),
                new FactArg("b", FactArgType.Agent, true),
            ],
            "Never extracted. The engine writes one lovers-before per dyad, at genesis or when a dyad's intimacy belongs "
            + "to an earlier day."),
    ];

    // ── sparks ──────────────────────────────────────────────────────────────────────────────────────────────────────

    internal sealed record SparkSpec(
        string Family,
        string Title,
        string Description,
        IReadOnlyList<string> Roles,
        string Preconditions,
        string Condition,
        string AgendaTag,
        string IntentionPath,
        IReadOnlyList<string> MustInclude);

    internal static readonly IReadOnlyList<SparkSpec> Sparks =
    [
        new(AffairFamily,
            "The Affair: they have done this before",
            "The routine: these two have been with each other before, and the night is another meeting rather than a "
            + "first. The theme's husband component is his absence or his inattention, and his suspicion if it grows.",
            [Wife, Other, Husband],
            // SPARK PRESENCE FIX (2026-11-24): the spark tests the DYAD'S HISTORY only. The acts keep the pair's
            // presence/together requirements, and the capability gate refuses a family with no playable or expected act;
            // the spark no longer double-gates the same company, so the theme rolls on every beat the history admits.
            History,
            "She has been with him before, and her husband is somewhere in this house not looking.",
            "agenda:conceal",
            "agent(wife).need.sexual",
            [
                "they have done this before: there is no first time to negotiate",
                "the routine of it — a meeting that has its own way of happening",
                "someone in this house is not being told",
            ]),

        new(FlingFamily,
            "The Fling: the first time with this man",
            "The first time: nothing has happened between these two before tonight, so nothing here is practised. The "
            + "theme's husband component is that he is present, absent or indifferent — he is not what makes it possible.",
            [Wife, Other, Husband],
            // SPARK PRESENCE FIX (2026-11-24): history only; the fling's acts keep the pair's company requirements and the
            // capability gate is what refuses a fling that cannot act.
            NoHistory,
            "The husband is occupied, looking the other way, or not here yet — and this man is new.",
            "agenda:pursue",
            "agent(wife).need.novelty",
            [
                "a man she has never been with: the first time, not a return",
                "the novelty of him — she does not know what he is like",
            ]),
    ];

    // ── acts ────────────────────────────────────────────────────────────────────────────────────────────────────────

    internal sealed record OutcomeSpec(
        string Id,
        IReadOnlyList<string> Effects,
        IReadOnlyList<string> MustInclude,
        IReadOnlyList<string>? MustNot = null);

    internal sealed record CheckSpec(
        OutcomeClass Class,
        string SubjectRole,
        string Propensity,
        IReadOnlyList<OutcomeSpec> Outcomes);

    internal sealed record ActSpec(
        string Family,
        string Act,
        string Title,
        string Description,
        string Initiator,
        IReadOnlyList<string> Roles,
        string Presence,
        IReadOnlyList<string> Gates,
        string Interest,
        string IntentionPath,
        IReadOnlyList<string> Effects,
        string OwnGuard,
        string MustInclude,
        IReadOnlyList<string> MustNot,
        string StopCondition,
        IntensityBand Band,
        IReadOnlyList<string> ThreadTags,
        CheckSpec? Check = null);

    internal static readonly IReadOnlyList<ActSpec> Acts =
    [
        // ── the Fling: four acts, no history ─────────────────────────────────────────────────────────────────────────
        new(FlingFamily, "approach",
            "She makes the first move",
            "The approach: she goes to a man she has never had and makes the first move. Nothing between them is "
            + "established, so the whole beat is the beginning — the decision, the crossing of the room, the words.",
            Wife, [Wife, Other],
            PairTogether,
            [
                NoHistory,
                ThemeGate(FlingFamily),
                "not exists(fact('desire-spoken', {a: wife, b: other}))",
            ],
            "clamp(6 + 18 * (agent(wife).need.novelty / 100) + 14 * ((100 - agent(wife).disposition.conscience) / 100)"
                + " + 10 * (agent(wife).disposition.riskTolerance / 100), 0, 40)",
            "agent(wife).need.novelty",
            [
                "fact('desire-spoken', {a: wife, b: other}, channel: 'Public')",
                "add(agent(wife).affect.thrill, 2)",
                "add(agent(other).affect.arousal, 2)",
            ],
            "desire-spoken', {a: wife, b: other}",
            "She goes to a man she has never had and makes the first move — the decision first, then the crossing of the "
            + "room, then the words that commit her. Show that this is the beginning: nothing between them has been "
            + "established yet, and she is the one who starts it.",
            ["any established intimacy between them", "the husband noticing", "a first kiss already behind them"],
            "Stop once she has made the move and he has answered it.",
            new IntensityBand(2, 3),
            ["agenda:pursue"]),

        new(FlingFamily, "first-time",
            "The first time with him",
            "The first time: what has been approached becomes what happens, and it is new for both of them. The contract "
            + "enforces the first-time framing — the prose may not read as an established affair, because the theme is "
            + "that nothing is established.",
            Wife, [Wife, Other],
            PairTogether,
            [
                NoHistory,
                ThemeGate(FlingFamily),
                "exists(fact('desire-spoken', {a: wife, b: other}))",
                "not exists(fact('intimacy-step', {a: wife, b: other}))",
            ],
            "clamp(8 + 16 * (agent(wife).disposition.receptivity / 100)"
                + " + 14 * (agent(wife).need.novelty / 100)"
                + " + 10 * (agent(other).affect.arousal / 100), 0, 44)",
            "agent(wife).need.novelty",
            [
                "fact('intimacy-step', {a: wife, b: other, code: '2b', scene: world.scene.number}, channel: 'Private')",
                "add(agent(wife).affect.thrill, 3)",
                "add(agent(wife).affect.arousal, 4)",
                "add(agent(other).affect.arousal, 3)",
            ],
            "intimacy-step', {a: wife, b: other}",
            "The first time with this man: nothing between them has happened before tonight, so every discovery is new — "
            + "she does not know his body and he does not know hers, and the beat must read as a first time and not as a "
            + "return. Show the newness in the body and in what she has to learn.",
            [
                // THE FIRST-TIME FRAMING (level proof (e)): the contract forbids the prose of an established affair.
                "the way they always do it",
                "as they always had",
                "their usual",
                "the familiar rhythm",
                "again, as before",
                "a practised routine",
                "every time they do this",
                "she knows exactly what he likes",
                "the ease of longstanding lovers",
                "they pick up where they left off",
            ],
            "Stop at the first time — do not carry the encounter past what a first time would reach.",
            new IntensityBand(3, 4),
            ["agenda:intimacy"]),

        new(FlingFamily, "aftermath",
            "The morning after that means nothing, or everything",
            "The aftermath: the two of them afterwards, the encounter over. It means nothing — she puts it away and takes "
            + "the guilt out of it — or it means everything, and she is more moved than the night allowed for. The check "
            + "reads her own guilt-proneness; either branch records the arc's morning-after.",
            Wife, [Wife, Other],
            PairTogether,
            [
                NoHistory,
                ThemeGate(FlingFamily),
                "exists(fact('intimacy-step', {a: wife, b: other}))",
                "beats_since(fact('intimacy-step', {a: wife, b: other}), none: 999) >= 1",
                "not exists(fact('emotional-transference', {a: wife, b: other}))",
                "not exists(fact('guilt-suppressed', {a: wife}))",
            ],
            "clamp(8 + 16 * (agent(wife).affect.thrill / 100) + 12 * (agent(wife).need.novelty / 100), 0, 34)",
            "agent(wife).affect.thrill",
            [
                "add(agent(wife).affect.guilt, 1)",
            ],
            "emotional-transference', {a: wife, b: other}",
            "The two of them afterwards, the encounter over: the room, the light, the ordinary world coming back. The "
            + "beat must land on what the night meant — and on the fact that nobody has been told.",
            ["a second encounter in the same beat", "a confession to the husband", "a promise about the future"],
            "Stop once the aftermath has landed on one meaning.",
            new IntensityBand(2, 3),
            ["agenda:conceal"],
            new CheckSpec(
                OutcomeClass.Perception,
                Wife,
                "clamp(agent(wife).disposition.guiltProneness / 100, 0, 1)",
                [
                    new OutcomeSpec(
                        "lands",
                        [
                            "fact('guilt-suppressed', {a: wife}, channel: 'Private')",
                            "milestone('arc.affair', 'morning-after')",
                            "add(agent(wife).affect.guilt, -2)",
                            "add(agent(wife).affect.thrill, 1)",
                        ],
                        [
                            "it means nothing more than what it was: she puts it away, and the putting away is the beat",
                            "the encounter is over and the day goes on",
                        ]),
                    new OutcomeSpec(
                        "falls-flat",
                        [
                            "fact('emotional-transference', {a: wife, b: other}, channel: 'Private')",
                            "milestone('arc.affair', 'morning-after')",
                            "add(agent(wife).affect.tension, 4)",
                        ],
                        [
                            "it means more than she expected, and she cannot put it away",
                            "the encounter is over and she is still in it",
                        ]),
                ])),

        new(FlingFamily, "not-telling",
            "The decision not to tell",
            "The decision not to tell: she is with her husband and the moment to say it passes. This is the fling's "
            + "turn to concealment — not a lie he catches, but the choice not to speak — and it is the act that makes her "
            + "available to the discovery branch.",
            Wife, [Wife, Husband],
            CoupleTogether,
            [
                NoHistoryDuo,
                ThemeGate(FlingFamily),
                "(exists(fact('guilt-suppressed', {a: wife}))"
                + " or exists(fact('emotional-transference', {a: wife})))",
                "not exists(fact('lying-to-husband', {a: wife, b: husband}))",
            ],
            "clamp(8 + 14 * (agent(wife).disposition.manipulativeness / 100)"
                + " + 12 * ((100 - agent(wife).disposition.conscience) / 100)"
                + " + 8 * (agent(wife).affect.guilt / 100), 0, 34)",
            "agent(wife).disposition.manipulativeness",
            [
                "fact('lying-to-husband', {a: wife, b: husband}, channel: 'Private')",
                "add(agent(wife).affect.guilt, 2)",
                "add(agent(wife).affect.tension, 2)",
            ],
            "lying-to-husband', {a: wife, b: husband}",
            "She is with her husband, and the moment to tell him comes and goes: she decides not to. Show the moment — "
            + "the opening, the breath, the thing she could say — and show her not saying it.",
            ["she tells him", "he already suspects", "a confession", "the other man in this scene"],
            "Stop once she has decided, and the decision holds.",
            new IntensityBand(2, 3),
            ["agenda:conceal"]),

        // ── the Affair: five acts, a history ──────────────────────────────────────────────────────────────────────────
        new(AffairFamily, "meets-again",
            "Meeting again",
            "The routine: they meet again, and this is not a beginning. The beat is the ease of people who have done this "
            + "before — where, how, the thing they do every time — and it is the act that makes the dyad's history "
            + "visible in the night's furniture.",
            Wife, [Wife, Other],
            PairTogether,
            [
                History,
                ThemeGate(AffairFamily),
                "not exists(fact('intimacy-step', {a: wife, b: other, scene: world.scene.number}))",
            ],
            "clamp(8 + 16 * (agent(wife).need.sexual / 100)"
                + " + 12 * (agent(wife).disposition.manipulativeness / 100)"
                + " + 10 * (agent(other).need.intimacy / 100), 0, 44)",
            "agent(wife).need.sexual",
            [
                "fact('stepped-out', {a: wife, b: other, how: 'unnoticed'}, channel: 'Public')",
                "fact('intimacy-step', {a: wife, b: other, code: '2b', scene: world.scene.number}, channel: 'Private')",
                "add(agent(wife).affect.arousal, 3)",
                "add(agent(other).affect.arousal, 2)",
            ],
            "intimacy-step', {a: wife, b: other, scene: world.scene.number}",
            "They meet again and it is a ROUTINE: no first time, no negotiation, no getting to know each other. Show the "
            + "ease of people who have done this before — the place they go, the way they start, the thing that needs no "
            + "saying.",
            ["a first time", "she is new to him or he to her", "they have to negotiate it", "the husband in this scene"],
            "Stop once the routine has played: the meeting is the beat, not its outcome.",
            new IntensityBand(2, 4),
            ["agenda:intimacy"]),

        new(AffairFamily, "cover-story",
            "The cover story",
            "The alibi: he asks where she was, and she gives him a story. It is the fact the affair spends the night "
            + "testing — the near-miss, a receipt, his question all contradict it or leave it standing.",
            Wife, [Wife, Husband],
            CoupleTogether,
            [
                HistoryDuo,
                ThemeGate(AffairFamily),
                "exists(fact('intimacy-step', {a: wife}))",
                "not exists(fact('alibi', {a: wife, b: husband}))",
            ],
            "clamp(8 + 16 * (agent(wife).disposition.manipulativeness / 100)"
                + " + 12 * (agent(wife).disposition.discretion / 100)"
                + " + 8 * ((100 - agent(wife).disposition.guiltProneness) / 100), 0, 40)",
            "agent(wife).disposition.manipulativeness",
            [
                "fact('alibi', {a: wife, b: husband, what: 'the drive home took longer than she thought'},"
                + " channel: 'Private')",
                "milestone('arc.affair', 'lie')",
                "add(agent(wife).affect.tension, 2)",
                "add(agent(husband).affect.tension, 1)",
            ],
            "alibi', {a: wife, b: husband}",
            "He asks where she was, and she gives him a story. Say the story plainly, to his face, and let him take it or "
            + "let it sit between them — the beat is the alibi, not its collapse.",
            ["the truth", "a confession", "he disbelieves her in this beat", "the other man in this scene"],
            "Stop once the story has been told.",
            new IntensityBand(2, 3),
            ["agenda:conceal"]),

        new(AffairFamily, "near-miss",
            "The excuse is tested",
            "The near-miss where the excuse is tested: something does not fit — he presses her, a friend says the wrong "
            + "thing, the timeline slips — and the cover story either holds or it does not. This is the act the alibi "
            + "exists for.",
            Wife, [Wife, Husband],
            CoupleTogether,
            [
                HistoryDuo,
                ThemeGate(AffairFamily),
                "exists(fact('alibi', {a: wife, b: husband}))",
                "not exists(fact('alibi-believed', {a: husband, b: wife}))",
                "not exists(fact('alibi-doubted', {a: husband, b: wife}))",
            ],
            "clamp(8 + 14 * (agent(wife).affect.tension / 100)"
                + " + 12 * (agent(wife).disposition.discretion / 100)"
                + " + 8 * (agent(husband).disposition.perceptiveness / 100), 0, 34)",
            "agent(wife).disposition.discretion",
            [
                "add(agent(wife).affect.tension, 3)",
            ],
            "alibi-doubted', {a: husband, b: wife}",
            "The story is tested: he presses her on a detail, or someone says something that does not fit, and the beat "
            + "must show the test — the question, the pause, the answer she has to reach for. Do not decide whether he "
            + "believes her; the dice have.",
            ["a new lie invented in this beat", "a confession", "a discovery in this beat"],
            "Stop at the test.",
            new IntensityBand(2, 3),
            ["agenda:conceal"],
            new CheckSpec(
                OutcomeClass.Perception,
                Husband,
                "clamp(0.50 * (agent(husband).disposition.perceptiveness / 100)"
                + " + 0.30 * (agent(husband).affect.jealousy / 100)"
                + " + 0.20 * ((100 - agent(wife).disposition.discretion) / 100), 0, 1)",
                [
                    new OutcomeSpec(
                        "lands",
                        [
                            "fact('alibi-doubted', {a: husband, b: wife}, channel: 'Public')",
                            // D-124 / D-090 (C3, 2026-12-01): the near-miss IS a stance change — the doubt is the moment
                            // he stops being unaware — so the beat that shows it records it. The 2026-11-28 landing put
                            // this fact in the pack only (never the converter), so the 2026-11-30 regeneration dropped
                            // it; it is emitted at the source now and cannot be lost again (D-149).
                            "fact('husband-stance', {a: husband, b: wife, stance: 'suspects', source: 'prose', "
                            + "knownToWife: 'true'}, channel: 'Private')",
                            "add(agent(husband).affect.tension, 3)",
                            "add(agent(husband).affect.jealousy, 3)",
                        ],
                        [
                            "the story does not hold: he hears the gap in it and does not let it go",
                            "he does not accuse her — he doubts her, and the doubt stays",
                        ]),
                    new OutcomeSpec(
                        "falls-flat",
                        [
                            "fact('alibi-believed', {a: husband, b: wife}, channel: 'Public')",
                            "add(agent(wife).affect.thrill, 2)",
                            "add(agent(husband).affect.tension, -1)",
                        ],
                        [
                            "the story holds: he takes it, and the moment passes",
                            "she is believed, and being believed is its own charge",
                        ]),
                ])),

        new(AffairFamily, "familiarity",
            "The familiarity that gives them away",
            "The familiarity: the three of them in one room, and the ease between her and the other man is visible — a "
            + "joke that lands too well, a hand that does not need asking, a look with history in it. This is where the "
            + "history starts to show, and it is what the discovery branch reads.",
            Other, [Wife, Other, Husband],
            RoomOfThree,
            [
                History,
                ThemeGate(AffairFamily),
                "exists(fact('intimacy-step', {a: wife, b: other}))",
                "not exists(fact('noticed', {a: husband, b: wife}))",
            ],
            "clamp(8 + 14 * (agent(other).need.intimacy / 100)"
                + " + 10 * ((100 - agent(wife).disposition.discretion) / 100)"
                + " + 8 * (agent(husband).disposition.perceptiveness / 100), 0, 32)",
            "agent(other).need.intimacy",
            [
                "fact('noticed', {a: husband, b: wife}, channel: 'Public')",
                "add(agent(husband).affect.tension, 2)",
                "add(agent(wife).affect.tension, 2)",
            ],
            "noticed', {a: husband, b: wife}",
            "The three of them in one room, and the ease between her and the other man is visible: something in how they "
            + "talk, or a thing one of them hands the other without asking. The husband sees it — show him seeing it and "
            + "saying nothing.",
            ["a discovery", "he confronts her", "a confession", "the other man leaving the room"],
            "Stop at the moment it shows.",
            new IntensityBand(2, 3),
            ["agenda:watchful"]),

        new(AffairFamily, "double-life",
            "The double life at home",
            "The double life: the ordinary evening at home that is now a performance. Nothing happens in this beat except "
            + "the life she is living next to him — and the small cover it takes to keep living it.",
            Wife, [Wife, Husband],
            CoupleTogether,
            [
                HistoryDuo,
                ThemeGate(AffairFamily),
                "exists(fact('alibi', {a: wife, b: husband}))",
                "not exists(fact('excuse-cover', {a: wife, b: husband}))",
            ],
            "clamp(6 + 14 * (agent(wife).disposition.manipulativeness / 100)"
                + " + 10 * (agent(wife).affect.guilt / 100)"
                + " + 8 * (agent(wife).disposition.discretion / 100), 0, 34)",
            "agent(wife).disposition.manipulativeness",
            [
                "fact('excuse-cover', {a: wife, b: husband}, channel: 'Private')",
                "add(agent(wife).affect.guilt, 2)",
                "add(agent(husband).affect.tension, 1)",
            ],
            "excuse-cover', {a: wife, b: husband}",
            "The ordinary evening at home, and everything about it is now managed: the phone face-down, the answer that "
            + "is a little too ready, the part of her evening she does not describe. Show the double life as a "
            + "performance, not as a scene on the phone.",
            ["a confession", "he finds out", "the other man in this scene", "a second encounter"],
            "Stop once the ordinary evening has been shown for what it now is.",
            new IntensityBand(1, 2),
            ["agenda:conceal"]),

        // ── EROTIC-ARC PHASE 3 (2026-12-02, EROTIC-ARC-PLAN §8 D2): the opposed registers ────────────────────────────
        // `affair.cover-story` and `affair.double-life` were each priced on her manipulativeness (with discretion, and
        // guilt-proneness for the alibi), so her character decided how likely the lie was and nothing decided HOW she
        // told it: `practised` (the story comes out easy because she is sure of herself) versus `guilty` (the story
        // costs her and she almost cannot finish it); `cold` (the double life run as competence) versus `tender` (the
        // ordinary evening performed out of love, and that is what hurts). Same act, same gate and the SAME committed
        // fact/guard — the alibi or the excuse-cover closes whichever of the pivot fired, so a night plays one of the
        // three.
        new(AffairFamily, "cover-story.practised",
            "The cover story, told easily",
            "The alibi, in the practised register: he asks where she was and the story comes out whole and unhurried, "
            + "because she is sure of herself and she has decided to tell it. Her confidence and her self-regard are the "
            + "reason there is no stumble in it.",
            Wife, [Wife, Husband],
            CoupleTogether,
            [
                HistoryDuo,
                ThemeGate(AffairFamily),
                "exists(fact('intimacy-step', {a: wife}))",
                "not exists(fact('alibi', {a: wife, b: husband}))",
            ],
            "clamp(6 + 22 * (agent(wife).affect.confidence / 100)"
                + " + 14 * (agent(wife).disposition.selfRegard / 100), 0, 40)",
            "agent(wife).affect.confidence",
            [
                "fact('alibi', {a: wife, b: husband, what: 'the drive home took longer than she thought'},"
                + " channel: 'Private')",
                "milestone('arc.affair', 'lie')",
                "add(agent(wife).affect.tension, 2)",
                "add(agent(husband).affect.tension, 1)",
                // The register is a state, not a label: a lie that lands cleanly leaves her more sure of herself.
                "add(agent(wife).affect.confidence, 1)",
            ],
            "alibi', {a: wife, b: husband}",
            "He asks where she was, and she gives him a story — and the register is practised: it comes out whole, "
            + "unhurried, with the details in the right places, because she is a woman who has decided and is sure of "
            + "herself. Say the story plainly, to his face; there is no stumble in it and no over-explaining. The beat "
            + "is the alibi, not its collapse.",
            ["the truth", "a confession", "he disbelieves her in this beat", "the other man in this scene"],
            "Stop once the story has been told.",
            new IntensityBand(2, 3),
            ["agenda:conceal"]),

        new(AffairFamily, "cover-story.guilty",
            "The cover story, and it costs her",
            "The alibi, in the guilty register: he asks where she was and she gives him a story, and she hears herself "
            + "doing it. Her guilt and her conscience are the reason the lie is nearly not told at all.",
            Wife, [Wife, Husband],
            CoupleTogether,
            [
                HistoryDuo,
                ThemeGate(AffairFamily),
                "exists(fact('intimacy-step', {a: wife}))",
                "not exists(fact('alibi', {a: wife, b: husband}))",
            ],
            "clamp(6 + 22 * (agent(wife).affect.guilt / 100)"
                + " + 14 * (agent(wife).disposition.conscience / 100), 0, 40)",
            "agent(wife).affect.guilt",
            [
                "fact('alibi', {a: wife, b: husband, what: 'the drive home took longer than she thought'},"
                + " channel: 'Private')",
                "milestone('arc.affair', 'lie')",
                "add(agent(wife).affect.tension, 2)",
                "add(agent(husband).affect.tension, 1)",
                // The register is a state, not a label: a lie told against the grain leaves the guilt behind.
                "add(agent(wife).affect.guilt, 1)",
            ],
            "alibi', {a: wife, b: husband}",
            "He asks where she was, and she gives him a story — and the register is guilty: she hears herself doing it "
            + "and the words cost her, and there is a half-beat where she nearly says the true thing instead. Say the "
            + "story to his face, with the pause in it and the place where she does not meet his eyes. The beat is the "
            + "alibi, not its collapse.",
            ["the truth", "a confession", "he disbelieves her in this beat", "the other man in this scene"],
            "Stop once the story has been told.",
            new IntensityBand(2, 3),
            ["agenda:conceal"]),

        new(AffairFamily, "double-life.cold",
            "The double life at home, run like a job",
            "The ordinary evening at home that is now a performance, in the cold register: she manages it. Her "
            + "confidence and her self-regard are the reason the phone, the answers and the parts of her evening she "
            + "does not describe are all in order.",
            Wife, [Wife, Husband],
            CoupleTogether,
            [
                HistoryDuo,
                ThemeGate(AffairFamily),
                "exists(fact('alibi', {a: wife, b: husband}))",
                "not exists(fact('excuse-cover', {a: wife, b: husband}))",
            ],
            "clamp(6 + 22 * (agent(wife).affect.confidence / 100)"
                + " + 14 * (agent(wife).disposition.selfRegard / 100), 0, 38)",
            "agent(wife).affect.confidence",
            [
                "fact('excuse-cover', {a: wife, b: husband}, channel: 'Private')",
                "add(agent(wife).affect.guilt, 2)",
                "add(agent(husband).affect.tension, 1)",
                // The register is a state, not a label: running the evening cleanly is its own competence.
                "add(agent(wife).affect.confidence, 1)",
            ],
            "excuse-cover', {a: wife, b: husband}",
            "The ordinary evening at home, and everything about it is managed: the phone face-down, the answer that is "
            + "a little too ready, the part of her evening she does not describe. The register is cold: she runs it like "
            + "a job and runs it well, and there is nothing in her manner that asks him to look closer. Show the "
            + "performance as competence, not as guilt.",
            ["a confession", "he finds out", "the other man in this scene", "a second encounter"],
            "Stop once the ordinary evening has been shown for what it now is.",
            new IntensityBand(1, 2),
            ["agenda:conceal"]),

        new(AffairFamily, "double-life.tender",
            "The double life at home, and she loves him",
            "The ordinary evening at home that is now a performance, in the tender register: she does it out of love, "
            + "and that is what makes it unbearable. Her warmth and her attachment are the reason the evening is real "
            + "and the cover is a kindness she is doing him.",
            Wife, [Wife, Husband],
            CoupleTogether,
            [
                HistoryDuo,
                ThemeGate(AffairFamily),
                "exists(fact('alibi', {a: wife, b: husband}))",
                "not exists(fact('excuse-cover', {a: wife, b: husband}))",
            ],
            "clamp(6 + 22 * (agent(wife).disposition.warmth / 100)"
                + " + 14 * (agent(wife).disposition.attachment / 100), 0, 38)",
            "agent(wife).disposition.warmth",
            [
                "fact('excuse-cover', {a: wife, b: husband}, channel: 'Private')",
                "add(agent(wife).affect.guilt, 2)",
                "add(agent(husband).affect.tension, 1)",
                // The register is a state, not a label: doing it out of love is a thing she carries.
                "add(agent(wife).affect.guilt, 1)",
            ],
            "excuse-cover', {a: wife, b: husband}",
            "The ordinary evening at home, and everything about it is managed: the phone face-down, the answer that is "
            + "a little too ready, the part of her evening she does not describe. The register is tender: she manages it "
            + "because she loves him and does not want to hurt him, and the kindness is the worst of it — show the real "
            + "evening underneath the performance, and the effort of keeping him from it.",
            ["a confession", "he finds out", "the other man in this scene", "a second encounter"],
            "Stop once the ordinary evening has been shown for what it now is.",
            new IntensityBand(1, 2),
            ["agenda:conceal"]),
    ];

    /// <summary>Every entry this converter contributes: the two facts, the two sparks, then the thirteen acts.</summary>
    public static IReadOnlyList<ContentPackEntry> Convert()
    {
        var entries = new List<ContentPackEntry>(Facts.Count + Sparks.Count + Acts.Count);
        foreach (var fact in Facts)
        {
            entries.Add(FactType(fact));
        }

        foreach (var spark in Sparks)
        {
            entries.Add(Spark(spark));
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var spec in Acts)
        {
            var entryId = EntryIdOf(spec);
            if (!seen.Add(entryId))
            {
                throw new DramaConfigurationException(
                    "DRAMA-SEED-001",
                    $"AffairFlingActConverter: two acts share the id '{entryId}'.");
            }

            entries.Add(Act(spec));
        }

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    /// <summary>The pack entry id of an act: <c>&lt;family&gt;.&lt;act&gt;</c>.</summary>
    internal static string EntryIdOf(ActSpec spec) => spec.Family + "." + spec.Act;

    /// <summary>
    /// The whole precondition of an act: the physical shape, the live family and the history reading, every other gate in
    /// the declared order, and the act's own-fact guard.
    /// </summary>
    internal static string Preconditions(ActSpec spec)
    {
        var guard = "not exists(fact('" + spec.OwnGuard + "))";
        var parts = new List<string> { spec.Presence };
        parts.AddRange(spec.Gates);
        // The own-fact guard is appended once, and only when no gate already states it: several acts' own guard IS one
        // of their state gates (the first time refuses a prior intimacy; the decision not to tell refuses its own
        // record), and a duplicated clause in a generated precondition reads like a mistake.
        if (!parts.Contains(guard, StringComparer.Ordinal))
        {
            parts.Add(guard);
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
                "THE AFFAIR AND THE FLING (2026-11-23)",
                "the fact the theme family writes and the other side reads")),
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

    private static ContentPackEntry Spark(SparkSpec spec)
    {
        var tags = new List<string> { ThemeArc.FamilyTagPrefix + spec.Family, ThemeArc.StageTag, spec.AgendaTag };
        tags.Sort(StringComparer.Ordinal);

        var roles = new List<StoryletRole>(spec.Roles.Count);
        for (var order = 0; order < spec.Roles.Count; order++)
        {
            roles.Add(new StoryletRole(spec.Roles[order], "true", true, order));
        }

        var payload = new Storylet(
            Initiator: new StoryletInitiator(Wife, null),
            Intention: new StoryletIntention(spec.IntentionPath + " >= 0", spec.IntentionPath),
            Roles: roles,
            Preconditions: spec.Preconditions,
            Interest: "7",
            Tags: tags,
            Checks: [],
            Effects: [],
            Contract: new StoryletContract(spec.MustInclude, [], "Stop when the moment has passed.", []),
            Tempo: "tempo.steady",
            Duration: new MinuteRange(15, 30),
            Gap: new MinuteRange(0, 0),
            IntensityBand: new IntensityBand(1, 3),
            Cooldown: new StoryletCooldown(null, 3, new StoryletScope()),
            Milestones: [],
            ClosesBasins: null,
            // Both are scene-transforming: the theme may take a slot mid-scene and add its condition rather than
            // replacing the scene's own contract. (A Fling is not a scene-opening theme — the first move can happen in a
            // room that is already busy, with the husband in it.)
            ThemeClass: "scene-transforming",
            ThemeStage: "spark",
            ThemeCondition: spec.Condition);

        return new ContentPackEntry(
            CatalogKinds.Storylet,
            "theme." + spec.Family + ".spark",
            "Global",
            spec.Title,
            spec.Description,
            MigrationCommon.Source(new SourceItem(
                "generated",
                "THE AFFAIR AND THE FLING (2026-11-23)",
                "the family's spark; its two halves are the finalised formula in SparkFormulas")),
            MigrationCommon.Serialize(payload));
    }

    private static ContentPackEntry Act(ActSpec spec)
    {
        var tags = new List<string>(spec.ThreadTags) { ThemeArc.FamilyTagPrefix + spec.Family };
        tags.Sort(StringComparer.Ordinal);

        var roles = new List<StoryletRole>(spec.Roles.Count);
        for (var order = 0; order < spec.Roles.Count; order++)
        {
            roles.Add(new StoryletRole(spec.Roles[order], "true", true, order));
        }

        var outcomeContract = new StoryletContract([spec.MustInclude], spec.MustNot, spec.StopCondition, []);

        var checks = new List<StoryletCheck>(1);
        if (spec.Check is { } check)
        {
            var outcomes = new List<StoryletOutcome>(check.Outcomes.Count);
            foreach (var outcome in check.Outcomes)
            {
                outcomes.Add(new StoryletOutcome(
                    outcome.Id,
                    outcome.Effects,
                    new OutcomeContract(
                        outcome.MustInclude,
                        outcome.MustNot is { Count: > 0 } not ? not : spec.MustNot),
                    false));
            }

            checks.Add(new StoryletCheck("beat", check.Class, check.SubjectRole, check.Propensity, outcomes));
        }

        var payload = new Storylet(
            Initiator: new StoryletInitiator(spec.Initiator, null),
            // The intention reads only the INITIATOR's own state (IntentionCalculator binds one role), so the beat's pull
            // is exactly how much the one who acts wants it; the other side is a precondition.
            Intention: new StoryletIntention(spec.IntentionPath + " >= 0", "1 + " + spec.IntentionPath),
            Roles: roles,
            Preconditions: Preconditions(spec),
            Interest: spec.Interest,
            Tags: tags,
            Checks: checks,
            Effects: spec.Effects,
            Contract: outcomeContract,
            Tempo: "tempo.linger",
            Duration: new MinuteRange(5, 15),
            Gap: new MinuteRange(0, 0),
            IntensityBand: spec.Band,
            Cooldown: new StoryletCooldown(null, 3, new StoryletScope()),
            Milestones: [],
            ClosesBasins: null);

        return new ContentPackEntry(
            CatalogKinds.Storylet,
            EntryIdOf(spec),
            "Global",
            "The Affair: " + spec.Title,
            spec.Description,
            MigrationCommon.Source(new SourceItem(
                "generated",
                "THE AFFAIR AND THE FLING (2026-11-23)",
                (spec.Family == FlingFamily ? "fling" : "affair") + " focus act " + spec.Act)),
            MigrationCommon.Serialize(payload));
    }
}
