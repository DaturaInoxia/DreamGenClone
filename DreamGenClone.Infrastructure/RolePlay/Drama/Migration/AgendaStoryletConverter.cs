using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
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
        IReadOnlyList<StoryletCheck> Checks = null!);

    private static readonly IReadOnlyList<AgendaSpec> Specs =
    [
        // The wife: four ordinary agendas and three that touch the transgression.
        new("wife", "wife.socialize", "agenda:socialize", "other",
            "Mingle with the guests", "Work the room, keep the conversation easy, and enjoy being among people."),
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
                            new OutcomeContract(["her effort lands on nobody"], []),
                            false),
                    ]),
            ]),
        new("wife", "wife.conceal", "agenda:conceal", "husband",
            "Keep it hidden", "Make sure nothing about the evening shows on her face."),
        new("wife", "wife.confess", "agenda:confess", "husband",
            "Tell him", "Decide to say out loud what has been happening."),

        // The husband: four ordinary agendas and three that touch the transgression.
        new("husband", "husband.socialize", "agenda:socialize", "wife",
            "Host the evening", "Talk to the guests and keep the evening moving."),
        new("husband", "husband.games", "agenda:games", "other",
            "Get the games going", "Clear a table and pull people into a game."),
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
            "Work the room", "Be good company and let the room come to him."),
        new("other", "om.befriend", "agenda:befriend", "husband",
            "Make a friend", "Talk to the husband like a person he likes."),
        new("other", "om.pursue", "agenda:pursue", "wife",
            "Make an opening", "Get her attention and keep it."),
        new("other", "om.opportunity", "agenda:opportunity", "wife",
            "Take the opening", "Follow her out, join her where she is alone."),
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
            "Look after the guests", "Top up drinks and make sure nobody is stranded."),
        new("background", "bg.games", "agenda:games", "husband",
            "Run the games", "Deal cards and keep the game moving."),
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
        // were killing otherwise good beats.
        "a character noticing something they were not told about",
        "a character hiding what they know",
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
        if (!AgendaOutcomes.TryGetValue(spec.Agenda, out var outcome))
        {
            throw new DreamGenClone.Domain.RolePlay.Drama.DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Agenda beat '{spec.EntryId}' has agenda tag '{spec.Agenda}' with no declared outcome; every agenda beat "
                + "must be able to decide something (I-01).");
        }

        var fact = $"fact('{outcome.FactTypeId}', {{a: {spec.Role}, b: {spec.Partner}}}, channel: 'Private')";
        var propensity = $"agent({spec.Role}).need.attention / 100";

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
                        [fact, $"add(agent({spec.Role}).affect.tension, 2)"],
                        new OutcomeContract([spec.Description], []),
                        false),
                    new StoryletOutcome(
                        "falls-flat",
                        [
                            $"add(agent({spec.Role}).affect.tension, 4)",
                            $"add(agent({spec.Role}).affect.confidence, -2)",
                        ],
                        new OutcomeContract(["the attempt lands on nobody"], []),
                        false),
                ]),
        ];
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
            Preconditions: "true",
            Interest: "8",
            Tags: [spec.Agenda],
            Checks: OutcomesFor(spec),
            Effects: [],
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
