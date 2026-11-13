using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Metadata.Profiles.Exif;

namespace DreamGenClone.Web.Application.RolePlay.Editing;

/// <summary>
/// The pixel dimensions a stored image is DISPLAYED at, which is not always the size its bytes are encoded at.
///
/// A phone photo is commonly stored sideways with an EXIF orientation tag. The browser rotates it before
/// drawing, and every box the operator drags is therefore in the rotated frame. The crop engine auto-orients
/// before cropping, so it works in that same frame; this helper is the other half of the agreement — the
/// preview's percentages and the dragged pixel window must be computed against the displayed size, not the
/// encoded one, or the engine would be handed a window expressed in the wrong coordinate space.
/// </summary>
internal static class DisplayedImageSize
{
    /// <summary>
    /// The displayed "width x height" of the stored file at <paramref name="fileRelativePath"/>, read through
    /// the subject's own storage. Falls back to <paramref name="fallback"/> when the file is absent or cannot
    /// be identified: the editor stays usable, and a null fallback simply means no size is known yet.
    /// </summary>
    public static async Task<string?> OfAsync(
        IMediaEditSubjectSource source,
        string? fileRelativePath,
        string? fallback,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(fileRelativePath))
        {
            return fallback;
        }

        try
        {
            await using var stream = await source.OpenReadAsync(fileRelativePath, cancellationToken);
            var info = await Image.IdentifyAsync(stream, cancellationToken);
            return info is null ? fallback : Format(Displayed(info));
        }
        catch (Exception exception) when (exception is IOException
            or UnauthorizedAccessException
            or UnknownImageFormatException
            or InvalidImageContentException)
        {
            // The stored row's own size still describes a file whose header cannot be read; refusing to open
            // the editor over it would be worse than a size that is merely the encoded one.
            return fallback;
        }
    }

    /// <summary>The dimensions the browser draws, honouring the EXIF orientation the format carries.</summary>
    public static (int Width, int Height) Displayed(ImageInfo info)
    {
        ArgumentNullException.ThrowIfNull(info);

        // Orientations 5-8 transpose the image: the stored width becomes the displayed height.
        return OrientationOf(info) is >= 5 and <= 8
            ? (info.Height, info.Width)
            : (info.Width, info.Height);
    }

    /// <summary>
    /// The EXIF orientation the image carries, or 1 (upright) when it carries none or an unusable value.
    /// </summary>
    public static ushort OrientationOf(ImageInfo info)
    {
        var exif = info.Metadata?.ExifProfile;
        if (exif is not null
            && exif.TryGetValue(ExifTag.Orientation, out var value)
            && value is not null)
        {
            var orientation = value.Value;
            if (orientation is >= 2 and <= 8)
            {
                return orientation;
            }
        }

        return 1;
    }

    private static string Format((int Width, int Height) size) => $"{size.Width}x{size.Height}";
}
