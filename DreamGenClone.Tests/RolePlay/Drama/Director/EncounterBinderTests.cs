using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.State;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

public sealed class EncounterBinderTests
{
    private const string Becky = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string Dean = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string Sam = "28d673b0-88ce-4932-a99e-65c5b4957412";
    private const string Alex = "c03d90c0-c48a-43f3-ae35-a3022a4d9b53";
    private const string Ken = "e5043e83-e414-4ced-9f79-239623df0ab3";

    [Fact]
    public void Project_UsesExistingRolesAndGroupDeclaration()
    {
        Assert.Equal(
            EncounterBindingMode.None,
            EncounterBinder.Project(Storylet("couple", ["wife"])).Mode);
        Assert.Equal(
            EncounterBindingMode.Exact1,
            EncounterBinder.Project(Storylet("one", ["wife", "other"])).Mode);
        Assert.Equal(
            EncounterBindingMode.Exact2,
            EncounterBinder.Project(Storylet("two", ["wife", "other", "other2"])).Mode);
        Assert.Equal(
            EncounterBindingMode.AllCurrent,
            EncounterBinder.Project(Storylet("group-scene", ["wife", "other", "other2"], groupScene: true)).Mode);
        Assert.Equal(
            EncounterBindingMode.AllCurrent,
            EncounterBinder.Project(Storylet("group-participants", ["wife", "other"], groupParticipants: ["wife", "other"])).Mode);
    }

    [Fact]
    public void Exact2_EnumeratesBoundedOrderedTuplesInScenarioCastOrder()
    {
        var entry = Storylet("two", ["wife", "other", "other2"]);
        var result = Enumerate(entry, Cast(), activeParticipants: null);

        Assert.Equal(6, result.Bindings.Count);
        Assert.Contains(result.Bindings, binding => binding["other"] == Dean && binding["other2"] == Sam);
        Assert.Contains(result.Bindings, binding => binding["other"] == Dean && binding["other2"] == Alex);
        Assert.Contains(result.Bindings, binding => binding["other"] == Sam && binding["other2"] == Alex);
        Assert.Contains(result.Bindings, binding => binding["other"] == Sam && binding["other2"] == Dean);
        Assert.Contains(result.Bindings, binding => binding["other"] == Alex && binding["other2"] == Dean);
        Assert.Contains(result.Bindings, binding => binding["other"] == Alex && binding["other2"] == Sam);
        Assert.Equal(
            new[] { (Dean, Sam), (Dean, Alex), (Sam, Dean), (Sam, Alex), (Alex, Dean), (Alex, Sam) },
            result.Bindings.Select(binding => (binding["other"], binding["other2"])));
    }

    [Fact]
    public void Exact2_AtConfiguredMaximumProducesSeventyTwoTuplesNotFactorialPermutations()
    {
        var cast = new List<AgentRuntime> { DramaFixtures.Agent(Becky, "wife") };
        cast.AddRange(Enumerable.Range(0, ScenarioCastValidator.MaximumConfiguredOtherMen)
            .Select(index => DramaFixtures.Agent($"other-{index}", "other")));

        var result = Enumerate(Storylet("two-max", ["wife", "other", "other2"]), cast, activeParticipants: null);

        Assert.Equal(
            ScenarioCastValidator.MaximumConfiguredOtherMen
                * (ScenarioCastValidator.MaximumConfiguredOtherMen - 1),
            result.Bindings.Count);
    }

    [Fact]
    public void ExactMoreThanTwoSlots_FailsWithConfigurationDiagnostic()
    {
        var entry = Storylet("too-many", ["wife", "other", "other2", "other3"]);

        var payload = JsonSerializer.Serialize(entry.Payload, DramaJson.Options);
        var error = Assert.Throws<DramaConfigurationException>(() =>
            PayloadSchemaValidator.Validate(CatalogKinds.Storylet, entry.Id, payload));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains(entry.Id, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AllCurrent_BindsOnlyActiveMembersAndDoesNotSubstitutePreJoinMen()
    {
        var entry = Storylet("active-group", ["wife", "other"], groupScene: true);
        var participants = Participants(activeOthers: [Sam]);
        var result = Enumerate(entry, Cast(), participants);

        var binding = Assert.Single(result.Bindings);
        Assert.Equal(Sam, binding["other"]);
    }

    [Fact]
    public void AllCurrent_BindsTheCompleteActiveSetInScenarioCastOrder()
    {
        var entry = Storylet("active-group", ["wife", "other", "other2"], groupScene: true);
        var result = Enumerate(entry, Cast(), Participants(activeOthers: [Sam, Dean]));

        var binding = Assert.Single(result.Bindings);
        Assert.Equal(Dean, binding["other"]);
        Assert.Equal(Sam, binding["other2"]);
        Assert.DoesNotContain(Alex, binding.Values);
    }

    [Fact]
    public void AllCurrent_WithMoreSlotsThanActiveMembers_IsIneligibleWithoutSubstitution()
    {
        var entry = Storylet("active-group", ["wife", "other", "other2"], groupScene: true);
        var result = Enumerate(entry, Cast(), Participants(activeOthers: [Sam]));

        Assert.Empty(result.Bindings);
        Assert.Equal(new[] { "other", "other2" }, result.BlockedRoles);
    }

    [Fact]
    public void AllCurrent_WithoutAnActiveParticipantSetDoesNotUseTheScenarioPool()
    {
        var entry = Storylet("active-group", ["wife", "other"], groupScene: true);
        var result = Enumerate(entry, Cast(), activeParticipants: null);

        Assert.Empty(result.Bindings);
        Assert.Equal(new[] { "other" }, result.BlockedRoles);
    }

    private static BindingSearchResult Enumerate(
        StoryletEntry entry,
        IReadOnlyList<AgentRuntime> cast,
        EncounterParticipantSet? activeParticipants)
    {
        var slots = entry.Payload.Roles
            .OrderBy(role => role.Order)
            .Select(role => (role.Name, role.Eligibility))
            .ToList();
        var state = DramaFixtures.State(agents: cast);

        return EncounterBinder.Enumerate(
            entry,
            slots,
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            cast,
            DramaFixtures.View(state),
            activeParticipants);
    }

    private static StoryletEntry Storylet(
        string id,
        IReadOnlyList<string> roles,
        bool groupScene = false,
        IReadOnlyList<string>? groupParticipants = null)
    {
        var entry = DramaFixtures.MakeStorylet(
            id,
            roles: roles.Select((name, index) => DramaFixtures.Role(name, order: index)).ToList());
        return entry with
        {
            Payload = entry.Payload with
            {
                GroupScene = groupScene ? true : null,
                GroupParticipants = groupParticipants,
            },
        };
    }

    private static IReadOnlyList<AgentRuntime> Cast() =>
    [
        DramaFixtures.Agent(Becky, "wife"),
        DramaFixtures.Agent(Dean, "other"),
        DramaFixtures.Agent(Sam, "other"),
        DramaFixtures.Agent(Ken, "husband"),
        DramaFixtures.Agent(Alex, "other"),
    ];

    private static EncounterParticipantSet Participants(IReadOnlyList<string> activeOthers)
        => new(
            Becky,
            activeOthers,
            [],
            EncounterHusbandRole.Absent,
            null,
            [],
            3);
}
