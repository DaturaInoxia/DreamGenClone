using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Web.Application.RolePlay.Drama.Editors;

namespace DreamGenClone.Tests.RolePlay.Drama.Editors;

public sealed class StoryletEditorTests
{
    private const string StoryletJson =
        """{"initiator":{"role":"wife","world":null},"intention":{"predicate":"true","strength":"1"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"other2","eligibility":"true","renders":true,"order":2}],"preconditions":"true","interest":"1","tags":[],"checks":[],"effects":[],"contract":{"mustInclude":[],"mustNot":[],"stopCondition":"stop","covertActions":[]},"tempo":"tempo.steady","duration":{"min":1,"max":2},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":[],"participantSpec":{"otherMen":{"mode":"Exact","min":2,"max":2,"scope":"AnyEligiblePool","symmetricSlots":false,"requiresJoinConsent":false},"husband":"Optional","allowInSharedEncounter":true,"budgetCost":1}}""";

    [Fact]
    public void ParticipantPolicyCard_ExposesGuidedFieldsWithoutAJsonEditor()
    {
        var layout = PurposeBuiltEditors.Get(CatalogKinds.Storylet);
        var card = Assert.Single(layout.Cards, item => item.Id == PurposeBuiltCardIds.ParticipantPolicy);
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
            fields.Select(field => field.JsonPath));
        Assert.All(fields, field => Assert.NotEqual(DramaFieldEditor.Json, field.Editor));
    }

    [Fact]
    public void ParticipantSpec_WithCompleteExactTwoPolicy_ValidatesAndDeserializes()
    {
        var result = Assert.IsType<Storylet>(
            PayloadSchemaValidator.Validate(CatalogKinds.Storylet, "group.shared", StoryletJson));

        Assert.Equal(OtherManParticipantMode.Exact, result.ParticipantSpec!.OtherMen!.Mode);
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
