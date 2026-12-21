using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// S2 (SCENE-FRAMING DESIGN E.3): the three frame vocabularies — 15 entries, converter-authored because they are
/// enumerations, not prose content.
/// <list type="bullet">
/// <item><c>frame-covers</c> (8): what can be put between the pair and a look, each carrying the undress lift it grants
/// under the pack's folded-description convention (<c>" | Lifts: partial"</c>).</item>
/// <item><c>frame-audibility</c> (3): the sound bands, with their leak reading.</item>
/// <item><c>frame-opportunity-bands</c> (4): the one four-band partition, with its edges stated so a reader and the code
/// cannot disagree (a test asserts the four edges against <c>FrameBands.Opportunity</c>).</item>
/// </list>
/// <para>
/// The cover keys and their lifts are asserted against <c>FrameBands.CoverLifts</c> by a test, so the vocabulary and the
/// brief's reading of a <c>cover</c> fact's <c>kind</c> cannot drift.
/// </para>
/// </summary>
public static class FrameVocabularyConverter
{
    internal const string CoversId = "frame-covers";

    internal const string AudibilityId = "frame-audibility";

    internal const string OpportunityBandsId = "frame-opportunity-bands";

    public static IReadOnlyList<ContentPackEntry> Convert() =>
    [
        Vocabulary(
            CoversId,
            "Frame covers",
            "What the pair can put between themselves and a look. A cover is CHOSEN (a beat) and recorded as a fact's kind; "
            + "it lifts the place's undress limit and can slip or fail. The lift is the folded reading: `Lifts: none` leaves "
            + "the limit where the place put it, `Lifts: partial` raises it one step, `Lifts: full` raises it all the way "
            + "(SCENE-FRAMING DESIGN A.3, decision 28).",
            [
                new("table", "partial", "Under the table or the bar top: what is below the tabletop is out of sight, what is above it is not. | Lifts: partial"),
                new("blanket", "partial", "A blanket, a coat, a jacket across the lap: the hands are hidden and the shoulders are not. | Lifts: partial"),
                new("water", "partial", "Waist-deep in the tub or the sea: everything below the surface is hidden and the surface is the limit. | Lifts: partial"),
                new("counter", "partial", "Behind the counter, the bar or the serving hatch: the counter hides the body's lower half from the room. | Lifts: partial"),
                new("curtain", "full", "A curtain, a drape, a shower screen pulled across: the whole body is behind it. | Lifts: full"),
                new("dark", "full", "Darkness: the room has no light to see by, so the body is not seen at all. | Lifts: full"),
                new("crowd", "full", "A crowd at zero distance: hidden in plain sight, because nobody can see past the bodies in front of them. | Lifts: full"),
                new("none", "none", "No cover chosen (or the explicit release): the place's own limit stands. | Lifts: none"),
            ]),
        Vocabulary(
            AudibilityId,
            "Frame audibility",
            "How far a sound carries out of a place. Separate from concealment (a cover hides, it does not muffle): quiet "
            + "means a sound stops at the room, muffled means it is heard next door but not understood, carries means a "
            + "voice crosses the hall and the garden. The place's authored sound is the floor; a loud beat shifts it one "
            + "band (SCENE-FRAMING DESIGN A.3, decision 28).",
            [
                new("quiet", "quiet", "Sound stops at the room. | Leak: none beyond the door"),
                new("muffled", "muffled", "Heard next door as a murmur, not as words; a raised voice is understood. | Leak: next room"),
                new("carries", "carries", "A voice crosses the hall, the garden, the deck: hard floors, open air, a door that does not latch. | Leak: whole floor"),
            ]),
        Vocabulary(
            OpportunityBandsId,
            "Frame opportunity bands",
            "The one FOUR-band partition (the engine's other readings reuse the <=33 / 34-66 / >=67 partition; this one is "
            + "authored once here and asserted against the constants). It reads the window, not the clock: brief 0-24, some "
            + "25-49, long 50-79, open 80-100. A place's band and the environment's band are intersected by taking the "
            + "NARROWER, so the corridor stays brief at any pacing (SCENE-FRAMING DESIGN A.3, D.4).",
            [
                new("brief", "0-24, brief", "Minutes, not an hour: a corridor, a doorway, the moment before someone comes. | Beats: at most 2"),
                new("some", "25-49, some", "A little while and no more: a lunch break, a room at a party, a bathhouse. | Beats: at most 8"),
                new("long", "50-79, long", "The evening if nothing calls them away: a guest room they are staying in. | Beats: the pacing's own"),
                new("open", "80-100, open", "Nothing in the world is hurrying them: an empty house, the park asleep. | Beats: the pacing's own"),
            ]),
    ];

    private static ContentPackEntry Vocabulary(
        string listId,
        string title,
        string description,
        IReadOnlyList<VocabularyEntry> entries)
        => new(
            CatalogKinds.Vocabulary,
            listId,
            "Global",
            title,
            description,
            MigrationCommon.Source(new SourceItem("generated", "SCENE-FRAMING-DESIGN.md", "E.3 " + listId)),
            MigrationCommon.Serialize(new Vocabulary(listId, entries)));
}
