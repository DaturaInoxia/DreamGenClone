using DreamGenClone.Domain.RolePlay.Spatial;

namespace DreamGenClone.Tests.RolePlay.Spatial;

/// <summary>
/// B-169 data-model §5 rules 1–8, each with a named assertion, plus DB-vs-sheet drift reporting. The trailer sheet must
/// pass all eight against the real node ids before the importer will write anything.
/// </summary>
public sealed class SpatialLayoutValidatorTests
{
    private static readonly SpatialLayout Layout = SpatialSheetFixture.Load();

    [Fact]
    public void TheTrailerSheet_PassesEveryRule()
    {
        var result = SpatialLayoutValidator.Validate(Layout, SpatialSheetFixture.NodeExists);

        Assert.True(result.IsValid, result.Describe());
        Assert.Empty(result.Errors);
        // The two provisional path vantages have no room yet; that is reported, not failed.
        Assert.All(result.Warnings, warning => Assert.Equal("provisional-vantage", warning.Code));
    }

    [Fact]
    public void Rule1_AnUnknownNode_IsANamedError()
    {
        var layout = Layout with
        {
            Rooms = Layout.Rooms.Select(room =>
                string.Equals(room.Id, "bedroom", StringComparison.Ordinal)
                    ? room with { LocationNodeId = "missing-node" }
                    : room).ToList()
        };

        var result = SpatialLayoutValidator.Validate(layout, SpatialSheetFixture.NodeExists);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error =>
            error.Code == "unknown-node"
            && error.Message.Contains("room 'bedroom'", StringComparison.Ordinal)
            && error.Message.Contains("missing-node", StringComparison.Ordinal));
    }

    [Fact]
    public void Rule2_AnOpeningOnANonSharedBoundary_IsANamedError()
    {
        var layout = Layout with
        {
            Openings = Layout.Openings.Select(opening =>
                string.Equals(opening.Id, "living-room-opening", StringComparison.Ordinal)
                    ? opening with { WallSide = SpatialWallSide.Back }
                    : opening).ToList()
        };

        var result = SpatialLayoutValidator.Validate(layout, SpatialSheetFixture.NodeExists);

        Assert.Contains(result.Errors, error => error.Code == "opening-boundary"
            && error.Message.Contains("living-room-opening", StringComparison.Ordinal));
    }

    [Fact]
    public void Rule3_ACameraAnchorOwnedByAnotherRoom_IsANamedError()
    {
        var layout = Layout with
        {
            Anchors = Layout.Anchors.Select(anchor =>
                string.Equals(anchor.Id, "kitchen-sliders", StringComparison.Ordinal)
                    ? anchor with { OwnerNodeId = SpatialSheetFixture.Room(Layout, "living-room").LocationNodeId }
                    : anchor).ToList()
        };

        var result = SpatialLayoutValidator.Validate(layout, SpatialSheetFixture.NodeExists);

        Assert.Contains(result.Errors, error => error.Code == "vantage-camera-owner"
            && error.Message.Contains("kitchen-sliders", StringComparison.Ordinal));
    }

    [Fact]
    public void Rule4_AnInFrameAnchorThatCannotResolve_IsANamedPartialWarning()
    {
        var vantage = SpatialSheetFixture.Vantage(Layout, "hw-bathroom-door") with
        {
            InFrameAnchorIds = [.. SpatialSheetFixture.Vantage(Layout, "hw-bathroom-door").InFrameAnchorIds, "phantom-anchor"]
        };
        var layout = SpatialSheetFixture.WithVantage(Layout, vantage);

        var result = SpatialLayoutValidator.Validate(layout, SpatialSheetFixture.NodeExists);

        Assert.True(result.IsValid);
        Assert.Contains(result.Warnings, warning => warning.Code == "vantage-partial"
            && warning.Message.Contains("phantom-anchor", StringComparison.Ordinal));
    }

    [Fact]
    public void Rule5_AnOffFrameNameInTheImagePrompt_IsANamedError()
    {
        var vantage = SpatialSheetFixture.Vantage(Layout, "hw-living-bay-chair-2-out") with
        {
            ImagePrompt = "Photorealistic view past the bay window, with the couch and TV visible behind the chair, no people."
        };
        var layout = SpatialSheetFixture.WithVantage(Layout, vantage);

        var result = SpatialLayoutValidator.Validate(layout, SpatialSheetFixture.NodeExists);

        Assert.Contains(result.Errors, error => error.Code == "off-frame-name"
            && error.Message.Contains("hw-living-bay-chair-2-out", StringComparison.Ordinal)
            && error.Message.Contains("couch", StringComparison.Ordinal));
    }

    [Fact]
    public void Rule6_ACompassTerm_IsANamedError_InEitherProseRegister()
    {
        var withCompassPrompt = SpatialSheetFixture.Vantage(Layout, "hw-kitchen-sliders-out") with
        {
            ImagePrompt = "Photorealistic view facing north across the lawn, no people."
        };
        var withCompassContext = SpatialSheetFixture.Vantage(Layout, "hw-kitchen-sliders-out") with
        {
            ViewContext = "The deck faces south toward the lawn."
        };

        foreach (var vantage in new[] { withCompassPrompt, withCompassContext })
        {
            var result = SpatialLayoutValidator.Validate(SpatialSheetFixture.WithVantage(Layout, vantage), SpatialSheetFixture.NodeExists);
            Assert.Contains(result.Errors, error => error.Code == "compass-term");
        }
    }

    [Fact]
    public void Rule7_APositivePeopleTermIsAnError_ButTheStandardNoPeopleClauseIsNot()
    {
        var withPeople = SpatialSheetFixture.Vantage(Layout, "hw-kitchen-sliders-out") with
        {
            ImagePrompt = "Photorealistic view across the lawn, a man stands on the deck."
        };
        var withNegation = SpatialSheetFixture.Vantage(Layout, "hw-kitchen-sliders-out") with
        {
            ImagePrompt = "Photorealistic view across the lawn, wide angle, natural colour, no people."
        };

        var peopleResult = SpatialLayoutValidator.Validate(SpatialSheetFixture.WithVantage(Layout, withPeople), SpatialSheetFixture.NodeExists);
        Assert.Contains(peopleResult.Errors, error => error.Code == "people-term");

        var negationResult = SpatialLayoutValidator.Validate(SpatialSheetFixture.WithVantage(Layout, withNegation), SpatialSheetFixture.NodeExists);
        Assert.DoesNotContain(negationResult.Errors, error => error.Code == "people-term");
    }

    [Fact]
    public void Rule8_TwoPrimaryVantagesForOneNode_IsANamedError()
    {
        var layout = Layout with
        {
            Vantages = Layout.Vantages.Select(vantage =>
                string.Equals(vantage.Id, "hw-kitchen-sliders-out", StringComparison.Ordinal)
                    ? vantage with { IsPrimary = true }
                    : vantage).ToList()
        };

        var result = SpatialLayoutValidator.Validate(layout, SpatialSheetFixture.NodeExists);

        Assert.Contains(result.Errors, error => error.Code == "multiple-primary"
            && error.Message.Contains("hw-kitchen-archway", StringComparison.Ordinal));
    }

    [Fact]
    public void DriftBetweenTheSheetAndTheDatabase_IsReported_NotOverwritten()
    {
        var database = Layout with
        {
            Anchors = Layout.Anchors.Select(anchor =>
                string.Equals(anchor.Id, "bbq", StringComparison.Ordinal)
                    ? anchor with { X = 0.81 }
                    : anchor).ToList()
        };

        var result = SpatialLayoutValidator.Validate(Layout, SpatialSheetFixture.NodeExists, database);

        Assert.True(result.IsValid);
        Assert.Contains(result.Drift, item => item.Contains("anchor position 'bbq'", StringComparison.Ordinal));
    }
}
