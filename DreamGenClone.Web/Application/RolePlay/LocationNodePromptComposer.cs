using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.StoryAnalysis;

namespace DreamGenClone.Web.Application.RolePlay;

/// <summary>
/// Composes the location text elements a consumer reads (B-168): the world's ambient environment, the current node's
/// place, and — only for a voyeur-path character — the hidden-vantage text.
/// </summary>
/// <remarks>
/// <para>
/// Pure and deterministic, so the RP prompt pipeline and the image pipeline call ONE function rather than growing two
/// drifting reads of the same location. That is the property the operator asked for: the RP Session describes the same
/// place the image prompt renders.
/// </para>
///
/// <para>
/// <b>The world is a separate element, never a prefix.</b> The world's text/prompt is emitted beside the node's, not
/// concatenated into its prose (D10). A room that departs from the world says so in its own text; the world element
/// remains the surrounding area.
/// </para>
/// </remarks>
public static class LocationNodePromptComposer
{
    /// <summary>The world's shared environment — always emitted beside any node. Empty when the world has no text.</summary>
    public static string WorldAmbient(SceneAsset? world) => Clean(world?.NarrativeDescription);

    /// <summary>
    /// The current node's own place text. Empty for the world node itself: its text IS the ambient element, and
    /// emitting it twice would say the same thing in two registers.
    /// </summary>
    public static string NodePlace(SceneAsset? node)
        => node?.LocationNodeKind == LocationNodeKind.World
            ? string.Empty
            : Clean(node?.NarrativeDescription);

    /// <summary>
    /// The hidden-vantage narrative, or empty when the node declares none OR the character is not on the voyeur path.
    /// This is the gate that keeps the voyeur text out of a scene where it does not make sense.
    /// </summary>
    public static string VoyeurText(SceneAsset? node, bool isVoyeurPath)
        => isVoyeurPath ? Clean(node?.VoyeurNarrativeDescription) : string.Empty;

    /// <summary>
    /// The Krea-compatible image prompt: the world's environment clause + the node's brief, and optionally the
    /// hidden-vantage brief. Blank entries are dropped; an identical world/node text is emitted once.
    /// </summary>
    public static string ImagePrompt(SceneAsset? world, SceneAsset? node, bool includeVoyeur = false)
    {
        var parts = new List<string>();

        var ambient = Clean(world?.Prompt);
        var place = Clean(node?.Prompt);
        if (ambient.Length > 0)
        {
            parts.Add(ambient);
        }

        if (place.Length > 0 && !string.Equals(place, ambient, StringComparison.Ordinal))
        {
            parts.Add(place);
        }

        if (includeVoyeur)
        {
            var voyeur = Clean(node?.VoyeurImagePrompt);
            if (voyeur.Length > 0)
            {
                parts.Add(voyeur);
            }
        }

        return string.Join("\n\n", parts);
    }

    /// <summary>
    /// Whether a character is on the voyeur path (D11): the explicit <see cref="CharacterProfile.HiddenVoyeur"/> flag,
    /// OR an <c>Voyeurism</c> encounter dimension above 45. The RP path and the Drama
    /// <c>DramaCastVoyeurResolver</c> both use this rule; Drama resolves it once at session creation and snapshots it
    /// as <c>CastMember.Voyeur</c>.
    /// </summary>
    public static bool IsVoyeurPath(CharacterProfile? profile)
    {
        if (profile is null)
        {
            return false;
        }

        if (profile.HiddenVoyeur)
        {
            return true;
        }

        // Look up case-insensitively rather than relying on the dictionary's comparer: a deserialized profile replaces
        // the collection, and System.Text.Json does not carry the OrdinalIgnoreCase comparer across that.
        foreach (var entry in profile.EncounterStats)
        {
            if (string.Equals(entry.Key, "Voyeurism", StringComparison.OrdinalIgnoreCase))
            {
                return entry.Value > 45;
            }
        }

        return false;
    }

    private static string Clean(string? value)
        => string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
}
