using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// THEMES-IGNITE (2026-11-21): the engine-written fact types the ignition/lifetime model adds.
/// <list type="bullet">
/// <item><c>theme-ignited</c>: a theme taking a slot. The slot's lifetime is DERIVED from it (the two slots are not a
/// stored flag, they are the <c>theme-ignited</c> facts that no <c>after</c> <c>theme-step</c> has released yet).</item>
/// <item><c>theme-window</c> (THEMES-LIVE): whether a live theme's next-stage beat was eligible on that beat. The
/// deadline does not advance on a paused beat, and the cap on the pause is what stops a theme that can never act from
/// holding a slot forever.</item>
/// </list>
/// Both are Private: the characters do not perceive the narrator's theme bookkeeping.
/// </summary>
public static class ThemeFactTypeConverter
{
    internal const string IgnitedId = "theme-ignited";

    internal const string WindowId = "theme-window";

    public static IReadOnlyList<ContentPackEntry> Convert() =>
    [
        Ignited(),
        Window(),
    ];

    private static ContentPackEntry Ignited() =>
        new ContentPackEntry(
            CatalogKinds.FactType,
            IgnitedId,
            "Global",
            "A theme took a slot",
            "The ignition engine's bookkeeping: a theme became live in the dominant or secondary slot, on this beat. Its "
            + "class decides the gate it passed (a scene-opening or ambient theme ignites between scenes, a "
            + "scene-transforming theme may ignite mid-scene and adds its condition to the scene).",
            MigrationCommon.Source(new SourceItem(
                "generated",
                "THEMES-IGNITE (operator-approved 2026-11-21)",
                "the live-slot record; a release is derived from the after theme-step and the deadline, never a second fact")),
            MigrationCommon.Serialize(new FactType(
                FactCategory.Texture,
                FactObservability.Observable,
                OutcomeClass.Presence,
                [
                    new FactArg("theme", FactArgType.Text, true),
                    new FactArg("slot", FactArgType.Text, true),
                    new FactArg("class", FactArgType.Text, true),
                    new FactArg("step", FactArgType.Number, false),
                ],
                Effects: [],
                Influence: [],
                MilestoneCandidate: false,
                ExtractionHint: "Never extracted. The engine writes one theme-ignited when a theme takes a slot.",
                PresenceEffect: null)));

    private static ContentPackEntry Window() =>
        new ContentPackEntry(
            CatalogKinds.FactType,
            WindowId,
            "Global",
            "A live theme's window",
            "The theme-life bookkeeping: whether a live theme's next-stage beat was eligible on this beat "
            + "(window = active) or was not (window = paused). The deadline counts active beats only; a paused beat does "
            + "not advance it, capped so a theme cannot hold a slot forever. Class/needs are not read from the prose.",
            MigrationCommon.Source(new SourceItem(
                "generated",
                "THEMES-LIVE (operator-approved 2026-11-21)",
                "the per-beat eligibility record the pause reads; a release is still derived from the after step and the deadline")),
            MigrationCommon.Serialize(new FactType(
                FactCategory.Texture,
                FactObservability.Observable,
                OutcomeClass.Presence,
                [
                    new FactArg("theme", FactArgType.Text, true),
                    new FactArg("window", FactArgType.Text, true),
                    new FactArg("step", FactArgType.Number, false),
                ],
                Effects: [],
                Influence: [],
                MilestoneCandidate: false,
                ExtractionHint: "Never extracted. The engine writes one theme-window per live theme per beat: active when "
                    + "the theme's next-stage beat was eligible, paused when it was not.",
                PresenceEffect: null)));
}
