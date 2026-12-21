using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// THE SITUATION MODEL (D-271, operator-ruled 2026-12-09): the SHAPE of the encounter. Four durations, and the
/// exposure follows from the duration - the quicker it is, the more it can be seen; the longer it lasts, the more it
/// must be hidden.
/// <list type="bullet">
/// <item><b>Quick</b> - seconds, seen/deniable: the touch, the flash, the grope under his nose (the facade scene).</item>
/// <item><b>Brief</b> - minutes, hidden: the quickie, the slip aside (the brief scene).</item>
/// <item><b>Long</b> - hours, hidden: the night (a private or open scene, no prior history with this man).</item>
/// <item><b>Extended</b> - days, life in between: the affair (a private/open scene with a man she has had before).</item>
/// </list>
/// <para>
/// The shape is derived PER BEAT from the scene the pair are already in (the D-142 kind) and the pair's history, so it
/// can change mid-encounter: a touch in the facade becomes the slip's brief becomes the night's long. It is state, not
/// a theme that owns the night - which is the whole point of the model: those are one relationship at different sizes.
/// </para>
/// </summary>
public enum SituationShape
{
    Quick,
    Brief,
    Long,
    Extended,
}

/// <summary>The shape derivation and the family exclusions it drives (D-271).</summary>
public static class SituationShapes
{
    /// <summary>The theme tag that marks an act as belonging to one shape (a shape-exclusive beat).</summary>
    public const string QuickFamily = "public-facade";

    public const string BriefFamily = "brief-disappearance";

    public const string ExtendedFamily = "affair";

    /// <summary>
    /// The shape this beat is in. <paramref name="actKind"/> is the D-142 scene kind (<c>facade</c>, <c>brief</c>,
    /// <c>private</c>, <c>open</c>) - the kind already decides the exposure; the pair's history decides long vs extended
    /// in a hidden scene. Null/unknown kind is treated as a hidden scene with no history.
    /// </summary>
    public static SituationShape Of(string? actKind, bool pairHadEachOtherBefore)
    {
        if (string.Equals(actKind, "facade", StringComparison.Ordinal))
        {
            return SituationShape.Quick;
        }

        if (string.Equals(actKind, "brief", StringComparison.Ordinal))
        {
            return SituationShape.Brief;
        }

        return pairHadEachOtherBefore ? SituationShape.Extended : SituationShape.Long;
    }

    /// <summary>
    /// The shape a storylet is EXCLUSIVE to, or null when the beat belongs to no shape (the ladder, the display, the
    /// guards, the world). The fling is deliberately NOT exclusive: "the first time with this man" is a history, not a
    /// duration, so its acts can play at any shape - their own gate is <c>not exists(lovers-before)</c>.
    /// </summary>
    public static SituationShape? ExclusiveShapeOf(string entryId, IReadOnlyList<string> tags)
    {
        ArgumentNullException.ThrowIfNull(entryId);
        ArgumentNullException.ThrowIfNull(tags);

        // The CONTENT FAMILY is the id prefix - the tag list mixes families (a brief act can carry the facade tag, a
        // display carries the exhibitionism modifier), so the id is the one reliable reading of which shape it belongs to.
        if (entryId.StartsWith("publicfacade.", StringComparison.Ordinal) || entryId.StartsWith("facade.", StringComparison.Ordinal))
        {
            return SituationShape.Quick;
        }

        if (entryId.StartsWith("brief.", StringComparison.Ordinal))
        {
            return SituationShape.Brief;
        }

        if (entryId.StartsWith("affair.", StringComparison.Ordinal))
        {
            return SituationShape.Extended;
        }

        // The fling is neutral: "the first time with this man" is a history, not a duration.
        foreach (var tag in tags)
        {
            if (!tag.StartsWith(ThemeTagPrefix, StringComparison.Ordinal))
            {
                continue;
            }

            var family = tag[ThemeTagPrefix.Length..];
            return family switch
            {
                QuickFamily => SituationShape.Quick,
                BriefFamily => SituationShape.Brief,
                ExtendedFamily => SituationShape.Extended,
                _ => null,
            };
        }

        return null;
    }

    /// <summary>
    /// D-274 (2026-12-09, the shape night): THE MOVES THAT CHANGE THE SHAPE ARE NOT SHAPE-EXCLUSIVE. The slip-away, the
    /// slip-aside and the composed returns are what move an encounter from quick to brief and back; excluding them because
    /// "this beat is still quick" would make the shape unreplaceable - the exact opposite of the model. A transition act
    /// is always a candidate.
    /// </summary>
    public static bool IsTransitionAct(string entryId)
    {
        ArgumentNullException.ThrowIfNull(entryId);

        return entryId.Contains("slip-away", StringComparison.Ordinal)
            || entryId.Contains("slip-aside", StringComparison.Ordinal)
            || entryId.Contains("return-composed", StringComparison.Ordinal)
            || entryId.Contains("composed-return", StringComparison.Ordinal);
    }
    private const string ThemeTagPrefix = "theme:";

    /// <summary>The name the journal prints for a shape.</summary>
    public static string Label(SituationShape shape) => shape switch
    {
        SituationShape.Quick => "quick",
        SituationShape.Brief => "brief",
        SituationShape.Long => "long",
        SituationShape.Extended => "extended",
        _ => throw new ArgumentOutOfRangeException(nameof(shape)),
    };
}
