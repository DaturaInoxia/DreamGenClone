using System.Globalization;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Cel;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Editors;

/// <summary>
/// The live validation a CEL field shows (T-S2-47, EDITORS-S2 section 2): the parser's position-bearing message for
/// source that does not parse, or the type checker's rule message (V-001..V-010) for source that parses but is not
/// legal in the field's context. <see cref="Display"/> is the single line the editor renders.
/// </summary>
public sealed record CelValidationResult
{
    private CelValidationResult(bool isValid, string code, string message, int? line, int? column)
    {
        IsValid = isValid;
        Code = code;
        Message = message;
        Line = line;
        Column = column;
    }

    /// <summary>True when the source parses and passes every static rule for its context.</summary>
    public bool IsValid { get; }

    /// <summary>The diagnostic code (<c>DRAMA-CEL-001</c> for a parse error, <c>DRAMA-CEL-002</c> for a rule).</summary>
    public string Code { get; }

    /// <summary>The parser or checker message, without the code prefix and without a trailing period.</summary>
    public string Message { get; }

    /// <summary>The 1-based line the error was located at, or <c>null</c> when the message carries no fragment to find.</summary>
    public int? Line { get; }

    /// <summary>The 1-based column the error was located at, or <c>null</c>.</summary>
    public int? Column { get; }

    /// <summary>
    /// The message without the code prefix: what the rule or parser said, with the position when one was located. A
    /// caller that raises its own named diagnostic uses this so the code is not repeated.
    /// </summary>
    public string Detail
    {
        get
        {
            if (IsValid)
            {
                return "the expression is valid in this context";
            }

            if (Line is int line && Column is int column)
            {
                return $"{Message} (at line {line}, column {column})";
            }

            return Message;
        }
    }

    /// <summary>The validation line the editor shows: code, message, and the position when one was located.</summary>
    public string Display => IsValid
        ? "The expression is valid in this context."
        : $"{Code}: {Detail}.";

    internal static CelValidationResult Valid()
        => new(true, string.Empty, string.Empty, null, null);

    internal static CelValidationResult Invalid(string code, string message, int? line, int? column)
        => new(false, code, message, line, column);
}

/// <summary>
/// T-S2-47: validates CEL source against the field's <see cref="DramaCelContext"/>. It parses with <see cref="CelParser"/>
/// and type-checks with <see cref="CelTypeChecker"/> (V-001, V-002, V-003, V-009, V-010), then locates the offending
/// fragment in the source so the message can name its line and column — the parser already reports one for a parse
/// error; for a rule violation the fragment the rule quotes is found in the source. Pure: no I/O, no state.
/// </summary>
public static class CelEditorValidator
{
    /// <summary>Validates <paramref name="source"/> in <paramref name="context"/> with the role bindings in scope.</summary>
    public static CelValidationResult Validate(
        string source,
        DramaCelContext context,
        IReadOnlyList<string> bindings)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(bindings);

        if (string.IsNullOrWhiteSpace(source))
        {
            return CelValidationResult.Invalid("DRAMA-CEL-001", "the expression is empty", null, null);
        }

        var celContext = new CelContext(ToContextKind(context), new HashSet<string>(bindings, StringComparer.Ordinal));

        try
        {
            var expression = CelParser.Parse(source);
            CelTypeChecker.Check(expression, celContext);
        }
        catch (Exception ex)
        {
            // A parse error or a static-rule violation is a validation answer for the editor. Any other exception is a
            // bug and propagates (B-176 F4: a catch that swallows is a fallback).
            if (ex is not DramaConfigurationException diagnostic)
            {
                throw;
            }

            var message = Trim(diagnostic.Code, diagnostic.Message);
            var (line, column) = ParsePosition(message);
            if (line is null)
            {
                (line, column) = Locate(source, message);
            }

            return CelValidationResult.Invalid(diagnostic.Code, RemovePosition(message), line, column);
        }

        return CelValidationResult.Valid();
    }

    /// <summary>
    /// The domain evaluation context for an editor field context. A context the domain does not know is a configuration
    /// error, never a silent fallback to Storylet.
    /// </summary>
    public static CelContextKind ToContextKind(DramaCelContext context)
        => context switch
        {
            DramaCelContext.Storylet => CelContextKind.Storylet,
            DramaCelContext.ArcRecognizer => CelContextKind.ArcRecognizer,
            DramaCelContext.Reason => CelContextKind.Reason,
            DramaCelContext.DriftRule => CelContextKind.DriftRule,
            DramaCelContext.CompatibilityRule => CelContextKind.CompatibilityRule,
            DramaCelContext.GenesisRule => CelContextKind.GenesisRule,
            DramaCelContext.FactTypeEffects => CelContextKind.FactTypeEffects,
            _ => throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Field='cel': the editor context '{context}' has no domain CEL context."),
        };

    private static string Trim(string code, string message)
    {
        var trimmed = message.TrimEnd();
        var prefix = code + ": ";
        if (trimmed.StartsWith(prefix, StringComparison.Ordinal))
        {
            trimmed = trimmed[prefix.Length..];
        }

        return trimmed.EndsWith('.') ? trimmed[..^1] : trimmed;
    }

    /// <summary>Reads the "at line L, column C" tail the parser appends to a <c>DRAMA-CEL-001</c> message.</summary>
    private static (int? Line, int? Column) ParsePosition(string message)
    {
        var marker = message.LastIndexOf("at line ", StringComparison.Ordinal);
        if (marker < 0)
        {
            return (null, null);
        }

        var rest = message[(marker + "at line ".Length)..];
        var parts = rest.Split(',');
        if (parts.Length < 2)
        {
            return (null, null);
        }

        var lineText = parts[0].Trim();
        var columnText = parts[1].Trim();
        const string columnPrefix = "column ";
        if (!columnText.StartsWith(columnPrefix, StringComparison.Ordinal))
        {
            return (null, null);
        }

        if (!int.TryParse(lineText, NumberStyles.None, CultureInfo.InvariantCulture, out var line)
            || !int.TryParse(columnText[columnPrefix.Length..].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var column))
        {
            return (null, null);
        }

        return (line, column);
    }

    private static string RemovePosition(string message)
    {
        var marker = message.LastIndexOf(" at line ", StringComparison.Ordinal);
        return marker < 0 ? message : message[..marker];
    }

    /// <summary>
    /// Finds the fragment a rule message quotes (for example <c>'agent.need.foo'</c> or <c>'sum'</c>) inside the source
    /// and reports its line and column. A rule whose quoted text is not in the source gets no position.
    /// </summary>
    private static (int? Line, int? Column) Locate(string source, string message)
    {
        for (var start = message.IndexOf('\''); start >= 0; start = message.IndexOf('\'', start + 1))
        {
            var end = message.IndexOf('\'', start + 1);
            if (end < 0)
            {
                return (null, null);
            }

            var fragment = message[(start + 1)..end];
            var index = Find(source, fragment, allowLeadingDot: false);
            if (index >= 0)
            {
                return Position(source, index);
            }

            // The checker normalises a path to its root plus members ("agent.need.x") while the source spells the root
            // arguments ("agent(wife).need.x"); the member path alone still points at the offending position, and it
            // legitimately follows the '.' that closes the root's argument list.
            var dot = fragment.IndexOf('.');
            if (dot >= 0 && dot + 1 < fragment.Length)
            {
                index = Find(source, fragment[(dot + 1)..], allowLeadingDot: true);
                if (index >= 0)
                {
                    return Position(source, index);
                }
            }

            start = end;
        }

        return (null, null);
    }

    /// <summary>The index of a whole-token occurrence of <paramref name="fragment"/>, or -1.</summary>
    private static int Find(string source, string fragment, bool allowLeadingDot)
    {
        if (fragment.Length < 3)
        {
            return -1;
        }

        var index = source.IndexOf(fragment, StringComparison.Ordinal);
        while (index >= 0)
        {
            var before = index == 0 ? ' ' : source[index - 1];
            var afterIndex = index + fragment.Length;
            var after = afterIndex >= source.Length ? ' ' : source[afterIndex];
            var beforeOk = !IsIdentifierChar(before) || (allowLeadingDot && before == '.');
            if (beforeOk && !IsIdentifierChar(after))
            {
                return index;
            }

            index = source.IndexOf(fragment, index + 1, StringComparison.Ordinal);
        }

        return -1;
    }

    private static bool IsIdentifierChar(char character)
        => char.IsLetterOrDigit(character) || character is '_' or '.' or '-';

    private static (int Line, int Column) Position(string source, int index)
    {
        var line = 1;
        var lineStart = 0;
        for (var position = 0; position < index; position++)
        {
            if (source[position] == '\n')
            {
                line++;
                lineStart = position + 1;
            }
        }

        return (line, index - lineStart + 1);
    }
}
