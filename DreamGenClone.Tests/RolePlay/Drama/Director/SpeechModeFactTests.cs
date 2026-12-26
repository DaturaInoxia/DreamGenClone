using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-437 (§0 ruling 5): the sibling <c>speech-mode</c> fact. Canonical string/decimal arguments, malformed facts fail
/// with DRAMA-CFG-003 naming the fact id and argument, and the reader takes the LATEST fact for the open scene and
/// actor — a retry re-reads, it never redraws.
/// </summary>
public sealed class SpeechModeFactTests
{
    private static SpeechMode Mode(
        int scene = 3,
        string agent = "becky",
        int vocal = 2,
        int explicitBand = 1,
        SpeechAdoration adoration = SpeechAdoration.Praise,
        SpeechHusbandReference husbandReference = SpeechHusbandReference.None)
        => new(scene, agent, vocal, explicitBand, adoration, husbandReference, 0.25m, 0.75m);

    [Fact]
    public void ToFact_RoundTripsThroughFromFact()
    {
        var fact = SpeechMode.ToFact("f-speech-1", Mode(), StateCommitter.Provenance, 320, 7);

        Assert.Equal("speech-mode", fact.FactTypeId);
        Assert.Equal(StateCommitter.Provenance, fact.Provenance);
        Assert.True(fact.Truth);

        var read = SpeechMode.FromFact(fact);

        Assert.NotNull(read);
        Assert.Equal(3, read.SceneNumber);
        Assert.Equal("becky", read.AgentId);
        Assert.Equal(2, read.VocalBaseline);
        Assert.Equal(1, read.ExplicitBaseline);
        Assert.Equal(SpeechAdoration.Praise, read.Adoration);
        Assert.Equal(SpeechHusbandReference.None, read.HusbandReference);
        Assert.Equal(0.25m, read.VocalDraw);
        Assert.Equal(0.75m, read.ExplicitDraw);
    }

    [Fact]
    public void FromFact_RejectsAnUnknownAdorationBand_ByName()
    {
        var fact = SpeechMode.ToFact("f-speech-2", Mode(adoration: SpeechAdoration.None), "Engine", 320, 7);
        var corrupted = fact with
        {
            Args = new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["scene"] = 3m,
                ["agent"] = "becky",
                ["vocal"] = 2m,
                ["explicit"] = 1m,
                ["adoration"] = "obsess",
                ["husbandReference"] = "None",
                ["vocalDraw"] = 0.25m,
                ["explicitDraw"] = 0.75m,
            },
        };

        var error = Assert.Throws<DramaConfigurationException>(() => SpeechMode.FromFact(corrupted));

        Assert.Contains("DRAMA-CFG-003", error.Message, StringComparison.Ordinal);
        Assert.Contains("'adoration'", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void FromFact_RejectsAMissingArgument_ByName()
    {
        var fact = SpeechMode.ToFact("f-speech-3", Mode(), "Engine", 320, 7);
        var missing = new Fact(
            fact.FactId,
            fact.FactTypeId,
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["scene"] = 3m,
                ["agent"] = "becky",
                ["vocal"] = 2m,
                ["explicit"] = 1m,
                ["adoration"] = "Praise",
                ["husbandReference"] = "None",
            },
            fact.Provenance,
            fact.Channel,
            fact.Truth,
            fact.ClockMinute,
            fact.StepIndex,
            fact.IsMilestone,
            fact.PlannedCheckId,
            fact.EvidenceSpan);

        var error = Assert.Throws<DramaConfigurationException>(() => SpeechMode.FromFact(missing));

        Assert.Contains("DRAMA-CFG-003", error.Message, StringComparison.Ordinal);
        Assert.Contains("'vocalDraw'", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void LatestFor_TakesTheNewestFactForTheSceneAndAgent()
    {
        var first = SpeechMode.ToFact("f-1", Mode(vocal: 1), "Engine", 300, 5);
        var later = SpeechMode.ToFact("f-2", Mode(vocal: 3), "Engine", 310, 6);
        var otherAgent = SpeechMode.ToFact("f-3", Mode(agent: "dean", vocal: 4), "Engine", 320, 7);
        var otherScene = SpeechMode.ToFact("f-4", Mode(scene: 4, vocal: 5), "Engine", 330, 8);
        var facts = new List<Fact> { first, later, otherAgent, otherScene };

        var read = SpeechMode.LatestFor(facts, 3, "becky");

        Assert.NotNull(read);
        Assert.Equal(3, read.VocalBaseline);

        Assert.Null(SpeechMode.LatestFor(facts, 3, "sam"));
        Assert.Null(SpeechMode.LatestFor(facts, 9, "becky"));
    }

    [Fact]
    public void ToFact_RoundTripsTheHusbandReferenceAllowance()
    {
        var fact = SpeechMode.ToFact(
            "f-speech-husband",
            Mode(agent: "dean", adoration: SpeechAdoration.Adore, husbandReference: SpeechHusbandReference.Compare),
            "Engine",
            320,
            7);

        var read = SpeechMode.FromFact(fact);

        Assert.NotNull(read);
        Assert.Equal(SpeechHusbandReference.Compare, read.HusbandReference);
        Assert.Equal("Compare", fact.Args[SpeechMode.Args.HusbandReference]);
    }

    [Fact]
    public void ToFact_RoundTripsTheFacadeVoiceFlag_AndOmitsItWhenFalse()
    {
        // D-568: the trailing facadeVoice flag is written only when true (numeric 1) and read back exactly.
        var fact = SpeechMode.ToFact(
            "f-speech-facade", Mode() with { FacadeVoice = true }, StateCommitter.Provenance, 320, 7);

        Assert.Equal(1m, fact.Args[SpeechMode.Args.FacadeVoice]);

        var read = SpeechMode.FromFact(fact);
        Assert.NotNull(read);
        Assert.True(read.FacadeVoice);

        var unflagged = SpeechMode.ToFact("f-speech-unflagged", Mode(), StateCommitter.Provenance, 320, 7);
        Assert.False(unflagged.Args.ContainsKey(SpeechMode.Args.FacadeVoice));
        Assert.False(SpeechMode.FromFact(unflagged)!.FacadeVoice);
    }

    [Fact]
    public void FromFact_ALegacyFactWithoutTheFlagReadsFalse()
    {
        // The flag's absence is legitimate legacy history (modes recorded before D-568) — never a substitute
        // for missing configuration: it reads false, and the rest of the mode round-trips.
        var fact = SpeechMode.ToFact("f-speech-legacy", Mode(), "Engine", 320, 7);
        var legacy = new Fact(
            fact.FactId,
            fact.FactTypeId,
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["scene"] = 3m,
                ["agent"] = "becky",
                ["vocal"] = 2m,
                ["explicit"] = 1m,
                ["adoration"] = "Praise",
                ["husbandReference"] = "None",
                ["vocalDraw"] = 0.25m,
                ["explicitDraw"] = 0.75m,
            },
            fact.Provenance,
            fact.Channel,
            fact.Truth,
            fact.ClockMinute,
            fact.StepIndex,
            fact.IsMilestone,
            fact.PlannedCheckId,
            fact.EvidenceSpan);

        var read = SpeechMode.FromFact(legacy);

        Assert.NotNull(read);
        Assert.False(read.FacadeVoice);
        Assert.Equal(2, read.VocalBaseline);
    }

    [Theory]
    [InlineData("yes")]
    [InlineData(true)]
    [InlineData(2)]
    public void FromFact_AnInvalidFacadeVoiceValue_FailsCfg003NamingTheFactAndArg(object invalid)
    {
        // A present but invalid value is never a silent false: the failure names the fact id and the argument.
        var fact = SpeechMode.ToFact("f-speech-6", Mode(), "Engine", 320, 7);
        var corrupted = fact with
        {
            Args = new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["scene"] = 3m,
                ["agent"] = "becky",
                ["vocal"] = 2m,
                ["explicit"] = 1m,
                ["adoration"] = "Praise",
                ["husbandReference"] = "None",
                ["vocalDraw"] = 0.25m,
                ["explicitDraw"] = 0.75m,
                [SpeechMode.Args.FacadeVoice] = invalid,
            },
        };

        var error = Assert.Throws<DramaConfigurationException>(() => SpeechMode.FromFact(corrupted));

        Assert.Contains("DRAMA-CFG-003", error.Message, StringComparison.Ordinal);
        Assert.Contains("'facadeVoice'", error.Message, StringComparison.Ordinal);
        Assert.Contains("f-speech-6", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void FromFact_RejectsAMissingHusbandReferenceArgument_ByName()
    {
        var fact = SpeechMode.ToFact("f-speech-5", Mode(), "Engine", 320, 7);
        var missing = new Fact(
            fact.FactId,
            fact.FactTypeId,
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["scene"] = 3m,
                ["agent"] = "becky",
                ["vocal"] = 2m,
                ["explicit"] = 1m,
                ["adoration"] = "Praise",
                ["vocalDraw"] = 0.25m,
                ["explicitDraw"] = 0.75m,
            },
            fact.Provenance,
            fact.Channel,
            fact.Truth,
            fact.ClockMinute,
            fact.StepIndex,
            fact.IsMilestone,
            fact.PlannedCheckId,
            fact.EvidenceSpan);

        var error = Assert.Throws<DramaConfigurationException>(() => SpeechMode.FromFact(missing));

        Assert.Contains("DRAMA-CFG-003", error.Message, StringComparison.Ordinal);
        Assert.Contains("'husbandReference'", error.Message, StringComparison.Ordinal);
    }
}
