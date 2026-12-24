using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.RolePlay.Drama.Director;
using DreamGenClone.Tests.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.RolePlay.Drama.Genesis;

namespace DreamGenClone.Tests.RolePlay.Drama.Genesis;

public sealed class GenesisCatalogBuilderTests
{
    [Theory]
    [InlineData(false, null, AgentControl.Operator)]
    [InlineData(true, null, AgentControl.Operator)]
    [InlineData(false, "Engine", AgentControl.Operator)]
    [InlineData(true, "Engine", AgentControl.Operator)]
    [InlineData(false, "OperatorChoice", AgentControl.Engine)]
    [InlineData(true, "OperatorChoice", AgentControl.Engine)]
    public async Task Load_UsesSessionControlDespiteOmittedOrConflictingCastControl(
        bool projected, string? control, AgentControl sessionControl)
    {
        var json = JsonSerializer.SerializeToNode(GenesisTestData.Setup(), DramaJson.Options)!;
        var member = json["cast"]![0]!.AsObject();
        if (control is null)
            member.Remove("control");
        else
            member["control"] = control;
        var payload = json.ToJsonString();
        var store = new InMemoryDramaCatalogStore();
        store.AddPayloadJson(CatalogKinds.ScenarioSetup, "setup", "Scenario:party", payload);
        store.AddPayload(CatalogKinds.EngineSettings, "engine", "Global", EncounterPolicyResolverTests.Engine());
        store.AddPayload(CatalogKinds.TimeframeProfile, "timeframe.party", "Global", GenesisTestData.Timeframe());
        var builder = new GenesisCatalogBuilder(store);
        var session = new DramaSessionRecord("session", "party", DramaSessionStatus.Genesis, 1, "{}", "{}",
            -1, null, -1, null, DateTime.UtcNow, DateTime.UtcNow, projected ? payload : "");
        var settings = GenesisTestData.Settings();
        settings.AgentControl[GenesisTestData.Becky] = sessionControl;
        var snapshot = await builder.LoadAsync(session, settings);
        Assert.Equal(sessionControl == AgentControl.Operator ? "OperatorChoice" : "Engine",
            snapshot.Setup.Cast[0].Control.ToString());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ApplySessionControls_RejectsMissingOrInvalidSessionControl(bool invalid)
    {
        var settings = GenesisTestData.Settings();
        settings.AgentControl.Remove(GenesisTestData.Becky);
        if (invalid)
            settings.AgentControl[GenesisTestData.Becky] = (AgentControl)123;
        var apply = typeof(GenesisCatalogBuilder).GetMethod(
            "ApplySessionControls", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!;
        var thrown = Assert.Throws<System.Reflection.TargetInvocationException>(
            () => apply.Invoke(null, [GenesisTestData.Setup(), settings]));
        var error = Assert.IsType<DramaConfigurationException>(thrown.InnerException);
        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains(GenesisTestData.Becky, error.Message);
    }
}
