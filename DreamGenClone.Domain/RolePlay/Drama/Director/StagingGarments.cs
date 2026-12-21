using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// One garment transition the beat DECLARES as an engine-provenance fact: the article is adjusted or removed so the
/// wardrobe reaches the exposure the act's code requires. Committed in the same step as the prose, so the verifier
/// judges the render against the post-transition wardrobe.
/// </summary>
public sealed record GarmentAssertion(string FactType, string AgentId, string Article, string Detail);

/// <summary>
/// Q5/A3 WIRING (2026-12-03, the wardrobe implementor's ruling): the act's code wins on exposure, and staging declares
/// the MINIMUM garment transition that reaches it rather than ignoring the wardrobe or silently contradicting it.
/// <list type="bullet">
/// <item>If the folded wardrobe already provides the exposure, nothing is asserted.</item>
/// <item>If it is shallower, only the slots at the point of contact are touched, and <c>garment-adjusted</c> (open,
/// pushed aside, pushed down) is preferred over <c>garment-removed</c> unless the exposure is <c>undressed</c>.</item>
/// <item>A character with nothing recorded gets no assertion: staging neither blocks nor invents clothing.</item>
/// </list>
/// <para>
/// Never a downgrade: the exposure stays the act code's. The assertions exist so the writer's page acknowledges the
/// state the engine is about to record ("his trousers are open"), instead of being handed a wardrobe block that says
/// they are still buttoned.
/// </para>
/// </summary>
public static class StagingGarments
{
    private static readonly IReadOnlyList<string> HisLower = ["trousers", "jeans", "shorts"];

    private static readonly IReadOnlyList<string> HisUnder = ["boxers", "underwear"];

    private static readonly IReadOnlyList<string> HerUnder = ["panties", "underwear", "bra", "bralette"];

    private static readonly IReadOnlyList<string> HerOuter =
        ["dress", "skirt", "jeans", "trousers", "shorts", "leggings", "swimsuit", "bikini-bottom", "robe", "nightgown",
         "pyjama-bottoms"];

    /// <summary>
    /// The outer slots that sit over the contact and are moved aside (not off) for a bare act. Acceptance night
    /// 7ca0db16, step 13: the staging declared only "underwear is pulled aside", the writer took her shorts off, and the
    /// verifier failed the beat as an unrecorded removal. The engine now declares the outer transition too.
    /// </summary>
    private static readonly IReadOnlyList<string> HerOuterLower =
        ["skirt", "jeans", "trousers", "shorts", "leggings", "dress", "swimsuit", "bikini-bottom", "nightgown",
         "pyjama-bottoms"];

    private static readonly IReadOnlySet<string> Plural = new HashSet<string>(StringComparer.Ordinal)
    {
        "shorts", "jeans", "trousers", "leggings", "panties", "tights", "stockings", "socks", "shoes", "boots",
        "sandals", "gloves", "pyjama-bottoms",
    };

    private static readonly IReadOnlyList<string> HisOuter =
        ["shirt", "t-shirt", "sweater", "cardigan", "vest", "jacket", "coat", "robe", "pyjama-top"];

    /// <summary>
    /// The transitions that reach <paramref name="desired"/> from <paramref name="current"/> (null = no wardrobe state
    /// recorded). Empty when the state already provides the exposure or when nothing is recorded.
    /// </summary>
    public static IReadOnlyList<GarmentAssertion> For(
        ContactExposure desired,
        ContactExposure? current,
        CharacterWardrobe? him,
        CharacterWardrobe? her)
    {
        var assertions = new List<GarmentAssertion>();
        if (current is { } reached && reached >= desired)
        {
            return assertions;
        }

        if (desired >= ContactExposure.Freed)
        {
            // His cock out: the lower slots at the contact, adjusted unless the beat goes all the way.
            var remove = desired >= ContactExposure.Undressed;
            AssertSlots(assertions, him, HisLower, remove, adjustedDetail: "open", removedDetail: "taken off");
            AssertSlots(assertions, him, HisUnder, remove, adjustedDetail: "pushed down", removedDetail: "taken off");
        }

        // Skin at the contact: D-192 (operator, 2026-12-05) — the wardrobe line is the act's exposure CAP, not a
        // stripping order. The outer lower is moved aside (adjusted, "open") and her under is pulled aside; neither is
        // declared removed. A prose removal of a garment the staging recorded as adjusted is the
        // `wardrobeStateRegression` defect, so the staging never invites one.
        if (desired == ContactExposure.Bare)
        {
            AssertSlots(
                assertions,
                her,
                HerOuterLower,
                remove: false,
                adjustedDetail: "open",
                removedDetail: "taken off");
            AssertSlots(
                assertions,
                her,
                HerUnder,
                remove: false,
                adjustedDetail: "pulled aside",
                removedDetail: "taken off");
        }

        if (desired >= ContactExposure.Undressed)
        {
            AssertSlots(assertions, him, HisOuter, remove: true, adjustedDetail: "open", removedDetail: "taken off");
            AssertSlots(assertions, her, HerOuter, remove: true, adjustedDetail: "open", removedDetail: "taken off");
        }

        return assertions;
    }

    /// <summary>
    /// FINISH/UNDRESS GAP (2026-12-03, session b820505c step 21): the undress act had no staging and no declared
    /// transition, so the page taking her lace off was a wardrobe regression against the recorded "adjusted". The act
    /// that IS undressing must declare the garments off.
    /// </summary>
    public static IReadOnlyList<GarmentAssertion> ForHerUndress(CharacterWardrobe? her)
    {
        var assertions = new List<GarmentAssertion>();
        AssertSlots(assertions, her, HerOuter, remove: true, adjustedDetail: "pushed aside", removedDetail: "taken off");
        AssertSlots(assertions, her, HerUnder, remove: true, adjustedDetail: "pulled aside", removedDetail: "taken off");
        return assertions;
    }

    /// <summary>
    /// D-379 S3: the UNDRESS act's exposure is "undressed" — both of them out of their clothes — so the declared
    /// transition moves BOTH records to that state: every still-worn article on her and every still-worn article on him
    /// is asserted removed, and nothing is asserted for an article the state already records as gone (the wardrobe is
    /// the source, never the storylet's default picture). This keeps the act's exposure, its garment facts and the
    /// post-undress page in one state.
    /// </summary>
    public static IReadOnlyList<GarmentAssertion> ForUndress(CharacterWardrobe? him, CharacterWardrobe? her)
    {
        var assertions = new List<GarmentAssertion>();
        AssertSlots(assertions, her, HerOuter, remove: true, adjustedDetail: "pushed aside", removedDetail: "taken off");
        AssertSlots(assertions, her, HerUnder, remove: true, adjustedDetail: "pulled aside", removedDetail: "taken off");
        AssertSlots(assertions, him, HisOuter, remove: true, adjustedDetail: "open", removedDetail: "taken off");
        AssertSlots(assertions, him, HisLower, remove: true, adjustedDetail: "open", removedDetail: "taken off");
        AssertSlots(assertions, him, HisUnder, remove: true, adjustedDetail: "pushed down", removedDetail: "taken off");
        return assertions;
    }

    /// <summary>
    /// D-506 (2026-12-19): the clause is a wardrobe TRANSITION from the baseline the prompt already printed
    /// (`WHAT EVERYONE IS WEARING` in the scene, SELF in the position), not a restatement of the whole wardrobe. Every
    /// assertion names the article and its destination state: an adjusted article is moved to the target state and is
    /// explicitly NOT removed (D-192); a removed article comes off during this beat and the page must show it happening.
    /// Null when nothing is declared (the trigger in <see cref="For"/> is unchanged).
    /// </summary>
    public static string? Clause(IReadOnlyList<GarmentAssertion> assertions)
    {
        if (assertions.Count == 0)
        {
            return null;
        }

        var parts = new List<string>(assertions.Count);
        foreach (var assertion in assertions)
        {
            var article = assertion.Article;
            var plural = Plural.Contains(article);
            parts.Add(string.Equals(assertion.FactType, "garment-removed", StringComparison.Ordinal)
                ? article + (plural ? " are taken off this beat - show them coming off on the page" : " is taken off this beat - show it coming off on the page")
                : article + (plural ? " are moved to " : " is moved to ") + assertion.Detail
                    + (plural ? " and are not removed" : " and is not removed"));
        }

        return ClausePrefix + string.Join("; ", parts) + ".";
    }

    /// <summary>D-506: the prefix that labels the clause as the transition, distinct from the printed baseline.</summary>
    public const string ClausePrefix = "Wardrobe transition this beat (from the state above, not the whole wardrobe): ";

    /// <summary>
    /// Asserts every recorded active article in the set. A set with nothing recorded asserts nothing — D-135 rule 7:
    /// the state never invents clothing.
    /// </summary>
    private static void AssertSlots(
        List<GarmentAssertion> assertions,
        CharacterWardrobe? wardrobe,
        IReadOnlyList<string> articles,
        bool remove,
        string adjustedDetail,
        string removedDetail)
    {
        if (wardrobe is null)
        {
            return;
        }

        foreach (var article in wardrobe.Articles)
        {
            if (!articles.Contains(article.Article, StringComparer.Ordinal))
            {
                continue;
            }

            if (!article.IsActive || (!remove && article.State == GarmentWearState.Adjusted))
            {
                // Already at (or past) the state the exposure needs: nothing to declare.
                continue;
            }

            assertions.Add(remove
                ? new GarmentAssertion("garment-removed", wardrobe.AgentId, article.Article, removedDetail)
                : new GarmentAssertion("garment-adjusted", wardrobe.AgentId, article.Article, adjustedDetail));
        }
    }
}
