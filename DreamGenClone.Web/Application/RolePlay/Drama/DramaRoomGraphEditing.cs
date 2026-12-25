using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Web.Application.RolePlay.Drama;

/// <summary>
/// B-200: the pure parse/serialize/validate helpers for the Location Studio room-graph editor. One owner of the
/// stored-JSON shape: the columns hold compact camelCase JSON arrays of the domain records, written with the shared
/// canonical <see cref="DramaJson.Options"/>, so a UI-authored row and a DbQuery-applier row are byte-comparable for
/// the same data. Validation is the ONE rule set — <see cref="PayloadSchemaValidator.ValidateRoomGraph"/> over a
/// probe built from the three lists — never a second implementation.
/// </summary>
public static class DramaRoomGraphEditing
{
    /// <summary>
    /// Reads one stored room-graph column. Null or blank stays null — "not authored". An authored empty array is a
    /// real value (<c>[]</c>); malformed JSON is a named error, never a silently empty list. Reading is
    /// case-insensitive, like the projector's <c>RoomGraphJsonOptions</c>.
    /// </summary>
    public static bool Parse<T>(
        string? json,
        string field,
        out IReadOnlyList<T>? values,
        out string? error)
        where T : class
    {
        values = null;
        error = null;
        if (string.IsNullOrWhiteSpace(json))
        {
            return true;
        }

        try
        {
            values = JsonSerializer.Deserialize<List<T>>(json, ReadOptions);
            return true;
        }
        catch (JsonException exception)
        {
            error = $"The stored {field} is JSON the editor cannot read: {exception.Message}";
            return false;
        }
    }

    /// <summary>
    /// Writes one room-graph part as the canonical stored JSON: null stays null ("not authored"); a list — including
    /// an empty one — serializes to compact camelCase with the shared Drama options.
    /// </summary>
    public static string? Serialize<T>(IReadOnlyList<T>? values)
        where T : class
        => values is null ? null : JsonSerializer.Serialize(values, DramaJson.Options);

    /// <summary>
    /// Validates the three lists with the shared room-graph rule set: all-three-or-none, unique ids across cover zones
    /// and vantages, the <see cref="Domain.RolePlay.Drama.Director.RoomGraph"/> vocabularies (ordinal), sightline
    /// endpoints, one row per <c>(From, To)</c>, <c>BlockedBy</c> cover-zone-only, and a positive authored capacity.
    /// A valid graph returns without throwing; every failure is a named <see cref="DramaConfigurationException"/>.
    /// </summary>
    public static void Validate(
        string prefix,
        IReadOnlyList<CoverZone>? coverZones,
        IReadOnlyList<Vantage>? vantages,
        IReadOnlyList<Sightline>? sightlines,
        Func<string, string, DramaConfigurationException> invalid)
    {
        ArgumentNullException.ThrowIfNull(prefix);
        ArgumentNullException.ThrowIfNull(invalid);

        var probe = new LocationDefinition(
            prefix,
            prefix,
            null,
            0m,
            [],
            prefix,
            Surfaces: ["floor"],
            UndressLimit: "none",
            Facilities: [],
            Sound: "quiet",
            WalkIn: true,
            Opportunity: "brief",
            OwnerRole: "shared",
            CoverZones: coverZones,
            Vantages: vantages,
            Sightlines: sightlines);
        PayloadSchemaValidator.ValidateRoomGraph(prefix, probe, invalid);
    }

    private static readonly JsonSerializerOptions ReadOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };
}