using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Web.Application.RolePlay.Drama.Prompts;

namespace DreamGenClone.Tests.RolePlay.Drama.Prompts;

/// <summary>
/// D-496 (operator, 2026-12-19) / D-499: the physical/sexual bands are source labels, not writer instructions. These pin
/// the translation into direct prose instructions and the wife/other-man cross-reference. D-499 makes the tests use fixed
/// attribute values (over the loaded base definition) so changing the authored Becky/Dean content does not break the
/// guide's behavior tests; the guide is supposed to read the values, not hardcode them.
/// </summary>
public sealed class SexualTraitGuideTests
{
    [Fact]
    public void PartyBecky_TranslatesHerSkillDriveAndBodyIntoDirectives()
    {
        var guide = Assert.IsType<string>(SexualTraitGuide.Summary(FixedBecky()));

        Assert.Contains("How to show these traits", guide, StringComparison.Ordinal);
        Assert.Contains("good in bed", guide, StringComparison.Ordinal);
        Assert.Contains("Skilled — above average with good technique", guide, StringComparison.Ordinal);
        Assert.Contains("wants sex regularly and is eager for it", guide, StringComparison.Ordinal);
        Assert.Contains("High — regularly eager", guide, StringComparison.Ordinal);
        Assert.Contains("Her cunt is extremely tight", guide, StringComparison.Ordinal);
        Assert.Contains("Highly sensitive", guide, StringComparison.Ordinal);
        Assert.Contains("Very wet — gets soaked quickly", guide, StringComparison.Ordinal);
        Assert.Contains("Multi-orgasmic and easily triggered", guide, StringComparison.Ordinal);
        Assert.Contains("comes easily and can come again and again", guide, StringComparison.Ordinal);
        Assert.Contains("do not reduce her to one token climax", guide, StringComparison.Ordinal);
    }

    [Fact]
    public void Dean_TranslatesHisSkillEndowmentAndStaminaIntoDirectives()
    {
        var guide = Assert.IsType<string>(SexualTraitGuide.Summary(FixedDean()));

        Assert.Contains("a really good lover", guide, StringComparison.Ordinal);
        Assert.Contains("Virtuoso — instinctively reads every response", guide, StringComparison.Ordinal);
        Assert.Contains("He has a long, thick cock", guide, StringComparison.Ordinal);
        Assert.Contains("the partner feels it", guide, StringComparison.Ordinal);
        Assert.Contains("Tireless — can go for hours", guide, StringComparison.Ordinal);
        Assert.Contains("Near-instant — ready again almost immediately", guide, StringComparison.Ordinal);
        Assert.Contains("Massive — forceful and copious", guide, StringComparison.Ordinal);
    }

    [Fact]
    public void CampgroundBecky_OmitsUnauthoredSkillAndDrive_ButStillGuidesHerBody()
    {
        var guide = Assert.IsType<string>(SexualTraitGuide.Summary(FixedCampgroundBecky()));

        Assert.DoesNotContain("sexual skill", guide, StringComparison.Ordinal);
        Assert.DoesNotContain("sexual drive", guide, StringComparison.Ordinal);
        Assert.Contains("Her cunt is extremely tight", guide, StringComparison.Ordinal);
        Assert.Contains("Multi-orgasmic and easily triggered", guide, StringComparison.Ordinal);
    }

    [Fact]
    public void Pair_CrossReferencesAllOfHisAndHerTraits()
    {
        var pair = Assert.IsType<string>(
            SexualTraitGuide.Pair(FixedBecky(), FixedDean(), "Becky", "Dean"));

        Assert.Contains("When Dean and Becky are together", pair, StringComparison.Ordinal);
        Assert.Contains("His side: a really good lover (sexual skill: Virtuoso — instinctively reads every response)", pair, StringComparison.Ordinal);
        Assert.Contains("drive Insatiable — desires constantly", pair, StringComparison.Ordinal);
        Assert.Contains("confidence Confidently assertive", pair, StringComparison.Ordinal);
        Assert.Contains("oral skill Exceptional — utterly skilled", pair, StringComparison.Ordinal);
        Assert.Contains("cock: a long, thick cock", pair, StringComparison.Ordinal);
        Assert.Contains("stamina Tireless — can go for hours", pair, StringComparison.Ordinal);
        Assert.Contains("recovery Near-instant — ready again almost immediately", pair, StringComparison.Ordinal);
        Assert.Contains("finish Massive — forceful and copious", pair, StringComparison.Ordinal);

        Assert.Contains("Her side: good in bed (sexual skill: Skilled — above average with good technique)", pair, StringComparison.Ordinal);
        Assert.Contains("drive High — regularly eager", pair, StringComparison.Ordinal);
        Assert.Contains("confidence Passively receptive", pair, StringComparison.Ordinal);
        Assert.Contains("oral skill Skilled", pair, StringComparison.Ordinal);
        Assert.Contains("cunt: extremely tight", pair, StringComparison.Ordinal);
        Assert.Contains("sensitivity Highly sensitive", pair, StringComparison.Ordinal);
        Assert.Contains("lubrication Very wet — gets soaked quickly", pair, StringComparison.Ordinal);
        Assert.Contains("orgasms Multi-orgasmic and easily triggered", pair, StringComparison.Ordinal);

        Assert.Contains("he feels how tight and wet she is and knows what a good pussy she has", pair, StringComparison.Ordinal);
        Assert.Contains("she can come easily and again and again with a lover this skilled and this able to keep going", pair, StringComparison.Ordinal);
        Assert.Contains("not as a single token climax", pair, StringComparison.Ordinal);
        Assert.Contains("His oral skill is Exceptional — utterly skilled", pair, StringComparison.Ordinal);
        Assert.Contains("Let these traits color their ordinary scenes too", pair, StringComparison.Ordinal);
    }

    [Fact]
    public void Pair_WithAverageSkill_DoesNotClaimALoverThisSkilled()
    {
        var averageDean = WithSexual(FixedDean(), a => a with
        {
            SexualSkill = "Average — competent but unremarkable",
        });

        var pair = Assert.IsType<string>(
            SexualTraitGuide.Pair(FixedBecky(), averageDean, "Becky", "Dean"));

        Assert.Contains("competent in bed (sexual skill: Average — competent but unremarkable)", pair, StringComparison.Ordinal);
        Assert.Contains("his skill is Average — competent but unremarkable", pair, StringComparison.Ordinal);
        Assert.Contains("not more than he is bringing", pair, StringComparison.Ordinal);
        Assert.DoesNotContain("with a lover this skilled", pair, StringComparison.Ordinal);
    }

    [Fact]
    public void Drive_VeryLow_DoesNotSayCravesDaily()
    {
        var veryLow = WithSexual(FixedDean(), a => a with { SexualDrive = "Very low — seldom interested" });
        var veryLowGuide = Assert.IsType<string>(SexualTraitGuide.Summary(veryLow));
        Assert.Contains("has little appetite for sex and rarely initiates", veryLowGuide, StringComparison.Ordinal);
        Assert.DoesNotContain("craves sex daily", veryLowGuide, StringComparison.Ordinal);

        var veryHigh = WithSexual(FixedDean(), a => a with { SexualDrive = "Very high — craves it daily" });
        var veryHighGuide = Assert.IsType<string>(SexualTraitGuide.Summary(veryHigh));
        Assert.Contains("craves sex daily and is eager for it", veryHighGuide, StringComparison.Ordinal);
    }

    [Fact]
    public void Orgasmic_AboveAverage_IsNotDescribedAsMultiOrgasmic()
    {
        var aboveAverage = WithSexual(FixedBecky(), a => a with
        {
            OrgasmicCapacity = "Above average — reliably reaches climax",
        });

        var guide = Assert.IsType<string>(SexualTraitGuide.Summary(aboveAverage));
        Assert.Contains("reliably reaches climax", guide, StringComparison.Ordinal);
        Assert.DoesNotContain("comes easily and can come again and again", guide, StringComparison.Ordinal);

        var pair = Assert.IsType<string>(
            SexualTraitGuide.Pair(aboveAverage, FixedDean(), "Becky", "Dean"));
        Assert.Contains("she reliably reaches climax", pair, StringComparison.Ordinal);
        Assert.DoesNotContain("with a lover this skilled", pair, StringComparison.Ordinal);
    }

    [Fact]
    public void Endowment_AboveAverage_UsesTheCorrectArticle()
    {
        var aboveAverage = WithSexual(FixedDean(), a => a with
        {
            EndowmentLength = "Above average length",
            EndowmentGirth = "Above average girth",
        });

        var text = CharacterDescriptionBuilder.Text(aboveAverage);
        Assert.Contains("an above average length, above average girth cock", text, StringComparison.Ordinal);
        Assert.DoesNotContain("a above average", text, StringComparison.Ordinal);

        var guide = Assert.IsType<string>(SexualTraitGuide.Summary(aboveAverage));
        Assert.Contains("He has an above average length, above average girth cock", guide, StringComparison.Ordinal);

        var pair = Assert.IsType<string>(
            SexualTraitGuide.Pair(FixedBecky(), aboveAverage, "Becky", "Dean"));
        Assert.Contains("cock: an above average length, above average girth cock", pair, StringComparison.Ordinal);
    }

    [Fact]
    public void ResolvedFemaleGenitalia_UsesCanonicalFieldOrLegacyVaginalTightnessAlias()
    {
        var baseAttributes = FixedBecky().PhysicalAttributes!;

        var canonical = baseAttributes with { FemaleGenitalia = "Extremely tight", VaginalTightness = "Tight" };
        Assert.Equal("Extremely tight", canonical.ResolvedFemaleGenitalia());

        var legacyOnly = baseAttributes with { FemaleGenitalia = null, VaginalTightness = "Snug" };
        Assert.Equal("Snug", legacyOnly.ResolvedFemaleGenitalia());

        var whitespaceCanonical = baseAttributes with { FemaleGenitalia = "   ", VaginalTightness = "Snug" };
        Assert.Equal("Snug", whitespaceCanonical.ResolvedFemaleGenitalia());

        var absent = baseAttributes with { FemaleGenitalia = null, VaginalTightness = null };
        Assert.Null(absent.ResolvedFemaleGenitalia());

        var legacyBecky = FixedBecky() with { PhysicalAttributes = legacyOnly };
        Assert.Contains("a snug cunt", CharacterDescriptionBuilder.Text(legacyBecky), StringComparison.Ordinal);
        Assert.Contains("Her cunt is snug", Assert.IsType<string>(SexualTraitGuide.Summary(legacyBecky)), StringComparison.Ordinal);
        Assert.Contains(
            "cunt: snug",
            Assert.IsType<string>(SexualTraitGuide.Pair(legacyBecky, FixedDean(), "Becky", "Dean")),
            StringComparison.Ordinal);
    }

    [Fact]
    public void EndowmentPhrase_SingleDescriptor_UsesCorrectArticleForLengthOrGirthOnly()
    {
        var baseAttributes = FixedDean().PhysicalAttributes!;

        Assert.Equal(
            "an average length cock",
            SexualTraitGuide.EndowmentPhrase(baseAttributes with { EndowmentLength = "Average length", EndowmentGirth = null }));
        Assert.Equal(
            "a long cock",
            SexualTraitGuide.EndowmentPhrase(baseAttributes with { EndowmentLength = "Long", EndowmentGirth = null }));
        Assert.Equal(
            "an above average girth cock",
            SexualTraitGuide.EndowmentPhrase(baseAttributes with { EndowmentLength = null, EndowmentGirth = "Above average girth" }));
        Assert.Equal(
            "a thick cock",
            SexualTraitGuide.EndowmentPhrase(baseAttributes with { EndowmentLength = null, EndowmentGirth = "Thick" }));
        Assert.Null(
            SexualTraitGuide.EndowmentPhrase(baseAttributes with { EndowmentLength = null, EndowmentGirth = null }));
    }

    private static CharacterDefinition FixedBecky() => WithSexual(Load("char.becky"), a => a with
    {
        SexualSkill = "Skilled — above average with good technique",
        SexualDrive = "High — regularly eager",
        SexualConfidence = "Passively receptive",
        OralSkill = "Skilled",
        EndowmentLength = null,
        EndowmentGirth = null,
        Stamina = null,
        Recovery = null,
        EjaculationIntensity = null,
        FemaleGenitalia = "Extremely tight",
        VaginalTightness = null,
        Sensitivity = "Highly sensitive",
        Lubrication = "Very wet — gets soaked quickly",
        OrgasmicCapacity = "Multi-orgasmic and easily triggered",
    });

    private static CharacterDefinition FixedDean() => WithSexual(Load("char.dean"), a => a with
    {
        SexualSkill = "Virtuoso — instinctively reads every response",
        SexualDrive = "Insatiable — desires constantly",
        SexualConfidence = "Confidently assertive",
        OralSkill = "Exceptional — utterly skilled",
        EndowmentLength = "Long",
        EndowmentGirth = "Thick",
        Stamina = "Tireless — can go for hours",
        Recovery = "Near-instant — ready again almost immediately",
        EjaculationIntensity = "Massive — forceful and copious",
        VaginalTightness = null,
        Sensitivity = null,
        Lubrication = null,
        OrgasmicCapacity = null,
        FemaleGenitalia = null,
        BustSize = null,
    });

    private static CharacterDefinition FixedCampgroundBecky() => WithSexual(Load("char.campground-becky"), a => a with
    {
        SexualSkill = null,
        SexualDrive = null,
        OralSkill = null,
        EndowmentLength = null,
        EndowmentGirth = null,
        Stamina = null,
        Recovery = null,
        EjaculationIntensity = null,
        FemaleGenitalia = "Extremely tight",
        VaginalTightness = null,
        Sensitivity = "Highly sensitive",
        Lubrication = "Very wet — gets soaked quickly",
        OrgasmicCapacity = "Multi-orgasmic and easily triggered",
    });

    private static CharacterDefinition WithSexual(
        CharacterDefinition definition,
        Func<CharacterPhysicalAttributes, CharacterPhysicalAttributes> patch)
    {
        Assert.NotNull(definition.PhysicalAttributes);
        return definition with { PhysicalAttributes = patch(definition.PhysicalAttributes!) };
    }

    private static CharacterDefinition Load(string entryId)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "CharacterDefinition", entryId + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<CharacterDefinition>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
