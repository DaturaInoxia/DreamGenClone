using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// One situation in a theme's five-concept shape. The phase names of the legacy guidance (BuildUp, Committed,
/// Approaching, Climax, Reset) are not carried: they map to five conceptual situations in this order, and the storylet's
/// eligibility is decided by state and prior theme facts, never by a phase or a count.
/// </summary>
internal sealed record ThemeStageSpec(
    string Code,
    string Title,
    string? FactExpression,
    IReadOnlyList<string>? CuratedConcepts = null,
    string? Movement = null);

/// <summary>
/// One deduplicated legacy theme. <see cref="SourceThemeId"/> names the single version whose concepts are used
/// (the latest, or the only one); <see cref="DedupedFrom"/> lists the family members that were deliberately not
/// carried as separate tendencies. The five stages carry the BuildUp, Committed, Approaching, Climax and Reset concepts
/// in that order. <see cref="LocationPreconditions"/> is indexed by stage.
/// </summary>
internal sealed record ThemeConversionSpec(
    string Family,
    string Tag,
    string SourceThemeId,
    IReadOnlyList<string> DedupedFrom,
    string Label,
    string Description,
    string Initiator,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> LocationPreconditions,
    string StatePredicate,
    string IntentionPredicate,
    string Propensity,
    OutcomeClass OutcomeClass,
    string PrimaryDimension,
    string SecondaryDimension,
    IReadOnlyList<ThemeStageSpec> Stages,
    IReadOnlyList<string> MustNot,
    /// <summary>THEMES-IGNITE: when this family may ignite (scene-opening / scene-transforming / ambient).</summary>
    string ThemeClass,
    /// <summary>THEMES-IGNITE: the additive condition a transforming theme's mid-scene ignition puts on the scene.</summary>
    string? IgnitionCondition = null);

/// <summary>
/// THEME-MODEL MIGRATION (2026-11-24, <c>THEME-MODEL.md</c> §6): the five legacy families that still carry the converted
/// five-stage guidance. The model has NINE themes; the other four (<c>affair</c>, <c>fling</c>, <c>competition</c>,
/// <c>collection</c>) are newer than the legacy library and carry their own spark and acts, so they have no phase
/// guidance to convert. The three families that were never themes are gone from this table:
/// <c>public-facade-exhibition</c> (display + concealment is themes 1 and 2, no combo), <c>public-discovery</c>
/// (discovery is the branch of whichever theme is running, not a theme) and <c>brief-disappearance</c> (a mode of theme 2,
/// whose acts are tagged <c>theme:public-facade</c> by <see cref="ThemeFocusActConverter"/>).
/// <para>
/// The label and description are read from <see cref="ThemeBundleCatalog"/>, so the chain situation and the bundle the
/// operator sees on the create screen use the model's name and definition. The phase guidance rows and AI notes are read
/// by <see cref="ThemeStoryletConverter"/>; this catalog supplies the engine-facing shape the guidance never carried:
/// owner, roles, state gates, dimension pressure, per-stage outcomes, hard must-nots, and the family's class and
/// ignition condition.
/// </para>
/// </summary>
internal static class ThemeConversionCatalog
{
    internal const string ThemeStepFactTypeId = "theme-step";

    internal static readonly IReadOnlyList<string> StageCodes = ["spark", "pattern", "risk", "peak", "after"];

    // SPARK PRESENCE FIX (2026-11-24): a SPARK's presence/company clause is removed. The acts keep their place/together
    // requirements, and the capability gate still refuses a family with no playable or EXPECTED act; the spark no longer
    // double-gates the same presence, so a theme gets its ignition chance on every beat the cast could still bring the
    // act. Only stage 0 changes: stages 1-4 are acts and keep the authored location clauses.
    private static readonly string[] AllThree =
        ["", "together(husband, wife) and together(wife, other)",
         "together(husband, wife) and together(wife, other)", "together(husband, wife) and together(wife, other)",
         "together(husband, wife) and together(wife, other)"];

    private static readonly string[] PresentHusband =
        ["", "together(wife, other) and present(husband)",
         "together(wife, other) and present(husband)", "together(wife, other) and present(husband)",
         "together(wife, other) and present(husband)"];

    internal static readonly IReadOnlyList<ThemeConversionSpec> All =
    [
        new ThemeConversionSpec(
            Family: "exhibitionism",
            Tag: "theme:exhibitionism",
            SourceThemeId: "exhibitionism-v3",
            DedupedFrom: ["exhibitionism", "exhibitionism-v2", "exhibitionism-v3"],
            Label: ThemeBundleCatalog.Label("exhibitionism"),
            Description: ThemeBundleCatalog.Description("exhibitionism"),
            Initiator: "wife",
            Roles: ["wife", "other", "husband"],
            LocationPreconditions: PresentHusband,
            StatePredicate: "agent(wife).affect.arousal >= 20 or exists(fact('drink-taken', {a: wife}))",
            IntentionPredicate: "agent(wife).need.attention",
            Propensity: "agent(wife).disposition.receptivity / 100",
            OutcomeClass: OutcomeClass.Disclosure,
            PrimaryDimension: "agent(wife).affect.thrill",
            SecondaryDimension: "agent(wife).affect.arousal",
            Stages:
            [
                new("spark", "A first accidental exposure", null),
                new("pattern", "The exposure becomes deliberate", "fact('desire-spoken', {a: wife, b: other}, channel: 'Private')"),
                new("risk", "A near miss at the edge of the cover", "fact('near-discovery', {a: husband, b: wife}, channel: 'Private')"),
                new("peak", "The display she cannot take back", "fact('wife-desire-others', {a: wife, b: other}, channel: 'Private')"),
                new("after", "The compulsion rests, but it is not gone", null),
            ],
            MustNot:
            [
                "public nudity",
                "exposure the husband can see",
                "the exposure acknowledged out loud between them",
                "a full sexual encounter while the display is still merely visual",
                "a strip show for strangers",
            ],
            ThemeClass: "scene-transforming",
            IgnitionCondition: "Someone is watching, or could be: the risk of being seen is part of the act."),

        new ThemeConversionSpec(
            Family: "public-facade",
            Tag: "theme:public-facade",
            SourceThemeId: "infidelity-public-facade-v4",
            DedupedFrom: ["infidelity-public-facade-v3", "infidelity-public-facade-v4"],
            Label: ThemeBundleCatalog.Label("public-facade"),
            Description: ThemeBundleCatalog.Description("public-facade"),
            Initiator: "wife",
            Roles: ["wife", "other", "husband"],
            LocationPreconditions: AllThree,
            StatePredicate: "agent(wife).affect.arousal >= 20",
            IntentionPredicate: "agent(wife).affect.arousal",
            Propensity: "agent(wife).disposition.receptivity / 100",
            OutcomeClass: OutcomeClass.Disclosure,
            PrimaryDimension: "agent(wife).affect.arousal",
            SecondaryDimension: "agent(husband).affect.tension",
            Stages:
            [
                new("spark", "A deniable touch in company", null),
                new("pattern", "The act behind the social surface", "fact('desire-spoken', {a: wife, b: other}, channel: 'Private')"),
                new("risk", "The husband turns at the wrong moment", "fact('near-discovery', {a: husband, b: wife}, channel: 'Private')"),
                new("peak", "Composure through the release", "fact('forbidden-touch', {a: wife, b: other}, channel: 'Private')"),
                new("after", "The facade settles back into place", null),
            ],
            MustNot:
            [
                "a private room or a closed door",
                "the husband noticing the act",
                "an explicit act in plain sight of strangers",
                "a visible break in the wife's composure",
                "a scene that removes the social setting",
            ],
            ThemeClass: "scene-transforming",
            IgnitionCondition: "Someone else is in the room, close enough to turn and see."),

        new ThemeConversionSpec(
            Family: "threesome-exclusion",
            Tag: "theme:threesome-exclusion",
            SourceThemeId: "threesome-spontaneous-exclusion-v4",
            DedupedFrom: ["threesome-spontaneous-exclusion", "threesome-spontaneous-exclusion-v2",
                "threesome-spontaneous-exclusion-v3", "threesome-spontaneous-exclusion-v4"],
            Label: ThemeBundleCatalog.Label("threesome-exclusion"),
            Description: ThemeBundleCatalog.Description("threesome-exclusion"),
            Initiator: "husband",
            Roles: ["husband", "wife", "other"],
            LocationPreconditions: AllThree,
            StatePredicate: "agent(husband).need.novelty >= 30",
            IntentionPredicate: "agent(husband).need.novelty",
            Propensity: "agent(husband).need.novelty / 100",
            OutcomeClass: OutcomeClass.Crossing,
            PrimaryDimension: "agent(wife).affect.arousal",
            SecondaryDimension: "agent(husband).affect.tension",
            Stages:
            [
                new("spark", "The fantasy is raised", null),
                new("pattern", "The plan becomes real", "fact('consensual-contact', {a: wife, b: other}, channel: 'Private')"),
                new("risk", "The first subtle preference", "fact('husband-arousal', {a: husband, b: wife}, channel: 'Private')"),
                new("peak", "The husband becomes the observer", "fact('exclusion-felt', {a: husband, b: wife}, channel: 'Private')"),
                new("after", "The return and the debrief", "fact('deep-regret', {a: wife, b: husband}, channel: 'Private')"),
            ],
            MustNot:
            [
                "intentional humiliation",
                "an angry husband",
                "a malicious wife who knows what she is doing",
                "male-on-male contact",
                "the exclusion imposed from the start",
            ],
            ThemeClass: "scene-transforming",
            IgnitionCondition: "The husband is in the room, outside the circle, and can see what he is not part of."),

        new ThemeConversionSpec(
            Family: "stag-vixen",
            Tag: "theme:stag-vixen",
            SourceThemeId: "threesome-stag-vixen",
            DedupedFrom: ["threesome-stag-vixen"],
            Label: ThemeBundleCatalog.Label("stag-vixen"),
            Description: ThemeBundleCatalog.Description("stag-vixen"),
            Initiator: "husband",
            Roles: ["husband", "wife", "other"],
            LocationPreconditions: AllThree,
            StatePredicate: "agent(husband).need.novelty >= 30",
            IntentionPredicate: "agent(husband).need.novelty",
            Propensity: "agent(husband).need.novelty / 100",
            OutcomeClass: OutcomeClass.Crossing,
            PrimaryDimension: "agent(wife).affect.arousal",
            SecondaryDimension: "agent(husband).affect.arousal",
            Stages:
            [
                new("spark", "The joke that is not only a joke", null),
                new("pattern", "The choice and the agreement", "fact('consensual-contact', {a: wife, b: other}, channel: 'Private')"),
                new("risk", "The first touch with both men present", "fact('mutual-engagement', {a: husband, b: wife}, channel: 'Private')"),
                new("peak", "The shared encounter", "fact('shared-pleasure', {a: husband, b: wife}, channel: 'Private')"),
                new("after", "Afterwards, together", "fact('no-exclusion', {a: husband, b: wife}, channel: 'Private')"),
            ],
            MustNot:
            [
                "male-on-male contact",
                "exclusion of the husband",
                "public display",
                "a hidden or secret encounter",
                "a jealous or humiliated husband",
            ],
            ThemeClass: "scene-transforming",
            IgnitionCondition: "Both men are present and the room knows what is happening."),

        new ThemeConversionSpec(
            Family: "wife-reawakening",
            Tag: "theme:wife-reawakening",
            SourceThemeId: "wife-reawakening",
            DedupedFrom: ["wife-reawakening"],
            Label: ThemeBundleCatalog.Label("wife-reawakening"),
            Description: ThemeBundleCatalog.Description("wife-reawakening"),
            Initiator: "other",
            Roles: ["other", "wife", "husband"],
            LocationPreconditions: PresentHusband,
            StatePredicate: "agent(wife).need.attention >= 40",
            IntentionPredicate: "agent(other).need.attention",
            Propensity: "agent(other).drive.pursuit / 100",
            OutcomeClass: OutcomeClass.Disclosure,
            PrimaryDimension: "agent(wife).need.attention",
            SecondaryDimension: "agent(wife).affect.arousal",
            Stages:
            [
                new("spark", "The first time she is seen", null),
                new("pattern", "The emotional affair deepens", "fact('desire-spoken', {a: wife, b: other}, channel: 'Private')"),
                new("risk", "The boundary she lets happen", "fact('forbidden-touch', {a: wife, b: other}, channel: 'Private')"),
                new("peak", "The awakening made flesh", "fact('emotional-surrender', {a: wife, b: other}, channel: 'Private')"),
                new("after", "The changed woman in an ordinary room", "fact('guilt-suppressed', {a: wife, b: husband}, channel: 'Private')"),
            ],
            MustNot:
            [
                "a malicious wife",
                "an early discovery",
                "sex before the emotional affair",
                "a husband who is a villain",
                "a quick or complete return to her old restraint",
            ],
            ThemeClass: "ambient"),
    ];

    internal static ThemeConversionSpec Require(string family)
    {
        foreach (var spec in All)
        {
            if (string.Equals(spec.Family, family, StringComparison.Ordinal))
            {
                return spec;
            }
        }

        throw new DreamGenClone.Domain.RolePlay.Drama.DramaConfigurationException(
            "DRAMA-CFG-002",
            $"ThemeConversionCatalog: no theme conversion is registered for '{family}'.");
    }
}
