using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Editors;

/// <summary>
/// B-170 T-S2-51/52 / EDITORS-S2 sections 3.1-3.4: stable ids for the purpose-built cards. A component switches on these
/// ids for the controls the generic form cannot provide (a check row, the couple block, the locked hard-limits card), so
/// a card cannot silently lose its purpose-built control when its title is reworded.
/// </summary>
public static class PurposeBuiltCardIds
{
    public const string WhoStarts = "who-starts";
    public const string Roles = "roles";
    public const string Situation = "situation";
    public const string Participants = "participants";
    public const string Tags = "tags";
    public const string Checks = "checks";
    public const string Effects = "effects";
    public const string Contract = "contract";
    public const string Pacing = "pacing";
    public const string Repetition = "repetition";
    public const string StoryletMilestones = "storylet-milestones";
    public const string Closing = "closing";
    public const string Betrayal = "betrayal";

    public const string RecognizerMilestones = "recognizer-milestones";
    public const string Episodes = "episodes";
    public const string Basins = "basins";
    public const string UnnamedBasin = "unnamed-basin";

    public const string TagWeights = "tag-weights";
    public const string Recognizers = "recognizers";
    public const string Distinction = "distinction";
    public const string InfluenceCap = "influence-cap";

    public const string Layer = "layer";
    public const string Ranges = "ranges";
    public const string PresetTags = "preset-tags";
    public const string Pools = "pools";
    public const string Couple = "couple";
    public const string PresetVoice = "preset-voice";

    public const string Identity = "identity";
    public const string Presets = "presets";
    public const string Narrow = "narrow";
    public const string HardLimits = "hard-limits";
    public const string StatedFacts = "stated-facts";
    public const string DefinitionVoice = "definition-voice";
    public const string SpeechProfile = "speech-profile";
    public const string SpeechOptions = "speech-options";
    public const string Appearance = "appearance";
}

/// <summary>
/// One purpose-built card. <see cref="FieldPaths"/> are the payload property roots the card renders (the descriptor's
/// top-level paths), so a card either renders them through the framework field renderers or through its own control —
/// and no payload property can be dropped from the screen (asserted by <c>PurposeBuiltEditorLayoutTests</c>).
/// </summary>
public sealed record PurposeBuiltCard(string Id, string Title, string Help, IReadOnlyList<string> FieldPaths);

/// <summary>
/// The purpose-built layout of one catalog kind: its cards, in reading order, and the previews it mounts (drawn from
/// the kind descriptor's preview list and the previews <c>DramaPreviewPanel</c> renders).
/// </summary>
public sealed record PurposeBuiltEditorLayout(
    string CatalogKind,
    string Intro,
    IReadOnlyList<PurposeBuiltCard> Cards,
    IReadOnlyList<string> PreviewKinds);

/// <summary>
/// B-170 T-S2-51/52 / EDITORS-S2 section 3: the five purpose-built screens. The layouts are static data (a card's title,
/// help, and field roots) so the components stay markup and the tests can assert that every descriptor field of every
/// purpose-built kind is reachable and that no card names a field the payload does not have.
/// <para>
/// A layout is not a second descriptor: labels, help, examples, renderers, reference kinds, and CEL contexts still come
/// from <see cref="DramaKindDescriptors"/>. A layout only groups those fields into the cards EDITORS-S2 section 3 names
/// and marks where a purpose-built control replaces the generic one.
/// </para>
/// </summary>
public static class PurposeBuiltEditors
{
    /// <summary>
    /// The select value for a world initiator. It is not a role name: role names are operator-authored content, and this
    /// value is only ever written to the initiator selector's control.
    /// </summary>
    public const string WorldInitiator = "__world";

    private static readonly SortedDictionary<string, PurposeBuiltEditorLayout> Layouts = Build();

    /// <summary>Every purpose-built kind's layout, in kind order.</summary>
    public static IReadOnlyDictionary<string, PurposeBuiltEditorLayout> All => Layouts;

    /// <summary>True when <paramref name="catalogKind"/> has a purpose-built screen.</summary>
    public static bool IsPurposeBuilt(string catalogKind) => Layouts.ContainsKey(catalogKind);

    /// <summary>The layout for <paramref name="catalogKind"/>; an unknown kind is a configuration error.</summary>
    public static PurposeBuiltEditorLayout Get(string catalogKind)
    {
        ArgumentNullException.ThrowIfNull(catalogKind);
        if (Layouts.TryGetValue(catalogKind, out var layout))
        {
            return layout;
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"Kind='{catalogKind}': no purpose-built editor is registered for this catalog kind.");
    }

    /// <summary>Looks up a layout without throwing, for dispatch and tests.</summary>
    public static bool TryGet(string catalogKind, out PurposeBuiltEditorLayout layout)
        => Layouts.TryGetValue(catalogKind, out layout!);

    /// <summary>
    /// The descriptor fields a card renders through <c>DramaField</c>: every top-level descriptor field whose payload
    /// property root the card claims.
    /// </summary>
    public static IReadOnlyList<DramaFieldDescriptor> GenericFields(PurposeBuiltEditorLayout layout, PurposeBuiltCard card)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(card);

        var descriptor = DramaKindDescriptors.Get(layout.CatalogKind);
        var fields = new List<DramaFieldDescriptor>();
        foreach (var section in descriptor.Sections)
        {
            foreach (var field in section.Fields)
            {
                if (Claims(card, DramaFieldPath.Root(field.JsonPath)))
                {
                    fields.Add(field);
                }
            }
        }

        return fields;
    }

    /// <summary>True when the card renders the payload property <paramref name="root"/>.</summary>
    public static bool Claims(PurposeBuiltCard card, string root)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(root);

        foreach (var path in card.FieldPaths)
        {
            if (string.Equals(path, root, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// One descriptor field by its full path (dotted for nested objects; list rows are addressed without an index). The
    /// purpose-built controls read the label, help, example, bounds, and reference kind from here so help is authored once.
    /// </summary>
    public static DramaFieldDescriptor Field(PurposeBuiltEditorLayout layout, string jsonPath)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(jsonPath);

        foreach (var pair in Flatten(layout.CatalogKind))
        {
            if (string.Equals(pair.Path, jsonPath, StringComparison.Ordinal))
            {
                return pair.Field;
            }
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"Kind='{layout.CatalogKind}', Field='{jsonPath}': the purpose-built editor names a field the descriptor does not define.");
    }

    /// <summary>
    /// The arc recognizer milestone fact pattern as an editable CEL predicate. DATA-MODEL 3.2 types
    /// <c>milestones[].factPattern</c> as <c>Cel&lt;bool&gt;</c> and the recognizer parses it with
    /// <c>DreamGenClone.Domain.RolePlay.Drama.Cel.CelParser</c>,
    /// so the purpose-built editor edits it through the CEL editor (with the ArcRecognizer context and the role bindings)
    /// even though the generic descriptor still renders it as text.
    /// </summary>
    public static DramaFieldDescriptor FactPatternField(PurposeBuiltEditorLayout layout)
    {
        var field = Field(layout, "milestones.factPattern");
        return field with
        {
            Editor = DramaFieldEditor.Cel,
            CelContext = DramaCelContext.ArcRecognizer,
            Example = "exists(fact('intimacy-step', {a: wife, b: dean}))",
        };
    }

    private static IReadOnlyList<(string Path, DramaFieldDescriptor Field)> Flatten(string catalogKind)
    {
        var flattened = new List<(string, DramaFieldDescriptor)>();
        foreach (var section in DramaKindDescriptors.Get(catalogKind).Sections)
        {
            foreach (var field in section.Fields)
            {
                Flatten(field, field.JsonPath, flattened);
            }
        }

        return flattened;
    }

    private static void Flatten(DramaFieldDescriptor field, string path, List<(string, DramaFieldDescriptor)> flattened)
    {
        flattened.Add((path, field));
        if (field.Fields is null)
        {
            return;
        }

        foreach (var child in field.Fields)
        {
            Flatten(child, path + "." + child.JsonPath, flattened);
        }
    }

    private static SortedDictionary<string, PurposeBuiltEditorLayout> Build()
    {
        var layouts = new SortedDictionary<string, PurposeBuiltEditorLayout>(StringComparer.Ordinal);
        Add(layouts, Storylet());
        Add(layouts, ArcRecognizer());
        Add(layouts, TendencyBundle());
        Add(layouts, CharacterPreset());
        Add(layouts, CharacterDefinition());
        return layouts;
    }

    private static void Add(IDictionary<string, PurposeBuiltEditorLayout> layouts, PurposeBuiltEditorLayout layout)
        => layouts.Add(layout.CatalogKind, layout);

    private static PurposeBuiltEditorLayout Storylet() => new(
        CatalogKinds.Storylet,
        "A situation: someone wants something, the state allows it, and the check outcomes are decided before the prose is written. Nothing here reads or moves an arc (I-18).",
        [
            new PurposeBuiltCard(
                PurposeBuiltCardIds.WhoStarts,
                "Who starts it",
                "A situation happens because someone wants it. Pick the role whose intention starts it, or mark it a world storylet that starts because the clock or presence changed. A world storylet has no intention (A-39).",
                ["initiator", "intention"]),
            new PurposeBuiltCard(
                PurposeBuiltCardIds.Roles,
                "Who takes part",
                "Every role is a local binding name. Eligibility is CEL over the agent bound to that name; the order sets the reading order of positions.",
                ["roles"]),
            new PurposeBuiltCard(
                PurposeBuiltCardIds.Situation,
                "When it can happen",
                "Only state and committed facts. Counts, steps, phases, and arc positions are not eligible evidence; interest may read recent.* and nothing else may. The location is the place the beat happens in (empty: where the initiator is), and every bound role must be there or be brought by a declared move effect. A relocation is the scenario-relative form of that declaration ('private', 'private-if-needed', 'private-room'): the beat happens in the place the policy resolves and takes its bound roles there. An arena is the schedule-relative form: the beat happens in the place the named ACTIVITY (the Scenario Setup's Schedule) names at this minute, and it is ineligible while that activity is closed. A requiresSurface is the room's affordance ('table', 'bed', 'counter', ...): the beat is ineligible where the place does not declare it (surface:<name>), and the reason is journaled on a live theme's reservation line. An exclusive pair means the beat's intimacy belongs to its two roles and nobody else. A group scene means THREE OR MORE principals are in one room: the contract names every participant and every staged pair, each participant's boundaries are stated, and the commit journals who was present so the scene boundary opens one encounter for the group. A theme entry also declares its class, its stage, and (for a transforming theme) the condition a mid-scene ignition adds. A world storylet may declare that it ENDS THE DAY (a multi-day span closes the day there and the sleep carries the clock to the next morning; a one-night span ignores it, and a character-initiated beat may not declare it).",
                ["preconditions", "interest", "location", "relocation", "arena", "requiresSurface", "exclusivePair", "groupScene", "mechanics", "stopPoint", "groupParticipants", "themeClass", "themeStage", "themeCondition", "dayEnd"]),
            new PurposeBuiltCard(
                PurposeBuiltCardIds.Participants,
                "Participants & Binding",
                "Declare the other-man cardinality, pool scope, husband relationship, shared-encounter eligibility, and authored budget cost. Multi-man beats must use AllCurrent or AtLeast beyond two men; missing participant settings are not inferred.",
                ["participantSpec"]),
            new PurposeBuiltCard(
                PurposeBuiltCardIds.Tags,
                "Tags, agendas, and tendency terms",
                "Tags are the vocabulary terms a TendencyBundle biases. A tendency multiplies salience; it never makes the storylet eligible.",
                ["tags"]),
            new PurposeBuiltCard(
                PurposeBuiltCardIds.Checks,
                "What can happen",
                "Outcomes are decided before prose. Each check names its load-bearing class, the role whose propensity is tested, and the outcomes with their prose contract.",
                ["checks"]),
            new PurposeBuiltCard(
                PurposeBuiltCardIds.Effects,
                "Effects",
                "Effects run when the storylet commits, before any outcome-specific effect. They are CEL, never prose.",
                ["effects"]),
            new PurposeBuiltCard(
                PurposeBuiltCardIds.Contract,
                "What the prose must do",
                "The contract describes only this moment. The stop condition ends the moment; it is never a stage transition.",
                ["contract"]),
            new PurposeBuiltCard(
                PurposeBuiltCardIds.Pacing,
                "Pacing and heat",
                "Tempo is how the beat is paced. The scene duration and the gap are what move the clock; the intensity band is an envelope the moment permits, never a command to escalate.",
                ["tempo", "duration", "gap", "intensityBand"]),
            new PurposeBuiltCard(
                PurposeBuiltCardIds.Betrayal,
                "The cheating gradient",
                "THE CHEATING GRADIENT: how much of a betrayal this beat's act is. Author it on every act-bearing storylet and nowhere else. It is one authored number - the per-act willingness ceiling, the journaled betrayal record, her self-justification, the guilt, the confession and the discovery all read it, so a handjob and intercourse are not the same event.",
                ["betrayalGravity", "betrayalWhat"]),
            new PurposeBuiltCard(
                PurposeBuiltCardIds.Repetition,
                "Repetition",
                "A cooldown only suppresses repetition: it never schedules, ranks, or gates a situation (A-40). At least one of minutes or steps is required.",
                ["cooldown"]),
            new PurposeBuiltCard(
                PurposeBuiltCardIds.StoryletMilestones,
                "What it records",
                "Milestones record what happened for an arc recognizer. They never move an arc to a next position and nothing in selection reads them (A-38).",
                ["milestones"]),
            new PurposeBuiltCard(
                PurposeBuiltCardIds.Closing,
                "Closing",
                "Only a closing storylet names basins. It is scheduled by completion, never drawn by ordinary selection (A-42).",
                ["closesBasins"]),
        ],
        [
            DramaPreviewKinds.EligibleNow,
            DramaPreviewKinds.SelectionSimulator,
            DramaPreviewKinds.Propensity,
            DramaPreviewKinds.HeadlessWhatIf,
            DramaPreviewKinds.UsedBy,
        ]);

    private static PurposeBuiltEditorLayout ArcRecognizer() => new(
        CatalogKinds.ArcRecognizer,
        "Observes milestones and ending basins. It observes, never steers: nothing declared here makes a storylet eligible, changes a propensity, or moves a position (A-38).",
        [
            new PurposeBuiltCard(
                PurposeBuiltCardIds.Roles,
                "Roles",
                "The roles an arc instance binds. The same names are used by milestone fact patterns and basin predicates.",
                ["roles"]),
            new PurposeBuiltCard(
                PurposeBuiltCardIds.RecognizerMilestones,
                "Milestones",
                "A milestone is recorded when its fact pattern holds. Moments are not stages: any order is valid and none is required.",
                ["milestones"]),
            new PurposeBuiltCard(
                PurposeBuiltCardIds.Episodes,
                "Episodes",
                "An optional re-entrant episode. Its start names one of this recognizer's milestones; its end is a CEL predicate.",
                ["episode"]),
            new PurposeBuiltCard(
                PurposeBuiltCardIds.Basins,
                "Basins",
                "At least two named ending basins. A basin maps to one O-15 ending and is selected by its predicate from the final state; it never decides prose.",
                ["basins"]),
            new PurposeBuiltCard(
                PurposeBuiltCardIds.UnnamedBasin,
                "The unnamed basin",
                "Always present and never deleted. It records an arc that ended in none of the named ways (an explicit catalog outcome, never a silent default).",
                ["unnamedBasin"]),
        ],
        [DramaPreviewKinds.UsedBy]);

    private static PurposeBuiltEditorLayout TendencyBundle() => new(
        CatalogKinds.TendencyBundle,
        "Session-level biases over storylet tags. A tendency biases selection; it never makes anything eligible and never orders situations.",
        [
            new PurposeBuiltCard(
                PurposeBuiltCardIds.TagWeights,
                "Tag weights",
                "A weight multiplies the salience of storylets carrying the tag. 1 leaves them unchanged; 0 removes the bias. Weight is a bias, never a gate.",
                ["tagWeights"]),
            new PurposeBuiltCard(
                PurposeBuiltCardIds.Recognizers,
                "Recognizers and distinction",
                "The arc recognizers this tendency is judged by in the headless what-if, the note that tells two tendencies in one scenario apart, and whether the pack has switched the bundle off.",
                ["recognizers", "scenarioDistinction", "disabled"]),
            new PurposeBuiltCard(
                PurposeBuiltCardIds.InfluenceCap,
                "Influence cap",
                "The session chooses how strongly tendencies apply, capped by the engine's tendency influence cap. The cap is engine configuration, not part of this entry (A-20).",
                []),
        ],
        [DramaPreviewKinds.UsedBy]);

    private static PurposeBuiltEditorLayout CharacterPreset() => new(
        CatalogKinds.CharacterPreset,
        "A B-193 preset for one layer: ranges genesis samples, tag pools, soft limits, and (for a marriage preset) the couple block. A preset never carries a hard limit (O-16).",
        [
            new PurposeBuiltCard(
                PurposeBuiltCardIds.Layer,
                "Layer and roles",
                "A preset belongs to one layer and applies to the roles listed here. The marriage layer carries the couple block below.",
                ["layer", "roles"]),
            new PurposeBuiltCard(
                PurposeBuiltCardIds.Ranges,
                "Dimension ranges",
                "Genesis samples each dimension inside its range. The D range rule: a converted centre +/- 10 for a single source, [min centre - 5, max centre + 5] for merged sources, clamped to the registry bounds (B-193 4.1). Every range must stay inside the dimension's registry bounds and the role's bounds (V-008).",
                ["ranges"]),
            new PurposeBuiltCard(
                PurposeBuiltCardIds.PresetTags,
                "Trait, attraction, and soft limits",
                "Trait tags are what others see; attractions are what draws this person. Soft limits are preferences genesis may sample around, never hard boundaries.",
                ["traitTags", "attractions", "softLimits"]),
            new PurposeBuiltCard(
                PurposeBuiltCardIds.Pools,
                "Desire and fantasy pools",
                "Genesis draws the count range from the weighted pool on the genesis.sample stream.",
                ["desires", "fantasies"]),
            new PurposeBuiltCard(
                PurposeBuiltCardIds.Couple,
                "The couple block",
                "Present only for a marriage preset. Frequency, variety, and initiative balance are couple-level; satisfaction, love, commitment, and resentment are per partner.",
                ["couple"]),
            new PurposeBuiltCard(
                PurposeBuiltCardIds.PresetVoice,
                "Voice",
                "How this preset sounds in prose. A character definition may inherit it.",
                ["voice"]),
        ],
        [DramaPreviewKinds.UsedBy]);

    private static PurposeBuiltEditorLayout CharacterDefinition() => new(
        CatalogKinds.CharacterDefinition,
        "A character across scenarios: identity, the preset options each layer draws from, narrowing ranges, hard limits, backstory seeds, voice, and the scenario-authored description, physical attributes, and base stats.",
        [
            new PurposeBuiltCard(
                PurposeBuiltCardIds.Identity,
                "Identity",
                "Where the character's name and look come from. A legacy character template or a scenario character needs a reference; the session persona needs none.",
                ["identity"]),
            new PurposeBuiltCard(
                PurposeBuiltCardIds.Presets,
                "Presets per layer",
                "Each layer lists the preset options genesis may draw from, with weights. One option fixes the preset; several let genesis draw one per session (B-193 4).",
                ["presets"]),
            new PurposeBuiltCard(
                PurposeBuiltCardIds.Narrow,
                "Narrowing ranges",
                "Narrowing ranges must sit inside every selected option's ranges. Genesis samples within them.",
                ["narrow"]),
            new PurposeBuiltCard(
                PurposeBuiltCardIds.HardLimits,
                "Hard limits",
                "Hard limits are edited only here, are shown locked everywhere else, and are never sampled, proposed, or edited by genesis (O-16). An empty list is explicit and valid.",
                ["hardLimits"]),
            new PurposeBuiltCard(
                PurposeBuiltCardIds.StatedFacts,
                "Backstory seeds",
                "Facts that are true from the start, seeded at genesis on the Backstory channel. One control per argument the chosen fact type declares.",
                ["statedFacts"]),
            new PurposeBuiltCard(
                PurposeBuiltCardIds.DefinitionVoice,
                "Voice",
                "How this character sounds in prose. The renderer reads it with the selected presets.",
                ["voice"]),
            new PurposeBuiltCard(
                PurposeBuiltCardIds.SpeechProfile,
                "Speech profile (D-437 / D-512 / D-525)",
                "The character's authored speech range: how much they say (vocal V0-V5), how dirty the words get (explicit X0-X3), the role-relative adoration band, and the other man's independent husband-reference band. The range is the character's standing setting, fixed before the session starts; the per-encounter mode and the per-beat bands are the engine's. Every cast member carries one.",
                ["speechProfile"]),
            new PurposeBuiltCard(
                PurposeBuiltCardIds.SpeechOptions,
                "Speech options (per session, D-437 ruling 11)",
                "Optional weighted speech profiles. When a character authors options, genesis draws one per session like the personality presets, the genesis review shows it, and the accepted seed pins it; characters without options run on the standing profile. Remove the list to let the standing profile govern.",
                ["speechOptions"]),
            new PurposeBuiltCard(
                PurposeBuiltCardIds.Appearance,
                "Description and appearance",
                "The scenario row's own descriptive material, carried unchanged. The prologue renders it so these people are themselves and not a generic couple. A generated background character has no scenario entry; its fields stay empty.",
                ["description", "physicalAttributes", "baseStats"]),
        ],
        [DramaPreviewKinds.UsedBy]);
}
