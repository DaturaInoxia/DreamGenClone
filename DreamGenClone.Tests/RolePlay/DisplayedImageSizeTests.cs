using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Editing;
using SixLabors.ImageSharp;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// The displayed size is the encoded size with the EXIF orientation applied. It is the size the editor must
/// measure crop windows in, because it is the size the browser draws and the operator drags a box in.
/// </summary>
public sealed class DisplayedImageSizeTests
{
    [Theory]
    [InlineData(6)]
    [InlineData(8)]
    public async Task Displayed_QuarterTurnTag_SwapsTheDimensions(int orientation)
    {
        var bytes = await OrientedImageFixtures.JpegAsync(40, 20, (ushort)orientation);
        var info = await IdentifyAsync(bytes);

        Assert.Equal((ushort)orientation, DisplayedImageSize.OrientationOf(info));
        Assert.Equal((20, 40), DisplayedImageSize.Displayed(info));
    }

    [Theory]
    [InlineData(6)]
    [InlineData(8)]
    public async Task Displayed_PngCarryingAnExifTag_SwapsTheDimensions(int orientation)
    {
        // Crops produced before this fix kept the source photo's EXIF orientation inside their PNG, and the
        // browser honours it, so re-cropping one of those files must be measured in the displayed frame too.
        var bytes = await OrientedImageFixtures.PngAsync(40, 20, (ushort)orientation);
        var info = await IdentifyAsync(bytes);

        Assert.Equal((ushort)orientation, DisplayedImageSize.OrientationOf(info));
        Assert.Equal((20, 40), DisplayedImageSize.Displayed(info));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public async Task Displayed_NonTransposingTag_KeepsTheDimensions(int orientation)
    {
        var bytes = await OrientedImageFixtures.JpegAsync(40, 20, (ushort)orientation);

        Assert.Equal((40, 20), DisplayedImageSize.Displayed(await IdentifyAsync(bytes)));
    }

    [Fact]
    public async Task Displayed_NoOrientationTag_KeepsTheEncodedSize()
    {
        var bytes = await OrientedImageFixtures.JpegAsync(40, 20, orientation: null);

        Assert.Equal(1, DisplayedImageSize.OrientationOf(await IdentifyAsync(bytes)));
        Assert.Equal((40, 20), DisplayedImageSize.Displayed(await IdentifyAsync(bytes)));
    }

    [Fact]
    public async Task OfAsync_ReadsTheStoredFileThroughTheSubjectsSource()
    {
        var bytes = await OrientedImageFixtures.JpegAsync(40, 20, 6);
        var source = new StubSubjectSource(bytes);

        var size = await DisplayedImageSize.OfAsync(source, "assets/face.jpg", "40x20");

        Assert.Equal("20x40", size);
        Assert.Equal("assets/face.jpg", source.LastPath);
    }

    [Fact]
    public async Task OfAsync_NoStoredPath_ReturnsTheFallbackWithoutOpeningAnything()
    {
        var source = new StubSubjectSource([]);

        var size = await DisplayedImageSize.OfAsync(source, fileRelativePath: null, fallback: "1024x1024");

        Assert.Equal("1024x1024", size);
        Assert.Null(source.LastPath);
    }

    [Fact]
    public async Task OfAsync_UnidentifiableFile_ReturnsTheFallback()
    {
        var source = new StubSubjectSource("not an image"u8.ToArray());

        var size = await DisplayedImageSize.OfAsync(source, "assets/broken.bin", "40x20");

        Assert.Equal("40x20", size);
    }

    private static async Task<ImageInfo> IdentifyAsync(byte[] bytes)
    {
        await using var stream = new MemoryStream(bytes);
        return await Image.IdentifyAsync(stream)
            ?? throw new InvalidOperationException("The fixture bytes were not identifiable.");
    }

    private sealed class StubSubjectSource(byte[] bytes) : IMediaEditSubjectSource
    {
        public MediaEditSubjectKind Kind => MediaEditSubjectKind.AssetImage;

        public string? LastPath { get; private set; }

        public Task<MediaEditSourceImage> RequireSourceAsync(
            MediaEditSubjectRef subject, string sourceImageId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<Stream> OpenReadAsync(string fileRelativePath, CancellationToken cancellationToken = default)
        {
            LastPath = fileRelativePath;
            return Task.FromResult<Stream>(new MemoryStream(bytes));
        }
    }
}
