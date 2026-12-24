using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Web.Application.RolePlay.Drama.Editors;

namespace DreamGenClone.Tests.RolePlay.Drama.Editors;

public sealed class StoryletEditorTests
{
    private const string Payload =
        """{"initiator":{"role":"wife"},"intention":{"predicate":"true","strength":"1"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0}],"preconditions":"true","interest":"1","tags":[],"checks":[],"effects":[],"contract":{"mustInclude":[],"mustNot":[],"stopCondition":"stop","covertActions":[]},"tempo":"tempo.1","duration":{"min":0,"max":1},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":1},"cooldown":{"minutes":0,"scope":"Storylet"},"milestones":[],"participantSpec":{"otherMen":{"mode":"AtLeast","min":1,"max":2,"scope":"AnyEligiblePool","symmetricSlots":false,"requiresJoinConsent":false},"husband":"Optional","allowInSharedEncounter":false,"budgetCost":1}}""";

    private const string StoryletJson =
        """{"initiator":{"role":"wife","world":null},"intention":{"predicate":"true","strength":"1"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"other2","eligibility":"true","renders":true,"order":2}],"preconditions":"true","interest":"1","tags":[],"checks":[],"effects":[],"contract":{"mustInclude":[],"mustNot":[],"stopCondition":"stop","covertActions":[]},"tempo":"tempo.steady","duration":{"min":1,"max":2},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":[],"participantSpec":{"otherMen":{"mode":"Exact","min":2,"max":2,"scope":"AnyEligiblePool","symmetricSlots":false,"requiresJoinConsent":false},"husband":"Optional","allowInSharedEncounter":true,"budgetCost":1}}""";

    [Fact]
    public void ParticipantBindingCard_ExposesTheCompleteSpecWithExplicitBooleanChoices()
    {
        var layout = PurposeBuiltEditors.Get(CatalogKinds.Storylet);
        var card = Assert.Single(layout.Cards, candidate => candidate.Id == PurposeBuiltCardIds.Participants);
        var fields = PurposeBuiltEditors.GenericFields(layout, card);

        Assert.Equal(
            new[]
            {
                "participantSpec.otherMen.mode",
                "participantSpec.otherMen.min",
                "participantSpec.otherMen.max",
                "participantSpec.otherMen.scope",
                "participantSpec.otherMen.symmetricSlots",
                "participantSpec.otherMen.requiresJoinConsent",
                "participantSpec.husband",
                "participantSpec.allowInSharedEncounter",
                "participantSpec.budgetCost",
            },
            fields.Select(field => field.JsonPath).ToArray());
        Assert.All(fields, field => Assert.NotEqual(DramaFieldEditor.Json, field.Editor));

        var source = File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(),
            "DreamGenClone.Web",
            "Components",
            "Shared",
            "Drama",
            "StoryletEditor.razor"));
        Assert.Contains("ParticipantFlagValue(field.JsonPath)", source, StringComparison.Ordinal);
        Assert.Contains("<option value=\"\">(choose true or false)</option>", source, StringComparison.Ordinal);
    }

    [Fact]
    public void ParticipantNumbers_UseIntegerDescriptorsAndMakeMaximumOptional()
    {
        var fields = DramaKindDescriptors.Get(CatalogKinds.Storylet).Sections.SelectMany(section => section.Fields);
        foreach (var path in new[] { "participantSpec.otherMen.min", "participantSpec.budgetCost" })
        {
            var field = Assert.Single(fields, field => field.JsonPath == path);
            Assert.True(field.Required);
            Assert.True(field.IsInteger);
            Assert.Equal(DramaFieldEditor.Number, field.Editor);
        }

        var maximum = Assert.Single(fields, field => field.JsonPath == "participantSpec.otherMen.max");
        Assert.False(maximum.Required);
        Assert.True(maximum.IsInteger);
        Assert.Equal(DramaFieldEditor.Number, maximum.Editor);

        var source = File.ReadAllText(Path.Combine(TestRepositoryRoot.Find(), "DreamGenClone.Web", "Components", "Shared", "Drama", "DramaFieldNumber.razor"));
        Assert.Contains("step=\"@(Field.IsInteger ? \"1\" : \"any\")\"", source, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("participantSpec.otherMen.min", "1.5")]
    [InlineData("participantSpec.otherMen.max", "2.5")]
    [InlineData("participantSpec.budgetCost", "1.5")]
    [InlineData("participantSpec.otherMen.min", "-1")]
    [InlineData("participantSpec.otherMen.max", "10")]
    [InlineData("participantSpec.budgetCost", "0")]
    [InlineData("participantSpec.budgetCost", "2147483648")]
    public async Task ParticipantNumber_InvalidInputBlocksSaveWithoutUsingPreviousValue(string path, string value)
    {
        var store = new FakeDramaCatalogStore();
        var entry = store.AddCurrent(CatalogKinds.Storylet, "group.example", "Global", Payload);
        var model = DramaEditorModel.ForExisting(DramaKindDescriptors.Get(CatalogKinds.Storylet), entry);
        model.SetIntegerInput(path, value);

        var error = await Assert.ThrowsAsync<DramaConfigurationException>(() => model.SaveAsync(store));
        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains($"Field='{path}'", error.Message, StringComparison.Ordinal);
        Assert.Single(await store.GetHistoryAsync(CatalogKinds.Storylet, "group.example"));

        model.SetIntegerInput(path, path.EndsWith(".max", StringComparison.Ordinal) ? "2" : "1");
        var saved = await model.SaveAsync(store);
        Assert.Equal(2, saved.Version);
    }

    [Fact]
    public void ParticipantNumber_FractionAlreadyInPayloadIsRejected()
    {
        var store = new FakeDramaCatalogStore();
        var entry = store.AddCurrent(CatalogKinds.Storylet, "group.example", "Global", Payload);
        var model = DramaEditorModel.ForExisting(DramaKindDescriptors.Get(CatalogKinds.Storylet), entry);
        model.SetNumber("participantSpec.otherMen.min", 1.5m);
        var error = Assert.Throws<DramaConfigurationException>(() => model.Validate());
        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("participantSpec.otherMen.min", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task OptionalMaximumCanBeClearedForAnUnboundedAtLeastPolicy()
    {
        var store = new FakeDramaCatalogStore();
        var entry = store.AddCurrent(CatalogKinds.Storylet, "group.example", "Global", Payload);
        var model = DramaEditorModel.ForExisting(DramaKindDescriptors.Get(CatalogKinds.Storylet), entry);
        model.SetIntegerInput("participantSpec.otherMen.max", "");

        var saved = await model.SaveAsync(store);
        Assert.Equal(2, saved.Version);
        Assert.DoesNotContain("\"max\":2", saved.PayloadJson, StringComparison.Ordinal);
    }

    [Fact]
    public async Task OptionalParticipantSpec_StaysOptionalButInvalidFirstInputCannotBeIgnored()
    {
        var store = new FakeDramaCatalogStore();
        var entry = store.AddCurrent(CatalogKinds.Storylet, "ordinary.example", "Global", Payload);
        var model = DramaEditorModel.ForExisting(DramaKindDescriptors.Get(CatalogKinds.Storylet), entry);
        model.Clear("participantSpec");
        await model.SaveAsync(store);

        model.SetIntegerInput("participantSpec.otherMen.min", "1.5");
        var error = await Assert.ThrowsAsync<DramaConfigurationException>(() => model.SaveAsync(store));
        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("participantSpec.otherMen.min", error.Message, StringComparison.Ordinal);
        Assert.Equal(2, (await store.GetHistoryAsync(CatalogKinds.Storylet, "ordinary.example")).Count);
    }

    [Fact]
    public void ParticipantSpec_WithCompleteExactTwoPolicy_ValidatesAndDeserializes()
    {
        var result = Assert.IsType<Storylet>(
            PayloadSchemaValidator.Validate(CatalogKinds.Storylet, "group.shared", StoryletJson));

        Assert.Equal(ParticipantBindingMode.Exact, result.ParticipantSpec!.OtherMen!.Mode);
        Assert.Equal(2, result.ParticipantSpec.OtherMen.Min);
        Assert.Equal(2, result.ParticipantSpec.OtherMen.Max);
        Assert.Equal(1, result.ParticipantSpec.BudgetCost);
    }

    [Fact]
    public void ParticipantSpec_WithExactThree_IsRejectedByNamedSchemaValidation()
    {
        var json = StoryletJson
            .Replace("\"min\":2,\"max\":2", "\"min\":3,\"max\":3", StringComparison.Ordinal);

        var error = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.Storylet, "group.shared", json));

        Assert.True(error.Code == "DRAMA-SEED-001", error.Message);
        Assert.Contains("participantSpec.otherMen", error.Message, StringComparison.Ordinal);
        Assert.Contains("cardinality of 1 or 2", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ParticipantSpec_WithMissingRequiredField_FailsExplicitly()
    {
        var json = StoryletJson.Replace(
            ",\"allowInSharedEncounter\":true",
            "",
            StringComparison.Ordinal);

        var error = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.Storylet, "group.shared", json));

        Assert.True(error.Code == "DRAMA-SEED-001", error.Message);
        Assert.Contains("participantSpec.allowInSharedEncounter", error.Message, StringComparison.Ordinal);
    }
}
