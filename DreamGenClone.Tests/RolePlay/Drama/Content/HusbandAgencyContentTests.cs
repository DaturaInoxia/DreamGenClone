using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using Xunit;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-621 content contracts: the follow motive/no-watch gates, the scoped D-321/D-336 guard, the cover/witness
/// replacements for the static attentiveness gates, and the facilitator motive forms.
/// </summary>
public sealed class HusbandAgencyContentTests
{
    private static readonly string StoryletRoot = Path.Combine(
        TestRepositoryRoot.Find(), "content", "drama", "Storylet");

    [Fact]
    public void FollowVariants_CarryTheMotiveGateAndNoWatchExclusion()
    {
        Assert.Contains("disposition.voyeurism >= 45", Preconditions("conceal.watcher.follow"));
        Assert.Contains("disposition.jealousy >= 45", Preconditions("conceal.watcher.follow.hunting"));
        Assert.Contains("disposition.humiliation >= 45", Preconditions("conceal.watcher.follow.ashamed"));
        foreach (var file in new[]
                 {
                     "conceal.watcher.follow.md", "conceal.watcher.follow.hunting.md", "conceal.watcher.follow.ashamed.md",
                 })
        {
            // IG-03: the follow's no-watch exclusion is encounter-scoped in the selector, not a session-wide CEL clause.
            Assert.DoesNotContain("mode: 'no-watch'", Preconditions(file[..^3]));
            Assert.Contains("kind: 'departure'", File.ReadAllText(Path.Combine(StoryletRoot, file)));
        }
    }

    [Fact]
    public void OnlyTheTwoSearchBeats_LoseHidesKnows_AndTheOtherConsumersKeepIt()
    {
        var consumers = Directory.EnumerateFiles(StoryletRoot, "*.md")
            .Where(file => File.ReadAllText(file).Contains("hides-knows", StringComparison.Ordinal))
            .Select(Path.GetFileNameWithoutExtension)
            .ToHashSet(StringComparer.Ordinal);

        Assert.DoesNotContain("husband.look-for-wife", consumers);
        Assert.DoesNotContain("husband.hears-something", consumers);
        Assert.Equal(26, consumers.Count);
    }

    [Fact]
    public void TheStaticAttentivenessGates_AreGone_FromTheCoverAndDisplayRows()
    {
        Assert.DoesNotContain("attentiveness", Preconditions("om.touch"));
        Assert.DoesNotContain("attentiveness", Preconditions("display.unaware"));
        foreach (var file in Directory.EnumerateFiles(StoryletRoot, "publicfacade.*.md"))
        {
            Assert.DoesNotContain("attentiveness", Preconditions(Path.GetFileNameWithoutExtension(file)));
        }
    }

    [Fact]
    public void DisplayPretends_RequiresAResolvedWitnessOrKnowledgeState_NotAPlainPriorDisplay()
    {
        var pre = Preconditions("display.pretends");
        Assert.DoesNotContain("deniability: 'plain'", pre);
        Assert.Contains("witness-response", pre);
    }

    [Fact]
    public void GiveTheRoom_OpensOnCompersionOrEncouragement_AndWritesTheNoWatchMarkerAndWithdrawal()
    {
        var pre = Preconditions("facilitate.give-the-room");
        var payload = File.ReadAllText(Path.Combine(StoryletRoot, "facilitate.give-the-room.md"));

        Assert.Contains("compersion >= 50 or agent(husband).disposition.encouragement >= 50", pre);
        Assert.Contains("mode: 'no-watch'", payload);
        Assert.Contains("withdraw('husband')", payload);
        Assert.DoesNotContain("disposition.attentiveness", pre);
    }

    [Fact]
    public void GiveTheRoom_AllThreeRegisters_StageTheHusbandLeavingTheSpace_NotAKeyAndBed()
    {
        // D-621 R3 / operator ruling S8 (session 5ab5552d step 7): give-the-room is the husband excusing himself and
        // leaving the space where the pair are, not a key-and-bed handover. The stale key/bed wording in the reluctant
        // register was the one variant the Round 3 pass missed (found again in session 3018b7e7 step 15).
        foreach (var id in new[]
                 {
                     "facilitate.give-the-room",
                     "facilitate.give-the-room.eager",
                     "facilitate.give-the-room.reluctant",
                 })
        {
            var contract = string.Join(" ", Payload(id).Contract.MustInclude);
            Assert.Contains("leaves the room or space", contract, StringComparison.Ordinal);
            Assert.DoesNotContain("gives up the room itself", contract, StringComparison.Ordinal);
            Assert.DoesNotContain("the only door in the house that locks", contract, StringComparison.Ordinal);
            Assert.DoesNotContain("the key put down", contract, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void ReasonNeglect_IsAPositiveMotivationForTheWifeRouteAndDisplayRows()
    {
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", "wife"),
                DramaFixtures.Agent("dean", "other"),
                DramaFixtures.Agent("ken", "husband"),
            ]);
        var neglected = state with
        {
            Reasons = new SortedDictionary<string, ReasonTrack>(state.Reasons, StringComparer.Ordinal)
            {
                ["becky|reason.neglect"] = new ReasonTrack("becky", "reason.neglect", 80m, true),
                ["becky|reason.permission"] = new ReasonTrack("becky", "reason.permission", 0m, true),
            },
        };
        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["wife"] = "becky",
            ["other"] = "dean",
            ["husband"] = "ken",
        };

        foreach (var name in new[] { "brief.slip-away", "cover.pair.take", "display.bend", "display.kneel" })
        {
            var storylet = Payload(name);
            var low = (decimal)CelEvaluator.Evaluate(CelParser.Parse(storylet.Interest), DramaFixtures.View(state), bindings);
            var high = (decimal)CelEvaluator.Evaluate(CelParser.Parse(storylet.Interest), DramaFixtures.View(neglected), bindings);
            Assert.True(high > low, $"{name}: neglect 80 must raise interest (low {low}, high {high}).");
        }
    }

    [Fact]
    public void GiveTheRoom_EmitsOneFacilitatedFact_AndMovesTheHusbandToAnotherRoom()
    {
        var storylet = Payload("facilitate.give-the-room");
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", "wife"),
                DramaFixtures.Agent("dean", "other"),
                DramaFixtures.Agent("ken", "husband"),
            ]);
        var bindings = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["wife"] = "becky",
            ["other"] = "dean",
            ["husband"] = "ken",
        };
        var counter = 0;
        var context = new EffectContext(2, 900, "Engine", () => $"f{++counter}")
        {
            Locations = LocationMap.From(DramaFixtures.Locations()),
        };
        var delta = CelEffects.Apply(
            storylet.Effects.Select(CelParser.Parse).ToList(),
            DramaFixtures.View(state),
            bindings,
            context,
            DimensionRegistry.ResolveNumericSpec);

        var facilitated = Assert.Single(delta.NewFacts, fact => fact.FactTypeId == "facilitated");
        Assert.Equal("no-watch", facilitated.Args["mode"]);
        var move = Assert.Single(delta.Moves, item => string.Equals(item.AgentId, "ken", StringComparison.Ordinal));
        Assert.NotEqual(DramaFixtures.LivingRoom, move.LocationId);
        Assert.False(string.IsNullOrWhiteSpace(move.LocationId));
    }

    [Fact]
    public void FinishResolveReturn_PrefersAPresentHusbandEvenAfterGiveTheRoom()
    {
        // IG-02: give-the-room's withdraw is a real room change, not off-stage; finishresolve.return still sees him.
        var storylet = Payload("finishresolve.return");
        var facts = new List<Fact>
        {
            DramaFixtures.MakeFact("return", "aftermath", args: [("a", (object)"becky"), ("kind", (object)"return")])
                with { StepIndex = 1 },
            DramaFixtures.MakeFact("finish", "finish", args: [("a", (object)"dean"), ("b", (object)"becky")])
                with { StepIndex = 2 },
            DramaFixtures.MakeFact("close", "scene-close", args: [("a", (object)"becky"), ("b", (object)"dean")])
                with { StepIndex = 2 },
        };
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", "wife", location: DramaFixtures.LivingRoom),
                DramaFixtures.Agent("dean", "other", location: DramaFixtures.Garden),
                DramaFixtures.Agent("ken", "husband", location: DramaFixtures.Garden),
            ],
            facts: facts,
            stepIndex: 3);
        var bindings = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["wife"] = "becky",
            ["husband"] = "ken",
        };

        Assert.True((bool)CelEvaluator.Evaluate(
            CelParser.Parse(storylet.Preconditions),
            DramaFixtures.View(state),
            bindings)!);

        var offStage = state with
        {
            Agents = new SortedDictionary<string, AgentRuntime>(state.Agents, StringComparer.Ordinal)
            {
                ["ken"] = state.Agents["ken"] with { LocationId = null },
            },
        };
        Assert.False((bool)CelEvaluator.Evaluate(
            CelParser.Parse(storylet.Preconditions),
            DramaFixtures.View(offStage),
            bindings)!);
    }

    [Fact]
    public void SearchBeats_ReopenAfterAnEarlierEncounterWatchedTheHusband()
    {
        // IG-12: a watch-response from Encounter 1 must not lock the search beats for Encounter 2.
        var storylet = Payload("husband.look-for-wife");
        var oldWatch = DramaFixtures.MakeFact(
            "old-watch",
            "watch-response",
            args: [("a", (object)"ken")]) with { StepIndex = 2 };
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", "wife", location: DramaFixtures.Garden),
                DramaFixtures.Agent("dean", "other", location: DramaFixtures.Garden),
                DramaFixtures.Agent("ken", "husband", location: DramaFixtures.LivingRoom),
            ],
            facts:
            [
                DramaFixtures.MakeFact("open-1", "scene-open") with { StepIndex = 1 },
                oldWatch,
                DramaFixtures.MakeFact("close-1", "scene-close") with { StepIndex = 3 },
                DramaFixtures.MakeFact("open-2", "scene-open") with { StepIndex = 10 },
            ],
            stepIndex: 11);
        var bindings = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["wife"] = "becky",
            ["other"] = "dean",
            ["husband"] = "ken",
        };

        Assert.True((bool)CelEvaluator.Evaluate(
            CelParser.Parse(storylet.Preconditions),
            DramaFixtures.View(state),
            bindings)!);

        var currentWatch = DramaFixtures.MakeFact(
            "current-watch",
            "watch-response",
            args: [("a", (object)"ken")]) with { StepIndex = 10 };
        var watched = state with { Facts = [.. state.Facts, currentWatch] };
        Assert.False((bool)CelEvaluator.Evaluate(
            CelParser.Parse(storylet.Preconditions),
            DramaFixtures.View(watched),
            bindings)!);
    }

    private static Storylet Payload(string storyletId)
    {
        var path = Path.Combine(StoryletRoot, storyletId + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return (Storylet)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
    }

    private static string Preconditions(string storyletId)
    {
        var path = Path.Combine(StoryletRoot, storyletId + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        var payload = (Storylet)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return payload.Preconditions;
    }
}
