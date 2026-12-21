using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// CP-5 (G): the ten party world events (CONTENT-S2 section 3.3). Each is a World-initiated storylet keyed to the world
/// clock â€” never to a turn count â€” so the schedule advances by time rather than by script. `world.arrival` is the
/// opening storylet the scenario setup names.
/// <para>
/// PUBLIC-FACADE-ACTS (2026-11-23) adds an eleventh: <c>world.at-the-table</c>, the beat that seats the wife, the other
/// man and the husband at one table and records it. It exists because CEL cannot read a place's declaration: a location's
/// <c>surfaces</c> (the pack's <c>["floor","seat","table","wall"]</c>) live in the ScenarioSetup payload and are consumed
/// by the scene/brief side, while the only location member a CEL expression can read is <c>location(agent).privacy</c>
/// (see <c>CelEvaluator.EvaluatePath</c>). The pack's own precedent for furniture is therefore a FACT whose prose names
/// it — <c>cover(kind: 'table')</c> in <see cref="ConcealmentStoryletConverter"/>, which documents the same gap — and the
/// precedent for a staged world moment is <c>scene-beat</c>. This beat writes both: the canonical <see cref="AtTableFactType"/>
/// fact the public-facade acts gate on, and the ordinary <c>scene-beat</c> trace.
/// <para>
/// UNDER-HIS-NOSE (2026-11-23): its predecessor is the ARENA model's <c>gathered</c> fact, not the ordered evening's
/// <c>world.gather</c> scene-beat. The concurrency slice made the arrival (<c>world.join-the-party</c>) and the
/// gather-back (<c>world.gather-back</c>) the beats that put the three in one room, so the table hangs off the state the
/// arena model actually writes.
/// </para>
/// </summary>
public static class WorldStoryletConverter
{
    private const string Background = "background";

    /// <summary>
    /// "The wife, the other man and the husband are at one table." The table affordance the facade mode needs, as a fact,
    /// because a location's surfaces are not readable from CEL. `a` is the wife, `b` the other man, `c` the husband.
    /// </summary>
    internal const string AtTableFactType = "at-table";

    private sealed record WorldSpec(
        string Id,
        string Title,
        string Description,
        string Preconditions,
        IReadOnlyList<string> Effects,
        string Tempo,
        int IntensityMax,
        string Interest = "6",
        IReadOnlyList<StoryletRole>? Roles = null,
        IReadOnlyList<string>? Predecessors = null,
        /// <summary>
        /// TABLEAU-REACH (2026-11-23): the place affordance the beat needs (a scenario location's <c>surfaces</c> name).
        /// The engine checks it in the placement pass and reports <c>surface:&lt;name&gt;</c>; see the class doc on why
        /// this cannot be a CEL predicate.
        /// </summary>
        string? RequiresSurface = null,
        /// <summary>
        /// STEP 10: this world beat is the night CLOSING, so a multi-day span closes the day on it and the sleep carries
        /// the clock to the next day's start. Declared content (the storylet payload's <c>dayEnd</c>), never an id match
        /// in the engine.
        /// </summary>
        bool DayEnds = false);

    /// <summary>
    /// The world beats are an ordered evening, so each records the scene it played (<c>scene-beat</c>) and the next beat
    /// names the predecessor it follows. The gate is a FACT about what has happened, never a step or turn count (A-40);
    /// every predecessor is named so a skipped beat does not strand the ones after it, and a beat stays clock-keyed.
    /// </summary>
    private static readonly IReadOnlyList<WorldSpec> Specs =
    [
        new("world.arrival", "Guests arrive",
            "The first people arrive, drinks already in hand.",
            "true", [], "tempo.steady", 2),
        new("world.drinks-flow", "The drinks keep coming",
            "Glasses are refilled; the group gets louder and warmer.",
            "world.clock.minute >= 30", ["fact('drink-taken', {a: background}, channel: 'Public')"], "tempo.steady", 2,
            Predecessors: ["world.arrival", "ambient.more-guests"]),
        // §11.1: the director arranges situations. The cast starts apart and something has to draw them together, or the
        // private scenes never have both people in the room - which is what made the escalation ladder shut. move_to
        // gathers them where the wife actually is instead of teleporting everyone to a hardcoded room that may not be
        // the scene the evening has settled into.
        new("world.gather", "The party draws together",
            "The group draws together: everyone finds their way to where the wife is standing, and the "
            + "gathering contracts around her.",
            "world.clock.minute >= 40",
            [
                "move_to('other', 'wife')",
                "move_to('husband', 'wife')",
            ],
            "tempo.steady", 2, "10",
            [
                new StoryletRole("wife", "true", false, 0),
                new StoryletRole("husband", "true", false, 1),
                new StoryletRole("other", "true", false, 2),
            ]),
        new("world.games-start", "The games start",
            "Someone clears a table and a game begins, with stakes that are mostly social.",
            "world.clock.minute >= 60", ["fact('game-played', {a: background}, channel: 'Public')"], "tempo.steady", 3,
            Predecessors: ["world.drinks-flow", "world.gather", "ambient.round"]),
        // PUBLIC-FACADE-ACTS (2026-11-23): the tableau beat. world.gather puts the three in one room; this beat seats them
        // at the table in it, which is the physical arrangement the concealed-in-plain-sight mode needs (husband within
        // conversational range, her hand below the table where he cannot see it).
        // UNDER-HIS-NOSE (2026-11-23): the predecessor is the ARENA model's `gathered` fact (written by
        // world.join-the-party and world.gather-back), not the retired ordered evening's `world.gather` scene-beat. The
        // arena arrival is the night's actual gather, so a default party night can reach the table; a table that required
        // world.gather would depend on a beat the arena model does not play.
        // TABLEAU-REACH (2026-11-23): the 60-minute clock clause is GONE. Measured: the facade ignited as the dominant at
        // step 3 (clock 00:30) and then had no act for thirty beats, because the only route to `at-table` was a clock gate
        // the night had not reached. A party night has a table at 00:30; the beat now needs the arena's `gathered` fact
        // and a place that DECLARES the table surface (living-room, game-room). The surface is the scenario's own
        // affordance data, so a scenario without a table room simply cannot host the beat (journaled `surface:table`).
        new("world.at-the-table", "The three of them end up at the table",
            "Someone clears a space at the table and the three of them settle into it: the husband beside his wife, the "
            + "other man across from her, glasses down and the game going on around them.",
            "present(wife) and present(other) and present(husband)"
            + " and together(wife, husband) and together(wife, other)"
            + " and exists(fact('gathered', {a: wife, b: other, c: husband}))",
            ["fact('at-table', {a: wife, b: other, c: husband}, channel: 'Public')"],
            "tempo.steady", 2, "10",
            [
                new StoryletRole("wife", "true", false, 0),
                new StoryletRole("other", "true", false, 1),
                new StoryletRole("husband", "true", false, 2),
            ],
            RequiresSurface: "table"),
        new("world.hot-tub-opens", "The water is open",
            "The water is opened for the night, steam rising into the air.",
            "world.clock.minute >= 120", [], "tempo.steady", 4,
            Predecessors: ["world.games-start", "world.gather", "ambient.table-game"]),
        new("world.someone-leaves-the-room", "Someone slips away",
            "Someone steps out and the room notices the gap.",
            "world.clock.minute >= 180", ["fact('stepped-out', {a: background}, channel: 'Public')"], "tempo.steady", 3,
            Predecessors: ["world.hot-tub-opens", "ambient.music"]),
        new("world.interruption", "An interruption",
            "A knock, a dropped glass, a joke that lands badly - something breaks the moment.",
            "world.clock.minute >= 240", [], "tempo.linger", 3,
            Predecessors: ["world.someone-leaves-the-room", "world.arrival"]),
        new("world.guests-thin-out", "The guests thin out",
            "People start making their excuses; the gathering is visibly ending.",
            "world.clock.minute >= 360", [], "tempo.push", 3,
            Predecessors: ["world.interruption", "world.someone-leaves-the-room"]),
        new("world.bedtime", "Bedtime",
            "The last people leave or are shown to their rooms.",
            "world.clock.minute >= 480", [], "tempo.push", 3,
            Predecessors: ["world.guests-thin-out", "world.interruption"],
            // STEP 10: the night closes here. In a multi-day span this beat ends the day; in the Party's single night the
            // declaration is inert (there is no second chapter to open).
            DayEnds: true),
        new("world.overnight", "The house at night",
            "The house settles; whatever happens now happens in the dark.",
            "world.clock.minute >= 600", [], "tempo.push", 5,
            Predecessors: ["world.bedtime", "world.guests-thin-out"]),
        new("world.morning", "The morning after",
            "Grey light, coffee, and everyone deciding how to behave about the night before.",
            "world.clock.minute >= 780", [], "tempo.push", 3,
            Predecessors: ["world.overnight", "world.bedtime", "campground.world.night"]),
    ];

    public static async Task<IReadOnlyList<ContentPackEntry>> ConvertAsync(SqliteConnection connection, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(connection);
        await Task.Yield();

        var entries = new List<ContentPackEntry>(Specs.Count + 1)
        {
            AtTableFactTypeEntry(),
        };
        foreach (var spec in Specs)
        {
            entries.Add(Storylet(spec));
        }

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    /// <summary>
    /// The table affordance as a fact type: "the three are at one table". Never extracted — it is written by
    /// <c>world.at-the-table</c> on the Public channel, and it is what a CEL precondition can read instead of the
    /// location's <c>surfaces</c> (which CEL cannot see).
    /// </summary>
    private static ContentPackEntry AtTableFactTypeEntry() =>
        new(
            CatalogKinds.FactType,
            AtTableFactType,
            "Global",
            "The three of them at one table",
            "The wife, the other man and her husband are at one table: the husband beside his wife, the other man across "
            + "from her, glasses down and the room carrying on around them. `a` is the wife, `b` the other man, `c` the "
            + "husband.",
            MigrationCommon.Source(new SourceItem(
                "generated",
                "PUBLIC-FACADE-ACTS (2026-11-23)",
                "the table affordance a CEL precondition can read (a location's surfaces are payload metadata, not CEL)")),
            MigrationCommon.Serialize(new FactType(
                FactCategory.Texture,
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
                ExtractionHint: "Never extracted. world.at-the-table writes it on the Public channel: the tableau the "
                    + "public-facade concealed acts read.",
                PresenceEffect: null)));

    private static string Preconditions(WorldSpec spec)
    {
        if (spec.Predecessors is not { Count: > 0 } predecessors)
        {
            return spec.Preconditions;
        }

        var any = string.Join(
            " or ",
            predecessors.Select(code => $"exists(fact('scene-beat', {{code: '{code}'}}))"));
        return spec.Preconditions + " and (" + any + ")";
    }

    private static ContentPackEntry Storylet(WorldSpec spec)
    {
        var preconditions = Preconditions(spec);
        var effects = new List<string>(spec.Effects)
        {
            // The scene itself is the beat's lasting trace: public to the room, and named by its storylet id so a
            // predecessor can be required without a counter.
            $"fact('scene-beat', {{code: '{spec.Id}'}}, channel: 'Public')",
        };

        var payload = new Storylet(
            Initiator: new StoryletInitiator(null, true),
            Duration: new MinuteRange(10, 20),
            Gap: new MinuteRange(0, 0),
            Intention: null,
            // A world storylet can bind the principal roles too: the gather beat moves the wife, her husband and the
            // other man, so its effect needs them bound to real agents (the scene the director is arranging).
            Roles: spec.Roles is { } declared ? declared : [new StoryletRole(Background, "true", false, 0)],
            Preconditions: preconditions,
            Interest: spec.Interest,
            Tags: ["content:world"],
            Checks: [],
            Effects: effects,
            Contract: new StoryletContract([spec.Description], AgendaStoryletConverter.BeatProhibitionsForWorld, "Stop when the moment has passed.", []),
            Tempo: spec.Tempo,
            IntensityBand: new IntensityBand(1, spec.IntensityMax),
            Cooldown: new StoryletCooldown(null, 1, new StoryletScope()),
            Milestones: [],
            ClosesBasins: null,
            RequiresSurface: spec.RequiresSurface,
            // STEP 10: the day-end declaration is `true` on the night-closing beat and absent everywhere else, so no other
            // world storylet's payload changes.
            DayEnd: spec.DayEnds ? true : null);

        return new ContentPackEntry(
            CatalogKinds.Storylet,
            spec.Id,
            "Global",
            spec.Title,
            spec.Description,
            MigrationCommon.Source(new SourceItem("generated", "CONTENT-S2.md", "section 3.3 " + spec.Id)),
            MigrationCommon.Serialize(payload));
    }
}
