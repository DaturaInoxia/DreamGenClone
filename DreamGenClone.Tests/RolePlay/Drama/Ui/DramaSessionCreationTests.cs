using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Editors;
using DreamGenClone.Tests.RolePlay.Drama.Genesis;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.RolePlay;
using DreamGenClone.Web.Domain.Scenarios;
using DreamGenClone.Web.Domain.Story;

namespace DreamGenClone.Tests.RolePlay.Drama.Ui;

/// <summary>
/// T-S2-55: the session-creation step. The behavior tests resolve the scenario's Drama setup and the engine's session
/// defaults, assert that a missing or invalid setup is a named diagnostic, build the session settings, and write the
/// <c>RolePlaySession</c> + <c>DramaSessions</c> header that routes to the genesis review. The source contracts pin the
/// page wiring the project cannot exercise without a bUnit harness: the required engine choice, the source badges, the
/// created session's route, and the untouched legacy creation.
/// </summary>
public sealed class DramaSessionCreationTests
{
    private const string ScenarioId = GenesisTestData.ScenarioId;

    [Fact]
    public async Task LoadOptions_ResolvesEveryValueAndItsSource()
    {
        var store = SeedStore(setup: () => (GenesisTestData.Setup() with
        {
            SessionDefaults = new ScenarioSessionDefaults(2, null),
        }));

        var options = await DramaSessionCreation.LoadOptionsAsync(store, Scenario());

        Assert.Equal(ScenarioId, options.ScenarioId);
        Assert.Equal(ScenarioId, options.SetupEntryId);
        Assert.Equal(1, options.SetupVersion);

        // The scenario states the floor; the ceiling and both engine scales come from EngineSettings.sessionDefaults.
        Assert.Equal(2, options.IntensityFloor.Value);
        Assert.Equal(DramaOptionSource.Scenario, options.IntensityFloor.Source);
        Assert.Equal(5, options.IntensityCeiling.Value);
        Assert.Equal(DramaOptionSource.Default, options.IntensityCeiling.Source);
        Assert.Equal(0.5m, options.TendencyInfluence.Value);
        Assert.Equal(DramaOptionSource.Default, options.TendencyInfluence.Source);
        Assert.Equal(0.5m, options.TendencyInfluenceCap);
        Assert.Equal(1m, options.CrossingPropensityScale.Value);
        Assert.Equal(DramaOptionSource.Default, options.CrossingPropensityScale.Source);

        Assert.Equal("none", options.Arrangement.Value);
        Assert.Equal(DramaOptionSource.Scenario, options.Arrangement.Source);

        Assert.Equal(2, options.Rungs.Count);
        Assert.Equal("Soft", options.Rungs[0].Label);
        Assert.Equal("Explicit", options.Rungs[1].Label);

        Assert.Equal(4, options.AgentControl.Count);
        Assert.All(options.AgentControl, member => Assert.Equal(AgentControl.Engine, member.Control));
        Assert.Equal("Becky", options.AgentControl[0].DisplayName);
    }

    [Fact]
    public async Task LoadOptions_WithoutASetup_NamesTheMissingKindAndScope()
    {
        var store = SeedStore(includeSetup: false);

        var ex = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => DramaSessionCreation.LoadOptionsAsync(store, Scenario()));

        Assert.Equal("DRAMA-CFG-001", ex.Code);
        Assert.Contains(CatalogKinds.ScenarioSetup, ex.Message, StringComparison.Ordinal);
        Assert.Contains("Scenario:" + ScenarioId, ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task LoadOptions_WithAnInvalidSetup_NamesTheField()
    {
        var store = SeedStore(setup: () => (GenesisTestData.Setup() with { TimeframeId = string.Empty }));

        var ex = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => DramaSessionCreation.LoadOptionsAsync(store, Scenario()));

        // The payload schema validator's own diagnostic names the entry and the field.
        Assert.Equal("DRAMA-SEED-001", ex.Code);
        Assert.Contains("timeframeId", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BuildSettings_RejectsAnInfluenceAboveTheEngineCap()
    {
        var options = await DramaSessionCreation.LoadOptionsAsync(SeedStore(), Scenario());

        var ex = Assert.Throws<DramaConfigurationException>(() => DramaSessionCreation.BuildSettings(
            options,
            tendencyInfluence: 0.9m,
            crossingPropensityScale: 1m,
            intensityFloor: 2,
            intensityCeiling: 5,
            intensityPin: null,
            tendencies: options.Tendencies,
            castControl: options.AgentControl,
            personaAgentId: GenesisTestData.Ken,
            arrangement: "none",
            genesisMode: GenesisMode.Review,
            autoPlay: false));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("tendencyInfluence", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BuildSettings_RejectsAnArrangementTheScenarioDoesNotState()
    {
        var options = await DramaSessionCreation.LoadOptionsAsync(SeedStore(), Scenario());

        var ex = Assert.Throws<DramaConfigurationException>(() => DramaSessionCreation.BuildSettings(
            options,
            tendencyInfluence: 0.5m,
            crossingPropensityScale: 1m,
            intensityFloor: 2,
            intensityCeiling: 5,
            intensityPin: null,
            tendencies: options.Tendencies,
            castControl: options.AgentControl,
            personaAgentId: GenesisTestData.Ken,
            arrangement: " ",
            genesisMode: GenesisMode.Review,
            autoPlay: false));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("arrangement", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BuildSettings_BuildsEveryRequiredSessionSetting()
    {
        var options = await DramaSessionCreation.LoadOptionsAsync(SeedStore(), Scenario());

        var settings = DramaSessionCreation.BuildSettings(
            options,
            tendencyInfluence: 0.5m,
            crossingPropensityScale: 1m,
            intensityFloor: 2,
            intensityCeiling: 5,
            intensityPin: 3,
            tendencies: options.Tendencies,
            castControl: options.AgentControl,
            personaAgentId: GenesisTestData.Ken,
            arrangement: "none",
            genesisMode: GenesisMode.AutoAccept,
            autoPlay: true);

        Assert.Equal(0.5m, settings.TendencyInfluence);
        Assert.Equal(1m, settings.CrossingPropensityScale);
        Assert.Equal(2, settings.Intensity.Floor);
        Assert.Equal(5, settings.Intensity.Ceiling);
        Assert.Equal(3, settings.Intensity.Pin);
        Assert.Equal("none", settings.Arrangement);
        Assert.Equal(GenesisMode.AutoAccept, settings.GenesisMode);
        Assert.True(settings.AutoPlay);
        Assert.Equal(4, settings.AgentControl.Count);

        // The persona is a label only: every agent is engine-controlled, whether or not a label was chosen.
        foreach (var agent in new[]
                 {
                     GenesisTestData.Becky, GenesisTestData.Dean, GenesisTestData.Ken, GenesisTestData.Host,
                 })
        {
            Assert.Equal(AgentControl.Engine, settings.AgentControl[agent]);
        }
    }

    [Fact]
    public async Task BuildSettings_PersonaSelectionHasNoControlEffect()
    {
        var options = await DramaSessionCreation.LoadOptionsAsync(SeedStore(), Scenario());

        var settings = DramaSessionCreation.BuildSettings(
            options,
            tendencyInfluence: 0.5m,
            crossingPropensityScale: 1m,
            intensityFloor: 2,
            intensityCeiling: 5,
            intensityPin: null,
            tendencies: options.Tendencies,
            castControl: options.AgentControl,
            personaAgentId: GenesisTestData.Dean,
            arrangement: "none",
            genesisMode: GenesisMode.Review,
            autoPlay: false);

        foreach (var agent in new[]
                 {
                     GenesisTestData.Becky, GenesisTestData.Dean, GenesisTestData.Ken, GenesisTestData.Host,
                 })
        {
            Assert.Equal(AgentControl.Engine, settings.AgentControl[agent]);
        }
    }

    [Fact]
    public async Task BuildSettings_PersonaOutsideTheCast_IsDramaConfiguration002()
    {
        var options = await DramaSessionCreation.LoadOptionsAsync(SeedStore(), Scenario());

        var ex = Assert.Throws<DramaConfigurationException>(() => DramaSessionCreation.BuildSettings(
            options,
            tendencyInfluence: 0.5m,
            crossingPropensityScale: 1m,
            intensityFloor: 2,
            intensityCeiling: 5,
            intensityPin: null,
            tendencies: options.Tendencies,
            castControl: options.AgentControl,
            personaAgentId: "not-a-cast-member",
            arrangement: "none",
            genesisMode: GenesisMode.Review,
            autoPlay: false));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("not-a-cast-member", ex.Message, StringComparison.Ordinal);
        Assert.Contains("persona", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task BuildSettings_WithoutAPersona_LeavesEveryAgentEngine()
    {
        var options = await DramaSessionCreation.LoadOptionsAsync(SeedStore(), Scenario());

        var settings = DramaSessionCreation.BuildSettings(
            options,
            tendencyInfluence: 0.5m,
            crossingPropensityScale: 1m,
            intensityFloor: 2,
            intensityCeiling: 5,
            intensityPin: null,
            tendencies: options.Tendencies,
            castControl: options.AgentControl,
            personaAgentId: null,
            arrangement: "none",
            genesisMode: GenesisMode.Review,
            autoPlay: false);

        Assert.Equal(4, settings.AgentControl.Count);
        Assert.All(settings.AgentControl.Values, control => Assert.Equal(AgentControl.Engine, control));
    }

    [Fact]
    public async Task LoadOptions_DanglingDefaultPersona_IsDramaConfiguration002()
    {
        var scenario = Scenario();
        scenario.DefaultPersonaCharacterId = "no-such-character";

        var ex = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => DramaSessionCreation.LoadOptionsAsync(SeedStore(), scenario));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("DefaultPersonaCharacterId", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Create_WritesTheDramaHeaderAndTheGenesisRow()
    {
        await using var db = await DramaTestDb.CreateAsync();
        var sessions = new CapturingSessionService();
        var options = await DramaSessionCreation.LoadOptionsAsync(SeedStore(), Scenario());
        var settings = DramaSessionCreation.BuildSettings(
            options,
            tendencyInfluence: 0.5m,
            crossingPropensityScale: 1m,
            intensityFloor: 2,
            intensityCeiling: 5,
            intensityPin: null,
            tendencies: options.Tendencies,
            castControl: options.AgentControl,
            personaAgentId: GenesisTestData.Ken,
            arrangement: "none",
            genesisMode: GenesisMode.Review,
            autoPlay: false);

        var result = await DramaSessionCreation.CreateAsync(
            sessions,
            db.Sessions,
            scenarioId: ScenarioId,
            title: "The Party",
            personaCharacterId: GenesisTestData.Ken,
            personaName: "Ken",
            settings: settings,
            seedValue: 42);

        var header = Assert.Single(sessions.Saved);
        Assert.Equal(GenesisTestData.Ken, header.PersonaCharacterId);
        Assert.Equal(RolePlayEngineKind.Drama, header.EngineKind);
        Assert.Equal(ScenarioId, header.ScenarioId);
        Assert.Equal("The Party", header.Title);
        Assert.Equal(result.SessionId, header.Id);

        var record = await db.Sessions.GetSessionAsync(result.SessionId);
        Assert.NotNull(record);
        Assert.Equal(DramaSessionStatus.Genesis, record!.Status);
        Assert.Equal(SceneImageProductionSchema.CurrentGeneration, header.SceneImageProductionSchemaGeneration);
        Assert.Equal(42L, record.SeedValue);
        Assert.Equal(ScenarioId, record.ScenarioId);
        Assert.Equal(-1, record.HeadStepIndex);

        var stored = JsonSerializer.Deserialize<SessionSettings>(record.SettingsJson, DramaJson.Options);
        Assert.NotNull(stored);
        Assert.Equal("none", stored!.Arrangement);
        Assert.Equal(GenesisMode.Review, stored.GenesisMode);
        Assert.Equal(2, stored.Intensity.Floor);

        Assert.Equal(RolePlayRoutes.GetDramaGenesis(result.SessionId), result.Route);
    }

    [Fact]
    public async Task Create_RejectsAnEmptyTitleWithANamedDiagnostic()
    {
        await using var db = await DramaTestDb.CreateAsync();
        var options = await DramaSessionCreation.LoadOptionsAsync(SeedStore(), Scenario());
        var settings = DramaSessionCreation.BuildSettings(
            options,
            tendencyInfluence: 0.5m,
            crossingPropensityScale: 1m,
            intensityFloor: 2,
            intensityCeiling: 5,
            intensityPin: null,
            tendencies: options.Tendencies,
            castControl: options.AgentControl,
            personaAgentId: GenesisTestData.Ken,
            arrangement: "none",
            genesisMode: GenesisMode.Review,
            autoPlay: false);

        var ex = await Assert.ThrowsAsync<DramaConfigurationException>(() => DramaSessionCreation.CreateAsync(
            new CapturingSessionService(),
            db.Sessions,
            scenarioId: ScenarioId,
            title: " ",
            personaCharacterId: GenesisTestData.Ken,
            personaName: "Ken",
            settings: settings,
            seedValue: 42));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("title", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void DramaSessionOptions_RequiresAnUnselectedEngineChoice()
    {
        var source = ReadShared("DramaSessionOptions.razor");

        Assert.Contains("DramaSessionOptionsMode.EngineChoice", source, StringComparison.Ordinal);
        Assert.Contains("DramaSessionOptionsMode.DramaStep", source, StringComparison.Ordinal);
        Assert.Contains("RolePlayEngineKind.Legacy", source, StringComparison.Ordinal);
        Assert.Contains("RolePlayEngineKind.Drama", source, StringComparison.Ordinal);
        Assert.Contains("id=\"engine-legacy\"", source, StringComparison.Ordinal);
        Assert.Contains("id=\"engine-drama\"", source, StringComparison.Ordinal);
        Assert.Contains("public RolePlayEngineKind? Engine", source, StringComparison.Ordinal);
        Assert.Contains("EngineChanged.InvokeAsync", source, StringComparison.Ordinal);
        Assert.Contains("ShowEngineRequired", source, StringComparison.Ordinal);

        // Nothing is preselected: no radio starts checked and the engine parameter has no default value.
        Assert.DoesNotContain("checked=\"true\"", source, StringComparison.Ordinal);
        Assert.DoesNotContain("Engine { get; set; } = RolePlayEngineKind", source, StringComparison.Ordinal);

        var page = ReadPage("RolePlayCreate.razor");
        Assert.Contains("private RolePlayEngineKind? _engineChoice;", page, StringComparison.Ordinal);
        Assert.Contains("if (_engineChoice is null)", page, StringComparison.Ordinal);
        Assert.Contains("_showEngineRequired = true;", page, StringComparison.Ordinal);
        Assert.Contains("\"Choose an engine to continue.\"", page, StringComparison.Ordinal);
        Assert.Contains("Mode=\"DramaSessionOptionsMode.EngineChoice\"", page, StringComparison.Ordinal);
        Assert.Contains("Mode=\"DramaSessionOptionsMode.DramaStep\"", page, StringComparison.Ordinal);
        Assert.Contains("EngineChanged=\"OnEngineChanged\"", page, StringComparison.Ordinal);
    }

    [Fact]
    public void DramaSessionOptions_ShowsEveryValuesSource()
    {
        var source = ReadShared("DramaSessionOptions.razor");

        Assert.Contains("DramaOptionSource.Scenario", source, StringComparison.Ordinal);
        Assert.Contains("DramaOptionSource.Default", source, StringComparison.Ordinal);
        Assert.Contains("DramaOptionSource.Operator", source, StringComparison.Ordinal);
        Assert.Contains("SourceLabel", source, StringComparison.Ordinal);
        Assert.Contains("SourceClass", source, StringComparison.Ordinal);
        Assert.Contains("_loadErrorCode", source, StringComparison.Ordinal);
        Assert.Contains("ScenarioEditorLink", source, StringComparison.Ordinal);
        Assert.Contains("_options.Rungs", source, StringComparison.Ordinal);
    }

    [Fact]
    public void DramaSessionOptions_CreatesTheSessionAndRoutesToGenesis()
    {
        var source = ReadShared("DramaSessionOptions.razor");

        Assert.Contains("DramaSessionCreation.BuildSettings", source, StringComparison.Ordinal);
        Assert.Contains("DramaSessionCreation.CreateAsync", source, StringComparison.Ordinal);
        // Every scenario's places come from its linked assets; there is no per-scenario opt-in flag.
        Assert.Contains("DramaLocationsProjector.ProjectAsync", source, StringComparison.Ordinal);
        Assert.DoesNotContain("DramaLocationsFromAssets", source, StringComparison.Ordinal);
        Assert.Contains("result.Route", source, StringComparison.Ordinal);
        Assert.Contains("RolePlayRoutes.GetDramaWorkspace", source, StringComparison.Ordinal);
        Assert.Contains("AutoAcceptGenesisAsync", source, StringComparison.Ordinal);
        Assert.Contains("disabled=\"@_creating\"", source, StringComparison.Ordinal);
    }

    [Fact]
    public void RolePlayCreate_KeepsTheLegacyFlow()
    {
        var page = ReadPage("RolePlayCreate.razor");

        // The legacy branch is untouched: the same request type, the same engine service, the same destinations.
        Assert.Contains("new CreateRolePlaySessionRequest", page, StringComparison.Ordinal);
        Assert.Contains("RolePlayEngine.CreateSessionAsync(request)", page, StringComparison.Ordinal);
        Assert.Contains("RolePlayRoutes.Sessions", page, StringComparison.Ordinal);
        Assert.Contains("RolePlayRoutes.GetWorkspace(created.Id)", page, StringComparison.Ordinal);
        Assert.Contains("_currentStep == 2 && _engineChoice != RolePlayEngineKind.Drama", page, StringComparison.Ordinal);
        Assert.Contains("_currentStep == 3 && _engineChoice != RolePlayEngineKind.Drama", page, StringComparison.Ordinal);
    }

    private static FakeDramaCatalogStore SeedStore(Func<ScenarioSetup>? setup = null, bool includeSetup = true)
    {
        var store = new FakeDramaCatalogStore();
        store.AddCurrent(
            CatalogKinds.EngineSettings,
            DramaSessionCreation.EngineSettingsEntryId,
            "Global",
            JsonSerializer.Serialize(GenesisTestData.Engine(), DramaJson.Options));
        store.AddCurrent(
            CatalogKinds.TimeframeProfile,
            "timeframe.party",
            "Global",
            JsonSerializer.Serialize(GenesisTestData.Timeframe(), DramaJson.Options));
        store.AddCurrent(
            CatalogKinds.IntensityRung,
            "rung.1",
            "Global",
            JsonSerializer.Serialize(Rung(1, "Soft"), DramaJson.Options));
        store.AddCurrent(
            CatalogKinds.IntensityRung,
            "rung.5",
            "Global",
            JsonSerializer.Serialize(Rung(5, "Explicit"), DramaJson.Options));

        if (includeSetup)
        {
            var payload = setup ?? (() => GenesisTestData.Setup());
            store.AddCurrent(
                CatalogKinds.ScenarioSetup,
                ScenarioId,
                "Scenario:" + ScenarioId,
                JsonSerializer.Serialize(payload(), DramaJson.Options));
        }

        return store;
    }

    private static IntensityRung Rung(int rung, string label)
        => new(
            rung,
            label,
            new IntensityDirectives("scene", "prose", "voice", "tone", "focus", "heat"),
            [],
            [],
            "phase-" + rung.ToString(System.Globalization.CultureInfo.InvariantCulture));

    private static Scenario Scenario()
        => new()
        {
            Id = ScenarioId,
            Name = "The Party",
            Characters =
            [
                new Character { Id = GenesisTestData.Becky, Name = "Becky", Role = "Wife" },
                new Character { Id = GenesisTestData.Ken, Name = "Ken", Role = "Husband" },
                new Character { Id = GenesisTestData.Dean, Name = "Dean", Role = "OtherMan" },
                new Character { Id = GenesisTestData.Host, Name = "Host", Role = "Background" },
            ],
        };

    private static string ReadPage(string fileName)
        => File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "DreamGenClone.Web", "Components", "Pages", fileName));

    private static string ReadShared(string fileName)
        => File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "DreamGenClone.Web", "Components", "Shared", "Drama", fileName));

    private sealed class CapturingSessionService : ISessionService
    {
        public List<RolePlaySession> Saved { get; } = [];

        public Task SaveRolePlaySessionAsync(RolePlaySession session, CancellationToken cancellationToken = default)
        {
            Saved.Add(session);
            return Task.CompletedTask;
        }

        public Task<RolePlaySession?> LoadRolePlaySessionAsync(string sessionId, CancellationToken cancellationToken = default)
            => Task.FromResult<RolePlaySession?>(Saved.FirstOrDefault(session => session.Id == sessionId));

        public Task SaveStorySessionAsync(StorySession session, CancellationToken cancellationToken = default)
            => throw new NotSupportedException("The Drama session-creation tests only save role-play headers.");

        public Task<StorySession?> LoadStorySessionAsync(string sessionId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException("The Drama session-creation tests only load role-play headers.");

        public Task<IReadOnlyList<SessionListItem>> GetSessionsByTypeAsync(
            string sessionType,
            CancellationToken cancellationToken = default)
            => throw new NotSupportedException("The Drama session-creation tests do not list sessions.");

        public Task<SessionExportEnvelope?> GetExportEnvelopeAsync(
            string sessionId,
            CancellationToken cancellationToken = default)
            => throw new NotSupportedException("The Drama session-creation tests do not export sessions.");

        public Task<bool> DeleteAsync(string sessionId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException("The Drama session-creation tests do not delete sessions.");
    }
}
