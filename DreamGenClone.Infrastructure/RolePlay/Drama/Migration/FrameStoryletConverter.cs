using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// S3 (SCENE-FRAMING DESIGN E.3, F.3): the <c>frame.*</c> family — eight beats that CHANGE the scene frame while a scene
/// is being played. Before this family the three dyad dimensions had no writer, so a window could not shrink mid-scene
/// and a cover could not fail; the frame was a snapshot taken at the opening beat. Each beat here writes the dimension
/// AND (for cover and window) the fact that records why, and each carries a contract clause so the writer stages exactly
/// the change the state took.
/// <list type="number">
/// <item><c>frame.cover.take</c> — they get under one cover: <c>dyad.concealment</c> 50 (partly), a <c>cover</c> fact
/// (<c>table</c>) and a <c>cover-change</c> <c>{to: table, how: taken}</c>.</item>
/// <item><c>frame.cover.fail</c> — the cover comes away at the worst moment: concealment 10 (exposed), <c>cover</c>
/// <c>none</c>, <c>cover-change</c> <c>{to: none, how: failed}</c>, tension up. The scene does NOT close: the risk is
/// raised and the boundary still closes only on <c>discovered</c> (S1b-3 / SCENE-FRAMING D.10).</item>
/// <item><c>frame.noise.quieter</c> — they go quiet / move off the creaking boards: noise down 35.</item>
/// <item><c>frame.noise.louder</c> — someone turns the music up: noise up 35.</item>
/// <item><c>frame.window.shrinks.phone</c> — a phone buzzes with a message from the husband: opportunity to 15 (brief),
/// <c>opportunity-change</c> <c>{to: brief, why: phone-message}</c>.</item>
/// <item><c>frame.window.opens.last-guest</c> — the last guest leaves: opportunity to 85 (open),
/// <c>opportunity-change</c> <c>{to: open, why: last-guest-left}</c>.</item>
/// <item><c>frame.window.shrinks.approach</c> — someone starts toward the room: opportunity to at most 20 (brief),
/// <c>opportunity-change</c> <c>{to: brief, why: approach}</c>.</item>
/// <item><c>frame.window.ends.lock</c> — a key turns in the lock: opportunity to 5 (brief, at its edge), tension up,
/// <c>opportunity-change</c> <c>{to: brief, why: lock-turned}</c>.</item>
/// </list>
/// <para>
/// <b>Why world-initiated with pair roles.</b> These are not things the wife chooses; the room does them to the pair. A
/// <c>World</c> initiator has no intention to satisfy, and the selector still binds the declared roles, so the effects
/// can read and write <c>dyad(wife, other)</c> and the beat is staged where the first bound agent is — the scene's own
/// place (ARCHITECTURE-V2 section 16.1 rule 1). The alternative (a wife-initiated beat) would tell the writer she chose
/// her husband's text message.
/// </para>
/// <para>
/// <b>Why the gate is state, not the calendar.</b> Every beat is gated on the state it changes: cover.take only from
/// exposed, cover.fail only from covered, the shrink beats only from a window wider than brief, the opening beat only
/// from a window narrower than open. That is what stops the family repeating itself, and it is the S1b limitation 3 fix
/// (a cover could be re-taken because CEL could not say "the newest cover fact is not none") applied to the dimension.
/// </para>
/// </summary>
public static class FrameStoryletConverter
{
    private const string Wife = "wife";
    private const string Other = "other";

    /// <summary>The cover key a pair-cover beat records. It matches the <c>frame-covers</c> vocabulary.</summary>
    internal const string CoverKind = "table";

    /// <summary>The prohibitions every frame beat carries: the change is the beat, not a discovery or a confession.</summary>
    private static readonly IReadOnlyList<string> Prohibitions =
    [
        "a discovery of the affair",
        "a confession of the affair",
        "a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)",
        "another character touching either of them",
    ];

    /// <summary>
    /// The pair are together inside THEIR open scene. The open test is the boundary's own pair-scoped guard (opens minus
    /// closes), so a window event cannot fire after the scene it belongs to has closed.
    /// </summary>
    private const string InOpenScene =
        "present(wife) and present(other) and together(wife, other)"
        + " and count(fact('scene-open', {a: wife, b: other})) > count(fact('scene-close', {a: wife, b: other}))";

    public static IReadOnlyList<ContentPackEntry> Convert()
    {
        var entries = new List<ContentPackEntry>(10)
        {
            CoverTake(),
            CoverFail(),
            NoiseQuieter(),
            NoiseLouder(),
            WindowShrinksPhone(),
            WindowOpensLastGuest(),
            WindowShrinksApproach(),
            WindowEndsLock(),
        };
        // EROTIC-ARC PHASE 3 (2026-12-02): the cover failure's two opposed registers — same event, same gate, same
        // state writes, priced on what the exposure DOES to her instead of on the cover she just lost.
        entries.AddRange(CoverFailRegisters());

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    // ── 1-2: cover ──────────────────────────────────────────────────────────────────────────────────────────

    private static ContentPackEntry CoverTake()
    {
        var payload = Storylet(
            "Get out of sight together",
            InOpenScene
                + " and dyad(wife, other).concealment <= 33"
                + " and (not unobservable(wife, other) or location(wife).privacy <= 45)",
            // Interest rises as the pair get more exposed: the beat is worth drawing when there is something to hide from.
            "clamp(6 + 14 * (1 - location(wife).privacy / 100) + 12 * ((100 - dyad(wife, other).concealment) / 100), 0, 40)",
            [
                $"fact('cover', {{a: wife, b: other, kind: '{CoverKind}'}}, channel: 'Private')",
                // S4b: the cover-CHANGE is the room-visible event; the cover fact stays Private, so a concealed watcher
                // sees them go under it and still cannot see them under it.
                "fact('cover-change', {a: wife, b: other, to: 'table', how: 'taken', scene: world.scene.number}, channel: 'Public')",
                "set(dyad(wife, other).concealment, 50)",
                "add(agent(wife).affect.thrill, 6)",
                "add(agent(other).affect.thrill, 4)",
                "add(agent(wife).affect.tension, 2)",
            ],
            "They get out of sight together: name the cover they put between themselves and the room — a table, a "
            + "counter, a coat over a lap, the dark at the edge of it — and show the moment the room stops being able to "
            + "see them. Whoever else is there stays on the page, unaware.",
            "Stop once they are hidden and the room has gone on without noticing.",
            "A pair who can be seen get under one cover.");
        return Entry("frame.cover.take", "Take cover", payload);
    }

    /// <summary>The cover-failure's own state writes: the same for the base and for every register of it.</summary>
    private static readonly IReadOnlyList<string> CoverFailEffects =
    [
        "fact('cover', {a: wife, b: other, kind: 'none'}, channel: 'Private')",
        "fact('cover-change', {a: wife, b: other, to: 'none', how: 'failed', scene: world.scene.number}, channel: 'Public')",
        "set(dyad(wife, other).concealment, 10)",
        "add(agent(wife).affect.tension, 8)",
        "add(agent(other).affect.tension, 6)",
        "add(agent(wife).affect.thrill, 4)",
    ];

    /// <summary>The cover-failure's gate: the pair in their open scene, and covered enough to lose the cover.</summary>
    private const string CoverFailGate = InOpenScene + " and dyad(wife, other).concealment >= 34";

    private const string CoverFailClause =
        "The cover fails at the worst moment: a movement, a sound, a hand where it should not be, and whatever was "
        + "between them and the room is gone. Show the instant of exposure and who, if anyone, was looking — and the "
        + "pair carrying on with the risk now on them.";

    private const string CoverFailStop =
        "Stop when the cover has slipped and the moment of being seen (or nearly seen) has passed; the encounter "
        + "does not end here.";

    /// <summary>
    /// EROTIC-ARC PHASE 3 (2026-12-02, EROTIC-ARC-PLAN §8 D2): the two opposed registers of <c>frame.cover.fail</c>.
    /// The base is priced on the cover the pair are about to lose (<c>dyad.concealment</c>) and on her tension — the
    /// event's own numbers — so her character never decided what the exposure DID to her. Same event, same gate, same
    /// committed <c>cover: none</c> / <c>cover-change</c> writes, same band and tags; only the reading and one state
    /// delta differ. <c>mortified</c> is the exposure as shame (guilt + conscience); <c>giddy</c> is the exposure as
    /// charge (arousal + exhibitionism).
    /// </summary>
    private static readonly IReadOnlyList<CoverRegister> CoverFailRegisterSpecs =
    [
        new("mortified",
            "The cover comes away, and she could die of it",
            "The cover fails at the worst moment and the exposure goes through her as shame. The mortified register: "
            + "her guilt and her conscience are the reason the instant of being seen is unbearable, and she is still "
            + "apologising for it with her hands while the pair carry on.",
            "clamp(6 + 22 * (agent(wife).affect.guilt / 100)"
                + " + 14 * (agent(wife).disposition.conscience / 100), 0, 40)",
            "add(agent(wife).affect.guilt, 1)",
            "The register is mortified: the exposure lands as shame — her first thought is what she looks like, and "
            + "the heat in her face is not only the room's. Show her hands trying to cover what cannot be covered and "
            + "her eyes going to the door. The risk is on them and she is the one who feels it."),

        new("giddy",
            "The cover comes away, and she laughs",
            "The cover fails at the worst moment and the exposure goes through her as a charge. The giddy register: "
            + "her arousal and her exhibitionism are the reason the instant of being seen is the best part of the "
            + "night, and she is already moving again before the risk has passed.",
            "clamp(6 + 22 * (agent(wife).affect.arousal / 100)"
                + " + 14 * (agent(wife).disposition.exhibitionism / 100), 0, 40)",
            "add(agent(wife).affect.arousal, 1)",
            "The register is giddy: the exposure lands as a charge — the laugh that gets away from her, the look she "
            + "gives the room, the way being nearly caught makes her want him more. Show the risk raising her rather "
            + "than frightening her, and the pair carrying on because she has not stopped."),
    ];

    private static IReadOnlyList<ContentPackEntry> CoverFailRegisters()
    {
        var entries = new List<ContentPackEntry>(CoverFailRegisterSpecs.Count);
        foreach (var register in CoverFailRegisterSpecs)
        {
            entries.Add(CoverFailEntry("frame.cover.fail." + register.Kind, register.Title, register));
        }

        return entries;
    }

    private static ContentPackEntry CoverFail()
        => CoverFailEntry("frame.cover.fail", "The cover comes away", null);

    /// <summary>The cover-failure beat, base or one register of it: the register swaps the reading and adds its delta.</summary>
    private static ContentPackEntry CoverFailEntry(string id, string title, CoverRegister? register)
    {
        var effects = new List<string>(CoverFailEffects);
        if (register is not null)
        {
            effects.Add(register.Delta);
        }

        var payload = Storylet(
            title,
            CoverFailGate,
            register?.Interest
                ?? "clamp(10 + 12 * (dyad(wife, other).concealment / 100) + 8 * (agent(wife).affect.tension / 100), 0, 40)",
            effects,
            register is null ? CoverFailClause : CoverFailClause + " " + register.MustInclude,
            CoverFailStop,
            register?.Description ?? "The pair's cover comes away while they are exposed.");
        return Entry(id, title, payload, register?.Description);
    }

    /// <summary>One register of the cover failure: its id suffix, its reading, its contract sentence and its delta.</summary>
    private sealed record CoverRegister(
        string Kind,
        string Title,
        string Description,
        string Interest,
        string Delta,
        string MustInclude);

    // ── 3-4: noise ──────────────────────────────────────────────────────────────────────────────────────────

    private static ContentPackEntry NoiseQuieter()
    {
        var payload = Storylet(
            "Go quiet",
            InOpenScene + " and dyad(wife, other).noise >= 34",
            "clamp(4 + 10 * (dyad(wife, other).noise / 100), 0, 24)",
            [
                "set(dyad(wife, other).noise, max(0, dyad(wife, other).noise - 35))",
                "add(agent(wife).affect.tension, 2)",
            ],
            "The noise drops: they go still, muffle a sound, move off the creaking boards — show the room getting "
            + "quieter around them and the listening that follows.",
            "Stop when the quiet has settled and they have listened.",
            "The pair make less noise: they still themselves or move somewhere quieter.");
        return Entry("frame.noise.quieter", "Go quiet", payload);
    }

    private static ContentPackEntry NoiseLouder()
    {
        var payload = Storylet(
            "The music goes up",
            InOpenScene + " and dyad(wife, other).noise <= 75",
            "12",
            [
                "set(dyad(wife, other).noise, min(100, dyad(wife, other).noise + 35))",
                "add(agent(wife).affect.arousal, 2)",
            ],
            "Someone turns the music up: the room gets louder, a speaker is moved, the party's noise rises — and the "
            + "sound of the two of them disappears inside it. Name the new cover of noise.",
            "Stop once the room is louder and they have noticed it.",
            "Someone turns the music up while the pair are being quiet.");
        return Entry("frame.noise.louder", "The music goes up", payload);
    }

    // ── 5-8: the window ─────────────────────────────────────────────────────────────────────────────────────

    private static ContentPackEntry WindowShrinksPhone()
    {
        var payload = WindowStorylet(
            "A message from her husband",
            "dyad(wife, other).opportunity > 24",
            "clamp(8 + 14 * (dyad(wife, other).opportunity / 100), 0, 36)",
            [
                "set(dyad(wife, other).opportunity, 15)",
                "fact('opportunity-change', {a: wife, b: other, to: 'brief', why: 'phone-message', scene: world.scene.number}, channel: 'Private')",
                "add(agent(wife).affect.tension, 6)",
            ],
            "A phone lights up with a message from her husband: she reads it, and the time they thought they had is "
            + "gone. Show the message's effect, not a clock.",
            "Stop when the window has closed to minutes and they both know it.",
            "A phone buzzes with a message from the husband: the window shrinks.");
        return Entry("frame.window.shrinks.phone", "A message from her husband", payload);
    }

    private static ContentPackEntry WindowOpensLastGuest()
    {
        var payload = WindowStorylet(
            "The last guest leaves",
            "dyad(wife, other).opportunity < 80",
            "clamp(6 + 10 * ((100 - dyad(wife, other).opportunity) / 100), 0, 24)",
            [
                "set(dyad(wife, other).opportunity, 85)",
                "fact('opportunity-change', {a: wife, b: other, to: 'open', why: 'last-guest-left', scene: world.scene.number}, channel: 'Private')",
                "add(agent(wife).affect.tension, -2)",
            ],
            "The last guest leaves: a door closes, the party's noise drops, a car starts — and the house is suddenly "
            + "theirs. Show the room emptying and the two of them realising they have time.",
            "Stop when the house has gone quiet around them.",
            "The last guest leaves: the window opens.");
        return Entry("frame.window.opens.last-guest", "The last guest leaves", payload);
    }

    private static ContentPackEntry WindowShrinksApproach()
    {
        var payload = WindowStorylet(
            "Someone starts toward the room",
            "dyad(wife, other).opportunity > 24",
            "clamp(8 + 16 * (dyad(wife, other).opportunity / 100), 0, 40)",
            [
                "set(dyad(wife, other).opportunity, min(dyad(wife, other).opportunity, 20))",
                "fact('opportunity-change', {a: wife, b: other, to: 'brief', why: 'approach', scene: world.scene.number}, channel: 'Private')",
                "add(agent(wife).affect.tension, 5)",
            ],
            "Someone starts toward the room: a footstep in the hall, a chair pushed back, a door opening somewhere — "
            + "show the two of them hearing it and the window closing.",
            "Stop when the approach has been heard and the window is minutes.",
            "Someone starts toward the room: the window narrows.");
        return Entry("frame.window.shrinks.approach", "Someone starts toward the room", payload);
    }

    private static ContentPackEntry WindowEndsLock()
    {
        var payload = WindowStorylet(
            "A key turns in the lock",
            "dyad(wife, other).opportunity > 24",
            "clamp(6 + 12 * (dyad(wife, other).opportunity / 100), 0, 32)",
            [
                "set(dyad(wife, other).opportunity, 5)",
                "fact('opportunity-change', {a: wife, b: other, to: 'brief', why: 'lock-turned', scene: world.scene.number}, channel: 'Private')",
                "add(agent(wife).affect.tension, 8)",
                "add(agent(other).affect.tension, 6)",
            ],
            "A key turns in the lock: the window they had is gone and whoever it is, is at the door. Show the sound, the "
            + "pair's stillness, and what they do in the seconds it leaves them — do not stage an entrance the beat has "
            + "not made.",
            "Stop at the door, before anyone comes through it.",
            "A key turns in the lock: the window ends at the edge of brief.");
        return Entry("frame.window.ends.lock", "A key turns in the lock", payload);
    }

    // ── Builders ────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>A window beat: same shape as a cover beat, with the frame tag the analyser groups by.</summary>
    private static Storylet WindowStorylet(
        string title,
        string stateGate,
        string interest,
        IReadOnlyList<string> effects,
        string mustInclude,
        string stopCondition,
        string description)
        => Storylet(title, InOpenScene + " and " + stateGate, interest, effects, mustInclude, stopCondition, description);

    private static Storylet Storylet(
        string title,
        string preconditions,
        string interest,
        IReadOnlyList<string> effects,
        string mustInclude,
        string stopCondition,
        string description)
        => new(
            Initiator: new StoryletInitiator(null, World: true),
            Intention: null,
            Roles:
            [
                new StoryletRole(Wife, "true", true, 0),
                new StoryletRole(Other, "true", true, 1),
            ],
            Preconditions: preconditions,
            Interest: interest,
            Tags: ["content:frame", "agenda:frame"],
            Checks: [],
            Effects: effects,
            Contract: new StoryletContract([mustInclude], Prohibitions, stopCondition, []),
            Tempo: "tempo.steady",
            Duration: new MinuteRange(5, 15),
            Gap: new MinuteRange(0, 0),
            IntensityBand: new IntensityBand(1, 3),
            Cooldown: new StoryletCooldown(null, 2, new StoryletScope()),
            Milestones: [],
            ClosesBasins: null,
            // S3: the frame change is staged through the PAIR, even when the event is the room's (the last guest, the
            // music). Marking the beat exclusivePair puts "in this beat the two are X and Y" and the bystander rule on
            // every position's contract, which is what stops the writer handing the beat to whoever else is in the room
            // — the measured S3 cover-failure render had the prose follow the husband into the room instead of the pair
            // losing their cover.
            ExclusivePair: true);

    private static ContentPackEntry Entry(string id, string title, Storylet payload, string? description = null)
        => new(
            CatalogKinds.Storylet,
            id,
            "Global",
            title,
            description ?? $"S3 frame beat: {title}. {DescriptionOf(id)}",
            MigrationCommon.Source(
                new SourceItem("generated", "SCENE-FRAMING-DESIGN.md", "E.3 frame.* (S3) " + id)),
            MigrationCommon.Serialize(payload));

    private static string DescriptionOf(string id) => id switch
    {
        "frame.cover.take" => "The pair get under one cover; dyad.concealment rises and a cover-change records it.",
        "frame.cover.fail" => "The cover comes away; dyad.concealment falls, tension rises, a cover-change records it.",
        "frame.noise.quieter" => "The pair's noise drops (dyad.noise), making them harder to hear.",
        "frame.noise.louder" => "The room's noise rises (dyad.noise), hiding the pair's own sound.",
        "frame.window.shrinks.phone" => "A message from the husband shrinks the window (dyad.opportunity).",
        "frame.window.opens.last-guest" => "The last guest leaves and the window opens (dyad.opportunity).",
        "frame.window.shrinks.approach" => "Someone starts toward the room and the window narrows (dyad.opportunity).",
        "frame.window.ends.lock" => "A key turns and the window ends (dyad.opportunity).",
        _ => id,
    };
}
