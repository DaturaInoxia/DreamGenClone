using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// Slice 1 (2026-12-15): the display is the wife's seduction of the OTHER MAN. The husband is optional for sixteen rows
/// and required only by the three explicit knowledge situations. The old D-115 sightline (a display ineligible while
/// he is in the room and watching) is withdrawn: the witness seam now resolves what he sees and how he responds.
/// </summary>
public sealed class DisplaySightlineTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";

    private static readonly string[] KnowledgeRows =
    [
        "display.pretends",
        "display.knows-she-does-not",
        "display.unaware",
    ];

    private static readonly string[] OptionalRows =
    [
        "display.bend", "display.bend.daring", "display.bend.unaware", "display.down-blouse",
        "display.flash.ass", "display.flash.pussy", "display.flash.tits", "display.kneel",
        "display.kneel.daring", "display.kneel.unaware", "display.reach-up", "display.self-touch",
        "display.upskirt", "display.upskirt.daring", "display.upskirt.showpussy", "display.upskirt.unaware",
    ];

    [Fact]
    public void TheSixteenOptionalRowsHaveNoHusbandRoleOrPresence_OnlyTheThreeKnowledgeRowsDo()
    {
        foreach (var id in OptionalRows)
        {
            var storylet = Load(id);
            Assert.DoesNotContain(storylet.Roles, role => role.Name == "husband");
            Assert.DoesNotContain("present(husband)", storylet.Preconditions, StringComparison.Ordinal);
        }

        foreach (var id in KnowledgeRows)
        {
            var storylet = Load(id);
            Assert.Contains(storylet.Roles, role => role.Name == "husband");
            Assert.Contains("present(husband)", storylet.Preconditions, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void AnEntryDisplay_IsEligibleWithTheHusbandAbsent_AndStillEligibleWhenHeIsNearby()
    {
        Assert.True(Eligible("display.reach-up", State(husbandPresent: false)));
        Assert.True(Eligible("display.kneel", State(husbandPresent: false)));
        Assert.True(Eligible("display.kneel", State(husbandPresent: true)));
    }

    [Fact]
    public void AnUnawareKnowledgeRow_NeedsTheHusbandPresent_ButNoSightlineBlindnessClause()
    {
        Assert.False(Eligible("display.unaware", State(husbandPresent: false), priorPlain: true));
        Assert.True(Eligible("display.unaware", State(husbandPresent: true), priorPlain: true));
    }

    private static bool Eligible(string id, FakeCelState state, bool priorPlain = false)
    {
        if (priorPlain)
        {
            state.AddFact(
                "displayed",
                Args(("a", Wife), ("b", Other), ("deniability", "plain"), ("what", "bend")),
                clockMinute: 10);
        }

        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["wife"] = Wife,
            ["other"] = Other,
        };
        if (state.HasAgent(Husband))
        {
            bindings["husband"] = Husband;
        }

        return CelEvaluator.Evaluate(CelParser.Parse(Load(id).Preconditions), state, bindings) is true;
    }

    private static FakeCelState State(bool husbandPresent)
    {
        var state = new FakeCelState();
        state.SetPresence(Wife, DramaFixtures.LivingRoom);
        state.SetPresence(Other, DramaFixtures.LivingRoom);
        state.SetAgentDimension(Husband, "disposition.attentiveness", 20m);
        if (husbandPresent)
        {
            state.SetPresence(Husband, DramaFixtures.LivingRoom);
        }
        else
        {
            // The husband exists in the cast but is off stage; the three knowledge rows still read his dimensions in
            // their precondition, so the fixture must supply them. `present(husband)` is the part that is false.
            state.AddAgent(Husband);
        }

        state.SetLocationPrivacy(Wife, 40m);
        state.SetDyadDimension(Wife, Other, "concealment", 40m);
        state.SetAgentDimension(Wife, "disposition.exhibitionism", 80m);
        state.SetAgentDimension(Wife, "affect.thrill", 60m);
        return state;
    }

    private static Storylet Load(string id)
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(directory, id + ".md")));
        return Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }

    private static SortedDictionary<string, object> Args(params (string Key, object Value)[] args)
    {
        var values = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (key, value) in args)
        {
            values[key] = value;
        }

        return values;
    }
}
