using DreamGenClone.Application.RolePlay;
using DreamGenClone.Application.StoryAnalysis;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.StoryAnalysis;
using DreamGenClone.Infrastructure.Configuration;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

namespace DreamGenClone.Infrastructure.RolePlay;

/// <summary>
/// SQLite persistence for the stat-driven wardrobe lean rules (B-196 D11), plus the one-time seed of the
/// operator-confirmed starting rules.
/// </summary>
/// <remarks>
/// Validation is at the persistence boundary and again at read time: an unknown stat name, an out-of-range threshold,
/// an undefined comparison or an unknown hint bit is refused by name — a rule the evaluator cannot recognise would
/// silently never match, which is worse than a hard failure.
/// </remarks>
public sealed class WardrobeLeanRuleRepository : IWardrobeLeanRuleRepository
{
    private const string SeedMarkerKey = "WardrobeLeanRules.Seeded";

    private readonly string _connectionString;

    public WardrobeLeanRuleRepository(IOptions<PersistenceOptions> options)
    {
        _connectionString = options.Value.ConnectionString;
    }

    public async Task<IReadOnlyList<WardrobeLeanRule>> ListAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken);
        return await ListAsync(connection, cancellationToken);
    }

    public async Task<WardrobeLeanRule> AddAsync(WardrobeLeanRule rule, CancellationToken cancellationToken = default)
    {
        Validate(rule);
        await using var connection = await OpenAsync(cancellationToken);
        await InsertAsync(connection, rule, cancellationToken);
        return await RequireAsync(connection, rule.Id.Trim(), cancellationToken);
    }

    public async Task<WardrobeLeanRule> UpdateAsync(WardrobeLeanRule rule, CancellationToken cancellationToken = default)
    {
        Validate(rule);
        Require(rule.Id, "Wardrobe lean rule id");
        await using var connection = await OpenAsync(cancellationToken);
        await RequireAsync(connection, rule.Id.Trim(), cancellationToken);
        await using var update = connection.CreateCommand();
        update.CommandText = """
            UPDATE WardrobeLeanRules
            SET TargetRole = $role, StatName = $stat, Comparison = $comparison, Threshold = $threshold,
                PreferHints = $hints, SortOrder = $sortOrder
            WHERE Id = $id;
            """;
        update.Parameters.AddWithValue("$role", WardrobeLeanRuleEvaluator.NormalizeRole(rule.TargetRole));
        update.Parameters.AddWithValue("$stat", rule.StatName.Trim());
        update.Parameters.AddWithValue("$comparison", rule.Comparison.ToString());
        update.Parameters.AddWithValue("$threshold", rule.Threshold);
        update.Parameters.AddWithValue("$hints", (int)rule.PreferHints);
        update.Parameters.AddWithValue("$sortOrder", rule.SortOrder);
        update.Parameters.AddWithValue("$id", rule.Id.Trim());
        await update.ExecuteNonQueryAsync(cancellationToken);
        return await RequireAsync(connection, rule.Id.Trim(), cancellationToken);
    }

    public async Task RemoveAsync(string ruleId, CancellationToken cancellationToken = default)
    {
        Require(ruleId, "Wardrobe lean rule id");
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM WardrobeLeanRules WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", ruleId.Trim());
        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
            throw new InvalidOperationException($"Wardrobe lean rule '{ruleId.Trim()}' was not found, so it cannot be removed.");
    }

    public async Task ReorderAsync(IReadOnlyList<string> ruleIdsInOrder, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ruleIdsInOrder);
        await using var connection = await OpenAsync(cancellationToken);
        var existing = await ListAsync(connection, cancellationToken);
        var existingIds = existing.Select(rule => rule.Id).ToHashSet(StringComparer.Ordinal);
        var submitted = ruleIdsInOrder.Select(id => id.Trim()).ToHashSet(StringComparer.Ordinal);
        if (existingIds.Count != submitted.Count || !existingIds.SetEquals(submitted))
            throw new InvalidOperationException(
                "Reordering wardrobe lean rules requires exactly the current rules, in the new order.");

        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        for (var index = 0; index < ruleIdsInOrder.Count; index++)
        {
            await using var update = connection.CreateCommand();
            update.Transaction = transaction;
            update.CommandText = "UPDATE WardrobeLeanRules SET SortOrder = $sortOrder WHERE Id = $id;";
            update.Parameters.AddWithValue("$sortOrder", index);
            update.Parameters.AddWithValue("$id", ruleIdsInOrder[index].Trim());
            await update.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<WardrobeLeanRule>> EnsureSeededAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken);
        var seeded = await IsSeededAsync(connection, cancellationToken);
        if (!seeded)
        {
            foreach (var rule in StartingRules())
            {
                await InsertAsync(connection, rule, cancellationToken);
            }

            await using var marker = connection.CreateCommand();
            marker.CommandText = """
                INSERT INTO AppMetadata (Key, Value, UpdatedUtc) VALUES ($key, $value, $updatedUtc)
                ON CONFLICT(Key) DO UPDATE SET Value = $value, UpdatedUtc = $updatedUtc;
                """;
            marker.Parameters.AddWithValue("$key", SeedMarkerKey);
            marker.Parameters.AddWithValue("$value", DateTime.UtcNow.ToString("O"));
            marker.Parameters.AddWithValue("$updatedUtc", DateTime.UtcNow.ToString("O"));
            await marker.ExecuteNonQueryAsync(cancellationToken);
        }

        return await ListAsync(connection, cancellationToken);
    }

    /// <summary>
    /// The operator-confirmed starting rules (2026-11-12): the wife leans modest when desire or self-respect is very
    /// low (≤25), and revealing — or exhibition-friendly — when desire or exhibitionism runs high (≥50). Visible,
    /// editable rows; seeding happens once and never overwrites operator edits.
    /// </summary>
    public static IReadOnlyList<WardrobeLeanRule> StartingRules() =>
    [
        new WardrobeLeanRule
        {
            TargetRole = "Wife", StatName = "Desire",
            Comparison = WardrobeLeanComparison.AtOrBelow, Threshold = 25,
            PreferHints = WardrobeGarmentHint.Modest, SortOrder = 0
        },
        new WardrobeLeanRule
        {
            TargetRole = "Wife", StatName = "SelfRespect",
            Comparison = WardrobeLeanComparison.AtOrBelow, Threshold = 25,
            PreferHints = WardrobeGarmentHint.Modest, SortOrder = 1
        },
        new WardrobeLeanRule
        {
            TargetRole = "Wife", StatName = "Desire",
            Comparison = WardrobeLeanComparison.AtOrAbove, Threshold = 50,
            PreferHints = WardrobeGarmentHint.Revealing, SortOrder = 2
        },
        new WardrobeLeanRule
        {
            TargetRole = "Wife", StatName = "Exhibitionism",
            Comparison = WardrobeLeanComparison.AtOrAbove, Threshold = 50,
            PreferHints = WardrobeGarmentHint.Revealing | WardrobeGarmentHint.ExhibitionFriendly, SortOrder = 3
        }
    ];

    /// <summary>
    /// The one validation owner for a rule's fields: the stat must be a canonical adaptive stat or a behavioral
    /// dimension, the threshold 0–100, the comparison defined, the hints a known mask. The UI and the evaluator both
    /// read through this, so a rule that cannot be evaluated cannot be stored.
    /// </summary>
    public static void Validate(WardrobeLeanRule rule)
    {
        ArgumentNullException.ThrowIfNull(rule);
        Require(rule.TargetRole, "Wardrobe lean rule target role");
        Require(rule.StatName, "Wardrobe lean rule stat name");

        var knownStats = AdaptiveStatCatalog.CanonicalStatNames
            .Concat(BehavioralDimensionCatalog.AllDimensionNames)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (!knownStats.Contains(rule.StatName.Trim()))
            throw new InvalidOperationException(
                $"'{rule.StatName.Trim()}' is not a canonical adaptive stat or a behavioral dimension, so a wardrobe "
                + "lean rule cannot match on it.");

        if (rule.Threshold is < 0 or > 100)
            throw new InvalidOperationException(
                $"A wardrobe lean rule threshold must be 0–100 (got {rule.Threshold}).");

        if (!Enum.IsDefined(rule.Comparison))
            throw new InvalidOperationException($"'{rule.Comparison}' is not a wardrobe lean comparison.");

        WardrobeGarmentHintCatalog.Validate(rule.PreferHints);
        if (rule.PreferHints == WardrobeGarmentHint.None)
            throw new InvalidOperationException("A wardrobe lean rule must prefer at least one garment hint.");
    }

    private static async Task<bool> IsSeededAsync(SqliteConnection connection, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM AppMetadata WHERE Key = $key;";
        command.Parameters.AddWithValue("$key", SeedMarkerKey);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken)) > 0;
    }

    private static async Task InsertAsync(
        SqliteConnection connection,
        WardrobeLeanRule rule,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO WardrobeLeanRules (Id, TargetRole, StatName, Comparison, Threshold, PreferHints, SortOrder, CreatedUtc)
            VALUES ($id, $role, $stat, $comparison, $threshold, $hints, $sortOrder, $createdUtc);
            """;
        command.Parameters.AddWithValue("$id", rule.Id.Trim());
        command.Parameters.AddWithValue("$role", WardrobeLeanRuleEvaluator.NormalizeRole(rule.TargetRole));
        command.Parameters.AddWithValue("$stat", rule.StatName.Trim());
        command.Parameters.AddWithValue("$comparison", rule.Comparison.ToString());
        command.Parameters.AddWithValue("$threshold", rule.Threshold);
        command.Parameters.AddWithValue("$hints", (int)rule.PreferHints);
        command.Parameters.AddWithValue("$sortOrder", rule.SortOrder);
        command.Parameters.AddWithValue("$createdUtc", rule.CreatedUtc.ToString("O"));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task<WardrobeLeanRule> RequireAsync(
        SqliteConnection connection,
        string id,
        CancellationToken cancellationToken)
    {
        var rules = await ListAsync(connection, cancellationToken);
        var rule = rules.FirstOrDefault(item => string.Equals(item.Id, id, StringComparison.Ordinal));
        return rule ?? throw new InvalidOperationException($"Wardrobe lean rule '{id}' was not found after being saved.");
    }

    private static async Task<IReadOnlyList<WardrobeLeanRule>> ListAsync(
        SqliteConnection connection,
        CancellationToken cancellationToken)
    {
        var results = new List<WardrobeLeanRule>();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Id, TargetRole, StatName, Comparison, Threshold, PreferHints, SortOrder, CreatedUtc
            FROM WardrobeLeanRules ORDER BY SortOrder, CreatedUtc;
            """;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var id = reader.GetString(0);
            results.Add(new WardrobeLeanRule
            {
                Id = id,
                TargetRole = reader.GetString(1),
                StatName = reader.GetString(2),
                Comparison = ParseComparison(reader.GetString(3), id),
                Threshold = reader.GetInt32(4),
                PreferHints = (WardrobeGarmentHint)reader.GetInt32(5),
                SortOrder = reader.GetInt32(6),
                CreatedUtc = DateTime.Parse(reader.GetString(7))
            });
        }

        return results;
    }

    private static WardrobeLeanComparison ParseComparison(string value, string ruleId) =>
        Enum.TryParse<WardrobeLeanComparison>(value, out var comparison) && Enum.IsDefined(comparison)
            ? comparison
            : throw new InvalidOperationException(
                $"Wardrobe lean rule '{ruleId}' carries an unknown comparison '{value}'; the stored rules are invalid.");

    private static void Require(string value, string name)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new InvalidOperationException($"{name} is required.");
    }

    private async Task<SqliteConnection> OpenAsync(CancellationToken cancellationToken)
    {
        var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);
        return connection;
    }

    private static async Task EnsureSchemaAsync(SqliteConnection connection, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS AppMetadata (
                Key TEXT PRIMARY KEY,
                Value TEXT NOT NULL,
                UpdatedUtc TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS WardrobeLeanRules (
                Id          TEXT PRIMARY KEY,
                TargetRole  TEXT NOT NULL,
                StatName    TEXT NOT NULL,
                Comparison  TEXT NOT NULL,
                Threshold   INTEGER NOT NULL CHECK (Threshold BETWEEN 0 AND 100),
                PreferHints INTEGER NOT NULL,
                SortOrder   INTEGER NOT NULL DEFAULT 0,
                CreatedUtc  TEXT NOT NULL
            );
            CREATE INDEX IF NOT EXISTS IX_WardrobeLeanRules_Role
                ON WardrobeLeanRules (TargetRole, SortOrder);
            """;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
