using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Journal;

namespace DreamGenClone.Tests.RolePlay.Drama.Extraction;

/// <summary>
/// S1b (FINISH-SYSTEM-DESIGN decision 8 / §D.4): the legacy event types are extractor ALIASES. One release commits one
/// fact: the alias never survives the fold, a finish beat's planned fact wins over an extracted one (deterministically,
/// not by ordering), and <c>cum-on-face</c> contributes its place with its direction reversed because its own <c>a</c> is
/// the RECIPIENT.
/// <para>
/// The measured failure this fixes: the S1 renders committed extracted finishes with invented args alongside the legacy
/// types — the double record the design predicted.
/// </para>
/// </summary>
public sealed class FinishAliasFolderTests
{
    private const string Wife = "becky";
    private const string Other = "dean";

    [Fact]
    public void AFinishBeat_KeepsOnlyThePlannedFinish_AndSupersedesTheExtractedOne()
    {
        var facts = new List<ExtractedFact>
        {
            Fact(FinishAliasFolder.FinishFactType, Other, ("a", Other), ("b", Wife), ("place", "inside her"), ("act", "intercourse")),
            Fact("wife-orgasm", Wife, ("a", Wife), ("b", Other)),
            Fact("encounter-completed", Other, ("a", Other), ("b", Wife)),
            Fact("husband-attentive", Wife, ("a", Wife)),
        };

        var fold = FinishAliasFolder.Fold(facts, stepPlansFinish: true);

        // The plan's finish is the event. The extracted one is not committed (a journaled deviation) and no alias is.
        Assert.Empty(fold.Facts.Where(fact => fact.FactTypeId == FinishAliasFolder.FinishFactType));
        Assert.Equal(2, fold.Folded.Count);
        Assert.Equal(2, fold.Folded.Count(folded => FinishAliasFolder.AliasFactTypes.Contains(folded.AliasFactTypeId)));
        var superseded = Assert.Single(fold.Superseded);
        Assert.Contains(FinishAliasFolder.SupersededByPlanCode, superseded.Reason, StringComparison.Ordinal);

        // Everything that is not an event fact still survives, in input order.
        var survivor = Assert.Single(fold.Facts);
        Assert.Equal("husband-attentive", survivor.FactTypeId);
    }

    [Fact]
    public void CumOnFace_FoldsItsPlaceIntoTheFinish_WithTheDirectionReversed()
    {
        // `cum-on-face(a=becky, b=dean)` says the FINISH landed on Becky: its `a` is the recipient, so the finish must be
        // a=dean (the finisher), b=becky.
        var facts = new List<ExtractedFact>
        {
            Fact(FinishAliasFolder.FinishFactType, Other, ("a", Other), ("b", Wife), ("place", "On Stomach"), ("act", "manual")),
            Fact("cum-on-face", Wife, ("a", Wife), ("b", Other)),
        };

        var fold = FinishAliasFolder.Fold(facts, stepPlansFinish: false);

        var finish = Assert.Single(fold.Facts);
        Assert.Equal(FinishAliasFolder.FinishFactType, finish.FactTypeId);
        Assert.Equal(FinishAliasFolder.CumOnFacePlace, finish.Args["place"]);
        Assert.Equal(Other, finish.Args["a"]);
        Assert.Equal(Wife, finish.Args["b"]);

        var folded = Assert.Single(fold.Folded);
        Assert.Equal("cum-on-face", folded.AliasFactTypeId);
        Assert.Contains("On Face", folded.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void AnAliasWithNoFinishToFoldInto_IsDropped_AndJournalsItsCode()
    {
        // Inventing place/act for an alias is the defect the S1 render exposed (`place=inside her`, `act=intercourse`), so
        // the alias is not committed and a reason is recorded instead.
        var facts = new List<ExtractedFact>
        {
            Fact("wife-orgasm", Wife, ("a", Wife), ("b", Other)),
            Fact("sexual-release", Wife, ("a", Wife), ("b", Other)),
        };

        var fold = FinishAliasFolder.Fold(facts, stepPlansFinish: false);

        Assert.Empty(fold.Facts);
        Assert.Equal(2, fold.Folded.Count);
        Assert.All(fold.Folded, folded => Assert.Contains(
            FinishAliasFolder.AliasWithoutFinishCode,
            folded.Detail,
            StringComparison.Ordinal));
    }

    [Fact]
    public void TheLegacyTypes_NeverSurviveAnyFold()
    {
        var facts = new List<ExtractedFact>
        {
            Fact("orgasm", Other, ("a", Other), ("b", Wife)),
            Fact("sexual-release", Other, ("a", Other), ("b", Wife)),
            Fact(FinishAliasFolder.FinishFactType, Other, ("a", Other), ("b", Wife), ("place", "Pull-out"), ("act", "penetrative")),
            Fact("wife-orgasm", Wife, ("a", Wife), ("b", Other)),
            Fact("cum-on-face", Wife, ("a", Wife), ("b", Other)),
            Fact("encounter-completed", Other, ("a", Other), ("b", Wife)),
        };

        foreach (var stepPlansFinish in new[] { false, true })
        {
            var fold = FinishAliasFolder.Fold(facts, stepPlansFinish);
            Assert.DoesNotContain(fold.Facts, fact => FinishAliasFolder.AliasFactTypes.Contains(fact.FactTypeId));
            Assert.True(
                fold.Facts.Count(fact => fact.FactTypeId == FinishAliasFolder.FinishFactType) <= 1,
                "at most one finish fact per event");
        }
    }

    private static ExtractedFact Fact(string factTypeId, string agentId, params (string Key, string Value)[] args)
    {
        var sorted = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var pair in args)
        {
            sorted[pair.Key] = pair.Value;
        }

        return new ExtractedFact(
            agentId,
            factTypeId,
            FactProvenance.Prose,
            FactChannels.Public,
            null,
            sorted,
            0.8m,
            "the prose showed it");
    }
}
