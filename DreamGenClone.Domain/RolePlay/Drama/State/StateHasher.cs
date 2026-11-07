using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace DreamGenClone.Domain.RolePlay.Drama.State;

/// <summary>
/// B-170 DATA-MODEL section 0: the state hash is SHA-256 over the canonical UTF-8 JSON, expressed as lowercase hex.
/// </summary>
public static class StateHasher
{
    public static string Compute<T>(T value)
    {
        ArgumentNullException.ThrowIfNull(value);

        var json = JsonSerializer.Serialize(value, DramaJson.Options);
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(json));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
