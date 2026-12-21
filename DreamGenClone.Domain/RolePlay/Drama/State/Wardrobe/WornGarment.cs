namespace DreamGenClone.Domain.RolePlay.Drama.State;

/// <summary>D-135: the state of dress of one article, as the prose showed it.</summary>
public enum GarmentWearState
{
    /// <summary>Put on and worn as it was when it went on.</summary>
    Worn,

    /// <summary>Still worn, with its state of dress changed (unbuttoned, open, untucked, pulled aside, pushed down).</summary>
    Adjusted,

    /// <summary>Taken off this scene. The article stays in the record so the state can say it is NOT worn.</summary>
    Removed,

    /// <summary>Replaced by a different garment in the same slot (a dress swapped for a robe, shoes for heels).</summary>
    ChangedOver,
}

/// <summary>
/// D-135 section 3.1: one article the state records for a character, folded from the session's garment facts. This is
/// the read-time truth both the prompts and the production studio read; it is never stored separately from the facts.
/// <para>
/// <see cref="Article"/> is the canonical short name ("blouse", "bra", "heels"); <see cref="Garment"/> is the
/// descriptive name ("Dean's flannel shirt", "the black one-piece"); <see cref="AssetId"/> names the wardrobe
/// <c>SceneAsset</c> when the garment came from the character's linked wardrobe and is null for an engine-invented
/// garment. <see cref="Description"/> is that wardrobe item's authored RP prose, resolved from the session's pinned
/// wardrobe snapshot (D-135 section 3.5: the prose tells the engine what the clothing is); it is null when the garment
/// is invented or the snapshot has no prose.
/// </para>
/// </summary>
public sealed record WornGarment(
    string AgentId,
    string Article,
    string Garment,
    string? AssetId,
    GarmentWearState State,
    string? Detail,
    int SinceStep,
    string? EvidenceSpan,
    string? Description = null)
{
    /// <summary>Whether the article is currently on the body (worn, adjusted, or changed over).</summary>
    public bool IsActive => State != GarmentWearState.Removed;
}

/// <summary>D-135 section 3.1: one character's folded wardrobe — their articles in canonical article order.</summary>
public sealed record CharacterWardrobe(string AgentId, IReadOnlyList<WornGarment> Articles)
{
    public static CharacterWardrobe Empty(string agentId) => new(agentId, []);

    public bool IsEmpty => Articles.Count == 0;

    /// <summary>The articles currently on the body (everything except what was removed).</summary>
    public IReadOnlyList<WornGarment> Active
    {
        get
        {
            var active = new List<WornGarment>(Articles.Count);
            foreach (var article in Articles)
            {
                if (article.IsActive)
                {
                    active.Add(article);
                }
            }

            return active;
        }
    }
}

/// <summary>D-135 section 3.1: the garment fact types the fold reads (seeded <c>FactType</c> catalog entries).</summary>
public static class GarmentFactTypes
{
    /// <summary>The article is put on, or is worn from the start of the session.</summary>
    public const string Worn = "garment-worn";

    /// <summary>The article is still worn with a changed state of dress.</summary>
    public const string Adjusted = "garment-adjusted";

    /// <summary>The article is taken off.</summary>
    public const string Removed = "garment-removed";

    /// <summary>The article slot now holds a different garment.</summary>
    public const string Changed = "garment-changed";

    public static readonly IReadOnlyList<string> All = [Worn, Adjusted, Removed, Changed];

    public static bool IsGarmentFact(string factTypeId)
    {
        foreach (var id in All)
        {
            if (string.Equals(id, factTypeId, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }
}

/// <summary>
/// D-135 section 3.5: the canonical article vocabulary the extraction may name and the engine's invented garments use.
/// It is the stable set of body slots the state tracks; the extractor maps prose to one of these names ("her jeans came
/// down" to article "jeans"), and an invented garment always names one of them. The list is closed so a fold never has
/// two spellings of one slot.
/// </summary>
public static class WardrobeArticles
{
    public static readonly IReadOnlyList<string> All =
    [
        "dress",
        "blouse",
        "shirt",
        "t-shirt",
        "sweater",
        "cardigan",
        "jacket",
        "coat",
        "vest",
        "tank-top",
        "skirt",
        "jeans",
        "trousers",
        "shorts",
        "leggings",
        "bra",
        "panties",
        "underwear",
        "boxers",
        "stockings",
        "tights",
        "socks",
        "shoes",
        "heels",
        "boots",
        "sandals",
        "swimsuit",
        "bikini-top",
        "bikini-bottom",
        "robe",
        "nightgown",
        "pyjama-top",
        "pyjama-bottoms",
        "belt",
        "tie",
        "scarf",
        "hat",
        "gloves",
    ];

    /// <summary>Whether <paramref name="article"/> is one of the canonical slots.</summary>
    public static bool IsKnown(string article)
    {
        foreach (var known in All)
        {
            if (string.Equals(known, article, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }
}
