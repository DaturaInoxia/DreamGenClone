using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// The PRESENCE fact types (AWARENESS-PROFILES-FIT): <c>seen</c> is the engine's sighting record, and <c>concealed</c> /
/// <c>cover</c> are the two content-writable concealments that make the "they are hidden" path work.
/// <para>
/// <b>Why two concealment types and not one.</b> The analysis found two different meanings in the tree:
/// <c>concealed</c> is a lone WATCHER hiding himself (behind a curtain, in the dark, in a crowd), and <c>cover</c> is the
/// PAIR's hiding place (under the table, under a blanket, in the water). They are not interchangeable: a concealed
/// watcher must not make the pair's cover true, and a covered pair must not be read as a lone watcher's concealment.
/// Carrying them as one fact type would make exactly that conflation possible.
/// </para>
/// <para>
/// <b>Channel.</b> The payload does not carry a channel - the channel is a property of the written fact. Both types are
/// written Private (the <c>seen</c> fact always, by the engine; the concealment facts by content effects with
/// <c>channel: 'Private'</c>), so only the agents the fact names can perceive it: the concealed watcher knows he is
/// hidden, the covered pair know they are covered, and the room does not. The engine reads the fact list directly, which
/// is how it knows the pair are hidden while their observers may not.
/// </para>
/// <para>
/// <b>Never extracted.</b> All three are Texture, and extraction is offered only the LoadBearing fact types, so prose can
/// never claim a sighting or a cover. The hints say so explicitly for an operator reading the catalogue.
/// </para>
/// </summary>
public static class PresenceFactTypeConverter
{
    internal const string SeenId = "seen";
    internal const string ConcealedId = "concealed";
    internal const string CoverId = "cover";

    public static IReadOnlyList<ContentPackEntry> Convert()
    {
        var entries = new List<ContentPackEntry>
        {
            Entry(
                SeenId,
                "A sighting",
                "The engine's record that one agent SAW another in a place this beat: a is the observer, b the one seen, loc "
                + "where. Written at commit for every ordered pair left in the same recorded scene location where the target "
                + "is not concealed, on the Private channel (observer and target only). It is the only record of \"I know "
                + "where he is because I saw him\"; believed presence is derived from it at read time and never stored.",
                new FactType(
                    FactCategory.Texture,
                    FactObservability.Observable,
                    OutcomeClass.Presence,
                    [
                        new FactArg("observer", FactArgType.Agent, true),
                        new FactArg("target", FactArgType.Agent, true),
                        new FactArg("loc", FactArgType.Location, true),
                    ],
                    Effects: [],
                    Influence: [],
                    MilestoneCandidate: false,
                    ExtractionHint:
                        "Never extracted. The engine writes one sighting per visible ordered pair per beat, and only when "
                        + "the target is not concealed. Prose cannot claim a sighting.",
                    PresenceEffect: null),
                new SourceItem("generated", "AWARENESS-PROFILES-FIT.md", "seen")),

            Entry(
                ConcealedId,
                "A character hidden alone",
                "A single character hiding himself: behind the curtain, in the dark, in a crowd. `cover` is the short label "
                + "(curtain / dark / crowd / none); `none` releases the concealment. He is not sighted while this is in "
                + "force, so the room's knowledge of where he is never forms - while he still sees the room. It hides ONE "
                + "agent; it does not hide a pair he is watching (that is `cover`).",
                new FactType(
                    FactCategory.Texture,
                    FactObservability.Observable,
                    OutcomeClass.Presence,
                    [
                        new FactArg("agent", FactArgType.Agent, true),
                        new FactArg("cover", FactArgType.Text, true),
                    ],
                    Effects: [],
                    Influence: [],
                    MilestoneCandidate: false,
                    ExtractionHint:
                        "Never extracted. Content effects write it (channel Private) when a beat hides one character; the "
                        + "cover 'none' releases it. A concealed character is not sighted and cannot be named as present.",
                    PresenceEffect: null),
                new SourceItem("generated", "AWARENESS-PROFILES-FIT.md", "concealed")),

            Entry(
                CoverId,
                "A pair under cover",
                "A dyad hidden together: under the table, under the blanket, in the water, behind the counter. `a` and `b` "
                + "are the pair, `kind` the short label (table / blanket / water / counter / none); `none` releases it. "
                + "Both are concealed from everyone outside the pair while it is in force, so neither is sighted and their "
                + "own acts are not automatically visible to a third party in the room; they still see each other.",
                new FactType(
                    FactCategory.Texture,
                    FactObservability.Observable,
                    OutcomeClass.Presence,
                    [
                        new FactArg("a", FactArgType.Agent, true),
                        new FactArg("b", FactArgType.Agent, true),
                        new FactArg("kind", FactArgType.Text, true),
                    ],
                    Effects: [],
                    Influence: [],
                    MilestoneCandidate: false,
                    ExtractionHint:
                        "Never extracted. Content effects write it (channel Private) when a beat puts the pair under one "
                        + "cover; the kind 'none' releases it. The pair are not sighted and their acts are not automatically "
                        + "visible to a third party in the room.",
                    PresenceEffect: null),
                new SourceItem("generated", "AWARENESS-PROFILES-FIT.md", "cover")),
        };

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    private static ContentPackEntry Entry(
        string entryId,
        string title,
        string description,
        FactType payload,
        SourceItem source)
        => new(
            CatalogKinds.FactType,
            entryId,
            "Global",
            title,
            description,
            MigrationCommon.Source(source),
            MigrationCommon.Serialize(payload));
}
