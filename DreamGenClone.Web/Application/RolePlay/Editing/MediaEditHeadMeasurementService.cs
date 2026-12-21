using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Infrastructure.Configuration;
using Microsoft.Extensions.Options;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Metadata.Profiles.Exif;
using SixLabors.ImageSharp.Processing;

namespace DreamGenClone.Web.Application.RolePlay.Editing;

/// <summary>
/// Measures the head of the subject an edit workspace is open on, so the head-aware crop can be offered
/// wherever a real measurement can be taken — not only where a host already measured the image earlier.
/// </summary>
public interface IMediaEditHeadMeasurementService
{
    /// <summary>
    /// Measures the subject's current source image. Returns null when the tool found no face mesh (there is
    /// no head to place a crop against), and fails fast on a missing interpreter or a missing file.
    /// </summary>
    Task<CharacterIdentityHeadMeasurement?> MeasureAsync(
        ImageEditSubject subject, CancellationToken cancellationToken = default);
}

public sealed class MediaEditHeadMeasurementService : IMediaEditHeadMeasurementService
{
    private readonly ImageEditWorkspaceServiceResolver _workspaces;
    private readonly ICharacterIdentityMeasurementService _measurements;
    private readonly PersistenceOptions _persistence;

    public MediaEditHeadMeasurementService(
        ImageEditWorkspaceServiceResolver workspaces,
        ICharacterIdentityMeasurementService measurements,
        IOptions<PersistenceOptions> persistence)
    {
        _workspaces = workspaces;
        _measurements = measurements;
        _persistence = persistence.Value;
    }

    public async Task<CharacterIdentityHeadMeasurement?> MeasureAsync(
        ImageEditSubject subject, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(subject);

        var workspace = _workspaces.Resolve(subject.Kind);
        var source = await workspace.GetSourceAsync(subject, cancellationToken)
            ?? throw new InvalidOperationException(
                $"The selected image '{subject.ImageId}' is unavailable or is not complete.");
        if (string.IsNullOrWhiteSpace(source.FileRelativePath))
            throw new InvalidOperationException($"The selected image '{subject.ImageId}' has no stored file to measure.");

        var imagePath = Path.GetFullPath(Path.Combine(_persistence.SceneImageRoot, source.FileRelativePath));
        if (!File.Exists(imagePath))
            throw new InvalidOperationException($"The image file was not found at '{imagePath}'.");

        // The tool reads pixels directly (OpenCV, no EXIF orientation), while the head-aware crop engine works
        // in the DISPLAYED frame. Measuring the encoded pixels of a sideways phone photo would hand the crop
        // coordinates that the upright image does not share, so the tool is given an upright copy when one is
        // needed. Nothing is written beside the source; the copy is disposable.
        var (measurementPath, isTemporary) = await EnsureUprightAsync(imagePath, cancellationToken);
        try
        {
            var result = await _measurements.MeasureFileAsync(measurementPath, cancellationToken);
            return result.Measurement.Head;
        }
        finally
        {
            if (isTemporary)
            {
                TryDelete(measurementPath);
            }
        }
    }

    /// <summary>
    /// The path the measurement tool should read: the source itself when it is already upright, otherwise a
    /// temporary PNG with the EXIF orientation applied and the tag neutralised.
    /// </summary>
    private static async Task<(string Path, bool IsTemporary)> EnsureUprightAsync(
        string imagePath, CancellationToken cancellationToken)
    {
        ImageInfo? info;
        try
        {
            await using var stream = File.OpenRead(imagePath);
            info = await Image.IdentifyAsync(stream, cancellationToken);
        }
        catch (Exception exception) when (exception is IOException
            or UnauthorizedAccessException
            or UnknownImageFormatException
            or InvalidImageContentException)
        {
            // Not something this service can read. Hand the tool the original path exactly as before; the tool
            // is the authority on whether it can measure the file.
            return (imagePath, false);
        }

        if (info is null || DisplayedImageSize.OrientationOf(info) == 1)
        {
            return (imagePath, false);
        }

        using var image = await Image.LoadAsync(imagePath, cancellationToken);
        image.Mutate(context => context.AutoOrient());
        image.Metadata.ExifProfile?.SetValue(ExifTag.Orientation, (ushort)1);

        var temporaryPath = Path.Combine(
            Path.GetTempPath(), $"dreamgenclone-head-measurement-{Guid.NewGuid():N}.png");
        try
        {
            await image.SaveAsPngAsync(temporaryPath, cancellationToken);
        }
        catch
        {
            // A half-written copy must not be left behind for the next run to measure.
            TryDelete(temporaryPath);
            throw;
        }

        return (temporaryPath, true);
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // A leftover temp file is harmless; failing the measurement over it is not.
        }
    }
}
