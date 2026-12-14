namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-303 (2026-12-11): THE OPENING PREDICATE IS THE SCENE POSITION, NOT THE BEAT FAMILY. The page must continue the
/// previous page when the beat is inside an open scene at the place the previous page ended in; it must establish the
/// scene when the beat opens one, is the prologue, or cuts to a place with nobody carried over. An arrival (the beat's
/// own declared <c>move</c>/<c>move_to</c>) is on the continue side and stages the walk.
/// <para>
/// The old predicate was <c>IsEncounterAct</c> (tags <c>ladder</c>/<c>finish</c>, id <c>finishresolve.*</c>), which made a
/// non-act beat such as <c>discovery.near-catch</c> re-open a scene it was in the middle of (session <c>6dfc7865</c> steps
/// 11-12: the husband in the den doorway, then the page re-opened the den and put him outside a relocked door).
/// </para>
/// </summary>
public static class SceneOpeningPolicy
{
    /// <summary>
    /// True when this beat continues the previous page rather than establishing the scene. <paramref name="arrived"/> is
    /// true when the beat's own declared movement brought someone into <paramref name="sceneLocation"/>.
    /// </summary>
    public static bool ContinuesFromPreviousPage(
        SceneBrief? brief,
        bool isPrologue,
        string sceneLocation,
        string? previousSceneLocation,
        bool arrived)
        => brief is { } value
            && ContinuesFromPreviousPage(
                value.SceneOpen,
                value.SceneOpens,
                isPrologue,
                sceneLocation,
                previousSceneLocation,
                arrived);

    /// <summary>The predicate over its two scene-position flags (the pure form the tests and a replay read).</summary>
    public static bool ContinuesFromPreviousPage(
        bool sceneOpen,
        bool sceneOpens,
        bool isPrologue,
        string sceneLocation,
        string? previousSceneLocation,
        bool arrived)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sceneLocation);

        if (isPrologue || !sceneOpen || sceneOpens)
        {
            return false;
        }

        // A declared movement into the beat's place is a continuation that stages the walk (ContractBuilder.ArrivalClause),
        // never an "establish" trigger.
        if (arrived)
        {
            return true;
        }

        // The same place as the previous committed page. A null previous place (the first beat after a replay, or an
        // older journal) leaves the open scene as the only truth; a known different place is a cut and establishes.
        return previousSceneLocation is null
            || string.Equals(previousSceneLocation, sceneLocation, StringComparison.Ordinal);
    }
}
