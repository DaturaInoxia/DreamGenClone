using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Web.Application.RolePlay.Drama.Editors;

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
}
