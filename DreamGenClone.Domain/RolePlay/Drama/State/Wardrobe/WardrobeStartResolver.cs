using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Domain.RolePlay.Drama.State;

/// <summary>
/// D-135 section 3.2/3.6: the pure core that chooses an outfit from a character's resolved wardrobe catalogue. Both the
/// genesis start (step 0) and the runtime re-dress (the declared night skip and a location whose garment hints mismatch
/// the worn set) call it, so one rule picks clothing everywhere.
/// <para>
/// The order is fixed and auditable: a garment whose hints intersect the place's hints ranks first, then a garment whose
/// hints intersect the configured lean, then link order, then a tie-break seeded by the session seed (so two equals
/// resolve identically on replay and differently across sessions). A catalogue with nothing suitable yields an empty
/// outfit — a documented absence, never a default. Base layers (bra, panties, underwear, boxers, socks, stockings,
/// tights) that the character owns are worn under whatever the primary garment is, so the state tracks them too
/// (D-135 rule 5).
/// </para>
/// </summary>
public static class WardrobeStartResolver
{
    private static readonly IReadOnlySet<string> BaseArticles = new HashSet<string>(StringComparer.Ordinal)
    {
        "bra",
        "panties",
        "underwear",
        "boxers",
        "socks",
        "stockings",
        "tights",
    };

    /// <summary>The outfit a cast member wears at the session start, or at a re-dress.</summary>
    /// <param name="startOccasion">
    /// D-166: the occasion the SESSION OPENS on (the scenario's authored <see cref="ScenarioSetup.StartingGarmentHints"/>),
    /// or null for a re-dress. When authored it replaces the start place's hints for this one decision — a party guest
    /// dressing in a bedroom is dressed for the party, not for the bedroom — and the arrival re-dress keeps reading the
    /// place's own hints, so nothing carries the occasion forward.
    /// </param>
    public static IReadOnlyList<StartingGarment> Resolve(
        CastMember member,
        string? locationId,
        IReadOnlyList<LocationDefinition> locations,
        WardrobeLeanMatch lean,
        long sessionSeed,
        WardrobeGarmentHint? startOccasion = null)
    {
        ArgumentNullException.ThrowIfNull(member);
        ArgumentNullException.ThrowIfNull(locations);
        ArgumentNullException.ThrowIfNull(lean);

        if (member.Wardrobe is null || member.Wardrobe.Catalogue.Count == 0)
        {
            return [];
        }

        var locationHints = startOccasion ?? HintsOf(FindLocation(locations, locationId));

        var ranked = new List<(WardrobeGarmentDefinition Item, int Original, int Tier, string Tie)>();
        for (var i = 0; i < member.Wardrobe.Catalogue.Count; i++)
        {
            var item = member.Wardrobe.Catalogue[i];
            ranked.Add((
                item,
                i,
                Tier(item, locationHints, lean.PreferredHints),
                TieBreak(sessionSeed, item.AssetId)));
        }

        ranked.Sort((a, b) =>
        {
            var byTier = a.Tier.CompareTo(b.Tier);
            if (byTier != 0)
            {
                return byTier;
            }

            var byOriginal = a.Original.CompareTo(b.Original);
            if (byOriginal != 0)
            {
                return byOriginal;
            }

            return string.CompareOrdinal(a.Tie, b.Tie);
        });

        var outfit = new List<StartingGarment>();

        // The primary garment: the highest-ranked item that is not a base layer when any outer garment exists, otherwise
        // the highest-ranked item of any kind (a character who owns only underwear is dressed in what they own).
        var hasOuter = false;
        foreach (var entry in ranked)
        {
            if (!BaseArticles.Contains(ArticleOf(entry.Item, member.Role)))
            {
                hasOuter = true;
                break;
            }
        }

        if (hasOuter)
        {
            foreach (var entry in ranked)
            {
                if (!BaseArticles.Contains(ArticleOf(entry.Item, member.Role)))
                {
                    outfit.Add(ToStarting(entry.Item, member.Role));
                    break;
                }
            }
        }
        else if (ranked.Count > 0)
        {
            outfit.Add(ToStarting(ranked[0].Item, member.Role));
        }

        // Base layers the character owns are worn under the primary garment, in catalogue order — but only when the
        // lean does not rule them out (D-166, operator ruling 2026-12-03: "her stats may decide ... she may not wear
        // underwear at all"). The lean is the configured stat-derived preference; a base layer whose hints do not
        // intersect it is not worn, so an exhibition-leaning character may leave modest underwear off while a
        // modest-leaning one keeps it. With no lean active (no rule matched) every owned base layer is worn, which is
        // the rule this feature started from.
        foreach (var item in member.Wardrobe.Catalogue)
        {
            var article = ArticleOf(item, member.Role);
            if (!BaseArticles.Contains(article)
                || outfit.Exists(worn => string.Equals(worn.AssetId, item.AssetId, StringComparison.Ordinal)))
            {
                continue;
            }

            if (lean.PreferredHints != WardrobeGarmentHint.None
                && (item.Hints & lean.PreferredHints) == WardrobeGarmentHint.None)
            {
                continue;
            }

            outfit.Add(ToStarting(item, member.Role));
        }

        return outfit;
    }

    /// <summary>
    /// Whether arriving at <paramref name="locationId"/> must re-dress a character whose current wardrobe is
    /// <paramref name="worn"/>: the place authors garment hints and none of the garments actually worn matches them.
    /// A place with no hints never re-dresses, and a character with nothing recorded is left as the state has them.
    /// </summary>
    public static bool NeedsReDress(
        CharacterWardrobe worn,
        CastMember member,
        string? locationId,
        IReadOnlyList<LocationDefinition> locations)
    {
        ArgumentNullException.ThrowIfNull(worn);
        ArgumentNullException.ThrowIfNull(member);
        ArgumentNullException.ThrowIfNull(locations);

        var location = FindLocation(locations, locationId);
        var locationHints = HintsOf(location);
        if (locationHints == Domain.RolePlay.WardrobeGarmentHint.None || worn.Active.Count == 0)
        {
            return false;
        }

        var wornHints = Domain.RolePlay.WardrobeGarmentHint.None;
        foreach (var article in worn.Active)
        {
            if (member.Wardrobe is null || string.IsNullOrWhiteSpace(article.AssetId))
            {
                continue;
            }

            foreach (var item in member.Wardrobe.Catalogue)
            {
                if (string.Equals(item.AssetId, article.AssetId, StringComparison.Ordinal))
                {
                    wornHints |= item.Hints;
                    break;
                }
            }
        }

        return (wornHints & locationHints) == Domain.RolePlay.WardrobeGarmentHint.None;
    }

    /// <summary>
    /// The canonical article slot a garment definition occupies, from its name and hints. <paramref name="role"/> is only
    /// read by the hint fallback (see <see cref="DefaultArticleFor"/>); a name or prose that names a garment always wins.
    /// </summary>
    public static string ArticleOf(WardrobeGarmentDefinition item, string? role = null)
    {
        ArgumentNullException.ThrowIfNull(item);

        var fromName = ArticleFromText(item.Name);
        if (fromName.Length > 0)
        {
            return fromName;
        }

        if (!string.IsNullOrWhiteSpace(item.Prose))
        {
            var fromProse = ArticleFromText(item.Prose);
            if (fromProse.Length > 0)
            {
                return fromProse;
            }
        }

        return DefaultArticleFor(item.Hints, role);
    }

    /// <summary>The first canonical article name the text names ("her black one-piece swimsuit" → "swimsuit").</summary>
    /// <remarks>
    /// D-166 (2026-12-03): matched on WORD BOUNDARIES, not as a raw substring. A plain <c>Contains</c> hit filed a lace
    /// bodysuit under the slot "hat", because its prose says "…effect <b>that</b> defines the silhouette", and it would
    /// equally read "shorts" out of "shortish" or "tie" out of "partial". The longest whole-word match wins, so "t-shirt"
    /// beats "shirt" and "bikini-top" beats "top"-less neighbours.
    /// </remarks>
    public static string ArticleFromText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var lower = text.ToLowerInvariant();
        var best = string.Empty;
        foreach (var article in WardrobeArticles.All)
        {
            if (article.Length > best.Length && ContainsWholeWord(lower, article))
            {
                best = article;
            }
        }

        return best;
    }

    /// <summary>True when <paramref name="article"/> appears in <paramref name="text"/> as a whole word (or hyphenated word).</summary>
    private static bool ContainsWholeWord(string text, string article)
    {
        var index = 0;
        while ((index = text.IndexOf(article, index, StringComparison.Ordinal)) >= 0)
        {
            var before = index == 0 || !IsWordChar(text[index - 1]);
            var afterIndex = index + article.Length;
            var after = afterIndex >= text.Length || !IsWordChar(text[afterIndex]);
            if (before && after)
            {
                return true;
            }

            index = afterIndex;
        }

        return false;
    }

    /// <summary>A letter, digit or apostrophe continues a word; a hyphen ends it, so "t-shirt" matches as words.</summary>
    private static bool IsWordChar(char value) => char.IsLetterOrDigit(value) || value == '\'';

    /// <summary>
    /// D-179 (2026-12-04): the article a garment hint implies when the garment's own name or prose names no canonical
    /// slot. The article is a BODY SLOT, and the slot the engine's exposure model reads for a man is his lower body
    /// (<see cref="Director.WardrobeExposure"/>: trousers/jeans/shorts, plus boxers/underwear), so a male role's fallback
    /// names that slot. Before this, every fallback returned "dress" — the Party's "Sleek Semi Formal" was recorded as
    /// <c>garment-worn {article: dress}</c> for the other man (session c8bc01b4 step 0), which is why the verifier then
    /// reported his jacket as "a garment not in the record".
    /// <para>
    /// The role is optional and defaults to null: an unknown role (a background extra) keeps the old female-shaped
    /// fallback, because the role says nothing and the resolver never guesses a sex. A named garment always wins —
    /// this is only the fallback.
    /// </para>
    /// </summary>
    public static string DefaultArticleFor(Domain.RolePlay.WardrobeGarmentHint hints, string? role = null)
    {
        var male = DramaRoles.SexOf(role) is true;

        if (hints.HasFlag(Domain.RolePlay.WardrobeGarmentHint.Swimwear))
        {
            return "swimsuit";
        }

        if (hints.HasFlag(Domain.RolePlay.WardrobeGarmentHint.Sleepwear))
        {
            return male ? "trousers" : "nightgown";
        }

        if (hints.HasFlag(Domain.RolePlay.WardrobeGarmentHint.Formal))
        {
            return male ? "trousers" : "dress";
        }

        if (hints.HasFlag(Domain.RolePlay.WardrobeGarmentHint.Athletic))
        {
            return male ? "shorts" : "leggings";
        }

        return male ? "trousers" : "dress";
    }

    private static StartingGarment ToStarting(WardrobeGarmentDefinition item, string? role)
        => new(ArticleOf(item, role), item.Name, item.AssetId, null, "wardrobe");

    private static int Tier(
        WardrobeGarmentDefinition item,
        Domain.RolePlay.WardrobeGarmentHint locationHints,
        Domain.RolePlay.WardrobeGarmentHint leanHints)
    {
        var tier = 0;
        if (locationHints != Domain.RolePlay.WardrobeGarmentHint.None
            && (item.Hints & locationHints) == Domain.RolePlay.WardrobeGarmentHint.None)
        {
            tier += 2;
        }

        if (leanHints != Domain.RolePlay.WardrobeGarmentHint.None
            && (item.Hints & leanHints) == Domain.RolePlay.WardrobeGarmentHint.None)
        {
            tier += 1;
        }

        return tier;
    }

    private static string TieBreak(long sessionSeed, string assetId)
        => ContentPackHashLike(sessionSeed + "|" + assetId);

    /// <summary>
    /// A stable, seeded ordering key (no RNG state to journal): the same session and asset always sort the same way, and
    /// two sessions may differ. Deterministic across replay.
    /// </summary>
    private static string ContentPackHashLike(string value)
    {
        var bytes = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(value));
        return Convert.ToHexString(bytes);
    }

    private static LocationDefinition? FindLocation(IReadOnlyList<LocationDefinition> locations, string? locationId)
    {
        if (string.IsNullOrWhiteSpace(locationId))
        {
            return null;
        }

        foreach (var location in locations)
        {
            if (string.Equals(location.Id, locationId, StringComparison.Ordinal))
            {
                return location;
            }
        }

        return null;
    }

    /// <summary>
    /// The hint mask a place contributes. A place that authors no hints, and a scene with no place at all, contribute the
    /// flags' empty mask: no hint tier applies, which is an authored absence and not a substituted configuration.
    /// </summary>
    private static RolePlay.WardrobeGarmentHint HintsOf(LocationDefinition? location)
    {
        if (location is null || !location.GarmentHints.HasValue)
        {
            return RolePlay.WardrobeGarmentHint.None;
        }

        return location.GarmentHints.Value;
    }
}
