using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;

namespace DreamGenClone.Tests.RolePlay.Drama.State;

/// <summary>
/// D-135: the garment fold (facts to state of dress), the pure start/outfit resolver (hint rank, lean, link order), the
/// re-dress predicate, and the class mapping the verifier uses. Table-driven and pure — no I/O, no clock.
/// </summary>
public sealed class WardrobeStateFoldTests
{
    // ── the fold ───────────────────────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void WornThenAdjusted_KeepsTheArticleActive_WithItsNewDetail()
    {
        var facts = new[]
        {
            Worn("becky", "blouse", "the cream blouse", step: 1),
            Adjusted("becky", "blouse", "front unbuttoned to the waist", step: 3),
        };

        var becky = WardrobeStateFold.For(WardrobeStateFold.Build(facts), "becky");

        var blouse = Assert.Single(becky.Articles);
        Assert.Equal("blouse", blouse.Article);
        Assert.Equal(GarmentWearState.Adjusted, blouse.State);
        Assert.True(blouse.IsActive);
        Assert.Equal("front unbuttoned to the waist", blouse.Detail);
        Assert.Equal(3, blouse.SinceStep);
    }

    [Fact]
    public void RemovedArticle_StaysInTheRecord_AndIsNotActive()
    {
        var facts = new[]
        {
            Worn("becky", "bra", "a plain black bra", step: 0),
            Worn("becky", "dress", "the black dress", step: 0),
            Removed("becky", "bra", step: 4),
        };

        var becky = WardrobeStateFold.For(WardrobeStateFold.Build(facts), "becky");

        Assert.Equal(2, becky.Articles.Count);
        Assert.DoesNotContain(becky.Active, article => article.Article == "bra");
        var bra = becky.Articles.Single(article => article.Article == "bra");
        Assert.Equal(GarmentWearState.Removed, bra.State);
        Assert.Equal("a plain black bra", bra.Garment);
    }

    /// <summary>
    /// Session ad34b608 step 13 (2026-12-08): the dress was adjusted ("shoved up around her waist") at step 11 and
    /// REMOVED at step 12; the fold kept the step-11 detail, so the writer prompt read "dress — Evening Dress (shoved
    /// up around her waist) [taken off]" and the writer re-used the stale fit as current clothing - three attempts, all
    /// rejected as a Removed-shown-worn regression. A removed article has no current fit: the detail clears.
    /// </summary>
    [Fact]
    public void RemovedArticle_DropsTheStaleAdjustmentDetail()
    {
        var facts = new[]
        {
            Worn("becky", "dress", "the black dress", step: 0),
            Adjusted("becky", "dress", "shoved up around her waist", step: 11),
            Removed("becky", "dress", step: 12),
        };

        var dress = Assert.Single(WardrobeStateFold.For(WardrobeStateFold.Build(facts), "becky").Articles);

        Assert.Equal(GarmentWearState.Removed, dress.State);
        Assert.Null(dress.Detail);
        Assert.False(dress.IsActive);
    }

    [Fact]
    public void ChangedOver_ReplacesTheGarmentInTheSameSlot()
    {
        var facts = new[]
        {
            Worn("becky", "dress", "the black dress", step: 1),
            Changed("becky", "dress", "his bathrobe", over: "the black dress", step: 5),
        };

        var becky = WardrobeStateFold.For(WardrobeStateFold.Build(facts), "becky");

        var slot = Assert.Single(becky.Articles);
        Assert.Equal("his bathrobe", slot.Garment);
        Assert.Equal(GarmentWearState.ChangedOver, slot.State);
        Assert.True(slot.IsActive);
    }

    [Fact]
    public void AdjustedOrRemoved_ForAnUnrecordedArticle_ChangesNothing()
    {
        var facts = new[]
        {
            Adjusted("becky", "jeans", "unbuttoned", step: 2),
            Removed("becky", "jacket", step: 2),
        };

        var wardrobe = WardrobeStateFold.Build(facts);

        Assert.Empty(wardrobe);
    }

    [Fact]
    public void Fold_ResolvesTheAuthoredWardrobeProse_FromThePinnedSetup()
    {
        var setup = SetupWithWardrobe(
            new WardrobeGarmentDefinition("asset-1", "Black Cocktail Dress", "A fitted black dress with a slit.",
                WardrobeGarmentHint.Formal, HasApprovedImage: true));
        var facts = new[]
        {
            Worn("becky", "dress", "the black dress", step: 0, assetId: "asset-1"),
        };

        var becky = WardrobeStateFold.For(WardrobeStateFold.Build(facts, setup), "becky");

        Assert.Equal("A fitted black dress with a slit.", Assert.Single(becky.Articles).Description);
    }

    /// <summary>
    /// D-167 (2026-12-03, session 5f370443): the extraction re-reported the already-worn dress and underwear as
    /// garment-worn WITHOUT an assetId, which replaced the slot record - the prompt lost the authored wardrobe prose and
    /// the studio had no id to bind. A "worn" fact for a slot the state already holds is the same garment continuing.
    /// </summary>
    [Fact]
    public void ARewearWithoutAnAssetId_KeepsTheRecordedWardrobeLink()
    {
        var setup = SetupWithWardrobe(
            new WardrobeGarmentDefinition("asset-1", "Evening Dress", "A semi-formal black dress.",
                WardrobeGarmentHint.Formal, HasApprovedImage: true));
        var facts = new[]
        {
            Worn("becky", "dress", "Evening Dress", step: 0, assetId: "asset-1"),
            Worn("becky", "dress", "the black one, semi-formal", step: 1),
        };

        var dress = Assert.Single(WardrobeStateFold.For(WardrobeStateFold.Build(facts, setup), "becky").Articles);

        Assert.Equal("asset-1", dress.AssetId);
        Assert.Equal("A semi-formal black dress.", dress.Description);
        Assert.Equal("the black one, semi-formal", dress.Garment);
        Assert.Equal(1, dress.SinceStep);
    }

    [Fact]
    public void AChangeoverWithoutAnAssetId_DoesNotInheritTheReplacedGarmentsLink()
    {
        // Only a plain re-wear continues the garment. A different garment in the slot is garment-changed, and it must
        // name its own asset or stay unlinked - inheriting the old id would attribute the wardrobe prose of the
        // garment that came off.
        var setup = SetupWithWardrobe(
            new WardrobeGarmentDefinition("asset-1", "Evening Dress", "A semi-formal black dress.",
                WardrobeGarmentHint.Formal, HasApprovedImage: true));
        var facts = new[]
        {
            Worn("becky", "dress", "Evening Dress", step: 0, assetId: "asset-1"),
            Changed("becky", "dress", "his bathrobe", over: "the black dress", step: 5),
        };

        var dress = Assert.Single(WardrobeStateFold.For(WardrobeStateFold.Build(facts, setup), "becky").Articles);

        Assert.Null(dress.AssetId);
        Assert.Null(dress.Description);
        Assert.Equal("his bathrobe", dress.Garment);
    }

    // ── the start/outfit resolver ────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void StartResolver_PrefersThePlaceHint_ThenTheLean_ThenLinkOrder()
    {
        var member = CastWithWardrobe(
            new WardrobeGarmentDefinition("a-dress", "Everyday Dress", "A plain dress.", WardrobeGarmentHint.Everyday, true),
            new WardrobeGarmentDefinition("b-swim", "Black One-Piece", "A sleek swimsuit.", WardrobeGarmentHint.Swimwear, true),
            new WardrobeGarmentDefinition("c-suit", "Formal Gown", "A long gown.", WardrobeGarmentHint.Formal, true));
        var locations = new[]
        {
            Location("hot-tub", WardrobeGarmentHint.Swimwear),
        };

        var outfit = WardrobeStartResolver.Resolve(
            member, "hot-tub", locations, WardrobeLeanMatch.None, sessionSeed: 11);

        Assert.Equal("b-swim", Assert.Single(outfit).AssetId);
        Assert.Equal("swimsuit", outfit[0].Article);
        Assert.Equal("wardrobe", outfit[0].Source);
    }

    [Fact]
    public void StartResolver_WithNoHintAtThePlace_UsesLinkOrder()
    {
        var member = CastWithWardrobe(
            new WardrobeGarmentDefinition("a-dress", "Everyday Dress", null, WardrobeGarmentHint.Everyday, true),
            new WardrobeGarmentDefinition("b-swim", "Black One-Piece", null, WardrobeGarmentHint.Swimwear, true));
        var locations = new[] { Location("kitchen", null) };

        var outfit = WardrobeStartResolver.Resolve(
            member, "kitchen", locations, WardrobeLeanMatch.None, sessionSeed: 7);

        Assert.Equal("a-dress", Assert.Single(outfit).AssetId);
    }

    [Fact]
    public void StartResolver_WearsTheOwnedBaseLayers_UnderThePrimaryGarment()
    {
        var member = CastWithWardrobe(
            new WardrobeGarmentDefinition("dress", "Summer Dress", null, WardrobeGarmentHint.Everyday, true),
            new WardrobeGarmentDefinition("bra", "Lace Bra", null, WardrobeGarmentHint.Intimate, true),
            new WardrobeGarmentDefinition("panties", "Silk Panties", null, WardrobeGarmentHint.Intimate, true));

        var outfit = WardrobeStartResolver.Resolve(
            member, "kitchen", [Location("kitchen", null)], WardrobeLeanMatch.None, sessionSeed: 3);

        Assert.Equal(3, outfit.Count);
        Assert.Contains(outfit, item => item.Article == "bra");
        Assert.Contains(outfit, item => item.Article == "panties");
        Assert.Equal("dress", outfit[0].Article);
    }

    [Fact]
    public void StartResolver_WithNoCatalogue_ReturnsNothing_NeverADefaultOutfit()
    {
        var member = CastWithWardrobe();

        var outfit = WardrobeStartResolver.Resolve(
            member, "hot-tub", [Location("hot-tub", WardrobeGarmentHint.Swimwear)], WardrobeLeanMatch.None, sessionSeed: 1);

        Assert.Empty(outfit);
    }

    // ── D-166: the occasion the session opens on, and the lean's say over base layers ────────────────────────────────

    [Fact]
    public void StartResolver_UsesTheStartingOccasion_NotTheRoomTheyDressIn()
    {
        // The operator's case (session ada39f9f): a dinner party in a house; Becky dresses in a bedroom the place hints
        // know nothing about. The authored occasion says what they are dressing FOR.
        var member = CastWithWardrobe(
            new WardrobeGarmentDefinition("sundress", "Blue Sundress", null, WardrobeGarmentHint.Everyday, true),
            new WardrobeGarmentDefinition("gown", "Evening Dress", null, WardrobeGarmentHint.Formal, true),
            new WardrobeGarmentDefinition("swim", "Blue Swimsuit", null, WardrobeGarmentHint.Swimwear, true));

        var outfit = WardrobeStartResolver.Resolve(
            member,
            "guest-room",
            [Location("guest-room", null)],
            WardrobeLeanMatch.None,
            sessionSeed: 5,
            startOccasion: WardrobeGarmentHint.Formal);

        Assert.Equal("gown", Assert.Single(outfit).AssetId);
    }

    [Fact]
    public void StartResolver_TheOccasionOutranksThePlaceHints_ForTheStartOnly()
    {
        var member = CastWithWardrobe(
            new WardrobeGarmentDefinition("swim", "Blue Swimsuit", null, WardrobeGarmentHint.Swimwear, true),
            new WardrobeGarmentDefinition("gown", "Evening Dress", null, WardrobeGarmentHint.Formal, true));
        var locations = new[] { Location("hot-tub", WardrobeGarmentHint.Swimwear) };

        var atStart = WardrobeStartResolver.Resolve(
            member, "hot-tub", locations, WardrobeLeanMatch.None, sessionSeed: 5, startOccasion: WardrobeGarmentHint.Formal);
        Assert.Equal("gown", Assert.Single(atStart).AssetId);

        // Arrival re-dress passes no occasion: the place's own hints decide, exactly as before.
        var onArrival = WardrobeStartResolver.Resolve(
            member, "hot-tub", locations, WardrobeLeanMatch.None, sessionSeed: 5);
        Assert.Equal("swim", Assert.Single(onArrival).AssetId);
    }

    [Fact]
    public void StartResolver_SkipsABaseLayerTheLeanRulesOut()
    {
        // Operator ruling 2026-12-03: "her stats may decide ... she may not wear underwear at all". The lean is the
        // stat-derived preference; a base layer whose hints do not intersect it is not worn.
        var member = CastWithWardrobe(
            new WardrobeGarmentDefinition("dress", "Evening Dress", null, WardrobeGarmentHint.Formal, true),
            new WardrobeGarmentDefinition("modest-set", "Cotton Underwear", null, WardrobeGarmentHint.Modest, true),
            new WardrobeGarmentDefinition("revealing-set", "Lacy Set", null, WardrobeGarmentHint.Revealing, true));
        var lean = new WardrobeLeanMatch(
            WardrobeGarmentHint.Revealing,
            [new WardrobeLeanStatValue("Exhibitionism", 94)]);

        var outfit = WardrobeStartResolver.Resolve(
            member, "guest-room", [Location("guest-room", null)], lean, sessionSeed: 5);

        Assert.Contains(outfit, item => item.AssetId == "revealing-set");
        Assert.DoesNotContain(outfit, item => item.AssetId == "modest-set");
        Assert.Equal("dress", outfit[0].Article);
    }

    [Fact]
    public void StartResolver_WearsUntaggedBaseLayersOnlyWhenNoLeanIsActive()
    {
        var member = CastWithWardrobe(
            new WardrobeGarmentDefinition("dress", "Evening Dress", null, WardrobeGarmentHint.Formal, true),
            new WardrobeGarmentDefinition("underwear", "Lacy Underwear", null, WardrobeGarmentHint.None, true));

        var noLean = WardrobeStartResolver.Resolve(
            member, "guest-room", [Location("guest-room", null)], WardrobeLeanMatch.None, sessionSeed: 5);
        Assert.Contains(noLean, item => item.AssetId == "underwear");

        // An untagged article cannot agree with a lean, so a stat-driven lean leaves it off — the documented absence
        // is why the operator tags the garment.
        var withLean = WardrobeStartResolver.Resolve(
            member,
            "guest-room",
            [Location("guest-room", null)],
            new WardrobeLeanMatch(WardrobeGarmentHint.Revealing, [new WardrobeLeanStatValue("Exhibitionism", 94)]),
            sessionSeed: 5);
        Assert.DoesNotContain(withLean, item => item.AssetId == "underwear");
    }

    [Theory]
    [InlineData("A provocative and sexy classic red lace bodysuit. The garment features an intricate open-back design ... that defines the silhouette.", "")]
    [InlineData("Her black one-piece swimsuit", "swimsuit")]
    [InlineData("A plain white t-shirt", "t-shirt")]
    [InlineData("Shortish denim skirt", "skirt")]
    public void ArticleFromText_MatchesWholeWordsOnly(string text, string expected)
        => Assert.Equal(expected, WardrobeStartResolver.ArticleFromText(text));

    [Fact]
    public void NeedsReDress_IsTrueOnlyWhenThePlaceHintsMismatchTheWornSet()
    {
        var member = CastWithWardrobe(
            new WardrobeGarmentDefinition("jeans", "Blue Jeans", null, WardrobeGarmentHint.Everyday, true),
            new WardrobeGarmentDefinition("swim", "Black One-Piece", null, WardrobeGarmentHint.Swimwear, true));
        var locations = new[]
        {
            Location("hot-tub", WardrobeGarmentHint.Swimwear),
            Location("kitchen", null),
        };

        var wearingJeans = new CharacterWardrobe("becky",
        [
            new WornGarment("becky", "jeans", "Blue Jeans", "jeans", GarmentWearState.Worn, null, 1, null),
        ]);

        Assert.True(WardrobeStartResolver.NeedsReDress(wearingJeans, member, "hot-tub", locations));
        Assert.False(WardrobeStartResolver.NeedsReDress(wearingJeans, member, "kitchen", locations));

        var wearingSwim = new CharacterWardrobe("becky",
        [
            new WornGarment("becky", "swimsuit", "Black One-Piece", "swim", GarmentWearState.Worn, null, 1, null),
        ]);
        Assert.False(WardrobeStartResolver.NeedsReDress(wearingSwim, member, "hot-tub", locations));
    }

    [Fact]
    public void ReDressPlan_RemovesArticlesAbsentFromTheNewOutfit_AndWearsTheNewOnes()
    {
        // Session beb2e274 step 7: the hot-tub re-dress added the Blue Swimsuit and kept the black dress active, so the
        // next prompt printed both outfits at once.
        var worn = new CharacterWardrobe("becky",
        [
            new WornGarment("becky", "dress", "the black dress", "dress", GarmentWearState.Worn, null, 1, null),
            new WornGarment("becky", "underwear", "red lace", "lace", GarmentWearState.Worn, null, 1, null),
        ]);

        var changes = WardrobeReDress.Plan(worn,
        [
            new StartingGarment("swimsuit", "Blue Swimsuit", "swim", null, "wardrobe"),
            new StartingGarment("underwear", "red lace", "lace", null, "wardrobe"),
        ]);

        Assert.Contains(changes, change =>
            change.FactType == GarmentFactTypes.Removed && change.Article == "dress");
        Assert.Contains(changes, change =>
            change.FactType == GarmentFactTypes.Worn && change.Article == "swimsuit");
        Assert.DoesNotContain(changes, change =>
            change.Article == "underwear");
    }

    [Fact]
    public void ReDressPlan_OnReturn_RemovesTheSwimsuit_ResetsAnAdjustment_AndPutsTheDressBackOn()
    {
        // Session beb2e274 steps 9, 14 and 15: the swimsuit top was "pushed up" and the red underwear "pulled aside";
        // both survived the return, and the step-15 prompt still listed the swimsuit beside the dress.
        var worn = new CharacterWardrobe("becky",
        [
            new WornGarment("becky", "dress", "the black dress", "dress", GarmentWearState.Removed, null, 13, null),
            new WornGarment("becky", "swimsuit", "Blue Swimsuit", "swim", GarmentWearState.Worn, null, 7, null),
            new WornGarment("becky", "underwear", "red lace", "lace", GarmentWearState.Adjusted,
                "pulled aside", 9, null),
        ]);

        var changes = WardrobeReDress.Plan(worn,
        [
            new StartingGarment("dress", "the black dress", "dress", null, "wardrobe"),
            new StartingGarment("underwear", "red lace", "lace", null, "wardrobe"),
        ]);

        Assert.Contains(changes, change =>
            change.FactType == GarmentFactTypes.Removed && change.Article == "swimsuit");
        Assert.Contains(changes, change =>
            change.FactType == GarmentFactTypes.Worn && change.Article == "dress");
        Assert.Contains(changes, change =>
            change.FactType == GarmentFactTypes.Worn && change.Article == "underwear");
    }

    [Fact]
    public void ReDressPlan_SameSlotDifferentGarment_StaysAGarmentChanged()
    {
        var worn = new CharacterWardrobe("becky",
        [
            new WornGarment("becky", "dress", "the black dress", "dress", GarmentWearState.Worn, null, 1, null),
        ]);

        var changes = WardrobeReDress.Plan(worn,
        [
            new StartingGarment("dress", "his bathrobe", "robe", null, "wardrobe"),
        ]);

        var change = Assert.Single(changes);
        Assert.Equal(GarmentFactTypes.Changed, change.FactType);
        Assert.Equal("the black dress", change.Over);
        Assert.Equal("his bathrobe", change.Garment);
    }

    // ── the verifier class mapping ───────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void TheWardrobeOutcomeClass_MapsToTheWardrobeContinuityPolicyClass_AndItsKindsAreModelKinds()
    {
        Assert.Equal(
            VerificationClass.WardrobeContinuity,
            VerificationClasses.FromOutcomeClass(OutcomeClass.Wardrobe));
        Assert.Equal("WardrobeContinuity", VerificationClasses.Name(VerificationClass.WardrobeContinuity));
        Assert.Contains(VerificationKinds.NamedNotWorn, VerificationKinds.Model);
        Assert.Contains(VerificationKinds.WardrobeStateRegression, VerificationKinds.Model);
        Assert.True(VerificationKinds.TrySplit("namedNotWorn: a jacket that was not there", out var kind, out _));
        Assert.Equal(VerificationKinds.NamedNotWorn, kind);
    }

    // ── genesis step-0 facts ─────────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Genesis_StepZeroFacts_RecordTheResolvedOutfit_AsWornFacts()
    {
        var setup = SetupWithWardrobe(
            new WardrobeGarmentDefinition("dress", "Summer Dress", null, WardrobeGarmentHint.Everyday, true));
        var seed = GenesisSeedFor("becky");

        var facts = DreamGenClone.Domain.RolePlay.Drama.Genesis.GenesisStateBuilder
            .BuildStepZeroFacts(seed, setup);

        var garment = Assert.Single(facts.Where(fact => GarmentFactTypes.IsGarmentFact(fact.FactTypeId)));
        Assert.Equal(GarmentFactTypes.Worn, garment.FactTypeId);
        Assert.Equal(FactProvenance.Genesis, garment.Provenance);
        Assert.Equal("becky", garment.Args["agent"]);
        Assert.Equal("dress", garment.Args["article"]);
    }

    // ── fixtures ─────────────────────────────────────────────────────────────────────────────────────────────────────

    private static Fact Worn(string agent, string article, string garment, int step, string? assetId = null)
    {
        var args = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["agent"] = agent,
            ["article"] = article,
            ["garment"] = garment,
        };
        if (assetId is not null)
        {
            args["assetId"] = assetId;
        }

        return GarmentFact(GarmentFactTypes.Worn, args, step);
    }

    private static Fact Adjusted(string agent, string article, string detail, int step)
        => GarmentFact(GarmentFactTypes.Adjusted, new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["agent"] = agent,
            ["article"] = article,
            ["detail"] = detail,
        }, step);

    private static Fact Removed(string agent, string article, int step)
        => GarmentFact(GarmentFactTypes.Removed, new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["agent"] = agent,
            ["article"] = article,
        }, step);

    private static Fact Changed(string agent, string article, string garment, string over, int step)
        => GarmentFact(GarmentFactTypes.Changed, new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["agent"] = agent,
            ["article"] = article,
            ["garment"] = garment,
            ["over"] = over,
        }, step);

    private static Fact GarmentFact(string factTypeId, SortedDictionary<string, object> args, int step)
        => new($"{factTypeId}.{step}.{args["agent"]}.{args["article"]}", factTypeId, args,
            FactProvenance.Prose, "Public", true, step, step, false, null, "evidence");

    private static CastMember CastWithWardrobe(params WardrobeGarmentDefinition[] catalogue)
        => new(
            "becky",
            "Becky",
            "char.becky",
            "wife",
            CastControl.Engine,
            Principal: true,
            StatedFacts: [],
            Wardrobe: new CastWardrobeSnapshot(catalogue, []));

    private static ScenarioSetup SetupWithWardrobe(params WardrobeGarmentDefinition[] catalogue)
        => new(
            TimeframeId: "timeframe.the-party",
            WritingStyleId: "style.sultry",
            Cast: [CastWithWardrobe(catalogue)],
            Pairs: [],
            Couples: [],
            Arrangement: null,
            Locations: [Location("guest-room", null)],
            StartPresence: [new Presence("becky", "guest-room")],
            OpeningStoryletIds: [],
            Tendencies: [],
            BoundaryRuleIds: [],
            SessionDefaults: null,
            SettingAnchor: "The party has just begun.");

    private static LocationDefinition Location(string id, WardrobeGarmentHint? hints)
        => new(
            id,
            id,
            LegacyLocationId: null,
            Privacy: 50m,
            Adjacent: [],
            Description: "A room.",
            GarmentHints: hints);

    private static DreamGenClone.Domain.RolePlay.Drama.Genesis.GenesisSeed GenesisSeedFor(string agentId)
        => new(
            SessionId: "session-1",
            ScenarioId: "scenario-1",
            SetupVersion: 1,
            PinnedCatalog: new SortedDictionary<string, SortedDictionary<string, int>>(StringComparer.Ordinal),
            SeedValue: 42,
            Mode: DreamGenClone.Domain.RolePlay.Drama.Genesis.GenesisSeedMode.Review,
            AcceptedBy: null,
            AcceptedUtc: null,
            Agents:
            [
                new DreamGenClone.Domain.RolePlay.Drama.Genesis.AgentSeed(
                    agentId,
                    "wife",
                    DreamGenClone.Domain.RolePlay.Drama.State.AgentControl.Engine,
                    Principal: true,
                    "Becky",
                    "char.becky",
                    new DreamGenClone.Domain.RolePlay.Drama.Genesis.GenesisPresetRefs("p", "s", null),
                    new SortedDictionary<string, decimal>(StringComparer.Ordinal),
                    [],
                    [],
                    [],
                    [],
                    [],
                    "warm"),
            ],
            Dyads: [],
            Couples: [],
            Arrangement: new DreamGenClone.Domain.RolePlay.Drama.Genesis.ArrangementSeed("none", DreamGenClone.Domain.RolePlay.Drama.Genesis.GenesisSource.Scenario),
            Backstory: [],
            Reasons: [],
            Diagnostics: [],
            Provenance: new SortedDictionary<string, DreamGenClone.Domain.RolePlay.Drama.Genesis.GenesisProvenance>(StringComparer.Ordinal),
            GenesisLlmCallIds: [],
            DerivedFromSessionId: null,
            Draws: [],
            Climate: null);
}
