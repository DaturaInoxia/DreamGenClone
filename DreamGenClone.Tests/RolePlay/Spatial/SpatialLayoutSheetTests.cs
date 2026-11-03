using DreamGenClone.Domain.RolePlay.Spatial;

namespace DreamGenClone.Tests.RolePlay.Spatial;

/// <summary>
/// B-169 FR-7 / D12: schema v2 is the authoring format. Parsing is total (named errors, no silent skip), the v1 sheet
/// migrates with its prose preserved verbatim, and a v2 sheet round-trips through export.
/// </summary>
public sealed class SpatialLayoutSheetTests
{
    [Fact]
    public void TheMigratedTrailerSheet_ParsesWithNoErrors_AndHasTheSevenTrailerVantages()
    {
        var result = SpatialLayoutSheet.Parse(SpatialSheetFixture.SheetJson);

        Assert.True(result.Succeeded, string.Join("; ", result.Errors));
        var layout = result.Layout!;
        Assert.Equal("campground.husband-wife-trailer", layout.Plan.Id);
        Assert.Contains("\"schema\": \"world-layout/v2\"", SpatialLayoutSheet.Serialize(layout), StringComparison.Ordinal);
        Assert.Equal(5, layout.Rooms.Count);
        Assert.Equal(11, layout.Openings.Count);
        Assert.Equal(9, layout.Vantages.Count);

        var trailerVantages = layout.Vantages.Where(vantage => layout.RoomByNodeId(vantage.LocationNodeId) is not null).ToList();
        Assert.Equal(7, trailerVantages.Count);
        Assert.Equal(2, layout.Vantages.Count(vantage => vantage.Provisional));
    }

    [Fact]
    public void TheLiveTrailerSheet_StillParses()
    {
        // Syntax only: the operator may be mid-edit of the rooms/openings/vantages, so this test does not pin counts or
        // geometry. Semantic problems are reported by `validate-layout`, and the pinned fixture carries the acceptance
        // content the resolver tests need.
        var result = SpatialLayoutSheet.Parse(File.ReadAllText(SpatialSheetFixture.LiveSheetPath));

        Assert.True(result.Succeeded, string.Join("; ", result.Errors));
    }

    [Fact]
    public void AV2Sheet_RoundTripsThroughSerializeAndParse()
    {
        var first = SpatialLayoutSheet.Parse(SpatialSheetFixture.SheetJson).Layout!;
        var serialized = SpatialLayoutSheet.Serialize(first);
        var second = SpatialLayoutSheet.Parse(serialized);

        Assert.True(second.Succeeded, string.Join("; ", second.Errors));
        var reread = second.Layout!;

        Assert.Equal(first.Plan, reread.Plan);
        Assert.Equal(first.Rooms.Count, reread.Rooms.Count);
        Assert.Equal(first.Openings.Count, reread.Openings.Count);
        Assert.Equal(first.Anchors.Count, reread.Anchors.Count);
        Assert.Equal(first.Vantages.Count, reread.Vantages.Count);

        foreach (var room in first.Rooms)
        {
            Assert.Equal(room, reread.RoomById(room.Id));
        }

        foreach (var vantage in first.Vantages)
        {
            var roundTripped = reread.VantageById(vantage.Id)!;
            Assert.Equal(vantage.Name, roundTripped.Name);
            Assert.Equal(vantage.AnchorId, roundTripped.AnchorId);
            Assert.Equal(vantage.Facing, roundTripped.Facing);
            Assert.Equal(vantage.HalfAngleDeg, roundTripped.HalfAngleDeg);
            Assert.Equal(vantage.InFrameAnchorIds, roundTripped.InFrameAnchorIds);
            Assert.Equal(vantage.BehindCameraAnchorIds, roundTripped.BehindCameraAnchorIds);
            Assert.Equal(vantage.OffFrameAnchorIds, roundTripped.OffFrameAnchorIds);
            Assert.Equal(vantage.ViewContext, roundTripped.ViewContext);
            Assert.Equal(vantage.ImagePrompt, roundTripped.ImagePrompt);
            Assert.Equal(vantage.IsPrimary, roundTripped.IsPrimary);
            Assert.Equal(vantage.Provisional, roundTripped.Provisional);
        }
    }

    [Fact]
    public void AV1Sheet_MigratesToV2_WithAllProseVerbatim_AndMarkedEstimates()
    {
        const string v1 = """
            {
              "schema": "world-layout/v1",
              "schemaVersion": 1,
              "id": "plan.v1",
              "name": "V1 Plan",
              "worldNodeId": "world",
              "rooms": [
                {
                  "id": "room-a",
                  "nodeId": "node-a",
                  "name": "Room A",
                  "bounds": { "x0": 0, "y0": 0, "x1": 0.5, "y1": 1 },
                  "walls": {
                    "outer": { "y": 0, "openings": ["small-window"] },
                    "inner": { "y": 1, "openings": [] }
                  },
                  "anchors": [
                    { "id": "bed", "name": "bed", "position": "centered", "notes": "head against inner wall" }
                  ]
                },
                {
                  "id": "room-b",
                  "nodeId": "node-b",
                  "name": "Room B",
                  "bounds": { "x0": 0.5, "y0": 0, "x1": 1, "y1": 1 },
                  "walls": { "inner": { "y": 1, "openings": [] } }
                }
              ],
              "vantages": [
                {
                  "id": "view-a",
                  "name": "View A",
                  "location": "room-a",
                  "camera": { "anchor": "the doorway", "facing": "back (-x)" },
                  "inFrame": ["the bed, centered", "the far window"],
                  "behindCamera": ["the doorway"],
                  "offFrame": ["the other room"],
                  "viewContext": "The room from the doorway.",
                  "imagePrompt": "Photorealistic room, no people."
                }
              ]
            }
            """;

        var result = SpatialLayoutSheet.MigrateV1(v1);

        Assert.True(result.Succeeded, string.Join("; ", result.Errors));
        var layout = result.Layout!;
        Assert.Equal(2, layout.Plan.Version); // migration writes the v2 schema version
        Assert.Equal(2, layout.Rooms.Count);
        Assert.Single(layout.Anchors.Where(anchor => anchor.Id == "bed"));
        var bed = layout.AnchorById("bed")!;
        Assert.Contains("centered", bed.Notes, StringComparison.Ordinal);
        Assert.Contains("head against inner wall", bed.Notes, StringComparison.Ordinal);
        Assert.Contains("estimated", bed.Notes, StringComparison.OrdinalIgnoreCase);

        Assert.Contains(layout.Openings, opening => opening.Id == "small-window" && opening.ConnectsNodeId is null);
        Assert.Contains(layout.Anchors, anchor => anchor.Kind == SpatialAnchorKind.StandingPoint);

        var vantage = Assert.Single(layout.Vantages);
        Assert.Equal("The room from the doorway.", vantage.ViewContext);
        Assert.Equal("Photorealistic room, no people.", vantage.ImagePrompt);
        Assert.Equal(SpatialFacing.MinusX, vantage.Facing);
        Assert.Equal(["the bed, centered", "the far window"], vantage.InFrameNotes);
        Assert.Equal(["the doorway"], vantage.BehindCameraNotes);
        Assert.Equal(["the other room"], vantage.OffFrameNotes);
        Assert.Contains(vantage.InFrameAnchorIds, id => layout.AnchorById(id)?.Id == "bed");
        Assert.Contains(layout.Anchors, anchor => anchor.Name == "the doorway" && anchor.OwnerNodeId == "node-a");
    }

    [Fact]
    public void AMalformedSheet_IsANamedError_NotAnException()
    {
        var result = SpatialLayoutSheet.Parse("{ this is not json");

        Assert.False(result.Succeeded);
        Assert.Null(result.Layout);
        Assert.Contains(result.Errors, error => error.Contains("malformed", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void AnUnknownWallSideOrKind_IsANamedError()
    {
        var result = SpatialLayoutSheet.Parse("""
            {
              "schema": "world-layout/v2",
              "id": "p", "worldNodeId": "w", "name": "P",
              "rooms": [ { "id": "r", "nodeId": "n", "name": "R", "bounds": { "x0": 0, "y0": 0, "x1": 1, "y1": 1 } } ],
              "openings": [
                { "id": "o", "roomId": "r", "wallSide": "sideways", "alongStart": 0.1, "alongEnd": 0.2, "kind": "window", "connects": "exterior" }
              ]
            }
            """);

        Assert.False(result.Succeeded);
        Assert.Contains(result.Errors, error => error.Contains("unknown wallSide 'sideways'", StringComparison.Ordinal));
    }

    [Fact]
    public void AnOpeningThatNamesANonRoomConnector_IsANamedError()
    {
        var result = SpatialLayoutSheet.Parse("""
            {
              "schema": "world-layout/v2",
              "id": "p", "worldNodeId": "w", "name": "P",
              "rooms": [ { "id": "r", "nodeId": "n", "name": "R", "bounds": { "x0": 0, "y0": 0, "x1": 1, "y1": 1 } } ],
              "openings": [
                { "id": "o", "roomId": "r", "wallSide": "outer", "alongStart": 0.1, "alongEnd": 0.2, "kind": "door", "connects": "nowhere" }
              ]
            }
            """);

        Assert.False(result.Succeeded);
        Assert.Contains(result.Errors, error => error.Contains("neither 'exterior' nor a room id", StringComparison.Ordinal));
    }
}
