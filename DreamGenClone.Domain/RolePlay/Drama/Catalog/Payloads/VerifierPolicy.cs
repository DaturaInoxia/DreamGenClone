namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>B-170 DATA-MODEL 3.2 <c>VerifierPolicy.deterministic</c>.</summary>
/// <summary>
/// The deterministic checks the verifier runs. <paramref name="MustIncludeTermCheck"/> matches a must-include clause by
/// its content words; it defaults on for direct construction, and the seeded catalog turns it off, because a clause like
/// "Ask how she is doing and mean it." reduces to the single word "mean" and fails a render that delivers it in
/// substance. ARCHITECTURE-V2 section 13 gives must-include to the LLM verifier.
/// <para>
/// <paramref name="MustNotTermCheck"/> is the mirror check and stays ON in the seed: it reports a clause present only
/// when EVERY content word of it appears, so the any-one-word false positive above has no analogue. It is deterministic
/// (no model call), and a forbidden act the writer put on the page ("a kiss", "sexual contact") is exactly what a
/// conservative every-word match catches. See the live DRAMA-EXT-001 note in <c>DeterministicVerifier</c>.
/// </para>
/// </summary>
public sealed record DeterministicVerifierSettings(
    int WordBandTolerancePercent,
    bool AbsentNameCheck,
    bool CovertLeakCheck,
    bool MustIncludeTermCheck = true,
    bool MustNotTermCheck = true);

/// <summary>
/// GROK-PROSE-FIRST (2026-12-28): the PROSE-FIRST profile's advisory distinction. A profile that carries this block is a
/// prose-first profile; a policy without it is Strict and its acceptance behaviour is exactly the per-class map alone.
/// Both flags are required whenever the block is present (a missing flag is a named validation error, never a silent
/// false): <see cref="AdvisoryReplay"/> makes a replay of an already-played, demonstrably non-state-changing action a
/// journaled warning instead of a blocking continuity violation, and <see cref="AdvisoryRecap"/> does the same for a
/// harmless recap or a repeated closing passage. A finding the classifier cannot establish as literary-only stays
/// blocking with its uncertainty visible.
/// </summary>
public sealed record ProseFirstSettings(
    bool? AdvisoryReplay,
    bool? AdvisoryRecap,
    ProseFirstNarrationSettings? Narration = null);

/// <summary>
/// An explicit opt-in extension; older pinned profiles without it retain external-only narration. D-603 (2026-12-29):
/// when enabled, the scene may narrate a listed present participant's own supplied interiority (feelings, thoughts,
/// decisions, cravings) and residue outright; narrator access is not character knowledge and outsiders stay outside.
/// </summary>
public sealed record ProseFirstNarrationSettings(bool? AllowParticipantInteriority);

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>VerifierPolicy</c>: repair limit and the per-class acceptance policy.
/// <see cref="PerClass"/> is keyed by the <see cref="DreamGenClone.Domain.RolePlay.Drama.Verification.VerificationClass"/>
/// names; every class must have an explicit policy (D-394).
/// <para>
/// GROK-PROSE-FIRST (2026-12-28): <see cref="ProseFirst"/> is null on a Strict policy (the acceptance behaviour is the
/// per-class map alone, unchanged) and carries the advisory distinction on a prose-first profile. The profile's repair
/// budget is <see cref="MaxRepairs"/> itself: the authored prose-first entry configures one repair round.
/// </para>
/// </summary>
public sealed record VerifierPolicy(
    int MaxRepairs,
    SortedDictionary<string, VerifierAction> PerClass,
    DeterministicVerifierSettings Deterministic,
    ProseFirstSettings? ProseFirst = null);
