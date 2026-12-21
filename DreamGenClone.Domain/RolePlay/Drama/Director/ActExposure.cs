using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// The one authored exposure reading for an encounter act. The tier is the act's clothing requirement (not a staging
/// guess); <see cref="RequiredCap"/> is null for <see cref="ExposureTier.None"/> and otherwise the existing
/// <see cref="ActStaging.ExposureOrder"/> index. Display rows are not encounter acts and have no reading.
/// </summary>
public sealed record ActExposureReading(
    ExposureTier Tier,
    PublicContact Contact,
    int? RequiredCap);

/// <summary>
/// ENCOUNTER EXPOSURE Slice 2: the single metadata reader. Runtime code that needs an act's exposure depth or public
/// contact calls this; it never derives either from intensity, ladder code, or act family. A missing metadata pair on
/// an encounter act is a named <c>DRAMA-CFG-002</c>; a non-encounter act (including every <c>display.*</c>) has no
/// exposure reading and is never gated by it.
/// </summary>
public static class ActExposure
{
    /// <summary>
    /// True for an encounter act: the ladder family or any storylet whose effects/check outcomes write an
    /// <c>intimacy-step</c> fact. This is a metadata-required classification, not a runtime depth inference.
    /// </summary>
    public static bool IsEncounterAct(Storylet storylet)
    {
        ArgumentNullException.ThrowIfNull(storylet);

        if (storylet.Tags.Contains("ladder", StringComparer.Ordinal))
        {
            return true;
        }

        foreach (var effect in storylet.Effects)
        {
            if (WritesIntimacyStep(effect))
            {
                return true;
            }
        }

        foreach (var check in storylet.Checks)
        {
            foreach (var outcome in check.Outcomes)
            {
                foreach (var effect in outcome.Effects)
                {
                    if (WritesIntimacyStep(effect))
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    /// <summary>
    /// The act's metadata, or null for a non-encounter row. Encounter acts without both fields fail loudly.
    /// </summary>
    public static ActExposureReading? For(StoryletEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return For(entry.Payload, entry.Id);
    }

    /// <summary>
    /// The metadata read for a payload with an explicit storylet id (the validator and migration paths have the id,
    /// while selected application rows carry it in their <see cref="StoryletEntry"/>).
    /// </summary>
    public static ActExposureReading? For(Storylet storylet, string storyletId)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        ArgumentException.ThrowIfNullOrWhiteSpace(storyletId);

        if (!IsEncounterAct(storylet))
        {
            return null;
        }

        if (storylet.ExposureTier is null || storylet.PublicContact is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Storylet '{storyletId}': encounter act is missing exposureTier/publicContact; the exposure metadata is "
                + "required and no runtime default is substituted.");
        }

        var tier = storylet.ExposureTier.Value;
        var contact = storylet.PublicContact.Value;
        int? requiredCap = null;
        if (tier != ExposureTier.None)
        {
            var name = TierName(tier);
            var index = -1;
            for (var i = 0; i < ActStaging.ExposureOrder.Count; i++)
            {
                if (string.Equals(ActStaging.ExposureOrder[i], name, StringComparison.Ordinal))
                {
                    index = i;
                    break;
                }
            }

            if (index < 0)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Storylet '{storyletId}': exposureTier '{name}' is not in ActStaging.ExposureOrder.");
            }

            requiredCap = index;
        }

        return new ActExposureReading(tier, contact, requiredCap);
    }

    public static string TierName(ExposureTier tier) => tier switch
    {
        ExposureTier.None => "none",
        ExposureTier.Cloth => "cloth",
        ExposureTier.Freed => "freed",
        ExposureTier.Bare => "bare",
        ExposureTier.Undressed => "undressed",
        _ => throw new DramaConfigurationException("DRAMA-CFG-002", $"Unknown exposureTier '{tier}'."),
    };

    private static bool WritesIntimacyStep(string effect)
        => effect.Contains("fact('intimacy-step'", StringComparison.Ordinal)
            || effect.Contains("fact(\"intimacy-step\"", StringComparison.Ordinal);
}
