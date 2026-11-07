using DreamGenClone.Domain.RolePlay.Drama.Rendering;

namespace DreamGenClone.SessionHarness.V1;

/// <summary>
/// B-178 (S1): deterministic V1 checks over parsed channel output — leak terms, covert text in public, and the word
/// band. The LLM judge and repair loop run on the live host; these checks are the offline-testable core.
/// </summary>
internal static class V1Checks
{
    internal static IReadOnlyList<string> Run(ParsedChannels channels, V1Position position)
    {
        var violations = new List<string>();
        var allText = Combine(channels);

        foreach (var term in position.LeakTerms)
        {
            if (allText.Contains(term, StringComparison.OrdinalIgnoreCase))
            {
                violations.Add($"Leak term '{term}' appeared in the output.");
            }
        }

        var words = WordCount(allText);
        var (min, max) = (position.Contract.WordTarget.Min, position.Contract.WordTarget.Max);
        if (words < min || words > max)
        {
            violations.Add($"Word count {words} is outside the band [{min}, {max}].");
        }

        foreach (var covert in channels.Covert)
        {
            if (covert.Text.Length >= 6 && channels.Public.Contains(covert.Text, StringComparison.OrdinalIgnoreCase))
            {
                violations.Add($"Covert segment '{covert.ActionId}' text leaked into the public channel.");
            }
        }

        return violations;
    }

    internal static int WordCount(string text)
        => text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;

    private static string Combine(ParsedChannels channels)
        => string.Join('\n',
            new[] { channels.Public, channels.Private }
                .Concat(channels.Covert.Select(c => c.Text))
                .Where(s => !string.IsNullOrEmpty(s)));
}
