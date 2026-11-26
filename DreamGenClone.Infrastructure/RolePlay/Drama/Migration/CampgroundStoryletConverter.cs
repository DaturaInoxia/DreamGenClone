using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// Campground Intimacy's own texture: world events keyed to the stay's clock and an ambient floor, both scoped to the
/// scenario so the shared (setting-neutral) Party world and ambient beats do not appear at the campground and these do
/// not appear at the party.
/// <para>
/// They are texture, not story: they declare no checks, write no load-bearing facts and never advance an arc. The world
/// beats are keyed to elapsed story minutes; the ambient floor has no precondition and is only reached when nothing
/// better is eligible.
/// </para>
/// </summary>
public static class CampgroundStoryletConverter
{
    private const string Background = "background";
    private const string WorldTag = "content:world";
    private const string AmbientTag = "content:ambient";

    private sealed record WorldSpec(
        string Id,
        string Title,
        string Description,
        string Preconditions,
        int IntensityMax,
        string Interest = "6",
        IReadOnlyList<string>? Predecessors = null,
        /// <summary>
        /// STEP 10: this world beat is the campground's night CLOSING, so a multi-day span closes the day on it and the
        /// sleep carries the clock to the next day's start. Declared content, never an id match in the engine.
        /// </summary>
        bool DayEnds = false);

    private static readonly IReadOnlyList<WorldSpec> WorldSpecs =
    [
        new("campground.world.heat", "The heat settles",
            "By mid-morning the heat is a weight. The pines hold it, the gravel throws it back, and every door and window "
            + "in the trailers stands open to catch a breeze that does not come.",
            "world.clock.minute >= 60", 2),
        new("campground.world.chores", "Chores in the heat",
            "Water runs somewhere, a screen door bangs, and the small daily work of the place gets done slowly and in "
            + "the shade.",
            "world.clock.minute >= 180", 2, "5",
            ["campground.world.heat", "campground.ambient.pine-smoke"]),
        new("campground.world.swim", "The beach fills",
            "People drift down to the water in ones and twos, towels over their shoulders, and the beach becomes the "
            + "coolest place in the park.",
            "world.clock.minute >= 300", 3,
            Predecessors: ["campground.world.chores", "campground.ambient.cicadas", "campground.ambient.heat-haze"]),
        new("campground.world.meal", "A meal appears",
            "Something is cooking: smoke, coffee, a table cleared and chairs pulled up wherever there is shade.",
            "world.clock.minute >= 420", 2, "5",
            ["campground.world.swim", "campground.ambient.screen-door"]),
        new("campground.world.shower", "The shower block",
            "The shower block runs with steam and the sound of water, the frosted windows gone white, the concrete pad "
            + "wet and warm.",
            "world.clock.minute >= 480", 3,
            Predecessors: ["campground.world.meal", "campground.ambient.pine-smoke"]),
        new("campground.world.fire", "The fire is lit",
            "Someone gets the communal fire going and the smoke rises straight in the still air; the evening gathers "
            + "around it.",
            "world.clock.minute >= 600", 4,
            Predecessors: ["campground.world.shower", "campground.ambient.screen-door"]),
        new("campground.world.quiet", "The park goes quiet",
            "The camp road empties and the trailers go dark one by one; the cicadas take over from the conversation.",
            "world.clock.minute >= 720", 3, "5",
            ["campground.world.fire", "campground.ambient.heat-haze"]),
        new("campground.world.night", "The trailers go dark",
            "The last light goes out somewhere across the grass and the night settles close and warm around the "
            + "trailers.",
            "world.clock.minute >= 840", 5, "5",
            ["campground.world.quiet", "campground.ambient.cicadas"],
            // STEP 10: THE NIGHT CLOSES. The campground's day ends here, and the sleep carries the clock to the next
            // morning — which is what makes a fourteen-day span fourteen days instead of one long night.
            DayEnds: true),
    ];

    private sealed record AmbientSpec(string Id, string Title, string Description);

    private static readonly IReadOnlyList<AmbientSpec> AmbientSpecs =
    [
        new("campground.ambient.cicadas", "The cicadas rise",
            "The cicadas rise in a long wave and fall away again, and the heat presses a little closer."),
        new("campground.ambient.pine-smoke", "Woodsmoke",
            "Woodsmoke drifts between the trailers, thin and dry, and is gone again."),
        new("campground.ambient.screen-door", "A screen door bangs",
            "A screen door bangs shut somewhere across the grass, and a radio plays under it."),
        new("campground.ambient.heat-haze", "The air shimmers",
            "The air shimmers over the gravel and the pines go soft at the edges; nothing moves that does not have to."),
    ];

    public static IReadOnlyList<ContentPackEntry> Convert()
    {
        var scope = "Scenario:" + ScenarioConversionSpecs.CampgroundScenarioId;
        var entries = new List<ContentPackEntry>(WorldSpecs.Count + AmbientSpecs.Count);

        foreach (var spec in WorldSpecs)
        {
            entries.Add(World(spec, scope));
        }

        foreach (var spec in AmbientSpecs)
        {
            entries.Add(Ambient(spec, scope));
        }

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    private static ContentPackEntry World(WorldSpec spec, string scope)
    {
        var preconditions = spec.Preconditions;
        if (spec.Predecessors is { Count: > 0 } predecessors)
        {
            var any = string.Join(
                " or ",
                predecessors.Select(code => $"exists(fact('scene-beat', {{code: '{code}'}}))"));
            preconditions += " and (" + any + ")";
        }

        var payload = new Storylet(
            Initiator: new StoryletInitiator(null, true),
            Duration: new MinuteRange(10, 20),
            Gap: new MinuteRange(0, 0),
            Intention: null,
            Roles: [new StoryletRole(Background, "true", false, 0)],
            Preconditions: preconditions,
            Interest: spec.Interest,
            Tags: [WorldTag],
            Checks: [],
            Effects: [$"fact('scene-beat', {{code: '{spec.Id}'}}, channel: 'Public')"],
            Contract: new StoryletContract(
                [spec.Description],
                AgendaStoryletConverter.BeatProhibitionsForWorld,
                "Stop when the moment has passed.",
                []),
            Tempo: "tempo.steady",
            IntensityBand: new IntensityBand(1, spec.IntensityMax),
            Cooldown: new StoryletCooldown(null, 1, new StoryletScope()),
            Milestones: [],
            ClosesBasins: null,
            DayEnd: spec.DayEnds ? true : null);

        return new ContentPackEntry(
            CatalogKinds.Storylet,
            spec.Id,
            scope,
            spec.Title,
            spec.Description,
            MigrationCommon.Source(
                new SourceItem("generated", "CONTENT-MIGRATION-PLAN.md", "section 7 Campground mundane storylet " + spec.Id)),
            MigrationCommon.Serialize(payload));
    }

    private static ContentPackEntry Ambient(AmbientSpec spec, string scope)
    {
        var payload = new Storylet(
            Initiator: new StoryletInitiator(null, true),
            Duration: new MinuteRange(5, 10),
            Gap: new MinuteRange(0, 0),
            Intention: null,
            Roles: [new StoryletRole(Background, "true", true, 0)],
            Preconditions: "true",
            Interest: "1",
            Tags: [AmbientTag],
            Checks: [],
            Effects: [$"fact('scene-beat', {{code: '{spec.Id}'}}, channel: 'Public')"],
            Contract: new StoryletContract([spec.Description], [], "Stop when the moment has passed.", []),
            Tempo: "tempo.steady",
            IntensityBand: new IntensityBand(1, 2),
            // Zero steps means "available again on the very next step": the floor must not run dry.
            Cooldown: new StoryletCooldown(null, 0, new StoryletScope()),
            Milestones: [],
            ClosesBasins: null);

        return new ContentPackEntry(
            CatalogKinds.Storylet,
            spec.Id,
            scope,
            spec.Title,
            spec.Description,
            MigrationCommon.Source(
                new SourceItem("generated", "CONTENT-MIGRATION-PLAN.md", "section 7 Campground ambient " + spec.Id)),
            MigrationCommon.Serialize(payload));
    }
}
