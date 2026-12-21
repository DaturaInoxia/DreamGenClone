// B-170 T-S2-15: the portable `drama-seed` DbQuery command.
//
// Wired into the permanent dispatcher (Program.cs). It opens the dev DB read-write and performs the SAME seeding the
// Web startup runs through the Infrastructure-layer Drama content seeder:
//   1. Seed the six Drama FunctionModelDefaults rows by copying the RolePlayGeneration row (DRAMA-SEED-002 when
//      that row is missing); existing rows are never changed.
//   2. Seed every entry of the content pack under content/drama/ through the catalog R-5 rule (insert when absent,
//      upgrade a ContentPack version whose payload hash differs, skip and report an Operator version, unchanged
//      otherwise).
//   3. Upsert the DramaContentPackState bookkeeping row with the computed pack hash and the report.
//
// DbQuery is deliberately Domain-only (no Infrastructure), so this command re-states the seeder's DB and file logic
// against the raw SqliteConnection rather than referencing the Infrastructure seeder. It mirrors the content-pack
// reader (ReadEntry / ComputePackHash) and the catalog store's SeedAsync exactly; keep the two in sync.

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;

internal static class DramaSeed
{
    private static readonly string[] FunctionNames =
    {
        "DramaRender",
        "DramaNarrativeClose",
        "DramaVerifier",
        "DramaExtraction",
        "DramaGenesis",
        "DramaContentConversion",
    };

    private readonly record struct Entry(
        string Kind,
        string EntryId,
        string Scope,
        string Title,
        string Description,
        string SourceJson,
        string PayloadJson,
        string PayloadHash);

    /// <summary>
    /// D-077 (2026-11-26): `drama-seed --check` - validate the whole pack without writing anything. Authoring and CI both need a
    /// way to ask "can the engine read this?" without seeding a database first; the seeder refuses bad payloads now, and this is
    /// the same refusal with nothing at stake.
    /// </summary>
    public static Task<int> CheckAsync()
    {
        var directory = Path.Combine(Directory.GetCurrentDirectory(), "content", "drama");
        if (!Directory.Exists(directory))
        {
            Console.Error.WriteLine("DRAMA-SEED-004: no content/drama directory here: " + directory);
            return Task.FromResult(1);
        }

        var entries = ReadEntries(directory);
        var invalid = new List<string>();
        foreach (var entry in entries)
        {
            try
            {
                DreamGenClone.Domain.RolePlay.Drama.Catalog.PayloadSchemaValidator.Validate(
                    entry.Kind,
                    entry.EntryId,
                    entry.PayloadJson);
            }
            catch (Exception exception)
            {
                invalid.Add(Path.Combine(directory, entry.Kind, entry.EntryId + ".md") + ": " + exception.Message);
            }
        }

        if (invalid.Count > 0)
        {
            Console.Error.WriteLine($"DRAMA-SEED-004: {invalid.Count} of {entries.Count} payload(s) cannot be read back:");
            foreach (var line in invalid)
            {
                Console.Error.WriteLine("  " + line);
            }

            return Task.FromResult(1);
        }

        Console.WriteLine($"Drama content pack validates: {entries.Count} entries.");
        return Task.FromResult(0);
    }

    public static async Task<int> RunAsync(SqliteConnection connection)
    {
        await SeedModelManagerRowsAsync(connection);

        var contentDirectory = Path.Combine(FindRepoRoot(), "content", "drama");
        var manifestPath = Path.Combine(contentDirectory, "pack.json");
        if (!File.Exists(manifestPath))
        {
            Console.WriteLine($"Drama seed: no content pack found at '{contentDirectory}'; Model Manager rows are current.");
            return 0;
        }

        var (packId, packVersion) = ReadManifest(manifestPath);
        var entries = ReadEntries(contentDirectory);

        var payloadHashes = entries.Select(e => e.PayloadHash).OrderBy(h => h, StringComparer.Ordinal).ToArray();
        var packHash = Sha256Hex(string.Concat(payloadHashes));

        var inserted = new List<string>();
        var upgraded = new List<string>();
        var skipped = new List<string>();
        var unchanged = 0;

        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync();

        foreach (var entry in entries)
        {
            var outcome = await SeedEntryAsync(connection, transaction, entry, packVersion);
            switch (outcome)
            {
                case "inserted":
                    inserted.Add(entry.EntryId);
                    break;
                case "upgraded":
                    upgraded.Add(entry.EntryId);
                    break;
                case "skippedOperatorEdited":
                    skipped.Add(entry.EntryId);
                    break;
                case "unchanged":
                    unchanged++;
                    break;
            }
        }

        // PRUNE (2026-11-24): mirrors DramaContentSeeder.PruneRemovedEntriesAsync. A pack entry DELETED from the
        // content stays in a database seeded before the deletion — the seed only inserts and upgrades — and a stale
        // engine row (the removed char.party-other2) then kills genesis with DRAMA-SEED-001. Any ContentPack-origin
        // row of a kind the pack still emits whose EntryId is no longer in the pack is removed; operator rows stay.
        var pruned = await PruneRemovedEntriesAsync(connection, transaction, entries);

        var reportJson = JsonSerializer.Serialize(new { inserted, upgraded, skippedOperatorEdited = skipped, unchanged, pruned });
        await UpsertPackStateAsync(connection, transaction, packId, packVersion, packHash, reportJson);

        await transaction.CommitAsync();

        Console.WriteLine(
            $"Drama seed: inserted={inserted.Count} upgraded={upgraded.Count} skippedOperatorEdited={skipped.Count} "
            + $"unchanged={unchanged} pruned={pruned.Count} pack={packId}@{packVersion} hash={packHash}");
        return 0;
    }

    private static async Task SeedModelManagerRowsAsync(SqliteConnection connection)
    {
        string modelId;
        double temperature;
        double topP;
        int maxTokens;
        int thinkingMode;

        await using (var select = connection.CreateCommand())
        {
            select.CommandText = """
                SELECT ModelId, Temperature, TopP, MaxTokens, ThinkingMode
                FROM FunctionModelDefaults
                WHERE FunctionName = 'RolePlayGeneration';
                """;
            await using var reader = await select.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
            {
                throw new InvalidOperationException(
                    "DRAMA-SEED-002: the 'RolePlayGeneration' Model Manager row is missing, so there is no model "
                    + "to copy to the Drama functions.");
            }

            modelId = reader.GetString(0);
            temperature = reader.GetDouble(1);
            topP = reader.GetDouble(2);
            maxTokens = reader.GetInt32(3);
            thinkingMode = reader.GetInt32(4);
        }

        foreach (var functionName in FunctionNames)
        {
            await using var check = connection.CreateCommand();
            check.CommandText = "SELECT COUNT(*) FROM FunctionModelDefaults WHERE FunctionName = $functionName;";
            check.Parameters.AddWithValue("$functionName", functionName);
            if (Convert.ToInt64(await check.ExecuteScalarAsync()) > 0)
            {
                continue;
            }

            await using var insert = connection.CreateCommand();
            insert.CommandText = """
                INSERT INTO FunctionModelDefaults (
                    Id, FunctionName, ModelId, Temperature, TopP, MaxTokens, ThinkingMode, UpdatedUtc)
                VALUES ($id, $functionName, $modelId, $temperature, $topP, $maxTokens, $thinkingMode, $updatedUtc);
                """;
            insert.Parameters.AddWithValue("$id", Guid.NewGuid().ToString());
            insert.Parameters.AddWithValue("$functionName", functionName);
            insert.Parameters.AddWithValue("$modelId", modelId);
            insert.Parameters.AddWithValue("$temperature", temperature);
            insert.Parameters.AddWithValue("$topP", topP);
            insert.Parameters.AddWithValue("$maxTokens", maxTokens);
            insert.Parameters.AddWithValue("$thinkingMode", thinkingMode);
            insert.Parameters.AddWithValue("$updatedUtc", DateTime.UtcNow.ToString("o"));
            await insert.ExecuteNonQueryAsync();

            Console.WriteLine($"Drama seed: Model Manager row created for {functionName} -> {modelId}");
        }
    }

    private static async Task<List<string>> PruneRemovedEntriesAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        IReadOnlyList<Entry> entries)
    {
        var pruned = new List<string>();
        foreach (var group in entries.GroupBy(entry => entry.Kind))
        {
            var keep = group.Select(entry => entry.EntryId).ToHashSet(StringComparer.Ordinal);
            var stale = new List<string>();
            await using (var select = connection.CreateCommand())
            {
                select.Transaction = transaction;
                select.CommandText =
                    "SELECT DISTINCT EntryId FROM DramaCatalogEntries WHERE Kind = $kind AND Origin = 'ContentPack';";
                select.Parameters.AddWithValue("$kind", group.Key);
                await using var reader = await select.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var entryId = reader.GetString(0);
                    if (!keep.Contains(entryId))
                    {
                        stale.Add(entryId);
                    }
                }
            }

            foreach (var entryId in stale)
            {
                await using var delete = connection.CreateCommand();
                delete.Transaction = transaction;
                delete.CommandText = "DELETE FROM DramaCatalogEntries WHERE Kind = $kind AND EntryId = $entryId;";
                delete.Parameters.AddWithValue("$kind", group.Key);
                delete.Parameters.AddWithValue("$entryId", entryId);
                await delete.ExecuteNonQueryAsync();
                pruned.Add(group.Key + ":" + entryId);
                Console.WriteLine($"Drama seed: pruned removed pack entry {group.Key}:{entryId}");
            }
        }

        return pruned;
    }

    private static async Task<string> SeedEntryAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        Entry entry,
        string packVersion)
    {
        int currentVersion = 0;
        string currentOrigin = string.Empty;
        string currentPayloadHash = string.Empty;

        await using (var select = connection.CreateCommand())
        {
            select.Transaction = transaction;
            select.CommandText = """
                SELECT Version, Origin, PayloadHash
                FROM DramaCatalogEntries
                WHERE Kind = $kind AND EntryId = $entryId AND Scope = $scope
                ORDER BY Version DESC
                LIMIT 1;
                """;
            select.Parameters.AddWithValue("$kind", entry.Kind);
            select.Parameters.AddWithValue("$entryId", entry.EntryId);
            select.Parameters.AddWithValue("$scope", entry.Scope);
            await using var reader = await select.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                currentVersion = reader.GetInt32(0);
                currentOrigin = reader.GetString(1);
                currentPayloadHash = reader.GetString(2);
            }
        }

        if (currentVersion == 0)
        {
            await InsertEntryAsync(connection, transaction, entry, 1, packVersion);
            return "inserted";
        }

        if (string.Equals(currentOrigin, "Operator", StringComparison.Ordinal))
        {
            return "skippedOperatorEdited";
        }

        if (string.Equals(currentPayloadHash, entry.PayloadHash, StringComparison.Ordinal))
        {
            return "unchanged";
        }

        await InsertEntryAsync(connection, transaction, entry, currentVersion + 1, packVersion);
        await RetirePreviousAsync(connection, transaction, entry, currentVersion);
        return "upgraded";
    }

    /// <summary>
    /// Retires every earlier Active version of the entry. Without this an upgrade leaves the previous version Active and
    /// the catalog ends up with two Active versions of the same entry, which the "exactly one active" rules reject.
    /// Mirrors DramaCatalogStore.SeedAsync.
    /// </summary>
    private static async Task RetirePreviousAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        Entry entry,
        int previousVersion)
    {
        await using var retire = connection.CreateCommand();
        retire.Transaction = transaction;
        retire.CommandText = """
            UPDATE DramaCatalogEntries
            SET Status = 'Retired'
            WHERE Kind = $kind AND EntryId = $entryId AND Scope = $scope
              AND Version <= $version AND Status = 'Active';
            """;
        retire.Parameters.AddWithValue("$kind", entry.Kind);
        retire.Parameters.AddWithValue("$entryId", entry.EntryId);
        retire.Parameters.AddWithValue("$scope", entry.Scope);
        retire.Parameters.AddWithValue("$version", previousVersion);
        await retire.ExecuteNonQueryAsync();
    }

    private static async Task InsertEntryAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        Entry entry,
        int version,
        string packVersion)
    {
        await using var insert = connection.CreateCommand();
        insert.Transaction = transaction;
        insert.CommandText = """
            INSERT INTO DramaCatalogEntries (
                Kind, EntryId, Version, Scope, Status, Origin, PackVersion, Title, Description,
                SourceJson, PayloadJson, PayloadHash, CreatedUtc, CreatedBy)
            VALUES (
                $kind, $entryId, $version, $scope, 'Active', 'ContentPack', $packVersion, $title, $description,
                $sourceJson, $payloadJson, $payloadHash, $createdUtc, $createdBy);
            """;
        insert.Parameters.AddWithValue("$kind", entry.Kind);
        insert.Parameters.AddWithValue("$entryId", entry.EntryId);
        insert.Parameters.AddWithValue("$version", version);
        insert.Parameters.AddWithValue("$scope", entry.Scope);
        insert.Parameters.AddWithValue("$packVersion", packVersion);
        insert.Parameters.AddWithValue("$title", entry.Title);
        insert.Parameters.AddWithValue("$description", entry.Description);
        insert.Parameters.AddWithValue("$sourceJson", entry.SourceJson);
        insert.Parameters.AddWithValue("$payloadJson", entry.PayloadJson);
        insert.Parameters.AddWithValue("$payloadHash", entry.PayloadHash);
        insert.Parameters.AddWithValue("$createdUtc", DateTime.UtcNow.ToString("o"));
        insert.Parameters.AddWithValue("$createdBy", "seeder:" + packVersion);
        await insert.ExecuteNonQueryAsync();
    }

    private static async Task UpsertPackStateAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        string packId,
        string packVersion,
        string packHash,
        string reportJson)
    {
        await using var upsert = connection.CreateCommand();
        upsert.Transaction = transaction;
        upsert.CommandText = """
            INSERT INTO DramaContentPackState (PackId, PackVersion, PackHash, AppliedUtc, ReportJson)
            VALUES ($packId, $packVersion, $packHash, $appliedUtc, $reportJson)
            ON CONFLICT(PackId) DO UPDATE SET
                PackVersion = $packVersion,
                PackHash = $packHash,
                AppliedUtc = $appliedUtc,
                ReportJson = $reportJson;
            """;
        upsert.Parameters.AddWithValue("$packId", packId);
        upsert.Parameters.AddWithValue("$packVersion", packVersion);
        upsert.Parameters.AddWithValue("$packHash", packHash);
        upsert.Parameters.AddWithValue("$appliedUtc", DateTime.UtcNow.ToString("o"));
        upsert.Parameters.AddWithValue("$reportJson", reportJson);
        await upsert.ExecuteNonQueryAsync();
    }

    private static (string PackId, string PackVersion) ReadManifest(string path)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var root = document.RootElement;
        var packId = root.GetProperty("packId").GetString();
        var packVersion = root.GetProperty("packVersion").GetString();
        if (string.IsNullOrWhiteSpace(packId) || string.IsNullOrWhiteSpace(packVersion))
        {
            throw new InvalidOperationException($"Drama pack manifest '{path}' is missing packId or packVersion.");
        }

        return (packId, packVersion);
    }

    private static IReadOnlyList<Entry> ReadEntries(string contentDirectory)
    {
        var results = new List<Entry>();
        foreach (var file in Directory.EnumerateFiles(contentDirectory, "*.md", SearchOption.AllDirectories))
        {
            if (string.Equals(Path.GetFileName(file), "README.md", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            results.Add(ReadEntry(file));
        }

        return results
            .OrderBy(e => e.Kind, StringComparer.Ordinal)
            .ThenBy(e => e.EntryId, StringComparer.Ordinal)
            .ToList();
    }

    private static Entry ReadEntry(string path)
    {
        var text = File.ReadAllText(path).Replace("\r\n", "\n").Replace('\r', '\n');

        if (!text.StartsWith("---\n", StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Drama entry must begin with a '---' front-matter delimiter: {path}");
        }

        var frontClose = text.IndexOf("\n---\n", 3, StringComparison.Ordinal);
        if (frontClose < 0)
        {
            throw new InvalidOperationException($"Drama entry front matter is unterminated: {path}");
        }

        var (kind, entryId, scope, title) = ParseFrontMatter(text[4..frontClose], path);

        var sections = text[(frontClose + "\n---\n".Length)..];
        const string descHeader = "\n## Description\n";
        const string sourceHeader = "\n\n## Source\n";
        const string payloadHeader = "\n\n## Payload\n";
        const string fenceOpen = "```json\n";

        if (!sections.StartsWith(descHeader, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Drama entry is missing '## Description': {path}");
        }

        var descEnd = sections.IndexOf(sourceHeader, descHeader.Length, StringComparison.Ordinal);
        if (descEnd < 0)
        {
            throw new InvalidOperationException($"Drama entry is missing '## Source': {path}");
        }

        var description = sections[descHeader.Length..descEnd];

        var sourceStart = descEnd + sourceHeader.Length;
        var sourceEnd = sections.IndexOf(payloadHeader, sourceStart, StringComparison.Ordinal);
        if (sourceEnd < 0)
        {
            throw new InvalidOperationException($"Drama entry is missing '## Payload': {path}");
        }

        var source = sections[sourceStart..sourceEnd];

        var payloadStart = sourceEnd + payloadHeader.Length;
        if (!sections[payloadStart..].StartsWith(fenceOpen, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Drama entry '## Payload' must contain exactly one json fence: {path}");
        }

        var jsonStart = payloadStart + fenceOpen.Length;
        var jsonEnd = sections.IndexOf("\n```\n", jsonStart, StringComparison.Ordinal);
        if (jsonEnd < 0)
        {
            throw new InvalidOperationException($"Drama entry payload json fence is unterminated: {path}");
        }

        var payloadJson = sections[jsonStart..jsonEnd];
        return new Entry(kind, entryId, scope, title, description, ToSourceJson(source), payloadJson, Sha256Hex(payloadJson));
    }

    private static (string Kind, string EntryId, string Scope, string Title) ParseFrontMatter(string body, string path)
    {
        string? kind = null;
        string? entryId = null;
        string? scope = null;
        string? title = null;

        foreach (var line in body.Split('\n'))
        {
            var colon = line.IndexOf(':');
            if (colon <= 0)
            {
                throw new InvalidOperationException($"Drama entry malformed front-matter line '{line}': {path}");
            }

            var key = line[..colon].Trim();
            var value = line[(colon + 1)..].Trim();
            if (key.Length == 0 || value.Length == 0)
            {
                throw new InvalidOperationException($"Drama entry front-matter key '{key}' must have a non-empty value: {path}");
            }

            switch (key)
            {
                case "kind":
                    kind = value;
                    break;
                case "entryId":
                    entryId = value;
                    break;
                case "scope":
                    scope = value;
                    break;
                case "title":
                    title = value;
                    break;
                default:
                    throw new InvalidOperationException($"Drama entry has unknown front-matter key '{key}': {path}");
            }
        }

        if (kind is null || entryId is null || scope is null || title is null)
        {
            throw new InvalidOperationException(
                $"Drama entry is missing a required front-matter key (kind/entryId/scope/title): {path}");
        }

        return (kind, entryId, scope, title);
    }

    private static string ToSourceJson(string source)
    {
        var items = new List<object>();
        foreach (var rawLine in source.Split('\n'))
        {
            var line = rawLine.Trim();
            if (line.Length == 0)
            {
                continue;
            }

            if (!line.StartsWith("- ", StringComparison.Ordinal))
            {
                throw new InvalidOperationException($"Drama entry malformed source line '{line}'.");
            }

            var content = line[2..];
            var colon = content.IndexOf(':');
            if (colon <= 0)
            {
                throw new InvalidOperationException($"Drama entry malformed source line '{line}'.");
            }

            var type = content[..colon].Trim();
            var rest = content[(colon + 1)..].Trim();
            var reference = rest;
            string? detail = null;

            var paren = rest.IndexOf(" (", StringComparison.Ordinal);
            if (paren >= 0)
            {
                reference = rest[..paren].Trim();
                if (!rest.EndsWith(")", StringComparison.Ordinal))
                {
                    throw new InvalidOperationException($"Drama entry source line has an unterminated detail '{line}'.");
                }

                detail = rest[(paren + 2)..(rest.Length - 1)].Trim();
            }

            items.Add(new { type, @ref = reference, detail });
        }

        return JsonSerializer.Serialize(items);
    }

    private static string Sha256Hex(string value)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();

    private static string FindRepoRoot()
    {
        for (var current = new DirectoryInfo(Directory.GetCurrentDirectory()); current is not null; current = current.Parent)
        {
            if (Directory.Exists(Path.Combine(current.FullName, "DreamGenClone.Web")))
            {
                return current.FullName;
            }
        }

        return Directory.GetCurrentDirectory();
    }
}
