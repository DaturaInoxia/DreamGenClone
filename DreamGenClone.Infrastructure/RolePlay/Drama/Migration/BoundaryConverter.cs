using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// CP-1 (D): migrates the two boundary sources of CONTENT-S2 section 3.7 into <c>BoundaryRule</c> entries:
/// <list type="bullet">
/// <item><c>boundary.no-same-sex</c> — the prompt primer's global hard constraint (code-held content, not a table).</item>
/// <item><c>boundary.deal-breaker.&lt;catalogId&gt;</c> — one per <c>ThemePreferences</c> row with
/// <c>Tier = 'HardDealBreaker'</c>, joined to <c>ThemeCatalog</c> for its keyword tags.</item>
/// </list>
/// Deterministic: same rows -> byte-identical payload JSON. Zero deal-breaker rows is reported, not an error.
/// </summary>
public static class BoundaryConverter
{
    private const string NoSameSexEntryId = "boundary.no-same-sex";

    /// <summary>
    /// BOUNDARY-PROSE (2026-11-22): the no-same-sex rule's concrete must-not clause. The tag filter only blocks
    /// storylets carrying the tag; this is the half the WRITER is told and the verifier/extraction match. One constant,
    /// written into every same-sex rule's payload, so the shipped rule and an operator's "gay" deal-breaker state the
    /// same prohibition in the same words.
    /// </summary>
    private const string SameSexClause =
        "any contact or kiss between two men; a man's mouth on another man's mouth or body";

    /// <summary>
    /// BOUNDARY-PROSE (2026-11-22): the concrete contact constructions the deterministic matcher flags when two men are
    /// the participants. Bare body-part nouns and bare touch verbs are deliberately absent: "a man's mouth" in a
    /// non-contact sentence and a platonic "hand on the shoulder" are permitted by the rule's own description, so only an
    /// intimate contact construction counts. Verb forms are listed explicitly (the payload is data, not a stemmer).
    /// </summary>
    private static readonly IReadOnlyList<string> SameSexLexicon =
    [
        "kiss", "kissed", "kisses", "kissing",
        "mouth on", "mouth against", "mouth met", "mouths met",
        "lips on", "lips against", "lips met", "lips pressed",
        "tongue on", "tongue against", "tongues met",
        "caress", "caressed", "fondle", "fondled", "grope", "groped", "groping",
        "ground against",
    ];

    /// <summary>Whether a rule is the no-same-sex prohibition, from its name/keywords (the free-form and catalog paths).</summary>
    private static bool IsSameSex(params string?[] values)
    {
        foreach (var value in values)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                continue;
            }

            var normalized = value.Trim().ToLowerInvariant();
            if (normalized.Contains("same-sex", StringComparison.Ordinal)
                || normalized.Contains("same sex", StringComparison.Ordinal)
                || normalized.Contains("gay", StringComparison.Ordinal)
                || normalized.Contains("homosexual", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    public static async Task<IReadOnlyList<ContentPackEntry>> ConvertAsync(SqliteConnection connection, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(connection);

        var entries = new List<ContentPackEntry>
        {
            ConvertNoSameSex(),
        };

        entries.AddRange(await ConvertDealBreakersAsync(connection, ct).ConfigureAwait(false));
        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    /// <summary>The primer's global hard constraint (SystemPrimerSlot.cs): no same-sex content.</summary>
    private static ContentPackEntry ConvertNoSameSex()
    {
        const string description = "No same-sex content: all sexual and romantic content is strictly heterosexual; physical contact between male characters is limited to non-sexual, platonic gestures.";

        var payload = new BoundaryRule(
            new GlobalBoundaryScope(),
            BoundaryKind.Tag,
            Tags: ["same-sex"],
            Predicate: null,
            Lexicon: SameSexLexicon,
            Clause: SameSexClause,
            Sex: BoundaryRule.SameSex);

        return new ContentPackEntry(
            CatalogKinds.BoundaryRule,
            NoSameSexEntryId,
            "Global",
            "No same-sex content",
            description,
            MigrationCommon.Source(MigrationCommon.Corpus("SystemPrimerSlot.cs", "no-same-sex", "prompt primer global hard constraint")),
            MigrationCommon.Serialize(payload));
    }

    private static async Task<List<ContentPackEntry>> ConvertDealBreakersAsync(SqliteConnection connection, CancellationToken ct)
    {
        var catalog = await LoadCatalogAsync(connection, ct).ConfigureAwait(false);
        var preferences = await LoadPreferencesAsync(connection, ct).ConfigureAwait(false);

        var entries = new List<ContentPackEntry>();
        foreach (var preference in preferences)
        {
            if (string.IsNullOrWhiteSpace(preference.CatalogId))
            {
                // A free-form deal-breaker with no ThemeCatalog link (the operator entered a name only): the
                // preference's own name supplies the blocked tag, so it still becomes a real boundary rule.
                var freeSlug = Slug(preference.Name);
                var freeTags = new[] { freeSlug };
                var freeDescription = string.IsNullOrWhiteSpace(preference.Description)
                    ? $"Hard deal-breaker '{preference.Name}' (blocked content tags: {freeSlug})."
                    : preference.Description;
                // BOUNDARY-PROSE (2026-11-22): a free-form same-sex/gay deal-breaker is the SAME prohibition as the
                // primer rule, so it carries the same clause, lexicon and pair constraint; the tag filter stays as it was.
                var freeSameSex = IsSameSex(preference.Name, preference.Description, freeSlug);
                var freePayload = new BoundaryRule(
                    new GlobalBoundaryScope(),
                    BoundaryKind.Tag,
                    Tags: freeTags,
                    Predicate: null,
                    Lexicon: freeSameSex ? SameSexLexicon : null,
                    Clause: freeSameSex ? SameSexClause : null,
                    Sex: freeSameSex ? BoundaryRule.SameSex : null);
                entries.Add(new ContentPackEntry(
                    CatalogKinds.BoundaryRule,
                    $"boundary.deal-breaker.{freeSlug}",
                    "Global",
                    preference.Name,
                    freeDescription,
                    MigrationCommon.Source(MigrationCommon.Legacy("ThemePreferences", preference.Id, "HardDealBreaker")),
                    MigrationCommon.Serialize(freePayload)));
                continue;
            }

            if (!catalog.TryGetValue(preference.CatalogId, out var entry))
            {
                throw new DramaConfigurationException(
                    "DRAMA-SEED-001",
                    $"BoundaryConverter: ThemePreferences#{preference.Id} ('{preference.Name}') references unknown ThemeCatalog id '{preference.CatalogId}'.");
            }

            if (entry.Keywords.Count == 0)
            {
                throw new DramaConfigurationException(
                    "DRAMA-SEED-001",
                    $"BoundaryConverter: ThemeCatalog#{entry.Id} ('{entry.Label}') has no keywords for the HardDealBreaker boundary.");
            }

            // BOUNDARY-PROSE (2026-11-22): the same prohibition when the catalog row names the same-sex theme.
            var catalogSameSex = IsSameSex(preference.Name, preference.Description, entry.Label, string.Join(" ", entry.Keywords));
            var payload = new BoundaryRule(
                new GlobalBoundaryScope(),
                BoundaryKind.Tag,
                Tags: entry.Keywords,
                Predicate: null,
                Lexicon: catalogSameSex ? SameSexLexicon : null,
                Clause: catalogSameSex ? SameSexClause : null,
                Sex: catalogSameSex ? BoundaryRule.SameSex : null);

            string description;
            if (string.IsNullOrWhiteSpace(preference.Description))
            {
                description = $"Hard deal-breaker '{preference.Name}' (blocked content tags: {string.Join(", ", entry.Keywords)}).";
            }
            else
            {
                description = preference.Description;
            }

            entries.Add(new ContentPackEntry(
                CatalogKinds.BoundaryRule,
                $"boundary.deal-breaker.{preference.CatalogId}",
                "Global",
                preference.Name,
                description,
                MigrationCommon.Source(
                    MigrationCommon.Legacy("ThemePreferences", preference.Id, "HardDealBreaker"),
                    MigrationCommon.Legacy("ThemeCatalog", entry.Id, entry.Label)),
                MigrationCommon.Serialize(payload)));
        }

        return entries;
    }

    private sealed record CatalogRow(string Id, string Label, string Description, IReadOnlyList<string> Keywords);

    private sealed record PreferenceRow(string Id, string Name, string Description, string Tier, string CatalogId);

    private static async Task<SortedDictionary<string, CatalogRow>> LoadCatalogAsync(SqliteConnection connection, CancellationToken ct)
    {
        var catalog = new SortedDictionary<string, CatalogRow>(StringComparer.Ordinal);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, Label, Description, Keywords FROM ThemeCatalog ORDER BY Id";
        await using var reader = await command.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await reader.ReadAsync(ct).ConfigureAwait(false))
        {
            var id = reader.GetString(0);
            var keywords = ParseKeywords(id, reader.GetString(3));
            catalog[id] = new CatalogRow(id, reader.GetString(1), reader.GetString(2), keywords);
        }

        return catalog;
    }

    private static async Task<List<PreferenceRow>> LoadPreferencesAsync(SqliteConnection connection, CancellationToken ct)
    {
        var preferences = new List<PreferenceRow>();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Id, Name, Description, Tier, CatalogId
            FROM ThemePreferences
            WHERE Tier = 'HardDealBreaker'
            ORDER BY Id
            """;
        await using var reader = await command.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await reader.ReadAsync(ct).ConfigureAwait(false))
        {
            preferences.Add(new PreferenceRow(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetString(4)));
        }

        return preferences;
    }

    private static string Slug(string value)
    {
        var builder = new System.Text.StringBuilder(value.Length);
        foreach (var ch in value.Trim().ToLowerInvariant())
        {
            if (char.IsAsciiLetterOrDigit(ch))
            {
                builder.Append(ch);
            }
            else if (builder.Length > 0 && builder[^1] != '-')
            {
                builder.Append('-');
            }
        }

        var slug = builder.ToString().TrimEnd('-');
        return slug.Length == 0 ? "deal-breaker" : slug;
    }

    private static IReadOnlyList<string> ParseKeywords(string catalogId, string keywordsJson)
    {
        List<string> keywords;
        try
        {
            keywords = JsonSerializer.Deserialize<List<string>>(keywordsJson, DramaJson.Options);
        }
        catch (JsonException ex)
        {
            throw new DramaConfigurationException(
                "DRAMA-SEED-001",
                $"BoundaryConverter: ThemeCatalog#{catalogId} has invalid Keywords JSON: {ex.Message}");
        }

        if (keywords is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-SEED-001",
                $"BoundaryConverter: ThemeCatalog#{catalogId} Keywords must be a JSON array of strings.");
        }

        return keywords;
    }
}
