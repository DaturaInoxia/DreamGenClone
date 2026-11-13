using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Metadata.Profiles.Exif;
using SixLabors.ImageSharp.PixelFormats;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// Builds stored images whose PIXELS are not what the browser shows: an EXIF orientation tag rotates them for
/// display. A phone photo is the real-world case (stored sideways, tagged), and it is exactly the case a crop
/// expressed as percentages of the displayed frame gets wrong if the server crops the stored pixels as-is.
/// </summary>
internal static class OrientedImageFixtures
{
    /// <summary>A lossless PNG carrying an EXIF orientation tag.</summary>
    public static async Task<byte[]> PngAsync(
        int width,
        int height,
        ushort? orientation,
        Func<int, int, Rgba32>? pixel = null)
    {
        using var image = Create(width, height, orientation, pixel);
        await using var stream = new MemoryStream();
        await image.SaveAsPngAsync(stream);
        return stream.ToArray();
    }

    /// <summary>A JPEG carrying an EXIF orientation tag, for the formats a phone actually stores.</summary>
    public static async Task<byte[]> JpegAsync(
        int width,
        int height,
        ushort? orientation,
        Func<int, int, Rgba32>? pixel = null)
    {
        using var image = Create(width, height, orientation, pixel);
        await using var stream = new MemoryStream();
        await image.SaveAsJpegAsync(stream, new SixLabors.ImageSharp.Formats.Jpeg.JpegEncoder { Quality = 100 });
        return stream.ToArray();
    }

    /// <summary>A gradient, so a crop of the wrong window changes the pixels rather than just their count.</summary>
    public static Rgba32 Gradient(int x, int y, int width, int height)
        => new(
            (byte)(x * 255 / Math.Max(1, width - 1)),
            (byte)(y * 255 / Math.Max(1, height - 1)),
            64);

    private static Image<Rgba32> Create(
        int width, int height, ushort? orientation, Func<int, int, Rgba32>? pixel)
    {
        var image = new Image<Rgba32>(width, height);
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                image[x, y] = pixel?.Invoke(x, y) ?? Gradient(x, y, width, height);
            }
        }

        if (orientation is { } value)
        {
            image.Metadata.ExifProfile = new ExifProfile();
            image.Metadata.ExifProfile.SetValue(ExifTag.Orientation, value);
        }

        return image;
    }
}
