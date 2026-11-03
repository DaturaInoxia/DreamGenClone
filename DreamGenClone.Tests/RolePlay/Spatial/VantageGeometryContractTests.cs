using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.RolePlay.Spatial;
using DreamGenClone.Infrastructure.Configuration;
using DreamGenClone.Infrastructure.RolePlay.Spatial;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Editing;
using DreamGenClone.Web.Application.RolePlay.Evaluation;
using DreamGenClone.Web.Application.RolePlay.Spatial;
using Microsoft.Extensions.Options;

namespace DreamGenClone.Tests.RolePlay.Spatial;

/// <summary>
/// B-169 FR-5 / acceptance #5: the vantage image prompt passes the ONE contract validator, with the geometry rules, and a
/// contradiction is refused by name before a render is queued.
/// </summary>
public sealed class VantageGeometryContractTests
{
    private static readonly SpatialLayout Layout = SpatialSheetFixture.Load();

    [Fact]
    public void TheAuthoredTrailerPrompts_PassTheGeometryRules()
    {
        foreach (var vantage in Layout.Vantages.Where(vantage => Layout.RoomByNodeId(vantage.LocationNodeId) is not null))
        {
            var violations = SceneImagePromptContractValidator.ValidateVantageGeometry(
                vantage.ImagePrompt ?? string.Empty, vantage, Layout);

            Assert.Empty(violations.Where(violation => violation.Blocking));
        }
    }

    [Fact]
    public void NamingABehindCameraAnchor_IsBlocking()
    {
        var vantage = SpatialSheetFixture.Vantage(Layout, "hw-kitchen-sliders-out");
        var prompt = vantage.ImagePrompt + " The kitchen sink and the L-shaped counter are visible behind.";

        var violations = SceneImagePromptContractValidator.ValidateVantageGeometry(prompt, vantage, Layout);

        Assert.Contains(violations, violation => violation.Blocking
            && violation.Detail.Contains("kitchen sink", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void ACompassTerm_IsBlocking()
    {
        var vantage = SpatialSheetFixture.Vantage(Layout, "hw-kitchen-sliders-out");
        var prompt = "Photorealistic view facing north across the lawn, no people.";

        var violations = SceneImagePromptContractValidator.ValidateVantageGeometry(prompt, vantage, Layout);

        Assert.Contains(violations, violation => violation.Blocking
            && violation.Detail.Contains("north", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void APeopleTerm_IsBlocking_ButNoPeopleIsNot()
    {
        var vantage = SpatialSheetFixture.Vantage(Layout, "hw-kitchen-sliders-out");

        var withPerson = SceneImagePromptContractValidator.ValidateVantageGeometry(
            "Photorealistic view across the lawn, a man stands on the deck.", vantage, Layout);
        var withNegation = SceneImagePromptContractValidator.ValidateVantageGeometry(
            vantage.ImagePrompt!, vantage, Layout);

        Assert.Contains(withPerson, violation => violation.Blocking
            && violation.Detail.Contains("man", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(withNegation, violation => violation.Blocking);
    }

    [Fact]
    public void DescribingAWholeRoomThroughAnAperture_IsBlocking()
    {
        var vantage = SpatialSheetFixture.Vantage(Layout, "hw-kitchen-archway");
        var prompt = vantage.ImagePrompt + " The first La-Z-Boy chair and the couch are fully in view.";

        var violations = SceneImagePromptContractValidator.ValidateVantageGeometry(prompt, vantage, Layout);

        Assert.Contains(violations, violation => violation.Blocking);
    }

    [Fact]
    public async Task RenderVantage_RefusesByName_BeforeQueueingAnything()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"spatial-render-b169-{Guid.NewGuid():N}.db");
        try
        {
            var options = Options.Create(new PersistenceOptions { ConnectionString = $"Data Source={dbPath};Pooling=False" });
            var repository = new SpatialRepository(options);
            await repository.ImportLayoutAsync(Layout);

            var vantage = SpatialSheetFixture.Vantage(Layout, "hw-kitchen-sliders-out") with
            {
                ImagePrompt = "Photorealistic view facing north across the lawn, no people."
            };
            await repository.UpsertVantageAsync(vantage);
            var service = new SpatialViewService(repository);

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.RenderVantageAsync(
                    SpatialSheetFixture.Room(Layout, "kitchen").LocationNodeId,
                    vantage.Id,
                    modelId: "model",
                    imageSize: "1024x1024"));

            Assert.Contains("refused by name", exception.Message, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("north", exception.Message, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            foreach (var suffix in new[] { "", "-wal", "-shm" })
            {
                try { File.Delete(dbPath + suffix); } catch { }
            }
        }
    }

    [Fact]
    public async Task AValidVantageRender_SendsTheVantageImagePromptAsTheRequestText_AndNamesTheResult()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"spatial-render-ok-b169-{Guid.NewGuid():N}.db");
        try
        {
            var options = Options.Create(new PersistenceOptions { ConnectionString = $"Data Source={dbPath};Pooling=False" });
            var repository = new SpatialRepository(options);
            await repository.ImportLayoutAsync(Layout);

            var recorder = new RecordingAssetService();
            var service = new SpatialViewService(repository, recorder);
            var vantage = SpatialSheetFixture.Vantage(Layout, "hw-kitchen-sliders-out");

            var image = await service.RenderVantageAsync(
                SpatialSheetFixture.Room(Layout, "kitchen").LocationNodeId,
                vantage.Id,
                modelId: "model",
                imageSize: "1024x1024");

            Assert.Equal(vantage.ImagePrompt, recorder.LastPrompt);
            Assert.Equal(vantage.ImagePrompt, recorder.LastOptions?.UserInput);
            Assert.Equal("1024x1024", recorder.LastImageSize);
            Assert.Equal(vantage.Name, recorder.LastDisplayName);
            Assert.Equal(vantage.Name, image.DisplayName);
        }
        finally
        {
            foreach (var suffix in new[] { "", "-wal", "-shm" })
            {
                try { File.Delete(dbPath + suffix); } catch { }
            }
        }
    }

    /// <summary>
    /// Only the two calls the vantage render seam makes are implemented; every other asset operation fails loudly, so a
    /// future render that quietly sends the prompt through another path cannot pass this test.
    /// </summary>
    private sealed class RecordingAssetService : ISceneAssetService
    {
        public string? LastPrompt { get; private set; }
        public string? LastImageSize { get; private set; }
        public SceneAssetImageGenerationOptions? LastOptions { get; private set; }
        public string? LastDisplayName { get; private set; }

        public Task<SceneAssetImage> AddGeneratedImageAsync(
            string assetId,
            string prompt,
            string modelId,
            string imageSize,
            CancellationToken cancellationToken = default,
            IReadOnlyList<ReferenceApplicationSelection>? referenceApplications = null,
            string? candidateBatchId = null,
            SceneAssetImageGenerationOptions? options = null)
        {
            LastPrompt = prompt;
            LastImageSize = imageSize;
            LastOptions = options;
            return Task.FromResult(new SceneAssetImage
            {
                AssetId = assetId,
                Prompt = prompt,
                Kind = SceneAssetKind.PromptGenerated,
                Status = SceneAssetStatus.Pending
            });
        }

        public Task<SceneAssetImage> SetImageDisplayNameAsync(
            string imageId, string displayName, CancellationToken cancellationToken = default)
        {
            LastDisplayName = displayName;
            return Task.FromResult(new SceneAssetImage
            {
                Id = imageId,
                DisplayName = displayName,
                Kind = SceneAssetKind.PromptGenerated,
                Status = SceneAssetStatus.Pending
            });
        }

        public Task<SceneAsset?> GetAssetAsync(string assetId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<SceneAsset>> ListAssetsAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<SceneAsset> CreateAssetAsync(string name, SceneAssetType type, string? characterProfileId = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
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
