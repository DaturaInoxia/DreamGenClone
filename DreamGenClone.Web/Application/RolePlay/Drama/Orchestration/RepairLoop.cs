using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.State;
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

/// <summary>The inputs of one render + verify + repair pass (ARCHITECTURE-V2 section 7 stages 6-7, T-S2-37).</summary>
public sealed record RepairRequest(
    string SessionId,
    StepPlan Plan,
    IReadOnlyList<RepairPosition> Positions,
    IReadOnlyList<AgentPresence> Presence,
    IReadOnlyList<BoundaryRuleEntry> Boundaries,
    VerifierPolicy Policy,
    ChannelFormat Format);

/// <summary>
/// The result of the render + verify + repair pass. <see cref="Renders"/> are the accepted DATA-MODEL 8 records in plan
/// order, <see cref="RenderTexts"/> are each position's last render text (the extraction input),
/// <see cref="Attempts"/> every verification attempt's record (journaled as <c>DramaSteps.VerificationJson</c>), and
/// <see cref="Calls"/> every journaled LLM call of the pass.
/// </summary>
public abstract record RepairOutcome
{
    protected RepairOutcome(
        IReadOnlyList<RenderRecord> renders,
        IReadOnlyList<PositionRender> renderTexts,
        IReadOnlyList<VerificationRecord> attempts,
        IReadOnlyList<DramaLlmCallRecord> calls)
    {
        Renders = renders;
        RenderTexts = renderTexts;
        Attempts = attempts;
        Calls = calls;
    }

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
            IReadOnlyList<RenderRecord> renders,
            IReadOnlyList<PositionRender> renderTexts,
            IReadOnlyList<VerificationRecord> attempts,
            IReadOnlyList<DramaLlmCallRecord> calls)
            : base(renders, renderTexts, attempts, calls)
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
            IReadOnlyList<RenderRecord> renders,
            IReadOnlyList<PositionRender> renderTexts,
            IReadOnlyList<VerificationRecord> attempts,
            IReadOnlyList<DramaLlmCallRecord> calls)
            : base(renders, renderTexts, attempts, calls)
        {
            Violations = violations;
        }

        /// <summary>The remaining violations, each accepted under its configured deviation policy.</summary>
        public IReadOnlyList<VerificationViolation> Violations { get; }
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
            : base([], [], attempts, calls)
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
/// only the positions whose violations can be repaired — with the violations quoted
/// (<see cref="VerifierFeedback"/>) — up to <c>VerifierPolicy.maxRepairs</c>, and then applies the per-class policy:
/// a class configured <c>RejectStep</c> fails the step with <c>DRAMA-FMT-001</c> (channel format), <c>DRAMA-BND-001</c>
/// (hard boundary), or <c>DRAMA-VER-001</c>; every other remaining violation is journaled and the step continues
/// (<see cref="RepairOutcome.AcceptedWithDeviation"/>).
/// <para>
/// The loop never re-renders an operator-supplied position and never re-renders when the only violations belong to one:
/// operator input is not model output. It emits <c>DramaRenderCompleted</c> per render, <c>DramaVerifierResult</c> per
/// attempt, <c>DramaRepairAttempt</c> before every re-render, and <c>DramaProseDeviation</c> per accepted deviation
/// (DATA-MODEL 13).
/// </para>
/// </summary>
public sealed class RepairLoop
{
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

        await RenderAllAsync(request, texts, records, calls, sceneSoFar, cancellationToken);

        var totalPasses = request.Policy.MaxRepairs + 1;
        var attempt = 1;
        while (true)
        {
            var violations = new List<VerificationViolation>(DeterministicVerifier.Verify(new DeterministicVerifyRequest(
                Plans(request),
                Renders(texts, request),
                request.Presence,
                request.Boundaries,
                request.Policy,
                request.Format)));

            if (!CarriesFormatViolation(violations))
            {
                var verdict = await _verifier.VerifyAsync(
                    BuildVerifierRequest(request, texts),
                    cancellationToken);
                calls.AddRange(verdict.Calls);
                violations.AddRange(verdict.Violations);
            }

            var record = VerificationRecord.From(attempt, violations);
            attempts.Add(record);
            await EmitVerifierResultAsync(request, record, cancellationToken);

            if (violations.Count == 0)
            {
                return new RepairOutcome.Passed(
                    OrderedRenders(request, records),
                    Renders(texts, request),
                    attempts,
                    calls);
            }

            if (attempt == totalPasses)
            {
                return await DecideAsync(request, attempts, records, texts, calls, cancellationToken);
            }

            var repairable = RepairAsyncCandidates(request, violations);
            if (repairable.Count == 0)
            {
                return await DecideAsync(request, attempts, records, texts, calls, cancellationToken);
            }

            await RepairAsync(request, repairable, texts, records, calls, attempt + 1, cancellationToken);
            attempt++;
        }
    }

    /// <summary>
    /// The readable text of a render: the channel tags stripped, so a later position reads a scene rather than markup.
    /// </summary>
    private static string SceneText(string raw) =>
        System.Text.RegularExpressions.Regex.Replace(raw, "</?[a-zA-Z]+>", string.Empty).Trim();

    private async Task RenderAllAsync(
        RepairRequest request,
        SortedDictionary<string, string> texts,
        SortedDictionary<string, RenderRecord> records,
        List<DramaLlmCallRecord> calls,
        List<string> sceneSoFar,
        CancellationToken cancellationToken)
    {
        foreach (var position in request.Positions)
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
            // in the game-room, in the same step, and the reader got two contradictory scenes. The earlier positions'
            // accepted text is passed to the later ones so the scene is continuous and the initiator's beat is what the
            // others answer.
            var prompt = sceneSoFar.Count == 0
                ? engine.Prompt
                : engine.Prompt with
                {
                    UserMessage = engine.Prompt.UserMessage
                        + DramaPromptBuilder.SceneSoFarSection(string.Join("\n\n", sceneSoFar)),
                };

            var result = await _render.RenderAsync(prompt, cancellationToken);
            calls.Add(result.Call);
            texts[engine.Plan.AgentId] = result.RawText;
            ApplyRender(engine.Plan.AgentId, result, records);
            await EmitRenderCompletedAsync(request, engine.Plan.AgentId, result, cancellationToken);
        }
    }

    private async Task RepairAsync(
        RepairRequest request,
        IReadOnlyList<RepairCandidate> candidates,
        SortedDictionary<string, string> texts,
        SortedDictionary<string, RenderRecord> records,
        List<DramaLlmCallRecord> calls,
        int attempt,
        CancellationToken cancellationToken)
    {
        foreach (var candidate in candidates)
        {
            var engine = candidate.Position;
            await EmitRepairAttemptAsync(request, engine.Plan.AgentId, attempt, candidate.Violations, cancellationToken);

            var repairPrompt = engine.Prompt with
            {
                UserMessage = VerifierFeedback.BuildRepairMessage(
                    engine.Prompt.UserMessage,
                    request.Format,
                    candidate.Violations),
            };

            var result = await _render.RenderAsync(repairPrompt, cancellationToken);
            calls.Add(result.Call);
            texts[engine.Plan.AgentId] = result.RawText;
            ApplyRender(engine.Plan.AgentId, result, records);
            await EmitRenderCompletedAsync(request, engine.Plan.AgentId, result, cancellationToken);
        }
    }

    private async Task<RepairOutcome> DecideAsync(
        RepairRequest request,
        List<VerificationRecord> attempts,
        SortedDictionary<string, RenderRecord> records,
        SortedDictionary<string, string> texts,
        List<DramaLlmCallRecord> calls,
        CancellationToken cancellationToken)
    {
        var remaining = attempts[attempts.Count - 1].Violations;
        if (remaining.Count == 0)
        {
            return new RepairOutcome.Passed(
                OrderedRenders(request, records),
                Renders(texts, request),
                attempts,
                calls);
        }

        var anyReject = false;
        var sawFormat = false;
        var sawBoundary = false;
        foreach (var violation in remaining)
        {
            var action = VerificationClasses.ActionFor(request.Policy, violation.Class);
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
        CancellationToken cancellationToken)
    {
        foreach (var violation in remaining)
        {
            var action = VerificationClasses.ActionFor(request.Policy, violation.Class);
            await EmitDeviationAsync(request, violation, action, cancellationToken);
        }

        return new RepairOutcome.AcceptedWithDeviation(
            remaining,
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
            evidence.Add($"[{VerificationClasses.Name(violation.Class)}] {violation.AgentId}: {violation.Evidence}");
        }

        return $"Step '{request.Plan.StepId}' failed verification after {attempts.Count} attempt(s) against "
            + $"'{request.Plan.StoryletId}' with {remaining.Count} remaining violation(s): "
            + string.Join(" | ", evidence);
    }

    private static List<RepairCandidate> RepairAsyncCandidates(
        RepairRequest request,
        IReadOnlyList<VerificationViolation> violations)
    {
        foreach (var violation in violations)
        {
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
                if (string.Equals(violation.AgentId, engine.Plan.AgentId, StringComparison.Ordinal))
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
        SortedDictionary<string, RenderRecord> records)
    {
        if (result is RenderCallResult.Rendered rendered)
        {
            records[agentId] = rendered.Record;
            return;
        }

        // The render did not parse: the position has no RenderRecord until a repair produces one.
        records.Remove(agentId);
    }

    private static VerifierRequest BuildVerifierRequest(
        RepairRequest request,
        SortedDictionary<string, string> texts)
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

        return new VerifierRequest(request.SessionId, request.Plan.StepId, positions, request.Plan.Checks);
    }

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
        CancellationToken cancellationToken)
    {
        RenderRecord? record = null;
        if (result is RenderCallResult.Rendered rendered)
        {
            record = rendered.Record;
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
        CancellationToken cancellationToken)
    {
        await _debugEvents.WriteAsync(
            DramaDebugEvents.ProseDeviationEvent(
                request.SessionId,
                request.Plan.StepId,
                violation.AgentId,
                violation.Class,
                action,
                violation.Evidence),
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

    private sealed record RepairCandidate(RepairPosition.Engine Position, IReadOnlyList<VerificationViolation> Violations);
}
