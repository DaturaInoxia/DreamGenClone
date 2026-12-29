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
    public async Task BuildSettings_WithoutAProfileChoice_DefaultsToStrict()
    {
        // GROK-PROSE-FIRST (2026-12-28): the creation step selects Strict initially; a caller that states no profile
        // gets the explicit Strict profile, never a missing policy.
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

        Assert.Equal("verifier.default", settings.VerificationProfileId);
        Assert.Equal(0, settings.SettingsRevision);
    }

    [Fact]
    public async Task BuildSettings_PersistsTheExplicitProfileChoice()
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
            autoPlay: false,
            verificationProfileId: "verifier.prose-first");

        Assert.Equal("verifier.prose-first", settings.VerificationProfileId);
    }

    [Fact]
    public async Task BuildSettings_RejectsABlankProfileChoice()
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
            personaAgentId: null,
            arrangement: "none",
            genesisMode: GenesisMode.Review,
            autoPlay: false,
            verificationProfileId: " "));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("verificationProfile", ex.Message, StringComparison.Ordinal);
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
    public void DramaSessionOptions_RendersTheNoteInsteadOfTheTable_WhenTheScenarioDeclaresNoThemes()
    {
        // THEME-MODEL MIGRATION (2026-11-24): the create screen no longer offers a tendency table for a scenario that
        // declares none (the Party now declares none). The empty list is the model's default, so the screen says so and
        // shows nothing to choose; a scenario that DOES declare a lean shows it as an optional nudge, never a choice.
        var source = ReadShared("DramaSessionOptions.razor");

        Assert.Contains("Themes emerge from the cast; there is nothing to choose.", source, StringComparison.Ordinal);
        Assert.Contains("if (_tendencies.Count == 0)", source, StringComparison.Ordinal);
        Assert.Contains("Theme <span class=\"badge bg-secondary\">Optional</span>", source, StringComparison.Ordinal);
        Assert.Contains("Theme influence <span class=\"badge bg-secondary\">Optional</span>", source, StringComparison.Ordinal);
        Assert.Contains("never gates a theme", source, StringComparison.Ordinal);

        // The table lives ONLY in the else branch: the empty branch is a note and no table.
        var emptyBranchStart = source.IndexOf("if (_tendencies.Count == 0)", StringComparison.Ordinal);
        Assert.True(emptyBranchStart >= 0, "the empty-tendency branch is missing");
        var emptyBranchEnd = source.IndexOf("else", emptyBranchStart, StringComparison.Ordinal);
        Assert.True(emptyBranchEnd > emptyBranchStart, "the empty-tendency branch has no else");
        var emptyBranch = source[emptyBranchStart..emptyBranchEnd];
        Assert.DoesNotContain("<table", emptyBranch, StringComparison.Ordinal);
        Assert.DoesNotContain("OnTendencyWeightChanged", emptyBranch, StringComparison.Ordinal);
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

    [Fact]
    public async Task LoadOptions_OffersPerCharacterPresets_FilteredByRole()
    {
        var options = await DramaSessionCreation.LoadOptionsAsync(SeedStoreWithPresets(), Scenario());

        var becky = options.CastPresets.Single(character => character.AgentId == GenesisTestData.Becky);
        Assert.Contains(becky.Personality, preset => preset.PresetId == "wife.devoted");
        Assert.Contains(becky.Personality, preset => preset.PresetId == "wife.reserved");
        Assert.DoesNotContain(becky.Personality, preset => preset.PresetId == "husband.caring");
        Assert.Contains(becky.SexualSelf, preset => preset.PresetId == "sexself.high-libido");
        Assert.All(becky.Personality, preset => Assert.False(string.IsNullOrWhiteSpace(preset.Label)));

        var ken = options.CastPresets.Single(character => character.AgentId == GenesisTestData.Ken);
        Assert.Contains(ken.Personality, preset => preset.PresetId == "husband.caring");
        Assert.DoesNotContain(ken.Personality, preset => preset.PresetId == "wife.devoted");
    }

    [Fact]
    public async Task BuildSettings_RecordsTheChosenPresets_AndLeavesTheOthersToGenesis()
    {
        var options = await DramaSessionCreation.LoadOptionsAsync(SeedStoreWithPresets(), Scenario());
        var overrides = new SortedDictionary<string, SessionPresetOverride>(StringComparer.Ordinal)
        {
            [GenesisTestData.Becky] = new SessionPresetOverride("wife.reserved", "sexself.high-libido"),
            [GenesisTestData.Ken] = new SessionPresetOverride(null, "sexself.balanced"),
        };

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
            autoPlay: false,
            presetOverrides: overrides);

        Assert.NotNull(settings.PresetOverrides);
        var becky = settings.PresetOverrides![GenesisTestData.Becky];
        Assert.Equal("wife.reserved", becky.PersonalityPresetId);
        Assert.Equal("sexself.high-libido", becky.SexualSelfPresetId);
        var ken = settings.PresetOverrides[GenesisTestData.Ken];
        Assert.Null(ken.PersonalityPresetId);
        Assert.Equal("sexself.balanced", ken.SexualSelfPresetId);
        Assert.DoesNotContain(GenesisTestData.Dean, settings.PresetOverrides.Keys);
    }

    [Fact]
    public async Task LoadOptions_OffersTheCastMembersSpeechAxes_AndPinsThemPerAxis()
    {
        // D-437 (Â§0 ruling 11, amended 2026-12-18) / D-512 (2026-12-20): the creation step offers the standing
        // profile's axes â€” the vocal and explicit ranges and the role-relative adoration allowance â€” and each pin is
        // validated against its axis.
        var standing = new SpeechProfile(0, 3, 0, 2, SpeechAdoration.Compare, SpeechHusbandReference.None);
        var store = SeedStoreWithPresets();
        store.AddCurrent(
            CatalogKinds.CharacterDefinition,
            "char.becky",
            "Global",
            Payload(new CharacterDefinition(
                new CharacterIdentity(CharacterIdentitySource.ScenarioCharacter, null),
                new CharacterPresets(
                    new PresetOptions([new PresetOption("wife.devoted", 1m)]),
                    new PresetOptions([new PresetOption("sexself.balanced", 1m)]),
                    null),
                null,
                [],
                [],
                "voice",
                null,
                null,
                null,
                standing)));

        var options = await DramaSessionCreation.LoadOptionsAsync(store, Scenario());

        var becky = options.CastPresets.Single(character => character.AgentId == GenesisTestData.Becky);
        Assert.NotNull(becky.SpeechAxes);
        Assert.Equal(standing, becky.SpeechAxes);

        // Each axis pins independently: the vocal and explicit values inside the standing range, the adoration
        // allowance at or below the authored ladder.
        var overrides = new SortedDictionary<string, SessionPresetOverride>(StringComparer.Ordinal)
        {
            [GenesisTestData.Becky] = new SessionPresetOverride(null, null, 2, 2, SpeechAdoration.Praise),
        };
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
            autoPlay: false,
            presetOverrides: overrides);

        Assert.NotNull(settings.PresetOverrides);
        var pinned = settings.PresetOverrides![GenesisTestData.Becky];
        Assert.Equal(2, pinned.SpeechVocal);
        Assert.Equal(2, pinned.SpeechExplicit);
        Assert.Equal(SpeechAdoration.Praise, pinned.SpeechAdoration);
        Assert.Null(pinned.PersonalityPresetId);

        // A value outside an axis's range is a named rejection, never a silent clamp.
        var outside = new SortedDictionary<string, SessionPresetOverride>(StringComparer.Ordinal)
        {
            [GenesisTestData.Becky] = new SessionPresetOverride(null, null, 5, null, null),
        };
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
            arrangement: "none",
            genesisMode: GenesisMode.Review,
            autoPlay: false,
            presetOverrides: outside));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("speechVocal", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task LoadOptions_OffersTheOtherMansHusbandReference_AndRejectsAPinAboveTheAllowance()
    {
        // D-525: the other man's fourth axis reaches the creation step and the per-axis pin validation. Compare is
        // within his ladder and at the authored allowance, so pinning Compare is allowed; a pin above the authored
        // allowance is a named rejection.
        var standing = new SpeechProfile(2, 5, 1, 3, SpeechAdoration.Adore, SpeechHusbandReference.Compare);
        var store = SeedStoreWithPresets();
        store.AddCurrent(
            CatalogKinds.CharacterDefinition,
            "char.dean",
            "Global",
            Payload(new CharacterDefinition(
                new CharacterIdentity(CharacterIdentitySource.ScenarioCharacter, null),
                new CharacterPresets(
                    new PresetOptions([new PresetOption("wife.devoted", 1m)]),
                    new PresetOptions([new PresetOption("sexself.balanced", 1m)]),
                    null),
                null,
                [],
                [],
                "voice",
                null,
                null,
                null,
                standing)));

        var options = await DramaSessionCreation.LoadOptionsAsync(store, Scenario());
        var dean = options.CastPresets.Single(character => character.AgentId == GenesisTestData.Dean);
        Assert.NotNull(dean.SpeechAxes);
        Assert.Equal(SpeechHusbandReference.Compare, dean.SpeechAxes!.HusbandReference);

        var accepted = new SortedDictionary<string, SessionPresetOverride>(StringComparer.Ordinal)
        {
            [GenesisTestData.Dean] = new SessionPresetOverride(
                null, null, null, null, null, SpeechHusbandReference.Compare),
        };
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
            autoPlay: false,
            presetOverrides: accepted);
        Assert.Equal(
            SpeechHusbandReference.Compare,
            settings.PresetOverrides![GenesisTestData.Dean].SpeechHusbandReference);

        var lowerStanding = standing with { HusbandReference = SpeechHusbandReference.Mention };
        store.AddCurrent(
            CatalogKinds.CharacterDefinition,
            "char.dean",
            "Global",
            Payload(new CharacterDefinition(
                new CharacterIdentity(CharacterIdentitySource.ScenarioCharacter, null),
                new CharacterPresets(
                    new PresetOptions([new PresetOption("wife.devoted", 1m)]),
                    new PresetOptions([new PresetOption("sexself.balanced", 1m)]),
                    null),
                null,
                [],
                [],
                "voice",
                null,
                null,
                null,
                lowerStanding)));
        var limited = await DramaSessionCreation.LoadOptionsAsync(store, Scenario());
        var outside = new SortedDictionary<string, SessionPresetOverride>(StringComparer.Ordinal)
        {
            [GenesisTestData.Dean] = new SessionPresetOverride(
                null, null, null, null, null, SpeechHusbandReference.Compare),
        };
        var ex = Assert.Throws<DramaConfigurationException>(() => DramaSessionCreation.BuildSettings(
            limited,
            tendencyInfluence: 0.5m,
            crossingPropensityScale: 1m,
            intensityFloor: 2,
            intensityCeiling: 5,
            intensityPin: null,
            tendencies: limited.Tendencies,
            castControl: limited.AgentControl,
            personaAgentId: GenesisTestData.Ken,
            arrangement: "none",
            genesisMode: GenesisMode.Review,
            autoPlay: false,
            presetOverrides: outside));
        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("speechHusbandReference", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task LoadOptions_CharactersWithoutAxes_OfferNoSpeechChoice()
    {
        var options = await DramaSessionCreation.LoadOptionsAsync(SeedStoreWithPresets(), Scenario());

        var ken = options.CastPresets.Single(character => character.AgentId == GenesisTestData.Ken);
        Assert.Null(ken.SpeechAxes);
    }

    [Fact]
    public async Task BuildSettings_RejectsAPresetTheCastMemberCannotChoose()
    {
        var options = await DramaSessionCreation.LoadOptionsAsync(SeedStoreWithPresets(), Scenario());
        var overrides = new SortedDictionary<string, SessionPresetOverride>(StringComparer.Ordinal)
        {
            [GenesisTestData.Becky] = new SessionPresetOverride("husband.caring", null),
        };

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
            arrangement: "none",
            genesisMode: GenesisMode.Review,
            autoPlay: false,
            presetOverrides: overrides));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("husband.caring", ex.Message, StringComparison.Ordinal);
        Assert.Contains("wife", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void DramaSessionOptions_OffersThePerCharacterPresetPickers()
    {
        var source = ReadShared("DramaSessionOptions.razor");

        Assert.Contains("Character presets", source, StringComparison.Ordinal);
        Assert.Contains("_options.CastPresets", source, StringComparison.Ordinal);
        Assert.Contains("Personality preset", source, StringComparison.Ordinal);
        Assert.Contains("Sexual-self preset", source, StringComparison.Ordinal);
        Assert.Contains("OnPersonalityPresetChanged", source, StringComparison.Ordinal);
        Assert.Contains("OnSexualSelfPresetChanged", source, StringComparison.Ordinal);
        Assert.Contains("(Genesis draws)", source, StringComparison.Ordinal);
        Assert.Contains("Husband reference", source, StringComparison.Ordinal);
        Assert.Contains("_speechHusbandReference", source, StringComparison.Ordinal);
        Assert.Contains("OnSpeechHusbandReferenceChanged", source, StringComparison.Ordinal);
        Assert.Contains("BuildPresetOverrides()", source, StringComparison.Ordinal);
    }

    private static FakeDramaCatalogStore SeedStoreWithPresets()
    {
        var store = SeedStore();
        foreach (var (entryId, roleId) in new[]
                 {
                     ("role.wife", "wife"),
                     ("role.husband", "husband"),
                     ("role.other-man", "other"),
                     ("role.background", "background"),
                 })
        {
            store.AddCurrent(
                CatalogKinds.RoleDefinition,
                entryId,
                "Global",
                Payload(new RoleDefinition(roleId, [], [], [], [])));
        }

        store.AddCurrent(
            CatalogKinds.CharacterPreset,
            "wife.devoted",
            "Global",
            Payload(Preset(PresetLayer.Personality, ["role.wife"])));
        store.AddCurrent(
            CatalogKinds.CharacterPreset,
            "wife.reserved",
            "Global",
            Payload(Preset(PresetLayer.Personality, ["role.wife"])));
        store.AddCurrent(
            CatalogKinds.CharacterPreset,
            "husband.caring",
            "Global",
            Payload(Preset(PresetLayer.Personality, ["role.husband"])));
        store.AddCurrent(
            CatalogKinds.CharacterPreset,
            "sexself.balanced",
            "Global",
            Payload(Preset(PresetLayer.SexualSelf, [])));
        store.AddCurrent(
            CatalogKinds.CharacterPreset,
            "sexself.high-libido",
            "Global",
            Payload(Preset(PresetLayer.SexualSelf, [])));
        return store;
    }

    private static string Payload<T>(T payload) => JsonSerializer.Serialize(payload, DramaJson.Options);

    private static CharacterPreset Preset(PresetLayer layer, IReadOnlyList<string> roles)
        => new(layer, roles, [], null, null, null, null, null, null, null);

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
            "phase-" + rung.ToString(System.Globalization.CultureInfo.InvariantCulture),
            // D-437: the rung's authored explicit-dialogue ceiling (the ruled X map), required by the validator.
            SpeechExplicitnessCeiling: rung >= 5 ? 3 : rung >= 4 ? 2 : rung >= 2 ? 1 : 0);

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
