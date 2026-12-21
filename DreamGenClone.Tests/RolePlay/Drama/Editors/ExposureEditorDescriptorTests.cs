using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Web.Application.RolePlay.Drama.Editors;

namespace DreamGenClone.Tests.RolePlay.Drama.Editors;

/// <summary>Slice 2: the exposureRisk block is an explicit required EngineSettings editor field, not a hidden JSON blob.</summary>
public sealed class ExposureEditorDescriptorTests
{
    [Fact]
    public void EngineSettingsDescriptor_ExposesTheRequiredExposureRiskField()
    {
        var descriptor = DramaKindDescriptors.Get(CatalogKinds.EngineSettings);
        var field = descriptor.Sections
            .SelectMany(section => section.Fields)
            .Single(candidate => string.Equals(candidate.JsonPath, "exposureRisk", StringComparison.Ordinal));

        Assert.True(field.Required);
        Assert.Equal(DramaFieldEditor.Json, field.Editor);
        Assert.Contains("wifeWillingness", field.Example, StringComparison.Ordinal);
    }
}
