using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Editors;
using DreamGenClone.Tests.RolePlay.Drama.Genesis;
using DreamGenClone.Web.Application.RolePlay.Drama;
using DreamGenClone.Web.Domain.Scenarios;

namespace DreamGenClone.Tests.RolePlay.Drama.Ui;

/// <summary>
/// D-527 Phase 6 Slice 6B (I-67): verifies <see cref="DramaSessionOptionsModel"/> live per-<c>AgentId</c> preset and
/// 4-axis speech picker updates on add/remove, capacity and min-1 (<c>DQ-15=B</c>) enforcement, and the
/// <c>DramaSessionOptions.razor</c> UI contract.
/// </summary>
public sealed class DramaSessionOptionsTests
{
    private const string ScenarioId = GenesisTestData.ScenarioId;
    private const string SamGuid = "4684be8f-73d4-4599-bd9b-3369eddba7d3";
    private const string MarcusGuid = "7a1d5e21-8b42-4f93-a9a2-5d198a3c4e77";

    [Fact]
    public async Task LiveModel_AddAndRemoveOtherMan_DynamicallyUpdatesPerAgentIdPresetAndSpeechPickers()
    {
        var store = SeedStore(maxOtherMen: 2);
        var scenario = BuildScenario();
        var options = await DramaSessionCreation.LoadOptionsAsync(store, scenario);
        var model = new DramaSessionOptionsModel(options, personaAgentId: GenesisTestData.Ken);

        // Starts at 1 / 2 other men: Remove disabled (DQ-15=B), Add enabled.
        Assert.Equal(1, model.OtherManCount);
        Assert.Equal(2, model.MaxOtherMen);
        Assert.False(model.IsAtOtherManCapacity);
        Assert.False(model.CanRemoveOtherMan(GenesisTestData.Dean));
        Assert.DoesNotContain(model.Options.CastPresets, character => character.AgentId == SamGuid);

        // Pin Dean's presets and 4-axis speech.
        model.SetPersonalityPreset(GenesisTestData.Dean, "om.charmer");
        model.SetSexualSelfPreset(GenesisTestData.Dean, "sexself.high-libido");
        model.SetSpeechVocal(GenesisTestData.Dean, "4");
        model.SetSpeechExplicit(GenesisTestData.Dean, "2");
        model.SetSpeechAdoration(GenesisTestData.Dean, nameof(SpeechAdoration.Adore));
        model.SetSpeechHusbandReference(GenesisTestData.Dean, nameof(SpeechHusbandReference.Compare));

        // Add Sam from the library candidate pool -> immediately adds Sam's per-AgentId preset/speech row!
        var samCandidate = Assert.Single(model.CandidateOtherMen, c => c.AgentId == SamGuid);
        await model.AddOtherManAsync(
            store,
            scenario,
            new SessionOtherManAddition(samCandidate.AgentId, samCandidate.DisplayName, samCandidate.CharacterDefinitionId, "living-room"));

        Assert.Equal(2, model.OtherManCount);
        Assert.True(model.IsAtOtherManCapacity);
        Assert.True(model.CanRemoveOtherMan(GenesisTestData.Dean));
        Assert.True(model.CanRemoveOtherMan(SamGuid));
        Assert.DoesNotContain(model.CandidateOtherMen, c => c.AgentId == SamGuid);

        var samPresets = Assert.Single(model.Options.CastPresets, c => c.AgentId == SamGuid);
        Assert.Equal(DramaRoles.Other, samPresets.Role);
        Assert.Contains(samPresets.Personality, p => p.PresetId == "om.nice-guy");
        Assert.Contains(samPresets.Personality, p => p.PresetId == "om.charmer");
        Assert.DoesNotContain(samPresets.Personality, p => p.PresetId == "wife.devoted");
        Assert.NotNull(samPresets.SpeechAxes);
        Assert.Equal(SpeechHusbandReference.Mention, samPresets.SpeechAxes!.HusbandReference);

        // Choose distinct presets/speech for Sam independent of Dean!
        model.SetPersonalityPreset(SamGuid, "om.nice-guy");
        model.SetSexualSelfPreset(SamGuid, "sexself.balanced");
        model.SetSpeechVocal(SamGuid, "2");
        model.SetSpeechExplicit(SamGuid, "1");
        model.SetSpeechAdoration(SamGuid, nameof(SpeechAdoration.Praise));
        model.SetSpeechHusbandReference(SamGuid, nameof(SpeechHusbandReference.Mention));

        var overridesBeforeRemove = model.BuildPresetOverrides();
        Assert.NotNull(overridesBeforeRemove);
        Assert.Equal("om.charmer", overridesBeforeRemove![GenesisTestData.Dean].PersonalityPresetId);
        Assert.Equal("om.nice-guy", overridesBeforeRemove[SamGuid].PersonalityPresetId);
        Assert.Equal(SpeechHusbandReference.Compare, overridesBeforeRemove[GenesisTestData.Dean].SpeechHusbandReference);
        Assert.Equal(SpeechHusbandReference.Mention, overridesBeforeRemove[SamGuid].SpeechHusbandReference);

        // BuildSettings validates BOTH concrete AgentId overrides cleanly.
        var settings = DramaSessionCreation.BuildSettings(
            model.Options,
            tendencyInfluence: 0.5m,
            crossingPropensityScale: 1m,
            intensityFloor: 1,
            intensityCeiling: 5,
            intensityPin: null,
            tendencies: model.Options.Tendencies,
            castControl: model.Options.AgentControl,
            personaAgentId: model.PersonaAgentId,
            arrangement: "none",
            genesisMode: GenesisMode.Review,
            autoPlay: false,
            presetOverrides: overridesBeforeRemove);
        Assert.Equal("om.charmer", settings.PresetOverrides![GenesisTestData.Dean].PersonalityPresetId);
        Assert.Equal("om.nice-guy", settings.PresetOverrides[SamGuid].PersonalityPresetId);

        // Remove Sam -> his preset/speech row AND overrides disappear immediately, and he returns to candidates!
        await model.RemoveOtherManAsync(store, scenario, SamGuid);

        Assert.Equal(1, model.OtherManCount);
        Assert.False(model.IsAtOtherManCapacity);
        Assert.False(model.CanRemoveOtherMan(GenesisTestData.Dean));
        Assert.DoesNotContain(model.Options.CastPresets, c => c.AgentId == SamGuid);
        Assert.Contains(model.CandidateOtherMen, c => c.AgentId == SamGuid);
        Assert.Equal(string.Empty, model.GetPersonalityPreset(SamGuid));
        Assert.Equal(string.Empty, model.GetSpeechHusbandReference(SamGuid));

        var overridesAfterRemove = model.BuildPresetOverrides();
        Assert.NotNull(overridesAfterRemove);
        Assert.False(overridesAfterRemove!.ContainsKey(SamGuid));
        Assert.True(overridesAfterRemove.ContainsKey(GenesisTestData.Dean));
    }

    [Fact]
    public async Task LiveModel_EnforcesCapacityMinOneAndPersonaPinBounds()
    {
        var store = SeedStore(maxOtherMen: 2);
        var scenario = BuildScenario();
        var options = await DramaSessionCreation.LoadOptionsAsync(store, scenario);
        var model = new DramaSessionOptionsModel(options, personaAgentId: GenesisTestData.Ken);

        // Removing the sole other man fails DRAMA-CFG-002 (DQ-15=B).
        var minEx = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => model.RemoveOtherManAsync(store, scenario, GenesisTestData.Dean));
        Assert.Equal("DRAMA-CFG-002", minEx.Code);
        Assert.Contains("DQ-15=B", minEx.Message, StringComparison.Ordinal);

        // Add Sam (now at capacity 2 / 2).
        await model.AddOtherManAsync(
            store,
            scenario,
            new SessionOtherManAddition(SamGuid, "Sam", "char.sam", "living-room"));
        Assert.True(model.IsAtOtherManCapacity);

        // Adding Marcus past capacity 2 fails DRAMA-CFG-002 naming every cast ID.
        var capEx = await Assert.ThrowsAsync<DramaConfigurationException>(() => model.AddOtherManAsync(
            store,
            scenario,
            new SessionOtherManAddition(MarcusGuid, "Marcus", "char.marcus", "living-room")));
        Assert.Equal("DRAMA-CFG-002", capEx.Code);
        Assert.Contains(GenesisTestData.Dean, capEx.Message, StringComparison.Ordinal);
        Assert.Contains(SamGuid, capEx.Message, StringComparison.Ordinal);
        Assert.Contains(MarcusGuid, capEx.Message, StringComparison.Ordinal);

        // Pinning Sam as persona blocks removing Sam.
        model.PersonaAgentId = SamGuid;
        Assert.False(model.CanRemoveOtherMan(SamGuid));
        var personaEx = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => model.RemoveOtherManAsync(store, scenario, SamGuid));
        Assert.Equal("DRAMA-CFG-002", personaEx.Code);
        Assert.Contains("persona", personaEx.Message, StringComparison.OrdinalIgnoreCase);

        // Clearing persona lets us swap: remove Sam then add Marcus at 2/2!
        model.PersonaAgentId = GenesisTestData.Ken;
        await model.RemoveOtherManAsync(store, scenario, SamGuid);
        await model.AddOtherManAsync(
            store,
            scenario,
            new SessionOtherManAddition(MarcusGuid, "Marcus", "char.marcus", "living-room"));

        Assert.Equal(2, model.OtherManCount);
        Assert.Contains(model.Options.CastPresets, c => c.AgentId == MarcusGuid);
        Assert.DoesNotContain(model.Options.CastPresets, c => c.AgentId == SamGuid);
        Assert.Equal(3, model.CastEdits.Count);
    }

    [Fact]
    public void DramaSessionOptionsRazor_RendersStartingOtherMenControlsDynamicPresetsAndNoForbiddenOnInput()
    {
        var path = Path.Combine(
            TestRepositoryRoot.Find(),
            "DreamGenClone.Web",
            "Components",
            "Shared",
            "Drama",
            "DramaSessionOptions.razor");
        var source = File.ReadAllText(path);

        Assert.Contains("Starting Other Men", source, StringComparison.Ordinal);
        Assert.Contains("@_model.OtherManCount / @_model.MaxOtherMen", source, StringComparison.Ordinal);
        Assert.Contains("_model.CandidateOtherMen", source, StringComparison.Ordinal);
        Assert.Contains("_model.Locations", source, StringComparison.Ordinal);
        Assert.Contains("_model.RequiredPairPartners", source, StringComparison.Ordinal);
        Assert.Contains("_model.OriginTypes", source, StringComparison.Ordinal);
        Assert.Contains("OnAddOtherManAsync", source, StringComparison.Ordinal);
        Assert.Contains("OnRemoveOtherManAsync", source, StringComparison.Ordinal);
        Assert.Contains("_model.IsAtOtherManCapacity", source, StringComparison.Ordinal);
        Assert.Contains("_model.CanRemoveOtherMan(otherMan.AgentId)", source, StringComparison.Ordinal);
        Assert.Contains("_castEditErrorCode", source, StringComparison.Ordinal);
        Assert.Contains("@key=\"character.AgentId\"", source, StringComparison.Ordinal);
        Assert.Contains("DramaSessionCreation.ApplyCastEditsAsync", source, StringComparison.Ordinal);
        Assert.Contains("DramaSessionCreation.BuildPinnedCatalogJsonAsync", source, StringComparison.Ordinal);
        Assert.Contains("DramaSessionCreation.ResolveLibraryBodiesAsync", source, StringComparison.Ordinal);

        // Hard rule: no per-keystroke @oninput bindings on free-text boxes.
        Assert.DoesNotContain("@oninput", source, StringComparison.Ordinal);
        Assert.DoesNotContain("@bind:event=\"oninput\"", source, StringComparison.Ordinal);
    }

    private static FakeDramaCatalogStore SeedStore(int maxOtherMen)
    {
        var store = new FakeDramaCatalogStore();
        store.AddCurrent(CatalogKinds.EngineSettings, DramaSessionCreation.EngineSettingsEntryId, "Global", Payload(GenesisTestData.Engine()));
        store.AddCurrent(CatalogKinds.TimeframeProfile, "timeframe.party", "Global", Payload(GenesisTestData.Timeframe()));
        store.AddCurrent(CatalogKinds.IntensityRung, "rung.1", "Global", Payload(Rung(1, "Soft")));
        store.AddCurrent(CatalogKinds.IntensityRung, "rung.5", "Global", Payload(Rung(5, "Explicit")));
        store.AddCurrent(CatalogKinds.ScenarioSetup, ScenarioId, "Scenario:" + ScenarioId, Payload(GenesisTestData.Setup() with { MaxOtherMen = maxOtherMen }));
        store.AddCurrent(CatalogKinds.OriginType, GenesisTestData.OriginPreset, "Global", Payload(GenesisTestData.Origins()[GenesisTestData.OriginPreset]));

        foreach (var (entryId, roleId) in new[]
                 {
                     ("role.wife", "wife"),
                     ("role.husband", "husband"),
                     ("role.other-man", "other"),
                     ("role.background", "background"),
                 })
        {
            store.AddCurrent(CatalogKinds.RoleDefinition, entryId, "Global", Payload(new RoleDefinition(roleId, [], [], [], [])));
        }

        store.AddCurrent(CatalogKinds.CharacterPreset, "wife.devoted", "Global", Payload(Preset(PresetLayer.Personality, ["role.wife"])));
        store.AddCurrent(CatalogKinds.CharacterPreset, "husband.caring", "Global", Payload(Preset(PresetLayer.Personality, ["role.husband"])));
        store.AddCurrent(CatalogKinds.CharacterPreset, "om.charmer", "Global", Payload(Preset(PresetLayer.Personality, ["role.other-man"])));
        store.AddCurrent(CatalogKinds.CharacterPreset, "om.nice-guy", "Global", Payload(Preset(PresetLayer.Personality, ["role.other-man"])));
        store.AddCurrent(CatalogKinds.CharacterPreset, "sexself.balanced", "Global", Payload(Preset(PresetLayer.SexualSelf, [])));
        store.AddCurrent(CatalogKinds.CharacterPreset, "sexself.high-libido", "Global", Payload(Preset(PresetLayer.SexualSelf, [])));

        store.AddCurrent(CatalogKinds.CharacterDefinition, "char.dean", "Global", Payload(OtherManDef(
            "dean-template-guid",
            "om.charmer",
            new SpeechProfile(2, 5, 1, 3, SpeechAdoration.Adore, SpeechHusbandReference.Compare))));
        store.AddCurrent(CatalogKinds.CharacterDefinition, "char.sam", "Global", Payload(OtherManDef(
            SamGuid,
            "om.nice-guy",
            new SpeechProfile(1, 3, 0, 2, SpeechAdoration.Praise, SpeechHusbandReference.Mention))));
        store.AddCurrent(CatalogKinds.CharacterDefinition, "char.marcus", "Global", Payload(OtherManDef(
            MarcusGuid,
            "om.charmer",
            new SpeechProfile(1, 4, 0, 2, SpeechAdoration.Praise, SpeechHusbandReference.None))));

        return store;
    }

    private static CharacterDefinition OtherManDef(string refGuid, string presetId, SpeechProfile speech)
        => new(
            new CharacterIdentity(CharacterIdentitySource.LegacyCharacterTemplate, refGuid),
            new CharacterPresets(
                new PresetOptions([new PresetOption(presetId, 1m)]),
                new PresetOptions([new PresetOption("sexself.balanced", 1m)]),
                null),
            null,
            [],
            [],
            "voice",
            null,
            null,
            null,
            speech);

    private static CharacterPreset Preset(PresetLayer layer, IReadOnlyList<string> roles)
        => new(layer, roles, [], null, null, null, null, null, null, null);

    private static IntensityRung Rung(int rung, string label)
        => new(
            rung,
            label,
            new IntensityDirectives("scene", "prose", "voice", "tone", "focus", "heat"),
            [],
            [],
            "phase-" + rung,
            SpeechExplicitnessCeiling: rung >= 5 ? 3 : 0);

    private static Scenario BuildScenario()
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

    private static string Payload<T>(T payload) => JsonSerializer.Serialize(payload, DramaJson.Options);
}
