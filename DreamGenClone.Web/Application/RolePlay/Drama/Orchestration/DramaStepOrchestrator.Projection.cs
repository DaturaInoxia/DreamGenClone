using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Web.Application.RolePlay.Drama.Events;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;

/// <summary>
/// DATA-MODEL 9.4: the transcript projection's recovery path. The invariant has not changed — no step plays past an
/// unprojected one — but the enforcement is a bounded, retried DRAIN rather than an operator-facing
/// <c>DRAMA-PRJ-001</c> refusal. Two situations reach this file:
/// <list type="bullet">
/// <item><b>A lagging projection</b> (head ahead of <c>ProjectionStepIndex</c>): the session's committed rows are
/// re-projected from the journal, oldest first, before the next step plays. Each step is rebuilt from its own
/// <c>PlanJson</c> and <c>RendersJson</c>, so the drain needs no in-memory state from the original pass.</item>
/// <item><b>A failed projection</b> (the projector keeps returning a failure): the drain stops and throws one legible
/// <c>DRAMA-PRJ-001</c> naming the step and the cause, and saying the journal is intact and the session can be replayed.
/// The session is never corrupted: projection only writes the legacy reader transcript and the step's turn id.</item>
/// </list>
/// <para>
/// Bounds: at most <see cref="DramaProjectionPolicy.MaxPendingSteps"/> pending steps per call, at most
/// <see cref="DramaProjectionPolicy.MaxAttempts"/> attempts per step, <see cref="DramaProjectionPolicy.AttemptTimeout"/>
/// per attempt, and <see cref="DramaProjectionPolicy.DrainTimeout"/> for the whole drain. A timeout names the
/// projection it was waiting for, never a generic block.
/// </para>
/// </summary>
public sealed partial class DramaStepOrchestrator
{
    /// <summary>DATA-MODEL 12: the transcript projection's diagnostic code (a failed or timed-out projection).</summary>
    internal const string ProjectionFailureCode = "DRAMA-PRJ-001";

    /// <summary>
    /// Catches the reader transcript up to the journal head before the next step is built. Corrupt or inconsistent
    /// journal data is still a hard, legible failure: the drain refuses rather than guessing.
    /// </summary>
    private async Task<DramaSessionRecord> DrainProjectionAsync(
        DramaSessionRecord session,
        DramaState head,
        IReadOnlyList<DramaStepRecord> committedSteps,
        DramaStepCatalog catalog,
        CancellationToken cancellationToken)
    {
        var pending = session.HeadStepIndex - session.ProjectionStepIndex;
        if (pending <= 0)
        {
            return session;
        }

        if (pending > _projectionPolicy.MaxPendingSteps)
        {
            throw ProjectionFailure(
                session,
                session.ProjectionStepIndex + 1,
                $"the transcript projection is {pending} step(s) behind the head, more than the "
                + $"{_projectionPolicy.MaxPendingSteps} step(s) one drain will attempt");
        }

        var committedByIndex = new SortedDictionary<int, DramaStepRecord>();
        foreach (var step in committedSteps)
        {
            if (step.Status == DramaStepStatus.Committed)
            {
                committedByIndex[step.StepIndex] = step;
            }
        }

        // The close call is the only journaled call the request carries by id; load the session's calls once for the
        // whole drain (the projector loads them again for the rows it writes - that is its own read, not a shared one).
        IReadOnlyList<DramaLlmCallRecord> calls;
        try
        {
            calls = await _journal.LoadLlmCallsAsync(session.SessionId, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not DramaConfigurationException)
        {
            throw ProjectionFailure(
                session,
                session.ProjectionStepIndex + 1,
                $"the journal's LLM calls could not be read ({ex.GetType().Name}: {ex.Message})");
        }

        using var drainScope = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        drainScope.CancelAfter(_projectionPolicy.DrainTimeout);

        for (var index = session.ProjectionStepIndex + 1; index <= session.HeadStepIndex; index++)
        {
            if (!committedByIndex.TryGetValue(index, out var step))
            {
                throw ProjectionFailure(
                    session,
                    index,
                    "the journal has no committed step at that index, so the transcript projection cannot be rebuilt");
            }

            var request = BuildCatchUpProjectionRequest(session, step, head, catalog, calls);
            var projectionName = $"The transcript projection of step {index}";
            DramaProjectionResult result;
            try
            {
                result = await ProjectWithRetryAsync(request, projectionName, drainScope.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw ProjectionFailure(
                    session,
                    index,
                    $"{projectionName} did not finish within {_projectionPolicy.DrainTimeout.TotalSeconds:0.#}s "
                    + $"(the whole catch-up budget; {pending} step(s) were pending)");
            }

            if (result.Failed)
            {
                throw ProjectionFailure(session, index, result.FailureMessage);
            }

            session = session with
            {
                ProjectionStepIndex = index,
                UpdatedUtc = DateTime.UtcNow,
            };
            await _sessions.UpsertSessionAsync(session, cancellationToken);

            await _debugEvents.WriteAsync(
                DramaDebugEvents.ProjectionRecoveredEvent(
                    session.SessionId,
                    step.StepId,
                    index,
                    result.TurnId),
                cancellationToken);
        }

        return session;
    }

    /// <summary>
    /// Projects one step's reader transcript with the configured retry budget. A projector failure is a value, so it is
    /// retried (a SQLite open failure or a lock is transient); an attempt that outlives its timeout is surfaced as a
    /// failure that names the projection. The timeout is raced with <see cref="Task.WhenAny(Task, Task)"/> rather than a
    /// catch: the projector task owns its linked token, so cancelling it after the race and observing its eventual
    /// exception is a clean abandonment instead of a swallowed exception. The caller decides whether the failure is
    /// fatal.
    /// </summary>
    private async Task<DramaProjectionResult> ProjectWithRetryAsync(
        DramaProjectionRequest request,
        string projectionName,
        CancellationToken cancellationToken)
    {
        DramaProjectionResult? last = null;
        for (var attempt = 1; attempt <= _projectionPolicy.MaxAttempts; attempt++)
        {
            using var attemptScope = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            var work = _projector.ProjectAsync(request, attemptScope.Token);
            var timeout = Task.Delay(_projectionPolicy.AttemptTimeout, cancellationToken);
            var winner = await Task.WhenAny(work, timeout);
            if (winner != work)
            {
                attemptScope.Cancel();
                Observe(work);
                last = DramaProjectionResult.Failure(
                    ProjectionFailureCode,
                    $"{projectionName} timed out after {_projectionPolicy.AttemptTimeout.TotalSeconds:0.#}s "
                    + $"(attempt {attempt} of {_projectionPolicy.MaxAttempts})");
            }
            else
            {
                last = await work;
            }

            if (!last.Failed)
            {
                return last;
            }

            if (attempt < _projectionPolicy.MaxAttempts)
            {
                await Task.Delay(_projectionPolicy.RetryDelay * attempt, cancellationToken);
            }
        }

        return last!;
    }

    /// <summary>
    /// An abandoned projection attempt is cancelled after its timeout; this observes the eventual exception so it is
    /// never an unobserved task fault. The task's own failure has already been turned into the timeout value.
    /// </summary>
    private static void Observe(Task task)
        => _ = task.ContinueWith(
            static abandoned => _ = abandoned.Exception,
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted,
            TaskScheduler.Default);

    /// <summary>
    /// Rebuilds the projection request of one already-committed step from its own journaled material: the plan gives the
    /// place, the bindings, and the storylet; <c>RendersJson</c> gives the prose exactly as the first pass journaled it
    /// (the shared scene once, each position's own covert/private/calls); the journaled input gives the trigger kind.
    /// </summary>
    private DramaProjectionRequest BuildCatchUpProjectionRequest(
        DramaSessionRecord session,
        DramaStepRecord step,
        DramaState head,
        DramaStepCatalog catalog,
        IReadOnlyList<DramaLlmCallRecord> calls)
    {
        if (string.IsNullOrWhiteSpace(step.PlanJson))
        {
            throw ProjectionFailure(
                session,
                step.StepIndex,
                $"the journal row has no PlanJson, so the beat's place and positions cannot be rebuilt");
        }

        var plan = DeserializePlan(step.PlanJson, step.StepIndex);
        var prose = string.IsNullOrWhiteSpace(step.RendersJson)
            ? null
            : StepProse.Parse(step.RendersJson, $"Session '{session.SessionId}' step {step.StepIndex}");
        IReadOnlyList<RenderRecord> renders = prose is null
            ? []
            : BuildCatchUpRenders(prose);

        var storylet = FindStorylet(catalog, plan.StoryletId);
        // The initiator name is the legacy turn's actor label; when the pinned catalog no longer carries the storylet
        // (a re-pinned pack) the label falls back to the world, which is what a world/ambient beat already uses.
        var initiator = storylet is null
            ? "World"
            : InitiatorDisplayName(storylet, plan.RoleBindings, head);

        var displayNames = AgentDisplayNames(head);
        foreach (var cast in catalog.Setup.Cast)
        {
            if (!displayNames.ContainsKey(cast.AgentId) && !string.IsNullOrWhiteSpace(cast.DisplayName))
            {
                displayNames[cast.AgentId] = cast.DisplayName;
            }
        }

        return new DramaProjectionRequest(
            session.SessionId,
            step.StepId,
            step.StepIndex,
            step.Kind,
            renders,
            prose?.Summary,
            // The plan's recorded place is authoritative (ARCHITECTURE-V2 section 16.1 rule 1): the drain never derives a
            // place from live state. A pre-amendment row has none and the projector only uses the place as metadata.
            plan.SceneLocationId,
            initiator,
            InputKind(ParseRetryRequest(session.SessionId, step.InputJson)),
            displayNames,
            FindSummaryCallId(calls, step.StepId));
    }

    /// <summary>
    /// Recreates the accepted DATA-MODEL 8 records from the scene-once payload. An engine position's public IS the shared
    /// scene (ARCHITECTURE-V2 12.1a); an operator position (or a position whose render had its own public when the scene
    /// was empty) keeps the public the payload stored. This is the same record the first pass handed the projector.
    /// </summary>
    private static IReadOnlyList<RenderRecord> BuildCatchUpRenders(StepProse prose)
    {
        var renders = new List<RenderRecord>(prose.Positions.Count);
        foreach (var position in prose.Positions)
        {
            var publicText = prose.Scene;
            if (position.Public is not null)
            {
                publicText = position.Public;
            }

            renders.Add(new RenderRecord(
                position.AgentId,
                publicText,
                position.Covert,
                position.Private,
                position.CallIds));
        }

        return renders;
    }

    /// <summary>The storylet the plan names, including the scheduled prologue; null when the pinned catalog no longer has it.</summary>
    private static StoryletEntry? FindStorylet(DramaStepCatalog catalog, string storyletId)
    {
        if (string.Equals(catalog.Prologue.StoryletId, storyletId, StringComparison.Ordinal))
        {
            return catalog.Prologue.Storylet;
        }

        foreach (var storylet in catalog.Storylets)
        {
            if (string.Equals(storylet.Id, storyletId, StringComparison.Ordinal))
            {
                return storylet;
            }
        }

        return null;
    }

    /// <summary>The journaled close call of a step, or null when the step had no summary (a time skip or a failed call).</summary>
    private static string? FindSummaryCallId(IReadOnlyList<DramaLlmCallRecord> calls, string stepId)
    {
        foreach (var call in calls)
        {
            if (string.Equals(call.StepId, stepId, StringComparison.Ordinal)
                && string.Equals(
                    call.Role,
                    nameof(DreamGenClone.Domain.ModelManager.AppFunction.DramaNarrativeClose),
                    StringComparison.Ordinal))
            {
                return call.CallId;
            }
        }

        return null;
    }

    /// <summary>
    /// The one operator-facing error a projection failure becomes. It names the step, the cause, and the recovery facts
    /// (the journal is intact; the session can be replayed), so a dead end is never silent or generic.
    /// </summary>
    private DramaConfigurationException ProjectionFailure(DramaSessionRecord session, int stepIndex, string? cause)
    {
        var reason = string.IsNullOrWhiteSpace(cause) ? "the projector returned no diagnostic" : cause;
        return new DramaConfigurationException(
            ProjectionFailureCode,
            $"Projection failed at step {stepIndex}: {reason}; the journal is intact and the session can be replayed "
            + $"(head step {session.HeadStepIndex}, projection step {session.ProjectionStepIndex}). The next step retries "
            + "the projection before it plays (DATA-MODEL 9.4).");
    }
}
