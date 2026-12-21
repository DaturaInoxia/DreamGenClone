using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Infrastructure.Configuration;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Editing;
using Microsoft.Extensions.Options;
using SixLabors.ImageSharp;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// The head measurement seam the crop panel drives: it must measure the subject's real stored file, and it
/// must report "no head found" as null instead of substituting one.
/// </summary>
public sealed class MediaEditHeadMeasurementServiceTests
{
    [Fact]
    public async Task MeasureAsync_MeasuresTheSubjectsStoredFile()
    {
        var root = CreateRoot();
        await File.WriteAllTextAsync(Path.Combine(root, "assets", "face.png"), "stub");
        var measurements = new RecordingMeasurementService(new CharacterIdentityHeadMeasurement(277, 820));
        var service = Create(measurements, root);

        var head = await service.MeasureAsync(ImageEditSubject.ForAssetImage("asset-1", "image-1"));

        Assert.NotNull(head);
        Assert.Equal(543, head!.HeadHeightPx);
        Assert.Equal(Path.Combine(root, "assets", "face.png"), measurements.LastImagePath);
    }

    [Fact]
    public async Task MeasureAsync_NoFaceMesh_ReturnsNull()
    {
        var root = CreateRoot();
        await File.WriteAllTextAsync(Path.Combine(root, "assets", "face.png"), "stub");
        var service = Create(new RecordingMeasurementService(null), root);

        var head = await service.MeasureAsync(ImageEditSubject.ForAssetImage("asset-1", "image-1"));

        Assert.Null(head);
    }

    [Fact]
    public async Task MeasureAsync_UnavailableSubjectImage_FailsFast()
    {
        var root = CreateRoot();
        var service = Create(new RecordingMeasurementService(null), root, sourceAvailable: false);

        var error = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.MeasureAsync(ImageEditSubject.ForAssetImage("asset-1", "image-1")));

        Assert.Contains("image-1", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task MeasureAsync_MissingFileOnDisk_FailsFast()
    {
        var root = CreateRoot();
        var service = Create(new RecordingMeasurementService(null), root);

        var error = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.MeasureAsync(ImageEditSubject.ForAssetImage("asset-1", "image-1")));

        Assert.Contains("was not found at", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task MeasureAsync_ExifRotatedSource_MeasuresAnUprightCopyAndRemovesIt()
    {
        // A phone photo: stored 40x20, displayed 20x40. The tool reads stored pixels, while the crop engine
        // works in the displayed frame, so the tool must be given the upright frame or its coordinates describe
        // a different picture than the one the crop will cut.
        var root = CreateRoot();
        var bytes = await OrientedImageFixtures.JpegAsync(40, 20, 6);
        var sourcePath = Path.Combine(root, "assets", "face.jpg");
        await File.WriteAllBytesAsync(sourcePath, bytes);
        var measurements = new RecordingMeasurementService(new CharacterIdentityHeadMeasurement(10, 20));
        var service = Create(measurements, root, relativePath: "assets/face.jpg");

        await service.MeasureAsync(ImageEditSubject.ForAssetImage("asset-1", "image-1"));

        var measuredPath = MeasuredPath(measurements);
        Assert.NotEqual(sourcePath, measuredPath);
        Assert.EndsWith(".png", measuredPath, StringComparison.OrdinalIgnoreCase);
        Assert.Equal((20, 40), measurements.LastImageSize);
        Assert.False(File.Exists(measuredPath));           // the disposable copy does not outlive the run
        Assert.Equal(bytes, await File.ReadAllBytesAsync(sourcePath)); // and the source is untouched
    }

    private static string MeasuredPath(RecordingMeasurementService measurements)
        => measurements.LastImagePath ?? throw new InvalidOperationException("The tool was never invoked.");

    private static string CreateRoot()
    {
        var root = Path.Combine(Path.GetTempPath(), $"head-measure-{Guid.NewGuid():N}");
        Directory.CreateDirectory(Path.Combine(root, "assets"));
        return root;
    }

    private static MediaEditHeadMeasurementService Create(
        ICharacterIdentityMeasurementService measurements,
        string root,
        bool sourceAvailable = true,
        string relativePath = "assets/face.png")
        => new(
            new ImageEditWorkspaceServiceResolver(
                [new StubWorkspaceService(sourceAvailable ? relativePath : null)], []),
            measurements,
            Options.Create(new PersistenceOptions { SceneImageRoot = root }));

    private sealed class RecordingMeasurementService : ICharacterIdentityMeasurementService
    {
        private readonly CharacterIdentityHeadMeasurement? _head;

        public RecordingMeasurementService(CharacterIdentityHeadMeasurement? head) => _head = head;

        public string? LastImagePath { get; private set; }

        /// <summary>The dimensions of the file the tool was actually handed, read at call time.</summary>
        public (int Width, int Height)? LastImageSize { get; private set; }

        public Task<CharacterIdentityMeasurementResult> MeasureFileAsync(
            string imagePath, CancellationToken cancellationToken = default)
        {
            LastImagePath = imagePath;
            try
            {
                using var stream = File.OpenRead(imagePath);
                var info = Image.Identify(stream);
                if (info is not null)
                {
                    LastImageSize = (info.Width, info.Height);
                }
            }
            catch (Exception exception) when (exception is IOException or UnknownImageFormatException)
            {
                // The stub bytes the other tests write are not an image; only the path matters there.
            }

            return Task.FromResult(new CharacterIdentityMeasurementResult(
                new CharacterIdentityEyeMeasurement { Head = _head }, string.Empty));
        }
    }

    /// <summary>Only the source lookup matters here; every other member is out of scope for this seam.</summary>
    private sealed class StubWorkspaceService : IImageEditWorkspaceService
    {
        private readonly string? _fileRelativePath;

        public StubWorkspaceService(string? fileRelativePath) => _fileRelativePath = fileRelativePath;

        public ImageEditSubjectKind Kind => ImageEditSubjectKind.AssetImage;

        public bool SupportsPresetEdits => false;

        public bool SupportsMultiAngleCamera => false;

        public bool SupportsIdentity => false;

        public Task<string> RunPresetAsync(
            ImageEditSubject subject, string presetKey, string editorModelId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<string> RunMultiAngleAsync(
            ImageEditSubject subject, MultiAngleAzimuth azimuth, MultiAngleElevation elevation, MultiAngleDistance distance,
            string editorModelId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<ImageEditSource?> GetSourceAsync(ImageEditSubject subject, CancellationToken cancellationToken = default)
            => Task.FromResult(_fileRelativePath is null
                ? null
                : new ImageEditSource(subject.ImageId, _fileRelativePath, "1024x1024", "Complete", true));

        public Task<ImageEditSessionView> OpenSessionAsync(ImageEditSubject subject, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ImageEditSessionView> GetSessionAsync(string sessionId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task ReanalyzeAsync(string sessionId, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<ImageEditDescriptionOutcome?> GetDescriptionOutcomeAsync(
            string sessionId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ImageEditAttemptView?> GetLatestAttemptAsync(string sessionId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ImageEditAttemptView> PrepareAsync(string sessionId, string rawIntent, IReadOnlyList<string> clarificationHistory, string? editorModelId, MediaEditRegionOperation? region, MediaEditOutpaintOperation? outpaint, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<ImageEditRevisionView>> ListRevisionsAsync(string compilationAttemptId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ImageEditRevisionView> AppendRevisionAsync(string sessionId, string compilationAttemptId, string prompt, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ImageEditResultView> RunAsync(ImageEditRunRequest request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ImageEditResultView> RunCropAsync(ImageEditSubject subject, MediaEditCropOperation crop, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ImageEditResultView> RunEnhanceAsync(ImageEditSubject subject, MediaEditEnhanceOperation enhance, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ImageEditResultView?> ResolveResultAsync(ImageEditSubject subject, string? sessionId, string? trackedResultId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<ImageEditLineageItem>> ListLineageAsync(ImageEditSubject subject, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<ImageEditSourceReferences> GetSourceReferencesAsync(ImageEditSubject subject, CancellationToken cancellationToken = default)
            => Task.FromResult(ImageEditSourceReferences.None);

        public Task<IReadOnlyList<DreamGenClone.Web.Application.RolePlay.Models.SceneImageLoraSelection>> GetSourceSceneLorasAsync(ImageEditSubject subject, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<DreamGenClone.Web.Application.RolePlay.Models.SceneImageLoraSelection>>([]);
    }
}
