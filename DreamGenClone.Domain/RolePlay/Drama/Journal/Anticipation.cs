using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>
/// D-301 (2026-12-10): THE SKIPPED PASSAGE IS HER WAITING. The deferred appointment's declared skip is a passage of story
/// time with no page; the ordinary drift cools the skipped hours (a five-hour wait is about -10 arousal), which is the
/// opposite of anticipation. This pass runs at the commit of the skip beat and gives the passage back to her state:
/// <c>need.climax</c> and <c>affect.tension</c> rise with the skipped hours, and <c>affect.arousal</c> rises by the same
/// rate the decay took, so the wait holds her where the social window left her instead of cooling her. It is one pass, on
/// the skip beat only; the normal drift still governs the ordinary beats.
/// </summary>
public static class Anticipation
{
    /// <summary>Climax need added per skipped story-hour.</summary>
    public const decimal ClimaxPerHour = 1m;

    /// <summary>Tension added per skipped story-hour (the waiting is charged, not eased).</summary>
    public const decimal TensionPerHour = 1m;

    /// <summary>Arousal added per skipped story-hour: it offsets the ordinary decay (-2/hour) and holds her.</summary>
    public const decimal ArousalPerHour = 2m;

    /// <summary>The dimension updates the skipped passage adds to her, or none when this beat is not a declared skip.</summary>
    public static IReadOnlyList<DimensionUpdate> Apply(StepPlan plan, DramaState state)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(state);

        if (plan.Time is not { Source: TimeSource.Skip, SkipMinutes: > 0 } time)
        {
            return [];
        }

        if (!plan.RoleBindings.TryGetValue("wife", out var wifeId)
            || string.IsNullOrWhiteSpace(wifeId)
            || !state.Agents.TryGetValue(wifeId, out var wife))
        {
            return [];
        }

        var hours = time.SkipMinutes / 60m;
        var updates = new List<DimensionUpdate>(3);
        Add(updates, wifeId, wife, "need.climax", ClimaxPerHour * hours);
        Add(updates, wifeId, wife, "affect.tension", TensionPerHour * hours);
        Add(updates, wifeId, wife, "affect.arousal", ArousalPerHour * hours);
        return updates;
    }

    /// <summary>One clamped, registry-rounded addition, emitted only when it changes the value.</summary>
    private static void Add(
        List<DimensionUpdate> updates,
        string wifeId,
        AgentRuntime wife,
        string dimension,
        decimal delta)
    {
        if (delta == 0m)
        {
            return;
        }

        var path = $"agent.{wifeId}.{dimension}";
        var spec = DeltaPaths.Spec(DeltaPaths.Parse(path));
        var before = wife.Dims.TryGetValue(dimension, out var value) ? value : spec.Min;
        var rounded = decimal.Round(before + delta, spec.Precision, MidpointRounding.AwayFromZero);
        var after = rounded < spec.Min ? spec.Min : rounded > spec.Max ? spec.Max : rounded;
        if (after != before)
        {
            updates.Add(new DimensionUpdate(path, before, after));
        }
    }
}
