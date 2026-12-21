using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-260 (2026-12-08, operator ruling): THE DISPLAY'S EASE. The display is the invitation, and its effect is to make the
/// situations of the night (the brief, the facade, the private room) MORE LIKELY - never a forced route. The engine has
/// no "make this scene kind" switch, so the ease is exactly the state the existing formulas read:
/// <list type="bullet">
/// <item>her <c>affect.thrill</c> - the wife half of the <c>exhibitionism</c>, <c>public-facade</c> and
/// <c>brief-disappearance</c> sparks, so the display raises the next beats' ignition of those situations;</item>
/// <item>his <c>affect.arousal</c> and the pair's <c>dyad(wife, other).attraction</c> - his own appetite and the pull the
/// private-room / brief / approach beats price (<c>world.commit.a-private-room</c> gates on attraction, <c>om.touch</c>'s
/// reaction reads it).</item>
/// </list>
/// Nothing here routes a beat: the display only moves the same state the manager already reads, and every situation beat
/// remains a draw. The pack is read from disk, so a hand edit that drops the ease fails this class.
/// </summary>
public sealed class DisplayEaseTests
{
    private static readonly string[] Acts =
    [
        "display.bend",
        "display.bend.daring",
        "display.bend.unaware",
        "display.down-blouse",
        "display.flash.ass",
        "display.flash.pussy",
        "display.flash.tits",
        "display.kneel",
        "display.kneel.daring",
        "display.kneel.unaware",
        "display.knows-she-does-not",
        "display.pretends",
        "display.reach-up",
        "display.self-touch",
        "display.unaware",
        "display.upskirt",
        "display.upskirt.daring",
        "display.upskirt.showpussy",
        "display.upskirt.unaware",
    ];

    [Fact]
    public void EveryDisplayAct_CarriesTheEase_ThrillInterestAndThePairsAttraction()
    {
        var storylets = Storylets();
        Assert.Equal(Acts.Length, storylets.Count);

        foreach (var act in Acts)
        {
            var payload = storylets[act];

            // Her thrill is the situation-theme fuel; the display raises it more than the bare minimum the act used to.
            Assert.Contains(
                payload.Effects,
                effect => effect.Contains("add(agent(wife).affect.thrill, 5)", StringComparison.Ordinal));

            // His interest is his own appetite, named on him...
            Assert.Contains(
                payload.Effects,
                effect => effect.Contains("add(agent(other).affect.arousal, 4)", StringComparison.Ordinal));

            // ...and the pair's attraction - the number the private-room commit gates on and the touch reaction reads.
            Assert.Contains(
                payload.Effects,
                effect => effect.Contains("add(dyad(wife, other).attraction, 2)", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void TheDisplayEffects_RaiseTheSituationSparks_NeverForceThem()
    {
        // The two readings a display changes in the spark formulas: her thrill and (for the husband's half) nothing -
        // the husband is the same inattentive man. The three situation families' wife halves all read thrill.
        var before = View(thrill: 60m);
        var after = View(thrill: 62m);
        var bindings = Bindings();

        var families = new[] { "exhibitionism", "public-facade", "brief-disappearance" };
        foreach (var family in families)
        {
            var formula = SparkFormulas.For(family);
            var coldWife = formula.WifeScore(before, bindings);
            var warmWife = formula.WifeScore(after, bindings);
            Assert.True(warmWife > coldWife, $"{family}: the display's thrill must raise the wife half ({coldWife} -> {warmWife})");

            // A nudge, not a route: the probability rises and stays below the ceiling - the ignition still rolls.
            var cold = ThemeIgnition.Probability(coldWife, formula.HusbandScore(before, bindings), 0m);
            var warm = ThemeIgnition.Probability(warmWife, formula.HusbandScore(after, bindings), 0m);
            Assert.True(warm > cold, $"{family}: p must rise with the display ({cold} -> {warm})");
            Assert.True(warm < ThemeIgnition.SparkProbabilityCeiling, $"{family}: the display must not force the ignition");
        }

        // A family whose wife half does not read thrill is unmoved: the ease is the situation themes', not a global buff.
        var affair = SparkFormulas.For("affair");
        Assert.Equal(
            affair.WifeScore(before, bindings),
            affair.WifeScore(after, bindings));
    }

    [Fact]
    public void ThePrivateRoomsGate_IsTheAttractionTheDisplayRaises()
    {
        // `world.commit.a-private-room` is the engine's private-room beat, and its gate is `dyad(wife, other).attraction`.
        // The display's +2 is the only writer that can push the pair over it without an act; below the line the beat is
        // simply not eligible, which is the "more likely, never forced" shape.
        var payload = AllStorylets()["world.commit.a-private-room"];
        Assert.Contains("dyad(wife, other).attraction >= 55", payload.Preconditions, StringComparison.Ordinal);

        var expr = CelParser.Parse("dyad(wife, other).attraction >= 55");
        var below = View(thrill: 60m);
        below.SetDyadDimension("becky", "dean", "attraction", 53m);
        var above = View(thrill: 60m);
        above.SetDyadDimension("becky", "dean", "attraction", 55m);

        Assert.False((bool)CelEvaluator.Evaluate(expr, below, Bindings()));
        Assert.True((bool)CelEvaluator.Evaluate(expr, above, Bindings()));
    }

    private static FakeCelState View(decimal thrill)
    {
        var view = new FakeCelState();
        view.SetPresence("becky", "living-room");
        view.SetPresence("dean", "living-room");
        view.SetPresence("ken", "living-room");
        view.SetAgentDimension("becky", "affect.arousal", 80m);
        view.SetAgentDimension("becky", "affect.thrill", thrill);
        view.SetAgentDimension("becky", "disposition.exhibitionism", 40m);
        view.SetAgentDimension("becky", "disposition.selfRegard", 50m);
        view.SetAgentDimension("becky", "disposition.boundaryFirmness", 40m);
        view.SetAgentDimension("becky", "disposition.riskTolerance", 50m);
        view.SetAgentDimension("becky", "disposition.manipulativeness", 50m);
        view.SetAgentDimension("becky", "need.sexual", 50m);
        view.SetAgentDimension("ken", "disposition.attentiveness", 20m);
        view.SetDyadDimension("becky", "dean", "attraction", 60m);
        // The situation formulas that read the pair's cover/window (a FakeCelState throws on a missing key).
        view.SetDyadDimension("becky", "dean", "concealment", 40m);
        view.SetDyadDimension("becky", "dean", "opportunity", 50m);
        return view;
    }

    private static SortedDictionary<string, object> Bindings()
        => new(StringComparer.Ordinal)
        {
            ["wife"] = "becky",
            ["other"] = "dean",
            ["husband"] = "ken",
        };

    private static SortedDictionary<string, Storylet> AllStorylets()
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

    private static SortedDictionary<string, Storylet> Storylets()
    {
        var storylets = new SortedDictionary<string, Storylet>(StringComparer.Ordinal);
        foreach (var pair in AllStorylets())
        {
            if (pair.Key.StartsWith("display.", StringComparison.Ordinal))
            {
                storylets[pair.Key] = pair.Value;
            }
        }

        return storylets;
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
