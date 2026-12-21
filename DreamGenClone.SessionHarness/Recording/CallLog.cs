using System.Runtime.CompilerServices;
using DreamGenClone.Domain.ModelManager;

namespace DreamGenClone.SessionHarness.Recording;

/// <summary>One recorded completion call. <see cref="Error"/> is non-null when the call threw.</summary>
internal sealed record RecordedCall(
    string CallId,
    string Role,
    string ModelIdentifier,
    string ProviderName,
    long DurationMs,
    int PromptChars,
    int ResponseChars,
    bool Streamed,
    string? Error,
    DateTimeOffset StartedUtc);

/// <summary>Thread-safe log of recorded calls. Producers append; consumers snapshot.</summary>
internal sealed class CallLog
{
    private readonly object _gate = new();
    private readonly List<RecordedCall> _calls = new();

    internal void Add(RecordedCall call)
    {
        lock (_gate)
        {
            _calls.Add(call);
        }
    }

    internal IReadOnlyList<RecordedCall> Snapshot()
    {
        lock (_gate)
        {
            return _calls.ToList();
        }
    }
}

/// <summary>
/// Shared tag store: maps a <see cref="ResolvedModel"/> instance to the AppFunction role that resolved it. Uses
/// instance identity (a <c>with</c>-copied record is a different instance and is reported "Unattributed").
/// </summary>
internal sealed class ResolvedModelRoles
{
    private readonly ConditionalWeakTable<ResolvedModel, string> _roles = new();

    internal void Tag(ResolvedModel model, string role) => _roles.AddOrUpdate(model, role);

    internal string RoleOf(ResolvedModel model) => _roles.TryGetValue(model, out var role) ? role : "Unattributed";
}
