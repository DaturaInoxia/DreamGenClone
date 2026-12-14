using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Extraction;

/// <summary>
/// D-135 section 3.3 (session 31de2d03 step 1): a garment fact must name the article it changes in its own evidence.
/// The extractor claimed <c>garment-removed {article: dress}</c> from "she began to take off her earrings"; the frame
/// grounder only proved the quote existed and the adjudicator was not given the args. This deterministic gate runs
/// before both, so one article's prose can never change another article's state.
/// <para>
/// D-135 follow-up (session 2355abfb steps 11-12): a real removal is often quoted with a pronoun ("she stepped out of
/// the last of it and let it fall"; "drew them down and off"). The garment is named in the same reader-visible
/// paragraph as the quoted span, so the gate checks that paragraph when the caller supplies the reader text; the
/// earring case's paragraph still names no dress. The rule remains slot-based, not an action heuristic: the canonical
/// <c>article</c> or the descriptive <c>garment</c> name must appear in the paragraph containing the evidence. The
/// verifier remains the judge of whether the page contradicts the recorded wardrobe; this only stops a claim about one
/// article being grounded by another's prose.
/// </para>
/// </summary>
public static class GarmentClaimGrounding
{
    /// <summary>
    /// True when the fact's evidence (or the reader-visible paragraph containing it) names the article the fact changes.
    /// Non-garment facts are out of scope.
    /// </summary>
    public static bool IsGrounded(ExtractedFact fact, string? readerText = null)
    {
        ArgumentNullException.ThrowIfNull(fact);
        if (!IsGarmentFact(fact.FactTypeId))
        {
            return true;
        }

        var evidence = Normalize(fact.EvidenceSpan);
        if (evidence.Length == 0)
        {
            return false;
        }

        var context = Normalize(ParagraphContaining(fact.EvidenceSpan, readerText));
        if (fact.Args.TryGetValue("garment", out var garmentValue)
            && garmentValue is string garment
            && SignificantWords(garment).Any(word => ContainsWord(context, word)))
        {
            return true;
        }

        if (!fact.Args.TryGetValue("article", out var articleValue)
            || articleValue is not string article
            || !WardrobeArticles.IsKnown(article))
        {
            return false;
        }

        return ContainsWordOrEqualPlural(context, article);
    }

    /// <summary>
    /// The paragraph of the reader-visible text that contains the quoted evidence span. A pronoun-only span ("drew
    /// them down and off") is grounded by the garment named in the same paragraph ("her red lace panties ... hooked her
    /// thumbs in the waistband"). If the span is absent from the reader text the evidence itself is the fallback; the
    /// prose-claim grounder rejects an absent quote separately.
    /// </summary>
    private static string ParagraphContaining(string evidenceSpan, string? readerText)
    {
        if (string.IsNullOrWhiteSpace(readerText))
        {
            return evidenceSpan;
        }

        var at = readerText.IndexOf(evidenceSpan, StringComparison.OrdinalIgnoreCase);
        if (at < 0)
        {
            return evidenceSpan;
        }

        var start = readerText.LastIndexOf("\n\n", Math.Max(at - 1, 0), StringComparison.Ordinal);
        start = start < 0 ? 0 : start + 2;
        var end = readerText.IndexOf("\n\n", at, StringComparison.Ordinal);
        end = end < 0 ? readerText.Length : end;
        return readerText[start..end];
    }

    /// <summary>True for the four D-135 garment fact types (the same set the fold reads).</summary>
    public static bool IsGarmentFact(string factTypeId)
        => string.Equals(factTypeId, GarmentFactTypes.Worn, StringComparison.Ordinal)
            || string.Equals(factTypeId, GarmentFactTypes.Adjusted, StringComparison.Ordinal)
            || string.Equals(factTypeId, GarmentFactTypes.Removed, StringComparison.Ordinal)
            || string.Equals(factTypeId, GarmentFactTypes.Changed, StringComparison.Ordinal);

    /// <summary>The journal reason a mismatched garment claim is discarded for.</summary>
    public static string Reason(ExtractedFact fact)
        => $"fact type '{fact.FactTypeId}' for agent '{fact.AgentId}' was discarded: the quoted evidence "
           + $"does not name the garment article the claim changes (source: {fact.FactTypeId}; garment-slot "
           + "grounding; a claim about one article may not be grounded by another article's prose).";

    private static IEnumerable<string> SignificantWords(string value)
        => Normalize(value)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(word => word.Length >= 3);

    private static string Normalize(string value)
    {
        var builder = new System.Text.StringBuilder(value.Length);
        var pendingSpace = false;
        foreach (var character in value)
        {
            var folded = character switch
            {
                '\u2018' or '\u2019' => '\'',
                '\u201c' or '\u201d' => '"',
                '\u2013' or '\u2014' => '-',
                '\u2026' => '.',
                _ => character,
            };

            if (char.IsWhiteSpace(folded))
            {
                pendingSpace = builder.Length > 0;
                continue;
            }

            if (pendingSpace)
            {
                builder.Append(' ');
                pendingSpace = false;
            }

            builder.Append(char.ToLowerInvariant(folded));
        }

        return builder.ToString();
    }

    private static bool ContainsWordOrEqualPlural(string evidence, string word)
        => ContainsWord(evidence, word)
           || (word.EndsWith('s') && ContainsWord(evidence, word[..^1]))
           || (!word.EndsWith('s') && ContainsWord(evidence, word + "s"));

    private static bool ContainsWord(string evidence, string word)
    {
        if (word.Length == 0)
        {
            return false;
        }

        var start = 0;
        while (start <= evidence.Length - word.Length)
        {
            var at = evidence.IndexOf(word, start, StringComparison.Ordinal);
            if (at < 0)
            {
                return false;
            }

            var before = at == 0 || !char.IsLetterOrDigit(evidence[at - 1]);
            var afterIndex = at + word.Length;
            var after = afterIndex == evidence.Length || !char.IsLetterOrDigit(evidence[afterIndex]);
            if (before && after)
            {
                return true;
            }

            start = at + 1;
        }

        return false;
    }
}
