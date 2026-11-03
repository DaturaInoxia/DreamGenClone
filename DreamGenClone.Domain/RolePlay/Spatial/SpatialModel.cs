namespace DreamGenClone.Domain.RolePlay.Spatial;

/// <summary>
/// The wall a <see cref="SpatialOpening"/> sits on, in the plan frame (B-169 FR-1).
/// </summary>
/// <remarks>
/// Deliberately plan-relative, never compass: <c>back</c> is x-min, <c>front</c> is x-max, <c>outer</c> is y-min and
/// <c>inner</c> is y-max. Compass words are forbidden in RP and image prose precisely because the plan frame is what
/// the geometry reasons in.
/// </remarks>
public enum SpatialWallSide
{
    Back = 0,
    Front = 1,
    Outer = 2,
    Inner = 3
}

public enum SpatialOpeningKind
{
    Door = 0,
    Window = 1,
    Archway = 2,
    SlidingDoor = 3
}

public enum SpatialAnchorKind
{
    Furniture = 0,
    Fixture = 1,
    StandingPoint = 2,
    ExteriorFeature = 3
}

/// <summary>A camera direction in the plan frame — never a compass bearing (B-169 FR-2).</summary>
public enum SpatialFacing
{
    PlusX = 0,
    MinusX = 1,
    PlusY = 2,
    MinusY = 3
}

public enum ViewResolutionStatus
{
    Ok = 0,
    Partial = 1,
    Impossible = 2
}

/// <summary>One spatial plan: the sheet's plan-level row (B-169 data-model §1).</summary>
public sealed record SpatialPlan(
    string Id,
    string WorldNodeId,
    string Name,
    string Units,
    double? ScaleMetersPerUnit,
    int Version);

/// <summary>A room's plan-frame rectangle. <see cref="LocationNodeId"/> is the B-168 <c>SceneAssets</c> node.</summary>
public sealed record SpatialRoom(
    string Id,
    string PlanId,
    string LocationNodeId,
    string Name,
    double X0,
    double Y0,
    double X1,
    double Y1,
    string? Notes)
{
    public double Width => X1 - X0;
    public double Height => Y1 - Y0;
    public double CenterX => (X0 + X1) / 2;
    public double CenterY => (Y0 + Y1) / 2;
}

/// <summary>
/// One aperture, owned by exactly one room. <see cref="ConnectsNodeId"/> null means the exterior — the one-owner
/// design that removes the shared-wall double-count problem (B-169 FR-1).
/// </summary>
public sealed record SpatialOpening(
    string Id,
    string PlanId,
    string RoomId,
    SpatialWallSide WallSide,
    double AlongStart,
    double AlongEnd,
    SpatialOpeningKind Kind,
    string? ConnectsNodeId,
    double? SillHeight,
    double? HeadHeight,
    string? Notes);

/// <summary>
/// A named thing at a plan position. <see cref="OwnerNodeId"/> is the B-168 node; it may belong to a node whose room is
/// not the camera's room (cross-node visibility), and an <see cref="SpatialAnchorKind.ExteriorFeature"/> may have no
/// room at all.
/// </summary>
public sealed record SpatialAnchor(
    string Id,
    string PlanId,
    string OwnerNodeId,
    string Name,
    SpatialAnchorKind Kind,
    double X,
    double Y,
    SpatialFacing? Facing,
    double? Width,
    double? Depth,
    string? Notes);

/// <summary>An authored camera position, its frame lists and its two prose registers (B-169 FR-2).</summary>
public sealed record SpatialVantage(
    string Id,
    string PlanId,
    string LocationNodeId,
    string Name,
    string AnchorId,
    SpatialFacing Facing,
    double? HalfAngleDeg,
    IReadOnlyList<string> InFrameAnchorIds,
    IReadOnlyList<string> BehindCameraAnchorIds,
    IReadOnlyList<string> OffFrameAnchorIds,
    string? ViewContext,
    string? ImagePrompt,
    bool IsPrimary,
    bool Provisional,
    int? SortOrder,
    IReadOnlyList<string>? InFrameNotes = null,
    IReadOnlyList<string>? BehindCameraNotes = null,
    IReadOnlyList<string>? OffFrameNotes = null)
{
    /// <summary>The authored cone, or the 55° default the resolver documents.</summary>
    public double EffectiveHalfAngleDeg => HalfAngleDeg is > 0 and <= 90 ? HalfAngleDeg.Value : 55d;
}

// ── Phase 6 world level ────────────────────────────────────────────────────────────────────────────────────────────

public sealed record SpatialExteriorZone(
    string Id,
    string PlanId,
    string Name,
    string? Kind,
    string? BoundsJson,
    string? Notes);

public sealed record SpatialPath(
    string Id,
    string PlanId,
    string Name,
    string? FromZoneId,
    string? ToNodeId,
    string? Notes);

public sealed record SpatialPathStop(
    string Id,
    string PathId,
    int SortOrder,
    string? VantageId,
    string? Notes);

// ── Per-actor state ───────────────────────────────────────────────────────────────────────────────────────────────

/// <summary>
/// The vantage an actor currently holds. Keyed <c>(SessionId, CharacterId)</c> — the canonical scenario
/// <c>Character.Id</c>, never the raw display name (B-169 D4/Q17c).
/// </summary>
public sealed record ActorVantage(
    string SessionId,
    string CharacterId,
    string LocationNodeId,
    string VantageId,
    string SetBy,
    DateTime SetUtc);

// ── Aggregate the repository, sheet parser and resolver all speak ────────────────────────────────────────────────

/// <summary>
/// One plan's complete in-memory graph. The resolver never reads the database; the repository materialises this and the
/// resolver is pure over it (NFR-1).
/// </summary>
public sealed record SpatialLayout(
    SpatialPlan Plan,
    IReadOnlyList<SpatialRoom> Rooms,
    IReadOnlyList<SpatialOpening> Openings,
    IReadOnlyList<SpatialAnchor> Anchors,
    IReadOnlyList<SpatialVantage> Vantages,
    IReadOnlyList<SpatialExteriorZone> ExteriorZones,
    IReadOnlyList<SpatialPath> Paths,
    IReadOnlyList<SpatialPathStop> PathStops)
{
    public SpatialRoom? RoomById(string? roomId)
        => string.IsNullOrWhiteSpace(roomId)
            ? null
            : Rooms.FirstOrDefault(room => string.Equals(room.Id, roomId, StringComparison.Ordinal));

    public SpatialRoom? RoomByNodeId(string? nodeId)
        => string.IsNullOrWhiteSpace(nodeId)
            ? null
            : Rooms.FirstOrDefault(room => string.Equals(room.LocationNodeId, nodeId, StringComparison.Ordinal));

    public SpatialAnchor? AnchorById(string? anchorId)
        => string.IsNullOrWhiteSpace(anchorId)
            ? null
            : Anchors.FirstOrDefault(anchor => string.Equals(anchor.Id, anchorId, StringComparison.Ordinal));

    public SpatialVantage? VantageById(string? vantageId)
        => string.IsNullOrWhiteSpace(vantageId)
            ? null
            : Vantages.FirstOrDefault(vantage => string.Equals(vantage.Id, vantageId, StringComparison.Ordinal));
}

// ── Resolver request / output (B-169 data-model §1) ──────────────────────────────────────────────────────────────

/// <summary>
/// A describe-view request: camera room, camera anchor, facing and — optionally — the authored frame list whose entries
/// must resolve (a miss makes the result <see cref="ViewResolutionStatus.Partial"/>).
/// </summary>
/// <remarks>
/// No <c>timeOfDay</c> and no <c>eyeHeight</c>: nothing stores a time-visibility model or height, and accepting a value
/// nothing consumes violates the no-fallback rule (B-169 D17).
/// </remarks>
public sealed record SpatialViewRequest(
    string CameraRoomId,
    string CameraAnchorId,
    SpatialFacing Facing,
    double? HalfAngleDeg = null,
    IReadOnlyList<string>? TargetAnchorIds = null,
    IReadOnlyList<string>? ExpectedInFrameAnchorIds = null);

public sealed record ViewAnchorRef(
    string AnchorId,
    string Name,
    string OwnerNodeId,
    string? ViaOpeningId,
    string? SliceNote);

public sealed record ViewOpeningRef(
    string OpeningId,
    string Kind,
    string ConnectsLabel,
    IReadOnlyList<ViewAnchorRef> SliceAnchors);

public sealed record ViewResolution(
    ViewResolutionStatus Status,
    string? Reason,
    IReadOnlyList<ViewAnchorRef> InFrame,
    IReadOnlyList<ViewAnchorRef> BehindCamera,
    IReadOnlyList<ViewAnchorRef> OffFrame,
    IReadOnlyList<ViewOpeningRef> VisibleOpenings);

/// <summary>
/// The camera card the Studio previews: geometry facts plus the authored prose, never prose generated from facts
/// (B-169 D14).
/// </summary>
public sealed record SpatialCameraCard(
    string VantageId,
    string VantageName,
    string RoomId,
    string RoomName,
    SpatialFacing Facing,
    double HalfAngleDeg,
    ViewResolution Resolution,
    IReadOnlyList<string> ValidationWarnings);

/// <summary>One stop of a phase-6 path: its vantage, camera card and authored prose.</summary>
public sealed record SpatialPathStopView(
    int SortOrder,
    string? VantageId,
    string? Notes,
    SpatialCameraCard? Camera,
    string? ViewContext,
    string? ImagePrompt);

public sealed record SpatialPathView(
    string PathId,
    string Name,
    string? FromZoneId,
    string? ToNodeId,
    IReadOnlyList<SpatialPathStopView> Stops);

// ── Sheet parse / validation results ─────────────────────────────────────────────────────────────────────────────

public sealed record SpatialSheetParseResult(SpatialLayout? Layout, IReadOnlyList<string> Errors)
{
    public bool Succeeded => Layout is not null && Errors.Count == 0;
}

public sealed record SpatialLayoutIssue(string Code, string Message);

public sealed record SpatialLayoutValidationResult(
    IReadOnlyList<SpatialLayoutIssue> Errors,
    IReadOnlyList<SpatialLayoutIssue> Warnings,
    IReadOnlyList<string> Drift)
{
    public bool IsValid => Errors.Count == 0;

    public string Describe()
    {
        var lines = new List<string>();
        lines.AddRange(Errors.Select(error => $"ERROR [{error.Code}] {error.Message}"));
        lines.AddRange(Warnings.Select(warning => $"WARN  [{warning.Code}] {warning.Message}"));
        lines.AddRange(Drift.Select(item => $"DRIFT {item}"));
        return string.Join(Environment.NewLine, lines);
    }
}
