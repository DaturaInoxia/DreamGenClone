using DreamGenClone.Domain.RolePlay.Drama.Journal;

namespace DreamGenClone.Tests.RolePlay.Drama.Journal;

/// <summary>
/// A4 (2026-11-26, night <c>9f025383</c>): the engine-added clauses are the ones the engine can confirm for itself, and they are
/// recognised by their wording. This test pins that wording to the builders' real output, so a reworded clause fails loudly here
/// instead of quietly losing its corroboration.
/// </summary>
public sealed class EngineClausesTests
{
    [Theory]
    [InlineData("State whether it landed: if the person it is aimed at does not look, was turned away, or was not there to see it, the page says so plainly and does NOT say he saw it.")]
    [InlineData("Ken comes into this scene during the beat: show the approach and the moment of entering.")]
    [InlineData("Ken comes into this room from elsewhere in the house during the beat: show the walk and the moment of stepping in.")]
    [InlineData("IN THE FIRST TWO SENTENCES, before the bags or the party are mentioned: one of them says the line.")]
    [InlineData("The intention that Becky declared last beat is NOT discharged in this one: show it being abandoned on the page.")]
    public void AnEngineClause_IsRecognised(string clause) => Assert.True(EngineClauses.IsEngineAdded(clause));

    [Theory]
    [InlineData("Hands on bare skin, and the map he makes of it")]
    [InlineData("He puts ONE demand to her from the fixed set")]
    [InlineData("She kneels near him and the line of her top or her skirt changes as she does")]
    [InlineData("")]
    public void AnAuthoredClause_IsNot(string clause) => Assert.False(EngineClauses.IsEngineAdded(clause));

    [Fact]
    public void TheKnownOpenings_AreNotAccidentallyBroad()
    {
        // A one-word opening would classify half the pack as engine-written; every opening has to be a phrase.
        Assert.All(
            EngineClauses.KnownOpenings,
            opening => Assert.True(opening.Split(' ').Length >= 3, $"opening '{opening}' is too short to identify a clause"));
    }
}
