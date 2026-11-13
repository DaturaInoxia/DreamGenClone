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
        AppendNonEmpty(directives, RemoveClockInstruction(row.ActionDirective));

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

    /// <summary>
    /// A5-08 / ARCHITECTURE-V2 section 12.3: a Drama style is voice + rung heat, and pace belongs to the Contract — the
    /// engine owns the clock. The legacy <c>ActionDirective</c> was written for the RP path, where a tempo layer owns
    /// pacing, and Sultry's says "advance time when appropriate". Carried verbatim into a Drama prompt it contradicts
    /// the same prompt's contract ("Pace: steady; do not jump forward in time inside this moment"), and the writer
    /// obeyed the style: in session 4b0f8da4 the party ended by 19:33. The clock instruction is therefore removed at
    /// conversion; this is Drama-only, so the legacy RP path still reads its row unchanged.
    /// </summary>
    private static string RemoveClockInstruction(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return value;
        }

        // Clause-level removal, longest form first, so the surrounding instruction survives: "Move between locations,
        // advance time when appropriate, escalate the dynamic" becomes "Move between locations, escalate the dynamic".
        var cleaned = value;
        foreach (var instruction in ClockInstructions)
        {
            cleaned = cleaned.Replace(instruction, string.Empty, StringComparison.Ordinal);
        }

        return cleaned.Trim();
    }

    /// <summary>
    /// The clock/elapsed-time instructions a legacy style may carry. A style that becomes empty once they are removed is
    /// dropped rather than emitted as a blank directive.
    /// </summary>
    private static readonly string[] ClockInstructions =
    [
        "advance time when appropriate, ",
        ", advance time when appropriate",
        "advance time when appropriate",
    ];
}
