using DreamGenClone.Domain.RolePlay.Spatial;
using DreamGenClone.Infrastructure.Configuration;
using DreamGenClone.Infrastructure.RolePlay.Spatial;
using DreamGenClone.Web.Application.RolePlay.Spatial;
using Microsoft.Extensions.Options;

namespace DreamGenClone.Tests.RolePlay.Spatial;

/// <summary>
/// B-169 phase 3/6 service-level acceptance: describe_view answers #1, #2 and #4 through the REAL repository, and
/// describe_path returns the ordered stop sequence (#3/#9). The plan is cached per Version (NFR-2).
/// </summary>
public sealed class SpatialViewServiceTests
{
    [Fact]
    public async Task Acceptance1_And2_ReturnTheCorrectCameraCards_ThroughTheRepository()
    {
        var (repository, service, dbPath) = await CreateServiceAsync();
        try
        {
            var kitchenNode = SpatialSheetFixture.Room(SpatialSheetFixture.Load(), "kitchen").LocationNodeId;
            var livingNode = SpatialSheetFixture.Room(SpatialSheetFixture.Load(), "living-room").LocationNodeId;

            var sliders = await service.DescribeViewAsync(kitchenNode, "hw-kitchen-sliders-out");
            Assert.NotNull(sliders);
            Assert.Equal(ViewResolutionStatus.Ok, sliders!.Resolution.Status);
            Assert.Contains(sliders.Resolution.InFrame, anchor => anchor.Name == "other trailer bay window");
            Assert.Contains(sliders.Resolution.InFrame, anchor => anchor.Name == "BBQ");
            Assert.Contains(sliders.Resolution.BehindCamera, anchor => anchor.Name == "kitchen sink");

            var bay = await service.DescribeViewAsync(livingNode, "hw-living-bay-chair-2-out");
            Assert.NotNull(bay);
            Assert.Equal(ViewResolutionStatus.Ok, bay!.Resolution.Status);
            Assert.Contains(bay.Resolution.InFrame, anchor => anchor.Name == "blue cooler");
            Assert.Contains(bay.Resolution.BehindCamera, anchor => anchor.Name == "TV");
            Assert.Contains(bay.Resolution.BehindCamera, anchor => anchor.Name == "first La-Z-Boy chair");
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    [Fact]
    public async Task Acceptance4_BedroomToLivingRoom_IsImpossibleWithTheNamedRooms()
    {
        var (_, service, dbPath) = await CreateServiceAsync();
        try
        {
            var sheet = SpatialSheetFixture.Load();
            var bedroomNode = SpatialSheetFixture.Room(sheet, "bedroom").LocationNodeId;
            var living = SpatialSheetFixture.Vantage(sheet, "hw-living-entry");

            var card = await service.DescribeViewAsync(bedroomNode, "hw-bedroom-door", living.InFrameAnchorIds);

            Assert.NotNull(card);
            Assert.Equal(ViewResolutionStatus.Impossible, card!.Resolution.Status);
            Assert.Contains("T-junction", card.Resolution.Reason!, StringComparison.Ordinal);
            Assert.Contains("Kitchen", card.Resolution.Reason!, StringComparison.Ordinal);
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    [Fact]
    public async Task DescribePath_ReturnsTheOrderedStopSequence_WithEachStopsCardAndProse()
    {
        var (_, service, dbPath) = await CreateServiceAsync();
        try
        {
            var sheet = SpatialSheetFixture.Load();
            var path = await service.DescribePathAsync(sheet.Plan.Id, "shower-to-other-trailer");

            Assert.NotNull(path);
            Assert.Equal(2, path!.Stops.Count);
            Assert.Equal([1, 2], path.Stops.Select(stop => stop.SortOrder));
            Assert.Equal("path-shower-to-other-trailer", path.Stops[0].VantageId);
            Assert.NotNull(path.Stops[0].Camera);
            Assert.Contains("shower block is behind you", path.Stops[0].ViewContext!, StringComparison.OrdinalIgnoreCase);
            Assert.Equal("path-other-trailer-door", path.Stops[1].VantageId);
            Assert.NotNull(path.Stops[1].Camera);
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    [Fact]
    public async Task DescribeView_RejectsAVantageThatDoesNotBelongToTheNode()
    {
        var (_, service, dbPath) = await CreateServiceAsync();
        try
        {
            var kitchenNode = SpatialSheetFixture.Room(SpatialSheetFixture.Load(), "kitchen").LocationNodeId;
            var card = await service.DescribeViewAsync(kitchenNode, "hw-living-entry");
            Assert.Null(card);
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    [Fact]
    public async Task AProvisionalSiteVantage_ReturnsAuthoredProseWithAPartialCard()
    {
        var (_, service, dbPath) = await CreateServiceAsync();
        try
        {
            var worldNode = SpatialSheetFixture.KnownNodeIds.First(id => id.StartsWith("6e35", StringComparison.Ordinal));
            var card = await service.DescribeViewAsync(worldNode, "path-shower-to-other-trailer");

            Assert.NotNull(card);
            Assert.Equal(ViewResolutionStatus.Partial, card!.Resolution.Status);
            Assert.Contains("provisional", card.Resolution.Reason!, StringComparison.OrdinalIgnoreCase);
            Assert.Contains(card.ValidationWarnings, warning => warning.Contains("provisional", StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    [Fact]
    public async Task WorldPlan_DescribePath_ReturnsTheCampgroundRoute()
    {
        var world = SpatialSheetFixture.LoadWorld();
        var (_, service, dbPath) = await CreateServiceAsync(world);
        try
        {
            var path = await service.DescribePathAsync(world.Plan.Id, "cw-shower-to-other-trailer");

            Assert.NotNull(path);
            Assert.Equal(2, path!.Stops.Count);
            Assert.Equal([1, 2], path.Stops.Select(stop => stop.SortOrder));
            Assert.Equal("cw-path-shower-to-other-trailer", path.Stops[0].VantageId);
            Assert.NotNull(path.Stops[0].Camera);
            Assert.Contains("shower building is behind you", path.Stops[0].ViewContext!, StringComparison.OrdinalIgnoreCase);
            Assert.Equal("cw-path-other-trailer-door", path.Stops[1].VantageId);
            Assert.NotNull(path.Stops[1].Camera);
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    private static async Task<(SpatialRepository Repository, SpatialViewService Service, string DbPath)> CreateServiceAsync(
        SpatialLayout? layout = null)
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"spatial-view-b169-{Guid.NewGuid():N}.db");
        var options = Options.Create(new PersistenceOptions { ConnectionString = $"Data Source={dbPath};Pooling=False" });
        var repository = new SpatialRepository(options);
        await repository.ImportLayoutAsync(layout ?? SpatialSheetFixture.Load());
        return (repository, new SpatialViewService(repository), dbPath);
    }

    private static void Cleanup(string dbPath)
    {
        foreach (var suffix in new[] { "", "-wal", "-shm" })
        {
            try { File.Delete(dbPath + suffix); } catch { }
        }
    }
}
