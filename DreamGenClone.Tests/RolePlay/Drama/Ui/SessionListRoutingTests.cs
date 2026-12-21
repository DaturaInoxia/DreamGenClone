using DreamGenClone.Tests.Architecture;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Domain.RolePlay;

namespace DreamGenClone.Tests.RolePlay.Drama.Ui;

/// <summary>
/// The sessions list must route a Drama session to the Drama workspace. The helper
/// <see cref="RolePlayRoutes.GetSessionWorkspace(string, RolePlayEngineKind)"/> already encodes that decision, but the
/// Home page used to hardcode <c>roleplay/workspace/{id}</c> and bypass it - which sent a Drama session to the LEGACY
/// workspace, where it failed with "MissingPromptConfig: ScenarioCompressionTurnThreshold". These tests pin both the
/// decision and the fact that the page uses it.
/// </summary>
public sealed class SessionListRoutingTests
{
    [Fact]
    public void DramaSession_RoutesToTheDramaWorkspace()
    {
        Assert.Equal(
            "/drama/session/abc",
            RolePlayRoutes.GetSessionWorkspace("abc", RolePlayEngineKind.Drama));
    }

    [Fact]
    public void LegacySession_KeepsTheLegacyWorkspace()
    {
        Assert.Equal(
            "/roleplay/workspace/abc",
            RolePlayRoutes.GetSessionWorkspace("abc", RolePlayEngineKind.Legacy));
    }

    [Fact]
    public void HomePage_RoutesTheResumeLinkThroughTheHelper()
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "DreamGenClone.Web", "Components", "Pages", "Home.razor");
        var source = File.ReadAllText(path);

        Assert.Contains("RolePlayRoutes.GetSessionWorkspace(session.Id, session.EngineKind)", source, StringComparison.Ordinal);
        Assert.DoesNotContain("roleplay/workspace/@session.Id", source, StringComparison.Ordinal);
    }
}
