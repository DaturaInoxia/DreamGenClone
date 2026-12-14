using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.World;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>
/// D-309 (2026-12-10): EVERY JUMP IS VISIBLE. TIME-SYSTEM-DESIGN section 2.3/4.2: a beat that spans more than its band must
/// say so - a <c>time-jump</c> fact and a cue on the page, never silently. The plan already records the elapsed, the band
/// and the source (<see cref="BeatTime"/>); this fold turns a declared skip/montage/clamp or an over-band draw into the
/// state fact, so the arcs and a query can see the jump without parsing the plan.
/// </summary>
public static class TimeJump
{
    /// <summary>The state fact that marks an elapsed past the scene band.</summary>
    public const string FactType = "time-jump";

    /// <summary>The jump a committed plan records, or none when the beat stayed inside its band.</summary>
    public static IReadOnlyList<ExtractedFact> Fold(StepPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);

        if (plan.Time is not { } time)
        {
            return [];
        }

        var reason = time.Source switch
        {
            TimeSource.Skip => "skip",
            TimeSource.Montage => "montage",
            TimeSource.Clamped => "clamped",
            // A draw/prose/midpoint is normally inside its band; if a caller hands one over the band, it is still a jump.
            TimeSource.Draw or TimeSource.Prose or TimeSource.Midpoint when time.ElapsedMinutes > time.BandMax => "over-band",
            _ => null,
        };
        if (reason is null)
        {
            return [];
        }

        if (!plan.RoleBindings.TryGetValue("wife", out var wife)
            || !plan.RoleBindings.TryGetValue("other", out var other)
            || string.IsNullOrWhiteSpace(wife)
            || string.IsNullOrWhiteSpace(other))
        {
            return [];
        }

        var args = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["a"] = wife,
            ["b"] = other,
            ["minutes"] = (decimal)time.ElapsedMinutes,
            ["band"] = time.BandMin.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + "-"
                + time.BandMax.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["reason"] = reason,
        };
        return
        [
            new ExtractedFact(
                wife,
                FactType,
                FactProvenance.Engine,
                "Public",
                null,
                args,
                1.0m,
                "the clock jumped past the scene band"),
        ];
    }
}
