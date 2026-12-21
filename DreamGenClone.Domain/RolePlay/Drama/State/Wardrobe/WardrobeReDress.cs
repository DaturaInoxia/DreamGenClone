using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Domain.RolePlay.Drama.State;

/// <summary>
/// The changes a declared re-dress must write from the state the session already has to the resolved outfit.
/// <para>
/// D-135's re-dress replaces the outfit at a declared discontinuity. The resolver returned the new outfit, but the
/// engine only emitted the garments in it, so every old article stayed active and the next prompt printed both the
/// dress and the swimsuit (session beb2e274 steps 7 and 15). The missing half is this plan: an article absent from the
/// new outfit is removed, an unchanged active article that is still <see cref="GarmentWearState.Adjusted"/> is put back
/// on cleanly, and a same-slot replacement stays a <c>garment-changed</c>.
/// </para>
/// <para>
/// This is pure data. The caller owns fact ids, provenance, and the channel; the plan is the one source of what the
/// re-dress changes, so the prompt's "what came off and what went on" is the same set as the facts committed.
/// </para>
/// </summary>
public sealed record WardrobeReDressChange(
    string FactType,
    string Article,
    string Garment,
    string? AssetId = null,
    string? Over = null);

/// <summary>Plans the garment facts of a declared re-dress (D-135 A3; session beb2e274).</summary>
public static class WardrobeReDress
{
    /// <summary>
    /// The changes from <paramref name="worn"/> to <paramref name="outfit"/>, in commit order: articles that leave the
    /// body first, then the outfit in its resolved order. An unchanged active article normally emits nothing; when its
    /// last state is <see cref="GarmentWearState.Adjusted"/> it is emitted as <c>garment-worn</c> so the old on-body fit
    /// ("pulled aside", "pushed up") does not survive the re-dress and print on the next beat.
    /// </summary>
    public static IReadOnlyList<WardrobeReDressChange> Plan(
        CharacterWardrobe worn,
        IReadOnlyList<StartingGarment> outfit)
    {
        ArgumentNullException.ThrowIfNull(worn);
        ArgumentNullException.ThrowIfNull(outfit);

        var desired = new List<StartingGarment>(outfit.Count);
        var desiredArticles = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in outfit)
        {
            if (desiredArticles.Add(item.Article))
            {
                desired.Add(item);
            }
        }

        var active = new List<WornGarment>(worn.Active.Count);
        var activeByArticle = new SortedDictionary<string, WornGarment>(StringComparer.Ordinal);
        foreach (var article in worn.Active)
        {
            active.Add(article);
            activeByArticle[article.Article] = article;
        }

        var changes = new List<WardrobeReDressChange>();
        foreach (var article in active)
        {
            if (!desiredArticles.Contains(article.Article))
            {
                changes.Add(new WardrobeReDressChange(
                    GarmentFactTypes.Removed,
                    article.Article,
                    article.Garment));
            }
        }

        foreach (var item in desired)
        {
            if (!activeByArticle.TryGetValue(item.Article, out var previous))
            {
                changes.Add(new WardrobeReDressChange(
                    GarmentFactTypes.Worn,
                    item.Article,
                    item.Garment,
                    item.AssetId));
                continue;
            }

            var sameGarment = string.Equals(previous.Garment, item.Garment, StringComparison.Ordinal)
                && string.Equals(previous.AssetId, item.AssetId, StringComparison.Ordinal);
            if (!sameGarment)
            {
                changes.Add(new WardrobeReDressChange(
                    GarmentFactTypes.Changed,
                    item.Article,
                    item.Garment,
                    item.AssetId,
                    previous.Garment));
                continue;
            }

            if (previous.State == GarmentWearState.Adjusted)
            {
                changes.Add(new WardrobeReDressChange(
                    GarmentFactTypes.Worn,
                    item.Article,
                    item.Garment,
                    item.AssetId));
            }
        }

        return changes;
    }
}
