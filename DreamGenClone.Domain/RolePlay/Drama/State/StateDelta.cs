using System.Text.Json.Serialization;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;

namespace DreamGenClone.Domain.RolePlay.Drama.State;

/// <summary>B-170 DATA-MODEL 5.5: one numeric dimension change (<c>{path: {before, after}}</c> in the journal's DeltasJson).</summary>
public sealed record DimensionUpdate(string Path, decimal Before, decimal After);

/// <summary>
/// B-170 DATA-MODEL 5.5: a belief head update produced by the <c>believe</c> effect, or by the engine's own sighting
/// (<see cref="DreamGenClone.Domain.RolePlay.Drama.Journal.SightingWriter"/>). <see cref="AboutAgentId"/> names the person the belief is about and
/// <see cref="SourceFactId"/> cites the committed fact the belief was formed from; both are carried through the journal
/// delta so a replay rebuilds the same <see cref="Belief"/> row and the belief projection can be rebuilt from the
/// journal alone.
/// </summary>
public sealed record BeliefUpdate(
    string HolderId,
    string PropositionKey,
    bool BelievedValue,
    decimal Confidence,
    int Level,
    string Pretence,
    string? AboutAgentId = null,
    string? SourceFactId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? Evidence = null);

/// <summary>B-170 DATA-MODEL 5.5: a milestone fact recorded by the <c>milestone</c> effect (factId points at the milestone fact).</summary>
public sealed record MilestoneUpdate(string RecognizerId, string MilestoneId, string FactId);

/// <summary>B-170 DATA-MODEL 5.5/6.1: a repetition-suppression cooldown update (exactly one of the two ends is set).</summary>
public sealed record CooldownUpdate(string Key, int? UntilMinute, int? UntilStep);

/// <summary>
/// B-170 DATA-MODEL 5.5: a presence change produced by the <c>move</c> effect or by a prose presence fact
/// (ARCHITECTURE-V2 section 16.1 rule 4). A <c>null</c> location means the character is off stage, and it is written only
/// by an EXPLICIT off-stage signal (the reserved <c>off-stage</c> destination); nothing infers it from a missing one.
/// A bare "left the room" leaves the character where they are.
/// </summary>
public sealed record MoveUpdate(string AgentId, string? LocationId);

/// <summary>
/// D-527 Phase 5 Slice 5B (I-68): operator-selected per-axis speech pins captured at mid-session cast admission.
/// Keeps the character's standing <see cref="SpeechProfile"/> bounds intact in
/// <see cref="CastAdmissionDelta.AddedSpeechProfiles"/> while recording exact pinned axis values (including <c>0</c>)
/// separately.
/// </summary>
public sealed record CastAdmissionSpeechPin(
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? Vocal = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? Explicit = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Adoration = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? HusbandReference = null);

/// <summary>
/// D-527 Phase 5 Slice 5B (I-68, DQ-16=1+X+R1, DQ-18=A): additive journaled payload for a mid-session cast admission
/// step. Carries the newly admitted cast member(s), runtime agent(s), directed dyad(s), reason track(s), scenario pair
/// definition(s), preset refs, resolved speech profile(s), any per-axis speech pins, and any newly pinned catalog keys
/// (<c>Kind|EntryId</c>) so replay reproduces the exact state and truncation rolls back exact added pins without
/// mutating step-0 setup.
/// </summary>
public sealed record CastAdmissionDelta(
    IReadOnlyList<CastMember> AddedCastMembers,
    IReadOnlyList<AgentRuntime> AddedAgents,
    IReadOnlyList<DyadRuntime> AddedDyads,
    IReadOnlyList<ReasonTrack> AddedReasons,
    IReadOnlyList<PairDefinition> AddedPairs,
    SortedDictionary<string, GenesisPresetRefs> AddedPresetRefs,
    SortedDictionary<string, SpeechProfile> AddedSpeechProfiles,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    SortedDictionary<string, CastAdmissionSpeechPin>? AddedSpeechPins = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<string>? AddedPinKeys = null);

/// <summary>D-618: one reason track's committed progress and active state after the reason evaluation pass.</summary>
public sealed record ReasonTrackUpdate(string AgentId, string ReasonId, decimal Progress, bool Active);

/// <summary>
/// B-170 DATA-MODEL 5.5: a pure description of the changes an effect list makes (dimension updates, new facts, belief
/// updates, milestone facts, cooldown updates, moves). It never mutates state; the committer applies it.
/// </summary>
public sealed record StateDelta(
    IReadOnlyList<DimensionUpdate> DimensionUpdates,
    IReadOnlyList<Fact> NewFacts,
    IReadOnlyList<BeliefUpdate> BeliefUpdates,
    IReadOnlyList<MilestoneUpdate> MilestoneUpdates,
    IReadOnlyList<CooldownUpdate> CooldownUpdates,
    IReadOnlyList<MoveUpdate> Moves,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<ArcInstance>? Arcs = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    CastAdmissionDelta? CastAdmission = null,
    /// <summary>D-618: reason track updates from the reason evaluation pass; null/empty means none.</summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<ReasonTrackUpdate>? ReasonUpdates = null);
