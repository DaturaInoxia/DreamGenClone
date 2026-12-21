namespace DreamGenClone.Components.Shared;

/// <summary>
/// B-170 T-S2-57 / EDITORS-S2 section 7: the engine-neutral transcript entry the shared
/// <c>TranscriptEntryView</c> renders. A legacy interaction maps to one entry with one <see cref="TranscriptSegmentStyle.Normal"/>
/// segment; a Drama render maps to one entry whose public, covert, and private channels are separate segments.
/// </summary>
/// <param name="Id">The entry's identity, used for keying the loop. It is never displayed.</param>
/// <param name="ActorName">The display name the transcript header shows; never an agent id.</param>
/// <param name="Kind">Who speaks, in engine-neutral terms.</param>
/// <param name="Segments">The entry's body, already ordered for reading.</param>
public sealed record TranscriptEntry(
    string Id,
    string ActorName,
    TranscriptEntryKind Kind,
    IReadOnlyList<TranscriptSegment> Segments);

/// <summary>The entry kinds the shared transcript view distinguishes.</summary>
public enum TranscriptEntryKind
{
    User,
    Npc,
    Narrative,
    System,
}

/// <summary>
/// One part of an entry's body. <see cref="Normal"/> renders as the legacy transcript text; <see cref="Covert"/> and
/// <see cref="Private"/> are marked so the reader can tell a hidden action from a thought.
/// </summary>
public sealed record TranscriptSegment(string Text, TranscriptSegmentStyle Style);

/// <summary>How a segment is presented. Only <see cref="Normal"/> is unmarked.</summary>
public enum TranscriptSegmentStyle
{
    Normal,
    Covert,
    Private,
}
