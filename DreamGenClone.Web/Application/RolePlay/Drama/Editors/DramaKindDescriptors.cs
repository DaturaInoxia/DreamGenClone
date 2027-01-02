using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using PayloadTypes = DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Editors;

/// <summary>
/// B-170 EDITORS-S2 sections 1 and 8 (I-16): one descriptor for every S2 catalog kind. Each field names its payload path,
/// its renderer, its help text, and a real example; reference fields name the catalog kind they resolve and CEL fields
/// name their evaluation context. <c>DramaEditorChecklistTests</c> asserts the mechanical guarantees (every kind has a
/// descriptor and a template, every field has help and a resolvable example, references use pickers, CEL uses the CEL
/// editor, and the field set equals the payload record's JSON properties).
/// </summary>
public static class DramaKindDescriptors
{
    private static readonly SortedDictionary<string, DramaKindDescriptor> Descriptors = Build();

    /// <summary>Every S2 kind by name (<see cref="StringComparer.Ordinal"/> order).</summary>
    public static IReadOnlyDictionary<string, DramaKindDescriptor> All => Descriptors;

    /// <summary>Returns the descriptor for <paramref name="kind"/>; an unknown kind is a configuration error.</summary>
    public static DramaKindDescriptor Get(string kind)
    {
        if (Descriptors.TryGetValue(kind, out var descriptor))
        {
            return descriptor;
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"Kind='{kind}': no guided-editor descriptor is registered for this catalog kind.");
    }

    /// <summary>Looks up a descriptor without throwing, for tab lists and tests.</summary>
    public static bool TryGet(string kind, out DramaKindDescriptor descriptor)
        => Descriptors.TryGetValue(kind, out descriptor!);

    /// <summary>The seeded entries a new entry of <paramref name="kind"/> can start from.</summary>
    public static IReadOnlyList<string> Templates(string kind) => Get(kind).TemplateEntryIds;

    private static SortedDictionary<string, DramaKindDescriptor> Build()
    {
        var descriptors = new SortedDictionary<string, DramaKindDescriptor>(StringComparer.Ordinal);

        Add(descriptors, DimensionDefinition());
        Add(descriptors, FactType());
        Add(descriptors, Storylet());
        Add(descriptors, ReasonDefinition());
        Add(descriptors, DriftRule());
        Add(descriptors, BoundaryRule());
        Add(descriptors, ArcRecognizer());
        Add(descriptors, IntensityRung());
        Add(descriptors, TimeframeProfile());
        Add(descriptors, TempoBounds());
        Add(descriptors, PacingBudget());
        Add(descriptors, ActSituation());
        Add(descriptors, ActBudgetPolicy());
        Add(descriptors, ActBudgetPolicyPacket());
        Add(descriptors, EncounterPolicy());
        Add(descriptors, VerifierPolicy());
        Add(descriptors, TendencyBundle());
        Add(descriptors, EngineSettings());
        Add(descriptors, WritingStyle());
        Add(descriptors, RoleDefinition());
        Add(descriptors, CharacterPreset());
        Add(descriptors, CharacterDefinition());
        Add(descriptors, OriginType());
        Add(descriptors, CompatibilityRule());
        Add(descriptors, GenesisRule());
        Add(descriptors, Vocabulary());
        Add(descriptors, ScenarioSetup());

        return descriptors;
    }

    private static void Add(IDictionary<string, DramaKindDescriptor> descriptors, DramaKindDescriptor descriptor)
        => descriptors.Add(descriptor.Kind, descriptor);

    // Ã¢â€â‚¬Ã¢â€â‚¬ DimensionDefinition Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬

    private static DramaKindDescriptor DimensionDefinition() => new(
        CatalogKinds.DimensionDefinition,
        "Dimension",
        "One state path: its owner, type, bounds, overflow behavior, and who may write it.",
        typeof(PayloadTypes.DimensionDefinition),
        [
            Section("Identity", "The path a CEL expression reads. The path is also the entry's identity, so renaming it means creating a new dimension.",
                TextField("path", "Path", "The dotted registry path, without its owner root (agent, dyad, couple, location, world, session).", "need.attention"),
                EnumField<DimensionOwner>("owner", "Owner", "What carries the value. Dyad values are directional unless marked symmetric.", "Agent"),
                EnumField<DimensionType>("type", "Type", "Numbers use min/max/precision; Enum needs a value list; Bool has no bounds.", "Number")),
            Section("Bounds and value", "Numeric bounds are inclusive. Overflow decides whether a write past the bound clamps or is rejected.",
                NumberField("min", "Minimum", "The lowest value this dimension may hold.", "0", false),
                NumberField("max", "Maximum", "The highest value this dimension may hold.", "100", false),
                NumberField("precision", "Precision", "Decimal places committed to the journal, from 0 to 4.", "2", false),
                TagsField("enumValues", "Enum values", "The allowed values when the type is Enum; leave empty otherwise.", "Low,Quiet,Open", false),
                BoolField("symmetric", "Symmetric", "True when the dyad value is the same in both directions; required for Dyad owners.", "true", false),
                EnumField<Overflow>("overflow", "Overflow", "Clamp keeps the value at the bound; Reject fails the step that tried to pass it.", "Clamp")),
            Section("Who may write it", "Effects paste into a step and fail at validation when the context is not listed here.",
                TagsField("writableBy", "Writable by", "The validator scopes allowed to write this path: Effect, Drift, Genesis.", "Effect,Drift,Genesis")),
            Section("Help and example", "This text is what the editor shows and what a reader of the pack sees.",
                TextField("label", "Label", "The operator-facing name of the dimension.", "Attention need"),
                TextField("help", "Help", "One or two sentences on what a high or low value means in play.", "How much attention this character needs from a partner; high values make neglect land harder."),
                TextField("example", "Example", "A concrete sentence using the value in play, shown beside the field.", "agent(becky).need.attention is 72 after a day of being ignored."))
        ],
        [DramaPreviewKinds.UsedBy],
        ["need.attention", "trust"]);

    // Ã¢â€â‚¬Ã¢â€â‚¬ FactType Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬

    private static DramaKindDescriptor FactType() => new(
        CatalogKinds.FactType,
        "Fact type",
        "A fact schema, its effects, and the influence it has only on a named perceiver.",
        typeof(PayloadTypes.FactType),
        [
            Section("Category", "Load-bearing facts belong to one of the five outcome classes; texture facts record colour without deciding anything.",
                EnumField<FactCategory>("category", "Category", "LoadBearing facts may resolve a planned outcome; Texture facts only colour the moment.", "LoadBearing"),
                EnumField<FactObservability>("observability", "Observability", "Observable when the type names an event prose can show (a telling, a touch, an arrival); Interpretive when it names a reading of a scene (attentiveness, suspicion, degradation). Only an Observable type may reject a step as a prose-originated load-bearing fact; an Interpretive one is accepted with a journaled deviation and its effects are withheld.", "Observable"),
                EnumField<OutcomeClass>("outcomeClass", "Outcome class", "Required for LoadBearing facts; the verifier uses it to check the planned outcome.", "Disclosure", false),
                EnumField<PresenceEffect>("presenceEffect", "Presence effect", "For a Presence fact type: Move relocates the character to 'loc', Arrive enters it (default: the beat's place), Depart leaves it (default: off stage). The committer applies it to agent locations like a move effect. Leave unset for a presence fact that moves nobody.", "Move", false),
                BoolField("milestoneCandidate", "Milestone candidate", "True when an arc recognizer may record this fact as a milestone.", "true"),
                TextField("extractionHint", "Extraction hint", "A plain-language hint for the extraction model: what a committed fact of this type means.", "A character discloses a secret to another character."),
                BoolField("genesisProposable", "Genesis may propose it", "True when genesis may propose a fact of this type; only the types that describe the SETUP may be proposed.", "false", false)),
            Section("Arguments", "Arguments are named and typed. A fact pattern that leaves an argument unspecified matches any value for it.",
                ListField("args", "Arguments", "One row per fact argument.", "Argument",
                    TextField("name", "Name", "The argument name used inside fact patterns and effect bindings.", "a"),
                    EnumField<FactArgType>("type", "Type", "Agent and Location resolve to bindings; Tag and Text are strings; Number is decimal.", "Agent"),
                    BoolField("required", "Required", "Require the argument in every committed fact of this type.", "true"))),
            Section("Effects", "Effects run when the fact commits. They are CEL source, never prose.",
                CelListField("effects", "Effects", "One expression per row; each must be a CEL effect such as add(...) or believe(...).", "add(agent(a).affect.guilt, 5)", DramaCelContext.FactTypeEffects),
                ListField("influence", "Influence on perceivers", "Effects applied only to a named perceiver, in addition to the fact's shared effects.", "Perceiver",
                    TextField("perceiver", "Perceiver", "The role or argument name of the agent who notices the fact.", "husband"),
                    CelListField("effects", "Effects", "One CEL effect per row, applied only to this perceiver.", "add(agent(husband).affect.jealousy, 4)", DramaCelContext.FactTypeEffects)))
        ],
        [DramaPreviewKinds.UsedBy],
        ["told", "arrived", "intimacy-step"]);

    // Ã¢â€â‚¬Ã¢â€â‚¬ Storylet Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬

    private static DramaKindDescriptor Storylet() => new(
        CatalogKinds.Storylet,
        "Storylet",
        "A situation: someone wants something, the state allows it, and the check outcomes are decided before the prose is written.",
        typeof(PayloadTypes.Storylet),
        [
            Section("Who starts it", "A situation happens because someone wants it. A world storylet starts because the clock or presence changed, not because a character wanted it.",
                TextField("initiator.role", "Initiator role", "One of this storylet's role names, or leave empty and mark it a world storylet.", "wife", false),
                BoolField("initiator.world", "World storylet", "True when the world starts the situation; leave the initiator role empty.", "false", false),
                CelField("intention.predicate", "Intention predicate", "The initiator's intention in CEL, in this storylet's context (self is the role named above).", "agent(wife).need.attention > 60", DramaCelContext.Storylet, false),
                CelField("intention.strength", "Intention strength", "A CEL decimal that scales salience, never a threshold that orders situations.", "agent(wife).need.attention / 100", DramaCelContext.Storylet, false)),
            Section("Who takes part", "Every role is a local binding name. Eligibility is CEL over the agent bound to that name.",
                ListField("roles", "Roles", "One row per role. The order sets the reading order of positions.", "Role",
                    TextField("name", "Name", "The local role name used by the initiator, checks, and effects.", "wife"),
                    CelField("eligibility", "Eligibility", "A CEL predicate the bound agent must satisfy to take this role.", "agent(wife).need.attention > 40", DramaCelContext.Storylet),
                    BoolField("renders", "Renders", "True when this role gets prose of its own in the rendered moment.", "true"),
                    NumberField("order", "Order", "Reading order of this role's position, starting at 1.", "1"))),
            Section("Participants & binding", "This explicit spec bounds dynamic other-man binding. Exact supports at most two; use AtLeast or AllCurrent for larger groups. No participant count or shared-encounter permission is inferred.",
                EnumField<ParticipantBindingMode>("participantSpec.otherMen.mode", "Other-man mode", "None binds no other men; Exact binds exactly min; AtLeast binds all eligible men from min upward; AllCurrent binds every eligible man in the current encounter.", "Exact", false),
                IntegerField("participantSpec.otherMen.min", "Minimum other men", "The authored lower bound. None requires 0; Exact, AtLeast, and AllCurrent require at least 1.", "2", 0m, 9m),
                IntegerField("participantSpec.otherMen.max", "Maximum other men", "Optional for an unbounded AtLeast or AllCurrent scope; None and Exact require a matching maximum.", "2", 0m, 9m, required: false),
                EnumField<ParticipantPoolScope>("participantSpec.otherMen.scope", "Other-man scope", "Choose any eligible pool, only current-encounter men, or men outside every current encounter.", "AnyEligiblePool", false),
                BoolField("participantSpec.otherMen.symmetricSlots", "Symmetric slots", "True when swapping other/other2 is the same semantic binding. Keep false when those slots mean different suitors or outcomes.", "false", false),
                BoolField("participantSpec.otherMen.requiresJoinConsent", "Requires join consent", "True only when this beat adds an outside man to an open encounter and the join response must be accepted.", "false", false),
                EnumField<ParticipantHusbandRole>("participantSpec.husband", "Husband relationship", "Declare whether the husband is optional, absent, an outsider, a known watcher, a participant, or otherwise present.", "Optional", false),
                BoolField("participantSpec.allowInSharedEncounter", "Allowed in shared encounter", "Explicitly allow or disallow this storylet while a shared encounter is active.", "false", false),
                IntegerField("participantSpec.budgetCost", "Budget cost", "The authored cost charged to the encounter budget; it must be a positive integer.", "1", 1m, int.MaxValue)),
            Section("When it can happen", "Only state and committed facts. Counts, phases, and arc positions are not eligible evidence.",
                CelField("preconditions", "Preconditions", "A CEL predicate over state and facts that must hold before the storylet is eligible.", "agent(wife).affect.intoxication > 20 and together(wife, dean)", DramaCelContext.Storylet),
                CelField("interest", "Interest", "A CEL decimal that ranks eligible storylets. recent.* is allowed here and only here.", "recent.tension > 0.4", DramaCelContext.Storylet),
                TagsField("tags", "Tags", "Vocabulary tags used by tendencies to bias selection.", "flirtation,public"),
                TextField("location", "Location", "The place this beat happens in, from the scenario's locations (the Scenario Setup's Places). Leave empty and the beat happens where its initiator is. A declared place that the scenario does not have fails the step by name, and every bound role must already be there (or the storylet is ineligible).", "garden", false),
                TextField("relocation", "Relocation", "A destination POLICY the engine resolves against the scenario's places, instead of the place id above (only 'private' exists: the beat happens in the scenario's most private place and takes its bound roles there, staging the walk). Use it for content shared by every scenario, which cannot name a place id. Leave empty normally; 'location' and 'relocation' are mutually exclusive.", "private", false),
                // D-123 A1 (2026-11-28): the act's mechanics and the beat's stop point are payload properties, so the editor must
                // offer a field for each - the descriptor field set is asserted to match the payload type exactly.
                TextField("mechanics.hands", "Mechanics: hands", "What the hands do in this act, in words. The contract composes it with the per-character bodies.", "her hand wrapped round his shaft", false),
                TextField("mechanics.body", "Mechanics: bodies", "Where the bodies are and what they are doing, in words.", "she sits at his hip, her other hand braced on his thigh", false),
                TextField("mechanics.sound", "Mechanics: sound", "What it sounds like.", "the wet slide of her fist, his breath catching", false),
                TextField("mechanics.response", "Mechanics: response", "How the other body answers.", "he thickens in her hand", false),
                TextField("mechanics.pacing", "Mechanics: pacing", "How it builds.", "slow to start, then steady", false),
                TextField("mechanics.stopHint", "Mechanics: stop hint", "The line the prose must stop at.", "the moment he is close but not finished", false),
                TextField("stopPoint", "Stop point", "stop-at-act (default) or finish-in-act: the plan decides whether this beat runs to the orgasm.", "stop-at-act", false),                BoolField("exclusivePair", "Exclusive pair", "When true the beat's intimacy belongs to its two rendering roles and nobody else: the contract names the pair for the writer, and a prose fact about another pair is a contradiction. Use it on any beat whose intimacy must not be handed to another present character.", "true", false),
                TextField("contract.mustIncludeByRung", "Hints by rung", "Optional per-rung instruction sets, as JSON keyed by rung (1..5): {\"3\": [\"...\"], \"4\": [\"...\"]}. A clause written for rung 2 overrides a rung-4 directive in practice, so a beat whose band spans registers should declare what the writer must deliver at each one. Leave empty to use the single mustInclude list.", "{\"4\": [\"the act itself, in plain words\"]}", false)),
            Section("What can happen", "Outcomes are decided before prose. Each check names its class, subject, and propensity; each outcome carries its effects and prose contract.",
                ListField("checks", "Checks", "One row per check. A storylet with no checks still renders its contract.", "Check",
                    TextField("id", "Id", "The check id used by the step plan and debug events.", "kiss-attempt"),
                    EnumField<OutcomeClass>("class", "Class", "The load-bearing class this check resolves.", "Crossing"),
                    TextField("subjectRole", "Subject role", "The role whose propensity is tested.", "wife"),
                    CelField("propensity", "Propensity", "A CEL decimal 0..1 built from state terms; no random draw is written here.", "agent(wife).drive.pursuit / 100", DramaCelContext.Storylet),
                    ListField("outcomes", "Outcomes", "One row per possible result of this check.", "Outcome",
                        TextField("id", "Id", "The outcome id the step plan records.", "accept"),
                        CelListField("effects", "Effects", "CEL effects applied only when this outcome is drawn.", "add(dyad(wife, dean).attraction, 5)", DramaCelContext.Storylet),
                        BoolField("endsEncounter", "Ends encounter", "True when this outcome closes the current encounter.", "false"),
                        TagsField("contract.mustInclude", "Must include", "Prose requirements for this outcome.", "She leans in first"),
                        TagsField("contract.mustNot", "Must not", "Prose prohibitions for this outcome.", "He confesses his love")))),
            Section("Scene, group, theme and betrayal", "What this beat does to the night's structure: the arena it needs, whether it stages three or more together, the theme gate it answers to, and the weight it records when it betrays.", 
                TextField("arena", "Arena", "The ACTIVITY ARENA this beat happens in, from the scenario's timetable. A beat whose arena is not live at this minute is ineligible by name (`arena:<id>`). Leave empty for a beat that happens wherever its initiator is.", "cards", false),
                BoolField("groupScene", "Group scene", "True when the beat stages three or more people together. It requires `groupParticipants` to name at least three rendering roles, one of which is the wife.", "true", false),
                TagsField("groupParticipants", "Group participants", "The rendering role names taking part together, in reading order.", "wife, other, husband", false),
                TextField("requiresSurface", "Requires surface", "A surface the place must offer for this beat to be possible there. A place without it cannot host the beat.", "counter", false),
                TextField("themeClass", "Theme class", "The theme family this beat belongs to, when it is a theme beat.", "affair", false),
                TextField("themeStage", "Theme stage", "The stage of the theme this beat plays (spark, pattern, risk, peak, after).", "peak", false),
                CelField("themeCondition", "Theme condition", "The condition a mid-scene theme adds to the scene when it ignites here.", "present(husband) and together(wife, other)", DramaCelContext.Storylet, false),
                NumberField("betrayalGravity", "Betrayal gravity", "The weight this act carries on the betrayal gradient, 0-100. Required with a description of what the act is, and read back whenever the act is recorded.", "40", false, 0m, 100m),
                TextField("betrayalWhat", "Betrayal is", "How the act is named when the journal records it (\"a handjob\", \"a kiss\"). Required with a gravity.", "a handjob", false),
                BoolField("dayEnd", "Ends the day", "True when this beat ends the story day rather than a scene.", "false", false)),
            Section("What the prose must do", "The contract describes only this moment. The arc-direction lexicon is checked live, so no phrase may point at a future stage.",
                CelListField("effects", "Storylet effects", "Effects applied when the storylet commits, before the outcome-specific effects.", "add(agent(wife).affect.thrill, 3)", DramaCelContext.Storylet),
                TagsField("contract.mustInclude", "Must include", "What the prose must contain, in plain words.", "She glances at her husband"),
                TagsField("contract.mustNot", "Must not", "What the prose must not contain, in plain words.", "Anyone reaches a conclusion about the marriage"),
                TextField("contract.stopCondition", "Stop condition", "The moment ends when this is true in the prose; it is not a stage transition.", "The kiss either lands or is refused."),
                ListField("contract.covertActions", "Covert actions", "Actions the prose must hide from at least one present character.", "Covert action",
                    TextField("id", "Id", "The covert action id used in the render record.", "watch-husband"),
                    TextField("actorRole", "Actor role", "The role that performs the covert action.", "wife"),
                    TextField("description", "Description", "What happens covertly, in plain words.", "She checks where her husband is standing before she answers."),
                    ListField("noticing", "Noticing", "Who may notice, and how likely, per observer.", "Observer",
                        TextField("observer", "Observer", "The role that may notice the covert action.", "husband"),
                        CelField("propensity", "Propensity", "A CEL decimal 0..1 for this observer noticing.", "agent(husband).disposition.perceptiveness / 100", DramaCelContext.Storylet)))),
            Section("Pacing and heat", "Tempo advances the clock. The intensity band is an envelope the moment permits, never a command to escalate.",
                PickerField("tempo", "Tempo", "A TempoBounds entry: how this beat is paced and how many words it takes.", "tempo.linger", CatalogKinds.TempoBounds),
            NumberField("duration.min", "Scene minutes (min)", "The fewest story minutes this scene takes. The clock advances by this plus the gap.", "10", true, 0m, 10080m),
            NumberField("duration.max", "Scene minutes (max)", "The most story minutes this scene takes.", "30", true, 0m, 10080m),
            NumberField("gap.min", "Gap minutes (min)", "The fewest minutes that passed before this beat; 0 when it follows directly.", "0", true, 0m, 44640m),
            NumberField("gap.max", "Gap minutes (max)", "The most minutes that passed before this beat. A long gap is how a story spans months.", "0", true, 0m, 44640m),                NumberField("intensityBand.min", "Intensity floor", "The lowest rung this moment permits.", "1", false, 1m, 5m),
                NumberField("intensityBand.max", "Intensity ceiling", "The highest rung this moment permits.", "3", false, 1m, 5m)),
            Section("Repetition", "Cooldowns only suppress repetition; they never schedule or gate a situation.",
                NumberField("cooldown.minutes", "Cooldown minutes", "Clock minutes before this storylet may repeat; empty means no minute cooldown.", "30", false),
                NumberField("cooldown.steps", "Cooldown steps", "Steps before this storylet may repeat; empty means no step cooldown.", "2", false),
                TextField("cooldown.scope", "Cooldown scope", "Storylet, Binding, or a tag shared by the storylets the cooldown suppresses.", "Binding")),
            Section("What it records", "Milestones record what happened. They never move an arc to a next position.",
                ListField("milestones", "Milestones", "One row per milestone this storylet may record.", "Milestone",
                    PickerField("recognizerId", "Recognizer", "The ArcRecognizer that owns the milestone.", "arc.affair", CatalogKinds.ArcRecognizer),
                    TextField("milestoneId", "Milestone id", "The milestone id declared by that recognizer.", "engaged"),
                    TextField("onOutcome", "On outcome", "Record the milestone only for this check outcome; empty records it on commit.", "accept", false))),
            Section("Closing", "Only a closing storylet names the basins it closes. Everything else leaves this empty.",
                TagsField("closesBasins", "Closes basins", "Basin ids from the recognizer, e.g. arc.affair:fling-ended.", "fling-ended", false))
        ],
        [DramaPreviewKinds.EligibleNow, DramaPreviewKinds.SelectionSimulator, DramaPreviewKinds.Propensity, DramaPreviewKinds.HeadlessWhatIf],
        ["world.arrival", "ladder.1a", "wife.socialize"]);

    // Ã¢â€â‚¬Ã¢â€â‚¬ ArcRecognizer Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬

    private static DramaKindDescriptor ReasonDefinition() => new(
        CatalogKinds.ReasonDefinition,
        "Reason",
        "A reason to transgress: when it starts, when it stops, what advances it, and how it supports a crossing check.",
        typeof(PayloadTypes.ReasonDefinition),
        [
            Section("Subject and track", "Entry and exit are state predicates over the subject role. A reason track starts when the entry predicate holds and ends when the exit predicate does.", 
                TextField("subjectRole", "Subject role", "The role that carries this reason track.", "wife"),
                CelField("entry", "Entry", "A CEL predicate that starts the reason track.", "agent(wife).need.attention > 70 and agent(wife).disposition.conscience < 40", DramaCelContext.Reason),
                CelField("exit", "Exit", "A CEL predicate that ends the reason track.", "agent(wife).need.attention < 30", DramaCelContext.Reason)),
            Section("Progress", "Progress advances on committed facts. Amount is CEL so a fact can advance the track by any amount.",
                ListField("progress", "Progress rules", "One row per fact-driven advance.", "Progress rule",
                    PickerField("factTypeId", "Fact type", "The fact type that advances the track.", "told", CatalogKinds.FactType),
                    CelField("condition", "Condition", "An extra CEL predicate over the fact's arguments; empty advances on any fact of the type.", "agent(wife).affect.guilt > 20", DramaCelContext.Reason, false),
                    CelField("amount", "Amount", "A CEL decimal added to progress when the condition holds.", "5", DramaCelContext.Reason))),
            Section("Drift", "Drift is optional. It is a CEL effect applied per elapsed hour, not a per-step formula.",
                CelField("driftPerHour", "Drift per hour", "A CEL effect applied each elapsed clock hour; empty means no drift.", "add(reason(self, 'reason.neglect').progress, 1)", DramaCelContext.Reason, false))
        ],
        [DramaPreviewKinds.Propensity, DramaPreviewKinds.HeadlessWhatIf],
        ["reason.neglect", "reason.intimacy-gap"]);

    // Ã¢â€â‚¬Ã¢â€â‚¬ DriftRule Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬

    private static DramaKindDescriptor DriftRule() => new(
        CatalogKinds.DriftRule,
        "Drift rule",
        "A time-based effect applied per elapsed clock hour: unmet needs grow, met needs fall, affect decays.",
        typeof(PayloadTypes.DriftRule),
        [
            Section("Owner and applicability", "The owner decides which bindings the applies predicate sees: self for an agent, a and b for a dyad or couple.",
                EnumField<DriftOwner>("owner", "Owner", "Agent rules bind self; Dyad and Couple rules bind a and b.", "Agent"),
                CelField("applies", "Applies", "A CEL predicate over the owner's bindings; the rule runs only when it holds.", "true", DramaCelContext.DriftRule)),
            Section("Per-hour effects", "Effects run once per elapsed clock hour, in row order.",
                CelListField("perHour", "Per hour", "One CEL effect per row, applied each elapsed hour.", "add(agent(self).need.attention, 2)", DramaCelContext.DriftRule))
        ],
        [DramaPreviewKinds.ResolvedValue],
        ["drift.attention", "drift.trust"]);

    // Ã¢â€â‚¬Ã¢â€â‚¬ BoundaryRule Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬

    private static DramaKindDescriptor BoundaryRule() => new(
        CatalogKinds.BoundaryRule,
        "Boundary rule",
        "A hard content boundary. It is always a filter, never a weight, and a steer can never override it.",
        typeof(PayloadTypes.BoundaryRule),
        [
            Section("Scope", "A boundary applies globally, to one scenario, or to one character. Character hard limits are edited on the character, not here.",
                TextField("scope", "Scope", "Global, or a scenario/character scope supplied by the host page.", "Global")),
            Section("What it says", "The clause the reader sees when this boundary refuses something. It names the limit, never the act.",
                TextField("clause", "Clause", "The plain-language limit this rule enforces, shown in the editor and in a refusal.", "No character reads another character mind."),
                TextField("sex", "Sex constraint", "Restricts a pair to one sex (the value same constrains a same-sex pair). Leave empty for a rule that is not about sex.", "same", false)),
            Section("Kind and values", "Exactly the value matching the kind is used: tags, a predicate, or a lexicon.",
                EnumField<BoundaryKind>("kind", "Kind", "Tag filters matching tags; Predicate fails when a CEL predicate holds; Lexicon filters the listed terms.", "Tag"),
                TagsField("tags", "Tags", "Tags blocked by this rule when the kind is Tag.", "same-sex", false),
                CelField("predicate", "Predicate", "A CEL predicate that blocks when it holds; used only when the kind is Predicate.", "agent(self).affect.arousal > 80", DramaCelContext.Storylet, false),
                TagsField("lexicon", "Lexicon", "Terms whose presence blocks the prose; used only when the kind is Lexicon.", "mind-reading", false))
        ],
        [DramaPreviewKinds.EligibleNow],
        ["boundary.no-same-sex"]);

    // Ã¢â€â‚¬Ã¢â€â‚¬ IntensityRung Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬

    private static DramaKindDescriptor ArcRecognizer() => new(
        CatalogKinds.ArcRecognizer,
        "Arc recognizer",
        "Observes milestones and ending basins. It observes, never steers: nothing here makes a storylet eligible, changes a propensity, or moves a position (A-38).",
        typeof(PayloadTypes.ArcRecognizer),
        [
            Section("Roles", "The roles an arc instance binds; the same names are used by milestone fact patterns and basin predicates.",
                ListField("roles", "Roles", "One row per bound role.", "Arc role",
                    TextField("name", "Name", "The binding name milestone patterns and basin predicates use.", "wife"),
                    TextField("eligibility", "Eligibility", "CEL over the bound agent; an arc role is usually always eligible.", "true"))),
            Section("Milestones", "A milestone is recorded when its fact pattern holds. Moments are not stages: any order is valid and none is required.",
                ListField("milestones", "Milestones", "One row per recorded moment.", "Milestone",
                    TextField("id", "Id", "The milestone's identifier; episode starts name one of these.", "m.first-touch"),
                    TextField("label", "Label", "The operator-facing name of the moment.", "First touch"),
                    BoolField("repeatable", "Repeatable", "True when the milestone may be recorded again after it has held once.", "false"),
                    TextField("factPattern", "Fact pattern", "The CEL fact pattern that records the milestone.", "fact('intimacy-step', {a: wife, b: other})"))),
            Section("Episodes", "An optional re-entrant episode. Its start names one of this recognizer's milestones; its end is a CEL predicate.",
                TextField("episode.start", "Start milestone", "Optional; the milestone id that opens a re-entrant episode.", "m.first-touch", false),
                TextField("episode.end", "End predicate", "Optional; the CEL predicate that closes the episode.", "true", false)),
            Section("Basins", "At least two named ending basins. A basin maps to one ending and is selected by its predicate from the final state; it never decides prose.",
                ListField("basins", "Named basins", "One row per named ending basin.", "Basin",
                    TextField("id", "Id", "The basin's identifier.", "end.affair"),
                    TextField("label", "Label", "The operator-facing name of the ending.", "The affair began"),
                    TextField("ending", "Ending id", "The ending this basin maps to.", "end.1"),
                    TextField("predicate", "Predicate", "CEL over the final state; a satisfied basin is a candidate for the arc's outcome.", "true"),
                    TagsField("closingTags", "Closing tags", "One closing tag per row.", "affair"),
                    BoolField("ambient", "Ambient", "True when the basin is a resting state the span can show rather than an ending (COMPLETION-TERMINAL); reaching it never schedules the close on its own.", "false", false))),
            Section("The unnamed basin", "Always present and never deleted. It records an arc that ended in none of the named ways (an explicit catalog outcome, never a silent default).",
                TextField("unnamedBasin.label", "Label", "The label the unnamed outcome shows.", "Other"),
                TagsField("unnamedBasin.closingTags", "Closing tags", "One closing tag per row.", "other"))
        ],
        [DramaPreviewKinds.UsedBy],
        []);

    private static DramaKindDescriptor IntensityRung() => new(
        CatalogKinds.IntensityRung,
        "Intensity rung",
        "Heat directives for one rung. Storylets and the scenario's envelope permit a rung; a rung never commands escalation.",
        typeof(PayloadTypes.IntensityRung),
        [
            Section("Rung", "Rungs are numbered 1..n and are unique; the number is the entry's identity.",
                NumberField("rung", "Rung", "The positive rung number this entry defines.", "1", true, 1m, 5m),
                TextField("label", "Label", "The operator-facing name of the rung.", "Emotional")),
            Section("Directives", "The six directives are the whole rung contract; they describe the moment, never a stage of a plot.",
                TextField("directives.scene", "Scene", "What the scene itself looks like at this rung.", "Small gestures and eye contact carry the heat."),
                TextField("directives.prose", "Prose", "How the prose is built at this rung.", "Short sentences; let silence do the work."),
                TextField("directives.voice", "Voice", "How characters sound at this rung.", "Careful, indirect, a little too polite."),
                TextField("directives.tone", "Tone", "The emotional tone of the moment.", "Charged but restrained."),
                TextField("directives.focus", "Focus", "What the prose lingers on.", "Hands, glances, the space between two people."),
                TextField("directives.heat", "Heat", "The explicit content ceiling at this rung.", "Suggestive; no explicit anatomy.")),
            Section("Rules of thumb and avoid", "Plain-language guidance the renderer reads. The arc-direction lexicon is checked against the avoid list.",
                TagsField("rulesOfThumb", "Rules of thumb", "One rule per row, in the operator's words.", "Let the reader notice before the characters say it"),
                TagsField("avoid", "Avoid", "One forbidden move per row.", "Any promise of what happens next"),
                TextField("imageNarrativePhase", "Image narrative phase", "The legacy image-pipeline explicitness label this rung maps to: BuildUp, Committed, Approaching, Climax.", "BuildUp")),
            Section("Speech ceiling", "D-437: the explicit-dialogue ceiling this rung sets (X0-X3) — the ruled cap on how dirty spoken words may get while the scene is at this rung. Volume is never capped by the rung.",
                NumberField("speechExplicitnessCeiling", "Explicit-dialogue ceiling", "The X band spoken words may not exceed at this rung: 0 clean, 1 suggestive, 2 explicit, 3 obscene.", "1", true, 0m, 3m))
        ],
        [DramaPreviewKinds.ResolvedValue],
        ["rung.1", "rung.2"]);

    // Ã¢â€â‚¬Ã¢â€â‚¬ TimeframeProfile Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬

    private static DramaKindDescriptor TimeframeProfile() => new(
        CatalogKinds.TimeframeProfile,
        "Timeframe",
        "The session clock, its span, the intensity envelope that permits rungs over time, and the history window.",
        typeof(PayloadTypes.TimeframeProfile),
        [
            Section("Start", "Day 0 is the first day. Minutes are 0..1439, so 19:00 is 1140.",
                NumberField("start.dayIndex", "Start day", "The day index the session clock starts at.", "0", true, 0m, 30m),
                NumberField("start.minuteOfDay", "Start minute", "Minutes after midnight (0..1439).", "1140", true, 0m, 1439m)),
            Section("Span and end", "A span is a length, not a count of steps. The end behavior decides whether the session closes or offers an extend.",
                TextField("chapterUnit", "Chapter unit", "What one chapter of the span is: a night, or a day of a multi-day stay. Required in a loaded pack.", "night"),
                NumberField("days", "Days", "How many chapters the span declares, which must equal ceil(spanMinutes / 1440). Required in a loaded pack.", "1", true, 1m, 400m),
                NumberField("spanMinutes", "Span minutes", "How long the session may run in clock minutes.", "900", true, 1m, 10080m),
                EnumField<EndBehavior>("endBehavior", "End behavior", "Close ends the session; OfferExtend offers the operator an extension.", "Close")),
            Section("Intensity envelope", "Envelope points permit a maximum rung for a time window. Gaps are validation errors; the envelope never commands escalation.",
                ListField("intensityEnvelope", "Envelope points", "One row per time window.", "Envelope point",
                    NumberField("fromMinute", "From minute", "Window start, minutes after session start.", "0", true, 0m, 10080m),
                    NumberField("toMinute", "To minute", "Window end, minutes after session start.", "240", true, 0m, 10080m),
                    NumberField("maxRung", "Maximum rung", "The highest rung this window permits.", "3", true, 1m, 5m))),
            Section("History window", "How much recent history prompt sections may read. The window is a budget, not a countdown.",
                NumberField("historyWindow.steps", "History steps", "How many recent steps the history section may read.", "6", true, 0m, 100m),
                NumberField("historyWindow.hours", "History hours", "How many recent clock hours the history section may read.", "24", true, 0m, 240m)),
            Section("Writer memory tiers (D-501)",
                "How the position prompt's MEMORY section carries this character's own recent beats. These are required, "
                + "authored values: the writer gets the most recent experienced beats in full, then a fixed number of older "
                + "beats as deterministic excerpts. Examples: 1 recent beat in full = the last beat in prose, older beats "
                + "condensed; 2 excerpt sentences = each older beat keeps its first two sentences with a truncation marker.",
                NumberField(
                    "historyWindow.memory.fullRecentBeats",
                    "Recent beats in full",
                    "How many of the most recent experienced beats the character receives as full prose memory (minimum 1). "
                    + "Example: 1 = only the last beat is full; 2 = the last two beats are full and older beats are excerpts.",
                    "1",
                    true,
                    1m,
                    100m),
                NumberField(
                    "historyWindow.memory.excerptOlderBeats",
                    "Older beats as excerpts",
                    "How many older experienced beats follow the full beats as condensed excerpts (0 = no older excerpts). "
                    + "Example: 4 keeps the next four older beats as short memories.",
                    "4",
                    true,
                    0m,
                    100m),
                NumberField(
                    "historyWindow.memory.excerptSentences",
                    "Sentences per excerpt",
                    "How many leading sentences each older excerpt keeps before its deterministic truncation marker (minimum 1). "
                    + "Example: 2 keeps the first two sentences of an older beat, never the whole beat.",
                    "2",
                    true,
                    1m,
                    100m),
                NumberField(
                    "historyWindow.memory.excerptMaxChars",
                    "Excerpt character limit",
                    "Hard character limit for one older excerpt, including its truncation marker (minimum 1). A longer "
                    + "excerpt is cut deterministically at a word boundary and marked, so an old memory never looks current.",
                    "400",
                    true,
                    1m,
                    20000m))
        ],
        [DramaPreviewKinds.ResolvedValue],
        ["timeframe.the-party"]);

    // Ã¢â€â‚¬Ã¢â€â‚¬ TempoBounds Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬

    private static DramaKindDescriptor TempoBounds() => new(
        CatalogKinds.TempoBounds,
        "Tempo",
        "Narrative speed and the word band for one tempo name.",
        typeof(PayloadTypes.TempoBounds),
        [
            Section("Speed", "How this beat relates to story time. The clock is NOT here: a storylet's own duration advances it.",
                EnumField<PayloadTypes.TempoMode>("mode", "Mode", "Scene plays the moment out, Summary compresses it, Ellipsis skips it, Pause holds the clock still.", "Scene")),
            Section("Word target", "The prose word band for this tempo. The verifier checks the band with its tolerance.",
                NumberField("wordTarget.min", "Minimum words", "The fewest words a moment at this tempo should render.", "200", true, 1m, 20000m),
                NumberField("wordTarget.max", "Maximum words", "The most words a moment at this tempo should render.", "400", true, 1m, 20000m))
        ],
        [DramaPreviewKinds.ResolvedValue],
        ["tempo.linger", "tempo.steady"]);

    // Ã¢â€â‚¬Ã¢â€â‚¬ VerifierPolicy Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬

    private static DramaKindDescriptor PacingBudget() => new(
        CatalogKinds.PacingBudget,
        "Pacing budget",
        "How many beats one granularity spends, how many stages a beat may cost, and how the word target scales. Pacing never changes the story time a beat consumes.",
        typeof(PayloadTypes.PacingBudget),
        [
            Section("Budget", "The operator's pacing choice for a session, in beats and stages - never in minutes.",
                EnumField<DramaGranularity>("mode", "Granularity", "Normal, PlayOut or Collapse. PlayOut halves the word target; Collapse compresses the beat.", "Normal"),
                NumberField("targetBeats.min", "Target beats (min)", "The fewest beats this granularity spends on a scene.", "3", true, 1m, 100m),
                NumberField("targetBeats.max", "Target beats (max)", "The most beats this granularity spends on a scene.", "8", true, 1m, 100m),
                NumberField("stagesPerBeat.min", "Stages per beat (min)", "The fewest stages one beat of this granularity may cost.", "2", true, 1m, 20m),
                NumberField("stagesPerBeat.max", "Stages per beat (max)", "The most stages one beat of this granularity may cost.", "3", true, 1m, 20m),
                EnumField<PacingDensity>("density", "Density", "How much the beat packs into its prose: a summary passage, or the moment played at the story own scale.", "Scene"),
                NumberField("wordScale", "Word scale", "Multiplies the scene word target. It scales prose, never time.", "1", true, 0m, 10m)),
        ],
        [DramaPreviewKinds.ResolvedValue],
        ["pacing.normal", "pacing.play-out", "pacing.collapse"]);

    /// <summary>
    /// D-142 (spec v2 §1/§7): the scene-kind table. Four rows, one per kind, and the entry's id must agree with the kind
    /// it declares (the validator enforces that; the editor shows both so the operator sees the binding).
    /// </summary>
    private static DramaKindDescriptor ActSituation() => new(
        CatalogKinds.ActSituation,
        "Act situation",
        "The four kinds of scene an act can happen in (facade, brief, private, open): the act beats the kind allows before "
        + "a finish is promoted, whether it may promote one, and the privacy it needs. The row is read per beat; it never "
        + "gates an act.",
        typeof(PayloadTypes.ActSituation),
        [
            Section("The kind", "The derivation is exhaustive and ordered: cover or slip-away = brief; a private place with nobody else = private; the husband present = facade; everything else = open.",
                EnumField<PayloadTypes.ActSituationKind>("kind", "Kind", "Facade, Brief, Private or Open. The entry id must be 'actsituation.' + this value in lower case.", "Brief")),
            Section("The budget", "A promotion, never a gate: the matching finish keeps its own eligibility, and the budget only decides which beat it is promoted on.",
                NumberField("actBudget", "Act budget", "Act beats this kind of scene allows before the matching finish is promoted (0 = never promotes). Bounded 0-6.", "2", true, 0m, 6m),
                BoolField("finishAllowed", "Finish allowed", "Whether this kind may promote a finish at all. False for facade and open; when false the budget must be 0.", "true")),
            Section("The place", "Only the private kind reads this: the pair are private at or above the floor, and nobody else may be present.",
                NumberField("privacyFloor", "Privacy floor", "The location privacy a scene of this kind needs, 0-100. Read by the private derivation only.", "67", true, 0m, 100m)),
        ],
        [DramaPreviewKinds.ResolvedValue],
        ["actsituation.facade", "actsituation.brief", "actsituation.private", "actsituation.open"]);

    /// <summary>
    /// D-379B: the budget policy's matrix CELL. One row per combination the engine can distinguish; the row's own
    /// one budget and one finish behavior are what the encounter frame freezes.
    /// </summary>
    private static DramaKindDescriptor ActBudgetPolicy() => new(
        CatalogKinds.ActBudgetPolicy,
        "Budget policy",
        "One matrix cell of the encounter's budget policy: the situation kind, the duration intent and the variation it "
        + "covers, and the ONE act budget and ONE finish behavior the encounter frame freezes when this cell is selected.",
        typeof(PayloadTypes.ActBudgetPolicy),
        [
            Section("Identity", "The id is canonical: 'actbudget.' + the situation kind + '.' + the variation, all lower case.",
                TextField("id", "Entry id", "The canonical cell id ('actbudget.<kind>.<variation>').", "actbudget.brief.mid"),
                EnumField<PayloadTypes.ActSituationKind>("situationKind", "Situation kind", "Facade, Brief, Private or Open. The id's second segment must be this kind.", "Brief"),
                EnumField<PayloadTypes.DurationIntentKind>("durationIntent", "Duration intent", "The encounter's DURATION axis (urgent, ordinary, lingering) - never the director's situation intent, and never used to pick the row.", "Ordinary"),
                TextField("variation", "Variation", "The authored variation the id names (low, mid, high, or any authored id). One row per variation; the resolver never ranks variations.", "mid")),
            Section("The selected behavior", "Exactly one budget and one finish behavior per cell - the packet's selector freezes these on the encounter frame.",
                NumberField("actBudget", "Act budget", "The ONE act budget this cell grants (0 = never promotes a finish). Bounded 0-8.", "2", true, 0m, 8m),
                BoolField("finishAllowed", "Finish allowed", "The ONE finish behavior: whether an encounter running this cell may promote a finish at all.", "true"),
                EnumField<PayloadTypes.StartRungMode>("startRungMode", "Start-rung mode", "The start-rung preference the frame records (any, state, low, high). Ranking it is S3; S1 only persists it.", "State"),
                NumberField("privacyFloor", "Privacy floor", "The route/exposure privacy this cell's encounters need, 0-100. The cell owns it; the ActSituation row's floor is the live derivation's input.", "0", true, 0m, 100m)),
            Section("The route", "S1 records these on the frame; the routing itself is S2 and uses the existing reservation machinery.",
                BoolField("mayRouteToPrivate", "May route to private", "Whether this cell's encounters may take a private route.", "true"),
                BoolField("routeRequired", "Route required", "True when the cell's encounters REQUIRE the private route; cannot be true while may-route is false.", "false")),
        ],
        [DramaPreviewKinds.ResolvedValue],
        ["actbudget.brief.urgent", "actbudget.brief.ordinary", "actbudget.brief.lingering",
         "actbudget.private.urgent", "actbudget.private.ordinary", "actbudget.private.lingering",
         "actbudget.facade.ordinary", "actbudget.open.ordinary"]);

    /// <summary>
    /// D-379B: the PER-KIND policy packet. It lists the kind's legal cells and carries the kind's ONE visible, persisted
    /// selector - the picker is where the operator picks the ONE cell the kind uses.
    /// </summary>
    private static DramaKindDescriptor ActBudgetPolicyPacket() => new(
        CatalogKinds.ActBudgetPolicyPacket,
        "Budget policy packet",
        "The per-kind selection unit of the budget policy: the matrix cells legal for one situation kind, and the kind's "
        + "one persisted selector that picks exactly one cell. A missing packet or selector is a configuration error, "
        + "never a fallback.",
        typeof(PayloadTypes.ActBudgetPolicyPacket),
        [
            Section("Identity", "The id is canonical: 'budgetpacket.' + the situation kind, all lower case.",
                TextField("id", "Entry id", "The canonical packet id ('budgetpacket.<kind>').", "budgetpacket.brief"),
                EnumField<PayloadTypes.ActSituationKind>("situationKind", "Situation kind", "Facade, Brief, Private or Open. Every listed cell must be of this kind.", "Brief")),
            Section("The cells and the selector", "The selector is the kind's ONE persisted choice; the editor picker shows each cell's exactly-one budget and finish behavior in its label.",
                PickerListField("policyIds", "Policy cells", "The matrix cells legal for this kind. Every id must exist and must be of the packet's own kind.", "actbudget.brief.ordinary", CatalogKinds.ActBudgetPolicy),
                PickerField("defaultSelector", "The kind's selector", "The ONE persisted selector: the cell this kind's encounters run. No runtime fallback exists.", "actbudget.brief.ordinary", CatalogKinds.ActBudgetPolicy)),
        ],
        [DramaPreviewKinds.ResolvedValue],
        ["budgetpacket.brief", "budgetpacket.private", "budgetpacket.facade", "budgetpacket.open"]);

    private static DramaKindDescriptor EncounterPolicy() => new(
        CatalogKinds.EncounterPolicy, "Encounter policy",
        "D-527 participant-aware policy. V-015 requires a unique highest-priority row for all 132 reachable cells.",
        typeof(PayloadTypes.EncounterPolicy),
        [
            Section("Identity", "Enabled rows participate in the unique highest-priority selection.",
                TextField("id", "Id", "Must match the entry id.", "policy.private.some.one"),
                BoolField("active", "Active", "Whether this policy participates in resolution.", "true"),
                NumberField("priority", "Priority", "Highest matching priority wins; ties fail.", "100")),
            Section("Axes", "Private means no visible outsider. Hidden observers never enter company. Time is the live narrower place/environment opportunity; Open folds into Long.",
                EnumField<PayloadTypes.EncounterSetting>("match.setting", "Setting", "Private or Public.", "Private"),
                EnumField<PayloadTypes.EncounterExposure>("match.exposure", "Exposure", "Private requires None; Public requires Covered or Exposed.", "None"),
                TagsField("match.husbandRoles", "Husband roles", "Absent, Outsider, KnownWatcher, Participant.", "Absent, KnownWatcher, Participant"),
                TagsField("match.times", "Time", "Brief, Some, Long.", "Some"),
                TagsField("match.origins", "Origin", "Spontaneous, Planned.", "Spontaneous, Planned"),
                TagsField("match.otherManBands", "Other men", "One or Multiple.", "One")),
            Section("Behavior", "One selected policy owns budget, finish, route and privacy; no code fallback.",
                EnumField<PayloadTypes.EncounterDisposition>("disposition", "Disposition", "An explicit routed/blocked row carries zero budget and no finish.", "Active"),
                NumberField("actBudget", "Act budget", "Shared landed-act cost budget; upper bound is EngineSettings.encounter.maxActBudget.", "3", true, 0m),
                BoolField("finishAllowed", "Finish allowed", "Whether the budget promotes finish.", "true"),
                EnumField<PayloadTypes.EncounterFinishPolicy>("finishPolicy", "Finish policy", "Shared encounters require every non-departed active other man to finish.", "AllActiveMenMustFinish"),
                EnumField<PayloadTypes.EncounterLocationPolicy>("locationPolicy", "Route", "Uses the existing one-time private route machinery.", "RouteIfNeeded"),
                NumberField("privacyFloor", "Privacy floor", "Route/exposure floor; never determines Setting.", "67", true, 0m, 100m),
                BoolField("allowPartialDepartureContinuation", "Partial departure", "Continue with remaining participants and a successor policy frame.", "true")),
        ], [DramaPreviewKinds.ResolvedValue], ["policy.private.some.one", "policy.public.covered.husband-joins"]);

    private static DramaKindDescriptor VerifierPolicy() => new(        CatalogKinds.VerifierPolicy,
        "Verifier policy",
        "The repair limit, the acceptance policy per violation class, and the deterministic checks.",
        typeof(PayloadTypes.VerifierPolicy),
        [
            Section("Repairs", "A step may be repaired this many times before its class policy decides the outcome.",
                NumberField("maxRepairs", "Maximum repairs", "How many repair attempts a step gets before rejection.", "2", true, 0m, 10m)),
            Section("Per-class policy", "Each of the fourteen violation classes has exactly one policy. RejectStep fails the step; AcceptWithDeviation journals the deviation. ActDefining is always RejectStep (D-379 S4): a missed act-defining clause on a ladder/finish beat is a wrong-act render, so its configured entry cannot soften it.",
                EnumField<VerifierAction>("perClass.Crossing", "Crossing", "Policy for a crossing violation.", "RejectStep"),
                EnumField<VerifierAction>("perClass.Disclosure", "Disclosure", "Policy for a disclosure violation.", "RejectStep"),
                EnumField<VerifierAction>("perClass.Perception", "Perception", "Policy for a perception violation.", "RejectStep"),
                EnumField<VerifierAction>("perClass.Commitment", "Commitment", "Policy for a commitment violation.", "RejectStep"),
                EnumField<VerifierAction>("perClass.Presence", "Presence", "Policy for a presence violation.", "RejectStep"),
                EnumField<VerifierAction>("perClass.Style", "Style", "Policy for a style violation.", "AcceptWithDeviation"),
                EnumField<VerifierAction>("perClass.Tempo", "Tempo", "Policy for a tempo violation.", "AcceptWithDeviation"),
                EnumField<VerifierAction>("perClass.Format", "Format", "Policy for a channel-format violation.", "RejectStep"),
                EnumField<VerifierAction>("perClass.Leak", "Leak", "Policy for a covert-text leak.", "RejectStep"),
                EnumField<VerifierAction>("perClass.Boundary", "Boundary", "Policy for a hard-boundary violation.", "RejectStep"),
                EnumField<VerifierAction>("perClass.WardrobeContinuity", "Wardrobe continuity", "Policy for a state-of-dress regression or an unexplained replacement of the recorded wear (D-135; D-382: the recorded list is a baseline, not an allow-list — new garments are allowed).", "RejectStep"),
                // D-308 (2026-12-11): the two classes the editor was missing. The pack's policy already requires a value for
                // every class, so a policy saved with only the other eleven keys was invalid.
                EnumField<VerifierAction>("perClass.Staging", "Staging", "Policy for a staging violation (the staged body/act clause).", "RejectStep"),
                EnumField<VerifierAction>("perClass.Continuity", "Continuity", "Policy for a continuity violation (the scene's page/placement continuity).", "RejectStep"),
                EnumField<VerifierAction>("perClass.ActDefining", "Act defining", "Policy entry for an act-defining omission on a ladder/finish beat. Always RejectStep (D-379 S4); the configured value cannot soften a wrong-act render.", "RejectStep")),
            Section("Deterministic checks", "These checks run in code, not through a model.",
                NumberField("deterministic.wordBandTolerancePercent", "Word band tolerance", "How far outside the word band a step may land before it is a Tempo violation.", "10", true, 0m, 100m),
                BoolField("deterministic.absentNameCheck", "Absent-name check", "Fail when a position names an agent who is not present.", "true"),
                BoolField("deterministic.covertLeakCheck", "Covert-leak check", "Fail when covert text appears in a public channel.", "true")),
            // GROK-PROSE-FIRST (2026-12-28): the prose-first profile's advisory distinction. A policy WITHOUT this block
            // is Strict: its acceptance behaviour is the per-class map alone. Both flags are required when the block is
            // present (the validator rejects a missing flag by name); the repair budget is maxRepairs itself.
            Section("Prose-first (optional)", "The advisory distinction of a Prose-first profile. Leave both off for a Strict policy; the seeded prose-first profile turns both on with a one-round repair budget.",
                BoolField("proseFirst.advisoryReplay", "Advisory replay", "A replay of an already-played, demonstrably non-state-changing action commits as a journaled warning instead of blocking. Never a place drift, a wrong act, or a boundary.", "false"),
                BoolField("proseFirst.advisoryRecap", "Advisory recap", "A harmless recap or a repeated closing passage commits as a journaled warning instead of blocking.", "false"),
                BoolField("proseFirst.narration.allowParticipantInteriority", "Limited participant interiority", "Allow the scene to narrate the active participants' own supplied interiority (feelings, thoughts, decisions, cravings) and residue. Never invent consent, discovery, knowledge, off-screen events or completed acts; outsiders stay outside. Older pinned profiles without this extension remain external-only.", "false"))
        ],
        [DramaPreviewKinds.ResolvedValue],
        ["verifier.default", "verifier.prose-first"]);

    // Ã¢â€â‚¬Ã¢â€â‚¬ TendencyBundle Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬

    private static DramaKindDescriptor TendencyBundle() => new(
        CatalogKinds.TendencyBundle,
        "Tendency bundle",
        "Session-level biases over storylet tags. A tendency biases selection; it never makes anything eligible.",
        typeof(PayloadTypes.TendencyBundle),
        [
            Section("Tag weights", "A weight multiplies the salience of storylets carrying the tag. Weight is a bias, never a gate.",
                ListField("tagWeights", "Tag weights", "One row per tag this tendency biases.", "Tag weight",
                    TextField("tag", "Tag", "The storylet tag to bias.", "flirtation"),
                    NumberField("weight", "Weight", "The salience multiplier; 1 leaves the storylet unchanged.", "1.5", true, 0m, 10m))),
            Section("Recognizers and distinction", "The recognizers a tendency cares about, and the note that tells two tendencies apart in the same scenario.",
                PickerListField("recognizers", "Recognizers", "Arc recognizers whose basins this tendency is judged by (headless what-if shows the difference).", "arc.affair", CatalogKinds.ArcRecognizer),
                // D-087 (2026-11-28): a bundle can be switched off by the pack (the awakening bundle is), so the editor must offer
                // the property the payload carries.
                BoolField("disabled", "Disabled", "True hides this tendency bundle from ignition and selection. Use it to retire a bundle without deleting its content.", "false", false),                TextField("scenarioDistinction", "Scenario distinction", "How this tendency differs from the others in the same scenario, in plain words.", "This one keeps the affair brief rather than public.", false))
        ],
        [DramaPreviewKinds.HeadlessWhatIf],
        ["tendency.brief-disappearance", "tendency.public-facade"]);

    // Ã¢â€â‚¬Ã¢â€â‚¬ EngineSettings Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬

    private static DramaKindDescriptor EngineSettings() => new(
        CatalogKinds.EngineSettings,
        "Engine settings",
        "Engine-wide settings: snapshot cadence, prompt budgets, channel format, model seeds, auto-play, and session defaults.",
        typeof(PayloadTypes.EngineSettings),
        [
            Section("Encounter policy", "D-527: the sole live policy budget ceiling.",
                NumberField("encounter.maxActBudget", "Maximum act budget", "Every EncounterPolicy budget must fit this persisted bound.", "8", true, 1m)),
            Section("Encounter route policy", "D-628: independent cover, talk-slip, willing-slip and private-room route policy. Every value is required and missing/invalid values fail DRAMA-CFG-002.",
                NumberField("routes.privateRoomMinAdmittedBand", "Private-room minimum admitted band", "Minimum ladder band a private-room route must admit (1..8).", "1", true, 1m, 8m),
                NumberField("routes.willingSlipMinAdmittedBand", "Willing slip minimum admitted band", "Minimum ladder band a willing slip-away route must admit (1..8).", "1", true, 1m, 8m),
                NumberField("routes.minPartyBeatsBeforeWillingRoute", "Minimum party beats before willing routes", "Party beats required before willing slip/private-room routes; talk slips and cover are exempt (>= 0).", "7", true, 0m, 1000m),
                NumberField("routes.coverRouteAlignment", "Cover route alignment", "Soft wife-initiative alignment for a cover route (0..2).", "0.78", true, 0m, 2m),
                NumberField("routes.talkSlipRouteAlignment", "Talk-slip route alignment", "Soft wife-initiative alignment for a quiet talk slip (0..2).", "0.72", true, 0m, 2m),
                NumberField("routes.willingSlipRouteAlignment", "Willing-slip route alignment", "Soft wife-initiative alignment for a willing slip-away (0..2).", "0.84", true, 0m, 2m),
                NumberField("routes.privateRoomRouteAlignment", "Private-room route alignment", "Soft wife-initiative alignment for a private-room commitment (0..2).", "0.88", true, 0m, 2m),
                BoolField("routes.nonFinishEndEnabled", "Enable authored non-finish endings", "Allow reserveable without-finish and step-back encounter exits.", "true")),
            Section("Cadence and limits", "These values shape the journal and the repair loop; they never gate selection.",
                NumberField("snapshotEveryK", "Snapshot every K steps", "Write a state snapshot every K committed steps.", "4", true, 1m, 1000m),
                NumberField("promptRetentionSteps", "Prompt retention steps", "Keep full prompts for this many steps, then compact them.", "20", true, 0m, 10000m),
                NumberField("suggestionsTopK", "Suggestions top K", "How many storylet suggestions the workspace offers.", "5", true, 0m, 100m),
                NumberField("tendencyInfluenceCap", "Tendency influence cap", "The largest tendency influence a session may choose, 0..1.", "0.5", true, 0m, 1m),
                NumberField("genesisClickSpread", "Genesis click spread", "How far genesis may spread sampled compatibility clicks.", "5", true, 0m, 100m),
                NumberField("maxRepairsGenesis", "Maximum genesis repairs", "How many repairs a genesis call gets.", "2", true, 0m, 10m)),
            Section("The close", "Whether the closing paragraph is judged by the same extractor as the scene (D-034/D-045).",
                BoolField("closeExtraction", "Close goes through the extractor", "When on, the prose gate judges scene + close together, so the closing paragraph's movement and rung commit as the scene does. Measured cost on a real night: +26% calls (916 against 725 on a 46-beat night).", "true")),
            Section("Open commitments", "How a stated promise or appointment becomes due, and how many may reach one beat (D-161). Every value is required: the engine has no default policy.",
                JsonField("commitments", "Commitments policy", "horizonMinutes maps each horizon tag (soon, later-tonight, tomorrow) to the minutes added to the promise's clock; graceMinutes is how long past due before it lapses; importanceOrder ranks critical > major > minor; maxSurfaced caps how many promises one beat may carry. Example: {\"horizonMinutes\":{\"soon\":90,\"later-tonight\":240,\"tomorrow\":720},\"graceMinutes\":30,\"importanceOrder\":[\"critical\",\"major\",\"minor\"],\"maxSurfaced\":2}.", "{\"horizonMinutes\":{\"soon\":90,\"later-tonight\":240,\"tomorrow\":720},\"graceMinutes\":30,\"importanceOrder\":[\"critical\",\"major\",\"minor\"],\"maxSurfaced\":2}")),
            Section("Encounter exposure risk", "ENCOUNTER acts only (Slice 2). The wife's willingness weights/thresholds, the bounded state and other-man terms, the husband-caution caps, and the visible/entry hard ceilings. Every value is required; display never reads this block.",
                JsonField("exposureRisk", "Exposure risk policy", "wifeWillingness maps dimensions to weights and thresholds; stateBonus adds at most maxTiers above a threshold; husbandCaution maps belief/personality to tier caps; otherMan is a bounded modifier; hardCeilings cap visible/entry risks and maxCoverDiscoverRisk (0-100) eliminates overly conspicuous cover zones in populated rooms. Example: {\"wifeWillingness\":{\"weights\":{\"disposition.exhibitionism\":25,\"sex.libido\":20,\"affect.arousal\":20,\"affect.thrill\":15,\"disposition.receptivity\":10,\"disposition.boundaryFirmness\":-10},\"tierThresholds\":{\"freed\":20,\"bare\":45,\"undressed\":70}},\"stateBonus\":{\"maxTiers\":1,\"threshold\":65,\"weights\":{\"affect.arousal\":40,\"affect.thrill\":35,\"need.climax\":25}},\"husbandCaution\":{\"watchfulFloor\":40,\"nearWatchfulCap\":2,\"nearObliviousCap\":3,\"believedFarCap\":3,\"unknownCap\":2},\"otherMan\":{\"weights\":{\"disposition.assertiveness\":15,\"drive.pursuit\":15,\"disposition.discretion\":-15},\"maxTierDelta\":1},\"hardCeilings\":{\"visibleBystanderCap\":0,\"walkInUnlockedCap\":0,\"highTrafficCap\":0,\"nearbyPeopleCap\":0,\"maxCoverDiscoverRisk\":60}}", "{\"wifeWillingness\":{\"weights\":{\"disposition.exhibitionism\":25,\"sex.libido\":20,\"affect.arousal\":20,\"affect.thrill\":15,\"disposition.receptivity\":10,\"disposition.boundaryFirmness\":-10},\"tierThresholds\":{\"freed\":20,\"bare\":45,\"undressed\":70}},\"stateBonus\":{\"maxTiers\":1,\"threshold\":65,\"weights\":{\"affect.arousal\":40,\"affect.thrill\":35,\"need.climax\":25}},\"husbandCaution\":{\"watchfulFloor\":40,\"nearWatchfulCap\":2,\"nearObliviousCap\":3,\"believedFarCap\":3,\"unknownCap\":2},\"otherMan\":{\"weights\":{\"disposition.assertiveness\":15,\"drive.pursuit\":15,\"disposition.discretion\":-15},\"maxTierDelta\":1},\"hardCeilings\":{\"visibleBystanderCap\":0,\"walkInUnlockedCap\":0,\"highTrafficCap\":0,\"nearbyPeopleCap\":0,\"maxCoverDiscoverRisk\":60}}")),
            Section("Section budgets", "Characters allowed per prompt section. An over-budget section fails with DRAMA-BUD-001 rather than truncating silently.",
                NumberField("sectionBudgets.system", "System", "Budget for the system section.", "1200", true, 0m, 100000m),
                NumberField("sectionBudgets.self", "Self", "Budget for the character's self section.", "1600", true, 0m, 100000m),
                NumberField("sectionBudgets.location", "Location", "Budget for the location section.", "400", true, 0m, 100000m),
                NumberField("sectionBudgets.history", "History", "Budget for the history section.", "2000", true, 0m, 100000m),
                NumberField("sectionBudgets.beliefs", "Beliefs", "Budget for the beliefs section.", "800", true, 0m, 100000m),
                NumberField("sectionBudgets.contract", "Contract", "Budget for the contract section.", "900", true, 0m, 100000m),
                NumberField("sectionBudgets.style", "Style", "Budget for the style section.", "600", true, 0m, 100000m),
                NumberField("sectionBudgets.format", "Format", "Budget for the channel-format section.", "300", true, 0m, 100000m),
                NumberField("sectionBudgets.anchor", "Setting and time", "Budget for the setting-anchor and story-time section every render prompt carries.", "800", true, 0m, 100000m),
                NumberField("sectionBudgets.speech", "Speech", "Budget for the D-437 SPEECH section of the scene prompt.", "2000", true, 0m, 100000m)),
            Section("Advance response", "D-513/D-527: the raw willingness formula, per-band verdict floors, deferral clock, and non-act band are authored EngineSettings data. Missing inputs fail the beat; there is no code formula, interval, or band default.",
                JsonField("advanceResponse", "Advance response policy", "bands is one required row per act band; formula contains every coefficient used by the raw willingness expression; deferralMinutes is added to the current story clock for a defer; nonActBand names the authored band row used for non-act advances. A missing row, formula, deferral interval, or nonActBand is DRAMA-CFG-002.", "{\"bands\":[{\"band\":1,\"acceptFloor\":0.55,\"compromiseFloor\":0.35,\"deferFloor\":0.20}],\"formula\":{\"baseScore\":0.5,\"differenceScale\":1.15,\"libidoWeight\":0.45,\"arousalWeight\":0.35,\"attractionWeight\":0.2,\"conscienceWeight\":0.4,\"boundaryWeight\":0.25,\"privacyWeight\":0.2,\"guiltWeight\":0.15,\"wifeReceptivityWeight\":0.15,\"wifeAttentionWeight\":0.1,\"wifeMarriageDissatisfactionWeight\":0.2,\"otherPursuitWeight\":0.2,\"otherTrustWeight\":0.15,\"otherStakesWeight\":0.1,\"otherAttentionWeight\":0.05},\"deferralMinutes\":60,\"nonActBand\":1}", true)),
            Section("Finish menu", "D-527: the intense-finish gate and post-finish refractory window are authored EngineSettings data. Missing or invalid fields fail DRAMA-CFG-002.",
                NumberField("finish.intenseWifeHeatThreshold", "Intense finish heat threshold", "Minimum wife heat required by moves marked Intense in finish-locations.", "0.65", true, 0m, 1m),
                NumberField("finish.refractoryBase", "Refractory base beats", "Base beat count before subtracting recovery slope * sex.recovery (must be > 0).", "9", true, 0.01m, 100m),
                NumberField("finish.refractoryRecoverySlope", "Refractory recovery slope", "Multiplier applied to the man's sex.recovery when shortening his post-finish refractory window (>= 0).", "0.07", true, 0m, 10m),
                NumberField("finish.refractoryMinBeats", "Refractory minimum beats", "Lower bound on the post-finish refractory window in beats (>= 0).", "2", true, 0m, 100m),
                NumberField("finish.refractoryMaxBeats", "Refractory maximum beats", "Upper bound on the post-finish refractory window in beats (>= finish.refractoryMinBeats).", "8", true, 0m, 100m)),
            Section("Post-encounter window", "D-527 Phase 4: authored bounds on the post-encounter settling, regular-life world window, and realization exit.",
                NumberField("postEncounter.maxBeats", "Maximum post-encounter beats", "Maximum committed beats the post-encounter window may stay open before closing on its own (>= 1).", "10", true, 1m, 100m),
                NumberField("postEncounter.worldBeatsBeforeRealization", "World beats before realization", "Number of distinct post-return world/regular-life beats required before the wife's realization exits the window (0..maxBeats).", "2", true, 0m, 100m)),
            Section("Director policy", "D-527 Phase 3 / D-558: authored agent-policy utilities, urgency bounds, rolling act-family recent-use variety, and situation/arousal band-fit pacing.",
                JsonField("director", "Director policy", "husbandAlignedUtility and husbandUnalignedUtility score husband-goal candidates (0..2); husbandWatchingScale, husbandFacilitateOpenScale, husbandFacilitateCovertScale, husbandParticipatingScale, husbandCoupleScale, and husbandConfrontScale scale the husband's stance families by their dimensions (0..2), and husbandMaxUtility caps the scaled husband utility (0..2); displayBaseUtility, displayExhibitionismScale, displayMinUtility, and displayMaxUtility scale wife display alignment (0..2, min <= max); urgencyMin and urgencyMax bound computed urgency (0..2, min <= max); maxOpenActContinuationBeats (>= 0) caps committed beats of an open act that still receive continuation preference; recentActFamilyWindow (>= 0), recentActFamilyPenalty ((0, 1]), and recentActFamilyPenaltyFloor ((0, penalty]) apply D-459 rolling act-family variety penalties; actBandFitSpread ([0, 0.25]) and actBandFitFloor ((0, 1]) apply D-226 situation/arousal band-fit pacing; recentRouteOpenerDamping ((0, 1]) softly dampens repeating the same encounter opener family (cover vs. slip-away); hesitantMaxWifeArousal (0..100) caps wife arousal for hesitant register variants.", "{\"husbandAlignedUtility\":0.80,\"husbandUnalignedUtility\":0.20,\"husbandWatchingScale\":0.30,\"husbandFacilitateOpenScale\":0.25,\"husbandFacilitateCovertScale\":0.30,\"husbandParticipatingScale\":0.25,\"husbandCoupleScale\":0.20,\"husbandConfrontScale\":0.20,\"husbandMaxUtility\":1.0,\"displayBaseUtility\":0.70,\"displayExhibitionismScale\":0.30,\"displayMinUtility\":0.70,\"displayMaxUtility\":1.0,\"urgencyMin\":0.0,\"urgencyMax\":1.0,\"maxOpenActContinuationBeats\":0,\"recentActFamilyWindow\":8,\"recentActFamilyPenalty\":0.75,\"recentActFamilyPenaltyFloor\":0.40,\"actBandFitSpread\":0.03,\"actBandFitFloor\":0.79,\"recentRouteOpenerDamping\":0.50,\"hesitantMaxWifeArousal\":70}", true)),
            Section("Claim modes", "D-527 Phase 3: authored attachment ceiling, theme/husband bonuses, and arrangement weights used to rank claim modes.",
                JsonField("claimModes", "Claim modes policy", "attachmentCeiling (> 0) sets the upper attachment scale for own-account secrecy; facadeThemeBonus, stagThemeBonus, husbandJoinsBonus, and husbandWatchesBonus (>= 0) lift matching modes; permittedArrangementWeight and permittedNoArrangementWeight (> 0) weight the permitted mode with and without standing permission.", "{\"attachmentCeiling\":100,\"facadeThemeBonus\":40,\"stagThemeBonus\":40,\"husbandJoinsBonus\":70,\"husbandWatchesBonus\":20,\"permittedArrangementWeight\":40,\"permittedNoArrangementWeight\":1}", true)),
            Section("Display risk", "D-527 Phase 3: authored display-only husband-attention floor, believed-near risk scores, and thrill bonus (never read by encounter exposure).",
                JsonField("displayRisk", "Display risk policy", "knownAttentiveFloor (0..100) is the husband awareness average that counts as attentive; attentiveNearRisk and obliviousNearRisk (>= 0) score believed-near display risk; believedNearThrillBonus (>= 0) is the bounded display thrill bonus when she believes he is near.", "{\"knownAttentiveFloor\":40,\"attentiveNearRisk\":1.0,\"obliviousNearRisk\":0.5,\"believedNearThrillBonus\":1.0}", true)),
            Section("Affair placement", "D-527 Phase 3: authored house-quietness multipliers applied to room encounter risk.",
                JsonField("placement", "Placement policy", "quietHouseMultiplier and normalHouseMultiplier (> 0) scale effective room encounter risk when the house is quiet versus active.", "{\"quietHouseMultiplier\":0.8,\"normalHouseMultiplier\":1.0}", true)),
            Section("Private channel target", "D-527 Phase 5: authored default private-channel word and sentence bounds carried onto every position contract.",
                JsonField("privateTarget", "Private target policy", "minWords (>= 1) and maxWords (>= minWords) set the default private-channel word range; maxSentences (>= 1) caps the default private sentence range (1..maxSentences).", "{\"minWords\":20,\"maxWords\":80,\"maxSentences\":2}", true)),
            Section("Awareness policy", "D-592: authored husband awareness gains (attentiveness and perceptiveness) when he notices a sign or experiences a near-discovery, with per-step caps. Missing or invalid fields fail DRAMA-CFG-002.",
                NumberField("awareness.attentivenessPerNoticed", "Attentiveness per noticed sign", "Husband disposition.attentiveness gain per qualifying noticed sign (0..100).", "5", true, 0m, 100m),
                NumberField("awareness.perceptivenessPerNoticed", "Perceptiveness per noticed sign", "Husband disposition.perceptiveness gain per qualifying noticed sign (0..100).", "2", true, 0m, 100m),
                NumberField("awareness.attentivenessPerNearDiscovery", "Attentiveness per near-discovery", "Husband disposition.attentiveness gain per qualifying near-discovery (0..100).", "3", true, 0m, 100m),
                NumberField("awareness.perceptivenessPerNearDiscovery", "Perceptiveness per near-discovery", "Husband disposition.perceptiveness gain per qualifying near-discovery (0..100).", "1", true, 0m, 100m),
                NumberField("awareness.maxAttentivenessGainPerStep", "Max attentiveness gain per step", "Per-step cap on awareness-pass attentiveness gain (0..100).", "10", true, 0m, 100m),
                NumberField("awareness.maxPerceptivenessGainPerStep", "Max perceptiveness gain per step", "Per-step cap on awareness-pass perceptiveness gain (0..100).", "4", true, 0m, 100m)),
            Section("Husband witness policy", "D-621: plan-time public-surface witness weights and knowledge floor. Required; missing or invalid values fail DRAMA-CFG-002.",
                NumberField("husbandWitness.perceptivenessWeight", "Perceptiveness weight", "Weight of disposition.perceptiveness in perception propensity (0..1); with attentivenessWeight must sum to 1.", "0.5", true, 0m, 1m),
                NumberField("husbandWitness.attentivenessWeight", "Attentiveness weight", "Weight of disposition.attentiveness in perception propensity (0..1); with perceptivenessWeight must sum to 1.", "0.5", true, 0m, 1m),
                NumberField("husbandWitness.attentiveFloor", "Attentive floor", "Attentiveness at or above which a perceived beat becomes knowledge instead of an explained-away glance (0..100).", "40", true, 0m, 100m)),
            Section("Husband response policy", "D-621 R2-04 (Option 3): the husband's disposition response thresholds shared by the public-surface witness, the display witness and the covert watcher pass. Required; missing or invalid values fail DRAMA-CFG-002. The cascade is confront -> give-space (public-surface witness only) -> join -> watch -> the HusbandAcceptance fallback -> pretends. The acceptance fallback and the watcher's perceptiveness floor stay with their own policies.",
                NumberField("husbandResponse.confrontJealousy", "Confront jealousy", "disposition.jealousy at or above which, with high tension and low discretion, he responds confront-later/confront (0..100).", "60", true, 0m, 100m),
                NumberField("husbandResponse.confrontTension", "Confront tension", "affect.tension at or above which, with jealousy and low discretion, he responds confront-later/confront (0..100).", "55", true, 0m, 100m),
                NumberField("husbandResponse.confrontDiscretion", "Confront discretion ceiling", "disposition.discretion at or below which he responds confront-later/confront (0..100).", "50", true, 0m, 100m),
                NumberField("husbandResponse.giveSpaceCompersionFloor", "Give-space compersion floor", "disposition.compersion at or above which, with voyeurism below the ceiling, the public-surface witness responds does-not-care (0..100).", "55", true, 0m, 100m),
                NumberField("husbandResponse.giveSpaceVoyeurismCeiling", "Give-space voyeurism ceiling", "disposition.voyeurism strictly below which the give-space response applies (0..100).", "45", true, 0m, 100m),
                NumberField("husbandResponse.joinCompersion", "Join compersion", "disposition.compersion at or above which, with assertiveness, he responds participate-later/join (0..100).", "60", true, 0m, 100m),
                NumberField("husbandResponse.joinAssertiveness", "Join assertiveness", "disposition.assertiveness at or above which, with compersion, he responds participate-later/join (0..100).", "60", true, 0m, 100m),
                NumberField("husbandResponse.watchVoyeurism", "Watch voyeurism", "disposition.voyeurism at or above which, with risk tolerance, he responds thrills/watch (0..100).", "60", true, 0m, 100m),
                NumberField("husbandResponse.watchRiskTolerance", "Watch risk tolerance", "disposition.riskTolerance at or above which, with voyeurism, he responds thrills/watch (0..100).", "40", true, 0m, 100m)),
            Section("Husband interrupt policy", "D-621: oblivious-husband interrupt event policy. Required; missing or invalid values fail DRAMA-CFG-002.",
                NumberField("husbandInterrupt.baseChance", "Base chance", "Base per-beat interrupt chance (0..1).", "0.05", true, 0m, 1m),
                NumberField("husbandInterrupt.walkInChance", "Walk-in chance", "Added chance when the place has a walk-in (0..1).", "0.1", true, 0m, 1m),
                NumberField("husbandInterrupt.trafficChance", "Traffic chance", "Added chance when the place has high traffic (0..1).", "0.05", true, 0m, 1m),
                NumberField("husbandInterrupt.encounterRiskChance", "Encounter-risk chance", "Multiplier applied to the place encounter risk (0..1).", "0.1", true, 0m, 1m),
                NumberField("husbandInterrupt.obliviousPerceptivenessCeiling", "Oblivious perceptiveness ceiling", "Husband perceptiveness at or below which the interrupt event is eligible (0..100).", "30", true, 0m, 100m)),
            Section("Speech progression", "D-437 / D-512 / D-525 / D-568: how a character's dialogue bands move inside an encounter. Every value is authored; a missing or invalid block fails the beat by name. arousalLow/high are the 0-100 thresholds; mid/highClimb are the band steps between and above them; hesitantPull only holds a band down; finishClimb lifts a finish toward the top of the range; adorationArousalFloor is the shared content floor from which the role-relative adoration allowance and (D-525) the other man's husband-reference allowance may activate. The four facade* fields are the D-568 facade-voice policy for covered facades.",
                NumberField("speech.arousalLow", "Arousal low", "At or below this arousal a beat climbs nothing.", "30", true, 0m, 100m),
                NumberField("speech.arousalHigh", "Arousal high", "At or above this arousal the high climb applies.", "70", true, 0m, 100m),
                NumberField("speech.midClimb", "Mid climb", "Band steps between the two thresholds.", "1", true, 0m, 5m),
                NumberField("speech.highClimb", "High climb", "Band steps at or above the high threshold.", "2", true, 0m, 5m),
                NumberField("speech.hesitantPull", "Hesitant pull", "What a hesitant act register applies (negative or zero).", "-1", true, -5m, 0m),
                NumberField("speech.finishClimb", "Finish climb", "Extra band steps on a finish beat.", "2", true, 0m, 5m),
                NumberField("speech.adorationArousalFloor", "Adoration / husband-reference floor", "The arousal from which the role-relative adoration allowance and (D-525) the other man's husband-reference allowance may activate (one shared content floor).", "45", true, 0m, 100m),
                NumberField("speech.facadeConversationCeiling", "Facade conversation ceiling", "Layer A vocabulary ceiling: deniable conversation, no anatomical naming (0-3).", "1", true, 0m, 3m),
                NumberField("speech.facadeWhisperCeiling", "Facade whisper ceiling", "Layer B vocabulary ceiling before character/rung clamps (0-3).", "2", true, 0m, 3m),
                NumberField("speech.facadeWhisperAmount", "Facade whisper amount", "Layer B maximum fragments for one speaker in one beat (0-5). 0 explicitly disables Layer B.", "2", true, 0m, 5m),
                NumberField("speech.facadeNonSpokenIntensity", "Facade non-spoken intensity", "Non-spoken output level (0-3). 0 = prose only, 1 = breath/caught breath, 2 = breath + body sound + occasional bitten-off fragment, 3 = sustained explicit non-spoken emission.", "2", true, 0m, 3m)),
            Section("Channel format", "The tags the renderer must use for public, covert, and private text (A-35). The parser rejects anything else.",
                TextField("channelFormat.publicTag", "Public tag", "The tag that marks public text.", "[public]"),
                TextField("channelFormat.covertTag", "Covert tag", "The tag that marks covert text.", "[covert]"),
                TextField("channelFormat.privateTag", "Private tag", "The tag that marks private text.", "[private]")),
            Section("Model seeds", "One row per Drama role. Seeds are the starting sampling parameters, journaled with every call.",
                ListField("modelSeeds", "Model seeds", "One row per LLM role (render, close, verifier, extraction, genesis, intent).", "Model seed",
                    TextField("role", "Role", "The Drama role this seed applies to.", "render"),
                    NumberField("temperature", "Temperature", "Sampling temperature; 0 is deterministic.", "0.8", true, 0m, 2m),
                    NumberField("topP", "Top-p", "Nucleus sampling threshold, 0..1.", "0.95", true, 0m, 1m),
                    NumberField("maxTokens", "Maximum tokens", "The response token ceiling.", "2048", true, 1m, 1000000m),
                    TextField("thinking", "Thinking", "The provider's thinking control for this role (off, low, high).", "off"))),
            Section("Auto-play", "The default auto-play limit. A session may choose a smaller N; Completed stops it sooner.",
                NumberField("autoPlay.maxSteps", "Maximum auto-play steps", "How many steps auto-play runs before stopping.", "20", true, 0m, 1000m)),
            Section("Session defaults", "Pre-fill values on session creation. Every one is shown with its source (A-20).",
                NumberField("sessionDefaults.tendencyInfluence", "Tendency influence", "The default tendency influence, 0..1.", "0.25", true, 0m, 1m),
                NumberField("sessionDefaults.crossingPropensityScale", "Crossing propensity scale", "The default scale applied to crossing propensity.", "1", true, 0m, 10m),
                NumberField("sessionDefaults.intensityFloor", "Intensity floor", "The default lowest permitted rung.", "1", true, 0m, 5m),
                NumberField("sessionDefaults.intensityCeiling", "Intensity ceiling", "The default highest permitted rung.", "5", true, 0m, 5m),
                EnumField<GenesisMode>("sessionDefaults.genesisMode", "Genesis mode", "Review shows the genesis seed before it is accepted; AutoAccept starts without review.", "Review"))
        ],
        [DramaPreviewKinds.ResolvedValue],
        ["engine"]);

    // Ã¢â€â‚¬Ã¢â€â‚¬ WritingStyle Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬

    private static DramaKindDescriptor WritingStyle() => new(
        CatalogKinds.WritingStyle,
        "Writing style",
        "Prose directives shared by every render in a scenario.",
        typeof(PayloadTypes.WritingStyle),
        [
            Section("Directives", "One directive per row. Directives describe how to write the moment, never what happens in it.",
                TagsField("directives", "Directives", "One prose directive per row.", "Write in close third person,Keep sentences short"),
                TextField("perspective", "Perspective", "The narrative perspective.", "Close third person, alternating by position."),
                TextField("tense", "Tense", "The narrative tense.", "Past tense."),
                TagsField("avoid", "Avoid", "One forbidden prose move per row.", "Purple prose,Summarising the scene instead of showing it"),
                TextField("directivesByRung", "Directives by rung", "Optional per-rung directive sets, as JSON keyed by rung (1..5): {\"4\": [\"...\"], \"5\": [\"...\"]}. Use it when a rule that is right at rung 1-3 is the opposite of what a rung-4/5 scene is for (e.g. 'let desire accumulate before anything explicit happens'). Leave empty to use the single directives list at every rung.", "{\"4\": [\"Deliver the act plainly; do not fade, do not cut away\"]}", false))
        ],
        [DramaPreviewKinds.UsedBy],
        ["style.sultry", "style.atmospheric"]);

    // Ã¢â€â‚¬Ã¢â€â‚¬ RoleDefinition Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬

    private static DramaKindDescriptor RoleDefinition() => new(
        CatalogKinds.RoleDefinition,
        "Role",
        "A role, its agenda families, its preset layers, and the dimension bounds every preset for it must sit inside.",
        typeof(PayloadTypes.RoleDefinition),
        [
            Section("Identity", "The role id is what a scenario cast member names as their role.",
                TextField("roleId", "Role id", "The short role id used by cast members and agendas.", "wife")),
            Section("Agenda families", "Agenda tags classify situations by what the character wants. Transgression agendas are the subset that crosses a line.",
                TagsField("agendaTags", "Agenda tags", "The agenda tags this role may initiate.", "socialize,couple-time,seek-attention"),
                TagsField("transgressionAgendaTags", "Transgression agenda tags", "The agenda tags that count as transgression for this role.", "seek-attention,conceal")),
            Section("Preset layers", "Which preset layers apply to this role. All four layers may apply to a principal character.",
                TagsField("presetLayers", "Preset layers", "One layer name per row: Personality, SexualSelf, Marriage, Circumstance.", "Personality,SexualSelf,Marriage")),
            Section("Dimension bounds", "Every preset range and every sampled value for this role must sit inside these bounds (V-008).",
                ListField("dimensionRanges", "Dimension ranges", "One row per bounded dimension.", "Range",
                    PickerField("path", "Dimension", "The DimensionDefinition this bound applies to.", "need.attention", CatalogKinds.DimensionDefinition),
                    NumberField("min", "Minimum", "The lowest value a preset may set for this role.", "0", true, 0m, 100m),
                    NumberField("max", "Maximum", "The highest value a preset may set for this role.", "100", true, 0m, 100m)))
        ],
        [DramaPreviewKinds.UsedBy],
        ["role.wife", "role.other-man"]);

    // Ã¢â€â‚¬Ã¢â€â‚¬ CharacterPreset Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬

    private static DramaKindDescriptor CharacterPreset() => new(
        CatalogKinds.CharacterPreset,
        "Character preset",
        "A B-193 layer preset: ranges for its layer, tag pools, soft limits, and (for marriage) the couple block.",
        typeof(PayloadTypes.CharacterPreset),
        [
            Section("Layer and roles", "A preset belongs to one layer and applies to the roles listed here.",
                EnumField<PresetLayer>("layer", "Layer", "Personality, SexualSelf, Marriage, or Circumstance.", "Personality"),
                TagsField("roles", "Roles", "The role ids this preset applies to.", "wife")),
            Section("Ranges", "Ranges must sit inside the registry bounds and the role's bounds (V-008).",
                ListField("ranges", "Ranges", "One row per dimension this preset sets.", "Range",
                    PickerField("path", "Dimension", "The DimensionDefinition this preset sets.", "need.attention", CatalogKinds.DimensionDefinition),
                    NumberField("min", "Minimum", "The lowest value genesis may sample for this preset.", "40", true, 0m, 100m),
                    NumberField("max", "Maximum", "The highest value genesis may sample for this preset.", "70", true, 0m, 100m))),
            Section("Tags", "Trait, attraction, and soft-limit tags come from the vocabularies. Soft limits are preferences, not hard limits.",
                TagsField("traitTags", "Trait tags", "Trait tags this preset adds.", "warm,observant", false),
                TagsField("attractions", "Attractions", "Attraction tags this preset adds.", "confidence,humour", false),
                TagsField("softLimits", "Soft limits", "Tags this preset prefers to avoid but may still sample.", "pain-play", false)),
            Section("Desire and fantasy pools", "Genesis draws the count range from the weighted pool on the genesis.sample stream.",
                ListField("desires.pool", "Desire pool", "One row per weighted desire tag.", "Desire",
                    TextField("tag", "Tag", "The desire vocabulary tag.", "recognition"),
                    NumberField("weight", "Weight", "The relative draw weight.", "1", true, 0m, 100m)),
                NumberField("desires.count.min", "Desires minimum", "The fewest desires to draw.", "1", false, 0m, 20m),
                NumberField("desires.count.max", "Desires maximum", "The most desires to draw.", "3", false, 0m, 20m),
                ListField("fantasies.pool", "Fantasy pool", "One row per weighted fantasy tag.", "Fantasy",
                    TextField("tag", "Tag", "The fantasy vocabulary tag.", "being-watched"),
                    NumberField("weight", "Weight", "The relative draw weight.", "1", true, 0m, 100m)),
                NumberField("fantasies.count.min", "Fantasies minimum", "The fewest fantasies to draw.", "1", false, 0m, 20m),
                NumberField("fantasies.count.max", "Fantasies maximum", "The most fantasies to draw.", "2", false, 0m, 20m)),
            Section("Marriage block", "Present only for a Marriage-layer preset. Frequency, variety, and initiative balance are couple-level; the four role ranges are per partner.",
                TagsField("couple.types", "Marriage types", "One marriage type per row.", "companionate,romantic", false),
                NumberField("couple.frequency.min", "Frequency minimum", "The lowest couple intimacy frequency.", "30", false, 0m, 100m),
                NumberField("couple.frequency.max", "Frequency maximum", "The highest couple intimacy frequency.", "60", false, 0m, 100m),
                NumberField("couple.variety.min", "Variety minimum", "The lowest couple variety value.", "20", false, 0m, 100m),
                NumberField("couple.variety.max", "Variety maximum", "The highest couple variety value.", "50", false, 0m, 100m),
                NumberField("couple.initiativeBalance.min", "Initiative minimum", "The lowest initiative balance.", "40", false, 0m, 100m),
                NumberField("couple.initiativeBalance.max", "Initiative maximum", "The highest initiative balance.", "60", false, 0m, 100m),
                ListField("couple.satisfaction", "Satisfaction by role", "One row per role.", "Role range",
                    TextField("role", "Role", "The role this range applies to.", "wife"),
                    NumberField("range.min", "Minimum", "The lowest satisfaction genesis may sample.", "40", true, 0m, 100m),
                    NumberField("range.max", "Maximum", "The highest satisfaction genesis may sample.", "70", true, 0m, 100m)),
                ListField("couple.love", "Love by role", "One row per role.", "Role range",
                    TextField("role", "Role", "The role this range applies to.", "wife"),
                    NumberField("range.min", "Minimum", "The lowest love genesis may sample.", "50", true, 0m, 100m),
                    NumberField("range.max", "Maximum", "The highest love genesis may sample.", "80", true, 0m, 100m)),
                ListField("couple.commitment", "Commitment by role", "One row per role.", "Role range",
                    TextField("role", "Role", "The role this range applies to.", "wife"),
                    NumberField("range.min", "Minimum", "The lowest commitment genesis may sample.", "60", true, 0m, 100m),
                    NumberField("range.max", "Maximum", "The highest commitment genesis may sample.", "90", true, 0m, 100m)),
                ListField("couple.resentment", "Resentment by role", "One row per role.", "Role range",
                    TextField("role", "Role", "The role this range applies to.", "wife"),
                    NumberField("range.min", "Minimum", "The lowest resentment genesis may sample.", "0", true, 0m, 100m),
                    NumberField("range.max", "Maximum", "The highest resentment genesis may sample.", "20", true, 0m, 100m))),
            Section("Voice", "Optional free-text voice notes that the character definition may inherit.",
                TextField("voice", "Voice", "How this preset sounds in prose.", "Warm, indirect, laughs at her own jokes.", false))
        ],
        [DramaPreviewKinds.SampleCharacters, DramaPreviewKinds.UsedBy],
        ["wife.devoted", "om.charmer", "sexself.balanced", "bg.host"]);

    // Ã¢â€â‚¬Ã¢â€â‚¬ CharacterDefinition Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬

    private static DramaKindDescriptor CharacterDefinition() => new(
        CatalogKinds.CharacterDefinition,
        "Character definition",
        "A character across scenarios: identity, weighted presets, narrowing ranges, hard limits, stated facts, voice, and the D-437 speech profile.",
        typeof(PayloadTypes.CharacterDefinition),
        [
            Section("Identity", "Where the character's name and look come from. The reference is required except for the session persona.",
                EnumField<CharacterIdentitySource>("identity.source", "Identity source", "LegacyCharacterTemplate, ScenarioCharacter, or Persona.", "ScenarioCharacter"),
                TextField("identity.ref", "Identity reference", "The template or scenario-character reference; the persona slot needs none.", "scenario-character-becky", false)),
            Section("Presets", "Each pool lists the preset options genesis may draw from, with weights. Options are sampled on the genesis.sample stream.",
                ListField("presets.personality.options", "Personality options", "One row per weighted personality preset.", "Preset option",
                    PickerField("presetId", "Preset", "The personality CharacterPreset.", "wife.devoted", CatalogKinds.CharacterPreset),
                    NumberField("weight", "Weight", "The relative draw weight; a single option fixes the preset.", "1", true, 0m, 100m)),
                ListField("presets.sexualSelf.options", "Sexual-self options", "One row per weighted sexual-self preset.", "Preset option",
                    PickerField("presetId", "Preset", "The sexual-self CharacterPreset.", "sexself.balanced", CatalogKinds.CharacterPreset),
                    NumberField("weight", "Weight", "The relative draw weight.", "1", true, 0m, 100m)),
                ListField("presets.circumstance.options", "Circumstance options", "One row per weighted circumstance preset; empty means none apply.", "Preset option",
                    PickerField("presetId", "Preset", "The circumstance CharacterPreset.", "bg.host", CatalogKinds.CharacterPreset),
                    NumberField("weight", "Weight", "The relative draw weight.", "1", true, 0m, 100m))),
            Section("Narrowing", "Narrowing ranges must sit inside every selected option's ranges; genesis samples within them.",
                ListField("narrow", "Narrowing ranges", "One row per narrowed dimension.", "Range",
                    PickerField("path", "Dimension", "The DimensionDefinition to narrow.", "need.attention", CatalogKinds.DimensionDefinition),
                    NumberField("min", "Minimum", "The lowest value genesis may sample.", "40", true, 0m, 100m),
                    NumberField("max", "Maximum", "The highest value genesis may sample.", "60", true, 0m, 100m))),
            Section("Hard limits", "Edited only here, shown as locked everywhere else, and never sampled (O-16). An empty list is explicit and valid.",
                TagsField("hardLimits", "Hard limits", "One hard-limit tag per row.", "same-sex")),
            Section("Stated facts", "Facts that are true from the start, seeded at genesis on the Backstory channel.",
                ListField("statedFacts", "Stated facts", "One row per stated fact.", "Stated fact",
                    PickerField("factTypeId", "Fact type", "The FactType this fact commits.", "told", CatalogKinds.FactType),
                    JsonField("args", "Arguments", "One entry per argument the fact type declares; the purpose-built editor replaces this with one picker per argument.", "{\"a\":\"becky\",\"b\":\"dean\"}"),
                    BoolField("truth", "Truth", "True for a true proposition; false for a stated lie.", "true"),
                    EnumFieldValues("channel", "Channel", "Stated facts always seed on the Backstory channel.", "Backstory", ["Backstory"]))),
            Section("Voice", "How this character sounds in prose. The renderer reads it with the selected presets.",
                TextField("voice", "Voice", "The character's voice notes.", "Loving and careful; second-guesses herself out loud.")),
            Section("Speech profile", "D-437 / D-512 / D-525: the character's authored speech range — how much they say (vocal V0-V5), how dirty the words get (explicit X0-X3), the role-relative adoration band, and the other man's independent husband-reference band. The bands are modes, active from the arousal floor: for the wife the adoration band is the cock-adoration ladder (none, praise, adore, compare, claim; compare names her husband, claim uses it against him); for the other man or husband it is the pussy-adoration ladder (none, praise, adore); the other man's husband-reference ladder (none, mention, compare, claim) lets him name and compare himself to her husband, and every other role is none only. The definition is role-agnostic: set bands valid for the role the character plays. The range is stable per character; the encounter mode and the per-beat bands are the engine's.",
                NumberField("speechProfile.vocalMin", "Vocal minimum", "The quietest band this character speaks at (0 wordless .. 5 unrestrained).", "0", true, 0m, 5m),
                NumberField("speechProfile.vocalMax", "Vocal maximum", "The loudest band this character can reach.", "3", true, 0m, 5m),
                NumberField("speechProfile.explicitMin", "Explicit minimum", "The cleanest word heat (0 clean .. 3 obscene).", "0", true, 0m, 3m),
                NumberField("speechProfile.explicitMax", "Explicit maximum", "The dirtiest word heat this character can reach.", "2", true, 0m, 3m),
                EnumField<SpeechAdoration>("speechProfile.adoration", "Adoration", "The role-relative body-adoration band: the wife's cock-adoration ladder (none, praise, adore, compare, claim) or the other man/husband's pussy-adoration ladder (none, praise, adore). Compare/claim above Adore are wife-only.", "None"),
                EnumField<SpeechHusbandReference>("speechProfile.husbandReference", "Husband reference", "D-525: the other man's independent husband-reference ladder (none, mention, compare, claim) — he mentions only as a passing fact, compares himself to her husband on a concrete axis naming him, or uses the comparison against him. Every other role is none only.", "None")),
            Section("Speech options (per session)", "D-437 ruling 11: optional weighted speech profiles. When a character authors options, genesis draws ONE per session (the personality-preset rail), the genesis review shows it, and the accepted seed pins it; characters without options run on the standing speech profile. Remove the list to let the standing profile govern.",
                ListField("speechOptions", "Speech options", "One row per weighted option the session draw picks from.", "Speech option",
                    NumberField("vocalMin", "Vocal minimum", "The quietest band this option speaks at (0 wordless .. 5 unrestrained).", "0", true, 0m, 5m),
                    NumberField("vocalMax", "Vocal maximum", "The loudest band this option can reach.", "3", true, 0m, 5m),
                    NumberField("explicitMin", "Explicit minimum", "The cleanest word heat (0 clean .. 3 obscene).", "0", true, 0m, 3m),
                    NumberField("explicitMax", "Explicit maximum", "The dirtiest word heat this option can reach.", "2", true, 0m, 3m),
                    EnumField<SpeechAdoration>("adoration", "Adoration", "The role-relative body-adoration band: the wife's cock-adoration ladder (none, praise, adore, compare, claim) or the other man/husband's pussy-adoration ladder (none, praise, adore). Compare/claim above Adore are wife-only.", "None"),
                    EnumField<SpeechHusbandReference>("husbandReference", "Husband reference", "D-525: the other man's independent husband-reference ladder (none, mention, compare, claim); every other role is none only.", "None"),
                    NumberField("weight", "Weight", "The relative draw weight; a single option fixes the profile.", "1", true, 0m, 100m))),
            Section("Appearance", "The scenario row's descriptive material, carried unchanged: the description, the physical attributes, and the five base stats. A generated background character has no scenario entry, and these fields stay empty for it.",
                TextField("description", "Description", "Who this person is, in the scenario author's own words.", "Loving and compassionate, almost to a fault.", false),
                JsonField("physicalAttributes", "Physical attributes", "The scenario character's physical attributes object, key for key; a null value means not decided.", "{\"age\":\"50\",\"eyeColour\":\"Blue\"}", false),
                JsonField("baseStats", "Base stats", "The scenario character's five adaptive base stats.", "{\"desire\":40,\"restraint\":85,\"dominance\":45,\"loyalty\":95,\"selfRespect\":80}", false))
        ],
        [DramaPreviewKinds.GenesisDraft, DramaPreviewKinds.UsedBy],
        ["char.becky", "char.dean"]);

    // Ã¢â€â‚¬Ã¢â€â‚¬ OriginType Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬

    private static DramaKindDescriptor OriginType() => new(
        CatalogKinds.OriginType,
        "Origin type",
        "How two people know each other: ranges, discovery channels, implied off-screen relations, and backstory facts.",
        typeof(PayloadTypes.OriginType),
        [
            Section("Ranges", "The ranges genesis samples for a dyad with this origin. Optional ranges are used only when present.",
                NumberField("ranges.access.min", "Access minimum", "The lowest access value.", "50", true, 0m, 100m),
                NumberField("ranges.access.max", "Access maximum", "The highest access value.", "80", true, 0m, 100m),
                NumberField("ranges.familiarity.min", "Familiarity minimum", "The lowest familiarity value.", "40", true, 0m, 100m),
                NumberField("ranges.familiarity.max", "Familiarity maximum", "The highest familiarity value.", "70", true, 0m, 100m),
                NumberField("ranges.stakes.min", "Stakes minimum", "The lowest stakes value.", "30", true, 0m, 100m),
                NumberField("ranges.stakes.max", "Stakes maximum", "The highest stakes value.", "60", true, 0m, 100m),
                NumberField("ranges.trustWithHusband.min", "Trust with husband minimum", "Optional; use only when this origin colours the marriage.", "40", false, 0m, 100m),
                NumberField("ranges.trustWithHusband.max", "Trust with husband maximum", "Optional upper bound.", "70", false, 0m, 100m),
                NumberField("ranges.closenessWithHusband.min", "Closeness with husband minimum", "Optional; use only when this origin colours the marriage.", "30", false, 0m, 100m),
                NumberField("ranges.closenessWithHusband.max", "Closeness with husband maximum", "Optional upper bound.", "60", false, 0m, 100m),
                NumberField("ranges.power.min", "Power minimum", "Optional; set for an origin with a power imbalance.", "50", false, 0m, 100m),
                NumberField("ranges.power.max", "Power maximum", "Optional upper bound.", "80", false, 0m, 100m)),
            Section("Discovery", "Channels describe how the relationship could become visible.",
                TagsField("discoveryChannels", "Discovery channels", "One channel per row.", "mutual-friends,coworkers")),
            Section("Implied relations", "Off-screen people this origin brings with it, and how they relate to the pair.",
                ListField("impliedRelations", "Implied relations", "One row per off-screen person.", "Implied relation",
                    TextField("label", "Label", "The person's label, e.g. His wife.", "His wife"),
                    TextField("relation", "Relation", "The relation to the pair.", "married-to-husband"))),
            Section("Backstory facts", "Facts that are true before the session starts, seeded at genesis with the Backstory channel.",
                ListField("backstoryFacts", "Backstory facts", "One row per backstory fact.", "Backstory fact",
                    PickerField("factTypeId", "Fact type", "The FactType this backstory fact commits.", "intimacy-step", CatalogKinds.FactType),
                    JsonField("args", "Arguments", "One entry per argument the fact type declares; the purpose-built editor replaces this with one picker per argument.", "{\"a\":\"becky\",\"b\":\"dean\"}"))),
            Section("Writer note", "D-619: the public one-line relationship note the shared scene writer sees for a pair with this origin. The prompt renders the entry title and this note; the technical description is never shown to the writer.",
                TextField("writerNote", "Writer note", "The public relationship note for the writer prompt (an old friendship, a first meeting, a work acquaintance). Leave empty only when no pair can use this origin.", "They have known each other for years \u2014 an old friendship, not a first meeting.", false))
        ],
        [DramaPreviewKinds.HeadlessWhatIf],
        ["origin.her-ex", "origin.wife-friend"]);

    // Ã¢â€â‚¬Ã¢â€â‚¬ CompatibilityRule Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬

    private static DramaKindDescriptor CompatibilityRule() => new(
        CatalogKinds.CompatibilityRule,
        "Compatibility rule",
        "A click rule over the a and b bindings: when it applies and which dimensions it moves.",
        typeof(PayloadTypes.CompatibilityRule),
        [
            Section("Applies", "The predicate decides whether the rule runs for a pair. Bindings a and b are the two people.",
                CelField("applies", "Applies", "A CEL predicate over a and b.", "dyad(a, b).attraction > 50", DramaCelContext.CompatibilityRule)),
            Section("Effects", "Each row moves one dimension by a CEL amount.",
                ListField("effects", "Effects", "One row per affected dimension.", "Effect",
                    PickerField("dimension", "Dimension", "The DimensionDefinition the rule writes.", "trust", CatalogKinds.DimensionDefinition),
                    CelField("amount", "Amount", "A CEL decimal amount to add.", "set(dyad(a, b).friction, dyad(a, b).friction + 2)", DramaCelContext.CompatibilityRule)))
        ],
        [DramaPreviewKinds.ClickMatrix],
        ["click.1", "click.2"]);

    // Ã¢â€â‚¬Ã¢â€â‚¬ GenesisRule Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬

    private static DramaKindDescriptor GenesisRule() => new(
        CatalogKinds.GenesisRule,
        "Genesis rule",
        "A need/affect seed, a contradiction, or a requirement checked while genesis runs.",
        typeof(PayloadTypes.GenesisRule),
        [
            Section("Kind", "NeedSeed and AffectSeed use target and value. Contradiction and Requirement use predicate, code, message, and resolutions.",
                EnumField<GenesisRuleKind>("ruleKind", "Rule kind", "NeedSeed, AffectSeed, Contradiction, or Requirement.", "NeedSeed")),
            Section("Seed", "For seed rules, target names a dimension and value is the CEL amount written at genesis.",
                PickerField("target", "Target dimension", "The dimension path a seed writes.", "need.attention", CatalogKinds.DimensionDefinition, false),
                CelField("value", "Value", "A CEL decimal amount to write for the seed.", "clamp(agent(self).need.attention + 5, 0, 100)", DramaCelContext.GenesisRule, false)),
            Section("Contradiction and requirement", "A predicate that should not hold (contradiction) or must hold (requirement), with a code, a message, and the resolutions offered.",
                CelField("predicate", "Predicate", "A CEL predicate checked against the draft seed.", "agent(self).disposition.conscience > 80 and agent(self).affect.guilt < 10", DramaCelContext.GenesisRule, false),
                TextField("code", "Diagnostic code", "The GEN-xxx code this rule reports when it fails.", "GEN-005", false),
                TextField("message", "Message", "The operator-facing message when the rule fails.", "A caring husband with no guilt contradicts the neglect story.", false),
                TagsField("resolutions", "Resolutions", "One actionable resolution per row.", "Raise guilt to at least 20", false))
        ],
        [DramaPreviewKinds.GenesisDraft],
        ["seed.need.attention", "contradiction.neglected-marriage"]);

    // Ã¢â€â‚¬Ã¢â€â‚¬ Vocabulary Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬

    private static DramaKindDescriptor Vocabulary() => new(
        CatalogKinds.Vocabulary,
        "Vocabulary",
        "A named tag list: sexual tags, attraction tags, agenda tags, the arc-direction lexicon, or a leak lexicon.",
        typeof(PayloadTypes.Vocabulary),
        [
            Section("List", "The list id is how every other entry refers to this vocabulary.",
                TextField("listId", "List id", "The vocabulary's stable id.", "sexual-tags")),
            Section("Entries", "Each entry has a key, a label, and a description. The key is what payloads store; the label is what editors show.",
                ListField("entries", "Entries", "One row per vocabulary entry.", "Entry",
                    TextField("key", "Key", "The stored value.", "slow-kiss"),
                    TextField("label", "Label", "The operator-facing label.", "Slow kiss"),
                    TextField("description", "Description", "What the tag means in play.", "A kiss that lingers and is deliberately unhurried.")))
        ],
        [DramaPreviewKinds.UsedBy],
        ["sexual-tags", "agenda-tags"]);

    // Ã¢â€â‚¬Ã¢â€â‚¬ ScenarioSetup Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬

    private static DramaKindDescriptor ScenarioSetup() => new(
        CatalogKinds.ScenarioSetup,
        "Scenario setup",
        "A scenario's Drama section: timeline, cast, relationships, couples, places, openings, tendencies, and boundaries.",
        typeof(PayloadTypes.ScenarioSetup),
        [
            Section("Timeline", "The scenario's clock and prose style. Both resolve from the scenario scope first (A-20).",
                PickerField("timeframeId", "Timeframe", "The TimeframeProfile the scenario runs on.", "timeframe.the-party", CatalogKinds.TimeframeProfile),
                PickerField("writingStyleId", "Writing style", "The WritingStyle every render in this scenario uses.", "style.sultry", CatalogKinds.WritingStyle)),
            Section("Setting and time", "The one or two sentences that keep the scenario's setting true in EVERY render, not only the prologue; the current story time is derived from the timeframe and the state clock and rendered beside it.",
                TextField("settingAnchor", "Setting anchor", "What is true of the setting at every beat (what, where, when). Required: a scenario without it fails validation, and the prompt never invents one.", "The party has just begun; guests are arriving; Ken and Becky have just come up to the guest room with their bags and are staying the night.")),
            Section("Cheating line", "POST-CROSSING (2026-12-09): where this marriage's story says cheating begins. It is the STORY, never a gate - the engine records the pair's first genital contact whatever this says - and a line above what actually happened is exactly the tension the wife's rationalisation beats play (it was only a handjob, I did not cheat). Unset means manual.",
                EnumFieldValues("cheatingLine", "Cheating line", "Where cheating begins for this marriage: flirt, kiss, manual, oral or penetrative. Unset means manual.", "manual", ["flirt", "kiss", "manual", "oral", "penetrative"])),
            Section("Opening wardrobe", "D-166: the occasion the session OPENS on (a dinner party: Formal; a pool day: Swimwear). It ranks the cast's garments when genesis chooses the starting outfit, so a character dressing in a bedroom is dressed for the occasion and not for the room. It is read ONLY at the start — arriving somewhere later re-dresses from that place's own garment hints. Leave unset to read the start place's hints, as before.",
                EnumField<DreamGenClone.Domain.RolePlay.WardrobeGarmentHint>("startingGarmentHints", "Starting occasion", "What the cast is dressing FOR when the session opens. Unset reads the start place's hints.", "Formal", false)),
            Section("Cast", "Every principal and background agent the scenario places. Control decides who plays the character; hard limits stay on the character definition. The other-man capacity is explicit and never truncates an over-capacity cast. Removing a cast member also removes the relationship, marriage and start-presence rows that name them, because a row that names an uncast agent can never be read.",
                NumberField("maxOtherMen", "Maximum other men", "The scenario-authored other-man cast capacity (1..9). A cast above this limit fails validation; it is never truncated.", "2", true, 1m, 9m),
                ListField("cast", "Cast", "One row per agent in the scenario.", "Cast member",
                    TextField("agentId", "Agent", "The scenario agent this row binds.", "becky"),
                    PickerField("characterDefinitionId", "Character definition", "The CharacterDefinition that gives the agent its presets and hard limits.", "char.becky", CatalogKinds.CharacterDefinition),
                    TextField("role", "Role", "The role this agent fills in the scenario.", "wife"),
                    EnumField<CastControl>("control", "Control", "Engine plays the character; OperatorChoice lets the operator decide at session creation.", "Engine"),
                    BoolField("principal", "Principal", "True for a principal character; background agents are not principals.", "true"),
                    ListField("statedFacts", "Stated facts", "Facts that are true for this cast member from the start.", "Stated fact",
                        PickerField("factTypeId", "Fact type", "The FactType this fact commits.", "told", CatalogKinds.FactType),
                        JsonField("args", "Arguments", "One entry per argument the fact type declares; the purpose-built editor replaces this with one picker per argument.", "{\"a\":\"becky\",\"b\":\"dean\"}"),
                        BoolField("truth", "Truth", "True for a true proposition; false for a stated lie.", "true"),
                        EnumFieldValues("channel", "Channel", "Stated facts always seed on the Backstory channel.", "Backstory", ["Backstory"])))),
            Section("Relationships", "One row per principal pair. Leaving the origin empty makes genesis propose one; naming an origin is an explicit choice.",
                ListField("pairs", "Pairs", "One row per principal pair.", "Pair",
                    TextField("a", "First agent", "The first agent in the pair.", "becky"),
                    TextField("b", "Second agent", "The second agent in the pair.", "dean"),
                    PickerField("originTypeId", "Origin type", "The OriginType that explains how they know each other; empty lets genesis propose one.", "origin.her-ex", CatalogKinds.OriginType, false),
                    ListField("statedFacts", "Stated facts", "Facts that are true for this pair from the start.", "Stated fact",
                        PickerField("factTypeId", "Fact type", "The FactType this fact commits.", "told", CatalogKinds.FactType),
                        JsonField("args", "Arguments", "One entry per argument the fact type declares; the purpose-built editor replaces this with one picker per argument.", "{\"a\":\"becky\",\"b\":\"dean\"}"),
                        BoolField("truth", "Truth", "True for a true proposition; false for a stated lie.", "true"),
                        EnumFieldValues("channel", "Channel", "Stated facts always seed on the Backstory channel.", "Backstory", ["Backstory"])))),
            Section("Couples", "A married pair and the marriage presets genesis may draw from. Stated values override the draw.",
                ListField("couples", "Couples", "One row per married pair.", "Couple",
                    TextField("a", "First agent", "The first spouse.", "becky"),
                    TextField("b", "Second agent", "The second spouse.", "husband"),
                    ListField("marriage.options", "Marriage options", "One row per weighted marriage preset.", "Preset option",
                        PickerField("presetId", "Preset", "The Marriage CharacterPreset.", "wife.devoted", CatalogKinds.CharacterPreset),
                        NumberField("weight", "Weight", "The relative draw weight.", "1", true, 0m, 100m)),
                    TextField("stated.type", "Stated type", "A marriage type that overrides the draw; empty uses the drawn value.", "companionate", false),
                    NumberField("stated.frequency", "Stated frequency", "A stated intimacy frequency that overrides the draw.", "45", false, 0m, 100m))),
            Section("Arrangement", "The sanctioned arrangement at the start of the scenario; empty lets the session choose or genesis propose one.",
                TextField("arrangement", "Arrangement", "none, hotwife, or open; empty leaves the choice to session creation.", "hotwife", false)),
            Section("Places", "The scenario's locations with privacy and adjacency. Adjacency is mutual unless listed again on the other side.",
                ListField("locations", "Locations", "One row per Drama location.", "Location",
                    TextField("id", "Id", "The location id used by presence and facts.", "guest-room"),
                    TextField("label", "Label", "The operator-facing name.", "Guest Room"),
                    TextField("legacyLocationId", "Legacy location", "The legacy location id when this place maps onto one.", "591db697-f95e-4aff-b8b6-34ad4c53d3e8", false),
                    NumberField("privacy", "Privacy", "How private the place is, 0..100.", "80", true, 0m, 100m),
                    TagsField("adjacent", "Adjacent", "One adjacent location id per row.", "hallway,game-room"),
                    TextField("voyeurDescription", "Voyeur description", "The hidden-vantage prose for a character above the voyeur disposition threshold. Empty means no vantage here.", "From the closet, the louvered door leaves a narrow line of sight to the bed.", false),
                    BoolField("isDramaOnly", "Drama-only", "True when this place has no asset row; it survives asset projection as authored prose.", "false"),
                    EnumField<DreamGenClone.Domain.RolePlay.WardrobeGarmentHint>("garmentHints", "Garment hints", "The wardrobe this place calls for (a hot tub: Swimwear; a dinner venue: Formal; a bedroom: Sleepwear). It ranks the character's garments when the outfit is resolved and re-resolved on arrival (D-135). Leave unset for a place with no expectation.", "Swimwear", false))),
            Section("Start presence", "Where everyone is when the session opens.",
                ListField("startPresence", "Start presence", "One row per agent.", "Presence",
                    TextField("agentId", "Agent", "The agent this row places.", "becky"),
                    LocationField("locationId", "Location", "The Drama place the agent starts in.", "guest-room"))),
            Section("Openings, tendencies, boundaries", "The prologue opens every session from the scenario's own cast, premise, and authored opening; opening storylets are offered first; tendencies bias selection; boundary rules filter content.",
                PickerListField("openingStoryletIds", "Opening storylets", "Storylets the scenario offers as openings.", "world.arrival", CatalogKinds.Storylet),
                ListField("tendencies", "Tendencies", "One row per tendency and its starting weight.", "Tendency",
                    PickerField("tendencyId", "Tendency", "The TendencyBundle to enable.", "tendency.brief-disappearance", CatalogKinds.TendencyBundle),
                    NumberField("weight", "Weight", "The starting weight for this tendency.", "1", true, 0m, 10m)),
                PickerListField("boundaryRuleIds", "Boundary rules", "Hard boundary rules that apply to this scenario.", "boundary.no-same-sex", CatalogKinds.BoundaryRule)),
            Section("Session defaults", "Optional overrides of EngineSettings.sessionDefaults for sessions created from this scenario.",
                NumberField("sessionDefaults.intensityFloor", "Intensity floor", "The scenario's default lowest rung.", "1", false, 0m, 5m),
                NumberField("sessionDefaults.intensityCeiling", "Intensity ceiling", "The scenario's default highest rung.", "5", false, 0m, 5m)),
            Section("Authored opening", "The scenario's own opening: the prologue establishes this situation verbatim and opens where the opening names it. Every field is optional in the payload, but a present value is never blank; the prologue fails fast when the opening text is absent.",
                TextField("openingTitle", "Opening title", "The opening's authored name.", "Arrival", false),
                TextField("openingText", "Opening text", "The situation the prologue establishes, verbatim.", "The husband and wife have just arrived at the party house.", false),
                LocationField("openingLocationId", "Opening location", "The place the prologue opens in: one of this scenario's Drama places, by label. Leave it empty to open where the first principal starts.", "guest-room", false),
                TextField("openingGuidanceText", "Opening guidance", "The scenario's direction for the opening period (the marriage as it is, routines, what to foreshadow).", "Introduce the characters and the situation.", false)),
            Section("Scene framing and arenas", "The scenario own evening as a timetable: what the rooms are like at this hour, and which activity is available where and when. Absent means the pre-arena behaviour (scene framing falls back to the authored environment bands, and no arena is live).",
                TextField("sceneSatiety", "Scene satiety", "The band that says the scenario scene has played out; the scene-close check reads it. Leave empty to use the engine default.", "warm", false),
                TextField("defaultEnvironmentId", "Default environment", "The environment the session starts in when the scenario does not time it otherwise.", "house-asleep", false),
                JsonField("environments", "Environments", "One entry per authored environment: when it applies, its window band, and how it reads to the writer.", "{\"id\":\"house-asleep\",\"when\":\"true\",\"opportunity\":\"brief\"}", false),
                JsonField("activities", "Activities", "One entry per activity arena: where it happens, which minutes it is open, and which storylets it admits.", "{\"id\":\"cards\",\"locationId\":\"game-room\",\"openMinute\":0,\"closeMinute\":360}", false)),            Section("Prologue aspects", "What the prologue must establish before ordinary play begins. Each aspect becomes a must-include clause for the writer, and the prologue re-issues as another Opening beat until every declared code has been established; empty keeps the prologue a single beat.",
                ListField("prologueAspects", "Prologue aspects", "One row per aspect the opening must establish.", "Prologue aspect",
                    TextField("code", "Code", "Stable code the extraction reports and the completion check reads.", "arrival"),
                    TextField("description", "Description", "What must be on the page for this aspect to count.", "The couple has just arrived and the party has not started."))),
            Section("Premise", "What story this is, in the author's own words. The situation, never the destination: an authored outcome would steer every run to the same ending. Goals and conflicts are orientation for tone and behaviour Ã¢â‚¬â€ they never become contract clauses and never bias selection.",
                TextField("premise.plot", "Premise", "The situation, stated plainly.", "Wife and Husband are at a small party of friends and co-workers."),
                TextField("premise.world", "World", "The place, and the distinct areas it offers.", "A house party with a garden and a hot tub."),
                TextField("premise.timeFrame", "Time frame", "The span the story covers.", "An evening, a night, and a morning."),
                TagsField("premise.goals", "Goals", "What the story is reaching for, as disposition: the prompts phrase these as orientation, never as an outcome to deliver. Optional; one entry per goal.", "make the night count, say yes once more than usual", false),
                TagsField("premise.conflicts", "Conflicts", "Pressure the situation is under, as background disposition the prompts never ask a render to deliver as an event. Optional; one entry per conflict.", "the evening is already slipping away", false))
        ],
        [DramaPreviewKinds.ResolvedValue],
        ["a3f6e87d-a6b0-4161-9888-efec7db35039"]);

    // Ã¢â€â‚¬Ã¢â€â‚¬ Builders Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬

    private static DramaSectionDescriptor Section(string title, string help, params DramaFieldDescriptor[] fields)
        => new(title, help, fields);

    private static DramaFieldDescriptor TextField(string path, string label, string help, string example, bool required = true)
        => new(path, label, help, example, DramaFieldEditor.Text, required);

    /// <summary>
    /// A place reference. The options are the scenario's own places (projected from the Asset Manager, plus the
    /// drama-only places this setup authors), shown by label and stored by Drama place id — a place id has no catalog
    /// entry, so it cannot use <see cref="DramaFieldEditor.Picker"/>.
    /// </summary>
    private static DramaFieldDescriptor LocationField(string path, string label, string help, string example, bool required = true)
        => new(path, label, help, example, DramaFieldEditor.Location, required);

    private static DramaFieldDescriptor NumberField(
        string path,
        string label,
        string help,
        string example,
        bool required = true,
        decimal? min = null,
        decimal? max = null)
        => new(path, label, help, example, DramaFieldEditor.Number, required, Min: min, Max: max);

    private static DramaFieldDescriptor IntegerField(
        string path, string label, string help, string example, decimal min, decimal max, bool required = true)
        => new(path, label, help, example, DramaFieldEditor.Number, required, Min: min, Max: max, IsInteger: true);

    private static DramaFieldDescriptor BoolField(string path, string label, string help, string example, bool required = true)
        => new(path, label, help, example, DramaFieldEditor.Bool, required);

    private static DramaFieldDescriptor EnumField<TEnum>(string path, string label, string help, string example, bool required = true)
        where TEnum : struct, System.Enum
        => new(path, label, help, example, DramaFieldEditor.Enum, required, EnumValues: System.Enum.GetNames<TEnum>());

    private static DramaFieldDescriptor EnumFieldValues(
        string path,
        string label,
        string help,
        string example,
        IReadOnlyList<string> values,
        bool required = true)
        => new(path, label, help, example, DramaFieldEditor.Enum, required, EnumValues: values);

    private static DramaFieldDescriptor TagsField(string path, string label, string help, string example, bool required = true)
        => new(path, label, help, example, DramaFieldEditor.Tags, required);

    private static DramaFieldDescriptor JsonField(string path, string label, string help, string example, bool required = true)
        => new(path, label, help, example, DramaFieldEditor.Json, required);

    private static DramaFieldDescriptor CelField(
        string path,
        string label,
        string help,
        string example,
        DramaCelContext context,
        bool required = true)
        => new(path, label, help, example, DramaFieldEditor.Cel, required, CelContext: context);

    private static DramaFieldDescriptor CelListField(
        string path,
        string label,
        string help,
        string example,
        DramaCelContext context,
        bool required = true)
        => new(path, label, help, example, DramaFieldEditor.CelList, required, CelContext: context);

    private static DramaFieldDescriptor PickerField(
        string path,
        string label,
        string help,
        string example,
        string referenceKind,
        bool required = true)
        => new(path, label, help, example, DramaFieldEditor.Picker, required, ReferenceKind: referenceKind);

    private static DramaFieldDescriptor PickerListField(
        string path,
        string label,
        string help,
        string example,
        string referenceKind,
        bool required = true)
        => new(path, label, help, example, DramaFieldEditor.PickerList, required, ReferenceKind: referenceKind);

    private static DramaFieldDescriptor ListField(
        string path,
        string label,
        string help,
        string itemLabel,
        params DramaFieldDescriptor[] fields)
    {
        var example = itemLabel + ": " + string.Join(
            ", ",
            System.Linq.Enumerable.Select(fields, field => field.Example));
        return new DramaFieldDescriptor(path, label, help, example, DramaFieldEditor.List, true, Fields: fields, ItemLabel: itemLabel);
    }
}
