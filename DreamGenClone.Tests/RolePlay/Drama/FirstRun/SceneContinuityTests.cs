using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.RolePlay.Drama.Prompts;

namespace DreamGenClone.Tests.RolePlay.Drama.FirstRun;

/// <summary>
/// The scene writer's continuity: after the first rendered step, the scene prompt carries the most recent committed
/// prose (the live repetition came from every scene being written cold), and the close prompt stays in the room the
/// scene actually happened in instead of drifting to another part of the house.
/// </summary>
public sealed class SceneContinuityTests
{
    private const string SceneTemplateMarker = "You write one moment of a live drama as a single scene";
}
