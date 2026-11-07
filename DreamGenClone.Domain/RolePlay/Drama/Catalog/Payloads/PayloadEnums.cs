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

/// <summary>B-170 DATA-MODEL 3.2: the five load-bearing outcome classes (also used by storylet checks and verifier policy).</summary>
public enum OutcomeClass
{
    Crossing,
    Disclosure,
    Perception,
    Commitment,
    Presence,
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
