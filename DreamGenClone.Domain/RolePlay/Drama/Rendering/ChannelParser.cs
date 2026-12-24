using System.Text;

namespace DreamGenClone.Domain.RolePlay.Drama.Rendering;

/// <summary>The architect-owned render channel format (ARCHITECTURE-V2 A-35, section 12.3). Tag names are configuration.</summary>
public sealed record ChannelFormat(string PublicTag, string CovertTag, string PrivateTag)
{
    /// <summary>
    /// Maps the <c>EngineSettings.channelFormat</c> catalog payload (DATA-MODEL 3.2) onto the parser's format. There is
    /// exactly one resolution path: the caller passes the resolved settings value and the parser reads this record.
    /// </summary>
    public static ChannelFormat FromSettings(DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.ChannelFormat settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        return new ChannelFormat(settings.PublicTag, settings.CovertTag, settings.PrivateTag);
    }
}

/// <summary>A covert segment: its action id plus its trimmed text.</summary>
public sealed record CovertSegment(string ActionId, string Text);

/// <summary>Parsed channels. <see cref="Private"/> is empty when no private segment was present (private is optional).</summary>
public sealed record ParsedChannels(string Public, IReadOnlyList<CovertSegment> Covert, string Private);

/// <summary>A channel-format violation. Codes: CH-001 missing/multiple public, CH-002 unknown tag, CH-003 unclosed/mismatched/nested tag, CH-004 text outside tags, CH-005 covert without id.</summary>
public sealed record ChannelParseError(string Code, string Message);

/// <summary>Discriminated result of <see cref="ChannelParser.Parse"/>.</summary>
public abstract record ChannelParseResult
{
    public sealed record Ok(ParsedChannels Channels) : ChannelParseResult;

    public sealed record Fail(IReadOnlyList<ChannelParseError> Errors) : ChannelParseResult;
}

/// <summary>
/// Deterministic, linear-scan parser for channelled render output (<c>&lt;public&gt;…&lt;/public&gt;</c>,
/// <c>&lt;covert id="…"&gt;…&lt;/covert&gt;</c>, <c>&lt;private&gt;…&lt;/private&gt;</c>). Pure; no I/O, no regex.
/// </summary>
public static class ChannelParser
{
    public static ChannelParseResult Parse(string raw, ChannelFormat format)
    {
        ArgumentNullException.ThrowIfNull(format);

        var errors = new List<ChannelParseError>();
        var publicText = string.Empty;
        var publicCount = 0;
        var covertSegments = new List<CovertSegment>();
        var privateText = string.Empty;
        var privateCount = 0;
        var reportedOutsideText = false;

        string? openTag = null;
        var openCovertId = string.Empty;
        var content = new StringBuilder();

        void Open(string tag, string covertId)
        {
            openTag = tag;
            openCovertId = covertId;
            content.Clear();
        }

        void Close()
        {
            var text = content.ToString().Trim();
            if (openTag == format.PublicTag)
            {
                publicText = text;
                publicCount++;
            }
            else if (openTag == format.PrivateTag)
            {
                privateText = text;
                privateCount++;
            }
            else if (openTag == format.CovertTag)
            {
                covertSegments.Add(new CovertSegment(openCovertId, text));
            }

            openTag = null;
            openCovertId = string.Empty;
        }

        var i = 0;
        var n = raw.Length;

        while (i < n)
        {
            if (raw[i] == '<')
            {
                if (i + 1 < n && raw[i + 1] == '/')
                {
                    var (closeName, next) = ParseClosingTag(raw, i);
                    if (closeName is null)
                    {
                        errors.Add(new ChannelParseError("CH-003", "Malformed closing tag."));
                        i = next;
                        continue;
                    }

                    if (openTag is null)
                    {
                        errors.Add(new ChannelParseError("CH-003", $"Closing tag </{closeName}> with no open segment."));
                    }
                    else if (!string.Equals(closeName, openTag, StringComparison.Ordinal))
                    {
                        errors.Add(new ChannelParseError("CH-003", $"Mismatched closing tag </{closeName}> for open <{openTag}>."));
                    }
                    else
                    {
                        Close();
                    }

                    i = next;
                }
                else
                {
                    var (openName, attributes, next) = ParseOpeningTag(raw, i);
                    if (openName is null)
                    {
                        errors.Add(new ChannelParseError("CH-003", "Malformed opening tag."));
                        i = next;
                        continue;
                    }

                    if (openTag is not null)
                    {
                        errors.Add(new ChannelParseError("CH-003", $"Nested tag <{openName}> inside <{openTag}>."));
                        i = next;
                        continue;
                    }

                    if (openName == format.PublicTag)
                    {
                        if (publicCount > 0)
                        {
                            errors.Add(new ChannelParseError("CH-001", "Exactly one public segment is required."));
                        }

                        Open(openName, string.Empty);
                    }
                    else if (openName == format.PrivateTag)
                    {
                        if (privateCount > 0)
                        {
                            errors.Add(new ChannelParseError("CH-002", "At most one private segment is allowed."));
                        }

                        Open(openName, string.Empty);
                    }
                    else if (openName == format.CovertTag)
                    {
                        var id = ExtractId(attributes);
                        if (id is null)
                        {
                            errors.Add(new ChannelParseError("CH-005", "A covert segment requires an id attribute."));
                            id = string.Empty;
                        }

                        Open(openName, id);
                    }
                    else
                    {
                        errors.Add(new ChannelParseError("CH-002", $"Unknown tag <{openName}>."));
                        // Consume the unknown segment so its body does not produce further text-outside-tags errors.
                        Open(openName, string.Empty);
                    }

                    i = next;
                }
            }
            else if (openTag is null)
            {
                if (!reportedOutsideText && !char.IsWhiteSpace(raw[i]))
                {
                    errors.Add(new ChannelParseError("CH-004", "Text outside channel tags."));
                    reportedOutsideText = true;
                }

                i++;
            }
            else
            {
                content.Append(raw[i]);
                i++;
            }
        }

        if (openTag is not null)
        {
            errors.Add(new ChannelParseError("CH-003", $"Unclosed tag <{openTag}>."));
        }

        if (publicCount == 0)
        {
            errors.Add(new ChannelParseError("CH-001", "Exactly one public segment is required."));
        }

        if (errors.Count > 0)
        {
            return new ChannelParseResult.Fail(errors);
        }

        return new ChannelParseResult.Ok(new ParsedChannels(publicText, covertSegments, privateText));
    }

    private static (string? Name, string? Attributes, int Next) ParseOpeningTag(string raw, int start)
    {
        var n = raw.Length;
        var j = start + 1;
        var nameStart = j;
        while (j < n && (char.IsLetterOrDigit(raw[j]) || raw[j] is '_' or '-'))
        {
            j++;
        }

        if (j == nameStart)
        {
            return (null, null, start + 1);
        }

        var name = raw[nameStart..j];
        var attrStart = j;
        while (j < n && raw[j] != '>')
        {
            j++;
        }

        if (j >= n)
        {
            return (name, raw[attrStart..j], n);
        }

        return (name, raw[attrStart..j], j + 1);
    }

    private static (string? Name, int Next) ParseClosingTag(string raw, int start)
    {
        var n = raw.Length;
        var j = start + 2;
        var nameStart = j;
        while (j < n && (char.IsLetterOrDigit(raw[j]) || raw[j] is '_' or '-'))
        {
            j++;
        }

        if (j == nameStart)
        {
            return (null, start + 1);
        }

        var name = raw[nameStart..j];
        while (j < n && char.IsWhiteSpace(raw[j]))
        {
            j++;
        }

        return j < n && raw[j] == '>' ? (name, j + 1) : (null, start + 1);
    }

    private static string? ExtractId(string? attributes)
    {
        if (string.IsNullOrEmpty(attributes))
        {
            return null;
        }

        var i = 0;
        var n = attributes.Length;
        while (i < n)
        {
            while (i < n && char.IsWhiteSpace(attributes[i]))
            {
                i++;
            }

            var nameStart = i;
            while (i < n && (char.IsLetterOrDigit(attributes[i]) || attributes[i] is '_' or '-'))
            {
                i++;
            }

            if (i == nameStart)
            {
                return null;
            }

            var name = attributes[nameStart..i];
            while (i < n && char.IsWhiteSpace(attributes[i]))
            {
                i++;
            }

            if (i >= n || attributes[i] != '=')
            {
                return null;
            }

            i++;
            while (i < n && char.IsWhiteSpace(attributes[i]))
            {
                i++;
            }

            if (i >= n || attributes[i] is not ('"' or '\''))
            {
                return null;
            }

            var quote = attributes[i];
            i++;
            var valueStart = i;
            while (i < n && attributes[i] != quote)
            {
                i++;
            }

            if (i >= n)
            {
                return null;
            }

            var value = attributes[valueStart..i];
            i++;

            if (string.Equals(name, "id", StringComparison.OrdinalIgnoreCase))
            {
                return value;
            }
        }

        return null;
    }
}
