using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Web.Application.RolePlay.Drama.Editors;

namespace DreamGenClone.Tests.RolePlay.Drama.Editors;

/// <summary>
/// T-S2-51/52 wiring tests. They exercise the services the purpose-built editors drive — the layout, the preview wiring,
/// the catalog reads (labels, counts, layer filtering, the engine cap), the fact-pattern targets, the ending repertoire,
/// and the composite controls — against real payloads and a real <see cref="DramaEditorModel"/>, so the wiring the Razor
/// cannot be unit-tested for is still asserted.
/// </summary>
public sealed class PurposeBuiltEditorWiringTests
{
    [Fact]
    public void EveryLayout_CoversEveryDescriptorPropertyExactlyOnce()
    {
        foreach (var layout in PurposeBuiltEditors.All.Values)
        {
            var descriptor = DramaKindDescriptors.Get(layout.CatalogKind);

            var expected = descriptor.Sections
                .SelectMany(section => section.Fields)
                .Select(field => DramaFieldPath.Root(field.JsonPath))
                .Distinct(StringComparer.Ordinal)
                .OrderBy(root => root, StringComparer.Ordinal)
                .ToList();

            var claimed = layout.Cards.SelectMany(card => card.FieldPaths).ToList();
            var actual = claimed
                .Distinct(StringComparer.Ordinal)
                .OrderBy(root => root, StringComparer.Ordinal)
                .ToList();

            Assert.Equal(expected, actual);
            Assert.Equal(claimed.Count, actual.Count);
            foreach (var card in layout.Cards)
            {
                Assert.False(string.IsNullOrWhiteSpace(card.Title));
                Assert.False(string.IsNullOrWhiteSpace(card.Help));
            }
        }
    }

    [Fact]
    public void EveryLayout_NamesOnlyPreviewsThePanelRenders_AndTheKindDescriptorNames()
    {
        foreach (var layout in PurposeBuiltEditors.All.Values)
        {
            var descriptor = DramaKindDescriptors.Get(layout.CatalogKind);
            Assert.NotEmpty(layout.PreviewKinds);
            foreach (var preview in layout.PreviewKinds)
            {
                Assert.True(PurposeBuiltPreviews.PanelRenders(preview), $"{layout.CatalogKind}: the panel has no '{preview}' card.");
                Assert.True(
                    descriptor.Previews.Contains(preview, StringComparer.Ordinal)
                        || string.Equals(preview, DramaPreviewKinds.UsedBy, StringComparison.Ordinal),
                    $"{layout.CatalogKind}: the descriptor does not name '{preview}'.");
            }
        }
    }

    [Fact]
    public void FactPatternOverride_IsCelInTheRecognizerContext()
    {
        var layout = PurposeBuiltEditors.Get(CatalogKinds.ArcRecognizer);
        var field = PurposeBuiltEditors.FactPatternField(layout);

        Assert.Equal(DramaFieldEditor.Cel, field.Editor);
        Assert.Equal(DramaCelContext.ArcRecognizer, field.CelContext);
        Assert.Equal("factPattern", field.JsonPath);
        CelParser.Parse(field.Example);
    }

    [Fact]
    public void StoryletWiring_BuildsTheEditedEntryAndTheTaskPreviews()
    {
        var model = Model(CatalogKinds.Storylet, Payloads.Storylet, "becky.seek-attention");
        var wiring = PurposeBuiltPreviews.For(model);

        Assert.Equal(
            new[]
            {
                DramaPreviewKinds.EligibleNow,
                DramaPreviewKinds.SelectionSimulator,
                DramaPreviewKinds.Propensity,
                DramaPreviewKinds.HeadlessWhatIf,
                DramaPreviewKinds.UsedBy,
            },
            wiring.Previews);
        Assert.Equal("Test Storylet", wiring.EntryLabel);
        Assert.NotNull(wiring.EditedEntry);
        Assert.Equal("becky.seek-attention", wiring.EditedEntry!.EntryId);
        Assert.Equal(1, wiring.EditedEntry.Version);
        Assert.Contains("\"initiator\"", wiring.EditedEntry.PayloadJson, StringComparison.Ordinal);
        Assert.Null(wiring.ResolvedCel);
    }

    [Fact]
    public async Task NewEntryWiring_HasNoEditedEntryToCompare()
    {
        var store = new FakeDramaCatalogStore();
        store.AddCurrent(CatalogKinds.Storylet, "template.storylet", "Global", Payloads.Storylet, "Template storylet");
        var template = await store.GetCurrentAsync(CatalogKinds.Storylet, "template.storylet");
        Assert.NotNull(template);

        var model = DramaEditorModel.ForNew(DramaKindDescriptors.Get(CatalogKinds.Storylet), template!, "Global");
        var wiring = PurposeBuiltPreviews.For(model);

        Assert.Null(wiring.EditedEntry);
        Assert.Equal("Template storylet", wiring.EntryLabel);
        Assert.Null(wiring.ResolvedCel);
    }

    [Fact]
    public void NonStoryletWiring_HasNoEditedEntry()
    {
        var model = Model(CatalogKinds.ArcRecognizer, Payloads.ArcRecognizer, "arc.affair");
        var wiring = PurposeBuiltPreviews.For(model);

        Assert.Equal(new[] { DramaPreviewKinds.UsedBy }, wiring.Previews);
        Assert.Null(wiring.EditedEntry);
    }

    [Fact]
    public async Task ActiveAsync_ResolvesAScenarioOverrideOverTheGlobalEntry()
    {
        var store = new FakeDramaCatalogStore();
        store.AddCurrent(CatalogKinds.Storylet, "world.arrival", "Global", Payloads.Storylet, "Global arrival");
        store.AddCurrent(CatalogKinds.Storylet, "world.arrival", "Scenario:party", Payloads.Storylet, "Party arrival");
        store.AddCurrent(CatalogKinds.Storylet, "world.departure", "Global", Payloads.Storylet, "Departure");

        var entries = await PurposeBuiltCatalog.ActiveAsync(store, CatalogKinds.Storylet, "Scenario:party");

        Assert.Equal(2, entries.Count);
        Assert.Equal(new[] { "Departure", "Party arrival" }, entries.Select(entry => entry.Title));
    }

    [Fact]
    public async Task LoadModelAsync_MissingTemplate_ThrowsNamedDiagnostic()
    {
        var store = new FakeDramaCatalogStore();
        var ex = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => PurposeBuiltCatalog.LoadModelAsync(store, CatalogKinds.Storylet, null, "missing.template", "Global"));

        Assert.Equal("DRAMA-CFG-001", ex.Code);
    }

    [Fact]
    public async Task LoadModelAsync_NewEntry_CopiesTheTemplate()
    {
        var store = new FakeDramaCatalogStore();
        store.AddCurrent(CatalogKinds.TendencyBundle, "tendency.template", "Global", Payloads.Tendency, "Template tendency");

        var model = await PurposeBuiltCatalog.LoadModelAsync(
            store, CatalogKinds.TendencyBundle, null, "tendency.template", "Scenario:party");

        Assert.True(model.IsNew);
        Assert.Equal("Scenario:party", model.Scope);
        Assert.Equal("Template tendency", model.Title);
        Assert.Equal("1.5", model.GetNumberText("tagWeights[0].weight"));
    }

    [Fact]
    public void PresetsForLayer_OffersOnlyPresetsOfThatLayer()
    {
        var store = new FakeDramaCatalogStore();
        var personality = store.AddCurrent(CatalogKinds.CharacterPreset, "wife.devoted", "Global", Payloads.PersonalityPreset, "Devoted wife");
        var marriage = store.AddCurrent(CatalogKinds.CharacterPreset, "marriage.warm", "Global", Payloads.MarriagePreset, "Warm marriage");

        var forLayer = PurposeBuiltCatalog.PresetsForLayer([personality, marriage], PresetLayer.Personality);

        var preset = Assert.Single(forLayer);
        Assert.Equal("wife.devoted", preset.EntryId);
        Assert.Equal("Devoted wife", preset.Title);
        Assert.Equal(PresetLayer.Personality, preset.Layer);
    }

    [Fact]
    public void Basins_SpellTheClosingKeysAndLabelTheUnnamedBasin()
    {
        var store = new FakeDramaCatalogStore();
        var entry = store.AddCurrent(CatalogKinds.ArcRecognizer, "arc.affair", "Global", Payloads.ArcRecognizer, "The affair");
        var choices = PurposeBuiltCatalog.Recognizers([entry]);
        var basins = PurposeBuiltCatalog.Basins(choices);

        Assert.Equal(3, basins.Count);
        Assert.Contains(basins, basin => basin.Key == "arc.affair:flare");
        Assert.Contains(basins, basin => basin.Key == "arc.affair:unnamed");
        foreach (var basin in basins)
        {
            Assert.StartsWith("The affair — ", basin.Label, StringComparison.Ordinal);
            Assert.DoesNotContain("arc.affair:", basin.Label, StringComparison.Ordinal);
        }

        var unnamed = basins.Single(basin => basin.BasinId == "unnamed");
        Assert.Equal("The affair — Whatever happens", unnamed.Label);
    }

    [Fact]
    public void Milestones_AreLabelledWithTheirRecognizer()
    {
        var store = new FakeDramaCatalogStore();
        var entry = store.AddCurrent(CatalogKinds.ArcRecognizer, "arc.affair", "Global", Payloads.ArcRecognizer, "The affair");
        var milestones = PurposeBuiltCatalog.Milestones(PurposeBuiltCatalog.Recognizers([entry]));

        var milestone = Assert.Single(milestones);
        Assert.Equal("first-kiss", milestone.MilestoneId);
        Assert.Equal("The affair — They kiss", milestone.Label);
    }

    [Fact]
    public void TagTerms_CountStoryletsWeighTendenciesAndNameAgendaRoles()
    {
        var store = new FakeDramaCatalogStore();
        var storylet = store.AddCurrent(CatalogKinds.Storylet, "becky.seek-attention", "Global", Payloads.Storylet, "Seek attention");
        var tendency = store.AddCurrent(CatalogKinds.TendencyBundle, "tendency.brief", "Global", Payloads.Tendency, "Brief affair");
        var role = store.AddCurrent(CatalogKinds.RoleDefinition, "role.wife", "Global", Payloads.RoleDefinition, "Wife role");

        var terms = PurposeBuiltCatalog.TagTerms(
            ["flirtation", "unused"],
            PurposeBuiltCatalog.Storylets([storylet]),
            PurposeBuiltCatalog.Tendencies([tendency]),
            PurposeBuiltCatalog.AgendaRoles([role]));

        Assert.Equal(2, terms.Count);

        var flirtation = terms[0];
        Assert.Equal("flirtation", flirtation.Tag);
        var tagged = Assert.Single(flirtation.Storylets);
        Assert.Equal("Seek attention", tagged.Title);
        var weight = Assert.Single(flirtation.Tendencies);
        Assert.Equal("Brief affair", weight.Title);
        Assert.Equal(1.5m, weight.Weight);
        Assert.Equal(new[] { "Wife role" }, flirtation.AgendaRoles);

        var unused = terms[1];
        Assert.Empty(unused.Storylets);
        Assert.Empty(unused.Tendencies);
        Assert.Empty(unused.AgendaRoles);
    }

    [Fact]
    public void EngineCap_ReadsTheEngineEntry_AndReportsAbsenceWithoutSubstituting()
    {
        var store = new FakeDramaCatalogStore();
        var engine = store.AddCurrent(CatalogKinds.EngineSettings, "engine", "Global", Payloads.EngineSettings, "Engine");

        var cap = PurposeBuiltCatalog.EngineCap([engine]);

        Assert.NotNull(cap);
        Assert.Equal(0.5m, cap!.Cap);
        Assert.Equal(1, cap.Version);
        Assert.Null(PurposeBuiltCatalog.EngineCap([]));
    }

    [Fact]
    public void CharacterDefinition_OffersTheHusbandReferenceAxis_InTheSpeechProfileAndOptions()
    {
        var descriptor = DramaKindDescriptors.Get(CatalogKinds.CharacterDefinition);
        var fields = descriptor.Sections.SelectMany(section => section.Fields).ToList();
        string[] bands = ["None", "Mention", "Compare", "Claim"];

        var profile = Assert.Single(fields, field => field.JsonPath == "speechProfile.husbandReference");
        Assert.Equal(DramaFieldEditor.Enum, profile.Editor);
        Assert.Equal(bands, profile.EnumValues);

        var optionsList = Assert.Single(fields, field => field.JsonPath == "speechOptions");
        Assert.NotNull(optionsList.Fields);
        var option = Assert.Single(optionsList.Fields!, field => field.JsonPath == "husbandReference");
        Assert.Equal(DramaFieldEditor.Enum, option.Editor);
        Assert.Equal(bands, option.EnumValues);
    }

    [Fact]
    public void FactPatterns_FindTheFactTypesInsideAPattern()
    {
        Assert.Equal(
            new[] { "intimacy-step", "told" },
            DramaFactPatterns.FactTypeIds("exists(fact('intimacy-step', {a: wife, b: dean})) or exists(fact('told', {a: wife}))"));
        Assert.Empty(DramaFactPatterns.FactTypeIds(""));
        Assert.Empty(DramaFactPatterns.FactTypeIds("agent(wife).need.attention > 60"));
        var ex = Assert.Throws<DramaConfigurationException>(() => DramaFactPatterns.FactTypeIds("exists("));
        Assert.Equal("DRAMA-CEL-001", ex.Code);
    }

    [Fact]
    public void Endings_AreTheO15Repertoire()
    {
        Assert.Equal(12, DramaEndings.All.Count);
        Assert.Equal(12, DramaEndings.All.Select(ending => ending.Id).Distinct(StringComparer.Ordinal).Count());
        Assert.Equal("The fling ends", DramaEndings.KnownLabel("ending.fling-ended"));
        Assert.Null(DramaEndings.KnownLabel("ending.not-in-the-list"));
        Assert.Null(DramaEndings.KnownLabel(null));
    }

    [Fact]
    public void Controls_ReadRolesAndOutcomeIdsInRowOrder()
    {
        var model = Model(CatalogKinds.Storylet, Payloads.Storylet, "becky.seek-attention");

        Assert.Equal(new[] { "wife", "dean" }, PurposeBuiltEditorControls.RoleNames(model));
        Assert.Equal(new[] { "accept", "refuse" }, PurposeBuiltEditorControls.OutcomeIds(model));
        Assert.Equal("wife", PurposeBuiltEditorControls.InitiatorValue(model));
        Assert.Equal("Binding", PurposeBuiltEditorControls.CooldownScopeKind(model));
    }

    [Fact]
    public void SetInitiator_WorldClearsTheIntention_AndARoleMustBeDeclared()
    {
        var model = Model(CatalogKinds.Storylet, Payloads.Storylet, "becky.seek-attention");

        PurposeBuiltEditorControls.SetInitiator(model, PurposeBuiltEditors.WorldInitiator);

        Assert.Equal(PurposeBuiltEditors.WorldInitiator, PurposeBuiltEditorControls.InitiatorValue(model));
        Assert.True(model.GetBool("initiator.world"));
        Assert.Equal(string.Empty, model.GetText("initiator.role"));
        Assert.False(model.TryGetNode("intention", out _));

        PurposeBuiltEditorControls.SetInitiator(model, "dean");
        Assert.Equal("dean", PurposeBuiltEditorControls.InitiatorValue(model));
        Assert.False(model.TryGetNode("initiator.world", out _));

        var ex = Assert.Throws<DramaConfigurationException>(() => PurposeBuiltEditorControls.SetInitiator(model, "ghost"));
        Assert.Equal("DRAMA-CFG-002", ex.Code);
    }

    [Fact]
    public void CooldownScope_RoundTripsTheTagObject()
    {
        var model = Model(CatalogKinds.Storylet, Payloads.Storylet, "becky.seek-attention");

        PurposeBuiltEditorControls.SetCooldownScopeKind(model, "Tag", "flirtation");
        Assert.Equal("Tag", PurposeBuiltEditorControls.CooldownScopeKind(model));
        Assert.Equal("flirtation", PurposeBuiltEditorControls.CooldownScopeTag(model));

        PurposeBuiltEditorControls.SetCooldownScopeTag(model, "public");
        Assert.Equal("public", PurposeBuiltEditorControls.CooldownScopeTag(model));

        PurposeBuiltEditorControls.SetCooldownScopeKind(model, "Storylet", "public");
        Assert.Equal("Storylet", PurposeBuiltEditorControls.CooldownScopeKind(model));
        Assert.Equal(string.Empty, PurposeBuiltEditorControls.CooldownScopeTag(model));
    }

    [Fact]
    public void AchievedOnce_IsTheInverseOfTheRepeatableFlag()
    {
        var model = Model(CatalogKinds.ArcRecognizer, Payloads.ArcRecognizer, "arc.affair");

        Assert.True(PurposeBuiltEditorControls.AchievedOnce(model, "milestones[0]"));

        PurposeBuiltEditorControls.SetAchievedOnce(model, "milestones[0]", achievedOnce: false);
        Assert.False(PurposeBuiltEditorControls.AchievedOnce(model, "milestones[0]"));
        Assert.True(model.GetBool("milestones[0].repeatable"));
    }

    [Fact]
    public void FactArguments_WriteThroughTheArgsObject()
    {
        var store = new FakeDramaCatalogStore();
        var factTypeEntry = store.AddCurrent(CatalogKinds.FactType, "told", "Global", Payloads.FactType, "Told");
        var factType = Assert.Single(PurposeBuiltCatalog.FactTypes([factTypeEntry]));
        var args = PurposeBuiltCatalog.FactArguments(factType);

        Assert.Equal(new[] { "a", "b" }, args.Select(argument => argument.Name));
        Assert.All(args, argument => Assert.Equal(FactArgType.Agent, argument.Type));

        var model = Model(CatalogKinds.CharacterDefinition, Payloads.CharacterDefinition, "char.becky");

        PurposeBuiltEditorControls.SetArgument(model, "statedFacts[0]", args[0], "carol");
        Assert.Equal("carol", PurposeBuiltEditorControls.ArgumentText(model, "statedFacts[0]", args[0]));

        PurposeBuiltEditorControls.SetArgument(model, "statedFacts[0]", args[0], string.Empty);
        Assert.Equal(string.Empty, PurposeBuiltEditorControls.ArgumentText(model, "statedFacts[0]", args[0]));

        var number = new FactArgumentChoice("count", FactArgType.Number, Required: false);
        PurposeBuiltEditorControls.SetArgument(model, "statedFacts[0]", number, "3");
        Assert.Equal("3", model.GetNumberText("statedFacts[0].args.count"));

        var ex = Assert.Throws<DramaConfigurationException>(
            () => PurposeBuiltEditorControls.SetArgument(model, "statedFacts[0]", number, "many"));
        Assert.Equal("DRAMA-CFG-002", ex.Code);
    }

    [Fact]
    public void IntensityRungLabel_PrefersTheCatalogLabel()
    {
        IReadOnlyList<RungChoice> rungs = [new RungChoice(3, "Heated")];

        Assert.Equal("Rung 3 — Heated", PurposeBuiltEditorControls.IntensityRungLabel(rungs, 3m));
        Assert.Equal("Rung 4", PurposeBuiltEditorControls.IntensityRungLabel(rungs, 4m));
    }

    [Fact]
    public void Dimensions_AreLabelledForTheRangeEditor()
    {
        var store = new FakeDramaCatalogStore();
        var entry = store.AddCurrent(CatalogKinds.DimensionDefinition, "need.attention", "Global", Payloads.Dimension, "Attention need");

        var dimension = Assert.Single(PurposeBuiltCatalog.Dimensions([entry]));

        Assert.Equal("need.attention", dimension.Path);
        Assert.Equal("Attention need", dimension.Label);
        Assert.False(string.IsNullOrWhiteSpace(dimension.Help));
    }

    private static DramaEditorModel Model(string kind, string payloadJson, string entryId)
    {
        var store = new FakeDramaCatalogStore();
        var entry = store.AddCurrent(kind, entryId, "Global", payloadJson, "Test " + kind);
        return DramaEditorModel.ForExisting(DramaKindDescriptors.Get(kind), entry);
    }

    private static class Payloads
    {
        internal const string Storylet = """
            {"initiator":{"role":"wife"},"intention":{"predicate":"agent(wife).need.attention > 60","strength":"agent(wife).need.attention / 100"},"roles":[{"name":"wife","eligibility":"agent(wife).need.attention > 40","renders":true,"order":1},{"name":"dean","eligibility":"true","renders":true,"order":2}],"preconditions":"agent(wife).affect.intoxication > 10","interest":"recent.tension > 0.4","tags":["flirtation","public"],"checks":[{"id":"kiss-attempt","class":"Crossing","subjectRole":"wife","propensity":"agent(wife).drive.pursuit / 100","outcomes":[{"id":"accept","effects":["add(dyad(wife, dean).attraction, 5)"],"contract":{"mustInclude":["She leans in first"],"mustNot":["He confesses"]},"endsEncounter":false},{"id":"refuse","effects":[],"contract":{"mustInclude":[],"mustNot":["He keeps trying"]},"endsEncounter":true}]}],"effects":["add(agent(wife).affect.thrill, 3)"],"contract":{"mustInclude":["She glances at her husband"],"mustNot":["Anyone concludes"],"stopCondition":"The kiss lands or is refused.","covertActions":[{"id":"watch-husband","actorRole":"wife","description":"She checks where her husband is.","noticing":[{"observer":"dean","propensity":"agent(dean).disposition.perceptiveness / 100"}]}]},"tempo":"tempo.long","duration":{"min":10,"max":30},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":30,"steps":2,"scope":"Binding"},"milestones":[{"recognizerId":"arc.affair","milestoneId":"first-kiss","onOutcome":"accept"}]}
            """;

        internal const string ArcRecognizer = """
            {"roles":[{"name":"wife","eligibility":"agent(wife).need.attention > 40"}],"milestones":[{"id":"first-kiss","label":"They kiss","repeatable":false,"factPattern":"exists(fact('intimacy-step', {a: wife, b: dean}))"}],"episode":{"start":"first-kiss","end":"agent(wife).affect.arousal < 20"},"basins":[{"id":"flare","label":"The fling ends","ending":"ending.fling-ended","predicate":"agent(wife).disposition.conscience > 60","closingTags":["resolved"]},{"id":"stay","label":"The affair continues","ending":"ending.hidden-affair","predicate":"agent(wife).disposition.conscience < 30","closingTags":["unresolved"]}],"unnamedBasin":{"label":"Whatever happens","closingTags":["unresolved"]}}
            """;

        internal const string Tendency = """
            {"tagWeights":[{"tag":"flirtation","weight":1.5}],"recognizers":["arc.affair"],"scenarioDistinction":"Keeps it brief."}
            """;

        internal const string PersonalityPreset = """
            {"layer":"Personality","roles":["wife"],"ranges":[{"path":"need.attention","min":40,"max":70}],"traitTags":["kindness"],"attractions":["confidence"],"desires":{"pool":[{"tag":"recognition","weight":1}],"count":{"min":1,"max":3}},"fantasies":{"pool":[],"count":{"min":0,"max":0}},"softLimits":["pain-play"],"voice":"Warm."}
            """;

        internal const string MarriagePreset = """
            {"layer":"Marriage","roles":["wife","husband"],"ranges":[{"path":"need.intimacy","min":40,"max":70}],"couple":{"types":["companionate"],"frequency":{"min":30,"max":60},"variety":{"min":20,"max":50},"initiativeBalance":{"min":40,"max":60},"satisfaction":[{"role":"wife","range":{"min":40,"max":70}}],"love":[{"role":"wife","range":{"min":50,"max":80}}],"commitment":[{"role":"wife","range":{"min":60,"max":90}}],"resentment":[{"role":"wife","range":{"min":0,"max":20}}]},"voice":"Warm."}
            """;

        internal const string CharacterDefinition = """
            {"identity":{"source":"ScenarioCharacter","ref":"scenario-character-becky"},"presets":{"personality":{"options":[{"presetId":"wife.devoted","weight":1}]},"sexualSelf":{"options":[{"presetId":"sexself.balanced","weight":1}]},"circumstance":{"options":[{"presetId":"bg.host","weight":1}]}},"narrow":[{"path":"need.attention","min":40,"max":60}],"hardLimits":["same-sex"],"statedFacts":[{"factTypeId":"told","args":{"a":"becky","b":"dean"},"truth":true,"channel":"Backstory"}],"voice":"Loving and careful."}
            """;

        internal const string Dimension = """
            {"path":"need.attention","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Attention need","help":"How much attention this character needs.","example":"agent(becky).need.attention is 72."}
            """;

        internal const string FactType = """
            {"category":"LoadBearing","observability":"Observable","outcomeClass":"Disclosure","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).affect.guilt, 5)"],"influence":[],"milestoneCandidate":false,"extractionHint":"A character tells another a secret."}
            """;

        internal const string RoleDefinition = """
            {"roleId":"wife","agendaTags":["flirtation","socialize"],"transgressionAgendaTags":["conceal"],"presetLayers":["Personality","Marriage"],"dimensionRanges":[]}
            """;

        internal const string EngineSettings = """
            {"encounter":{"maxActBudget":8},"snapshotEveryK":4,"promptRetentionSteps":20,"suggestionsTopK":5,"tendencyInfluenceCap":0.5,"genesisClickSpread":5,"maxRepairsGenesis":2,"sectionBudgets":{"system":1200,"self":1600,"location":400,"history":2000,"beliefs":800,"contract":900,"style":600,"format":300,"anchor":800,"frame":1600,"speech":4000},"channelFormat":{"publicTag":"[public]","covertTag":"[covert]","privateTag":"[private]"},"modelSeeds":[{"role":"render","temperature":0.8,"topP":0.95,"maxTokens":2048,"thinking":"off"}],"autoPlay":{"maxSteps":20},"closeExtraction":false,"sessionDefaults":{"tendencyInfluence":0.25,"crossingPropensityScale":1,"intensityFloor":1,"intensityCeiling":5,"genesisMode":"Review"},"routes":{"privateRoomMinAdmittedBand":1,"willingSlipMinAdmittedBand":1,"minPartyBeatsBeforeWillingRoute":7,"coverRouteAlignment":0.78,"talkSlipRouteAlignment":0.72,"willingSlipRouteAlignment":0.84,"privateRoomRouteAlignment":0.88,"nonFinishEndEnabled":true},"exposureRisk":{"wifeWillingness":{"weights":{"disposition.exhibitionism":25,"sex.libido":20,"affect.arousal":20,"affect.thrill":15,"disposition.receptivity":10,"disposition.boundaryFirmness":-10},"tierThresholds":{"freed":20,"bare":45,"undressed":70}},"stateBonus":{"maxTiers":1,"threshold":65,"weights":{"affect.arousal":40,"affect.thrill":35,"need.climax":25}},"husbandCaution":{"watchfulFloor":40,"nearWatchfulCap":2,"nearObliviousCap":3,"believedFarCap":3,"unknownCap":2},"otherMan":{"weights":{"disposition.assertiveness":15,"drive.pursuit":15,"disposition.discretion":-15},"maxTierDelta":1},"hardCeilings":{"visibleBystanderCap":0,"walkInUnlockedCap":0,"highTrafficCap":0,"nearbyPeopleCap":0,"maxCoverDiscoverRisk":60}},"speech":{"arousalLow":30,"arousalHigh":70,"midClimb":1,"highClimb":2,"hesitantPull":-1,"finishClimb":2,"adorationArousalFloor":45,"facadeConversationCeiling":1,"facadeWhisperCeiling":2,"facadeWhisperAmount":2,"facadeNonSpokenIntensity":2},"advanceResponse":{"bands":[{"band":1,"acceptFloor":0.55,"compromiseFloor":0.35,"deferFloor":0.20},{"band":2,"acceptFloor":0.65,"compromiseFloor":0.45,"deferFloor":0.30},{"band":3,"acceptFloor":0.75,"compromiseFloor":0.55,"deferFloor":0.40},{"band":4,"acceptFloor":0.85,"compromiseFloor":0.65,"deferFloor":0.50},{"band":5,"acceptFloor":0.95,"compromiseFloor":0.75,"deferFloor":0.60},{"band":6,"acceptFloor":1.05,"compromiseFloor":0.85,"deferFloor":0.70},{"band":7,"acceptFloor":1.15,"compromiseFloor":0.95,"deferFloor":0.80},{"band":8,"acceptFloor":1.25,"compromiseFloor":1.05,"deferFloor":0.90}],"formula":{"baseScore":0.5,"differenceScale":1.15,"libidoWeight":0.45,"arousalWeight":0.35,"attractionWeight":0.2,"conscienceWeight":0.4,"boundaryWeight":0.25,"privacyWeight":0.2,"guiltWeight":0.15,"wifeReceptivityWeight":0.15,"wifeAttentionWeight":0.1,"wifeMarriageDissatisfactionWeight":0.2,"otherPursuitWeight":0.2,"otherTrustWeight":0.15,"otherStakesWeight":0.1,"otherAttentionWeight":0.05},"deferralMinutes":60,"nonActBand":1},"finish":{"intenseWifeHeatThreshold":0.65,"refractoryBase":9,"refractoryRecoverySlope":0.07,"refractoryMinBeats":2,"refractoryMaxBeats":8},"postEncounter":{"maxBeats":10,"worldBeatsBeforeRealization":2},"director":{"husbandAlignedUtility":0.80,"husbandUnalignedUtility":0.20,"husbandWatchingScale":0.30,"husbandFacilitateOpenScale":0.25,"husbandFacilitateCovertScale":0.30,"husbandParticipatingScale":0.25,"husbandCoupleScale":0.20,"husbandConfrontScale":0.20,"husbandMaxUtility":1.0,"displayBaseUtility":0.70,"displayExhibitionismScale":0.30,"displayMinUtility":0.70,"displayMaxUtility":1.0,"urgencyMin":0.0,"urgencyMax":1.0,"maxOpenActContinuationBeats":1,"recentActFamilyWindow":8,"recentActFamilyPenalty":0.75,"recentActFamilyPenaltyFloor":0.40,"actBandFitSpread":0.03,"actBandFitFloor":0.79,"recentRouteOpenerDamping":0.50,"hesitantMaxWifeArousal":70},"claimModes":{"attachmentCeiling":100,"facadeThemeBonus":40,"stagThemeBonus":40,"husbandJoinsBonus":70,"husbandWatchesBonus":20,"permittedArrangementWeight":40,"permittedNoArrangementWeight":1},"displayRisk":{"knownAttentiveFloor":40,"attentiveNearRisk":1.0,"obliviousNearRisk":0.5,"believedNearThrillBonus":1.0},"placement":{"quietHouseMultiplier":0.8,"normalHouseMultiplier":1.0},"privateTarget":{"minWords":20,"maxWords":80,"maxSentences":2},"awareness":{"attentivenessPerNoticed":5,"perceptivenessPerNoticed":2,"attentivenessPerNearDiscovery":3,"perceptivenessPerNearDiscovery":1,"maxAttentivenessGainPerStep":10,"maxPerceptivenessGainPerStep":4},"husbandWitness":{"perceptivenessWeight":0.5,"attentivenessWeight":0.5,"attentiveFloor":40},"husbandResponse":{"confrontJealousy":60,"confrontTension":55,"confrontDiscretion":50,"giveSpaceCompersionFloor":55,"giveSpaceVoyeurismCeiling":45,"joinCompersion":60,"joinAssertiveness":60,"watchVoyeurism":60,"watchRiskTolerance":40},"husbandInterrupt":{"baseChance":0.05,"walkInChance":0.1,"trafficChance":0.05,"encounterRiskChance":0.1,"obliviousPerceptivenessCeiling":30}}
            """;
    }
}
