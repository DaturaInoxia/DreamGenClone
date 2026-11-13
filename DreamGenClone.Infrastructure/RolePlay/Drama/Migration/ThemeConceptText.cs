using System.Text.RegularExpressions;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// Turns the legacy phase guidance and AI notes into contract-length clauses without carrying the legacy script. The
/// legacy text is written as phase instructions ("one beat per turn", "do not collapse the arc", "stage 4-5"), which the
/// Drama contract must not contain: this filter removes the phase/turn/stage vocabulary, keeps the concrete behaviour,
/// and caps each clause so the contract budget stays honest.
/// </summary>
internal static class ThemeConceptText
{
    private static readonly Regex Meta = new(
        @"\b(phase|stage|turn|arc|beat|climax|reset|build-?up|approaching|committed|pacing|temporal rhythm|"
        + @"structural constraint|narrative focus|character behaviour|character behavior|scenario-specific|"
        + @"interaction dynamics|key scenario element|variation|avoidance|fit pattern|fit note|fit formula|"
        + @"stat[- ]governed|one .* per turn|per turn|do not compress|do not collapse|active stats?|governed by|"
        + @"phase context|heightened elements|post-climax|internal monologue|encounter pacing|scene structure|"
        + @"climax-specific|aftermath|deepening|temporal|narrative requirements|character action suggestions|"
        + @"character development|encounter arc|structural position|structural constraints|scenario-specific context)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly string[] ArcLexicon =
    [
        "moving toward the crossing",
        "pulling away from the moment",
        "holding the moment",
        "interrupting the scene",
        "opening into the reveal",
        "closing over the secret",
    ];

    private static readonly Regex Bullet = new(@"^\s*[-*•]+\s*", RegexOptions.Compiled);
    private static readonly Regex Numbering = new(@"^\s*\d+[.)]\s*", RegexOptions.Compiled);
    private static readonly Regex BracketTag = new(@"\[[^\]]*\]", RegexOptions.Compiled);
    private static readonly Regex SentenceSplit = new(@"(?<=[.!?])\s+|;\s+", RegexOptions.Compiled);
    private static readonly Regex Whitespace = new(@"\s+", RegexOptions.Compiled);

    internal static IReadOnlyList<string> ExtractClauses(string text, int maxClauses)
        => Extract(text, maxClauses, requireDirectiveShape: false);

    /// <summary>
    /// Keeps the AI notes that read as prohibitions. The legacy Avoidance section is prose ("Do not remove the social
    /// setting"), which is exactly the shape a contract's must-not list wants; positive hard constraints are handled
    /// by <see cref="ExtractClauses"/>.
    /// </summary>
    internal static IReadOnlyList<string> ExtractProhibitions(IEnumerable<string> noteTexts, int maxClauses)
    {
        ArgumentNullException.ThrowIfNull(noteTexts);

        var clauses = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var note in noteTexts)
        {
            foreach (var candidate in Split(note))
            {
                if (!LooksLikeProhibition(candidate))
                {
                    continue;
                }

                if (seen.Add(NormalizeKey(candidate)))
                {
                    clauses.Add(candidate);
                }

                if (clauses.Count >= maxClauses)
                {
                    return clauses;
                }
            }
        }

        return clauses;
    }

    private static IReadOnlyList<string> Extract(string text, int maxClauses, bool requireDirectiveShape)
    {
        ArgumentNullException.ThrowIfNull(text);

        var clauses = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var candidate in Split(text))
        {
            if (candidate.Length < 20 || candidate.Length > 420)
            {
                continue;
            }

            if (Meta.IsMatch(candidate) || ContainsArcLexicon(candidate))
            {
                continue;
            }

            if (requireDirectiveShape && !LooksLikeProhibition(candidate))
            {
                continue;
            }

            if (seen.Add(NormalizeKey(candidate)))
            {
                clauses.Add(candidate);
            }

            if (clauses.Count >= maxClauses)
            {
                break;
            }
        }

        return clauses;
    }

    private static IEnumerable<string> Split(string text)
    {
        var normalized = text.Replace("\r\n", "\n").Replace('\r', '\n').Replace("**", string.Empty);
        normalized = BracketTag.Replace(normalized, " ");

        foreach (var rawLine in normalized.Split('\n'))
        {
            var line = Bullet.Replace(rawLine, string.Empty);
            line = Numbering.Replace(line, string.Empty).Trim();
            if (line.Length == 0 || line.EndsWith(':'))
            {
                continue;
            }

            foreach (var rawSentence in SentenceSplit.Split(line))
            {
                var sentence = Whitespace.Replace(rawSentence, " ").Trim().Trim('-', '*', ' ');
                if (sentence.Length == 0)
                {
                    continue;
                }

                if (sentence.Length > 380)
                {
                    sentence = Truncate(sentence, 380);
                }

                if (!sentence.EndsWith('.') && !sentence.EndsWith('!') && !sentence.EndsWith('?'))
                {
                    sentence += ".";
                }

                yield return sentence;
            }
        }
    }

    private static bool LooksLikeProhibition(string text)
        => text.StartsWith("Do not ", StringComparison.OrdinalIgnoreCase)
            || text.StartsWith("Never ", StringComparison.OrdinalIgnoreCase)
            || text.StartsWith("No ", StringComparison.OrdinalIgnoreCase)
            || text.StartsWith("Avoid ", StringComparison.OrdinalIgnoreCase)
            || text.StartsWith("Nothing ", StringComparison.OrdinalIgnoreCase)
            || text.Contains("must not", StringComparison.OrdinalIgnoreCase)
            || text.Contains("cannot", StringComparison.OrdinalIgnoreCase)
            || text.Contains("don't ", StringComparison.OrdinalIgnoreCase);

    private static bool ContainsArcLexicon(string text)
    {
        foreach (var phrase in ArcLexicon)
        {
            if (text.Contains(phrase, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static string Truncate(string text, int max)
    {
        var cut = text.LastIndexOf(' ', Math.Min(max, text.Length - 1));
        if (cut < max / 2)
        {
            cut = max;
        }

        return text[..cut].TrimEnd(',', ';', ':', '-') + ".";
    }

    private static string NormalizeKey(string text)
        => new(text.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
}
