using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// MULTIPLE OTHER MEN (2026-11-23, THEME-MODEL §4 and §2 theme 8): the structural change and Competition, complete.
/// <para>
/// <b>The operator's point.</b> More than one other man does <b>not</b> mean a threesome or multiple lovers. It means
/// more than one man is trying to seduce her: two suitors courting her at once, neither chosen. Group scenes are a
/// separate shape and are NOT in this slice — no act here requires a group act, produces one, or implies she is with both
/// men. Everything below is a pair of one-on-one situations plus beats where one man acts <i>because</i> the other did.
/// </para>
/// <para>
/// <b>Facts.</b> Two layers, each with a consumer outside its writer:
/// <list type="bullet">
/// <item>the COMPETITION record — <c>courted{a: other, b: wife, what}</c> (he made his play), <c>compared{a: wife, b:
/// other, c: other2, what}</c> (she weighed them), <c>kept-guessing{a: wife, b: other, c: other2, what}</c> (she promised
/// neither) and <c>chose{a: wife, b: other, unchosen: other2, what}</c> (she picked one);</item>
/// <item>the RIVALRY record — <c>rival-interrupt</c>, <c>rival-opportunity</c>, <c>rival-one-up</c>, <c>rival-withdraw</c>
/// (each <c>a</c> = the man who acted, <c>b</c> = the other man). Every one is READ by the other man's selection: the
/// courted record gates the second suitor's turn and the comparison; the comparison gates keeping them guessing; keeping
/// them guessing gates the choice; the choice gates the loser's reaction. On the rivalry side, an interruption gates a
/// one-up, an away-move gates a one-up, a one-up gates a withdrawal, a withdrawal closes the withdrawn man's courting.</item>
/// </list>
/// </para>
/// <para>
/// <b>Role binding.</b> Every act declares pool slots (<c>other</c>, <c>other2</c>) and never an agent id. The engine's
/// binder chooses the man, and a beat that binds one man cannot silently act on the other: the plan's bindings, the
/// contract's display-name clause and every committed fact name the bound id. The four rivalry acts and the comparison
/// beats need BOTH suitors on stage; the courting beats need the second man present but elsewhere. Co-presence beats
/// exist (the interruption; the comparison) and no beat needs both men in the same physical act.
/// </para>
/// <para>
/// <b>No group contact.</b> Every act carries the group prohibitions on its must-not channel: both men in an intimate act
/// with her, a threesome or group act, contact between the two men, the beat staged as her being with both men. A beat
/// may have two men in the room; it may not make them one lover.
/// </para>
/// </summary>
public static class CompetitionActConverter
{
    private const string Wife = "wife";
    private const string Other = "other";
    private const string Other2 = "other2";
    private const string Husband = "husband";

    internal const string Family = "competition";
    internal const string FamilyTag = "theme:competition";

    // ── the family's own state readings (one place, so every act and the spark agree) ───────────────────────────────

    /// <summary>The theme is live: every act is one of the family's beats.</summary>
    internal const string ThemeLive = "exists(fact('theme-ignited', {theme: 'competition'}))";

    /// <summary>Both suitors are on stage. Present is not co-located: the courting beats happen with the other man elsewhere.</summary>
    internal const string BothSuitors = "present(other) and present(other2)";

    /// <summary>She is in the room with the man bound as `other`. The second man must be on stage, not in the room.</summary>
    internal const string WifeWithOther = "present(wife) and present(other) and together(wife, other)";

    internal const string WifeWithSecond = "present(wife) and present(other2) and together(wife, other2)";

    internal const string CourtedByOther = "exists(fact('courted', {a: other, b: wife}))";

    internal const string CourtedBySecond = "exists(fact('courted', {a: other2, b: wife}))";

    /// <summary>She has not chosen yet: the whole theme ends when she does (the reaction is its last beat).</summary>
    internal const string NoChoice = "not exists(fact('chose', {a: wife}))";

    /// <summary>This suitor has not withdrawn from the contest: the fact the withdrawal writes, read by his courting.</summary>
    internal const string NotWithdrawn = "not exists(fact('rival-withdraw', {a: other}))";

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

    internal static readonly IReadOnlyList<FactSpec> Facts =
    [
        new("courted",
            "He courted her",
            "One suitor made a deliberate play for her: a line, a touch that asks, a private word, an offer. `a` is the "
            + "other man, `b` the wife, `what` the form. One record per suitor, and the second suitor's turn, her "
            + "comparison and both rivalry families read it.",
            FactCategory.LoadBearing, FactObservability.Observable, OutcomeClass.Perception,
            [
                new FactArg("a", FactArgType.Agent, true),
                new FactArg("b", FactArgType.Agent, true),
                new FactArg("what", FactArgType.Text, true),
            ],
            "Extracted when one of the other men clearly courts the wife. Never extracted for both men in one beat: the "
            + "record is one suitor's play."),
        new("compared",
            "She compared them",
            "She weighed the two suitors against each other — to herself, or to one of them: what one has that the other "
            + "does not. `a` is the wife, `b` the suitor she is with, `c` the other suitor, `what` the comparison. The "
            + "record the keeping-them-guessing beat is built on.",
            FactCategory.LoadBearing, FactObservability.Interpretive, OutcomeClass.Perception,
            [
                new FactArg("a", FactArgType.Agent, true),
                new FactArg("b", FactArgType.Agent, true),
                new FactArg("c", FactArgType.Agent, true),
                new FactArg("what", FactArgType.Text, true),
            ],
            "Never extracted. The competition family's comparison act writes it on the Private channel."),
        new("kept-guessing",
            "She kept them both guessing",
            "She gave neither suitor an answer: a promise that is not one, a look that could mean either, a maybe that "
            + "keeps both of them in the running. `a` is the wife, `b` the suitor she is with, `c` the other suitor, "
            + "`what` the form.",
            FactCategory.LoadBearing, FactObservability.Interpretive, OutcomeClass.Perception,
            [
                new FactArg("a", FactArgType.Agent, true),
                new FactArg("b", FactArgType.Agent, true),
                new FactArg("c", FactArgType.Agent, true),
                new FactArg("what", FactArgType.Text, true),
            ],
            "Never extracted. The competition family's keeping-guessing act writes it."),
        new("chose",
            "She chose one of them",
            "She made the choice: one suitor is chosen and the other is not. `a` is the wife, `b` the chosen other man, "
            + "`unchosen` the man she did not choose, `what` what she chose him for. It ENDS the competition — the unchosen "
            + "man's reaction is the family's last beat — and it is not a group arrangement: she chose ONE man.",
            FactCategory.LoadBearing, FactObservability.Observable, OutcomeClass.Commitment,
            [
                new FactArg("a", FactArgType.Agent, true),
                new FactArg("b", FactArgType.Agent, true),
                new FactArg("unchosen", FactArgType.Agent, true),
                new FactArg("what", FactArgType.Text, true),
            ],
            "Extracted when she clearly chooses one of the two suitors and not the other. Never a threesome: the chosen "
            + "one, and the other left out."),
        new("rival-interrupt",
            "One suitor interrupted the other",
            "One man broke in on the other man's moment with her: walked in, spoke over him, took her attention. `a` is "
            + "the man who interrupted, `b` the man whose moment it was. The record the one-upmanship beat reads.",
            FactCategory.LoadBearing, FactObservability.Observable, OutcomeClass.Perception,
            [
                new FactArg("a", FactArgType.Agent, true),
                new FactArg("b", FactArgType.Agent, true),
                new FactArg("what", FactArgType.Text, true),
            ],
            "Extracted when one suitor deliberately breaks up the other's moment. Not two men in an act with her."),
        new("rival-opportunity",
            "One suitor moved while the other was away",
            "One man used the other's absence to make his move on her. `a` is the man who moved, `b` the man who was "
            + "away. The record the one-upmanship beat reads.",
            FactCategory.LoadBearing, FactObservability.Observable, OutcomeClass.Perception,
            [
                new FactArg("a", FactArgType.Agent, true),
                new FactArg("b", FactArgType.Agent, true),
                new FactArg("what", FactArgType.Text, true),
            ],
            "Extracted when one suitor makes his move specifically because the other has left the room or the party."),
        new("rival-one-up",
            "One suitor upped the other",
            "One man answered the other's move with a bigger one: a better offer, a bolder move, a thing the other "
            + "cannot match. `a` is the man who raised the stakes, `b` the man he outdid. The record the withdrawal beat "
            + "reads.",
            FactCategory.LoadBearing, FactObservability.Observable, OutcomeClass.Perception,
            [
                new FactArg("a", FactArgType.Agent, true),
                new FactArg("b", FactArgType.Agent, true),
                new FactArg("what", FactArgType.Text, true),
            ],
            "Extracted when one suitor deliberately outbids the other's move."),
        new("rival-status",
            "One suitor measured himself against the other",
            "The two men took each other's measure with no woman in it: who stands where, who has the better story, who "
            + "gives ground. `a` is the man who pushed, `b` the man who held. The record the next move reads. E2 "
            + "(2026-12-01): the men interact INDEPENDENT of her.",
            FactCategory.LoadBearing, FactObservability.Observable, OutcomeClass.Perception,
            [
                new FactArg("a", FactArgType.Agent, true),
                new FactArg("b", FactArgType.Agent, true),
                new FactArg("what", FactArgType.Text, true),
            ],
            "Extracted when the two suitors deal with each other directly - a status game, a measuring, a quiet "
            + "one-upping with no woman in the exchange. Not a group scene with her."),
        new("rival-withdraw",
            "One suitor withdrew",
            "One man took himself out of the contest: stepped back, conceded, left them to it. `a` is the man who "
            + "withdrew, `b` the man he left the field to. His own future courting reads it.",
            FactCategory.LoadBearing, FactObservability.Observable, OutcomeClass.Perception,
            [
                new FactArg("a", FactArgType.Agent, true),
                new FactArg("b", FactArgType.Agent, true),
                new FactArg("what", FactArgType.Text, true),
            ],
            "Extracted when one suitor visibly gives up the contest — or, in the chosen act's aftermath, accepts he "
            + "was not chosen."),
    ];

    // ── the spark ────────────────────────────────────────────────────────────────────────────────────────────────────

    private const string SparkId = "theme.competition.spark";

    // SPARK PRESENCE FIX (2026-11-24): the spark's four presence clauses were removed. The acts keep the co-presence they
    // need and the capability gate refuses a family with no playable or expected act; the spark now rolls on every beat.
    private const string SparkPreconditions = "true";

    private static ContentPackEntry Spark() => Entry(
        SparkId,
        "Competition: two men courting her at once",
        "Two suitors are courting her at once and she has not chosen: one makes his play, the other answers it, and she "
            + "weighs them. The theme's wife half is appetite, attention need and indecision; its husband half is his "
            + "unawareness or amusement while he is present. More than one man is not a threesome: the suitors court her "
            + "one at a time, and no beat puts her with both.",
        new Storylet(
            Initiator: new StoryletInitiator(Wife, null),
            Intention: new StoryletIntention("agent(wife).need.attention >= 0", "agent(wife).need.attention"),
            Roles:
            [
                new StoryletRole(Wife, "true", true, 0),
                new StoryletRole(Other, "true", true, 1),
                new StoryletRole(Other2, "true", true, 2),
                new StoryletRole(Husband, "true", true, 3),
            ],
            Preconditions: SparkPreconditions,
            Interest: "7",
            Tags: ["agenda:attention-seeking", "content:theme", FamilyTag],
            Checks: [],
            Effects: [],
            Contract: new StoryletContract(
                [
                    "Two men are courting her at once, and she has not chosen between them: the night is the chase, "
                        + "not a group scene.",
                    "The two suitors are separate men with separate approaches; neither is the other's stand-in.",
                ],
                NoGroupContact,
                "Stop when the two men's interest in her is on the page and she has not answered either of them.",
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
            ThemeCondition: "Two suitors are courting her at once, and she has not chosen between them."));

    // ── the acts ────────────────────────────────────────────────────────────────────────────────────────────────────

    internal sealed record ActSpec(
        string Act,
        string Title,
        string Description,
        string Initiator,
        IReadOnlyList<string> Roles,
        IReadOnlyList<string> NonRendering,
        string StateGate,
        string Interest,
        string IntentionPath,
        IReadOnlyList<string> Effects,
        string MustInclude,
        IReadOnlyList<string> MustNot,
        string StopCondition,
        IReadOnlyList<string> Tags);

    /// <summary>The group-contact prohibitions every act carries: co-presence is allowed, a group act is not.</summary>
    internal static readonly IReadOnlyList<string> NoGroupContact =
    [
        "both other men in an intimate act with her at once",
        "a threesome or any group act",
        "contact between the two other men",
        "the beat staged as her being with both men at the same time",
    ];

    internal static readonly IReadOnlyList<ActSpec> Acts =
    [
        // ── competition: she is courted by two men ──────────────────────────────────────────────────────────────────
        new("compete.courted",
            "One suitor makes his play",
            "The first move: he gets her alone for a minute and says something he means. It is one man courting one "
            + "woman — the other suitor may be elsewhere in the house, and that is the point. The entry is a one-on-one "
            + "courtship, so it does not require the second man in the room.",
            Other, [Other, Wife], [],
            // COMPETITION START FIX (2026-11-24): the entry no longer requires `present(other2)` / `not together(other2, wife)`.
            // A one-on-one courtship is the start; the second suitor may be off stage (the rivalry beats already require his
            // facts). The two guards that matter stay: the acting suitor has not withdrawn, the RIVAL has not withdrawn from
            // him, and she has not chosen.
            ThemeLive + " and " + WifeWithOther
                + " and " + NoChoice + " and " + NotWithdrawn
                + " and not exists(fact('rival-withdraw', {b: other}))"
                + " and not " + CourtedByOther,
            "clamp(14 + 22 * (agent(other).drive.pursuit / 100)"
                + " + 12 * (dyad(wife, other).attraction / 100), 0, 46)",
            "agent(other).drive.pursuit",
            [
                "fact('courted', {a: other, b: wife, what: 'courted'}, channel: 'Public')",
                "add(agent(other).affect.arousal, 3)",
                "add(agent(wife).need.attention, 2)",
                "add(dyad(wife, other).attraction, 2)",
            ],
            "He makes his play to her and only to her: a line with intent in it, a touch that asks, a promise or an "
            + "offer. Show why she might say yes, and show that she does not answer him yet. This is one man courting "
            + "her — do not bring the second man into the scene.",
            [.. NoGroupContact, "her accepting him outright (this is the play, not the choice)", "a group scene"],
            "Stop with his move made and her answer withheld.",
            ["theme:competition", "content:competition", "agenda:pursue"]),

        new("compete.courted-again",
            "The other suitor takes his turn",
            "The second man's move. He knows the first has made his, and his play is an answer to it: different in kind, "
            + "not a copy. One man courts her; the other is elsewhere.",
            Other, [Other, Wife, Other2], [Other2],
            ThemeLive + " and " + WifeWithOther + " and present(other2) and not together(other2, wife)"
                + " and " + NoChoice + " and " + NotWithdrawn
                + " and " + CourtedBySecond + " and not " + CourtedByOther,
            "clamp(14 + 22 * (agent(other).drive.pursuit / 100)"
                + " + 12 * (dyad(wife, other).attraction / 100), 0, 46)",
            "agent(other).drive.pursuit",
            [
                "fact('courted', {a: other, b: wife, what: 'took-his-turn'}, channel: 'Public')",
                "add(agent(other).affect.arousal, 3)",
                "add(agent(wife).need.attention, 2)",
                "add(dyad(wife, other).attraction, 2)",
            ],
            "The second suitor makes his own play, and it is visibly a different kind of move from the first man's. Show "
            + "that he knows he is second and is answering the first man anyway. One man, one woman, no second man in "
            + "the room.",
            [.. NoGroupContact, "him copying the first suitor's move", "her accepting him outright", "a group scene"],
            "Stop with his move made and her answer still withheld.",
            ["theme:competition", "content:competition", "agenda:pursue"]),

        new("compete.compare",
            "She compares them",
            "She weighs them: what one has that the other does not, said to one of them or kept to herself. The two men "
            + "are separate in her mind, and the comparison is the thing she cannot settle.",
            Wife, [Wife, Other, Other2], [Other2],
            ThemeLive + " and " + WifeWithOther + " and present(other2) and not together(other2, wife)"
                + " and " + CourtedByOther + " and " + CourtedBySecond + " and " + NoChoice
                + " and not exists(fact('compared', {a: wife}))",
            "clamp(10 + 20 * (agent(wife).need.attention / 100)"
                + " + 14 * (agent(wife).need.sexual / 100)"
                + " + 8 * (1 - min(abs(dyad(wife, other).attraction - dyad(wife, other2).attraction) / 50, 1)), 0, 44)",
            "agent(wife).need.attention",
            [
                "fact('compared', {a: wife, b: other, c: other2, what: 'weighed-them'}, channel: 'Private')",
                "add(agent(wife).affect.tension, 2)",
                "add(agent(other).affect.arousal, 2)",
                "add(agent(wife).need.attention, 1)",
            ],
            "She is with ONE of them and thinking about both: she compares what this man is like with what the other is "
            + "like, out loud or in her own head. The comparison is a judgment, not a sex act — do not put the two men "
            + "in an act with her.",
            [.. NoGroupContact, "her choosing in this beat", "both men present in the same act with her"],
            "Stop once the comparison has landed and she still has not chosen.",
            ["theme:competition", "content:competition", "agenda:attention-seeking"]),

        new("compete.keep-guessing",
            "She keeps them both guessing",
            "She gives neither man an answer: a maybe to one, a look to the other, a promise that is not one. Neither "
            + "suitor is chosen and both believe they might be.",
            Wife, [Wife, Other, Other2], [Other2],
            ThemeLive + " and " + WifeWithOther + " and present(other2) and not together(other2, wife)"
                + " and exists(fact('compared', {a: wife}))" + " and " + NoChoice
                + " and not exists(fact('kept-guessing', {a: wife}))",
            "clamp(12 + 24 * (agent(wife).need.attention / 100)"
                + " + 12 * (agent(wife).disposition.manipulativeness / 100), 0, 46)",
            "agent(wife).need.attention",
            [
                "fact('kept-guessing', {a: wife, b: other, c: other2, what: 'promised-nothing'}, channel: 'Private')",
                "add(agent(wife).need.attention, 3)",
                "add(agent(other).affect.arousal, 2)",
                "add(agent(wife).affect.tension, 1)",
            ],
            "She gives the man she is with just enough that he still hopes, and no answer: a maybe, a not-yet, a look "
            + "that promises nothing. Show her keeping the OTHER man in play too — a message, a glance, a thing said "
            + "about him — without either of them in the room at once.",
            [.. NoGroupContact, "her choosing in this beat", "a clear refusal that ends the contest"],
            "Stop once both men still believe they have a chance and she has chosen neither.",
            ["theme:competition", "content:competition", "agenda:attention-seeking"]),

        new("compete.chooses",
            "She chooses one",
            "She makes the choice: one of them, and not the other. It is a choice, not an arrangement — she is with the "
            + "man she chose, and the other man is not in this beat.",
            Wife, [Wife, Other, Other2], [Other2],
            ThemeLive + " and " + WifeWithOther + " and present(other2) and not together(other2, wife)"
                + " and exists(fact('kept-guessing', {a: wife}))" + " and " + NoChoice,
            "clamp(12 + 22 * (dyad(wife, other).attraction / 100)"
                + " + 12 * (agent(wife).need.sexual / 100), 0, 46)",
            "agent(wife).need.sexual",
            [
                "fact('chose', {a: wife, b: other, unchosen: other2, what: 'chose-him'}, channel: 'Private')",
                "add(dyad(wife, other).attraction, 4)",
                "add(agent(other).affect.arousal, 3)",
                "add(agent(wife).affect.confidence, 1)",
            ],
            "She tells or shows the man she is with that he is the one — plainly, and with the other man's name "
            + "understood between them if it comes up. It is one man chosen and one man not; show the choice as a "
            + "decision, not as an invitation to a group.",
            [.. NoGroupContact, "her keeping both men", "a threesome or an arrangement with both"],
            "Stop at the choice: one man chosen, the other not, and the other not in the room.",
            ["theme:competition", "content:competition", "agenda:attention-seeking"]),

        new("compete.after-choice",
            "The other man's reaction",
            "The man who was not chosen takes it: he withdraws from the contest, or he does not take it well. He is "
            + "alone with the fact of the choice, not with her and the other man.",
            Other2, [Other2, Other, Wife], [Other, Wife],
            ThemeLive + " and present(other2)"
                + " and not together(other, other2) and not together(wife, other2)"
                + " and exists(fact('chose', {a: wife, b: other, unchosen: other2}))"
                + " and not exists(fact('rival-withdraw', {a: other2, b: other}))",
            "clamp(10 + 18 * (agent(other2).affect.jealousy / 100)"
                + " + 12 * (1 - agent(other2).disposition.warmth / 100), 0, 40)",
            "agent(other2).affect.jealousy",
            [
                "fact('rival-withdraw', {a: other2, b: other, what: 'lost-and-left'}, channel: 'Public')",
                "add(agent(other2).affect.tension, 4)",
                "add(agent(other2).affect.jealousy, 4)",
                "add(agent(wife).affect.guilt, 1)",
            ],
            "The unchosen man reacts to losing: he concedes, or he leaves, or he says the gracious thing that is not "
            + "gracious. He is NOT in a scene with her and the other man together; show him with the fact, alone or with "
            + "someone else.",
            [.. NoGroupContact, "him joining her and the chosen man", "a confrontation staged as a group scene",
                "her taking both men"],
            "Stop once the unchosen man has answered the choice in his own way.",
            ["theme:competition", "content:rivalry", "agenda:pursue"]),

        // ── rivalry: one acts BECAUSE the other did ─────────────────────────────────────────────────────────────────
        new("rival.interrupts",
            "One suitor interrupts the other",
            "He walks in on the other man's moment with her and breaks it up: a word, a drink, a question that needs an "
            + "answer. He does it because the other man got there first.",
            Other2, [Other2, Other, Wife], [Other],
            ThemeLive + " and present(wife) and present(other) and present(other2)"
                + " and together(wife, other) and together(wife, other2)"
                + " and " + CourtedByOther + " and " + NoChoice
                + " and not exists(fact('rival-interrupt', {a: other2, b: other}))",
            "clamp(12 + 24 * (agent(other2).affect.jealousy / 100)"
                + " + 14 * (agent(other2).disposition.assertiveness / 100), 0, 48)",
            "agent(other2).affect.jealousy",
            [
                "fact('rival-interrupt', {a: other2, b: other, what: 'walked-in'}, channel: 'Public')",
                "add(agent(other2).affect.arousal, 2)",
                "add(agent(other).affect.tension, 4)",
                "add(agent(wife).affect.tension, 2)",
            ],
            "The second man breaks up the first man's moment with her, and it is deliberate: he comes in, takes the "
            + "conversation, or simply refuses to leave. All three are in the room, but the men do not touch each other "
            + "and neither of them takes the other's part.",
            [.. NoGroupContact, "the two men touching each other", "her mediating a group scene",
                "both men courting her at once in this beat"],
            "Stop once the interruption has landed and the first man's moment is broken.",
            ["theme:competition", "content:rivalry", "agenda:pursue"]),

        new("rival.opportunity",
            "One suitor moves while the other is away",
            "The other man has left the room and he uses it: the move he would not make in front of his rival. He acts "
            + "because the other man is away.",
            Other2, [Other2, Other, Wife], [Other],
            ThemeLive + " and present(wife) and present(other2) and together(wife, other2)"
                + " and present(other) and not together(other, wife) and not together(other, other2)"
                + " and " + CourtedByOther + " and " + NoChoice
                + " and not exists(fact('rival-opportunity', {a: other2, b: other}))",
            "clamp(12 + 22 * (agent(other2).drive.pursuit / 100)"
                + " + 10 * (1 - agent(other2).disposition.conscience / 100), 0, 46)",
            "agent(other2).drive.pursuit",
            [
                "fact('rival-opportunity', {a: other2, b: other, what: 'while-he-was-away'}, channel: 'Private')",
                "add(dyad(wife, other2).attraction, 3)",
                "add(agent(other2).affect.arousal, 2)",
            ],
            "The other man is out of the room and this man moves: a private word, a touch, an offer he would not have "
            + "made in front of him. Show the absence as the reason — he checked, or he waited for it. One man, one "
            + "woman; the other is elsewhere.",
            [.. NoGroupContact, "the other man returning in this beat", "both men present",
                "a group scene"],
            "Stop once the move is made in the other man's absence.",
            ["theme:competition", "content:rivalry", "agenda:pursue"]),

        new("rival.one-ups",
            "One suitor upped the other",
            "The other man interrupted him, or moved while he was away; this is the answer. He raises the stakes: a "
            + "bigger offer, a bolder move, something the other man cannot match.",
            Other2, [Other2, Other, Wife], [Other],
            ThemeLive + " and present(wife) and present(other2) and together(wife, other2) and present(other)"
                + " and " + NoChoice
                + " and (exists(fact('rival-interrupt', {a: other, b: other2}))"
                + " or exists(fact('rival-opportunity', {a: other, b: other2}))"
                // E2 (2026-12-01): the men-only status exchange is also a reason to answer - the man measured reads it.
                + " or exists(fact('rival-status', {a: other, b: other2})))"
                + " and not exists(fact('rival-one-up', {a: other2, b: other}))",
            "clamp(12 + 22 * (agent(other2).drive.pursuit / 100)"
                + " + 12 * (agent(other2).disposition.assertiveness / 100), 0, 48)",
            "agent(other2).disposition.assertiveness",
            [
                "fact('rival-one-up', {a: other2, b: other, what: 'raised-the-offer'}, channel: 'Public')",
                "add(agent(wife).need.attention, 2)",
                "add(agent(other2).affect.confidence, 2)",
                "add(agent(other).affect.tension, 3)",
            ],
            "He answers the other man's move with a bigger one, and the answer is aimed at HER, not at him: a better "
            + "offer, a bolder gesture, something the other man cannot match. Show that he is doing it because of what "
            + "the other just did.",
            [.. NoGroupContact, "the two men touching each other", "a group scene",
                "the other man outbidding him in this beat"],
            "Stop once the raised stakes have landed on her.",
            ["theme:competition", "content:rivalry", "agenda:pursue"]),

        new("rival.withdraws",
            "One suitor withdraws",
            "He was outdone, or he saw the choice going the other way, and he takes himself out of it. Withdrawal is an "
            + "act: he steps back, concedes, and leaves the field.",
            Other2, [Other2, Other, Wife], [Other],
            ThemeLive + " and present(wife) and present(other2) and together(wife, other2) and present(other)"
                + " and (exists(fact('rival-one-up', {a: other, b: other2}))"
                + " or exists(fact('compared', {a: wife, b: other2, c: other})))"
                + " and not exists(fact('rival-withdraw', {a: other2, b: other}))",
            "clamp(8 + 18 * (agent(other2).affect.tension / 100)"
                + " + 12 * (1 - agent(other2).drive.persistence / 100), 0, 38)",
            "agent(other2).affect.tension",
            [
                "fact('rival-withdraw', {a: other2, b: other, what: 'withdrew'}, channel: 'Public')",
                "add(agent(other2).affect.tension, 3)",
                "add(agent(wife).affect.guilt, 1)",
            ],
            "He gives up the contest, and it is a decision the page can see: he concedes to the other man, steps back "
            + "from her, or leaves the room to them. Show what it costs him, and do not let the beat turn it into a "
            + "group scene.",
            [.. NoGroupContact, "him rejoining the contest in this beat", "the two men touching each other",
                "her taking both men"],
            "Stop once he has withdrawn and the other man is left the field.",
            ["theme:competition", "content:rivalry", "agenda:pursue"]),
        new("rival.status",
            "One suitor measures himself against the other",
            "The two of them end up dealing with each other with no woman in it: a story told a little too well, a "
            + "glass refused, a question about the other's work that is not friendly. One pushes, the other holds. "
            + "Neither of them is courting her in this beat.",
            Other2, [Other2, Other], [Other],
            ThemeLive + " and present(other) and present(other2) and together(other, other2)"
                + " and not exists(fact('rival-withdraw', {a: other}))"
                + " and not exists(fact('rival-status', {a: other2, b: other}))",
            "clamp(10 + 20 * (agent(other2).disposition.assertiveness / 100)"
                + " + 12 * (agent(other2).disposition.selfRegard / 100)"
                + " + 8 * (agent(other2).affect.jealousy / 100), 0, 40)",
            "agent(other2).disposition.assertiveness",
            [
                "fact('rival-status', {a: other2, b: other, what: 'measured'}, channel: 'Public')",
                "add(agent(other2).affect.confidence, 2)",
                "add(agent(other).affect.tension, 3)",
            ],
            "The two men deal with each other directly - no woman in the exchange, no contact, no group scene: one "
            + "pushes at the other's standing and the other holds or gives ground. The thing is small and public "
            + "enough that the room notices, and neither of them explains it.",
            [.. NoGroupContact, "her in this exchange", "the two men touching each other", "a group scene",
                "either man courting her in this beat"],
            "Stop once the measure has been taken and one of them has given ground.",
            ["theme:competition", "content:rivalry", "agenda:pursue"]),
    ];

    // ── EROTIC-ARC PHASE 3 (2026-12-02): the opposed registers of the four pivots ──────────────────────────────────

    /// <summary>
    /// The opposed registers of the four competition/rivalry pivots (EROTIC-ARC-PLAN §4 Phase 3, §8 D1/D2, §9.1/§9.2).
    /// <para>
    /// Each pair is a REGISTER of its base act, not a new beat: the row is the base's <see cref="ActSpec"/> with its own id
    /// (<c>compete.compare.confident</c>), its own interest over dims whose TOP weight is disjoint from the base's and its
    /// sibling's, and one state delta. Everything else — the theme gate, the presence gate and the <c>compared</c> /
    /// <c>kept-guessing</c> / <c>rival-one-up</c> / <c>rival-opportunity</c> committed record and one-shot guard, the roles,
    /// the band, the tags and the must-not list — is the base's, so the row is the same beat at the same moment and the
    /// base's existence guard closes whichever of the pivot fired: the rows are ALTERNATIVES, never a ladder. No new fact
    /// type is written (every row writes its base's fact), so no downstream read changes.
    /// </para>
    /// </summary>
    internal static readonly IReadOnlyList<ActSpec> Registers = BuildRegisters();

    private static IReadOnlyList<ActSpec> BuildRegisters()
    {
        var byAct = Acts.ToDictionary(spec => spec.Act, StringComparer.Ordinal);
        return
        [
            // ── compete.compare: the weighing raises her, or lands on her ───────────────────────────────────────────
            Register(byAct["compete.compare"], "confident",
                "Compare them, and like her own position in it",
                "The confident register: the same comparison, the same two suitors one of them in the room, the same "
                    + "committed `compared` record as the base — the weighing is an inventory, not a dilemma.",
                "clamp(6 + 24 * (agent(wife).disposition.selfRegard / 100)"
                    + " + 14 * (agent(wife).affect.arousal / 100), 0, 44)",
                "add(agent(wife).affect.confidence, 2)",
                "The register is confident: she weighs them and likes her own position in the weighing — the comparison "
                    + "is not a dilemma but an inventory, and she is in no hurry to stop."),
            Register(byAct["compete.compare"], "ashamed",
                "Compare them, and hear herself doing it",
                "The ashamed register: the same comparison, the same two suitors one of them in the room, the same "
                    + "committed `compared` record as the base — the comparison costs her and she does it anyway.",
                "clamp(6 + 24 * (agent(wife).affect.guilt / 100)"
                    + " + 14 * (agent(wife).disposition.conscience / 100), 0, 44)",
                "add(agent(wife).affect.guilt, 2)",
                "The register is ashamed: she hears herself weighing two men and it lands on her — the comparison costs "
                    + "her, and she does it anyway."),

            // ── compete.keep-guessing: the game she enjoys, or the choice she cannot make ───────────────────────────
            Register(byAct["compete.keep-guessing"], "enjoying",
                "Keep them guessing, and enjoy it",
                "The enjoying register: the same keeping-guessing, the same two suitors and no answer, the same committed "
                    + "`kept-guessing` record as the base — the maybe is a game she likes playing.",
                "clamp(6 + 24 * (agent(wife).affect.thrill / 100)"
                    + " + 14 * (agent(wife).disposition.manipulativeness / 100), 0, 46)",
                "add(agent(wife).affect.thrill, 2)",
                "The register is enjoying: she keeps them guessing because the keeping is fun — the maybe is a game, and "
                    + "she likes the way both men lean on it."),
            Register(byAct["compete.keep-guessing"], "anxious",
                "Keep them guessing, because choosing is unbearable",
                "The anxious register: the same keeping-guessing, the same two suitors and no answer, the same committed "
                    + "`kept-guessing` record as the base — the maybe is a stall, not a game.",
                "clamp(6 + 24 * (agent(wife).affect.tension / 100)"
                    + " + 14 * (agent(wife).disposition.conscience / 100), 0, 46)",
                "add(agent(wife).affect.tension, 2)",
                "The register is anxious: she keeps them guessing because choosing is unbearable — the maybe is a stall, "
                    + "and the page shows her counting the cost of both answers."),

            // ── rival.one-ups: he answers because the other is beneath him, or because he is losing ──────────────────
            Register(byAct["rival.one-ups"], "scornful",
                "Up the other man, and mean the dismissal",
                "The scornful register: the same raised stakes, the same two suitors and the same committed `rival-one-up` "
                    + "record as the base — he outbids because the other man is beneath him.",
                "clamp(6 + 22 * (agent(other2).disposition.selfRegard / 100)"
                    + " + 14 * (agent(other2).disposition.assertiveness / 100), 0, 48)",
                "add(agent(other2).disposition.selfRegard, 1)",
                "The register is scornful: he answers the other man because the other man is beneath him — the bigger "
                    + "offer is delivered as a dismissal, and he does not need her to prefer him to know it."),
            Register(byAct["rival.one-ups"], "desperate",
                "Up the other man, because there is nothing left",
                "The desperate register: the same raised stakes, the same two suitors and the same committed `rival-one-up` "
                    + "record as the base — he outbids because he is losing.",
                "clamp(6 + 22 * (agent(other2).affect.tension / 100)"
                    + " + 14 * (agent(other2).affect.jealousy / 100), 0, 48)",
                "add(agent(other2).affect.tension, 2)",
                "The register is desperate: the raised stakes are the last thing he has — he outbids because he is "
                    + "losing, and the page shows the calculation running out."),

            // ── rival.opportunity: the planned move in the absence, or the impulse ───────────────────────────────────
            Register(byAct["rival.opportunity"], "calculating",
                "Move in the other man's absence, because it was planned",
                "The calculating register: the same move while the other man is away, the same committed "
                    + "`rival-opportunity` record as the base — what he says was chosen before the door closed.",
                "clamp(6 + 22 * (agent(other2).disposition.manipulativeness / 100)"
                    + " + 14 * (agent(other2).drive.pursuit / 100), 0, 46)",
                "add(agent(other2).disposition.manipulativeness, 1)",
                "The register is calculating: he waited for the absence and planned the move — what he says was chosen "
                    + "before the door closed, and the page shows the choice."),
            Register(byAct["rival.opportunity"], "impulsive",
                "Move in the other man's absence, before deciding to",
                "The impulsive register: the same move while the other man is away, the same committed "
                    + "`rival-opportunity` record as the base — the move is appetite and chance, not a plan.",
                "clamp(6 + 22 * (agent(other2).affect.arousal / 100)"
                    + " + 14 * (agent(other2).affect.thrill / 100), 0, 46)",
                "add(agent(other2).affect.arousal, 2)",
                "The register is impulsive: the absence opens and he moves before he has decided to — the move is "
                    + "appetite and chance, not a plan, and it shows in what he does not manage to say."),
        ];
    }

    /// <summary>
    /// One register row of a base act: the base's whole spec (theme/presence/one-shot gate, committed fact, roles, band,
    /// tags, must-not list, stop condition and intention path) with a new id, its own interest, one register state delta
    /// and a contract clause naming the register. Generated rows, per D1; the base act is never re-authored.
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

        entries.Add(Spark());

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var spec in acts)
        {
            if (!seen.Add(spec.Act))
            {
                throw new DramaConfigurationException(
                    "DRAMA-SEED-001",
                    $"CompetitionActConverter: two acts share the id '{spec.Act}'.");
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
                "MULTIPLE OTHER MEN / COMPETITION (2026-11-23)",
                "the fact the competition/rivalry family writes and reads")),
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
                [spec.MustInclude],
                spec.MustNot,
                spec.StopCondition,
                []),
            Tempo: "tempo.steady",
            Duration: new MinuteRange(5, 20),
            Gap: new MinuteRange(0, 0),
            IntensityBand: new IntensityBand(1, 3),
            // One showing of each act per session is enforced by the act's own committed fact; the step cooldown only
            // has to stop a re-draw inside the same beat.
            Cooldown: new StoryletCooldown(null, 3, new StoryletScope()),
            Milestones: [],
            ClosesBasins: null);

        return Entry(EntryIdOf(spec), "Competition: " + spec.Title, spec.Description, payload);
    }

    internal static string EntryIdOf(ActSpec spec) => spec.Act;

    private static ContentPackEntry Entry(string id, string title, string description, Storylet payload) =>
        new(
            CatalogKinds.Storylet,
            id,
            "Global",
            title,
            description,
            MigrationCommon.Source(new SourceItem(
                "generated",
                "MULTIPLE OTHER MEN / COMPETITION (2026-11-23)",
                "the competition family's " + (id == SparkId ? "spark" : "act " + id))),
            MigrationCommon.Serialize(payload));
}
