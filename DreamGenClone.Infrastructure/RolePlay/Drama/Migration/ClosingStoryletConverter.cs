using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// CP-4 (G): the closing storylets. Every S2 recognizer basin and every unnamed basin gets exactly one world-initiated
/// closing that declares the basin's key in <c>closesBasins</c> and carries the basin's closing tag, so the completion
/// check can always find a closing for whatever basin a session ends in (B-193 section 7.2, CONTENT-S2 section 3.3).
/// </summary>
public static class ClosingStoryletConverter
{
    private sealed record ClosingSpec(
        string RecognizerId,
        string BasinId,
        string Title,
        string Summary);

    private static readonly IReadOnlyList<ClosingSpec> Specs =
    [
        new("arc.affair", "fling-ended", "The fling ends",
            "The fling runs its course and stops there; nothing is said and nothing continues."),
        new("arc.affair", "feelings", "He catches feelings",
            "What began as a fling turns real for him, and that changes what it is."),
        new("arc.affair", "hidden-ongoing", "Hidden and ongoing",
            "It keeps going in the gaps of ordinary life, unseen and unconfessed."),
        new("arc.affair", "recommits", "She recommits",
            "She chooses her marriage and closes the door on what nearly happened."),
        new("arc.affair", "unnamed", "Nothing happened",
            "The evening passes, charged but unresolved; nothing crosses the line."),
        new("arc.discovery", "confronted", "Discovered and confronted",
            "The husband finds out and says so out loud."),
        new("arc.discovery", "pretends", "He pretends not to know",
            "The husband knows and behaves as though he does not."),
        new("arc.discovery", "unnamed", "The husband never found out",
            "Whatever happened stayed hidden from him."),
        new("arc.sanctioned", "open", "An open arrangement",
            "The desire is brought into the open and sanctioned between them."),
        new("arc.sanctioned", "joins", "The husband joins in",
            "The arrangement widens: he does not just allow it, he is part of it."),
        new("arc.sanctioned", "unnamed", "The arrangement never happened",
            "The idea is raised and set aside; they stay as they were."),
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

    private static ContentPackEntry Storylet(ClosingSpec spec)
    {
        var payload = new Storylet(
            Initiator: new StoryletInitiator(null, true),
            Duration: new MinuteRange(10, 20),
            Gap: new MinuteRange(0, 0),
            Intention: null,
            Roles:
            [
                new StoryletRole("wife", "true", true, 0),
                new StoryletRole("other", "true", true, 1),
                new StoryletRole("husband", "true", true, 2),
            ],
            Preconditions: "true",
            Interest: "1",
            Tags: ["content:closing", "closing:" + spec.BasinId],
            Checks: [],
            // ARCHITECTURE-V2 section 16.1 rule 3 (amended 2026-11-10): the ending stages the three of them, so it
            // declares the gathering itself - the other man and the husband come to the wife - instead of relying on a
            // scene that teleports them in. The beat's recorded place is therefore her place, and the declared movement
            // is what makes its cast co-present.
            Effects: ["move_to('other', 'wife')", "move_to('husband', 'wife')"],
            Contract: new StoryletContract([spec.Summary], MustNot(spec), "Stop when the closing is told.", []),
            Tempo: "tempo.linger",
            IntensityBand: new IntensityBand(1, 5),
            Cooldown: new StoryletCooldown(null, 1, new StoryletScope()),
            Milestones: [],
            ClosesBasins: [spec.RecognizerId + ":" + spec.BasinId]);

        return new ContentPackEntry(
            CatalogKinds.Storylet,
            "closing." + spec.RecognizerId + "." + spec.BasinId,
            "Global",
            spec.Title,
            spec.Summary,
            MigrationCommon.Source(new SourceItem("generated", "B-193-DESIGN-SPEC.md", "section 7.2 " + spec.RecognizerId + ":" + spec.BasinId)),
            MigrationCommon.Serialize(payload));
    }

    /// <summary>
    /// D-193 (2026-12-05, session <c>abb4649d</c> step 33): the <c>pretends</c> closing is the one where the husband
    /// knows and gives no sign. The writer stated the knowledge aloud ("He knows") and ran the closing into sex; the
    /// single must-include and the stop condition alone did not stop either. These are the two absences, on the
    /// must-not channel where an absence belongs.
    /// </summary>
    private static IReadOnlyList<string> MustNot(ClosingSpec spec)
    {
        if (string.Equals(spec.RecognizerId, "arc.discovery", StringComparison.Ordinal)
            && string.Equals(spec.BasinId, "pretends", StringComparison.Ordinal))
        {
            return
            [
                "anyone saying aloud that the husband knows; he knows and gives no sign",
                "a sex act in this closing: the closing is the ending being told, not a new encounter",
            ];
        }

        return [];
    }
}
