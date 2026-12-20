namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-303 (2026-12-11): THE OPENING PREDICATE IS THE SCENE POSITION, NOT THE BEAT FAMILY. The page continues the
/// previous page at the place the previous page ended in; it establishes when the beat opens a new scene, is the
/// prologue, or cuts to a place with nobody carried over. An arrival (the beat's own declared
/// <c>move</c>/<c>move_to</c>) is on the continue side and stages the walk.
/// <para>
/// D-433 (2026-12-17, session <c>342075a9</c> step 8): the open/closed encounter scene is not the handoff gate. A
/// <c>conceal.watcher.take.reluctant</c> transition at the same place is still the same page even though its encounter
/// frame is closed (<c>sceneOpen:false</c>); keying the handoff on <c>SceneOpen</c> produced no <c>CONTINUE FROM HERE</c>
/// and the writer restarted with Ken rising from the couch. The encounter-frame clauses keep reading
/// <see cref="SceneBrief.SceneOpen"/>; only the page-continuation predicate drops it.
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
                value.SceneOpens,
                isPrologue,
                sceneLocation,
                previousSceneLocation,
                arrived);

    /// <summary>The predicate over its scene-position flag (the pure form the tests and a replay read).</summary>
    public static bool ContinuesFromPreviousPage(
        bool sceneOpens,
        bool isPrologue,
        string sceneLocation,
        string? previousSceneLocation,
        bool arrived)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sceneLocation);

        if (isPrologue || sceneOpens)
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
        // older journal) leaves continuation as the only truth; a known different place is a cut and establishes.
        return previousSceneLocation is null
            || string.Equals(previousSceneLocation, sceneLocation, StringComparison.Ordinal);
    }
}
