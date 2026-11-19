namespace DreamGenClone.Web.Domain.RolePlay;

public sealed class WorkspaceSettingsState
{
    public const int MinPanelWidth = 240;
    public const int MaxPanelWidth = 480;
    public const int DefaultPanelWidth = 320;

    private int _settingsPanelWidth = DefaultPanelWidth;

    public int SettingsPanelWidth
    {
        get => _settingsPanelWidth;
        set => _settingsPanelWidth = Math.Clamp(value, MinPanelWidth, MaxPanelWidth);
    }

    public void ResetPanelWidth() => _settingsPanelWidth = DefaultPanelWidth;

    /// <summary>Master on/off for scene image generation. When false the workspace hides the
    /// per-interaction "Generate image" trigger.</summary>
    public bool ImageGenerationEnabled { get; set; } = true;

    /// <summary>Free-text style cue (e.g. "cinematic lighting, 35mm") seeding the studio. When empty,
    /// the studio falls back to the default style (cartoon).</summary>
    public string? ImageStyleSuffix { get; set; }

    /// <summary>
    /// Default image size (e.g. "1024x1024"), seeding the studio. The MULTI-figure production default: most renders
    /// are interactions, and a square frame is the one that holds two people without letting the room take over
    /// (<see cref="DreamGenClone.Domain.RolePlay.ImageSizeDefaults"/> owns the reasoning and every other default).
    /// </summary>
    public string ImageSize { get; set; } = DreamGenClone.Domain.RolePlay.ImageSizeDefaults.ProductionMultipleFigures;

}
