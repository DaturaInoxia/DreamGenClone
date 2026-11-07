using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// CP-5 (G): the ten party world events (CONTENT-S2 section 3.3). Each is a World-initiated storylet keyed to the world
/// clock — never to a turn count — so the schedule advances by time rather than by script. `world.arrival` is the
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
        int IntensityMax);

    private static readonly IReadOnlyList<WorldSpec> Specs =
    [
        new("world.arrival", "Guests arrive",
            "The first guests come in from the evening heat, drinks already in hand.",
            "true", [], "tempo.steady", 2),
        new("world.drinks-flow", "The drinks keep coming",
            "Glasses are refilled; the room gets louder and warmer.",
            "world.clock.minute >= 30", ["fact('drink-taken', {a: Background}, channel: 'Public')"], "tempo.steady", 2),
        new("world.games-start", "The games start",
            "Someone clears a table and the games begin, with stakes that are mostly social.",
            "world.clock.minute >= 60", ["fact('game-played', {a: Background}, channel: 'Public')"], "tempo.steady", 3),
        new("world.hot-tub-opens", "The hot tub opens",
            "The cover comes off and the water starts steaming into the night air.",
            "world.clock.minute >= 120", [], "tempo.steady", 4),
        new("world.someone-leaves-the-room", "Someone slips away",
            "One of the guests steps out and the room notices the gap.",
            "world.clock.minute >= 180", ["fact('stepped-out', {a: Background}, channel: 'Public')"], "tempo.steady", 3),
        new("world.interruption", "An interruption",
            "A knock, a dropped glass, a joke that lands badly - something breaks the moment.",
            "world.clock.minute >= 240", [], "tempo.linger", 3),
        new("world.guests-thin-out", "The guests thin out",
            "People start making their excuses; the party is visibly ending.",
            "world.clock.minute >= 360", [], "tempo.push", 3),
        new("world.bedtime", "Bedtime",
            "The last guests leave or are shown to their rooms.",
            "world.clock.minute >= 480", [], "tempo.push", 3),
        new("world.overnight", "The house at night",
            "The house settles; whatever happens now happens in the dark.",
            "world.clock.minute >= 600", [], "tempo.push", 5),
        new("world.morning", "The morning after",
            "Grey light, coffee, and everyone deciding how to behave about the night before.",
            "world.clock.minute >= 780", [], "tempo.push", 3),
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

    private static ContentPackEntry Storylet(WorldSpec spec)
    {
        var payload = new Storylet(
            Initiator: new StoryletInitiator(null, true),
            Duration: new MinuteRange(10, 20),
            Gap: new MinuteRange(0, 0),
            Intention: null,
            Roles: [new StoryletRole(Background, "true", false, 0)],
            Preconditions: spec.Preconditions,
            Interest: "6",
            Tags: ["content:world"],
            Checks: [],
            Effects: spec.Effects,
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
