using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-179 (2026-12-03, session <c>c8bc01b4</c> step 18): an act's authored mechanics name garments ("she is on her back,
/// her skirt up"). Those words were written for one state of dress, and the night changes it — by the step the act plays,
/// the wardrobe may record the dress <c>removed</c>. The verifier treats the mechanics as a must-include, so the beat then
/// demands a skirt the state says is gone and fails on a correct page ("Her dress was gone… no skirt up").
/// <para>
/// This helper drops the comma-separated fragment of the bodies sentence that names a garment the attributed character is
/// not wearing. It only ever REMOVES an instruction; it never invents clothing, so D-135 rule 7 holds: a character with no
/// garment facts at all (the wardrobe is empty) keeps the authored sentence unchanged, and a fragment whose owner is not
/// named ("the skirt up") is kept rather than guessed at.
/// </para>
/// </summary>
public static class GarmentClauses
{
    private static readonly string[] HerWords = ["her", "hers", "she"];
    private static readonly string[] HisWords = ["his", "him", "he"];

    /// <summary>A garment name mapped to the other spellings the extraction may use for the same slot.</summary>
    private static readonly IReadOnlyDictionary<string, string[]> Aliases =
        new SortedDictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["underwear"] = ["underwear", "panties", "boxers"],
            ["panties"] = ["panties", "underwear"],
            ["boxers"] = ["boxers", "underwear"],
            // D-379 S3: the acts' authored mechanics say "her top" / "his shirt", not only the canonical article names.
            // "top" is the slot above the waist; the check treats any active garment in that slot as worn, and drops the
            // clause only when the state records the slot gone.
            ["top"] = ["top", "shirt", "blouse", "t-shirt", "sweater", "cardigan", "tank-top", "dress", "bikini-top"],
            ["shirt"] = ["shirt", "t-shirt", "blouse", "sweater", "cardigan", "tank-top"],
            ["dress"] = ["dress", "robe", "nightgown", "swimsuit"],
            ["trousers"] = ["trousers", "jeans", "shorts", "leggings", "pyjama-bottoms"],
            ["jeans"] = ["jeans", "trousers", "shorts", "leggings", "pyjama-bottoms"],
            ["skirt"] = ["skirt"],
        };

    /// <summary>
    /// D-379 S3: the words that name a clothing STEP rather than a slot ("the buttons", "the clothes coming away",
    /// "let him undress her"). They are judged against the whole pair's wardrobe: when the records say nothing is still
    /// on, the step is already done and the fragment is dropped; a documented absence (no wardrobe state) keeps the
    /// authored text, as D-135 rule 7 requires.
    /// </summary>
    private static readonly string[] GenericClothWords =
        ["clothes", "clothing", "buttons", "zip", "garment", "garments", "coming away", "anything off", "comes off"];

    /// <summary>
    /// The bodies sentence without the fragments that name a garment the owning character is not wearing. Returns the
    /// empty string when every fragment named one (the caller then omits the bodies line entirely), and the input
    /// unchanged when neither character has any garment state recorded.
    /// </summary>
    public static string Neutralise(string? body, CharacterWardrobe? her, CharacterWardrobe? him)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return string.Empty;
        }

        if ((her is null || her.IsEmpty) && (him is null || him.IsEmpty))
        {
            // Documented absence (D-135 rule 7): no garment state was supplied, so nothing may be removed from the page.
            return body.Trim();
        }

        var segments = body.Split([',', ';'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var kept = new List<string>(segments.Length);
        foreach (var segment in segments)
        {
            if (!NamesAnUnwornGarment(segment, her, him)
                && !DescribesAClothingStepAlreadyDone(segment, her, him))
            {
                kept.Add(segment);
            }
        }

        return kept.Count == 0 ? string.Empty : string.Join(", ", kept);
    }

    /// <summary>
    /// D-379 S3: a fragment that asks to unbutton/unzip/undress/take something off when the state records no garment
    /// left on the relevant character is a removed-clothing clause. It is dropped; a character cannot be asked to
    /// remove/open/lift a garment the record already says is gone. A wardrobe with no record at all is a documented
    /// absence and is never treated as naked (D-135 rule 7).
    /// </summary>
    private static bool DescribesAClothingStepAlreadyDone(string segment, CharacterWardrobe? her, CharacterWardrobe? him)
    {
        var lower = segment.ToLowerInvariant();
        var herRemoved = her is not null && !her.IsEmpty && her.Active.Count == 0;
        var himRemoved = him is not null && !him.IsEmpty && him.Active.Count == 0;

        if (lower.Contains("undress", StringComparison.Ordinal) || lower.Contains("strip", StringComparison.Ordinal))
        {
            if (lower.Contains("undress her", StringComparison.Ordinal) || lower.Contains("strip her", StringComparison.Ordinal))
            {
                return herRemoved;
            }

            if (lower.Contains("undress him", StringComparison.Ordinal) || lower.Contains("strip him", StringComparison.Ordinal))
            {
                return himRemoved;
            }

            return herRemoved && himRemoved;
        }

        foreach (var word in GenericClothWords)
        {
            if (lower.Contains(word, StringComparison.Ordinal))
            {
                // A generic clothing step is stale only when EVERY recorded wardrobe is known and emptied; one known
                // emptied wardrobe beside a still-dressed partner keeps the step (he may still take his off).
                return herRemoved && himRemoved;
            }
        }

        return false;
    }

    /// <summary>True when the fragment names a garment whose owner is recorded and is not wearing it.</summary>
    private static bool NamesAnUnwornGarment(string segment, CharacterWardrobe? her, CharacterWardrobe? him)
    {
        var lower = segment.ToLowerInvariant();
        var article = ArticleAt(lower, out var articleIndex);
        if (article.Length == 0)
        {
            return false;
        }

        // The owner is the possessive that names the garment, not merely one that appears in the fragment: in "his hand
        // under her dress" the dress is hers. The nearest owner word before the article wins.
        var owner = OwnerBefore(lower, articleIndex);
        if (owner is null)
        {
            // No owner named: the fragment's owner is ambiguous, so it is kept rather than guessed.
            return false;
        }

        var wardrobe = string.Equals(owner, "her", StringComparison.Ordinal) ? her : him;
        if (wardrobe is null || wardrobe.IsEmpty)
        {
            // The owning character has no garment state: a documented absence, not "naked".
            return false;
        }

        return !Wears(wardrobe, article);
    }

    /// <summary>The longest canonical article named in the fragment as a whole word, or the empty string.</summary>
    private static string ArticleAt(string lower, out int index)
    {
        var best = string.Empty;
        index = -1;
        foreach (var article in WardrobeArticles.All)
        {
            var at = IndexOfWholeWord(lower, article);
            if (at >= 0 && article.Length > best.Length)
            {
                best = article;
                index = at;
            }
        }

        foreach (var alias in Aliases.Keys)
        {
            var at = IndexOfWholeWord(lower, alias);
            if (at >= 0 && alias.Length > best.Length)
            {
                best = alias;
                index = at;
            }
        }

        return best;
    }

    /// <summary>The nearest "her" or "his" before the article, or null when the fragment names no owner.</summary>
    private static string? OwnerBefore(string lower, int articleIndex)
    {
        var bestIndex = -1;
        string? owner = null;
        foreach (var word in HerWords)
        {
            var at = LastIndexOfWholeWord(lower, word, articleIndex);
            if (at > bestIndex)
            {
                bestIndex = at;
                owner = "her";
            }
        }

        foreach (var word in HisWords)
        {
            var at = LastIndexOfWholeWord(lower, word, articleIndex);
            if (at > bestIndex)
            {
                bestIndex = at;
                owner = "his";
            }
        }

        return owner;
    }

    /// <summary>True when the character still has the article (or a synonym of its slot) on the body.</summary>
    private static bool Wears(CharacterWardrobe wardrobe, string article)
    {
        var names = Aliases.TryGetValue(article, out var aliases) ? aliases : [article];
        foreach (var worn in wardrobe.Articles)
        {
            if (!worn.IsActive)
            {
                continue;
            }

            foreach (var name in names)
            {
                if (string.Equals(worn.Article, name, StringComparison.Ordinal))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool Names(string text, IReadOnlyList<string> words)
    {
        foreach (var word in words)
        {
            if (ContainsWholeWord(text, word))
            {
                return true;
            }
        }

        return false;
    }

    private static bool ContainsWholeWord(string text, string word)
    {
        var index = 0;
        while ((index = text.IndexOf(word, index, StringComparison.Ordinal)) >= 0)
        {
            var before = index == 0 || !char.IsLetterOrDigit(text[index - 1]);
            var afterIndex = index + word.Length;
            var after = afterIndex >= text.Length || !char.IsLetterOrDigit(text[afterIndex]);
            if (before && after)
            {
                return true;
            }

            index = afterIndex;
        }

        return false;
    }

    /// <summary>The first index of the word as a whole word, or -1 (the sibling of <see cref="ContainsWholeWord"/>).</summary>
    private static int IndexOfWholeWord(string text, string word)
    {
        var index = 0;
        while ((index = text.IndexOf(word, index, StringComparison.Ordinal)) >= 0)
        {
            var before = index == 0 || !char.IsLetterOrDigit(text[index - 1]);
            var afterIndex = index + word.Length;
            var after = afterIndex >= text.Length || !char.IsLetterOrDigit(text[afterIndex]);
            if (before && after)
            {
                return index;
            }

            index = afterIndex;
        }

        return -1;
    }

    /// <summary>The last index of the word as a whole word before <paramref name="before"/>, or -1.</summary>
    private static int LastIndexOfWholeWord(string text, string word, int before)
    {
        if (before <= 0 || text.Length == 0)
        {
            return -1;
        }

        var index = Math.Min(before - 1, text.Length - 1);
        while (index >= 0 && (index = text.LastIndexOf(word, index, StringComparison.Ordinal)) >= 0)
        {
            var beforeOk = index == 0 || !char.IsLetterOrDigit(text[index - 1]);
            var afterIndex = index + word.Length;
            var afterOk = afterIndex >= text.Length || !char.IsLetterOrDigit(text[afterIndex]);
            if (beforeOk && afterOk)
            {
                return index;
            }

            index--;
        }

        return -1;
    }
}
