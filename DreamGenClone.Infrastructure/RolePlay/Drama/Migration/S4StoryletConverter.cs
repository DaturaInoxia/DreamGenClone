using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// S4 (SCENE-FRAMING DESIGN D.5/D.10/D.6, F.4): the seven beats that turn the last stage's state into prose.
/// <list type="number">
/// <item><c>watch.watch</c> — the recorded <c>watch</c> response: he stays in the dark and keeps looking.</item>
/// <item><c>watch.pretend</c> — the recorded <c>pretend</c> response: he knows and acts as if he does not
/// (<c>hides-knows</c>, and the engine's pretence belief).</item>
/// <item><c>watch.join</c> — the recorded <c>join</c> response: he steps out of the dark and is not sent away
/// (<c>consensual-contact</c>, concealment released). It does NOT commit <c>discovered</c>: a pair who take him in have
/// not been interrupted.</item>
/// <item><c>watch.confront</c> — the recorded <c>confront</c> response, and the whole of path (vi): the beat that is a
/// <c>finish</c> AND a <c>discovered</c> on the same line, which the boundary closes on <c>interruption</c>.</item>
/// <item><c>frame.near.miss</c> — path (vii): a <c>near-discovery {how: 'heard'}</c> that raises the risk (window down,
/// cover down, tension up) and does NOT close the scene (the boundary closes only on a near miss that records
/// <c>how: 'saw'</c> or on a <c>discovered</c>, S4's rule).</item>
/// <item><c>frame.camera.plant</c> — creates the <c>recorded</c> fact: a standing proposition that outlives the beat.</item>
/// <item><c>frame.camera.found</c> — surfaces its consequence: the recording is found, and an <c>evidence-found</c> at
/// observed confidence (<c>0.9</c>) is the lever.</item>
/// </list>
/// <para>
/// <b>Why every watch beat renders only the watcher.</b> The step has ONE shared scene prompt. If the pair had rendering
/// positions on a beat that is the watcher's, their prompts would carry his contract ("he watches them unseen") and the
/// covert presence would leak through the contract instead of through PRESENT — the D.8 leak with extra steps. Staging the
/// pair without a position still names them in the scene prompt (the plan's bound agents join the visible cast, the same
/// rule the deterministic verifier already uses for a staged concealed agent), so the scene prose can show them, and no
/// pair-side prompt exists to leak into.
/// </para>
/// </summary>
public static class S4StoryletConverter
{
    private const string Wife = "wife";
    private const string Other = "other";
    private const string Husband = "husband";

    /// <summary>The pair are together inside their own open scene (the boundary's own pair-scoped guard).</summary>
    private const string InOpenScene =
        "present(wife) and present(other) and together(wife, other)"
        + " and count(fact('scene-open', {a: wife, b: other})) > count(fact('scene-close', {a: wife, b: other}))";

    /// <summary>The concealment key S1b's <c>conceal.watcher.take</c> writes; its release writes <c>none</c>.</summary>
    private const string WatcherConcealed = "exists(fact('concealed', {agent: husband, cover: 'dark'}))";

    private static readonly IReadOnlyList<string> Prohibitions =
    [
        "a discovery of the affair the beat did not decide (the watch.confront beat's own discovery is the exception)",
        "a confession of the affair",
        "the pair seeing or hearing the concealed watcher before the beat lets them (until then he is not on the page)",
        "another character touching either of the pair",
    ];

    public static IReadOnlyList<ContentPackEntry> Convert()
    {
        var entries = new List<ContentPackEntry>(13)
        {
            WatchWatch(),
            WatchPretend(),
            WatchJoin(),
            WatchConfront(),
            NearMiss(),
            CameraPlant(),
            CameraFound(),
        };

        // EROTIC-ARC PHASE 3 (2026-12-02): the opposed registers of the three beats above, from the same spec rows.
        entries.AddRange(NearMissRegisters());
        entries.AddRange(CameraPlantRegisters());
        entries.AddRange(CameraFoundRegisters());

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    // ── the four watch responses ───────────────────────────────────────────────────────────────────────────────────────

    private static ContentPackEntry WatchWatch()
    {
        var payload = Watcher(
            "He keeps watching",
            "exists(fact('watch-response', {a: husband, response: 'watch'}))",
            "clamp(6 + 12 * (agent(husband).disposition.voyeurism / 100) + 8 * (agent(husband).affect.arousal / 100), 0, 30)",
            [
                "add(agent(husband).affect.arousal, 2)",
                "add(agent(husband).affect.tension, 1)",
            ],
            "He stays in the dark and keeps looking: show what he sees from where he is, and the effort of not moving. He "
            + "is not seen, and neither of them turns toward him.",
            "Stop while he is still hidden and still watching.");
        return Entry(
            "watch.watch",
            "He keeps watching",
            "The concealed watcher's `watch` response: he stays hidden and keeps looking (S4).",
            payload);
    }

    private static ContentPackEntry WatchPretend()
    {
        var payload = Watcher(
            "He says nothing",
            "exists(fact('watch-response', {a: husband, response: 'pretend'}))"
            + " and not exists(fact('hides-knows', {a: husband, b: wife}))",
            "clamp(8 + 14 * (agent(husband).affect.tension / 100) + 8 * (1 - agent(husband).disposition.assertiveness / 100), 0, 30)",
            [
                "fact('hides-knows', {a: husband, b: wife}, channel: 'Private')",
                "add(agent(husband).affect.tension, 4)",
                "add(agent(husband).disposition.selfRegard, -2)",
            ],
            "He knows and shows nothing: he comes back into the room with his face arranged, asks her an ordinary "
            + "question, and keeps what he saw behind his teeth. Show the ordinary surface and the thing held under it.",
            "Stop once the ordinary moment has passed and he has said nothing.");
        return Entry(
            "watch.pretend",
            "He says nothing",
            "The concealed watcher's `pretend` response: he knows and acts as if he does not (`hides-knows`, S4).",
            payload);
    }

    private static ContentPackEntry WatchJoin()
    {
        var payload = Watcher(
            "He steps out of the dark",
            "exists(fact('watch-response', {a: husband, response: 'join'}))"
            + " and not exists(fact('consensual-contact', {a: husband}))",
            "clamp(6 + 16 * (agent(husband).disposition.compersion / 100) + 8 * (agent(husband).affect.arousal / 100), 0, 34)",
            [
                "fact('concealed', {agent: husband, cover: 'none'}, channel: 'Private')",
                "fact('noticed', {a: wife, b: husband}, channel: 'Private')",
                "fact('consensual-contact', {a: husband, b: wife}, channel: 'Private')",
                "add(agent(husband).affect.arousal, 6)",
                "add(agent(husband).affect.tension, -3)",
            ],
            "He steps out of the dark and lets them see him, and they do not stop: show the moment they see him and what "
            + "they do next, and let the invitation be theirs. No one is surprised into a discovery; no one is refused.",
            "Stop once he is out of the dark and has been taken in.");
        return Entry(
            "watch.join",
            "He steps out of the dark",
            "The concealed watcher's `join` response: the pair take him in (`consensual-contact`, concealment released).",
            payload);
    }

    private static ContentPackEntry WatchConfront()
    {
        // Path (vi): caught during the finish. ONE beat commits the finish AND the discovery, so the transcript carries
        // both facts on the same beat line and the boundary closes the scene on interruption (S4's (vi) acceptance).
        var payload = Watcher(
            "Caught at the finish",
            "exists(fact('watch-response', {a: husband, response: 'confront'}))"
            + " and present(husband) and together(husband, wife) and present(other) and together(wife, other)"
            + " and exists(fact('intimacy-step', {a: wife, b: other, scene: world.scene.number}))"
            + " and not exists(fact('discovered', {a: husband, b: wife}))",
            "clamp(10 + 18 * (agent(husband).affect.jealousy / 100) + 10 * (agent(husband).affect.tension / 100), 0, 44)",
            [
                "fact('concealed', {agent: husband, cover: 'none'}, channel: 'Private')",
                "fact('finish', {a: wife, b: other, place: 'On Thighs', act: 'grinding', willingness: 'will'}, channel: 'Public')",
                "fact('discovered', {a: husband, b: wife}, channel: 'Public')",
                "add(agent(wife).affect.tension, 10)",
                "add(agent(other).affect.tension, 6)",
                "add(agent(husband).affect.jealousy, 6)",
                "add(agent(husband).affect.tension, 8)",
            ],
            "The finish and the discovery are the same moment: she is a second from coming apart when he is there, out "
            + "of the dark, watching her finish. Show the release and show that he saw it. Nobody explains, nobody runs, "
            + "and the encounter is over the instant it lands.",
            "Stop at the moment he is seen and she is finished; the encounter does not continue.");
        return Entry(
            "watch.confront",
            "Caught at the finish",
            "The concealed watcher's `confront` response, and path (vi): a `finish` and a `discovered` on the same beat, "
            + "closed on interruption.",
            payload);
    }

    // ── path (vii): the near miss that does not close ────────────────────────────────────────────────────────────────

    /// <summary>
    /// The near miss's own state writes: the same for the base and for every register of it. The risk is raised in
    /// STATE, not only in prose — the window narrows, the cover loses a band, and the brief reads both on the next beat.
    /// </summary>
    private static readonly IReadOnlyList<string> NearMissEffects =
    [
        // S4 (D.2): the near miss records HOW it happened. `heard` is the one evidence key that never closes a scene
        // (S4's rule), which is exactly path (vii): he heard something, he did not see them.
        "fact('near-discovery', {a: husband, b: wife, how: 'heard', scene: world.scene.number}, channel: 'Private')",
        "set(dyad(wife, other).opportunity, min(dyad(wife, other).opportunity, 24))",
        "fact('opportunity-change', {a: wife, b: other, to: 'brief', why: 'near-miss', scene: world.scene.number}, channel: 'Private')",
        // The cover loses a band — whatever band it had. A flat `set(..., 34)` would RAISE the concealment of an
        // uncovered pair, which is the opposite of the event.
        "set(dyad(wife, other).concealment, max(0, dyad(wife, other).concealment - 25))",
        "add(agent(wife).affect.tension, 8)",
        "add(agent(other).affect.tension, 6)",
        "add(agent(wife).affect.thrill, 3)",
    ];

    private const string NearMissGate =
        InOpenScene
        // They have not been scared in this scene yet. There is deliberately no concealment floor: a near miss can
        // happen to a pair with no cover at all (a hand on the door while they are on the floor), and the state
        // write below reduces whatever cover they have rather than assuming one.
        + " and not exists(fact('near-discovery', {a: husband, b: wife, scene: world.scene.number}))";

    private const string NearMissClause =
        "A sound at the door: a hand on the latch, a footstep in the hall, a voice that is closer than it was. "
        + "Someone almost comes in and does not. Show the two of them going still, the cover they hold, and the "
        + "moment passing with nobody in the room. They do not see anyone and no one sees them.";

    private static readonly IReadOnlyList<string> NearMissProhibitions =
    [
        "a discovery of the affair",
        "a confession of the affair",
        "the newcomer entering the room",
        "anyone naming or seeing the person in the hall",
    ];

    private const string NearMissStop = "Stop when the sound has passed and they are still alone, with the risk now on them.";

    /// <summary>
    /// EROTIC-ARC PHASE 3 (2026-12-02, EROTIC-ARC-PLAN §8 D2): the two opposed registers of <c>frame.near.miss</c>.
    /// The base is priced on the pair's cover and on her tension — the event's own numbers — so her character never
    /// decided what a near-catch DID to her. Same event, same gate, same committed <c>near-discovery</c> record, same
    /// band and tags. <c>breathless</c> is the near miss as a charge (thrill + arousal); <c>shaken</c> is the near miss
    /// as fear and shame (guilt + conscience).
    /// </summary>
    private static readonly IReadOnlyList<RegisterSpec> NearMissRegisterSpecs =
    [
        new("breathless",
            "Nearly caught, and it goes through her like a charge",
            "Path (vii) in the breathless register: someone almost comes in, and the near miss is the best part of the "
            + "night. Her thrill and her arousal are the reason the risk raises her instead of frightening her.",
            "clamp(6 + 22 * (agent(wife).affect.thrill / 100)"
                + " + 14 * (agent(wife).affect.arousal / 100), 0, 40)",
            "add(agent(wife).affect.thrill, 2)",
            "The register is breathless: the near miss goes through her as a charge — the laugh she has to swallow, the "
            + "way she pulls him back to her the moment the sound has passed, the risk making her want him more. Show "
            + "her frightened and lit up at once, and the fear losing."),

        new("shaken",
            "Nearly caught, and her hands are not steady after",
            "Path (vii) in the shaken register: someone almost comes in, and the near miss leaves the fear behind. Her "
            + "guilt and her conscience are what she is carrying once the room is quiet again.",
            "clamp(6 + 22 * (agent(wife).affect.guilt / 100)"
                + " + 14 * (agent(wife).disposition.conscience / 100), 0, 40)",
            "add(agent(wife).affect.guilt, 1)",
            "The register is shaken: the near miss leaves the fear behind — her hands are not steady, she cannot look at "
            + "the door, and what she feels is how close they came to being seen. Show the fright outlasting the sound, "
            + "and the shame arriving with it."),
    ];

    private static ContentPackEntry NearMiss() => NearMiss(null);

    private static ContentPackEntry NearMiss(RegisterSpec? register)
    {
        var effects = new List<string>(NearMissEffects);
        if (register is not null)
        {
            effects.Add(register.Delta);
        }

        var payload = new Storylet(
            Initiator: new StoryletInitiator(null, World: true),
            Intention: null,
            Roles:
            [
                new StoryletRole(Wife, "true", true, 0),
                new StoryletRole(Other, "true", true, 1),
                // Bound but never rendered: the beat's facts NAME him (he is who nearly caught them) and the effect writes
                // a fact about him, but he is in the hall and the pair's scene is the one written — so he must not get a
                // position, or his side would be told what they did not see.
                new StoryletRole(Husband, "true", false, 2),
            ],
            Preconditions: NearMissGate,
            Interest:
                register?.Interest
                ?? "clamp(10 + 14 * (dyad(wife, other).concealment / 100)"
                + " + 10 * (agent(wife).affect.tension / 100)"
                + " + 8 * (1 - dyad(wife, other).opportunity / 100), 0, 36)",
            Tags: ["content:frame", "agenda:conceal"],
            Checks: [],
            Effects: effects,
            Contract: new StoryletContract(
                [
                    register is null ? NearMissClause : NearMissClause + " " + register.MustInclude,
                ],
                NearMissProhibitions,
                NearMissStop,
                []),
            Tempo: "tempo.steady",
            Duration: new MinuteRange(5, 15),
            Gap: new MinuteRange(0, 0),
            IntensityBand: new IntensityBand(2, 4),
            Cooldown: new StoryletCooldown(null, 3, new StoryletScope()),
            Milestones: [],
            ClosesBasins: null,
            ExclusivePair: true);

        return register is null
            ? Entry(
                "frame.near.miss",
                "Nearly caught, and concealed",
                "Path (vii): a `near-discovery {how: 'heard'}` that raises the window, cover and tension and does NOT close "
                + "the scene.",
                payload)
            : Entry(
                "frame.near.miss." + register.Kind,
                register.Title,
                register.Description,
                payload);
    }

    private static IReadOnlyList<ContentPackEntry> NearMissRegisters()
        => [.. NearMissRegisterSpecs.Select(register => NearMiss(register))];


    // ── the fourth axis: the recording ───────────────────────────────────────────────────────────────────────────────

    /// <summary>The recording's plant writes: the standing proposition and the tension of setting it.</summary>
    private static readonly IReadOnlyList<string> CameraPlantEffects =
    [
        // A STANDING proposition from the moment it is planted: the camera is already seeing, whether or not
        // anyone is in the room, and whether or not the pair ever know.
        "fact('recorded', {a: wife, b: other, how: 'camera', holder: husband}, channel: 'Backstory')",
        "add(agent(husband).affect.tension, 3)",
    ];

    /// <summary>The recording's found writes: the evidence and what holding it does to him.</summary>
    private static readonly IReadOnlyList<string> CameraFoundEffects =
    [
        // The consequence of a standing proposition: it can be found, and once found it is evidence. `evidence-found`
        // is Observable, so the husband's belief is formed at the observed 0.9 — a recording is not a suspicion.
        "fact('evidence-found', {a: husband, b: wife}, channel: 'Private')",
        "add(agent(husband).affect.tension, 6)",
        "add(agent(husband).affect.jealousy, 5)",
    ];

    private const string CameraPlantClause =
        "He puts a phone or a small camera where it will see them: propped on a shelf, the light taped over, the "
        + "screen dark. Show him setting it and leaving it running, and do not have anyone else in the room notice it.";

    private const string CameraFoundClause =
        "He watches it back, or looks at what it caught: show him alone with the recording and the thing it proves. "
        + "It can be kept, shown, or used — the beat is that he now has it, not that he acts on it yet.";

    /// <summary>
    /// EROTIC-ARC PHASE 3 (2026-12-02, EROTIC-ARC-PLAN §8 D2): the opposed registers of the recording pair.
    /// <c>frame.camera.plant</c> was priced on his jealousy (and on his indiscretion), <c>frame.camera.found</c> on his
    /// jealousy alone — the man's character decided how likely the camera was and nothing decided WHY he set it or
    /// what finding it did to him. Same act, same gate (still <c>not exists(recorded)</c> / <c>not exists(evidence-found)</c>),
    /// same committed fact so the pivot is one-shot, same tags, same band. Planting splits into <c>watching</c> (he
    /// wants to see her) and <c>proving</c> (he is gathering what he will need); finding splits into <c>humiliated</c>
    /// (it is a wound he keeps) and <c>glad</c> (compersion: he is glad for her, and it is not a wound at all).
    /// </summary>
    private static readonly IReadOnlyList<RegisterSpec> CameraPlantRegisterSpecs =
    [
        new("watching",
            "He leaves it running, because he wants to see",
            "Creates a `recorded` fact in the watching register: he sets the camera because he wants to watch her, and "
            + "the screen is the seat he would rather have in the room. His voyeurism and his thrill are the reason.",
            "clamp(6 + 22 * (agent(husband).disposition.voyeurism / 100)"
                + " + 14 * (agent(husband).affect.thrill / 100), 0, 36)",
            "add(agent(husband).affect.arousal, 2)",
            "The register is watching: he sets it because he wants to see her — show him thinking about the angle, the "
            + "light, what it will catch, and his own body answering the thought. The recording is not evidence yet; it "
            + "is a way of being in the room without being in it."),

        new("proving",
            "He leaves it running, because he needs the proof",
            "Creates a `recorded` fact in the proving register: he sets the camera because he does not trust the answer "
            + "he would be given, and the recording is what he will be able to hold. His assertiveness and his tension "
            + "are the reason.",
            "clamp(6 + 22 * (agent(husband).disposition.assertiveness / 100)"
                + " + 14 * (agent(husband).affect.tension / 100), 0, 36)",
            "add(agent(husband).affect.tension, 2)",
            "The register is proving: he sets it because he will not be lied to — show the deliberation of it, the test "
            + "he is preparing, the way he checks that it is running before he leaves the room. The camera is the answer "
            + "he will be able to hold up, not a thing he wants to watch."),
    ];

    private static readonly IReadOnlyList<RegisterSpec> CameraFoundRegisterSpecs =
    [
        new("humiliated",
            "He watches it back, and it is a wound",
            "Surfaces the `recorded` fact in the humiliated register: he has the proof, and it is the thing that hurts "
            + "most. His humiliation and his tension are the reason the recording is a wound he keeps rather than a "
            + "weapon he uses.",
            "clamp(6 + 22 * (agent(husband).disposition.humiliation / 100)"
                + " + 14 * (agent(husband).affect.tension / 100), 0, 36)",
            "add(agent(husband).disposition.humiliation, 1)",
            "The register is humiliated: he watches it and it is a wound — the thing he cannot stop looking at, the "
            + "sound of her, the proof that he was right to be afraid. Show him watching it more than once and hating "
            + "himself for it. He has what he wanted; it is worse than not having it."),

        new("glad",
            "He watches it back, and he is glad for her",
            "Surfaces the `recorded` fact in the glad register: he has the proof, and what he feels is compersion — she "
            + "is beautiful in it, and he is not sorry it happened. His compersion and his arousal are the reason.",
            "clamp(6 + 22 * (agent(husband).disposition.compersion / 100)"
                + " + 14 * (agent(husband).affect.arousal / 100), 0, 36)",
            "add(agent(husband).disposition.compersion, 1)",
            "The register is glad: he watches it and what he feels is compersion — she is beautiful in it, she is "
            + "enjoying herself, and he is not sorry. Show the relief of a man who has found something and does not "
            + "hate it, and the arousal he is not going to explain to himself yet."),
    ];

    private static IReadOnlyList<ContentPackEntry> CameraPlantRegisters()
        => [.. CameraPlantRegisterSpecs.Select(register => CameraPlant(register))];

    private static IReadOnlyList<ContentPackEntry> CameraFoundRegisters()
        => [.. CameraFoundRegisterSpecs.Select(register => CameraFound(register))];

    /// <summary>One register of a recording beat: its id suffix, its reading, its contract sentence and its delta.</summary>
    private sealed record RegisterSpec(
        string Kind,
        string Title,
        string Description,
        string Interest,
        string Delta,
        string MustInclude);


    private static ContentPackEntry CameraPlant() => CameraPlant(null);

    private static ContentPackEntry CameraPlant(RegisterSpec? register)
    {
        var effects = new List<string>(CameraPlantEffects);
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
                // Bound but never rendered: the effects and the preconditions read `wife`/`other` (a recording is OF the
                // pair), and their prompts have no position here, so the pair's side cannot carry a word about the camera.
                new StoryletRole(Wife, "true", false, 1),
                new StoryletRole(Other, "true", false, 2),
            ],
            Preconditions:
                "present(husband)"
                + " and exists(fact('intimacy-step', {a: wife, b: other}))"
                + " and not exists(fact('recorded', {a: wife, b: other}))",
            Interest:
                register?.Interest
                ?? "clamp(10 + 12 * (agent(husband).affect.jealousy / 100) + 8 * (1 - agent(husband).disposition.discretion / 100), 0, 30)",
            Tags: ["content:frame", "agenda:watchful"],
            Checks: [],
            Effects: effects,
            Contract: new StoryletContract(
                [
                    register is null
                        ? CameraPlantClause
                        : CameraPlantClause + " " + register.MustInclude,
                ],
                [
                    "a discovery of the affair",
                    "a confession of the affair",
                    "either of them finding the camera",
                ],
                "Stop once it is running and he has stepped away from it.",
                []),
            Tempo: "tempo.steady",
            Duration: new MinuteRange(5, 15),
            Gap: new MinuteRange(0, 0),
            IntensityBand: new IntensityBand(1, 3),
            Cooldown: new StoryletCooldown(null, 8, new StoryletScope()),
            Milestones: [],
            ClosesBasins: null);

        return register is null
            ? Entry(
                "frame.camera.plant",
                "He leaves it running",
                "Creates a `recorded` fact: a standing proposition that outlives the moment and sees when nobody is in the room.",
                payload)
            : Entry(
                "frame.camera.plant." + register.Kind,
                register.Title,
                register.Description,
                payload);
    }

    private static ContentPackEntry CameraFound() => CameraFound(null);

    private static ContentPackEntry CameraFound(RegisterSpec? register)
    {
        var effects = new List<string>(CameraFoundEffects);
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
                new StoryletRole(Wife, "true", false, 1),
                new StoryletRole(Other, "true", false, 2),
            ],
            Preconditions:
                "present(husband)"
                + " and exists(fact('recorded', {a: wife, b: other}))"
                + " and not exists(fact('evidence-found', {a: husband, b: wife}))",
            Interest:
                register?.Interest
                ?? "clamp(12 + 16 * (agent(husband).affect.jealousy / 100), 0, 32)",
            Tags: ["content:frame", "agenda:watchful"],
            Checks: [],
            Effects: effects,
            Contract: new StoryletContract(
                [
                    register is null
                        ? CameraFoundClause
                        : CameraFoundClause + " " + register.MustInclude,
                ],
                [
                    "a discovery of the affair in front of anyone else",
                    "a confession of the affair",
                    "the recording being destroyed in this beat",
                ],
                "Stop once he has seen it and knows what he has.",
                []),
            Tempo: "tempo.steady",
            Duration: new MinuteRange(5, 20),
            Gap: new MinuteRange(0, 0),
            IntensityBand: new IntensityBand(1, 3),
            Cooldown: new StoryletCooldown(null, 6, new StoryletScope()),
            Milestones: [],
            ClosesBasins: null);

        return register is null
            ? Entry(
                "frame.camera.found",
                "He watches it back",
                "Surfaces the `recorded` fact's consequence: the recording is found and an `evidence-found` at observed "
                + "confidence is the lever.",
                payload)
            : Entry(
                "frame.camera.found." + register.Kind,
                register.Title,
                register.Description,
                payload);
    }

    // ── builders ─────────────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// A watcher beat: initiator the husband, and ONLY he renders. The pair are bound (their roles feed the effects and
    /// the CEL) but never render, so their prompts cannot carry his contract.
    /// </summary>
    private static Storylet Watcher(
        string title,
        string gate,
        string interest,
        IReadOnlyList<string> effects,
        string mustInclude,
        string stopCondition)
        => new(
            Initiator: new StoryletInitiator(Husband, null),
            Intention: new StoryletIntention(
                "agent(husband).affect.tension >= 0",
                "agent(husband).affect.tension"),
            Roles:
            [
                new StoryletRole(Husband, "true", true, 0),
                new StoryletRole(Wife, "true", false, 1),
                new StoryletRole(Other, "true", false, 2),
            ],
            Preconditions: gate + " and " + WatcherConcealed,
            Interest: interest,
            Tags: ["content:watch", "agenda:watchful"],
            Checks: [],
            Effects: effects,
            Contract: new StoryletContract([mustInclude], Prohibitions, stopCondition, []),
            Tempo: "tempo.steady",
            Duration: new MinuteRange(5, 15),
            Gap: new MinuteRange(0, 0),
            IntensityBand: new IntensityBand(1, 3),
            Cooldown: new StoryletCooldown(null, 3, new StoryletScope()),
            Milestones: [],
            ClosesBasins: null);

    private static ContentPackEntry Entry(string id, string title, string description, Storylet payload)
        => new(
            CatalogKinds.Storylet,
            id,
            "Global",
            title,
            description,
            MigrationCommon.Source(
                new SourceItem("generated", "SCENE-FRAMING-DESIGN.md", "F.4 S4 " + id)),
            MigrationCommon.Serialize(payload));
}
