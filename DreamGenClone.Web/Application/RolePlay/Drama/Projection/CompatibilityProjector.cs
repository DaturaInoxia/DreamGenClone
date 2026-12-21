using System.Text.Json;
using DreamGenClone.Application.RolePlay;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.RolePlay;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Projection;

/// <summary>
/// B-170 T-S2-41 / DATA-MODEL section 9: the compatibility projector. It writes one committed Drama step into the
/// legacy reader transcript — one <see cref="RolePlayInteraction"/> per rendered position that has reader text of its own
/// (a silent position contributes none), plus the <c>Narrative</c> close — and exactly one <see cref="RolePlayTurn"/> — so
/// the existing UI, export, debug tools, and image pipeline keep working (A-27, I-11).
/// <para>
/// Idempotency: every interaction id is derived from the committed <see cref="DramaStepRecord.StepId"/>, and the turn id
/// is recorded on that step (<c>DramaSteps.TurnId</c>). Re-projecting the same step therefore replaces its own
/// interactions instead of appending a second set, and reuses the turn instead of starting another (DATA-MODEL 9.4).
/// </para>
/// <para>
/// A projection failure is a value (<see cref="DramaProjectionResult.Failure"/>) so the orchestrator can retry it, emit
/// <c>DramaProjectionFailed</c>, and drain the lag before the next step without a recovery catch. The journal is never
/// altered here; the step's <c>ProjectionStepIndex</c> stays behind its head until a catch-up succeeds (DATA-MODEL 9.4,
/// <c>DramaStepOrchestrator.Projection.cs</c>). The failure text names the phase that failed (loading the step, the
/// legacy header, reading calls, saving the transcript, the turn) so the operator sees the cause, not just a code.
/// </para>
/// </summary>
public sealed class CompatibilityProjector : IDramaStepProjector
{
    private const string ProjectionFailureCode = "DRAMA-PRJ-001";
    private const string TurnKind = "DramaStep";
    private const string RenderCommand = "DramaRender";
    private const string CloseCommand = "DramaSummary";
    private const string CloseActorName = "Summary";

    private readonly ISessionService _sessions;
    private readonly IRolePlayStateRepository _turns;
    private readonly IDramaJournalStore _journal;

    public CompatibilityProjector(
        ISessionService sessions,
        IRolePlayStateRepository turns,
        IDramaJournalStore journal)
    {
        _sessions = sessions;
        _turns = turns;
        _journal = journal;
    }

    public async Task<DramaProjectionResult> ProjectAsync(
        DramaProjectionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // The stage is carried across the awaits so a failure names WHAT the projector was doing when it failed, not just
        // an opaque driver message. DATA-MODEL 9.4: a failure is still a value; the orchestrator decides whether it is a
        // transient lag it drains or a hard, legible error.
        var stage = new ProjectionStage();
        try
        {
            return await ProjectCoreAsync(request, stage, cancellationToken);
        }
        catch (Exception ex)
        {
            if (ex is OperationCanceledException)
            {
                throw;
            }

            if (ex is DramaConfigurationException configuration)
            {
                return DramaProjectionResult.Failure(configuration.Code, configuration.Message);
            }

            return DramaProjectionResult.Failure(
                ProjectionFailureCode,
                $"Session '{request.SessionId}' step '{request.StepId}' {stage.Describe()}: {ex.GetType().Name}: "
                + ex.Message);
        }
    }

    private async Task<DramaProjectionResult> ProjectCoreAsync(
        DramaProjectionRequest request,
        ProjectionStage stage,
        CancellationToken cancellationToken)
    {
        stage.Current = "while validating the projection request";
        ValidateRequest(request);

        stage.Current = "while loading the committed step from the journal";
        var step = await _journal.LoadStepAsync(request.SessionId, request.StepId, cancellationToken);
        if (step is null)
        {
            throw new DramaConfigurationException(
                ProjectionFailureCode,
                $"Session '{request.SessionId}' has no journal step '{request.StepId}' to project.");
        }

        if (step.Status != DramaStepStatus.Committed)
        {
            throw new DramaConfigurationException(
                ProjectionFailureCode,
                $"Step '{request.StepId}' is {step.Status}; only a committed step is projected to the transcript.");
        }

        if (step.StepIndex != request.StepIndex)
        {
            throw new DramaConfigurationException(
                ProjectionFailureCode,
                $"Step '{request.StepId}' is index {step.StepIndex}, but the projection request names index "
                + $"{request.StepIndex}.");
        }

        if (step.Kind != request.Kind)
        {
            throw new DramaConfigurationException(
                ProjectionFailureCode,
                $"Step '{request.StepId}' is a {step.Kind} step, but the projection request says {request.Kind}.");
        }

        if (step.PlanJson is null)
        {
            throw new DramaConfigurationException(
                ProjectionFailureCode,
                $"Step '{request.StepId}' has no StepPlan; the projection needs its positions.");
        }

        var plan = JsonSerializer.Deserialize<StepPlan>(step.PlanJson, DramaJson.Options);
        if (plan is null)
        {
            throw new DramaConfigurationException(
                ProjectionFailureCode,
                $"Step '{request.StepId}' has an unreadable StepPlan.");
        }

        stage.Current = "while loading the legacy role-play session header";
        var session = await _sessions.LoadRolePlaySessionAsync(request.SessionId, cancellationToken);
        if (session is null)
        {
            throw new DramaConfigurationException(
                ProjectionFailureCode,
                $"Session '{request.SessionId}' has no role-play session header; the Drama engine cannot project its "
                + "reader transcript.");
        }

        stage.Current = "while reading the step's journaled LLM calls";
        var calls = await LoadCallsAsync(request.SessionId, cancellationToken);
        var positions = PositionsByAgent(plan, request.StepId);
        var interactions = BuildInteractions(request, positions, calls);
        MergeInteractions(session, request.StepId, interactions);

        session.EngineKind = RolePlayEngineKind.Drama;
        if (request.Kind == DramaStepKind.Closing)
        {
            session.Status = RolePlaySessionStatus.Completed;
        }
        else
        {
            session.Status = RolePlaySessionStatus.InProgress;
        }

        session.ModifiedAt = DateTime.UtcNow;
        stage.Current = "while saving the reader transcript";
        await _sessions.SaveRolePlaySessionAsync(session, cancellationToken);

        var outputIds = new List<string>(interactions.Count);
        foreach (var interaction in interactions)
        {
            outputIds.Add(interaction.Id);
        }

        var turnId = await ProjectTurnAsync(request, step, stage, outputIds, cancellationToken);
        return DramaProjectionResult.Projected(turnId);
    }

    private async Task<string> ProjectTurnAsync(
        DramaProjectionRequest request,
        DramaStepRecord step,
        ProjectionStage stage,
        IReadOnlyList<string> outputIds,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(step.TurnId))
        {
            stage.Current = "while loading the turn this step already recorded";
            var turns = await _turns.LoadTurnsAsync(request.SessionId, take: 500, cancellationToken: cancellationToken);
            var existing = FindTurn(turns, step.TurnId);
            if (existing is null)
            {
                throw new DramaConfigurationException(
                    ProjectionFailureCode,
                    $"Step '{request.StepId}' records turn '{step.TurnId}', but that turn does not exist in session "
                    + $"'{request.SessionId}'.");
            }

            stage.Current = "while completing the turn this step already recorded";
            await _turns.CompleteTurnAsync(
                request.SessionId,
                existing.TurnId,
                outputIds,
                succeeded: true,
                failureReason: null,
                cancellationToken: cancellationToken);
            return existing.TurnId;
        }

        stage.Current = "while starting the step's reader turn";
        var turn = await _turns.StartTurnAsync(
            request.SessionId,
            TurnKind,
            request.TriggerSource,
            request.InitiatorDisplayName,
            inputInteractionId: null,
            cancellationToken: cancellationToken);

        // DATA-MODEL 9.4: record the turn on the step BEFORE completing it. A projection retried after a failure between
        // these two writes then reuses this turn instead of starting a second one for the same step.
        stage.Current = "while recording the step's turn id on the journal row";
        await _journal.SetStepTurnIdAsync(request.SessionId, request.StepId, turn.TurnId, cancellationToken);

        stage.Current = "while completing the step's reader turn";
        await _turns.CompleteTurnAsync(
            request.SessionId,
            turn.TurnId,
            outputIds,
            succeeded: true,
            failureReason: null,
            cancellationToken: cancellationToken);

        return turn.TurnId;
    }

    private static RolePlayTurn? FindTurn(IReadOnlyList<RolePlayTurn> turns, string turnId)
    {
        foreach (var turn in turns)
        {
            if (string.Equals(turn.TurnId, turnId, StringComparison.Ordinal))
            {
                return turn;
            }
        }

        return null;
    }

    private List<RolePlayInteraction> BuildInteractions(
        DramaProjectionRequest request,
        IReadOnlyDictionary<string, PositionPlan> positions,
        IReadOnlyDictionary<string, DramaLlmCallRecord> calls)
    {
        var interactions = new List<RolePlayInteraction>(request.Renders.Count + 1);

        foreach (var render in request.Renders)
        {
            if (string.IsNullOrWhiteSpace(render.AgentId))
            {
                throw new DramaConfigurationException(
                    ProjectionFailureCode,
                    $"Step '{request.StepId}' has a render with no agent id.");
            }

            if (!positions.TryGetValue(render.AgentId, out var position))
            {
                throw new DramaConfigurationException(
                    ProjectionFailureCode,
                    $"Step '{request.StepId}' has no plan position for rendered agent '{render.AgentId}'.");
            }

            if (!request.AgentDisplayNames.TryGetValue(render.AgentId, out var displayName)
                || string.IsNullOrWhiteSpace(displayName))
            {
                throw new DramaConfigurationException(
                    ProjectionFailureCode,
                    $"Step '{request.StepId}' has no display name for rendered agent '{render.AgentId}'.");
            }

            var interactionType = InteractionType.Npc;
            if (position.Control == AgentControl.Operator)
            {
                interactionType = InteractionType.User;
            }

            // A position with no public, covert, or private text was silent in this beat. The scene already carries the
            // beat, so it contributes no legacy row: projecting an empty interaction would print a blank paragraph
            // attributed to a character who said nothing.
            var content = ReaderText(render);
            if (content is null)
            {
                continue;
            }

            var interaction = new RolePlayInteraction
            {
                Id = DramaProjectionIds.PositionInteractionId(request.StepId, render.AgentId),
                InteractionType = interactionType,
                ActorName = displayName,
                Content = content,
                CreatedAt = DateTime.UtcNow,
                GeneratedByCommand = RenderCommand,
            };

            ApplyModel(interaction, calls, FirstCallId(render), request.StepId, render.AgentId);
            interactions.Add(interaction);
        }

        if (request.SummaryText is not null)
        {
            var summaryText = request.SummaryText.Trim();
            if (summaryText.Length == 0)
            {
                throw new DramaConfigurationException(
                    ProjectionFailureCode,
                    $"Step '{request.StepId}' has an empty summary; a summary that exists must carry text.");
            }

            var close = new RolePlayInteraction
            {
                Id = DramaProjectionIds.CloseInteractionId(request.StepId),
                InteractionType = InteractionType.System,
                ActorName = CloseActorName,
                Content = summaryText,
                CreatedAt = DateTime.UtcNow,
                GeneratedByCommand = CloseCommand,
            };

            ApplyModel(close, calls, request.SummaryCallId, request.StepId, CloseActorName);
            interactions.Add(close);
        }

        return interactions;
    }

    private static void ApplyModel(
        RolePlayInteraction interaction,
        IReadOnlyDictionary<string, DramaLlmCallRecord> calls,
        string? callId,
        string stepId,
        string agentId)
    {
        if (callId is null)
        {
            return;
        }

        if (!calls.TryGetValue(callId, out var call))
        {
            throw new DramaConfigurationException(
                ProjectionFailureCode,
                $"Step '{stepId}' names journaled call '{callId}' for '{agentId}', but that call does not exist.");
        }

        interaction.GeneratedByModelId = call.ModelIdentifier;
        interaction.GeneratedByModelName = call.ModelIdentifier;
        interaction.GeneratedByProvider = call.ProviderName;
    }

    private static string? FirstCallId(RenderRecord render)
    {
        foreach (var callId in render.CallIds)
        {
            if (!string.IsNullOrWhiteSpace(callId))
            {
                return callId;
            }
        }

        return null;
    }

    /// <summary>
    /// The position's reader body: its public, then its covert segments, then its private monologue, as paragraphs.
    /// Returns <c>null</c> when the position has none of the three — a character who had nothing of its own to say in this
    /// beat. That is silence, not corruption; <see cref="BuildInteractions"/> skips the position's row.
    /// </summary>
    private static string? ReaderText(RenderRecord render)
    {
        var paragraphs = new List<string>(render.Covert.Count + 2);

        if (!string.IsNullOrWhiteSpace(render.Public))
        {
            paragraphs.Add(render.Public.Trim());
        }

        foreach (var segment in render.Covert)
        {
            if (!string.IsNullOrWhiteSpace(segment.Text))
            {
                paragraphs.Add(segment.Text.Trim());
            }
        }

        if (!string.IsNullOrWhiteSpace(render.Private))
        {
            paragraphs.Add("*" + render.Private.Trim() + "*");
        }

        return paragraphs.Count == 0 ? null : string.Join("\n\n", paragraphs);
    }

    private static SortedDictionary<string, PositionPlan> PositionsByAgent(StepPlan plan, string stepId)
    {
        var positions = new SortedDictionary<string, PositionPlan>(StringComparer.Ordinal);
        foreach (var position in plan.Positions)
        {
            if (positions.ContainsKey(position.AgentId))
            {
                throw new DramaConfigurationException(
                    ProjectionFailureCode,
                    $"Step '{stepId}' has two plan positions for agent '{position.AgentId}'.");
            }

            positions[position.AgentId] = position;
        }

        return positions;
    }

    private static void MergeInteractions(
        RolePlaySession session,
        string stepId,
        IReadOnlyList<RolePlayInteraction> projected)
    {
        var replacements = new SortedDictionary<string, RolePlayInteraction>(StringComparer.Ordinal);
        foreach (var interaction in projected)
        {
            replacements[interaction.Id] = interaction;
        }

        var merged = new List<RolePlayInteraction>(session.Interactions.Count + projected.Count);
        var emitted = new HashSet<string>(StringComparer.Ordinal);

        foreach (var existing in session.Interactions)
        {
            if (replacements.TryGetValue(existing.Id, out var replacement))
            {
                merged.Add(replacement);
                emitted.Add(existing.Id);
                continue;
            }

            if (DramaProjectionIds.IsForStep(existing.Id, stepId))
            {
                // A retry of the same step changes its positions; stale rows of that step are replaced, never kept.
                continue;
            }

            merged.Add(existing);
        }

        foreach (var interaction in projected)
        {
            if (emitted.Add(interaction.Id))
            {
                merged.Add(interaction);
            }
        }

        session.Interactions = merged;
    }

    private async Task<SortedDictionary<string, DramaLlmCallRecord>> LoadCallsAsync(
        string sessionId,
        CancellationToken cancellationToken)
    {
        var calls = await _journal.LoadLlmCallsAsync(sessionId, cancellationToken);
        var byId = new SortedDictionary<string, DramaLlmCallRecord>(StringComparer.Ordinal);
        foreach (var call in calls)
        {
            byId[call.CallId] = call;
        }

        return byId;
    }

    private static void ValidateRequest(DramaProjectionRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.SessionId))
        {
            throw new DramaConfigurationException(
                ProjectionFailureCode,
                "A projection request requires a session id.");
        }

        if (string.IsNullOrWhiteSpace(request.StepId))
        {
            throw new DramaConfigurationException(
                ProjectionFailureCode,
                $"Session '{request.SessionId}' supplied a projection request with no step id.");
        }

        if (string.IsNullOrWhiteSpace(request.TriggerSource))
        {
            throw new DramaConfigurationException(
                ProjectionFailureCode,
                $"Step '{request.StepId}' has no trigger source; the legacy turn requires one.");
        }

        if (string.IsNullOrWhiteSpace(request.InitiatorDisplayName))
        {
            throw new DramaConfigurationException(
                ProjectionFailureCode,
                $"Step '{request.StepId}' has no initiator display name; the legacy turn requires one.");
        }
    }

    /// <summary>
    /// The phase of <see cref="ProjectCoreAsync"/> currently in flight. One projector call owns one instance, so the stage
    /// is per-call state rather than a field (the projector is registered scoped, but a failure message must still name
    /// the right call even if the same instance is reused).
    /// </summary>
    private sealed class ProjectionStage
    {
        internal string Current { get; set; } = "while projecting the committed step";

        internal string Describe() => Current;
    }
}
