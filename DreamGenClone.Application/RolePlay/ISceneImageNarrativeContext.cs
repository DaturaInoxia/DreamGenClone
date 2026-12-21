using DreamGenClone.Domain.RolePlay;

namespace DreamGenClone.Application.RolePlay;

/// <summary>
/// B-170 DATA-MODEL 9.3 (E12): the engine-neutral explicitness input the scene-image prompt builders read. Legacy
/// sessions answer from <c>AdaptiveState.CurrentPhase</c>; Drama sessions answer from the committed step's
/// <c>IntensityRung.imageNarrativePhase</c>. The returned value is a phase NAME because Drama code must never reference
/// the legacy <see cref="NarrativePhase"/> enum (I-10).
/// </summary>
public interface ISceneImageNarrativeContext
{
    /// <summary>
    /// The explicitness phase name for the image prompt generated from <paramref name="interactionId"/>. The caller parses
    /// the name into the legacy enum; an invalid or missing name fails with a diagnostic naming the session, the
    /// interaction, and the value.
    /// </summary>
    Task<string> GetExplicitnessPhaseNameAsync(
        string sessionId,
        string interactionId,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// The one name check shared by both implementations. It accepts exactly the legacy enum's declared names (the form the
/// legacy handler parses); a numeric string or a different casing is not a phase name.
/// </summary>
public static class SceneImageNarrativePhaseNames
{
    public static bool IsDeclaredName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return false;
        }

        if (!Enum.TryParse<NarrativePhase>(name, ignoreCase: false, out var phase))
        {
            return false;
        }

        if (!Enum.IsDefined(phase))
        {
            return false;
        }

        return string.Equals(phase.ToString(), name, StringComparison.Ordinal);
    }
}
