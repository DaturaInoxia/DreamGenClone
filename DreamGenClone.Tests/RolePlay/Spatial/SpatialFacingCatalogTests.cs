using DreamGenClone.Domain.RolePlay.Spatial;

namespace DreamGenClone.Tests.RolePlay.Spatial;

/// <summary>
/// B-169 FR-2: the stored facing stays the deterministic plan token, but the operator never has to read it. The labels
/// are place-relative and compass-free, and every enum member has one.
/// </summary>
public sealed class SpatialFacingCatalogTests
{
    [Fact]
    public void EveryFacingHasOneLabelAndOneToken()
    {
        var facings = Enum.GetValues<SpatialFacing>();

        Assert.Equal(facings.Length, SpatialFacingCatalog.All.Count);
        Assert.Equal(facings.Order(), SpatialFacingCatalog.All.Select(info => info.Facing).Order());

        foreach (var facing in facings)
        {
            var info = SpatialFacingCatalog.For(facing);
            Assert.False(string.IsNullOrWhiteSpace(info.Label));
            Assert.False(string.IsNullOrWhiteSpace(info.Description));
            Assert.Equal(info.Token, SpatialFacingCatalog.TokenFor(facing));
        }
    }

    [Fact]
    public void TheLabelsArePlaceRelative_AndNeverCompassTerms()
    {
        foreach (var info in SpatialFacingCatalog.All)
        {
            Assert.DoesNotContain("north", info.Label, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("south", info.Label, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("east", info.Label, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("west", info.Label, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain('+', info.Label);
            Assert.DoesNotContain(" +x", info.Label, StringComparison.Ordinal);
            Assert.DoesNotContain(" -x", info.Label, StringComparison.Ordinal);
            Assert.DoesNotContain(" +y", info.Label, StringComparison.Ordinal);
            Assert.DoesNotContain(" -y", info.Label, StringComparison.Ordinal);
        }

        Assert.Equal("Outer wall (yard side)", SpatialFacingCatalog.LabelFor(SpatialFacing.MinusY));
        Assert.Equal("Back (bedroom end)", SpatialFacingCatalog.LabelFor(SpatialFacing.MinusX));
        Assert.Equal("Front (living-room end)", SpatialFacingCatalog.LabelFor(SpatialFacing.PlusX));
        Assert.Equal("Inner wall (away from the yard)", SpatialFacingCatalog.LabelFor(SpatialFacing.PlusY));
    }
}
