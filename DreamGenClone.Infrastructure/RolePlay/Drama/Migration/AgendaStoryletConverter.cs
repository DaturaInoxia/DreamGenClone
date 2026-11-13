using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// CP-5 (G): the per-role ordinary-life and transgression agenda storylets (CONTENT-S2 section 3.3, B-193 section 10).
/// Every principal gets at least two agendas that are not about the transgression, and every character-initiated
/// storylet carries an <c>agenda:</c> tag and an intention over the initiator's own state (V-012 / NS-3).
/// </summary>
public static class AgendaStoryletConverter
{
    private sealed record AgendaSpec(
        string Role,
        string EntryId,
        string Agenda,
        string Partner,
        string Title,
        string Description,
        IReadOnlyList<StoryletCheck> Checks = null!,
        string Interest = "8");

    /// <summary>
    /// A two-person agenda beat requires the two people to be in the SAME PLACE. <c>present(x)</c> only means "on stage"
    /// (it is true whenever the agent has any location), so it gated nothing: the other man could "pursue" the wife from
    /// a different room. <c>together(role, partner)</c> is the co-location gate. The one exception is the approach beat,
    /// <c>om.opportunity</c>: it is the beat that CLOSES the distance, so it requires the pair to be apart and moves the
    /// other man to wherever the wife is (see the effects in <see cref="Storylet"/>).
    /// </summary>
    private static string PreconditionsFor(AgendaSpec spec)
    {
        if (string.Equals(spec.EntryId, ApproachEntryId, StringComparison.Ordinal))
        {
            return $"not together({spec.Role}, {spec.Partner})";
        }

        var preconditions = $"together({spec.Role}, {spec.Partner})";

        // Wanting someone you have never spoken to is not an agenda, it is a coincidence. The pursuit beats also need a
        // prior meeting: om.socialize lands a 'noticed' fact, and only after that does the interest make sense.
        if (string.Equals(spec.Role, "other", StringComparison.Ordinal)
            && string.Equals(spec.Partner, "wife", StringComparison.Ordinal))
        {
            preconditions += $" and exists(fact('noticed', {{a: other, b: wife}}))";
        }

        return preconditions;
    }

    /// <summary>
    /// The approach beat: the one om storylet that can bring the pair into the same room. It is a character-initiated
    /// travel beat, so it is deliberately outside the "already together + previously noticed" gate that every other
    /// pursuit beat carries.
    /// </summary>
    private const string ApproachEntryId = "om.opportunity";
    private static readonly IReadOnlyList<AgendaSpec> Specs =
    [
        // The wife: four ordinary agendas and three that touch the transgression.
        new("wife", "wife.socialize", "agenda:socialize", "other",
            "Mingle", "Keep the conversation easy and enjoy being among people."),
        new("wife", "wife.couple-time", "agenda:couple-time", "husband",
            "Steal time with her husband", "Get him alone for a few minutes and remember why she married him."),
        new("wife", "wife.keep-distance", "agenda:keep-distance", "other",
            "Keep her distance", "Stay on the far side of the room and do not let the conversation turn."),
        new("wife", "wife.get-air", "agenda:look-after-self", "other",
            "Step out for air", "Take a breath somewhere quieter than the party."),
        new("wife", "wife.retire", "agenda:look-after-self", "husband",
            "Call it a night", "Decide she has had enough and go to bed."),
        // The one agenda beat so far that can change the world, and the proof of the mechanism (ISSUES I-01).
        // "Seen" writes desire-spoken, which is arc.affair's first milestone: the fact starts an arc instance, and the
        // FactType's own effects move her libido and impulse control. "Unnoticed" is the refusal branch - regret and a
        // little lost confidence - so a beaten beat still changes something (A-40: no "steps without progress" counter,
        // the consequence is in the state).
        new("wife", "wife.seek-attention", "agenda:attention-seeking", "other",
            "Make him notice her", "Put herself where he will see her and let him look.",
            [
                new StoryletCheck(
                    "noticed",
                    OutcomeClass.Disclosure,
                    "wife",
                    "agent(wife).need.attention / 100",
                    [
                        new StoryletOutcome(
                            "seen",
                            [
                                "fact('desire-spoken', {a: wife, b: other}, channel: 'Private')",
                                "add(agent(wife).affect.arousal, 4)",
                            ],
                            new OutcomeContract(["she lets him see that she wants him"], []),
                            false),
                        new StoryletOutcome(
                            "unnoticed",
                            [
                                "add(agent(wife).affect.tension, 4)",
                                "add(agent(wife).affect.confidence, -2)",
                            ],
                            // The same non-landing wording as every generated agenda branch: the attempt is made and
                            // fails, never "nothing happens" (live DRAMA-VER-001).
                            new OutcomeContract(["her attempt is made and it goes nowhere"], []),
                            false),
                    ]),
            ]),
        new("wife", "wife.conceal", "agenda:conceal", "husband",
            "Keep it hidden", "Make sure nothing about the evening shows on her face."),
        new("wife", "wife.confess", "agenda:confess", "husband",
            "Tell him", "Decide to say out loud what has been happening."),

        // The husband: four ordinary agendas and three that touch the transgression.
        new("husband", "husband.socialize", "agenda:socialize", "wife",
            "Keep things moving", "Talk to the people around them and keep the evening moving."),
        new("husband", "husband.games", "agenda:games", "other",
            "Get a game going", "Clear a table and pull people into the game."),
        new("husband", "husband.drink", "agenda:drink", "other",
            "Have another drink", "Refill his glass and settle in."),
        new("husband", "husband.couple-time", "agenda:couple-time", "wife",
            "Take a moment with his wife", "Find a quiet minute with her."),
        new("husband", "husband.check-in", "agenda:couple-time", "wife",
            "Check in on her", "Ask how she is doing and mean it."),
        new("husband", "husband.watchful", "agenda:watchful", "wife",
            "Watch her", "Keep half an eye on her and on whoever is talking to her."),
        new("husband", "husband.confront", "agenda:confront", "wife",
            "Ask her a direct question", "Stop pretending and ask."),
        new("husband", "husband.encourage", "agenda:encourage", "wife",
            "Give his blessing", "Say the thing that makes it allowed."),

        // The other man: two ordinary agendas and six that push toward the transgression.
        new("other", "om.socialize", "agenda:socialize", "wife",
            "Be good company", "Let the room come to him."),
        new("other", "om.befriend", "agenda:befriend", "husband",
            "Make a friend", "Talk to the husband like a person he likes."),
        new("other", "om.pursue", "agenda:pursue", "wife",
            "Make an opening", "Get her attention and keep it."),
        new("other", "om.opportunity", "agenda:opportunity", "wife",
            "Take the opening", "Cross the house and join her where she is, instead of waiting for her to come to him.",
            // While the pair are apart this is the ONLY beat that can close the distance, so it must not be a coin flip
            // against the couple's routine agendas (interest 8). 9 is the minimal step above them: it wins the salience
            // comparison without tying the ladder (10) or swamping the field.
            Interest: "9"),
        new("other", "om.brag", "agenda:brag", "wife",
            "Let something slip", "Say a little too much to the wrong person."),
        new("other", "om.more-time", "agenda:more-time", "wife",
            "Ask for more time", "Suggest they see each other again."),
        new("other", "om.claim", "agenda:claim", "wife",
            "Press his claim", "Ask her to choose, and push the husband while he is at it."),
        new("other", "om.back-off", "agenda:back-off", "wife",
            "Back off", "Take the refusal seriously and keep his distance."),

        // The background cast: five agendas that let them host, notice and gossip (the role binding is "background").
        new("background", "bg.host", "agenda:host", "wife",
            "Look after the others", "Top up drinks and make sure nobody is stranded."),
        new("background", "bg.games", "agenda:games", "husband",
            "Run the game", "Deal the cards and keep the game moving."),
        new("background", "bg.gossip", "agenda:gossip", "wife",
            "Pass along what she noticed", "Tell the story of the evening to someone who was not there."),
        new("background", "bg.notice", "agenda:socialize", "other",
            "Notice what is going on", "Watch the room and see who is standing where."),
        new("background", "bg.retire", "agenda:retire", "husband",
            "Call the evening", "Start saying goodbye."),
    ];

    /// <summary>
    /// What an ordinary beat must not do. The escalation ladder owns intimacy, so a social or background beat forbids it
    /// explicitly rather than leaving the render to guess; the verifier reports a breach and the repair loop re-renders.
    /// </summary>
    internal static IReadOnlyList<string> BeatProhibitionsForWorld => BeatProhibitions;

    private static readonly IReadOnlyList<string> BeatProhibitions =
    [
        "a kiss",
        "sexual contact",
        "a confession of the affair",
        "a discovery of the affair",

        // These are load-bearing Perception facts. Naming them here makes the behavioural ones repairable at the
        // verifier stage instead of terminal at the reconciler, which is where "I noticed" and "she hid it from him"
        // were killing otherwise good beats. They forbid only UNFOUNDED versions: a resolved Perception branch requires
        // exactly the noticing (or concealment) named here, so an unconditional prohibition made that contract
        // unsatisfiable and the extractor could never confirm it (DRAMA-EXT-001 outcomeUnconfirmed).
        "a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)",
        "a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)",
        "a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)",
        "a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)",
    ];
    public static async Task<IReadOnlyList<ContentPackEntry>> ConvertAsync(SqliteConnection connection, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(connection);
        await Task.Yield();

        var entries = new List<ContentPackEntry>(Specs.Count);
        foreach (var spec in Specs)
        {
            entries.Add(Storylet(spec));
        }

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    /// <summary>
    /// The outcome every agenda beat declares, keyed by its agenda tag rather than authored beat by beat, so the taxonomy is
    /// one reviewable table.
    /// <para>
    /// I-01: without an outcome a beat has nothing to decide. The director plans no check, the state cannot change, and the
    /// story can only describe atmosphere however well it does it. Each beat gets one check with two branches: the fact it
    /// can produce, and the consequence of it not landing - §11.6's "resisted is the refuse outcome, its consequences are
    /// committed and the story continues from them".
    /// </para>
    /// </summary>
    private static readonly IReadOnlyDictionary<string, (string FactTypeId, OutcomeClass Class)> AgendaOutcomes =
        new Dictionary<string, (string, OutcomeClass)>(StringComparer.Ordinal)
        {
            ["agenda:attention-seeking"] = ("desire-spoken", OutcomeClass.Disclosure),
            ["agenda:pursue"] = ("desire-spoken", OutcomeClass.Disclosure),
            ["agenda:brag"] = ("desire-spoken", OutcomeClass.Disclosure),
            ["agenda:more-time"] = ("asked", OutcomeClass.Disclosure),
            ["agenda:claim"] = ("asked", OutcomeClass.Disclosure),
            ["agenda:confront"] = ("asked", OutcomeClass.Disclosure),
            ["agenda:confess"] = ("told", OutcomeClass.Disclosure),
            ["agenda:couple-time"] = ("told", OutcomeClass.Disclosure),
            ["agenda:encourage"] = ("told", OutcomeClass.Disclosure),
            ["agenda:gossip"] = ("told", OutcomeClass.Disclosure),
            ["agenda:opportunity"] = ("stepped-out", OutcomeClass.Presence),
            ["agenda:conceal"] = ("hides-knows", OutcomeClass.Perception),
            ["agenda:watchful"] = ("noticed", OutcomeClass.Perception),
            ["agenda:socialize"] = ("noticed", OutcomeClass.Perception),
            ["agenda:games"] = ("noticed", OutcomeClass.Perception),
            ["agenda:befriend"] = ("noticed", OutcomeClass.Perception),
            ["agenda:keep-distance"] = ("noticed", OutcomeClass.Perception),
            ["agenda:drink"] = ("noticed", OutcomeClass.Perception),
            ["agenda:host"] = ("noticed", OutcomeClass.Perception),
            ["agenda:retire"] = ("noticed", OutcomeClass.Perception),
            ["agenda:look-after-self"] = ("noticed", OutcomeClass.Perception),
            ["agenda:back-off"] = ("noticed", OutcomeClass.Perception),
        };

    private static IReadOnlyList<StoryletCheck> OutcomesFor(AgendaSpec spec)
    {
        // The approach beat is a TRAVEL beat: whether the other man crosses the house is not a dramatic uncertainty, so
        // it decides nothing and simply commits the move (and the presence fact) as an engine effect. This also keeps it
        // out of the check stream, so it cannot consume the draw of the beat it makes eligible.
        if (string.Equals(spec.EntryId, ApproachEntryId, StringComparison.Ordinal))
        {
            return [];
        }

        if (!AgendaOutcomes.TryGetValue(spec.Agenda, out var outcome))
        {
            throw new DreamGenClone.Domain.RolePlay.Drama.DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Agenda beat '{spec.EntryId}' has agenda tag '{spec.Agenda}' with no declared outcome; every agenda beat "
                + "must be able to decide something (I-01).");
        }

        var facts = LandsFacts(spec, outcome.FactTypeId);

        // A background agenda is a social attempt aimed at a principal. Its refusals cannot be read by the arcs, which
        // bind only the principals, so the failure is read where it belongs: the odds of the next background attempt.
        // That keeps the beat's availability un-gated (bg beats are the cast's ordinary life, not a chain) while a
        // rebuff still changes what happens next. A principal's refusals are read by their arc milestone instead.
        var propensity = string.Equals(spec.Role, "background", StringComparison.Ordinal)
            ? "0.4 + (exists(fact('advance-refused', {a: background})) ? 0.15 : 0)"
            : $"agent({spec.Role}).need.attention / 100";
        if (string.Equals(spec.EntryId, "bg.games", StringComparison.Ordinal))
        {
            // The background runs the game the world started: a game already in play makes running one likelier, and
            // this is the consumer of world.games-start's / ambient.table-game's game-played fact.
            propensity = "0.4 + (exists(fact('game-played', {a: background})) ? 0.2 : 0) "
                + "+ (exists(fact('advance-refused', {a: background})) ? 0.15 : 0)";
        }

        return
        [
            new StoryletCheck(
                "beat",
                outcome.Class,
                spec.Role,
                propensity,
                [
                    new StoryletOutcome(
                        "lands",
                        [.. facts, $"add(agent({spec.Role}).affect.tension, 2)"],
                        new OutcomeContract([spec.Description], []),
                        false),
                    new StoryletOutcome(
                        "falls-flat",
                        [
                            // W3: the rebuff is an event with the same shape on every agenda beat. One type
                            // (advance-refused) names the actor, the counterpart and the agenda tag, so the failure is
                            // readable by the arc that owns the actor and by the background beats that react to it.
                            // Privacy matches the lands fact: an agenda attempt is private to the pair.
                            $"fact('advance-refused', {{a: {spec.Role}, b: {spec.Partner}, "
                            + $"beat: '{spec.Agenda}'}}, channel: 'Private')",
                            $"add(agent({spec.Role}).affect.tension, 4)",
                            $"add(agent({spec.Role}).affect.confidence, -2)",
                        ],
                        // The branch must state the decision the dice made, in wording that agrees with the class clause
                        // the contract builder writes. Only an attempt class says "the attempt is made and it goes
                        // nowhere" (live DRAMA-VER-001: "the attempt lands on nobody" was satisfied by writing no
                        // attempt at all). A Perception branch is not an attempt - a non-landing perception means the
                        // perceiver does not notice and the concealment holds - and a Presence branch means the
                        // character is not present. See BranchWording for the one table both sides read.
                        new OutcomeContract([BranchWording.FallsFlatMustInclude(outcome.Class, facts)], []),
                        false),
                ]),
        ];
    }

    /// <summary>
    /// The fact an agenda beat commits when it lands. Most are the pair as written (actor, partner), but three events are
    /// named by WHAT happened rather than by who moved, and one is the canonical dyad:
    /// <list type="bullet">
    /// <item><c>wife.couple-time</c> is the wife's recommitment, so it writes <c>loyalty-reaffirmed</c> (arc.affair's
    /// recommitment milestone) instead of an ordinary disclosure.</item>
    /// <item><c>wife.conceal</c> is a lie told to the husband, so it writes <c>lied</c> beside the concealment fact
    /// (arc.affair's lie milestone had no storylet source).</item>
    /// <item><c>wife.confess</c> writes <c>confessed</c> as well as <c>told</c>: the disclosure and the confession are the
    /// same beat, and the arc milestone reads the narrower fact.</item>
    /// <item><c>desire-spoken</c> is keyed by the dyad in (wife, other) order whichever of the two voiced it - the same
    /// convention the arc and every theme.public-discovery gate already read.</item>
    /// </list>
    /// </summary>
    private static IReadOnlyList<string> LandsFacts(AgendaSpec spec, string factTypeId)
    {
        if (spec.EntryId == "wife.couple-time")
        {
            return ["fact('loyalty-reaffirmed', {a: wife, b: husband}, channel: 'Private')"];
        }

        if (spec.EntryId == "wife.conceal")
        {
            return
            [
                "fact('hides-knows', {a: wife, b: husband}, channel: 'Private')",
                "fact('lied', {a: wife, b: husband}, channel: 'Private')",
            ];
        }

        if (spec.EntryId == "wife.confess")
        {
            return
            [
                "fact('told', {a: wife, b: husband}, channel: 'Private')",
                "fact('confessed', {a: wife, b: husband}, channel: 'Private')",
            ];
        }

        if (string.Equals(factTypeId, "desire-spoken", StringComparison.Ordinal))
        {
            return ["fact('desire-spoken', {a: wife, b: other}, channel: 'Private')"];
        }

        return [$"fact('{factTypeId}', {{a: {spec.Role}, b: {spec.Partner}}}, channel: 'Private')"];
    }

    private static ContentPackEntry Storylet(AgendaSpec spec)
    {
        var payload = new Storylet(
            Initiator: new StoryletInitiator(spec.Role, null),
            Intention: new StoryletIntention(
                $"agent({spec.Role}).need.attention >= 0",
                $"agent({spec.Role}).need.attention"),
            Roles:
            [
                new StoryletRole(spec.Role, "true", true, 0),
                new StoryletRole(spec.Partner, "true", true, 1),
            ],
            Preconditions: PreconditionsFor(spec),
            Interest: spec.Interest,
            Tags: [spec.Agenda],
            Checks: OutcomesFor(spec),
            // The approach beat is the one character-initiated storylet that can close the distance: it moves the other
            // man to wherever the wife currently is, so the together-gated beats can become eligible. It has no check
            // (see OutcomesFor), so the fact it would otherwise decide with a draw is committed directly.
            Effects: string.Equals(spec.EntryId, ApproachEntryId, StringComparison.Ordinal)
                ? ["move_to('other', 'wife')", "fact('stepped-out', {a: other}, channel: 'Public')"]
                : [],
            Contract: new StoryletContract([spec.Description], BeatProhibitions, "Stop when the moment has passed.", []),
            Tempo: "tempo.steady",
            Duration: new MinuteRange(10, 25),
            Gap: new MinuteRange(0, 0),
            IntensityBand: new IntensityBand(1, 3),
            Cooldown: new StoryletCooldown(null, 1, new StoryletScope()),
            Milestones: [],
            ClosesBasins: null);

        return new ContentPackEntry(
            CatalogKinds.Storylet,
            spec.EntryId,
            "Global",
            spec.Title,
            spec.Description,
            MigrationCommon.Source(new SourceItem("generated", "CONTENT-S2.md", "section 3.3 " + spec.EntryId)),
            MigrationCommon.Serialize(payload));
    }
}
