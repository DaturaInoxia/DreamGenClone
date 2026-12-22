// Passphrase-encrypted transfer of Model Manager secrets between Windows hosts.
//
// Commands (wired into the permanent DbQuery dispatcher in Program.cs):
//   modelmanager-secrets-export <outFile> [appsettingsLocalPath]
//   modelmanager-secrets-import <inFile> [appsettingsLocalPath]
//
// Why this exists: provider keys in the database are DPAPI-encrypted with DataProtectionScope.CurrentUser
// (Windows, same user), so they cannot cross hosts. modelmanager-export/modelmanager-import deliberately
// carry no keys at all. This command transfers the secrets separately, encrypted at rest with a passphrase
// (PBKDF2-SHA256 + AES-256-GCM), never in git, never in plaintext on disk, and never logged:
//   * providers' DB keys (decrypted on the source host, re-encrypted with the TARGET host's DPAPI on import),
//   * the ModelManagerSecrets section of the git-ignored appsettings.Local.json (CredentialReference secrets
//     such as the RunPod key consumed by IModelManagerSecretProvider).
//
// The export file is safe to carry over a private channel (USB/SCP); delete it after import. Keep it out of
// git (see .gitignore). The passphrase is entered interactively (or read from stdin when redirected) and is
// never accepted as a command-line argument.
//
// Source and target must be Windows hosts where the app's DPAPI (CurrentUser) keys are valid. Export must run
// as the Windows user who created the source keys; import as the Windows user who will run the app.

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.Sqlite;

internal static class ModelManagerSecretsTransfer
{
    internal const string FormatMarker = "DreamGenClone.ModelManager.Secrets";
    internal const int FormatVersion = 1;
    internal const string PayloadMarker = "DreamGenClone.ModelManager.SecretsPayload";
    internal const string LocalSettingsSection = "ModelManagerSecrets";
    public const string DefaultLocalSettingsPath = "DreamGenClone.Web/appsettings.Local.json";

    private const int DefaultIterations = 600_000;
    private const int MinIterations = 100_000;
    private const int MaxIterations = 5_000_000;
    private const int SaltBytes = 16;
    private const int NonceBytes = 12;
    private const int TagBytes = 16;
    private const int KeyBytes = 32;

    // ---------------------------------------------------------------------
    // Export / import
    // ---------------------------------------------------------------------

    public static async Task<int> ExportAsync(
        SqliteConnection source,
        string outFile,
        string? appSettingsLocalPath,
        string passphrase)
    {
        EnsureWindows();
        var providers = new JsonArray();
        var providerCount = 0;

        await using (var command = source.CreateCommand())
        {
            command.CommandText =
                "SELECT Id, Name, ApiKeyEncrypted FROM Providers " +
                "WHERE ApiKeyEncrypted IS NOT NULL AND TRIM(ApiKeyEncrypted) <> '' ORDER BY Id;";
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var id = reader.GetString(0);
                var name = reader.IsDBNull(1) ? string.Empty : reader.GetString(1);
                var encrypted = reader.GetString(2);

                string apiKey;
                try
                {
                    apiKey = DecryptForCurrentUser(encrypted);
                }
                catch (Exception exception) when (exception is CryptographicException or FormatException)
                {
                    throw new InvalidOperationException(
                        $"Provider '{id}' ({name}) API key could not be decrypted on this host. " +
                        "Run the export as the Windows user/host that entered the key.", exception);
                }

                providers.Add(new JsonObject
                {
                    ["id"] = id,
                    ["name"] = name,
                    ["apiKey"] = apiKey,
                });
                providerCount++;
            }
        }

        var settingsPath = ResolveLocalSettingsPath(appSettingsLocalPath);
        var credentialSecrets = ReadCredentialSecrets(settingsPath, out var settingsExisted);

        var payload = new JsonObject
        {
            ["format"] = PayloadMarker,
            ["formatVersion"] = FormatVersion,
            ["providers"] = providers,
            ["credentialSecrets"] = ToJsonObject(credentialSecrets),
        };

        var envelope = Protect(payload.ToJsonString(), passphrase, DateTime.UtcNow);
        var fullOutPath = Path.GetFullPath(outFile);
        var outDirectory = Path.GetDirectoryName(fullOutPath);
        if (!string.IsNullOrEmpty(outDirectory))
        {
            Directory.CreateDirectory(outDirectory);
        }

        await File.WriteAllTextAsync(fullOutPath, envelope);

        Console.WriteLine($"Encrypted Model Manager secrets written: {fullOutPath}");
        Console.WriteLine(
            $"  provider keys: {providerCount}; credential secrets: {credentialSecrets.Count} " +
            $"({(settingsExisted ? "from " + settingsPath : "appsettings.Local.json not found")}); format: AES-256-GCM / PBKDF2-SHA256");
        Console.WriteLine("  No plaintext keys were written. Delete this file after importing it on the target host.");
        return 0;
    }

    public static async Task<int> ImportAsync(
        SqliteConnection target,
        string inFile,
        string? appSettingsLocalPath,
        string passphrase)
    {
        EnsureWindows();
        if (!File.Exists(inFile))
        {
            throw new FileNotFoundException($"Secrets export file not found: {inFile}", inFile);
        }

        var payloadText = Unprotect(await File.ReadAllTextAsync(inFile), passphrase);

        JsonObject payload;
        try
        {
            payload = JsonNode.Parse(payloadText) as JsonObject
                      ?? throw new JsonException("root must be an object");
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException("The decrypted secrets payload is not valid JSON.", exception);
        }

        if (payload["format"]?.GetValue<string>() != PayloadMarker)
        {
            throw new InvalidOperationException(
                $"'{inFile}' is not a DreamGenClone Model Manager secrets export (missing or wrong payload marker).");
        }

        var payloadVersion = payload["formatVersion"]?.GetValue<int>() ?? 0;
        if (payloadVersion > FormatVersion)
        {
            throw new InvalidOperationException(
                $"Secrets payload formatVersion {payloadVersion} is newer than this importer supports (max {FormatVersion}).");
        }

        var providerRows = payload["providers"] as JsonArray
                           ?? throw new InvalidOperationException("Secrets payload is missing the 'providers' array.");
        var credentialSecrets = ReadCredentialSecretsFromPayload(payload["credentialSecrets"]);

        // ---- Validate provider ids against the target BEFORE writing anything ----
        var targetProviderIds = new HashSet<string>(StringComparer.Ordinal);
        await using (var command = target.CreateCommand())
        {
            command.CommandText = "SELECT Id FROM Providers;";
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                targetProviderIds.Add(reader.GetString(0));
            }
        }

        var updates = new List<(string Id, string EncryptedKey)>();
        var missingProviderIds = new List<string>();
        foreach (var node in providerRows)
        {
            if (node is not JsonObject row
                || row["id"]?.GetValue<string>() is not { Length: > 0 } id
                || row["apiKey"]?.GetValue<string>() is not { Length: > 0 } apiKey)
            {
                throw new InvalidOperationException("Secrets payload contains a provider row without 'id'/'apiKey'.");
            }

            if (!targetProviderIds.Contains(id))
            {
                missingProviderIds.Add(id);
                continue;
            }

            updates.Add((id, EncryptForCurrentUser(apiKey)));
        }

        if (missingProviderIds.Count > 0)
        {
            throw new InvalidOperationException(
                $"Target database has no provider row for {missingProviderIds.Count} exported provider id(s): " +
                $"{string.Join(", ", missingProviderIds)}. Run modelmanager-import on the target first; no changes were made.");
        }

        await using (var transaction = (SqliteTransaction)await target.BeginTransactionAsync())
        {
            foreach (var (id, encryptedKey) in updates)
            {
                await using var command = target.CreateCommand();
                command.Transaction = transaction;
                command.CommandText = "UPDATE Providers SET ApiKeyEncrypted = $key WHERE Id = $id;";
                command.Parameters.AddWithValue("$key", encryptedKey);
                command.Parameters.AddWithValue("$id", id);
                var affected = await command.ExecuteNonQueryAsync();
                if (affected != 1)
                {
                    throw new InvalidOperationException(
                        $"Expected to update exactly one provider row for '{id}' but updated {affected}; rolling back.");
                }
            }

            await transaction.CommitAsync();
        }

        var settingsPath = ResolveLocalSettingsPath(appSettingsLocalPath);
        var credentialSecretsWritten = credentialSecrets.Count == 0
            ? 0
            : MergeCredentialSecrets(settingsPath, credentialSecrets);

        Console.WriteLine($"Imported Model Manager secrets from {Path.GetFullPath(inFile)}");
        Console.WriteLine(
            $"  provider keys re-encrypted for this Windows user: {updates.Count}; " +
            $"credential secrets written to {settingsPath}: {credentialSecretsWritten}");
        Console.WriteLine("  Provider keys are DPAPI-encrypted for this host/user; the app must run as this user.");
        return 0;
    }

    // ---------------------------------------------------------------------
    // Crypto envelope
    // ---------------------------------------------------------------------

    /// <summary>Encrypts a UTF-8 payload under a passphrase and returns the JSON envelope.</summary>
    internal static string Protect(string payloadPlaintext, string passphrase, DateTime generatedUtc)
    {
        if (string.IsNullOrEmpty(passphrase))
        {
            throw new ArgumentException("A non-empty passphrase is required.", nameof(passphrase));
        }

        var salt = RandomNumberGenerator.GetBytes(SaltBytes);
        var nonce = RandomNumberGenerator.GetBytes(NonceBytes);
        var key = DeriveKey(passphrase, salt, DefaultIterations);
        var plaintext = Encoding.UTF8.GetBytes(payloadPlaintext);
        var ciphertext = new byte[plaintext.Length];
        var tag = new byte[TagBytes];

        try
        {
            using var aes = new AesGcm(key, TagBytes);
            aes.Encrypt(nonce, plaintext, ciphertext, tag, AssociatedData(FormatVersion));
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }

        var envelope = new JsonObject
        {
            ["format"] = FormatMarker,
            ["formatVersion"] = FormatVersion,
            ["generatedUtc"] = generatedUtc.ToString("o"),
            ["kdf"] = "PBKDF2-SHA256",
            ["iterations"] = DefaultIterations,
            ["salt"] = Convert.ToBase64String(salt),
            ["nonce"] = Convert.ToBase64String(nonce),
            ["ciphertext"] = Convert.ToBase64String(ciphertext),
            ["tag"] = Convert.ToBase64String(tag),
        };
        return envelope.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
    }

    /// <summary>Decrypts an envelope; throws when the passphrase is wrong or the envelope was modified.</summary>
    internal static string Unprotect(string envelopeJson, string passphrase)
    {
        if (string.IsNullOrEmpty(passphrase))
        {
            throw new ArgumentException("A non-empty passphrase is required.", nameof(passphrase));
        }

        JsonObject envelope;
        try
        {
            envelope = JsonNode.Parse(envelopeJson) as JsonObject
                       ?? throw new JsonException("root must be an object");
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException("The secrets file is not valid JSON.", exception);
        }

        if (envelope["format"]?.GetValue<string>() != FormatMarker)
        {
            throw new InvalidOperationException(
                "The secrets file is not a DreamGenClone Model Manager secrets export (missing or wrong 'format').");
        }

        var version = envelope["formatVersion"]?.GetValue<int>() ?? 0;
        if (version > FormatVersion)
        {
            throw new InvalidOperationException(
                $"Secrets file formatVersion {version} is newer than this importer supports (max {FormatVersion}).");
        }

        if (envelope["kdf"]?.GetValue<string>() != "PBKDF2-SHA256")
        {
            throw new InvalidOperationException("Unsupported secrets file KDF (expected PBKDF2-SHA256).");
        }

        var iterations = envelope["iterations"]?.GetValue<int>() ?? 0;
        if (iterations < MinIterations || iterations > MaxIterations)
        {
            throw new InvalidOperationException($"Secrets file PBKDF2 iteration count {iterations} is outside the supported range.");
        }

        var salt = Convert.FromBase64String(RequiredString(envelope, "salt"));
        var nonce = Convert.FromBase64String(RequiredString(envelope, "nonce"));
        var ciphertext = Convert.FromBase64String(RequiredString(envelope, "ciphertext"));
        var tag = Convert.FromBase64String(RequiredString(envelope, "tag"));

        if (salt.Length != SaltBytes || nonce.Length != NonceBytes || tag.Length != TagBytes)
        {
            throw new InvalidOperationException("Secrets file has malformed salt/nonce/tag lengths.");
        }

        var key = DeriveKey(passphrase, salt, iterations);
        var plaintext = new byte[ciphertext.Length];
        try
        {
            using var aes = new AesGcm(key, TagBytes);
            aes.Decrypt(nonce, ciphertext, tag, plaintext, AssociatedData(version));
        }
        catch (CryptographicException exception)
        {
            throw new InvalidOperationException(
                "Could not decrypt the secrets file: wrong passphrase, or the file was modified/corrupted.", exception);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }

        return Encoding.UTF8.GetString(plaintext);
    }

    private static byte[] DeriveKey(string passphrase, byte[] salt, int iterations)
        => Rfc2898DeriveBytes.Pbkdf2(passphrase, salt, iterations, HashAlgorithmName.SHA256, KeyBytes);

    private static byte[] AssociatedData(int formatVersion)
        => Encoding.UTF8.GetBytes($"{FormatMarker}:{formatVersion}");

    private static string RequiredString(JsonObject root, string property)
        => root[property]?.GetValue<string>() is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException($"Secrets file is missing required '{property}'.");

    // ---------------------------------------------------------------------
    // Local secrets file
    // ---------------------------------------------------------------------

    internal static string ResolveLocalSettingsPath(string? explicitPath)
    {
        if (!string.IsNullOrWhiteSpace(explicitPath))
        {
            return Path.GetFullPath(explicitPath);
        }

        for (var directory = new DirectoryInfo(Directory.GetCurrentDirectory()); directory is not null; directory = directory.Parent)
        {
            var webDirectory = Path.Combine(directory.FullName, "DreamGenClone.Web");
            if (Directory.Exists(webDirectory))
            {
                return Path.Combine(webDirectory, "appsettings.Local.json");
            }
        }

        return Path.GetFullPath(DefaultLocalSettingsPath);
    }

    private static Dictionary<string, string> ReadCredentialSecrets(string settingsPath, out bool settingsExisted)
    {
        settingsExisted = File.Exists(settingsPath);
        if (!settingsExisted)
        {
            return new Dictionary<string, string>(StringComparer.Ordinal);
        }

        JsonObject root;
        try
        {
            root = JsonNode.Parse(File.ReadAllText(settingsPath)) as JsonObject
                   ?? throw new JsonException("root must be an object");
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException($"Could not parse {settingsPath}: {exception.Message}", exception);
        }

        return ReadCredentialSecretsFromPayload(root[LocalSettingsSection]);
    }

    private static Dictionary<string, string> ReadCredentialSecretsFromPayload(JsonNode? node)
    {
        var secrets = new Dictionary<string, string>(StringComparer.Ordinal);
        if (node is null)
        {
            return secrets;
        }

        if (node is not JsonObject section)
        {
            throw new InvalidOperationException($"'{LocalSettingsSection}' must be a JSON object of secret name -> value.");
        }

        foreach (var (name, valueNode) in section)
        {
            if (valueNode is JsonValue value && value.TryGetValue<string>(out var secret) && !string.IsNullOrWhiteSpace(secret))
            {
                secrets[name] = secret;
            }
        }

        return secrets;
    }

    private static int MergeCredentialSecrets(string settingsPath, IReadOnlyDictionary<string, string> secrets)
    {
        JsonObject root;
        if (File.Exists(settingsPath))
        {
            try
            {
                root = JsonNode.Parse(File.ReadAllText(settingsPath)) as JsonObject
                       ?? throw new JsonException("root must be an object");
            }
            catch (JsonException exception)
            {
                throw new InvalidOperationException($"Could not parse {settingsPath}: {exception.Message}", exception);
            }
        }
        else
        {
            root = new JsonObject();
        }

        if (root[LocalSettingsSection] is not null and not JsonObject)
        {
            throw new InvalidOperationException($"'{LocalSettingsSection}' in {settingsPath} must be a JSON object.");
        }

        var section = root[LocalSettingsSection] as JsonObject ?? new JsonObject();
        root[LocalSettingsSection] = section;
        foreach (var (name, secret) in secrets)
        {
            section[name] = secret;
        }

        var directory = Path.GetDirectoryName(settingsPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(settingsPath, root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        return secrets.Count;
    }

    private static JsonObject ToJsonObject(IReadOnlyDictionary<string, string> values)
    {
        var result = new JsonObject();
        foreach (var (name, value) in values)
        {
            result[name] = value;
        }

        return result;
    }

    // ---------------------------------------------------------------------
    // DPAPI (Windows, CurrentUser) — mirrors ApiKeyEncryptionService
    // ---------------------------------------------------------------------

    private static void EnsureWindows()
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException(
                "Model Manager API keys use Windows DPAPI (DataProtectionScope.CurrentUser). " +
                "Secrets export/import is only supported on Windows hosts.");
        }
    }

    internal static string EncryptForCurrentUser(string plaintext)
    {
        if (OperatingSystem.IsWindows())
        {
            var encrypted = ProtectedData.Protect(
                Encoding.UTF8.GetBytes(plaintext), null, DataProtectionScope.CurrentUser);
            return Convert.ToBase64String(encrypted);
        }

        throw new PlatformNotSupportedException(
            "Model Manager API keys use Windows DPAPI (DataProtectionScope.CurrentUser).");
    }

    internal static string DecryptForCurrentUser(string encryptedBase64)
    {
        if (OperatingSystem.IsWindows())
        {
            var decrypted = ProtectedData.Unprotect(
                Convert.FromBase64String(encryptedBase64), null, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(decrypted);
        }

        throw new PlatformNotSupportedException(
            "Model Manager API keys use Windows DPAPI (DataProtectionScope.CurrentUser).");
    }
}
