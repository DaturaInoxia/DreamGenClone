using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Web.Application.RolePlay;

namespace DreamGenClone.Web.Application.RolePlay.Drama;

/// <summary>
/// D-135 section 3.2: resolves each cast member's wardrobe ONCE at session creation and pins it into the resolved setup
/// snapshot. The catalogue is the character's whole linked pool (the operator ruled the session chooses from all of the
/// character's garments, not one); the worn outfit is chosen at genesis acceptance, because the configured lean reads
/// values genesis only just sampled.
/// <para>
/// A character with no identity owner or no linked garment contributes an empty catalogue with a plain-language note —
/// the documented absence shown on the review screen. Nothing is invented here and no default garment is substituted;
/// the running scene's prose may dress a character who has nothing recorded (D-135 ruling Q3a), and the extraction
/// then records that garment like any other.
/// </para>
/// </summary>
public static class DramaWardrobeResolver
{
    /// <summary>Fills each cast member's wardrobe snapshot from the Asset Manager's character links.</summary>
    public static async Task<ScenarioSetup> ResolveCatalogueAsync(
        ScenarioSetup setup,
        ICharacterWardrobeReadinessResolver readiness,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(setup);
        ArgumentNullException.ThrowIfNull(readiness);

        var cast = new List<CastMember>(setup.Cast.Count);
        foreach (var member in setup.Cast)
        {
            var items = await readiness.TryResolveForOwnerAsync(member.AgentId, cancellationToken);
            if (items is null)
            {
                cast.Add(member with
                {
                    Wardrobe = new CastWardrobeSnapshot([], [], "No identity owner, so no linked wardrobe is available."),
                });
                continue;
            }

            var catalogue = new List<WardrobeGarmentDefinition>(items.Count);
            foreach (var item in items)
            {
                var hints = item.Asset.WardrobeHints;
                catalogue.Add(new WardrobeGarmentDefinition(
                    item.Asset.Id,
                    item.Asset.Name,
                    item.Asset.NarrativeDescription,
                    // An asset the operator never tagged authors no hints; the mask's empty value is that absence.
                    hints.HasValue ? hints.Value : WardrobeGarmentHint.None,
                    item.IsBindable));
            }

            cast.Add(member with
            {
                Wardrobe = new CastWardrobeSnapshot(
                    catalogue,
                    [],
                    catalogue.Count == 0
                        ? "No garments are linked to this character's wardrobe; the scene's prose dresses them and the state records what the prose shows."
                        : null),
            });
        }

        return setup with { Cast = cast };
    }
}
