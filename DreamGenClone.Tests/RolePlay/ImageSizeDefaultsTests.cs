using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Models;
using DreamGenClone.Web.Domain.RolePlay;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// One owner for the canvas each kind of image is made at (2026-11-17).
///
/// The same <c>"1024x1024"</c> used to be written in eight places — two settings classes, four pages/panels and the
/// identity bootstrap — so the app had three different "usual" sizes and no single answer to "what size should this
/// be?". The defaults now come from <see cref="ImageSizeDefaults"/>, and these tests hold two promises: every default
/// is a canvas the encoders can actually use (on the 16-pixel grid, at least a megapixel for a reference), and the
/// surfaces ASK for it instead of carrying their own literal.
/// </summary>
public sealed class ImageSizeDefaultsTests
{
    public static TheoryData<string, string> Defaults => new()
    {
        { nameof(ImageSizeDefaults.FaceReference), ImageSizeDefaults.FaceReference },
        { nameof(ImageSizeDefaults.BodyReference), ImageSizeDefaults.BodyReference },
        { nameof(ImageSizeDefaults.WardrobeReference), ImageSizeDefaults.WardrobeReference },
        { nameof(ImageSizeDefaults.LocationPlate), ImageSizeDefaults.LocationPlate },
        { nameof(ImageSizeDefaults.ProductionMultipleFigures), ImageSizeDefaults.ProductionMultipleFigures },
        { nameof(ImageSizeDefaults.ProductionSingleFigure), ImageSizeDefaults.ProductionSingleFigure },
        { nameof(ImageSizeDefaults.ProductionEnvironment), ImageSizeDefaults.ProductionEnvironment }
    };

    [Theory]
    [MemberData(nameof(Defaults))]
    public void EveryDefaultIsACanvasAReferenceCanUse(string name, string value)
    {
        var size = ImageSize.Parse(value);

        Assert.True(size.IsOnThe16PixelGrid, $"{name} ('{value}') is off the 16-pixel grid the VAEs need.");
        Assert.True(
            size.Pixels >= 1_000_000,
            $"{name} ('{value}') is {size.Pixels:N0} pixels — below the megapixel a reference is bound for.");
    }

    [Fact]
    public void TheStudiosMenuIsBuiltFromTheSameDefaults()
    {
        var menu = ImageSizeDefaults.ProductionSizes;

        // Every menu entry is a canvas, and the three production defaults are ON the menu — a default the select
        // cannot show would silently fall back to whatever the browser picks.
        Assert.All(menu, entry => ImageSize.Parse(entry.Size));

        Assert.Contains(menu, entry => entry.Size == ImageSizeDefaults.ProductionMultipleFigures);
        Assert.Contains(menu, entry => entry.Size == ImageSizeDefaults.ProductionSingleFigure);
        Assert.Contains(menu, entry => entry.Size == ImageSizeDefaults.ProductionEnvironment);

        // Two entries with the same value (or the same label) would make the select ambiguous.
        Assert.Equal(menu.Count, menu.Select(entry => entry.Size).Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(menu.Count, menu.Select(entry => entry.Label).Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void TheAssetCreatorsMenuIsBuiltFromTheSameDefaults()
    {
        var menu = ImageSizeDefaults.AssetSizes;

        Assert.All(menu, entry => ImageSize.Parse(entry.Size));

        // The asset menu is a different list from the production stills' — a reference is made at a shape the asset IS —
        // but the defaults it shares must be the owner's constants, and every entry must name a canvas and a label once.
        Assert.Contains(menu, entry => entry.Size == ImageSizeDefaults.FaceReference);
        Assert.Contains(menu, entry => entry.Size == ImageSizeDefaults.ProductionSingleFigure);
        Assert.Contains(menu, entry => entry.Size == ImageSizeDefaults.ProductionEnvironment);
        Assert.Equal(menu.Count, menu.Select(entry => entry.Size).Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(menu.Count, menu.Select(entry => entry.Label).Distinct(StringComparer.Ordinal).Count());
    }


    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1024")]
    [InlineData("1024x")]
    [InlineData("x1024")]
    [InlineData("abc")]
    [InlineData("0x1024")]
    [InlineData("1024x-1")]
    public void ASizeThatIsNotACanvasIsRefusedNamingTheValue(string? value)
    {
        var error = Assert.Throws<InvalidOperationException>(() => ImageSize.Parse(value));

        Assert.Contains(value ?? string.Empty, error.Message, StringComparison.Ordinal);
        Assert.Contains("width x height", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ASizeParsesToItsPartsAndBack()
    {
        var size = ImageSize.Parse(" 1024 x 1536 ");

        Assert.Equal(1024, size.Width);
        Assert.Equal(1536, size.Height);
        Assert.Equal("1024x1536", size.ToString());
    }

    [Fact]
    public void TheSeededStudioSettingsCarryTheMultiFigureDefault()
    {
        // The value a new studio session starts with, read from the class itself rather than from its source text.
        Assert.Equal(ImageSizeDefaults.ProductionMultipleFigures, new SceneImageStudioSettings().ImageSize);
        Assert.Equal(ImageSizeDefaults.ProductionMultipleFigures, new WorkspaceSettingsState().ImageSize);
    }

    /// <summary>
    /// The surfaces that hold a size in their own state must ASK for the default. A literal here is how the eight
    /// copies happened in the first place.
    /// </summary>
    [Theory]
    [InlineData("Components/Pages/CharacterStudio.razor", "ImageSizeDefaults.FaceReference", "_frontImageSize = \"1024x1024\"")]
    [InlineData("Components/Pages/CharacterStudio.razor", "ImageSizeDefaults.BodyReference", "_bodyViewImageSize = string.Empty")]    [InlineData("Components/Pages/LocationStudio.razor", "ImageSizeDefaults.LocationPlate", "_renderImageSize = \"1024x1024\"")]
    [InlineData("Components/Pages/Playground.razor", "ImageSizeDefaults.ProductionMultipleFigures", "_renderImageSize = \"1024x1024\"")]
    [InlineData("Components/Assets/CharacterWardrobePanel.razor", "ImageSizeDefaults.WardrobeReference", "_imageSize = \"896x1152\"")]
    [InlineData("Components/Pages/SceneImageStudio.razor", "ImageSizeDefaults.ProductionSizes", "value=\"1024x1024\"")]
    public void ASurfaceAsksTheOwnerInsteadOfCarryingALiteral(string file, string asksFor, string oldLiteral)
    {
        var source = File.ReadAllText(Path.Combine(FindRepositoryRoot(), "DreamGenClone.Web", file));

        Assert.Contains(asksFor, source, StringComparison.Ordinal);
        Assert.DoesNotContain(oldLiteral, source, StringComparison.Ordinal);
    }

    [Fact]
    public void TheIdentityBootstrapAsksTheOwnerInsteadOfCarryingALiteral()
    {
        var source = File.ReadAllText(Path.Combine(
            FindRepositoryRoot(),
            "DreamGenClone.Web",
            "Application",
            "RolePlay",
            "ReferenceBootstrapService.cs"));

        Assert.Contains("ImageSizeDefaults.FaceReference", source, StringComparison.Ordinal);
        Assert.DoesNotContain("CandidateImageSize = \"1024x1024\"", source, StringComparison.Ordinal);
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "DreamGenClone.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName
            ?? throw new InvalidOperationException("The repository root (holding DreamGenClone.sln) was not found.");
    }
}
