namespace DreamGenClone.Infrastructure.Configuration;

/// <summary>
/// B-169 image-side feature flags. Separate from <see cref="RolePlayFeatureFlagsOptions"/> so the Studio surface and the
/// RP prompt can be rolled back independently (spec D10).
/// </summary>
public sealed class SceneImageFeatureFlagsOptions
{
    public const string SectionName = "SceneImageFeatureFlags";

    /// <summary>
    /// When true, the Location Studio shows the Vantages tab and offers a vantage render entry. Default false: with the
    /// flag off no Studio surface changes and the primary location image flow is untouched.
    /// </summary>
    public bool EnableVantagePicker { get; set; }
}
