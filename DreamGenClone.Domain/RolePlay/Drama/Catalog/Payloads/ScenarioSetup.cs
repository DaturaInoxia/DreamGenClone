namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>B-170 DATA-MODEL 3.2 <c>ScenarioSetup.cast</c>.</summary>
public sealed record CastMember(
    string AgentId,
    string DisplayName,
    string CharacterDefinitionId,
    string Role,
    CastControl Control,
    bool Principal,
    IReadOnlyList<PropositionSeed> StatedFacts);

/// <summary>B-170 DATA-MODEL 3.2 <c>ScenarioSetup.pairs</c> (absent origin = genesis proposes it).</summary>
public sealed record PairDefinition(string A, string B, string? OriginTypeId, IReadOnlyList<PropositionSeed> StatedFacts);

/// <summary>B-170 DATA-MODEL 3.2 <c>ScenarioSetup.couples.stated</c>.</summary>
public sealed record CoupleStated(string? Type, decimal? Frequency);

/// <summary>B-170 DATA-MODEL 3.2 <c>ScenarioSetup.couples</c>.</summary>
public sealed record CoupleDefinition(string A, string B, PresetOptions Marriage, CoupleStated? Stated);

/// <summary>B-170 DATA-MODEL 3.2 <c>ScenarioSetup.locations</c>.</summary>
public sealed record LocationDefinition(string Id, string Label, string? LegacyLocationId, decimal Privacy, IReadOnlyList<string> Adjacent);

/// <summary>B-170 DATA-MODEL 3.2 <c>ScenarioSetup.startPresence</c>.</summary>
public sealed record Presence(string AgentId, string LocationId);

/// <summary>B-170 DATA-MODEL 3.2 <c>ScenarioSetup.tendencies</c>.</summary>
public sealed record TendencyWeight(string TendencyId, decimal Weight);

/// <summary>B-170 DATA-MODEL 3.2 <c>ScenarioSetup.sessionDefaults</c> (scenario override of <c>EngineSettings.sessionDefaults</c>).</summary>
public sealed record ScenarioSessionDefaults(int? IntensityFloor, int? IntensityCeiling);

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>ScenarioSetup</c>: the scenario's Drama section (scope <c>Scenario:&lt;id&gt;</c>).
/// </summary>
public sealed record ScenarioSetup(
    string TimeframeId,
    string WritingStyleId,
    IReadOnlyList<CastMember> Cast,
    IReadOnlyList<PairDefinition> Pairs,
    IReadOnlyList<CoupleDefinition> Couples,
    string? Arrangement,
    IReadOnlyList<LocationDefinition> Locations,
    IReadOnlyList<Presence> StartPresence,
    IReadOnlyList<string> OpeningStoryletIds,
    IReadOnlyList<TendencyWeight> Tendencies,
    IReadOnlyList<string> BoundaryRuleIds,
    ScenarioSessionDefaults? SessionDefaults);
