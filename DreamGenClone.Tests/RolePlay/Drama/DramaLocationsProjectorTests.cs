using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Editing;
using DreamGenClone.Web.Domain.Scenarios;

namespace DreamGenClone.Tests.RolePlay.Drama;

/// <summary>
/// The Drama location bridge: asset-backed locations are projected from the scenario-linked tree every time a new
/// session is created. The tests pin the membership rule (linked nodes + descendants), the prose/voyeur source, the
/// explicit metadata precedence, the documented defaults, and the fail-fast cases.
/// </summary>
public sealed class DramaLocationsProjectorTests
{
    [Fact]
    public async Task ProjectAsync_UsesAssetProseAndVoyeurForScenarioLinkedLocations()
    {
        var scenario = Scenario(
            Location("loc-living", "Living and Dining Room", "node-living"),
            Location("loc-guest", "Guest Room", "node-guest"));
        var assets = new[]
        {
            Node("node-living", "Living and Dining Room", dramaId: "living-room", sort: 0,
                narrative: "The party is loudest in the front room.", scenarioLocationId: "loc-living", privacy: 20),
            Node("node-kitchen", "Kitchen", parent: "node-living", dramaId: "kitchen", sort: 1,
                narrative: "The kitchen is muffled and warm.", voyeur: "From the back hall, the kitchen door is open."),
            Node("node-guest", "Guest Room", dramaId: "guest-room", sort: 2,
                narrative: "A quiet upstairs bedroom.", voyeur: "From the closet, the bed is in a narrow line of sight.",
                scenarioLocationId: "loc-guest", privacy: 75),
        };
        var setup = DramaFixtures.Setup() with
        {
            StartPresence = [new Presence("becky", "guest-room")],
        };

        var resolved = await DramaLocationsProjector.ProjectAsync(scenario, setup, new StubAssets(assets));

        Assert.Equal(3, resolved.Locations.Count);
        Assert.Equal(["living-room", "kitchen", "guest-room"], resolved.Locations.Select(location => location.Id));
        var living = resolved.Locations[0];
        Assert.Equal("The party is loudest in the front room.", living.Description);
        Assert.Equal("loc-living", living.LegacyLocationId);
        Assert.Equal(20m, living.Privacy);
        var kitchen = resolved.Locations[1];
        Assert.Equal("From the back hall, the kitchen door is open.", kitchen.VoyeurDescription);
        var guest = resolved.Locations[2];
        Assert.Equal(75m, guest.Privacy);
        Assert.Equal("From the closet, the bed is in a narrow line of sight.", guest.VoyeurDescription);
    }

    [Fact]
    public async Task ProjectAsync_SourceOfTruthIsTheScenarioLinks_OrphanAssetIsExcluded()
    {
        var scenario = Scenario(Location("loc-living", "Living", "node-living"));
        var assets = new[]
        {
            Node("node-living", "Living", dramaId: "living-room", narrative: "A room."),
            Node("node-orphan", "Old Bunkie", dramaId: "old-bunkie", narrative: "An orphaned asset row."),
        };

        var resolved = await DramaLocationsProjector.ProjectAsync(scenario, DramaFixtures.Setup(), new StubAssets(assets));

        Assert.Single(resolved.Locations);
        Assert.Equal("living-room", resolved.Locations[0].Id);
    }

    [Fact]
    public async Task ProjectAsync_KeepsAuthoredDramaOnlyLocations()
    {
        var scenario = Scenario(Location("loc-living", "Living", "node-living"));
        var assets = new[] { Node("node-living", "Living", dramaId: "living-room", narrative: "A room.") };
        var setup = DramaFixtures.Setup() with
        {
            Locations =
            [
                new LocationDefinition(
                    "hallway", "Hallway", null, 10m, ["living-room"], "The spine of the house.",
                    Surfaces: ["wall", "floor"], UndressLimit: "none", Facilities: [], Sound: "carries",
                    WalkIn: true, Opportunity: "brief", IsDramaOnly: true),
                DramaFixtures.Setup().Locations[0],
            ],
        };

        var resolved = await DramaLocationsProjector.ProjectAsync(scenario, setup, new StubAssets(assets));

        Assert.Equal(2, resolved.Locations.Count);
        Assert.Contains(resolved.Locations, location => location.Id == "hallway" && location.IsDramaOnly);
    }

    /// <summary>
    /// 2026-11-21: the resolved setup a session actually runs against must carry the authored OWNER, or the escalation's
    /// suitability ranking silently falls back to privacy. The measured harness run of the 1.5.3 pack projected every
    /// place with <c>ownerRole: null</c> and the ladder relocated to the garden — exactly the pre-fix privacy pick.
    /// </summary>
    [Fact]
    public async Task ProjectAsync_CarriesTheAuthoredPlaceOwner()
    {
        var scenario = Scenario(
            Location("loc-guest", "Guest room", "node-guest"),
            Location("loc-living", "Living", "node-living"));
        var assets = new[]
        {
            Node("node-guest", "Guest room", dramaId: "guest-room", narrative: "Their room."),
            Node("node-living", "Living", dramaId: "living-room", narrative: "A room."),
        };

        var resolved = await DramaLocationsProjector.ProjectAsync(
            scenario,
            DramaFixtures.Setup(),
            new StubAssets(assets));

        Assert.Equal("husband-wife", resolved.Locations.Single(location => location.Id == "guest-room").OwnerRole);
        Assert.Equal("shared", resolved.Locations.Single(location => location.Id == "living-room").OwnerRole);
    }

    [Fact]
    public async Task ProjectAsync_DerivesPrivacyFromPathHintsWhenNoExplicitValue()
    {
        var scenario = Scenario(Location("loc-secret", "Secluded Room", "node-secret"));
        var assets = new[]
        {
            Node("node-secret", "Secluded Room", dramaId: "secret", narrative: "A private room.",
                hints: LocationPathHint.FullySecludedPrivate | LocationPathHint.SafeSecure),
        };

        var resolved = await DramaLocationsProjector.ProjectAsync(
            scenario,
            DramaFixtures.Setup() with
            {
                Locations =
                [
                    .. DramaFixtures.Setup().Locations,
                    new LocationDefinition(
                        "secret", "Secluded Room", null, 90m, [], "A private room.",
                        Surfaces: ["bed", "wall", "floor"], UndressLimit: "full", Facilities: ["lock"],
                        Sound: "quiet", WalkIn: true, Opportunity: "long"),
                ],
            },
            new StubAssets(assets));

        Assert.Equal(90m, resolved.Locations[0].Privacy);
    }

    [Fact]
    public async Task ProjectAsync_FailsWhenAStartPresenceLocationIsGone()
    {
        var scenario = Scenario(Location("loc-living", "Living", "node-living"));
        var assets = new[] { Node("node-living", "Living", dramaId: "living-room", narrative: "A room.") };
        var setup = DramaFixtures.Setup() with
        {
            StartPresence = [new Presence("becky", "guest-room")],
        };

        var exception = await Assert.ThrowsAsync<DramaConfigurationException>(() =>
            DramaLocationsProjector.ProjectAsync(scenario, setup, new StubAssets(assets)));

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains("guest-room", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ProjectAsync_FailsWhenALinkedNodeHasNoProse()
    {
        var scenario = Scenario(Location("loc-living", "Living", "node-living"));
        var assets = new[] { Node("node-living", "Living", dramaId: "living-room", narrative: "") };

        var exception = await Assert.ThrowsAsync<DramaConfigurationException>(() =>
            DramaLocationsProjector.ProjectAsync(scenario, DramaFixtures.Setup(), new StubAssets(assets)));

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains("no narrative description", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ProjectAsync_FailsWhenTheScenarioHasNoLocations()
    {
        var setup = DramaFixtures.Setup() with { StartPresence = [] };

        var exception = await Assert.ThrowsAsync<DramaConfigurationException>(() =>
            DramaLocationsProjector.ProjectAsync(Scenario(), setup, new StubAssets([])));

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains("no Drama locations", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void PrivacyFromPathHints_UsesTheDocumentedPrecedence()
    {
        Assert.Equal(90m, DramaLocationsProjector.PrivacyFromPathHints(LocationPathHint.FullySecludedPrivate));
        Assert.Equal(75m, DramaLocationsProjector.PrivacyFromPathHints(LocationPathHint.SafeSecure));
        Assert.Equal(65m, DramaLocationsProjector.PrivacyFromPathHints(LocationPathHint.CloseQuarters));
        Assert.Equal(50m, DramaLocationsProjector.PrivacyFromPathHints(LocationPathHint.AudibleNeighbours));
        Assert.Equal(35m, DramaLocationsProjector.PrivacyFromPathHints(LocationPathHint.OpenSightline));
        Assert.Equal(25m, DramaLocationsProjector.PrivacyFromPathHints(LocationPathHint.PublicRisk));
        Assert.Equal(50m, DramaLocationsProjector.PrivacyFromPathHints(null));
    }

    private static Scenario Scenario(params DreamGenClone.Web.Domain.Scenarios.Location[] locations) => new()
    {
        Id = "party",
        Name = "The Party",
        Locations = locations.ToList(),
    };

    private static DreamGenClone.Web.Domain.Scenarios.Location Location(
        string id,
        string name,
        string nodeId) => new()
    {
        Id = id,
        Name = name,
        LocationNodeId = nodeId,
    };

    private static SceneAsset Node(
        string id,
        string name,
        string? parent = null,
        string? dramaId = null,
        int sort = 0,
        string? narrative = "A place.",
        string? voyeur = null,
        string? scenarioLocationId = null,
        int? privacy = null,
        LocationPathHint? hints = null) => new()
    {
        Id = id,
        Name = name,
        Type = SceneAssetType.Location,
        ParentAssetId = parent,
        ScenarioId = "party",
        ScenarioLocationId = scenarioLocationId,
        DramaInclude = true,
        DramaLocationId = dramaId,
        DramaPrivacy = privacy,
        DramaAdjacentJson = null,
        LocationNodeKind = parent is null ? LocationNodeKind.Location : LocationNodeKind.SubSpace,
        NarrativeDescription = narrative,
        VoyeurNarrativeDescription = voyeur,
        PathHints = hints,
        SortOrder = sort,
    };

    private sealed class StubAssets(IReadOnlyList<SceneAsset> assets) : ISceneAssetService
    {
        public Task<SceneAsset?> GetAssetAsync(string assetId, CancellationToken cancellationToken = default)
            => Task.FromResult(assets.FirstOrDefault(asset => asset.Id == assetId));

        public Task<IReadOnlyList<SceneAsset>> ListAssetsAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(assets);

        public Task<SceneAsset> CreateAssetAsync(string name, SceneAssetType type, string? characterProfileId = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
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
        public Task<SceneAsset> RenameAssetAsync(string assetId, string name, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task DeleteAssetAsync(string assetId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
