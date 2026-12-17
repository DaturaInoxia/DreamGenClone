using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// MIGRATION-TIME authoring of the Slice 2 encounter exposure metadata. This is not a runtime reader: it converts the
/// legacy act rows (code/family/precondition clues) into the explicit, persisted <c>exposureTier</c> and
/// <c>publicContact</c> fields. Runtime reads those fields only, through <see cref="ActExposure"/>.
/// </summary>
public static class EncounterExposureMigration
{
    public static ContentPackEntry Author(ContentPackEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        if (!string.Equals(entry.Kind, CatalogKinds.Storylet, StringComparison.Ordinal))
        {
            return entry;
        }

        var payload = JsonSerializer.Deserialize<Storylet>(entry.PayloadJson, DramaJson.Options);
        if (payload is null || !ActExposure.IsEncounterAct(payload))
        {
            return entry;
        }

        if (payload.ExposureTier is not null && payload.PublicContact is not null)
        {
            return entry;
        }

        var authored = payload with
        {
            ExposureTier = TierFor(payload),
            PublicContact = ContactFor(payload),
        };

        return entry with { PayloadJson = MigrationCommon.Serialize(authored) };
    }

    private static ExposureTier TierFor(Storylet storylet)
    {
        var code = ActRungs.CodeOf(storylet);
        if (string.Equals(code, "2b", StringComparison.Ordinal))
        {
            return ExposureTier.Undressed;
        }

        if (string.Equals(code, "1g", StringComparison.Ordinal))
        {
            return ExposureTier.Cloth;
        }

        if (code is not null)
        {
            if (code.StartsWith('1'))
            {
                return ExposureTier.None;
            }

            // 2a bare skin, 2c the show-him answer, 2d breast, 2e bare grind, and every 3+ contact family.
            return ExposureTier.Bare;
        }

        return ActStaging.FamilyOf(storylet) is "manual" or "oral" or "grinding" or "penetrative"
            ? ExposureTier.Bare
            : ExposureTier.None;
    }

    private static PublicContact ContactFor(Storylet storylet)
    {
        // The legacy precondition is the authored requirement in prose: private-only (visible_alone with no cover),
        // cover/concealment-capable, or open. This is migration data; runtime never re-derives it.
        var preconditions = storylet.Preconditions;
        var cover = preconditions.Contains("cover", StringComparison.Ordinal)
            || preconditions.Contains("concealment", StringComparison.Ordinal)
            || storylet.Tags.Contains("theme:public-facade", StringComparer.Ordinal);
        if (cover)
        {
            return PublicContact.Covered;
        }

        if (preconditions.Contains("visible_alone", StringComparison.Ordinal))
        {
            return PublicContact.Private;
        }

        return PublicContact.Open;
    }
}
