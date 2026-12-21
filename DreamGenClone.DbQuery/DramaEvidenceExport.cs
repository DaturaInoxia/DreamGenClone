// D-527: portable, allowlisted Drama evidence bundles for architecture review on another host.
//
//   drama-evidence-export <outputDir> <sessionId> [sessionId...]
//
// Exports only Drama configuration, journals, state snapshots and compact LLM metadata. Provider credentials,
// provider request payloads, live request prompts and debug metadata are never read. Each bundle carries a manifest
// (row counts, file hashes, redactions) so a reviewer knows exactly what is and is not present.

using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Data.Sqlite;

internal static class DramaEvidenceExport
{
    private static readonly JsonSerializerOptions ManifestJson = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
    };

    public static async Task<int> RunAsync(
        SqliteConnection connection,
        string outputDirectory,
        IReadOnlyList<string> sessionIds)
            => await RunCoreAsync(connection, outputDirectory, sessionIds, compact: false);

        /// <summary>
        /// The small Git-transport package: only the D-527 operator/catalog/group-fact/cast/session-inventory rows.
        /// It never reads full journal rows, snapshots, LLM calls, prompts or prose renders.
        /// </summary>
        public static async Task<int> RunCompactAsync(
            SqliteConnection connection,
            string outputDirectory,
            IReadOnlyList<string> sessionIds)
            => await RunCoreAsync(connection, outputDirectory, sessionIds, compact: true);

        private static async Task<int> RunCoreAsync(
            SqliteConnection connection,
            string outputDirectory,
            IReadOnlyList<string> sessionIds,
            bool compact)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(outputDirectory);
        if (sessionIds.Count == 0)
        {
            throw new ArgumentException("At least one session id is required.");
        }

        var root = Path.GetFullPath(outputDirectory);
        if (Directory.Exists(root) && Directory.EnumerateFileSystemEntries(root).Any())
        {
            throw new InvalidOperationException(
                $"Evidence output directory '{root}' is not empty. Choose a new directory so an existing bundle is "
                + "never overwritten.");
        }

        Directory.CreateDirectory(root);
        if (!compact)
                {
                    Directory.CreateDirectory(Path.Combine(root, "catalog"));
                }

        var files = new List<EvidenceFile>();
        var redactions = new List<string>
        {
            "Provider, credential, scene-image and legacy RP tables are not read.",
            "DramaLlmCalls.RequestJson, ResponseText and ParsedJson (full model payloads) are not exported.",
            "RolePlayDebugEvents.MetadataJson is not exported.",
        };
                if (compact)
                {
                    redactions.Add("Compact mode: no full step plans, renders, snapshots, LLM calls, debug events or "
                        + "state/prose payloads. Only D-527 operator/catalog/group-fact/cast/session-inventory rows.");
                }
                else
                {
                    redactions.Add("Full mode: journal rows are included for detailed review; full LLM payloads are omitted.");
                }

        var compactJson = new HashSet<string>(StringComparer.Ordinal);
                if (compact)
                {
                    files.Add(await ExportJsonAsync(
                        connection,
                        root,
                        "pack-state.json",
                        """
                        SELECT PackId, PackVersion, PackHash, AppliedUtc, ReportJson
                        FROM DramaContentPackState ORDER BY AppliedUtc DESC LIMIT 1;
                        """,
                        new HashSet<string>(StringComparer.Ordinal) { "ReportJson" },
                        CancellationToken.None));
                    files.Add(await ExportJsonAsync(
                        connection,
                        root,
                        "operator-rows.json",
                        """
                        SELECT Kind, EntryId, Version, Scope, Status, Origin, PackVersion, Title, PayloadHash,
                               CreatedUtc, CreatedBy
                        FROM DramaCatalogEntries
                        WHERE Origin = 'Operator'
                        ORDER BY Kind, EntryId, Version;
                        """,
                        compactJson,
                        CancellationToken.None));
                    files.Add(await ExportJsonAsync(
                        connection,
                        root,
                        "catalog-inventory.json",
                        """
                        SELECT Kind, COUNT(*) AS ActiveRows
                        FROM DramaCatalogEntries
                        WHERE Status = 'Active'
                        GROUP BY Kind ORDER BY Kind;
                        """,
                        compactJson,
                        CancellationToken.None));
                    files.Add(await ExportJsonAsync(
                        connection,
                        root,
                        "group-facts.json",
                        """
                        SELECT SessionId, StepIndex, FactTypeId, ArgsJson, Provenance, Channel
                        FROM DramaFacts
                        WHERE FactTypeId IN ('group-scene', 'group-act')
                        ORDER BY SessionId, StepIndex, FactTypeId;
                        """,
                        new HashSet<string>(StringComparer.Ordinal) { "ArgsJson" },
                        CancellationToken.None));

                    foreach (var sessionId in sessionIds.Distinct(StringComparer.Ordinal))
                    {
                        var safeId = SafeDirectoryName(sessionId);
                        var castSql = """
                            SELECT DISTINCT json_extract(value, '$.agentId') AS AgentId,
                                   json_extract(value, '$.role') AS Role
                            FROM DramaStateSnapshots,
                                 json_each(StateJson, '$.agents') AS agents
                            WHERE SessionId = $id
                            ORDER BY AgentId;
                            """;
                        files.Add(await ExportJsonAsync(
                            connection, root, $"cast-{safeId}.json", castSql, compactJson,
                            CancellationToken.None, sessionId));
                    }

                    var inventoryParameters = new Dictionary<string, string>(StringComparer.Ordinal);
                    var idList = new List<string>();
                    var index = 0;
                    foreach (var sessionId in sessionIds.Distinct(StringComparer.Ordinal))
                    {
                        var parameter = "$id" + index++;
                        inventoryParameters[parameter] = sessionId;
                        idList.Add(parameter);
                    }

                    files.Add(await ExportJsonAsync(
                        connection,
                        root,
                        "session-inventory.json",
                        $"""
                        SELECT s.SessionId, s.ScenarioId, s.Status, s.SeedValue, s.HeadStepIndex,
                               s.CreatedUtc, s.UpdatedUtc,
                               (SELECT COUNT(*) FROM DramaSteps d WHERE d.SessionId = s.SessionId) AS StepRows,
                               (SELECT COUNT(*) FROM DramaSteps d WHERE d.SessionId = s.SessionId AND d.Status = 'Committed') AS CommittedSteps,
                               (SELECT COUNT(*) FROM DramaLlmCalls c WHERE c.SessionId = s.SessionId) AS LlmCalls,
                               (SELECT COALESCE(SUM(LENGTH(c.RequestJson)), 0) FROM DramaLlmCalls c WHERE c.SessionId = s.SessionId) AS PromptBytes,
                               (SELECT COUNT(*) FROM DramaFacts f WHERE f.SessionId = s.SessionId AND f.FactTypeId = 'group-scene') AS GroupSceneFacts,
                               (SELECT COUNT(*) FROM DramaStateSnapshots x WHERE x.SessionId = s.SessionId) AS Snapshots
                        FROM DramaSessions s
                        WHERE s.SessionId IN ({string.Join(",", idList)})
                        ORDER BY s.UpdatedUtc DESC;
                        """,
                        compactJson,
                        CancellationToken.None,
                        parameters: inventoryParameters));
                }
                else
                {
                files.Add(await ExportJsonAsync(
            connection,
            root,
            "catalog/pack.json",
            "SELECT PackId, PackVersion, PackHash, AppliedUtc, ReportJson FROM DramaContentPackState ORDER BY PackId;",
            new HashSet<string>(StringComparer.Ordinal) { "ReportJson" },
            CancellationToken.None));
        files.Add(await ExportJsonAsync(
            connection,
            root,
            "catalog/active-catalog.json",
            """
            SELECT Kind, EntryId, Version, Scope, Status, Origin, PackVersion, Title, Description,
                   SourceJson, PayloadJson, PayloadHash, CreatedUtc, CreatedBy
            FROM DramaCatalogEntries
            WHERE Status = 'Active'
            ORDER BY Kind, EntryId, Scope, Version;
            """,
            new HashSet<string>(StringComparer.Ordinal) { "SourceJson", "PayloadJson" },
            CancellationToken.None));
        files.Add(await ExportJsonAsync(
            connection,
            root,
            "catalog/operator-history.json",
            """
            SELECT Kind, EntryId, Version, Scope, Status, Origin, PackVersion, Title, PayloadHash,
                   CreatedUtc, CreatedBy
            FROM DramaCatalogEntries
            WHERE Origin = 'Operator'
            ORDER BY Kind, EntryId, Version;
            """,
            new HashSet<string>(StringComparer.Ordinal),
            CancellationToken.None));
                }

                if (compact)
                {
                    var compactManifest = new EvidenceManifest(
                        "d527-evidence-compact/v1",
                        DateTime.UtcNow.ToString("o"),
                        sessionIds.Distinct(StringComparer.Ordinal).ToList(),
                        redactions,
                        files);
                    await File.WriteAllTextAsync(
                        Path.Combine(root, "manifest.json"),
                        JsonSerializer.Serialize(compactManifest, ManifestJson));
                    Console.WriteLine(
                        $"Exported compact D-527 Git evidence for {sessionIds.Count} session(s) to '{root}'. "
                        + "No full journals, snapshots, prompts or model payloads were read.");
                    return 0;
                }

        foreach (var sessionId in sessionIds.Distinct(StringComparer.Ordinal))
        {
            var safeId = SafeDirectoryName(sessionId);
            var sessionDir = Path.Combine(root, "sessions", safeId);
            Directory.CreateDirectory(sessionDir);

            var sessionCount = await ScalarCountAsync(
                connection,
                "SELECT COUNT(*) FROM DramaSessions WHERE SessionId = $id;",
                sessionId);
            if (sessionCount != 1)
            {
                throw new InvalidOperationException(
                    $"Drama session '{sessionId}' was not found. No partial bundle is considered complete.");
            }

            var json = new HashSet<string>(StringComparer.Ordinal)
            {
                "PinnedCatalogJson", "SettingsJson", "CompletionJson", "ResolvedSetupJson",
                "SeedJson", "DiagnosticsJson", "InputJson", "PlanJson", "IntentionsJson",
                "EligibilityJson", "DrawsJson", "RendersJson", "VerificationJson",
                "FactsJson", "DeltasJson", "FailureJson", "StateJson", "ArgsJson",
            };

            files.Add(await ExportJsonAsync(
                connection, root, $"sessions/{safeId}/session.json",
                """
                SELECT SessionId, ScenarioId, Status, SeedValue, PinnedCatalogJson, SettingsJson,
                       HeadStepIndex, HeadStateHash, ProjectionStepIndex, CompletionJson,
                       CreatedUtc, UpdatedUtc, ResolvedSetupJson, CompletionCleared
                FROM DramaSessions WHERE SessionId = $id;
                """,
                json, CancellationToken.None, sessionId));
            files.Add(await ExportJsonAsync(
                connection, root, $"sessions/{safeId}/genesis.json",
                """
                SELECT SessionId, Status, Mode, SeedJson, DiagnosticsJson, AcceptedBy, AcceptedUtc,
                       DerivedFromSessionId, CreatedUtc, UpdatedUtc
                FROM DramaGenesisSeeds WHERE SessionId = $id;
                """,
                json, CancellationToken.None, sessionId));
            files.Add(await ExportJsonAsync(
                connection, root, $"sessions/{safeId}/steps.json",
                """
                SELECT StepId, SessionId, StepIndex, Attempt, Status, Kind, ParentStepId, InputJson,
                       PlanJson, IntentionsJson, EligibilityJson, DrawsJson, RendersJson,
                       VerificationJson, FactsJson, DeltasJson, ClockStart, ClockEnd,
                       StateHashBefore, StateHashAfter, FailureJson, TurnId, CreatedUtc
                FROM DramaSteps WHERE SessionId = $id
                ORDER BY StepIndex, Attempt;
                """,
                json, CancellationToken.None, sessionId));
            files.Add(await ExportJsonAsync(
                connection, root, $"sessions/{safeId}/snapshots.json",
                """
                SELECT SessionId, StepIndex, StateHash, StateJson, CreatedUtc
                FROM DramaStateSnapshots WHERE SessionId = $id ORDER BY StepIndex;
                """,
                json, CancellationToken.None, sessionId));
            files.Add(await ExportJsonAsync(
                connection, root, $"sessions/{safeId}/facts.json",
                """
                SELECT FactId, SessionId, StepIndex, FactTypeId, ArgsJson, Provenance, Channel,
                       Truth, ClockMinute, IsMilestone, PlannedCheckId, EvidenceSpan
                FROM DramaFacts WHERE SessionId = $id ORDER BY StepIndex, FactId;
                """,
                json, CancellationToken.None, sessionId));
            files.Add(await ExportJsonAsync(
                connection, root, $"sessions/{safeId}/beliefs.json",
                """
                SELECT SessionId, HolderId, PropositionKey, BelievedValue, Confidence, Level,
                       AboutAgentId, Pretence, SourceFactId, StepIndex
                FROM DramaBeliefs WHERE SessionId = $id ORDER BY HolderId, PropositionKey;
                """,
                json, CancellationToken.None, sessionId));
            files.Add(await ExportJsonAsync(
                connection, root, $"sessions/{safeId}/llm-calls.json",
                """
                SELECT CallId, SessionId, StepId, Role, Purpose, Attempt, ModelIdentifier,
                       ProviderName, LENGTH(RequestJson) AS requestBytes,
                                              RequestJson IS NULL AS requestWasEmpty, LENGTH(ResponseText) AS responseBytes,
                                              LENGTH(ParsedJson) AS parsedBytes, DurationMs, CreatedUtc, CompactedUtc
                FROM DramaLlmCalls WHERE SessionId = $id ORDER BY CreatedUtc, CallId;
                """,
                json, CancellationToken.None, sessionId));
            files.Add(await ExportJsonAsync(
                connection, root, $"sessions/{safeId}/debug-events.json",
                """
                SELECT EventKind, Severity, ActorName, Summary, CreatedUtc
                FROM RolePlayDebugEvents
                WHERE SessionId = $id
                  AND EventKind NOT LIKE '%Prompt%'
                ORDER BY CreatedUtc;
                """,
                json, CancellationToken.None, sessionId));
        }

        var manifest = new EvidenceManifest(
            "d527-evidence/v1",
            DateTime.UtcNow.ToString("o"),
            sessionIds.Distinct(StringComparer.Ordinal).ToList(),
            redactions,
            files);
        await File.WriteAllTextAsync(
            Path.Combine(root, "manifest.json"),
            JsonSerializer.Serialize(manifest, ManifestJson));

        Console.WriteLine(
            $"Exported {sessionIds.Count} session(s) + active catalog to '{root}' ({files.Count} files). "
            + "Full LLM request prompts and debug metadata were omitted.");
        return 0;
    }

    private static async Task<EvidenceFile> ExportJsonAsync(
        SqliteConnection connection,
        string root,
        string relativePath,
        string sql,
        IReadOnlySet<string> jsonColumns,
        CancellationToken cancellationToken,
                string? sessionId = null,
                IReadOnlyDictionary<string, string>? parameters = null)
    {
        var path = Path.Combine(root, relativePath.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        if (sessionId is not null)
        {
            command.Parameters.AddWithValue("$id", sessionId);
        }

                if (parameters is not null)
                {
                    foreach (var pair in parameters)
                    {
                        command.Parameters.AddWithValue(pair.Key, pair.Value);
                    }
                }

        long rows = 0;
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
        await using (var stream = File.Create(path))
        await using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            writer.WriteStartArray();
            while (await reader.ReadAsync(cancellationToken))
            {
                rows++;
                writer.WriteStartObject();
                for (var index = 0; index < reader.FieldCount; index++)
                {
                    var name = reader.GetName(index);
                    writer.WritePropertyName(name);
                    if (reader.IsDBNull(index))
                    {
                        writer.WriteNullValue();
                        continue;
                    }

                    if (jsonColumns.Contains(name))
                    {
                        var text = reader.GetString(index);
                                            if (text.Length > 0)
                                            {
                                                try
                                                {
                                                    using var document = JsonDocument.Parse(text);
                                                    document.RootElement.WriteTo(writer);
                                                    continue;
                                                }
                                                catch (JsonException)
                                                {
                                                    // Empty-string columns (for example an old ResolvedSetupJson) are data, not
                                                    // malformed JSON. Preserve the exact text rather than dropping it.
                                                }
                                            }

                                            writer.WriteStringValue(text);
                        continue;
                    }

                    var value = reader.GetValue(index);
                    switch (value)
                    {
                        case string text:
                            writer.WriteStringValue(text);
                            break;
                        case long number:
                            writer.WriteNumberValue(number);
                            break;
                        case int number:
                            writer.WriteNumberValue(number);
                            break;
                        case double number:
                            writer.WriteNumberValue(number);
                            break;
                        case decimal number:
                            writer.WriteNumberValue(number);
                            break;
                        case bool flag:
                            writer.WriteBooleanValue(flag);
                            break;
                        default:
                            writer.WriteStringValue(Convert.ToString(
                                value,
                                System.Globalization.CultureInfo.InvariantCulture));
                            break;
                    }
                }

                writer.WriteEndObject();
            }

            writer.WriteEndArray();
        }

        var info = new FileInfo(path);
        return new EvidenceFile(relativePath, rows, info.Length, Sha256(path));
    }

    private static async Task<long> ScalarCountAsync(SqliteConnection connection, string sql, string sessionId)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddWithValue("$id", sessionId);
        return (long)(await command.ExecuteScalarAsync() ?? 0L);
    }

    private static string SafeDirectoryName(string sessionId)
    {
        var chars = sessionId
            .Select(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_' ? character : '_')
            .ToArray();
        return new string(chars);
    }

    private static string Sha256(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }
}

internal sealed record EvidenceManifest(
    string Format,
    string ExportedUtc,
    IReadOnlyList<string> SessionIds,
    IReadOnlyList<string> Redactions,
    IReadOnlyList<EvidenceFile> Files);

internal sealed record EvidenceFile(
    string Path,
    long Rows,
    long Bytes,
    string Sha256);