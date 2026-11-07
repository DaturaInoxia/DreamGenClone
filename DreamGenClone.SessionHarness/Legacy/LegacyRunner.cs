using System.Diagnostics;
using DreamGenClone.Application.RolePlay;
using DreamGenClone.Application.Sessions;
using DreamGenClone.SessionHarness.Recording;
using DreamGenClone.Web.Application.RolePlay;
using Microsoft.Extensions.DependencyInjection;

namespace DreamGenClone.SessionHarness.Legacy;

internal sealed record LegacyRunResult(
    int RunIndex,
    string SessionId,
    string StopReason,
    int Steps,
    int Interactions,
    IReadOnlyDictionary<string, int> DebugEventCounts,
    IReadOnlyList<string> PhaseSequence,
    IReadOnlyList<RecordedCall> Calls,
    long DurationMs);

/// <summary>
/// B-177 (S1): runs a whole legacy session (create + auto-play) and reports what happened. The core flow is separated
/// from the host so it can be unit-tested with fakes; live runs go through the host and its recording decorators.
/// </summary>
internal static class LegacyRunner
{
    internal static async Task<IReadOnlyList<LegacyRunResult>> RunAsync(
        HarnessHostFactory host,
        LegacyRecipe recipe,
        int runs,
        int maxSteps,
        CancellationToken cancellationToken)
    {
        using var scope = host.Services.CreateScope();
        var engine = scope.ServiceProvider.GetRequiredService<IRolePlayEngineService>();
        var autoComplete = scope.ServiceProvider.GetRequiredService<IRolePlayAutoCompleteService>();
        var diagnostics = scope.ServiceProvider.GetRequiredService<IRolePlayDiagnosticsRepository>();
        var debugEvents = scope.ServiceProvider.GetRequiredService<RolePlayDebugEventService>();
        var autoSave = scope.ServiceProvider.GetRequiredService<IAutoSaveCoordinator>();

        var results = await RunCoreAsync(engine, autoComplete, recipe, runs, maxSteps, cancellationToken, autoSave).ConfigureAwait(false);

        var calls = host.Calls;
        var enriched = new List<LegacyRunResult>(results.Count);
        foreach (var result in results)
        {
            var transitions = await diagnostics.LoadTransitionEventsAsync(result.SessionId, 1000, cancellationToken).ConfigureAwait(false);
            var phaseSequence = transitions.Select(t => t.ToPhase.ToString()).ToList();
            if (phaseSequence.Count == 0)
            {
                var adaptiveState = await diagnostics.LoadAdaptiveStateAsync(result.SessionId, cancellationToken).ConfigureAwait(false);
                if (adaptiveState is not null)
                {
                    phaseSequence = [adaptiveState.CurrentPhase.ToString()];
                }
            }

            var events = await debugEvents.QuerySessionEventsAsync(result.SessionId, null, null, 2000, cancellationToken).ConfigureAwait(false);
            var debugEventCounts = events.GroupBy(e => e.EventKind).ToDictionary(g => g.Key, g => g.Count());

            enriched.Add(result with
            {
                Calls = calls,
                DebugEventCounts = debugEventCounts,
                PhaseSequence = phaseSequence,
            });
        }

        return enriched;
    }

    internal static async Task<IReadOnlyList<LegacyRunResult>> RunCoreAsync(
        IRolePlayEngineService engine,
        IRolePlayAutoCompleteService autoComplete,
        LegacyRecipe recipe,
        int runs,
        int maxSteps,
        CancellationToken cancellationToken,
        IAutoSaveCoordinator? autoSave = null)
    {
        var results = new List<LegacyRunResult>(runs);
        for (var runIndex = 1; runIndex <= runs; runIndex++)
        {
            var stopwatch = Stopwatch.StartNew();
            var session = await engine.CreateSessionAsync(recipe.ToRequest(), cancellationToken).ConfigureAwait(false);
            if (autoSave is not null)
            {
                await autoSave.FlushAsync(cancellationToken).ConfigureAwait(false);
            }
            var state = await autoComplete.RunAsync(
                session.Id,
                new AutoCompleteOptions { MaxTurns = maxSteps },
                cancellationToken).ConfigureAwait(false);
            stopwatch.Stop();

            var refreshed = await engine.GetSessionAsync(session.Id, cancellationToken).ConfigureAwait(false);
            results.Add(new LegacyRunResult(
                RunIndex: runIndex,
                SessionId: session.Id,
                StopReason: state.StopReason?.ToString() ?? "Unknown",
                Steps: state.CurrentTurn,
                Interactions: refreshed?.Interactions.Count ?? 0,
                DebugEventCounts: new Dictionary<string, int>(),
                PhaseSequence: [],
                Calls: [],
                DurationMs: stopwatch.ElapsedMilliseconds));
        }

        return results;
    }
}
