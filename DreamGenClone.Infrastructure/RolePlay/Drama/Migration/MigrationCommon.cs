using System.Globalization;
using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// Shared helpers for the deterministic CP-1 converters (B-170 CONTENT-S2 section 6). Converters are data-driven and
/// re-runnable: the same input rows produce byte-identical payload JSON and entry files (R-5).
/// </summary>
internal static class MigrationCommon
{
    internal static string Serialize<T>(T payload) => JsonSerializer.Serialize(payload, DramaJson.Options);

    internal static string Source(params SourceItem[] items) => ContentPackFormat.FormatSourceList(items);

    internal static SourceItem Legacy(string table, string id, string? detail = null)
        => new("legacy", $"{table}#{id}", detail);

    internal static SourceItem Corpus(string file, string section, string? detail = null)
        => new("corpus", $"{file}#{section}", detail);

    /// <summary>Lowercases and hyphenates a legacy name for an entry id suffix (<c>"Sultry"</c> -> <c>"sultry"</c>).</summary>
    internal static string Kebab(string value)
        => value.Trim().ToLowerInvariant().Replace(' ', '-').Replace('_', '-');

    /// <summary>Formats a decimal as a canonical CEL number literal (no trailing fractional zeros).</summary>
    internal static string FormatDecimal(decimal value)
    {
        var rounded = decimal.Round(value, 2, MidpointRounding.AwayFromZero);
        var text = rounded.ToString(CultureInfo.InvariantCulture);
        if (text.Contains('.'))
        {
            text = text.TrimEnd('0').TrimEnd('.');
        }

        return text;
    }
}
