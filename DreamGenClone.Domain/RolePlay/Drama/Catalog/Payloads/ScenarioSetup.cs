using System.Text.Json.Serialization;
using DreamGenClone.Domain.RolePlay;

namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>
/// D-135 section 3.2: one garment of a character's wardrobe as the session snapshot carries it Ã¢â‚¬â€ the linked
/// <c>SceneAsset</c> id (the Asset Manager is the author), its display name, its authored RP prose (what the clothing
/// IS, for the prompt and the studio), the garment hints that rank it for a situation, and whether it has an approved
/// image the production studio can bind. Resolved once at session creation and pinned, so the prompt and the studio
/// read the same snapshot for the life of the session.
/// </summary>
public sealed record WardrobeGarmentDefinition(
    string AssetId,
    string Name,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? Prose,
    WardrobeGarmentHint Hints,
    bool HasApprovedImage);

/// <summary>
/// D-135 section 3.2: one article of the starting outfit. <see cref="Source"/> is <c>wardrobe</c> when the garment is a
/// linked wardrobe item and <c>invented</c> when the engine created it because nothing linked suited the situation.
/// </summary>
public sealed record StartingGarment(
    string Article,
    string Garment,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? AssetId,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? Detail,
    string Source);

/// <summary>
/// D-135 section 3.2: a cast member's resolved wardrobe Ã¢â‚¬â€ the character's whole linked pool (the operator ruled the
/// session chooses from ALL of the character's garments, not one) plus the outfit worn at the session's start.
/// <see cref="Note"/> records the documented absence when the character has no linked garment at all or nothing suited
/// the start location; it is shown on the review screen and never substituted for by a default outfit.
/// </summary>
public sealed record CastWardrobeSnapshot(
    IReadOnlyList<WardrobeGarmentDefinition> Catalogue,
    IReadOnlyList<StartingGarment> InitialOutfit,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? Note = null);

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
    string? Body = null,
    /// <summary>
    /// D-135 (2026-11-30): the character's resolved wardrobe snapshot Ã¢â‚¬â€ every linked garment plus the outfit worn when
    /// the session starts. Resolved once at session creation (the same pass as <see cref="Body"/>) and pinned, so the
    /// worn state the prompts and the production studio read cannot drift with a later wardrobe edit. Null for a
    /// character resolved before this feature existed: the worn state then folds to "not established" (a documented
    /// absence, never a substituted outfit).
    /// </summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    CastWardrobeSnapshot? Wardrobe = null);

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
/// window band (<c>brief</c>/<c>some</c>/<c>long</c>/<c>open</c>) Ã¢â‚¬â€ the corridor is <c>brief</c> even on a night with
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
    string? OwnerRole = null,
    /// <summary>
    /// D-135 (2026-11-30): the garment hints this place calls for (a hot tub: <c>Swimwear</c>; a dinner venue:
    /// <c>Formal</c>; a bedroom: <c>Sleepwear</c>). They RANK the character's wardrobe pool when the outfit is resolved
    /// and re-resolved (D-135 section 3.2/3.6) and they are the trigger for a declared re-dress on arrival; they never
    /// empty the pool. Absent means the place authors no expectation, and the lean and link order alone speak Ã¢â‚¬â€ a
    /// documented authored absence, never a default.
    /// </summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    WardrobeGarmentHint? GarmentHints = null,
    /// <summary>
    /// D-239 (2026-12-08): THE ROOM'S COVER ZONES Ã¢â‚¬â€ the furniture and architecture that can hide a body or a body part
    /// from a viewpoint (the card table that hides the lap, the bar that hides a standing pair's hips, the couch back,
    /// the curtain, the doorway). Authored per place on the asset row like the affordances; an EMPTY list is a real
    /// authored value (a corridor with nothing to hide behind), never a default. A place that authors one of the three
    /// room-graph fields without the other two is a named configuration failure (the projector refuses half a graph).
    /// </summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<CoverZone>? CoverZones = null,
    /// <summary>
    /// D-239: THE ROOM'S VANTAGES Ã¢â‚¬â€ the positions a person can occupy and see from (the husband's chair, the bar
    /// stool, the door, the window, the hearth, the pass-through), with the height they are at and what they face. The
    /// sightlines are drawn between these and the cover zones, so "who can see what from where" is data, not prose.
    /// </summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<Vantage>? Vantages = null,
    /// <summary>
    /// D-239: THE ROOM'S SIGHTLINES Ã¢â‚¬â€ from a vantage to a cover zone or another vantage, the cover objects that sit
    /// between, whether the line is <c>clear</c>/<c>partial</c>/<c>blocked</c>, and what the viewer sees along it. The
    /// relations matter as much as the rows: the table that hides the lap from the husband's chair may not hide it
    /// from the guest at the bar, and a reflective surface RETURNS a line rather than blocking it.
    /// </summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<Sightline>? Sightlines = null,
    /// <summary>
    /// D-263 (2026-12-08): THE COST OF BEING CAUGHT â€” how hard it is to explain the wife and the other man being in this
    /// place together if they are seen entering or leaving, or if her husband finds them there. 0 = completely
    /// explainable (a party room, the bar), 100 = unexplainable (an unassigned cabin with the door locked). This is NOT
    /// <see cref="Privacy"/>: a place can be very private and very hard to explain (the bunkie), or private and easy to
    /// explain (his own den, the garden "we were getting air"). The private relocation ranks by privacy MINUS this cost,
    /// after the pair's risk tolerance and the husband/environment context; it replaces the old owner bonus, which was a
    /// proxy for this one fact. REQUIRED for a private-enough place (the projection and the pack validator name it);
    /// absent on a public place (a public place cannot be a private-relocation destination).
    /// </summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    decimal? EncounterRisk = null,
    /// <summary>
    /// D-263: the authored real-world reason for <see cref="EncounterRisk"/> ("his own room; she could be talking to him"
    /// or "an unassigned cabin, the door locks, nobody has a reason to be in there"). Printed in the relocation's
    /// journal reasons, so the operator can audit why the room was, or was not, chosen.
    /// </summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? RiskNote = null);

/// <summary>
/// D-239: one authored cover zone Ã¢â‚¬â€ a physical object that can occlude a body or a body part from a viewpoint.
/// <para>
/// <see cref="Height"/> is the occluding height in the room's own terms (<c>lap</c>/<c>waist</c>/<c>chest</c>/
/// <c>shoulder</c>/<c>full</c>); <see cref="MaxCoveredParticipants"/> is required positive capacity for a covered
/// participant set; <see cref="Opacity"/> is <c>opaque</c>/<c>translucent</c>/<c>reflective</c> (the mirror
/// and the window glass return or pass a line rather than ending it); <see cref="Fixed"/> is <c>fixed</c>/<c>movable</c>/
/// <c>door-swing</c>; <see cref="Covers"/> names what it hides from a viewer (<c>lap</c>/<c>lower-body</c>/
/// <c>standing-grope</c>/<c>seated-act</c>/<c>whole-body</c>/<c>faces</c>); <see cref="Position"/> is where it is in the
/// room's own terms; <see cref="Note"/> is the authored real-world detail (the height, the depth, the gap, the light).
/// </para>
/// <para>
/// The vocabulary is validated by <c>PayloadSchemaValidator.ValidateRoomGraph</c> at pack load and by the asset
/// projection; an unknown value is a named configuration failure, never a default.
/// </para>
/// </summary>
public sealed record CoverZone(
    string Id,
    string Label,
    string Kind,
    string Height,
    string Opacity,
    string Fixed,
    IReadOnlyList<string> Covers,
    string Position,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? Note = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    int? MaxCoveredParticipants = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    decimal? DiscoverRisk = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? DiscoverRiskNote = null);

/// <summary>
/// D-239: one authored vantage Ã¢â‚¬â€ a position a person occupies and sees from. <see cref="Kind"/> names the position
/// (<c>chair</c>/<c>stool</c>/<c>door</c>/<c>window</c>/<c>pass-through</c>/<c>hearth</c>/<c>bench</c>/<c>standing</c>/
/// <c>stair</c>/<c>bed-edge</c>); <see cref="Height"/> is <c>seated</c>/<c>standing</c>/<c>kneeling</c>;
/// <see cref="OccupiedBy"/> names the cast roles the position is FOR (<c>husband</c>/<c>wife</c>/<c>other</c>/
/// <c>guests</c>; empty for a position nobody is assigned) so the engine can find the husband's seat rather than guess
/// one; <see cref="Facing"/> and <see cref="Position"/> use the room's own words. Vantages are the ends of the sightline
/// graph; a facade spot is a (cover zone the couple uses, vantage the husband occupies) pair whose sightline row states
/// the visible/hidden split.
/// </summary>
public sealed record Vantage(
    string Id,
    string Label,
    string Kind,
    string Height,
    IReadOnlyList<string> OccupiedBy,
    string Facing,
    string Position,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? Note = null);

/// <summary>
/// D-239: one authored sightline Ã¢â‚¬â€ from a <see cref="Vantage"/> to a cover zone or another vantage. <see cref="BlockedBy"/>
/// lists the cover ids that occlude it, in order; <see cref="State"/> is <c>clear</c>/<c>partial</c>/<c>blocked</c>;
/// <see cref="Reveals"/> states what is visible along it in the room's own words; <see cref="Note"/> gives the real-world
/// reason (the seated eye level, the table height, the angle, the light, the crowd, the door swing).
/// </summary>
public sealed record Sightline(
    string Id,
    string From,
    string To,
    IReadOnlyList<string> BlockedBy,
    string State,
    string Reveals,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? Note = null);

/// <summary>
/// B-170 SCENE-FRAMING DESIGN E.1(b): one authored ENVIRONMENT Ã¢â‚¬â€ ambient state, not a room property. The party, everyone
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
/// is AVAILABLE when Ã¢â‚¬â€ the clock and the place Ã¢â‚¬â€ never a slot the engine must play in order. Several are live at the same
/// minute (drinks in the living room, cards in the game room, the garden, the tub), and the chooser decides which of them
/// gets real beats.
/// <para>
/// <see cref="OpenMinute"/> / <see cref="CloseMinute"/> are minutes of the WALL CLOCK the scenario's timeframe starts at
/// (the Party begins at 19:00, so <c>1290</c> is 21:30), and a window whose close is earlier than its open WRAPS
/// midnight (<c>21:30Ã¢â‚¬â€œ00:30</c> is 1290 Ã¢â€ â€™ 30). This keeps the authored data readable as a party schedule and makes a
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
/// scales the EXISTING interest term Ã¢â‚¬â€ it is not a sixth salience term.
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
    /// THE CHOOSER (STEP 11, TIME-AND-OCCASIONS Ã‚Â§3.4/Ã‚Â§3.5): the ONE SENTENCE a PASS writes for this activity Ã¢â‚¬â€ "the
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
/// Ã¢â‚¬â€ the Drama place id (<see cref="LocationDefinition.Id"/>, the same id start presence and activities use), or, for a
/// setup authored before that rule, the legacy <c>Scenarios.Locations[].Id</c> a place maps onto through
/// <see cref="LocationDefinition.LegacyLocationId"/> Ã¢â‚¬â€ null when it names none, and <see cref="OpeningGuidanceText"/> is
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
/// never closes a scene on satiety" Ã¢â‚¬â€ a separation, an interruption or a declared end still closes it.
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
    /// place. Absent/empty means the scenario declares no schedule Ã¢â‚¬â€ the engine then reads no live arena, biases
    /// nothing and writes no <c>both-absent</c>, which is exactly the pre-arena behaviour (the campground, the
    /// fixtures). Private rooms are never arenas: a room with no activity is available at every minute.
    /// </summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<ActivityArena>? Activities = null,
    /// <summary>
    /// D-166 (operator ruling 2026-12-03): the OCCASION the scenario opens on Ã¢â‚¬â€ what the cast is dressing FOR at the
    /// session's start (a dinner party: <c>Formal</c>; a pool day: <c>Swimwear</c>). Read ONLY when genesis chooses the
    /// starting outfit; arrival re-dress keeps reading the place's own hints, so a bedroom a party guest passes through
    /// does not demand evening wear. Absent means the opening reads the start place's hints, exactly as before.
    /// </summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    WardrobeGarmentHint? StartingGarmentHints = null,
    /// <summary>
    /// POST-CROSSING (2026-12-09, `POST-CROSSING-PLAN` §2.1): WHERE CHEATING BEGINS FOR THIS MARRIAGE — <c>flirt</c>,
    /// <c>kiss</c>, <c>manual</c>, <c>oral</c> or <c>penetrative</c>. It is the STORY, never a gate: the crossing state is
    /// always the pair's first genital contact, and a line higher than what happened is exactly the tension the wife's
    /// rationalisation and guilt beats argue about ("it was only a handjob"). Genesis writes it once as the
    /// <c>cheating-line</c> fact so content can read it; nothing in selection or verification reads it. Absent means the
    /// plan's default, <c>manual</c> (authored, not a silent state fallback).
    /// </summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? CheatingLine = null,
    /// <summary>
    /// D-527 DQ-1: the required, scenario-authored capacity of the other-man cast pool. It is validated in the
    /// inclusive range 1..9; an over-capacity cast is rejected and never truncated.
    /// </summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    int? MaxOtherMen = null);

/// <summary>
/// One aspect the scenario's prologue must establish before ordinary play: a stable <see cref="Code"/> (the key the
/// extraction reports and the completion check reads) and a human <see cref="Description"/> of what must be on the page.
/// </summary>
public sealed record PrologueAspect(string Code, string Description);

/// <summary>
/// What story this is, in the author's own words, taken from the legacy <c>Scenarios</c> row (DATA-MODEL 3.2).
/// <para>
/// <see cref="Plot"/> is the situation Ã¢â‚¬â€ <i>"Wife and Husband are at a small party of friends and co-workers. They are
/// staying the night in one of the guest rooms."</i> Ã¢â‚¬â€ never the destination. <see cref="World"/> and
/// <see cref="TimeFrame"/> describe the place and the span of the story, both of which the model needs and neither of
/// which decides anything.
/// </para>
/// <para>
/// <see cref="Goals"/> and <see cref="Conflicts"/> are the scenario designer's authoring notes (D-499): what the story is
/// about and what pressures it under, kept in the payload for the designer and the editors. They are NOT writer-prompt
/// content — no render carries them, they never enter the CONTRACT and never bias selection; the moment's direction is
/// the beat's contract, the scene frame and the state. Both are null/absent for a scenario that authors none; a blank
/// entry is dropped, not carried.
/// </para>
/// </summary>
public sealed record ScenarioPremise(
    string Plot,
    string World,
    string TimeFrame,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<string>? Goals = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<string>? Conflicts = null);
