using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// CP-1 (D): migrates legacy <c>StyleProfiles</c> rows into <c>WritingStyle</c> entries. CONTENT-S2 section 3.13 names
/// the two deterministic ids: <c>style.sultry</c> and <c>style.atmospheric</c>. Deterministic: same rows -> byte-identical
/// payload JSON.
/// </summary>
public static class StyleProfileConverter
{
    // The legacy style profiles carry no perspective / tense / avoid columns; these fields have no legacy source and are
    // set to the Drama defaults for third-person past-tense prose (the persona's first-person voice is a character
    // property, not a style property). See the CP-1 README for the decision record.
    private const string Perspective = "third";
    private const string Tense = "past";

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

    private sealed record StyleRow(
        string Id,
        string Name,
        string Description,
        string RuleOfThumb,
        string ImmersionDirective,
        string ActionDirective);

    private static async Task<List<StyleRow>> LoadAsync(SqliteConnection connection, CancellationToken ct)
    {
        var rows = new List<StyleRow>();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Id, Name, Description, RuleOfThumb, ImmersionDirective, ActionDirective
            FROM StyleProfiles
            ORDER BY Id
            """;
        await using var reader = await command.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await reader.ReadAsync(ct).ConfigureAwait(false))
        {
            rows.Add(new StyleRow(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetString(4),
                reader.GetString(5)));
        }

        return rows;
    }

    private static ContentPackEntry ConvertRow(StyleRow row)
    {
        if (string.IsNullOrWhiteSpace(row.Name))
        {
            throw new DramaConfigurationException(
                "DRAMA-SEED-001",
                $"StyleProfileConverter: StyleProfiles#{row.Id} has an empty Name.");
        }

        // The prose directives are the style's rules of thumb plus its writing-instruction columns, in order.
        var directives = new List<string>();
        AppendNonEmpty(directives, row.RuleOfThumb);
        AppendNonEmpty(directives, row.ImmersionDirective);
        AppendNonEmpty(directives, row.ActionDirective);

        if (directives.Count == 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-SEED-001",
                $"StyleProfileConverter: StyleProfiles#{row.Id} ('{row.Name}') has no prose directives (RuleOfThumb, ImmersionDirective, ActionDirective are all empty).");
        }

        var payload = new WritingStyle(directives, Perspective, Tense, Avoid: []);

        return new ContentPackEntry(
            CatalogKinds.WritingStyle,
            $"style.{MigrationCommon.Kebab(row.Name)}",
            "Global",
            row.Name,
            row.Description,
            MigrationCommon.Source(MigrationCommon.Legacy("StyleProfiles", row.Id)),
            MigrationCommon.Serialize(payload));
    }

    private static void AppendNonEmpty(List<string> target, string value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            target.Add(value);
        }
    }
}
