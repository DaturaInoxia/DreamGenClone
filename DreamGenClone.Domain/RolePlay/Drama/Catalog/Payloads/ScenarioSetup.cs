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
    bool Voyeur = false,
    /// <summary>
    /// D-123 (2026-11-28): the character's body IN WORDS, projected once at session creation from the profile's own strings and
    /// snapshotted here so the prompt's BODIES IN THIS SCENE block is deterministic for the life of the session and cannot drift
    /// with a later profile edit. Null means the character authored no body words: the block then prints no line for them and
    /// the prompt invents nothing.
    /// </summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? Body = null);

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
/// <remarks>
/// <b>S2 place affordances</b> (SCENE-FRAMING DESIGN E.1(a)). <see cref="Surfaces"/> is what the body can be put against
/// or on; <see cref="UndressLimit"/> is how far the place lets them undress (<c>full</c>/<c>partial</c>/<c>none</c>);
/// <see cref="Facilities"/> is what the place offers (<c>water</c>, <c>shower</c>, <c>mirror</c>, <c>blind</c>,
/// <c>lock</c>); <see cref="Sound"/> is how far a sound carries (<c>quiet</c>/<c>muffled</c>/<c>carries</c>);
/// <see cref="WalkIn"/> says whether someone can come in unannounced; and <see cref="Opportunity"/> is the place's own
/// window band (<c>brief</c>/<c>some</c>/<c>long</c>/<c>open</c>) — the corridor is <c>brief</c> even on a night with
/// nothing in it. All six are REQUIRED in a loaded pack: a location that omits one is a named schema failure, never a
/// default, because a defaulted affordance is a place the brief silently mis-reads.
/// <para>
/// <see cref="WalkIn"/> is a plain bool rather than the design's <c>{canBeEntered, ways}</c> object for S2: nothing reads
/// the number of approaches yet (S3's interruption arithmetic is where the count becomes load-bearing), and a count with
/// no reader is a field that can disagree with the prose forever. The bool is what the exposure reading needs.
/// </para>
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
    bool IsDramaOnly = false,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<string>? Surfaces = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? UndressLimit = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<string>? Facilities = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? Sound = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    bool? WalkIn = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? Opportunity = null,
    /// <summary>
    /// Whose room this is (2026-11-21): <c>husband-wife</c>, <c>other</c>, <c>shared</c>, or <c>none</c>. Privacy alone
    /// cannot say whether a private room is the marriage bed or the other man's own room, and the escalation's private
    /// relocation must prefer the latter. REQUIRED in a loaded pack (the schema validator names it); nullable in the
    /// record so a test fixture that predates the field is "unowned" rather than a compile break.
    /// </summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? OwnerRole = null);

/// <summary>
/// B-170 SCENE-FRAMING DESIGN E.1(b): one authored ENVIRONMENT — ambient state, not a room property. The party, everyone
/// asleep, the guests gone, the trailer park at night. <see cref="Traffic"/> is who might arrive (<c>none</c>/
/// <c>low</c>/<c>high</c>), <see cref="Discretion"/> is whether being seen matters (<c>relaxed</c>/<c>normal</c>/
/// <c>critical</c>), <see cref="Opportunity"/> is the ambient window band, and <see cref="When"/> is the CEL predicate
/// over committed state that selects it (<c>world.clock.hour &gt;= 2</c>, <c>exists(fact('scene-beat', {code:
/// 'guests-departed'}))</c>, or <c>true</c> for the default).
/// <para>
/// The engine picks the FIRST environment, in declared order, whose <see cref="When"/> is true. The scenario's
/// <c>defaultEnvironmentId</c> must name one of them and that entry must be the LAST declared with a literal
/// <c>true</c> predicate, so "none matched" cannot happen by construction; a load rejects a setup that cannot say which
/// environment it is in.
/// </para>
/// </summary>
public sealed record ScenarioEnvironment(
    string Id,
    string Label,
    string Traffic,
    string Discretion,
    string Opportunity,
    string When,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? Description = null);

/// <summary>
/// B-170 THEME-MODEL / TIME-AND-OCCASIONS-DESIGN: one <b>activity arena</b> of the scenario's evening. An arena is what
/// is AVAILABLE when — the clock and the place — never a slot the engine must play in order. Several are live at the same
/// minute (drinks in the living room, cards in the game room, the garden, the tub), and the chooser decides which of them
/// gets real beats.
/// <para>
/// <see cref="OpenMinute"/> / <see cref="CloseMinute"/> are minutes of the WALL CLOCK the scenario's timeframe starts at
/// (the Party begins at 19:00, so <c>1290</c> is 21:30), and a window whose close is earlier than its open WRAPS
/// midnight (<c>21:30–00:30</c> is 1290 → 30). This keeps the authored data readable as a party schedule and makes a
/// cross-midnight window one entry rather than two. The engine converts the session clock (minutes since the session
/// start) through <c>WorldAdvancer.InstantOf</c>; the conversion is never repeated in content.
/// </para>
/// <para>
/// <see cref="ExpectedRoles"/> names who the arena is FOR (<c>wife</c>, <c>husband</c>, <c>other</c>, <c>guests</c>). A
/// role that names no cast role (only <c>guests</c> does, and it means the background cast) is an ambient expectation and
/// never makes an arena "empty". <see cref="Tags"/> is the content vocabulary the engine reads for the one distinction it
/// needs: an arena tagged <c>social</c> is a room the party is visibly still in, which is what "both gone from the social
/// rooms" is measured against. <see cref="Draw"/> (0..1) is the arena's pull: a beat staged in a live arena whose bound
/// expected roles are there (or arrive with the beat) keeps <c>1 + ArenaBiasWeight * draw</c> times its interest. It
/// scales the EXISTING interest term — it is not a sixth salience term.
/// </para>
/// <para>
/// The private rooms are deliberately NOT arenas: a room with no activity attached is available at every minute, and
/// that is what makes entering one a decision rather than a schedule.
/// </para>
/// </summary>
public sealed record ActivityArena(
    string Id,
    string Label,
    string LocationId,
    int OpenMinute,
    int CloseMinute,
    IReadOnlyList<string> ExpectedRoles,
    IReadOnlyList<string> Tags,
    decimal Draw,
    /// <summary>
    /// THE CHOOSER (STEP 11, TIME-AND-OCCASIONS §3.4/§3.5): the ONE SENTENCE a PASS writes for this activity — "the
    /// buffet came and went; plates piled in the kitchen". It is authored here, not written by the engine, because a pass
    /// is cheap prose but still prose, and a template would read like one. REQUIRED in a loaded pack (the schema
    /// validator names it); nullable in the record so a fixture that predates the field is "cannot be passed" rather
    /// than a compile break, and an activity with no fragment is recorded as skipped instead.
    /// </summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? PassProse = null);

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
/// <see cref="OpeningText"/> is its situation, verbatim, <see cref="OpeningLocationId"/> is the place the opening names
/// — the Drama place id (<see cref="LocationDefinition.Id"/>, the same id start presence and activities use), or, for a
/// setup authored before that rule, the legacy <c>Scenarios.Locations[].Id</c> a place maps onto through
/// <see cref="LocationDefinition.LegacyLocationId"/> — null when it names none, and <see cref="OpeningGuidanceText"/> is
/// the scenario's authored direction for the opening period. All four are null for a scenario that authors no opening; a
/// prologue then fails fast rather than inventing one.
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
/// <para>
/// <see cref="SceneSatiety"/> is the pack-authored scene END predicate (FINISH-SYSTEM-DESIGN decision 12; S1b): the CEL
/// expression the engine's commit-stage boundary pass evaluates to close an open scene, e.g.
/// <c>agent(wife).affect.oversensitivity &gt;= 75 or agent(wife).affect.arousal &lt;= 20</c>. It is authored per scenario
/// (nowhere in code), validated at load (it parses, type-checks and every path it names resolves), and evaluated only for
/// the pair the beat staged. Until S4 it reads HER terms only: the male arousal term has no writer after genesis, so
/// including it would make the boundary depend on a draw that never moves (decision 16). Absent means "this scenario
/// never closes a scene on satiety" — a separation, an interruption or a declared end still closes it.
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
    IReadOnlyList<PrologueAspect>? PrologueAspects = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? SceneSatiety = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<ScenarioEnvironment>? Environments = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? DefaultEnvironmentId = null,
    /// <summary>
    /// THE CONCURRENT ARENAS of the scenario's evening (2026-11-23): what is available when, at the clock and in the
    /// place. Absent/empty means the scenario declares no schedule — the engine then reads no live arena, biases
    /// nothing and writes no <c>both-absent</c>, which is exactly the pre-arena behaviour (the campground, the
    /// fixtures). Private rooms are never arenas: a room with no activity is available at every minute.
    /// </summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<ActivityArena>? Activities = null);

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
