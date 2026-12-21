using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;
using DreamGenClone.Domain.RolePlay.Drama.Social;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// Phase 0A (D-527): the real Party GUIDs, not synthetic "dean"/"sam", prove the production selector's slot identity.
/// These tests are RED against the current selector: TrySelect sorts the agents by id before RoleBinder consumes the
/// supplied order, and RankPoolBindings can reassign slots using dyad strength.
/// </summary>
public sealed class RoleBinderRealGuidTests
{
    private const string Becky = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string Ken = "e5043e83-e414-4ced-9f79-239623df0ab3";
    private const string Dean = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string Sam = "28d673b0-88ce-4932-a99e-65c5b4957412";
    private const string LivingRoom = "living-room";
    private const string Kitchen = "kitchen";
    private const string ScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";

    [Fact]
    public void DeanAlone_BindsOtherToDean() => AssertSingleBinding(Dean, LivingRoom, Dean);

    [Fact]
    public void SamAlone_BindsSam_NotTheFirstCastMan() => AssertSingleBinding(Sam, LivingRoom, Sam);

    [Fact]
    public void DeanAndSam_BindOtherToDean_AndOther2ToSam()
    {
        var result = Select(
            TwoManStorylet(),
            [
                Agent(Becky, "wife", LivingRoom),
                Agent(Ken, "husband", Kitchen),
                Agent(Dean, "other", LivingRoom),
                Agent(Sam, "other", LivingRoom),
            ],
            dyads: [(Becky, Sam, 100m), (Becky, Dean, 1m)]);

        Assert.NotNull(result.Result);
        Assert.Equal(Dean, result.Result!.Bindings["other"]);
        Assert.Equal(Sam, result.Result.Bindings["other2"]);
    }

    [Fact]
    public void DyadStrength_DoesNotSwapTheConcreteSlotBindings()
    {
        var result = Select(
            TwoManStorylet(),
            [
                Agent(Becky, "wife", LivingRoom),
                Agent(Ken, "husband", Kitchen),
                Agent(Dean, "other", LivingRoom),
                Agent(Sam, "other", LivingRoom),
            ],
            dyads: [(Becky, Sam, 10m), (Becky, Dean, 10m)]);

        Assert.NotNull(result.Result);
        Assert.Equal(Dean, result.Result!.Bindings["other"]);
        Assert.Equal(Sam, result.Result.Bindings["other2"]);
    }

    [Fact]
    public void WithoutDyadState_SlotSemanticsStillUseScenarioCastOrder()
    {
        // The current RankPoolBindings reads dyad strength for every slot. Missing state must not turn a nominal
        // cast-order proof into an accidental order. This is a RED contract as the binder should never guess.
        var result = Select(
            TwoManStorylet(),
            [
                Agent(Becky, "wife", LivingRoom),
                Agent(Ken, "husband", Kitchen),
                Agent(Dean, "other", LivingRoom),
                Agent(Sam, "other", LivingRoom),
            ],
            dyads: []);

        Assert.NotNull(result.Result);
        Assert.Equal(Dean, result.Result!.Bindings["other"]);
        Assert.Equal(Sam, result.Result.Bindings["other2"]);
    }

    [Fact]
    public void NoManIsBoundToBothSlots_WhenTwoConcreteMenExist()
    {
        var result = Select(
            TwoManStorylet(),
            [
                Agent(Becky, "wife", LivingRoom),
                Agent(Ken, "husband", Kitchen),
                Agent(Dean, "other", LivingRoom),
                Agent(Sam, "other", LivingRoom),
            ],
            dyads: [(Becky, Dean, 50m), (Becky, Sam, 50m)]);

        Assert.NotNull(result.Result);
        Assert.NotEqual(result.Result!.Bindings["other"], result.Result.Bindings["other2"]);
    }

    private static void AssertSingleBinding(string man, string location, string expected)
    {
        var result = Select(
            OneManStorylet(),
            [
                Agent(Becky, "wife", LivingRoom),
                Agent(Ken, "husband", Kitchen),
                Agent(man, "other", location),
            ],
            dyads: []);

        Assert.NotNull(result.Result);
        Assert.Equal(expected, result.Result!.Bindings["other"]);
    }

    private static StoryletEntry OneManStorylet() => DramaFixtures.MakeStorylet(
        "test.real-guid.one-other",
        initiatorRole: "other",
            intentionPredicate: "true",
            intentionStrength: "1",
        preconditions: "present(wife) and present(other) and together(wife, other)",
        roles:
        [
            DramaFixtures.Role("wife"),
            DramaFixtures.Role("other", order: 1),
        ]);

    private static StoryletEntry TwoManStorylet() => DramaFixtures.MakeStorylet(
        "test.real-guid.two-other",
        initiatorRole: "other",
            intentionPredicate: "true",
            intentionStrength: "1",
        preconditions: "present(wife) and present(other) and present(other2) and together(wife, other)",
        roles:
        [
            DramaFixtures.Role("wife"),
            DramaFixtures.Role("other", order: 1),
            DramaFixtures.Role("other2", order: 2),
        ]);

    private static AgentRuntime Agent(string id, string role, string location)
    {
        var agent = DramaFixtures.Agent(id, role, location: location);
        agent.Dims["drive.pursuit"] = 70m;
        agent.Dims["need.sexual"] = 70m;
        agent.Dims["need.attention"] = 60m;
        agent.Dims["sex.libido"] = 70m;
        return agent;
    }

    private static SelectionOutcome Select(
        StoryletEntry storylet,
        IReadOnlyList<AgentRuntime> agents,
        IReadOnlyList<(string A, string B, decimal Attraction)> dyads)
    {
        var state = DramaFixtures.State(
            agents: agents,
            dyads: dyads.Select(pair => DramaFixtures.Dyad(pair.A, pair.B, attraction: pair.Attraction)).ToList(),
            stepIndex: 2);
        var view = DramaFixtures.View(state);
        var intentions = IntentionCalculator.Compute(agents, [storylet], view);

        return StoryletSelector.TrySelect(new SelectionRequest(
            [storylet],
            agents,
            intentions,
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            [],
            [],
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            ScenarioId,
            null,
            2,
            42UL,
            0,
            0,
            DramaFixtures.Locations(),
            Scene: new SceneSelectionContext(IsOpen: false, PairTogether: true, GapActive: false),
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy()));
    }
}
