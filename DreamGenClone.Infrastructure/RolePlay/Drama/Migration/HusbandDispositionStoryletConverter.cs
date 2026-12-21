using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// HUSBAND-DISPOSITION (2026-11-21): the facilitator family that makes the husband's disposition visible.
/// <para>
/// <b>The facilitator family (7 beats, the husband initiating).</b> Each beat is one way he can ACTIVELY want it, gated on
/// <c>agent(husband).disposition.encouragement</c> and, for the watching acts, on <c>disposition.voyeurism</c>. Every one
/// writes <c>facilitated {a: husband, b: 'wife', what, mode}</c> (see
/// <see cref="HusbandDispositionFactTypeConverter"/>): <c>stay-the-night</c> (suggested), <c>retire-early</c> and
/// <c>give-the-room</c> (arranged: the room and the window are handed over, so <c>opportunity</c> moves and an
/// <c>opportunity-change</c> records why), <c>encourage-him</c> (suggested: he tells the other man it is all right),
/// <c>look-away</c> (suggested: he deliberately does not see), <c>arrange-to-watch</c> (watched) and <c>ask-for-it</c>
/// (asked — the one that names the motive out loud, and therefore the one that writes <c>encouragement-known</c> and makes
/// her know; the cuckold family gained its own disclosure, <c>humiliate.admit-it</c>, in CUCKOLD COMPLETE 2026-11-23).
/// </para>
/// <para>
/// <b>They are his beats, not hers.</b> The initiator role is <c>husband</c>, and on six of the seven only he renders; the
/// wife and the other man are bound (their ids feed the facts and the CEL) but get no position, so their prompts can never
/// carry his contract ("he arranges it because he wants it") — the same rule the S4 watcher beats follow. <c>ask-for-it</c>
/// is the deliberate exception: he is speaking to her, so both render and her beat is the one that hears it.
/// </para>
/// <para>
/// <b>The humiliation family moved out.</b> CUCKOLD COMPLETE (2026-11-23) makes theme 7 a theme of its own: its acts now
/// live in <see cref="CuckoldActConverter"/>, together with the register split, the structural-exclusion forms and the two
/// knowledge variants. This converter keeps the seven facilitator beats (the husband making it happen) and nothing else,
/// so a reader looking for <c>humiliate.*</c> is sent to the theme's own file.
/// </para>
/// <para>
/// <b>Why the families can fire inside an open scene.</b> Both carry <c>agenda:watchful</c>, which the selector's
/// <c>IsSceneInterruption</c> treats as a family that must still be able to win inside an open scene: a husband who gives
/// the room away is the interruption, not the ordinary pool — and the husband's watching is the point of the family.
/// Outside a scene they compete on the ordinary path.
/// </para>
/// <para>
/// <b>The opposed registers (EROTIC-ARC PHASE 3, 2026-12-02 — EROTIC-ARC-PLAN §4 Phase 3, §8 D1, §9.3).</b> Six of the
/// seven facilitator beats are priced on the SAME top dimension, <c>husband.disposition.encouragement</c>: his character
/// decided how LIKELY he facilitated and nothing decided HOW he did it. The four rows below are the register halves of the
/// family's two PIVOTS — the two places where the beats are alternatives at one moment rather than degrees of one act:
/// </para>
/// <list type="bullet">
/// <item><b>The handover</b> (<c>facilitate.give-the-room</c>): he opens the window by giving up his own room.
/// <c>.eager</c> reads the marriage's love and his compersion; <c>.reluctant</c> reads his tension and his humiliation.</item>
/// <item><b>The look-away</b> (<c>facilitate.look-away</c>): he is in the room while it starts and decides not to see it.
/// <c>.eager</c> reads his compersion and the marriage's love; <c>.reluctant</c> reads his tension and his humiliation.</item>
/// </list>
/// <para>
/// A register row is the SAME beat — same <c>what</c>, same <c>mode</c>, same presence/<see cref="PairInPlay"/>/
/// encouragement gate, same band, same tags, same one-shot guard — so it is legal at the SAME moment as its base, and the
/// committed <c>facilitated</c> fact closes whichever of the two fired. Only the register is new: its own entry id, its own
/// <c>interest</c> over dims disjoint from the base's and its sibling's, its own contract clause naming it, and one state
/// delta that carries the register into the night. <c>SiblingInterestLintTests</c> holds the family to it.
/// </para>
/// </summary>
public static class HusbandDispositionStoryletConverter
{
    private const string Wife = "wife";
    private const string Other = "other";
    private const string Husband = "husband";

    /// <summary>
    /// The pair are IN PLAY: an encounter is under way, or has visibly begun (a spoken desire, or the scene opening). The
    /// facilitator acts do not require a committed intimacy-step — a husband can give the room away while they are only
    /// flirting — but they must be about something that is actually happening.
    /// </summary>
    private const string PairInPlay =
        "(exists(fact('intimacy-step', {a: wife, b: other}))"
        + " or exists(fact('desire-spoken', {a: wife, b: other}))"
        + " or count(fact('scene-open', {a: wife, b: other})) > count(fact('scene-close', {a: wife, b: other})))";

    private static readonly IReadOnlyList<string> FacilitateProhibitions =
    [
        "a discovery of the affair",
        "a confession of the affair",
        "the wife or the other man seeing or hearing about this act before the beat lets them",
        "another character touching either of the pair",
    ];

    public static IReadOnlyList<ContentPackEntry> Convert()
    {
        var entries = new List<ContentPackEntry>(11)
        {
            StayTheNight(),
            RetireEarly(),
            GiveTheRoom(),
            EncourageHim(),
            LookAway(),
            ArrangeToWatch(),
            AskForIt(),
            // EROTIC-ARC PHASE 3 (2026-12-02): the two pivots' opposed registers.
            GiveTheRoomEager(),
            GiveTheRoomReluctant(),
            LookAwayEager(),
            LookAwayReluctant(),
        };

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    // ── the facilitator family ───────────────────────────────────────────────────────────────────────────────────────

    /// <summary>He offers them the night: the guest bed, the spare room, "stay". The lightest act of active wanting.</summary>
    private static ContentPackEntry StayTheNight()
    {
        var payload = Facilitator(
            title: "Offer them the night",
            what: "stay-the-night",
            mode: "suggested",
            encouragement: 40,
            extraGate: null,
            interest: "clamp(8 + 22 * (agent(husband).disposition.encouragement / 100)"
                      + " + 6 * (1 - agent(husband).disposition.jealousy / 100), 0, 42)",
            effects:
            [
                "fact('facilitated', {a: husband, b: 'wife', what: 'stay-the-night', mode: 'suggested'}, channel: 'Private')",
                "add(agent(husband).affect.arousal, 3)",
                "add(dyad(wife, other).opportunity, 10)",
            ],
            mustInclude:
            "He makes staying easy: the spare room already made up, the keys left out, the last drink poured for them "
            + "and not for himself. Show him arranging it as an ordinary kindness, and show how little he says about "
            + "why. Neither of them is told what it means.",
            stop: "Stop once the offer is made and he has stepped back from it.");

        return Entry(
            "facilitate.stay-the-night",
            "Offer them the night",
            "The husband offers the pair the night (`facilitated what=stay-the-night mode=suggested`): active "
            + "encouragement, deniable, and it opens the window (`dyad.opportunity`).",
            payload);
    }

    /// <summary>He takes himself out of the way: he goes up to bed early and leaves them the room and the hour.</summary>
    private static ContentPackEntry RetireEarly()
    {
        var payload = Facilitator(
            title: "Take himself to bed",
            what: "retire-early",
            mode: "arranged",
            encouragement: 45,
            extraGate: null,
            interest: "clamp(8 + 22 * (agent(husband).disposition.encouragement / 100)"
                      + " + 8 * (agent(husband).affect.tension / 100), 0, 42)",
            effects:
            [
                "fact('facilitated', {a: husband, b: 'wife', what: 'retire-early', mode: 'arranged'}, channel: 'Private')",
                // He hands over the hour: the window opens, and the change is an EVENT with a reason, not a silent number.
                "set(dyad(wife, other).opportunity, max(dyad(wife, other).opportunity, 50))",
                "fact('opportunity-change', {a: wife, b: other, to: 'long', why: 'husband-left', scene: world.scene.number}, channel: 'Private')",
                "add(agent(husband).affect.tension, 2)",
            ],
            mustInclude:
            "He goes up, or out, or to the far room, and does it early and without a fuss: a word about being tired, "
            + "his glass in the sink, the door he does not quite close behind him. Show what leaving costs him and "
            + "what he does not let either of them see.",
            stop: "Stop once he has gone and the room is theirs.");

        return Entry(
            "facilitate.retire-early",
            "Take himself to bed",
            "The husband removes himself (`facilitated what=retire-early mode=arranged`): the window opens (`opportunity` "
            + "and an `opportunity-change` with `why=husband-left`).",
            payload);
    }

    /// <summary>He hands over the room itself: his own bed, the only door that locks, the one private place in the house.</summary>
    private static ContentPackEntry GiveTheRoom()
    {
        var payload = Facilitator(
            title: "Hand them the room",
            what: "give-the-room",
            mode: "arranged",
            encouragement: 50,
            extraGate: null,
            interest: "clamp(10 + 24 * (agent(husband).disposition.encouragement / 100)"
                      + " + 8 * (agent(husband).affect.arousal / 100), 0, 45)",
            effects:
            [
                "fact('facilitated', {a: husband, b: 'wife', what: 'give-the-room', mode: 'arranged'}, channel: 'Private')",
                "set(dyad(wife, other).opportunity, max(dyad(wife, other).opportunity, 60))",
                "fact('opportunity-change', {a: wife, b: other, to: 'long', why: 'husband-left', scene: world.scene.number}, channel: 'Private')",
                "add(agent(husband).affect.arousal, 2)",
                "add(agent(wife).affect.thrill, 2)",
            ],
            mustInclude:
            "He gives up the room itself: his own bed, the key, the only door in the house that locks. Show the "
            + "handover as a practical arrangement — a sentence about the couch, the key set down where they will find "
            + "it — and show him not explaining it.",
            stop: "Stop once the room is theirs and he has withdrawn from it.");

        return Entry(
            "facilitate.give-the-room",
            "Hand them the room",
            "The husband hands over the room (`facilitated what=give-the-room mode=arranged`): the window opens and the "
            + "room becomes theirs.",
            payload);
    }

    /// <summary>He tells the other man it is all right: the permission is given to him, not to her.</summary>
    private static ContentPackEntry EncourageHim()
    {
        var payload = Facilitator(
            title: "Tell him it's all right",
            what: "encourage-him",
            mode: "suggested",
            encouragement: 55,
            extraGate: null,
            presence: "present(husband) and present(other) and together(husband, other)",
            interest: "clamp(10 + 24 * (agent(husband).disposition.encouragement / 100)"
                      + " + 8 * (agent(husband).disposition.compersion / 100), 0, 46)",
            effects:
            [
                "fact('facilitated', {a: husband, b: 'wife', what: 'encourage-him', mode: 'suggested'}, channel: 'Private')",
                "add(agent(other).drive.pursuit, 4)",
                "add(agent(husband).affect.arousal, 3)",
            ],
            mustInclude:
            "He says it to the other man, not to her: a hand on the shoulder, a joke that gives permission, an "
            + "ordinary sentence with the door left open in it — 'she's had a long week', 'don't let me keep you "
            + "both'. Show the permission land, and show her not being told about it.",
            stop: "Stop once the permission has been given and nothing has been said to her.");

        return Entry(
            "facilitate.encourage-him",
            "Tell him it's all right",
            "The husband gives the other man permission (`facilitated what=encourage-him mode=suggested`); it raises the "
            + "other man's pursuit and never tells her.",
            payload);
    }

    /// <summary>He looks away on purpose: he is in the room, sees it begin, and decides not to see it.</summary>
    private static ContentPackEntry LookAway()
    {
        var payload = Facilitator(
            title: "Look away on purpose",
            what: "look-away",
            mode: "suggested",
            encouragement: 35,
            extraGate: null,
            interest: "clamp(8 + 20 * (agent(husband).disposition.encouragement / 100)"
                      + " + 8 * (agent(husband).affect.tension / 100), 0, 40)",
            effects:
            [
                "fact('facilitated', {a: husband, b: 'wife', what: 'look-away', mode: 'suggested'}, channel: 'Private')",
                "add(agent(husband).affect.tension, 3)",
                "add(agent(wife).affect.thrill, 2)",
            ],
            mustInclude:
            "He is in the room when it starts and he chooses not to see it: the phone he picks up, the window he "
            + "turns to, the question he asks about tomorrow. Show the choice in his body, and let her notice only "
            + "that he is not looking.",
            stop: "Stop once he has turned away and the moment has been let pass.");

        return Entry(
            "facilitate.look-away",
            "Look away on purpose",
            "The husband deliberately does not see (`facilitated what=look-away mode=suggested`): the lightest active act, "
            + "and the one that costs him tension.",
            payload);
    }

    /// <summary>He arranges a position from which to watch, and watches. Voyeurism, not participation.</summary>
    private static ContentPackEntry ArrangeToWatch()
    {
        var payload = Facilitator(
            title: "Arrange to watch",
            what: "arrange-to-watch",
            mode: "watched",
            encouragement: 45,
            // HUSBAND-KNOWLEDGE (2026-11-23): the tolerance step `accepted` is a second way into the vantage point. The
            // voyeurism floor is his taste; acceptance is his state after the ladder has carried him through shock. It is
            // the consumer that keeps the new fact from being an orphan.
            // D-156 (2026-12-01): the vantage is also HIS to accept — the other man has answered the couple's
            // proposition and his answer was yes. The shared gate lives in StagActConverter so the whole sanctioned
            // family spells it one way.
            extraGate: "(agent(husband).disposition.voyeurism >= 55"
                + " or exists(fact('accepted', {a: husband, b: wife})))"
                + " and " + StagActConverter.OfferAccepted,
            interest: "clamp(10 + 22 * (agent(husband).disposition.voyeurism / 100)"
                      + " + 14 * (agent(husband).disposition.encouragement / 100), 0, 46)",
            effects:
            [
                "fact('facilitated', {a: husband, b: 'wife', what: 'arrange-to-watch', mode: 'watched'}, channel: 'Private')",
                "add(agent(husband).affect.arousal, 4)",
                "add(agent(husband).affect.tension, 2)",
            ],
            mustInclude:
            "He arranges it so that he can see: the chair already turned, the door left a hand's width open, the "
            + "light behind him off. Show him choosing the angle and settling into it, and show that neither of them "
            + "is performing for him — he is watching what they do when they forget him.",
            stop: "Stop once he is in position and watching, still unseen.");

        return Entry(
            "facilitate.arrange-to-watch",
            "Arrange to watch",
            "The husband arranges a vantage point (`facilitated what=arrange-to-watch mode=watched`), gated on "
            + "`disposition.voyeurism >= 55` or the accepted knowledge step (`accepted`).",
            payload);
    }

    /// <summary>
    /// He asks for it. This is the disclosure: it commits <c>facilitated mode=asked</c> AND <c>encouragement-known</c>, so
    /// the wife forms the belief that he wants it. Before this beat she may not know; after it she does.
    /// </summary>
    private static ContentPackEntry AskForIt()
    {
        var payload = new Storylet(
            Initiator: new StoryletInitiator(Husband, null),
            Intention: new StoryletIntention(
                "agent(husband).disposition.encouragement >= 60",
                "agent(husband).disposition.encouragement"),
            Roles:
            [
                new StoryletRole(Husband, "true", true, 0),
                // This is the one facilitator beat she is IN: he says it to her, so she renders and hears it.
                new StoryletRole(Wife, "true", true, 1),
                new StoryletRole(Other, "true", false, 2),
            ],
            Preconditions:
                "present(husband) and present(wife) and together(husband, wife)"
                + " and " + PairInPlay
                + " and agent(husband).disposition.encouragement >= 60"
                + " and not exists(fact('facilitated', {a: husband, what: 'ask-for-it'}))"
                // The disclosure happens once. It is also gated on her NOT already knowing: a man who has said it does not
                // say it again as a revelation.
                + " and not exists(fact('encouragement-known', {a: husband, b: wife}))",
            Interest:
                "clamp(10 + 26 * (agent(husband).disposition.encouragement / 100)"
                + " + 8 * (agent(husband).disposition.assertiveness / 100)"
                + " + 8 * (1 - agent(husband).disposition.discretion / 100), 0, 48)",
            Tags: ["content:facilitate", "agenda:watchful", "theme:stag-vixen"],
            Checks: [],
            Effects:
            [
                "fact('facilitated', {a: husband, b: 'wife', what: 'ask-for-it', mode: 'asked'}, channel: 'Private')",
                // The ONLY writer of the disclosure. Its influence forms her belief; without this line she never knows.
                "fact('encouragement-known', {a: husband, b: wife}, channel: 'Private')",
                "add(agent(husband).affect.tension, 3)",
                "add(agent(wife).affect.tension, 2)",
                "add(agent(wife).affect.arousal, 3)",
            ],
            Contract: new StoryletContract(
                [
                    "He says it out loud, to her: that he wants this, that he wants her to have it, and what it does to "
                    + "him to know she does. Show him getting the words out — the pause, the glass he puts down — and show "
                    + "her hearing it. She does not have to agree with it or like it; she only has to understand it.",
                ],
                [
                    "a discovery of the affair",
                    "a confession of the affair the beat did not decide",
                    "her pretending she did not hear it",
                ],
                "Stop once he has said it and she has understood what he is telling her.",
                []),
            Tempo: "tempo.linger",
            Duration: new MinuteRange(5, 15),
            Gap: new MinuteRange(0, 0),
            IntensityBand: new IntensityBand(1, 3),
            Cooldown: new StoryletCooldown(null, 12, new StoryletScope()),
            Milestones: [],
            ClosesBasins: null);

        return Entry(
            "facilitate.ask-for-it",
            "Ask her for it",
            "The husband says the motive out loud (`facilitated what=ask-for-it mode=asked` AND `encouragement-known`): "
            + "this is the beat that turns her not-knowing into knowing.",
            payload);
    }

    // ── EROTIC-ARC PHASE 3: the opposed registers of the two pivots ──────────────────────────────────────────────────

    /// <summary>
    /// The handover, the eager register: he gives up his own room and is GLAD to. Same beat, same window, same band as the
    /// base handover — the reason is the marriage's love and his compersion, not merely enough encouragement to clear the
    /// floor.
    /// </summary>
    private static ContentPackEntry GiveTheRoomEager() => Register(
        baseWhat: "give-the-room",
        register: "eager",
        mode: "arranged",
        encouragement: 50,
        interest: "clamp(6 + 24 * (agent(husband).disposition.compersion / 100)"
                  + " + 16 * (dyad(husband, wife).love / 100), 0, 46)",
        effects:
        [
            "fact('facilitated', {a: husband, b: 'wife', what: 'give-the-room', mode: 'arranged'}, channel: 'Private')",
            "set(dyad(wife, other).opportunity, max(dyad(wife, other).opportunity, 60))",
            "fact('opportunity-change', {a: wife, b: other, to: 'long', why: 'husband-left', scene: world.scene.number}, channel: 'Private')",
            "add(agent(husband).affect.arousal, 2)",
            "add(agent(wife).affect.thrill, 2)",
            // The register is a state, not a label: a handover he wanted leaves the marriage warmer.
            "add(dyad(husband, wife).love, 1)",
            "add(agent(husband).affect.arousal, 2)",
        ],
        mustInclude:
        "The register is eager: he gives up the room itself — his own bed, the key, the only door in the house that locks — "
        + "because he wants her to have it. Show the handover as something he is glad to do rather than something he "
        + "endures: the key set down where they will find it, a sentence that makes the offer easy to take, and no "
        + "explanation of what it costs him. What he feels is not the loss of the room; it is the thought of the two of "
        + "them in it.",
        stop: "Stop once the room is theirs and he has withdrawn from it, glad to have done it.",
        title: "Hand them the room, and be glad of it",
        description:
        "The husband hands over the room, the eager register (`facilitated what=give-the-room mode=arranged`): he is glad "
        + "to, because the marriage's love and his compersion are the reason — same room, same window, same band as the "
        + "base handover.");

    /// <summary>
    /// The handover, the reluctant register: he gives up his own room because not doing it has become the worse thing.
    /// Same beat, same window, same band; the reason is the tension and the humiliation he is carrying.
    /// </summary>
    private static ContentPackEntry GiveTheRoomReluctant() => Register(
        baseWhat: "give-the-room",
        register: "reluctant",
        mode: "arranged",
        encouragement: 50,
        interest: "clamp(6 + 24 * (agent(husband).affect.tension / 100)"
                  + " + 16 * (agent(husband).disposition.humiliation / 100), 0, 46)",
        effects:
        [
            "fact('facilitated', {a: husband, b: 'wife', what: 'give-the-room', mode: 'arranged'}, channel: 'Private')",
            "set(dyad(wife, other).opportunity, max(dyad(wife, other).opportunity, 60))",
            "fact('opportunity-change', {a: wife, b: other, to: 'long', why: 'husband-left', scene: world.scene.number}, channel: 'Private')",
            "add(agent(husband).affect.arousal, 2)",
            "add(agent(wife).affect.thrill, 2)",
            // The register is a state, not a label: handing it over while it costs him leaves the cost in him.
            "add(agent(husband).affect.tension, 3)",
            "add(agent(husband).disposition.humiliation, 1)",
        ],
        mustInclude:
        "The register is reluctant: he gives up the room itself — his own bed, the key, the only door in the house that "
        + "locks — because by now not giving it up would be the worse thing, and the handing over costs him. Show the "
        + "cost in the small mechanics: the key put down a beat too carefully, the sentence he does not finish, the way he "
        + "does not look at either of them while he does it. He does not ask for anything back.",
        stop: "Stop once the room is theirs and he has withdrawn from it, having paid for it.",
        title: "Hand them the room, and let it cost him",
        description:
        "The husband hands over the room, the reluctant register (`facilitated what=give-the-room mode=arranged`): his "
        + "tension and his humiliation are the reason — same room, same window, same band as the base handover.");

    /// <summary>
    /// The look-away, the eager register: he is in the room as it starts and turns away GLADLY. Same beat, same gate, same
    /// cost to the room; the reason is his compersion and the marriage's love.
    /// </summary>
    private static ContentPackEntry LookAwayEager() => Register(
        baseWhat: "look-away",
        register: "eager",
        mode: "suggested",
        encouragement: 35,
        interest: "clamp(6 + 24 * (agent(husband).disposition.compersion / 100)"
                  + " + 16 * (dyad(husband, wife).love / 100), 0, 40)",
        effects:
        [
            "fact('facilitated', {a: husband, b: 'wife', what: 'look-away', mode: 'suggested'}, channel: 'Private')",
            "add(agent(husband).affect.tension, 3)",
            "add(agent(wife).affect.thrill, 2)",
            // The register is a state, not a label: turning away gladly is its own pleasure.
            "add(agent(husband).affect.arousal, 2)",
        ],
        mustInclude:
        "The register is eager: he is in the room when it starts and he turns away on purpose, and the turning away is a "
        + "relief rather than a shield — he is glad she is having this, and glad not to be the one she has to manage "
        + "while she does. Show him finding something to do with himself and doing it easily: the phone, the window, a "
        + "question about tomorrow that he actually wants answered. She notices only that he is not looking.",
        stop: "Stop once he has turned away and the moment has been let pass, and nobody has been embarrassed.",
        title: "Look away on purpose, and be glad to",
        description:
        "The husband deliberately does not see, the eager register (`facilitated what=look-away mode=suggested`): his "
        + "compersion and the marriage's love are the reason — same beat, same gate, same band as the base look-away.");

    /// <summary>
    /// The look-away, the reluctant register: he makes himself not look and it costs him. Same beat, same gate, same band;
    /// the reason is his tension and the humiliation he is taking.
    /// </summary>
    private static ContentPackEntry LookAwayReluctant() => Register(
        baseWhat: "look-away",
        register: "reluctant",
        mode: "suggested",
        encouragement: 35,
        interest: "clamp(6 + 24 * (agent(husband).affect.tension / 100)"
                  + " + 16 * (agent(husband).disposition.humiliation / 100), 0, 40)",
        effects:
        [
            "fact('facilitated', {a: husband, b: 'wife', what: 'look-away', mode: 'suggested'}, channel: 'Private')",
            "add(agent(husband).affect.tension, 3)",
            "add(agent(wife).affect.thrill, 2)",
            // The register is a state, not a label: forcing himself not to look leaves him wound tighter.
            "add(agent(husband).affect.tension, 2)",
            "add(agent(husband).disposition.humiliation, 1)",
        ],
        mustInclude:
        "The register is reluctant: he is in the room when it starts and he makes himself not look, because looking would "
        + "be worse. Show the effort in it: the phone he does not read, the window he stares past, the jaw he has to "
        + "unclench, the drink he puts down and picks up again. He keeps his back to them and does not leave, and she "
        + "notices only that he is not looking.",
        stop: "Stop once he has turned away and the moment has been let pass, and the effort of it is still on him.",
        title: "Look away on purpose, at a cost",
        description:
        "The husband deliberately does not see, the reluctant register (`facilitated what=look-away mode=suggested`): his "
        + "tension and his humiliation are the reason — same beat, same gate, same band as the base look-away.");

    // ── builders ────────────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// One register row of an existing facilitator beat: the SAME beat (same <c>what</c>, same <c>mode</c>, the same
    /// presence/<see cref="PairInPlay"/>/encouragement gate, the same one-shot guard, the same band and tags) with its own
    /// entry id, its own interest over the register's dims, its own effects list (the base's plus the register's state
    /// delta), and its own contract clause naming the register. Because the committed fact is the base beat's, a night
    /// plays one of the pivot's rows, never two.
    /// </summary>
    private static ContentPackEntry Register(
        string baseWhat,
        string register,
        string mode,
        decimal encouragement,
        string interest,
        IReadOnlyList<string> effects,
        string mustInclude,
        string stop,
        string title,
        string description)
    {
        var payload = Facilitator(
            title: title,
            what: baseWhat,
            mode: mode,
            encouragement: encouragement,
            extraGate: null,
            interest: interest,
            effects: effects,
            mustInclude: mustInclude,
            stop: stop);

        return Entry("facilitate." + baseWhat + "." + register, title, description, payload);
    }

    /// <summary>
    /// One facilitator beat: initiator the husband, and only he renders (the wife and the other man are bound but get no
    /// position, so their prompts never carry his contract). The physical gate is shared; the caller adds the per-act
    /// encouragement floor and any extra state term.
    /// </summary>
    private static Storylet Facilitator(
        string title,
        string what,
        string mode,
        decimal encouragement,
        string? extraGate,
        string interest,
        IReadOnlyList<string> effects,
        string mustInclude,
        string stop,
        string presence = "present(husband) and present(wife) and present(other) and together(wife, other)")
    {
        var gate = presence
                   + " and " + PairInPlay
                   + $" and agent(husband).disposition.encouragement >= {encouragement}"
                   + $" and not exists(fact('facilitated', {{a: husband, what: '{what}'}}))";
        if (extraGate is not null)
        {
            gate += " and " + extraGate;
        }

        return new Storylet(
            Initiator: new StoryletInitiator(Husband, null),
            // The intention reads only the initiator's own dimension (IntentionCalculator binds one role), so the beat's
            // pull in the draw is exactly how much he wants it.
            Intention: new StoryletIntention(
                $"agent(husband).disposition.encouragement >= {encouragement}",
                "agent(husband).disposition.encouragement"),
            Roles:
            [
                new StoryletRole(Husband, "true", true, 0),
                new StoryletRole(Wife, "true", false, 1),
                new StoryletRole(Other, "true", false, 2),
            ],
            Preconditions: gate,
            Interest: interest,
            Tags: ["content:facilitate", "agenda:watchful", "theme:stag-vixen"],
            Checks: [],
            Effects: effects,
            Contract: new StoryletContract([mustInclude], FacilitateProhibitions, stop, []),
            Tempo: "tempo.steady",
            Duration: new MinuteRange(5, 20),
            Gap: new MinuteRange(0, 0),
            IntensityBand: new IntensityBand(1, 3),
            Cooldown: new StoryletCooldown(null, 4, new StoryletScope()),
            Milestones: [],
            ClosesBasins: null);
    }

    private static ContentPackEntry Entry(string id, string title, string description, Storylet payload)
        => new(
            CatalogKinds.Storylet,
            id,
            "Global",
            title,
            description,
            MigrationCommon.Source(
                new SourceItem("generated", "HUSBAND-DISPOSITION", "2026-11-21 " + id)),
            MigrationCommon.Serialize(payload));
}
