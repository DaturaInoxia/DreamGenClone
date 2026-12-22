using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Director;

namespace DreamGenClone.Tests.RolePlay.Drama.NoScript;

public sealed class HeadlessSimulatorTests
{
    [Fact]
    public void StepPlannerOrdersParticipantsByScenarioCastAndRejectsUnlistedAgents()
    {
        var pack = PartyPack.Build();
        var agents = pack.InitialState.Agents.Values.Reverse().ToList();

        var ordered = DramaStepPlanner.OrderParticipants(pack.Setup, agents);

        Assert.Equal(new[] { "becky", "ken", "dean", "host" }, ordered.Select(agent => agent.AgentId));
        Assert.Throws<DramaConfigurationException>(() =>
            DramaStepPlanner.OrderParticipants(pack.Setup, agents.Append(
                DramaFixtures.Agent("unlisted", "guest", attention: 0m, arousal: 0m)).ToList()));
    }
}
