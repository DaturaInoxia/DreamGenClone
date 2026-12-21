using DreamGenClone.Application.RolePlay;
using DreamGenClone.Domain.RolePlay;

namespace DreamGenClone.Web.Application.RolePlay;

/// <summary>
/// B-170 T-S2-42 / DATA-MODEL 9.3: the legacy implementation of <see cref="ISceneImageNarrativeContext"/>. It returns
/// exactly what the image handler read before the port existed — the session's persisted
/// <c>AdaptiveState.CurrentPhase</c> name — so legacy image prompts stay byte-identical.
/// </summary>
public sealed class LegacySceneImageNarrativeContext : ISceneImageNarrativeContext
{
    private readonly IRolePlayStateRepository _state;

    public LegacySceneImageNarrativeContext(IRolePlayStateRepository state)
    {
        _state = state;
    }

    public async Task<string> GetExplicitnessPhaseNameAsync(
        string sessionId,
        string interactionId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(interactionId);

        var state = await _state.LoadAdaptiveStateAsync(sessionId, cancellationToken);
        if (state is null)
        {
            // The image handler seeds a legacy session's AdaptiveState only when a persisted row exists; with no row the
            // session keeps AdaptiveScenarioState's own initial phase. Returning that same name is the unchanged behavior.
            return NarrativePhase.Opening.ToString();
        }

        return state.CurrentPhase.ToString();
    }
}
