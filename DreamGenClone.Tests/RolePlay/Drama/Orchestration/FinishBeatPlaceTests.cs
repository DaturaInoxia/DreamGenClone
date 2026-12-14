using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;

namespace DreamGenClone.Tests.RolePlay.Drama.Orchestration;

/// <summary>
/// 2026-12-10 (session 6b17084d step 8): the finish-pending place override belongs to the FINISH beat. A world beat
/// drawn because no finish had a permitted move (`world.misses-the-couple`, bound to guest-1 in the living room) was
/// moved to the wife's game room, so the bound guest was not at the scene and the render threw DRAMA-CFG-002.
/// </summary>
public sealed class FinishBeatPlaceTests
{
    [Fact]
    public void OnlyAFinishBeat_TakesTheFinishOverridesPlace()
    {
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("wife", "wife", location: "game-room"),
                DramaFixtures.Agent("other", "other", location: "game-room"),
                DramaFixtures.Agent("husband", "husband", location: "game-room"),
                DramaFixtures.Agent("guest-1", "background", location: "living-room"),
            ],
            clockMinute: 100);

        var world = DramaFixtures.MakeStorylet(
            "world.misses-the-couple",
            world: true,
            tags: ["content:world"]);
        var finish = DramaFixtures.MakeStorylet("finish.him", tags: ["finish"]);

        Assert.Null(DramaStepOrchestrator.FinishBeatSceneLocation(world, finishPending: true, state));
        Assert.Equal(
            "game-room",
            DramaStepOrchestrator.FinishBeatSceneLocation(finish, finishPending: true, state));
        Assert.Null(DramaStepOrchestrator.FinishBeatSceneLocation(finish, finishPending: false, state));
    }
}
