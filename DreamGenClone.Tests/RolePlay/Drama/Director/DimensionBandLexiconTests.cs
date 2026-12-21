using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-169 (2026-12-04): the writer-facing band lexicon. The ten prose-driving dimensions keep their 0-100 numbers in the
/// state and in AgentPolicy; this list only gives the WRITER the register. The proofs pin the engine's one partition
/// (<c>&lt;34 / 34-66 / &gt;=67</c>, FINISH-SYSTEM-DESIGN B.6) and the two dimensions whose polarity is the trait's own:
/// <c>boundaryFirmness</c> LOW is almost no boundary, and <c>conscience</c> LOW is little conscience.
/// </summary>
public sealed class DimensionBandLexiconTests
{
    /// <summary>The shipped lexicon, so the tests read the words the game actually uses.</summary>
    private static readonly IReadOnlyList<DimensionBandWord> Lexicon = LoadLexicon();

    /// <summary>
    /// The operator's own night data (session c8bc01b4: need.climax 75.75, boundary 11.84): the edges are the engine's
    /// code encoding, so 33 is still low, 34 is the first mid and 66 the last mid, 67 the first high.
    /// </summary>
    [Theory]
    [InlineData(75.75, "about to break")]
    [InlineData(11.84, "banked")]
    [InlineData(33, "banked")]
    [InlineData(34, "urgent")]
    [InlineData(66, "urgent")]
    [InlineData(67, "about to break")]
    public void NeedClimax_MapsOnTheEnginesThreeBands(decimal value, string expected)
    {
        var band = Lexicon.Single(word => word.StatePath == "need.climax");

        Assert.Equal(expected, band.WordFor(value));
    }

    /// <summary>
    /// The polarity guard. A LOW boundaryFirmness is almost no boundary, so its low word must be the unguarded one and its
    /// high word the kept wall. The low word is NOT the word the upright dimensions use at the same number.
    /// </summary>
    [Fact]
    public void BoundaryFirmness_LowIsNoBoundary_HighIsAKeptWall()
    {
        var boundary = Lexicon.Single(word => word.StatePath == "disposition.boundaryFirmness");

        Assert.Equal("no boundary left", boundary.WordFor(11.84m));
        Assert.Equal("no boundary left", boundary.WordFor(33m));
        Assert.Equal("porous", boundary.WordFor(34m));
        Assert.Equal("porous", boundary.WordFor(66m));
        Assert.Equal("a wall kept up", boundary.WordFor(67m));
        Assert.Equal("a wall kept up", boundary.WordFor(75.75m));

        // The same low number on an upright dimension reads low, so the inverted trait is not a copied-up table.
        Assert.Equal("banked", Lexicon.Single(word => word.StatePath == "need.climax").WordFor(11.84m));
    }

    /// <summary>Conscience has the same inverted reading: LOW is little conscience, HIGH is held back by it.</summary>
    [Fact]
    public void Conscience_LowIsLittleConscience_HighIsHeldBackByIt()
    {
        var conscience = Lexicon.Single(word => word.StatePath == "disposition.conscience");

        Assert.Equal("nothing in the way", conscience.WordFor(11.84m));
        Assert.Equal("nothing in the way", conscience.WordFor(33m));
        Assert.Equal("a conscience that tugs", conscience.WordFor(34m));
        Assert.Equal("held back by conscience", conscience.WordFor(67m));
    }

    /// <summary>Every one of the ten dimensions is in the list, in the authored order the prompt prints.</summary>
    [Fact]
    public void TheLexicon_CarriesTheTenProseDimensions()
    {
        var expected = new[]
        {
            "need.climax",
            "need.sexual",
            "need.novelty",
            "affect.arousal",
            "affect.guilt",
            "disposition.boundaryFirmness",
            "disposition.conscience",
            "disposition.riskTolerance",
            "disposition.attentiveness",
            "drive.pursuit",
        };

        Assert.Equal(expected, Lexicon.Select(word => word.StatePath).ToArray());
        Assert.All(Lexicon, word => Assert.Equal("agent." + word.StatePath, word.Path));
        Assert.All(Lexicon, word => Assert.NotEqual(word.Low, word.High));
        Assert.All(Lexicon, word =>
        {
            Assert.False(string.IsNullOrWhiteSpace(word.Label), $"{word.StatePath} has no human label");
            Assert.False(string.IsNullOrWhiteSpace(word.Use), $"{word.StatePath} has no writer use guide");
            Assert.DoesNotContain(word.Use, character => char.IsDigit(character));
        });
    }

    /// <summary>
    /// The composer the orchestrator calls. One named line per rendering position's agent, only the dimensions that agent
    /// actually carries: the fixture wife has no <c>need.sexual</c>, so that key is absent rather than defaulted, and no
    /// dimension is described with a number.
    /// </summary>
    [Fact]
    public void Notes_DescribesOnlyTheDimensionsTheAgentHas()
    {
        var wife = DramaFixtures.Agent("becky", DramaRoles.Wife);
        Assert.False(wife.Dims.ContainsKey("need.sexual"));
        var state = DramaFixtures.State(agents: [wife]);

        var notes = DimensionBandLexicon.Notes([Position("becky")], state, Lexicon);

        var line = Assert.Single(notes).Value;
        Assert.StartsWith("becky:", line, StringComparison.Ordinal);
        Assert.Contains("- Need to come - urgent:", line, StringComparison.Ordinal);
        Assert.Contains("- Boundary firmness (low means almost no boundary) - no boundary left:", line, StringComparison.Ordinal);
        Assert.DoesNotContain("need.sexual", line, StringComparison.Ordinal);
        Assert.DoesNotContain("need.climax", line, StringComparison.Ordinal);
        Assert.DoesNotContain(line, character => char.IsDigit(character));
    }

    /// <summary>
    /// D-496 (operator, 2026-12-19): the writer gets the human label, the band word and the authored use guide, not the
    /// raw <c>need.climax=...</c> list. The bands keep the engine's one partition; only the rendering changes.
    /// </summary>
    [Fact]
    public void Line_PrintsTheHumanLabelTheBandWordAndTheUseGuide()
    {
        var wife = DramaFixtures.Agent("becky", DramaRoles.Wife);

        var line = Assert.IsType<string>(DimensionBandLexicon.Line(wife, Lexicon));

        Assert.StartsWith("becky:" + Environment.NewLine, line, StringComparison.Ordinal);
        Assert.Contains("- Need to come - urgent: the pressure for her own release;", line, StringComparison.Ordinal);
        Assert.Contains(
            "- Boundary firmness (low means almost no boundary) - no boundary left: how much of a line she keeps;",
            line,
            StringComparison.Ordinal);
        Assert.DoesNotContain("need.climax", line, StringComparison.Ordinal);
        Assert.DoesNotContain("<", line, StringComparison.Ordinal);
        Assert.DoesNotContain(line, character => char.IsDigit(character));
    }

    /// <summary>
    /// A position the state does not hold is a configuration error naming the agent: the prompt must never describe a state
    /// that does not exist (the repo's no-fallback rule for state inputs).
    /// </summary>
    [Fact]
    public void Notes_FailsLoudlyWhenAPositionAgentIsNotInTheState()
    {
        var state = DramaFixtures.State(agents: [DramaFixtures.Agent("becky", DramaRoles.Wife)]);

        var exception = Assert.Throws<DramaConfigurationException>(
            () => DimensionBandLexicon.Notes([Position("becky"), Position("ken")], state, Lexicon));

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains("'ken'", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>A duplicate position (two role slots one agent) is described once, never twice.</summary>
    [Fact]
    public void Notes_DescribesARepeatedPositionAgentOnce()
    {
        var state = DramaFixtures.State(agents: [DramaFixtures.Agent("becky", DramaRoles.Wife)]);

        var notes = DimensionBandLexicon.Notes([Position("becky"), Position("becky")], state, Lexicon);

        Assert.Single(notes);
    }

    /// <summary>
    /// A malformed authored band line fails at PARSE with <c>DRAMA-CFG-001</c> naming the entry. There is no default row and
    /// no partial block: a pack that gets this wrong is broken at load, not silently wordless at render.
    /// </summary>
    [Theory]
    [InlineData("low: banked | high: about to break")] // mid missing
    [InlineData("low: banked | mid: urgent | high: about to break | mid: louder")] // mid twice
    [InlineData("low: banked | mid: | high: about to break")] // empty mid
    [InlineData("low banked | mid: urgent | high: about to break")] // no colon
    [InlineData("cold: banked | mid: urgent | high: about to break")] // unknown band name
    public void Parse_FailsLoudlyOnAMalformedBandLine(string description)
    {
        var vocabulary = new Vocabulary(
            DimensionBandLexicon.VocabularyId,
            [new VocabularyEntry("agent.need.climax", "Need to come", description)]);

        var exception = Assert.Throws<DramaConfigurationException>(() => DimensionBandLexicon.Parse(vocabulary));

        Assert.Equal("DRAMA-CFG-001", exception.Code);
        Assert.Contains("agent.need.climax", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// D-496: the writer guide is part of the band entry. A pack that ships the words without the use guide is
    /// <c>DRAMA-CFG-001</c> at load, not a silently unexplained state block at render.
    /// </summary>
    [Fact]
    public void Parse_FailsLoudlyOnAMissingUseGuide()
    {
        var vocabulary = new Vocabulary(
            DimensionBandLexicon.VocabularyId,
            [new VocabularyEntry("agent.need.climax", "Need to come", "low: banked | mid: urgent | high: about to break")]);

        var exception = Assert.Throws<DramaConfigurationException>(() => DimensionBandLexicon.Parse(vocabulary));

        Assert.Equal("DRAMA-CFG-001", exception.Code);
        Assert.Contains("use", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>D-496: the human label is required too; the prompt must not fall back to the raw state key.</summary>
    [Fact]
    public void Parse_FailsLoudlyOnAMissingLabel()
    {
        var vocabulary = new Vocabulary(
            DimensionBandLexicon.VocabularyId,
            [new VocabularyEntry("agent.need.climax", "", "low: banked | mid: urgent | high: about to break | use: one")]);

        var exception = Assert.Throws<DramaConfigurationException>(() => DimensionBandLexicon.Parse(vocabulary));

        Assert.Equal("DRAMA-CFG-001", exception.Code);
        Assert.Contains("label", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>A key that is not an agent-owned DimensionDefinition path is refused, never resolved against a guess.</summary>
    [Theory]
    [InlineData("need.climax")] // the state key, not the definition path
    [InlineData("world.clock.hour")] // a real path, but not agent state
    [InlineData("agent.")] // a bare owner prefix
    public void Parse_FailsLoudlyOnANonAgentPath(string key)
    {
        var vocabulary = new Vocabulary(
            DimensionBandLexicon.VocabularyId,
            [new VocabularyEntry(key, "Not agent state", "low: one | mid: two | high: three")]);

        var exception = Assert.Throws<DramaConfigurationException>(() => DimensionBandLexicon.Parse(vocabulary));

        Assert.Equal("DRAMA-CFG-001", exception.Code);
    }

    /// <summary>The list id is the contract: a pinned entry that carries another list is refused.</summary>
    [Fact]
    public void Parse_FailsLoudlyOnTheWrongListId()
    {
        var vocabulary = new Vocabulary(
            "finish-bands",
            [new VocabularyEntry("agent.need.climax", "Need to come", "low: banked | mid: urgent | high: about to break")]);

        var exception = Assert.Throws<DramaConfigurationException>(() => DimensionBandLexicon.Parse(vocabulary));

        Assert.Equal("DRAMA-CFG-001", exception.Code);
    }

    private static PositionPlan Position(string agentId)
        => new(
            agentId,
            AgentControl.Engine,
            new BeatContract(
                agentId,
                [],
                [],
                "stop at the touch",
                "tempo.steady",
                2,
                new WordRange(200, 400),
                [],
                [],
                []));

    /// <summary>Loads and parses the shipped vocabulary exactly as the step catalog does.</summary>
    private static IReadOnlyList<DimensionBandWord> LoadLexicon()
        => DimensionBandLexicon.Parse(DramaFixtures.DimensionBandsVocabulary());
}
