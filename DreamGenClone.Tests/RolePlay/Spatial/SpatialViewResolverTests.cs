using DreamGenClone.Domain.RolePlay.Spatial;

namespace DreamGenClone.Tests.RolePlay.Spatial;

/// <summary>
/// B-169 FR-3 / acceptance #1, #2, #4. The camera is pure geometry: in-cone anchors, the plane behind the camera, and
/// only an aperture's slice of the next room. Acceptance #4 is the impossibility that started the feature.
/// </summary>
public sealed class SpatialViewResolverTests
{
    private static readonly SpatialLayout Layout = SpatialSheetFixture.Load();

    [Fact]
    public void Acceptance1_SlidingDoorsView_SeesTheOtherTrailerAndNeverTheKitchenBehind()
    {
        var resolution = SpatialSheetFixture.ResolveVantage(Layout, "hw-kitchen-sliders-out");

        Assert.Equal(ViewResolutionStatus.Ok, resolution.Status);

        var inFrame = resolution.InFrame.Select(anchor => anchor.Name).ToList();
        Assert.Contains("covered deck", inFrame);
        Assert.Contains("other trailer sliding doors", inFrame);
        Assert.Contains("other trailer bay window", inFrame);
        Assert.Contains("BBQ", inFrame);
        Assert.Contains("lawn chair", inFrame);
        Assert.Contains("blue cooler", inFrame);
        Assert.Contains("wood chopping station", inFrame);
        Assert.Contains("rotary clothesline", inFrame);
        Assert.Contains("vegetable garden", inFrame);

        // The kitchen furniture is behind the camera and the image prompt must not name it. (The sliding-door fixture
        // itself is the aperture being looked through, so it is legitimately in frame.)
        var inFrameIds = resolution.InFrame.Select(anchor => anchor.AnchorId).ToHashSet(StringComparer.Ordinal);
        Assert.DoesNotContain("sink", inFrameIds);
        Assert.DoesNotContain("l-counter", inFrameIds);
        Assert.DoesNotContain("table", inFrameIds);
        Assert.DoesNotContain("stove", inFrameIds);
        Assert.DoesNotContain("fridge", inFrameIds);
        Assert.Contains(resolution.BehindCamera, anchor => string.Equals(anchor.Name, "kitchen sink", StringComparison.Ordinal));

        var opening = Assert.Single(resolution.VisibleOpenings, item => item.OpeningId == "sliding-doors");
        Assert.Equal("exterior", opening.ConnectsLabel);
        Assert.NotEmpty(opening.SliceAnchors);
    }

    [Fact]
    public void Acceptance2_SecondLazBoyView_SeesTheBayAcrossTheGrass_AndPutsTheRoomBehindTheCamera()
    {
        var resolution = SpatialSheetFixture.ResolveVantage(Layout, "hw-living-bay-chair-2-out");

        Assert.Equal(ViewResolutionStatus.Ok, resolution.Status);

        var inFrame = resolution.InFrame.Select(anchor => anchor.Name).ToList();
        Assert.Contains("large bay window", inFrame);
        Assert.Contains("other trailer bay window", inFrame);
        Assert.Contains("BBQ", inFrame);
        Assert.Contains("lawn chair", inFrame);
        Assert.Contains("blue cooler", inFrame);
        Assert.Contains("rotary clothesline", inFrame);

        var behind = resolution.BehindCamera.Select(anchor => anchor.Name).ToList();
        Assert.Contains("TV", behind);
        Assert.Contains("couch", behind);
        Assert.Contains("first La-Z-Boy chair", behind);

        Assert.DoesNotContain("TV", inFrame);
        Assert.DoesNotContain("couch", inFrame);
    }

    [Fact]
    public void Acceptance4_BedroomToLivingRoom_IsImpossible_AndNamesTheRoomsBetween()
    {
        var bedroom = SpatialSheetFixture.Vantage(Layout, "hw-bedroom-door");
        var living = SpatialSheetFixture.Vantage(Layout, "hw-living-entry");

        var resolution = SpatialSheetFixture.ResolveVantage(
            Layout,
            bedroom.Id,
            living.InFrameAnchorIds);

        Assert.Equal(ViewResolutionStatus.Impossible, resolution.Status);
        Assert.NotNull(resolution.Reason);
        Assert.Contains("opposite ends", resolution.Reason, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("no shared opening", resolution.Reason, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("T-junction", resolution.Reason, StringComparison.Ordinal);
        Assert.Contains("Kitchen", resolution.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void ASecondRoom_IsReachedOnlyThroughTheApertureSlice_NotAsAWholeRoom()
    {
        var tJunction = SpatialSheetFixture.Vantage(Layout, "hw-tjunction-side-door");
        var room = Layout.RoomByNodeId(tJunction.LocationNodeId)!;

        var resolution = SpatialViewResolver.Resolve(Layout, new SpatialViewRequest(
            room.Id, tJunction.AnchorId, tJunction.Facing, tJunction.HalfAngleDeg));

        var kitchenOpening = Assert.Single(resolution.VisibleOpenings, item => item.OpeningId == "kitchen-archway");
        var kitchenNode = SpatialSheetFixture.Room(Layout, "kitchen").LocationNodeId;
        var allKitchenAnchors = Layout.Anchors.Count(anchor => string.Equals(anchor.OwnerNodeId, kitchenNode, StringComparison.Ordinal));

        Assert.NotEmpty(kitchenOpening.SliceAnchors);
        Assert.True(
            kitchenOpening.SliceAnchors.Count < allKitchenAnchors,
            "Through an archway only an aperture slice may be visible, never the whole next room.");
        Assert.Contains(resolution.InFrame, anchor => string.Equals(anchor.AnchorId, "kitchen-archway", StringComparison.Ordinal));
    }

    [Fact]
    public void PropagationStopsAfterTwoOpenings_BedroomCannotSeeTheLivingRoom()
    {
        // Kitchen -> living room is ONE opening, so it resolves; bedroom -> living room is THREE, so it does not.
        var kitchenView = SpatialSheetFixture.ResolveVantage(Layout, "hw-kitchen-archway");
        Assert.Contains(kitchenView.InFrame, anchor => string.Equals(anchor.AnchorId, "tv", StringComparison.Ordinal));

        var bedroomView = SpatialSheetFixture.ResolveVantage(Layout, "hw-bedroom-door");
        Assert.DoesNotContain(bedroomView.InFrame, anchor => string.Equals(anchor.AnchorId, "tv", StringComparison.Ordinal));
        Assert.Contains(bedroomView.OffFrame, anchor => string.Equals(anchor.AnchorId, "tv", StringComparison.Ordinal));
    }

    [Fact]
    public void BehindCameraTakesPrecedenceOverOffFrame_AndIsTheNegativeProjection()
    {
        var resolution = SpatialSheetFixture.ResolveVantage(Layout, "hw-living-bay-chair-2-out");
        var behind = resolution.BehindCamera.Select(anchor => anchor.AnchorId).ToHashSet(StringComparer.Ordinal);
        var offFrame = resolution.OffFrame.Select(anchor => anchor.AnchorId).ToHashSet(StringComparer.Ordinal);

        Assert.Contains("tv", behind);
        Assert.Contains("lazboy-1", behind);
        Assert.DoesNotContain("tv", offFrame);
        Assert.DoesNotContain("lazboy-1", offFrame);
    }

    [Fact]
    public void TheResolverIsDeterministic_SameInputSameOutput()
    {
        var first = SpatialSheetFixture.ResolveVantage(Layout, "hw-kitchen-sliders-out");
        var second = SpatialSheetFixture.ResolveVantage(Layout, "hw-kitchen-sliders-out");

        Assert.Equal(first.Status, second.Status);
        Assert.Equal(first.Reason, second.Reason);
        Assert.Equal(
            first.InFrame.Select(anchor => anchor.AnchorId),
            second.InFrame.Select(anchor => anchor.AnchorId));
        Assert.Equal(
            first.BehindCamera.Select(anchor => anchor.AnchorId),
            second.BehindCamera.Select(anchor => anchor.AnchorId));
        Assert.Equal(
            first.OffFrame.Select(anchor => anchor.AnchorId),
            second.OffFrame.Select(anchor => anchor.AnchorId));
        Assert.Equal(
            first.VisibleOpenings.Select(opening => opening.OpeningId),
            second.VisibleOpenings.Select(opening => opening.OpeningId));
    }

    [Fact]
    public void AnAuthoredInFrameAnchorThatDoesNotResolve_MakesTheResultPartial()
    {
        var vantage = SpatialSheetFixture.Vantage(Layout, "hw-bathroom-door");
        var room = Layout.RoomByNodeId(vantage.LocationNodeId)!;

        var resolution = SpatialViewResolver.Resolve(Layout, new SpatialViewRequest(
            room.Id,
            vantage.AnchorId,
            vantage.Facing,
            vantage.HalfAngleDeg,
            ExpectedInFrameAnchorIds: [.. vantage.InFrameAnchorIds, "not-an-anchor"]));

        Assert.Equal(ViewResolutionStatus.Partial, resolution.Status);
        Assert.Contains("not-an-anchor", resolution.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void ATargetInTheCameraRoom_IsNeverImpossible_EvenWhenItIsOffFrame()
    {
        var bedroom = SpatialSheetFixture.Vantage(Layout, "hw-bedroom-door");
        var room = Layout.RoomByNodeId(bedroom.LocationNodeId)!;

        // nightstand-2 is in front of the camera plane but outside a narrow cone, so it is OffFrame, not impossible.
        var resolution = SpatialViewResolver.Resolve(Layout, new SpatialViewRequest(
            room.Id,
            bedroom.AnchorId,
            SpatialFacing.MinusX,
            HalfAngleDeg: 40,
            TargetAnchorIds: ["nightstand-2"]));

        Assert.NotEqual(ViewResolutionStatus.Impossible, resolution.Status);
        Assert.Contains(resolution.OffFrame, anchor => string.Equals(anchor.AnchorId, "nightstand-2", StringComparison.Ordinal));
    }
}
