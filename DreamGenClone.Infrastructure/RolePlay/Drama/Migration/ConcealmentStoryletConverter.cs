using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// S1b (FINISH-SYSTEM-DESIGN A.1's consequence, AWARENESS-PROFILES-FIT section 2, SCENE-FRAMING-DESIGN paths iii and iv):
/// the first CONTENT writers of <c>cover</c> and <c>concealed</c>.
/// <para>
/// Before this converter the two concealment fact types were written by nobody — 157 storylets, 0 writers — so the
/// concealment-aware <c>unobservable(wife, other)</c> predicate could only ever answer from physical absence and the
/// "under the table" path was unreachable in play (measured failure (d)). These four beats make it reachable:
/// </para>
/// <list type="bullet">
/// <item><c>cover.pair.take</c> — the PAIR gets under one cover (<c>cover(a, b, kind)</c>) while somebody can see them.
/// It is the beat that makes a covered pair in a crowd <c>unobservable</c>, which is what the finish family's gate now
/// requires.</item>
/// <item><c>cover.pair.slip</c> — the cover comes away (<c>cover(a, b, kind: 'none')</c>): the explicit release the fact
/// type documents, so a cover is a state content can end rather than one that freezes.</item>
/// <item><c>conceal.watcher.take</c> — an OBSERVER hides himself (<c>concealed(agent, cover)</c>): the husband gets out
/// of their sight while still seeing them. It is deliberately NOT the pair's cover: a concealed watcher does not hide the
/// pair (he can still see them), which is exactly why the two fact types exist separately.</item>
/// <item><c>conceal.watcher.follow</c> — the same OBSERVER moves to the place the pair have gone (<c>S4b</c>): the
/// measured S4 gap was that a relocation left a concealed watcher behind, so the watcher's arc could never fire after a
/// move. He arrives still concealed, and only he renders.</item>
/// </list>
/// <para>
/// <b>What the gate uses, and why.</b> Location affordances are not modelled yet (no table says a room HAS a table), so
/// the gate is state, not furniture: the pair's cover beat requires <c>present</c> + <c>together</c> + <c>not
/// unobservable</c> — somebody in the room could see them — and reads <c>location(wife).privacy</c> in its INTEREST
/// (a low-privacy room makes it louder). The watcher beat requires all three co-present and the pair together. The prose
/// chooses the furniture; the fact records the canonical cover key.
/// </para>
/// </summary>
public static class ConcealmentStoryletConverter
{
    private const string Wife = "wife";
    private const string Other = "other";
    private const string Husband = "husband";

    /// <summary>The canonical cover key a pair-cover beat records. A short label, not a furniture inventory.</summary>
    internal const string PairCoverKind = "table";

    /// <summary>The canonical cover key a lone watcher records.</summary>
    internal const string WatcherCoverKind = "dark";

    /// <summary>The prohibitions a concealment beat must not put on the page.</summary>
    private static readonly IReadOnlyList<string> Prohibitions =
    [
        "a discovery of the affair",
        "a confession of the affair",
        "a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)",
        "another character touching either of them",
    ];

    public static IReadOnlyList<ContentPackEntry> Convert()
    {
        var entries = new List<ContentPackEntry>(8)
        {
            PairCoverTake(),
            PairCoverSlip(),
            WatcherTake(),
            WatcherFollow(),
        };
        // EROTIC-ARC PHASE 3 (2026-12-02, EROTIC-ARC-PLAN §8 D2): the two opposed registers of the watcher's pair —
        // the same acts, gates, committed `concealed` record and tags, priced on what watching IS for him.
        entries.AddRange(WatcherTakeRegisters());
        entries.AddRange(WatcherFollowRegisters());

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    /// <summary>
    /// EROTIC-ARC PHASE 3 (2026-12-02): the watcher's registers. <c>conceal.watcher.take</c> and
    /// <c>conceal.watcher.follow</c> were each priced on his tension (and on his lack of assertiveness), so the
    /// husband's character decided how likely the hiding was and nothing decided WHY he hid: <c>predatory</c> (he
    /// hides because he wants to watch her taken) and <c>reluctant</c> (he hides without meaning to, and the dark is
    /// shame); <c>hunting</c> (he follows because he has to know) and <c>ashamed</c> (he follows and hates himself for
    /// it). Same gate, same committed fact (still <c>not exists(concealed …)</c> / <c>hidden(husband)</c>), same tags.
    /// </summary>
    internal sealed record RegisterSpec(
        string Kind,
        string Title,
        string Description,
        string Interest,
        string Delta,
        string MustInclude);

    private static readonly IReadOnlyList<RegisterSpec> WatcherTakeRegisterSpecs =
    [
        new("predatory",
            "Watch them unseen, because he wants to see",
            "An observer conceals himself because he wants to watch her be taken. The predatory register: his voyeurism "
            + "and his arousal are the reason the dark is where he wants to be.",
            "clamp(6 + 22 * (agent(husband).disposition.voyeurism / 100)"
                + " + 14 * (agent(husband).affect.arousal / 100), 0, 40)",
            "add(agent(husband).affect.arousal, 2)",
            "The register is predatory: he gets himself out of their sight because he wants to see, and the wanting is "
            + "the reason — show him choosing the angle, the doorway, the place that will show him the most. He is not "
            + "hiding from her; he is taking his seat."),

        new("reluctant",
            "Watch them unseen, and he did not mean to",
            "An observer conceals himself without meaning to — his feet take him out of their sight before he has "
            + "decided. The reluctant register: his conscience and his guilt are what he is standing in the dark with.",
            "clamp(6 + 22 * (agent(husband).disposition.conscience / 100)"
                + " + 14 * (agent(husband).affect.guilt / 100), 0, 40)",
            "add(agent(husband).affect.guilt, 1)",
            "The register is reluctant: he did not mean to hide — show the half-step behind the curtain, the small "
            + "cowardice of it, and the way he cannot make himself step back out. He watches, and the watching costs him "
            + "something. He is unseen and he is ashamed of being unseen."),
    ];

    private static readonly IReadOnlyList<RegisterSpec> WatcherFollowRegisterSpecs =
    [
        new("hunting",
            "Follow them unseen, because he has to know",
            "The concealed watcher follows them to the place they have moved to, because he cannot leave the question "
            + "open. The hunting register: his jealousy and his persistence are the reason the walk does not stop.",
            "clamp(6 + 22 * (agent(husband).affect.jealousy / 100)"
                + " + 14 * (agent(husband).drive.persistence / 100), 0, 44)",
            "add(agent(husband).affect.jealousy, 1)",
            "The register is hunting: he follows because he has to know — show the patience of it, the stops he makes, "
            + "the way he does not hurry and does not turn back. He is a man on a trail, and the door they went through "
            + "is the only thing in the house."),

        new("ashamed",
            "Follow them unseen, and hate himself for it",
            "The concealed watcher follows them because he cannot stop, and the following is a thing he is doing to "
            + "himself. The ashamed register: his humiliation and what is left of his self-regard are why he keeps to "
            + "the walls.",
            "clamp(6 + 22 * (agent(husband).disposition.humiliation / 100)"
                + " + 14 * (agent(husband).disposition.selfRegard / 100), 0, 44)",
            "add(agent(husband).disposition.humiliation, 1)",
            "The register is ashamed: he follows, and he knows what it makes him — show him keeping to the walls, "
            + "hating the sound of his own feet, and going on anyway. The walk is the humiliation, and he does it "
            + "carefully, as if care could make it something else."),
    ];

    private static IReadOnlyList<ContentPackEntry> WatcherTakeRegisters()
        => [.. WatcherTakeRegisterSpecs.Select(register => WatcherTake(register))];

    private static IReadOnlyList<ContentPackEntry> WatcherFollowRegisters()
        => [.. WatcherFollowRegisterSpecs.Select(register => WatcherFollow(register))];

    /// <summary>
    /// The pair get under one cover while they could be seen. The gate is the PRECIPITATING state, and there are two ways
    /// to be seen: somebody is IN the room (<c>not unobservable</c>), or the room itself is public (<c>privacy &lt;= 45</c>
    /// — SCENE-FRAMING path iii, "plain sight, concealed", where a person five metres away may look). Without either term
    /// the beat would fire in an empty private room, where taking cover means nothing.
    /// </summary>
    private static ContentPackEntry PairCoverTake()
    {
        var payload = new Storylet(
            Initiator: new StoryletInitiator(Wife, null),
            Intention: new StoryletIntention(
                "agent(wife).affect.arousal >= 10",
                "agent(wife).affect.arousal"),
            Roles:
            [
                new StoryletRole(Wife, "true", true, 0),
                new StoryletRole(Other, "true", true, 1),
            ],
            Preconditions:
                "present(wife) and present(other) and together(wife, other)"
                // The concealment path belongs to an encounter that is already under way: taking cover before anything has
                // begun would be a beat about nothing, and it would compete with the night's opening beats.
                + " and exists(fact('intimacy-step', {a: wife, b: other}))"
                + " and (not unobservable(wife, other) or location(wife).privacy <= 45)",
            Interest:
                "clamp(4 + 16 * (agent(wife).affect.arousal / 100)"
                + " + 18 * (1 - location(wife).privacy / 100)"
                + " + 10 * clamp(agent(wife).affect.thrill / 100, 0, 1)"
                + " + 8 * (agent(wife).sex.libido / 100), 0, 60)",
            Tags: ["agenda:conceal", "content:concealment"],
            Checks: [],
            Effects:
            [
                $"fact('cover', {{a: wife, b: other, kind: '{PairCoverKind}'}}, channel: 'Private')",
                // S3 (SCENE-FRAMING DESIGN E.2/E.3): the cover is a STATE now, and every change to it is a recorded event.
                // Without the dimension write the S3 brief would read a taken cover as exposed; without the fact the
                // number would move with no record of why.
                //
                // S4b: the cover-CHANGE is Public, the cover itself stays Private. Going under a table in front of a
                // concealed watcher is an event the room can see; what happens under it is not, and `cover` still hides
                // the pair from him (no transparent cover). The Public event is the near-miss hook: he sees them hide
                // from him and cannot see why.
                "fact('cover-change', {a: wife, b: other, to: 'table', how: 'taken', scene: world.scene.number}, channel: 'Public')",
                "set(dyad(wife, other).concealment, 50)",
                "add(agent(wife).affect.thrill, 6)",
                "add(agent(other).affect.thrill, 4)",
                "add(agent(wife).affect.tension, 2)",
            ],
            Contract: new StoryletContract(
                [
                    "They have to be out of sight, and they get there together: a hand pulls the other down, a coat comes "
                    + "over a lap, a table, a counter, the back of a sofa or the dark at the edge of the room — name the "
                    + "thing they put between themselves and the room and show the moment the room stops being able to see "
                    + "them. Whoever else is there stays on the page, unaware.",
                    "The risk is the charge: show that being nearly seen is what makes this better, and keep both of them "
                    + "quiet and careful.",
                ],
                Prohibitions,
                "Stop once they are hidden and the room has gone on without noticing.",
                []),
            Tempo: "tempo.steady",
            Duration: new MinuteRange(10, 25),
            Gap: new MinuteRange(0, 0),
            IntensityBand: new IntensityBand(2, 4),
            Cooldown: new StoryletCooldown(null, 2, new StoryletScope()),
            Milestones: [],
            ClosesBasins: null);

        return Entry(
            "cover.pair.take",
            "Get out of sight together",
            "A pair who can be seen get under one cover — a table, a counter, the dark at the edge of the room — and the "
            + "room goes on without noticing. The first content writer of `cover(a, b, kind)` (FINISH-SYSTEM-DESIGN A.1; "
            + "AWARENESS-PROFILES-FIT section 2).",
            payload);
    }

    /// <summary>
    /// The cover comes away. The explicit release the fact type documents: the newest fact naming the pair wins, so
    /// <c>kind: 'none'</c> clears it without any undo state. It has to cost something or the cover is free
    /// (SCENE-FRAMING-DESIGN D.9), so it writes tension.
    /// </summary>
    private static ContentPackEntry PairCoverSlip()
    {
        var payload = new Storylet(
            Initiator: new StoryletInitiator(Wife, null),
            Intention: new StoryletIntention(
                "agent(wife).affect.tension >= 0",
                "agent(wife).affect.tension"),
            Roles:
            [
                new StoryletRole(Wife, "true", true, 0),
                new StoryletRole(Other, "true", true, 1),
            ],
            Preconditions:
                "present(wife) and present(other) and together(wife, other)"
                + $" and exists(fact('cover', {{a: wife, b: other}}))"
                + $" and not exists(fact('cover', {{a: wife, b: other, kind: 'none'}}))",
            Interest: "12",
            Tags: ["agenda:conceal", "content:concealment"],
            Checks: [],
            Effects:
            [
                "fact('cover', {a: wife, b: other, kind: 'none'}, channel: 'Private')",
                // S3: the release is a recorded event too (to: none, how: slipped) and the state follows it. S4b: Public
                // for the same reason as the taking — the room can see them come out from under it.
                "fact('cover-change', {a: wife, b: other, to: 'none', how: 'slipped', scene: world.scene.number}, channel: 'Public')",
                "set(dyad(wife, other).concealment, 10)",
                "add(agent(wife).affect.tension, 5)",
                "add(agent(other).affect.tension, 4)",
            ],
            Contract: new StoryletContract(
                [
                    "The cover fails at the worst moment: a movement, a sound, a hand where it should not be, and whatever "
                    + "was between them and the room is gone. Show the instant of exposure and who, if anyone, was looking.",
                ],
                Prohibitions,
                "Stop when the cover has slipped and the moment of being seen (or nearly seen) has passed.",
                []),
            Tempo: "tempo.steady",
            Duration: new MinuteRange(5, 15),
            Gap: new MinuteRange(0, 0),
            IntensityBand: new IntensityBand(2, 4),
            Cooldown: new StoryletCooldown(null, 2, new StoryletScope()),
            Milestones: [],
            ClosesBasins: null);

        return Entry(
            "cover.pair.slip",
            "The cover comes away",
            "The pair's cover fails or is let go (`cover(a, b, kind: 'none')`). It exists so a cover is a state content can "
            + "end, and it costs tension, so taking cover again is not free.",
            payload);
    }

    /// <summary>
    /// The OBSERVER hides himself. He is in the room with them and they do not see him: <c>concealed(agent, cover)</c>.
    /// It is a different fact type on purpose — this hides one man, not the pair he is watching, and the pair stay
    /// observable (FINISH-SYSTEM-DESIGN's concealment pair; AWARENESS-PROFILES-FIT section 3).
    /// </summary>
    private static ContentPackEntry WatcherTake() => WatcherTake(null);

    private static ContentPackEntry WatcherTake(RegisterSpec? register)
    {
        var effects = new List<string>
        {
            $"fact('concealed', {{agent: husband, cover: '{WatcherCoverKind}'}}, channel: 'Private')",
            "add(agent(husband).affect.tension, 6)",
        };
        if (register is not null)
        {
            effects.Add(register.Delta);
        }

        var payload = new Storylet(
            Initiator: new StoryletInitiator(Husband, null),
            Intention: new StoryletIntention(
                "agent(husband).affect.tension >= 0",
                "agent(husband).affect.tension"),
            Roles:
            [
                new StoryletRole(Husband, "true", true, 0),
                new StoryletRole(Wife, "true", true, 1),
                new StoryletRole(Other, "true", true, 2),
            ],
            Preconditions:
                "present(husband) and present(wife) and present(other)"
                + " and together(husband, wife) and together(wife, other)"
                // He is watching THEM, so the encounter has to have begun.
                + " and exists(fact('intimacy-step', {a: wife, b: other}))"
                + $" and not exists(fact('concealed', {{agent: husband, cover: '{WatcherCoverKind}'}}))",
            Interest:
                register?.Interest
                ?? "clamp(6 + 14 * (agent(husband).affect.tension / 100)"
                + " + 10 * (1 - agent(husband).disposition.assertiveness / 100), 0, 40)",
            Tags: ["agenda:watchful", "content:concealment"],
            Checks: [],
            Effects: effects,
            Contract: new StoryletContract(
                [
                    register is null
                        ? "He gets himself out of their sight without either of them noticing: the dark of the doorway, "
                            + "behind a curtain, the gap of a door, the far side of a car. Show him hidden, and show what he "
                            + "can see of them from there — they must not see him, and nothing in the room may give him away."
                        : "He gets himself out of their sight without either of them noticing: the dark of the doorway, "
                            + "behind a curtain, the gap of a door, the far side of a car. Show him hidden, and show what he "
                            + "can see of them from there — they must not see him, and nothing in the room may give him away. "
                            + register.MustInclude,
                ],
                Prohibitions,
                "Stop once he is hidden and has watched them unseen for a moment.",
                []),
            Tempo: "tempo.steady",
            Duration: new MinuteRange(10, 25),
            Gap: new MinuteRange(0, 0),
            IntensityBand: new IntensityBand(1, 3),
            Cooldown: new StoryletCooldown(null, 2, new StoryletScope()),
            Milestones: [],
            ClosesBasins: null);

        return register is null
            ? Entry(
                "conceal.watcher.take",
                "Watch them unseen",
                "An observer conceals himself (`concealed(agent, cover)`) while the pair are in the room, and watches them "
                + "without being seen.",
                payload)
            : Entry(
                "conceal.watcher.take." + register.Kind,
                register.Title,
                register.Description,
                payload);
    }

    /// <summary>
    /// S4b (2026-11-20): the watcher FOLLOWS them. The measured S4 gap was that the escalation ladder relocates the pair
    /// to a more private place and a concealed watcher who was in the old room never sees them again — the arc's (b) and
    /// (d) were unreachable in play. This beat is the classic "he follows them upstairs": he is already hidden
    /// (<c>hidden(husband)</c>) and somewhere else (<c>not together(husband, wife)</c>), and the beat's declared
    /// <c>move_to('husband', 'wife')</c> takes him to whatever place the pair recorded — the plan's scene, the plan's
    /// arrival, the contract's walk, and the journaled move, all through the ordinary movement path (no teleport).
    /// <para>
    /// <b>He arrives hidden, not staged.</b> The <c>concealed</c> fact is not location-scoped, so it is still in force
    /// when he arrives; this beat does not re-write it (the fact store is append-only, and a release writes
    /// <c>cover: 'none'</c>). Only the husband renders (<c>wife</c>/<c>other</c> are bound but <c>renders: false</c>), so
    /// the pair get no position and therefore no prompt that could name him; the one shared scene prompt is the
    /// watcher's own, where the pair are visible to him (they are uncovered) and he is visible to himself (he is the
    /// staged concealed agent). The pair's PRESENT stays the pair because no pair-side prompt is built — the S4-9
    /// <c>PresentAgents(..., stagedAgentIds)</c> rule.
    /// </para>
    /// <para>
    /// <b>Why <c>hidden()</c> and not <c>exists(fact('concealed'))</c>.</b> The existence query stays true after a
    /// <c>cover: 'none'</c> release (append-only facts; only the newest wins), so a man who has stepped out of the dark
    /// would keep following unseen. <c>hidden(agent)</c> reads the in-force <see cref="Domain.RolePlay.Drama.State.ConcealmentState"/>,
    /// the same answer the sighting writer and the watcher pass use.
    /// </para>
    /// </summary>
    private static ContentPackEntry WatcherFollow() => WatcherFollow(null);

    private static ContentPackEntry WatcherFollow(RegisterSpec? register)
    {
        var effects = new List<string>
        {
            // The declared movement IS the follow: at commit he moves to the wife's recorded place, the plan records
            // him as arrived, and the contract stages the walk. The concealment fact is deliberately not re-written.
            "move_to('husband', 'wife')",
            "add(agent(husband).affect.tension, 3)",
        };
        if (register is not null)
        {
            effects.Add(register.Delta);
        }

        var payload = new Storylet(
            Initiator: new StoryletInitiator(Husband, null),
            Intention: new StoryletIntention(
                "agent(husband).affect.tension >= 0",
                "agent(husband).affect.tension"),
            Roles:
            [
                new StoryletRole(Husband, "true", true, 0),
                // Bound, never rendered: the effects read the pair and the scene is theirs, but their prompts must not
                // carry his contract (the S4 watcher rule).
                new StoryletRole(Wife, "true", false, 1),
                new StoryletRole(Other, "true", false, 2),
            ],
            Preconditions:
                "present(husband) and present(wife) and present(other)"
                + " and hidden(husband)"
                // The follow is only a follow when they are NOT already in the room: when he is with them the take beat
                // is the one that hides him, and this beat would be a no-op.
                + " and not together(husband, wife)"
                + " and together(wife, other)"
                // He follows the encounter, so it has to be under way.
                + " and exists(fact('intimacy-step', {a: wife, b: other}))",
            Interest:
                register?.Interest
                ?? "clamp(8 + 16 * (agent(husband).affect.tension / 100)"
                + " + 12 * (agent(husband).disposition.voyeurism / 100)"
                + " + 8 * (1 - agent(husband).disposition.assertiveness / 100), 0, 40)",
            Tags: ["agenda:watchful", "content:concealment"],
            Checks: [],
            Effects: effects,
            Contract: new StoryletContract(
                [
                    register is null
                        ? "He follows them: show him leaving the place he was hidden and moving through the house to the "
                            + "room they have gone into — the walk, the door, the moment he finds the new angle — and show "
                            + "him settling back into the dark there without either of them noticing. What he sees of them "
                            + "from the new place is the last thing on the page, and he is still unseen."
                        : "He follows them: show him leaving the place he was hidden and moving through the house to the "
                            + "room they have gone into — the walk, the door, the moment he finds the new angle — and show "
                            + "him settling back into the dark there without either of them noticing. What he sees of them "
                            + "from the new place is the last thing on the page, and he is still unseen. "
                            + register.MustInclude,
                ],
                Prohibitions,
                "Stop once he is hidden again in the place they have gone to, still unseen.",
                []),
            Tempo: "tempo.steady",
            Duration: new MinuteRange(5, 15),
            Gap: new MinuteRange(0, 0),
            IntensityBand: new IntensityBand(1, 3),
            Cooldown: new StoryletCooldown(null, 2, new StoryletScope()),
            Milestones: [],
            ClosesBasins: null);

        return register is null
            ? Entry(
                "conceal.watcher.follow",
                "Follow them unseen",
                "A concealed watcher follows the pair to the place they have moved to (`move_to(husband, wife)`), arriving "
                + "still hidden. The S4b bridge between the pair's relocation and the watcher's arc (b)/(d).",
                payload)
            : Entry(
                "conceal.watcher.follow." + register.Kind,
                register.Title,
                register.Description,
                payload);
    }

    private static ContentPackEntry Entry(string id, string title, string description, Storylet payload)
        => new(
            CatalogKinds.Storylet,
            id,
            "Global",
            title,
            description,
            MigrationCommon.Source(
                new SourceItem("generated", "FINISH-SYSTEM-DESIGN.md", "A.1 concealment path (S1b) " + id)),
            MigrationCommon.Serialize(payload));
}
