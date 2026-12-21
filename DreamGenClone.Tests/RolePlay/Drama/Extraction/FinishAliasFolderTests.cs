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

        var fold = FinishAliasFolder.Fold(facts, stepPlansFinish: true, plannedFinisher: Other);

        // The plan's HIS finish is the event. The extracted copy is superseded; a same-finisher alias folds; the wife's
        // release is a DIFFERENT finisher and is KEPT as its own record (ruling A, 2026-12-06).
        Assert.Empty(fold.Facts.Where(fact => fact.FactTypeId == FinishAliasFolder.FinishFactType));
        var superseded = Assert.Single(fold.Superseded);
        Assert.Contains(FinishAliasFolder.SupersededByPlanCode, superseded.Reason, StringComparison.Ordinal);
        var folded = Assert.Single(fold.Folded);
        Assert.Equal("encounter-completed", folded.AliasFactTypeId);
        Assert.Contains(fold.Facts, fact => fact.FactTypeId == "wife-orgasm");
        Assert.Contains(fold.Facts, fact => fact.FactTypeId == "husband-attentive");
        var kept = Assert.Single(fold.Kept!);
        Assert.Equal("wife-orgasm", kept.AliasFactTypeId);
        Assert.Equal(2, fold.Facts.Count);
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
    public void AnAliasWithNoFinishToFoldInto_IsKeptAsTheRecord()
    {
        // Ruling A (2026-12-06): the release the page shows is RECORDED even when no finish of the same finisher exists.
        // Inventing place/act for it is still wrong, so the alias commits as its own non-terminal fact.
        var facts = new List<ExtractedFact>
        {
            Fact("wife-orgasm", Wife, ("a", Wife), ("b", Other)),
            Fact("sexual-release", Wife, ("a", Wife), ("b", Other)),
        };

        var fold = FinishAliasFolder.Fold(facts, stepPlansFinish: false);

        Assert.Equal(2, fold.Facts.Count);
        Assert.Empty(fold.Folded);
        Assert.NotNull(fold.Kept);
        Assert.Equal(2, fold.Kept!.Count);
        Assert.All(fold.Kept, kept => Assert.Contains(
            FinishAliasFolder.AliasWithoutFinishCode,
            kept.Detail,
            StringComparison.Ordinal));
    }

    [Fact]
    public void TheLegacyTypes_FoldOnlyIntoAFinishOfTheSameFinisher_AndADifferentFinisherIsKept()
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

        // No planned finish: the HIS aliases fold into the HIS finish; the wife's release has no her-finish and is KEPT
        // as the record (ruling A, 2026-12-06).
        var noPlan = FinishAliasFolder.Fold(facts, stepPlansFinish: false);
        Assert.Contains(noPlan.Facts, fact => fact.FactTypeId == "wife-orgasm");
        Assert.DoesNotContain(noPlan.Facts, fact => fact.FactTypeId is "orgasm" or "sexual-release" or "cum-on-face" or "encounter-completed");

        // A planned HIS finish: the same finisher's aliases fold; the wife's release is a different finisher and is KEPT.
        var planned = FinishAliasFolder.Fold(facts, stepPlansFinish: true, plannedFinisher: Other);
        Assert.Contains(planned.Facts, fact => fact.FactTypeId == "wife-orgasm");
        Assert.DoesNotContain(planned.Facts, fact => fact.FactTypeId is "orgasm" or "sexual-release" or "cum-on-face" or "encounter-completed");
        Assert.True(
            planned.Facts.Count(fact => fact.FactTypeId == FinishAliasFolder.FinishFactType) <= 1,
            "at most one finish fact per event");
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
