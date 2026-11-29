using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-115 (2026-11-27, operator ruling): THE HUSBAND MAY BE THERE, BUT MUST NOT SEE IT. Every `display.*` act used to carry a bare
/// `present(husband)` conjunct, which forced the husband into the scene and forbade the "under his nose" case where he is
/// elsewhere in the house. The conjunct is now `(not present(husband) or not sees(husband, wife))`, so a display is legal when he
/// is elsewhere and illegal when he is in the room and watching.
/// <para>
/// <b>A finding this test records rather than hides:</b> `sees` is implemented as `Together` - same location, no observability or
/// concealment reading - so "present but blind to it" is not distinguishable from "present and watching" today. The operator's
/// case 2 therefore reduces to case 1 under the current predicate; making it real needs `sees` to read the concealment the
/// design describes, which is a code change D-115 explicitly forbids.
/// </para>
/// </summary>
public sealed class DisplaySightlineTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";

    /// <summary>The three acts defined by what the husband sees, and so by his presence.</summary>
    private static readonly string[] KnowledgeVariants = ["display.pretends", "display.knows-she-does-not", "display.unaware"];

    private static readonly string[] Displays =
    [
        "display.bend", "display.down-blouse", "display.flash.ass", "display.flash.pussy", "display.flash.tits",
        "display.kneel", "display.knows-she-does-not", "display.pretends", "display.reach-up", "display.self-touch",
        "display.unaware", "display.upskirt",
    ];

    /// <summary>
    /// The nine whose aim is the other man carry the three-case sightline: he may be elsewhere (not sees), or in the room and
    /// out of sight (hidden). The three KNOWLEDGE VARIANTS keep a bare present(husband) - a pretence needs a man who saw, and
    /// "watches and does not recognise her" needs him watching.
    /// </summary>
    [Fact]
    public void TheNineCarryTheSightline_AndTheThreeKnowledgeVariantsKeepHimPresent()
    {
        foreach (var id in Displays)
        {
            var preconditions = Preconditions(id);

            if (KnowledgeVariants.Contains(id, StringComparer.Ordinal))
            {
                Assert.Contains("and present(husband) and", preconditions, StringComparison.Ordinal);
                Assert.DoesNotContain("hidden(wife)", preconditions, StringComparison.Ordinal);
                continue;
            }

            Assert.Contains("(not sees(husband, wife) or hidden(wife))", preconditions, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void ADisplay_IsEligibleWhenHeIsInTheRoomAndSheIsOutOfSight()
    {
        Assert.True(Holds("display.kneel", husbandLocation: DramaFixtures.LivingRoom, concealed: true));
    }

    [Fact]
    public void ADisplay_IsEligibleWhenTheHusbandIsElsewhere()
    {
        // He is in the house (so present(husband) is true) but not in the room, which is the "under his nose" case the ruling
        // legalises: `together(husband, wife)` is false, so `sees` is false.
        Assert.True(Holds("display.kneel", husbandLocation: "game-room"));
    }

    [Fact]
    public void ADisplay_IsNotEligibleWhenTheHusbandIsInTheRoomAndWatching()
    {
        Assert.False(Holds("display.kneel", husbandLocation: DramaFixtures.LivingRoom));
    }

    private static bool Holds(string id, string husbandLocation, bool concealed = false)
    {
        var facts = new List<Fact>();
        if (concealed)
        {
            facts.Add(DramaFixtures.MakeFact("c1", "concealed", 100, ("agent", Wife), ("cover", "curtain")));
        }

        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent(Wife, "wife", arousal: 60m, location: DramaFixtures.LivingRoom),
                DramaFixtures.Agent(Other, "other", arousal: 55m, location: DramaFixtures.LivingRoom),
                DramaFixtures.Agent(Husband, "husband", location: husbandLocation),
            ],
            dyads: [DramaFixtures.Dyad(Wife, Other)],
            facts: facts,
            clockMinute: 120);
        state.Agents[Wife].Dims["disposition.exhibitionism"] = 80m;
        state.Agents[Wife].Dims["affect.thrill"] = 60m;
        state.Dyads[DreamGenClone.Domain.RolePlay.Drama.State.StateCelView.CoupleKey(Wife, Other)].Dims["concealment"] = 40m;

        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["wife"] = Wife,
            ["other"] = Other,
            ["husband"] = Husband,
        };

        var value = CelEvaluator.Evaluate(CelParser.Parse(Preconditions(id)), DramaFixtures.View(state), bindings);
        return value is true;
    }

    private static string Preconditions(string id)
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(directory, id + ".md")));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return Assert.IsType<Storylet>(payload).Preconditions;
    }
}
