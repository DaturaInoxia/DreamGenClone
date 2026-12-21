using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// The ambient floor: four small party events with no preconditions, no cooldown and interest 1-2, so a step always has
/// something to play when every real beat is ineligible or cooling down. They are texture, not story: they declare no
/// checks, write no load-bearing facts and never advance an arc. Their salience is far below any character beat, so they
/// are only ever selected when nothing better is available.
/// </summary>
public static class AmbientStoryletConverter
{
    private sealed record AmbientSpec(
        string Id,
        string Title,
        string Description,
        IReadOnlyList<string>? ExtraEffects = null,
        IReadOnlyList<StoryletRole>? Roles = null);

    private static readonly IReadOnlyList<AmbientSpec> Specs =
    [
        new("ambient.more-guests", "More guests arrive",
            "More people arrive, shaking the weather off their coats."),
        new("ambient.round", "A round is poured",
            "Someone tops up every glass on the table without being asked, and the room drinks together.",
            // The round reaches the wife: intoxication is the one state this texture beat can move, and it is the
            // concrete fact a themed situation can read (a little drunk is a lowered inhibition, not a step count).
            ["fact('drink-taken', {a: wife}, channel: 'Public')"],
            [new StoryletRole("background", "true", true, 0), new StoryletRole("wife", "true", false, 1)]),
        new("ambient.music", "The music changes",
            "The music shifts to something older and slower, and the mood of the room shifts with it."),
        new("ambient.table-game", "A table game starts",
            "A deck of cards comes out and a few people pull their chairs in to play.",
            ["fact('game-played', {a: background}, channel: 'Public')"]),
    ];

    public static IReadOnlyList<ContentPackEntry> Convert()
    {
        var entries = new List<ContentPackEntry>(Specs.Count);
        foreach (var spec in Specs)
        {
            entries.Add(Storylet(spec));
        }

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    private static ContentPackEntry Storylet(AmbientSpec spec)
    {
        var effects = spec.ExtraEffects is { } extra ? new List<string>(extra) : [];
        effects.Add($"fact('scene-beat', {{code: '{spec.Id}'}}, channel: 'Public')");

        var payload = new Storylet(
            Initiator: new StoryletInitiator(null, true),
            Duration: new MinuteRange(5, 10),
            Gap: new MinuteRange(0, 0),
            Intention: null,
            Roles: spec.Roles is { } declared ? declared : [new StoryletRole("background", "true", true, 0)],
            Preconditions: "true",
            Interest: "1",
            Tags: ["content:ambient"],
            Checks: [],
            Effects: effects,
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
            "Global",
            spec.Title,
            spec.Description,
            MigrationCommon.Source(new SourceItem("generated", "CONTENT-S2.md", "section 3.3 ambient " + spec.Id)),
            MigrationCommon.Serialize(payload));
    }
}
