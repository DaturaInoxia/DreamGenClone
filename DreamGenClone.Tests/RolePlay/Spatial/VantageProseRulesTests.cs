using DreamGenClone.Domain.RolePlay.Spatial;

namespace DreamGenClone.Tests.RolePlay.Spatial;

/// <summary>
/// The shared prose vocabulary (B-169 FR-7 rules 5–7). It is deliberately a small closed list: the image contract and
/// the sheet validator must agree, and a term that only one surface knows is how off-frame leaks back in.
/// </summary>
public sealed class VantageProseRulesTests
{
    [Theory]
    [InlineData("The deck faces north.", "north")]
    [InlineData("A northeast corner.", "northeast")]
    [InlineData("The northern wall.", "northern")]
    [InlineData("Sun from the south-west.", "south")]
    public void CompassTermsAreDetected(string text, string expected)
    {
        var terms = VantageProseRules.CompassTermsIn(text);
        Assert.Contains(terms, term => term.Contains(expected, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void CompassTermsInPlainProse_AreNotInvented()
    {
        Assert.Empty(VantageProseRules.CompassTermsIn("The bay window takes the right wall, thin curtains half drawn."));
    }

    [Theory]
    [InlineData("A man stands on the deck.", "man")]
    [InlineData("The observer watches from the trees.", "observer")]
    [InlineData("She is in the room.", "she")]
    [InlineData("People in the yard.", "people")]
    public void PositivePeopleTermsAreDetected(string text, string expected)
    {
        Assert.Contains(VantageProseRules.PeopleTermsIn(text), term => string.Equals(term, expected, StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("Wide angle, natural colour, no people.")]
    [InlineData("An empty room, without people, lit by one bulb.")]
    [InlineData("Nobody is in frame.")]
    [InlineData("The trailer is empty of people.")]
    public void TheStandardNegatedPeopleClauseIsNotAPeopleTerm(string text)
    {
        Assert.Empty(VantageProseRules.PeopleTermsIn(text));
    }

    [Fact]
    public void OffFrameNamesAreWholeWordMatches()
    {
        Assert.True(VantageProseRules.ContainsName("the couch under the window", "couch"));
        Assert.False(VantageProseRules.ContainsName("couching the sentence", "couch"));
        Assert.False(VantageProseRules.ContainsName("the television", "TV"));
        Assert.True(VantageProseRules.ContainsName("the TV on the left wall", "TV"));
    }

    [Fact]
    public void OffFrameNames_AreReturnedDistinct()
    {
        var hits = VantageProseRules.OffFrameNamesIn("the couch and the couch again", ["couch", "TV"]);
        Assert.Equal(["couch"], hits);
    }
}
