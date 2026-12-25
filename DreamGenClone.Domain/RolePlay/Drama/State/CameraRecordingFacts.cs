namespace DreamGenClone.Domain.RolePlay.Drama.State;

/// <summary>
/// D-565: the fact vocabulary of the camera special flow. A camera is a standing DEVICE that is planted before any
/// encounter; the engine's commit pass turns an actual intimacy at the device's place into a FOOTAGE fact
/// (<c>recorded</c>). A rendered view beat reads the footage later. The two facts are separate on purpose: planting the
/// camera never claims a recording exists, and a recording never claims anybody has viewed it.
/// </summary>
public static class CameraRecordingFacts
{
    /// <summary>The device: <c>{holder, loc}</c>, written only by the <c>camera_plant</c> effect.</summary>
    public const string DeviceFactType = "camera-planted";

    /// <summary>The footage: the existing <c>recorded</c> fact, written only by the commit-time camera capture pass.</summary>
    public const string RecordingFactType = "recorded";

    public const string HolderArg = "holder";
    public const string LocationArg = "loc";
    public const string SourceArg = "source";
    public const string HowArg = "how";
    public const string PairFirstArg = "a";
    public const string PairSecondArg = "b";
    public const string CameraHow = "camera";
    public const string BackstoryChannel = "Backstory";
    public const string Provenance = "Engine";
}
