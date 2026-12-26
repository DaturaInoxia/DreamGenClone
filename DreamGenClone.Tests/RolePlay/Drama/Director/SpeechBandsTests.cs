using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-494 (operator, 2026-12-19): the SPEECH prompt must say exactly what each axis does and how the axes combine.
/// D-512 (2026-12-20): the operator corrected the third axis — it is the role-relative adoration ladder (the wife's
/// cock adoration None/Praise/Adore/Compare/Claim; the other man's and husband's pussy adoration None/Praise/Adore),
/// not the husband-reference allowance. D-525 (2026-12-21): the other man's husband-reference ladder
/// (None/Mention/Compare/Claim) is restored as its own independent axis; the wife's husband reference stays the
/// Compare/Claim bands of her cock-adoration ladder, and every other role has no husband-reference ladder. These pin
/// every vocal, explicit, adoration and husband-reference setting.
/// </summary>
public sealed class SpeechBandsTests
{
    private static readonly SpeechBands.SpeechSpeaker Wife =
        new("Becky", "wife", "Ken", "Dean", "Dean");

    private static readonly SpeechBands.SpeechSpeaker Other =
        new("Dean", "other", "Ken", "Becky", "Dean");

    private static readonly SpeechBands.SpeechSpeaker Husband =
        new("Ken", "husband", "Ken", "Becky", "Dean");

    private static SpeechBeat Beat(
        int vocal = 0,
        int @explicit = 0,
        SpeechAdoration adoration = SpeechAdoration.None,
        bool adorationPermitted = false,
        SpeechHusbandReference husbandReference = SpeechHusbandReference.None,
        bool husbandReferencePermitted = false)
        => new(vocal, @explicit, adoration, adorationPermitted, husbandReference, husbandReferencePermitted);

    [Theory]
    [InlineData(0, "wordless")]
    [InlineData(1, "sparse")]
    [InlineData(2, "low")]
    [InlineData(3, "engaged")]
    [InlineData(4, "explicit")]
    [InlineData(5, "unrestrained")]
    public void EveryVocalBand_HasAnExplicitInstruction(int band, string name)
    {
        var line = SpeechBands.Line(Wife, Beat(vocal: band));

        Assert.Contains($"V{band} - {name}", line, StringComparison.Ordinal);
        Assert.Contains(SpeechBands.VocalWord(band), line, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0, "clean or oblique")]
    [InlineData(1, "suggestive, indirect")]
    [InlineData(2, "explicit")]
    [InlineData(3, "crude and obscene")]
    public void EveryExplicitBand_HasAnExplicitInstruction(int band, string name)
    {
        var line = SpeechBands.Line(Wife, Beat(@explicit: band));

        Assert.Contains($"X{band} - {name}", line, StringComparison.Ordinal);
        Assert.Contains(SpeechBands.ExplicitWord(band), line, StringComparison.Ordinal);
    }

    [Fact]
    public void TheCompositionRule_ResolvesTheVocalAgainstTheWordBandAndMakesTheAdorationAndHusbandReferenceSpoken()
    {
        Assert.Contains("V5/X1", SpeechBands.CompositionRule, StringComparison.Ordinal);
        Assert.Contains("V1/X3", SpeechBands.CompositionRule, StringComparison.Ordinal);
        Assert.Contains("spoken lines", SpeechBands.CompositionRule, StringComparison.Ordinal);
        Assert.Contains("not only in the private thoughts", SpeechBands.CompositionRule, StringComparison.Ordinal);
        Assert.Contains("adoration band is independent", SpeechBands.CompositionRule, StringComparison.Ordinal);
        Assert.Contains("husband-reference band", SpeechBands.CompositionRule, StringComparison.Ordinal);
        Assert.Contains("names her husband and compares himself", SpeechBands.CompositionRule, StringComparison.Ordinal);
    }

    [Fact]
    public void AdoreActive_RequiresSustainedAloudCockAdoration_NotAPermissionMenu()
    {
        var line = SpeechBands.Line(Wife, Beat(vocal: 5, @explicit: 1, adoration: SpeechAdoration.Adore, adorationPermitted: true));

        Assert.Contains("Cock adoration (Adore, active)", line, StringComparison.Ordinal);
        Assert.Contains("verbally adores Dean's cock", line, StringComparison.Ordinal);
        Assert.Contains("aloud to Dean", line, StringComparison.Ordinal);
        Assert.Contains("not only in her private thoughts", line, StringComparison.Ordinal);
        Assert.Contains("sustained across the beat", line, StringComparison.Ordinal);
    }

    [Fact]
    public void CompareActive_RequiresAdorationAndAnAloudComparisonNamingBothMen()
    {
        var wife = SpeechBands.Line(Wife, Beat(vocal: 3, @explicit: 2, adoration: SpeechAdoration.Compare, adorationPermitted: true));
        Assert.Contains("Cock adoration (Compare, active)", wife, StringComparison.Ordinal);
        Assert.Contains("verbally adores Dean's cock", wife, StringComparison.Ordinal);
        Assert.Contains("compares it to Ken's cock", wife, StringComparison.Ordinal);
        Assert.Contains("names both men", wife, StringComparison.Ordinal);
        Assert.Contains("aloud to Dean", wife, StringComparison.Ordinal);
    }

    [Fact]
    public void ClaimActive_RequiresTheComparisonUsedAgainstTheHusband()
    {
        var line = SpeechBands.Line(Wife, Beat(vocal: 5, @explicit: 1, adoration: SpeechAdoration.Claim, adorationPermitted: true));

        Assert.Contains("Cock adoration (Claim, active)", line, StringComparison.Ordinal);
        Assert.Contains("uses it against Ken", line, StringComparison.Ordinal);
        Assert.Contains("ranks Dean's cock above Ken's", line, StringComparison.Ordinal);
        Assert.Contains("aloud to Dean", line, StringComparison.Ordinal);
    }

    [Fact]
    public void PraiseActive_IsBrief_NotSustainedAdoration()
    {
        var line = SpeechBands.Line(Wife, Beat(vocal: 3, @explicit: 2, adoration: SpeechAdoration.Praise, adorationPermitted: true));

        Assert.Contains("Cock adoration (Praise, active)", line, StringComparison.Ordinal);
        Assert.Contains("brief, plain positive remark about Dean's cock", line, StringComparison.Ordinal);
        Assert.Contains("not sustained adoration", line, StringComparison.Ordinal);
    }

    [Fact]
    public void TheOtherMan_HasThePussyLadder_AndCompareOrClaimFailsByName()
    {
        var praise = SpeechBands.Line(Other, Beat(vocal: 3, @explicit: 2, adoration: SpeechAdoration.Praise, adorationPermitted: true));
        Assert.Contains("Pussy adoration (Praise, active)", praise, StringComparison.Ordinal);
        Assert.Contains("brief, plain positive remark about Becky's pussy", praise, StringComparison.Ordinal);

        var adore = SpeechBands.Line(Other, Beat(vocal: 3, @explicit: 2, adoration: SpeechAdoration.Adore, adorationPermitted: true));
        Assert.Contains("Pussy adoration (Adore, active)", adore, StringComparison.Ordinal);
        Assert.Contains("verbally adores Becky's pussy", adore, StringComparison.Ordinal);
        Assert.Contains("aloud to Becky", adore, StringComparison.Ordinal);

        var error = Assert.Throws<DramaConfigurationException>(
            () => SpeechBands.Line(Other, Beat(vocal: 3, @explicit: 2, adoration: SpeechAdoration.Compare, adorationPermitted: true)));
        Assert.Contains("pussy-adoration", error.Message, StringComparison.Ordinal);
        Assert.Contains("stops at", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void InactiveAndNone_ForbidAdoration()
    {
        var inactive = SpeechBands.Line(Wife, Beat(vocal: 3, @explicit: 2, adoration: SpeechAdoration.Claim, adorationPermitted: false));
        Assert.Contains("Cock adoration (Claim, inactive)", inactive, StringComparison.Ordinal);
        Assert.Contains("no cock adoration this beat", inactive, StringComparison.Ordinal);
        Assert.DoesNotContain("verbally adores", inactive, StringComparison.Ordinal);

        var none = SpeechBands.Line(Other, Beat(vocal: 3, @explicit: 2, adoration: SpeechAdoration.None, adorationPermitted: false));
        Assert.Contains("Pussy adoration (None, inactive)", none, StringComparison.Ordinal);
        Assert.Contains("no pussy adoration this beat", none, StringComparison.Ordinal);
    }

    [Fact]
    public void TheHusbandSpeaker_HasThePussyLadder_NotTheOldHusbandReferenceBranch()
    {
        var line = SpeechBands.Line(Husband, Beat(vocal: 2, @explicit: 1, adoration: SpeechAdoration.Adore, adorationPermitted: true));

        Assert.Contains("Pussy adoration (Adore, active)", line, StringComparison.Ordinal);
        Assert.Contains("verbally adores Becky's pussy", line, StringComparison.Ordinal);
        Assert.DoesNotContain("not applicable - he is the husband", line, StringComparison.Ordinal);
    }

    [Fact]
    public void TheOtherMan_MentionActive_AllowsOnlyAPassingReference()
    {
        var line = SpeechBands.Line(
            Other,
            Beat(vocal: 3, @explicit: 2, husbandReference: SpeechHusbandReference.Mention, husbandReferencePermitted: true));

        Assert.Contains("Husband reference (Mention, active)", line, StringComparison.Ordinal);
        Assert.Contains("may mention Ken only as a passing fact", line, StringComparison.Ordinal);
        Assert.Contains("no comparison, ranking or claim", line, StringComparison.Ordinal);
        Assert.Contains("aloud to Becky", line, StringComparison.Ordinal);
        Assert.DoesNotContain("explicitly compares himself", line, StringComparison.Ordinal);
    }

    [Fact]
    public void TheOtherMan_CompareActive_RequiresAnAloudComparisonNamingTheHusband()
    {
        var line = SpeechBands.Line(
            Other,
            Beat(vocal: 3, @explicit: 2, husbandReference: SpeechHusbandReference.Compare, husbandReferencePermitted: true));

        Assert.Contains("Husband reference (Compare, active)", line, StringComparison.Ordinal);
        Assert.Contains("explicitly compares himself to Ken", line, StringComparison.Ordinal);
        Assert.Contains("how he makes her feel", line, StringComparison.Ordinal);
        Assert.Contains("his cock, his skill, his stamina", line, StringComparison.Ordinal);
        Assert.Contains("names Ken", line, StringComparison.Ordinal);
        Assert.Contains("aloud to Becky", line, StringComparison.Ordinal);
        Assert.Contains("not only in his private thoughts", line, StringComparison.Ordinal);
        Assert.Contains("bare mention, a vague 'better' or a private thought", line, StringComparison.Ordinal);
    }

    [Fact]
    public void TheOtherMan_ClaimActive_UsesTheComparisonAgainstTheHusband()
    {
        var line = SpeechBands.Line(
            Other,
            Beat(vocal: 5, @explicit: 3, husbandReference: SpeechHusbandReference.Claim, husbandReferencePermitted: true));

        Assert.Contains("Husband reference (Claim, active)", line, StringComparison.Ordinal);
        Assert.Contains("uses it against him", line, StringComparison.Ordinal);
        Assert.Contains("ranks himself above Ken", line, StringComparison.Ordinal);
        Assert.Contains("names what Ken lacks", line, StringComparison.Ordinal);
        Assert.Contains("claims she wants or chooses him over Ken", line, StringComparison.Ordinal);
        Assert.Contains("aloud to Becky", line, StringComparison.Ordinal);
    }

    [Fact]
    public void TheOtherMan_InactiveOrNone_ForbidsHusbandReference()
    {
        var inactive = SpeechBands.Line(
            Other,
            Beat(vocal: 3, @explicit: 2, husbandReference: SpeechHusbandReference.Claim, husbandReferencePermitted: false));

        Assert.Contains("Husband reference (Claim, inactive)", inactive, StringComparison.Ordinal);
        Assert.Contains("no husband reference this beat", inactive, StringComparison.Ordinal);
        Assert.DoesNotContain("explicitly compares himself", inactive, StringComparison.Ordinal);

        var none = SpeechBands.Line(
            Other,
            Beat(vocal: 3, @explicit: 2, husbandReference: SpeechHusbandReference.None, husbandReferencePermitted: false));
        Assert.Contains("Husband reference (None, inactive)", none, StringComparison.Ordinal);
        Assert.Contains("no husband reference this beat", none, StringComparison.Ordinal);
    }

    [Fact]
    public void TheWifeAndHusband_DoNotGetTheOtherMansHusbandReferenceBullet()
    {
        var wife = SpeechBands.Line(
            Wife,
            Beat(vocal: 3, @explicit: 2, adoration: SpeechAdoration.Compare, adorationPermitted: true));
        Assert.DoesNotContain("Husband reference", wife, StringComparison.Ordinal);

        var husband = SpeechBands.Line(
            Husband,
            Beat(vocal: 2, @explicit: 1, adoration: SpeechAdoration.Adore, adorationPermitted: true));
        Assert.DoesNotContain("Husband reference", husband, StringComparison.Ordinal);
    }

    // ---- D-568: the facade surface ------------------------------------------------------------

    private static SpeechBeat FacadeBeat(
        int vocal = 3,
        int @explicit = 2,
        int whisper = 2,
        int whisperExplicit = 2,
        int nonSpokenIntensity = 2)
        => new(vocal, @explicit, SpeechAdoration.None, false, SpeechHusbandReference.None, false,
            FacadeVoice: true, Whisper: whisper, WhisperExplicit: whisperExplicit,
            NonSpokenIntensity: nonSpokenIntensity);

    [Fact]
    public void TheFacadeSurface_ReplacesTheOrdinaryBullets_OnlyForAFlaggedBeat()
    {
        var facade = SpeechBands.Line(Wife, FacadeBeat());
        Assert.Contains("Becky speaks now under the facade", facade, StringComparison.Ordinal);
        Assert.Contains("Facade conversation (V3 - engaged)", facade, StringComparison.Ordinal);
        Assert.Contains("Conversation vocabulary (X2 - explicit)", facade, StringComparison.Ordinal);
        Assert.Contains("Layer B - whispered fragments (max 2 this beat, X2 - explicit)", facade, StringComparison.Ordinal);
        Assert.DoesNotContain("Amount/voice (V", facade, StringComparison.Ordinal);
        Assert.DoesNotContain("Cock adoration", facade, StringComparison.Ordinal);
        Assert.DoesNotContain("Husband reference", facade, StringComparison.Ordinal);

        // The same speaker unflagged keeps the ordinary surface exactly.
        var ordinary = SpeechBands.Line(Wife, Beat(vocal: 3, @explicit: 2));
        Assert.Contains("Becky speaks now:", ordinary, StringComparison.Ordinal);
        Assert.Contains("Amount/voice (V3 - engaged)", ordinary, StringComparison.Ordinal);
        Assert.DoesNotContain("under the facade", ordinary, StringComparison.Ordinal);
    }

    [Fact]
    public void TheFacadeV0Speaker_StaysWordless()
    {
        var line = SpeechBands.Line(Wife, FacadeBeat(vocal: 0, whisper: 0));

        Assert.Contains("Facade conversation (V0 - wordless)", line, StringComparison.Ordinal);
        Assert.Contains(SpeechBands.FacadeConversationVocalWord(0), line, StringComparison.Ordinal);
        Assert.Contains("no whispered fragment is available this beat", line, StringComparison.Ordinal);
    }

    [Fact]
    public void TheFacadeRules_CarryEveryNonSpokenIntensity_0To3()
    {
        (int Intensity, string Phrase)[] channels =
        [
            (0, "prose only - the narrative carries it and no breath or body sound is added."),
            (1, "breath and caught breath; no extra quoted lines."),
            (2, "breath, body sound and a bitten-off fragment of a word; no extra quoted lines."),
            (3, "sustained explicit non-spoken emission - the body carries the act audibly; no extra quoted lines."),
        ];
        foreach (var (intensity, phrase) in channels)
        {
            var rules = SpeechBands.FacadeRules(intensity);
            Assert.Contains("Facade voice rules for this beat", rules, StringComparison.Ordinal);
            Assert.Contains(phrase, rules, StringComparison.Ordinal);
        }

        Assert.Throws<ArgumentOutOfRangeException>(() => SpeechBands.FacadeRules(4));
        Assert.Throws<ArgumentOutOfRangeException>(() => SpeechBands.FacadeRules(-1));
    }

    [Fact]
    public void TheFacadeAudibilityLine_AppendsTheUnderTheCoverClause_OnlyForFacadeConversation()
    {
        // Ordinary: the pre-D-568 physics line, byte for byte.
        var ordinary = SpeechBands.AudibilityLine(2);
        Assert.DoesNotContain("whispered fragments", ordinary, StringComparison.Ordinal);

        // Facade conversation: the same physics line plus the under-the-cover clause.
        var facade = SpeechBands.AudibilityLine(2, facadeConversation: true);
        Assert.StartsWith(ordinary, facade, StringComparison.Ordinal);
        Assert.Contains("The ordinary conversation carries at this room-physics level", facade, StringComparison.Ordinal);
        Assert.Contains("do not carry", facade, StringComparison.Ordinal);

        // V0 facade: no conversation reaches the room, so the plain physics line stands.
        var wordless = SpeechBands.AudibilityLine(0, facadeConversation: false);
        Assert.Contains("Their voices stay between them", wordless, StringComparison.Ordinal);
        Assert.DoesNotContain("The ordinary conversation carries", wordless, StringComparison.Ordinal);
    }

    [Fact]
    public void TheFacadeWhisperLine_CarriesTheAuthoredCountAndVocabulary()
    {
        var line = SpeechBands.Line(Other, FacadeBeat(vocal: 4, @explicit: 1, whisper: 2, whisperExplicit: 3));

        Assert.Contains("Layer B - whispered fragments (max 2 this beat, X3 - crude and obscene)", line, StringComparison.Ordinal);
        Assert.Contains(SpeechBands.ExplicitWord(3), line, StringComparison.Ordinal);
        Assert.Contains("conversation is about ordinary surroundings only", line, StringComparison.Ordinal);
    }

    [Fact]
    public void EveryRoleExceptTheOtherMan_FailsWhenGivenAHusbandReferenceBand()
    {
        var wifeError = Assert.Throws<DramaConfigurationException>(() => SpeechBands.Line(
            Wife,
            Beat(vocal: 3, @explicit: 2, husbandReference: SpeechHusbandReference.Mention, husbandReferencePermitted: true)));
        Assert.Contains("husband-reference (None only)", wifeError.Message, StringComparison.Ordinal);

        var husbandError = Assert.Throws<DramaConfigurationException>(() => SpeechBands.Line(
            Husband,
            Beat(vocal: 3, @explicit: 2, husbandReference: SpeechHusbandReference.Compare, husbandReferencePermitted: true)));
        Assert.Contains("husband-reference (None only)", husbandError.Message, StringComparison.Ordinal);
    }
}
