using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Editing;
using DreamGenClone.Web.Application.Scenarios;
using DreamGenClone.Web.Domain.Scenarios;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// B-168 maintenance verbs: a rename reaches the scenario location that points at the node (the moment-resolver key),
/// and a move reparents with a cycle guard.
/// </summary>
public sealed class LocationMaintenanceServiceTests
{
    [Fact]
    public async Task Rename_UpdatesTheNodeAndTheScenarioLocationThatPointsAtIt()
    {
        var assets = new StubAssets(
            Node("node-1", "Old Name"));
        var scenario = new Scenario
        {
            Id = "scenario-1",
            Name = "Campground Intimacy",
            Locations = [new Location { Id = "loc-1", Name = "Old Name", LocationNodeId = "node-1" }]
        };
        var scenarios = new FakeScenarioService(scenario);

        var service = new LocationMaintenanceService(assets, scenarios);
        var renamed = await service.RenameAsync("node-1", "Husband and Wife Trailer");

        Assert.Equal("Husband and Wife Trailer", renamed.Name);
        Assert.Equal("Husband and Wife Trailer", scenario.Locations[0].Name);
        Assert.Equal(1, scenarios.SaveCount);
    }

    [Fact]
    public async Task Rename_DoesNotTouchAScenarioThatDoesNotPointAtTheNode()
    {
        var assets = new StubAssets(Node("node-1", "Old Name"));
        var scenario = new Scenario
        {
            Id = "scenario-1",
            Name = "Campground Intimacy",
            Locations = [new Location { Id = "loc-1", Name = "Elsewhere", LocationNodeId = "node-2" }]
        };
        var scenarios = new FakeScenarioService(scenario);

        await new LocationMaintenanceService(assets, scenarios).RenameAsync("node-1", "New Name");

        Assert.Equal("Elsewhere", scenario.Locations[0].Name);
        Assert.Equal(0, scenarios.SaveCount);
    }

    [Fact]
    public async Task Move_ReparentsUnderANewLocation()
    {
        var assets = new StubAssets(Node("node-1", "Bedroom"), Node("node-2", "Trailer"));
        var service = new LocationMaintenanceService(assets, new FakeScenarioService());

        var moved = await service.MoveAsync("node-1", "node-2");

        Assert.Equal("node-2", moved.ParentAssetId);
    }

    [Fact]
    public async Task Move_ToRoot_ClearsTheParent()
    {
        var root = Node("node-2", "Trailer");
        var child = Node("node-1", "Bedroom", parentId: "node-2");
        var assets = new StubAssets(root, child);
        var service = new LocationMaintenanceService(assets, new FakeScenarioService());

        var moved = await service.MoveAsync("node-1", null);

        Assert.Null(moved.ParentAssetId);
    }

    [Fact]
    public async Task Move_RefusesMovingUnderItsOwnDescendant()
    {
        // node-2 is a child of node-1, so moving node-1 under node-2 would create a cycle.
        var assets = new StubAssets(
            Node("node-1", "Trailer"),
            Node("node-2", "Bedroom", parentId: "node-1"));
        var service = new LocationMaintenanceService(assets, new FakeScenarioService());

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.MoveAsync("node-1", "node-2"));

        Assert.Contains("descendant", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Move_RefusesANonLocationParent()
    {
        var assets = new StubAssets(
            Node("node-1", "Trailer"),
            new SceneAsset { Id = "wardrobe-1", Name = "Wardrobe", Type = SceneAssetType.Wardrobe });
        var service = new LocationMaintenanceService(assets, new FakeScenarioService());

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.MoveAsync("node-1", "wardrobe-1"));

        Assert.Contains("not a location", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Delete_DelegatesToTheAssetService()
    {
        var assets = new StubAssets(Node("node-1", "Trailer"));
        await new LocationMaintenanceService(assets, new FakeScenarioService()).DeleteAsync("node-1");

        Assert.Equal("node-1", assets.DeletedId);
    }

    [Fact]
    public async Task Reorder_SwapsTheNodeWithItsNextSibling()
    {
        var first = Node("node-a", "A");
        var second = Node("node-b", "B");
        var assets = new StubAssets(first, second);

        await new LocationMaintenanceService(assets, new FakeScenarioService()).ReorderAsync("node-a", 1);

        Assert.Equal(1, first.SortOrder);
        Assert.Equal(0, second.SortOrder);
    }

    [Fact]
    public async Task Merge_MovesImagesAndChildrenThenRepointsTheScenarioAndDeletesTheSource()
    {
        var source = Node("source", "Duplicate");
        var target = Node("target", "Survivor");
        var child = Node("child", "Room", parentId: "source");
        var assets = new StubAssets(source, target, child);
        var scenario = new Scenario
        {
            Id = "scenario-1",
            Name = "Campground Intimacy",
            Locations = [new Location { Id = "loc-1", Name = "Duplicate", LocationNodeId = "source" }]
        };
        var scenarios = new FakeScenarioService(scenario);

        var survivor = await new LocationMaintenanceService(assets, scenarios).MergeAsync("source", "target");

        Assert.Equal("target", survivor.Id);
        Assert.Equal("source", assets.ReassignedFrom);
        Assert.Equal("target", assets.ReassignedTo);
        Assert.Equal("target", child.ParentAssetId);
        Assert.Equal("target", scenario.Locations[0].LocationNodeId);
        Assert.Equal("Survivor", scenario.Locations[0].Name);
        Assert.Equal("source", assets.DeletedId);
    }

    [Fact]
    public async Task Merge_RefusesMergingIntoItsOwnDescendant()
    {
        var assets = new StubAssets(
            Node("source", "Parent"),
            Node("child", "Child", parentId: "source"));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => new LocationMaintenanceService(assets, new FakeScenarioService()).MergeAsync("source", "child"));

        Assert.Contains("descendant", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Null(assets.DeletedId);
    }

    private static SceneAsset Node(string id, string name, string? parentId = null) => new()
    {
        Id = id,
        Name = name,
        Type = SceneAssetType.Location,
        LocationNodeKind = LocationNodeKind.Location,
        ParentAssetId = parentId
    };

    private sealed class StubAssets(params SceneAsset[] assets) : ISceneAssetService
    {
        private readonly List<SceneAsset> _assets = assets.ToList();

        public string? DeletedId { get; private set; }

        public string? ReassignedFrom { get; private set; }

        public string? ReassignedTo { get; private set; }

        public Task SetSortOrderAsync(string assetId, int? sortOrder, CancellationToken cancellationToken = default)
        {
            _assets.First(asset => asset.Id == assetId).SortOrder = sortOrder;
            return Task.CompletedTask;
        }

        public Task<int> ReassignImagesAsync(string fromAssetId, string toAssetId, CancellationToken cancellationToken = default)
        {
            ReassignedFrom = fromAssetId;
            ReassignedTo = toAssetId;
            return Task.FromResult(0);
        }

        public Task<SceneAsset?> GetAssetAsync(string assetId, CancellationToken cancellationToken = default)
            => Task.FromResult(_assets.FirstOrDefault(asset => asset.Id == assetId));

        public Task<IReadOnlyList<SceneAsset>> ListAssetsAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<SceneAsset>>(_assets);

        public Task<SceneAsset> RenameAssetAsync(string assetId, string name, CancellationToken cancellationToken = default)
        {
            var asset = _assets.First(asset => asset.Id == assetId);
            asset.Name = name.Trim();
            return Task.FromResult(asset);
        }

        public Task<SceneAsset> UpdateLocationContainerAsync(
            string assetId,
            string name,
            string? description,
            string? parentAssetId,
            CancellationToken cancellationToken = default)
        {
            var asset = _assets.First(asset => asset.Id == assetId);
            asset.Name = name;
            asset.ParentAssetId = string.IsNullOrWhiteSpace(parentAssetId) ? null : parentAssetId;
            return Task.FromResult(asset);
        }

        public Task DeleteAssetAsync(string assetId, CancellationToken cancellationToken = default)
        {
            DeletedId = assetId;
            return Task.CompletedTask;
        }

        public Task<SceneAsset> CreateAssetAsync(string name, SceneAssetType type, string? characterProfileId = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<SceneAsset> CreateLocationContainerAsync(string name, string description, string? scenarioId, string? scenarioLocationId, string? parentAssetId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<SceneAssetImage> AddGeneratedImageAsync(string assetId, string prompt, string modelId, string imageSize, CancellationToken cancellationToken = default, IReadOnlyList<ReferenceApplicationSelection>? referenceApplications = null, string? candidateBatchId = null, SceneAssetImageGenerationOptions? options = null) => throw new NotSupportedException();
        public Task<SceneAssetImage> AddUploadedImageAsync(string assetId, string fileName, Stream content, CancellationToken cancellationToken = default, string? candidateBatchId = null) => throw new NotSupportedException();
        public Task<SceneAssetImage> AddDerivedImageAsync(string assetId, string sourceImageId, MediaEditOperationKind operation, string fileName, Stream content, CancellationToken cancellationToken = default, string? candidateBatchId = null) => throw new NotSupportedException();
        public Task<SceneAssetImage> EnqueueImageEditAsync(string assetId, string sourceImageId, string editPrompt, string modelId, CancellationToken cancellationToken = default, string? candidateBatchId = null, IReadOnlyList<ReferenceApplicationSelection>? referenceApplications = null) => throw new NotSupportedException();
        public Task<IReadOnlyList<SceneAssetImage>> ListImagesAsync(string assetId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<SceneAssetImage?> GetImageAsync(string imageId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<SceneAssetImage>> ListImagesByCandidateBatchAsync(string candidateBatchId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task SetImageCandidateDecisionAsync(string imageId, SceneAssetCandidateDecision decision, string? notes, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task SetImageValidationResultAsync(string imageId, string? validationResultJson, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task SetImagePipelineStepsAsync(string imageId, string? pipelineStepsJson, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task DeleteImageAsync(string imageId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<SceneAssetImage> ApproveImageForProductionAsync(string imageId, string sourceProvenanceJson, SceneAssetConsentState consentState, SceneAssetLicenseState licenseState, string licenseLabel, SceneAssetApprovedUseScope approvedUseScope, string contentPolicyKey, string compatibilityMetadataJson, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<(SceneAsset Asset, SceneAssetImage Image, Stream Stream)> OpenImageForDownloadAsync(string imageId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<SceneAsset> CreateFromPromptAsync(string name, string prompt, SceneAssetType type, string modelId, string imageSize, string? candidateBatchId = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<SceneAsset> CreateFromUploadAsync(string name, SceneAssetType type, string fileName, Stream content, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<SceneAsset> EnqueueEditAsync(string sourceAssetId, string name, string editPrompt, string modelId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task EnqueueProfilePackAsync(SceneAssetProfilePackJobPayload payload, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<SceneAsset>> ListAssetsByPackAsync(string identityPackId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<SceneAsset> ApproveForProductionAsync(string assetId, string sourceProvenanceJson, SceneAssetConsentState consentState, SceneAssetLicenseState licenseState, string licenseLabel, SceneAssetApprovedUseScope approvedUseScope, string contentPolicyKey, string compatibilityMetadataJson, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<(SceneAsset Asset, Stream Stream)> OpenForDownloadAsync(string assetId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class FakeScenarioService(params Scenario[] scenarios) : IScenarioService
    {
        public List<Scenario> Scenarios { get; } = scenarios.ToList();

        public int SaveCount { get; private set; }

        public Task<List<Scenario>> GetAllScenariosAsync() => Task.FromResult(Scenarios.ToList());

        public Task<Scenario> SaveScenarioAsync(Scenario scenario)
        {
            SaveCount++;
            return Task.FromResult(scenario);
        }

        public Task<Scenario> CreateScenarioAsync(string name, string? description = null) => throw new NotSupportedException();
        public Task<Scenario?> GetScenarioAsync(string id) => Task.FromResult(Scenarios.FirstOrDefault(scenario => scenario.Id == id));
        public Task<bool> DeleteScenarioAsync(string id) => throw new NotSupportedException();
        public Task<Scenario> CloneScenarioAsync(string id, string newName) => throw new NotSupportedException();
    }
}
