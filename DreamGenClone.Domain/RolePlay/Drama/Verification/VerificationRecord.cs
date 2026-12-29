using System.Text.Json.Serialization;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Domain.RolePlay.Drama.Verification;

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>VerifierPolicy.perClass</c>: the violation classes. Every violation carries exactly one of
/// them, so the repair loop's per-class policy lookup is total and DATA-MODEL 8's <c>violations[].class</c> value is
/// always a policy key. <see cref="WardrobeContinuity"/> is the class for a state-of-dress regression
/// (<c>wardrobeStateRegression</c>) or an unexplained replacement of recorded wear; the recorded wardrobe list is a
/// baseline, not an allow-list — a new garment the actor introduces is allowed (D-382, 2026-12-15; <c>namedNotWorn</c>
/// is retired for the verifier).
/// </summary>
public enum VerificationClass
{
    Crossing,
    Disclosure,
    Perception,
    Commitment,
    Presence,
    Style,
    Tempo,
    Format,
    Leak,
    Boundary,
    WardrobeContinuity,

    /// <summary>
    /// THE STAGING NEVER CONTRADICTS THE ACT (2026-12-07, session c645aadc step 8): the contract's "Staged:" clause is a
    /// POSITION/EXPOSURE statement, and a page that stages a different position ("she stood at the dresser" against "on
    /// her back beneath him") is a contract contradiction, not an ordinary missed flavour. It gets its own class so the
    /// policy can reject it without making every missed must-include blocking; the parser promotes a `mustIncludeMissing`
    /// whose quoted clause is the staging clause from <see cref="VerificationClass.Commitment"/> to this class.
    /// </summary>
    Staging,

    /// <summary>
    /// THE ENCOUNTER CONTINUES (2026-12-08, session 1d4bfe43 step 21): the contract's "Continue the encounter already
    /// open: this beat is the next part of the same act, not a cut back to the party and not a restart of the moment"
    /// clause is the beat's continuity, not an ordinary missed flavour. A page that cuts back to the party and restarts
    /// the moment was reported as a Commitment and committed (the policy accepts Commitment), so the step-21 finish
    /// shipped with the party replay. The class is RejectStep and the parser promotes the clause's missed-must-include
    /// from Commitment to this class (see <c>ContractBuilder.ContinueEncounterClause</c>).
    /// </summary>
    Continuity,

    /// <summary>
    /// D-379 S4 (2026-12-15): the selected ladder/finish act's DEFINING clause — its authored defining must-include,
    /// the composed physical/mechanics clause ("The act: ... Its mechanics: ..."), the open-act continuity clause, or
    /// the "a new act starting in this beat" prohibition — failed. An ordinary missed Commitment is AcceptWithDeviation;
    /// a wrong-act render is not a deviation but a failed act: the prose did not show the act the manager selected or
    /// started a different one. This class is always RejectStep, independent of the configured Commitment policy (see
    /// <see cref="VerificationClasses.ActionFor"/>), and the repair loop never lets the must-not survival path absorb it.
    /// </summary>
    ActDefining,
}

/// <summary>
/// The evidence vocabulary of a violation. DATA-MODEL 8 gives a violation exactly <c>{agentId, class, evidence}</c>, so
/// the finer kind ARCHITECTURE-V2 section 9 names (<c>MustIncludeMissing</c>, <c>MustNotPresent</c>,
/// <c>StopOverrun</c>, ...) is carried as the evidence prefix: <c>"&lt;kind&gt;: &lt;detail&gt;"</c>. The kind is what the
/// fact reconciler compares against (a <c>mustIncludeMissing</c> violation versus an extraction-confirmed planned
/// outcome is the <c>DRAMA-EXT-001</c> contradiction), and the deterministic verifier and the verifier prompt template
/// both emit only kinds from this list.
/// </summary>
public static class VerificationKinds
{
    public const string Format = "format";

    public const string WordBandMissed = "wordBandMissed";

    public const string StopOverrun = "stopOverrun";

    public const string TempoOverrun = "tempoOverrun";

    public const string CovertInPublic = "covertInPublic";

    public const string PrivateInPublic = "privateInPublic";

    public const string CovertActionMissing = "covertActionMissing";

    public const string UnknownCovertAction = "unknownCovertAction";

    public const string MustIncludeMissing = "mustIncludeMissing";

    public const string MustNotPresent = "mustNotPresent";

    /// <summary>
    /// B1 (2026-11-28): the prose gave a bound role's actions to a different present character. The facts then follow the
    /// bound agent, so the state records a courtship the bound man never performed.
    /// </summary>
    public const string RoleSubstitution = "roleSubstitution";

    public const string AbsentAgentNamed = "absentAgentNamed";

    /// <summary>
    /// ARCHITECTURE-V2 section 16.1 rule 5 (amended 2026-11-10): a role the beat bound is not at the beat's recorded
    /// location, so the scene would stage a character where the state does not have them. A <c>Presence</c> violation.
    /// </summary>
    public const string RoleOffStage = "roleOffStage";

    public const string BoundaryHit = "boundaryHit";

    public const string KnowledgeOutsideView = "knowledgeOutsideView";

    public const string ParticipantInteriority = "participantInteriority";

    /// <summary>
    /// The pre-amendment kind for a planned outcome the extraction did not confirm (ARCHITECTURE-V2 section 14 before
    /// 2026-11-10). It was a step-blocking violation; the reconciler no longer writes it for a <c>lands</c> outcome - an
    /// unconfirmed outcome is now the journaled <see cref="UnconfirmedWithheld"/> deviation - but it stays in the
    /// vocabulary so journaled evidence from older steps still splits.
    /// </summary>
    public const string OutcomeUnconfirmed = "outcomeUnconfirmed";

    public const string UnknownPlannedOutcome = "unknownPlannedOutcome";

    /// <summary>
    /// The pre-amendment generic kind for a prose-originated load-bearing fact (ARCHITECTURE-V2 section 14 before
    /// 2026-11-10). The reconciler no longer writes it - a plan-less fact is now a <c>proseContradiction</c> or a
    /// <c>proseAddition</c> - but it stays in the vocabulary so journaled evidence from older steps still splits.
    /// </summary>
    public const string ProseLoadBearing = "proseLoadBearing";

    /// <summary>
    /// ARCHITECTURE-V2 section 14 (amended 2026-11-10): a prose-originated load-bearing fact that CONTRADICTS the plan -
    /// it shows the outcome of a decided check whose branch refused it, for a role that check bound. It is a
    /// step-blocking violation of the fact's class.
    /// </summary>
    public const string ProseContradiction = "proseContradiction";

    /// <summary>
    /// ARCHITECTURE-V2 section 14 (amended 2026-11-10): a prose-originated load-bearing fact that merely ADDS an event
    /// the plan did not mention. It is a journaled deviation, never a violation, and its effects apply.
    /// </summary>
    public const string ProseAddition = "proseAddition";

    /// <summary>
    /// ARCHITECTURE-V2 section 14 (amended 2026-11-10): a prose-originated load-bearing fact of an <c>Interpretive</c>
    /// fact type. It is a journaled deviation, never a violation, and its effects are withheld.
    /// </summary>
    public const string InterpretiveWithheld = "interpretiveWithheld";

    /// <summary>
    /// ARCHITECTURE-V2 section 14 (amended 2026-11-10): a planned <c>lands</c> outcome the extraction did not confirm.
    /// Silence is not a contradiction - the prose not showing an act is not evidence that it failed - so this is a
    /// journaled deviation, never a violation, and the planned branch's effects and outcome-gated milestones are
    /// withheld. The prose stands and the state does not move.
    /// </summary>
    public const string UnconfirmedWithheld = "unconfirmedWithheld";

    /// <summary>
    /// ARCHITECTURE-V2 section 14 (amended 2026-11-10): the extraction answer stayed unreadable after its one repair.
    /// The step treats it as silence (no facts) and withholds any planned <c>lands</c> outcome exactly as it withholds an
    /// unconfirmed one; the unreadable answer itself is journaled with a code and a reason. This is not a contradiction:
    /// it never rejects the step.
    /// </summary>
    public const string ExtractionUnusable = "extractionUnusable";

    /// <summary>
    /// ARCHITECTURE-V2 section 16.1 rule 4 (amended 2026-11-10): a prose-originated presence fact whose movement the world
    /// model refused (an unknown or unreachable place, a missing destination). It is a journaled deviation - the prose
    /// stands, the movement is discarded, nobody moves - never a step-blocking violation.
    /// </summary>
    public const string PresenceRejected = "presenceRejected";

    /// <summary>
    /// ARCHITECTURE-V2 section 16.1 rule 6 (added 2026-11-10, widened 2026-11-17): a committed state left EVERY principal
    /// character off stage (only the background cast remains), or left off stage a principal bound to an ACTIVE arc - a
    /// character the story currently depends on. It is a journaled deviation when the seeded Presence policy is
    /// <c>AcceptWithDeviation</c>, and a warning debug event always; it never fails the step, because a story's very end
    /// may legitimately empty the stage. The evidence names the off-stage principals.
    /// </summary>
    public const string CastOffStage = "castOffStage";

    /// <summary>
    /// ARCHITECTURE-V2 section 16.1 rule 7 (proposed 2026-11-18): a committed state has left a principal character ON
    /// stage but isolated - present, and in a place with no other principal - for more consecutive beats than the guard's
    /// threshold. It is the sibling of <see cref="CastOffStage"/>: the off-stage guard cannot see this shape, because the
    /// stranded character is still in the world. It is a journaled deviation when the seeded Presence policy is
    /// <c>AcceptWithDeviation</c>, and a warning debug event always; it never fails the step, because a diagnostic may
    /// never decide the story.
    /// </summary>
    public const string CastIsolated = "castIsolated";

    /// <summary>
    /// ARCHITECTURE-V2 section 14 (D-135, 2026-11-30): a committed extraction claim whose Agent argument names an agent the
    /// session does not contain. The commit boundary refuses the FACT and journals it here; the step commits. Session
    /// <c>840bd051</c> step 17 died with <c>DRAMA-CEL-003 agent 'Ken' does not exist</c> on exactly this claim, because a
    /// per-fact mistake was reaching the fact type's own effects as if it were a plan violation.
    /// </summary>
    public const string FactRejected = "factRejected";

    /// <summary>
    /// D-135 (2026-11-30): the prose names or interacts with a garment the character is not recorded wearing, with no
    /// dressing shown (the "jacket appears" case). Class: <see cref="VerificationClass.WardrobeContinuity"/>.
    /// <para>
    /// D-382 (2026-12-15, session 1e56d413 step 3, operator): RETIRED for the verifier — the recorded wardrobe list is a
    /// baseline, not an allow-list, and an actor may introduce clothing (the extractor records it as garment-worn). The
    /// constant stays for the legacy evidence the <see cref="WardrobeContinuityFilter"/> still reads.
    /// </para>
    /// </summary>
    public const string NamedNotWorn = "namedNotWorn";

    /// <summary>
    /// D-135 (2026-11-30): the prose contradicts the recorded state of dress — a garment described as worn after it was
    /// removed, or re-fastened with no dressing prose; a recorded worn/adjusted garment replaced by different clothes
    /// with no shown or logical explanation (D-382). Class: <see cref="VerificationClass.WardrobeContinuity"/>.
    /// </summary>
    public const string WardrobeStateRegression = "wardrobeStateRegression";

    /// <summary>
    /// THE PAGE STAYS IN THE BEAT'S PLACE (2026-12-08, session <c>ad34b608</c> step 11): the beat's place is the plan's
    /// recorded location (ARCHITECTURE-V2 section 16.1), and a page that opens the scene in a different authored room has
    /// moved the beat. Session step 11 planned <c>garden</c> and the page opened "In the guest room at the top of the
    /// stairs"; the state stayed in the garden and the next page was back in the garden - the reader saw a jump. The
    /// deterministic verifier reports this on the SCENE's opening clause (a background mention of another room later is
    /// legitimate), class <see cref="VerificationClass.Continuity"/> (D-313), so the step is repaired rather than shipped.
    /// It was <see cref="VerificationClass.Presence"/> (AcceptWithDeviation) until 2026-12-10, when session
    /// <c>10ce57e1</c> step 15 shipped a page that re-opened in the kitchen and replayed the previous page's lead-in.
    /// </summary>
    public const string LocationDrift = "locationDrift";

    /// <summary>
    /// D-239 (2026-12-08) / D-460 (2026-12-18): a beat whose scene kind is <c>facade</c> is staged where the room
    /// records no cover hiding it from the visible audience (the husband and any visible other people) - the line is
    /// clear, or no cover zone fits the act's family. The room graph is the evidence: a facade contact claim in plain
    /// sight is a contradiction. Class: <see cref="VerificationClass.Continuity"/>.
    /// </summary>
    public const string FacadeInPlainSight = "facadeInPlainSight";

    /// <summary>Every kind the engine writes, in a fixed order (the deterministic verifier, extraction, and the model).</summary>
    public static readonly IReadOnlyList<string> All =
    [
        Format,
        WordBandMissed,
        StopOverrun,
        TempoOverrun,
        CovertInPublic,
        PrivateInPublic,
        CovertActionMissing,
        UnknownCovertAction,
        MustIncludeMissing,
        MustNotPresent,
        RoleSubstitution,
        AbsentAgentNamed,
        RoleOffStage,
        BoundaryHit,
        KnowledgeOutsideView,
        ParticipantInteriority,
        OutcomeUnconfirmed,
        UnknownPlannedOutcome,
        ProseLoadBearing,
        ProseContradiction,
        ProseAddition,
        InterpretiveWithheld,
        UnconfirmedWithheld,
        ExtractionUnusable,
        PresenceRejected,
        CastOffStage,
        CastIsolated,
        FactRejected,
        NamedNotWorn,
        WardrobeStateRegression,
        LocationDrift,
        FacadeInPlainSight,
    ];

    /// <summary>
    /// The kinds the <c>DramaVerifier</c> model may return (ARCHITECTURE-V2 section 13: must-include, must-not, stop,
    /// tempo, knowledge outside the view, contract leaks, boundaries, format, and D-135's wardrobe continuity). The
    /// deterministic-only kinds are not in this list because the model's verdict on them would duplicate a check the
    /// engine already ran.
    /// </summary>
    public static readonly IReadOnlyList<string> Model =
    [
        MustIncludeMissing,
        MustNotPresent,
        StopOverrun,
        TempoOverrun,
        CovertInPublic,
        PrivateInPublic,
        KnowledgeOutsideView,
        ParticipantInteriority,
        BoundaryHit,
        Format,
        NamedNotWorn,
        WardrobeStateRegression,
    ];

    /// <summary>Builds the evidence text of one violation: the kind prefix plus its human detail.</summary>
    public static string Evidence(string kind, string detail)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(kind);
        ArgumentNullException.ThrowIfNull(detail);

        return Require(kind) + ": " + detail;
    }

    /// <summary>
    /// Splits a violation's evidence into its kind and its detail. Returns <c>false</c> when the evidence carries no
    /// kind from <see cref="All"/> (only the engine and its prompt templates write evidence, so an unknown kind is a
    /// programming error the caller reports rather than a value to default).
    /// </summary>
    public static bool TrySplit(string evidence, out string kind, out string detail)
    {
        ArgumentNullException.ThrowIfNull(evidence);

        var separator = evidence.IndexOf(':', StringComparison.Ordinal);
        if (separator <= 0)
        {
            kind = string.Empty;
            detail = evidence;
            return false;
        }

        var candidate = evidence[..separator];
        foreach (var known in All)
        {
            if (string.Equals(known, candidate, StringComparison.Ordinal))
            {
                kind = known;
                detail = evidence[(separator + 1)..].Trim();
                return true;
            }
        }

        kind = string.Empty;
        detail = evidence;
        return false;
    }

    private static string Require(string kind)
    {
        foreach (var known in All)
        {
            if (string.Equals(known, kind, StringComparison.Ordinal))
            {
                return known;
            }
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"Kind='VerifierPolicy' field 'violations[].evidence': unknown evidence kind '{kind}'.");
    }
}

/// <summary>
/// B-170 DATA-MODEL 8 <c>VerificationRecord.violations[]</c>: one violation, its rendering position, its policy class,
/// and its kind-prefixed evidence (see <see cref="VerificationKinds"/>).
/// </summary>
public sealed record VerificationViolation(
    string AgentId,
    VerificationClass Class,
    string Evidence,
    string? RenderQuote = null,
    string? SubjectAgentId = null,
    string? StateQuote = null);

/// <summary>Reader narration authority, never another character's perceived knowledge.</summary>
public sealed record SceneNarrationContext(SortedDictionary<string, string> ParticipantStates);

/// <summary>
/// B-170 DATA-MODEL 8 <c>VerificationRecord</c>: one verification attempt's outcome. <see cref="Pass"/> is true exactly
/// when the attempt reported no violation, so a record can never say "passed with violations".
/// </summary>
public sealed record VerificationRecord(int Attempt, bool Pass, IReadOnlyList<VerificationViolation> Violations)
{
    /// <summary>
    /// D-379 verifier audit (2026-12-15, session 1e56d413): raw must-not verdicts the model reported but the engine did
    /// not keep because the deterministic matcher could not corroborate the clause. These are NOT violations, facts, or
    /// committed deviations; they are retained on the attempt so the journal shows what was overruled and why. Null
    /// (omitted from JSON) when none were discarded, so the ordinary attempt shape is unchanged.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<VerificationViolation>? DiscardedMustNots { get; init; }

    /// <summary>Builds a record whose pass flag is derived from the violations (never asserted independently).</summary>
    public static VerificationRecord From(
        int attempt,
        IReadOnlyList<VerificationViolation> violations,
        IReadOnlyList<VerificationViolation>? discardedMustNots = null)
    {
        ArgumentNullException.ThrowIfNull(violations);

        return new VerificationRecord(attempt, violations.Count == 0, violations)
        {
            DiscardedMustNots = discardedMustNots is { Count: > 0 } ? discardedMustNots : null,
        };
    }
}

/// <summary>
/// The VERIFIER class names: parsing, the outcome-class mapping, and the per-class policy lookup
/// (B-170 DATA-MODEL 3.2 <c>VerifierPolicy.perClass</c>, ARCHITECTURE-V2 section 13).
/// </summary>
public static class VerificationClasses
{
    /// <summary>The policy key of a class: the enum name is the <c>perClass</c> key (DATA-MODEL 3.2).</summary>
    public static string Name(VerificationClass value)
    {
        return value switch
        {
            VerificationClass.Crossing => nameof(VerificationClass.Crossing),
            VerificationClass.Disclosure => nameof(VerificationClass.Disclosure),
            VerificationClass.Perception => nameof(VerificationClass.Perception),
            VerificationClass.Commitment => nameof(VerificationClass.Commitment),
            VerificationClass.Presence => nameof(VerificationClass.Presence),
            VerificationClass.Style => nameof(VerificationClass.Style),
            VerificationClass.Tempo => nameof(VerificationClass.Tempo),
            VerificationClass.Format => nameof(VerificationClass.Format),
            VerificationClass.Leak => nameof(VerificationClass.Leak),
            VerificationClass.Boundary => nameof(VerificationClass.Boundary),
            VerificationClass.WardrobeContinuity => nameof(VerificationClass.WardrobeContinuity),
            VerificationClass.Staging => nameof(VerificationClass.Staging),
            VerificationClass.Continuity => nameof(VerificationClass.Continuity),
            VerificationClass.ActDefining => nameof(VerificationClass.ActDefining),
            _ => throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='VerifierPolicy' field 'perClass': unknown verification class '{(int)value}'."),
        };
    }

    /// <summary>Parses a <c>perClass</c> key; an unknown name is a configuration error (never a default).</summary>
    public static VerificationClass Parse(string name)
    {
        if (TryParse(name, out var value))
        {
            return value;
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"Kind='VerifierPolicy' field 'perClass': unknown class name '{name}'.");
    }

    /// <summary>Parses a <c>perClass</c> key without throwing (used to validate a model response).</summary>
    public static bool TryParse(string name, out VerificationClass value)
    {
        ArgumentNullException.ThrowIfNull(name);

        foreach (var candidate in Enum.GetValues<VerificationClass>())
        {
            if (string.Equals(Name(candidate), name, StringComparison.Ordinal))
            {
                value = candidate;
                return true;
            }
        }

        value = VerificationClass.Crossing;
        return false;
    }

    /// <summary>
    /// Maps a planned outcome class (DATA-MODEL 3.2 <c>OutcomeClass</c>) onto its policy class. The two enumerations
    /// carry the same five names, so an extraction outcome that is not confirmed is policed by its own class
    /// (ARCHITECTURE-V2 section 13: crossing, disclosure, and perception recommend <c>RejectStep</c>).
    /// </summary>
    public static VerificationClass FromOutcomeClass(OutcomeClass outcomeClass)
    {
        return outcomeClass switch
        {
            OutcomeClass.Crossing => VerificationClass.Crossing,
            OutcomeClass.Disclosure => VerificationClass.Disclosure,
            OutcomeClass.Perception => VerificationClass.Perception,
            OutcomeClass.Commitment => VerificationClass.Commitment,
            OutcomeClass.Presence => VerificationClass.Presence,
            OutcomeClass.Wardrobe => VerificationClass.WardrobeContinuity,
            _ => throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='VerifierPolicy' field 'perClass': unknown outcome class '{(int)outcomeClass}'."),
        };
    }

    /// <summary>
    /// The configured action for one class. A policy that does not name the class is invalid (DATA-MODEL 3.2: "There is
    /// no default policy" - ARCHITECTURE-V2 section 13), so the lookup throws instead of defaulting.
    /// </summary>
    public static VerifierAction ActionFor(VerifierPolicy policy, VerificationClass value)
    {
        ArgumentNullException.ThrowIfNull(policy);

        // D-379 S4: an act-defining omission is RejectStep by construction, never a configured deviation. The
        // configured per-class policy governs the ordinary violations only; a wrong-act render cannot be accepted by
        // setting Commitment to AcceptWithDeviation.
        if (value == VerificationClass.ActDefining)
        {
            return VerifierAction.RejectStep;
        }

        if (policy.PerClass.TryGetValue(Name(value), out var action))
        {
            return action;
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"Kind='VerifierPolicy' field 'perClass': no policy is configured for class '{Name(value)}'. "
            + "ARCHITECTURE-V2 section 13 requires an explicit policy for every class.");
    }
}
