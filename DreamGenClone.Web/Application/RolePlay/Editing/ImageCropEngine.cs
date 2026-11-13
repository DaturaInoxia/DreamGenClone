using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Metadata.Profiles.Exif;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace DreamGenClone.Web.Application.RolePlay.Editing;

/// <summary>
/// Applies a crop to image bytes. Separated from the arithmetic so the framing rules can be tested
/// without decoding pixels, and so the store/queue plumbing never has to know about ImageSharp.
/// </summary>
public interface IImageCropEngine
{
    Task<byte[]> CropAsync(
        MediaEditCropOperation operation, Stream source, CancellationToken cancellationToken = default);
}

public sealed class ImageCropEngine : IImageCropEngine
{
    public async Task<byte[]> CropAsync(
        MediaEditCropOperation operation, Stream source, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentNullException.ThrowIfNull(source);
        operation.Validate();

        using var image = await Image.LoadAsync<Rgba32>(source, cancellationToken);

        // The browser draws the source through its EXIF orientation, which is the frame the operator sees and
        // drags the window in. Crop the RAW pixels and the same percentages select a different region of the
        // file: a phone photo (orientation 6/8, stored sideways) came back rotated and shifted instead of the
        // window that was drawn. Auto-orienting here puts the engine in the displayed frame, the same one the
        // preview's percentages and the dragged pixel window are expressed in.
        image.Mutate(context => context.AutoOrient());

        // The pixels are upright now, so the tag must not rotate them a second time wherever the result is shown.
        image.Metadata.ExifProfile?.SetValue(ExifTag.Orientation, (ushort)1);

        // The mode is an explicit alternative, never inferred: an unusable combination has already been
        // rejected by Validate(), and an unknown mode is rejected here rather than quietly framing.
        var rect = operation.Mode switch
        {
            ImageCropMode.Framing => ImageCropCalculator.Compute(image.Width, image.Height, operation.Settings),
            ImageCropMode.HeadAware => ImageCropCalculator.ComputeHeadAware(
                image.Width, image.Height, operation.Settings, operation.Measurement),
            ImageCropMode.HeadFramed => ImageCropCalculator.ComputeHeadFramed(
                image.Width, image.Height, operation.Settings, operation.Measurement),
            ImageCropMode.Manual => ImageCropCalculator.ComputeManual(image.Width, image.Height, operation.Rect),
            ImageCropMode.PushIn => ImageCropCalculator.ComputePushIn(image.Width, image.Height, operation.Settings),
            _ => throw new InvalidOperationException($"Unsupported crop mode '{operation.Mode}'.")
        };

        image.Mutate(context => context.Crop(new Rectangle(rect.X, rect.Y, rect.Width, rect.Height)));

        await using var output = new MemoryStream();
        await image.SaveAsync(output, new PngEncoder(), cancellationToken);
        return output.ToArray();
    }
}
