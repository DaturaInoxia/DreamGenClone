using System.Globalization;

namespace DreamGenClone.Domain.RolePlay.Spatial;

/// <summary>
/// The deterministic 2D aperture view resolver (B-169 FR-3, plan.md §2). Pure: no I/O, no clock, no culture-sensitive
/// parsing, no prose. It answers which anchors are visible, which are behind the camera, which are outside the cone,
/// and which openings frame a slice of the next space.
/// </summary>
/// <remarks>
/// <para>
/// The frame is the plan frame: x 0 = back → 1 = front, y 0 = outer → 1 = inner. A camera is an anchor plus a
/// <see cref="SpatialFacing"/>; its view is a cone clipped to the camera room's rectangle. Crossing a wall happens only
/// through an opening, and only the opening's angular slice of the next room is visible — never the whole next room.
/// </para>
/// <para>
/// Furniture occlusion and sill/head heights are not computed in this slice (spec D2). The opening graph is the
/// occlusion model, and propagation stops after two openings (room → next room → stop), which is what makes
/// bedroom → living room impossible with the T-junction and kitchen named between.
/// </para>
/// </remarks>
public static class SpatialViewResolver
{
    public const double DefaultHalfAngleDeg = 55d;
    public const int MaxPropagationDepth = 2;

    private const double Epsilon = 1e-9;

    public static ViewResolution Resolve(SpatialLayout layout, SpatialViewRequest request)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(request);

        var cameraRoom = layout.RoomById(request.CameraRoomId)
            ?? throw new InvalidOperationException(
                $"describe_view: room '{request.CameraRoomId}' is not in plan '{layout.Plan.Id}'.");
        var camera = layout.AnchorById(request.CameraAnchorId)
            ?? throw new InvalidOperationException(
                $"describe_view: camera anchor '{request.CameraAnchorId}' is not in plan '{layout.Plan.Id}'.");

        var halfAngle = request.HalfAngleDeg is > 0 and <= 90 ? request.HalfAngleDeg.Value : DefaultHalfAngleDeg;
        var facing = FacingVector(request.Facing);
        var inFrame = new List<ViewAnchorRef>();
        var behind = new List<ViewAnchorRef>();
        var offFrame = new List<ViewAnchorRef>();
        var visibleOpenings = new List<ViewOpeningRef>();
        var resolved = new Dictionary<string, ViewAnchorRef>(StringComparer.Ordinal);

        void AddInFrame(ViewAnchorRef anchor)
        {
            if (resolved.ContainsKey(anchor.AnchorId)) return;
            resolved[anchor.AnchorId] = anchor;
            inFrame.Add(anchor);
        }

        void AddBehind(SpatialAnchor anchor)
        {
            if (resolved.ContainsKey(anchor.Id)) return;
            resolved[anchor.Id] = new ViewAnchorRef(anchor.Id, anchor.Name, anchor.OwnerNodeId, null, null);
            behind.Add(resolved[anchor.Id]);
        }

        void AddOffFrame(SpatialAnchor anchor, string? note)
        {
            if (resolved.ContainsKey(anchor.Id)) return;
            resolved[anchor.Id] = new ViewAnchorRef(anchor.Id, anchor.Name, anchor.OwnerNodeId, null, note);
            offFrame.Add(resolved[anchor.Id]);
        }

        // 1. Same-room anchors. Behind the camera plane is decided first: a point with a negative projection onto the
        //    facing axis can never be inside the cone, and the distinction matters to the image validator.
        foreach (var anchor in layout.Anchors)
        {
            if (string.Equals(anchor.OwnerNodeId, cameraRoom.LocationNodeId, StringComparison.Ordinal))
            {
                if (string.Equals(anchor.Id, camera.Id, StringComparison.Ordinal)) continue;

                var vector = Vector(camera, anchor);
                var projection = Dot(facing, vector);
                if (projection < -Epsilon)
                {
                    AddBehind(anchor);
                }
                else if (AngleFromFacing(facing, vector) <= halfAngle + Epsilon)
                {
                    AddInFrame(new ViewAnchorRef(anchor.Id, anchor.Name, anchor.OwnerNodeId, null, null));
                }
                else
                {
                    AddOffFrame(anchor, "outside the camera's cone");
                }
            }
        }

        // 2. Apertures in the camera room, and — through them — the slice of the adjoining space (depth 1), then one
        //    more aperture (depth 2). Each chain carries the angular slice inherited from its parent, so a second
        //    opening only shows what the first one already framed.
        var exteriorAnchorIds = ExteriorAnchorIds(layout);
        var chains = new List<OpeningChain>();
        foreach (var (opening, viewedRoom) in OpeningsFromRoom(layout, cameraRoom))
        {
            var openingRoom = layout.RoomById(opening.RoomId) ?? cameraRoom;
            var slice = ApertureSlice(layout, camera, facing, opening, openingRoom, -halfAngle, halfAngle);
            if (slice is null) continue;

            var chain = AddOpeningChain(
                layout, camera, facing, cameraRoom, opening, viewedRoom, slice.Value, depth: 1,
                viaOpeningId: opening.Id, note: $"through {opening.Id}",
                exteriorAnchorIds, visibleOpenings);
            if (chain is not null)
            {
                foreach (var anchor in chain.Anchors) AddInFrame(anchor);
                chains.Add(chain);
            }
        }

        var depthOne = chains.ToList();
        foreach (var parent in depthOne)
        {
            var nextRoom = layout.RoomByNodeId(parent.RoomNodeId);
            if (nextRoom is null || string.Equals(nextRoom.Id, cameraRoom.Id, StringComparison.Ordinal)) continue;

            foreach (var (opening, viewedRoom) in OpeningsFromRoom(layout, nextRoom))
            {
                if (viewedRoom is not null && string.Equals(viewedRoom.Id, cameraRoom.Id, StringComparison.Ordinal)) continue;

                var openingRoom = layout.RoomById(opening.RoomId) ?? nextRoom;
                var slice = ApertureSlice(layout, camera, facing, opening, openingRoom, parent.Lo, parent.Hi);
                if (slice is null) continue;

                var chain = AddOpeningChain(
                    layout, camera, facing, cameraRoom, opening, viewedRoom, slice.Value, depth: 2,
                    viaOpeningId: opening.Id,
                    note: $"through {parent.ViaOpeningId} and {opening.Id}",
                    exteriorAnchorIds, visibleOpenings);
                if (chain is not null)
                {
                    foreach (var anchor in chain.Anchors) AddInFrame(anchor);
                    chains.Add(chain);
                }
            }
        }

        // Resolve anchors in reached rooms that no slice showed.
        foreach (var anchor in layout.Anchors)
        {
            if (resolved.ContainsKey(anchor.Id)) continue;
            if (exteriorAnchorIds.Contains(anchor.Id)) continue; // decided by the exterior slices, or left off-frame below
            var room = layout.RoomByNodeId(anchor.OwnerNodeId);
            if (room is not null && !string.Equals(room.Id, cameraRoom.Id, StringComparison.Ordinal))
            {
                var reached = chains.FirstOrDefault(chain =>
                    string.Equals(chain.RoomNodeId, anchor.OwnerNodeId, StringComparison.Ordinal));
                AddOffFrame(anchor, reached is null
                    ? "no opening-chain view within depth 2"
                    : $"outside the {reached.ViaOpeningId} slice");
            }
        }

        // Exterior anchors are visible only through an exterior aperture that frames them.
        foreach (var anchor in layout.Anchors.Where(anchor => exteriorAnchorIds.Contains(anchor.Id)))
        {
            if (!resolved.ContainsKey(anchor.Id))
            {
                AddOffFrame(anchor, "outside the visible apertures");
            }
        }

        // 3. Requested targets: a target whose room has no opening chain within the propagation depth is IMPOSSIBLE,
        //    and the reason names the rooms between. That is the acceptance #4 path (bedroom → living room).
        string? impossibleReason = null;
        if (request.TargetAnchorIds is { Count: > 0 } targets)
        {
            foreach (var targetId in targets)
            {
                var target = layout.AnchorById(targetId);
                if (target is null)
                {
                    impossibleReason ??= $"Impossible: target anchor '{targetId}' is not in the plan; no sightline can be resolved.";
                    continue;
                }

                var targetRoom = layout.RoomByNodeId(target.OwnerNodeId);
                if (targetRoom is null) continue; // an exterior feature has no room to be separated from

                var distance = RoomDistance(layout, cameraRoom.Id, targetRoom.Id, out var between);
                if (distance is null)
                {
                    impossibleReason ??=
                        $"Impossible: no opening chain connects {cameraRoom.Name} to {targetRoom.Name}; {DescribeBetween(between)} between.";
                }
                else if (distance > MaxPropagationDepth)
                {
                    impossibleReason ??=
                        $"Impossible: {cameraRoom.Name} and {targetRoom.Name} are at opposite ends of the plan with no "
                        + $"shared opening; {DescribeBetween(between)} between, so the view would need "
                        + $"{distance} openings and only {MaxPropagationDepth} are reachable. A camera sees at most an "
                        + "aperture slice of one adjoining room and one room beyond it.";
                }
            }
        }

        // 4. Authored frame entries that did not resolve make the result Partial, never silently Ok.
        string? partialReason = null;
        if (request.ExpectedInFrameAnchorIds is { Count: > 0 } expected)
        {
            var missing = expected
                .Where(id => !inFrame.Any(anchor => string.Equals(anchor.AnchorId, id, StringComparison.Ordinal)))
                .ToList();
            if (missing.Count > 0)
            {
                partialReason =
                    "Partial: authored in-frame anchor(s) did not resolve from this camera: "
                    + string.Join(", ", missing.Select(id => $"'{id}'"))
                    + ".";
            }
        }

        var status = impossibleReason is not null
            ? ViewResolutionStatus.Impossible
            : partialReason is not null
                ? ViewResolutionStatus.Partial
                : ViewResolutionStatus.Ok;

        return new ViewResolution(
            status,
            impossibleReason ?? partialReason,
            inFrame,
            behind,
            offFrame,
            visibleOpenings);
    }

    /// <summary>The four cardinal directions as unit vectors in the plan frame.</summary>
    public static (double X, double Y) FacingVector(SpatialFacing facing) => facing switch
    {
        SpatialFacing.PlusX => (1d, 0d),
        SpatialFacing.MinusX => (-1d, 0d),
        SpatialFacing.PlusY => (0d, 1d),
        SpatialFacing.MinusY => (0d, -1d),
        _ => throw new ArgumentOutOfRangeException(nameof(facing), facing, "Unknown spatial facing.")
    };

    /// <summary>The aperture's two endpoints on its room's wall, in plan coordinates.</summary>
    public static (double X, double Y)[] ApertureEndpoints(SpatialRoom room, SpatialOpening opening)
    {
        var start = Math.Clamp(opening.AlongStart, 0d, 1d);
        var end = Math.Clamp(opening.AlongEnd, 0d, 1d);
        return opening.WallSide switch
        {
            SpatialWallSide.Back => [(room.X0, room.Y0 + start * room.Height), (room.X0, room.Y0 + end * room.Height)],
            SpatialWallSide.Front => [(room.X1, room.Y0 + start * room.Height), (room.X1, room.Y0 + end * room.Height)],
            SpatialWallSide.Outer => [(room.X0 + start * room.Width, room.Y0), (room.X0 + end * room.Width, room.Y0)],
            SpatialWallSide.Inner => [(room.X0 + start * room.Width, room.Y1), (room.X0 + end * room.Width, room.Y1)],
            _ => throw new ArgumentOutOfRangeException(nameof(opening), opening.WallSide, "Unknown wall side.")
        };
    }

    /// <summary>
    /// The angular interval, in degrees relative to the facing axis, that an aperture frames from the camera — clipped
    /// to the supplied cone/slice and to the camera's front half-plane. Null when the aperture is behind the camera or
    /// the intervals do not overlap.
    /// </summary>
    public static (double Lo, double Hi)? ApertureSlice(
        SpatialLayout layout,
        SpatialAnchor camera,
        (double X, double Y) facing,
        SpatialOpening opening,
        SpatialRoom room,
        double clipLo,
        double clipHi)
    {
        var endpoints = ApertureEndpoints(room, opening);
        var centerX = (endpoints[0].X + endpoints[1].X) / 2;
        var centerY = (endpoints[0].Y + endpoints[1].Y) / 2;
        var centerVector = (X: centerX - camera.X, Y: centerY - camera.Y);
        if (Dot(facing, centerVector) <= Epsilon)
        {
            return null;
        }

        var a = SignedAngle(facing, (endpoints[0].X - camera.X, endpoints[0].Y - camera.Y));
        var b = SignedAngle(facing, (endpoints[1].X - camera.X, endpoints[1].Y - camera.Y));
        var difference = Normalize180(b - a);
        var lo = difference >= 0 ? a : a + difference;
        var hi = difference >= 0 ? a + difference : a;

        var intersectLo = Math.Max(lo, clipLo);
        var intersectHi = Math.Min(hi, clipHi);
        return intersectHi - intersectLo <= Epsilon ? null : (intersectLo, intersectHi);
    }

    private static OpeningChain? AddOpeningChain(
        SpatialLayout layout,
        SpatialAnchor camera,
        (double X, double Y) facing,
        SpatialRoom cameraRoom,
        SpatialOpening opening,
        SpatialRoom? viewedRoom,
        (double Lo, double Hi) slice,
        int depth,
        string viaOpeningId,
        string note,
        HashSet<string> exteriorAnchorIds,
        List<ViewOpeningRef> visibleOpenings)
    {
        var sliceAnchors = new List<ViewAnchorRef>();
        if (viewedRoom is null)
        {
            // Exterior: the slice is reported; exterior features whose owner is not a room are visible in it.
            foreach (var anchor in layout.Anchors.Where(anchor => exteriorAnchorIds.Contains(anchor.Id)))
            {
                if (InSlice(camera, facing, anchor, slice))
                {
                    sliceAnchors.Add(new ViewAnchorRef(anchor.Id, anchor.Name, anchor.OwnerNodeId, opening.Id, note));
                }
            }

            visibleOpenings.Add(new ViewOpeningRef(opening.Id, opening.Kind.ToString(), "exterior", sliceAnchors));
            return new OpeningChain(
                RoomNodeId: string.Empty,
                Lo: slice.Lo,
                Hi: slice.Hi,
                Depth: depth,
                ViaOpeningId: viaOpeningId,
                ConnectedRoomId: null,
                Anchors: sliceAnchors);
        }

        if (string.Equals(viewedRoom.Id, cameraRoom.Id, StringComparison.Ordinal))
        {
            // A door back into the same room is not a view into a second space.
            visibleOpenings.Add(new ViewOpeningRef(opening.Id, opening.Kind.ToString(), viewedRoom.Name, []));
            return null;
        }

        foreach (var anchor in layout.Anchors.Where(anchor =>
                     string.Equals(anchor.OwnerNodeId, viewedRoom.LocationNodeId, StringComparison.Ordinal)))
        {
            if (InSlice(camera, facing, anchor, slice))
            {
                sliceAnchors.Add(new ViewAnchorRef(anchor.Id, anchor.Name, anchor.OwnerNodeId, opening.Id, note));
            }
        }

        visibleOpenings.Add(new ViewOpeningRef(opening.Id, opening.Kind.ToString(), viewedRoom.Name, sliceAnchors));
        return new OpeningChain(
            RoomNodeId: viewedRoom.LocationNodeId,
            Lo: slice.Lo,
            Hi: slice.Hi,
            Depth: depth,
            ViaOpeningId: viaOpeningId,
            ConnectedRoomId: viewedRoom.Id,
            Anchors: sliceAnchors);
    }

    private static bool InSlice(
        SpatialAnchor camera,
        (double X, double Y) facing,
        SpatialAnchor anchor,
        (double Lo, double Hi) slice)
    {
        var vector = (X: anchor.X - camera.X, Y: anchor.Y - camera.Y);
        if (Dot(facing, vector) < -Epsilon) return false;
        var angle = SignedAngle(facing, vector);
        return angle >= slice.Lo - Epsilon && angle <= slice.Hi + Epsilon;
    }

    /// <summary>The opening-graph distance in walls crossed, and the rooms between (shortest path order).</summary>
    private static int? RoomDistance(
        SpatialLayout layout,
        string fromRoomId,
        string toRoomId,
        out IReadOnlyList<string> between)
    {
        between = [];
        if (string.Equals(fromRoomId, toRoomId, StringComparison.Ordinal)) return 0;

        var byNode = layout.Rooms.ToDictionary(room => room.LocationNodeId, StringComparer.Ordinal);
        var adjacency = layout.Rooms.ToDictionary(
            room => room.Id,
            room => OpeningsOfRoom(layout, room.Id)
                .Select(opening => opening.ConnectsNodeId is not null && byNode.TryGetValue(opening.ConnectsNodeId, out var next)
                    ? next.Id
                    : null)
                .Where(id => id is not null)
                .Select(id => id!)
                .Distinct(StringComparer.Ordinal)
                .ToList(),
            StringComparer.Ordinal);

        var distance = new Dictionary<string, int>(StringComparer.Ordinal) { [fromRoomId] = 0 };
        var previous = new Dictionary<string, string>(StringComparer.Ordinal);
        var queue = new Queue<string>();
        queue.Enqueue(fromRoomId);
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (string.Equals(current, toRoomId, StringComparison.Ordinal)) break;
            foreach (var next in adjacency.GetValueOrDefault(current, []))
            {
                if (distance.ContainsKey(next)) continue;
                distance[next] = distance[current] + 1;
                previous[next] = current;
                queue.Enqueue(next);
            }
        }

        if (!distance.TryGetValue(toRoomId, out var steps))
        {
            return null;
        }

        var path = new List<string>();
        for (var room = toRoomId; !string.Equals(room, fromRoomId, StringComparison.Ordinal); room = previous[room])
        {
            path.Add(room);
        }
        path.Reverse();
        between = path
            .Select(id => layout.RoomById(id)?.Name)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name!)
            .ToList();
        return steps;
    }

    private static string DescribeBetween(IReadOnlyList<string> between)
        => between.Count == 0 ? "nothing" : string.Join(", ", between);

    private static IEnumerable<SpatialOpening> OpeningsOfRoom(SpatialLayout layout, string roomId)
        => layout.Openings.Where(opening => string.Equals(opening.RoomId, roomId, StringComparison.Ordinal));

    /// <summary>
    /// Every aperture this room can look through. One row is owned by ONE room (the shared-wall rule), so a doorway is
    /// visible from both sides: the owned openings plus the openings another room owns and connects to this one. The
    /// second value is the space seen THROUGH the aperture from this room (null = exterior).
    /// </summary>
    private static IEnumerable<(SpatialOpening Opening, SpatialRoom? ViewedRoom)> OpeningsFromRoom(
        SpatialLayout layout,
        SpatialRoom room)
    {
        foreach (var opening in layout.Openings)
        {
            if (string.Equals(opening.RoomId, room.Id, StringComparison.Ordinal))
            {
                yield return (opening, layout.RoomByNodeId(opening.ConnectsNodeId));
            }
            else if (!string.IsNullOrWhiteSpace(opening.ConnectsNodeId)
                     && string.Equals(opening.ConnectsNodeId, room.LocationNodeId, StringComparison.Ordinal))
            {
                // Mirror view: the row belongs to the other room, but this room is the one on the far side.
                yield return (opening, layout.RoomById(opening.RoomId));
            }
        }
    }

    private static HashSet<string> ExteriorAnchorIds(SpatialLayout layout)
    {
        var roomNodes = layout.Rooms.Select(room => room.LocationNodeId).ToHashSet(StringComparer.Ordinal);
        return layout.Anchors
            .Where(anchor => !roomNodes.Contains(anchor.OwnerNodeId)
                             || anchor.Kind == SpatialAnchorKind.ExteriorFeature)
            .Select(anchor => anchor.Id)
            .ToHashSet(StringComparer.Ordinal);
    }

    private static (double X, double Y) Vector(SpatialAnchor from, SpatialAnchor to)
        => (to.X - from.X, to.Y - from.Y);

    private static double Dot((double X, double Y) a, (double X, double Y) b) => a.X * b.X + a.Y * b.Y;

    /// <summary>Degrees from the facing axis, positive counter-clockwise in the plan frame.</summary>
    private static double SignedAngle((double X, double Y) facing, (double X, double Y) vector)
    {
        var dot = Dot(facing, vector);
        var cross = facing.X * vector.Y - facing.Y * vector.X;
        return Math.Atan2(cross, dot) * (180d / Math.PI);
    }

    private static double AngleFromFacing((double X, double Y) facing, (double X, double Y) vector)
        => Math.Abs(SignedAngle(facing, vector));

    private static double Normalize180(double degrees)
    {
        while (degrees > 180d) degrees -= 360d;
        while (degrees <= -180d) degrees += 360d;
        return degrees;
    }

    private sealed record OpeningChain(
        string RoomNodeId,
        double Lo,
        double Hi,
        int Depth,
        string ViaOpeningId,
        string? ConnectedRoomId,
        IReadOnlyList<ViewAnchorRef> Anchors);

    /// <summary>Formats a facing the way the sheet spells it: <c>+x</c>, <c>-x</c>, <c>+y</c>, <c>-y</c>.</summary>
    public static string FacingToken(SpatialFacing facing) => facing switch
    {
        SpatialFacing.PlusX => "+x",
        SpatialFacing.MinusX => "-x",
        SpatialFacing.PlusY => "+y",
        SpatialFacing.MinusY => "-y",
        _ => throw new ArgumentOutOfRangeException(nameof(facing), facing, "Unknown spatial facing.")
    };

    public static SpatialFacing ParseFacing(string? token)
        => ParseFacing(token, out var facing)
            ? facing
            : throw new FormatException($"Unknown spatial facing '{token}'; expected +x, -x, +y or -y.");

    public static bool ParseFacing(string? token, out SpatialFacing facing)
    {
        facing = default;
        if (string.IsNullOrWhiteSpace(token)) return false;

        var normalized = token.Trim().ToLowerInvariant();
        if (normalized.StartsWith("plan ", StringComparison.Ordinal))
        {
            normalized = normalized["plan ".Length..];
        }

        if (normalized.StartsWith("+x", StringComparison.Ordinal)) { facing = SpatialFacing.PlusX; return true; }
        if (normalized.StartsWith("-x", StringComparison.Ordinal)) { facing = SpatialFacing.MinusX; return true; }
        if (normalized.StartsWith("+y", StringComparison.Ordinal)) { facing = SpatialFacing.PlusY; return true; }
        if (normalized.StartsWith("-y", StringComparison.Ordinal)) { facing = SpatialFacing.MinusY; return true; }
        return false;
    }

    public static string FormatDouble(double value)
        => value.ToString("0.####", CultureInfo.InvariantCulture);
}
