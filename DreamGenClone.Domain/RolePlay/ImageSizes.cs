namespace DreamGenClone.Domain.RolePlay;

/// <summary>
/// A concrete pixel canvas, as the <c>"width x height"</c> string every request, record and settings row already
/// carries. Parsed rather than string-manipulated at the call sites, so a size that cannot be a canvas is refused where
/// it is chosen instead of at the sampler.
/// </summary>
public readonly record struct ImageSize(int Width, int Height)
{
    /// <summary>Parses <c>"width x height"</c>, refusing anything that is not two positive integers.</summary>
    public static ImageSize Parse(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException(
                $"Image size '{value}' is not a canvas: it must be 'width x height' in whole pixels (for example "
                + $"'{ImageSizeDefaults.FaceReference}').");
        }

        var parts = value.Split(
            'x', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length != 2
            || !int.TryParse(parts[0], out var width) || width < 1
            || !int.TryParse(parts[1], out var height) || height < 1)
        {
            throw new InvalidOperationException(
                $"Image size '{value}' is not a canvas: it must be 'width x height' in whole pixels (for example "
                + $"'{ImageSizeDefaults.FaceReference}').");
        }

        return new ImageSize(width, height);
    }

    /// <summary>
    /// True when both edges are a multiple of 16. Every local family's VAE works on a 16-pixel grid (Qwen, Krea and
    /// FLUX all documented it), so a size outside it is a request the encoder has to round — which is why the defaults
    /// below are all on the grid and this is asserted for them.
    /// </summary>
    public bool IsOnThe16PixelGrid => Width % 16 == 0 && Height % 16 == 0;

    public int Pixels => Width * Height;

    public override string ToString() => $"{Width}x{Height}";
}

/// <summary>
/// The ONE owner of the canvas each kind of image is made at — references, asset candidates and production stills.
///
/// <para>
/// These are DEFAULTS, not rules: the operator can type any size on every surface. They exist because the same
/// <c>"1024x1024"</c> was previously written in eight places (two settings classes, four pages/panels and the identity
/// bootstrap), which meant the app had three different "usual" sizes and no way to answer "what size should this be?"
/// without reading the code. Which class gets which shape is a real decision, so it is stated here once:
/// </para>
///
/// <list type="bullet">
/// <item><see cref="FaceReference"/> — square and tight. A face crop gains nothing from vertical pixels, and the
/// encoder resizes a reference to its pixel budget preserving aspect, so a taller box only pads it.</item>
/// <item><see cref="BodyReference"/> — portrait, because a head-to-feet figure needs vertical pixels or the face and
/// the anatomy both shrink below the size they can be judged at.</item>
/// <item><see cref="WardrobeReference"/> — portrait. A garment is a tall object; the wardrobe prompt compiles the frame
/// into the request, so the shape is part of what the item is rendered as.</item>
/// <item><see cref="LocationPlate"/> — square, the primary plate. A plate is an INPUT (the encoder scales it to the
/// budget), so its shape is a composition anchor, not a canvas: square is the neutral default for interiors that are
/// mostly shot square.</item>
/// <item><see cref="ProductionSingleFigure"/> / <see cref="ProductionMultipleFigures"/> /
/// <see cref="ProductionEnvironment"/> — the production still. Square for anything with two or more people in frame,
/// portrait for one figure head-to-feet, wide only when the room itself is the subject. This is measured, not
/// aesthetic: with two figures at 1216x832 wide the empty-room reference took the composition, one figure was dropped
/// and the subject shrank to about a seventh of the frame height; the same references at 1216x1216 medium produced
/// both figures correctly (specs/image-generator-tests/qwen-21-native-reference/CASE-20-shed-production-moment.md).</item>
/// </list>
///
/// <para>
/// Every reference and production default is on the 16-pixel grid and at least one megapixel: below that a reference
/// loses the detail it is bound for, and off the grid the encoder silently rounds it. The size MENU also offers 512 and
/// 768 squares, which are deliberately small drafts rather than the size a reference is made at.
/// </para>
/// </summary>
public static class ImageSizeDefaults
{
    /// <summary>A character's face reference: square and tight.</summary>
    public const string FaceReference = "1024x1024";

    /// <summary>A character's body reference: one figure, head to feet.</summary>
    public const string BodyReference = "1024x1536";

    /// <summary>A wardrobe item's image: a tall garment.</summary>
    public const string WardrobeReference = "896x1152";

    /// <summary>A location plate: the primary, square view of a place.</summary>
    public const string LocationPlate = "1024x1024";

    /// <summary>A production still with two or more people in frame.</summary>
    public const string ProductionMultipleFigures = "1024x1024";

    /// <summary>A production still with one figure in frame, head to feet.</summary>
    public const string ProductionSingleFigure = "1024x1536";

    /// <summary>A production still whose subject is the place: an establishing frame with no figure carrying it.</summary>
    public const string ProductionEnvironment = "1344x768";

    /// <summary>One offered production size and the words the studio shows for it.</summary>
    public sealed record ProductionSize(string Size, string Label);

    /// <summary>
    /// The production still's size menu, in the order the studio shows it — the one owner of both the list and its
    /// labels, so the select cannot drift from the defaults above.
    /// </summary>
    public static IReadOnlyList<ProductionSize> ProductionSizes { get; } =
    [
        new("512x512", "512 x 512"),
        new("768x768", "768 x 768"),
        new(ProductionMultipleFigures, "1024 x 1024"),
        // Wide canvases for rooms and other settings: a full-room view cannot fit a square frame.
        new(ProductionEnvironment, "1344 x 768 (wide)"),
        new("1536x1024", "1536 x 1024 (wide)"),
        new("1664x928", "1664 x 928 (16:9)"),
        // Tall portrait: a full figure head-to-feet needs more vertical pixels or the face and the anatomy both shrink.
        new(ProductionSingleFigure, "1024 x 1536 (portrait)"),
        new("768x1344", "768 x 1344 (tall)"),
    ];

    /// <summary>
    /// The asset-creation size menu, in the order the asset creator shows it. It is a separate list from the production
    /// stills' because an asset reference is made at a shape the asset IS (a location plate, a wardrobe garment), while a
    /// production still is made at a shape the SCENE needs; the two menus overlap but neither is a subset of the other.
    /// The list lives here for the same reason as <see cref="ProductionSizes"/>: the select, the default and the
    /// guidance read one owner instead of copying literals into each surface.
    /// </summary>
    public static IReadOnlyList<ProductionSize> AssetSizes { get; } =
    [
        new(FaceReference, "1024 x 1024"),
        new("1152x896", "1152 x 896"),
        // Wide canvases for rooms and other settings: a full-room view cannot fit a square frame, and the square
        // default compresses it. Every entry divides by 16, which the Qwen / Krea / FLUX VAEs need.
        new(ProductionEnvironment, "1344 x 768 (wide)"),
        new("1536x1024", "1536 x 1024 (wide)"),
        new("1664x928", "1664 x 928 (16:9)"),
        new("896x1152", "896 x 1152"),
        // Tall portrait for a full figure head-to-feet at a readable face size: on a square canvas the face is ~120 px
        // and the anatomy ~90 px, which is too little to judge either. 2:3 keeps 1.57 MP, is divisible by 16 for the
        // Qwen / Krea / FLUX VAEs, and is inside Qwen-Image-2.1's 2K native envelope. Measured 2026-11-16: the same
        // prompt that cropped to a torso on 1024x1024 held the whole figure at 1024x1536.
        new(ProductionSingleFigure, "1024 x 1536 (portrait)"),
        new("768x1344", "768 x 1344 (tall)"),
    ];
}
