using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>Storylet.initiator</c>: <c>{ role: string } | { world: true }</c>. Exactly one of
/// <c>Role</c> (a character initiator) or <c>World == true</c> is present; <c>world: false</c> is invalid.
/// </summary>
public sealed record StoryletInitiator(string? Role, bool? World);

/// <summary>B-170 DATA-MODEL 3.2 <c>Storylet.intention</c> (required unless the initiator is <c>World</c>).</summary>
public sealed record StoryletIntention(string Predicate, string Strength);

/// <summary>B-170 DATA-MODEL 3.2 <c>Storylet.roles</c>.</summary>
public sealed record StoryletRole(string Name, string Eligibility, bool Renders, int Order);

/// <summary>B-170 DATA-MODEL 3.2 <c>Storylet.checks[].outcomes[].contract</c>.</summary>
public sealed record OutcomeContract(IReadOnlyList<string> MustInclude, IReadOnlyList<string> MustNot);

/// <summary>B-170 DATA-MODEL 3.2 <c>Storylet.checks[].outcomes</c>.</summary>
public sealed record StoryletOutcome(string Id, IReadOnlyList<string> Effects, OutcomeContract Contract, bool EndsEncounter);

/// <summary>B-170 DATA-MODEL 3.2 <c>Storylet.checks</c>.</summary>
public sealed record StoryletCheck(string Id, OutcomeClass Class, string SubjectRole, string Propensity, IReadOnlyList<StoryletOutcome> Outcomes);

/// <summary>B-170 DATA-MODEL 3.2 <c>Storylet.contract.covertActions[].noticing</c>.</summary>
public sealed record Noticing(string Observer, string Propensity);

/// <summary>B-170 DATA-MODEL 3.2 <c>Storylet.contract.covertActions</c>.</summary>
public sealed record CovertAction(string Id, string ActorRole, string Description, IReadOnlyList<Noticing> Noticing);

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>Storylet.contract</c>.
/// <para>
/// <b><c>MustIncludeByRung</c> (added 2026-11-19, iteration 7).</b> Instructions that are correct at rung 2 can be WRONG at
/// rung 4: a ladder rung whose contract said "barely touching lips" was written at a tender register even when the
/// intensity rung was 4, because the writer follows the specific clause over the rung directive (measured on seeds
/// 20261118 and 7: rung 4, zero explicit terms). A storylet whose band spans several registers therefore declares its
/// must-include instructions PER RUNG, keyed by the resolved rung, and the contract builder uses the set for the rung it
/// actually renders at. <see cref="MustInclude"/> stays the fallback for a rung with no declared set, so a storylet that
/// does not declare any (every non-ladder family) behaves exactly as before.
/// </para>
/// </summary>
public sealed record StoryletContract(
    IReadOnlyList<string> MustInclude,
    IReadOnlyList<string> MustNot,
    string StopCondition,
    IReadOnlyList<CovertAction> CovertActions,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyDictionary<int, IReadOnlyList<string>>? MustIncludeByRung = null);

/// <summary>
/// D-123 (2026-11-28): an act's MECHANICS - what the beat's hands, bodies, sound, response and pacing actually are, and the
/// line it must stop at. Six optional strings; every one is optional because a beat may have mechanics for its hands and
/// nothing to say about pacing. They are DATA on the storylet, not prose in the contract, so the contract builder can compose
/// them with the per-character bodies in the scene.
/// </summary>
public sealed record StoryletMechanics(
    string? Hands = null,
    string? Body = null,
    string? Sound = null,
    string? Response = null,
    string? Pacing = null,
    string? StopHint = null);

public enum ParticipantBindingMode
{
    None,
    Exact,
    AtLeast,
    AllCurrent,
}

public enum ParticipantPoolScope
{
    AnyEligiblePool,
    CurrentEncounterOnly,
    OutsideCurrentEncounter,
}

public enum ParticipantHusbandRole
{
    Optional,
    RequiredAbsent,
    RequiredOutsider,
    RequiredKnownWatcher,
    RequiredParticipant,
    RequiredPresent,
}

public sealed record StoryletOtherMenSpec(
    ParticipantBindingMode? Mode,
    int? Min,
    int? Max,
    ParticipantPoolScope? Scope,
    bool? SymmetricSlots,
    bool? RequiresJoinConsent);

public sealed record StoryletParticipantSpec(
    StoryletOtherMenSpec? OtherMen,
    ParticipantHusbandRole? Husband,
    bool? AllowInSharedEncounter,
    int? BudgetCost);

/// <summary>B-170 DATA-MODEL 3.2 <c>Storylet.cooldown.scope</c>: <c>Storylet | Binding | { tag: string }</c>.</summary>
[JsonConverter(typeof(CooldownScopeJsonConverter))]
public abstract record CooldownScope;

/// <summary>Suppress the storylet globally.</summary>
public sealed record StoryletScope() : CooldownScope;

/// <summary>Suppress the storylet for the current role binding.</summary>
public sealed record BindingScope() : CooldownScope;

/// <summary>Suppress every storylet sharing a tag.</summary>
public sealed record TagScope(string Tag) : CooldownScope;

/// <summary>B-170 DATA-MODEL 3.2 <c>Storylet.cooldown</c> (at least one of <c>minutes</c> / <c>steps</c>).</summary>
public sealed record StoryletCooldown(int? Minutes, int? Steps, CooldownScope Scope);

/// <summary>B-170 DATA-MODEL 3.2 <c>Storylet.intensityBand</c>.</summary>
public sealed record IntensityBand(int Min, int Max);

/// <summary>B-170 DATA-MODEL 3.2 <c>Storylet.milestones</c>.</summary>
public sealed record StoryletMilestone(string RecognizerId, string MilestoneId, string? OnOutcome);

/// <summary>
/// The values <see cref="Storylet.Relocation"/> accepts (added 2026-11-19). A relocation names a destination POLICY
/// rather than a place id, because the place is scenario data and a <c>Global</c> storylet (the escalation ladder) is
/// shared by every scenario: the ladder cannot name <c>guest-room</c> without becoming wrong in a scenario that has no
/// guest room.
/// <para>
/// <c>private</c>: the scene is the scenario's most private declared place
/// (<see cref="DreamGenClone.Domain.RolePlay.Drama.World.LocationMap.MostPrivate"/>), and the beat itself moves its
/// bound roles there (ARCHITECTURE-V2 section 16.1 rules 2-3). The plan records them as arrived, the committer applies the
/// movement with the beat, and the contract stages the walk, so the relocation is a visible event rather than a teleport.
/// It is UNCONDITIONAL: the beat always goes to the most private place, even from an already-private one.
/// </para>
/// <para>
/// <c>private-if-needed</c> (S4b, 2026-11-20): the same destination, but only when the place the beat starts in is not
/// already private enough (<see cref="DreamGenClone.Domain.RolePlay.Drama.World.LocationMap.PrivateEnoughPrivacy"/>).
/// When it is, the beat stays where it is and gathers its other bound roles to the initiator, exactly like a
/// non-relocating rung: no walk is staged and nobody is recorded as relocated. This is the escalation ladder's policy —
/// the measured S4 defect was that a rung in the guest room (privacy 75) still walked the pair out to the garden, which
/// both wasted a private room they already had and removed them from any watcher who was in it.
/// </para>
/// </summary>
public static class StoryletRelocations
{
    /// <summary>The scene is the scenario's most private place and the beat takes its bound roles there.</summary>
    public const string Private = "private";

    /// <summary>
    /// The scene is the most private place only when the current one is not private enough; otherwise the beat stays
    /// where it is and gathers its roles to the initiator.
    /// </summary>
    public const string PrivateIfNeeded = "private-if-needed";

    /// <summary>
    /// THE PARTY AS CONCURRENT ARENAS (2026-11-23): the best private ROOM for this affair, always. It is
    /// <see cref="PrivateIfNeeded"/> without the "already private enough" stay: a garden or a hot tub can be private
    /// enough for an encounter, but entering the other man's own room with him is the COMMITMENT, and the ranking that
    /// prefers his room (owner <c>other</c>) is the one that names it. The destination is the highest-scoring declared
    /// place whose authored owner is not <c>shared</c> — a room, not an outdoor place — so the policy can never walk the
    /// pair to the garden and call it a room.
    /// </summary>
    public const string PrivateRoom = "private-room";

    /// <summary>
    /// D-588b (operator: *"it needs to relocate to a covered area not a private one"*): the destination is a place that
    /// AUTHORS a cover zone, not the most private place. The cover beat hides the pair behind something - a table, a
    /// counter, the back of a sofa - so the room it needs is the room whose authored graph (cover zones, vantages,
    /// sightlines) can hide them. When the place they are already in authors cover, the beat stays; otherwise it walks to
    /// the best covered place. It never treats privacy as the destination.
    /// </summary>
    public const string Covered = "covered";

    /// <summary>True for the scenario-relative private destination policies.</summary>
    public static bool IsPrivatePolicy(string? relocation)
        => string.Equals(relocation, Private, StringComparison.Ordinal)
            || string.Equals(relocation, PrivateIfNeeded, StringComparison.Ordinal)
            || string.Equals(relocation, PrivateRoom, StringComparison.Ordinal);

    /// <summary>
    /// D-378: the watcher-return policy. The beat happens at the place the wife last saw the husband (his alibi), not at
    /// the hiding place he starts in. It is deliberately not one of the private-place policies: the destination is the
    /// sighting, and the storylet only moves the husband role. Missing sighting resolves to nowhere and the beat is
    /// ineligible; the engine never invents a place.
    /// </summary>
    public const string BelievedPlace = "believed-place";

    /// <summary>
    /// D-570: the husband's camera plant goes to the place he expects the encounter to happen. A known pair meeting/plan
    /// may name it; with no usable evidence he guesses, and the room he is already in is a valid guess. The beat's
    /// destination must be a declared, reachable encounter place; the policy moves the husband only, not the pair, and
    /// never makes the encounter happen there. See <c>CameraPlacement.AnticipatedPlace</c>.
    /// </summary>
    public const string AnticipatedPlace = "anticipated-place";

    /// <summary>True for every supported relocation policy.</summary>
    public static bool IsKnownPolicy(string? relocation)
        => IsPrivatePolicy(relocation)
            || string.Equals(relocation, Covered, StringComparison.Ordinal)
            || string.Equals(relocation, BelievedPlace, StringComparison.Ordinal)
            || string.Equals(relocation, AnticipatedPlace, StringComparison.Ordinal);

    /// <summary>
    /// D-316 W6b (operator 2026-12-11: "they should not be moving, the wife and other actors … it should not … try to
    /// move them to be private area"): an ACT never relocates the pair. The act is the encounter's continuation and the
    /// pair are already where they are; the commitment move belongs to the beat that opens the encounter (the content's
    /// <c>world.commit.a-private-room</c>), and every act row declares only the weaker <c>private-if-needed</c>, which
    /// still walked the pair garden -&gt; den -&gt; garden mid-encounter in session <c>52b3225c</c>.
    /// <para>
    /// It is a GENERAL rule: nothing here reads the cast, the concealment or the watcher. The pair stay because an act
    /// does not move them, not because someone is watching.
    /// </para>
    /// </summary>
    public static bool IsActThatNeverMoves(Storylet storylet)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        return storylet.Tags.Contains("ladder", StringComparer.Ordinal);
    }
}

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>Storylet</c>: a situation. CEL fields are the source text (<c>string</c>).
/// <para>
/// <c>Interest</c> is a CEL expression evaluated per candidate under that candidate's role bindings. It accepts either
/// form in payload JSON: a number (<c>"interest": 8</c>, the constant form every non-ladder family keeps) or a string
/// (<c>"interest": "8 + (agent(wife).need.intimacy - 50) / 2"</c>). Both are normalised to the CEL source text, so the
/// constant form remains a valid (literal) expression everywhere.
/// </para>
/// <para>
/// <c>Location</c> is the optional declared scene (ARCHITECTURE-V2 section 16.1 rule 2): one of the scenario's
/// <c>locations</c>. Absent means the beat happens where its initiator is; a declared id the scenario does not define is
/// a named <c>DRAMA-CFG-002</c> failure, never a fallback. It is ignored when absent in serialized form, so an entry
/// without a declaration keeps the payload shape it had before the amendment.
/// </para>
/// <para>
/// <c>Relocation</c> is the optional declared destination POLICY (added 2026-11-19; see
/// <see cref="StoryletRelocations"/>): <c>"private"</c> means the beat happens in the scenario's most private declared
/// place and the beat itself takes its bound roles there; <c>"private-if-needed"</c> does the same only when the place it
/// starts in is not already private enough (S4b). It is the scenario-relative form of <c>Location</c> for content that is
/// shared by every scenario, and it is mutually exclusive with <c>Location</c> (one beat has one declared destination).
/// Absent in serialized form when not declared, so an entry without one keeps its payload shape.
/// </para>
/// </summary>
/// <summary>
/// D-123 (2026-11-28): the values <see cref="Storylet.StopPoint"/> accepts.
/// </summary>
public static class StoryletStopPoints
{
    /// <summary>Stop before the orgasm: the beat ends at the act.</summary>
    public const string StopAtAct = "stop-at-act";

    /// <summary>Run to the orgasm: the beat writes the finish and ends the encounter.</summary>
    public const string FinishInAct = "finish-in-act";

    /// <summary>True for a declared value; null or blank resolves to <see cref="StopAtAct"/>.</summary>
    public static bool IsKnown(string? stopPoint)
        => string.IsNullOrWhiteSpace(stopPoint)
        || string.Equals(stopPoint, StopAtAct, StringComparison.Ordinal)
        || string.Equals(stopPoint, FinishInAct, StringComparison.Ordinal);
}
/// <summary>
/// The encounter act's authored clothing requirement. <c>None</c> means the act has no clothing/exposure requirement
/// and can happen while clothed or naked; it is NOT a cap tier and never enters the cap comparison. The four caps use the
/// one existing <c>ActStaging.ExposureOrder</c> vocabulary/index (<c>cloth=0</c>, <c>freed=1</c>, <c>bare=2</c>,
/// <c>undressed=3</c>). Never on a <c>display.*</c> row.
/// </summary>
public enum ExposureTier
{
    None,
    Cloth,
    Freed,
    Bare,
    Undressed,
}

/// <summary>The encounter contact's authored visibility requirement, separate from the act's exposure depth.</summary>
public enum PublicContact
{
    Open,
    Covered,
    Private,
}

public sealed record Storylet(
    StoryletInitiator Initiator,
    StoryletIntention? Intention,
    IReadOnlyList<StoryletRole> Roles,
    string Preconditions,
    [property: JsonConverter(typeof(StoryletInterestJsonConverter))]
    string Interest,
    IReadOnlyList<string> Tags,
    IReadOnlyList<StoryletCheck> Checks,
    IReadOnlyList<string> Effects,
    StoryletContract Contract,
    string Tempo,
    MinuteRange Duration,
    MinuteRange Gap,
    IntensityBand IntensityBand,
    StoryletCooldown Cooldown,
    IReadOnlyList<StoryletMilestone> Milestones,
    IReadOnlyList<string>? ClosesBasins,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? Location = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? Relocation = null,
    /// <summary>
    /// The beat's intimacy is exclusively between its two rendering roles (added 2026-11-19, iteration 7). The contract
    /// builder then names the pair in every rendering position's must-include ("in this beat the two are Becky and
    /// Dean"), so the writer cannot hand one of the parts to another present character. Measured defect: the ladder's
    /// rung bound <c>other</c> to Dean, the prose made the husband the lover, and the engine still committed the rung's
    /// fact. It is the prose-side half of that fix; the reconciler's pair rule (a fact for the staged pair only) is the
    /// state-side half.
    /// </summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    bool? ExclusivePair = null,
    /// <summary>
    /// THEMES-IGNITE (2026-11-21): the theme class this entry declares — <c>scene-opening</c>,
    /// <c>scene-transforming</c> or <c>ambient</c>. Required for every <c>content:theme</c> entry, absent for every
    /// ordinary storylet; it is what decides when the family may ignite and whether a mid-scene ignition adds a
    /// condition to the scene.
    /// </summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? ThemeClass = null,
    /// <summary>
    /// THEMES-IGNITE: the stage this theme entry plays (<c>spark</c>, <c>pattern</c>, <c>risk</c>, <c>peak</c>,
    /// <c>after</c>). The ignition engine advances a live theme one stage at a time, so the stage is read, not inferred
    /// from the entry id.
    /// </summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? ThemeStage = null,
    /// <summary>
    /// THEMES-IGNITE: the condition an ignition adds to the scene when a <c>scene-transforming</c> theme comes alive
    /// mid-scene ("someone is watching"). It is ADDITIVE: the scene's own contract still runs, and this clause joins it.
    /// </summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? ThemeCondition = null,
    /// <summary>
    /// THE PARTY AS CONCURRENT ARENAS (2026-11-23): the id of the ACTIVITY ARENA this beat happens in — a
    /// <c>ScenarioSetup.activities[]</c> id, never a place id. It is the scenario-relative form of <c>Location</c> for
    /// content shared by every scenario: a Global storylet cannot name <c>living-room</c> without becoming wrong in a
    /// scenario that has no living room, but "the cards" is an arena the schedule defines, and a scenario with no such
    /// arena simply cannot host the beat.
    /// <para>
    /// <b>What it means.</b> The beat resolves its place to the arena's <c>locationId</c> at the session's current minute
    /// and moves its bound roles there (the same declared-movement path a <c>relocation</c> uses), so a beat "in the
    /// cards" happens in the game room, with the walk staged. A beat whose arena is NOT live at this minute is
    /// INELIGIBLE by the name <c>arena:&lt;id&gt;</c> — the timetable says what is available, and a closed arena is not.
    /// It is mutually exclusive with <c>location</c> and with <c>relocation</c>: one beat has one destination.
    /// </para>
    /// </summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? Arena = null,
    /// <summary>
    /// TABLEAU-REACH (2026-11-23): the place AFFORDANCE this beat needs, named against the scenario's
    /// <c>locations[].surfaces</c> (<c>table</c>, <c>bed</c>, <c>counter</c>, …). A beat whose resolved place does not
    /// declare the surface is INELIGIBLE by the name <c>surface:&lt;name&gt;</c>, and the reason is journaled on the
    /// reservation line when a live theme's only act is blocked by it.
    /// <para>
    /// <b>Why a payload field and not a CEL predicate.</b> The surfaces are ScenarioSetup payload metadata, read by the
    /// scene/brief side (<see cref="FrameBands"/>) and by the finish-position rules; the CEL state does not carry them —
    /// the only location member a CEL expression can read is <c>location(agent).privacy</c>. The pack's own precedent for
    /// furniture is therefore a fact the beat writes (<c>at-table</c>, <c>cover(kind: 'table')</c>), and this field is the
    /// engine-side half: it lets a beat REQUIRE the furniture instead of assuming it. It is deliberately the same
    /// <c>surfaces</c> vocabulary the locations declare — one affordance table, no second copy.
    /// </para>
    /// </summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? RequiresSurface = null,
    /// <summary>
    /// ENCOUNTER EXPOSURE (Slice 2): the act's authored clothing requirement. Required on every encounter act; forbidden
    /// on every <c>display.*</c>. The one exposure read is <c>ActExposure.For</c>; no runtime code derives depth from
    /// intensity/ladder/family.
    /// </summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    ExposureTier? ExposureTier = null,
    /// <summary>
    /// ENCOUNTER EXPOSURE (Slice 2): the contact's authored visibility requirement. Required on every encounter act;
    /// forbidden on every <c>display.*</c>.
    /// </summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    PublicContact? PublicContact = null,
    /// <summary>
    /// GROUP SCENES (2026-11-23, THEME-MODEL §2 "Group is not a theme — it is a scene shape"): this beat stages THREE OR
    /// MORE principals together in one room, and the structural half follows from that declaration:
    /// <list type="bullet">
    /// <item>the contract names every participant and states, per participant, the hard boundaries that bind that person
    /// (not just the step's single applicable rule list);</item>
    /// <item>the contract names every participant PAIR the beat stages, from the act's own per-pair <c>intimacy-step</c>
    /// effects, so a position or an act belongs to the pair it was staged with;</item>
    /// <item>the scene prompt renders every participant, because the beat's own movement/co-presence gate puts them in the
    /// scene the PRESENT section is built from;</item>
    /// <item>the commit stage writes one engine <c>group-scene</c> fact naming who was actually in the room, and the scene
    /// boundary opens ONE encounter for the group rather than one per pair (see <c>SceneBoundary</c>).</item>
    /// </list>
    /// It is deliberately NOT <c>exclusivePair</c> (a pair clause would contradict three principals) and it requires
    /// <see cref="GroupParticipants"/> to name at least three rendering roles, one of which is the wife.
    /// </summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    bool? GroupScene = null,
    /// <summary>
    /// GROUP SCENES: the role names of the participants IN THE ROOM, in the order the contract names them (the wife
    /// first). It is the ONE declaration of who the group is: the contract's group clause, the per-participant boundary
    /// lines, the engine <c>group-scene</c> fact and the scene boundary's group encounter all read it, so the four cannot
    /// disagree about who was present. A render-only role the beat keeps OUTSIDE the room (the excluded husband in the
    /// hall) is not listed here; the beat's own must-include says where he is.
    /// </summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<string>? GroupParticipants = null,
    /// <summary>
    /// THE CHEATING GRADIENT (2026-11-23): how much of a betrayal this beat's act is, on the one authored 1-100 scale
    /// (<see cref="BetrayalGravity"/>). It is declared by every act-bearing storylet (the ladder rungs, every group and
    /// collection act and the finish families) and by no ordinary agenda or theme beat, and it is the ONE number the
    /// per-act willingness ceiling, the commit-stage <c>betrayal-act</c> / <c>self-justified</c> records, the guilt the
    /// act lands, the confession and the arcs read. Absent means "this beat is not an act on the scale".
    /// </summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    int? BetrayalGravity = null,
    /// <summary>
    /// THE CHEATING GRADIENT: the act in plain words ("a handjob", "a blowjob", "intercourse", "a group act"), stored
    /// beside the weight so the journaled <c>betrayal-act</c> record and her confession name what she actually did
    /// instead of the binary "cheating". Required with <see cref="BetrayalGravity"/>.
    /// </summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? BetrayalWhat = null,
    /// <summary>
    /// STEP 10 — CHAPTERS / MULTI-DAY SPANS (TIME-AND-OCCASIONS §3.1/§3.2): the beat ENDS THE DAY. A world beat that is
    /// the night closing (the pack's <c>world.bedtime</c>, the campground's <c>campground.world.night</c>) declares it,
    /// and the commit stage's <c>DayCycle</c> closes the day on that beat and lets the sleep carry the clock to the next
    /// day's start. It is a DECLARATION, not a phase: it says nothing about what may be played next, it never orders a
    /// slot, and a scenario with a single chapter ignores it (a one-night span has no day to close). Only a
    /// <c>world</c>-initiated beat may declare it — a character's action does not end the calendar.
    /// </summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    bool? DayEnd = null,
    /// <summary>
    /// D-123 (2026-11-28): THE ACT'S MECHANICS, AS DATA. An act's contract could only ever describe what hands and bodies do in
    /// generic words, because one storylet is shared by every cast - so the clause either contradicted the bodies in the scene or
    /// said nothing. The six optional strings are the beat's own mechanics: what the hands do, what the bodies do, what it
    /// sounds like, how she responds, the pacing, and the line the prose must stop at. The clause never names a body; the
    /// BODIES IN THIS SCENE prompt block supplies the per-character bodies, and the contract builder composes
    /// "identity line + mechanics + use the bodies as described + stop line" so the two halves cannot disagree.
    /// </summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    StoryletMechanics? Mechanics = null,
    /// <summary>
    /// D-123 (2026-11-28): THE STOP POINT, declared by the beat. <c>stop-at-act</c> (the default for every beat that does not say
    /// otherwise) stops before the orgasm; <c>finish-in-act</c> runs to it, writes the <c>finish</c> fact and ends the encounter
    /// the same way the finish family does. The plan records the resolved value, so the verifier and the rung check can honour it
    /// rather than infer it from the prose.
    /// </summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? StopPoint = null,
    /// <summary>
    /// D-527 Phase 3: the authored route by which this join storylet adds its bound joining man to the open encounter.
    /// It is required only when the storylet carries <c>advance:join</c>; it is recorded on the membership fact and is
    /// never inferred from prose or replaced with a code default.
    /// </summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? JoinPath = null,
    /// <summary>
    /// D-527 Phase 6: the authored participant/cardinality policy. It is metadata only until the dynamic binder consumes
    /// this field; current binding continues to use the existing roles and group-scene declarations.
    /// </summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    StoryletParticipantSpec? ParticipantSpec = null);

/// <summary>
/// W7 Option A payload converter for <see cref="Storylet.Interest"/>: accepts the constant form (a JSON number) or the
/// CEL form (a JSON string) and normalises both to CEL source text. A number is written back as a string so the
/// canonical payload never changes shape between the two authored forms. <see cref="Storylet.Interest"/> is the only
/// place this applies; every other CEL field is string-only.
/// </summary>
public sealed class StoryletInterestJsonConverter : JsonConverter<string>
{
    public override string Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return reader.TokenType switch
        {
            JsonTokenType.String when !string.IsNullOrWhiteSpace(reader.GetString())
                => reader.GetString()!,
            JsonTokenType.Number
                => reader.GetDecimal().ToString(CultureInfo.InvariantCulture),
            JsonTokenType.String
                => throw new JsonException("Storylet.interest must be a non-empty CEL expression or a number."),
            _ => throw new JsonException(
                $"Storylet.interest must be a number or a CEL expression string; found {reader.TokenType}."),
        };
    }

    public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options)
        => writer.WriteStringValue(value);
}

/// <summary>Shape-based JSON converter for the <see cref="CooldownScope"/> union.</summary>
public sealed class CooldownScopeJsonConverter : JsonConverter<CooldownScope>
{
    public override CooldownScope Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return reader.TokenType switch
        {
            JsonTokenType.String => reader.GetString() switch
            {
                "Storylet" => new StoryletScope(),
                "Binding" => new BindingScope(),
                var other => throw new JsonException($"Unknown cooldown scope '{other}'. Expected 'Storylet', 'Binding', or an object with 'tag'."),
            },
            JsonTokenType.StartObject => ReadTagScope(ref reader),
            _ => throw new JsonException("Cooldown scope must be 'Storylet', 'Binding', or an object with 'tag'."),
        };
    }

    public override void Write(Utf8JsonWriter writer, CooldownScope value, JsonSerializerOptions options)
    {
        switch (value)
        {
            case StoryletScope:
                writer.WriteStringValue("Storylet");
                break;
            case BindingScope:
                writer.WriteStringValue("Binding");
                break;
            case TagScope tag:
                writer.WriteStartObject();
                writer.WriteString("tag", tag.Tag);
                writer.WriteEndObject();
                break;
            default:
                throw new JsonException($"Unknown cooldown scope type '{value.GetType().Name}'.");
        }
    }

    private static TagScope ReadTagScope(ref Utf8JsonReader reader)
    {
        string? tag = null;
        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.EndObject)
            {
                if (tag is null)
                {
                    throw new JsonException("Cooldown tag scope requires a 'tag' string.");
                }

                return new TagScope(tag);
            }

            if (reader.TokenType == JsonTokenType.PropertyName && reader.GetString() == "tag")
            {
                reader.Read();
                if (reader.TokenType != JsonTokenType.String)
                {
                    throw new JsonException("Cooldown tag scope 'tag' must be a string.");
                }

                tag = reader.GetString();
            }
        }

        throw new JsonException("Unterminated cooldown tag scope object.");
    }
}
