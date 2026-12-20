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
        SpeechHusbandReference husband = SpeechHusbandReference.Mention)
        => new(scene, agent, vocal, explicitBand, husband, 0.25m, 0.75m);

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
        Assert.Equal(SpeechHusbandReference.Mention, read.Husband);
        Assert.Equal(0.25m, read.VocalDraw);
        Assert.Equal(0.75m, read.ExplicitDraw);
    }

    [Fact]
    public void FromFact_RejectsAnUnknownHusbandAllowance_ByName()
    {
        var fact = SpeechMode.ToFact("f-speech-2", Mode(husband: SpeechHusbandReference.None), "Engine", 320, 7);
        var corrupted = fact with
        {
            Args = new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["scene"] = 3m,
                ["agent"] = "becky",
                ["vocal"] = 2m,
                ["explicit"] = 1m,
                ["husband"] = "obsess",
                ["vocalDraw"] = 0.25m,
                ["explicitDraw"] = 0.75m,
            },
        };

        var error = Assert.Throws<DramaConfigurationException>(() => SpeechMode.FromFact(corrupted));

        Assert.Contains("DRAMA-CFG-003", error.Message, StringComparison.Ordinal);
        Assert.Contains("'husband'", error.Message, StringComparison.Ordinal);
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
                ["husband"] = "Mention",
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
}
