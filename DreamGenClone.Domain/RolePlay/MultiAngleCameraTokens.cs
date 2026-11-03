using System.IO;

namespace DreamGenClone.Domain.RolePlay;

/// <summary>
/// The azimuth (horizontal orbit) values of the fal Qwen-Image-Edit-2511 Multiple-Angles LoRA. These are the
/// LoRA's fixed vocabulary — its prompt contract — not app behaviour, so the strings are the exact tokens the
/// LoRA was trained on.
/// </summary>
public enum MultiAngleAzimuth
{
    Front = 0,
    FrontRight = 45,
    RightSide = 90,
    BackRight = 135,
    Back = 180,
    BackLeft = 225,
    LeftSide = 270,
    FrontLeft = 315
}

/// <summary>
/// The elevation (vertical camera angle) values of the multi-angle LoRA. Fixed vocabulary, exact trained tokens.
/// </summary>
public enum MultiAngleElevation
{
    LowAngle = 0,
    EyeLevel = 1,
    Elevated = 2,
    HighAngle = 3
}

/// <summary>
/// The distance (how far the camera sits from the subject) values of the multi-angle LoRA. Fixed vocabulary,
/// exact trained tokens.
/// </summary>
public enum MultiAngleDistance
{
    CloseUp = 0,
    Medium = 1,
    Wide = 2
}

/// <summary>The multi-angle camera LoRA's prompt contract: the exact tokens per pick, plus the trigger token.</summary>
public static class MultiAngleCameraTokens
{
    /// <summary>The fal Qwen-Image-Edit-2511 multi-angle LoRA's trigger token.</summary>
    public const string Trigger = "<sks>";

    /// <summary>The QMA Qwen-Image-2.1 camera-angle LoRA's trigger token.</summary>
    public const string QmaTrigger = "<qma>";

    /// <summary>The persisted file names these two camera adapters were trained under.</summary>
    public const string MultiAngle2511LoraFileName = "qwen-image-edit-2511-multiple-angles-lora.safetensors";
    public const string QmaLoraFileName = "qwen-image-2.1-qma-camera-angles.safetensors";

    /// <summary>
    /// The trigger a camera adapter's LoRA was trained with. The trigger is a property of the LoRA, not a per-page
    /// choice: a multi-angle model whose row names a LoRA we have no contract for is refused here rather than sent a
    /// prompt with the wrong opening token.
    /// </summary>
    public static string ResolveTrigger(string? loraName)
    {
        var fileName = string.IsNullOrWhiteSpace(loraName) ? string.Empty : Path.GetFileName(loraName.Trim());
        return fileName.ToLowerInvariant() switch
        {
            MultiAngle2511LoraFileName => Trigger,
            QmaLoraFileName => QmaTrigger,
            _ => throw new InvalidOperationException(
                $"Multi-angle editor LoRA '{loraName}' has no camera trigger mapping. " +
                "Add the adapter's trigger to MultiAngleCameraTokens.ResolveTrigger before configuring it as a camera model.")
        };
    }

    /// <summary>True only for trigger tokens this app has a camera contract for.</summary>
    public static bool IsKnownTrigger(string? trigger) =>
        string.Equals(trigger, Trigger, StringComparison.Ordinal)
        || string.Equals(trigger, QmaTrigger, StringComparison.Ordinal);

    public static string Azimuth(MultiAngleAzimuth azimuth) => azimuth switch
    {
        MultiAngleAzimuth.Front => "front view",
        MultiAngleAzimuth.FrontRight => "front-right quarter view",
        MultiAngleAzimuth.RightSide => "right side view",
        MultiAngleAzimuth.BackRight => "back-right quarter view",
        MultiAngleAzimuth.Back => "back view",
        MultiAngleAzimuth.BackLeft => "back-left quarter view",
        MultiAngleAzimuth.LeftSide => "left side view",
        MultiAngleAzimuth.FrontLeft => "front-left quarter view",
        _ => throw new ArgumentOutOfRangeException(nameof(azimuth), azimuth, "Unknown multi-angle azimuth.")
    };

    public static string Elevation(MultiAngleElevation elevation) => elevation switch
    {
        MultiAngleElevation.LowAngle => "low-angle shot",
        MultiAngleElevation.EyeLevel => "eye-level shot",
        MultiAngleElevation.Elevated => "elevated shot",
        MultiAngleElevation.HighAngle => "high-angle shot",
        _ => throw new ArgumentOutOfRangeException(nameof(elevation), elevation, "Unknown multi-angle elevation.")
    };

    public static string Distance(MultiAngleDistance distance) => distance switch
    {
        MultiAngleDistance.CloseUp => "close-up",
        MultiAngleDistance.Medium => "medium shot",
        MultiAngleDistance.Wide => "wide shot",
        _ => throw new ArgumentOutOfRangeException(nameof(distance), distance, "Unknown multi-angle distance.")
    };

    /// <summary>The full instruction for a picked pose: <c>{trigger} azimuth elevation distance</c>.</summary>
    public static string Instruction(
        string trigger,
        MultiAngleAzimuth azimuth,
        MultiAngleElevation elevation,
        MultiAngleDistance distance)
    {
        if (!IsKnownTrigger(trigger))
        {
            throw new InvalidOperationException(
                $"Multi-angle trigger '{trigger}' has no camera contract in this app; expected '{Trigger}' or '{QmaTrigger}'.");
        }

        return $"{trigger} {Azimuth(azimuth)} {Elevation(elevation)} {Distance(distance)}";
    }

    /// <summary>The legacy 2511 instruction (<c>&lt;sks&gt; ...</c>), kept for callers that have no model context.</summary>
    public static string Instruction(MultiAngleAzimuth azimuth, MultiAngleElevation elevation, MultiAngleDistance distance)
        => Instruction(Trigger, azimuth, elevation, distance);
}
