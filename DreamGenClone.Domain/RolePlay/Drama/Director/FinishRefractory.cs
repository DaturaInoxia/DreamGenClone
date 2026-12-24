using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-158 (2026-12-01, operator ruling (c)) / D-527 Phase 4: how many BEATS must pass after HIS finish before an
/// encounter may start again. The parameters (<c>refractoryBase</c>, <c>refractoryRecoverySlope</c>,
/// <c>refractoryMinBeats</c>, <c>refractoryMaxBeats</c>) are persisted in <c>EngineSettings.finish</c> with no code
/// defaults.
/// </summary>
public static class FinishRefractory
{
    /// <summary>The beat window after a finish for a man with this <c>sex.recovery</c> reading.</summary>
    public static decimal BeatsOf(decimal recovery, FinishSettings settings)
    {
        if (settings is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "EngineSettings.finish is required to compute the post-finish refractory window; there is no code default.");
        }

        var baseBeats = settings.RequireRefractoryBase();
        var slope = settings.RequireRefractoryRecoverySlope();
        var minBeats = settings.RequireRefractoryMinBeats();
        var maxBeats = settings.RequireRefractoryMaxBeats();
        var raw = baseBeats - (slope * recovery);
        if (raw < minBeats)
        {
            return minBeats;
        }

        if (raw > maxBeats)
        {
            return maxBeats;
        }

        return raw;
    }
}
