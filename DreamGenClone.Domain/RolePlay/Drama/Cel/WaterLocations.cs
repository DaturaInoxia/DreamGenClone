namespace DreamGenClone.Domain.RolePlay.Drama.Cel;

/// <summary>
/// D-475 (2026-12-19): which scenario locations are water. A clothed touch in the hot tub/pool/bath is not a clothed
/// touch the model can write consistently; the act is gated by <c>not location(wife).water</c>. The location id is the
/// only stable signal the scenario setup exposes (the CEL location member previously carried privacy only).
/// </summary>
public static class WaterLocations
{
    public static bool IsWater(string? locationId)
    {
        if (string.IsNullOrWhiteSpace(locationId))
        {
            return false;
        }

        return locationId.Contains("hot-tub", StringComparison.OrdinalIgnoreCase)
            || locationId.Contains("hot_tub", StringComparison.OrdinalIgnoreCase)
            || locationId.Contains("hot tub", StringComparison.OrdinalIgnoreCase)
            || locationId.Contains("pool", StringComparison.OrdinalIgnoreCase)
            || locationId.Contains("bath", StringComparison.OrdinalIgnoreCase);
    }
}
