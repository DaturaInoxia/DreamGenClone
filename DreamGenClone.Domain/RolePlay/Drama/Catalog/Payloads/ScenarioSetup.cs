using System.Text.Json.Serialization;

namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>ScenarioSetup.cast</c>. <see cref="Voyeur"/> is not authored in the base setup: it is
/// resolved at session creation from the scenario character's encounter profile and written into the resolved
/// setup snapshot. The Drama prompt reads the snapshot flag, not the generated disposition dimension.
/// </summary>
public sealed record CastMember(
    string AgentId,
    string DisplayName,
    string CharacterDefinitionId,
    string Role,
    CastControl Control,
    bool Principal,
    IReadOnlyList<PropositionSeed> StatedFacts,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    bool Voyeur = false);

/// <summary>B-170 DATA-MODEL 3.2 <c>ScenarioSetup.pairs</c> (absent origin = genesis proposes it).</summary>
public sealed record PairDefinition(string A, string B, string? OriginTypeId, IReadOnlyList<PropositionSeed> StatedFacts);

/// <summary>B-170 DATA-MODEL 3.2 <c>ScenarioSetup.couples.stated</c>.</summary>
public sealed record CoupleStated(string? Type, decimal? Frequency);

/// <summary>B-170 DATA-MODEL 3.2 <c>ScenarioSetup.couples</c>.</summary>
public sealed record CoupleDefinition(string A, string B, PresetOptions Marriage, CoupleStated? Stated);

/// <summary>B-170 DATA-MODEL 3.2 <c>ScenarioSetup.locations</c>.</summary>
/// <remarks>
/// <c>Description</c> is what the place looks like and what kind of scene it makes possible: the prose a character's
/// prompt carries so "guest-room" stops being a category and becomes a room with a low bed, a window that sticks and a
/// door that does not quite close. Without it every location renders as a generic space and there is nothing to move to.
/// </remarks>
public sealed record LocationDefinition(
    string Id,
    string Label,
    string? LegacyLocationId,
    decimal Privacy,
    IReadOnlyList<string> Adjacent,
    string Description,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? VoyeurDescription = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    bool IsDramaOnly = false);

/// <summary>B-170 DATA-MODEL 3.2 <c>ScenarioSetup.startPresence</c>.</summary>
public sealed record Presence(string AgentId, string LocationId);

/// <summary>B-170 DATA-MODEL 3.2 <c>ScenarioSetup.tendencies</c>.</summary>
public sealed record TendencyWeight(string TendencyId, decimal Weight);

/// <summary>B-170 DATA-MODEL 3.2 <c>ScenarioSetup.sessionDefaults</c> (scenario override of <c>EngineSettings.sessionDefaults</c>).</summary>
public sealed record ScenarioSessionDefaults(int? IntensityFloor, int? IntensityCeiling);

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>ScenarioSetup</c>: the scenario's Drama section (scope <c>Scenario:&lt;id&gt;</c>).
/// <para>
/// The authored opening (<c>Scenarios.Openings[0]</c>) is carried here so the prologue can open on the scenario's own
/// establishing moment instead of inventing one: <see cref="OpeningTitle"/> is the opening's authored name,
/// <see cref="OpeningText"/> is its situation, verbatim, <see cref="OpeningLocationId"/> is the legacy
/// <c>Scenarios.Locations[].Id</c> the opening names (null when it names none; resolve it through
/// <see cref="LocationDefinition.LegacyLocationId"/>), and <see cref="OpeningGuidanceText"/> is the scenario's authored
/// direction for the opening period. All four are null for a scenario that authors no opening; a prologue then fails fast
/// rather than inventing one.
/// </para>
/// <para>
/// <see cref="PrologueAspects"/> is the scenario's declaration of what its prologue must ESTABLISH before ordinary play
/// begins. Each aspect carries a stable <see cref="PrologueAspect.Code"/> and a human description of what must be on the
/// page. A prologue whose aspects are not all established re-issues as another Opening beat (never a step counter), and
/// an absent/empty list keeps the prologue a single beat.
/// </para>
/// <para>
/// <see cref="SettingAnchor"/> is what is true of the scenario's setting at EVERY beat, not just the prologue: the one
/// or two sentences that keep "the party has just begun; guests are arriving; they have just come up to the guest room"
/// or "the trailer park in the midsummer heat" in front of the writer after the prologue is no longer in the prompt.
/// It is REQUIRED: the schema validator names <c>settingAnchor</c> when it is missing, and the prompt builder fails fast
/// rather than inventing a setting. It is rendered in the same bounded prompt section as the current story time.
/// </para>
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
    ScenarioSessionDefaults? SessionDefaults,
    string SettingAnchor,
    ScenarioPremise? Premise = null,
    string? OpeningTitle = null,
    string? OpeningText = null,
    string? OpeningLocationId = null,
    string? OpeningGuidanceText = null,
    IReadOnlyList<PrologueAspect>? PrologueAspects = null);

/// <summary>
/// One aspect the scenario's prologue must establish before ordinary play: a stable <see cref="Code"/> (the key the
/// extraction reports and the completion check reads) and a human <see cref="Description"/> of what must be on the page.
/// </summary>
public sealed record PrologueAspect(string Code, string Description);

/// <summary>
/// What story this is, in the author's own words, taken from the legacy <c>Scenarios</c> row (DATA-MODEL 3.2).
/// <para>
/// <see cref="Plot"/> is the situation — <i>"Wife and Husband are at a small party of friends and co-workers. They are
/// staying the night in one of the guest rooms."</i> — never the destination. <see cref="World"/> and
/// <see cref="TimeFrame"/> describe the place and the span of the story, both of which the model needs and neither of
/// which decides anything.
/// </para>
/// <para>
/// <see cref="Goals"/> and <see cref="Conflicts"/> are the authored ORIENTATION, not outcomes. They say what the story is
/// reaching for and what pressure the situation is under, so the prose and the characters' behaviour carry that
/// disposition. They are deliberately NOT contract clauses and never bias selection: the prompts phrase them as
/// disposition, so no render is ever told to deliver them as an event. Both are null/absent for a scenario that authors
/// none; a blank entry is dropped, not carried.
/// </para>
/// </summary>
public sealed record ScenarioPremise(
    string Plot,
    string World,
    string TimeFrame,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<string>? Goals = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<string>? Conflicts = null);
