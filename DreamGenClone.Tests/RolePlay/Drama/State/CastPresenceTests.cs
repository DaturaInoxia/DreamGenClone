using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.State;

/// <summary>
/// ARCHITECTURE-V2 section 16.1 rule 6 (added 2026-11-10, widened 2026-11-17): the cast-off-stage guard. The live
/// blocker (session <c>a227cf3b</c>) left only Becky and Ken off stage while Dean stayed, so the old every-principal
/// predicate never fired and ten beats of world/background activity followed. The guard must now name an off-stage
/// principal the story currently depends on: one bound to an ACTIVE arc. The every-principal case is kept.
/// </summary>
public sealed class CastPresenceTests
{
    private static readonly IReadOnlyList<CastMember> Cast =
    [
        Member("becky", principal: true),
        Member("ken", principal: true),
        Member("dean", principal: true),
        Member("host", principal: false),
    ];

    [Fact]
    public void EveryPrincipalOffStage_IsNamed_EvenWithNoArcs()
    {
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", "wife", location: null),
                DramaFixtures.Agent("ken", "husband", location: null),
                DramaFixtures.Agent("dean", "other", location: null),
                DramaFixtures.Agent("host", "background", principal: false),
            ]);

        var offStage = CastPresence.PrincipalsOffStage(state, Cast, []);

        Assert.Equal(["becky", "ken", "dean"], offStage);
        Assert.Equal(["becky", "ken", "dean"], CastPresence.AllPrincipalsOffStage(state, Cast));
    }

    [Fact]
    public void OneOffStagePrincipalBoundToAnActiveArc_IsNamed_AndTheOthersAreNot()
    {
        var arcs = new[] { Arc(bindings: [("wife", "becky"), ("other", "dean")], basin: null) };
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", "wife", location: null),
                DramaFixtures.Agent("ken", "husband"),
                DramaFixtures.Agent("dean", "other"),
                DramaFixtures.Agent("host", "background", principal: false),
            ]);

        var offStage = CastPresence.PrincipalsOffStage(state, Cast, arcs);

        Assert.Equal(["becky"], offStage);

        // The narrower historical predicate deliberately says nothing here: it is the widened one that catches the
        // dangerous shape. The orchestration test proves the warning event names Becky.
        Assert.Empty(CastPresence.AllPrincipalsOffStage(state, Cast));
    }

    [Fact]
    public void OneOffStagePrincipalBoundOnlyToAClosedArc_IsNotNamed()
    {
        var arcs = new[] { Arc(bindings: [("wife", "becky")], basin: "recommitted") };
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", "wife", location: null),
                DramaFixtures.Agent("ken", "husband"),
                DramaFixtures.Agent("dean", "other"),
                DramaFixtures.Agent("host", "background", principal: false),
            ]);

        Assert.Empty(CastPresence.PrincipalsOffStage(state, Cast, arcs));
    }

    [Fact]
    public void OneOffStagePrincipalBoundToAnotherPrincipalsActiveArc_IsNotNamed()
    {
        var arcs = new[] { Arc(bindings: [("husband", "ken"), ("other", "dean")], basin: null) };
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", "wife", location: null),
                DramaFixtures.Agent("ken", "husband"),
                DramaFixtures.Agent("dean", "other"),
                DramaFixtures.Agent("host", "background", principal: false),
            ]);

        Assert.Empty(CastPresence.PrincipalsOffStage(state, Cast, arcs));
    }

    [Fact]
    public void BackgroundCharacterOffStage_IsNeverNamed()
    {
        var arcs = new[] { Arc(bindings: [("background", "host")], basin: null) };
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", "wife"),
                DramaFixtures.Agent("ken", "husband"),
                DramaFixtures.Agent("dean", "other"),
                DramaFixtures.Agent("host", "background", location: null, principal: false),
            ]);

        Assert.Empty(CastPresence.PrincipalsOffStage(state, Cast, arcs));
    }

    private static CastMember Member(string agentId, bool principal)
        => new(agentId, agentId, "char." + agentId, "role", CastControl.Engine, principal, []);

    private static ArcInstance Arc(
        IReadOnlyList<(string Role, string Agent)> bindings,
        string? basin)
    {
        var bound = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in bindings)
        {
            bound[pair.Role] = pair.Agent;
        }

        return new ArcInstance(
            "arc.test:" + string.Join("|", bindings.Select(pair => pair.Role + "=" + pair.Agent)),
            "arc.test",
            bound,
            1,
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["engaged"] = "f1" },
            basin);
    }
}
