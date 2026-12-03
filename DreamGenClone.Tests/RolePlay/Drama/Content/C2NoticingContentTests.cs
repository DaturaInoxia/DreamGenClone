using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// C2 (F-003 routes 1–2, operator ruling 2026-11-29): the husband's NOTICING is decided by his ability to notice, not by
/// his desire, and a miss renders the explain-away instead of a flat null.
/// <para>
/// The measured defect (F-003 Point 2): <c>husband.watchful</c>'s check propensity was
/// <c>clamp(agent(husband).sex.libido / 100, 0, 1)</c>, and every printed session pins his libido near 20 with
/// <c>sexself.low-libido</c>, so an oblivious husband and an observer resolved the SAME noticing (B2's red baseline:
/// 0.2000 vs 0.2000, the same draw, the same <c>falls-flat</c>). The awareness model names the gate
/// (AWARENESS-PROFILES-FIT §3.4/§4.2): <c>perceptiveness</c> AND <c>attentiveness</c>, "both gate the draw" — a
/// single-dimension read would only move the blind spot.
/// </para>
/// </summary>
public sealed class C2NoticingContentTests
{
    /// <summary>The husband's noticing beat now reads BOTH awareness dimensions, and no longer reads desire.</summary>
    [Fact]
    public void HusbandWatchful_ReadsPerceptivenessAndAttentiveness_NotLibido()
    {
        var propensity = Propensity("husband.watchful");

        Assert.Contains("disposition.perceptiveness", propensity, StringComparison.Ordinal);
        Assert.Contains("disposition.attentiveness", propensity, StringComparison.Ordinal);
        Assert.DoesNotContain("sex.libido", propensity, StringComparison.Ordinal);
    }

    /// <summary>
    /// The rule replaces ONE term: the event's other legacy predictor stays. <c>husband.games</c> also read impulse control,
    /// and it still does — dropping it would trade one single-dimension read for another.
    /// </summary>
    [Fact]
    public void HusbandGames_KeepsItsEventsOtherPredictor_WhileGainingTheAwarenessPair()
    {
        var propensity = Propensity("husband.games");

        Assert.Contains("disposition.perceptiveness", propensity, StringComparison.Ordinal);
        Assert.Contains("disposition.attentiveness", propensity, StringComparison.Ordinal);
        Assert.Contains("disposition.impulseControl", propensity, StringComparison.Ordinal);
        Assert.DoesNotContain("sex.libido", propensity, StringComparison.Ordinal);
    }

    /// <summary>
    /// The misses that the new propensity can still produce must RENDER, not go blank: a missed perception explains itself
    /// away (prose methodology L045: oblivious is a perception filter, not a null), instead of contracting "the moment
    /// passes unremarked".
    /// </summary>
    [Fact]
    public void AHusbandsMissedPerception_ContractsTheExplainAway_NotAFlatNull()
    {
        foreach (var entryId in new[] { "husband.watchful", "husband.games", "husband.socialize", "husband.drink" })
        {
            var fallsFlat = FallsFlatMustInclude(entryId);
            Assert.Contains("explains it away", fallsFlat, StringComparison.Ordinal);
            Assert.DoesNotContain("passes unremarked", fallsFlat, StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// A CONCEALMENT's failed perception is a different sentence: the concealment HOLDS (she hid it), and no explain-away
    /// is written for her — the clause is scoped to the husband's beats, not to every perception check.
    /// </summary>
    [Fact]
    public void AConcealmentsFailedPerception_KeepsTheConcealmentSentence()
    {
        var fallsFlat = FallsFlatMustInclude("wife.conceal");

        Assert.Contains("the concealment holds", fallsFlat, StringComparison.Ordinal);
        Assert.DoesNotContain("explains it away", fallsFlat, StringComparison.Ordinal);
    }

    private static string Propensity(string entryId)
    {
        var storylet = LoadStorylet(entryId);
        var check = Assert.Single(storylet.Checks);
        Assert.Equal(OutcomeClass.Perception, check.Class);
        return check.Propensity;
    }

    private static string FallsFlatMustInclude(string entryId)
    {
        var storylet = LoadStorylet(entryId);
        var check = Assert.Single(storylet.Checks);
        var fallsFlat = Assert.Single(check.Outcomes, outcome => string.Equals(outcome.Id, "falls-flat", StringComparison.Ordinal));
        return string.Join(" ", fallsFlat.Contract.MustInclude);
    }

    private static Storylet LoadStorylet(string entryId)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", entryId + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
