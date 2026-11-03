namespace DreamGenClone.Domain.RolePlay.Spatial;

/// <summary>One operator-facing label for a plan-frame direction (B-169 FR-2).</summary>
public sealed record SpatialFacingInfo(
    SpatialFacing Facing,
    string Token,
    string Label,
    string Description);

/// <summary>
/// The display vocabulary for <see cref="SpatialFacing"/>. The stored value stays the plan-frame token (<c>+x</c>,
/// <c>-x</c>, <c>+y</c>, <c>-y</c>) because it is deterministic and compass-free; the operator sees the place-relative
/// words instead. This is the one catalog the Studio and any other facing picker read.
/// </summary>
public static class SpatialFacingCatalog
{
    public static IReadOnlyList<SpatialFacingInfo> All { get; } =
    [
        new(
            SpatialFacing.PlusX,
            "+x",
            "Front (living-room end)",
            "Looking toward the front of the plan — the living-room end. This is x = 1."),
        new(
            SpatialFacing.MinusX,
            "-x",
            "Back (bedroom end)",
            "Looking toward the back of the plan — the bedroom end. This is x = 0."),
        new(
            SpatialFacing.PlusY,
            "+y",
            "Inner wall (away from the yard)",
            "Looking across toward the inner long wall — the side away from the yard. This is y = 1."),
        new(
            SpatialFacing.MinusY,
            "-y",
            "Outer wall (yard side)",
            "Looking across toward the outer long wall — the yard and the other trailer. This is y = 0.")
    ];

    public static SpatialFacingInfo For(SpatialFacing facing)
        => All.First(info => info.Facing == facing);

    /// <summary>The short operator label, e.g. "Outer wall (yard side)".</summary>
    public static string LabelFor(SpatialFacing facing) => For(facing).Label;

    /// <summary>The full explanation, for a tooltip or help line.</summary>
    public static string Describe(SpatialFacing facing) => For(facing).Description;

    /// <summary>The stored/API token, e.g. "-y".</summary>
    public static string TokenFor(SpatialFacing facing) => For(facing).Token;
}
