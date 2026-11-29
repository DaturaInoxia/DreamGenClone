using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Journal;

namespace DreamGenClone.Tests.RolePlay.Drama.Journal;

/// <summary>
/// D-063 Q3 (2026-11-26): when she chooses secrecy the state says so, so discovery risk is computable. The operator's answer was
/// "write it at commit"; the fact is a pair-level `secret-meeting` rather than `concealed`, because `concealed` hides ONE agent
/// from the room and would make her unsighted to her own husband.
/// </summary>
public sealed class SecretMeetingTests
{
    [Fact]
    public void ASecretChoice_CommitsTheMeeting()
    {
        var decided = Fact("becky", "decided", ("a", "dean"), ("b", "becky"), ("answer", "agreed"), ("mode", "secret"), ("place", "the guest room"));

        var added = SecretMeeting.Fold([decided], []);

        var meeting = Assert.Single(added);
        Assert.Equal(SecretMeeting.FactType, meeting.FactTypeId);
        Assert.Equal("becky", meeting.Args["a"]);
        Assert.Equal("dean", meeting.Args["b"]);
        Assert.Equal("the guest room", meeting.Args["place"]);
    }

    [Theory]
    [InlineData("facade")]
    [InlineData("permitted")]
    [InlineData("refuse")]
    [InlineData("test-him")]
    [InlineData("include")]
    public void EveryOtherMode_CommitsNothing(string mode)
    {
        var decided = Fact("becky", "decided", ("a", "dean"), ("b", "becky"), ("answer", "agreed"), ("mode", mode));

        Assert.Empty(SecretMeeting.Fold([decided], []));
    }

    [Fact]
    public void AMeetingAlreadyCommited_IsNotDuplicated()
    {
        var decided = Fact("becky", "decided", ("a", "dean"), ("b", "becky"), ("answer", "agreed"), ("mode", "secret"));
        var existing = DramaFixtures.MakeFact("m1", SecretMeeting.FactType, 10, ("a", "becky"), ("b", "dean"));

        Assert.Empty(SecretMeeting.Fold([decided], [existing]));
    }

    private static ExtractedFact Fact(string agentId, string factTypeId, params (string Key, string Value)[] args)
    {
        var values = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var pair in args)
        {
            values[pair.Key] = pair.Value;
        }

        return new ExtractedFact(agentId, factTypeId, FactProvenance.Prose, "Private", null, values, 0.9m, "the page");
    }
}
