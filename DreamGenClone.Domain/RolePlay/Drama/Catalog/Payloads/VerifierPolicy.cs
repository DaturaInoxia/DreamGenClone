namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>B-170 DATA-MODEL 3.2 <c>VerifierPolicy.deterministic</c>.</summary>
/// <summary>
/// The deterministic checks the verifier runs. <paramref name="MustIncludeTermCheck"/> matches a must-include clause by
/// its content words; it defaults on for direct construction, and the seeded catalog turns it off, because a clause like
/// "Ask how she is doing and mean it." reduces to the single word "mean" and fails a render that delivers it in
/// substance. ARCHITECTURE-V2 section 13 gives must-include to the LLM verifier.
/// </summary>
public sealed record DeterministicVerifierSettings(
    int WordBandTolerancePercent,
    bool AbsentNameCheck,
    bool CovertLeakCheck,
    bool MustIncludeTermCheck = true,
    bool MustNotTermCheck = true);

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>VerifierPolicy</c>: repair limit and the per-class acceptance policy.
/// <see cref="PerClass"/> is keyed by the ten class names (Crossing, Disclosure, Perception, Commitment, Presence,
/// Style, Tempo, Format, Leak, Boundary).
/// </summary>
public sealed record VerifierPolicy(
    int MaxRepairs,
    SortedDictionary<string, VerifierAction> PerClass,
    DeterministicVerifierSettings Deterministic);
