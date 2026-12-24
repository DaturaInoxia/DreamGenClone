using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Application.StoryAnalysis;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Web.Application.RolePlay.Drama.Editors;
using DreamGenClone.Web.Domain.Scenarios;

namespace DreamGenClone.Tests.RolePlay.Drama.Editors;

public sealed class ScenarioSetupTests
{
    [Fact]
    public void ScenarioSetupDescriptor_ExposesRequiredOtherManCapacity()
    {
        var descriptor = DramaKindDescriptors.Get(CatalogKinds.ScenarioSetup);
        var field = Assert.Single(
            descriptor.Sections.SelectMany(section => section.Fields),
            item => item.JsonPath == "maxOtherMen");

        Assert.Equal(DramaFieldEditor.Number, field.Editor);
        Assert.True(field.Required);
        Assert.Equal(1m, field.Min);
        Assert.Equal(9m, field.Max);
        Assert.Contains("never truncated", field.Help, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ScenarioDramaSetup_ValidateCast_FlagsMissingInvalidAndOverCapacityImmediately()
    {
        var scenario = new Scenario { Id = "party-test", Name = "Party Test" };
        scenario.Characters.Add(new Character { Id = "becky", Name = "Becky", Role = CharacterRoleCatalog.Wife });
        scenario.Characters.Add(new Character { Id = "dean", Name = "Dean", Role = CharacterRoleCatalog.TheOtherMan });
        scenario.Characters.Add(new Character { Id = "sam", Name = "Sam", Role = CharacterRoleCatalog.TheOtherMan });

        var store = new FakeDramaCatalogStore();
        var model = await ScenarioDramaSetup.LoadAsync(store, scenario);
        model.SetText("cast[0].role", "wife");
        model.SetText("cast[1].role", "other");
        model.SetText("cast[2].role", "other");

        // Missing maxOtherMen fails immediately even before timeframe/writingStyle/settingAnchor are filled.
        var missing = Assert.Throws<DramaConfigurationException>(() => ScenarioDramaSetup.ValidateCast(model));
        Assert.Equal("DRAMA-CFG-002", missing.Code);
        Assert.Contains("maxOtherMen", missing.Message, StringComparison.Ordinal);

        // Non-integer input fails immediately.
        model.SetIntegerInput("maxOtherMen", "2.5");
        var nonInt = Assert.Throws<DramaConfigurationException>(() => ScenarioDramaSetup.ValidateCast(model));
        Assert.Equal("DRAMA-CFG-002", nonInt.Code);

        // Over-capacity cast (2 other men > maxOtherMen 1) fails immediately and names both agent ids.
        model.SetIntegerInput("maxOtherMen", "1");
        var over = Assert.Throws<DramaConfigurationException>(() => ScenarioDramaSetup.ValidateCast(model));
        Assert.Equal("DRAMA-CFG-002", over.Code);
        Assert.Contains("dean", over.Message, StringComparison.Ordinal);
        Assert.Contains("sam", over.Message, StringComparison.Ordinal);

        // Capacity matching the cast succeeds cleanly.
        model.SetIntegerInput("maxOtherMen", "2");
        ScenarioDramaSetup.ValidateCast(model);
    }

    [Fact]
    public void ScenarioDramaSetupCard_RendersRequiredMaxOtherMenAndLiveCastValidationBanner()
    {
        var path = Path.Combine(
            TestRepositoryRoot.Find(),
            "DreamGenClone.Web",
            "Components",
            "Shared",
            "Drama",
            "ScenarioDramaSetupCard.razor");
        var source = File.ReadAllText(path);

        Assert.Contains("data-field=\"maxOtherMen\"", source, StringComparison.Ordinal);
        Assert.Contains("OnMaxOtherMenChanged", source, StringComparison.Ordinal);
        Assert.Contains("ScenarioDramaSetup.ValidateCast(_model)", source, StringComparison.Ordinal);
        Assert.Contains("data-testid=\"scenario-cast-validation-error\"", source, StringComparison.Ordinal);
        Assert.DoesNotContain("@oninput", source, StringComparison.Ordinal);
        Assert.DoesNotContain("<input type=\"text\"", source, StringComparison.Ordinal);
    }

    [Fact]
    public void EncounterPolicyCoveragePreview_Reports132Of132OnShippedPack_AndFlagsGapsAndTies()
    {
        var root = TestRepositoryRoot.Find();
        var policies = LoadPackKind(root, CatalogKinds.EncounterPolicy);
        var engines = LoadPackKind(root, CatalogKinds.EngineSettings);

        var complete = EncounterPolicyCoveragePreview.Evaluate(policies, engines);
        Assert.True(complete.IsComplete);
        Assert.Equal(132, complete.TotalReachableCells);
        Assert.Equal(132, complete.CoveredCells);
        Assert.Equal(0, complete.GapCount);
        Assert.Equal(0, complete.AmbiguousCount);
        Assert.Null(complete.ValidationErrorCode);
        Assert.Equal(132, EncounterPolicyCoveragePreview.ValidateCoverageOrThrow(policies, engines));

        // Disabling one policy in the live unsaved editor draft exposes a DRAMA-CFG-002 gap immediately.
        var edited = DramaEditorModel.ForExisting(
            DramaKindDescriptors.Get(CatalogKinds.EncounterPolicy),
            policies.First(entry => entry.EntryId == "policy.private.some.one"));
        edited.SetBool("active", false);

        var gapped = EncounterPolicyCoveragePreview.Evaluate(policies, engines, edited);
        Assert.False(gapped.IsComplete);
        Assert.Equal("DRAMA-CFG-002", gapped.ValidationErrorCode);
        Assert.True(gapped.GapCount > 0);
        Assert.NotEmpty(gapped.Issues);

        var gapEx = Assert.Throws<DramaConfigurationException>(
            () => EncounterPolicyCoveragePreview.ValidateCoverageOrThrow(policies, engines, edited));
        Assert.Equal("DRAMA-CFG-002", gapEx.Code);

        // Creating a same-priority duplicate in the live unsaved editor draft exposes a DRAMA-CFG-003 tie immediately.
        var duplicate = DramaEditorModel.ForNew(
            DramaKindDescriptors.Get(CatalogKinds.EncounterPolicy),
            policies.First(entry => entry.EntryId == "policy.private.some.one"),
            "Global");
        duplicate.EntryId = "policy.private.some.one.tie";
        duplicate.SetText("id", "policy.private.some.one.tie");

        var tied = EncounterPolicyCoveragePreview.Evaluate(policies, engines, duplicate);
        Assert.False(tied.IsComplete);
        Assert.Equal("DRAMA-CFG-003", tied.ValidationErrorCode);
        Assert.True(tied.AmbiguousCount > 0);

        var tieEx = Assert.Throws<DramaConfigurationException>(
            () => EncounterPolicyCoveragePreview.ValidateCoverageOrThrow(policies, engines, duplicate));
        Assert.Equal("DRAMA-CFG-003", tieEx.Code);
    }

    [Fact]
    public void DramaEntryEditor_MountsLiveEncounterPolicyCoveragePreview()
    {
        var dramaFolder = Path.Combine(
            TestRepositoryRoot.Find(),
            "DreamGenClone.Web",
            "Components",
            "Shared",
            "Drama");
        var editor = File.ReadAllText(Path.Combine(dramaFolder, "DramaEntryEditor.razor"));
        var card = File.ReadAllText(Path.Combine(dramaFolder, "EncounterPolicyCoverageCard.razor"));

        Assert.Contains("<EncounterPolicyCoverageCard", editor, StringComparison.Ordinal);
        Assert.Contains("CatalogKinds.EncounterPolicy", editor, StringComparison.Ordinal);
        Assert.DoesNotContain("JsonSerializer.Deserialize", editor, StringComparison.Ordinal);

        Assert.Contains("EncounterPolicyCoveragePreview.EvaluateFromStoreAsync", card, StringComparison.Ordinal);
        Assert.Contains("data-testid=\"encounter-policy-coverage-badge\"", card, StringComparison.Ordinal);
        Assert.Contains("data-testid=\"encounter-policy-coverage-error\"", card, StringComparison.Ordinal);
        Assert.DoesNotContain("@oninput", card, StringComparison.Ordinal);
    }

    private static IReadOnlyList<DramaCatalogEntry> LoadPackKind(string root, string kind)
    {
        var dir = Path.Combine(root, "content", "drama", kind);
        var entries = new List<DramaCatalogEntry>();
        foreach (var file in Directory.EnumerateFiles(dir, "*.md").Order(StringComparer.Ordinal))
        {
            var pack = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            entries.Add(new DramaCatalogEntry(
                pack.Kind,
                pack.EntryId,
                1,
                pack.Scope,
                DramaCatalogStatus.Active,
                DramaCatalogOrigin.ContentPack,
                "2.0.0",
                pack.Title,
                pack.Description,
                pack.SourceJson,
                pack.PayloadJson,
                ContentPackFormat.Sha256Hex(pack.PayloadJson),
                DateTime.UtcNow,
                "test"));
        }

        return entries;
    }
}
