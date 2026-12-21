using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Application.StoryAnalysis;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Web.Application.RolePlay.Drama.Editors;
using DreamGenClone.Web.Domain.Scenarios;

namespace DreamGenClone.Tests.RolePlay.Drama.Editors;

/// <summary>
/// T-S2-54 scenario editor Drama card: the setup document is created from the scenario's own cast, saving appends a
/// <c>ScenarioSetup</c> version (never overwriting the current one), an invalid setup fails with the validator's named
/// message, and the card is descriptor/picker driven with no raw catalog ids in its source.
/// </summary>
public sealed class ScenarioDramaSetupTests
{
    private const string ScenarioIdValue = "the-party";
    private const string ScenarioScope = "Scenario:the-party";

    [Fact]
    public async Task LoadAsync_CreatesTheInitialSetup_FromTheScenarioCast()
    {
        var store = new FakeDramaCatalogStore();

        var model = await ScenarioDramaSetup.LoadAsync(store, BuildScenario());

        Assert.True(model.IsNew);
        Assert.Equal(ScenarioIdValue, model.EntryId);
        Assert.Equal(ScenarioScope, model.Scope);
        Assert.Equal(CatalogKinds.ScenarioSetup, model.Kind);
        Assert.Equal(3, model.GetRowIndexes("cast").Count);
        Assert.Equal("becky", model.GetText("cast[0].agentId"));
        // The persona is a per-session choice now: the scenario does not bake an operator into its cast, even when
        // DefaultPersonaCharacterId is set (it only preselects the session UI).
        Assert.Equal("Engine", model.GetText("cast[0].control"));
        Assert.Equal("true", model.GetText("cast[0].principal"));
        Assert.Equal("ken", model.GetText("cast[1].agentId"));
        Assert.Equal("Engine", model.GetText("cast[1].control"));
        Assert.Equal("host", model.GetText("cast[2].agentId"));
        Assert.Equal("false", model.GetText("cast[2].principal"));
        Assert.Empty(model.GetRowIndexes("pairs"));
        Assert.Empty(model.GetRowIndexes("locations"));
        Assert.Empty(model.GetRowIndexes("tendencies"));
    }

    [Fact]
    public void CreateInitialPayload_UsesEngineControlRegardlessOfTheStoredIsPersonaFlag()
    {
        var withoutFlag = BuildScenario();
        var withFlag = BuildScenario();
        withFlag.Characters[0].IsPersona = true;

        var without = ScenarioDramaSetup.CreateInitialPayload(ScenarioDramaSetup.CastSeeds(withoutFlag));
        var with = ScenarioDramaSetup.CreateInitialPayload(ScenarioDramaSetup.CastSeeds(withFlag));

        // The legacy stored flag is ignored in the Drama path: the same authoring document either way.
        Assert.Equal(without, with);

        using var document = JsonDocument.Parse(without);
        foreach (var row in document.RootElement.GetProperty("cast").EnumerateArray())
        {
            Assert.Equal("Engine", row.GetProperty("control").GetString());
        }
    }

    [Fact]
    public void CastSeeds_DanglingDefaultPersona_IsDramaConfiguration002()
    {
        var scenario = BuildScenario();
        scenario.DefaultPersonaCharacterId = "no-such-character";

        var ex = Assert.Throws<DramaConfigurationException>(() => ScenarioDramaSetup.CastSeeds(scenario));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("DefaultPersonaCharacterId", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task InvalidSetup_ShowsTheNamedValidationMessage_AndWritesNoVersion()
    {
        var store = new FakeDramaCatalogStore();
        var model = await ScenarioDramaSetup.LoadAsync(store, BuildScenario());

        var ex = await Assert.ThrowsAsync<DramaConfigurationException>(() => model.SaveAsync(store));

        Assert.Equal("DRAMA-SEED-001", ex.Code);
        Assert.Contains("timeframeId", ex.Message, StringComparison.Ordinal);
        Assert.Empty(await store.GetHistoryAsync(CatalogKinds.ScenarioSetup, ScenarioIdValue));
    }

    [Fact]
    public async Task SaveAsync_CreatesVersionOne_ThenAppendsANewVersion()
    {
        var store = new FakeDramaCatalogStore();
        var model = await ScenarioDramaSetup.LoadAsync(store, BuildScenario());
        FillRequiredFields(model);

        var first = await model.SaveAsync(store);

        Assert.Equal(1, first.Version);
        Assert.Equal(DramaCatalogOrigin.Operator, first.Origin);
        Assert.Equal(ScenarioScope, first.Scope);
        Assert.False(model.IsNew);
        Assert.Equal(1, model.CurrentVersion);

        var reloaded = await ScenarioDramaSetup.LoadAsync(store, BuildScenario());
        Assert.False(reloaded.IsNew);
        Assert.Equal(1, reloaded.CurrentVersion);
        reloaded.SetText("writingStyleId", "style.blunt");

        var second = await reloaded.SaveAsync(store);

        Assert.Equal(2, second.Version);
        var history = await store.GetHistoryAsync(CatalogKinds.ScenarioSetup, ScenarioIdValue);
        Assert.Equal(2, history.Count);
        Assert.Equal(1, history[0].Version);
        Assert.Equal(first.PayloadJson, history[0].PayloadJson);
        Assert.Contains("\"writingStyleId\":\"style.sultry\"", history[0].PayloadJson, StringComparison.Ordinal);
        Assert.Equal(2, history[1].Version);
        Assert.Contains("\"writingStyleId\":\"style.blunt\"", history[1].PayloadJson, StringComparison.Ordinal);

        var setup = Assert.IsType<ScenarioSetup>(
            PayloadSchemaValidator.Validate(CatalogKinds.ScenarioSetup, ScenarioIdValue, second.PayloadJson));
        Assert.Equal("timeframe.the-party", setup.TimeframeId);
        Assert.Equal("style.blunt", setup.WritingStyleId);
        Assert.Equal(3, setup.Cast.Count);
    }

    [Fact]
    public async Task LoadAsync_ReturnsTheExistingSetup_InsteadOfCreatingADuplicate()
    {
        var store = new FakeDramaCatalogStore();
        var model = await ScenarioDramaSetup.LoadAsync(store, BuildScenario());
        FillRequiredFields(model);
        await model.SaveAsync(store);

        var again = await ScenarioDramaSetup.LoadAsync(store, BuildScenario());

        Assert.False(again.IsNew);
        var active = await store.QueryAsync(CatalogKinds.ScenarioSetup, ScenarioScope, DramaCatalogStatus.Active);
        Assert.Single(active);
    }

    [Fact]
    public async Task LoadAsync_TwoActiveSetups_IsANamedConfigurationError()
    {
        var store = new FakeDramaCatalogStore();
        store.AddCurrent(CatalogKinds.ScenarioSetup, "setup-a", ScenarioScope, InitialSetupPayload());
        store.AddCurrent(CatalogKinds.ScenarioSetup, "setup-b", ScenarioScope, InitialSetupPayload());

        var ex = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => ScenarioDramaSetup.LoadAsync(store, BuildScenario()));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("more than one active", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Card_UsesTheDescriptorAndPickers_AndRendersNoRawIds()
    {
        var source = ReadDramaComponent("ScenarioDramaSetupCard.razor");

        Assert.Contains("DramaKindDescriptors.Get(CatalogKinds.ScenarioSetup)", source, StringComparison.Ordinal);
        Assert.Contains("<DramaField", source, StringComparison.Ordinal);
        Assert.Contains("<DramaPicker", source, StringComparison.Ordinal);
        Assert.Contains("ScenarioDramaSetup.LoadAsync", source, StringComparison.Ordinal);
        Assert.Contains("ScenarioDramaSetup.RoleOptionsAsync", source, StringComparison.Ordinal);
        Assert.Contains("_model.SaveAsync(Store)", source, StringComparison.Ordinal);
        Assert.Contains("DramaFieldPath.Row", source, StringComparison.Ordinal);
        Assert.DoesNotContain("<input type=\"text\"", source, StringComparison.Ordinal);
        Assert.DoesNotContain(">@entry.EntryId<", source, StringComparison.Ordinal);
        Assert.DoesNotContain("JsonSerializer", source, StringComparison.Ordinal);
    }

    /// <summary>
    /// D-151 (2026-12-01): removing a cast row must take the rows that named the agent with it. Left behind, they made
    /// a setup that saved and validated by shape but could not start a session (genesis refused it with GEN-011), which
    /// is exactly what happened when Sam was removed from the Party's cast.
    /// </summary>
    [Fact]
    public async Task RemoveCastMember_AlsoRemovesTheRowsThatNamedTheAgent()
    {
        var store = new FakeDramaCatalogStore();
        var model = await ScenarioDramaSetup.LoadAsync(store, BuildScenario());
        FillRequiredFields(model);

        model.AddRow("pairs");
        model.SetText("pairs[0].a", "becky");
        model.SetText("pairs[0].b", "host");
        model.SetTags("pairs[0].statedFacts", string.Empty);
        model.AddRow("pairs");
        model.SetText("pairs[1].a", "becky");
        model.SetText("pairs[1].b", "ken");
        model.SetTags("pairs[1].statedFacts", string.Empty);

        model.AddRow("couples");
        model.SetText("couples[0].a", "becky");
        model.SetText("couples[0].b", "ken");
        model.AddRow("couples[0].marriage.options");
        model.SetText("couples[0].marriage.options[0].presetId", "marriage.warm");

        model.AddRow("startPresence");
        model.SetText("startPresence[0].agentId", "becky");
        model.SetText("startPresence[0].locationId", "hallway");
        model.AddRow("startPresence");
        model.SetText("startPresence[1].agentId", "ken");
        model.SetText("startPresence[1].locationId", "hallway");

        // The setup WITH ken named everywhere is valid: the rows are only wrong once he is not cast.
        model.Validate();

        // Cast order is becky, ken, host (the scenario's own order); ken is row 1.
        var removed = ScenarioDramaSetup.RemoveCastMember(model, 1);

        Assert.Equal(1, removed.Pairs);
        Assert.Equal(1, removed.Couples);
        Assert.Equal(1, removed.StartPresence);
        Assert.True(removed.RemovedAnything);
        Assert.Contains("1 relationship row", removed.Describe(), StringComparison.Ordinal);
        Assert.Contains("1 marriage row", removed.Describe(), StringComparison.Ordinal);
        Assert.Contains("1 start-presence row", removed.Describe(), StringComparison.Ordinal);

        Assert.Equal(2, model.GetRowIndexes("cast").Count);
        Assert.Equal("becky", model.GetText("cast[0].agentId"));
        Assert.Equal("host", model.GetText("cast[1].agentId"));
        Assert.Single(model.GetRowIndexes("pairs"));
        Assert.Equal("host", model.GetText("pairs[0].b"));
        Assert.Empty(model.GetRowIndexes("couples"));
        Assert.Single(model.GetRowIndexes("startPresence"));
        Assert.Equal("becky", model.GetText("startPresence[0].agentId"));

        // The saved setup passes the same validator session creation runs.
        var saved = await model.SaveAsync(store);
        var setup = Assert.IsType<ScenarioSetup>(
            PayloadSchemaValidator.Validate(CatalogKinds.ScenarioSetup, ScenarioIdValue, saved.PayloadJson));
        Assert.Equal(2, setup.Cast.Count);
        Assert.Single(setup.Pairs);
        Assert.Empty(setup.Couples);
        Assert.Single(setup.StartPresence);
    }

    [Fact]
    public async Task RemoveCastMember_WithNoReferences_ReportsNothingRemoved()
    {
        var store = new FakeDramaCatalogStore();
        var model = await ScenarioDramaSetup.LoadAsync(store, BuildScenario());
        FillRequiredFields(model);

        var removed = ScenarioDramaSetup.RemoveCastMember(model, 2);

        Assert.False(removed.RemovedAnything);
        Assert.Equal(string.Empty, removed.Describe());
        Assert.Equal(2, model.GetRowIndexes("cast").Count);
    }

    [Fact]
    public void Card_ShowsTheValidationMessages()
    {
        var source = ReadDramaComponent("ScenarioDramaSetupCard.razor");

        Assert.Contains("_validationError", source, StringComparison.Ordinal);
        Assert.Contains("alert alert-warning", source, StringComparison.Ordinal);
        Assert.Contains("catch (DramaConfigurationException ex)", source, StringComparison.Ordinal);
        Assert.Contains("_model.Validate()", source, StringComparison.Ordinal);
    }

    [Fact]
    public void ScenarioEditor_HostsTheCardAfterTheStoryDirectionSection()
    {
        var root = TestRepositoryRoot.Find();
        var source = File.ReadAllText(Path.Combine(root, "DreamGenClone.Web", "Components", "Pages", "ScenarioEditor.razor"));

        var storyDirection = source.IndexOf("Story Direction, Intensity & Writing", StringComparison.Ordinal);
        var card = source.IndexOf("<ScenarioDramaSetupCard Scenario=\"@CurrentScenario\" />", StringComparison.Ordinal);
        var characters = source.IndexOf("<!-- Characters -->", StringComparison.Ordinal);

        Assert.True(storyDirection >= 0, "The legacy Story Direction card is missing.");
        Assert.True(card > storyDirection, "The Drama card must be placed after the Story Direction card.");
        Assert.True(characters > card, "The Drama card must be placed before the Characters card.");
    }

    private static string ReadDramaComponent(string fileName)
    {
        var root = TestRepositoryRoot.Find();
        return File.ReadAllText(Path.Combine(root, "DreamGenClone.Web", "Components", "Shared", "Drama", fileName));
    }

    private static void FillRequiredFields(DramaEditorModel model)
    {
        model.SetText("timeframeId", "timeframe.the-party");
        model.SetText("writingStyleId", "style.sultry");
        model.SetText("settingAnchor", "The party has just begun; guests are arriving; they are staying the night.");
        foreach (var index in model.GetRowIndexes("cast"))
        {
            model.SetText($"cast[{index}].role", "wife");
            model.SetText($"cast[{index}].characterDefinitionId", "char.becky");
        }

        // S2 (SCENE-FRAMING DESIGN E.1(b)): a scenario must declare the ambient states its scenes happen in, and the
        // always-matching default is an explicit declaration. The editor adds the row; the test fills it.
        model.AddRow("environments");
        model.SetText("environments[0].id", "party");
        model.SetText("environments[0].label", "The party");
        model.SetText("environments[0].traffic", "High");
        model.SetText("environments[0].discretion", "Critical");
        model.SetText("environments[0].opportunity", "Long");
        model.SetText("environments[0].when", "true");
        model.SetText("defaultEnvironmentId", "party");
    }

    private static string InitialSetupPayload()
        => """
            {"timeframeId":"timeframe.the-party","writingStyleId":"style.sultry","settingAnchor":"The party has just begun; guests are arriving; they are staying the night.","cast":[{"agentId":"becky","characterDefinitionId":"char.becky","role":"wife","control":"Engine","principal":true,"statedFacts":[]}],"pairs":[],"couples":[],"locations":[],"startPresence":[],"openingStoryletIds":[],"tendencies":[],"boundaryRuleIds":[],"environments":[{"id":"party","label":"The party","traffic":"high","discretion":"critical","opportunity":"long","when":"true"}],"defaultEnvironmentId":"party"}
            """;

    private static Scenario BuildScenario()
    {
        var scenario = new Scenario { Id = ScenarioIdValue, Name = "The Party" };
        scenario.Characters.Add(new Character { Id = "becky", Name = "Becky", Role = CharacterRoleCatalog.Wife });
        scenario.Characters.Add(new Character { Id = "ken", Name = "Ken", Role = CharacterRoleCatalog.Husband });
        scenario.Characters.Add(new Character { Id = "host", Name = "Host", Role = CharacterRoleCatalog.BackgroundCharacters });
        scenario.DefaultPersonaCharacterId = "becky";
        return scenario;
    }
}

