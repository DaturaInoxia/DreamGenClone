using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Web.Application.RolePlay.Drama.Events;
using ChannelFormat = DreamGenClone.Domain.RolePlay.Drama.Rendering.ChannelFormat;
using DreamGenClone.Web.Application.RolePlay.Drama.Prompts;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;

/// <summary>
/// One position the repair loop renders and verifies. <see cref="Engine"/> carries the prompt the Drama prompt builder
/// assembled (T-S2-35); <see cref="Operator"/> carries the operator's own input, which is never re-rendered
/// (ARCHITECTURE-V2 section 12.3).
/// </summary>
public abstract record RepairPosition(PositionPlan Plan)
{
    public sealed record Engine(PositionPlan Plan, RenderRequest Prompt) : RepairPosition(Plan);

    public sealed record Operator(PositionPlan Plan, string Text) : RepairPosition(Plan);
}

/// <summary>
/// The inputs of one render + verify + repair pass (ARCHITECTURE-V2 section 7 stages 6-7, T-S2-37).
/// <see cref="Scene"/> is the ONE shared scene prompt every pass renders before its position renders: it is the step's
/// only writer of the public channel (ARCHITECTURE-V2 section 12.1a).
/// </summary>
public sealed record RepairRequest(
    string SessionId,
    StepPlan Plan,
    IReadOnlyList<RepairPosition> Positions,
    IReadOnlyList<AgentPresence> Presence,
    IReadOnlyList<BoundaryRuleEntry> Boundaries,
    VerifierPolicy Policy,
    ChannelFormat Format,
    ScenePrompt Scene,
    ProseGate? Gate = null,
    IReadOnlyList<ActorView>? Views = null,
    IReadOnlyDictionary<string, string>? LocationLabels = null,
    /// <summary>
    /// BOUNDARY-PROSE (2026-11-22): the session's known-sex agents, forwarded to the deterministic verifier so a
    /// pair-scoped boundary rule's lexicon ("no same-sex") can judge the participants of a contact term. Null keeps the
    /// legacy behaviour: a pair-agnostic lexicon still flags, a pair-scoped rule cannot.
    /// </summary>
    IReadOnlyList<BoundaryAgent>? BoundaryAgents = null,
    /// <summary>
    /// D-135 section 3.4: the garment state each character is recorded wearing as this pass is written (folded from the
    /// committed facts). Forwarded to the verifier's <c>WardrobeContinuity</c> class; null means no garment state is
    /// recorded and the class has nothing to judge.
    /// </summary>
    IReadOnlyList<WornGarment>? Wardrobe = null,
    /// <summary>
    /// D-239 (2026-12-08): the place the beat is staged in, forwarded to the deterministic verifier's facade sightline
    /// check. Null keeps the check silent (legacy callers, fixtures).
    /// </summary>
    LocationDefinition? ScenePlace = null,
    /// <summary>
    /// D-315 (2026-12-11, session 52b3225c step 17): the places the beat's arriving agents came from, so a movement
    /// beat's page may open at its departure without being a location drift. Null keeps the check exactly.
    /// </summary>
    IReadOnlyList<string>? DepartureLocationIds = null,
    /// <summary>
    /// D-379 S4 (2026-12-15): the selected ladder/finish act's defining clauses (authored defining must-include + the
    /// composed physical/mechanics clause), computed by the orchestrator from the built contracts. Null/empty for a
    /// non-act beat or a fixture: no act-defining classification applies.
    /// </summary>
    IReadOnlyList<string>? ActDefiningClauses = null,
    /// <summary>
    /// GROK-PROSE-FIRST (2026-12-28): the previous committed page's scene text, the journaled state the advisory
    /// classifier reads. A Prose-first profile's replay/recap finding is advisory only when the prose it quotes is
    /// demonstrably already-played material from this page; null (first beat, no previous page) keeps every finding
    /// blocking.
    /// </summary>
    string? PreviousPageText = null);

/// <summary>
/// One pass's prose as the <see cref="ProseGate"/> judges it: the shared scene, the accepted records, the raw render
/// texts, and the pass's verifier-only record. <see cref="Attempt"/> is the loop's own attempt counter, so the gate's
/// rejection record numbers the attempt exactly as the verification records around it do.
/// </summary>
public sealed record ProsePass(
    int Attempt,
    string Scene,
    IReadOnlyList<RenderRecord> Renders,
    IReadOnlyList<PositionRender> RenderTexts,
    VerificationRecord Verification);

/// <summary>
/// A contradiction's journaled violation and the plain-language instruction the scene re-render is given. The violation
/// is recorded on the attempt (so the journal shows what the pass was refused for) and the instruction is what the
/// model is asked to fix: "the scene showed this; the plan decided that".
/// </summary>
public sealed record ProseRepairInstruction(VerificationViolation Violation, string Instruction)
{
    /// <summary>
    /// Whether the correction came from the verifier's verdict on the scene rather than from the prose gate's
    /// reconciliation. Only the heading of the repair prompt differs: a contradiction names what the plan refused and
    /// the scene showed, a verifier violation names what the contract required and the scene did not deliver.
    /// </summary>
    public bool IsVerifierViolation { get; init; }

    /// <summary>
    /// Whether this correction is the verifier's <c>mustNotPresent</c> verdict. Such a correction asks for the forbidden
    /// phrase to be REMOVED, not for more of the contract to be shown, so the heading and the closing instruction are
    /// the surgical ones (SESSION SURVIVAL, 2026-11-22).
    /// </summary>
    public bool IsMustNotPresent { get; init; }
}

/// <summary>
/// The prose gate's verdict on one pass. <see cref="Contradictions"/> is every contradiction the plan's own facts found
/// in the pass's prose ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬ÃƒÂ¢Ã¢â‚¬Å¾Ã‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€šÃ‚Â ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¾Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬ÃƒÂ¢Ã¢â‚¬Å¾Ã‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€šÃ‚Â¦ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬ÃƒÂ¢Ã¢â‚¬Å¾Ã‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â¦ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â each one is a repair instruction, and an empty list means the pass reconciles with the plan.
/// <see cref="Calls"/> is every LLM call the gate made (extraction and its adjudications), journaled with the pass.
/// </summary>
public sealed record ProseGateResult(
    IReadOnlyList<ProseRepairInstruction> Contradictions,
    IReadOnlyList<DramaLlmCallRecord> Calls);

/// <summary>
/// T-S2-38 amendment: judges a rendered pass against the plan (extraction + reconciliation) after verification, so a
/// prose contradiction becomes a repair instruction instead of a fatal step. The orchestrator supplies it; the gate
/// itself owns no loop - the repair loop calls it at every pass it would otherwise decide, and shares the attempt
/// counter with position repairs.
/// </summary>
public delegate Task<ProseGateResult> ProseGate(ProsePass pass, CancellationToken cancellationToken);

/// <summary>
/// The result of the render + verify + repair pass. <see cref="Scene"/> is the shared scene's public text (empty when the
/// scene render did not parse), <see cref="Renders"/> are the accepted DATA-MODEL 8 records in plan order,
/// <see cref="RenderTexts"/> are each position's last render text (the extraction input),
/// <see cref="Attempts"/> every verification attempt's record (journaled as <c>DramaSteps.VerificationJson</c>), and
/// <see cref="Calls"/> every journaled LLM call of the pass.
/// </summary>
public abstract record RepairOutcome
{
    protected RepairOutcome(
        string scene,
        IReadOnlyList<RenderRecord> renders,
        IReadOnlyList<PositionRender> renderTexts,
        IReadOnlyList<VerificationRecord> attempts,
        IReadOnlyList<DramaLlmCallRecord> calls)
    {
        Scene = scene;
        Renders = renders;
        RenderTexts = renderTexts;
        Attempts = attempts;
        Calls = calls;
    }

    /// <summary>
    /// ARCHITECTURE-V2 12.1a: the shared scene's public text, the one public every engine position answers. It is stored
    /// once in the step's prose payload; empty when the scene render produced no parsed public.
    /// </summary>
    public string Scene { get; }

    /// <summary>The accepted renders, in plan position order.</summary>
    public IReadOnlyList<RenderRecord> Renders { get; }

    /// <summary>
    /// Each position's last render text, in plan order (the input the synchronous extraction reads,
    /// ARCHITECTURE-V2 section 7 stage 9).
    /// </summary>
    public IReadOnlyList<PositionRender> RenderTexts { get; }

    /// <summary>One verification record per attempt, in attempt order.</summary>
    public IReadOnlyList<VerificationRecord> Attempts { get; }

    /// <summary>Every LLM call the pass journaled (renders, verifier calls, and any internal verifier repair).</summary>
    public IReadOnlyList<DramaLlmCallRecord> Calls { get; }

    /// <summary>The step satisfies every contract: commit it.</summary>
    public sealed record Passed : RepairOutcome
    {
        public Passed(
            string scene,
            IReadOnlyList<RenderRecord> renders,
            IReadOnlyList<PositionRender> renderTexts,
            IReadOnlyList<VerificationRecord> attempts,
            IReadOnlyList<DramaLlmCallRecord> calls)
            : base(scene, renders, renderTexts, attempts, calls)
        {
        }
    }

    /// <summary>
    /// Every remaining violation's class is configured <c>AcceptWithDeviation</c>: the step commits, and the deviations
    /// are journaled (ARCHITECTURE-V2 section 13, DATA-MODEL 13 <c>DramaProseDeviation</c>).
    /// </summary>
    public sealed record AcceptedWithDeviation : RepairOutcome
    {
        public AcceptedWithDeviation(
            IReadOnlyList<VerificationViolation> violations,
            string scene,
            IReadOnlyList<RenderRecord> renders,
            IReadOnlyList<PositionRender> renderTexts,
            IReadOnlyList<VerificationRecord> attempts,
            IReadOnlyList<DramaLlmCallRecord> calls,
            IReadOnlyList<ProseDeviation>? deviations = null)
            : base(scene, renders, renderTexts, attempts, calls)
        {
            Violations = violations;
            Deviations = deviations is null ? [] : deviations;
        }

        /// <summary>The remaining violations, each accepted under its configured deviation policy.</summary>
        public IReadOnlyList<VerificationViolation> Violations { get; }

        /// <summary>
        /// The NAMED deviations this pass commits with, when a class the policy rejects was absorbed by the
        /// commit-with-deviation rule (the verifier's <c>mustNotPresent</c>, SESSION SURVIVAL 2026-11-22). The orchestrator
        /// adds these to the committed step's <c>reconciliation.deviations</c>, which is where the transcript, the
        /// analyser and the Director panel read them. Empty for the ordinary per-class <c>AcceptWithDeviation</c> outcome,
        /// whose deviations the loop already journals as events and which the step does not commit facts for.
        /// </summary>
        public IReadOnlyList<ProseDeviation> Deviations { get; }
    }

    /// <summary>
    /// At least one remaining violation's class is configured <c>RejectStep</c>: the step fails with
    /// <see cref="Code"/> (<c>DRAMA-FMT-001</c>, <c>DRAMA-BND-001</c>, or <c>DRAMA-VER-001</c>) and nothing commits.
    /// </summary>
    public sealed record Rejected : RepairOutcome
    {
        public Rejected(
            string code,
            string message,
            IReadOnlyList<VerificationViolation> violations,
            IReadOnlyList<VerificationRecord> attempts,
            IReadOnlyList<DramaLlmCallRecord> calls)
            : base(string.Empty, [], [], attempts, calls)
        {
            Code = code;
            Message = message;
            Violations = violations;
        }

        /// <summary>The diagnostic code the failed step is journaled with (DATA-MODEL 12).</summary>
        public string Code { get; }

        /// <summary>The failure message naming every remaining violation.</summary>
        public string Message { get; }

        /// <summary>The remaining violations that rejected the step.</summary>
        public IReadOnlyList<VerificationViolation> Violations { get; }
    }
}

/// <summary>
/// B-170 T-S2-37 / ARCHITECTURE-V2 section 13: the render + verify + repair loop. It renders every engine-controlled
/// position (stage 6), runs the deterministic checks and one batched <c>DramaVerifier</c> call (stage 7), re-renders
/// the failing renders with the violations quoted (<see cref="VerifierFeedback"/>) up to
/// <c>VerifierPolicy.maxRepairs</c>, and then applies the per-class policy: a class configured <c>RejectStep</c> fails
/// the step with <c>DRAMA-FMT-001</c> (channel format), <c>DRAMA-BND-001</c> (hard boundary), or <c>DRAMA-VER-001</c>;
/// every other remaining violation is journaled and the step continues
/// (<see cref="RepairOutcome.AcceptedWithDeviation"/>). The failing renders are the SCENE, whose violations are repaired
/// first (it is the render that carries the beat, and every position answers it), and then the positions.
/// <para>
/// T-S2-38 amendment: when the orchestrator supplies a <see cref="ProseGate"/>, the loop also judges each pass it
/// would otherwise decide against the plan (extraction + reconciliation). A <c>proseContradiction</c> /
/// <c>mustNotPresent</c> answer is a REPAIR instruction: the loop re-renders the whole pass ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬ÃƒÂ¢Ã¢â‚¬Å¾Ã‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€šÃ‚Â ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¾Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬ÃƒÂ¢Ã¢â‚¬Å¾Ã‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€šÃ‚Â¦ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬ÃƒÂ¢Ã¢â‚¬Å¾Ã‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â¦ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â the shared scene with the
/// contradiction feedback first, then the positions answering the new scene ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬ÃƒÂ¢Ã¢â‚¬Å¾Ã‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€šÃ‚Â ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¾Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬ÃƒÂ¢Ã¢â‚¬Å¾Ã‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€šÃ‚Â¦ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬ÃƒÂ¢Ã¢â‚¬Å¾Ã‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â¦ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â and the repair spends the SAME attempt
/// counter and the same <c>maxRepairs</c> budget as a verifier repair. The contradictions are recorded on the attempt
/// but are not given to the per-class decision: a contradiction that survives the budget is the orchestrator's
/// reconciliation failure (<c>DRAMA-EXT-001</c>), not a <c>DRAMA-VER-001</c>. The live failure this fixes is
/// DRAMA-EXT-001 session 456bbd83 step 5, where a falls-flat crossing was written as a crossing and the step died on
/// the first contradiction instead of being asked for a rewrite.
/// </para>
/// <para>
/// The loop never re-renders an operator-supplied position and never re-renders when the only violations belong to one:
/// operator input is not model output. It emits <c>DramaRenderCompleted</c> per render, <c>DramaVerifierResult</c> per
/// attempt, <c>DramaRepairAttempt</c> before every re-render, and <c>DramaProseDeviation</c> per accepted deviation
/// (DATA-MODEL 13).
/// </para>
/// </summary>
public sealed class RepairLoop
{
    /// <summary>
    /// The render agent id of the shared scene call. It is not a plan position, so it never becomes a
    /// <see cref="RenderRecord"/> and never enters the verifier's per-position list.
    /// </summary>
    public const string SceneAgentId = "scene";

    /// <summary>
    /// One scene render: the parsed public prose (empty when no usable public was produced), the raw reply (the draft
    /// a scene repair fixes), and the channel-parse errors (empty when the reply parsed or was recovered as untagged
    /// prose). A reply with no usable public is the scene's own Format failure: session 2df0e606 step 17 had the scene
    /// writer wrap the beat in &lt;p&gt;, the old loop kept the empty-scene path, and the verifier then judged each
    /// position's interiority placeholder as the beat (word-band/tempo/Style misses that the discarded scene had met).
    /// </summary>
    private sealed record SceneRender(string Text, string Raw, IReadOnlyList<ChannelParseError> ParseErrors);

    private readonly IDramaRenderClient _render;
    private readonly IDramaVerifierClient _verifier;
    private readonly IRolePlayDebugEventSink _debugEvents;

    public RepairLoop(
        IDramaRenderClient render,
        IDramaVerifierClient verifier,
        IRolePlayDebugEventSink debugEvents)
    {
        _render = render;
        _verifier = verifier;
        _debugEvents = debugEvents;
    }

    public async Task<RepairOutcome> RunAsync(RepairRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Plan);
        ArgumentNullException.ThrowIfNull(request.Positions);
        ArgumentNullException.ThrowIfNull(request.Presence);
        ArgumentNullException.ThrowIfNull(request.Boundaries);
        ArgumentNullException.ThrowIfNull(request.Policy);
        ArgumentNullException.ThrowIfNull(request.Format);
        ArgumentNullException.ThrowIfNull(request.Scene);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.SessionId);

        if (request.Positions.Count == 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Step '{request.Plan.StepId}' has no rendering position; the step pipeline requires at least one.");
        }

        var calls = new List<DramaLlmCallRecord>();
        var attempts = new List<VerificationRecord>(request.Policy.MaxRepairs + 1);
        var texts = new SortedDictionary<string, string>(StringComparer.Ordinal);
        var sceneSoFar = new List<string>();
        var records = new SortedDictionary<string, RenderRecord>(StringComparer.Ordinal);

        var (positions, scene) = await RenderAllAsync(
            request,
            texts,
            records,
            calls,
            sceneSoFar,
            cancellationToken);
        var sceneText = scene.Text;

        // Only the positions whose character is at the scene location were rendered. Every remaining pass (verify,
        // repair, ordered renders, extraction input) sees exactly those positions, so a skipped plan position is never
        // reported as a missing render.
        request = request with { Positions = positions };

        var totalPasses = request.Policy.MaxRepairs + 1;
        // A4 (2026-11-28, session 4b579265): a word-band miss is a SHAPE problem the writer fixes incrementally - measured
        // 473 words to 708 over two quantitative corrections against a 935 floor - so a band-only failure gets two extra
        // passes (now four: the prologue needed five passes end-to-end to reach the band). It cannot publish while it misses, so the alternatives are a longer budget or a dead
        // beat. The extra passes apply only when every violation is one the writer can fix by rewriting the same prose.
        var bandPasses = totalPasses + 4;
        var extraPassesForShape = false;
        var attempt = 1;
        while (true)
        {
            var violations = new List<VerificationViolation>();
            if (sceneText.Length == 0)
            {
                // The scene render produced no usable public (a channel-format reply the untagged recovery did not
                // rescue, or an empty render). The scene is the beat's only public writer (ARCHITECTURE-V2 12.1a), so
                // there is no beat prose to judge: the scene's own Format violation is the pass's one actionable fault.
                // It is repaired as a scene violation, and if it survives the budget the outcome is DRAMA-FMT-001 -
                // never a set of position violations manufactured from the interiority placeholders (session 2df0e606
                // step 17: the scene wrapped its prose in <p>, the loop kept scene=null, and the verifier judged the
                // wife/other/watcher position publics as the beat, producing Style/Tempo/ActDefining/Commitment misses
                // that the discarded scene had actually satisfied).
                violations.Add(SceneFormatViolation(scene, request.Format));
            }
            else
            {
                violations.AddRange(DeterministicVerifier.Verify(new DeterministicVerifyRequest(
                Plans(request),
                Renders(texts, request),
                request.Presence,
                request.Boundaries,
                request.Policy,
                request.Format,
                // ARCHITECTURE-V2 12.1a: the scene is the step's public prose, so it ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬ÃƒÂ¢Ã¢â‚¬Å¾Ã‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€šÃ‚Â ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¾Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬ÃƒÂ¢Ã¢â‚¬Å¾Ã‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€šÃ‚Â¦ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬ÃƒÂ¢Ã¢â‚¬Å¾Ã‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â¦ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â not each interiority-only position
                // ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬ÃƒÂ¢Ã¢â‚¬Å¾Ã‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€šÃ‚Â ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¾Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬ÃƒÂ¢Ã¢â‚¬Å¾Ã‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€šÃ‚Â¦ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬ÃƒÂ¢Ã¢â‚¬Å¾Ã‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â¦ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â is held to the contract's word band and must-include/must-not clauses. A scene that did not parse
                // (empty text) leaves the legacy per-position checks in place, so the step is still judged.
                sceneText.Length > 0
                    ? new PositionRender(DeterministicVerifier.SceneAgentId, sceneText)
                    : null,
                // The band the scene prompt was built with (BuildScenePrompt in the orchestrator): the sum of the plan's
                // SCENE positions plus the close allowance, widened by the same policy tolerance. Passing both the
                // positions and the band makes the prompt and this check enforce one band, never one position's band.
                // D-316: the appended watcher POV is not part of the scene and must not widen it.
                ContractBuilder.ScenePositionsOf(request.Plan.Positions),
                SceneWordBand(request),
                // ARCHITECTURE-V2 section 16.1 rules 1 and 5: the verifier judges presence against the plan's recorded
                // location, and every role the scene STAGES (the engine positions this pass renders) must be there. A
                // plan position whose character is off stage was filtered out above; an operator position is the
                // player's own input and is never staged by the engine (A-29). D-316: the watcher POV is not scene
                // cast — the pair's scene may not stage him (the prompt's absent-character rule keeps him out), and
                // keeping him off this list keeps "the scene's cast" honest if the policy is ever re-enabled.
                Plans(request)
                    .Where(position => position.Control != AgentControl.Operator)
                    .Where(position => position.Kind != PositionKind.WatcherPov)
                    .Select(position => position.AgentId)
                    .ToList(),
                request.Plan.SceneLocationId,
                request.LocationLabels,
                // AWARENESS-PROFILES-FIT: each position's BELIEVED presence, so the verifier can refuse prose that acts
                // on a location the character has no sighting of (the knowledgeOutsideView class).
                request.Views?.Select(view => new PositionBeliefs(view.AgentId, view.BelievedPresence)).ToList(),
                // BOUNDARY-PROSE: the pair-scoped boundary matcher's participants (the no-same-sex rule).
                request.BoundaryAgents,
                // B1 (2026-11-28): the plan's role bindings, so a scene that gives the other role's actions to a different
                // character is caught instead of writing the facts in the bound man's name.
                request.Plan.RoleBindings,
                // D-123 (2026-11-28): the plan's stop point, so a finish-in-act beat is not failed for running to the orgasm.
                request.Plan.StopPoint,
                // D-239: the plan's scene brief and the place it was read from, for the facade sightline check.
                request.Plan.Brief,
                request.ScenePlace,
                // D-315: the movement beat's departure places, so the page may open at its origin.
                request.DepartureLocationIds)));
            }

            // The model's must-not verdicts that are rejected as uncorroborated are still journaled on this attempt.
            // They are not committed deviations or facts: the prose stands and the verdict is kept as evidence of what
            // the model reported and why the engine did not keep it.
            var discardedMustNots = new List<VerificationViolation>();

            if (!CarriesFormatViolation(violations))
            {
                var verdict = await _verifier.VerifyAsync(
                    BuildVerifierRequest(request, texts, sceneText),
                    cancellationToken);
                calls.AddRange(verdict.Calls);
                foreach (var violation in verdict.Violations)
                {
                    // D-379 S4: the act-defining clauses are classified before the corroboration filters can overrule
                    // them. The finish's open-act clause and the "a new act starting" prohibition are authored by the
                    // engine but define whether the selected act/finish happened; a model's label (Commitment,
                    // Crossing, ...) must not turn that into an accepted deviation. Boundary/Format never match.
                    if (ActDefiningClauses.IsActDefining(violation, request.ActDefiningClauses))
                    {
                        violations.Add(violation with { Class = VerificationClass.ActDefining });
                        continue;
                    }

                    // D-371 (2026-12-14, session a83efe65 step 8): this model call happens only after
                    // DeterministicVerifier's ChannelParser has accepted every render (the `if (!CarriesFormatViolation)`
                    // gate above). The model's Format verdict is therefore a prose/dialogue reading, not a channel
                    // failure the engine can repair. Strip it before the violation list is used for repair/candidates,
                    // so the false claim cannot spend a re-render or reach the policy. Real parser failures remain owned
                    // by the deterministic path and return DRAMA-FMT-001 before this call.
                    // D-371 rename: this is deliberately the only place that knows the model's Format class is unusable.
                    // It must be applied to the local list, not just skipped in this loop.

                    // BOUNDARY-PROSE (2026-11-22): the deterministic lexicon is the boundary rule's source of truth, so a
                    // MODEL boundary claim is kept only when that matcher confirms it in the text it is about. A measured
                    // rendered run rejected a Ken/Becky reader close with a self-contradicting "no same-sex content
                    // appears, so no boundary rule is violated" boundaryHit and killed the step after three repairs.
                    if (violation.Class == VerificationClass.Boundary
                        && !ModelBoundaryConfirmed(violation, request, texts, sceneText))
                    {
                        continue;
                    }

                    // ENGINE-CLAUSE CORROBORATION (2026-11-26): night 9f025383 published thirteen beats with a failing
                    // verdict, and the two clearest were the engine's own clauses failing on prose that satisfied them (beat 18:
                    // the clause asks the page to say whether the display landed; the prose says "and he looked"). An engine
                    // clause is a checkable instruction, so the engine confirms it. Authored clauses are untouched - their
                    // verdict stands, because only the model can judge them.
                    if (!EngineClauseCorroboration.Corroborated(violation, request.Plan, TextFor(violation, texts, sceneText)))
                    {
                        await _debugEvents.WriteAsync(
                            DramaDebugEvents.ProseDeviationEvent(
                                request.SessionId,
                                request.Plan.StepId,
                                violation.AgentId,
                                violation.Class,
                                VerifierAction.AcceptWithDeviation,
                                EngineClauseCorroboration.UncorroboratedEvidence(
                                    violation,
                                    request.Plan,
                                    TextFor(violation, texts, sceneText))),
                            cancellationToken);
                        continue;
                    }
                    // MUST-NOT CORROBORATION (2026-11-27): the same rule, for the same reason. The model is a good reader
                    // of meaning and a poor one of wording: real night 51000933 produced eleven committed must-nots whose
                    // quoted prose did not carry the clause at all ("a kiss" against "He pulled out and stepped backÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬ÃƒÂ¢Ã¢â‚¬Å¾Ã‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€šÃ‚Â ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¾Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬ÃƒÂ¢Ã¢â‚¬Å¾Ã‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€šÃ‚Â¦ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬ÃƒÂ¢Ã¢â‚¬Å¾Ã‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â¦ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¦").
                    // A model must-not is kept only when the deterministic matcher finds the clause on the page; when it
                    // cannot, the claim is recorded as an event and the prose stands with no violation.
            if (MustNotDeviations.IsMustNotPresent(violation)
                        && !MustNotDeviations.Corroborated(violation, request.Plan, TextFor(violation, texts, sceneText)))
                    {
                        discardedMustNots.Add(violation);
                        await _debugEvents.WriteAsync(
                            DramaDebugEvents.ProseDeviationEvent(
                                request.SessionId,
                                request.Plan.StepId,
                                violation.AgentId,
                                violation.Class,
                                VerifierAction.AcceptWithDeviation,
                                MustNotDeviations.UncorroboratedEvidence(
                                    violation,
                                    request.Plan,
                                    TextFor(violation, texts, sceneText))),
                            cancellationToken);
                        continue;
                    }

                    if (violation.Class == VerificationClass.Format)
                    {
                        await _debugEvents.WriteAsync(
                            DramaDebugEvents.ProseDeviationEvent(
                                request.SessionId,
                                request.Plan.StepId,
                                violation.AgentId,
                                violation.Class,
                                VerifierAction.AcceptWithDeviation,
                                "format-owner: ChannelParser accepted this render's channels; model format verdict is not "
                                + "a channel error: " + violation.Evidence),
                            cancellationToken);
                        continue;
                    }

                    violations.Add(violation);
                }
            }

            // D-379 S4 (2026-12-15): A WRONG-ACT RENDER IS NOT AN ORDINARY COMMITMENT DEVIATION. On a ladder/finish beat,
            // a missed must-include or a present must-not whose evidence names the selected act's defining clause (its
            // authored defining must-include, the composed physical/mechanics clause, the open-act continuity clause, or
            // "a new act starting in this beat") is promoted to the named ActDefining class. It is RejectStep
            // unconditionally (VerificationClasses.ActionFor ignores the configured Commitment policy, and
            // OnlyMustNotRejecting refuses to absorb an ActDefining must-not), so the writer gets the normal repair
            // attempts and, if the clause is still wrong at the budget, the step is Rejected before any fact, scene
            // opener/closer or act record is committed. The original evidence is preserved; only non-defining
            // violations keep the configured class policy.
            for (var index = 0; index < violations.Count; index++)
            {
                if (ActDefiningClauses.IsActDefining(violations[index], request.ActDefiningClauses))
                {
                    violations[index] = violations[index] with { Class = VerificationClass.ActDefining };
                }
            }

            // GROK-PROSE-FIRST (2026-12-28): under a Prose-first profile, a Continuity finding whose quoted prose is
            // demonstrably already-played material from the previous page is a LITERARY-ONLY defect: it is marked as an
            // advisory warning (the marker travels with the violation into the attempt record, the deviation event and
            // the Director panel), it never triggers a rewrite, and it never consumes the repair budget. Everything the
            // classifier cannot establish as literary-only stays blocking with its uncertainty visible.
            if (request.Policy.ProseFirst is not null)
            {
                for (var index = 0; index < violations.Count; index++)
                {
                    if (ProseFirstAdvisory.Classify(request, violations[index], sceneText) is { } advisory)
                    {
                        violations[index] = advisory;
                        // The warning is journaled where it is found: one DramaProseDeviation event per advisory
                        // finding, whatever the pass finally decides. The decision path does not emit it twice.
                        await EmitDeviationAsync(
                            request,
                            violations[index],
                            VerifierAction.AcceptWithDeviation,
                            cancellationToken);
                    }
                }
            }

            var repairable = RepairAsyncCandidates(request, violations);

            // ARCHITECTURE-V2 section 13: "Repair: re-render the failing position with the violation feedback, up to K
            // attempts". A violation the verifier reports against the SCENE is a violation of the scene render, so the
            // scene is the failing render and it gets the same feedback and the same attempt budget as a position. It
            // used to be exempt ("scene violations are not repairable: the scene render runs once"), which meant the one
            // render that carries the whole beat was judged exactly once and a RejectStep class ended the step with no
            // repair at all - measured on both 2026-11-18 sessions (nymphomaniac step 22, loyal step 23, "failed
            // verification after 1 attempt"). The prose gate's contradiction repair already re-renders this way; this is
            // the same mechanism for the verifier's own verdict, with the verdict's evidence as the instruction.
            var sceneRepairs = SceneRepairInstructions(request, violations, sceneText, attempt);
            // Shape-only failures may spend two more passes than the policy allows (see bandPasses above). The flag is
            // recomputed each pass, so an extra pass that introduces a real violation loses the extension immediately.
            extraPassesForShape = violations.Count > 0 && violations.TrueForAll(RepairableThoughAccepted);
            var repairCeiling = extraPassesForShape ? bandPasses : totalPasses;
            var canRepairScene = attempt < repairCeiling && sceneRepairs.Count > 0;
            var canRepairPositions = attempt < repairCeiling && repairable.Count > 0;

            // --- The prose gate (T-S2-38 amendment): the scene is what the reader gets, so it is judged against the
            // plan BEFORE the loop decides. It runs on every pass the loop would otherwise stop on (clean, out of
            // position repairs, or out of budget) and not on a pass that is already going to be rejected: a rejection
            // never renders prose, and extraction on a pass that will be thrown away is a wasted model call. A
            // contradiction is then repaired exactly like a verifier violation, with the same attempt counter. It keeps
            // priority over a scene repair: a contradiction is the plan's own evidence, and the rewritten scene must
            // answer it before any verifier wording is worth appending.
            IReadOnlyList<ProseRepairInstruction> contradictions = [];
            if (request.Gate is not null
                && (violations.Count == 0 || !canRepairPositions)
                && !CarriesFormatViolation(violations)
                // SESSION SURVIVAL (2026-11-22): a pass whose ONLY rejecting class is the must-not verdict is going to
                // commit with a deviation after the budget, so the gate must judge it before the commit: the orchestrator
                // requires the last pass's reconciliation. Every other rejecting set still skips the gate (nothing is
                // committed for it).
                && (!WillReject(request.Policy, violations, request)
                    || OnlyMustNotRejecting(request, violations)))
            {
                var pass = new ProsePass(
                    attempt,
                    sceneText,
                    OrderedRenders(request, records),
                    Renders(texts, request),
                    VerificationRecord.From(attempt, violations));
                var gated = await request.Gate(pass, cancellationToken);
                calls.AddRange(gated.Calls);
                contradictions = gated.Contradictions;
            }

            // The attempt record journals the contradictions too: they are what the pass was refused for, and a re-render
            // that fixes them is what the next attempt is for. They are NOT given to the policy decision below - the
            // orchestrator owns the reconciliation verdict, so a surviving contradiction fails with the original
            // DRAMA-EXT-001, never with the repair loop's DRAMA-VER-001.
            var recorded = new List<VerificationViolation>(violations.Count + contradictions.Count);
            recorded.AddRange(violations);
            foreach (var contradiction in contradictions)
            {
                if (!recorded.Contains(contradiction.Violation))
                {
                    recorded.Add(contradiction.Violation);
                }
            }

            // A PROSE CONTRADICTION stays on the policy ceiling: a wrong-pair fact is a HARD failure by design (the
            // SessionSurvival tests pin it), and widening the budget here would change that decision rather than improve the
            // repair. The instruction is where the measured app-path failure (session f04216cc, step 3) is answered - it now
            // names the people and says to re-aim rather than delete.
            if (contradictions.Count > 0 && attempt < repairCeiling)
            {
                attempts.Add(VerificationRecord.From(attempt, recorded, discardedMustNots));
                await EmitVerifierResultAsync(request, attempts[^1], cancellationToken);
                (request, scene) = await RepairSceneAsync(
                    request,
                    contradictions,
                    texts,
                    records,
                    calls,
                    sceneSoFar,
                    scene,
                    attempt + 1,
                    cancellationToken);
                sceneText = scene.Text;
                attempt++;
                continue;
            }

            var record = VerificationRecord.From(attempt, recorded, discardedMustNots);
            attempts.Add(record);
            await EmitVerifierResultAsync(request, record, cancellationToken);

            if (violations.Count == 0)
            {
                return new RepairOutcome.Passed(
                    sceneText,
                    OrderedRenders(request, records),
                    Renders(texts, request),
                    attempts,
                    calls);
            }

            if (canRepairScene)
            {
                (request, scene) = await RepairSceneAsync(
                    request,
                    sceneRepairs,
                    texts,
                    records,
                    calls,
                    sceneSoFar,
                    scene,
                    attempt + 1,
                    cancellationToken);
                sceneText = scene.Text;
                attempt++;
                continue;
            }

            if (!canRepairPositions)
            {
                return await DecideAsync(request, attempts, violations, records, texts, calls, sceneText, cancellationToken);
            }

            await RepairAsync(request, repairable, texts, records, calls, sceneText, attempt + 1, cancellationToken);
            attempt++;
        }
    }

    /// <summary>
    /// The readable text of a render: the channel tags stripped, so a later position reads a scene rather than markup.
    /// </summary>
    private static string SceneText(string raw) =>
        System.Text.RegularExpressions.Regex.Replace(raw, "</?[a-zA-Z]+>", string.Empty).Trim();

    private async Task<(IReadOnlyList<RepairPosition> Positions, SceneRender Scene)> RenderAllAsync(
        RepairRequest request,
        SortedDictionary<string, string> texts,
        SortedDictionary<string, RenderRecord> records,
        List<DramaLlmCallRecord> calls,
        List<string> sceneSoFar,
        CancellationToken cancellationToken)
    {
        // ARCHITECTURE-V2 12.1: a position can only answer a scene it is actually in. The plan binds characters by
        // role, not by room, so a storylet can bind someone who is elsewhere; rendering that position would make it
        // invent a second scene and contradict the shared one. Operator positions always render: their input is not
        // model output.
        var positions = ScenePositions(request);

        // ARCHITECTURE-V2 12.1a: one shared scene render is the step's only writer of the public channel. It runs
        // BEFORE the per-character renders and its public text seeds the scene every position answers; without it each
        // position invented its own account of the same beat.
        var scene = await RenderSceneAsync(request, calls, sceneSoFar, cancellationToken);
        var sceneText = scene.Text;

        // A position can only answer the shared scene. With no usable scene public there is nothing for it to answer,
        // and rendering it blind is what let the verifier judge the interiority placeholder as the beat (session
        // 2df0e606 step 17). The scene's Format failure is repaired first; the positions render on the pass the scene
        // parses. Actor views/operator text are not lost: they are recomputed per pass by the caller.
        if (sceneText.Length == 0)
        {
            return (positions, scene);
        }

        foreach (var position in positions)
        {
            if (position is RepairPosition.Operator operatorPosition)
            {
                texts[operatorPosition.Plan.AgentId] = operatorPosition.Text;
                records[operatorPosition.Plan.AgentId] =
                    RenderRecord.OperatorText(operatorPosition.Plan.AgentId, operatorPosition.Text, []);
                continue;
            }

            var engine = (RepairPosition.Engine)position;

            // Every rendering position must write into the SAME scene. Without this, each position rendered from the
            // state alone and invented its own: one beat described Ken dealing cards in the guest room and Dean dealing
            // in the game-room, in the same step, and the reader got two contradictory scenes. The shared scene render
            // plus the earlier positions' accepted text is passed to the later ones, so the scene is continuous and the
            // initiator's beat is what the others answer.
            RenderRequest prompt;
            if (sceneSoFar.Count == 0 || IsOffRoomScenePosition(engine.Plan, request.Presence))
            {
                prompt = engine.Prompt;
            }
            else
            {
                prompt = engine.Prompt with
                {
                    UserMessage = engine.Prompt.UserMessage
                        + DramaPromptBuilder.SceneSoFarSection(
                            string.Join("\n\n", sceneSoFar),
                            HasHiddenVantage(engine.Prompt)),
                };
            }

            var result = await _render.RenderAsync(prompt, cancellationToken);
            calls.Add(result.Call);
            texts[engine.Plan.AgentId] = result.RawText;
            ApplyRender(engine.Plan.AgentId, result, records, sceneText);
            await EmitRenderCompletedAsync(request, engine.Plan.AgentId, result, sceneText, cancellationToken);
        }

        return (positions, scene);
    }

    /// <summary>
    /// ARCHITECTURE-V2 12.1: the positions one pass renders. Operator positions always render (their text is not model
    /// output); an engine position renders only when its agent is present at the scene location, because it cannot
    /// answer a scene it is not in. A step whose plan bound engine positions but none of them is at the scene is a
    /// configuration error, not a step with an empty render set.
    /// </summary>
    private static IReadOnlyList<RepairPosition> ScenePositions(RepairRequest request)
    {
        var positions = new List<RepairPosition>(request.Positions.Count);
        var engineCount = 0;
        var elsewhere = new List<string>();
        foreach (var position in request.Positions)
        {
            if (position is RepairPosition.Operator)
            {
                positions.Add(position);
                continue;
            }

            var engine = (RepairPosition.Engine)position;
            engineCount++;
            if (IsPresentAtScene(request, engine.Plan.AgentId))
            {
                positions.Add(position);
                continue;
            }

            elsewhere.Add(engine.Plan.AgentId);
        }

        if (engineCount > 0 && elsewhere.Count == engineCount)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Step '{request.Plan.StepId}' of storylet '{request.Plan.StoryletId}' has {engineCount} engine "
                + $"position(s) ({string.Join(", ", elsewhere)}), but none of those characters is at the scene "
                + "location; the plan bound characters who are not at the scene location, so there is nothing to "
                + "render. Fix the storylet's role binding or make the bound characters present at the scene.");
        }

        return positions;
    }

    /// <summary>
    /// The presence entry of an engine position's agent. Presence is derived from the state, so an agent with a
    /// position but no presence entry is a plan/state disagreement, never "assume present".
    /// </summary>
    private static bool IsPresentAtScene(RepairRequest request, string agentId)
    {
        foreach (var presence in request.Presence)
        {
            if (string.Equals(presence.AgentId, agentId, StringComparison.Ordinal))
            {
                return presence.Present;
            }
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"Step '{request.Plan.StepId}' of storylet '{request.Plan.StoryletId}' has a rendering position for agent "
            + $"'{agentId}', but the step's presence list has no entry for that agent; presence is derived from the "
            + "state, so the plan and the state disagree.");
    }

    /// <summary>
    /// ARCHITECTURE-V2 12.1a: the one shared scene render of the step. It returns its parsed public text ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬ÃƒÂ¢Ã¢â‚¬Å¾Ã‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€šÃ‚Â ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¾Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬ÃƒÂ¢Ã¢â‚¬Å¾Ã‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€šÃ‚Â¦ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬ÃƒÂ¢Ã¢â‚¬Å¾Ã‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â¦ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â what every
    /// position render that follows answers (through <see cref="DramaPromptBuilder.SceneSoFarSection"/>) and what the
    /// position render records carry as their public channel. A render that does not parse is journaled and returns an
    /// empty <see cref="SceneRender.Text"/> with its parse errors; the loop turns that into the scene's own Format
    /// violation and repairs the scene, rather than judging the position placeholders as the beat.
    /// </summary>
    private async Task<SceneRender> RenderSceneAsync(
        RepairRequest request,
        List<DramaLlmCallRecord> calls,
        List<string> sceneSoFar,
        CancellationToken cancellationToken)
    {
        var result = await _render.RenderAsync(
            new RenderRequest(
                request.SessionId,
                request.Plan.StepId,
                SceneAgentId,
                SceneSystemText(request.Scene),
                request.Scene.Text,
                request.Scene.Text,
                request.Format,
                IsScene: true),
            cancellationToken);

        calls.Add(result.Call);

        var sceneText = result switch
        {
            RenderCallResult.Rendered rendered => SceneText(rendered.Record.Public),
            RenderCallResult.ParseFailed failed => UntaggedSceneText(failed),
            _ => string.Empty,
        };

        // D-259 (2026-12-08, session a68df937 step 17): the scene render came back as PLAIN PROSE with no
        // <public> tags; the parsed Public was empty, so the beat committed scene:"" while a 3,563-char scene
        // sat in the same reply. An untagged scene render IS the scene - fall back to the raw reply.
        // D-369 (2026-12-14, session 4237d9ec step 9): that same untagged reply is normally ParseFailed, because
        // the parser reports text outside tags (CH-004) and no public segment (CH-001). The old fallback only ran
        // for Rendered, so every position lost the scene and replayed the previous beat. Recover only a genuinely
        // untagged reply; malformed material inside channel tags keeps the existing empty-scene path.
        if (string.IsNullOrWhiteSpace(sceneText)
            && result is RenderCallResult.Rendered blank
            && !string.IsNullOrWhiteSpace(blank.Call.ResponseText))
        {
            sceneText = SceneText(blank.Call.ResponseText);
        }

        if (!string.IsNullOrWhiteSpace(sceneText))
        {
            sceneSoFar.Insert(0, sceneText);
            return new SceneRender(sceneText, result.RawText, []);
        }

        // No usable public: the channel-parse failure (or a blank render) is the scene's Format failure, carried to
        // the loop on the SceneRender. The raw reply travels with it as the draft a scene repair fixes.
        IReadOnlyList<ChannelParseError> errors = result is RenderCallResult.ParseFailed parseFailed
            ? parseFailed.Errors
            : [];
        return new SceneRender(string.Empty, result.RawText, errors);
    }

    /// <summary>
    /// D-369: the scene submit contract has one public segment and no text outside it, so an entirely untagged reply
    /// surfaces only as CH-004 (text outside tags) plus CH-001 (no public segment). Any other parse error means the
    /// reply had tag material and is malformed rather than an untagged scene.
    /// </summary>
    private static string UntaggedSceneText(RenderCallResult.ParseFailed failed)
    {
        if (failed.Errors.Any(error => error.Code is not ("CH-001" or "CH-004"))
            || string.IsNullOrWhiteSpace(failed.RawText)
            || failed.RawText.Contains('<'))
        {
            return string.Empty;
        }

        return SceneText(failed.RawText);
    }

    /// <summary>
    /// The scene template is the scene prompt's SYSTEM section; it is the system message of the one scene call. A prompt
    /// without it is a configuration error, never a prompt sent with an empty system message.
    /// </summary>
    private static string SceneSystemText(ScenePrompt scene)
    {
        foreach (var section in scene.Sections)
        {
            if (section.Section == DramaPromptSection.System)
            {
                return section.Body;
            }
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"The scene prompt has no '{DramaPromptBuilder.Name(DramaPromptSection.System)}' section; the scene render "
            + "sends the scene template as its system message.");
    }

    /// <summary>
    /// The scene's Format violation when its render produced no usable public prose. A real parse failure fails the
    /// step by name (DRAMA-FMT-001 after the repair budget), never as a set of position violations manufactured from
    /// the interiority placeholders: the scene is the beat's one public writer (ARCHITECTURE-V2 12.1a; see D-529's
    /// "a response that never opened the expected tag still fails by name").
    /// </summary>
    private static VerificationViolation SceneFormatViolation(SceneRender scene, ChannelFormat format)
    {
        var detail = scene.ParseErrors.Count > 0
            ? string.Join("; ", scene.ParseErrors.Select(error => $"{error.Code} {error.Message}"))
            : "the scene render carried no public prose.";
        return new VerificationViolation(
            SceneAgentId,
            VerificationClass.Format,
            VerificationKinds.Evidence(
                VerificationKinds.Format,
                $"{detail} The scene must answer with exactly one <{format.PublicTag}> segment and nothing else: "
                + $"no other tag around it and no text outside <{format.PublicTag}>.</{format.PublicTag}>."));
    }

    private async Task RepairAsync(
        RepairRequest request,
        IReadOnlyList<RepairCandidate> candidates,
        SortedDictionary<string, string> texts,
        SortedDictionary<string, RenderRecord> records,
        List<DramaLlmCallRecord> calls,
        string sceneText,
        int attempt,
        CancellationToken cancellationToken)
    {
        foreach (var candidate in candidates)
        {
            var engine = candidate.Position;
            await EmitRepairAttemptAsync(request, engine.Plan.AgentId, attempt, candidate.Violations, cancellationToken);

            // D-326 + D-375 (session 930219cc): the shared scene is continuity, but a watcher's hidden vantage is the
            // only source of what he sees and hears. Appending the ordinary page block above the vantage-specific one
            // would still invite the close-up leak the verifier correctly rejects, so the original prompt is split
            // before the appended blocks on each attempt.
            var originalUserMessage = WithoutPositionPageContext(engine.Prompt.UserMessage);

            var pageContext = string.Empty;
            if (!string.IsNullOrWhiteSpace(sceneText) && !IsOffRoomScenePosition(engine.Plan, request.Presence))
            {
                pageContext = DramaPromptBuilder.SceneOnThePageSection(
                    sceneText,
                    HasHiddenVantage(engine.Prompt));
            }

            var repairPrompt = engine.Prompt with
            {
                UserMessage = VerifierFeedback.BuildRepairMessage(
                    originalUserMessage,
                    request.Format,
                    candidate.Violations)
                    + pageContext,
            };

            var result = await _render.RenderAsync(repairPrompt, cancellationToken);
            calls.Add(result.Call);
            texts[engine.Plan.AgentId] = result.RawText;
            ApplyRender(engine.Plan.AgentId, result, records, sceneText);
            await EmitRenderCompletedAsync(request, engine.Plan.AgentId, result, sceneText, cancellationToken);
        }
    }

    /// <summary>
    /// D-375: removes the two position-only page blocks from the prompt before another one is appended. The shared scene
    /// may be needed on every attempt, but only the current attempt's block may state how the position may use it.
    /// </summary>
    private static bool HasHiddenVantage(RenderRequest prompt)
        => prompt.ViewSummary.Contains("Hidden vantage OF THIS ROOM", StringComparison.Ordinal);

    private static bool IsOffRoomScenePosition(PositionPlan plan, IReadOnlyList<AgentPresence> presence)
        => plan.Kind == PositionKind.Scene
            && presence.Any(entry =>
                string.Equals(entry.AgentId, plan.AgentId, StringComparison.Ordinal)
                && !entry.Present);

    private static string WithoutPositionPageContext(string userMessage)
    {
        var markers = new[]
        {
            "\n\n## " + DramaPromptBuilder.SceneOnThePageHeading + "\n",
            "\n\nSCENE SO FAR (this same moment, already written by the characters who acted before you)\n",
        };

        var cut = userMessage.Length;
        foreach (var marker in markers)
        {
            var index = userMessage.IndexOf(marker, StringComparison.Ordinal);
            if (index >= 0)
            {
                cut = Math.Min(cut, index);
            }
        }

        return cut == userMessage.Length ? userMessage : userMessage[..cut];
    }

    /// <summary>
    /// T-S2-38 amendment: re-renders the whole pass after a prose contradiction. The shared scene carries the
    /// contradiction feedback and is rendered first, exactly as it is on a first attempt; the position renders then
    /// answer the NEW scene, because a position that still answers the contradicted prose would describe a moment that
    /// no longer exists. Both the scene prompt and the position prompts are the ones the first pass used, so the plan
    /// and the draws are unchanged - only the instruction gains the corrections.
    /// <para>
    /// The same pass is used for a scene violation the verifier reported (ARCHITECTURE-V2 section 13's "re-render the
    /// failing position with the violation feedback"): the scene is the render that carries the beat, so its own
    /// violations are repaired here with the verifier's words as the correction. Only the heading differs - a
    /// contradiction is something the plan refused and the scene showed, a verifier violation is something the contract
    /// required and the scene did not deliver.
    /// </para>
    /// </summary>
    private async Task<(RepairRequest Request, SceneRender Scene)> RepairSceneAsync(
        RepairRequest request,
        IReadOnlyList<ProseRepairInstruction> contradictions,
        SortedDictionary<string, string> texts,
        SortedDictionary<string, RenderRecord> records,
        List<DramaLlmCallRecord> calls,
        List<string> sceneSoFar,
        SceneRender previousScene,
        int attempt,
        CancellationToken cancellationToken)
    {
        await EmitRepairAttemptAsync(
            request,
            SceneAgentId,
            attempt,
            [.. contradictions.Select(contradiction => contradiction.Violation)],
            cancellationToken);

        // B12 (2026-11-26, session f04216cc): ANCHOR THE RETRY. The repair used to re-issue the generation with only the
        // corrections appended, so the writer re-planned from the contract text alone and the place, the people and the
        // premise were free to change - three attempts produced three different scenes, the last of them not the storylet.
        // The previous draft now travels with the prompt as the thing being fixed, and the corrections are the only thing
        // the writer may change. When the scene did not parse, the RAW reply is the draft (the prose is intact under the
        // wrong wrapper; the writer only has to fix the wrapper), not the empty parsed text.
        var previousDraft = previousScene.Text.Length > 0 ? previousScene.Text : previousScene.Raw;
        var revised = request with
        {
            Scene = WithProseRepair(
                request.Scene,
                contradictions,
                request.Format,
                SceneRepairHeading(contradictions),
                previousDraft),
        };

        // B12's second half: A REPAIR MAY NOT SHRINK. The measured degenerate attempt was 50 words against a band floor of
        // 168, and a 50-word "repair" replaced a full scene. The previous renders are snapshotted so a rejected draft leaves
        // the better one in place; the attempt still counts, so a writer that can only shrink the scene fails the beat rather
        // than publishing the stub.
        var previousTexts = new SortedDictionary<string, string>(texts, StringComparer.Ordinal);
        var previousRecords = new SortedDictionary<string, RenderRecord>(records, StringComparer.Ordinal);
        var previousSceneSoFar = new List<string>(sceneSoFar);
        var previousWords = WordCount(previousScene.Text);

        texts.Clear();
        records.Clear();
        sceneSoFar.Clear();

        var (positions, scene) = await RenderAllAsync(revised, texts, records, calls, sceneSoFar, cancellationToken);

        if (previousWords > 0 && WordCount(scene.Text) < previousWords * ShrinkFloor)
        {
            texts.Clear();
            records.Clear();
            sceneSoFar.Clear();
            foreach (var pair in previousTexts)
            {
                texts[pair.Key] = pair.Value;
            }

            foreach (var pair in previousRecords)
            {
                records[pair.Key] = pair.Value;
            }

            sceneSoFar.AddRange(previousSceneSoFar);
            return (request, previousScene);
        }

        return (revised with { Positions = positions }, scene);
    }

    /// <summary>
    /// B12: how much of the previous draft a repair must keep to count as a repair of it. Three quarters is deliberately
    /// generous - a correction that removes a sentence is a normal repair - while the measured degenerate (50 words replacing
    /// a full scene) is far below it.
    /// </summary>
private const decimal ShrinkFloor = 0.5m;

    // Why half and not "any shrink": the brief words B12 as "never fewer words than the attempt it replaces", but a
    // correction that deletes a violating sentence legitimately shortens the scene - a 41-word fixture became a 24-word
    // compliant one and a 75% floor refused it. The measured degenerate this exists to stop (a 50-word stub replacing a
    // full scene) is a tenth of its predecessor, so half catches it and leaves normal correction alone.

    private static int WordCount(string text)
        => text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;

    /// <summary>
    /// The heading a scene repair's corrections sit under: the contradiction heading for the prose gate's verdicts (they
    /// name what the plan decided against what the scene showed) and the verifier heading for a scene violation (it names
    /// what the contract required and the scene did not deliver).
    /// </summary>
    private static string SceneRepairHeading(IReadOnlyList<ProseRepairInstruction> repairs)
    {
        if (repairs.Count > 0 && repairs.All(repair => repair.IsMustNotPresent))
        {
            return MustNotRepairHeading;
        }

        return repairs.Any(repair => repair.IsVerifierViolation) ? VerifierRepairHeading : ProseRepairHeading;
    }

    /// <summary>
    /// The heading the contradiction corrections sit under. The feedback is appended to the scene prompt the pass was
    /// built from: the model keeps the same contract, cast, place, style and memory, and is told exactly what the last
    /// draft showed that the plan refused.
    /// </summary>
    public const string ProseRepairHeading =
        "REVISE THIS SCENE. The plan decided against something the scene showed. Rewrite the whole scene so these "
        + "corrections hold, and keep everything they do not mention:";

    /// <summary>
    /// The heading a verifier-driven scene repair's corrections sit under (ARCHITECTURE-V2 section 13's repair step): the
    /// verifier judges the scene against its beat contract, so its corrections say what the scene did not deliver.
    /// </summary>
    public const string VerifierRepairHeading =
        "REVISE THIS SCENE. The verifier found that the scene did not deliver parts of the beat's contract. Rewrite the "
        + "whole scene so every correction below holds, and preserve the unaffected events, not defective wording:";

    /// <summary>
    /// The heading a must-not repair's corrections sit under (SESSION SURVIVAL, 2026-11-22). Opposite of the delivery
    /// heading above: the scene states something the beat forbids, so the correction is a REMOVAL and the scene must not
    /// be rewritten to show the contract more fully.
    /// </summary>
    public const string MustNotRepairHeading =
        "REVISE THIS SCENE. The verifier found that the scene states something the beat forbids. Make exactly the "
        + "removals below, keep every other line, and change nothing else:";

    /// <summary>
    /// Appends the contradiction corrections and the re-render instruction to the scene prompt. The corrections are the
    /// gate's plain-language sentences (what the prose showed and what the plan decided); the closing instruction keeps
    /// the one-segment scene format and forbids changing the decided outcome.
    /// </summary>
    private static ScenePrompt WithProseRepair(
        ScenePrompt scene,
        IReadOnlyList<ProseRepairInstruction> contradictions,
        ChannelFormat format,
        string heading,
        string previousDraft)
    {
        if (contradictions.Count == 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "A scene repair needs at least one contradiction; there is nothing to repair.");
        }

        var text = new System.Text.StringBuilder(scene.Text.Length + previousDraft.Length + 768);
        text.Append(scene.Text).AppendLine().AppendLine();

        // B12: the draft being fixed, verbatim, so the writer is editing a scene rather than planning a new one.
        if (!string.IsNullOrWhiteSpace(previousDraft))
        {
            text.AppendLine("## THE DRAFT YOU ARE FIXING - its words, exactly as they stand");
            text.AppendLine(previousDraft.Trim());
            text.AppendLine();
            text.AppendLine("Do not re-plan this scene. Keep its place, people, selected act, decided outcomes and unaffected events. "
                + "Correct the listed defects and any connective or narration wording needed to honor the same contract. "
                + "Preserve events, not defective sentences; do not copy a replayed ending merely to retain its words.");
            text.AppendLine();
        }

        text.Append("## ").AppendLine(heading);
        foreach (var contradiction in contradictions)
        {
            text.Append("- ").AppendLine(contradiction.Instruction);
        }

        text.AppendLine();
        if (string.Equals(heading, MustNotRepairHeading, StringComparison.Ordinal))
        {
            text.Append("Make exactly those removals and keep everything else. Return exactly one segment and nothing "
                + "else: <").Append(format.PublicTag).Append(">ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬ÃƒÂ¢Ã¢â‚¬Å¾Ã‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€šÃ‚Â ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¾Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬ÃƒÂ¢Ã¢â‚¬Å¾Ã‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€šÃ‚Â¦ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬ÃƒÂ¢Ã¢â‚¬Å¾Ã‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â¦ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¦</").Append(format.PublicTag).Append(">. Do not add a "
                + "different way of showing the forbidden material, and do not change the decided outcome or the "
                + "contract.");
        }
        else
        {
            text.Append("Rewrite the whole scene from the top so every correction holds. Preserve unaffected events and "
                + "correct connective wording without adding another act or outcome. Return exactly one segment and nothing else: <").Append(format.PublicTag).Append(">ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬ÃƒÂ¢Ã¢â‚¬Å¾Ã‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€šÃ‚Â ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¾Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬ÃƒÂ¢Ã¢â‚¬Å¾Ã‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€šÃ‚Â¦ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬ÃƒÂ¢Ã¢â‚¬Å¾Ã‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â¦ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¦</")
                .Append(format.PublicTag).Append(">. Do not change the decided outcome or the contract; the corrections "
                + "are what the plan decided, and the scene must show it.");
        }

        return scene with { Text = text.ToString() };
    }

    /// <summary>
    /// The scene violations this pass may repair: everything the verifier reported against the SCENE whose class the
    /// policy rejects, except a channel format violation (an unparseable render has nothing to revise and is the policy's
    /// verdict). A class the policy ACCEPTS with a deviation is not repaired: the step will not fail on it, so spending a
    /// whole scene re-render (and its position renders and extraction) on it would burn the budget for nothing. Each
    /// repair carries the verifier's own evidence, so the rewrite is told exactly which clause was missed and what the
    /// prose did instead.
    /// </summary>
    /// <summary>
    /// A4 (2026-11-28, session 4b579265): whether a violation may be REPAIRED. This is not the same question as whether it
    /// may publish - the policy owns that one. A RejectStep class is always repairable; so are the violation kinds that
    /// published a failing beat last night: a missed word band and a stop overrun. Two beats committed with `pass=false`
    /// because the loop never asked the writer to fix either, and the plan's own rule is "repair first, publish only what
    /// survives the budget".
    /// </summary>
    // D-059 (2026-11-26): LENGTH IS NOT REPAIRED, whatever the policy says about its class. The policy marks Style and Tempo as
    // RejectStep, which made a word-band miss repairable through the first clause alone - so a prologue writing 759 words inside
    // the target its prompt printed was re-rendered seven times (D-068). A length-only miss is accepted with a note instead.
    private static bool Repairable(RepairRequest request, VerificationViolation violation)
        => !IsLengthViolation(violation)
            && (EffectiveAction(request.Policy, violation, request) == VerifierAction.RejectStep
                || RepairableThoughAccepted(violation));

    /// <summary>The AcceptWithDeviation kinds the writer can actually fix: both are about the shape of the prose, not about a
    /// judgement of what happened.</summary>
    // D-059 (2026-11-26): LENGTH IS NOT REPAIRED. A word-band miss used to be repairable, so a prologue writing 759 words inside
    // its own printed target was re-rendered seven times for a number the prompt contradicted (D-068). A short scene is accepted
    // with a deviation note; asking a model to pad is how seven attempts produced worse prose than the first.
    /// <summary>D-059: whether a violation is only about the length of the scene.</summary>
    // 2026-12-07 (session efa0d961 step 4): a stop OVERRUN is two different faults that share one kind. The deterministic
    // word-band check writes "... words runs past the tolerated band ... the position overran its stop condition ...",
    // which is a length fault and must not be repaired (D-059). The verifier's SEMANTIC stop overrun quotes the prose
    // that ran past the moment; the writer can delete that passage, so it is a shape fault - RepairableThoughAccepted
    // names it. Classifying both as length made the semantic one silently unrepairable and published it.
    private static bool IsLengthViolation(VerificationViolation violation)
    {
        if (!VerificationKinds.TrySplit(violation.Evidence, out var kind, out var detail))
        {
            return false;
        }

        if (string.Equals(kind, VerificationKinds.WordBandMissed, StringComparison.Ordinal)
            || string.Equals(kind, VerificationKinds.TempoOverrun, StringComparison.Ordinal))
        {
            return true;
        }

        return string.Equals(kind, VerificationKinds.StopOverrun, StringComparison.Ordinal)
            && detail.Contains("runs past the tolerated band", StringComparison.Ordinal);
    }

    private static bool RepairableThoughAccepted(VerificationViolation violation)
        => VerificationKinds.TrySplit(violation.Evidence, out var kind, out _)
            && (string.Equals(kind, VerificationKinds.StopOverrun, StringComparison.Ordinal)
                || string.Equals(kind, VerificationKinds.TempoOverrun, StringComparison.Ordinal));

    /// <summary>
    /// A4 (2026-11-28): whether a violation is about the SCENE's own text regardless of which agent it names. A contract
    /// clause and the beat's length are properties of the shared scene; when the model attributes them to a rendering position
    /// the loop used to re-render that character instead, which cannot change the scene, so the beat published with the
    /// violation (session 4b579265: beat 3's missed display clause, attributed to Dana, was never repaired).
    /// </summary>
    private static bool IsSceneOwnedViolation(VerificationViolation violation)
        => RepairableThoughAccepted(violation)
            // 2026-11-26: a FORMAT violation is the most mechanical kind there is - the page rendered dialogue in a way the format
            // rule forbids - and it is scene-owned for the same reason a missed clause is: the shared scene is where the dialogue
            // lives. Left out of this rule, beat 8 of a measured night failed with DRAMA-FMT-001 after ONE attempt and ended it.
            || violation.Class == VerificationClass.Format
            || (VerificationKinds.TrySplit(violation.Evidence, out var kind, out _)
                && (string.Equals(kind, VerificationKinds.MustIncludeMissing, StringComparison.Ordinal)
                    || string.Equals(kind, VerificationKinds.MustNotPresent, StringComparison.Ordinal)
                    || string.Equals(kind, VerificationKinds.RoleSubstitution, StringComparison.Ordinal)));

    /// <summary>
    /// The correction the scene re-render is given for a verifier violation (A4). Each attempt gets a DIFFERENT instruction:
    /// the first quotes the violation, the second says explicitly that the previous attempt did not fix it and names the exact
    /// correction, the third changes strategy instead of repeating the same words - a model that ignored an instruction twice
    /// will ignore it a third time.
    /// <para>
    /// The word-band correction is QUANTITATIVE (session 4b579265): the first two attempts said "lengthen into the band" and the
    /// prologue only moved 756 words to 817 against a 935 floor. The repair now names the shortfall and asks for that many
    /// words, because "more" is what the model already thought it was doing.
    /// </para>
    /// </summary>
    private static string SceneCorrection(VerificationViolation violation, int attempt, ChannelFormat format)
    {
        var name = VerificationClasses.Name(violation.Class);
        if (VerificationKinds.TrySplit(violation.Evidence, out var formatKind, out _)
            && string.Equals(formatKind, VerificationKinds.Format, StringComparison.Ordinal))
        {
            // A scene render that never opened the public tag (session 2df0e606 step 17: the beat was wrapped in <p>):
            // the prose is the draft; only the envelope is wrong. The correction names the one allowed segment and
            // forbids the wrapper, so the repair does not re-plan the beat to fix a tag.
            return attempt >= 2
                ? $"[Format] " + violation.Evidence + " THIS ATTEMPT MUST DIFFER: return the whole scene inside one "
                  + $"<{format.PublicTag}>...</{format.PublicTag}> segment and nothing else. Remove every other tag and any "
                  + "text outside the tags."
                : $"[Format] " + violation.Evidence + $" Re-emit the scene inside one <{format.PublicTag}>..."
                  + $"</{format.PublicTag}> segment and nothing else; do not wrap it in another tag.";
        }

        if (VerificationKinds.TrySplit(violation.Evidence, out var substitutionKind, out _)
            && string.Equals(substitutionKind, VerificationKinds.RoleSubstitution, StringComparison.Ordinal))
        {
            // B1: the actions belong to the bound man. The correction names him, because "the other man" is what the writer
            // already thought it was doing when it wrote the guest's name.
            return attempt >= 2
                ? "[Presence] " + violation.Evidence + " THIS ATTEMPT MUST DIFFER: the scene's named actions belong to the "
                  + "man the beat bound. Rewrite the paragraphs so THAT man performs them; the other character may be present "
                  + "and may watch, but must not take his part. Do not change the events, change who does them."
                : "[Presence] " + violation.Evidence + " Give every one of those actions to the bound man and keep the other "
                  + "character as background.";
        }
        if (VerificationKinds.TrySplit(violation.Evidence, out var kind, out _)
            && string.Equals(kind, VerificationKinds.WordBandMissed, StringComparison.Ordinal))
        {
            var shortfall = WordBandShortfall(violation.Evidence);
            var needed = shortfall is null
                ? "Add staged business until the scene is inside the printed band."
                : $"You wrote {shortfall.Value.Written} words and the floor is {shortfall.Value.Floor}: add at least "
                  + $"{shortfall.Value.Floor - shortfall.Value.Written} more words.";
            return attempt >= 2
                ? "[Style] " + violation.Evidence + " THIS ATTEMPT MUST DIFFER: " + needed + " Add staged business - hands, "
                  + "objects, what is said aloud, what the room does - in new paragraphs. Do not summarise, do not repeat the "
                  + "same paragraph in other words, and do not lengthen sentences you already wrote."
                : "[Style] " + violation.Evidence + " " + needed + " Keep every event the contract names; add description and "
                  + "business, never a new event.";
        }

        if (VerificationKinds.TrySplit(violation.Evidence, out var stopKind, out _)
            && (string.Equals(stopKind, VerificationKinds.StopOverrun, StringComparison.Ordinal)
                || string.Equals(stopKind, VerificationKinds.TempoOverrun, StringComparison.Ordinal)))
        {
            // The evidence quotes the prose that ran past the moment, so the correction can point at it. A model that
            // ignored "end the scene at the stop condition" twice needs to be told WHICH sentence is the overrun.
            return attempt >= 2
                ? "[Tempo] " + violation.Evidence + " THIS ATTEMPT MUST DIFFER: the quoted passage is where the scene overran. "
                  + "Delete it and everything after it in the same paragraph; the scene ends BEFORE that point, on the last "
                  + "action that belongs to the moment. Do not summarise the deleted part."
                : "[Tempo] " + violation.Evidence + " End the scene before the quoted passage; the moment is over at the stop "
                  + "condition and nothing after it belongs to this beat.";
        }

        return $"[{name}] {violation.Evidence}";
    }

    /// <summary>
    /// Reads the numbers out of a <c>wordBandMissed</c> evidence line -
    /// <c>wordBandMissed: 817 words is below the tolerated band 935-1932 (target 1100-1680, tolerance 15%)</c> - so the
    /// correction can name the shortfall instead of saying "more".
    /// </summary>
    private static (int Written, int Floor)? WordBandShortfall(string evidence)
    {
        var written = System.Text.RegularExpressions.Regex.Match(evidence, @"(\d+)\s+words");
        var band = System.Text.RegularExpressions.Regex.Match(evidence, @"band\s+(\d+)\s*-\s*(\d+)");
        if (!written.Success || !band.Success)
        {
            return null;
        }

        return int.TryParse(written.Groups[1].Value, out var count)
            && int.TryParse(band.Groups[1].Value, out var floor)
            ? (count, floor)
            : null;
    }

    private static IReadOnlyList<ProseRepairInstruction> SceneRepairInstructions(
        RepairRequest request,
        IReadOnlyList<VerificationViolation> violations,
        string sceneText,
        int attempt)
    {
        var repairs = new List<ProseRepairInstruction>();
        foreach (var violation in violations)
        {
            // A4 (2026-11-28, session 4b579265): a TEMPO violation is a property of the SCENE's shape - the beat's length and
            // where it ends - even when the model attributes it to a rendering position. It used to be skipped here for that
            // reason, so the loop re-rendered the character instead (which cannot shorten the scene) and the beat published
            // with the overrun. A shape violation always gets a scene repair.
            var shapeOfTheScene = IsSceneOwnedViolation(violation);
            var isSceneAgent = string.Equals(violation.AgentId, SceneAgentId, StringComparison.Ordinal);
            if ((!isSceneAgent && !shapeOfTheScene)
                // A position's channel-format failure is repaired by the position repair, not by re-rendering the scene.
                // The scene's own Format failure (its reply never opened the public tag, or carried no public prose) IS
                // repaired here: the raw reply is the draft and only its envelope is wrong (session 2df0e606 step 17).
                || (violation.Class == VerificationClass.Format && !isSceneAgent)
                || !Repairable(request, violation))
            {
                continue;
            }

            // SESSION SURVIVAL (2026-11-22): a must-not verdict is a REMOVAL, not a delivery. The old instruction was the
            // raw evidence under a heading that asks the writer to show every correction "on the page", so a repair of a
            // forbidden phrase asked for the forbidden thing to be shown better. The must-not instruction quotes the
            // clause and the matched words and asks for exactly those to be deleted (the refused-outcome surgical
            // pattern).
            var isMustNot = MustNotDeviations.IsMustNotPresent(violation);
            repairs.Add(new ProseRepairInstruction(
                violation,
                isMustNot
                    ? MustNotDeviations.RepairInstruction(violation, request.Plan, sceneText)
                    : SceneCorrection(violation, attempt, request.Format))
            {
                IsVerifierViolation = true,
                IsMustNotPresent = isMustNot,
            });
        }

        return repairs;
    }

    /// <summary>
    /// Whether the step is already going to be rejected after this pass: any violation whose class is configured
    /// <c>RejectStep</c>. Such a pass is never extracted or gated - the rejection throws the prose away, so judging it
    /// against the plan would spend a model call on a step that cannot commit.
    /// </summary>
    private static bool WillReject(VerifierPolicy policy, IReadOnlyList<VerificationViolation> violations, RepairRequest request)
    {
        foreach (var violation in violations)
        {
            if (EffectiveAction(policy, violation, request) == VerifierAction.RejectStep)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// SESSION SURVIVAL (2026-11-22): whether the pass's ONLY rejecting violations are eligible <c>mustNotPresent</c>
    /// verdicts. The mixed-set rule: one other RejectStep violation (a missed must-include, a leak, a perception breach,
    /// a format or boundary violation) makes this false and the step keeps its hard failure. Violations whose class the
    /// policy already accepts are not rejecting and do not block the commit.
    /// </summary>
    private static bool OnlyMustNotRejecting(RepairRequest request, IReadOnlyList<VerificationViolation> violations)
    {
        var sawMustNot = false;
        var rejecting = new List<VerificationViolation>(violations.Count);
        foreach (var violation in violations)
        {
            // D-379 correction: an ActDefining must-not has already been classified as a failed act. The must-not
            // survival path must never launder it back into an accepted deviation, even though its evidence kind is
            // still mustNotPresent.
            if (violation.Class == VerificationClass.ActDefining)
            {
                return false;
            }

            if (MustNotDeviations.IsMustNotPresent(violation))
            {
                sawMustNot = true;
            }

            if (EffectiveAction(request.Policy, violation, request) == VerifierAction.RejectStep)
            {
                rejecting.Add(violation);
            }
        }

        if (!sawMustNot)
        {
            return false;
        }

        // Every REJECTING member must be an eligible must-not; a must-not whose class the policy already accepts is
        // covered by the named path too, so the deviation always carries its code. A set with any other RejectStep
        // violation is mixed and stays hard.
        return rejecting.Count == 0 || MustNotDeviations.CoversEveryRejecting(rejecting);
    }

    /// <summary>
    /// Commits a pass whose only rejecting class is the must-not verdict, journaling one named
    /// <c>DRAMA-VER-002 mustNotDeviatedCommitted</c> deviation per must-not violation. The remaining non-rejecting
    /// violations keep the ordinary deviation event. The provenance handed to the orchestrator is the names list, which
    /// it writes into the committed step's <c>reconciliation.deviations</c>.
    /// </summary>
    private async Task<RepairOutcome> AcceptMustNotWithDeviationAsync(
        RepairRequest request,
        IReadOnlyList<VerificationViolation> remaining,
        List<VerificationRecord> attempts,
        SortedDictionary<string, RenderRecord> records,
        SortedDictionary<string, string> texts,
        List<DramaLlmCallRecord> calls,
        string scene,
        CancellationToken cancellationToken)
    {
        var deviations = new List<ProseDeviation>();
        foreach (var violation in remaining)
        {
            if (MustNotDeviations.IsMustNotPresent(violation))
            {
                var evidence = MustNotDeviations.Evidence(violation, request.Plan, scene);
                var deviation = new ProseDeviation(
                    violation.AgentId,
                    violation.Class,
                    VerifierAction.AcceptWithDeviation,
                    evidence);
                deviations.Add(deviation);
                await EmitDeviationAsync(
                    request,
                    violation,
                    VerifierAction.AcceptWithDeviation,
                    cancellationToken,
                    evidence);
                continue;
            }

            await EmitDeviationAsync(
                request,
                violation,
                EffectiveAction(request.Policy, violation, request),
                cancellationToken);
        }

        return new RepairOutcome.AcceptedWithDeviation(
            remaining,
            scene,
            OrderedRenders(request, records),
            Renders(texts, request),
            attempts,
            calls,
            deviations);
    }

    /// <summary>
    /// The action a violation is finally judged by: its class's configured policy, with ONE amendment for a missed
    /// must-include on a branch that did NOT land.
    /// <para>
    /// ARCHITECTURE-V2 section 14, "silence is not a contradiction" (amended 2026-11-10): rejection is reserved for a
    /// CONTRADICTION - the prose showing the opposite of what the plan decided. A non-landing branch's must-include
    /// states that the decided event did NOT happen ("the attempt is made and it goes nowhere", "the noticing does not
    /// happen"); a scene that merely fails to narrate that non-event has omitted it, it has not contradicted it, and the
    /// contradiction path is untouched: prose that shows the landing outcome still fails through extraction and the
    /// reconciler (<c>DRAMA-EXT-001</c>). A missed must-include on a LANDING branch stays a RejectStep: there the prose
    /// failed to deliver the event the engine decided, which is the one thing the verifier exists to catch.
    /// </para>
    /// <para>
    /// The measured defect: both 2026-11-18 sessions died at their last step on exactly this shape (nymphomaniac step
    /// 22 <c>wife.socialize</c>, loyal step 23 <c>wife.keep-distance.witnessed</c>), and the 2026-11-19 rerun died again
    /// at step 7 after the maximum three attempts, because no amount of rewriting makes a model narrate an absence the
    /// prompt itself frames as "the moment passes unremarked". The clause is right; failing the step for it is not.
    /// </para>
    /// </summary>
    private static VerifierAction EffectiveAction(
        VerifierPolicy policy,
        VerificationViolation violation,
        RepairRequest? request)
    {
        // D-379 S4: act-defining omissions are always RejectStep; neither the configured Commitment policy nor the
        // non-landing-branch exemption may soften a wrong-act render into an accepted deviation.
        if (violation.Class == VerificationClass.ActDefining)
        {
            return VerifierAction.RejectStep;
        }

        // GROK-PROSE-FIRST (2026-12-28): a violation the advisory classifier marked under a Prose-first profile is a
        // warning: it commits with a journaled deviation, never blocks, and never spends a repair round. The marker is
        // only ever written when the profile carries a proseFirst block, so a Strict policy never reads one.
        if (policy.ProseFirst is not null && ProseFirstAdvisory.IsMarked(violation))
        {
            return VerifierAction.AcceptWithDeviation;
        }

        // D-587 (2026-12-26, operator; session 3ebc5a58 step 10:2): LENGTH NEVER BLOCKS A BEAT. The operator's standing
        // rule is "I do not want to block on word counts ever": a word-band miss is a measured deviation, not a gate,
        // whatever the configured action for Style/Tempo says. This is the same rule as D-059/D-068, made independent
        // of the policy so a Style/Tempo RejectStep setting cannot turn a count into a rejection.
        if (IsLengthViolation(violation))
        {
            return VerifierAction.AcceptWithDeviation;
        }

        var action = VerificationClasses.ActionFor(policy, violation.Class);
        if (action != VerifierAction.RejectStep || request is null)
        {
            return action;
        }

        return IsMissedNonLandingClause(request, violation) ? VerifierAction.AcceptWithDeviation : action;
    }

    /// <summary>
    /// Whether the violation is a <c>mustIncludeMissing</c> whose class resolved ONLY to non-landing branches in this
    /// step's plan. Ambiguity is resolved against the exemption: if any resolved check of that class landed, the miss
    /// stays load-bearing.
    /// </summary>
    private static bool IsMissedNonLandingClause(RepairRequest request, VerificationViolation violation)
    {
        if (!violation.Evidence.StartsWith(VerificationKinds.MustIncludeMissing + ":", StringComparison.Ordinal))
        {
            return false;
        }

        var sawClass = false;
        foreach (var position in request.Plan.Positions)
        {
            if (position.Contract.ResolvedOutcomes is null)
            {
                continue;
            }

            foreach (var outcome in position.Contract.ResolvedOutcomes)
            {
                if (!string.Equals(
                        VerificationClasses.Name(violation.Class),
                        outcome.Class.ToString(),
                        StringComparison.Ordinal))
                {
                    continue;
                }

                sawClass = true;
                if (outcome.Lands)
                {
                    return false;
                }
            }
        }

        return sawClass;
    }

    private async Task<RepairOutcome> DecideAsync(
        RepairRequest request,
        List<VerificationRecord> attempts,
        IReadOnlyList<VerificationViolation> remaining,
        SortedDictionary<string, RenderRecord> records,
        SortedDictionary<string, string> texts,
        List<DramaLlmCallRecord> calls,
        string scene,
        CancellationToken cancellationToken)
    {
        if (remaining.Count == 0)
        {
            return new RepairOutcome.Passed(
                scene,
                OrderedRenders(request, records),
                Renders(texts, request),
                attempts,
                calls);
        }

        // A4 (2026-11-28, session 4b579265): A BEAT THAT FAILS ITS OWN VERIFICATION IS NOT PUBLISHED. Before this, a pass
        // whose remaining violations were all AcceptWithDeviation was committed with `pass=false` - the audit night published
        // two of nine beats that way (a 682-word prologue against a 935 floor, and a stop overrun), and the brief's first
        // acceptance line is "no committed beat has pass=false". The repair path now covers those kinds (Repairable /
        // IsSceneOwnedViolation above), so a beat that still fails after the extended budget is one the writer could not fix,
        // and the honest outcome is to withhold it rather than to publish prose the engine has just judged wrong.
        // <para>
        // What this does NOT yet do is REPLAN: the step fails, and a failed step ends auto-play. That is the remaining half of
        // A4 and is recorded as such - withholding is the half that stops the page carrying a violation.
        // </para>
        // A4.2 (2026-11-28): a shape violation that survives the extended budget is WITHHELD - never published. See the
        // decision below for why only shape violations are withheld and not the soft must-not deviation.
        // SESSION SURVIVAL (2026-11-22): once the repair budget is spent, a pass whose ONLY rejecting class is the
        // must-not verdict commits the plan's step with the named DRAMA-VER-002 deviation. The prose stands (it is the
        // committed scene), the plan's facts and effects apply, and the forbidden claim is not committed - the reconciler
        // rejects any prose fact that carries it. This check runs BEFORE the per-class decision so a must-not verdict is
        // never mistaken for the ordinary AcceptWithDeviation path (which journals no code).
        // D-059 / D-068 (2026-11-26): LENGTH NEVER FAILS A BEAT. A scene that came up short - or long - because the beat is
        // complete is accepted with the measured count recorded as a deviation. Seven attempts of padding is exactly what this
        // rule exists to stop, and the audit night is the proof: every attempt was inside the target the prompt printed.
        if (remaining.All(IsLengthViolation))
        {
            return await AcceptWithDeviationAsync(
                request,
                remaining,
                attempts,
                records,
                texts,
                calls,
                scene,
                cancellationToken);
        }

        if (OnlyMustNotRejecting(request, remaining))
        {
            return await AcceptMustNotWithDeviationAsync(
                request,
                remaining,
                attempts,
                records,
                texts,
                calls,
                scene,
                cancellationToken);
        }

        var anyReject = false;
        var sawFormat = false;
        var sawBoundary = false;
        foreach (var violation in remaining)
        {
            var action = EffectiveAction(request.Policy, violation, request);
            if (action == VerifierAction.AcceptWithDeviation)
            {
                if (violation.Class == VerificationClass.Format)
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-002",
                        "Kind='VerifierPolicy' field 'perClass.Format': a channel-format violation cannot be "
                        + "accepted. An unparseable render has no RenderRecord, so the step could be neither journaled "
                        + "nor replayed (DATA-MODEL 2.5/8). Configure RejectStep for the Format class.");
                }

                continue;
            }

            anyReject = true;
            if (violation.Class == VerificationClass.Format)
            {
                sawFormat = true;
            }
            else if (violation.Class == VerificationClass.Boundary)
            {
                sawBoundary = true;
            }
        }

        if (!anyReject)
        {
            return await AcceptWithDeviationAsync(
                request,
                remaining,
                attempts,
                records,
                texts,
                calls,
                scene,
                cancellationToken);
        }

        var code = "DRAMA-VER-001";
        if (sawBoundary)
        {
            code = "DRAMA-BND-001";
        }

        if (sawFormat)
        {
            code = "DRAMA-FMT-001";
        }

        var message = BuildRejectionMessage(request, attempts, remaining);
        return new RepairOutcome.Rejected(code, message, remaining, attempts, calls);
    }

    private async Task<RepairOutcome> AcceptWithDeviationAsync(
        RepairRequest request,
        IReadOnlyList<VerificationViolation> remaining,
        List<VerificationRecord> attempts,
        SortedDictionary<string, RenderRecord> records,
        SortedDictionary<string, string> texts,
        List<DramaLlmCallRecord> calls,
        string scene,
        CancellationToken cancellationToken)
    {
        foreach (var violation in remaining)
        {
            // GROK-PROSE-FIRST: an advisory-marked violation was already journaled as a warning where it was found.
            if (ProseFirstAdvisory.IsMarked(violation))
            {
                continue;
            }

            var action = EffectiveAction(request.Policy, violation, request);
            await EmitDeviationAsync(request, violation, action, cancellationToken);
        }

        return new RepairOutcome.AcceptedWithDeviation(
            remaining,
            scene,
            OrderedRenders(request, records),
            Renders(texts, request),
            attempts,
            calls);
    }

    private static string BuildRejectionMessage(
        RepairRequest request,
        IReadOnlyList<VerificationRecord> attempts,
        IReadOnlyList<VerificationViolation> remaining)
    {
        var evidence = new List<string>(remaining.Count);
        foreach (var violation in remaining)
        {
            if (EffectiveAction(request.Policy, violation, request) == VerifierAction.RejectStep)
            {
                evidence.Add($"[{VerificationClasses.Name(violation.Class)}] {violation.AgentId}: {violation.Evidence}");
            }
        }

        return $"Step '{request.Plan.StepId}' failed verification after {attempts.Count} attempt(s) against "
            + $"'{request.Plan.StoryletId}' with {evidence.Count} blocking violation(s): "
            + string.Join(" | ", evidence);
    }

    private static List<RepairCandidate> RepairAsyncCandidates(
        RepairRequest request,
        IReadOnlyList<VerificationViolation> violations)
    {
        foreach (var violation in violations)
        {
            // Scene violations are repaired by <see cref="SceneRepairInstructions"/>: the scene is re-rendered whole with
            // the verifier's evidence as the correction, so it is never a position candidate here.
            if (string.Equals(violation.AgentId, SceneAgentId, StringComparison.Ordinal))
            {
                continue;
            }

            if (!IsKnownPosition(request, violation.AgentId))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"A violation names agent '{violation.AgentId}', which is not a rendering position of step "
                    + $"'{request.Plan.StepId}'.");
            }
        }

        var candidates = new List<RepairCandidate>();
        foreach (var position in request.Positions)
        {
            if (position is not RepairPosition.Engine engine)
            {
                continue;
            }

            var forAgent = new List<VerificationViolation>();
            foreach (var violation in violations)
            {
                // D-587 (2026-12-26; session 3ebc5a58 step 10:2): a position word-band miss must never spend a render.
                // The candidate list used to ignore IsLengthViolation, so a long watcher covert re-rendered the
                // position, consumed an attempt and handed the verifier a fresh page. Other accepted kinds keep their
                // existing position-repair behavior (Run_RepairLimitReached_AcceptsWithDeviationAndJournalsTheDeviation).
                if (string.Equals(violation.AgentId, engine.Plan.AgentId, StringComparison.Ordinal)
                    && !IsLengthViolation(violation))
                {
                    forAgent.Add(violation);
                }
            }

            if (forAgent.Count > 0)
            {
                candidates.Add(new RepairCandidate(engine, forAgent));
            }
        }

        return candidates;
    }

    private static bool IsKnownPosition(RepairRequest request, string agentId)
    {
        foreach (var position in request.Positions)
        {
            if (string.Equals(position.Plan.AgentId, agentId, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static void ApplyRender(
        string agentId,
        RenderCallResult result,
        SortedDictionary<string, RenderRecord> records,
        string sceneText)
    {
        if (result is RenderCallResult.Rendered rendered)
        {
            records[agentId] = PositionRecord(rendered.Record, sceneText);
            return;
        }

        // The render did not parse: the position has no RenderRecord until a repair produces one.
        records.Remove(agentId);
    }

    /// <summary>
    /// ARCHITECTURE-V2 12.1a: the scene render is the only writer of the public channel. A position keeps its covert
    /// and private channels, but the public it produced is discarded in favour of the shared scene; when the scene did
    /// not parse (empty text) the position record is left untouched.
    /// </summary>
    private static RenderRecord PositionRecord(RenderRecord record, string sceneText)
        => sceneText.Length > 0 ? record with { Public = sceneText } : record;

    private static VerifierRequest BuildVerifierRequest(
        RepairRequest request,
        SortedDictionary<string, string> texts,
        string sceneText)
    {
        var positions = new List<VerifierPosition>(request.Positions.Count);
        foreach (var position in request.Positions)
        {
            if (!texts.TryGetValue(position.Plan.AgentId, out var renderText))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Step '{request.Plan.StepId}' has no render text for agent '{position.Plan.AgentId}'.");
            }

            if (position is RepairPosition.Engine engine)
            {
                positions.Add(new VerifierPosition(
                    engine.Plan.AgentId,
                    engine.Plan.Contract,
                    renderText,
                    engine.Prompt.ViewSummary));
                continue;
            }

            var operatorPosition = (RepairPosition.Operator)position;
            positions.Add(new VerifierPosition(
                operatorPosition.Plan.AgentId,
                operatorPosition.Plan.Contract,
                renderText,
                operatorPosition.Text));
        }

        return new VerifierRequest(
            request.SessionId,
            request.Plan.StepId,
            positions,
            request.Plan.Checks,
            // The scene is the beat. The verifier judges its length, must-include/must-not clauses and boundaries; the
            // engine positions are interiority and are judged only for perception and leaks. Its word target is the
            // scene band the prompt stated, not position zero's band (BuildScenePrompt).
            sceneText.Length > 0
                ? new VerifierScene(
                    sceneText,
                    ContractBuilder.SceneContractFor(request.Plan, SceneWordBand(request)),
                    request.Scene.Narration)
                : null,
            request.Wardrobe,
            // D-307 (2026-12-11): the previous page's tail and the placement, so the model can judge a rewind and a place
            // drift the label scan misses. Both come from data the writer's prompt already assembled.
            PreviousPageOf(request),
            PlacementOf(request),
            request.Plan.Brief is { SceneOpen: true } ? request.Plan.StoryletId : null);
    }

    /// <summary>D-307: the previous page's tail, from the writer's PREVIOUS PAGE section.</summary>
    private static string? PreviousPageOf(RepairRequest request)
        => request.Scene.Sections
            .FirstOrDefault(section => string.Equals(
                section.Heading,
                DramaScenePromptBuilder.SceneMemoryHeading,
                StringComparison.Ordinal))?.Body;

    /// <summary>D-307: each present agent's recorded place.</summary>
    private static IReadOnlyList<VerifierPlacement>? PlacementOf(RepairRequest request)
    {
        var places = new List<VerifierPlacement>();
        foreach (var presence in request.Presence)
        {
            if (presence.LocationId is { Length: > 0 } place)
            {
                places.Add(new VerifierPlacement(presence.AgentId, place));
            }
        }

        return places.Count > 0 ? places : null;
    }

    /// <summary>
    /// The word band the shared scene is written and verified at: every rendering position the plan renders, plus the
    /// close allowance, widened by the policy tolerance. <see cref="ContractBuilder.SceneWordBand"/> owns the formula;
    /// the scene prompt and both verifiers call it so they cannot disagree.
    /// </summary>
    private static WordRange SceneWordBand(RepairRequest request)
        => ContractBuilder.SceneWordBand(request.Plan.Positions, request.Policy.Deterministic.WordBandTolerancePercent);

    private static IReadOnlyList<PositionPlan> Plans(RepairRequest request)
    {
        var plans = new List<PositionPlan>(request.Positions.Count);
        foreach (var position in request.Positions)
        {
            plans.Add(position.Plan);
        }

        return plans;
    }

    private static IReadOnlyList<PositionRender> Renders(
        SortedDictionary<string, string> texts,
        RepairRequest request)
    {
        var renders = new List<PositionRender>(request.Positions.Count);
        foreach (var position in request.Positions)
        {
            if (!texts.TryGetValue(position.Plan.AgentId, out var text))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Step '{request.Plan.StepId}' has no render text for agent '{position.Plan.AgentId}'.");
            }

            renders.Add(new PositionRender(position.Plan.AgentId, text));
        }

        return renders;
    }

    private static IReadOnlyList<RenderRecord> OrderedRenders(
        RepairRequest request,
        SortedDictionary<string, RenderRecord> records)
    {
        var ordered = new List<RenderRecord>(request.Positions.Count);
        foreach (var position in request.Positions)
        {
            if (!records.TryGetValue(position.Plan.AgentId, out var record))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Step '{request.Plan.StepId}' cannot commit: agent '{position.Plan.AgentId}' has no parsed "
                    + "RenderRecord.");
            }

            ordered.Add(record);
        }

        return ordered;
    }

    private static bool CarriesFormatViolation(IReadOnlyList<VerificationViolation> violations)
    {
        foreach (var violation in violations)
        {
            if (violation.Class == VerificationClass.Format)
            {
                return true;
            }
        }

        return false;
    }

    private async Task EmitRenderCompletedAsync(
        RepairRequest request,
        string agentId,
        RenderCallResult result,
        string sceneText,
        CancellationToken cancellationToken)
    {
        RenderRecord? record = null;
        if (result is RenderCallResult.Rendered rendered)
        {
            // Report the stored record (the shared scene's public), so the event and the journal agree.
            record = PositionRecord(rendered.Record, sceneText);
        }

        await _debugEvents.WriteAsync(
            DramaDebugEvents.RenderCompletedEvent(request.SessionId, request.Plan.StepId, agentId, result.Call, record),
            cancellationToken);
    }

    private async Task EmitVerifierResultAsync(
        RepairRequest request,
        VerificationRecord record,
        CancellationToken cancellationToken)
    {
        await _debugEvents.WriteAsync(
            DramaDebugEvents.VerifierResultEvent(request.SessionId, request.Plan.StepId, record),
            cancellationToken);

        foreach (var violation in record.Violations)
        {
            if (violation.Class != VerificationClass.Boundary)
            {
                continue;
            }

            await _debugEvents.WriteAsync(
                DramaDebugEvents.BoundaryBlockedEvent(
                    request.SessionId,
                    request.Plan.StepId,
                    BoundaryRuleId(violation.Evidence),
                    "verification",
                    violation.Evidence),
                cancellationToken);
        }
    }

    private async Task EmitRepairAttemptAsync(
        RepairRequest request,
        string agentId,
        int attempt,
        IReadOnlyList<VerificationViolation> violations,
        CancellationToken cancellationToken)
    {
        await _debugEvents.WriteAsync(
            DramaDebugEvents.RepairAttemptEvent(request.SessionId, request.Plan.StepId, agentId, attempt, violations),
            cancellationToken);
    }

    private async Task EmitDeviationAsync(
        RepairRequest request,
        VerificationViolation violation,
        VerifierAction action,
        CancellationToken cancellationToken,
        string? evidence = null)
    {
        var detail = evidence is null ? violation.Evidence : evidence;
        await _debugEvents.WriteAsync(
            DramaDebugEvents.ProseDeviationEvent(
                request.SessionId,
                request.Plan.StepId,
                violation.AgentId,
                violation.Class,
                action,
                detail),
            cancellationToken);
    }

    /// <summary>
    /// A deterministic boundary violation quotes its rule id in the evidence; the model-reported form may not. The event
    /// reports null in that case rather than inventing an id (DATA-MODEL 13 names the field, not a placeholder).
    /// </summary>
    private static string? BoundaryRuleId(string evidence)
    {
        const string marker = "hard boundary rule '";
        var start = evidence.IndexOf(marker, StringComparison.Ordinal);
        if (start < 0)
        {
            return null;
        }

        var from = start + marker.Length;
        var end = evidence.IndexOf('\'', from);
        if (end <= from)
        {
            return null;
        }

        return evidence[from..end];
    }

    /// <summary>
    /// BOUNDARY-PROSE (2026-11-22): a model verifier's <c>Boundary</c> claim must be confirmed by the deterministic
    /// lexicon matcher for the text it is about (the shared scene for the "scene" agent, else that position's render).
    /// See <see cref="BoundaryProseMatcher.ConfirmsModelClaim"/> for the rule; a claim naming a rule with no lexicon
    /// stays with the model, because it cannot be checked deterministically.
    /// </summary>
    private static bool ModelBoundaryConfirmed(
        VerificationViolation violation,
        RepairRequest request,
        SortedDictionary<string, string> texts,
        string sceneText)
    {
        return BoundaryProseMatcher.ConfirmsModelClaim(
            BoundaryRuleId(violation.Evidence),
            TextFor(violation, texts, sceneText),
            request.Boundaries,
            request.BoundaryAgents);
    }

    /// <summary>
    /// The render a verifier verdict is about: the shared scene for a scene verdict, the position's own text for a
    /// position verdict, and the empty string for a verdict that names neither. One reader, so the boundary and must-not
    /// corroborations can never disagree about which prose they judged.
    /// </summary>
    private static string TextFor(
        VerificationViolation violation,
        SortedDictionary<string, string> texts,
        string sceneText)
    {
        if (string.Equals(violation.AgentId, DeterministicVerifier.SceneAgentId, StringComparison.Ordinal))
        {
            return sceneText;
        }

        return texts.TryGetValue(violation.AgentId, out var positionText) ? positionText : string.Empty;
    }

    private sealed record RepairCandidate(RepairPosition.Engine Position, IReadOnlyList<VerificationViolation> Violations);
}
