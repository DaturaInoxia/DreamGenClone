using System.Globalization;
using System.Text.Json;
using DreamGenClone.Application.RolePlay;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Infrastructure.Configuration;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

namespace DreamGenClone.Infrastructure.RolePlay;

/// <summary>
/// SQLite persistence for the app-wide scene asset library. Self-contained schema creation mirrors
/// the other RP repositories. Assets are free-floating rows (not scoped to a character) so the same
/// library can back identity packs, locations, and wardrobe packs.
/// </summary>
public sealed class SceneAssetRepository : ISceneAssetRepository, ILocationImageAnalysisStore
{
    private readonly string _connectionString;

    public SceneAssetRepository(IOptions<PersistenceOptions> options)
    {
        _connectionString = options.Value.ConnectionString;
    }

    public async Task<SceneAsset?> GetAsync(string assetId, CancellationToken cancellationToken = default)
    {
        Require(assetId, "Asset id");

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {AssetSelectColumns} FROM SceneAssets WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", assetId.Trim());

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return ReadAsset(reader);
    }

    public async Task<IReadOnlyList<SceneAsset>> ListAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {AssetSelectColumns} FROM SceneAssets ORDER BY CreatedUtc DESC;";

        var results = new List<SceneAsset>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(ReadAsset(reader));
        }

        return results;
    }

    /// <inheritdoc />
    public async Task<SceneAsset?> GetCharacterPosesContainerAsync(
        string characterProfileId, CancellationToken cancellationToken = default)
    {
        Require(characterProfileId, "Character profile id");
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {AssetSelectColumns} FROM SceneAssets WHERE Type = $type AND CharacterProfileId = $characterId ORDER BY CreatedUtc DESC LIMIT 1;";
        command.Parameters.AddWithValue("$type", SceneAssetType.CharacterPoses.ToString());
        command.Parameters.AddWithValue("$characterId", characterProfileId.Trim());

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadAsset(reader) : null;
    }

    public async Task<IReadOnlyList<SceneAsset>> ListByPackAsync(
        string identityPackId, CancellationToken cancellationToken = default)
    {
        Require(identityPackId, "Identity pack id");

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {AssetSelectColumns} FROM SceneAssets WHERE IdentityPackId = $packId ORDER BY CreatedUtc ASC;";
        command.Parameters.AddWithValue("$packId", identityPackId.Trim());

        var results = new List<SceneAsset>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(ReadAsset(reader));
        }

        return results;
    }

    public async Task<IReadOnlyList<SceneAsset>> ListByCandidateBatchAsync(
        string candidateBatchId, CancellationToken cancellationToken = default)
    {
        Require(candidateBatchId, "Candidate batch id");

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {AssetSelectColumns} FROM SceneAssets WHERE CandidateBatchId = $candidateBatchId ORDER BY CreatedUtc ASC;";
        command.Parameters.AddWithValue("$candidateBatchId", candidateBatchId.Trim());

        var results = new List<SceneAsset>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(ReadAsset(reader));
        }

        return results;
    }

    public async Task<SceneAssetImage?> GetImageAsync(
        string imageId, CancellationToken cancellationToken = default)
    {
        Require(imageId, "Image id");

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = $"{ImageSelectSql} WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", imageId.Trim());
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadImage(reader) : null;
    }

    public async Task<IReadOnlyList<SceneAssetImage>> ListImagesAsync(
        string assetId, CancellationToken cancellationToken = default)
    {
        Require(assetId, "Asset id");

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = $"{ImageSelectSql} WHERE AssetId = $assetId ORDER BY CreatedUtc DESC, Id DESC;";
        command.Parameters.AddWithValue("$assetId", assetId.Trim());
        var images = new List<SceneAssetImage>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken)) images.Add(ReadImage(reader));
        return images;
    }

    public async Task<IReadOnlyList<SceneAssetImage>> ListImagesByCandidateBatchAsync(
        string candidateBatchId, CancellationToken cancellationToken = default)
    {
        Require(candidateBatchId, "Candidate batch id");
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = $"{ImageSelectSql} WHERE CandidateBatchId = $candidateBatchId ORDER BY CreatedUtc ASC, Id ASC;";
        command.Parameters.AddWithValue("$candidateBatchId", candidateBatchId.Trim());
        var images = new List<SceneAssetImage>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken)) images.Add(ReadImage(reader));
        return images;
    }

    public async Task UpsertImageAsync(
        SceneAssetImage image, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(image);
        Require(image.Id, "Image id");
        Require(image.AssetId, "Asset id");

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO SceneAssetImages (
                Id, AssetId, Kind, Status, Prompt, SourceImageId, ModelSnapshotJson,
                AssociationMetadataJson, FileRelativePath, MediaType, Width, Height, ByteLength,
                Sha256, ErrorMessage, SourceProvenanceJson, ProductionApprovalStatus, ConsentState,
                LicenseState, LicenseLabel, ApprovedUseScope, ContentPolicyKey,
                CompatibilityMetadataJson, ProductionVersion, CandidateBatchId, CandidateDecision, CandidateNotes, CreatedUtc, StartedUtc, CompletedUtc, UpdatedUtc, ValidationResultJson, PipelineStepsJson, NegativePrompt, PromptCompilerId, Seed, TagsJson, DisplayName, GateResultsJson, SentInstructionSnapshot, ImportedFromImageId)
            VALUES (
                $id, $assetId, $kind, $status, $prompt, $sourceImageId, $modelSnapshotJson,
                $associationMetadataJson, $fileRelativePath, $mediaType, $width, $height, $byteLength,
                $sha256, $errorMessage, $sourceProvenanceJson, $productionApprovalStatus, $consentState,
                $licenseState, $licenseLabel, $approvedUseScope, $contentPolicyKey,
                $compatibilityMetadataJson, $productionVersion, $candidateBatchId, $candidateDecision, $candidateNotes, $createdUtc, $startedUtc, $completedUtc, $updatedUtc, $validationResultJson, $pipelineStepsJson, $negativePrompt, $promptCompilerId, $seed, $tagsJson, $displayName, $gateResultsJson, $sentInstructionSnapshot, $importedFromImageId)
            ON CONFLICT(Id) DO UPDATE SET
                Status = excluded.Status,
                ModelSnapshotJson = excluded.ModelSnapshotJson,
                AssociationMetadataJson = excluded.AssociationMetadataJson,
                FileRelativePath = excluded.FileRelativePath,
                MediaType = excluded.MediaType,
                Width = excluded.Width,
                Height = excluded.Height,
                ByteLength = excluded.ByteLength,
                Sha256 = excluded.Sha256,
                ErrorMessage = excluded.ErrorMessage,
                SourceProvenanceJson = excluded.SourceProvenanceJson,
                ProductionApprovalStatus = excluded.ProductionApprovalStatus,
                ConsentState = excluded.ConsentState,
                LicenseState = excluded.LicenseState,
                LicenseLabel = excluded.LicenseLabel,
                ApprovedUseScope = excluded.ApprovedUseScope,
                ContentPolicyKey = excluded.ContentPolicyKey,
                CompatibilityMetadataJson = excluded.CompatibilityMetadataJson,
                ProductionVersion = excluded.ProductionVersion,
                CandidateBatchId = excluded.CandidateBatchId,
                CandidateDecision = excluded.CandidateDecision,
                CandidateNotes = excluded.CandidateNotes,
                StartedUtc = excluded.StartedUtc,
                CompletedUtc = excluded.CompletedUtc,
                UpdatedUtc = excluded.UpdatedUtc,
                ValidationResultJson = excluded.ValidationResultJson,
                PipelineStepsJson = excluded.PipelineStepsJson,
                NegativePrompt = excluded.NegativePrompt,
                PromptCompilerId = excluded.PromptCompilerId,
                Seed = excluded.Seed,
                GateResultsJson = excluded.GateResultsJson,
                SentInstructionSnapshot = excluded.SentInstructionSnapshot
            """;
        AddImageParameters(command, image);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task SetImageCandidateDecisionAsync(
        string imageId,
        SceneAssetCandidateDecision decision,
        string? notes,
        CancellationToken cancellationToken = default)
    {
        Require(imageId, "Image id");
        if (!Enum.IsDefined(decision))
            throw new InvalidOperationException("A valid asset candidate decision is required.");
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "UPDATE SceneAssetImages SET CandidateDecision = $decision, CandidateNotes = $notes, UpdatedUtc = $updatedUtc WHERE Id = $id AND CandidateBatchId IS NOT NULL;";
        command.Parameters.AddWithValue("$decision", decision.ToString());
        command.Parameters.AddWithValue("$notes", (object?)notes?.Trim() ?? DBNull.Value);
        command.Parameters.AddWithValue("$updatedUtc", DateTime.UtcNow.ToString("O"));
        command.Parameters.AddWithValue("$id", imageId.Trim());
        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
            throw new InvalidOperationException($"Scene asset image '{imageId}' is not a candidate in a review batch.");
    }

    /// <summary>
    /// Records what a vision model found in a LOCATION image, or clears it when the analysis is null (B-160).
    /// </summary>
    /// <remarks>
    /// The ONE writer of the three analysis columns. They are deliberately absent from the image upsert, so no ordinary
    /// save of an image row can carry a stale reading forward or wipe a fresh one: the completion path, the approval
    /// path and the tag editor all write the columns they own and leave these alone.
    /// </remarks>
    public async Task SaveAsync(
        string imageId,
        LocationImageAnalysis? analysis,
        CancellationToken cancellationToken = default)
    {
        Require(imageId, "Image id");

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE SceneAssetImages
            SET LocationAnalysisJson = $analysisJson,
                LocationAnalyzedSha256 = $analyzedSha256,
                LocationAnalyzedUtc = $analyzedUtc,
                UpdatedUtc = $updatedUtc
            WHERE Id = $id;
            """;
        command.Parameters.AddWithValue(
            "$analysisJson",
            analysis is null ? DBNull.Value : LocationImageAnalysisJson.Write(analysis));
        command.Parameters.AddWithValue(
            "$analyzedSha256",
            (object?)analysis?.AnalyzedSha256 ?? DBNull.Value);
        command.Parameters.AddWithValue(
            "$analyzedUtc",
            analysis is null ? DBNull.Value : analysis.AnalyzedUtc.ToString("O"));
        command.Parameters.AddWithValue("$updatedUtc", DateTime.UtcNow.ToString("O"));
        command.Parameters.AddWithValue("$id", imageId.Trim());

        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
        {
            throw new InvalidOperationException($"Scene asset image '{imageId}' was not found, so its location analysis could not be recorded.");
        }
    }

    /// <summary>
    /// Replaces an image's tags.
    ///
    /// <para>
    /// Deliberately knows NOTHING about the vocabulary: it stores the list it is given (after a structural check that
    /// every entry is <c>prefix:value</c>) and matches a query the caller already normalized. The vocabulary and its
    /// normalization live in one place Ã¢â‚¬â€ <c>ImageTagCatalog</c>, which reuses the pose library's own label owner Ã¢â‚¬â€ so
    /// the storage layer cannot become a second, drifting opinion about what a tag looks like.
    /// </para>
    /// </summary>
    public async Task SetImageTagsAsync(
        string imageId,
        IReadOnlyList<string> tags,
        CancellationToken cancellationToken = default)
    {
        Require(imageId, "Image id");
        ArgumentNullException.ThrowIfNull(tags);
        ImageTagShape.Require(tags);

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText =
            "UPDATE SceneAssetImages SET TagsJson = $tagsJson, UpdatedUtc = $updatedUtc WHERE Id = $id;";
        command.Parameters.AddWithValue("$tagsJson", JsonSerializer.Serialize(tags));
        command.Parameters.AddWithValue("$updatedUtc", DateTime.UtcNow.ToString("O"));
        command.Parameters.AddWithValue("$id", imageId.Trim());
        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
            throw new InvalidOperationException($"Scene asset image '{imageId}' does not exist, so it has no tags to set.");
    }

    /// <summary>
    /// Sets the operator-entered <see cref="SceneAssetImage.DisplayName"/> Ã¢â‚¬â€ the label every reference picker shows.
    ///
    /// <para>
    /// A blank name is REFUSED rather than treated as "clear it": an accepted location image with no name is exactly
    /// the state this column exists to prevent (an operator who cannot tell the elevations apart), so there is no
    /// path that produces one. Renaming to any other non-blank name is always allowed, and the dedicated writer is
    /// what keeps the name out of the generic image upsert, so a re-render cannot erase it.
    /// </para>
    /// </summary>
    public async Task<SceneAssetImage> SetImageDisplayNameAsync(
        string imageId,
        string displayName,
        CancellationToken cancellationToken = default)
    {
        Require(imageId, "Image id");
        if (string.IsNullOrWhiteSpace(displayName))
            throw new InvalidOperationException("A scene asset image name is required.");

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText =
            "UPDATE SceneAssetImages SET DisplayName = $displayName, UpdatedUtc = $updatedUtc WHERE Id = $id;";
        command.Parameters.AddWithValue("$displayName", displayName.Trim());
        command.Parameters.AddWithValue("$updatedUtc", DateTime.UtcNow.ToString("O"));
        command.Parameters.AddWithValue("$id", imageId.Trim());
        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
            throw new InvalidOperationException($"Scene asset image '{imageId}' does not exist, so it cannot be named.");

        return await GetImageAsync(imageId, cancellationToken)
            ?? throw new InvalidOperationException($"Scene asset image '{imageId}' was not found after being named.");
    }

    /// <summary>
    /// Takes an image back OUT of production, so it stops being offered as a reference and becomes deletable again.
    ///
    /// <para>
    /// The state it returns to is <see cref="SceneAssetProductionApprovalStatus.Draft"/>, deliberately not
    /// <see cref="SceneAssetProductionApprovalStatus.Revoked"/>: approval refuses any row that "is not null and not
    /// Draft", so moving an image to Revoked would make it permanently un-approvable Ã¢â‚¬â€ a worse trap than the one this
    /// exists to close. Draft is the one state that is both un-pickable and re-approvable.
    /// </para>
    ///
    /// <para>
    /// The UPDATE names <c>Approved</c> in its WHERE clause and the affected count is checked, so a second click or a
    /// concurrent change is reported rather than silently overwriting a state this call did not put there.
    /// </para>
    /// </summary>
    public async Task<SceneAssetImage> RevokeImageApprovalAsync(
        string imageId,
        CancellationToken cancellationToken = default)
    {
        Require(imageId, "Image id");

        var image = await GetImageAsync(imageId, cancellationToken)
            ?? throw new InvalidOperationException(
                $"Scene asset image '{imageId}' was not found, so it cannot be taken out of production.");
        if (image.ProductionApprovalStatus != SceneAssetProductionApprovalStatus.Approved)
            throw new InvalidOperationException(
                $"Scene asset image '{imageId}' is not approved for production, so there is nothing to take out of production.");

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE SceneAssetImages
            SET ProductionApprovalStatus = 'Draft',
                UpdatedUtc = $updatedUtc
            WHERE Id = $id AND ProductionApprovalStatus = 'Approved';
            """;
        command.Parameters.AddWithValue("$updatedUtc", DateTime.UtcNow.ToString("O"));
        command.Parameters.AddWithValue("$id", image.Id);
        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
            throw new InvalidOperationException(
                $"Scene asset image '{imageId}' changed while it was being taken out of production; check its state and try again.");

        return await GetImageAsync(image.Id, cancellationToken)
            ?? throw new InvalidOperationException(
                $"Scene asset image '{imageId}' was not found after being taken out of production.");
    }

    /// <summary>
    /// Adds tags to an image, keeping the ones it already carries. Read and write happen on ONE connection so a tag
    /// added by hand between the two cannot be lost: the union is computed against the row's current value, not
    /// against a copy taken earlier.
    /// </summary>
    public async Task<IReadOnlyList<string>> AddImageTagsAsync(
        string imageId,
        IReadOnlyList<string> tags,
        CancellationToken cancellationToken = default)
    {
        Require(imageId, "Image id");
        ArgumentNullException.ThrowIfNull(tags);
        ImageTagShape.Require(tags);

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);

        await using var read = connection.CreateCommand();
        read.CommandText = "SELECT TagsJson FROM SceneAssetImages WHERE Id = $id;";
        read.Parameters.AddWithValue("$id", imageId.Trim());
        var existing = await read.ExecuteScalarAsync(cancellationToken);
        if (existing is null)
        {
            throw new InvalidOperationException(
                $"Scene asset image '{imageId}' does not exist, so it has no tags to add to.");
        }

        var merged = ReadTagList(existing as string)
            .Concat(tags)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        await using var write = connection.CreateCommand();
        write.CommandText =
            "UPDATE SceneAssetImages SET TagsJson = $tagsJson, UpdatedUtc = $updatedUtc WHERE Id = $id;";
        write.Parameters.AddWithValue("$tagsJson", JsonSerializer.Serialize(merged));
        write.Parameters.AddWithValue("$updatedUtc", DateTime.UtcNow.ToString("O"));
        write.Parameters.AddWithValue("$id", imageId.Trim());
        await write.ExecuteNonQueryAsync(cancellationToken);

        return merged;
    }

    /// <summary>
    /// Every tag on an image row, or none when it carries nothing readable.
    ///
    /// <para>
    /// Unreadable JSON reads as NO tags rather than throwing: this runs on a read of a list of images, where one row
    /// with a corrupted tag column must not take out the whole list. Serialization is the only writer of the column,
    /// so unreadable content means the row was edited outside the app.
    /// </para>
    /// </summary>
    private static IReadOnlyList<string> ReadTagList(string? tagsJson)
    {
        if (string.IsNullOrWhiteSpace(tagsJson))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<string>>(tagsJson) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    /// <summary>
    /// Images whose tag list contains a tag VALUE matching the query. The match is done inside SQLite over the JSON
    /// text, which is exact enough because a tag value can only contain <c>[a-z0-9-]</c> Ã¢â‚¬â€ the catalog's normalization
    /// removed every character that could make one tag a substring of an unrelated one.
    ///
    /// <para>
    /// <paramref name="tagQuery"/> must ALREADY be normalized by the caller, because the normalization rule is the
    /// catalog's and duplicating it here is exactly how two spellings of one tag appear.
    /// </para>
    /// </summary>
    public async Task<IReadOnlyList<SceneAssetImage>> SearchImagesByTagAsync(
        IReadOnlyList<string> tagTerms,
        int maxResults = 200,
        CancellationToken cancellationToken = default)
    {
        if (tagTerms.Count == 0)
        {
            // Nothing asked for is not the whole library: a search that silently returns everything when given a
            // blank box is indistinguishable from one that ignored the query.
            return [];
        }

        if (maxResults <= 0)
            throw new InvalidOperationException($"A tag search needs a positive result limit; got {maxResults}.");

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);
        await using var command = connection.CreateCommand();

        // One EXISTS per term, ANDed: an image is a hit only when EVERY word matches at least one of its tags, so
        // "kneeling left" narrows to the images that are both. Each term keeps the two match shapes, deliberately,
        // both on the tag's VALUE (the part after the colon Ã¢â‚¬â€ the prefix is never matched):
        //   ':' || term  Ã¢â‚¬â€ the value STARTS with (or contains) the word, so "kneel" finds stance:kneeling and "lora"
        //                  cannot reach scene-lora:Ã¢â‚¬Â¦ (the word would have to sit right after the colon).
        //   '-' || term  Ã¢â‚¬â€ the word is a complete DASH-SEGMENT of the value, so "left" finds direction:profile-left
        //                  and direction:3-4-left, which the colon anchor alone can never reach (the word sits after
        //                  a dash, not after the colon). A segment must be dash-delimited or value-final, so
        //                  "scene-lora" still cannot match for "lora" Ã¢â‚¬â€ but a character NAMED with the word
        //                  (ohwx-dean-lora-dataset-v1) legitimately does, because the word is in its name.
        var existsClauses = new List<string>();
        for (var index = 0; index < tagTerms.Count; index++)
        {
            existsClauses.Add($"""
                EXISTS (
                      SELECT 1 FROM json_each(SceneAssetImages.TagsJson) AS tag{index}
                      WHERE tag{index}.value LIKE '%' || ':' || $term{index} || '%'
                         OR (instr(tag{index}.value, ':') > 0
                             AND (substr(tag{index}.value, instr(tag{index}.value, ':') + 1) LIKE '%-' || $term{index} || '-%'
                               OR substr(tag{index}.value, instr(tag{index}.value, ':') + 1) LIKE '%-' || $term{index}))
                  )
                """);
            command.Parameters.AddWithValue($"$term{index}", tagTerms[index].Trim().ToLowerInvariant());
        }

        command.CommandText = $"{ImageSelectSql} WHERE TagsJson IS NOT NULL AND {string.Join(" AND ", existsClauses)} "
            + "ORDER BY CreatedUtc DESC, Id DESC LIMIT $limit;";
        command.Parameters.AddWithValue("$limit", maxResults);

        var images = new List<SceneAssetImage>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken)) images.Add(ReadImage(reader));
        return images;
    }

    /// <summary>
    /// Writes a compiled prompt onto an image row that already exists, with the compiler that authored it.
    /// </summary>
    /// <remarks>
    /// A narrow UPDATE rather than an upsert, because <see cref="UpsertImageAsync"/> deliberately never touches
    /// <c>Prompt</c>: a stored prompt is what an image WAS made from, so an ordinary save must not rewrite it. The
    /// wardrobe tab needs the other direction - the row is created when the operator asks for an image, and the prompt
    /// is drafted onto it afterwards - and this is the one place that writes that text after the row exists.
    /// </remarks>
    public async Task SetImagePromptAsync(
        string imageId,
        string prompt,
        string promptCompilerId,
        string? negativePrompt,
        string? associationMetadataJson,
        CancellationToken cancellationToken = default)
    {
        Require(imageId, "Image id");
        Require(prompt, "Prompt");
        Require(promptCompilerId, "Prompt compiler id");

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE SceneAssetImages
            SET Prompt = $prompt,
                PromptCompilerId = $promptCompilerId,
                NegativePrompt = $negativePrompt,
                AssociationMetadataJson = $associationMetadataJson,
                UpdatedUtc = $updatedUtc
            WHERE Id = $id;
            """;
        command.Parameters.AddWithValue("$prompt", prompt.Trim());
        command.Parameters.AddWithValue("$promptCompilerId", promptCompilerId.Trim());
        command.Parameters.AddWithValue("$negativePrompt", (object?)negativePrompt ?? DBNull.Value);
        command.Parameters.AddWithValue("$associationMetadataJson", (object?)associationMetadataJson ?? DBNull.Value);
        command.Parameters.AddWithValue("$updatedUtc", DateTime.UtcNow.ToString("O"));
        command.Parameters.AddWithValue("$id", imageId.Trim());
        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
            throw new InvalidOperationException($"Scene asset image '{imageId}' was not found.");
    }

    public async Task DeleteImageAsync(string imageId, CancellationToken cancellationToken = default)
    {
        Require(imageId, "Image id");
        var id = imageId.Trim();
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);

        // An image's edit history is keyed by the image the operation CONSUMED, and those rows are RESTRICTed
        // against deletion (SceneAssetImageEditSessions.SourceImageId and its compilation attempts / prompt
        // revisions, plus the shared store's equivalents after the media-edit cutover). Without clearing them the
        // source of any recorded operation could never be deleted Ã¢â‚¬â€ every source is held forever by the record of
        // the operation that used it, and the operator only saw "SQLite Error 19: FOREIGN KEY constraint failed"
        // (2026-09-24, deleting an uploaded front candidate whose de-clothe/crop/enhance chain was kept).
        //
        // The images those sessions PRODUCED are kept: their own operation provenance records the source checksum,
        // and that checksum Ã¢â‚¬â€ not this row Ã¢â‚¬â€ is what the canonical-front lineage walk reads (B-121 note 011).
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);

        foreach (var statement in await BuildEditHistoryDeletesAsync(connection, cancellationToken))
        {
            await using var history = connection.CreateCommand();
            history.Transaction = transaction;
            history.CommandText = statement;
            history.Parameters.AddWithValue("$id", id);
            await history.ExecuteNonQueryAsync(cancellationToken);
        }

        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            UPDATE SceneAssetImages SET SourceImageId = NULL WHERE SourceImageId = $id;
            DELETE FROM SceneAssetImages WHERE Id = $id;
            """;
        command.Parameters.AddWithValue("$id", id);
        await command.ExecuteNonQueryAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    /// <summary>
    /// The deletes that clear one image's edit history, bottom-up, for each edit store that exists in this database:
    /// the asset-image edit tables and, after the media-edit cutover, the shared store's rows for asset images. The
    /// tables are checked rather than assumed Ã¢â‚¬â€ the cutover is in progress, and a database that has never run an edit
    /// has neither store's tables (which is also the shape the repository's own unit tests create).
    /// </summary>
    private static async Task<IReadOnlyList<string>> BuildEditHistoryDeletesAsync(
        SqliteConnection connection, CancellationToken cancellationToken)
    {
        var statements = new List<string>();
        var hasLegacySessions = await TableExistsAsync(connection, "SceneAssetImageEditSessions", cancellationToken);
        var hasLegacyAttempts = await TableExistsAsync(connection, "SceneAssetImageEditCompilationAttempts", cancellationToken);
        var hasLegacyRevisions = await TableExistsAsync(connection, "SceneAssetImageEditPromptRevisions", cancellationToken);
        if (hasLegacyAttempts && hasLegacySessions)
        {
            if (hasLegacyRevisions)
            {
                statements.Add("""
                    DELETE FROM SceneAssetImageEditPromptRevisions WHERE CompilationAttemptId IN (
                        SELECT attempt.Id FROM SceneAssetImageEditCompilationAttempts attempt
                        INNER JOIN SceneAssetImageEditSessions session ON session.Id = attempt.EditSessionId
                        WHERE session.SourceImageId = $id);
                    """);
            }

            statements.Add("""
                DELETE FROM SceneAssetImageEditCompilationAttempts WHERE EditSessionId IN (
                    SELECT Id FROM SceneAssetImageEditSessions WHERE SourceImageId = $id);
                """);
        }

        if (hasLegacySessions)
            statements.Add("DELETE FROM SceneAssetImageEditSessions WHERE SourceImageId = $id;");

        var hasSessions = await TableExistsAsync(connection, "MediaEditSessions", cancellationToken);
        var hasAttempts = await TableExistsAsync(connection, "MediaEditCompilationAttempts", cancellationToken);
        var hasRevisions = await TableExistsAsync(connection, "MediaEditPromptRevisions", cancellationToken);
        if (hasSessions && hasAttempts)
        {
            if (hasRevisions)
            {
                statements.Add("""
                    DELETE FROM MediaEditPromptRevisions WHERE CompilationAttemptId IN (
                        SELECT attempt.Id FROM MediaEditCompilationAttempts attempt
                        INNER JOIN MediaEditSessions session ON session.Id = attempt.EditSessionId
                        WHERE session.SubjectKind = 'AssetImage' AND session.SourceImageId = $id);
                    """);
            }

            statements.Add("""
                DELETE FROM MediaEditCompilationAttempts WHERE EditSessionId IN (
                    SELECT Id FROM MediaEditSessions WHERE SubjectKind = 'AssetImage' AND SourceImageId = $id);
                """);
        }

        if (hasSessions)
            statements.Add("DELETE FROM MediaEditSessions WHERE SubjectKind = 'AssetImage' AND SourceImageId = $id;");

        return statements;
    }

    public async Task<SceneAssetImage> ApproveImageForProductionAsync(
        string imageId,
        string sourceProvenanceJson,
        SceneAssetConsentState consentState,
        SceneAssetLicenseState licenseState,
        string licenseLabel,
        SceneAssetApprovedUseScope approvedUseScope,
        string contentPolicyKey,
        string compatibilityMetadataJson,
        CancellationToken cancellationToken = default)
    {
        Require(imageId, "Image id");
        Require(sourceProvenanceJson, "Source provenance");
        Require(licenseLabel, "License label");
        Require(contentPolicyKey, "Content policy key");
        Require(compatibilityMetadataJson, "Compatibility metadata");
        if (consentState == SceneAssetConsentState.Unknown)
            throw new InvalidOperationException("Production image consent must be Confirmed or NotApplicable.");
        if (licenseState == SceneAssetLicenseState.Unknown)
            throw new InvalidOperationException("Production image license state must be Confirmed or NotApplicable.");
        ValidateUseScope(approvedUseScope);

        var image = await GetImageAsync(imageId, cancellationToken)
            ?? throw new InvalidOperationException($"Scene asset image '{imageId}' was not found.");
        if (image.Status != SceneAssetStatus.Complete
            || string.IsNullOrWhiteSpace(image.FileRelativePath)
            || image.ByteLength <= 0
            || !IsSha256(image.Sha256))
            throw new InvalidOperationException("A scene asset image must be complete with stored bytes and a SHA-256 checksum before production approval.");
        if (image.ProductionApprovalStatus is not null and not SceneAssetProductionApprovalStatus.Draft)
            throw new InvalidOperationException($"Scene asset image '{imageId}' is already {image.ProductionApprovalStatus} for production.");

        await RequireLocationImageNamedAsync(image, cancellationToken);

        var approvedUtc = DateTime.UtcNow;
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE SceneAssetImages
            SET SourceProvenanceJson = $sourceProvenanceJson,
                ProductionApprovalStatus = 'Approved',
                ConsentState = $consentState,
                LicenseState = $licenseState,
                LicenseLabel = $licenseLabel,
                ApprovedUseScope = $approvedUseScope,
                ContentPolicyKey = $contentPolicyKey,
                CompatibilityMetadataJson = $compatibilityMetadataJson,
                ProductionVersion = COALESCE(ProductionVersion, 1),
                UpdatedUtc = $approvedUtc
            WHERE Id = $id AND (ProductionApprovalStatus IS NULL OR ProductionApprovalStatus = 'Draft');
            """;
        command.Parameters.AddWithValue("$sourceProvenanceJson", sourceProvenanceJson.Trim());
        command.Parameters.AddWithValue("$consentState", consentState.ToString());
        command.Parameters.AddWithValue("$licenseState", licenseState.ToString());
        command.Parameters.AddWithValue("$licenseLabel", licenseLabel.Trim());
        command.Parameters.AddWithValue("$approvedUseScope", (int)approvedUseScope);
        command.Parameters.AddWithValue("$contentPolicyKey", contentPolicyKey.Trim());
        command.Parameters.AddWithValue("$compatibilityMetadataJson", compatibilityMetadataJson.Trim());
        command.Parameters.AddWithValue("$approvedUtc", approvedUtc.ToString("O"));
        command.Parameters.AddWithValue("$id", imageId.Trim());
        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
            throw new InvalidOperationException($"Scene asset image '{imageId}' changed before production approval completed.");
        return (await GetImageAsync(imageId, cancellationToken))!;
    }

    /// <summary>
    /// Refuses production approval of an image inside a LOCATION container when it carries no operator-entered name.
    ///
    /// <para>
    /// A location is a container of several accepted images Ã¢â‚¬â€ four elevations, an interior Ã¢â‚¬â€ and the name is how a
    /// reference is RETRIEVED. Approving an unnamed one would create a row that cannot be told apart from its
    /// siblings in every picker, which is the exact state the name column exists to prevent.
    /// </para>
    ///
    /// <para>
    /// The rule lives at the data boundary rather than in the form that happens to call it, so a second call site
    /// cannot approve past it. It applies to location containers only: a face, body, wardrobe or pose image keeps
    /// the contract it had. Nothing is substituted for a missing name.
    /// </para>
    /// </summary>
    private async Task RequireLocationImageNamedAsync(SceneAssetImage image, CancellationToken cancellationToken)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Type FROM SceneAssets WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", image.AssetId.Trim());
        var containerType = await command.ExecuteScalarAsync(cancellationToken);

        if (!Enum.TryParse<SceneAssetType>(containerType as string, ignoreCase: false, out var parsed)
            || !SceneAssetImageNaming.IsNameRequiredForApproval(parsed))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(image.DisplayName))
            throw new InvalidOperationException(
                $"Scene asset image '{image.Id}' belongs to the location '{image.AssetId}' and has no name, so it "
                + "cannot be approved as a location reference. Name it first so a reference can be told apart from "
                + "the location's other images.");
    }

    public async Task UpsertAsync(SceneAsset asset, CancellationToken cancellationToken = default)
    {
        Require(asset.Id, "Asset id");

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);

        await using (var immutableCheck = connection.CreateCommand())
        {
            immutableCheck.CommandText = "SELECT ProductionApprovalStatus FROM SceneAssets WHERE Id = $id;";
            immutableCheck.Parameters.AddWithValue("$id", asset.Id.Trim());
            var status = await immutableCheck.ExecuteScalarAsync(cancellationToken);
            if (status is string persistedStatus
                && !string.Equals(persistedStatus, SceneAssetProductionApprovalStatus.Draft.ToString(), StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"Scene asset '{asset.Id}' is {persistedStatus} for production and is immutable; create a new asset version instead.");
            }
        }

        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT OR REPLACE INTO SceneAssets (
                Id, Name, Kind, Status, Prompt, SourceAssetId, ModelSnapshotJson, FileRelativePath,
                MediaType, Width, Height, ByteLength, Sha256, FaceView, IdentityPackId, CharacterProfileId,
                ErrorMessage, CreatedUtc, StartedUtc, CompletedUtc, UpdatedUtc, Type, AssociationMetadataJson,
                SourceApprovalDecisionId, SourceSceneImageId, SourceSha256, SourceProvenanceJson,
                CandidateBatchId, CandidateDecision, CandidateNotes, CandidateSourceAssetId,
                ProductionApprovalStatus, ConsentState, LicenseState, LicenseLabel, ApprovedUseScope,
                ContentPolicyKey, CompatibilityMetadataJson, ProductionVersion, SupersedesAssetId, ProductionApprovedUtc,
                IsContainerOnly, ViewDescriptorJson, BodyView, BodyState,
                ParentAssetId, ScenarioLocationId, ScenarioId,
                LocationNodeKind, NarrativeDescription, PathHints, VoyeurNarrativeDescription, VoyeurImagePrompt,
                SortOrder, DramaInclude, DramaLocationId, DramaPrivacy, DramaAdjacentJson,
                DramaSurfacesJson, DramaUndressLimit, DramaFacilitiesJson, DramaSound, DramaWalkIn,
                DramaOpportunity, DramaOwnerRole, WardrobeHints, DramaGarmentHints,
                DramaCoverJson, DramaVantagesJson, DramaSightlinesJson, DramaEncounterRisk, DramaRiskNote)
            VALUES (
                $id, $name, $kind, $status, $prompt, $sourceAssetId, $modelSnapshotJson, $fileRelativePath,
                $mediaType, $width, $height, $byteLength, $sha256, $faceView, $identityPackId, $characterProfileId,
                $errorMessage, $createdUtc, $startedUtc, $completedUtc, $updatedUtc, $type, $associationMetadataJson,
                $sourceApprovalDecisionId, $sourceSceneImageId, $sourceSha256, $sourceProvenanceJson,
                $candidateBatchId, $candidateDecision, $candidateNotes, $candidateSourceAssetId,
                $productionApprovalStatus, $consentState, $licenseState, $licenseLabel, $approvedUseScope,
                $contentPolicyKey, $compatibilityMetadataJson, $productionVersion, $supersedesAssetId, $productionApprovedUtc,
                $isContainerOnly, $viewDescriptorJson, $bodyView, $bodyState,
                $parentAssetId, $scenarioLocationId, $scenarioId,
                $locationNodeKind, $narrativeDescription, $pathHints, $voyeurNarrativeDescription, $voyeurImagePrompt,
                $sortOrder, $dramaInclude, $dramaLocationId, $dramaPrivacy, $dramaAdjacentJson,
                $dramaSurfacesJson, $dramaUndressLimit, $dramaFacilitiesJson, $dramaSound, $dramaWalkIn,
                $dramaOpportunity, $dramaOwnerRole, $wardrobeHints, $dramaGarmentHints,
                $dramaCoverJson, $dramaVantagesJson, $dramaSightlinesJson, $dramaEncounterRisk, $dramaRiskNote);
            """;
        command.Parameters.AddWithValue("$id", asset.Id.Trim());
        command.Parameters.AddWithValue("$name", asset.Name ?? string.Empty);
        command.Parameters.AddWithValue("$kind", asset.Kind.ToString());
        command.Parameters.AddWithValue("$status", asset.Status.ToString());
        command.Parameters.AddWithValue("$prompt", asset.Prompt ?? string.Empty);
        command.Parameters.AddWithValue("$sourceAssetId", (object?)asset.SourceAssetId ?? DBNull.Value);
        command.Parameters.AddWithValue("$modelSnapshotJson", (object?)asset.ModelSnapshotJson ?? DBNull.Value);
        command.Parameters.AddWithValue("$fileRelativePath", (object?)asset.FileRelativePath ?? DBNull.Value);
        command.Parameters.AddWithValue("$mediaType", asset.MediaType ?? string.Empty);
        command.Parameters.AddWithValue("$width", (object?)asset.Width ?? DBNull.Value);
        command.Parameters.AddWithValue("$height", (object?)asset.Height ?? DBNull.Value);
        command.Parameters.AddWithValue("$byteLength", asset.ByteLength);
        command.Parameters.AddWithValue("$sha256", asset.Sha256 ?? string.Empty);
        command.Parameters.AddWithValue("$faceView", (object?)asset.FaceView?.ToString() ?? DBNull.Value);
        command.Parameters.AddWithValue("$identityPackId", (object?)asset.IdentityPackId ?? DBNull.Value);
        command.Parameters.AddWithValue("$characterProfileId", (object?)asset.CharacterProfileId ?? DBNull.Value);
        command.Parameters.AddWithValue("$errorMessage", (object?)asset.ErrorMessage ?? DBNull.Value);
        command.Parameters.AddWithValue("$createdUtc", asset.CreatedUtc.ToString("O"));
        command.Parameters.AddWithValue("$startedUtc", asset.StartedUtc?.ToString("O") ?? (object)DBNull.Value);
        command.Parameters.AddWithValue("$completedUtc", asset.CompletedUtc?.ToString("O") ?? (object)DBNull.Value);
        command.Parameters.AddWithValue("$updatedUtc", asset.UpdatedUtc.ToString("O"));
        AddPromotionParameters(command, asset);
        AddCandidateParameters(command, asset);
        AddProductionGovernanceParameters(command, asset);
        command.Parameters.AddWithValue("$isContainerOnly", asset.IsContainerOnly ? 1 : 0);
        command.Parameters.AddWithValue("$viewDescriptorJson", (object?)asset.ViewDescriptorJson ?? DBNull.Value);
        command.Parameters.AddWithValue("$bodyView", (object?)asset.BodyView?.ToString() ?? DBNull.Value);
        command.Parameters.AddWithValue("$bodyState", (object?)asset.BodyState?.ToString() ?? DBNull.Value);
        command.Parameters.AddWithValue("$parentAssetId", (object?)asset.ParentAssetId ?? DBNull.Value);
        command.Parameters.AddWithValue("$scenarioLocationId", (object?)asset.ScenarioLocationId ?? DBNull.Value);
        command.Parameters.AddWithValue("$scenarioId", (object?)asset.ScenarioId ?? DBNull.Value);
        command.Parameters.AddWithValue("$locationNodeKind", (object?)asset.LocationNodeKind?.ToString() ?? DBNull.Value);
        command.Parameters.AddWithValue("$narrativeDescription", (object?)asset.NarrativeDescription ?? DBNull.Value);
        command.Parameters.AddWithValue("$pathHints", asset.PathHints is null ? DBNull.Value : (object)(int)asset.PathHints.Value);
        command.Parameters.AddWithValue("$voyeurNarrativeDescription", (object?)asset.VoyeurNarrativeDescription ?? DBNull.Value);
        command.Parameters.AddWithValue("$voyeurImagePrompt", (object?)asset.VoyeurImagePrompt ?? DBNull.Value);
        command.Parameters.AddWithValue("$sortOrder", (object?)asset.SortOrder ?? DBNull.Value);
        command.Parameters.AddWithValue("$dramaInclude", asset.DramaInclude ? 1 : 0);
        command.Parameters.AddWithValue("$dramaLocationId", (object?)asset.DramaLocationId ?? DBNull.Value);
        command.Parameters.AddWithValue("$dramaPrivacy", (object?)asset.DramaPrivacy ?? DBNull.Value);
        command.Parameters.AddWithValue("$dramaAdjacentJson", (object?)asset.DramaAdjacentJson ?? DBNull.Value);
        command.Parameters.AddWithValue("$dramaSurfacesJson", (object?)asset.DramaSurfacesJson ?? DBNull.Value);
        command.Parameters.AddWithValue("$dramaUndressLimit", (object?)asset.DramaUndressLimit ?? DBNull.Value);
        command.Parameters.AddWithValue("$dramaFacilitiesJson", (object?)asset.DramaFacilitiesJson ?? DBNull.Value);
        command.Parameters.AddWithValue("$dramaSound", (object?)asset.DramaSound ?? DBNull.Value);
        command.Parameters.AddWithValue(
            "$dramaWalkIn",
            asset.DramaWalkIn is null ? DBNull.Value : (object)(asset.DramaWalkIn.Value ? 1 : 0));
        command.Parameters.AddWithValue("$dramaOpportunity", (object?)asset.DramaOpportunity ?? DBNull.Value);
        command.Parameters.AddWithValue("$dramaOwnerRole", (object?)asset.DramaOwnerRole ?? DBNull.Value);
        command.Parameters.AddWithValue(
            "$wardrobeHints",
            asset.WardrobeHints is null ? DBNull.Value : (object)(int)asset.WardrobeHints.Value);
        command.Parameters.AddWithValue(
            "$dramaGarmentHints",
            string.IsNullOrWhiteSpace(asset.DramaGarmentHints) ? DBNull.Value : asset.DramaGarmentHints.Trim());
        command.Parameters.AddWithValue("$dramaCoverJson", (object?)asset.DramaCoverJson ?? DBNull.Value);
        command.Parameters.AddWithValue("$dramaVantagesJson", (object?)asset.DramaVantagesJson ?? DBNull.Value);
        command.Parameters.AddWithValue("$dramaSightlinesJson", (object?)asset.DramaSightlinesJson ?? DBNull.Value);
        command.Parameters.AddWithValue("$dramaEncounterRisk", (object?)asset.DramaEncounterRisk ?? DBNull.Value);
        command.Parameters.AddWithValue("$dramaRiskNote", (object?)asset.DramaRiskNote ?? DBNull.Value);

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task UpdateCandidateFieldsAsync(
        string assetId,
        string? candidateBatchId,
        SceneAssetCandidateDecision? candidateDecision,
        string? candidateNotes,
        string? candidateSourceAssetId,
        CancellationToken cancellationToken = default)
    {
        Require(assetId, "Asset id");

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE SceneAssets
            SET CandidateBatchId = $candidateBatchId,
                CandidateDecision = $candidateDecision,
                CandidateNotes = $candidateNotes,
                CandidateSourceAssetId = $candidateSourceAssetId,
                UpdatedUtc = $updatedUtc
            WHERE Id = $id;
            """;
        command.Parameters.AddWithValue("$candidateBatchId", (object?)candidateBatchId ?? DBNull.Value);
        command.Parameters.AddWithValue("$candidateDecision", (object?)candidateDecision?.ToString() ?? DBNull.Value);
        command.Parameters.AddWithValue("$candidateNotes", (object?)candidateNotes ?? DBNull.Value);
        command.Parameters.AddWithValue("$candidateSourceAssetId", (object?)candidateSourceAssetId ?? DBNull.Value);
        command.Parameters.AddWithValue("$updatedUtc", DateTime.UtcNow.ToString("O"));
        command.Parameters.AddWithValue("$id", assetId.Trim());
        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
            throw new InvalidOperationException($"Scene asset '{assetId}' was not found.");
    }

    /// <summary>
    /// Writes a location node's kind, RP narrative and fixed path-hint bitmask (B-168). The ONE writer of those three
    /// columns, so an ordinary asset upsert (a container rename, a status change) cannot erase text an operator wrote.
    /// </summary>
    /// <remarks>
    /// The hint mask is validated against the code-owned vocabulary first: an unknown bit is refused by name rather
    /// than stored, because a hint the RP selection step cannot recognise would silently never match.
    /// </remarks>
    public async Task<SceneAsset> SetLocationNodeAsync(
        string assetId,
        LocationNodeKind nodeKind,
        string? narrativeDescription,
        LocationPathHint pathHints,
        CancellationToken cancellationToken = default)
    {
        Require(assetId, "Asset id");
        if (!Enum.IsDefined(nodeKind))
            throw new InvalidOperationException($"'{nodeKind}' is not a location node kind.");
        var validated = LocationPathHintCatalog.Validate(pathHints);

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE SceneAssets
            SET LocationNodeKind = $nodeKind,
                NarrativeDescription = $narrativeDescription,
                PathHints = $pathHints,
                UpdatedUtc = $updatedUtc
            WHERE Id = $id;
            """;
        command.Parameters.AddWithValue("$nodeKind", nodeKind.ToString());
        command.Parameters.AddWithValue(
            "$narrativeDescription",
            string.IsNullOrWhiteSpace(narrativeDescription) ? DBNull.Value : narrativeDescription.Trim());
        command.Parameters.AddWithValue("$pathHints", (int)validated);
        command.Parameters.AddWithValue("$updatedUtc", DateTime.UtcNow.ToString("O"));
        command.Parameters.AddWithValue("$id", assetId.Trim());
        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
            throw new InvalidOperationException(
                $"Scene asset '{assetId}' was not found, so it cannot be saved as a location node.");

        return await GetAsync(assetId, cancellationToken)
            ?? throw new InvalidOperationException(
                $"Scene asset '{assetId}' was not found after being saved as a location node.");
    }

    /// <summary>
    /// Writes (or clears, when both texts are blank) a location node's hidden-voyeur vantage text (B-168). The ONE
    /// writer of the two voyeur text columns. The voyeur feature is TEXT ONLY Ã¢â‚¬â€ it does not tag images.
    /// </summary>
    public async Task<SceneAsset> SetVoyeurVariantAsync(
        string assetId,
        string? narrativeDescription,
        string? imagePrompt,
        CancellationToken cancellationToken = default)
    {
        Require(assetId, "Asset id");

        var narrative = string.IsNullOrWhiteSpace(narrativeDescription) ? null : narrativeDescription.Trim();
        var prompt = string.IsNullOrWhiteSpace(imagePrompt) ? null : imagePrompt.Trim();

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE SceneAssets
            SET VoyeurNarrativeDescription = $narrativeDescription,
                VoyeurImagePrompt = $imagePrompt,
                UpdatedUtc = $updatedUtc
            WHERE Id = $id;
            """;
        command.Parameters.AddWithValue("$narrativeDescription", (object?)narrative ?? DBNull.Value);
        command.Parameters.AddWithValue("$imagePrompt", (object?)prompt ?? DBNull.Value);
        command.Parameters.AddWithValue("$updatedUtc", DateTime.UtcNow.ToString("O"));
        command.Parameters.AddWithValue("$id", assetId.Trim());
        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
            throw new InvalidOperationException(
                $"Scene asset '{assetId}' was not found, so it has no voyeur variant to save.");

        return await GetAsync(assetId, cancellationToken)
            ?? throw new InvalidOperationException(
                $"Scene asset '{assetId}' was not found after its voyeur variant was saved.");
    }

    /// <summary>
    /// Writes a WARDROBE item's RP prose and fixed garment-hint bitmask (B-196). The ONE writer of the wardrobe
    /// authoring columns, so an ordinary asset upsert (a rename, a status change) cannot erase text an operator wrote Ã¢â‚¬â€
    /// the same narrow-writer rule <see cref="SetLocationNodeAsync"/> follows for location nodes.
    /// </summary>
    /// <remarks>
    /// The hint mask is validated against the code-owned vocabulary first: an unknown bit is refused by name rather
    /// than stored, because a hint the stat-lean evaluator cannot recognise would silently never match.
    /// </remarks>
    public async Task<SceneAsset> SetWardrobeAuthoringAsync(
        string assetId,
        string? narrativeDescription,
        WardrobeGarmentHint? wardrobeHints,
        CancellationToken cancellationToken = default)
    {
        Require(assetId, "Asset id");
        var validated = wardrobeHints is null
            ? (WardrobeGarmentHint?)null
            : WardrobeGarmentHintCatalog.Validate(wardrobeHints.Value);

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE SceneAssets
            SET NarrativeDescription = $narrativeDescription,
                WardrobeHints = $wardrobeHints,
                UpdatedUtc = $updatedUtc
            WHERE Id = $id AND Type = 'Wardrobe';
            """;
        command.Parameters.AddWithValue(
            "$narrativeDescription",
            string.IsNullOrWhiteSpace(narrativeDescription) ? DBNull.Value : narrativeDescription.Trim());
        command.Parameters.AddWithValue("$wardrobeHints", validated is null ? DBNull.Value : (object)(int)validated.Value);
        command.Parameters.AddWithValue("$updatedUtc", DateTime.UtcNow.ToString("O"));
        command.Parameters.AddWithValue("$id", assetId.Trim());
        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
            throw new InvalidOperationException(
                $"Wardrobe item '{assetId}' was not found, so its prose and hints cannot be saved.");

        return await GetAsync(assetId, cancellationToken)
            ?? throw new InvalidOperationException(
                $"Wardrobe item '{assetId}' was not found after its prose and hints were saved.");
    }

    /// <summary>
    /// Sets a node's manual order among its siblings (B-168). A narrow UPDATE: ordering is an operator decision and
    /// must not be lost when an unrelated field of the row is saved.
    /// </summary>
    public async Task SetSortOrderAsync(
        string assetId,
        int? sortOrder,
        CancellationToken cancellationToken = default)
    {
        Require(assetId, "Asset id");

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText =
            "UPDATE SceneAssets SET SortOrder = $sortOrder, UpdatedUtc = $updatedUtc WHERE Id = $id;";
        command.Parameters.AddWithValue("$sortOrder", (object?)sortOrder ?? DBNull.Value);
        command.Parameters.AddWithValue("$updatedUtc", DateTime.UtcNow.ToString("O"));
        command.Parameters.AddWithValue("$id", assetId.Trim());
        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
            throw new InvalidOperationException($"Scene asset '{assetId}' was not found, so its order was not saved.");
    }

    /// <summary>
    /// Writes the explicit Drama-location metadata for one asset, including the six place affordances and the owner
    /// role (operator ruling B, 2026-11-30: the asset row is the single author of a Drama place). A narrow UPDATE:
    /// these are gameplay/authoring values the operator owns, and an unrelated asset save must not erase them.
    /// </summary>
    public async Task SetDramaLocationMetadataAsync(
        string assetId,
        bool dramaInclude,
        string? dramaLocationId,
        int? dramaPrivacy,
        string? dramaAdjacentJson,
        string? dramaSurfacesJson,
        string? dramaUndressLimit,
        string? dramaFacilitiesJson,
        string? dramaSound,
        bool? dramaWalkIn,
        string? dramaOpportunity,
        string? dramaOwnerRole,
        string? dramaGarmentHints,
        CancellationToken cancellationToken = default)
    {
        Require(assetId, "Asset id");
        if (dramaPrivacy is < 0 or > 100)
        {
            throw new InvalidOperationException(
                $"Drama privacy for scene asset '{assetId}' must be between 0 and 100, not '{dramaPrivacy}'.");
        }

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE SceneAssets
            SET DramaInclude = $dramaInclude,
                DramaLocationId = $dramaLocationId,
                DramaPrivacy = $dramaPrivacy,
                DramaAdjacentJson = $dramaAdjacentJson,
                DramaSurfacesJson = $dramaSurfacesJson,
                DramaUndressLimit = $dramaUndressLimit,
                DramaFacilitiesJson = $dramaFacilitiesJson,
                DramaSound = $dramaSound,
                DramaWalkIn = $dramaWalkIn,
                DramaOpportunity = $dramaOpportunity,
                DramaOwnerRole = $dramaOwnerRole,
                DramaGarmentHints = $dramaGarmentHints,
                UpdatedUtc = $updatedUtc
            WHERE Id = $id;
            """;
        command.Parameters.AddWithValue("$dramaInclude", dramaInclude ? 1 : 0);
        command.Parameters.AddWithValue("$dramaLocationId", (object?)dramaLocationId ?? DBNull.Value);
        command.Parameters.AddWithValue("$dramaPrivacy", (object?)dramaPrivacy ?? DBNull.Value);
        command.Parameters.AddWithValue("$dramaAdjacentJson", (object?)dramaAdjacentJson ?? DBNull.Value);
        command.Parameters.AddWithValue("$dramaSurfacesJson", (object?)dramaSurfacesJson ?? DBNull.Value);
        command.Parameters.AddWithValue("$dramaUndressLimit", (object?)dramaUndressLimit ?? DBNull.Value);
        command.Parameters.AddWithValue("$dramaFacilitiesJson", (object?)dramaFacilitiesJson ?? DBNull.Value);
        command.Parameters.AddWithValue("$dramaSound", (object?)dramaSound ?? DBNull.Value);
        command.Parameters.AddWithValue(
            "$dramaWalkIn",
            dramaWalkIn is null ? DBNull.Value : (object)(dramaWalkIn.Value ? 1 : 0));
        command.Parameters.AddWithValue("$dramaOpportunity", (object?)dramaOpportunity ?? DBNull.Value);
        command.Parameters.AddWithValue("$dramaOwnerRole", (object?)dramaOwnerRole ?? DBNull.Value);
        command.Parameters.AddWithValue(
            "$dramaGarmentHints",
            string.IsNullOrWhiteSpace(dramaGarmentHints) ? DBNull.Value : dramaGarmentHints.Trim());
        command.Parameters.AddWithValue("$updatedUtc", DateTime.UtcNow.ToString("O"));
        command.Parameters.AddWithValue("$id", assetId.Trim());
        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
        {
            throw new InvalidOperationException(
                $"Scene asset '{assetId}' was not found, so its Drama metadata was not saved.");
        }
    }

    /// <summary>
    /// D-239 (2026-12-08): writes one room's authored graph Ã¢â‚¬â€ the cover zones, vantages and sightlines as JSON. A narrow
    /// UPDATE, for the same reason as <see cref="SetDramaLocationMetadataAsync"/>: the room graph is the operator's
    /// authored geometry and an unrelated asset save must not erase it. All three parts are written together or not at
    /// all (null clears them); half a graph is refused by name here as it is by the projection and the pack validator.
    /// </summary>
    public async Task SetDramaRoomGraphAsync(
        string assetId,
        string? dramaCoverJson,
        string? dramaVantagesJson,
        string? dramaSightlinesJson,
        CancellationToken cancellationToken = default)
    {
        Require(assetId, "Asset id");
        var any = dramaCoverJson is not null || dramaVantagesJson is not null || dramaSightlinesJson is not null;
        if (any && (dramaCoverJson is null || dramaVantagesJson is null || dramaSightlinesJson is null))
        {
            throw new InvalidOperationException(
                $"Scene asset '{assetId}': the room graph is authored in three parts (cover, vantages, sightlines); "
                + "write all three or clear them all.");
        }

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE SceneAssets
            SET DramaCoverJson = $dramaCoverJson,
                DramaVantagesJson = $dramaVantagesJson,
                DramaSightlinesJson = $dramaSightlinesJson,
                UpdatedUtc = $updatedUtc
            WHERE Id = $id;
            """;
        command.Parameters.AddWithValue("$dramaCoverJson", (object?)dramaCoverJson ?? DBNull.Value);
        command.Parameters.AddWithValue("$dramaVantagesJson", (object?)dramaVantagesJson ?? DBNull.Value);
        command.Parameters.AddWithValue("$dramaSightlinesJson", (object?)dramaSightlinesJson ?? DBNull.Value);
        command.Parameters.AddWithValue("$updatedUtc", DateTime.UtcNow.ToString("O"));
        command.Parameters.AddWithValue("$id", assetId.Trim());
        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
        {
            throw new InvalidOperationException(
                $"Scene asset '{assetId}' was not found, so its room graph was not saved.");
        }
    }

    /// <summary>
    /// D-263 (2026-12-08): writes one place's encounter risk and its authored reason. A narrow UPDATE for the same reason
    /// as the room graph: the risk is an authored gameplay value and an unrelated asset save must not erase it. The value
    /// is 0..100 (0 = explainable, 100 = unexplainable); null clears it.
    /// </summary>
    public async Task SetEncounterRiskAsync(
        string assetId,
        int? encounterRisk,
        string? riskNote,
        CancellationToken cancellationToken = default)
    {
        Require(assetId, "Asset id");
        if (encounterRisk is < 0 or > 100)
        {
            throw new InvalidOperationException(
                $"Scene asset '{assetId}': the encounter risk must be between 0 and 100, not '{encounterRisk}'.");
        }

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE SceneAssets
            SET DramaEncounterRisk = $risk,
                DramaRiskNote = $note,
                UpdatedUtc = $updatedUtc
            WHERE Id = $id;
            """;
        command.Parameters.AddWithValue("$risk", (object?)encounterRisk ?? DBNull.Value);
        command.Parameters.AddWithValue(
            "$note",
            string.IsNullOrWhiteSpace(riskNote) ? DBNull.Value : riskNote.Trim());
        command.Parameters.AddWithValue("$updatedUtc", DateTime.UtcNow.ToString("O"));
        command.Parameters.AddWithValue("$id", assetId.Trim());
        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
        {
            throw new InvalidOperationException(
                $"Scene asset '{assetId}' was not found, so its encounter risk was not saved.");
        }
    }

    /// <summary>
    /// Moves every image of one asset to another (B-168 merge). The images keep their identity, approval and
    /// production version; only the owning container changes, so a merge never re-approves or re-renders anything.
    /// </summary>
    public async Task<int> ReassignImagesAsync(
        string fromAssetId,
        string toAssetId,
        CancellationToken cancellationToken = default)
    {
        Require(fromAssetId, "Source asset id");
        Require(toAssetId, "Target asset id");
        if (string.Equals(fromAssetId, toAssetId, StringComparison.Ordinal))
        {
            return 0;
        }

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText =
            "UPDATE SceneAssetImages SET AssetId = $to, UpdatedUtc = $updatedUtc WHERE AssetId = $from;";
        command.Parameters.AddWithValue("$to", toAssetId.Trim());
        command.Parameters.AddWithValue("$updatedUtc", DateTime.UtcNow.ToString("O"));
        command.Parameters.AddWithValue("$from", fromAssetId.Trim());
        return await command.ExecuteNonQueryAsync(cancellationToken);
    }

    /// <summary>
    /// Corrects a location container's name, prompt and parent with a narrow UPDATE. Never INSERT OR REPLACE: that
    /// deletes the row and trips the images' foreign key.
    /// </summary>
    public async Task<SceneAsset> UpdateLocationContainerAsync(
        string assetId,
        string name,
        string? prompt,
        string? parentAssetId,
        CancellationToken cancellationToken = default)
    {
        Require(assetId, "Asset id");
        Require(name, "Location container name");

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE SceneAssets
            SET Name = $name,
                Prompt = CASE WHEN $prompt IS NULL THEN Prompt ELSE $prompt END,
                ParentAssetId = $parentAssetId,
                UpdatedUtc = $updatedUtc
            WHERE Id = $id;
            """;
        command.Parameters.AddWithValue("$name", name.Trim());
        command.Parameters.AddWithValue(
            "$prompt",
            string.IsNullOrWhiteSpace(prompt) ? DBNull.Value : prompt.Trim());
        command.Parameters.AddWithValue(
            "$parentAssetId",
            string.IsNullOrWhiteSpace(parentAssetId) ? DBNull.Value : parentAssetId.Trim());
        command.Parameters.AddWithValue("$updatedUtc", DateTime.UtcNow.ToString("O"));
        command.Parameters.AddWithValue("$id", assetId.Trim());
        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
            throw new InvalidOperationException(
                $"Scene asset '{assetId}' was not found, so its container fields were not updated.");

        return await GetAsync(assetId, cancellationToken)
            ?? throw new InvalidOperationException(
                $"Scene asset '{assetId}' was not found after its container fields were updated.");
    }

    /// <summary>Reclassifies an asset's type with a narrow UPDATE (B-168): the row is not deleted, so its images stay.</summary>
    public async Task<SceneAsset> SetTypeAsync(
        string assetId,
        SceneAssetType type,
        CancellationToken cancellationToken = default)
    {
        Require(assetId, "Asset id");
        if (!Enum.IsDefined(type))
        {
            throw new InvalidOperationException($"'{type}' is not an asset type.");
        }

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText =
            "UPDATE SceneAssets SET Type = $type, UpdatedUtc = $updatedUtc WHERE Id = $id;";
        command.Parameters.AddWithValue("$type", type.ToString());
        command.Parameters.AddWithValue("$updatedUtc", DateTime.UtcNow.ToString("O"));
        command.Parameters.AddWithValue("$id", assetId.Trim());
        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
            throw new InvalidOperationException(
                $"Scene asset '{assetId}' was not found, so its type was not changed.");

        return await GetAsync(assetId, cancellationToken)
            ?? throw new InvalidOperationException(
                $"Scene asset '{assetId}' was not found after its type was changed.");
    }

    public async Task<SceneAsset> ApproveForProductionAsync(
        string assetId,
        string sourceProvenanceJson,
        SceneAssetConsentState consentState,
        SceneAssetLicenseState licenseState,
        string licenseLabel,
        SceneAssetApprovedUseScope approvedUseScope,
        string contentPolicyKey,
        string compatibilityMetadataJson,
        CancellationToken cancellationToken = default)
    {
        Require(assetId, "Asset id");
        Require(sourceProvenanceJson, "Source provenance");
        Require(licenseLabel, "License label");
        Require(contentPolicyKey, "Content policy key");
        Require(compatibilityMetadataJson, "Compatibility metadata");
        if (consentState == SceneAssetConsentState.Unknown)
            throw new InvalidOperationException("Production asset consent must be Confirmed or NotApplicable.");
        if (licenseState == SceneAssetLicenseState.Unknown)
            throw new InvalidOperationException("Production asset license state must be Confirmed or NotApplicable.");
        ValidateUseScope(approvedUseScope);

        var asset = await GetAsync(assetId, cancellationToken)
            ?? throw new InvalidOperationException($"Scene asset '{assetId}' was not found.");
        if (asset.Status != SceneAssetStatus.Complete
            || string.IsNullOrWhiteSpace(asset.FileRelativePath)
            || asset.ByteLength <= 0
            || !IsSha256(asset.Sha256))
        {
            throw new InvalidOperationException(
                $"Scene asset '{assetId}' must be complete with stored bytes and a SHA-256 checksum before production approval.");
        }
        if (asset.ProductionApprovalStatus is not null
            && asset.ProductionApprovalStatus != SceneAssetProductionApprovalStatus.Draft)
        {
            throw new InvalidOperationException(
                $"Scene asset '{assetId}' is already {asset.ProductionApprovalStatus} for production and cannot be approved again.");
        }

        var approvedUtc = DateTime.UtcNow;
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE SceneAssets
            SET SourceProvenanceJson = $sourceProvenanceJson,
                ProductionApprovalStatus = 'Approved',
                ConsentState = $consentState,
                LicenseState = $licenseState,
                LicenseLabel = $licenseLabel,
                ApprovedUseScope = $approvedUseScope,
                ContentPolicyKey = $contentPolicyKey,
                CompatibilityMetadataJson = $compatibilityMetadataJson,
                ProductionVersion = COALESCE(ProductionVersion, 1),
                ProductionApprovedUtc = $approvedUtc,
                UpdatedUtc = $approvedUtc
            WHERE Id = $id AND (ProductionApprovalStatus IS NULL OR ProductionApprovalStatus = 'Draft');
            """;
        command.Parameters.AddWithValue("$sourceProvenanceJson", sourceProvenanceJson.Trim());
        command.Parameters.AddWithValue("$consentState", consentState.ToString());
        command.Parameters.AddWithValue("$licenseState", licenseState.ToString());
        command.Parameters.AddWithValue("$licenseLabel", licenseLabel.Trim());
        command.Parameters.AddWithValue("$approvedUseScope", (int)approvedUseScope);
        command.Parameters.AddWithValue("$contentPolicyKey", contentPolicyKey.Trim());
        command.Parameters.AddWithValue("$compatibilityMetadataJson", compatibilityMetadataJson.Trim());
        command.Parameters.AddWithValue("$approvedUtc", approvedUtc.ToString("O"));
        command.Parameters.AddWithValue("$id", assetId.Trim());
        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
            throw new InvalidOperationException($"Scene asset '{assetId}' changed before production approval completed.");

        return (await GetAsync(assetId, cancellationToken))!;
    }

    public async Task CreatePromotedAsync(SceneAsset asset, CancellationToken cancellationToken = default)
    {
        ValidatePromotedAsset(asset);
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO SceneAssets (
                Id, Name, Kind, Status, Prompt, FileRelativePath, MediaType, Width, Height, ByteLength,
                Sha256, CharacterProfileId, CreatedUtc, CompletedUtc, UpdatedUtc, Type, AssociationMetadataJson,
                SourceApprovalDecisionId, SourceSceneImageId, SourceSha256, SourceProvenanceJson)
            VALUES ($id, $name, $kind, $status, $prompt, $fileRelativePath, $mediaType, $width, $height, $byteLength,
                $sha256, $characterProfileId, $createdUtc, $completedUtc, $updatedUtc, $type, $associationMetadataJson,
                $sourceApprovalDecisionId, $sourceSceneImageId, $sourceSha256, $sourceProvenanceJson);
            """;
        command.Parameters.AddWithValue("$id", asset.Id.Trim());
        command.Parameters.AddWithValue("$name", asset.Name.Trim());
        command.Parameters.AddWithValue("$kind", asset.Kind.ToString());
        command.Parameters.AddWithValue("$status", asset.Status.ToString());
        command.Parameters.AddWithValue("$prompt", asset.Prompt ?? string.Empty);
        command.Parameters.AddWithValue("$fileRelativePath", asset.FileRelativePath!);
        command.Parameters.AddWithValue("$mediaType", asset.MediaType ?? string.Empty);
        command.Parameters.AddWithValue("$width", (object?)asset.Width ?? DBNull.Value);
        command.Parameters.AddWithValue("$height", (object?)asset.Height ?? DBNull.Value);
        command.Parameters.AddWithValue("$byteLength", asset.ByteLength);
        command.Parameters.AddWithValue("$sha256", asset.Sha256);
        command.Parameters.AddWithValue("$characterProfileId", (object?)asset.CharacterProfileId ?? DBNull.Value);
        command.Parameters.AddWithValue("$createdUtc", asset.CreatedUtc.ToString("O"));
        command.Parameters.AddWithValue("$completedUtc", asset.CompletedUtc!.Value.ToString("O"));
        command.Parameters.AddWithValue("$updatedUtc", asset.UpdatedUtc.ToString("O"));
        AddPromotionParameters(command, asset);
        try
        {
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode == 19)
        {
            throw new InvalidOperationException(
                $"Approval decision '{asset.SourceApprovalDecisionId}' has already been promoted as {asset.Type} asset '{asset.Name}'.",
                exception);
        }
    }

    /// <summary>
    /// Deletes an asset, its images, and the edit history that belongs to them - in one transaction.
    ///
    /// <para>
    /// The store enforces its foreign keys (every one of them <c>ON DELETE RESTRICT</c>), so the order is not a
    /// preference: an edit session holds both its asset and the image it started from, an edit attempt holds its
    /// session, and a prompt revision holds its attempt. Deleting the images first fails with a bare
    /// "FOREIGN KEY constraint failed" and tells the operator nothing (hit live 2026-10-01 on a run container whose
    /// images had each been edited once).
    /// </para>
    ///
    /// <para>
    /// What is DELETED is everything the asset owns: its images and its own edit history, including the compiled
    /// attempts and prompt revisions underneath. What is REFUSED is anything held by someone ELSE - a LoRA dataset
    /// member, a production derivative, an ordered media reference, or another asset whose image was derived from one
    /// of ours - and each refusal names the holder, because those are the rows that would be left pointing at nothing.
    /// </para>
    /// </summary>
    public async Task DeleteAsync(string assetId, CancellationToken cancellationToken = default)
    {
        Require(assetId, "Asset id");

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);

        // One transaction, so a refusal part-way through cannot leave a half-deleted container: the images and the
        // asset either both go or neither does.
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);

        async Task<int> CountAsync(string sql)
        {
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = sql;
            command.Parameters.AddWithValue("$id", assetId.Trim());
            return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
        }

        async Task ExecuteAsync(string sql)
        {
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = sql;
            command.Parameters.AddWithValue("$id", assetId.Trim());
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        await using (var guard = connection.CreateCommand())
        {
            guard.Transaction = transaction;
            guard.CommandText = "SELECT ProductionApprovalStatus FROM SceneAssets WHERE Id = $id;";
            guard.Parameters.AddWithValue("$id", assetId.Trim());
            var status = await guard.ExecuteScalarAsync(cancellationToken);
            if (status is string persistedStatus
                && !string.Equals(persistedStatus, SceneAssetProductionApprovalStatus.Draft.ToString(), StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"Scene asset '{assetId}' is {persistedStatus} for production and cannot be deleted.");
            }
        }

        // Production provenance: rows that record this asset as the thing that was approved, bound or trained on.
        // Named one at a time BESIDE the fact that it is in use, because the generic phrase alone leaves the operator
        // with nowhere to look Ã¢â‚¬â€ and the phrase itself is kept, because callers and tests already match on it.
        foreach (var (table, description) in new[]
        {
            ("CharacterBodyAssetBindings", "a character's body build"),
            ("CharacterWardrobeLinks", "a character's wardrobe links"),
            ("CharacterLoraDatasetMembers", "a character LoRA dataset"),
            ("OrderedMediaReferenceBindings", "a compiled media request's references"),
            ("ProductionDerivatives", "an approved production derivative")
        })
        {
            if (!await TableExistsAsync(connection, table, cancellationToken)) continue;
            if (await CountAsync($"SELECT COUNT(*) FROM {table} WHERE SceneAssetId = $id;") > 0)
            {
                throw new InvalidOperationException(
                    $"Scene asset '{assetId}' is in use by {description}, so it cannot be deleted. Remove it from "
                    + "there first.");
            }
        }

        // The image store's own network of references. Our own images are deleted below; anything outside the asset is
        // refused by name, because deleting it would leave another asset's row pointing at an image that is gone.
        var sessionsOnOurs = await TableExistsAsync(connection, "SceneAssetImageEditSessions", cancellationToken)
            ? await CountAsync(
                "SELECT COUNT(*) FROM SceneAssetImageEditSessions "
                + "WHERE AssetId <> $id AND SourceImageId IN (SELECT Id FROM SceneAssetImages WHERE AssetId = $id);")
            : 0;
        if (sessionsOnOurs > 0)
        {
            throw new InvalidOperationException(
                $"{sessionsOnOurs} image edit(s) in OTHER assets were started from this asset's images, so deleting it "
                + "would leave them without the image they were made from. Delete those edits first.");
        }

        if (await CountAsync(
                "SELECT COUNT(*) FROM SceneAssetImages "
                + "WHERE AssetId <> $id AND SourceImageId IN (SELECT Id FROM SceneAssetImages WHERE AssetId = $id);") > 0)
        {
            throw new InvalidOperationException(
                "An image in another asset was derived from this asset's images, so deleting it would leave that image "
                + "without its source. Delete the derived image first.");
        }

        // Our OWN edit history goes with the asset: it is the record of edits to the images being deleted, so keeping
        // it would leave attempts and prompt revisions describing images that no longer exist.
        // The generic MediaEditSessions store is deliberately NOT touched: it has no foreign key on SourceImageId (the
        // live schema only indexes it), so it cannot block this delete, and it holds its own history for other subjects
        // too. Its rows are removed through that store's own delete path rather than from here.
        if (await TableExistsAsync(connection, "SceneAssetImageEditSessions", cancellationToken))
        {
            if (await TableExistsAsync(connection, "SceneAssetImageEditPromptRevisions", cancellationToken))
            {
                await ExecuteAsync(
                    "DELETE FROM SceneAssetImageEditPromptRevisions WHERE CompilationAttemptId IN ("
                    + "SELECT a.Id FROM SceneAssetImageEditCompilationAttempts a "
                    + "JOIN SceneAssetImageEditSessions s ON s.Id = a.EditSessionId WHERE s.AssetId = $id);");
            }

            if (await TableExistsAsync(connection, "SceneAssetImageEditCompilationAttempts", cancellationToken))
            {
                await ExecuteAsync(
                    "DELETE FROM SceneAssetImageEditCompilationAttempts "
                    + "WHERE EditSessionId IN (SELECT Id FROM SceneAssetImageEditSessions WHERE AssetId = $id);");
            }

            await ExecuteAsync("DELETE FROM SceneAssetImageEditSessions WHERE AssetId = $id;");
        }

        // Images can be derived from each other inside one asset (an edit in place). Clearing the internal links first
        // makes the delete order-independent, which a single DELETE cannot be when the parent row may be removed before
        // its child.
        await ExecuteAsync(
            "UPDATE SceneAssetImages SET SourceImageId = NULL WHERE AssetId = $id AND SourceImageId IS NOT NULL;");
        await ExecuteAsync("DELETE FROM SceneAssetImages WHERE AssetId = $id;");
        await ExecuteAsync("DELETE FROM SceneAssets WHERE Id = $id;");

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task RenameAsync(string assetId, string name, CancellationToken cancellationToken = default)
    {
        Require(assetId, "Asset id");
        Require(name, "Asset name");

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = "UPDATE SceneAssets SET Name = $name, UpdatedUtc = $updatedUtc WHERE Id = $id;";
        command.Parameters.AddWithValue("$name", name.Trim());
        command.Parameters.AddWithValue("$updatedUtc", DateTime.UtcNow.ToString("O"));
        command.Parameters.AddWithValue("$id", assetId.Trim());

        try
        {
            if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
                throw new InvalidOperationException($"Scene asset '{assetId}' was not found.");
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode == 19)
        {
            // 19 = SQLITE_CONSTRAINT. A PROMOTED asset is unique per (source decision, type, name), so renaming one onto
            // another promoted asset's name is refused by the store. Translated here because the storage error names an
            // index nobody can act on, while the name the operator collided with is the thing they can change.
            throw new InvalidOperationException(
                $"Another asset of this type is already named '{name.Trim()}'. A promoted asset and its name are paired, "
                + "so choose a different name.", exception);
        }
    }

    public async Task<int> CountByFilePathAsync(string fileRelativePath, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM SceneAssetImages WHERE FileRelativePath = $path;";
        command.Parameters.AddWithValue("$path", fileRelativePath);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
    }

    // ---------------- Readers ----------------

    private static SceneAsset ReadAsset(SqliteDataReader reader)
    {
        var id = reader.GetString(0);
        return new SceneAsset
        {
            Id = id,
            Name = reader.GetString(1),
            Kind = ParseEnum<SceneAssetKind>(reader.GetString(2), id, "SceneAssets"),
            Status = ParseEnum<SceneAssetStatus>(reader.GetString(3), id, "SceneAssets"),
            Prompt = reader.GetString(4),
            SourceAssetId = reader.IsDBNull(5) ? null : reader.GetString(5),
            ModelSnapshotJson = reader.IsDBNull(6) ? null : reader.GetString(6),
            FileRelativePath = reader.IsDBNull(7) ? null : reader.GetString(7),
            MediaType = reader.GetString(8),
            Width = reader.IsDBNull(9) ? null : reader.GetInt32(9),
            Height = reader.IsDBNull(10) ? null : reader.GetInt32(10),
            ByteLength = reader.GetInt64(11),
            Sha256 = reader.GetString(12),
            FaceView = reader.IsDBNull(13) ? null : ParseEnum<SceneImageReferenceFaceView>(reader.GetString(13), id, "SceneAssets"),
            IdentityPackId = reader.IsDBNull(14) ? null : reader.GetString(14),
            CharacterProfileId = reader.IsDBNull(15) ? null : reader.GetString(15),
            ErrorMessage = reader.IsDBNull(16) ? null : reader.GetString(16),
            CreatedUtc = ParseUtc(reader.GetString(17), id, "CreatedUtc"),
            StartedUtc = reader.IsDBNull(18) ? null : ParseUtc(reader.GetString(18), id, "StartedUtc"),
            CompletedUtc = reader.IsDBNull(19) ? null : ParseUtc(reader.GetString(19), id, "CompletedUtc"),
            UpdatedUtc = ParseUtc(reader.GetString(20), id, "UpdatedUtc")
            ,Type = reader.IsDBNull(21) ? null : ParseEnum<SceneAssetType>(reader.GetString(21), id, "SceneAssets")
            ,AssociationMetadataJson = reader.IsDBNull(22) ? null : reader.GetString(22)
            ,SourceApprovalDecisionId = reader.IsDBNull(23) ? null : reader.GetString(23)
            ,SourceSceneImageId = reader.IsDBNull(24) ? null : reader.GetString(24)
            ,SourceSha256 = reader.IsDBNull(25) ? null : reader.GetString(25)
            ,SourceProvenanceJson = reader.IsDBNull(26) ? null : reader.GetString(26)
            ,CandidateBatchId = reader.IsDBNull(27) ? null : reader.GetString(27)
            ,CandidateDecision = reader.IsDBNull(28) ? null : ParseEnum<SceneAssetCandidateDecision>(reader.GetString(28), id, "SceneAssets")
            ,CandidateNotes = reader.IsDBNull(29) ? null : reader.GetString(29)
            ,CandidateSourceAssetId = reader.IsDBNull(30) ? null : reader.GetString(30)
            ,ProductionApprovalStatus = reader.IsDBNull(31) ? null : ParseEnum<SceneAssetProductionApprovalStatus>(reader.GetString(31), id, "SceneAssets")
            ,ConsentState = reader.IsDBNull(32) ? null : ParseEnum<SceneAssetConsentState>(reader.GetString(32), id, "SceneAssets")
            ,LicenseState = reader.IsDBNull(33) ? null : ParseEnum<SceneAssetLicenseState>(reader.GetString(33), id, "SceneAssets")
            ,LicenseLabel = reader.IsDBNull(34) ? null : reader.GetString(34)
            ,ApprovedUseScope = reader.IsDBNull(35) ? null : (SceneAssetApprovedUseScope)reader.GetInt32(35)
            ,ContentPolicyKey = reader.IsDBNull(36) ? null : reader.GetString(36)
            ,CompatibilityMetadataJson = reader.IsDBNull(37) ? null : reader.GetString(37)
            ,ProductionVersion = reader.IsDBNull(38) ? null : reader.GetInt32(38)
            ,SupersedesAssetId = reader.IsDBNull(39) ? null : reader.GetString(39)
            ,ProductionApprovedUtc = reader.IsDBNull(40) ? null : ParseUtc(reader.GetString(40), id, "ProductionApprovedUtc")
            ,IsContainerOnly = reader.GetInt32(41) != 0
            ,ViewDescriptorJson = reader.IsDBNull(42) ? null : reader.GetString(42)
            ,BodyView = reader.IsDBNull(43) ? null : ParseEnum<SceneImageReferenceBodyView>(reader.GetString(43), id, "SceneAssets")
            ,BodyState = reader.IsDBNull(44) ? null : ParseEnum<SceneImageReferenceBodyState>(reader.GetString(44), id, "SceneAssets")
            ,ParentAssetId = reader.IsDBNull(45) ? null : reader.GetString(45)
            ,ScenarioLocationId = reader.IsDBNull(46) ? null : reader.GetString(46)
            ,ScenarioId = reader.IsDBNull(47) ? null : reader.GetString(47)
            // Appended LAST, in the same order as AssetSelectColumns: this reader is ordinal.
            ,LocationNodeKind = reader.IsDBNull(48) ? null : ParseEnum<LocationNodeKind>(reader.GetString(48), id, "SceneAssets")
            ,NarrativeDescription = reader.IsDBNull(49) ? null : reader.GetString(49)
            ,PathHints = reader.IsDBNull(50) ? null : (LocationPathHint)reader.GetInt32(50)
            ,VoyeurNarrativeDescription = reader.IsDBNull(51) ? null : reader.GetString(51)
            ,VoyeurImagePrompt = reader.IsDBNull(52) ? null : reader.GetString(52)
            ,SortOrder = reader.IsDBNull(53) ? null : reader.GetInt32(53)
            // Drama location bridge: appended after SortOrder, in AssetSelectColumns order.
            ,DramaInclude = reader.GetInt32(54) != 0
            ,DramaLocationId = reader.IsDBNull(55) ? null : reader.GetString(55)
            ,DramaPrivacy = reader.IsDBNull(56) ? null : reader.GetInt32(56)
            ,DramaAdjacentJson = reader.IsDBNull(57) ? null : reader.GetString(57)
            // B-196: the wardrobe item's fixed garment-hint bitmask, appended last in AssetSelectColumns order.
            ,WardrobeHints = reader.IsDBNull(58) ? null : (WardrobeGarmentHint)reader.GetInt32(58)
            // Drama place affordances (operator ruling B, 2026-11-30): appended after WardrobeHints, in
            // AssetSelectColumns order Ã¢â‚¬â€ the ordinal reader appends, it never inserts.
            ,DramaSurfacesJson = reader.IsDBNull(59) ? null : reader.GetString(59)
            ,DramaUndressLimit = reader.IsDBNull(60) ? null : reader.GetString(60)
            ,DramaFacilitiesJson = reader.IsDBNull(61) ? null : reader.GetString(61)
            ,DramaSound = reader.IsDBNull(62) ? null : reader.GetString(62)
            ,DramaWalkIn = reader.IsDBNull(63) ? null : reader.GetInt32(63) != 0
            ,DramaOpportunity = reader.IsDBNull(64) ? null : reader.GetString(64)
            ,DramaOwnerRole = reader.IsDBNull(65) ? null : reader.GetString(65)
            ,DramaGarmentHints = reader.IsDBNull(66) ? null : reader.GetString(66)
            // D-239 (2026-12-08): the room graph, appended last in AssetSelectColumns order.
            ,DramaCoverJson = reader.IsDBNull(67) ? null : reader.GetString(67)
            ,DramaVantagesJson = reader.IsDBNull(68) ? null : reader.GetString(68)
            ,DramaSightlinesJson = reader.IsDBNull(69) ? null : reader.GetString(69)
            // D-263 (2026-12-08): the encounter-risk score and its authored reason, appended last.
            ,DramaEncounterRisk = reader.IsDBNull(70) ? null : reader.GetInt32(70)
            ,DramaRiskNote = reader.IsDBNull(71) ? null : reader.GetString(71)
        };
    }

    /// <summary>
    /// The ONE asset column list. Every read uses it, so a new column cannot be added to one query and forgotten in
    /// another Ã¢â‚¬â€ the ordinal reader would otherwise silently shift onto the wrong property.
    /// </summary>
    private const string AssetSelectColumns = """
        Id, Name, Kind, Status, Prompt, SourceAssetId, ModelSnapshotJson, FileRelativePath,
        MediaType, Width, Height, ByteLength, Sha256, FaceView, IdentityPackId, CharacterProfileId,
        ErrorMessage, CreatedUtc, StartedUtc, CompletedUtc, UpdatedUtc, Type, AssociationMetadataJson,
        SourceApprovalDecisionId, SourceSceneImageId, SourceSha256, SourceProvenanceJson,
        CandidateBatchId, CandidateDecision, CandidateNotes, CandidateSourceAssetId,
        ProductionApprovalStatus, ConsentState, LicenseState, LicenseLabel, ApprovedUseScope,
        ContentPolicyKey, CompatibilityMetadataJson, ProductionVersion, SupersedesAssetId, ProductionApprovedUtc,
        IsContainerOnly, ViewDescriptorJson, BodyView, BodyState,
        ParentAssetId, ScenarioLocationId, ScenarioId,
        LocationNodeKind, NarrativeDescription, PathHints, VoyeurNarrativeDescription, VoyeurImagePrompt,
        SortOrder, DramaInclude, DramaLocationId, DramaPrivacy, DramaAdjacentJson,
        WardrobeHints, DramaSurfacesJson, DramaUndressLimit, DramaFacilitiesJson, DramaSound,
        DramaWalkIn, DramaOpportunity, DramaOwnerRole, DramaGarmentHints,
        DramaCoverJson, DramaVantagesJson, DramaSightlinesJson, DramaEncounterRisk, DramaRiskNote
        """;

    private const string ImageSelectSql = """
        SELECT Id, AssetId, Kind, Status, Prompt, SourceImageId, ModelSnapshotJson,
               AssociationMetadataJson, FileRelativePath, MediaType, Width, Height, ByteLength,
               Sha256, ErrorMessage, SourceProvenanceJson, ProductionApprovalStatus, ConsentState,
               LicenseState, LicenseLabel, ApprovedUseScope, ContentPolicyKey,
               CompatibilityMetadataJson, ProductionVersion, CandidateBatchId, CandidateDecision, CandidateNotes, CreatedUtc, StartedUtc, CompletedUtc, UpdatedUtc, ValidationResultJson, PipelineStepsJson, NegativePrompt, PromptCompilerId, Seed, TagsJson, DisplayName, GateResultsJson,
               LocationAnalysisJson, LocationAnalyzedSha256, LocationAnalyzedUtc,
               SentInstructionSnapshot, ImportedFromImageId
        FROM SceneAssetImages
        """;

    private static SceneAssetImage ReadImage(SqliteDataReader reader)
    {
        var id = reader.GetString(0);
        return new SceneAssetImage
        {
            Id = id,
            AssetId = reader.GetString(1),
            Kind = ParseEnum<SceneAssetKind>(reader.GetString(2), id, "SceneAssetImages"),
            Status = ParseEnum<SceneAssetStatus>(reader.GetString(3), id, "SceneAssetImages"),
            Prompt = reader.GetString(4),
            SourceImageId = reader.IsDBNull(5) ? null : reader.GetString(5),
            ModelSnapshotJson = reader.IsDBNull(6) ? null : reader.GetString(6),
            AssociationMetadataJson = reader.IsDBNull(7) ? null : reader.GetString(7),
            FileRelativePath = reader.IsDBNull(8) ? null : reader.GetString(8),
            MediaType = reader.GetString(9),
            Width = reader.IsDBNull(10) ? null : reader.GetInt32(10),
            Height = reader.IsDBNull(11) ? null : reader.GetInt32(11),
            ByteLength = reader.GetInt64(12),
            Sha256 = reader.GetString(13),
            ErrorMessage = reader.IsDBNull(14) ? null : reader.GetString(14),
            SourceProvenanceJson = reader.IsDBNull(15) ? null : reader.GetString(15),
            ProductionApprovalStatus = reader.IsDBNull(16) ? null : ParseEnum<SceneAssetProductionApprovalStatus>(reader.GetString(16), id, "SceneAssetImages"),
            ConsentState = reader.IsDBNull(17) ? null : ParseEnum<SceneAssetConsentState>(reader.GetString(17), id, "SceneAssetImages"),
            LicenseState = reader.IsDBNull(18) ? null : ParseEnum<SceneAssetLicenseState>(reader.GetString(18), id, "SceneAssetImages"),
            LicenseLabel = reader.IsDBNull(19) ? null : reader.GetString(19),
            ApprovedUseScope = reader.IsDBNull(20) ? null : (SceneAssetApprovedUseScope)reader.GetInt32(20),
            ContentPolicyKey = reader.IsDBNull(21) ? null : reader.GetString(21),
            CompatibilityMetadataJson = reader.IsDBNull(22) ? null : reader.GetString(22),
            ProductionVersion = reader.IsDBNull(23) ? null : reader.GetInt32(23),
            CandidateBatchId = reader.IsDBNull(24) ? null : reader.GetString(24),
            CandidateDecision = reader.IsDBNull(25) ? null : ParseEnum<SceneAssetCandidateDecision>(reader.GetString(25), id, "SceneAssetImages"),
            CandidateNotes = reader.IsDBNull(26) ? null : reader.GetString(26),
            CreatedUtc = ParseUtc(reader.GetString(27), id, "CreatedUtc"),
            StartedUtc = reader.IsDBNull(28) ? null : ParseUtc(reader.GetString(28), id, "StartedUtc"),
            CompletedUtc = reader.IsDBNull(29) ? null : ParseUtc(reader.GetString(29), id, "CompletedUtc"),
            UpdatedUtc = ParseUtc(reader.GetString(30), id, "UpdatedUtc"),
            ValidationResultJson = reader.IsDBNull(31) ? null : reader.GetString(31),
            PipelineStepsJson = reader.IsDBNull(32) ? null : reader.GetString(32),
            NegativePrompt = reader.IsDBNull(33) ? null : reader.GetString(33),
            PromptCompilerId = reader.IsDBNull(34) ? null : reader.GetString(34),
            Seed = reader.IsDBNull(35) ? null : reader.GetInt64(35),
            // Appended LAST on purpose: this reader is ordinal, so a new column may only be added at the end of the
            // SELECT list, or every field after it silently shifts onto the wrong property.
            TagsJson = reader.IsDBNull(36) ? null : reader.GetString(36),
            DisplayName = reader.IsDBNull(37) ? null : reader.GetString(37),
            GateResultsJson = reader.IsDBNull(38) ? null : reader.GetString(38),
            // Same rule as the note above: appended at the END, in the same order as the SELECT list.
            LocationAnalysisJson = reader.IsDBNull(39) ? null : reader.GetString(39),
            LocationAnalyzedSha256 = reader.IsDBNull(40) ? null : reader.GetString(40),
            LocationAnalyzedUtc = reader.IsDBNull(41) ? null : ParseUtc(reader.GetString(41), id, "LocationAnalyzedUtc"),
            SentInstructionSnapshot = reader.IsDBNull(42) ? null : reader.GetString(42),
            ImportedFromImageId = reader.IsDBNull(43) ? null : reader.GetString(43)
        };
    }

    private static void AddImageParameters(SqliteCommand command, SceneAssetImage image)
    {
        command.Parameters.AddWithValue("$id", image.Id.Trim());
        command.Parameters.AddWithValue("$assetId", image.AssetId.Trim());
        command.Parameters.AddWithValue("$kind", image.Kind.ToString());
        command.Parameters.AddWithValue("$status", image.Status.ToString());
        command.Parameters.AddWithValue("$prompt", image.Prompt ?? string.Empty);
        command.Parameters.AddWithValue("$sourceImageId", (object?)image.SourceImageId ?? DBNull.Value);
        command.Parameters.AddWithValue("$modelSnapshotJson", (object?)image.ModelSnapshotJson ?? DBNull.Value);
        command.Parameters.AddWithValue("$associationMetadataJson", (object?)image.AssociationMetadataJson ?? DBNull.Value);
        command.Parameters.AddWithValue("$fileRelativePath", (object?)image.FileRelativePath ?? DBNull.Value);
        command.Parameters.AddWithValue("$mediaType", image.MediaType ?? string.Empty);
        command.Parameters.AddWithValue("$width", (object?)image.Width ?? DBNull.Value);
        command.Parameters.AddWithValue("$height", (object?)image.Height ?? DBNull.Value);
        command.Parameters.AddWithValue("$byteLength", image.ByteLength);
        command.Parameters.AddWithValue("$sha256", image.Sha256 ?? string.Empty);
        command.Parameters.AddWithValue("$errorMessage", (object?)image.ErrorMessage ?? DBNull.Value);
        command.Parameters.AddWithValue("$sourceProvenanceJson", (object?)image.SourceProvenanceJson ?? DBNull.Value);
        command.Parameters.AddWithValue("$productionApprovalStatus", (object?)image.ProductionApprovalStatus?.ToString() ?? DBNull.Value);
        command.Parameters.AddWithValue("$consentState", (object?)image.ConsentState?.ToString() ?? DBNull.Value);
        command.Parameters.AddWithValue("$licenseState", (object?)image.LicenseState?.ToString() ?? DBNull.Value);
        command.Parameters.AddWithValue("$licenseLabel", (object?)image.LicenseLabel ?? DBNull.Value);
        command.Parameters.AddWithValue("$approvedUseScope", image.ApprovedUseScope is null ? DBNull.Value : (int)image.ApprovedUseScope.Value);
        command.Parameters.AddWithValue("$contentPolicyKey", (object?)image.ContentPolicyKey ?? DBNull.Value);
        command.Parameters.AddWithValue("$compatibilityMetadataJson", (object?)image.CompatibilityMetadataJson ?? DBNull.Value);
        command.Parameters.AddWithValue("$productionVersion", (object?)image.ProductionVersion ?? DBNull.Value);
        command.Parameters.AddWithValue("$candidateBatchId", (object?)image.CandidateBatchId ?? DBNull.Value);
        command.Parameters.AddWithValue("$candidateDecision", (object?)image.CandidateDecision?.ToString() ?? DBNull.Value);
        command.Parameters.AddWithValue("$candidateNotes", (object?)image.CandidateNotes ?? DBNull.Value);
        command.Parameters.AddWithValue("$createdUtc", image.CreatedUtc.ToString("O"));
        command.Parameters.AddWithValue("$startedUtc", image.StartedUtc?.ToString("O") ?? (object)DBNull.Value);
        command.Parameters.AddWithValue("$completedUtc", image.CompletedUtc?.ToString("O") ?? (object)DBNull.Value);
        command.Parameters.AddWithValue("$updatedUtc", image.UpdatedUtc.ToString("O"));
        command.Parameters.AddWithValue("$validationResultJson", (object?)image.ValidationResultJson ?? DBNull.Value);
        command.Parameters.AddWithValue("$pipelineStepsJson", (object?)image.PipelineStepsJson ?? DBNull.Value);
        command.Parameters.AddWithValue("$negativePrompt", (object?)image.NegativePrompt ?? DBNull.Value);
        command.Parameters.AddWithValue("$promptCompilerId", (object?)image.PromptCompilerId ?? DBNull.Value);
        command.Parameters.AddWithValue("$seed", (object?)image.Seed ?? DBNull.Value);
        // Written on INSERT and deliberately absent from the ON CONFLICT update list: TagsJson is owned by the tag
        // writer (SetImageTagsAsync, which the completion step and the tag editor call), so an ordinary save - an edit
        // stage upserting the row it just produced - cannot erase tags an operator added by hand.
        command.Parameters.AddWithValue("$tagsJson", (object?)image.TagsJson ?? DBNull.Value);
        // Absent from the ON CONFLICT update list for the same reason: the NAME is owned by SetImageDisplayNameAsync,
        // so a re-render or an edit stage upserting this row cannot erase the name an operator typed.
        command.Parameters.AddWithValue("$displayName", (object?)image.DisplayName ?? DBNull.Value);
        command.Parameters.AddWithValue("$gateResultsJson", (object?)image.GateResultsJson ?? DBNull.Value);
        command.Parameters.AddWithValue("$sentInstructionSnapshot", (object?)image.SentInstructionSnapshot ?? DBNull.Value);
        command.Parameters.AddWithValue("$importedFromImageId", (object?)image.ImportedFromImageId ?? DBNull.Value);
    }

    private static void AddPromotionParameters(SqliteCommand command, SceneAsset asset)
    {
        command.Parameters.AddWithValue("$type", (object?)asset.Type?.ToString() ?? DBNull.Value);
        command.Parameters.AddWithValue("$associationMetadataJson", (object?)asset.AssociationMetadataJson ?? DBNull.Value);
        command.Parameters.AddWithValue("$sourceApprovalDecisionId", (object?)asset.SourceApprovalDecisionId ?? DBNull.Value);
        command.Parameters.AddWithValue("$sourceSceneImageId", (object?)asset.SourceSceneImageId ?? DBNull.Value);
        command.Parameters.AddWithValue("$sourceSha256", (object?)asset.SourceSha256 ?? DBNull.Value);
        command.Parameters.AddWithValue("$sourceProvenanceJson", (object?)asset.SourceProvenanceJson ?? DBNull.Value);
    }

    private static void AddCandidateParameters(SqliteCommand command, SceneAsset asset)
    {
        command.Parameters.AddWithValue("$candidateBatchId", (object?)asset.CandidateBatchId ?? DBNull.Value);
        command.Parameters.AddWithValue("$candidateDecision", (object?)asset.CandidateDecision?.ToString() ?? DBNull.Value);
        command.Parameters.AddWithValue("$candidateNotes", (object?)asset.CandidateNotes ?? DBNull.Value);
        command.Parameters.AddWithValue("$candidateSourceAssetId", (object?)asset.CandidateSourceAssetId ?? DBNull.Value);
    }

    private static void AddProductionGovernanceParameters(SqliteCommand command, SceneAsset asset)
    {
        command.Parameters.AddWithValue("$productionApprovalStatus", (object?)asset.ProductionApprovalStatus?.ToString() ?? DBNull.Value);
        command.Parameters.AddWithValue("$consentState", (object?)asset.ConsentState?.ToString() ?? DBNull.Value);
        command.Parameters.AddWithValue("$licenseState", (object?)asset.LicenseState?.ToString() ?? DBNull.Value);
        command.Parameters.AddWithValue("$licenseLabel", (object?)asset.LicenseLabel ?? DBNull.Value);
        command.Parameters.AddWithValue("$approvedUseScope", asset.ApprovedUseScope is null ? DBNull.Value : (int)asset.ApprovedUseScope.Value);
        command.Parameters.AddWithValue("$contentPolicyKey", (object?)asset.ContentPolicyKey ?? DBNull.Value);
        command.Parameters.AddWithValue("$compatibilityMetadataJson", (object?)asset.CompatibilityMetadataJson ?? DBNull.Value);
        command.Parameters.AddWithValue("$productionVersion", (object?)asset.ProductionVersion ?? DBNull.Value);
        command.Parameters.AddWithValue("$supersedesAssetId", (object?)asset.SupersedesAssetId ?? DBNull.Value);
        command.Parameters.AddWithValue("$productionApprovedUtc", asset.ProductionApprovedUtc?.ToString("O") ?? (object)DBNull.Value);
    }

    private static void ValidateUseScope(SceneAssetApprovedUseScope useScope)
    {
        const SceneAssetApprovedUseScope allScopes =
            SceneAssetApprovedUseScope.CharacterIdentity
            | SceneAssetApprovedUseScope.CharacterBody
            | SceneAssetApprovedUseScope.CharacterWardrobe
            | SceneAssetApprovedUseScope.Location
            | SceneAssetApprovedUseScope.Control
            | SceneAssetApprovedUseScope.ProductionSource
            | SceneAssetApprovedUseScope.CharacterLoraTraining;
        if (useScope == 0 || (useScope & ~allScopes) != 0)
            throw new InvalidOperationException("At least one valid production asset use scope is required.");
    }

    private static bool IsSha256(string value) =>
        value.Length == 64 && value.All(character => char.IsAsciiHexDigit(character));

    private static async Task<bool> TableExistsAsync(
        SqliteConnection connection, string tableName, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = $name;";
        command.Parameters.AddWithValue("$name", tableName);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken)) > 0;
    }

    private static void ValidatePromotedAsset(SceneAsset asset)
    {
        ArgumentNullException.ThrowIfNull(asset);
        Require(asset.Id, "Asset id");
        Require(asset.Name, "Asset name");
        Require(asset.FileRelativePath, "Promoted asset file path");
        Require(asset.Sha256, "Promoted asset SHA-256");
        Require(asset.SourceApprovalDecisionId, "Source approval decision id");
        Require(asset.SourceSceneImageId, "Source scene image id");
        Require(asset.SourceSha256, "Source SHA-256");
        Require(asset.SourceProvenanceJson, "Source provenance");
        if (asset.Status != SceneAssetStatus.Complete || asset.CompletedUtc is null)
            throw new InvalidOperationException("A promoted scene asset must be complete and finalized.");
        if (asset.Type is null || !Enum.IsDefined(asset.Type.Value))
            throw new InvalidOperationException("A promoted scene asset type is required.");
        if (!string.Equals(asset.Sha256, asset.SourceSha256, StringComparison.Ordinal))
            throw new InvalidOperationException("Promoted asset checksum must exactly match its source checksum.");
    }

    private static TEnum ParseEnum<TEnum>(string value, string id, string table) where TEnum : struct, Enum
    {
        if (Enum.TryParse<TEnum>(value, ignoreCase: true, out var parsed))
        {
            return parsed;
        }

        throw new InvalidOperationException(
            $"Invalid {typeof(TEnum).Name} value '{value}' for {table} record '{id}'.");
    }

    private static DateTime ParseUtc(string value, string id, string field)
    {
        if (DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var parsed))
        {
            return parsed;
        }

        throw new InvalidOperationException(
            $"Invalid UTC value '{value}' for SceneAssets record '{id}' field '{field}'.");
    }

    private static void Require(string value, string label)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException($"{label} is required.");
        }
    }

    private static async Task EnsureSchemaAsync(SqliteConnection connection, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS SceneAssets (
                Id                 TEXT PRIMARY KEY,
                Name               TEXT NOT NULL DEFAULT '',
                Kind               TEXT NOT NULL,
                Status             TEXT NOT NULL,
                Prompt             TEXT NOT NULL DEFAULT '',
                SourceAssetId      TEXT NULL,
                ModelSnapshotJson  TEXT NULL,
                FileRelativePath   TEXT NULL,
                MediaType          TEXT NOT NULL DEFAULT '',
                Width              INTEGER NULL,
                Height             INTEGER NULL,
                ByteLength         INTEGER NOT NULL DEFAULT 0,
                Sha256             TEXT NOT NULL DEFAULT '',
                FaceView           TEXT NULL,
                BodyView           TEXT NULL,
                BodyState          TEXT NULL,
                ViewDescriptorJson TEXT NULL,
                IdentityPackId     TEXT NULL,
                CharacterProfileId TEXT NULL,
                Type               TEXT NULL,
                AssociationMetadataJson TEXT NULL,
                SourceApprovalDecisionId TEXT NULL,
                SourceSceneImageId TEXT NULL,
                SourceSha256       TEXT NULL,
                SourceProvenanceJson TEXT NULL,
                CandidateBatchId TEXT NULL,
                CandidateDecision TEXT NULL,
                CandidateNotes TEXT NULL,
                CandidateSourceAssetId TEXT NULL,
                ProductionApprovalStatus TEXT NULL,
                ConsentState       TEXT NULL,
                LicenseState       TEXT NULL,
                LicenseLabel       TEXT NULL,
                ApprovedUseScope   INTEGER NULL,
                ContentPolicyKey   TEXT NULL,
                CompatibilityMetadataJson TEXT NULL,
                ProductionVersion INTEGER NULL,
                SupersedesAssetId  TEXT NULL,
                ProductionApprovedUtc TEXT NULL,
                IsContainerOnly     INTEGER NOT NULL DEFAULT 0,
                ParentAssetId       TEXT NULL,
                ScenarioLocationId  TEXT NULL,
                ScenarioId          TEXT NULL,
                LocationNodeKind    TEXT NULL,
                NarrativeDescription TEXT NULL,
                PathHints           INTEGER NULL,
                VoyeurNarrativeDescription TEXT NULL,
                VoyeurImagePrompt   TEXT NULL,
                SortOrder           INTEGER NULL,
                DramaInclude        INTEGER NOT NULL DEFAULT 1,
                DramaLocationId     TEXT NULL,
                DramaPrivacy        INTEGER NULL,
                DramaAdjacentJson   TEXT NULL,
                DramaSurfacesJson   TEXT NULL,
                DramaUndressLimit   TEXT NULL,
                DramaFacilitiesJson TEXT NULL,
                DramaSound          TEXT NULL,
                DramaWalkIn         INTEGER NULL,
                DramaOpportunity    TEXT NULL,
                DramaOwnerRole      TEXT NULL,
               DramaGarmentHints   TEXT NULL,
                DramaCoverJson      TEXT NULL,
                DramaVantagesJson   TEXT NULL,
                DramaSightlinesJson TEXT NULL,
                DramaEncounterRisk  INTEGER NULL,
                DramaRiskNote       TEXT NULL,
                ErrorMessage       TEXT NULL,
                CreatedUtc         TEXT NOT NULL,
                StartedUtc         TEXT NULL,
                CompletedUtc       TEXT NULL,
                UpdatedUtc         TEXT NOT NULL
            );
            CREATE INDEX IF NOT EXISTS IX_SceneAssets_IdentityPackId
                ON SceneAssets (IdentityPackId);
            CREATE INDEX IF NOT EXISTS IX_SceneAssets_Status
                ON SceneAssets (Status);
            """;
        await command.ExecuteNonQueryAsync(cancellationToken);
        foreach (var (name, sql) in new[]
        {
            ("Type", "ALTER TABLE SceneAssets ADD COLUMN Type TEXT NULL"),
            ("AssociationMetadataJson", "ALTER TABLE SceneAssets ADD COLUMN AssociationMetadataJson TEXT NULL"),
            ("SourceApprovalDecisionId", "ALTER TABLE SceneAssets ADD COLUMN SourceApprovalDecisionId TEXT NULL"),
            ("SourceSceneImageId", "ALTER TABLE SceneAssets ADD COLUMN SourceSceneImageId TEXT NULL"),
            ("SourceSha256", "ALTER TABLE SceneAssets ADD COLUMN SourceSha256 TEXT NULL"),
            ("SourceProvenanceJson", "ALTER TABLE SceneAssets ADD COLUMN SourceProvenanceJson TEXT NULL"),
            ("CandidateBatchId", "ALTER TABLE SceneAssets ADD COLUMN CandidateBatchId TEXT NULL"),
            ("CandidateDecision", "ALTER TABLE SceneAssets ADD COLUMN CandidateDecision TEXT NULL"),
            ("CandidateNotes", "ALTER TABLE SceneAssets ADD COLUMN CandidateNotes TEXT NULL"),
            ("CandidateSourceAssetId", "ALTER TABLE SceneAssets ADD COLUMN CandidateSourceAssetId TEXT NULL"),
            ("ProductionApprovalStatus", "ALTER TABLE SceneAssets ADD COLUMN ProductionApprovalStatus TEXT NULL"),
            ("ConsentState", "ALTER TABLE SceneAssets ADD COLUMN ConsentState TEXT NULL"),
            ("LicenseState", "ALTER TABLE SceneAssets ADD COLUMN LicenseState TEXT NULL"),
            ("LicenseLabel", "ALTER TABLE SceneAssets ADD COLUMN LicenseLabel TEXT NULL"),
            ("ApprovedUseScope", "ALTER TABLE SceneAssets ADD COLUMN ApprovedUseScope INTEGER NULL"),
            ("ContentPolicyKey", "ALTER TABLE SceneAssets ADD COLUMN ContentPolicyKey TEXT NULL"),
            ("CompatibilityMetadataJson", "ALTER TABLE SceneAssets ADD COLUMN CompatibilityMetadataJson TEXT NULL"),
            ("ProductionVersion", "ALTER TABLE SceneAssets ADD COLUMN ProductionVersion INTEGER NULL"),
            ("SupersedesAssetId", "ALTER TABLE SceneAssets ADD COLUMN SupersedesAssetId TEXT NULL"),
            ("ProductionApprovedUtc", "ALTER TABLE SceneAssets ADD COLUMN ProductionApprovedUtc TEXT NULL"),
            ("IsContainerOnly", "ALTER TABLE SceneAssets ADD COLUMN IsContainerOnly INTEGER NOT NULL DEFAULT 0"),
            ("ViewDescriptorJson", "ALTER TABLE SceneAssets ADD COLUMN ViewDescriptorJson TEXT NULL"),
            ("BodyView", "ALTER TABLE SceneAssets ADD COLUMN BodyView TEXT NULL"),
            ("BodyState", "ALTER TABLE SceneAssets ADD COLUMN BodyState TEXT NULL"),
            ("ParentAssetId", "ALTER TABLE SceneAssets ADD COLUMN ParentAssetId TEXT NULL"),
            ("ScenarioLocationId", "ALTER TABLE SceneAssets ADD COLUMN ScenarioLocationId TEXT NULL"),
            ("ScenarioId", "ALTER TABLE SceneAssets ADD COLUMN ScenarioId TEXT NULL"),
            // B-168: the location node's role, RP narrative, fixed path-hint bitmask and hidden-voyeur vantage.
            ("LocationNodeKind", "ALTER TABLE SceneAssets ADD COLUMN LocationNodeKind TEXT NULL"),
            ("NarrativeDescription", "ALTER TABLE SceneAssets ADD COLUMN NarrativeDescription TEXT NULL"),
            ("PathHints", "ALTER TABLE SceneAssets ADD COLUMN PathHints INTEGER NULL"),
            ("VoyeurNarrativeDescription", "ALTER TABLE SceneAssets ADD COLUMN VoyeurNarrativeDescription TEXT NULL"),
            ("VoyeurImagePrompt", "ALTER TABLE SceneAssets ADD COLUMN VoyeurImagePrompt TEXT NULL"),
            ("SortOrder", "ALTER TABLE SceneAssets ADD COLUMN SortOrder INTEGER NULL"),
            // Drama location bridge: the explicit metadata the Drama session projection reads.
            ("DramaInclude", "ALTER TABLE SceneAssets ADD COLUMN DramaInclude INTEGER NOT NULL DEFAULT 1"),
            ("DramaLocationId", "ALTER TABLE SceneAssets ADD COLUMN DramaLocationId TEXT NULL"),
            ("DramaPrivacy", "ALTER TABLE SceneAssets ADD COLUMN DramaPrivacy INTEGER NULL"),
            ("DramaAdjacentJson", "ALTER TABLE SceneAssets ADD COLUMN DramaAdjacentJson TEXT NULL"),
            // B-196: the wardrobe item's fixed garment-hint bitmask (its own column, never PathHints).
            ("WardrobeHints", "ALTER TABLE SceneAssets ADD COLUMN WardrobeHints INTEGER NULL"),
            // Drama place affordances (operator ruling B, 2026-11-30): the six affordances + the owner role live on
            // the asset row; null means "not authored" and the projection fails fast by name, never a default.
            ("DramaSurfacesJson", "ALTER TABLE SceneAssets ADD COLUMN DramaSurfacesJson TEXT NULL"),
            ("DramaUndressLimit", "ALTER TABLE SceneAssets ADD COLUMN DramaUndressLimit TEXT NULL"),
            ("DramaFacilitiesJson", "ALTER TABLE SceneAssets ADD COLUMN DramaFacilitiesJson TEXT NULL"),
            ("DramaSound", "ALTER TABLE SceneAssets ADD COLUMN DramaSound TEXT NULL"),
            ("DramaWalkIn", "ALTER TABLE SceneAssets ADD COLUMN DramaWalkIn INTEGER NULL"),
            ("DramaOpportunity", "ALTER TABLE SceneAssets ADD COLUMN DramaOpportunity TEXT NULL"),
            ("DramaOwnerRole", "ALTER TABLE SceneAssets ADD COLUMN DramaOwnerRole TEXT NULL"),
        ("DramaGarmentHints", "ALTER TABLE SceneAssets ADD COLUMN DramaGarmentHints TEXT NULL"),
            // D-239 (2026-12-08): the room graph Ã¢â‚¬â€ cover zones, vantages and sightlines. Authored together or not at
            // all; the projection refuses half a graph. Null means "not authored", an empty array is a real value.
            ("DramaCoverJson", "ALTER TABLE SceneAssets ADD COLUMN DramaCoverJson TEXT NULL"),
            ("DramaVantagesJson", "ALTER TABLE SceneAssets ADD COLUMN DramaVantagesJson TEXT NULL"),
            ("DramaSightlinesJson", "ALTER TABLE SceneAssets ADD COLUMN DramaSightlinesJson TEXT NULL"),
            // D-263 (2026-12-08): the encounter-risk score and its authored reason (the cost of the pair being found there).
            ("DramaEncounterRisk", "ALTER TABLE SceneAssets ADD COLUMN DramaEncounterRisk INTEGER NULL"),
            ("DramaRiskNote", "ALTER TABLE SceneAssets ADD COLUMN DramaRiskNote TEXT NULL")
        })
        {
            await using var check = connection.CreateCommand();
            check.CommandText = $"SELECT COUNT(*) FROM pragma_table_info('SceneAssets') WHERE name = '{name}'";
            if (Convert.ToInt32(await check.ExecuteScalarAsync(cancellationToken)) > 0) continue;
            await using var alter = connection.CreateCommand();
            alter.CommandText = sql;
            await alter.ExecuteNonQueryAsync(cancellationToken);
        }
        await using var unique = connection.CreateCommand();
        unique.CommandText = """
            CREATE UNIQUE INDEX IF NOT EXISTS UX_SceneAssets_Promotion
            ON SceneAssets (SourceApprovalDecisionId, Type, Name COLLATE NOCASE)
            WHERE SourceApprovalDecisionId IS NOT NULL;
            """;
        await unique.ExecuteNonQueryAsync(cancellationToken);

        // B-168: ONE container per scenario location. Guarded on the data being clean, so a legacy DB that still has
        // duplicates is not bricked at open; the create path pre-checks and refuses a second container regardless.
        await using (var duplicateCheck = connection.CreateCommand())
        {
            duplicateCheck.CommandText = """
                SELECT COUNT(*) FROM (
                    SELECT ScenarioId, ScenarioLocationId FROM SceneAssets
                    WHERE ScenarioId IS NOT NULL AND ScenarioLocationId IS NOT NULL
                    GROUP BY ScenarioId, ScenarioLocationId HAVING COUNT(*) > 1);
                """;
            var hasDuplicates = Convert.ToInt32(await duplicateCheck.ExecuteScalarAsync(cancellationToken)) > 0;
            if (!hasDuplicates)
            {
                await using var scenarioLocationUnique = connection.CreateCommand();
                scenarioLocationUnique.CommandText = """
                    CREATE UNIQUE INDEX IF NOT EXISTS UX_SceneAssets_ScenarioLocation
                    ON SceneAssets (ScenarioId, ScenarioLocationId)
                    WHERE ScenarioId IS NOT NULL AND ScenarioLocationId IS NOT NULL;
                    """;
                await scenarioLocationUnique.ExecuteNonQueryAsync(cancellationToken);
            }
        }

        await using var imageSchema = connection.CreateCommand();
        imageSchema.CommandText = """
            CREATE TABLE IF NOT EXISTS SceneAssetImages (
                Id TEXT PRIMARY KEY,
                AssetId TEXT NOT NULL,
                Kind TEXT NOT NULL,
                Status TEXT NOT NULL,
                Prompt TEXT NOT NULL DEFAULT '',
                SourceImageId TEXT NULL,
                ModelSnapshotJson TEXT NULL,
                AssociationMetadataJson TEXT NULL,
                FileRelativePath TEXT NULL,
                MediaType TEXT NOT NULL DEFAULT '',
                Width INTEGER NULL,
                Height INTEGER NULL,
                ByteLength INTEGER NOT NULL DEFAULT 0,
                Sha256 TEXT NOT NULL DEFAULT '',
                ErrorMessage TEXT NULL,
                SourceProvenanceJson TEXT NULL,
                ProductionApprovalStatus TEXT NULL,
                ConsentState TEXT NULL,
                LicenseState TEXT NULL,
                LicenseLabel TEXT NULL,
                ApprovedUseScope INTEGER NULL,
                ContentPolicyKey TEXT NULL,
                CompatibilityMetadataJson TEXT NULL,
                ProductionVersion INTEGER NULL,
                CandidateBatchId TEXT NULL,
                CandidateDecision TEXT NULL,
                CandidateNotes TEXT NULL,
                CreatedUtc TEXT NOT NULL,
                StartedUtc TEXT NULL,
                CompletedUtc TEXT NULL,
                UpdatedUtc TEXT NOT NULL,
                ValidationResultJson TEXT NULL,
                PipelineStepsJson TEXT NULL,
                NegativePrompt TEXT NULL,
                PromptCompilerId TEXT NULL,
                Seed INTEGER NULL,
                GateResultsJson TEXT NULL,
            SentInstructionSnapshot TEXT NULL,
                LocationAnalysisJson TEXT NULL,
                LocationAnalyzedSha256 TEXT NULL,
                LocationAnalyzedUtc TEXT NULL,
                FOREIGN KEY (AssetId) REFERENCES SceneAssets(Id),
                FOREIGN KEY (SourceImageId) REFERENCES SceneAssetImages(Id)
            );
            CREATE INDEX IF NOT EXISTS IX_SceneAssetImages_AssetId_CreatedUtc
                ON SceneAssetImages (AssetId, CreatedUtc DESC);
            CREATE INDEX IF NOT EXISTS IX_SceneAssetImages_Status
                ON SceneAssetImages (Status);
            """;
        await imageSchema.ExecuteNonQueryAsync(cancellationToken);

        foreach (var (name, sql) in new[]
        {
            ("ProductionVersion", "ALTER TABLE SceneAssetImages ADD COLUMN ProductionVersion INTEGER NULL"),
            ("CandidateBatchId", "ALTER TABLE SceneAssetImages ADD COLUMN CandidateBatchId TEXT NULL"),
            ("CandidateDecision", "ALTER TABLE SceneAssetImages ADD COLUMN CandidateDecision TEXT NULL"),
            ("CandidateNotes", "ALTER TABLE SceneAssetImages ADD COLUMN CandidateNotes TEXT NULL"),
            ("ValidationResultJson", "ALTER TABLE SceneAssetImages ADD COLUMN ValidationResultJson TEXT NULL"),
            ("PipelineStepsJson", "ALTER TABLE SceneAssetImages ADD COLUMN PipelineStepsJson TEXT NULL"),
            ("NegativePrompt", "ALTER TABLE SceneAssetImages ADD COLUMN NegativePrompt TEXT NULL"),
            ("PromptCompilerId", "ALTER TABLE SceneAssetImages ADD COLUMN PromptCompilerId TEXT NULL"),
            ("Seed", "ALTER TABLE SceneAssetImages ADD COLUMN Seed INTEGER NULL"),
            ("TagsJson", "ALTER TABLE SceneAssetImages ADD COLUMN TagsJson TEXT NULL"),
            ("DisplayName", "ALTER TABLE SceneAssetImages ADD COLUMN DisplayName TEXT NULL"),
            ("GateResultsJson", "ALTER TABLE SceneAssetImages ADD COLUMN GateResultsJson TEXT NULL"),
            // The instruction the editor actually received, when the send-time reference role clause added to the
            // compiled prompt Ã¢â‚¬â€ the asset row's own record of what the model read.
            ("SentInstructionSnapshot", "ALTER TABLE SceneAssetImages ADD COLUMN SentInstructionSnapshot TEXT NULL"),

            // B-160: what a vision model found IN this location image Ã¢â‚¬â€ its prose and its anchors, plus the checksum of
            // the exact version it analysed. The checksum is what makes the analysis answerable as stale rather than
            // silently describing a picture that has since been superseded.
            ("LocationAnalysisJson", "ALTER TABLE SceneAssetImages ADD COLUMN LocationAnalysisJson TEXT NULL"),
            ("LocationAnalyzedSha256", "ALTER TABLE SceneAssetImages ADD COLUMN LocationAnalyzedSha256 TEXT NULL"),
            ("LocationAnalyzedUtc", "ALTER TABLE SceneAssetImages ADD COLUMN LocationAnalyzedUtc TEXT NULL"),

            // B-197: the image a row was IMPORTED from (a Playground container image), written once at import. The
            // dedupe reads it Ã¢â‚¬â€ re-importing the same container adds only what is new Ã¢â‚¬â€ and the copy's independence
            // is the point: the source container can be deleted without touching this row or its file.
            ("ImportedFromImageId", "ALTER TABLE SceneAssetImages ADD COLUMN ImportedFromImageId TEXT NULL")
        })
        {
            await using var imageColumnCheck = connection.CreateCommand();
            imageColumnCheck.CommandText = $"SELECT COUNT(*) FROM pragma_table_info('SceneAssetImages') WHERE name = '{name}'";
            if (Convert.ToInt32(await imageColumnCheck.ExecuteScalarAsync(cancellationToken)) > 0) continue;
            await using var alterImage = connection.CreateCommand();
            alterImage.CommandText = sql;
            await alterImage.ExecuteNonQueryAsync(cancellationToken);
        }

        await using var candidateBatchIndex = connection.CreateCommand();
        candidateBatchIndex.CommandText = "CREATE INDEX IF NOT EXISTS IX_SceneAssetImages_CandidateBatchId ON SceneAssetImages (CandidateBatchId, CreatedUtc ASC);";
        await candidateBatchIndex.ExecuteNonQueryAsync(cancellationToken);

        await using var imageBackfill = connection.CreateCommand();
        imageBackfill.CommandText = """
            INSERT OR IGNORE INTO SceneAssetImages (
                Id, AssetId, Kind, Status, Prompt, SourceImageId, ModelSnapshotJson,
                AssociationMetadataJson, FileRelativePath, MediaType, Width, Height, ByteLength,
                Sha256, ErrorMessage, SourceProvenanceJson, ProductionApprovalStatus, ConsentState,
                LicenseState, LicenseLabel, ApprovedUseScope, ContentPolicyKey,
                CompatibilityMetadataJson, ProductionVersion, CandidateBatchId, CandidateDecision, CandidateNotes, CreatedUtc, StartedUtc, CompletedUtc, UpdatedUtc)
            SELECT Id, Id, Kind, Status, Prompt, SourceAssetId, ModelSnapshotJson,
                AssociationMetadataJson, FileRelativePath, MediaType, Width, Height, ByteLength,
                Sha256, ErrorMessage, SourceProvenanceJson, ProductionApprovalStatus, ConsentState,
                LicenseState, LicenseLabel, ApprovedUseScope, ContentPolicyKey,
                CompatibilityMetadataJson, ProductionVersion, NULL, NULL, NULL, CreatedUtc, StartedUtc, CompletedUtc, UpdatedUtc
            FROM SceneAssets
            WHERE IsContainerOnly = 0;
            """;
        await imageBackfill.ExecuteNonQueryAsync(cancellationToken);
    }
}
