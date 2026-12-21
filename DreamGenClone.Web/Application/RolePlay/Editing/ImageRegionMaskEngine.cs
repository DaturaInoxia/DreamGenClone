using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace DreamGenClone.Web.Application.RolePlay.Editing;

/// <summary>
/// Builds the two images a confined edit reads: the MASK the host confines itself with, and the COMPOSITE ALPHA the
/// render is blended back over the source with (CASE-21 / CASE-25).
///
/// The mask is WHITE where the instruction may change the picture and BLACK where the source must survive. It is
/// HARD-EDGED deliberately: the host applies it as the sampler's <c>noise_mask</c>, which is quantized to the latent
/// grid (one eighth of the frame), so a frame-resolution ramp painted into the mask would only be flattened at that
/// grid. Its white area therefore covers the rectangle grown by grow + feather - the extra feather being the room the
/// fade needs - and the softening is applied AFTER the render, by blending the result over the source through
/// <see cref="BuildCompositeAlpha"/>. The render's latent comes from <c>VAEEncode</c> + <c>SetLatentNoiseMask</c>
/// (not <c>VAEEncodeForInpaint</c>), so the pixels outside the mask are the source's own encoding and there is no
/// grey-fill smear for the fade to fight.
///
/// The geometry is the operator's rectangle in PERCENT, converted to pixels at the source's own size. The mask is an
/// artifact of the operation, not of the UI: an operation record carries the rectangle, and this is what turns it into
/// the images the graph and the compositor need - which is also why a region drawn in the browser, a region stored on a
/// run, and a region replayed by a proof are the same numbers.
/// </summary>
public interface IImageRegionMaskEngine
{
    /// <summary>
    /// The mask for <paramref name="region"/> at a frame of <paramref name="width"/> x <paramref name="height"/> pixels,
    /// as a PNG. Fails fast on geometry that cannot be honoured rather than emitting a mask that means something else.
    /// </summary>
    byte[] Build(MediaEditRegionOperation region, int width, int height);

    /// <summary>
    /// The alpha the rendered frame is blended back over the source with, at the same frame size: fully opaque inside
    /// the drawn rectangle grown by <c>GrowMaskBy</c>, then a linear fade to fully transparent. The fade stops short of
    /// the mask's white edge by <see cref="MediaEditRegionOperation.HostBoundaryBandPixels"/>, because that is where the
    /// host decodes its own pinned/generated boundary as a smear - fading across it would blend the smear into the
    /// result instead of removing it.
    /// </summary>
    byte[] BuildCompositeAlpha(MediaEditRegionOperation region, int width, int height);
}

/// <summary>
/// The one implementation of "turn a region into the two images a confined edit needs". Pixel work belongs here and
/// nowhere else, for the same reason <see cref="IImageMirrorEngine"/> exists: a second implementation is how two paths
/// come to disagree about which pixels a rectangle actually covers.
/// </summary>
public sealed class ImageRegionMaskEngine : IImageRegionMaskEngine
{
    public byte[] Build(MediaEditRegionOperation region, int width, int height)
    {
        var geometry = GeometryOf(region, width, height);

        // Hard-edged: the sampler's noise_mask is applied on the latent grid, so a ramp here would be flattened into
        // that grid. The softness lives in the composite.
        return Paint(width, height, (x, y) => geometry.Generated.Contains(x, y) ? (byte)255 : (byte)0);
    }

    public byte[] BuildCompositeAlpha(MediaEditRegionOperation region, int width, int height)
    {
        var geometry = GeometryOf(region, width, height);

        // Opaque over everything the operator may change, then a linear fade to nothing. The fade STOPS SHORT of the
        // mask's white edge by the host's boundary band: the host confines through a latent one eighth of the frame's
        // size, so the boundary between its pinned and generated pixels decodes as a smear about that wide (measured:
        // +80 luminance across the first 8-10 px of a real render). Ramping across that band blends the smear back in
        // at up to ~30 %, which is the visible seam this alpha exists to remove; holding the ramp back leaves the
        // smear entirely inside the transparent part, where the source is handed back untouched.
        var ramp = region.FeatherPixels - MediaEditRegionOperation.HostBoundaryBandPixels;

        return Paint(width, height, (x, y) =>
        {
            var distance = geometry.Editable.Distance(x, y);
            if (distance <= 0)
                return (byte)255;

            return (byte)Math.Round(Math.Clamp(1.0 - (double)distance / ramp, 0.0, 1.0) * 255.0);
        });
    }

    private static byte[] Paint(int width, int height, Func<int, int, byte> value)
    {
        using var image = new Image<L8>(width, height, new L8(0));
        image.ProcessPixelRows(accessor =>
        {
            for (var y = 0; y < height; y++)
            {
                var row = accessor.GetRowSpan(y);
                for (var x = 0; x < width; x++)
                {
                    row[x] = new L8(value(x, y));
                }
            }
        });

        using var buffer = new MemoryStream();
        image.SaveAsPng(buffer);
        return buffer.ToArray();
    }

    /// <summary>
    /// The rectangles one region means, in pixels at the frame's own size: what the operator DREW, the area the host may
    /// change (the drawn rectangle grown by the operator's grow), and the mask's white area (grown by grow + feather,
    /// because the fade has to lie over pixels the host is allowed to generate - fading pinned pixels is fading the
    /// source into itself, which softens nothing).
    /// </summary>
    private static RegionGeometry GeometryOf(MediaEditRegionOperation region, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(region);
        region.Validate();

        if (width <= 0 || height <= 0)
        {
            throw new InvalidOperationException(
                $"A region mask needs a positive frame size, but got {width}x{height}.");
        }

        var drawn = new PixelRect(
            ToPixels(width, region.LeftPercent),
            ToPixels(height, region.TopPercent),
            ToPixels(width, region.LeftPercent + region.WidthPercent),
            ToPixels(height, region.TopPercent + region.HeightPercent));

        // A region that rounds away to nothing is a mistake to report, not a mask to emit: the graph would receive an
        // all-black mask, which pins the ENTIRE frame and returns the source unchanged - a render that looks like a
        // success and did nothing.
        if (drawn.IsEmpty)
        {
            throw new InvalidOperationException(
                $"The region rounds away to nothing at {width}x{height}: {region.Describe()}. Draw a larger region, or "
                + "edit the whole frame.");
        }

        var editable = drawn.Grow(region.GrowMaskBy, width, height);
        return new RegionGeometry(editable, editable.Grow(region.FeatherPixels, width, height));
    }

    private static int ToPixels(int extent, double percent)
        => (int)Math.Round(extent * percent / 100d, MidpointRounding.AwayFromZero);

    private readonly record struct RegionGeometry(PixelRect Editable, PixelRect Generated);

    /// <summary>A pixel rectangle, half open: <see cref="Right"/> and <see cref="Bottom"/> are the first excluded pixel.</summary>
    private readonly record struct PixelRect(int Left, int Top, int Right, int Bottom)
    {
        public bool IsEmpty => Right <= Left || Bottom <= Top;

        public bool Contains(int x, int y) => x >= Left && x < Right && y >= Top && y < Bottom;

        /// <summary>Zero inside the rectangle, and how many pixels outside it otherwise - the larger of the two axes.</summary>
        public int Distance(int x, int y)
        {
            if (Contains(x, y))
                return 0;

            return Math.Max(
                Math.Max(Left - x, x - (Right - 1)),
                Math.Max(Top - y, y - (Bottom - 1)));
        }

        /// <summary>The rectangle widened by <paramref name="pixels"/> on every side, clamped to the frame.</summary>
        public PixelRect Grow(int pixels, int width, int height)
            => new(
                Math.Max(0, Left - pixels),
                Math.Max(0, Top - pixels),
                Math.Min(width, Right + pixels),
                Math.Min(height, Bottom + pixels));
    }
}
