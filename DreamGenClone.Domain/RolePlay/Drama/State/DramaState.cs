namespace DreamGenClone.Domain.RolePlay.Drama.State;

/// <summary>B-170 DATA-MODEL section 6.1: story time, in clock minutes since the session start.</summary>
public sealed record WorldClock(int Minute);

/// <summary>A repetition-suppression cooldown (DATA-MODEL 6.1: <c>cooldowns</c>).</summary>
public sealed record Cooldown(int? UntilMinute, int? UntilStep);

/// <summary>Completion bookkeeping (DATA-MODEL 6.1: <c>completion?</c>).</summary>
public sealed record Completion(
    SortedDictionary<string, string> Basins,
    string? ClosingStoryletId);

/// <summary>
/// B-170 DATA-MODEL section 6.3: a committed fact. <c>Args</c> values are <see cref="string"/> or <see cref="decimal"/>
/// only (the JSON <c>string | number</c> union).
/// </summary>
public sealed record Fact(
    string FactId,
    string FactTypeId,
    SortedDictionary<string, object> Args,
    string Provenance,
    string Channel,
    bool Truth,
    int ClockMinute,
    int StepIndex,
    bool IsMilestone,
    string? PlannedCheckId,
    string? EvidenceSpan);

/// <summary>B-170 DATA-MODEL section 6.1: the whole runtime state (the canonical hash target).</summary>
public sealed record DramaState(
    string SessionId,
    int StepIndex,
    WorldClock Clock,
    SortedDictionary<string, AgentRuntime> Agents,
    SortedDictionary<string, DyadRuntime> Dyads,
    SortedDictionary<string, CoupleRuntime> Couples,
    SortedDictionary<string, ReasonTrack> Reasons,
    SortedDictionary<string, Belief> Beliefs,
    IReadOnlyList<Fact> Facts,
    IReadOnlyList<ArcInstance> Arcs,
    SortedDictionary<string, Cooldown> Cooldowns,
    SortedDictionary<string, long> Rng,
    string Arrangement,
    Completion? Completion);
