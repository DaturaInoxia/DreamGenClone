using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>
/// THE CLOSE IS OBSERVED, NOT ASSUMED (D-034/D-029, 2026-11-27).
/// <para>
/// The audit's scene-boundary defect: "beat 16's close escalates (skirt down, the line … was behind her now), the facts
/// record <c>a kiss</c>, and beat 17 opens with her dressed in the hall". The close is a reader-facing paragraph written
/// AFTER the beat's facts are decided, and until now nothing read it: the close prompt says "this is the SAME room and
/// the SAME moment as the scene: do not relocate the close", and no check ever asked whether it did.
/// </para>
/// <para>
/// This is the deterministic half of the plan's second option ("the close is forbidden from escalating"): the close may
/// not INTRODUCE a place the scene never mentioned. That is the narrow, low-noise shape — prose that touches the kitchen
/// because someone came from it keeps working, while a close that stages the moment somewhere else is named. It is a
/// DEVIATION, never a failure: the close is prose and the plan's facts are what state the place, so the record is what
/// the operator was missing, not the step.
/// </para>
/// </summary>
public static class CloseRelocation
{
    /// <summary>The code the named deviation carries.</summary>
    public const string Code = "DRAMA-STG-021";

    /// <summary>
    /// The place the close moved the moment to, or null when it stayed where the beat is. A location matches when its
    /// label appears as a whole word; the beat's own place is exempt (naming the room you are in is not a relocation),
    /// and a label the SCENE already used is exempt too (the close is responding to the page, not inventing a place).
    /// </summary>
    public static LocationDefinition? Detect(
        string? closeText,
        string? sceneText,
        string sceneLocationId,
        IReadOnlyList<LocationDefinition>? locations)
    {
        if (string.IsNullOrWhiteSpace(closeText) || locations is null || locations.Count == 0)
        {
            return null;
        }

        foreach (var location in locations)
        {
            if (string.IsNullOrWhiteSpace(location.Label)
                || string.Equals(location.Id, sceneLocationId, StringComparison.Ordinal))
            {
                continue;
            }

            if (!Names(closeText, location.Label))
            {
                continue;
            }

            // The scene already used it: the close is echoing the page, which is what it is for.
            if (!string.IsNullOrWhiteSpace(sceneText) && Names(sceneText, location.Label))
            {
                continue;
            }

            return location;
        }

        return null;
    }

    /// <summary>The code the SCENE-relocation deviation carries.</summary>
    public const string SceneCode = "DRAMA-STG-022";

    /// <summary>
    /// D-029 (2026-11-28): the scene staged the beat somewhere the plan did not record. The audit read
    /// "the prose relocates the scene (living-room to garden) while the plan keeps the original place" and the engine said
    /// nothing, so the next beat placed everyone from a stale map.
    /// <para>
    /// The rule is deliberately stricter than the close one, because the scene is the beat: it fires only when the page
    /// names a declared place other than the beat&#39;s AND never names the beat&#39;s own place. A scene in the living room that
    /// mentions the kitchen because someone came out of it names the living room too, or it names neither — and an
    /// unnamed place is not evidence of a move.
    /// </para>
    /// </summary>
    public static LocationDefinition? DetectScene(
        string? sceneText,
        string sceneLocationId,
        IReadOnlyList<LocationDefinition>? locations)
    {
        if (string.IsNullOrWhiteSpace(sceneText) || locations is null || locations.Count == 0)
        {
            return null;
        }

        LocationDefinition? own = null;
        foreach (var location in locations)
        {
            if (string.Equals(location.Id, sceneLocationId, StringComparison.Ordinal))
            {
                own = location;
                break;
            }
        }

        if (own is not null && Named(sceneText, own))
        {
            return null;
        }

        // WHERE the scene opens, not where it mentions. A measured 3-beat night produced two "relocations" that were a
        // kitchen mentioned in passing on a beat staged in the hallway and in the living room. The audit case is different:
        // the prose OPENED somewhere else. The writer is told to "open the scene by establishing, in one clause, who is
        // present and where they are", so the opening window is where a real move shows up, and reading only that window
        // keeps the record meaningful.
        var opening = sceneText.Length <= OpeningWindowChars
            ? sceneText
            : sceneText[..OpeningWindowChars];

        foreach (var location in locations)
        {
            if (string.IsNullOrWhiteSpace(location.Label)
                || string.Equals(location.Id, sceneLocationId, StringComparison.Ordinal))
            {
                continue;
            }

            if (Named(opening, location))
            {
                return location;
            }
        }

        return null;
    }

    /// <summary>
    /// How much of the scene counts as its OPENING for the relocation rule: the first two sentences or so. Long enough to
    /// cover an establishing clause, short enough that a later mention is not a move.
    /// </summary>
    internal const int OpeningWindowChars = 220;

    /// <summary>The named deviation a scene that moved the beat journals.</summary>
    public static string SceneEvidence(LocationDefinition other, string sceneLocationId, string? sceneText)
        => $"{SceneCode} sceneRelocation: the scene names {other.Label} ({other.Id}) and never names the beat place "
            + $"({sceneLocationId}), so the page staged the beat somewhere the plan did not record. The plan keeps its own "
            + $"place and the next beat is placed from it; this deviation is the record that the map and the page disagree "
            + $"(scene: \"{Excerpt(sceneText)}\").";

    /// <summary>The named deviation the orchestrator journals when a close relocates the moment.</summary>
    public static string Evidence(LocationDefinition other, string sceneLocationId, string? closeText)
    {
        ArgumentNullException.ThrowIfNull(other);
        return $"{Code} closeRelocation: the close stages the moment in '{other.Label}' ({other.Id}) while the beat is in "
            + $"'{sceneLocationId}', and neither the scene nor the plan put anyone there. The plan's facts stand - the "
            + "state records the beat's own place - and this deviation is the record that the closing paragraph moved the "
            + $"reader somewhere else (close: \"{Excerpt(closeText)}\").";
    }

    /// <summary>
    /// Whether the page names this place, by its authored LABEL or by its ID read as words. The ID alias is not a
    /// convenience: a measured night (2026-11-28, session <c>130e4204</c>) fired four scene relocations that were all
    /// mentions, and the first one was decisive — the prose said "he crossed the living room", which names exactly where the
    /// beat was, while the authored label is "Living and Dining Room" and matched nothing. The prose writes the id as words
    /// (<c>living-room</c> to "living room", <c>hot-tub</c> to "hot tub"), so the id is the alias the reader actually meets.
    /// </summary>
    private static bool Named(string text, LocationDefinition location)
    {
        if (!string.IsNullOrWhiteSpace(location.Label) && Names(text, location.Label))
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(location.Id))
        {
            return false;
        }

        var alias = location.Id.Replace('-', ' ');
        return !string.Equals(alias, location.Label, StringComparison.OrdinalIgnoreCase) && Names(text, alias);
    }

    private static bool Names(string text, string label)
    {
        var index = 0;
        while ((index = text.IndexOf(label, index, StringComparison.OrdinalIgnoreCase)) >= 0)
        {
            var beforeOk = index == 0 || !char.IsLetterOrDigit(text[index - 1]);
            var afterIndex = index + label.Length;
            var afterOk = afterIndex >= text.Length || !char.IsLetterOrDigit(text[afterIndex]);
            if (beforeOk && afterOk)
            {
                return true;
            }

            index += label.Length;
        }

        return false;
    }

    private static string Excerpt(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var flat = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return flat.Length <= 160 ? flat : flat[..157] + "...";
    }
}
