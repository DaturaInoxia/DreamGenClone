using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// S3 (SCENE-FRAMING DESIGN E.3, D.1, D.4): the two facts that make a frame change a RECORDED EVENT rather than a silent
/// dimension write.
/// <list type="bullet">
/// <item><c>cover-change {a, b, to, how, scene}</c> — the pair's cover was taken, slipped, failed or recovered. <c>to</c>
/// is the cover key now in force (<c>table</c>, <c>blanket</c>, <c>none</c> ...); <c>how</c> is one of <c>taken</c>,
/// <c>slipped</c>, <c>failed</c>, <c>recovered</c>. The number (<c>dyad.concealment</c>) can move without anyone knowing
/// why; this fact is the why, and the analyser prints it.</item>
/// <item><c>opportunity-change {a?, b?, to, why, scene}</c> — the window moved. <c>to</c> is the band now in force;
/// <c>why</c> is an EVENT key (<c>last-guest-left</c>, <c>phone-message</c>, <c>approach</c>, <c>lock-turned</c>,
/// <c>husband-left</c>, <c>speech-announced</c>, <c>car-pulled-in</c>, <c>near-miss</c>), never a time. An environment
/// event may name nobody; a beat that moves one pair's window names the pair.</item>
/// </list>
/// <para>
/// <b>No fact-type effects.</b> The storylet writes the dimension (<c>set(dyad(a, b).concealment, ...)</c>) and the fact
/// beside it, exactly as the finish family writes one <c>finish</c> and moves its own variant state. A fact type whose
/// effects fire on every committed fact would double the delta, because a content-written fact is still a committed fact
/// (FINISH-SYSTEM-DESIGN A.3's one-release-one-fact rule, applied to the frame).
/// </para>
/// <para>
/// <b>Never extracted.</b> Both are <c>Texture</c> and the extraction hint says so: a prose-originated cover change would
/// let the writer move state the plan did not decide, and the frame's whole claim is that its changes are events the
/// engine ran.
/// </para>
/// </summary>
public static class FrameFactTypeConverter
{
    internal const string CoverChangeId = "cover-change";
    internal const string OpportunityChangeId = "opportunity-change";

    /// <summary>The <c>how</c> vocabulary of a cover change, stated once for the fact type and the content.</summary>
    internal static readonly IReadOnlyList<string> CoverChanges =
    [
        "taken", "slipped", "failed", "recovered",
    ];

    /// <summary>The <c>why</c> vocabulary of a window change. Every key is an event, never a duration.</summary>
    internal static readonly IReadOnlyList<string> WindowCauses =
    [
        "husband-left", "last-guest-left", "speech-announced", "car-pulled-in", "near-miss",
        "phone-message", "approach", "lock-turned",
    ];

    public static IReadOnlyList<ContentPackEntry> Convert()
    {
        var entries = new List<ContentPackEntry>(2)
        {
            Entry(
                CoverChangeId,
                "The pair's cover changed",
                "The pair got under a cover, lost it, or got it back. `a` and `b` are the pair, `to` the cover key now in "
                + "force (`table` / `blanket` / `water` / `counter` / `curtain` / `dark` / `crowd` / `none`), `how` one of "
                + "`taken` / `slipped` / `failed` / `recovered`, and `scene` the scene it happened in. It records WHY "
                + "`dyad.concealment` moved, so a cover is an event in the transcript and not a silent number.",
                [
                    new FactArg("a", FactArgType.Agent, true),
                    new FactArg("b", FactArgType.Agent, true),
                    new FactArg("to", FactArgType.Text, true),
                    new FactArg("how", FactArgType.Text, true),
                    new FactArg("scene", FactArgType.Number, false),
                ],
                "Never extracted. The pair's cover changed in the room: taken, slipped, failed or recovered. The room can "
                + "see them go under it or come out; nobody sees what happens under it. The frame.* beats write it "
                + "beside the dyad.concealment write; prose cannot claim a cover change."),
            Entry(
                OpportunityChangeId,
                "The window changed",
                "The pair's window opened, narrowed or ended. `to` is the opportunity band now in force (`brief` / `some` "
                + "/ `long` / `open`), `why` the EVENT that moved it (`last-guest-left`, `phone-message`, `approach`, "
                + "`lock-turned`, `husband-left`, `speech-announced`, `car-pulled-in`, `near-miss`), and `scene` where it "
                + "happened. `a`/`b` name the pair when one pair's window moved; an environment event may name nobody.",
                [
                    new FactArg("a", FactArgType.Agent, false),
                    new FactArg("b", FactArgType.Agent, false),
                    new FactArg("to", FactArgType.Text, true),
                    new FactArg("why", FactArgType.Text, true),
                    new FactArg("scene", FactArgType.Number, false),
                ],
                "Never extracted. The frame.* beats write it (channel Private) together with the dyad.opportunity write. "
                + "why is an event key (last-guest-left, phone-message, approach, lock-turned, husband-left, "
                + "speech-announced, car-pulled-in, near-miss), never a time; to is an opportunity band."),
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
            MigrationCommon.Source(new SourceItem("generated", "SCENE-FRAMING-DESIGN.md", "E.3 " + entryId)),
            MigrationCommon.Serialize(new FactType(
                FactCategory.Texture,
                FactObservability.Observable,
                OutcomeClass.Presence,
                args,
                Effects: [],
                Influence: [],
                MilestoneCandidate: false,
                ExtractionHint: extractionHint,
                PresenceEffect: null)));
}
