using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

public sealed class EncounterParticipantDeriverTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void InnerCircle_UsesExplicitMembership_NotAllPresentMen(int count)
    {
        var men = Enumerable.Range(1, count).Select(i => $"man{i}").ToArray();
        var participants = new EncounterParticipantSet(
            "wife", men, [], EncounterHusbandRole.Outsider, "husband", [], 9);
        var agents = new List<AgentRuntime>
        {
            DramaFixtures.Agent("wife", DramaRoles.Wife, location: "room"),
            DramaFixtures.Agent("husband", DramaRoles.Husband, location: "room"),
            DramaFixtures.Agent("uninvolved", DramaRoles.Other, location: "room"),
        };
        agents.AddRange(men.Select(id => DramaFixtures.Agent(id, DramaRoles.Other, location: "room")));
        var state = DramaFixtures.State(agents: agents);

        Assert.Equal(count + 1, participants.InnerCircleAgentIds.Count);
        Assert.All(men, id => Assert.Contains(id, participants.InnerCircleAgentIds));
        Assert.True(EncounterParticipantDeriver.VisibleOutsiders(participants, state, "room", ConcealmentState.None())
            .SetEquals(["husband", "uninvolved"]));
    }

    [Theory]
    [InlineData(EncounterHusbandRole.KnownWatcher)]
    [InlineData(EncounterHusbandRole.Participant)]
    public void KnownHusbandAndFinishedMan_RemainInInnerCircle(EncounterHusbandRole role)
    {
        var participants = new EncounterParticipantSet("wife", ["man1"], ["man2"], role, "husband", ["third"], 9);
        var state = DramaFixtures.State(agents:
        [
            DramaFixtures.Agent("wife", DramaRoles.Wife, location: "room"),
            DramaFixtures.Agent("man1", DramaRoles.Other, location: "room"),
            DramaFixtures.Agent("man2", DramaRoles.Other, location: "room"),
            DramaFixtures.Agent("husband", DramaRoles.Husband, location: "room"),
            DramaFixtures.Agent("third", "guest", location: "room"),
        ]);
        Assert.Empty(EncounterParticipantDeriver.VisibleOutsiders(participants, state, "room", ConcealmentState.None()));
        Assert.True(participants.InnerCircleAgentIds.SetEquals(["wife", "man1", "man2", "husband", "third"]));
    }

    [Fact]
    public void ConcealedObserver_IsSeparate_AndMustPerceiveAColocatedParticipant()
    {
        var participants = new EncounterParticipantSet("wife", ["man1"], [], EncounterHusbandRole.Absent, "husband", [], 9);
        var agents = new[]
        {
            DramaFixtures.Agent("wife", DramaRoles.Wife, location: "room"),
            DramaFixtures.Agent("man1", DramaRoles.Other, location: "room"),
            DramaFixtures.Agent("husband", DramaRoles.Husband, location: "room"),
            DramaFixtures.Agent("far", "guest", location: "elsewhere"),
        };
        var hidden = DramaFixtures.MakeFact("hidden", "concealed", 1200, ("agent", "husband"), ("cover", "dark"));
        var state = DramaFixtures.State(agents: agents, facts: [hidden]);
        var concealment = ConcealmentState.InForce(state);

        Assert.Empty(EncounterParticipantDeriver.VisibleOutsiders(participants, state, "room", concealment));
        Assert.True(EncounterParticipantDeriver.Observers(participants, state, "room", concealment).ObserverAgentIds
            .SetEquals(["husband"]));
        Assert.DoesNotContain("husband", participants.InnerCircleAgentIds);

        var cover = DramaFixtures.MakeFact("cover", "cover", 1200, ("a", "wife"), ("b", "man1"), ("kind", "dark"));
        var coveredState = DramaFixtures.State(agents: agents, facts: [hidden, cover]);
        Assert.Empty(EncounterParticipantDeriver.Observers(
            participants, coveredState, "room", ConcealmentState.InForce(coveredState)).ObserverAgentIds);

        var sharedCover = DramaFixtures.MakeFact("shared", "cover", 1200, ("a", "wife"), ("b", "husband"), ("kind", "dark"));
        var sharedState = DramaFixtures.State(agents: agents, facts: [sharedCover]);
        Assert.Empty(EncounterParticipantDeriver.Observers(
            participants, sharedState, "room", ConcealmentState.InForce(sharedState)).ObserverAgentIds);
    }

    [Fact]
    public void InvalidOrMissingMembership_FailsExplicitly()
    {
        Assert.Throws<DramaConfigurationException>(() =>
            new EncounterParticipantSet("wife", [], [], EncounterHusbandRole.Absent, null, [], 9));
        Assert.Throws<DramaConfigurationException>(() =>
            new EncounterParticipantSet("wife", ["man1", "man2"], [], EncounterHusbandRole.Absent, null, [], 1));
        Assert.Throws<DramaConfigurationException>(() =>
            new EncounterParticipantSet("wife", ["man1"], [], EncounterHusbandRole.Participant, null, [], 9));
        Assert.Throws<DramaConfigurationException>(() =>
            new EncounterParticipantSet("wife", ["man1"], [], EncounterHusbandRole.Absent, null, ["man1"], 9));
        var participants = new EncounterParticipantSet("wife", ["man1"], [], EncounterHusbandRole.Absent, null, [], 9);
        var state = DramaFixtures.State(agents: [DramaFixtures.Agent("wife", DramaRoles.Wife, location: "room")]);
        Assert.Throws<DramaConfigurationException>(() =>
            EncounterParticipantDeriver.VisibleOutsiders(participants, state, "room", ConcealmentState.None()));
    }
}
