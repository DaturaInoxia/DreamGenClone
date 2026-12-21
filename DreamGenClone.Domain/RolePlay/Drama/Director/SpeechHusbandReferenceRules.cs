using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-525 (2026-12-21, operator): the other man's husband-reference ladder. The other man may name and compare himself
/// to her husband (None, Mention, Compare, Claim); every other role has no husband referent on this axis — the wife's
/// husband reference stays the Compare/Claim bands of her cock-adoration ladder (D-512), the husband has no husband to
/// reference, and a background extra has no such ladder. A character definition is role-agnostic, so the role at the
/// moment of speech (or cast binding) decides the ceiling; a value above the ceiling is a named configuration failure,
/// never silently lowered.
/// </summary>
public static class SpeechHusbandReferenceRules
{
    /// <summary>The highest husband-reference band the role's ladder allows; only the other-man pool has one.</summary>
    public static SpeechHusbandReference CeilingForRole(string? role) =>
        DramaRoles.IsOtherMan(role?.Trim().ToLowerInvariant())
            ? SpeechProfile.OtherManHusbandReferenceCeiling
            : SpeechProfile.HusbandReferenceFloor;

    /// <summary>The role-relative ladder name used by the prompt and the errors.</summary>
    public static string LadderName(string? role) =>
        DramaRoles.IsOtherMan(role?.Trim().ToLowerInvariant())
            ? "husband-reference (None, Mention, Compare, Claim)"
            : "husband-reference (None only)";

    /// <summary>Fails by name when the profile's husband-reference band exceeds what the role's ladder allows.</summary>
    public static void Validate(string? role, SpeechHusbandReference band, string speaker)
    {
        if (!Enum.IsDefined(band))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Speaker '{speaker}' (role '{role}') has husband reference '{band}', which is not a husband-reference band.");
        }

        var ceiling = CeilingForRole(role);
        if (band > ceiling)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Speaker '{speaker}' (role '{role}') has husband reference '{band}', but the {LadderName(role)} ladder "
                + $"stops at '{ceiling}'. A character definition is role-agnostic: set the band for the role the character "
                + "plays, or lower it; no band is silently lowered.");
        }
    }
}
