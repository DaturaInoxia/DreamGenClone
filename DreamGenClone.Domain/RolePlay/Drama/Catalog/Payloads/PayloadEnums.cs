namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>B-170 DATA-MODEL 3.2 <c>DimensionDefinition.owner</c>.</summary>
public enum DimensionOwner
{
    Agent,
    Dyad,
    Couple,
    Location,
    World,
    Session,
}

/// <summary>B-170 DATA-MODEL 3.2 <c>DimensionDefinition.type</c>.</summary>
public enum DimensionType
{
    Number,
    Enum,
    Bool,
}

/// <summary>B-170 DATA-MODEL 3.2 <c>DimensionDefinition.writableBy</c> (validator scope for effects).</summary>
public enum WriteContext
{
    Effect,
    Drift,
    Genesis,
}

/// <summary>B-170 DATA-MODEL 3.2 <c>FactType.category</c>.</summary>
public enum FactCategory
{
    LoadBearing,
    Texture,
}

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>FactType.observability</c> (ARCHITECTURE-V2 section 14, amended 2026-11-10): whether a fact type
/// names an event prose can show (<see cref="Observable"/>) or a reading of a scene (<see cref="Interpretive"/>). Only an
/// <see cref="Observable"/> type may reject a step as a prose-originated load-bearing fact; an <see cref="Interpretive"/>
/// claim follows the deviation policy and its effects are withheld where the plan did not decide it.
/// </summary>
public enum FactObservability
{
    Observable,
    Interpretive,
}

/// <summary>B-170 DATA-MODEL 3.2: the load-bearing outcome classes (also used by storylet checks and verifier policy).</summary>
/// <remarks>
/// D-135 (2026-11-30): <see cref="Wardrobe"/> is the class of the garment fact types (<c>garment-worn</c>,
/// <c>garment-adjusted</c>, <c>garment-removed</c>, <c>garment-changed</c>). No storylet check declares it; it exists so a
/// garment fact is a load-bearing, observable fact with its own verifier policy, and so its class maps onto
/// <c>VerificationClass.WardrobeContinuity</c> rather than borrowing a perception or commitment class.
/// </remarks>
public enum OutcomeClass
{
    Crossing,
    Disclosure,
    Perception,
    Commitment,
    Presence,
    Wardrobe,
}

/// <summary>
/// ARCHITECTURE-V2 section 16.1 rule 4 (amended 2026-11-10): what a <c>Presence</c> fact type says happened to the
/// characters it names, so the committer can apply it to agent locations on the same path as a <c>MoveUpdate</c>.
/// <see cref="Move"/> names its destination; <see cref="Arrive"/> names the place entered; <see cref="Depart"/> names
/// where the character went, or takes them off stage when it names none. Absent (<c>null</c>) means the type moves
/// nobody - the presence facts that record a scene played (<c>scene-beat</c>) carry no address.
/// </summary>
public enum PresenceEffect
{
    /// <summary>A relocation to the declared destination in the fact's <c>loc</c> argument.</summary>
    Move,

    /// <summary>An entrance into the place named by <c>loc</c>, or into the beat's recorded location when it names none.</summary>
    Arrive,

    /// <summary>An exit to the place named by <c>loc</c>, or off stage when it names none.</summary>
    Depart,
}

/// <summary>B-170 DATA-MODEL 3.2 <c>FactType.args.type</c>.</summary>
public enum FactArgType
{
    Agent,
    Location,
    Proposition,
    Tag,
    Number,
    Text,
}

/// <summary>B-170 DATA-MODEL 3.2 <c>DriftRule.owner</c>.</summary>
public enum DriftOwner
{
    Agent,
    Dyad,
    Couple,
}

/// <summary>B-170 DATA-MODEL 3.2 <c>BoundaryRule.kind</c>.</summary>
public enum BoundaryKind
{
    Tag,
    Predicate,
    Lexicon,
}

/// <summary>B-170 DATA-MODEL 3.2 <c>TimeframeProfile.endBehavior</c>.</summary>
public enum EndBehavior
{
    Close,
    OfferExtend,
}

/// <summary>B-170 DATA-MODEL 3.2 <c>VerifierPolicy.perClass</c> action.</summary>
public enum VerifierAction
{
    RejectStep,
    AcceptWithDeviation,
}

/// <summary>B-170 DATA-MODEL 3.2 <c>CharacterPreset.layer</c> and <c>RoleDefinition.presetLayers</c>.</summary>
public enum PresetLayer
{
    Personality,
    SexualSelf,
    Marriage,
    Circumstance,
}

/// <summary>B-170 DATA-MODEL 3.2 <c>CharacterDefinition.identity.source</c>.</summary>
public enum CharacterIdentitySource
{
    LegacyCharacterTemplate,
    ScenarioCharacter,
    Persona,
}

/// <summary>B-170 DATA-MODEL 3.2 <c>GenesisRule.ruleKind</c>.</summary>
public enum GenesisRuleKind
{
    NeedSeed,
    AffectSeed,
    Contradiction,
    Requirement,
}

/// <summary>B-170 DATA-MODEL 3.2 <c>ScenarioSetup.cast.control</c> (an operator-controlled principal is operator-choice, not auto-played).</summary>
public enum CastControl
{
    Engine,
    OperatorChoice,
}
