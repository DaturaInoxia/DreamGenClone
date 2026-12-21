namespace DreamGenClone.Web.Application.RolePlay.Editing;

/// <summary>
/// What one run of the shared media edit pipeline actually does. <see cref="Edit"/> is the editor-model
/// call (prompt + references). <see cref="Crop"/> is a deterministic pixel operation: it never resolves
/// a model and never calls the image client.
///
/// Explicit and fail-fast on purpose: <see cref="Unknown"/> is the zero value, so a payload that never
/// named its operation cannot silently be treated as an edit.
/// </summary>
public enum MediaEditOperationKind
{
    Unknown = 0,

    /// <summary>Source-image edit by the configured/selected editor model.</summary>
    Edit = 1,

    /// <summary>Deterministic crop of the source image. No model is involved.</summary>
    Crop = 2,

    /// <summary>
    /// ComfyUI upscale with a configured upscale model, then a Lanczos scale down to the target edge. This
    /// one DOES reach a model (the local ComfyUI endpoint), unlike crop.
    /// </summary>
    Enhance = 3,

    /// <summary>
    /// Deterministic horizontal mirror of the source image. No model, no parameters: the identity angle
    /// remedy (a render whose head points the wrong way) is exactly this operation. It runs through
    /// <c>IImageMirrorEngine</c> so the pixel work has ONE implementation, and it is recorded with mirror
    /// provenance like every other operation.
    /// </summary>
    Mirror = 4,

    /// <summary>
    /// Confines the instruction to a REGION of the source (CASE-21): everything outside it is pinned to the source
    /// instead of being regenerated. The mask is built from the operator's rectangle at run time, so the geometry lives
    /// in persisted settings rather than only inside a browser canvas - which is also what lets a proof reproduce a
    /// region an operator drew.
    /// </summary>
    MaskedRegion = 5,

    /// <summary>
    /// Extends the canvas in one direction and regenerates only the newly exposed strip (CASE-24): the original area is
    /// preserved by the mask and the new strip is generated. Like a region edit it is an EDIT that also carries
    /// geometry — here the direction and amount of the extension — so it runs the editor path with a mask.
    /// </summary>
    Outpaint = 6
}

/// <summary>
/// The parameters of one masked-region edit. The rectangle is PERCENT of the frame, the same units the crop mode and
/// the region proof use, so a region drawn in the UI, a region stored on a run, and a region measured in a case file
/// are the same numbers.
/// </summary>
/// <param name="GrowMaskBy">Pixels to grow the mask by at encode time. The host's own node accepts 0-64, and a seam
/// shows at a bare rectangle edge, so this is the operator's value rather than one invented here.</param>
/// <param name="FeatherPixels">Pixels of softening at the region edge. Required and wider than
/// <see cref="HostBoundaryBandPixels"/>: the host rounds the mask to 0/1 before it is used, so a feather that fits
/// inside that band IS a hard-edged rectangle and its edge shows in the render as an outline (CASE-25). The fade is
/// applied after the render by the composite the region engine builds.</param>
public sealed record MediaEditRegionOperation(
    double LeftPercent,
    double TopPercent,
    double WidthPercent,
    double HeightPercent,
    int GrowMaskBy,
    int FeatherPixels)
{
    /// <summary>
    /// The width of the host's boundary artefact, in frame pixels. The sampler applies its <c>noise_mask</c> on the
    /// latent grid, one eighth of the frame's size, so the pinned/generated boundary sits on a whole latent cell and
    /// is decoded as a smear about one cell wide. (The old <c>VAEEncodeForInpaint</c> route made it worse by bleeding
    /// a 0.5-grey inpaint fill out of the mask — 8-10 px, +80 luminance — which the graph no longer emits.) A fade
    /// that begins inside that band blends the boundary into the result instead of away, which is the visible seam
    /// the composite exists to remove - so the fade starts after it.
    /// </summary>
    public const int HostBoundaryBandPixels = 8;

    /// <summary>
    /// Rejects geometry the graph cannot honour, naming why. Nothing is CLAMPED on the way: a rectangle that runs off
    /// the frame, or a grow value the host's node refuses, is a mistake to report rather than a value to quietly fix -
    /// a silently clamped region edits a different area than the one the operator drew, and the result looks fine.
    /// </summary>
    public void Validate()
    {
        if (LeftPercent < 0 || TopPercent < 0)
            throw new InvalidOperationException(
                $"A region needs non-negative edges, but got left {LeftPercent}% and top {TopPercent}%.");
        if (WidthPercent <= 0 || HeightPercent <= 0)
            throw new InvalidOperationException(
                $"A region needs a positive size, but got {WidthPercent}% x {HeightPercent}%. Draw a region, or edit the whole frame.");
        if (LeftPercent + WidthPercent > 100 || TopPercent + HeightPercent > 100)
            throw new InvalidOperationException(
                $"A region must lie inside the frame, but left {LeftPercent}%+{WidthPercent}% and top {TopPercent}%+{HeightPercent}% run past its edge.");
        if (GrowMaskBy is < 0 or > 64)
            throw new InvalidOperationException(
                $"A region 'grow' value must be between 0 and 64 pixels (the host node's own bound), but was {GrowMaskBy}.");
        if (FeatherPixels <= HostBoundaryBandPixels)
            throw new InvalidOperationException(
                $"A confined edit needs a region feather wider than the host's {HostBoundaryBandPixels} px latent boundary "
                + $"band, but 'RegionFeatherPixels' is {FeatherPixels}. The host rounds the mask it confines with to 0/1 "
                + "and decodes its edge as a smear about one latent block wide, so a fade that begins inside that band "
                + "leaves a visible seam in the render. Set 'RegionFeatherPixels' above "
                + $"{HostBoundaryBandPixels} in the reference workflow settings before confining an edit.");
    }

    /// <summary>The provenance recorded with the produced image - an operation record, not a compiler revision.</summary>
    public string Describe()
        => $"region rect={LeftPercent},{TopPercent} {WidthPercent}x{HeightPercent}% grow={GrowMaskBy} feather={FeatherPixels}";

    /// <summary>
    /// The confinement clause an instruction carries: the rectangle in frame-relative percent, plus the instruction to
    /// change only inside it and hold everything outside at input fidelity. Emitted in BOTH halves of the region path —
    /// the compiler's input (so it writes a region-aware change) and the run's sent instruction (so the editor and the
    /// recorded instruction name the rectangle deterministically rather than leaving it to the model's prose).
    /// </summary>
    public string ConfinementClause()
        => "The edit is confined to a rectangular region of the source image: "
            + $"from {LeftPercent:0.#}% to {LeftPercent + WidthPercent:0.#}% of the frame's width, "
            + $"and from {TopPercent:0.#}% to {TopPercent + HeightPercent:0.#}% of the frame's height. "
            + "Change only what is inside that rectangle; hold everything outside it at input fidelity.";
}

/// <summary>The direction an outpaint extends the frame.</summary>
public enum MediaEditOutpaintDirection
{
    Left,
    Right,
    Top,
    Bottom
}

/// <summary>
/// The parameters of one outpaint run (CASE-24): extend the frame in <see cref="Direction"/> by <see cref="Percent"/>
/// of the source's own width (Left/Right) or height (Top/Bottom), generating the newly exposed strip and preserving
/// the original. <see cref="GrowMaskBy"/> and <see cref="FeatherPixels"/> soften the strip's inner seam exactly like a
/// region's, so the extension does not leave a hard line where the source ends.
/// </summary>
public sealed record MediaEditOutpaintOperation(
    MediaEditOutpaintDirection Direction,
    double Percent,
    int GrowMaskBy,
    int FeatherPixels)
{
    public void Validate()
    {
        if (Direction is < MediaEditOutpaintDirection.Left or > MediaEditOutpaintDirection.Bottom)
            throw new InvalidOperationException($"An outpaint needs an explicit direction, but got '{Direction}'.");
        if (Percent <= 0 || Percent > 200)
            throw new InvalidOperationException($"An outpaint percent must be between 0 and 200, but was {Percent}.");
        if (GrowMaskBy is < 0 or > 64)
            throw new InvalidOperationException($"An outpaint 'grow' value must be between 0 and 64 pixels, but was {GrowMaskBy}.");
        if (FeatherPixels <= MediaEditRegionOperation.HostBoundaryBandPixels)
            throw new InvalidOperationException(
                $"An outpaint needs a feather wider than the host's {MediaEditRegionOperation.HostBoundaryBandPixels} px "
                + $"latent boundary band, but 'RegionFeatherPixels' is {FeatherPixels}. The host rounds the mask it "
                + "confines with to 0/1 and decodes its edge as a smear about one latent block wide, so a fade that "
                + "begins inside that band leaves a seam where the source ends. Set 'RegionFeatherPixels' above "
                + $"{MediaEditRegionOperation.HostBoundaryBandPixels} in the reference workflow settings before extending "
                + "an image.");
    }

    public string Describe() => $"outpaint direction={Direction} percent={Percent} grow={GrowMaskBy} feather={FeatherPixels}";
}

/// <summary>
/// The parameters of one crop run. Every placement value is explicit — nothing here invents a default,
/// because a silent default would move the frame without anyone asking for it.
/// </summary>
public sealed record MediaEditCropOperation(
    ImageCropMode Mode,
    ImageCropSettings Settings,
    ImageCropHeadMeasurement? Measurement,
    ImageCropRect? Rect = null)
{
    /// <summary>
    /// Rejects the combinations the executor would otherwise have to guess at. The modes are explicit
    /// alternatives: framing mixes nothing in, head-aware needs a measured head height, head-framed needs
    /// the measured face box, and manual needs the dragged window. Mixing them throws rather than quietly
    /// picking one.
    /// </summary>
    public void Validate()
    {
        ArgumentNullException.ThrowIfNull(Settings);
        Settings.Validate();

        RequireNoRectForDerivedModes();

        switch (Mode)
        {
            case ImageCropMode.Framing:
                RequireNoMeasurement("A framing crop");
                break;

            case ImageCropMode.HeadAware:
                RequireMeasurement("A head-aware crop");
                if (Measurement!.HeadHeightPx <= 0)
                    throw new InvalidOperationException(HeadHeightError());
                break;

            case ImageCropMode.HeadFramed:
                RequireMeasurement("A head-framed crop");
                if (Measurement!.Face is null)
                {
                    throw new InvalidOperationException(
                        "A head-framed crop needs the measured face box, but the measurement carried none. " +
                        "Re-measure the image with tools/eye-validation/measure_iris.py.");
                }

                if (Measurement.HeadHeightPx <= 0)
                    throw new InvalidOperationException(HeadHeightError());
                break;

            case ImageCropMode.Manual:
                if (Rect is not { } window)
                    throw new InvalidOperationException("A manual crop requires the window that was dragged.");
                if (window.Width <= 0 || window.Height <= 0)
                    throw new InvalidOperationException(
                        $"A manual crop needs a positive window size, but got {window.Width}x{window.Height}.");
                if (Measurement is not null)
                    throw new InvalidOperationException("A manual crop must not carry a head measurement.");
                break;

            case ImageCropMode.PushIn:
                RequireNoMeasurement("A push-in crop");
                if (Settings.ZoomFactor <= 1)
                {
                    throw new InvalidOperationException(
                        $"A push-in crop needs a zoom factor greater than 1, but was {Settings.ZoomFactor}. "
                        + "Use the framing mode to keep the whole frame.");
                }

                if (Settings.ZoomFactor > 8)
                {
                    throw new InvalidOperationException(
                        $"A push-in crop zoom factor must be at most 8, but was {Settings.ZoomFactor}. At that "
                        + "magnification the window is a few dozen pixels and the upscale would be inventing "
                        + "almost all of it.");
                }

                break;

            default:
                throw new InvalidOperationException($"Unsupported crop mode '{Mode}'.");
        }
    }

    /// <summary>The provenance recorded with the produced image — an operation record, not a compiler revision.</summary>
    public string Describe()
        => Mode switch
        {
            ImageCropMode.Manual when Rect is { } window =>
                $"crop mode={Mode} window={window.X},{window.Y} {window.Width}x{window.Height}",
            ImageCropMode.PushIn =>
                $"crop mode={Mode} zoom={Settings.ZoomFactor:0.###} centre={Settings.CenterXPercent:0.#}%,{Settings.CenterYPercent:0.#}%",
            _ =>
                $"crop mode={Mode} aspect={Settings.TargetAspect} headroom%={Settings.HeadroomPercent} " +
                $"offset%={Settings.HorizontalOffsetPercent}"
        };

    private void RequireNoMeasurement(string label)
    {
        if (Measurement is not null)
            throw new InvalidOperationException($"{label} must not carry a head measurement; select the head mode explicitly.");
    }

    private void RequireNoRectForDerivedModes()
    {
        if (Mode != ImageCropMode.Manual && Rect is not null)
            throw new InvalidOperationException(
                $"A {Mode} crop derives its own window and must not carry one; select the manual mode explicitly.");
    }

    private void RequireMeasurement(string label)
    {
        if (Measurement is null)
            throw new InvalidOperationException(
                $"{label} requires a measured face, but none was supplied. Measure the image with " +
                "tools/eye-validation/measure_iris.py, or select the framing mode explicitly.");
    }

    private string HeadHeightError()
        => "A head crop needs a positive head height, but the measurement gave " +
           $"{Measurement!.HeadHeightPx}px (forehead {Measurement.ForeheadTopY}, chin {Measurement.ChinY}).";
}

/// <summary>
/// The parameters of one enhance run. Both values are persisted configuration carried onto the run, so the
/// record says exactly which upscale model and target edge produced the image.
/// </summary>
public sealed record MediaEditEnhanceOperation(string UpscalerModelName, int TargetLongEdge)
{
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(UpscalerModelName))
        {
            throw new InvalidOperationException(
                "Missing required configuration 'UpscalerModelName': the ComfyUI upscale model to use must be "
                + "configured before an image can be enhanced.");
        }

        if (TargetLongEdge <= 0)
        {
            throw new InvalidOperationException(
                $"EnhanceTargetLongEdge must be positive, but was {TargetLongEdge}.");
        }
    }

    public string Describe() => $"enhance upscaler={UpscalerModelName} targetLongEdge={TargetLongEdge}";
}

/// <summary>
/// The operation half of a run: which one, plus its parameters. The edit operation carries no payload
/// because a compiled prompt revision is its payload and that is validated and passed separately.
///
/// <see cref="MediaEditOperationKind.MaskedRegion"/> is an EDIT that also carries a region: it runs the same editor
/// path as <see cref="MediaEditOperationKind.Edit"/> - the same model, instruction, references and provenance - and
/// adds the mask that confines it (CASE-21). It is a kind of its own because the provenance has to record WHICH pixels
/// were allowed to change, not because it executes differently, and the handler treats the two alike.
/// </summary>
public sealed record MediaEditOperation(
    MediaEditOperationKind Kind,
    MediaEditCropOperation? Crop,
    MediaEditEnhanceOperation? Enhance = null,
    MediaEditRegionOperation? Region = null,
    MediaEditOutpaintOperation? Outpaint = null)
{
    /// <summary>The editor-model operation.</summary>
    public static MediaEditOperation ForEdit { get; } = new(MediaEditOperationKind.Edit, null);

    /// <summary>The deterministic crop operation.</summary>
    public static MediaEditOperation ForCrop(MediaEditCropOperation crop)
        => new(MediaEditOperationKind.Crop, crop ?? throw new ArgumentNullException(nameof(crop)));

    /// <summary>The upscale-enhance operation.</summary>
    public static MediaEditOperation ForEnhance(MediaEditEnhanceOperation enhance)
        => new(MediaEditOperationKind.Enhance, null, enhance ?? throw new ArgumentNullException(nameof(enhance)));

    /// <summary>The deterministic horizontal-mirror operation (no parameters).</summary>
    public static MediaEditOperation ForMirror { get; } = new(MediaEditOperationKind.Mirror, null);

    /// <summary>The confined edit: the editor path, limited to one region of the source.</summary>
    public static MediaEditOperation ForMaskedRegion(MediaEditRegionOperation region)
        => new(MediaEditOperationKind.MaskedRegion, null, null, region ?? throw new ArgumentNullException(nameof(region)));

    /// <summary>The canvas-extending edit: the editor path, with the newly exposed strip masked.</summary>
    public static MediaEditOperation ForOutpaint(MediaEditOutpaintOperation outpaint)
        => new(MediaEditOperationKind.Outpaint, null, null, null, outpaint ?? throw new ArgumentNullException(nameof(outpaint)));

    /// <summary>Fails fast when the operation is unnamed or when its parameters do not match its kind.</summary>
    public void Validate()
    {
        if (Kind != MediaEditOperationKind.Crop && Crop is not null)
            throw new InvalidOperationException($"A {Kind} operation must not carry crop parameters.");
        if (Kind != MediaEditOperationKind.Enhance && Enhance is not null)
            throw new InvalidOperationException($"A {Kind} operation must not carry enhance parameters.");
        if (Kind != MediaEditOperationKind.MaskedRegion && Region is not null)
            throw new InvalidOperationException($"A {Kind} operation must not carry region parameters.");
        if (Kind != MediaEditOperationKind.Outpaint && Outpaint is not null)
            throw new InvalidOperationException($"A {Kind} operation must not carry outpaint parameters.");

        switch (Kind)
        {
            case MediaEditOperationKind.Edit:
                break;

            case MediaEditOperationKind.MaskedRegion:
                if (Region is null)
                {
                    throw new InvalidOperationException(
                        "A region edit requires its region parameters. Edit the whole frame, or draw a region.");
                }

                Region.Validate();
                break;

            case MediaEditOperationKind.Outpaint:
                if (Outpaint is null)
                {
                    throw new InvalidOperationException("An outpaint operation requires its outpaint parameters.");
                }

                Outpaint.Validate();
                break;

            case MediaEditOperationKind.Crop:
                if (Crop is null)
                    throw new InvalidOperationException("A crop operation requires its crop parameters.");
                Crop.Validate();
                break;

            case MediaEditOperationKind.Enhance:
                if (Enhance is null)
                    throw new InvalidOperationException("An enhance operation requires its enhance parameters.");
                Enhance.Validate();
                break;

            default:
                throw new InvalidOperationException(
                    $"A media edit run requires an explicit operation kind, but got '{Kind}'.");
        }
    }

    public string Describe() => Kind switch
    {
        MediaEditOperationKind.Crop => Crop!.Describe(),
        MediaEditOperationKind.Enhance => Enhance!.Describe(),
        MediaEditOperationKind.MaskedRegion => Region!.Describe(),
        MediaEditOperationKind.Outpaint => Outpaint!.Describe(),
        _ => "edit"
    };
}
