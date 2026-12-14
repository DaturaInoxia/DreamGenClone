namespace DreamGenClone.Application.RolePlay;

/// <summary>
/// D-135 section 3.7: one article the session's wardrobe state records for a character, as the production studio's beat
/// analysis needs it. <see cref="State"/> is the wear state (<c>Worn</c>, <c>Adjusted</c>, <c>Removed</c>,
/// <c>ChangedOver</c>); <see cref="Description"/> is the wardrobe item's authored RP prose when the garment comes from the
/// character's linked wardrobe.
/// </summary>
public sealed record SceneImageWardrobeArticle(
    string Article,
    string Garment,
    string? Detail,
    string State,
    string? Description);

/// <summary>D-135 section 3.7: one character's recorded state of dress at a projected interaction's step.</summary>
public sealed record SceneImageWardrobeState(
    string CharacterId,
    string CharacterName,
    IReadOnlyList<SceneImageWardrobeArticle> Articles);

/// <summary>
/// D-135 section 3.7: the engine-neutral port the scene-image pipeline reads clothing from — the mirror of
/// <see cref="ISceneImageNarrativeContext"/>. The Drama implementation folds the session's garment facts at the
/// interaction's step; the legacy implementation reports that it does not track a wardrobe (null), which leaves the
/// legacy beat analysis byte-identical to its pre-D-135 behaviour.
/// </summary>
public interface ISceneImageWardrobeContext
{
    /// <summary>
    /// The recorded state of dress per principal character at the interaction's step, or <c>null</c> when the engine does
    /// not track a wardrobe for this session (the documented legacy behaviour). An empty article list for a character is
    /// the documented absence of a recorded outfit — the studio must not invent one.
    /// </summary>
    Task<IReadOnlyList<SceneImageWardrobeState>?> GetWornStateAsync(
        string sessionId,
        string interactionId,
        CancellationToken cancellationToken = default);
}
