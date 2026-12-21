using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-271/D-272 (2026-12-09): THE SITUATION MODEL on disk. These are pack-level proofs: the retired theme machinery is
/// gone, the acts are gated by the model's state instead of a theme ignition, and the transitions and arcs are wired as
/// the model says. They replace the old theme-slot suite, which tested a model the operator retired.
/// </summary>
public sealed class SituationModelTests
{
    [Fact]
    public void NoThemeSparksOrChainEntries_RemainInThePack()
    {
        var themeEntries = Storylets().Keys
            .Where(id => id.StartsWith("theme.", StringComparison.Ordinal))
            .ToList();

        Assert.Empty(themeEntries);
    }

    [Fact]
    public void NoActGatesOnAThemeIgnition_AndTheFlingIsHistoryGated()
    {
        foreach (var pair in Storylets())
        {
            Assert.DoesNotContain("theme-ignited", pair.Value.Preconditions);
        }

        // "The first time with this man" is the fling's history condition, not a theme.
        var approach = Storylets()["fling.approach"];
        Assert.Contains("not exists(fact('lovers-before'", approach.Preconditions, StringComparison.Ordinal);
        Assert.Contains("not exists(fact('desire-spoken'", approach.Preconditions, StringComparison.Ordinal);
    }

    [Fact]
    public void TheArcClosings_WaitForAnEncounter()
    {
        foreach (var pair in Storylets().Where(entry => entry.Key.StartsWith("closing.", StringComparison.Ordinal)))
        {
            Assert.Contains("intimacy-step", pair.Value.Preconditions, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void TheTransitions_AreNotShapeExclusive_AndTheFlingIsNeutral()
    {
        Assert.True(SituationShapes.IsTransitionAct("brief.slip-away"));
        Assert.True(SituationShapes.IsTransitionAct("publicfacade.slip-aside"));
        Assert.True(SituationShapes.IsTransitionAct("brief.return-composed"));
        Assert.True(SituationShapes.IsTransitionAct("publicfacade.composed-return"));
        Assert.False(SituationShapes.IsTransitionAct("display.kneel"));

        Assert.Null(SituationShapes.ExclusiveShapeOf("fling.first-time", ["theme:fling"]));
        Assert.Equal(SituationShape.Quick, SituationShapes.ExclusiveShapeOf("publicfacade.under-cover", []));
        Assert.Equal(SituationShape.Brief, SituationShapes.ExclusiveShapeOf("brief.slip-away", []));
        Assert.Equal(SituationShape.Extended, SituationShapes.ExclusiveShapeOf("affair.cover-story", []));
    }

    [Fact]
    public void TheThemesPointAtTheAffairArc_AndTheSanctionedOnesAtTheirOwn()
    {
        foreach (var bundle in Tendencies())
        {
            var recognizers = bundle.Payload.Recognizers;
            Assert.DoesNotContain("arc.discovery", recognizers);

            var sanctioned = bundle.EntryId is "tendency.stag-vixen" or "tendency.threesome-exclusion";
            Assert.Contains(sanctioned ? "arc.sanctioned" : "arc.affair", recognizers);
        }
    }

    [Fact]
    public void TheNonConsentingCuckold_IsHerAct_AndHisReactionIsTheCheck()
    {
        var act = Storylets()["cuckold.excludes-him"];

        // She starts it; he is present; the branch needs a crossing (or his knowledge) and it cannot repeat.
        Assert.Equal("wife", act.Initiator.Role);
        Assert.Contains("boundary-overridden", act.Preconditions, StringComparison.Ordinal);
        Assert.Contains("not exists(fact('cuckolded'", act.Preconditions, StringComparison.Ordinal);

        // His reaction is the check, and BOTH outcomes write the cuckolded fact - it is not an optional beat.
        var check = Assert.Single(act.Checks);
        Assert.Equal("husband", check.SubjectRole);
        Assert.Equal(2, check.Outcomes.Count);
        foreach (var outcome in check.Outcomes)
        {
            Assert.Contains(outcome.Effects, effect => effect.Contains("cuckolded", StringComparison.Ordinal));
        }

        // The endures branch must never read as his kink.
        var endures = Assert.Single(check.Outcomes, outcome => outcome.Id == "endures");
        Assert.Contains(endures.Contract.MustNot, clause => clause.Contains("enjoying it", StringComparison.Ordinal));
        var breaks = Assert.Single(check.Outcomes, outcome => outcome.Id == "breaks");
        Assert.Contains(breaks.Effects, effect => effect.Contains("confronted", StringComparison.Ordinal));
    }

    [Fact]
    public void TheBoundary_IsContested_NotAVeto()
    {
        var act = Storylets()["husband.boundary-assert"];

        // He tries; the wife's answer is the check; both outcomes exist and write their own fact.
        Assert.Equal("husband", act.Initiator.Role);
        var check = Assert.Single(act.Checks);
        Assert.Equal("wife", check.SubjectRole);
        Assert.Contains(check.Outcomes, outcome => outcome.Id == "overridden");
        Assert.Contains(check.Outcomes, outcome => outcome.Id == "held");
        Assert.Contains(
            check.Outcomes,
            outcome => outcome.Effects.Any(effect => effect.Contains("boundary-overridden", StringComparison.Ordinal)));
        Assert.Contains(
            check.Outcomes,
            outcome => outcome.Effects.Any(effect => effect.Contains("boundary-held", StringComparison.Ordinal)));
    }

    private static SortedDictionary<string, Storylet> Storylets()
    {
        var storylets = new SortedDictionary<string, Storylet>(StringComparer.Ordinal);
        foreach (var entry in LoadPack())
        {
            if (entry.Kind == CatalogKinds.Storylet && entry.Payload is Storylet payload)
            {
                storylets[entry.EntryId] = payload;
            }
        }

        return storylets;
    }

    private static IReadOnlyList<(string EntryId, TendencyBundle Payload)> Tendencies()
    {
        var bundles = new List<(string, TendencyBundle)>();
        foreach (var entry in LoadPack())
        {
            if (entry.Kind == CatalogKinds.TendencyBundle && entry.Payload is TendencyBundle payload)
            {
                bundles.Add((entry.EntryId, payload));
            }
        }

        return bundles;
    }

    private static IReadOnlyList<CatalogEntryPayload> LoadPack()
    {
        var packDir = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        var entries = new List<CatalogEntryPayload>();
        foreach (var file in Directory.EnumerateFiles(packDir, "*.md", SearchOption.AllDirectories)
                     .Order(StringComparer.Ordinal))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            entries.Add(new CatalogEntryPayload(entry.Kind, entry.EntryId, entry.SourceJson, payload));
        }

        return entries;
    }
}
