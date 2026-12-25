namespace DreamGenClone.Domain.ModelManager;

/// <summary>
/// Classifies provider base endpoints. A loopback or RFC1918 endpoint is an inference runtime this app owns
/// (LM Studio, llama.cpp, Ollama, Basalt on the LAN), which is the only class of provider that receives the
/// llama.cpp/Basalt <c>reasoning_effort</c> values.
/// </summary>
public static class ProviderEndpoint
{
    public static bool IsSelfHostedRuntime(string? baseUrl)
    {
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri))
            return false;
        if (uri.IsLoopback)
            return true;
        if (!System.Net.IPAddress.TryParse(uri.Host, out var address))
            return false;

        var bytes = address.GetAddressBytes();
        if (address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
        {
            return bytes[0] == 10
                || (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31)
                || (bytes[0] == 192 && bytes[1] == 168);
        }

        // IPv6: fc00::/7 unique-local, fe80::/10 link-local.
        return (bytes[0] & 0xFE) == 0xFC || (bytes[0] == 0xFE && (bytes[1] & 0xC0) == 0x80);
    }
}
