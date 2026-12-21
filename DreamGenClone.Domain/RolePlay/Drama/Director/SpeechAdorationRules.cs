using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-512 (2026-12-20): the role-relative adoration ladder. The wife has the five-band cock-adoration ladder (None,
/// Praise, Adore, Compare, Claim); the other man and the husband have the three-band pussy-adoration ladder (None,
/// Praise, Adore). A character definition is role-agnostic, so the role at the moment of speech (or cast binding) decides
/// the ceiling; a value above the role's ceiling is a named configuration failure, never silently lowered.
/// </summary>
public static class SpeechAdorationRules
{
    /// <summary>The highest adoration band the role's ladder allows; null sex (a background extra) allows only None.</summary>
    public static SpeechAdoration CeilingForRole(string? role) => DramaRoles.SexOf(role) switch
    {
        false => SpeechProfile.WifeAdorationCeiling,
        true => SpeechProfile.PussyAdorationCeiling,
        _ => SpeechProfile.AdorationFloor,
    };

    /// <summary>The role-relative ladder name used by the prompt and the errors.</summary>
    public static string LadderName(string? role) => DramaRoles.SexOf(role) switch
    {
        false => "cock-adoration (None, Praise, Adore, Compare, Claim)",
        true => "pussy-adoration (None, Praise, Adore)",
        _ => "adoration (None only)",
    };

    /// <summary>Fails by name when the profile's adoration band exceeds what the role's ladder allows (no silent clamp).</summary>
    public static void Validate(string? role, SpeechAdoration band, string speaker)
    {
        if (!Enum.IsDefined(band))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Speaker '{speaker}' (role '{role}') has speech adoration '{band}', which is not an adoration band.");
        }

        var ceiling = CeilingForRole(role);
        if (band > ceiling)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Speaker '{speaker}' (role '{role}') has speech adoration '{band}', but the {LadderName(role)} ladder stops at "
                + $"'{ceiling}'. A character definition is role-agnostic: set the band for the role the character plays, or "
                + "lower it; no band is silently lowered.");
        }
    }
}
