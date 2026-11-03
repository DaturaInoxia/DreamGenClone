using DreamGenClone.Application.StoryAnalysis.Abstractions;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.StoryAnalysis;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Editing;
using DreamGenClone.Web.Domain.RolePlay;
using DreamGenClone.Web.Domain.Scenarios;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// B-168: the resolver that feeds the RP location slot. It reads the world node + current node, and gates the
/// hidden-vantage text on the ACTOR's encounter profile (explicit flag, or Voyeurism above 45).
/// </summary>
public sealed class LocationNodeTextResolverTests
{
    [Fact]
    public async Task Resolve_ReturnsWorldAmbientAndNodePlace()
    {
        var resolver = new LocationNodeTextResolver(new StubAssets([World(), Trailer()]), new StubProfiles());

        var texts = await resolver.ResolveAsync(Scenario(), Session(), "Dean");

        Assert.NotNull(texts);
        Assert.Equal("A well-treed northern campground.", texts!.WorldAmbient);
        Assert.Equal("A single-wide on the near side of the grass.", texts.NodePlace);
        Assert.Equal(string.Empty, texts.VoyeurText);
    }

    [Fact]
    public async Task Resolve_AddsTheVoyeurText_WhenTheProfileFlagIsSet()
    {
        var profile = new CharacterProfile { Id = "profile-voyeur", HiddenVoyeur = true };
        var resolver = new LocationNodeTextResolver(new StubAssets([World(), Trailer()]), new StubProfiles(profile));

        var texts = await resolver.ResolveAsync(
            Scenario(new Character { Name = "Dean", DefaultEncounterProfileId = "profile-voyeur" }),
            Session(),
            "Dean");

        Assert.Equal("Through the blind gap from the other trailer.", texts!.VoyeurText);
    }

    [Fact]
    public async Task Resolve_AddsTheVoyeurText_WhenVoyeurismIsAbove45()
    {
        var profile = new CharacterProfile { Id = "profile-voyeur" };
        profile.EncounterStats["Voyeurism"] = 46;
        var resolver = new LocationNodeTextResolver(new StubAssets([World(), Trailer()]), new StubProfiles(profile));

        var texts = await resolver.ResolveAsync(
            Scenario(new Character { Name = "Dean", DefaultEncounterProfileId = "profile-voyeur" }),
            Session(),
            "Dean");

        Assert.Equal("Through the blind gap from the other trailer.", texts!.VoyeurText);
    }

    [Fact]
    public async Task Resolve_OmitsTheVoyeurText_WhenVoyeurismIsAtOrBelow45()
    {
        var profile = new CharacterProfile { Id = "profile-voyeur" };
        profile.EncounterStats["Voyeurism"] = 45;
        var resolver = new LocationNodeTextResolver(new StubAssets([World(), Trailer()]), new StubProfiles(profile));

        var texts = await resolver.ResolveAsync(
            Scenario(new Character { Name = "Dean", DefaultEncounterProfileId = "profile-voyeur" }),
            Session(),
            "Dean");

        Assert.Equal(string.Empty, texts!.VoyeurText);
    }

    [Fact]
    public async Task Resolve_OmitsTheVoyeurText_WhenTheCharacterHasNoProfileAssigned()
    {
        var resolver = new LocationNodeTextResolver(
            new StubAssets([World(), Trailer()]),
            new StubProfiles(new CharacterProfile { Id = "some-other", HiddenVoyeur = true }));

        var texts = await resolver.ResolveAsync(Scenario(new Character { Name = "Dean" }), Session(), "Dean");

        Assert.Equal(string.Empty, texts!.VoyeurText);
    }

    [Fact]
    public async Task Resolve_ReturnsNull_WhenNoNodesAreMapped()
    {
        var resolver = new LocationNodeTextResolver(new StubAssets([]), new StubProfiles());
        var scenario = new Scenario { Id = "s", Name = "n", Setting = new Setting() };

        Assert.Null(await resolver.ResolveAsync(scenario, Session(), "Dean"));
    }

    private static SceneAsset World() => new()
    {
        Id = "world",
        Name = "Camp Ground",
        Type = SceneAssetType.Location,
        LocationNodeKind = LocationNodeKind.World,
        NarrativeDescription = "A well-treed northern campground."
    };

    private static SceneAsset Trailer() => new()
    {
        Id = "trailer",
        Name = "Husband and Wife Trailer",
        Type = SceneAssetType.Location,
        LocationNodeKind = LocationNodeKind.Location,
        NarrativeDescription = "A single-wide on the near side of the grass.",
        VoyeurNarrativeDescription = "Through the blind gap from the other trailer."
    };

    private static Scenario Scenario(params Character[] characters) => new()
    {
        Id = "scenario-1",
        Name = "Campground Intimacy",
        Setting = new Setting
        {
            WorldLocation = new WorldLocationSetting { Name = "Camp Ground", AssetContainerId = "world" }
        },
        Locations =
        [
            new Location { Id = "loc-1", Name = "Husband and Wife Trailer", LocationNodeId = "trailer" }
        ],
        Characters = characters.ToList()
    };

    private static RolePlaySession Session(string? currentLocation = "Husband and Wife Trailer")
        => new() { AdaptiveState = new AdaptiveScenarioState { CurrentSceneLocation = currentLocation } };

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

    private sealed class StubProfiles(params CharacterProfile[] profiles) : ICharacterProfileService
    {
        public Task<CharacterProfile?> GetAsync(string id, CancellationToken cancellationToken = default)
            => Task.FromResult(profiles.FirstOrDefault(profile => profile.Id == id));

        public Task<IReadOnlyList<CharacterProfile>> GetAllAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<CharacterProfile>>(profiles);

        public Task<IReadOnlyList<CharacterProfile>> GetByRoleAsync(string targetRole, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<CharacterProfile>>(profiles);

        public Task SaveAsync(CharacterProfile profile, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default) => Task.FromResult(false);

        public Task EnsureDefaultsAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
