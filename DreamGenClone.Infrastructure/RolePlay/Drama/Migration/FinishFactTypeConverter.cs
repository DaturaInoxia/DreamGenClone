using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// S1 (FINISH-SYSTEM-DESIGN B.2): the four finish fact types — <c>finish</c> (the event), <c>scene-open</c> /
/// <c>scene-close</c> (the derived scene boundary, engine-only) and <c>climax-event</c> (the group occasion,
/// engine-only).
/// <para>
/// <b>Why these are generated and not in <c>EventTypeConverter</c>.</b> The legacy event tables produce the pack's
/// existing fact types; these four are new authoring with no legacy row, and they are the finish sub-system's own
/// contract. They follow the same deterministic converter path (same <see cref="ContentPackEntry"/> shape, same
/// provenance discipline) without touching the legacy conversion.
/// </para>
/// <para>
/// <b>`position-change` is deliberately absent (decision 18).</b> S1 ships the 25-key position vocabulary and the
/// <c>finish.position</c> arg; the <c>position-change</c> fact is writable only by a <c>reposition.*</c> beat, and both of
/// those are S2. A fact type nothing can write and nothing reads would be a third copy of a vocabulary for no behaviour.
/// </para>
/// </summary>
public static class FinishFactTypeConverter
{
    internal const string FinishId = "finish";
    internal const string SceneOpenId = "scene-open";
    internal const string SceneCloseId = "scene-close";
    internal const string ClimaxEventId = "climax-event";

    public static IReadOnlyList<ContentPackEntry> Convert()
    {
        var entries = new List<ContentPackEntry>
        {
            Entry(
                FinishId,
                "The event of a finish",
                "One character reaches orgasm and the prose shows it landing. `a` is the one who finishes and `b` is the "
                + "partner (and the landing's recipient); the place and the act are required because aftermath, arcs and "
                + "the analysers read them (FINISH-SYSTEM-DESIGN A.3, B.2).",
                new FactType(
                    FactCategory.LoadBearing,
                    FactObservability.Observable,
                    OutcomeClass.Crossing,
                    [
                        new FactArg("a", FactArgType.Agent, true),
                        new FactArg("b", FactArgType.Agent, true),
                        new FactArg("place", FactArgType.Text, true),
                        new FactArg("act", FactArgType.Text, true),
                        new FactArg("control", FactArgType.Text, false),
                        new FactArg("receptivity", FactArgType.Text, false),
                        new FactArg("face", FactArgType.Text, false),
                        new FactArg("swallow", FactArgType.Text, false),
                        new FactArg("volume", FactArgType.Number, false),
                        new FactArg("herRegister", FactArgType.Text, false),
                        new FactArg("scene", FactArgType.Number, false),
                        new FactArg("position", FactArgType.Text, false),
                        new FactArg("day", FactArgType.Number, false),
                        new FactArg("intensity", FactArgType.Number, false),
                        new FactArg("tier", FactArgType.Text, false),
                        new FactArg("type", FactArgType.Text, false),
                        new FactArg("willingness", FactArgType.Text, false),
                    ],
                    // One event, one fact (A.3): the family writes `finish` and only `finish`. Its own effects are empty
                    // on purpose — a fact type's effects also fire on a prose-originated fact, so a second writer would
                    // double every delta. The state moves live on the storylet variant.
                    Effects: [],
                    Influence: [],
                    MilestoneCandidate: true,
                    ExtractionHint:
                        "A character reaches orgasm and the prose shows it landing. a is the one who finishes, b is the "
                        + "partner. place is where it went (a finish-locations value for his, a finish-her-locations value "
                        + "for hers), act is the act family. One finish per beat: not arousal without release, not a "
                        + "second time. Do not invite willingness, tier, intensity, type, herRegister, position, control, "
                        + "receptivity, scene, day or volume from the prose: the plan decides those and the engine stamps "
                        + "the scene. If the prose names orgasm, cum-on-face, sexual-release, wife-orgasm or "
                        + "encounter-completed, fold it into THIS fact's args instead of committing the alias."),
                new SourceItem("generated", "FINISH-SYSTEM-DESIGN.md", "B.2 finish")),

            Entry(
                SceneOpenId,
                "A scene opened",
                "The engine's derived scene boundary: written once, at the commit stage, when the first intimacy-step for a "
                + "pair commits with no scene open for that pair. It is bookkeeping, not an event a character perceives "
                + "(FINISH-SYSTEM-DESIGN A.1, B.2, decision 10). Since 2026-11-21 it also carries `loc`, the authored id "
                + "of the place the encounter happened in: a confession must name where it actually happened, and the "
                + "committed scene is the only record of it.",
                new FactType(
                    FactCategory.Texture,
                    FactObservability.Observable,
                    OutcomeClass.Presence,
                    [
                        new FactArg("a", FactArgType.Agent, true),
                        new FactArg("b", FactArgType.Agent, true),
                        new FactArg("scene", FactArgType.Number, true),
                        new FactArg("loc", FactArgType.Text, false),
                    ],
                    Effects: [],
                    Influence: [],
                    MilestoneCandidate: false,
                    ExtractionHint: "Never extracted. The engine writes one scene-open per pair per scene.",
                    PresenceEffect: null),
                new SourceItem("generated", "FINISH-SYSTEM-DESIGN.md", "B.2 scene-open")),

            Entry(
                SceneCloseId,
                "A scene closed",
                "The engine's derived scene boundary: written when the pair part, she is satiated, an interruption fact "
                + "commits, or a beat declares the encounter over. It carries the reason, and there is deliberately no "
                + "time-based reason: the clock never decides a boundary (FINISH-SYSTEM-DESIGN A.1, decision 10).",
                new FactType(
                    FactCategory.Texture,
                    FactObservability.Observable,
                    OutcomeClass.Presence,
                    [
                        new FactArg("a", FactArgType.Agent, true),
                        new FactArg("b", FactArgType.Agent, true),
                        new FactArg("scene", FactArgType.Number, true),
                        new FactArg("reason", FactArgType.Text, true),
                    ],
                    Effects: [],
                    Influence: [],
                    MilestoneCandidate: false,
                    ExtractionHint:
                        "Never extracted. The engine writes one scene-close with reason separation, satiety, "
                        + "interruption or declared.",
                    PresenceEffect: null),
                new SourceItem("generated", "FINISH-SYSTEM-DESIGN.md", "B.2 scene-close")),

            Entry(
                ClimaxEventId,
                "One finishing occasion",
                "The occasion wrapper for a group finish: the engine writes one per step that committed one or more finish "
                + "facts, so an arc counts the occasion once instead of summing per-finisher facts "
                + "(FINISH-SYSTEM-DESIGN B.2, decision 6).",
                new FactType(
                    FactCategory.LoadBearing,
                    FactObservability.Observable,
                    OutcomeClass.Crossing,
                    [
                        new FactArg("a", FactArgType.Agent, true),
                        new FactArg("b", FactArgType.Agent, true),
                        new FactArg("c", FactArgType.Agent, false),
                        new FactArg("finishes", FactArgType.Number, true),
                    ],
                    Effects: [],
                    Influence: [],
                    MilestoneCandidate: true,
                    ExtractionHint:
                        "Never extracted. The engine writes one climax-event for an occasion in which one or more finish "
                        + "facts commit; a is the wife when she is a participant."),
                new SourceItem("generated", "FINISH-SYSTEM-DESIGN.md", "B.2 climax-event")),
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
