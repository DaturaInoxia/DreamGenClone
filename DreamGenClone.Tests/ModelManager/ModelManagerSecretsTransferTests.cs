using System.Text.Json.Nodes;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Tests.ModelManager;

/// <summary>
/// The passphrase-encrypted Model Manager secrets transfer: the envelope round-trips under the right passphrase,
/// rejects a wrong passphrase or a tampered envelope, and a full export/import moves provider keys (re-encrypted
/// with the target user's DPAPI) and appsettings.Local.json credential secrets without ever writing plaintext.
/// </summary>
public sealed class ModelManagerSecretsTransferTests
{
    [Fact]
    public void ProtectUnprotect_RoundTrips_AndRejectsWrongPassphraseOrTampering()
    {
        const string payload = "{\"format\":\"test\",\"secret\":\"sk-plaintext-marker\"}";
        var envelope = ModelManagerSecretsTransfer.Protect(payload, "correct horse battery staple", DateTime.UtcNow);

        Assert.DoesNotContain("sk-plaintext-marker", envelope, StringComparison.Ordinal);
        Assert.Equal(payload, ModelManagerSecretsTransfer.Unprotect(envelope, "correct horse battery staple"));

        Assert.Throws<InvalidOperationException>(
            () => ModelManagerSecretsTransfer.Unprotect(envelope, "wrong passphrase"));

        var tampered = JsonNode.Parse(envelope)!.AsObject();
        var ciphertext = Convert.FromBase64String(tampered["ciphertext"]!.GetValue<string>());
        ciphertext[0] ^= 0xFF;
        tampered["ciphertext"] = Convert.ToBase64String(ciphertext);
        Assert.Throws<InvalidOperationException>(
            () => ModelManagerSecretsTransfer.Unprotect(tampered.ToJsonString(), "correct horse battery staple"));
    }

    [Fact]
    public async Task ExportAndImport_TransfersProviderKeysAndCredentialSecretsWithoutPlaintextOnDisk()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var root = Path.Combine(Path.GetTempPath(), $"dgc-secrets-transfer-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        try
        {
            var passphrase = "test passphrase 123";
            var sourceDbPath = Path.Combine(root, "source.db");
            var targetDbPath = Path.Combine(root, "target.db");
            var secretsFile = Path.Combine(root, "model-manager.secrets.json");
            var sourceSettingsPath = Path.Combine(root, "appsettings.Local.json");
            var targetSettingsPath = Path.Combine(root, "target.appsettings.Local.json");
            const string providerKey = "sk-source-provider-key";
            const string credentialSecret = "rps-source-credential-secret";

            await File.WriteAllTextAsync(
                sourceSettingsPath,
                "{\"ModelManagerSecrets\":{\"RunPod\":\"" + credentialSecret + "\"},\"OtherSetting\":\"keep-me\"}");
            await File.WriteAllTextAsync(targetSettingsPath, "{\"OtherSetting\":\"keep-me\"}");

            await using (var source = new SqliteConnection($"Data Source={sourceDbPath};Pooling=False"))
            {
                await source.OpenAsync();
                await ExecuteAsync(source, "CREATE TABLE Providers (Id TEXT PRIMARY KEY, Name TEXT, ApiKeyEncrypted TEXT);");
                await ExecuteAsync(source,
                    "INSERT INTO Providers VALUES ('p1', 'Provider', $key);",
                    ("$key", ModelManagerSecretsTransfer.EncryptForCurrentUser(providerKey)));
                await ExecuteAsync(source, "INSERT INTO Providers VALUES ('p2', 'Keyless', NULL);");

                Assert.Equal(0, await ModelManagerSecretsTransfer.ExportAsync(source, secretsFile, sourceSettingsPath, passphrase));
            }

            var secretsText = await File.ReadAllTextAsync(secretsFile);
            Assert.DoesNotContain(providerKey, secretsText, StringComparison.Ordinal);
            Assert.DoesNotContain(credentialSecret, secretsText, StringComparison.Ordinal);

            await using (var target = new SqliteConnection($"Data Source={targetDbPath};Pooling=False"))
            {
                await target.OpenAsync();
                await ExecuteAsync(target, "CREATE TABLE Providers (Id TEXT PRIMARY KEY, Name TEXT, ApiKeyEncrypted TEXT);");
                await ExecuteAsync(target, "INSERT INTO Providers VALUES ('p1', 'Provider', NULL);");
                await ExecuteAsync(target, "INSERT INTO Providers VALUES ('p2', 'Keyless', NULL);");

                Assert.Throws<InvalidOperationException>(() =>
                    ModelManagerSecretsTransfer.ImportAsync(target, secretsFile, targetSettingsPath, "wrong passphrase")
                        .GetAwaiter().GetResult());

                Assert.Equal(0, await ModelManagerSecretsTransfer.ImportAsync(target, secretsFile, targetSettingsPath, passphrase));

                var encrypted = (string?)await ScalarAsync(target, "SELECT ApiKeyEncrypted FROM Providers WHERE Id = 'p1';");
                Assert.NotNull(encrypted);
                Assert.Equal(providerKey, ModelManagerSecretsTransfer.DecryptForCurrentUser(encrypted!));
                Assert.Null(await ScalarAsync(target, "SELECT ApiKeyEncrypted FROM Providers WHERE Id = 'p2';"));
            }

            var targetSettings = JsonNode.Parse(await File.ReadAllTextAsync(targetSettingsPath))!.AsObject();
            Assert.Equal("keep-me", targetSettings["OtherSetting"]!.GetValue<string>());
            Assert.Equal(
                credentialSecret,
                targetSettings["ModelManagerSecrets"]!["RunPod"]!.GetValue<string>());
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static async Task ExecuteAsync(
        SqliteConnection connection,
        string sql,
        params (string Name, object Value)[] parameters)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        await command.ExecuteNonQueryAsync();
    }

    private static async Task<object?> ScalarAsync(SqliteConnection connection, string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        var value = await command.ExecuteScalarAsync();
        return value is DBNull ? null : value;
    }
}
