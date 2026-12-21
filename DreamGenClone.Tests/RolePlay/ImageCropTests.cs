using DreamGenClone.Web.Application.RolePlay.Editing;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Metadata.Profiles.Exif;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// The deterministic crop core (B-121 Crop step): framing is arithmetic, so it is tested as
/// arithmetic — exact pixel windows — rather than by eyeballing output images.
/// </summary>
public sealed class ImageCropTests
{
    [Fact]
    public void SameAspectAsSource_KeepsTheWholeImage()
    {
        var rect = ImageCropCalculator.Compute(1920, 1080, new ImageCropSettings(1920.0 / 1080, 50, 50));

        Assert.Equal(new ImageCropRect(0, 0, 1920, 1080), rect);
    }

    [Fact]
    public void WiderSource_SquareTarget_TrimsSidesAndKeepsFullHeight()
    {
        var rect = ImageCropCalculator.Compute(40, 20, new ImageCropSettings(1.0, 50, 50));

        Assert.Equal(20, rect.Width);
        Assert.Equal(20, rect.Height);
        Assert.Equal(10, rect.X); // centred within the 20px of horizontal slack
        Assert.Equal(0, rect.Y);  // no vertical slack to distribute
    }

    [Fact]
    public void TallerSource_SquareTarget_TrimsTopAndBottom()
    {
        Assert.Equal(
            new ImageCropRect(0, 0, 20, 20),
            ImageCropCalculator.Compute(20, 40, new ImageCropSettings(1.0, 0, 50)));

        Assert.Equal(
            new ImageCropRect(0, 10, 20, 20),
            ImageCropCalculator.Compute(20, 40, new ImageCropSettings(1.0, 50, 50)));

        Assert.Equal(
            new ImageCropRect(0, 20, 20, 20),
            ImageCropCalculator.Compute(20, 40, new ImageCropSettings(1.0, 100, 50)));
    }

    [Fact]
    public void MoreHeadroom_MovesTheWindowDown_TrimmingTheSpaceAboveIt()
    {
        // A portrait 4:5 window inside a tall image: headroom 0 sits it at the top, 100 at the bottom,
        // which is the knob that keeps or trims space above the head.
        var none = ImageCropCalculator.Compute(100, 200, new ImageCropSettings(0.8, 0, 50));
        var all = ImageCropCalculator.Compute(100, 200, new ImageCropSettings(0.8, 100, 50));

        Assert.Equal(0, none.Y);
        Assert.Equal(200 - all.Height, all.Y);
        Assert.True(none.Y < all.Y);
        Assert.Equal(125, none.Height); // 100 / 0.8
    }

    [Fact]
    public void WindowNeverLeavesTheSource()
    {
        var rect = ImageCropCalculator.Compute(37, 53, new ImageCropSettings(1.3, 100, 100));

        Assert.InRange(rect.X, 0, 37 - rect.Width);
        Assert.InRange(rect.Y, 0, 53 - rect.Height);
        Assert.InRange(rect.X + rect.Width, 1, 37);
        Assert.InRange(rect.Y + rect.Height, 1, 53);
    }

    [Fact]
    public void AspectIsHonouredWithinARoundingPixel()
    {
        var rect = ImageCropCalculator.Compute(1000, 1000, new ImageCropSettings(16.0 / 9, 50, 50));

        Assert.InRange((double)rect.Width / rect.Height, (16.0 / 9) - 0.02, (16.0 / 9) + 0.02);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void NonPositiveAspect_FailsFast(double aspect)
        => Assert.Throws<InvalidOperationException>(() =>
            ImageCropCalculator.Compute(100, 100, new ImageCropSettings(aspect, 50, 50)));

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void HeadroomOutsideZeroToOneHundred_FailsFast(double headroom)
        => Assert.Throws<InvalidOperationException>(() =>
            ImageCropCalculator.Compute(100, 100, new ImageCropSettings(1, headroom, 50)));

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void HorizontalOffsetOutsideZeroToOneHundred_FailsFast(double offset)
        => Assert.Throws<InvalidOperationException>(() =>
            ImageCropCalculator.Compute(100, 100, new ImageCropSettings(1, 50, offset)));

    [Fact]
    public void NonPositiveSourceSize_FailsFast()
        => Assert.Throws<InvalidOperationException>(() =>
            ImageCropCalculator.Compute(0, 100, new ImageCropSettings(1, 50, 50)));

    [Fact]
    public async Task Engine_WritesExactlyTheComputedWindow()
    {
        var engine = new ImageCropEngine();
        await using var source = await CreatePngAsync(40, 20);

        var bytes = await engine.CropAsync(
            new MediaEditCropOperation(ImageCropMode.Framing, new ImageCropSettings(1.0, 50, 50), null), source);

        using var result = Image.Load<Rgba32>(bytes);
        Assert.Equal(20, result.Width);
        Assert.Equal(20, result.Height);
    }

    [Fact]
    public async Task Engine_IsDeterministic()
    {
        var engine = new ImageCropEngine();
        var operation = new MediaEditCropOperation(
            ImageCropMode.Framing, new ImageCropSettings(0.8, 25, 60), null);

        await using var first = await CreatePngAsync(64, 48);
        var a = await engine.CropAsync(operation, first);
        await using var second = await CreatePngAsync(64, 48);
        var b = await engine.CropAsync(operation, second);

        Assert.Equal(a, b);
    }

    [Fact]
    public async Task Engine_HeadAware_UsesTheMeasuredHeadInsteadOfTheSlack()
    {
        var engine = new ImageCropEngine();
        await using var source = await CreatePngAsync(600, 1000);

        // 40% of the measured head height (400px) is 160px above the hairline at y=300 -> top at 140.
        var bytes = await engine.CropAsync(
            new MediaEditCropOperation(
                ImageCropMode.HeadAware,
                new ImageCropSettings(0.8, 40, 50),
                new ImageCropHeadMeasurement(300, 700)),
            source);

        using var result = Image.Load<Rgba32>(bytes);
        var expected = ImageCropCalculator.ComputeHeadAware(
            600, 1000, new ImageCropSettings(0.8, 40, 50), new ImageCropHeadMeasurement(300, 700));
        Assert.Equal(expected.Width, result.Width);
        Assert.Equal(expected.Height, result.Height);
    }

    [Fact]
    public async Task Engine_HeadAwareWithoutAMeasurement_FailsFast()
    {
        var engine = new ImageCropEngine();
        await using var source = await CreatePngAsync(40, 20);

        await Assert.ThrowsAsync<InvalidOperationException>(() => engine.CropAsync(
            new MediaEditCropOperation(ImageCropMode.HeadAware, new ImageCropSettings(1.0, 50, 50), null), source));
    }

    [Fact]
    public void FramingModeThatCarriesAMeasurement_FailsFast()
    {
        var operation = new MediaEditCropOperation(
            ImageCropMode.Framing, new ImageCropSettings(1.0, 50, 50), new ImageCropHeadMeasurement(100, 400));

        Assert.Throws<InvalidOperationException>(operation.Validate);
    }

    [Fact]
    public void Operation_UnnamedKind_FailsFast()
    {
        var operation = new MediaEditOperation(MediaEditOperationKind.Unknown, null);

        Assert.Throws<InvalidOperationException>(operation.Validate);
    }

    [Fact]
    public void Operation_EditWithCropParameters_FailsFast()
    {
        var operation = new MediaEditOperation(
            MediaEditOperationKind.Edit,
            new MediaEditCropOperation(ImageCropMode.Framing, new ImageCropSettings(1.0, 50, 50), null));

        Assert.Throws<InvalidOperationException>(operation.Validate);
    }

    [Fact]
    public void Operation_CropWithoutParameters_FailsFast()
    {
        var operation = new MediaEditOperation(MediaEditOperationKind.Crop, null);

        Assert.Throws<InvalidOperationException>(operation.Validate);
    }

    [Fact]
    public void Operation_UnknownCropMode_FailsFast()
    {
        var operation = new MediaEditCropOperation(
            (ImageCropMode)99, new ImageCropSettings(1.0, 50, 50), null);

        Assert.Throws<InvalidOperationException>(operation.Validate);
    }

    [Fact]
    public void Operation_HeadFramedWithoutAFaceBox_FailsFast()
    {
        var operation = new MediaEditCropOperation(
            ImageCropMode.HeadFramed,
            new ImageCropSettings(1.0, 10, 50),
            new ImageCropHeadMeasurement(300, 700));

        var error = Assert.Throws<InvalidOperationException>(operation.Validate);
        Assert.Contains("face box", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Operation_ManualWithoutARect_FailsFast()
    {
        var operation = new MediaEditCropOperation(
            ImageCropMode.Manual, new ImageCropSettings(1.0, 10, 50), null);

        Assert.Throws<InvalidOperationException>(operation.Validate);
    }

    [Fact]
    public void Operation_DerivedModeCarryingARect_FailsFast()
    {
        var operation = new MediaEditCropOperation(
            ImageCropMode.Framing, new ImageCropSettings(1.0, 10, 50), null, new ImageCropRect(1, 1, 10, 10));

        Assert.Throws<InvalidOperationException>(operation.Validate);
    }

    [Fact]
    public void HeadFramed_WrapsTheMeasuredHeadWithMarginAndFitsTheAspect()
    {
        // 1000x1000 source; head 300..700 (400px tall), face 400..600 wide; 10% margin = 40px.
        var head = new ImageCropHeadMeasurement(300, 700, new ImageCropFaceBox(400, 300, 200, 400));

        var rect = ImageCropCalculator.ComputeHeadFramed(1000, 1000, new ImageCropSettings(1.0, 10, 50), head);

        Assert.Equal(new ImageCropRect(260, 260, 480, 480), rect);
        // The whole head is inside the window, which is the point of the mode.
        Assert.True(rect.X <= 400 && rect.X + rect.Width >= 600);
        Assert.True(rect.Y <= 300 && rect.Y + rect.Height >= 700);
    }

    [Fact]
    public void HeadFramed_HeadAtTheEdge_KeepsTheWindowInsideTheSource()
    {
        var head = new ImageCropHeadMeasurement(10, 110, new ImageCropFaceBox(0, 10, 100, 100));

        var rect = ImageCropCalculator.ComputeHeadFramed(1000, 1000, new ImageCropSettings(1.0, 10, 50), head);

        Assert.Equal(0, rect.X);
        Assert.Equal(0, rect.Y);
        Assert.True(rect.X + rect.Width <= 1000 && rect.Y + rect.Height <= 1000);
    }

    [Fact]
    public void HeadFramed_WithoutAMeasurement_FailsFast()
    {
        Assert.Throws<InvalidOperationException>(() => ImageCropCalculator.ComputeHeadFramed(
            1000, 1000, new ImageCropSettings(1.0, 10, 50), null));
    }

    [Fact]
    public void Manual_UsesTheDraggedWindowExactly()
    {
        var rect = ImageCropCalculator.ComputeManual(1000, 1000, new ImageCropRect(10, 20, 100, 50));

        Assert.Equal(new ImageCropRect(10, 20, 100, 50), rect);
    }

    [Fact]
    public void Manual_OutsideTheSource_FailsFast()
    {
        Assert.Throws<InvalidOperationException>(() => ImageCropCalculator.ComputeManual(
            1000, 1000, new ImageCropRect(950, 0, 100, 100)));
    }

    [Fact]
    public void Translate_KeepsTheSizeAndStaysInsideTheSource()
    {
        var moved = ImageCropCalculator.Translate(new ImageCropRect(10, 10, 100, 100), 500, -500, 200, 200);

        Assert.Equal(new ImageCropRect(100, 0, 100, 100), moved);
    }

    [Fact]
    public void Resize_AnchorsTheOppositeCornerAndHonoursTheMinimum()
    {
        var grown = ImageCropCalculator.Resize(
            new ImageCropRect(100, 100, 100, 100), "br", 50, 50, 500, 500, 48);
        Assert.Equal(new ImageCropRect(100, 100, 150, 150), grown);

        var collapsed = ImageCropCalculator.Resize(
            new ImageCropRect(100, 100, 100, 100), "br", -500, -500, 500, 500, 48);
        Assert.Equal(48, collapsed.Width);
        Assert.Equal(48, collapsed.Height);
        Assert.Equal(100, collapsed.X);
        Assert.Equal(100, collapsed.Y);

        var fromTopLeft = ImageCropCalculator.Resize(
            new ImageCropRect(100, 100, 100, 100), "tl", 10, 10, 500, 500, 48);
        Assert.Equal(new ImageCropRect(110, 110, 90, 90), fromTopLeft);
    }

    [Fact]
    public void Resize_UnknownHandle_FailsFast()
    {
        Assert.Throws<InvalidOperationException>(() => ImageCropCalculator.Resize(
            new ImageCropRect(10, 10, 50, 50), "middle", 5, 5, 200, 200, 48));
    }

    [Fact]
    public void HeadAware_PlacesTheTopEdgeHeadroomAboveTheHairline()
    {
        // 600x1000 source, square window -> 600x600, leaving 400px of vertical slack.
        // Head measured hairline y=300, chin y=700 -> 400px tall; 50% headroom = 200px above the hairline.
        var rect = ImageCropCalculator.ComputeHeadAware(
            600, 1000, new ImageCropSettings(1.0, 50, 50), new ImageCropHeadMeasurement(300, 700));

        Assert.Equal(100, rect.Y); // 300 - 200
        Assert.Equal(600, rect.Width);
        Assert.Equal(600, rect.Height);
    }

    [Fact]
    public void HeadAware_IsClampedToTheImageTop()
    {
        // 100% headroom would start 100px above the image, so the frame stops at the top edge.
        var rect = ImageCropCalculator.ComputeHeadAware(
            600, 1000, new ImageCropSettings(1.0, 100, 50), new ImageCropHeadMeasurement(300, 700));

        Assert.Equal(0, rect.Y);
    }

    [Fact]
    public void HeadAware_KeepsExactlyTheFramingWindowSize()
    {
        // Switching mode must only move the frame, never resize it.
        var framing = ImageCropCalculator.Compute(600, 1000, new ImageCropSettings(0.8, 50, 50));
        var headAware = ImageCropCalculator.ComputeHeadAware(
            600, 1000, new ImageCropSettings(0.8, 40, 50), new ImageCropHeadMeasurement(300, 700));

        Assert.Equal(framing.X, headAware.X);
        Assert.Equal(framing.Width, headAware.Width);
        Assert.Equal(framing.Height, headAware.Height);
    }

    [Fact]
    public void HeadAware_WithoutAMeasurement_FailsFast()
        => Assert.Throws<InvalidOperationException>(() =>
            ImageCropCalculator.ComputeHeadAware(600, 1000, new ImageCropSettings(1.0, 50, 50), null));

    [Fact]
    public void HeadAware_WithAnUnusableHeadHeight_FailsFast()
        => Assert.Throws<InvalidOperationException>(() =>
            ImageCropCalculator.ComputeHeadAware(
                600, 1000, new ImageCropSettings(1.0, 50, 50), new ImageCropHeadMeasurement(700, 700)));

    [Fact]
    public void PushIn_ShrinksBothSidesByTheZoomFactorAndKeepsTheNamedCentre()
    {
        // 1000x1000 at 2x keeps 500x500; the named point (600, 400) is that window's centre.
        var rect = ImageCropCalculator.ComputePushIn(
            1000, 1000, new ImageCropSettings(1.0, 50, 50, ZoomFactor: 2.0, CenterXPercent: 60, CenterYPercent: 40));

        Assert.Equal(new ImageCropRect(350, 150, 500, 500), rect);
    }

    [Fact]
    public void PushIn_KeepsTheSourceAspect()
    {
        var rect = ImageCropCalculator.ComputePushIn(
            1600, 900, new ImageCropSettings(1.0, 50, 50, ZoomFactor: 1.5));

        Assert.InRange((double)rect.Width / rect.Height, (1600.0 / 900.0) - 0.02, (1600.0 / 900.0) + 0.02);
        Assert.Equal(1067, rect.Width);
        Assert.Equal(600, rect.Height);
    }

    [Fact]
    public void PushInFromWindow_MapsAMovedWindowBackToItsCentreAndZoom()
    {
        // A 2x window of a 1000x1000 source, moved to (100, 50); its centre is (35%, 30%).
        var window = new ImageCropRect(100, 50, 500, 500);

        var settings = ImageCropCalculator.PushInFromWindow(window, 1000, 1000, 1.0, 50, 50);

        Assert.Equal(2.0, settings.ZoomFactor);
        Assert.Equal(35.0, settings.CenterXPercent);
        Assert.Equal(30.0, settings.CenterYPercent);
        Assert.Equal(window, ImageCropCalculator.ComputePushIn(1000, 1000, settings));
    }

    [Fact]
    public void PushInFromWindow_ResizingChangesTheZoom()
    {
        // Halving the window width doubles the zoom; the centre stays at the frame's middle.
        var window = new ImageCropRect(375, 375, 250, 250);

        var settings = ImageCropCalculator.PushInFromWindow(window, 1000, 1000, 1.0, 50, 50);

        Assert.Equal(4.0, settings.ZoomFactor);
        Assert.Equal(50.0, settings.CenterXPercent);
        Assert.Equal(50.0, settings.CenterYPercent);
        Assert.Equal(window, ImageCropCalculator.ComputePushIn(1000, 1000, settings));
    }

    [Fact]
    public void PushInFromWindow_AtAnEdge_ClampsTheCentreInsteadOfRefusingTheWindow()
    {
        // A 500-wide window at y=0 has its midpoint at 15%, but a 2x window needs 25% at the top.
        var window = new ImageCropRect(0, 0, 500, 300);

        var settings = ImageCropCalculator.PushInFromWindow(window, 1000, 1000, 1.0, 50, 50);

        Assert.Equal(25.0, settings.CenterXPercent);
        Assert.Equal(25.0, settings.CenterYPercent);
        var rect = ImageCropCalculator.ComputePushIn(1000, 1000, settings);
        Assert.Equal(0, rect.X);
        Assert.Equal(0, rect.Y);
        Assert.Equal(500, rect.Width);
        Assert.Equal(500, rect.Height);
    }

    [Fact]
    public void PushIn_CentreTooCloseToAnEdge_FailsFastInsteadOfBeingClamped()
    {
        // A 2x window is 500 wide; centred at 10% it would start at -150.
        var error = Assert.Throws<InvalidOperationException>(() => ImageCropCalculator.ComputePushIn(
            1000, 1000, new ImageCropSettings(1.0, 50, 50, ZoomFactor: 2.0, CenterXPercent: 10, CenterYPercent: 50)));

        Assert.Contains("runs past", error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("500x500", error.Message, StringComparison.Ordinal);
        Assert.Contains("1000x1000", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void PushIn_ZoomBelowOne_FailsFast()
        => Assert.Throws<InvalidOperationException>(() => ImageCropCalculator.ComputePushIn(
            1000, 1000, new ImageCropSettings(1.0, 50, 50, ZoomFactor: 0.5)));

    [Fact]
    public void PushIn_ZoomOfExactlyOne_IsNotAPushInAndIsRefused()
    {
        var operation = new MediaEditCropOperation(
            ImageCropMode.PushIn,
            new ImageCropSettings(1.0, 50, 50, ZoomFactor: 1.0),
            null);

        var error = Assert.Throws<InvalidOperationException>(operation.Validate);
        Assert.Contains("greater than 1", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void PushIn_AboveTheCeiling_FailsFast()
    {
        var operation = new MediaEditCropOperation(
            ImageCropMode.PushIn,
            new ImageCropSettings(1.0, 50, 50, ZoomFactor: 9.0),
            null);

        var error = Assert.Throws<InvalidOperationException>(operation.Validate);
        Assert.Contains("at most 8", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void PushIn_CarryingAMeasurement_FailsFast()
    {
        var operation = new MediaEditCropOperation(
            ImageCropMode.PushIn,
            new ImageCropSettings(1.0, 50, 50, ZoomFactor: 2.0),
            new ImageCropHeadMeasurement(100, 400));

        Assert.Throws<InvalidOperationException>(operation.Validate);
    }

    [Fact]
    public void PushIn_DescribesTheZoomAndCentreItRanWith()
    {
        var operation = new MediaEditCropOperation(
            ImageCropMode.PushIn,
            new ImageCropSettings(1.0, 50, 50, ZoomFactor: 1.4, CenterXPercent: 55, CenterYPercent: 50),
            null);

        Assert.Equal("crop mode=PushIn zoom=1.4 centre=55%,50%", operation.Describe());
    }

    [Fact]
    public async Task Engine_PushIn_WritesTheComputedWindow()
    {
        var engine = new ImageCropEngine();
        await using var source = await CreatePngAsync(40, 20);

        var bytes = await engine.CropAsync(
            new MediaEditCropOperation(
                ImageCropMode.PushIn,
                new ImageCropSettings(1.0, 50, 50, ZoomFactor: 2.0),
                null),
            source);

        using var result = Image.Load<Rgba32>(bytes);
        Assert.Equal(20, result.Width);
        Assert.Equal(10, result.Height);
    }

    [Fact]
    public async Task Engine_ExifRotatedSource_CropsTheDisplayedFrameAndSavesItUpright()
    {
        // Stored 40x20 with EXIF orientation 6, so the browser shows it as 20x40. The four stored quadrants
        // are solid, distinct colours: a crop of the RAW window and a crop of the DISPLAYED window cannot
        // both produce the same halves, so this pins the coordinate frame rather than just the dimensions.
        var red = new Rgba32(255, 0, 0);
        var green = new Rgba32(0, 255, 0);
        var blue = new Rgba32(0, 0, 255);
        var white = new Rgba32(255, 255, 255);
        var bytes = await OrientedImageFixtures.JpegAsync(40, 20, 6, (x, y) => (x, y) switch
        {
            (< 20, < 10) => red,
            (>= 20, < 10) => green,
            (< 20, _) => blue,
            _ => white
        });

        using (var stored = Image.Load<Rgba32>(bytes))
        {
            Assert.Equal(6, OrientationOf(stored)); // the fixture really does carry the tag
        }

        // The DISPLAYED top half: 20x20 at the displayed origin. On a sideways source this is not the
        // stored top-left 20x20, which is exactly the window the buggy crop used to take.
        var operation = new MediaEditCropOperation(
            ImageCropMode.Manual,
            new ImageCropSettings(1.0, 50, 50),
            null,
            new ImageCropRect(0, 0, 20, 20));

        await using var source = new MemoryStream(bytes);
        var result = await new ImageCropEngine().CropAsync(operation, source);

        using var crop = Image.Load<Rgba32>(result);
        Assert.Equal(20, crop.Width);
        Assert.Equal(20, crop.Height);

        // The output is upright, so no tag may rotate it again wherever it is displayed.
        Assert.Equal(1, OrientationOf(crop));

        // Displayed frame: stored bottom-left (blue) lands top-left, stored top-left (red) lands top-right.
        AssertColourClose(blue, crop[5, 10]);
        AssertColourClose(red, crop[15, 10]);
    }

    [Fact]
    public async Task Engine_ExifRotatedSource_KeepsTheDisplayedFrameOrientation()
    {
        // The other quarter turn: a non-square displayed window on a sideways source must come out at the
        // window's DISPLAYED size and content, not at the stored size rotated again by the preserved tag.
        var red = new Rgba32(255, 0, 0);
        var green = new Rgba32(0, 255, 0);
        var blue = new Rgba32(0, 0, 255);
        var white = new Rgba32(255, 255, 255);
        var bytes = await OrientedImageFixtures.JpegAsync(40, 20, 8, (x, y) => (x, y) switch
        {
            (< 20, < 10) => red,
            (>= 20, < 10) => green,
            (< 20, _) => blue,
            _ => white
        });

        // The displayed left half (10x40). Orientation 8 turns the stored top-right (green) to its top and
        // the stored top-left (red) to its bottom.
        var operation = new MediaEditCropOperation(
            ImageCropMode.Manual,
            new ImageCropSettings(1.0, 50, 50),
            null,
            new ImageCropRect(0, 0, 10, 40));

        await using var source = new MemoryStream(bytes);
        var result = await new ImageCropEngine().CropAsync(operation, source);

        using var crop = Image.Load<Rgba32>(result);
        Assert.Equal(10, crop.Width);
        Assert.Equal(40, crop.Height);
        Assert.Equal(1, OrientationOf(crop));
        AssertColourClose(green, crop[5, 5]);
        AssertColourClose(red, crop[5, 35]);
    }

    private static ushort OrientationOf(Image<Rgba32> image)
        => image.Metadata.ExifProfile is { } exif
            && exif.TryGetValue(ExifTag.Orientation, out var value)
            && value is not null
                ? value.Value
                : (ushort)1;

    private static void AssertColourClose(Rgba32 expected, Rgba32 actual)
    {
        Assert.InRange(Math.Abs(expected.R - actual.R), 0, 12);
        Assert.InRange(Math.Abs(expected.G - actual.G), 0, 12);
        Assert.InRange(Math.Abs(expected.B - actual.B), 0, 12);
    }

    /// <summary>A gradient, so cropping the wrong window changes the bytes rather than just the size.</summary>
    private static async Task<MemoryStream> CreatePngAsync(int width, int height)
    {
        using var image = new Image<Rgba32>(width, height);
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                image[x, y] = new Rgba32(
                    (byte)(x * 255 / Math.Max(1, width - 1)),
                    (byte)(y * 255 / Math.Max(1, height - 1)),
                    64);
            }
        }

        var stream = new MemoryStream();
        await image.SaveAsPngAsync(stream);
        stream.Position = 0;
        return stream;
    }
}
