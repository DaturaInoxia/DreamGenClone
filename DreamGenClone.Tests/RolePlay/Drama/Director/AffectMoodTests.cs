using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Director;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-064 part 5: the writer gets words, not numbers. Arousal 63 is not something a novelist can use; "warm and getting
/// warmer" is. D-498 aligned the main 34/67 boundaries with DimensionBandLexicon, so the two state blocks cannot
/// contradict each other at the band edge. These proofs pin the edges and the one property that matters most: no digits
/// ever reach the prompt.
/// </summary>
public sealed class AffectMoodTests
{
    /// <summary>The wife's bands (D-137 made the voice a parameter; these pin the feminine form).</summary>
    [Theory]
    [InlineData(80, "turned on past hiding it")]
    [InlineData(67, "turned on past hiding it")]
    [InlineData(66, "warm and getting warmer")]
    [InlineData(45, "warm and getting warmer")]
    [InlineData(34, "warm and getting warmer")]
    [InlineData(33, "not aroused yet; the night still has to work for it")]
    [InlineData(22, "not aroused yet; the night still has to work for it")]
    [InlineData(5, "Nothing has started in her body")]
    public void TheArousalBand_ReadsAsAState(decimal arousal, string expected)
    {
        Assert.Contains(expected, AffectMood.Arousal(arousal, male: false), StringComparison.Ordinal);
    }

    [Fact]
    public void TheWholeSentence_HasNoDigits()
    {
        var agent = DramaFixtures.Agent("becky", "wife", arousal: 45m);
        agent.Dims["affect.tension"] = 40m;
        agent.Dims["affect.thrill"] = 35m;

        var sentence = AffectMood.Sentence(agent);

        Assert.DoesNotContain(
            sentence,
            character => char.IsDigit(character));
        Assert.Contains("warm and getting warmer", sentence, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("affect.arousal")]
    [InlineData("affect.tension")]
    [InlineData("affect.thrill")]
    public void MissingAffectDimension_FailsWithAgentAndDimension(string dimension)
    {
        var agent = DramaFixtures.Agent("becky", "wife", arousal: 0m);
        agent.Dims["affect.tension"] = 0m;
        agent.Dims["affect.thrill"] = 0m;
        agent.Dims.Remove(dimension);

        var error = Assert.Throws<DramaConfigurationException>(() => AffectMood.Sentence(agent));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("becky", error.Message, StringComparison.Ordinal);
        Assert.Contains(dimension, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ZeroAffectDimensions_AreValid()
    {
        var agent = DramaFixtures.Agent("becky", "wife", arousal: 0m);
        agent.Dims["affect.tension"] = 0m;
        agent.Dims["affect.thrill"] = 0m;

        Assert.Contains("cold to it", AffectMood.Sentence(agent), StringComparison.Ordinal);
    }

    [Fact]
    public void TwoDifferentStates_ReadAsTwoDifferentPeople()
    {
        var hot = DramaFixtures.Agent("becky", "wife", arousal: 78m);
        hot.Dims["affect.tension"] = 65m;
        hot.Dims["affect.thrill"] = 70m;

        var cold = DramaFixtures.Agent("becky", "wife", arousal: 8m);
        cold.Dims["affect.tension"] = 12m;
        cold.Dims["affect.thrill"] = 5m;

        Assert.NotEqual(AffectMood.Sentence(hot), AffectMood.Sentence(cold));
        Assert.Contains("turned on", AffectMood.Sentence(hot), StringComparison.Ordinal);
        Assert.Contains("cold to it", AffectMood.Sentence(cold), StringComparison.Ordinal);
    }
}
