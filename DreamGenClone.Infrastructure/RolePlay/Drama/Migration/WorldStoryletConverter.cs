using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// CP-5 (G): the ten party world events (CONTENT-S2 section 3.3). Each is a World-initiated storylet keyed to the world
/// clock â€” never to a turn count â€” so the schedule advances by time rather than by script. `world.arrival` is the
/// opening storylet the scenario setup names.
/// </summary>
public static class WorldStoryletConverter
{
    private const string Background = "background";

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
        IReadOnlyList<string>? Predecessors = null);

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
            Predecessors: ["world.guests-thin-out", "world.interruption"]),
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

        var entries = new List<ContentPackEntry>(Specs.Count);
        foreach (var spec in Specs)
        {
            entries.Add(Storylet(spec));
        }

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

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
            ClosesBasins: null);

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
