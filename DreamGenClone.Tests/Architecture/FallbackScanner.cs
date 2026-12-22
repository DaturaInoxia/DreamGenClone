using System.Text.RegularExpressions;

namespace DreamGenClone.Tests.Architecture;

/// <summary>
/// A fallback hit at a single source location. <see cref="Text"/> is the trimmed source line with whitespace collapsed;
/// multiple hits on the same line are distinguished by their 1-based occurrence when the debt list is built.
/// </summary>
internal sealed record FallbackHit(string File, string Rule, int Line, string Text);

/// <summary>
/// B-176 scanner: detects the six fallback/default patterns (F1..F6) in RP source. It is pure (no file I/O), ignores
/// <c>//</c>/<c>///</c> comments and the contents of string/char literals, and is deterministic so the architecture
/// guard test can require the legacy scan to equal the recorded debt list exactly.
/// </summary>
internal static class FallbackScanner
{
    private static readonly Regex NumericLiteral = new(
        @"^-?(0[xX][0-9a-fA-F]+|0[bB][01]+|\d+(\.\d*)?([eE][+-]?\d+)?([fFdDmMuUlL]*)|\.\d+([eE][+-]?\d+)?([fFdDmM]?))$",
        RegexOptions.Compiled);

    private static readonly Regex ThrowWord = new(@"\bthrow\b", RegexOptions.Compiled);

    private static readonly Regex MathClampCall = new(@"Math\.(?:Max|Min|Clamp)\(", RegexOptions.Compiled);

    private static readonly Regex TernaryQuestion = new(@"\?(?![\?\.\[=])", RegexOptions.Compiled);

    private static readonly Regex BooleanSortKey = new(
        @"\.(?:OrderBy|OrderByDescending|ThenBy|ThenByDescending)\(\s*\w+\s*=>\s*\w+\.\w+\s*\?\s*(?:1\s*:\s*0|0\s*:\s*1)\s*\)",
        RegexOptions.Compiled);

    private static readonly Regex FrequencyCounter = new(
        @"\b(?<map>\w+)\[(?<key>\w+)\]\s*=\s*\k<map>\.TryGetValue\(\s*\k<key>\s*,\s*out\s+var\s+(?<count>\w+)\s*\)\s*\?\s*\k<count>\s*\+\s*1\s*:\s*1(?![\w.])",
        RegexOptions.Compiled);

    private static readonly Regex EncounterFrameBooleanFact = new(
        @"^\s*\[Args\.(?<field>FinishAllowed|RouteRequired|MayRouteToPrivate)\]\s*=\s*frame\.\k<field>\s*\?\s*1m\s*:\s*0m\s*,?\s*$",
        RegexOptions.Compiled);

    private static readonly HashSet<string> NullableTypeKeywords = new(StringComparer.Ordinal)
    {
        "int", "uint", "long", "ulong", "short", "ushort", "byte", "sbyte",
        "decimal", "double", "float", "bool", "char", "DateTime", "TimeSpan", "Guid",
    };

    public static IReadOnlyList<FallbackHit> Scan(string relativePath, string source)
    {
        var path = relativePath.Replace('\\', '/');
        var hits = new List<FallbackHit>();

        var rawLines = source.Replace("\r\n", "\n").Split('\n');
        var processedLines = new string[rawLines.Length];
        for (var i = 0; i < rawLines.Length; i++)
        {
            processedLines[i] = BlankStringsAndComments(rawLines[i]);
        }

        for (var i = 0; i < processedLines.Length; i++)
        {
            var lineNo = i + 1;
            var processed = processedLines[i];
            if (string.IsNullOrWhiteSpace(processed))
            {
                continue;
            }

            var text = Collapse(rawLines[i]);

            foreach (Match m in MathClampCall.Matches(processed))
            {
                // The regex includes the opening '(' in the match, so the parenthesis index is one before the end.
                if (HasNumericLiteralArgument(processed, m.Index + m.Length - 1))
                {
                    hits.Add(new FallbackHit(path, "F5", lineNo, text));
                }
            }

            foreach (Match m in TernaryQuestion.Matches(processed))
            {
                if (IsNullableQuestionMark(processed, m.Index))
                {
                    continue;
                }

                var colon = FindMatchingTernaryColon(processed, m.Index + 1);
                if (colon < 0)
                {
                    continue;
                }

                if (FalseBranchIsNumericLiteral(processed, colon + 1)
                    && !IsKnownNonFallbackTernary(path, processed, m.Index))
                {
                    hits.Add(new FallbackHit(path, "F6", lineNo, text));
                }
            }

            var idx = 0;
            while ((idx = processed.IndexOf("??=", idx, StringComparison.Ordinal)) >= 0)
            {
                hits.Add(new FallbackHit(path, "F2", lineNo, text));
                idx += 3;
            }

            for (var q = 0; q < processed.Length - 1; q++)
            {
                if (processed[q] != '?' || processed[q + 1] != '?')
                {
                    continue;
                }

                if (q + 2 < processed.Length && processed[q + 2] == '=')
                {
                    continue; // ??= is F2
                }

                if (FollowedByThrow(processed, q + 2))
                {
                    continue;
                }

                hits.Add(new FallbackHit(path, "F1", lineNo, text));
            }

            idx = 0;
            while ((idx = processed.IndexOf("GetValueOrDefault(", idx, StringComparison.Ordinal)) >= 0)
            {
                hits.Add(new FallbackHit(path, "F3", lineNo, text));
                idx += "GetValueOrDefault(".Length;
            }
        }

        ScanCatchBlocks(rawLines, processedLines, path, hits);

        return hits;
    }

    private static bool IsKnownNonFallbackTernary(string path, string line, int questionIndex)
    {
        // Keep the legacy debt scan byte-for-byte stable; these classifications concern Drama code only.
        if (!FallbackScope.IsDrama(path))
        {
            return false;
        }

        static bool ContainsQuestion(Match match, int index)
            => match.Success && index >= match.Index && index < match.Index + match.Length;

        return ContainsQuestion(BooleanSortKey.Match(line), questionIndex)
            || ContainsQuestion(FrequencyCounter.Match(line), questionIndex)
            || (path.EndsWith("/Director/EncounterFrame.cs", StringComparison.Ordinal)
                && ContainsQuestion(EncounterFrameBooleanFact.Match(line), questionIndex));
    }

    private static bool FollowedByThrow(string line, int start)
    {
        var i = start;
        while (i < line.Length && char.IsWhiteSpace(line[i]))
        {
            i++;
        }

        const string keyword = "throw";
        if (i + keyword.Length > line.Length)
        {
            return false;
        }

        if (!line.AsSpan(i, keyword.Length).SequenceEqual(keyword))
        {
            return false;
        }

        var after = i + keyword.Length;
        return after >= line.Length || (!char.IsLetterOrDigit(line[after]) && line[after] != '_');
    }

    private static bool HasNumericLiteralArgument(string line, int openParenIndex)
    {
        var close = MatchDelimiter(line, openParenIndex, '(', ')');
        if (close < 0)
        {
            close = line.Length;
        }

        var inner = line[(openParenIndex + 1)..close];
        foreach (var raw in SplitTopLevel(inner, ','))
        {
            var arg = raw.Trim();
            if (arg.Length == 0)
            {
                continue;
            }

            if (NumericLiteral.IsMatch(arg))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsNullableQuestionMark(string line, int qIndex)
    {
        // A '?' that follows a value-type keyword is a nullable annotation (int?, decimal?), not a ternary.
        var end = qIndex;
        var start = end;
        while (start > 0 && (char.IsLetterOrDigit(line[start - 1]) || line[start - 1] == '_'))
        {
            start--;
        }

        return end > start && NullableTypeKeywords.Contains(line[start..end]);
    }

    private static int FindMatchingTernaryColon(string line, int from)
    {
        var depth = 0;
        for (var j = from; j < line.Length; j++)
        {
            var c = line[j];
            if (c == '?' && j + 1 < line.Length && line[j + 1] is not ('?' or '.' or '[' or '='))
            {
                depth++;
            }
            else if (c == ':')
            {
                if (depth == 0)
                {
                    return j;
                }

                depth--;
            }
        }

        return -1;
    }

    private static bool FalseBranchIsNumericLiteral(string line, int from)
    {
        var i = from;
        while (i < line.Length && char.IsWhiteSpace(line[i]))
        {
            i++;
        }

        var start = i;
        while (i < line.Length && ";,)]}".IndexOf(line[i]) < 0)
        {
            i++;
        }

        var token = line[start..i].Trim();
        return token.Length > 0 && NumericLiteral.IsMatch(token);
    }

    private static void ScanCatchBlocks(string[] rawLines, string[] processedLines, string path, List<FallbackHit> hits)
    {
        var text = string.Join('\n', processedLines);
        var lineOfPosition = new int[text.Length];
        var lineNo = 1;
        for (var i = 0; i < text.Length; i++)
        {
            lineOfPosition[i] = lineNo;
            if (text[i] == '\n')
            {
                lineNo++;
            }
        }

        var idx = 0;
        while (idx < text.Length)
        {
            idx = FindWord(text, "catch", idx);
            if (idx < 0)
            {
                break;
            }

            if (idx > 0 && text[idx - 1] == '@')
            {
                idx += "catch".Length;
                continue;
            }

            var openBrace = FindOpenBraceAfterCatch(text, idx);
            if (openBrace < 0)
            {
                idx += "catch".Length;
                continue;
            }

            var closeBrace = MatchDelimiter(text, openBrace, '{', '}');
            if (closeBrace < 0)
            {
                idx += "catch".Length;
                continue;
            }

            var body = text[(openBrace + 1)..closeBrace];
            if (!ThrowWord.IsMatch(body))
            {
                var line = lineOfPosition[idx] - 1;
                var raw = line >= 0 && line < rawLines.Length ? rawLines[line] : string.Empty;
                hits.Add(new FallbackHit(path, "F4", lineOfPosition[idx], Collapse(raw)));
            }

            idx = closeBrace + 1;
        }
    }

    private static int FindWord(string text, string word, int start)
    {
        var idx = text.IndexOf(word, start, StringComparison.Ordinal);
        while (idx >= 0)
        {
            var beforeOk = idx == 0 || (!char.IsLetterOrDigit(text[idx - 1]) && text[idx - 1] != '_');
            var after = idx + word.Length;
            var afterOk = after >= text.Length || (!char.IsLetterOrDigit(text[after]) && text[after] != '_');
            if (beforeOk && afterOk)
            {
                return idx;
            }

            idx = text.IndexOf(word, idx + 1, StringComparison.Ordinal);
        }

        return -1;
    }

    private static int FindOpenBraceAfterCatch(string text, int catchIdx)
    {
        var i = catchIdx + "catch".Length;
        while (i < text.Length && char.IsWhiteSpace(text[i]))
        {
            i++;
        }

        if (i < text.Length && text[i] == '(')
        {
            var close = MatchDelimiter(text, i, '(', ')');
            if (close < 0)
            {
                return -1;
            }

            i = close + 1;
            while (i < text.Length && char.IsWhiteSpace(text[i]))
            {
                i++;
            }
        }

        // Optional exception filter: catch (...) when (...)
        if (i + 4 <= text.Length && text.AsSpan(i, 4).SequenceEqual("when"))
        {
            var afterWhen = i + 4;
            if (afterWhen >= text.Length || (!char.IsLetterOrDigit(text[afterWhen]) && text[afterWhen] != '_'))
            {
                i = afterWhen;
                while (i < text.Length && char.IsWhiteSpace(text[i]))
                {
                    i++;
                }

                if (i < text.Length && text[i] == '(')
                {
                    var close = MatchDelimiter(text, i, '(', ')');
                    if (close < 0)
                    {
                        return -1;
                    }

                    i = close + 1;
                    while (i < text.Length && char.IsWhiteSpace(text[i]))
                    {
                        i++;
                    }
                }
            }
        }

        return i < text.Length && text[i] == '{' ? i : -1;
    }

    private static int MatchDelimiter(string text, int openIdx, char open, char close)
    {
        var depth = 0;
        for (var i = openIdx; i < text.Length; i++)
        {
            var c = text[i];
            if (c == open)
            {
                depth++;
            }
            else if (c == close)
            {
                depth--;
                if (depth == 0)
                {
                    return i;
                }
            }
        }

        return -1;
    }

    private static IEnumerable<string> SplitTopLevel(string text, char separator)
    {
        var results = new List<string>();
        var depth = 0;
        var start = 0;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (c is '(' or '[' or '{')
            {
                depth++;
            }
            else if (c is ')' or ']' or '}')
            {
                depth--;
            }
            else if (c == separator && depth == 0)
            {
                results.Add(text[start..i]);
                start = i + 1;
            }
        }

        results.Add(text[start..]);
        return results;
    }

    private static string Collapse(string text) => Regex.Replace(text.Trim(), @"\s+", " ");

    private static string BlankStringsAndComments(string line)
    {
        var buffer = line.ToCharArray();
        var i = 0;
        var n = line.Length;

        while (i < n)
        {
            var c = line[i];

            if (c == '/' && i + 1 < n && line[i + 1] == '/')
            {
                for (var j = i; j < n; j++)
                {
                    buffer[j] = ' ';
                }

                break;
            }

            if (c == '\'')
            {
                i = BlankCharLiteral(line, buffer, i);
                continue;
            }

            if (c == '"')
            {
                var run = 1;
                while (i + run < n && line[i + run] == '"')
                {
                    run++;
                }

                if (run >= 3)
                {
                    i = BlankRawString(line, buffer, i, run);
                }
                else
                {
                    i = BlankQuotedString(line, buffer, i, IsVerbatim(line, i));
                }

                continue;
            }

            i++;
        }

        return new string(buffer);
    }

    private static bool IsVerbatim(string line, int quoteIdx)
    {
        if (quoteIdx > 0 && line[quoteIdx - 1] == '@')
        {
            return true;
        }

        return quoteIdx > 1 && line[quoteIdx - 1] == '$' && line[quoteIdx - 2] == '@';
    }

    private static int BlankCharLiteral(string line, char[] buffer, int start)
    {
        var i = start + 1;
        while (i < line.Length)
        {
            if (line[i] == '\\' && i + 1 < line.Length)
            {
                buffer[i] = ' ';
                buffer[i + 1] = ' ';
                i += 2;
                continue;
            }

            if (line[i] == '\'')
            {
                for (var j = start; j <= i; j++)
                {
                    buffer[j] = ' ';
                }

                return i + 1;
            }

            buffer[i] = ' ';
            i++;
        }

        for (var j = start; j < line.Length; j++)
        {
            buffer[j] = ' ';
        }

        return line.Length;
    }

    private static int BlankQuotedString(string line, char[] buffer, int start, bool verbatim)
    {
        var i = start + 1;
        while (i < line.Length)
        {
            if (!verbatim && line[i] == '\\' && i + 1 < line.Length)
            {
                buffer[i] = ' ';
                buffer[i + 1] = ' ';
                i += 2;
                continue;
            }

            if (verbatim && line[i] == '"' && i + 1 < line.Length && line[i + 1] == '"')
            {
                buffer[i] = ' ';
                buffer[i + 1] = ' ';
                i += 2;
                continue;
            }

            if (line[i] == '"')
            {
                for (var j = start; j <= i; j++)
                {
                    buffer[j] = ' ';
                }

                return i + 1;
            }

            buffer[i] = ' ';
            i++;
        }

        for (var j = start; j < line.Length; j++)
        {
            buffer[j] = ' ';
        }

        return line.Length;
    }

    private static int BlankRawString(string line, char[] buffer, int start, int run)
    {
        var i = start + run;
        while (i < line.Length)
        {
            var count = 0;
            while (i + count < line.Length && line[i + count] == '"')
            {
                count++;
            }

            if (count >= run)
            {
                for (var j = start; j < i + count; j++)
                {
                    buffer[j] = ' ';
                }

                return i + count;
            }

            if (count > 0)
            {
                for (var j = 0; j < count; j++)
                {
                    buffer[i + j] = ' ';
                }

                i += count;
                continue;
            }

            buffer[i] = ' ';
            i++;
        }

        for (var j = start; j < line.Length; j++)
        {
            buffer[j] = ' ';
        }

        return line.Length;
    }
}
