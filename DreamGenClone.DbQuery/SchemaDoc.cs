using System.Globalization;
using System.Text;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.DbQuery;

/// <summary>
/// Generates and verifies <c>docs/db-schema.md</c>: the complete, checked-in reference of the working SQLite
/// database's schema (every table, column, primary key, default, foreign key, explicit index and the authoritative
/// <c>CREATE TABLE</c> DDL).
/// <para>
/// The schema is what agents read instead of introspecting the database with a throwaway script: <c>schema-export</c>
/// rewrites the reference, <c>schema-verify</c> fails when a migration has changed the database without the
/// reference being regenerated. The document is deterministic (no timestamps), so the diff shows only schema changes.
/// </para>
/// </summary>
internal static class SchemaDoc
{
    /// <summary>The checked-in schema reference, relative to the repository root.</summary>
    public const string DefaultPath = "docs/db-schema.md";

    private sealed record TableInfo(string Name, string? Sql);
    private sealed record ColumnInfo(
        int Cid, string Name, string Type, bool NotNull, string? Default, int PrimaryKey, int Hidden);
    private sealed record ForeignKeyInfo(
        int Id, int Seq, string Table, string From, string To, string OnUpdate, string OnDelete, string Match);
    private sealed record IndexInfo(string Name, bool IsUnique, bool IsPartial);
    private sealed record IndexColumn(string? Name);

    public static async Task<int> ExportAsync(SqliteConnection connection, string? path)
    {
        if (string.IsNullOrWhiteSpace(path) && !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DREAMGEN_DB")))
        {
            throw new InvalidOperationException(
                "DREAMGEN_DB is set (a harness/run database copy). Pass an explicit output path so the checked-in " +
                $"{DefaultPath} is not generated from that copy.");
        }

        var outputPath = string.IsNullOrWhiteSpace(path) ? DefaultPath : path;
        var (content, tableCount) = await BuildAsync(connection);
        var fullPath = Path.GetFullPath(outputPath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        await File.WriteAllTextAsync(fullPath, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        Console.WriteLine($"Wrote {outputPath}: {tableCount} tables.");
        return 0;
    }

    public static async Task<int> VerifyAsync(SqliteConnection connection, string? path)
    {
        var inputPath = string.IsNullOrWhiteSpace(path) ? DefaultPath : path;
        if (!File.Exists(inputPath))
        {
            Console.Error.WriteLine($"Schema reference was not found: {inputPath}. Run 'schema-export' to create it.");
            return 1;
        }

        var (expected, tableCount) = await BuildAsync(connection);
        var actual = Normalize(await File.ReadAllTextAsync(inputPath));
        if (string.Equals(actual, expected, StringComparison.Ordinal))
        {
            Console.WriteLine($"Schema reference matches the live database: {inputPath} ({tableCount} tables).");
            return 0;
        }

        var expectedLines = expected.Split('\n');
        var actualLines = actual.Split('\n');
        var limit = Math.Max(expectedLines.Length, actualLines.Length);
        for (var i = 0; i < limit; i++)
        {
            var wanted = i < expectedLines.Length ? expectedLines[i] : null;
            var found = i < actualLines.Length ? actualLines[i] : null;
            if (string.Equals(wanted, found, StringComparison.Ordinal))
            {
                continue;
            }

            Console.Error.WriteLine(
                $"Schema reference is stale: {inputPath} differs from the live database at line {i + 1}.");
            Console.Error.WriteLine($"  reference: {Truncate(found)}");
            Console.Error.WriteLine($"  live DB  : {Truncate(wanted)}");
            Console.Error.WriteLine("Regenerate with 'schema-export' and review the diff.");
            return 1;
        }

        Console.Error.WriteLine($"Schema reference is stale: {inputPath} differs from the live database.");
        return 1;
    }

    private static async Task<(string Content, int TableCount)> BuildAsync(SqliteConnection connection)
    {
        var tables = await ReadTablesAsync(connection, "table");
        var views = await ReadTablesAsync(connection, "view");
        var triggers = await ReadTablesAsync(connection, "trigger");
        var indexes = await ReadTableNamesAsync(connection, "index");

        var builder = new StringBuilder();
        builder.AppendLine("# DreamGenClone database schema — generated reference");
        builder.AppendLine();
        builder.AppendLine("<!-- GENERATED FILE — do not edit by hand. Regenerate: helpers/dbq.ps1 schema-export. Verify: helpers/dbq.ps1 schema-verify. -->");
        builder.AppendLine();
        builder.AppendLine("**The schema is already known — do not introspect it with a throwaway Python/sqlite3 script.**");
        builder.AppendLine("This is the complete schema of the working SQLite database (`DreamGenClone.Web/data/dreamgenclone.dev.db`):");
        builder.AppendLine("every table, column, type, primary key, default, foreign key, explicit index and the authoritative");
        builder.AppendLine("`CREATE TABLE` DDL.");
        builder.AppendLine();
        builder.AppendLine($"- Tables: **{tables.Count}** · Views: **{views.Count}** · Triggers: **{triggers.Count}** · Explicit indexes: **{indexes.Count}**");
        builder.AppendLine("- List tables: `helpers/dbq.ps1 tables`");
        builder.AppendLine("- One table: `helpers/dbq.ps1 schema <TableName>`");
        builder.AppendLine("- Run SQL: `helpers/dbq.ps1 sql DreamGenClone.DbQuery/queries/<file>.sql [id]` (or a new `.sql` file under `DreamGenClone.DbQuery/queries/`)");
        builder.AppendLine("- Schema drift check: `helpers/dbq.ps1 schema-verify` (run after any migration; regenerate with `schema-export`)");
        builder.AppendLine("- The live run/harness copy: set `DREAMGEN_DB=<path>` before any of the commands");
        builder.AppendLine();
        builder.AppendLine("## Table index");
        builder.AppendLine();
        builder.AppendLine("| Table | Columns |");
        builder.AppendLine("|---|---|");
        foreach (var table in tables)
        {
            var columns = await ReadColumnsAsync(connection, table.Name);
            builder.AppendLine($"| [`{Escape(table.Name)}`](#{Anchor(table.Name)}) | {columns.Count} |");
        }

        builder.AppendLine();
        builder.AppendLine("## Tables");
        builder.AppendLine();
        foreach (var table in tables)
        {
            var columns = await ReadColumnsAsync(connection, table.Name);
            builder.AppendLine($"### `{Escape(table.Name)}`");
            builder.AppendLine();
            builder.AppendLine("| Column | Type | PK | Not null | Default | Notes |");
            builder.AppendLine("|---|---|---|---|---|---|");
            foreach (var column in columns)
            {
                var notes = new List<string>();
                if (column.Hidden == 2)
                {
                    notes.Add("generated (virtual)");
                }
                else if (column.Hidden == 3)
                {
                    notes.Add("generated (stored)");
                }
                else if (column.Hidden == 1)
                {
                    notes.Add("hidden");
                }

                builder.AppendLine(
                    $"| `{Escape(column.Name)}` | {Cell(column.Type)} | {Cell(column.PrimaryKey > 0 ? column.PrimaryKey.ToString(CultureInfo.InvariantCulture) : "")} | " +
                    $"{(column.NotNull ? "yes" : "")} | {Cell(column.Default)} | {Cell(string.Join(", ", notes))} |");
            }

            builder.AppendLine();
            var foreignKeys = await ReadForeignKeysAsync(connection, table.Name);
            if (foreignKeys.Count > 0)
            {
                builder.AppendLine("Foreign keys:");
                foreach (var group in foreignKeys.GroupBy(foreignKey => foreignKey.Id).OrderBy(group => group.Key))
                {
                    var ordered = group.OrderBy(foreignKey => foreignKey.Seq).ToList();
                    var from = string.Join(", ", ordered.Select(foreignKey => $"`{Escape(foreignKey.From)}`"));
                    var to = string.Join(", ", ordered.Select(foreignKey => $"`{Escape(foreignKey.Table)}`(`{Escape(foreignKey.To)}`)"));
                    builder.AppendLine(
                        $"- {from} → {to} (on update {ordered[0].OnUpdate}, on delete {ordered[0].OnDelete})");
                }

                builder.AppendLine();
            }

            var explicitIndexes = await ReadExplicitIndexesAsync(connection, table.Name);
            if (explicitIndexes.Count > 0)
            {
                builder.AppendLine("Indexes:");
                foreach (var index in explicitIndexes)
                {
                    var indexColumns = await ReadIndexColumnsAsync(connection, index.Name);
                    var columnList = string.Join(", ", indexColumns.Select(column =>
                        column.Name is null ? "(expression)" : $"`{Escape(column.Name)}`"));
                    var flags = new List<string>();
                    if (index.IsUnique)
                    {
                        flags.Add("unique");
                    }

                    if (index.IsPartial)
                    {
                        flags.Add("partial");
                    }

                    var suffix = flags.Count > 0 ? $" ({string.Join(", ", flags)})" : "";
                    builder.AppendLine($"- `{Escape(index.Name)}`{suffix}: {columnList}");
                }

                builder.AppendLine();
            }

            if (!string.IsNullOrWhiteSpace(table.Sql))
            {
                builder.AppendLine("```sql");
                builder.AppendLine(table.Sql.TrimEnd());
                builder.AppendLine("```");
                builder.AppendLine();
            }
        }

        if (views.Count > 0)
        {
            builder.AppendLine("## Views");
            builder.AppendLine();
            foreach (var view in views)
            {
                builder.AppendLine($"### `{Escape(view.Name)}`");
                builder.AppendLine();
                if (!string.IsNullOrWhiteSpace(view.Sql))
                {
                    builder.AppendLine("```sql");
                    builder.AppendLine(view.Sql.TrimEnd());
                    builder.AppendLine("```");
                }

                builder.AppendLine();
            }
        }

        if (triggers.Count > 0)
        {
            builder.AppendLine("## Triggers");
            builder.AppendLine();
            foreach (var trigger in triggers)
            {
                builder.AppendLine($"### `{Escape(trigger.Name)}`");
                builder.AppendLine();
                if (!string.IsNullOrWhiteSpace(trigger.Sql))
                {
                    builder.AppendLine("```sql");
                    builder.AppendLine(trigger.Sql.TrimEnd());
                    builder.AppendLine("```");
                }

                builder.AppendLine();
            }
        }

        return (Normalize(builder.ToString()), tables.Count);
    }

    private static async Task<List<TableInfo>> ReadTablesAsync(SqliteConnection connection, string type)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT name, sql FROM sqlite_master WHERE type = $type ORDER BY name;";
        command.Parameters.AddWithValue("$type", type);
        var result = new List<TableInfo>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            result.Add(new TableInfo(reader.GetString(0), reader.IsDBNull(1) ? null : reader.GetString(1)));
        }

        return result;
    }

    private static async Task<List<string>> ReadTableNamesAsync(SqliteConnection connection, string type)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT name FROM sqlite_master WHERE type = $type AND sql IS NOT NULL ORDER BY name;";
        command.Parameters.AddWithValue("$type", type);
        var result = new List<string>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            result.Add(reader.GetString(0));
        }

        return result;
    }

    private static async Task<List<ColumnInfo>> ReadColumnsAsync(SqliteConnection connection, string table)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = $"PRAGMA table_xinfo({QuoteIdentifier(table)});";
        var result = new List<ColumnInfo>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            result.Add(new ColumnInfo(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.IsDBNull(2) ? "" : reader.GetString(2),
                reader.GetInt32(3) != 0,
                reader.IsDBNull(4) ? null : reader.GetValue(4)?.ToString(),
                reader.GetInt32(5),
                reader.FieldCount > 6 && !reader.IsDBNull(6) ? reader.GetInt32(6) : 0));
        }

        return result;
    }

    private static async Task<List<ForeignKeyInfo>> ReadForeignKeysAsync(SqliteConnection connection, string table)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = $"PRAGMA foreign_key_list({QuoteIdentifier(table)});";
        var result = new List<ForeignKeyInfo>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            result.Add(new ForeignKeyInfo(
                reader.GetInt32(0),
                reader.GetInt32(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.IsDBNull(4) ? "" : reader.GetString(4),
                reader.GetString(5),
                reader.GetString(6),
                reader.GetString(7)));
        }

        return result;
    }

    private static async Task<List<IndexInfo>> ReadExplicitIndexesAsync(SqliteConnection connection, string table)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = $"PRAGMA index_list({QuoteIdentifier(table)});";
        var result = new List<IndexInfo>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            // origin 'c' = created by an explicit CREATE INDEX; 'pk'/'u' are implicit constraint indexes.
            if (reader.GetString(3) != "c")
            {
                continue;
            }

            result.Add(new IndexInfo(reader.GetString(1), reader.GetInt32(2) != 0, reader.GetInt32(4) != 0));
        }

        return result;
    }

    private static async Task<List<IndexColumn>> ReadIndexColumnsAsync(SqliteConnection connection, string index)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = $"PRAGMA index_info({QuoteIdentifier(index)});";
        var result = new List<IndexColumn>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            result.Add(new IndexColumn(reader.IsDBNull(2) ? null : reader.GetString(2)));
        }

        return result;
    }

    private static string Normalize(string text)
        => text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');

    private static string Cell(string? value)
        => string.IsNullOrEmpty(value) ? "" : value.Replace("|", "\\|", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal);

    private static string Escape(string value)
        => value.Replace("|", "\\|", StringComparison.Ordinal);

    // GitHub heading anchors: lowercase, spaces → hyphens, punctuation dropped (underscores and hyphens kept).
    private static string Anchor(string name)
    {
        var builder = new StringBuilder(name.Length);
        foreach (var character in name.ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(character) || character is '_' or '-')
            {
                builder.Append(character);
            }
            else if (character == ' ')
            {
                builder.Append('-');
            }
        }

        return builder.ToString();
    }

    private static string Truncate(string? value)
    {
        if (value is null)
        {
            return "(missing line)";
        }

        return value.Length <= 200 ? value : value[..200] + "…";
    }

    private static string QuoteIdentifier(string identifier)
        => $"\"{identifier.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
}
