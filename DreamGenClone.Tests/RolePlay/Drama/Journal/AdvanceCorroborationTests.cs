using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Journal;

namespace DreamGenClone.Tests.RolePlay.Drama.Journal;

/// <summary>
/// B9 (2026-11-28, session 4b579265): the audit's beat 7 recorded <c>advance-refused</c> on a beat whose only intimate moment
/// was their palms pressing while she celebrated a shot - no advance, no refusal - and every arc then read a rebuff that never
/// happened. The fold drops the plan fact unless the prose stages an attempt.
/// </summary>
public sealed class AdvanceCorroborationTests
{
    [Fact]
    public void ARefusalWithNoAdvanceOnThePage_IsDroppedAndNamed()
    {
        var refused = Refused("becky");

        var result = AdvanceCorroboration.Fold([refused], []);

        Assert.Empty(result.Facts);
        Assert.Single(result.Dropped);
        var deviation = Assert.Single(result.Deviations);
        Assert.Contains(AdvanceCorroboration.Code, deviation.Evidence, StringComparison.Ordinal);
        Assert.Contains("no advance", deviation.Evidence, StringComparison.Ordinal);
    }

    [Fact]
    public void ARefusalAfterARealAttempt_Survives()
    {
        var refused = Refused("becky");
        var attempt = Fact("becky", "intimacy-attempt", ("a", "becky"), ("b", "dean"));

        var result = AdvanceCorroboration.Fold([refused, attempt], []);

        Assert.Contains(result.Facts, fact => fact.FactTypeId == AdvanceCorroboration.RefusedFactType);
        Assert.Empty(result.Dropped);
        Assert.Empty(result.Deviations);
    }

    [Fact]
    public void AnAttemptByAnotherCharacter_DoesNotCorroborateThisRefusal()
    {
        // The refusal names Becky; the page staged Dean's approach. That is not the refused advance.
        var refused = Refused("becky");
        var attempt = Fact("dean", "intimacy-attempt", ("a", "dean"), ("b", "becky"));

        var result = AdvanceCorroboration.Fold([refused, attempt], []);

        Assert.DoesNotContain(result.Facts, fact => fact.FactTypeId == AdvanceCorroboration.RefusedFactType);
        Assert.Single(result.Dropped);
    }

    private static ExtractedFact Fact(string agentId, string factTypeId, params (string Key, string Value)[] args)
    {
        var values = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var pair in args)
        {
            values[pair.Key] = pair.Value;
        }

        return new ExtractedFact(agentId, factTypeId, FactProvenance.Prose, "Private", null, values, 0.8m, "the page");
    }

    private static ExtractedFact Refused(string agentId)
        => Fact(
            agentId,
            AdvanceCorroboration.RefusedFactType,
            ("a", agentId),
            ("b", "dean"),
            ("beat", "agenda:look-after-self"));
}
