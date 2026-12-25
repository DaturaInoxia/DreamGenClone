using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-554 (2026-12-25): pre-first-encounter pacing — two landed word beats (a landed flirt and a landed desire-spoken
/// beat) before the first act on a fresh pair, bypassed by crossed. D-556: the wife-unaware display variants require
/// the wife's inattention/intoxication state. D-555: the deliberate display family raises his drive (need.sexual /
/// drive.pursuit) so the display itself motivates his answer.
/// </summary>
public sealed class PreEncounterPacingContentTests
{
    private const string Wife = "becky";
    private const string Other = "dean";

    private const string UnawareClause =
        "agent(wife).disposition.attentiveness <= 35 or agent(wife).affect.intoxication >= 30";

    [Fact]
    public void TheTwoWordBeatsGateTheFormalOffers_AndEveryOneOnOneLadderAct_ButNotTheOutOfScopeBeats()
    {
        foreach (var id in new[] { "om.proposition", "wife.proposition", "om.touch" })
        {
            Assert.True(HasGate(Load(id)), id + " must carry the D-554 word-beat gate");
        }

        var gated = 0;
        var dir = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        foreach (var file in Directory.EnumerateFiles(dir, "act.*.md"))
        {
            var name = Path.GetFileNameWithoutExtension(file);
            var storylet = Load(name);
            var isLadder = storylet.Tags.Contains("ladder", StringComparer.Ordinal);
            var isGroup = name.StartsWith("act.group.", StringComparison.Ordinal);
            if (isLadder && !isGroup)
            {
                Assert.True(HasGate(storylet), name + " must carry the D-554 word-beat gate");
                gated++;
            }
            else
            {
                Assert.False(HasGate(storylet), name + " must not carry the D-554 word-beat gate");
            }
        }

        Assert.Equal(148, gated);
        foreach (var id in new[] { "fling.first-time", "affair.meets-again" })
        {
            Assert.False(HasGate(Load(id)), id + " is outside the D-554 gate (fling / history)");
        }
    }

    [Fact]
    public void TheGate_NeedsBothWordFacts_OrCrossed()
    {
        var expression = CelParser.Parse(Load("om.proposition").Preconditions);
        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["wife"] = Wife,
            ["other"] = Other,
        };

        Assert.False(Eligible(expression, bindings, []), "no word facts");
        Assert.False(Eligible(expression, bindings, [Courted()]), "a flirt alone is not enough");
        Assert.False(Eligible(expression, bindings, [DesireSpoken()]), "a desire-spoken beat alone is not enough");
        Assert.False(Eligible(expression, bindings, [WifeDesire()]), "her flirt alone is not enough");
        Assert.True(Eligible(expression, bindings, [Courted(), DesireSpoken()]), "his landed flirt + desire-spoken");
        Assert.True(Eligible(expression, bindings, [WifeDesire(), DesireSpoken()]), "her landed flirt + desire-spoken");
        Assert.True(Eligible(expression, bindings, [Crossed()]), "crossed bypasses the gate");
    }

    [Fact]
    public void TheWifeUnawareVariants_RequireHerInattentionOrIntoxication_AndTheDeliberateVariantsDoNot()
    {
        foreach (var id in new[] { "display.kneel.unaware", "display.bend.unaware", "display.upskirt.unaware" })
        {
            Assert.Contains(UnawareClause, Load(id).Preconditions, StringComparison.Ordinal);
        }

        foreach (var id in new[]
                 {
                     "display.kneel", "display.bend", "display.upskirt", "display.flash.pussy", "display.unaware",
                 })
        {
            Assert.DoesNotContain(UnawareClause, Load(id).Preconditions, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void TheDisplayFamily_RaisesHisDrive_SoTheDisplayMotivatesTheAnswer()
    {
        foreach (var id in new[]
                 {
                     "display.kneel", "display.flash.ass", "display.flash.pussy", "display.flash.tits",
                     "display.upskirt.showpussy",
                 })
        {
            var effects = Load(id).Effects;
            Assert.Contains("add(agent(other).need.sexual, 4)", effects);
            Assert.Contains("add(agent(other).drive.pursuit, 2)", effects);
        }

        Assert.Contains("add(agent(other).need.sexual, 2)", Load("facade.facade-display").Effects);
        Assert.Contains("add(agent(other).drive.pursuit, 1)", Load("facade.facade-display").Effects);
        foreach (var id in new[] { "wife.invites", "wife.performs-for-him" })
        {
            Assert.Contains("add(agent(other).need.sexual, 4)", Load(id).Effects);
            Assert.Contains("add(agent(other).drive.pursuit, 2)", Load(id).Effects);
        }

        Assert.Contains("add(agent(other2).need.sexual, 4)", Load("display.multi-viewer").Effects);
        Assert.Contains("add(agent(other2).drive.pursuit, 2)", Load("display.multi-viewer").Effects);
    }

    private static bool HasGate(Storylet storylet)
        => storylet.Preconditions.Contains("courted", StringComparison.Ordinal)
            && storylet.Preconditions.Contains("wife-desire-other", StringComparison.Ordinal)
            && storylet.Preconditions.Contains("desire-spoken", StringComparison.Ordinal)
            && storylet.Preconditions.Contains("crossed", StringComparison.Ordinal);

    private static bool Eligible(
        CelExpression expression,
        IReadOnlyDictionary<string, object> bindings,
        IReadOnlyList<(string Type, SortedDictionary<string, object> Args)> facts)
    {
        var view = new FakeCelState();
        view.SetPresence(Wife, "living-room");
        view.SetPresence(Other, "living-room");
        foreach (var (type, args) in facts)
        {
            view.AddFact(type, args, 100);
        }

        return CelEvaluator.Evaluate(expression, view, bindings) is true;
    }

    private static (string Type, SortedDictionary<string, object> Args) Courted()
        => ("courted", Args(("a", Other), ("b", Wife)));

    private static (string Type, SortedDictionary<string, object> Args) WifeDesire()
        => ("wife-desire-other", Args(("a", Wife), ("b", Other)));

    private static (string Type, SortedDictionary<string, object> Args) DesireSpoken()
        => ("desire-spoken", Args(("a", Wife), ("b", Other)));

    private static (string Type, SortedDictionary<string, object> Args) Crossed()
        => ("crossed", Args(("a", Wife), ("b", Other)));

    private static SortedDictionary<string, object> Args(params (string Key, object Value)[] pairs)
    {
        var args = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (key, value) in pairs)
        {
            args[key] = value;
        }

        return args;
    }

    private static Storylet Load(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
