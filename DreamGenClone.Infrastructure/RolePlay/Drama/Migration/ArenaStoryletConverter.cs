using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// STEP 1 - THE PARTY AS CONCURRENT ARENAS (2026-11-23). This converter authors the two halves the timetable needs:
/// <list type="bullet">
/// <item><b>Four fact types</b> that describe the ROOM rather than a beat's own action - <c>gathered</c> (the three are in
/// one room), <c>both-absent</c> (the couple are both out of the party's social rooms while it is still going on),
/// <c>joined-activity</c> and <c>left-activity</c> (who took up what, when). The two room facts are written by the engine's
/// commit pass (<see cref="DreamGenClone.Domain.RolePlay.Drama.Journal.ArenaPass"/>), because they are derived from where
/// everyone ends up; the activity facts are written by the beats below.</item>
/// <item><b>Nine world beats</b>, each of which declares an ARENA (or, for the commitment, the <c>private-room</c>
/// relocation) instead of a place. That is what makes them scenario-safe: a Global storylet cannot name
/// <c>living-room</c> without becoming wrong in the campground, but "the drinks" is an activity the Party's schedule
/// declares and a beat in a closed or undeclared arena is simply ineligible. The engine resolves the place from the
/// timetable at the beat's own clock and moves the bound roles there.</item>
/// </list>
/// <para>
/// <b>These beats RENDER.</b> Every role is authored <c>renders: true</c>, unlike the pre-existing ten world beats: a beat
/// with no rendering position is written as a <c>TimeSkip</c> and gets no prose at all, which is right for a clock event
/// ("the guests thin out") and wrong for a moment the operator asked to be played ("the couple come in and join the
/// party", "he takes the seat at the card table"). Rendering is what makes these moments rather than skips.
/// </para>
/// <para>
/// <b>The arrivals, the movements, and the way back.</b> <c>world.join-the-party</c> is the beat that fixes the measured
/// default night: at pack 1.6.11 the couple started in the guest room and the other man in the game room, and no spark
/// was ever eligible (<c>presence:other</c>). The prologue is now the doorstep, and this beat is near-certain in the
/// first beats: high interest (80 - the authored ceiling), no repeat, and the drinks arena's own draw promoting it. Its
/// effects write <c>arrived</c> for the couple and <c>gathered(wife, other, husband)</c>, so the state says the three are
/// in one room and every spark's <c>present(husband)</c> + <c>together(wife, other)</c> can hold.
/// </para>
/// <para>
/// <b>Movement is the agent's own state, not the clock.</b> The husband goes to the cards because he is bored and
/// sociable (<c>need.attention</c>, <c>disposition.sociability</c>); the wife steps out because the room has got hot and
/// she wants air (<c>affect.tension</c>, <c>need.attention</c>); the other man follows her out of attraction
/// (<c>affect.arousal</c>, <c>dyad.attraction</c>); the husband who is enjoying the conversation stays put
/// (<c>disposition.sociability</c>); the husband who has had enough turns in (<c>affect.tension</c>, and it is the move
/// that lets <c>both-absent</c> happen at all). The arena window is a separate term - the beat is ineligible while its
/// activity is closed - so the CLOCK says what is available and the state says whether this person chooses it. Nothing
/// orders the beats: the night can skip the buffet, stay on the terrace, or never open the tub.
/// </para>
/// </summary>
public static class ArenaStoryletConverter
{
    internal const string GatheredFactType = "gathered";

    internal const string BothAbsentFactType = "both-absent";

    internal const string JoinedActivityFactType = "joined-activity";

    internal const string LeftActivityFactType = "left-activity";

    /// <summary>
    /// STEP 11 — THE CHOOSER: the two facts a verdict writes when the activity was NOT played. A pass records that the
    /// activity happened at low resolution (<c>activity-passed</c>) beside the existing <c>joined-activity</c> for who
    /// took part; a skip records that it did not happen (<c>activity-skipped</c>) on its first reading only. They are the
    /// "nobody remembers the meal" fix: a montaged evening still leaves a trace a later beat can refer to.
    /// </summary>
    internal const string ActivityPassedFactType = "activity-passed";

    internal const string ActivitySkippedFactType = "activity-skipped";

    /// <summary>
    /// The Party's authored activities this converter's beats name. They are the SAME ids the scenario schedule declares
    /// (the catalog refuses a beat whose arena no scenario declares), and they are strings here rather than a second copy
    /// of the schedule.
    /// </summary>
    internal const string DrinksArena = "drinks";

    internal const string TerraceArena = "terrace";

    internal const string CardsArena = "cards";

    internal const string TurnInArena = "turn-in";

    private const string Background = "background";

    private sealed record ArenaSpec(
        string Id,
        string Title,
        string Description,
        string Preconditions,
        IReadOnlyList<string> Effects,
        string Interest,
        int IntensityMax,
        IReadOnlyList<StoryletRole> Roles,
        string? Arena = null,
        string? Relocation = null,
        IReadOnlyList<string>? MustInclude = null,
        IReadOnlyList<string>? Tags = null);

    private static readonly IReadOnlyList<ArenaSpec> Specs =
    [
        // ---- the arrival ---------------------------------------------------------------------------------------------
        new(
            "world.join-the-party",
            "The couple joins the party",
            "The couple come in from the hall and join the party: the room is already full, the other man is among the "
            + "guests, and the three of them end up in the same room with the evening in front of them.",
            // Near-certain in the first beats: an interest well above every ordinary family's (the authored ceiling is 80
            // for the escalation) so the WEIGHTED draw is dominated until the beat has played, no upper clock bound (a
            // missed draw must never strand the night), and the beat's own trace as the no-repeat gate. Measured need:
            // at interest 80 the weighted draw over the whole eligible pool let three ordinary beats pass first, and the
            // measured defect is exactly a night that never gathers the three.
            "present(wife) and present(husband) and present(other)"
            + " and not exists(fact('scene-beat', {code: 'world.join-the-party'}))",
            [
                "fact('arrived', {a: wife}, channel: 'Public')",
                "fact('arrived', {a: husband}, channel: 'Public')",
                $"fact('{GatheredFactType}', {{a: wife, b: other, c: husband}}, channel: 'Public')",
            ],
            "250",
            2,
            [
                new StoryletRole("wife", "true", true, 0),
                new StoryletRole("husband", "true", true, 1),
                new StoryletRole("other", "true", true, 2),
            ],
            Arena: DrinksArena,
            // THE ARRIVAL RESERVATION (StoryletSelector.ApplyArrivalReservation): while an eligible `content:arrival` beat
            // exists, the beat belongs to it. Content controls the window with the beat's own no-repeat fact, so the rule
            // ends the moment the night has begun in one room — it is a state gate, not a slot order.
            Tags: ["content:world", "content:arrival"],
            MustInclude:
            [
                "The couple comes in together from the hall into the room where the party is: the guests are already "
                + "there with drinks in their hands, the room is loud, and it takes them in.",
                "The other man is among the people in that room, and the three of them end up together in it.",
            ]),

        // ---- the gather-back ----------------------------------------------------------------------------------------
        new(
            "world.gather-back",
            "The room is called back together",
            "The party rounds the three of them up again: a round is poured, someone calls dinner, a game is suggested, "
            + "and the room comes back together with the three of them in it.",
            // The gate is the SCATTER (the trio are not co-present) plus a live social arena - never a slot order.
            "present(wife) and present(husband) and present(other)"
            + " and exists(fact('left-activity', {}))"
            + " and not (together(wife, husband) and together(wife, other))",
            [
                $"fact('{GatheredFactType}', {{a: wife, b: other, c: husband}}, channel: 'Public')",
            ],
            "45",
            2,
            [
                new StoryletRole("wife", "true", true, 0),
                new StoryletRole("husband", "true", true, 1),
                new StoryletRole("other", "true", true, 2),
            ],
            Arena: DrinksArena,
            MustInclude:
            [
                "Something calls the room back together - a round poured, a call to eat, a game suggested - and the three "
                + "of them end up in the same room again.",
            ]),

        // ---- movement: the husband to the cards ---------------------------------------------------------------------
        new(
            "world.movement.husband-cards",
            "The husband takes a seat at the cards",
            "Someone offers the husband a seat at the card table and he takes it: the game is already going, the glass "
            + "is in his hand, and the room behind him carries on without him.",
            "present(husband) and exists(fact('gathered', {}))"
            + " and (agent(husband).need.attention >= 45 or agent(husband).disposition.sociability >= 55)"
            + $" and not exists(fact('{JoinedActivityFactType}', {{a: husband, activity: 'cards'}}))",
            [
                $"fact('{JoinedActivityFactType}', {{a: husband, activity: 'cards'}}, channel: 'Public')",
                $"fact('{LeftActivityFactType}', {{a: husband, activity: 'the drinks'}}, channel: 'Public')",
            ],
            // Interest is the man's own state: how much attention he is short of, and how sociable he is.
            "20 + (agent(husband).need.attention - 45) / 2 + (agent(husband).disposition.sociability - 50) / 4",
            2,
            [new StoryletRole("husband", "true", true, 0)],
            Arena: CardsArena,
            MustInclude:
            [
                "The husband takes the seat at the card table that is offered to him and the game absorbs him: show him "
                + "choosing the table over the room he was in.",
            ]),

        // ---- movement: the wife out to the garden -------------------------------------------------------------------
        new(
            "world.movement.wife-garden",
            "The wife steps out for air",
            "The room has got hot and she has had enough of it: she takes her glass out through the open door into the "
            + "garden, where the air is cold and the party is only a noise.",
            "present(wife) and exists(fact('gathered', {}))"
            + " and (agent(wife).affect.tension >= 40 or agent(wife).need.attention >= 55)"
            + $" and not exists(fact('{JoinedActivityFactType}', {{a: wife, activity: 'the terrace'}}))",
            [
                $"fact('{JoinedActivityFactType}', {{a: wife, activity: 'the terrace'}}, channel: 'Public')",
                $"fact('{LeftActivityFactType}', {{a: wife, activity: 'the drinks'}}, channel: 'Public')",
            ],
            "22 + (agent(wife).affect.tension - 40) / 2 + (agent(wife).need.attention - 55) / 2",
            2,
            [new StoryletRole("wife", "true", true, 0)],
            Arena: TerraceArena,
            MustInclude:
            [
                "She leaves the room she was in and goes out into the garden for the air: show the leaving and the cold "
                + "outside, and that nobody follows her out at once.",
            ]),

        // ---- movement: the other man follows her out ----------------------------------------------------------------
        new(
            "world.movement.other-follows",
            "The other man follows her out",
            "He has watched her go out and he follows: the terrace is dark past the path light, and the two of them end "
            + "up out there together with the party behind them.",
            "present(other) and present(wife) and not together(other, wife)"
            + $" and exists(fact('{JoinedActivityFactType}', {{a: wife, activity: 'the terrace'}}))"
            + " and (agent(other).affect.arousal >= 35 or dyad(other, wife).attraction >= 50)",
            [
                $"fact('{JoinedActivityFactType}', {{a: other, activity: 'the terrace'}}, channel: 'Public')",
            ],
            "24 + (agent(other).affect.arousal - 35) / 2 + (dyad(other, wife).attraction - 50) / 2",
            2,
            [
                new StoryletRole("other", "true", true, 0),
                new StoryletRole("wife", "true", true, 1),
            ],
            Arena: TerraceArena,
            MustInclude:
            [
                "He follows her out to the terrace: show him choosing to go after her, and the two of them out there "
                + "together with the party going on inside.",
            ]),

        // ---- movement: the one who stays ----------------------------------------------------------------------------
        new(
            "world.movement.stays-in-conversation",
            "He stays with the conversation",
            "The husband stays exactly where he is, deep in a conversation he is enjoying, while the room shifts around "
            + "him and the others come and go.",
            "present(husband) and exists(fact('gathered', {}))"
            + " and agent(husband).disposition.sociability >= 50"
            + $" and not exists(fact('{LeftActivityFactType}', {{a: husband}}))"
            + $" and not exists(fact('{JoinedActivityFactType}', {{a: husband, activity: 'the conversation'}}))",
            [
                $"fact('{JoinedActivityFactType}', {{a: husband, activity: 'the conversation'}}, channel: 'Public')",
            ],
            "18 + (agent(husband).disposition.sociability - 50) / 2",
            2,
            [new StoryletRole("husband", "true", true, 0)],
            Arena: DrinksArena,
            MustInclude:
            [
                "The husband stays where he is, held by the conversation he is in: show him not moving while the room "
                + "moves around him.",
            ]),

        // ---- movement: the husband turns in -------------------------------------------------------------------------
        new(
            "world.movement.husband-turns-in",
            "The husband turns in",
            "The husband has had enough: he says his goodnights and goes up to the room they are staying in, leaving the "
            + "party still going on behind him.",
            "present(husband) and exists(fact('gathered', {}))"
            + " and agent(husband).affect.tension >= 45"
            + $" and not exists(fact('{JoinedActivityFactType}', {{a: husband, activity: 'bed'}}))",
            [
                $"fact('{JoinedActivityFactType}', {{a: husband, activity: 'bed'}}, channel: 'Public')",
                $"fact('{LeftActivityFactType}', {{a: husband, activity: 'the party'}}, channel: 'Public')",
            ],
            "20 + (agent(husband).affect.tension - 45) / 2",
            2,
            [new StoryletRole("husband", "true", true, 0)],
            Arena: TurnInArena,
            MustInclude:
            [
                "The husband decides he has had enough and goes up to bed: show his goodnights and the party carrying on "
                + "without him.",
            ]),

        // ---- the deciding room: entering a private room with the other man is a commitment --------------------------
        new(
            "world.commit.a-private-room",
            "She takes him to a room",
            "She does not go back to the party: she takes him by the hand and leads him to a door that closes, and the "
            + "two of them go into a room alone together.",
            // Her STATE is the gate. The clock only has to have got late enough for the party to have thinned.
            "present(wife) and present(other) and together(wife, other) and world.clock.minute >= 90"
            + " and agent(wife).affect.arousal >= 45 and agent(wife).affect.tension >= 35"
            + " and dyad(wife, other).attraction >= 55 and agent(wife).disposition.riskTolerance >= 45",
            [
                $"fact('{JoinedActivityFactType}', {{a: wife, activity: 'a private room'}}, channel: 'Public')",
            ],
            "30 + (agent(wife).affect.arousal - 45) / 2 + (dyad(wife, other).attraction - 55) / 2",
            3,
            [
                new StoryletRole("wife", "true", true, 0),
                new StoryletRole("other", "true", true, 1),
            ],
            Relocation: StoryletRelocations.PrivateRoom,
            MustInclude:
            [
                "She takes him by the hand and leads him out of the party to a room with a door that closes: show the "
                + "decision, the walk, and the door shutting on the two of them.",
            ]),

        // ---- the room notices the absence (the fact discovery reads) ------------------------------------------------
        new(
            "world.misses-the-couple",
            "Someone notices the couple are both gone",
            "Someone in the living room looks round and asks where the two of them have got to: the wife and her husband "
            + "are both out of the room, and the question hangs in the air.",
            // The room fact is the gate: this beat exists to give `both-absent` a reader outside the engine pass.
            "exists(fact('both-absent', {})) and present(background) and world.clock.minute >= 90",
            [],
            "26",
            2,
            [new StoryletRole(Background, "true", true, 0)],
            Arena: DrinksArena,
            MustInclude:
            [
                "Someone in the room looks round and asks where the wife and her husband have both got to: show the "
                + "question asked and the room noticing the two empty places.",
            ]),
    ];

    public static IReadOnlyList<ContentPackEntry> Convert()
    {
        var entries = new List<ContentPackEntry>(Specs.Count + 6)
        {
            GatheredFactTypeEntry(),
            BothAbsentFactTypeEntry(),
            JoinedActivityFactTypeEntry(),
            LeftActivityFactTypeEntry(),
            ActivityPassedFactTypeEntry(),
            ActivitySkippedFactTypeEntry(),
        };

        foreach (var spec in Specs)
        {
            entries.Add(Storylet(spec));
        }

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    private static ContentPackEntry GatheredFactTypeEntry() =>
        Entry(
            GatheredFactType,
            "The three of them in one room",
            "The wife, the other man and her husband are all in the same room: a is the wife, b the other man, c the "
            + "husband. Written by world.join-the-party and world.gather-back on the Public channel and, for any beat that "
            + "brought them together without saying so, by the engine's room pass at commit (on the transition only). It is "
            + "what the movement beats gate on and what makes 'the party has gathered' a state rather than an assumption.",
            new FactType(
                FactCategory.LoadBearing,
                FactObservability.Observable,
                OutcomeClass.Presence,
                [
                    new FactArg("a", FactArgType.Agent, true),
                    new FactArg("b", FactArgType.Agent, true),
                    new FactArg("c", FactArgType.Agent, true),
                ],
                Effects: [],
                Influence: [],
                MilestoneCandidate: false,
                ExtractionHint:
                    "Never extracted. The world beats write it when the three are in one room, and the engine's room pass "
                    + "writes it when a beat brings them together. It records that they were all in the same room, not that "
                    + "they are talking to each other.",
                PresenceEffect: null),
            new SourceItem("generated", "STEP 1 - THE PARTY AS CONCURRENT ARENAS", "the arrival's gathered fact"));

    private static ContentPackEntry BothAbsentFactTypeEntry() =>
        Entry(
            BothAbsentFactType,
            "The couple are both away from the party",
            "The wife and her husband are BOTH out of the party's social rooms while the party is still going on: a is "
            + "the wife, b the husband. Written by the engine's room pass on the transition into absence - never while "
            + "they are both still among the guests, and never when no social arena is live. It is what a room that "
            + "notices the two empty places reads, and it is the state discovery can act on.",
            new FactType(
                FactCategory.LoadBearing,
                FactObservability.Observable,
                OutcomeClass.Presence,
                [
                    new FactArg("a", FactArgType.Agent, true),
                    new FactArg("b", FactArgType.Agent, true),
                ],
                Effects: [],
                Influence: [],
                MilestoneCandidate: false,
                ExtractionHint:
                    "Never extracted. The engine writes it when neither the wife nor her husband is in any place a live "
                    + "social activity names, while the party is still going on. It says the couple have both left the "
                    + "party's rooms, not that anything has happened between them.",
                PresenceEffect: null),
            new SourceItem("generated", "STEP 1 - THE PARTY AS CONCURRENT ARENAS", "the room's absence fact"));

    private static ContentPackEntry JoinedActivityFactTypeEntry() =>
        Entry(
            JoinedActivityFactType,
            "He or she took up an activity",
            "A character takes up one of the evening's activities: a is the character, activity is the activity's name in "
            + "words. Written by the world movement beats on the Public channel when someone chooses a table, the garden, "
            + "the tub or their bed.",
            new FactType(
                FactCategory.Texture,
                FactObservability.Observable,
                OutcomeClass.Presence,
                [
                    new FactArg("a", FactArgType.Agent, true),
                    new FactArg("activity", FactArgType.Text, true),
                ],
                Effects: [],
                Influence: [],
                MilestoneCandidate: false,
                ExtractionHint:
                    "Never extracted. The world movement beats write it when a character takes up an activity; the "
                    + "activity's name is the words the prose uses for it.",
                PresenceEffect: null),
            new SourceItem("generated", "STEP 1 - THE PARTY AS CONCURRENT ARENAS", "the movement beats' activity fact"));

    private static ContentPackEntry LeftActivityFactTypeEntry() =>
        Entry(
            LeftActivityFactType,
            "He or she left an activity",
            "A character leaves one of the evening's activities: a is the character, activity is what they left, in words. "
            + "Written by the world movement beats on the Public channel beside the activity they took up.",
            new FactType(
                FactCategory.Texture,
                FactObservability.Observable,
                OutcomeClass.Presence,
                [
                    new FactArg("a", FactArgType.Agent, true),
                    new FactArg("activity", FactArgType.Text, true),
                ],
                Effects: [],
                Influence: [],
                MilestoneCandidate: false,
                ExtractionHint:
                    "Never extracted. The world movement beats write it when a character leaves an activity; the "
                    + "activity's name is the words the prose uses for it.",
                PresenceEffect: null),
            new SourceItem("generated", "STEP 1 - THE PARTY AS CONCURRENT ARENAS", "the movement beats' activity fact"));

    private static ContentPackEntry ActivityPassedFactTypeEntry() =>
        Entry(
            ActivityPassedFactType,
            "An activity happened, at low resolution",
            "One of the evening's activities HAPPENED, but it passed in a sentence rather than in played beats: activity is "
            + "the activity's id, place the room it happened in, minutes how long it ran. Written by the engine's chooser "
            + "when it passes an activity (STEP 11), so a later beat can say the meal happened without the meal ever having "
            + "been staged. It says the evening moved through the activity, not what anybody did in it.",
            new FactType(
                FactCategory.Texture,
                FactObservability.Observable,
                OutcomeClass.Presence,
                [
                    new FactArg("activity", FactArgType.Text, true),
                    new FactArg("place", FactArgType.Text, true),
                    new FactArg("minutes", FactArgType.Number, true),
                ],
                Effects: [],
                Influence: [],
                MilestoneCandidate: false,
                ExtractionHint:
                    "Never extracted. The engine writes it when the chooser passes an activity: the evening went through "
                    + "it in one sentence, and this is the low-resolution record later beats may refer to.",
                PresenceEffect: null),
            new SourceItem("generated", "STEP 11 - THE CHOOSER", "the pass's low-resolution activity fact"));

    private static ContentPackEntry ActivitySkippedFactTypeEntry() =>
        Entry(
            ActivitySkippedFactType,
            "An activity did not happen",
            "One of the evening's activities did NOT happen: activity is the activity's id, place the room it would have "
            + "happened in, reason the chooser's own words for why (the games never started). Written by the engine's "
            + "chooser on the FIRST skip of an activity only, so re-reading a closed activity beat by beat does not flood "
            + "the store. It records a miss, not a scene that was played and ended.",
            new FactType(
                FactCategory.Texture,
                FactObservability.Observable,
                OutcomeClass.Presence,
                [
                    new FactArg("activity", FactArgType.Text, true),
                    new FactArg("place", FactArgType.Text, true),
                    new FactArg("reason", FactArgType.Text, true),
                ],
                Effects: [],
                Influence: [],
                MilestoneCandidate: false,
                ExtractionHint:
                    "Never extracted. The engine writes it when the chooser decides an activity does not happen at all; "
                    + "the reason is the chooser's own sentence, not prose.",
                PresenceEffect: null),
            new SourceItem("generated", "STEP 11 - THE CHOOSER", "the skip's miss fact"));

    private static ContentPackEntry Entry(string entryId, string title, string description, FactType payload, SourceItem source)
        => new(
            CatalogKinds.FactType,
            entryId,
            "Global",
            title,
            description,
            MigrationCommon.Source(source),
            MigrationCommon.Serialize(payload));

    private static ContentPackEntry Storylet(ArenaSpec spec)
    {
        var effects = new List<string>(spec.Effects)
        {
            // The scene itself is the beat's lasting trace: public to the room, named by its storylet id, so the
            // no-repeat gates and the report read a fact rather than a step count.
            $"fact('scene-beat', {{code: '{spec.Id}'}}, channel: 'Public')",
        };

        var mustInclude = spec.MustInclude is { } declared ? declared : [spec.Description];
        var payload = new Storylet(
            Initiator: new StoryletInitiator(null, true),
            Duration: new MinuteRange(10, 20),
            Gap: new MinuteRange(0, 0),
            Intention: null,
            Roles: spec.Roles,
            Preconditions: spec.Preconditions,
            Interest: spec.Interest,
            Tags: spec.Tags is { } arenaTags ? arenaTags : ["content:world"],
            Checks: [],
            Effects: effects,
            Contract: new StoryletContract(
                mustInclude,
                AgendaStoryletConverter.BeatProhibitionsForWorld,
                "Stop when the moment has passed.",
                []),
            Tempo: "tempo.steady",
            IntensityBand: new IntensityBand(1, spec.IntensityMax),
            Cooldown: new StoryletCooldown(null, 1, new StoryletScope()),
            Milestones: [],
            ClosesBasins: null,
            Arena: spec.Arena,
            Relocation: spec.Relocation);

        return new ContentPackEntry(
            CatalogKinds.Storylet,
            spec.Id,
            "Global",
            spec.Title,
            spec.Description,
            MigrationCommon.Source(new SourceItem("generated", "STEP 1 - THE PARTY AS CONCURRENT ARENAS", spec.Id)),
            MigrationCommon.Serialize(payload));
    }
}
