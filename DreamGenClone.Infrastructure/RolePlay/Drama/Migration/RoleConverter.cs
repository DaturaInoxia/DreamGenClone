using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// CP-1 (D): migrates legacy <c>RoleDefinitions</c> rows into <c>RoleDefinition</c> entries. CONTENT-S2 section 3.13:
/// the deterministic part is the ids and descriptions; agenda tags and dimension ranges are produced by the G step
/// (B-193 sections 7.1 and 10), so this converter emits them empty. Deterministic: same rows -> byte-identical payload JSON.
/// </summary>
public static class RoleConverter
{
    // Legacy RoleDefinitions.Name -> Drama roleId (CONTENT-S2 3.13). The legacy seed names are Wife, Husband, OtherMan,
    // Background Characters (see CharacterRoleCatalog); the operator-editable table also carries the aliases
    // CharacterRoleCatalog.Normalize accepts ("The Other Man", "Other Man", "The Guy", "Bull", "Female Lead", ...).
    private static readonly IReadOnlyDictionary<string, string> RoleIdByName =
        new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Wife"] = "role.wife",
            ["Female Lead"] = "role.wife",
            ["Husband"] = "role.husband",
            ["Male Lead"] = "role.husband",
            ["OtherMan"] = "role.other-man",
            ["The Other Man"] = "role.other-man",
            ["Other Man"] = "role.other-man",
            ["The Other Guy"] = "role.other-man",
            ["Bull"] = "role.other-man",
            ["Background Characters"] = "role.background",
            ["Background Character"] = "role.background",
            ["Background"] = "role.background",
            ["Extra"] = "role.background",
            ["Extras"] = "role.background",
            ["NPC"] = "role.background",
            ["NPCs"] = "role.background",
        };

    public static async Task<IReadOnlyList<ContentPackEntry>> ConvertAsync(SqliteConnection connection, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(connection);

        var rows = await LoadAsync(connection, ct).ConfigureAwait(false);
        var entries = new List<ContentPackEntry>(rows.Count);
        foreach (var row in rows)
        {
            entries.Add(ConvertRow(row));
        }

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    private sealed record RoleRow(string Id, string Name, string Description);

    private static async Task<List<RoleRow>> LoadAsync(SqliteConnection connection, CancellationToken ct)
    {
        var rows = new List<RoleRow>();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, Name, Description FROM RoleDefinitions ORDER BY Name";
        await using var reader = await command.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await reader.ReadAsync(ct).ConfigureAwait(false))
        {
            rows.Add(new RoleRow(reader.GetString(0), reader.GetString(1), reader.GetString(2)));
        }

        return rows;
    }

    // B-193 DESIGN-SPEC section 10: the per-role agendas (non-transgression first). The preset layers and the role-wide
    // dimension ranges are a character/preset concern with no per-role source in B-193, so they stay empty here; the
    // V-012 coverage rule only reads the agenda lists.
    private sealed record RoleAgendas(IReadOnlyList<string> NonTransgression, IReadOnlyList<string> Transgression);

    private static readonly IReadOnlyDictionary<string, RoleAgendas> AgendasByRoleId =
        new SortedDictionary<string, RoleAgendas>(StringComparer.Ordinal)
        {
            ["role.wife"] = new(
                ["agenda:socialize", "agenda:couple-time", "agenda:keep-distance", "agenda:look-after-self"],
                ["agenda:attention-seeking", "agenda:conceal", "agenda:confess"]),
            ["role.husband"] = new(
                ["agenda:socialize", "agenda:games", "agenda:couple-time", "agenda:drink"],
                ["agenda:watchful", "agenda:confront", "agenda:encourage"]),
            ["role.other-man"] = new(
                ["agenda:socialize", "agenda:befriend"],
                ["agenda:pursue", "agenda:opportunity", "agenda:brag", "agenda:more-time", "agenda:claim", "agenda:back-off"]),
            ["role.background"] = new(
                ["agenda:host", "agenda:socialize", "agenda:games", "agenda:gossip", "agenda:retire"],
                []),
        };

    // The CEL binding name for each catalog role entry. The entry id keeps the CONTENT-S2 3.13 spelling
    // (`role.other-man`), while the RoleDefinition.roleId is the CEL-safe name the storylets bind ("other", never
    // "other-man": a hyphen parses as subtraction).
    private static readonly IReadOnlyDictionary<string, string> CelRoleNameByEntryId =
        new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["role.wife"] = "wife",
            ["role.husband"] = "husband",
            ["role.other-man"] = "other",
            ["role.background"] = "background",
        };

    private static ContentPackEntry ConvertRow(RoleRow row)
    {
        if (!RoleIdByName.TryGetValue(row.Name, out var roleId))
        {
            throw new DramaConfigurationException(
                "DRAMA-SEED-001",
                $"RoleConverter: unknown legacy role '{row.Name}' (RoleDefinitions#{row.Id}); expected a CharacterRoleCatalog name or alias.");
        }

        if (!AgendasByRoleId.TryGetValue(roleId, out var agendas))
        {
            throw new DramaConfigurationException(
                "DRAMA-SEED-001",
                $"RoleConverter: the role id '{roleId}' (RoleDefinitions#{row.Id}) has no B-193 section 10 agenda row.");
        }

        if (!CelRoleNameByEntryId.TryGetValue(roleId, out var celRoleName))
        {
            throw new DramaConfigurationException(
                "DRAMA-SEED-001",
                $"RoleConverter: the role id '{roleId}' (RoleDefinitions#{row.Id}) has no CEL binding name.");
        }

        // The preset layers and the role-wide dimension ranges are a character/preset concern (B-193 sections 4 and 7.1
        // do not specify them per role), so the converter leaves them empty; the agenda lists come from section 10.
        var payload = new RoleDefinition(
            celRoleName,
            AgendaTags: agendas.NonTransgression,
            TransgressionAgendaTags: agendas.Transgression,
            PresetLayers: [],
            DimensionRanges: []);

        return new ContentPackEntry(
            CatalogKinds.RoleDefinition,
            roleId,
            "Global",
            row.Name,
            row.Description,
            MigrationCommon.Source(MigrationCommon.Legacy("RoleDefinitions", row.Id)),
            MigrationCommon.Serialize(payload));
    }
}
