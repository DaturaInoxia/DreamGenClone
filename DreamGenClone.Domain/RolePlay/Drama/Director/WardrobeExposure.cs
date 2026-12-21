using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// What is between them AT THE POINT OF CONTACT (the staging model's exposure, now read from the D-135 wardrobe state
/// rather than guessed). The place's undress limit remains the permission (can anything come off here); this type reads
/// what the session's garment facts say is actually on.
/// </summary>
public enum ContactExposure
{
    /// <summary>His cock is still confined: the contact is through cloth.</summary>
    Cloth,

    /// <summary>His cock is out and the cloth between them is hers.</summary>
    Freed,

    /// <summary>Skin at the contact, whatever else either of them is still wearing.</summary>
    Bare,

    /// <summary>Both out of their outer clothes and bare at the contact.</summary>
    Undressed,
}

/// <summary>
/// D-135 INTEGRATION (2026-12-03, the wardrobe update): the exposure is folded from the garment facts, not derived from
/// the place's limit alone. <see cref="WardrobeStateFold"/> already answers "what is each person wearing, and in what
/// state" (worn / adjusted / removed / changed over, with the detail); this type answers the one question the act needs
/// from it: what is at the contact between them.
/// <para>
/// The rule for an article the state never recorded is D-135 rule 7 ("the fold never invents clothing"): an absent
/// article is not claimed removed, so a garment the record does not carry cannot make the act bare. An entirely empty
/// wardrobe (no garment facts at all) is a documented absence and answers <c>null</c> — the caller falls back to the
/// place's cap, never to an invented state of undress.
/// </para>
/// </summary>
public static class WardrobeExposure
{
    private static readonly IReadOnlySet<string> HisLower = new HashSet<string>(StringComparer.Ordinal)
    {
        "trousers", "jeans", "shorts",
    };

    private static readonly IReadOnlySet<string> HisUnder = new HashSet<string>(StringComparer.Ordinal)
    {
        "boxers", "underwear",
    };

    private static readonly IReadOnlySet<string> HerUnder = new HashSet<string>(StringComparer.Ordinal)
    {
        "panties", "underwear",
    };

    private static readonly IReadOnlySet<string> HerOuter = new HashSet<string>(StringComparer.Ordinal)
    {
        "dress", "skirt", "jeans", "trousers", "shorts", "leggings", "swimsuit", "bikini-bottom", "robe",
        "nightgown", "pyjama-bottoms",
    };

    private static readonly IReadOnlySet<string> HisOuter = new HashSet<string>(StringComparer.Ordinal)
    {
        "shirt", "t-shirt", "sweater", "cardigan", "vest", "jacket", "coat", "robe", "pyjama-top",
    };

    /// <summary>The model's id for the exposure (<c>cloth</c>/<c>freed</c>/<c>bare</c>/<c>undressed</c>).</summary>
    public static string Id(ContactExposure exposure) => exposure switch
    {
        ContactExposure.Cloth => "cloth",
        ContactExposure.Freed => "freed",
        ContactExposure.Bare => "bare",
        ContactExposure.Undressed => "undressed",
        _ => throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"WardrobeExposure: unknown exposure '{exposure}'."),
    };

    /// <summary>
    /// The exposure at the contact, or null when neither character has any garment state recorded (a documented
    /// absence, not "naked" and not a default).
    /// </summary>
    public static ContactExposure? Of(CharacterWardrobe? him, CharacterWardrobe? her)
    {
        if (him is null || her is null || (him.IsEmpty && her.IsEmpty))
        {
            return null;
        }

        var hisExposed = Exposed(him, HisLower) || Exposed(him, HisUnder);
        var herExposed = Exposed(her, HerUnder);
        var outerOn = Active(him, HisOuter) || Active(her, HerOuter);

        if (!hisExposed)
        {
            return ContactExposure.Cloth;
        }

        if (!herExposed)
        {
            return ContactExposure.Freed;
        }

        return outerOn ? ContactExposure.Bare : ContactExposure.Undressed;
    }

    /// <summary>
    /// D-172 (2026-12-04, operator: "Becky does not know Dean has a large penis, until she is with him and sees it"):
    /// whether this character's own genitals are exposed by the recorded wardrobe — the man's cock out (his lower or
    /// under adjusted/removed), the woman's cunt bare (her under adjusted/removed). A documented absence (no garment
    /// state) is not an exposure.
    /// </summary>
    public static bool BodyExposed(CharacterWardrobe? wardrobe, bool female)
    {
        if (wardrobe is null || wardrobe.IsEmpty)
        {
            return false;
        }

        return female ? Exposed(wardrobe, HerUnder) : Exposed(wardrobe, HisLower) || Exposed(wardrobe, HisUnder);
    }

    /// <summary>True when an article in the set is worn with its state changed or taken off.</summary>
    private static bool Exposed(CharacterWardrobe wardrobe, IReadOnlySet<string> articles)
    {
        foreach (var article in wardrobe.Articles)
        {
            if (articles.Contains(article.Article)
                && article.State is GarmentWearState.Adjusted or GarmentWearState.Removed)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>True when an article in the set is on the body in any state.</summary>
    private static bool Active(CharacterWardrobe wardrobe, IReadOnlySet<string> articles)
    {
        foreach (var article in wardrobe.Articles)
        {
            if (articles.Contains(article.Article) && article.IsActive)
            {
                return true;
            }
        }

        return false;
    }
}
