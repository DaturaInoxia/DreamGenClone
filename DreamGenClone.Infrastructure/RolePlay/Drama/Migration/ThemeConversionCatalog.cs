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
    IReadOnlyList<string> Recognizers,
    string Distinction);

/// <summary>
/// The nine distinct legacy theme families, deduplicated from the seventeen legacy rows. The mapping follows
/// <c>PLAYABILITY-PLAN.md</c>: one per family, the highest enabled version except where a combination theme is genuinely
/// distinct (Public Facade &amp; Exhibition) or where a single non-versioned theme has no sibling (Public Discovery,
/// NTR Open World, Stag &amp; Vixen, The Wife's Reawakening).
/// <para>
/// The phase guidance rows and AI notes are read by <see cref="ThemeStoryletConverter"/>; this catalog supplies the
/// engine-facing shape the guidance never carried: owner, roles, state gates, dimension pressure, per-stage outcomes,
/// hard must-nots, and the recognizers the tendency leans into.
/// </para>
/// </summary>
internal static class ThemeConversionCatalog
{
    internal const string ThemeStepFactTypeId = "theme-step";
    internal const string ThemeStepThemeArg = "theme";
    internal const string ThemeStepCodeArg = "code";

    internal static readonly IReadOnlyList<string> StageCodes = ["spark", "pattern", "risk", "peak", "after"];

    private static readonly string[] AllThree =
        ["together(husband, wife) and together(wife, other)", "together(husband, wife) and together(wife, other)",
         "together(husband, wife) and together(wife, other)", "together(husband, wife) and together(wife, other)",
         "together(husband, wife) and together(wife, other)"];

    private static readonly string[] WifeHusbandThenOther =
        ["together(wife, husband) and present(other) and exists(fact('stepped-out', {a: other}))",
         "together(wife, other) and present(husband)",
         "together(wife, other) and present(husband)", "together(wife, other) and present(husband)",
         "present(wife) and present(husband)"];

    private static readonly string[] PresentHusband =
        ["together(wife, other) and present(husband)", "together(wife, other) and present(husband)",
         "together(wife, other) and present(husband)", "together(wife, other) and present(husband)",
         "together(wife, other) and present(husband)"];

    private static readonly string[] PublicDiscovery =
        ["present(husband) and together(wife, other)", "present(husband) and together(wife, other)",
         "present(husband) and together(wife, other)", "present(husband) and together(wife, other)",
         "present(husband) and present(wife)"];

    internal static readonly IReadOnlyList<ThemeConversionSpec> All =
    [
        new ThemeConversionSpec(
            Family: "exhibitionism",
            Tag: "theme:exhibitionism",
            SourceThemeId: "exhibitionism-v3",
            DedupedFrom: ["exhibitionism", "exhibitionism-v2", "exhibitionism-v3"],
            Label: "Exhibitionism",
            Description: "A wife discovers that being seen by another man ignites an unexpected thrill, and the "
                + "compulsion grows from an embarrassed accident into deliberately engineered exposure.",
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
            Recognizers: ["arc.affair", "arc.discovery"],
            Distinction: "The wife exposes herself to one chosen man, hidden from her husband; the exposure itself is "
                + "the act, and the compulsion is the engine."),

        new ThemeConversionSpec(
            Family: "brief-disappearance",
            Tag: "theme:brief-disappearance",
            SourceThemeId: "infidelity-brief-disappearance-v3",
            DedupedFrom: ["infidelity-brief-disappearance", "infidelity-brief-disappearance-v2",
                "infidelity-brief-disappearance-v3"],
            Label: "Infidelity with Brief Disappearance",
            Description: "The wife slips away from a social event for short, escalating encounters and returns composed, "
                + "managing excuses and the contrast between the hidden room and the husband she rejoins.",
            Initiator: "wife",
            Roles: ["wife", "other", "husband"],
            LocationPreconditions: WifeHusbandThenOther,
            StatePredicate: "agent(wife).need.attention >= 30",
            IntentionPredicate: "agent(wife).need.attention",
            Propensity: "agent(wife).disposition.receptivity / 100",
            OutcomeClass: OutcomeClass.Presence,
            PrimaryDimension: "agent(wife).affect.thrill",
            SecondaryDimension: "agent(husband).affect.tension",
            Stages:
            [
                new("spark", "The first slip away", null, Movement: "move_to('wife', 'other')"),
                new("pattern", "The disappearances become a pattern", "fact('excuse-cover', {a: wife, b: husband}, channel: 'Private')"),
                new("risk", "The return that nearly goes wrong", "fact('near-discovery', {a: husband, b: wife}, channel: 'Private')"),
                new("peak", "The encounter behind the excuse", "fact('forbidden-touch', {a: wife, b: other}, channel: 'Private')"),
                new("after", "Back in the room, the secret intact", null, Movement: "move_to('wife', 'husband')"),
            ],
            MustNot:
            [
                "a disappearance the husband plainly sees through",
                "a discovery during the event",
                "an implausibly long absence",
                "an encounter in a place with no plausible cover",
                "a return that skips the husband entirely",
            ],
            Recognizers: ["arc.affair"],
            Distinction: "The encounters happen during the same social event, with the husband present and unaware; the "
                + "departure and composed return are the defining beats."),

        new ThemeConversionSpec(
            Family: "public-discovery",
            Tag: "theme:public-discovery",
            SourceThemeId: "infidelity-public-discovery",
            DedupedFrom: ["infidelity-public-discovery"],
            Label: "Infidelity with Public Discovery",
            Description: "The husband discovers the transgression or already knows, and the public setting constrains "
                + "what he can do about it; the emotional fallout, not the sex, is the centre.",
            Initiator: "husband",
            Roles: ["husband", "wife", "other"],
            LocationPreconditions: PublicDiscovery,
            StatePredicate: "agent(husband).affect.jealousy >= 5 or exists(fact('desire-spoken', {a: wife, b: other}))",
            IntentionPredicate: "agent(husband).affect.jealousy",
            Propensity: "agent(husband).affect.jealousy / 100",
            OutcomeClass: OutcomeClass.Perception,
            PrimaryDimension: "agent(husband).affect.jealousy",
            SecondaryDimension: "agent(husband).affect.tension",
            Stages:
            [
                new("spark", "A suspicion that will not settle", "fact('suspected', {a: husband, b: wife}, channel: 'Private')",
                    [
                        "The husband notices something that does not fit and begins to watch.",
                        "He is in public, among people, with no safe way to react.",
                        "The wife does not know yet that he is looking.",
                    ]),
                new("pattern", "He finds the evidence", "fact('evidence-found', {a: husband, b: wife}, channel: 'Private')",
                    [
                        "He sees, hears, or finds something that confirms what he feared.",
                        "His body reacts before his mind does: shaking, nausea, rage, or numbness.",
                        "He decides whether to confront now, wait, or pretend nothing happened.",
                    ]),
                new("risk", "Knowing while the room stays normal", "fact('near-discovery', {a: husband, b: wife}, channel: 'Private')",
                    [
                        "The knowledge sits under the social surface; he cannot make a scene.",
                        "The wife may sense that something is wrong, or remain unaware.",
                        "The other man is inside the same room and outside the marriage.",
                    ]),
                new("peak", "The confrontation or the revelation", "fact('discovered', {a: husband, b: wife}, channel: 'Private')",
                    [
                        "The emotional peak is the confrontation or the moment knowledge is shared, not the sex.",
                        "The wife reacts with shock, guilt, denial, or defensiveness.",
                        "The other man is caught in the middle and may withdraw.",
                    ]),
                new("after", "What cannot be unknown", null,
                    [
                        "The relationship is permanently altered by what he knows.",
                        "Trust must be rebuilt or the relationship ends.",
                        "The knowledge cannot be unknown, and the future carries it.",
                    ]),
            ],
            MustNot:
            [
                "voyeuristic arousal",
                "a quick resolution of the betrayal",
                "a wife who is instantly and completely remorseful",
                "a consensual arrangement",
                "an emotional processing that the prose skips",
            ],
            Recognizers: ["arc.discovery"],
            Distinction: "The husband knows or finds out; the story is the betrayal and its emotional fallout in a public "
                + "setting, never titillation at what he sees."),

        new ThemeConversionSpec(
            Family: "public-facade",
            Tag: "theme:public-facade",
            SourceThemeId: "infidelity-public-facade-v4",
            DedupedFrom: ["infidelity-public-facade-v3", "infidelity-public-facade-v4"],
            Label: "Infidelity with Public Facade",
            Description: "The wife carries on an intimate transgression in the shared social space while her husband is "
                + "present and unaware, and performs normalcy through every near miss.",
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
            Recognizers: ["arc.discovery"],
            Distinction: "The act stays inside the shared social space, within range of the husband; cover is body "
                + "positioning and social misdirection, not walls."),

        new ThemeConversionSpec(
            Family: "public-facade-exhibition",
            Tag: "theme:public-facade-exhibition",
            SourceThemeId: "infidelity-public-facade-exhibition",
            DedupedFrom: ["infidelity-public-facade-exhibition"],
            Label: "Public Facade & Exhibition",
            Description: "An exhibitionist compulsion and an infidelity arc run together: deliberate exposure in the "
                + "husband's blind spot, then brief disappearances when the in-plain-sight risk peaks.",
            Initiator: "wife",
            Roles: ["wife", "other", "husband"],
            LocationPreconditions: AllThree,
            StatePredicate: "agent(wife).affect.thrill >= 15",
            IntentionPredicate: "agent(wife).affect.thrill",
            Propensity: "agent(wife).disposition.receptivity / 100",
            OutcomeClass: OutcomeClass.Disclosure,
            PrimaryDimension: "agent(wife).affect.thrill",
            SecondaryDimension: "agent(husband).affect.tension",
            Stages:
            [
                new("spark", "The accidental display", null),
                new("pattern", "A deliberate flash inside the cover window", "fact('excuse-cover', {a: wife, b: husband}, channel: 'Private')"),
                new("risk", "A near miss on the return", "fact('near-discovery', {a: husband, b: wife}, channel: 'Private')"),
                new("peak", "The escape and the release", "fact('forbidden-touch', {a: wife, b: other}, channel: 'Private')"),
                new("after", "The secret holds, the compulsion rests", null),
            ],
            MustNot:
            [
                "public nudity",
                "a private-room retreat for the in-plain-sight display",
                "the husband seeing the display or the act",
                "a visible break in composure",
                "an excuse that the husband obviously disbelieves",
            ],
            Recognizers: ["arc.discovery", "arc.affair"],
            Distinction: "The exposure and the disappearance are one arc: what she displays in the open is followed by "
                + "what she hides, and every return restores the facade."),

        new ThemeConversionSpec(
            Family: "ntr-open-world",
            Tag: "theme:ntr-open-world",
            SourceThemeId: "ntr-open-world",
            DedupedFrom: ["ntr-open-world"],
            Label: "NTR Open World",
            Description: "An open triangle of wife, husband and other man in which no outcome is prescribed; each "
                + "character's live state and intent decide whether anything happens at all.",
            Initiator: "other",
            Roles: ["other", "wife", "husband"],
            LocationPreconditions: AllThree,
            StatePredicate: "agent(wife).disposition.receptivity >= 40",
            IntentionPredicate: "agent(other).drive.pursuit",
            Propensity: "agent(other).drive.pursuit / 100",
            OutcomeClass: OutcomeClass.Disclosure,
            PrimaryDimension: "agent(wife).affect.arousal",
            SecondaryDimension: "agent(other).drive.pursuit",
            Stages:
            [
                new("spark", "The three in one orbit", null,
                    [
                        "The three are in the same orbit: the wife is the hinge, the other man is drawn to her, and the husband is a steady presence.",
                        "Whether she feels seen, desired, or taken for granted is read from her state, not declared.",
                        "The other man's approach and the husband's response are inputs, not fixed plot points.",
                    ]),
                new("pattern", "The triangle in motion", "fact('desire-spoken', {a: wife, b: other}, channel: 'Private')",
                    [
                        "The triangle is in motion because the characters' states have brought them together.",
                        "The other man's pursuit may land, stall, or meet resistance.",
                        "The husband may notice, suspect, enable, or remain blind; his state decides.",
                    ]),
                new("risk", "The line she may or may not cross", "fact('tension-spike', {a: wife, b: husband}, channel: 'Private')",
                    [
                        "The wife's willingness decides whether a line is crossed, and how far.",
                        "A held boundary or a near miss is as valid as a fall.",
                        "Nothing is forced: the open world allows nothing to happen.",
                    ]),
                new("peak", "The point of decision", "fact('betrayal-committed', {a: wife, b: other}, channel: 'Private')",
                    [
                        "The point of decision is here: consummation, refusal, or a deliberate step back are all valid.",
                        "If she crosses, write it in full sensory detail; if she does not, write the refusal with equal weight.",
                        "The husband's response is state-driven, never a scripted reveal.",
                    ]),
                new("after", "The state carried forward", "fact('emotional-transference', {a: wife, b: other}, channel: 'Private')",
                    [
                        "The aftermath is carried by the post-event state, not by narration about what it meant.",
                        "If something happened, desire, loyalty, guilt, or thrill shift accordingly.",
                        "If nothing happened, the triangle remains unresolved and continues.",
                    ]),
            ],
            MustNot:
            [
                "a forced outcome",
                "a predetermined direction",
                "a wife who must cheat",
                "a husband who must remain oblivious",
                "a narrator who explains what the encounter meant",
            ],
            Recognizers: ["arc.sanctioned", "arc.affair"],
            Distinction: "The theme is an arena, not a script: the wife's state and the three role intents decide whether "
                + "this becomes a glance, an affair, a discovery, or nothing at all."),

        new ThemeConversionSpec(
            Family: "threesome-exclusion",
            Tag: "theme:threesome-exclusion",
            SourceThemeId: "threesome-spontaneous-exclusion-v4",
            DedupedFrom: ["threesome-spontaneous-exclusion", "threesome-spontaneous-exclusion-v2",
                "threesome-spontaneous-exclusion-v3", "threesome-spontaneous-exclusion-v4"],
            Label: "Spontaneous Threesome Exclusion",
            Description: "A husband proposes a shared threesome; as his wife is caught up in the other man, his part "
                + "fades until he is watching from outside a scene he cannot re-enter.",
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
            Recognizers: ["arc.sanctioned"],
            Distinction: "The exclusion is natural and unintentional, not cuckold degradation: the husband is hurt and "
                + "aroused, never enraged, and the wife is genuinely caught up."),

        new ThemeConversionSpec(
            Family: "stag-vixen",
            Tag: "theme:stag-vixen",
            SourceThemeId: "threesome-stag-vixen",
            DedupedFrom: ["threesome-stag-vixen"],
            Label: "Stag & Vixen Threesome",
            Description: "A fully shared, consensual MFM threesome in which both men stay active and the wife is the "
                + "centre of attention; no one is excluded and nothing is hidden.",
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
            Recognizers: ["arc.sanctioned"],
            Distinction: "Everyone is in it together: both men participate throughout, and the wife is the shared centre "
                + "rather than the prize."),

        new ThemeConversionSpec(
            Family: "wife-reawakening",
            Tag: "theme:wife-reawakening",
            SourceThemeId: "wife-reawakening",
            DedupedFrom: ["wife-reawakening"],
            Label: "The Wife's Reawakening",
            Description: "A devoted wife who has been loved but no longer wanted is seen again by another man, and the "
                + "crack in her loyalty widens into an awakening she never allowed herself.",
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
            Recognizers: ["arc.affair"],
            Distinction: "The catalyst is emotional, not physical: she is taken for granted and longs to be desired, and "
                + "the husband is loving but unseeing rather than cruel."),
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
