using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// S4 (SCENE-FRAMING DESIGN D.5/D.6, F.4): the two fact types the final stage adds.
/// <list type="bullet">
/// <item><c>watch-response {a, b, response, drive, reading}</c> — the concealed watcher's own RESPONSE, chosen by the engine
/// from his dimensions (<see cref="WatcherPass"/>) and recorded as state. <c>a</c> is the watcher, <c>b</c> the participant
/// he watched, <c>response</c> one of <c>oblivious / confront / join / watch / pretend</c>, <c>drive</c> the reading that
/// decided it and <c>reading</c> its value. Backstory channel: it is the engine's bookkeeping, so no character perceives a
/// line about the man watching them — which is precisely the covert-presence rule the pair's prompt depends on. It is the
/// state the <c>watch.*</c> beats read, and it is what makes the watcher's later choice a decision rather than a name.</item>
/// <item><c>recorded {a, b, how, holder}</c> — a STANDING proposition: a photo or a video of the pair exists, made by
/// <c>how</c> (<c>camera</c> / <c>phone</c> / <c>photo</c> / <c>video</c>) and held by <c>holder</c>. Every other fact in the
/// pack is a moment (&quot;a near miss happened&quot;, &quot;they were seen&quot;); a recording is the only one that keeps
/// existing after the moment, can be found, kept, shown and used as leverage, and <b>sees when nobody is in the room</b>.
/// That is why it is a fourth axis and not a cover or a traffic combination: cover answers &quot;can a person see them&quot;
/// and traffic answers &quot;is a person near&quot;; a camera is indifferent to both, and the frame's three axes cannot
/// express an observer who is not an agent.</item>
/// </list>
/// <para>
/// Both are <b>never extracted</b>: the frame's claim is that its facts are events the engine ran, and a prose-originated
/// <c>recorded</c> would let the writer invent a piece of standing evidence with no beat behind it.
/// </para>
/// </summary>
public static class S4FactTypeConverter
{
    internal const string WatchResponseId = WatcherPass.ResponseFactType;

    internal const string RecordedId = "recorded";

    /// <summary>The <c>how</c> vocabulary of a recording, stated once for the fact type and the content.</summary>
    internal static readonly IReadOnlyList<string> RecordingKinds =
    [
        "camera", "phone", "photo", "video",
    ];

    public static IReadOnlyList<ContentPackEntry> Convert()
    {
        var entries = new List<ContentPackEntry>(2)
        {
            Entry(
                WatchResponseId,
                "The watcher's response",
                "The concealed observer's own response to what he just watched: `a` is the watcher, `b` the participant he "
                + "watched, `response` one of `oblivious` (awareness too low to register it), `confront` (jealousy and "
                + "tension too high to hold, and he does not care who hears), `join` (the pair's willingness permits and "
                + "he wants in), `watch` (voyeurism high: watching is the point), or `pretend` (he knows and shows "
                + "nothing; his belief carries the pretence). `drive` names the dimension that decided it and `reading` "
                + "its value, so the choice is readable without re-deriving it.",
                [
                    new FactArg("a", FactArgType.Agent, true),
                    new FactArg("b", FactArgType.Agent, false),
                    new FactArg("response", FactArgType.Text, true),
                    new FactArg("drive", FactArgType.Text, true),
                    new FactArg("reading", FactArgType.Number, true),
                ],
                "Never extracted. The engine writes it (channel Backstory) at commit, after a concealed observer witnessed an "
                + "intimacy-step or a finish: response is oblivious | confront | join | watch | pretend, drive is the "
                + "dimension that decided it and reading its value. The watch.* beats read it; no character perceives it."),
            Entry(
                RecordedId,
                "A recording of the pair exists",
                "A photograph or a video of the pair exists: `a` and `b` are who it shows, `how` how it was made "
                + "(`camera` / `phone` / `photo` / `video`) and `holder` who holds it. It is a STANDING proposition: unlike "
                + "every other fact it keeps existing after the moment, it can be found, kept, shown and used as leverage, "
                + "and it sees when nobody is in the room. Cover does not help against it and it makes no sound.",
                [
                    new FactArg("a", FactArgType.Agent, true),
                    new FactArg("b", FactArgType.Agent, true),
                    new FactArg("how", FactArgType.Text, true),
                    new FactArg("holder", FactArgType.Agent, true),
                ],
                "Never extracted. The frame.camera.* beats write it (channel Backstory): a recording is a standing "
                + "proposition, so it is an event the engine ran, not a claim the prose makes. how is camera | phone | photo "
                + "| video; holder is who has it."),
        };

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    private static ContentPackEntry Entry(
        string entryId,
        string title,
        string description,
        IReadOnlyList<FactArg> args,
        string extractionHint)
        => new(
            CatalogKinds.FactType,
            entryId,
            "Global",
            title,
            description,
            MigrationCommon.Source(new SourceItem("generated", "SCENE-FRAMING-DESIGN.md", "S4 " + entryId)),
            MigrationCommon.Serialize(new FactType(
                FactCategory.Texture,
                FactObservability.Observable,
                OutcomeClass.Perception,
                args,
                Effects: [],
                Influence: [],
                MilestoneCandidate: false,
                ExtractionHint: extractionHint,
                PresenceEffect: null)));
}
