using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;

/// <summary>B-170 DATA-MODEL 10.2 <c>SourceJson</c> item: one provenance source (<c>legacy</c>, <c>corpus</c>, or <c>generated</c>).</summary>
public sealed record SourceItem(string Type, string Ref, string? Detail);

/// <summary>
/// B-170 DATA-MODEL 10.2: one parsed content-pack entry file. <see cref="Source"/> and <see cref="PayloadJson"/> hold
/// the raw section text so a canonical file round-trips byte-for-byte; <see cref="SourceJson"/> is the structured
/// provenance the seeder stores in <c>DramaCatalogEntries.SourceJson</c>.
/// </summary>
public sealed record ContentPackEntry(
    string Kind,
    string EntryId,
    string Scope,
    string Title,
    string Description,
    string Source,
    string PayloadJson)
{
    public string SourceJson => ContentPackFormat.ToSourceJson(Source);
}

/// <summary>B-170 DATA-MODEL 10.1 <c>pack.json</c> manifest.</summary>
public sealed record ContentPackManifest(
    string PackId,
    string PackVersion,
    string CreatedUtc,
    int EntryCount,
    string PackHash);

/// <summary>
/// B-170 DATA-MODEL section 10: the versioned content-pack file format — one markdown entry file per catalog entry
/// (front matter + <c>## Description</c> + <c>## Source</c> + <c>## Payload</c> with exactly one fenced <c>json</c>
/// block) plus a <c>pack.json</c> manifest. Reading, writing, and the pack hash are pure string/JSON operations; any
/// malformed file throws <see cref="DramaConfigurationException"/> with <c>DRAMA-SEED-001</c>.
/// </summary>
public static class ContentPackFormat
{
    private const string JsonFenceOpen = "```json\n";
    private const string JsonFenceClose = "```\n";
    private const string JsonFenceCloseMarker = "\n```\n";
    private const string DescHeader = "\n## Description\n";
    private const string SourceHeader = "\n\n## Source\n";
    private const string PayloadHeader = "\n\n## Payload\n";

    /// <summary>Parses one entry file (DATA-MODEL 10.2). Throws on malformed front matter or any block count other than exactly one JSON block.</summary>
    public static ContentPackEntry ReadEntry(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var t = Normalize(text);

        if (!t.StartsWith("---\n", StringComparison.Ordinal))
            throw FormatError("entry file must begin with a '---' front-matter delimiter.");

        var frontClose = t.IndexOf("\n---\n", 3, StringComparison.Ordinal);
        if (frontClose < 0)
            throw FormatError("front matter is unterminated: missing the closing '---' delimiter.");

        var frontBody = t[4..frontClose];
        var (kind, entryId, scope, title) = ParseFrontMatter(frontBody);

        var sections = t[(frontClose + "\n---\n".Length)..];
        if (!sections.StartsWith(DescHeader, StringComparison.Ordinal))
            throw FormatError("expected a '## Description' section after the front matter.");

        var descEnd = sections.IndexOf(SourceHeader, DescHeader.Length, StringComparison.Ordinal);
        if (descEnd < 0)
            throw FormatError("missing '## Source' section.");
        var description = sections[DescHeader.Length..descEnd];

        var sourceStart = descEnd + SourceHeader.Length;
        var sourceEnd = sections.IndexOf(PayloadHeader, sourceStart, StringComparison.Ordinal);
        if (sourceEnd < 0)
            throw FormatError("missing '## Payload' section.");
        var source = sections[sourceStart..sourceEnd];

        var payloadStart = sourceEnd + PayloadHeader.Length;
        if (!sections[payloadStart..].StartsWith(JsonFenceOpen, StringComparison.Ordinal))
            throw FormatError("the '## Payload' section must contain exactly one fenced json block.");
        var jsonStart = payloadStart + JsonFenceOpen.Length;
        var jsonEnd = sections.IndexOf(JsonFenceCloseMarker, jsonStart, StringComparison.Ordinal);
        if (jsonEnd < 0)
            throw FormatError("the '## Payload' json block is unterminated (missing a closing '```' fence).");
        var payloadJson = sections[jsonStart..jsonEnd];
        var after = sections[(jsonEnd + JsonFenceCloseMarker.Length)..];
        if (after.Length != 0)
            throw FormatError("unexpected content after the '## Payload' json block: exactly one json block is allowed.");

        return new ContentPackEntry(kind, entryId, scope, title, description, source, payloadJson);
    }

    /// <summary>Writes one entry file in the canonical DATA-MODEL 10.2 layout (the inverse of <see cref="ReadEntry"/>).</summary>
    public static string WriteEntry(ContentPackEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        RequireNonEmpty(entry.Kind, nameof(entry.Kind));
        RequireNonEmpty(entry.EntryId, nameof(entry.EntryId));
        RequireNonEmpty(entry.Scope, nameof(entry.Scope));
        RequireNonEmpty(entry.Title, nameof(entry.Title));

        var sb = new StringBuilder();
        sb.Append("---\n");
        sb.Append("kind: ").Append(entry.Kind).Append('\n');
        sb.Append("entryId: ").Append(entry.EntryId).Append('\n');
        sb.Append("scope: ").Append(entry.Scope).Append('\n');
        sb.Append("title: ").Append(entry.Title).Append('\n');
        sb.Append("---\n");
        sb.Append('\n');
        sb.Append("## Description\n");
        sb.Append(entry.Description).Append('\n');
        sb.Append('\n');
        sb.Append("## Source\n");
        sb.Append(entry.Source).Append('\n');
        sb.Append('\n');
        sb.Append("## Payload\n");
        sb.Append(JsonFenceOpen);
        sb.Append(entry.PayloadJson).Append('\n');
        sb.Append(JsonFenceClose);
        return sb.ToString();
    }

    /// <summary>Parses the <c>## Source</c> list (<c>- type: ref (detail)</c>) into structured provenance items.</summary>
    public static IReadOnlyList<SourceItem> ParseSourceList(string sourceText)
    {
        ArgumentNullException.ThrowIfNull(sourceText);

        var items = new List<SourceItem>();
        foreach (var line in sourceText.Split('\n'))
        {
            var content = line.Trim();
            if (content.Length == 0)
                continue;

            if (!content.StartsWith("- ", StringComparison.Ordinal))
                throw FormatError($"malformed source line '{line}': expected '- type: ref (detail)'.");
            content = content[2..];

            var colon = content.IndexOf(':');
            if (colon <= 0)
                throw FormatError($"malformed source line '{line}': missing ':' after the source type.");
            var type = content[..colon].Trim();
            if (type.Length == 0)
                throw FormatError($"malformed source line '{line}': empty source type.");

            var rest = content[(colon + 1)..].Trim();
            var paren = rest.IndexOf(" (", StringComparison.Ordinal);
            if (paren < 0)
            {
                if (rest.Length == 0)
                    throw FormatError($"malformed source line '{line}': empty reference.");
                items.Add(new SourceItem(type, rest, null));
                continue;
            }

            var refValue = rest[..paren].Trim();
            if (refValue.Length == 0)
                throw FormatError($"malformed source line '{line}': empty reference.");
            if (!rest.EndsWith(")", StringComparison.Ordinal))
                throw FormatError($"malformed source line '{line}': unterminated detail parenthesis.");
            var detail = rest[(paren + 2)..(rest.Length - 1)].Trim();
            items.Add(new SourceItem(type, refValue, detail));
        }

        return items;
    }

    /// <summary>Renders structured provenance items back into the <c>## Source</c> list text.</summary>
    public static string FormatSourceList(IReadOnlyList<SourceItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        var sb = new StringBuilder();
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            sb.Append("- ").Append(item.Type).Append(": ").Append(item.Ref);
            if (item.Detail is not null && item.Detail.Length > 0)
                sb.Append(" (").Append(item.Detail).Append(')');
            if (i < items.Count - 1)
                sb.Append('\n');
        }

        return sb.ToString();
    }

    /// <summary>The structured <c>SourceJson</c> (canonical camelCase JSON array) for the <c>## Source</c> list.</summary>
    public static string ToSourceJson(string sourceText)
        => JsonSerializer.Serialize(ParseSourceList(sourceText), DramaJson.Options);

    /// <summary>Parses a <c>pack.json</c> manifest.</summary>
    public static ContentPackManifest ReadManifest(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        try
        {
            var manifest = JsonSerializer.Deserialize<ContentPackManifest>(json, DramaJson.Options);
            if (manifest is null)
                throw FormatError("pack manifest must be a JSON object.");
            return manifest;
        }
        catch (JsonException ex)
        {
            throw FormatError($"invalid pack manifest JSON: {ex.Message}");
        }
    }

    /// <summary>Serializes a <c>pack.json</c> manifest (canonical camelCase JSON).</summary>
    public static string WriteManifest(ContentPackManifest manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        return JsonSerializer.Serialize(manifest, DramaJson.Options);
    }

    /// <summary>
    /// B-170 DATA-MODEL 10.2: <c>packHash</c> = SHA-256 over the sorted (ordinal) entry payload hashes, as lowercase hex.
    /// </summary>
    public static string ComputePackHash(IEnumerable<string> entryPayloadHashes)
    {
        ArgumentNullException.ThrowIfNull(entryPayloadHashes);

        var sorted = entryPayloadHashes.OrderBy(hash => hash, StringComparer.Ordinal).ToArray();
        return Sha256Hex(string.Concat(sorted));
    }

    /// <summary>SHA-256 over a UTF-8 string, as lowercase hex.</summary>
    public static string Sha256Hex(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(value));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static (string Kind, string EntryId, string Scope, string Title) ParseFrontMatter(string body)
    {
        var seen = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var line in body.Split('\n'))
        {
            var colon = line.IndexOf(':');
            if (colon <= 0)
                throw FormatError($"malformed front-matter line '{line}': expected 'key: value'.");
            var key = line[..colon].Trim();
            var value = line[(colon + 1)..].Trim();
            if (key.Length == 0)
                throw FormatError("front-matter key must not be empty.");
            if (value.Length == 0)
                throw FormatError($"front-matter key '{key}' must have a non-empty value.");
            if (!seen.TryAdd(key, value))
                throw FormatError($"duplicate front-matter key '{key}'.");
        }

        if (!seen.TryGetValue("kind", out var kind))
            throw FormatError("front matter is missing the required key 'kind'.");
        if (!seen.TryGetValue("entryId", out var entryId))
            throw FormatError("front matter is missing the required key 'entryId'.");
        if (!seen.TryGetValue("scope", out var scope))
            throw FormatError("front matter is missing the required key 'scope'.");
        if (!seen.TryGetValue("title", out var title))
            throw FormatError("front matter is missing the required key 'title'.");

        foreach (var key in seen.Keys)
        {
            if (key is not ("kind" or "entryId" or "scope" or "title"))
                throw FormatError($"unknown front-matter key '{key}'.");
        }

        return (kind, entryId, scope, title);
    }

    private static string Normalize(string text) => text.Replace("\r\n", "\n").Replace('\r', '\n');

    private static void RequireNonEmpty(string value, string name)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException($"{name} is required and must be non-empty.", name);
    }

    private static DramaConfigurationException FormatError(string message)
        => new("DRAMA-SEED-001", $"Content pack format error: {message}");
}
