using System.Globalization;
using System.Text;
using System.Text.Json;

namespace DreamGenClone.Domain.RolePlay.Spatial;

/// <summary>
/// The layout sheet (schema v2) is the authoring/import format — never the runtime store (B-169 FR-7). This parser is in
/// Domain so the DbQuery import command and the Web authoring service read ONE format implementation.
/// </summary>
/// <remarks>
/// <para>
/// v2 carries coordinates and aperture extents: every anchor has <c>x</c>/<c>y</c>, openings are a top-level array with
/// a wall side and an along-wall extent, and a vantage's camera is an anchor id plus a facing. The v1 sheet (prose-only
/// anchors, per-wall opening name lists, prose camera anchors) is migrated deterministically by
/// <see cref="MigrateV1"/>: prose moves to notes and every derived coordinate is a documented estimate.
/// </para>
/// <para>
/// Parsing never throws for bad content: it returns the named errors so <c>validate-layout</c> can print them and write
/// nothing. Only a caller that ignores <see cref="SpatialSheetParseResult.Errors"/> sees a null layout.
/// </para>
/// </remarks>
public static class SpatialLayoutSheet
{
    public const string SchemaV1 = "world-layout/v1";
    public const string SchemaV2 = "world-layout/v2";

    // ── Parse ───────────────────────────────────────────────────────────────────────────────────────────────────────

    public static SpatialSheetParseResult Parse(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Failure("the sheet is empty.");
        }

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json);
        }
        catch (JsonException exception)
        {
            return Failure($"malformed sheet JSON: {exception.Message}");
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return Failure("the sheet root is not a JSON object.");
            }

            var schema = Str(root, "schema") ?? string.Empty;
            var version = Int(root, "schemaVersion");
            if (string.Equals(schema, SchemaV1, StringComparison.OrdinalIgnoreCase) || version == 1)
            {
                return MigrateV1(root);
            }

            if (!string.Equals(schema, SchemaV2, StringComparison.OrdinalIgnoreCase))
            {
                return Failure($"unsupported sheet schema '{schema}'; expected '{SchemaV2}' (or '{SchemaV1}' to migrate).");
            }

            return ParseV2(root);
        }
    }

    /// <summary>Explicit v1 → v2 migration, for a caller that wants to migrate a document without parsing as v2.</summary>
    public static SpatialSheetParseResult MigrateV1(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Failure("the sheet is empty.");
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return Failure("the sheet root is not a JSON object.");
            }

            return MigrateV1(root);
        }
        catch (JsonException exception)
        {
            return Failure($"malformed sheet JSON: {exception.Message}");
        }
    }

    private static SpatialSheetParseResult ParseV2(JsonElement root)
    {
        var errors = new List<string>();
        var planId = RequiredStr(root, "id", errors);
        var planName = Str(root, "name") ?? planId ?? "(unnamed plan)";
        var worldNodeId = RequiredStr(root, "worldNodeId", errors);
        var units = Str(root, "coordinates", "units") ?? "normalized";
        var version = Int(root, "version") ?? 1;

        var plan = new SpatialPlan(planId ?? string.Empty, worldNodeId ?? string.Empty, planName, units, null, version);

        var rooms = new List<SpatialRoom>();
        var roomsBySheetId = new Dictionary<string, SpatialRoom>(StringComparer.Ordinal);
        if (root.TryGetProperty("rooms", out var roomsElement) && roomsElement.ValueKind == JsonValueKind.Array)
        {
            foreach (var roomElement in roomsElement.EnumerateArray())
            {
                var id = RequiredStr(roomElement, "id", errors);
                if (id is null) continue;
                if (roomsBySheetId.ContainsKey(id)) { errors.Add($"duplicate room id '{id}'."); continue; }

                var nodeId = RequiredStr(roomElement, "nodeId", errors);
                var name = Str(roomElement, "name") ?? id;
                var bounds = roomElement.TryGetProperty("bounds", out var boundsElement) ? boundsElement : default;
                if (bounds.ValueKind != JsonValueKind.Object)
                {
                    errors.Add($"room '{id}' has no bounds object.");
                    continue;
                }

                var x0 = RequiredDouble(bounds, "x0", $"room '{id}'.bounds", errors);
                var y0 = RequiredDouble(bounds, "y0", $"room '{id}'.bounds", errors);
                var x1 = RequiredDouble(bounds, "x1", $"room '{id}'.bounds", errors);
                var y1 = RequiredDouble(bounds, "y1", $"room '{id}'.bounds", errors);
                if (x0 is null || y0 is null || x1 is null || y1 is null) continue;
                if (x1 <= x0 || y1 <= y0)
                {
                    errors.Add($"room '{id}' bounds are empty: x0={x0}, y0={y0}, x1={x1}, y1={y1}.");
                    continue;
                }

                var room = new SpatialRoom(
                    id, plan.Id, nodeId ?? string.Empty, name, x0.Value, y0.Value, x1.Value, y1.Value,
                    Str(roomElement, "notes"));
                rooms.Add(room);
                roomsBySheetId[id] = room;
            }
        }
        else
        {
            errors.Add("the sheet has no 'rooms' array.");
        }

        var openings = new List<SpatialOpening>();
        if (root.TryGetProperty("openings", out var openingsElement) && openingsElement.ValueKind == JsonValueKind.Array)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var openingElement in openingsElement.EnumerateArray())
            {
                var id = RequiredStr(openingElement, "id", errors);
                if (id is null) continue;
                if (!seen.Add(id)) { errors.Add($"duplicate opening id '{id}'."); continue; }

                var roomId = RequiredStr(openingElement, "roomId", errors);
                if (roomId is null) continue;
                var wallSide = ParseWallSide(Str(openingElement, "wallSide"), out var parsedWall)
                    ? parsedWall
                    : Fail<SpatialWallSide>(errors, $"opening '{id}' has an unknown wallSide '{Str(openingElement, "wallSide")}'; expected back, front, outer or inner.");
                var kind = ParseOpeningKind(Str(openingElement, "kind"), out var parsedKind)
                    ? parsedKind
                    : Fail<SpatialOpeningKind>(errors, $"opening '{id}' has an unknown kind '{Str(openingElement, "kind")}'.");
                var alongStart = RequiredDouble(openingElement, "alongStart", $"opening '{id}'", errors);
                var alongEnd = RequiredDouble(openingElement, "alongEnd", $"opening '{id}'", errors);
                if (alongStart is null || alongEnd is null) continue;
                if (alongStart.Value is < 0 or > 1 || alongEnd.Value is < 0 or > 1 || alongEnd <= alongStart)
                {
                    errors.Add($"opening '{id}' has an invalid along-wall extent {alongStart}..{alongEnd}; both must be in 0..1 and end > start.");
                    continue;
                }

                var connects = Str(openingElement, "connects");
                string? connectsNodeId = null;
                if (!string.IsNullOrWhiteSpace(connects) && !string.Equals(connects, "exterior", StringComparison.OrdinalIgnoreCase))
                {
                    if (roomsBySheetId.TryGetValue(connects, out var connectedRoom))
                    {
                        connectsNodeId = connectedRoom.LocationNodeId;
                    }
                    else
                    {
                        errors.Add($"opening '{id}' connects '{connects}', which is neither 'exterior' nor a room id in this sheet.");
                    }
                }

                openings.Add(new SpatialOpening(
                    id, plan.Id, roomId, wallSide, alongStart.Value, alongEnd.Value, kind, connectsNodeId,
                    OptionalDouble(openingElement, "sillHeight"), OptionalDouble(openingElement, "headHeight"),
                    Str(openingElement, "notes")));
            }
        }

        var anchors = new List<SpatialAnchor>();
        if (root.TryGetProperty("anchors", out var anchorsElement) && anchorsElement.ValueKind == JsonValueKind.Array)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var anchorElement in anchorsElement.EnumerateArray())
            {
                var id = RequiredStr(anchorElement, "id", errors);
                if (id is null) continue;
                if (!seen.Add(id)) { errors.Add($"duplicate anchor id '{id}'."); continue; }

                var roomId = Str(anchorElement, "roomId");
                string? ownerNodeId;
                if (!string.IsNullOrWhiteSpace(roomId) && !string.Equals(roomId, "exterior", StringComparison.OrdinalIgnoreCase))
                {
                    if (!roomsBySheetId.TryGetValue(roomId, out var room))
                    {
                        errors.Add($"anchor '{id}' names room '{roomId}', which is not in this sheet.");
                        continue;
                    }
                    ownerNodeId = room.LocationNodeId;
                }
                else
                {
                    ownerNodeId = RequiredStr(anchorElement, "ownerNodeId", errors);
                    if (ownerNodeId is null) continue;
                }

                var kind = ParseAnchorKind(Str(anchorElement, "kind"), out var parsedKind) ? parsedKind : SpatialAnchorKind.Furniture;
                var x = RequiredDouble(anchorElement, "x", $"anchor '{id}'", errors);
                var y = RequiredDouble(anchorElement, "y", $"anchor '{id}'", errors);
                if (x is null || y is null) continue;

                var facing = OptionalFacing(anchorElement, errors, $"anchor '{id}'");
                anchors.Add(new SpatialAnchor(
                    id, plan.Id, ownerNodeId, Str(anchorElement, "name") ?? id, kind, x.Value, y.Value, facing,
                    OptionalDouble(anchorElement, "width"), OptionalDouble(anchorElement, "depth"),
                    Str(anchorElement, "notes")));
            }
        }

        var vantages = new List<SpatialVantage>();
        if (root.TryGetProperty("vantages", out var vantagesElement) && vantagesElement.ValueKind == JsonValueKind.Array)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var vantageElement in vantagesElement.EnumerateArray())
            {
                var id = RequiredStr(vantageElement, "id", errors);
                if (id is null) continue;
                if (!seen.Add(id)) { errors.Add($"duplicate vantage id '{id}'."); continue; }

                var location = Str(vantageElement, "location");
                string? locationNodeId;
                if (!string.IsNullOrWhiteSpace(location))
                {
                    if (!roomsBySheetId.TryGetValue(location, out var room))
                    {
                        errors.Add($"vantage '{id}' names location room '{location}', which is not in this sheet.");
                        continue;
                    }
                    locationNodeId = room.LocationNodeId;
                }
                else
                {
                    locationNodeId = RequiredStr(vantageElement, "locationNodeId", errors);
                    if (locationNodeId is null) continue;
                }

                if (!vantageElement.TryGetProperty("camera", out var cameraElement) || cameraElement.ValueKind != JsonValueKind.Object)
                {
                    errors.Add($"vantage '{id}' has no camera object.");
                    continue;
                }

                var cameraAnchorId = RequiredStr(cameraElement, "anchorId", errors);
                if (cameraAnchorId is null) continue;
                if (!SpatialViewResolver.ParseFacing(Str(cameraElement, "facing"), out var facing))
                {
                    errors.Add($"vantage '{id}' camera facing '{Str(cameraElement, "facing")}' is not +x, -x, +y or -y.");
                    continue;
                }

                var inFrame = ParseFrameList(vantageElement, "inFrame", errors, $"vantage '{id}'");
                var behind = ParseFrameList(vantageElement, "behindCamera", errors, $"vantage '{id}'");
                var offFrame = ParseFrameList(vantageElement, "offFrame", errors, $"vantage '{id}'");

                vantages.Add(new SpatialVantage(
                    id, plan.Id, locationNodeId, Str(vantageElement, "name") ?? id, cameraAnchorId, facing,
                    OptionalDouble(cameraElement, "halfAngleDeg"),
                    inFrame.Ids, behind.Ids, offFrame.Ids,
                    Str(vantageElement, "viewContext"), Str(vantageElement, "imagePrompt"),
                    Bool(vantageElement, "isPrimary"), Bool(vantageElement, "provisional"),
                    Int(vantageElement, "sortOrder"),
                    inFrame.Notes, behind.Notes, offFrame.Notes));
            }
        }

        var exteriorZones = ParseExteriorZones(root, plan, errors);
        var (paths, pathStops) = ParsePaths(root, plan, errors);

        return new SpatialSheetParseResult(
            new SpatialLayout(plan, rooms, openings, anchors, vantages, exteriorZones, paths, pathStops),
            errors);
    }

    // ── v1 migration ────────────────────────────────────────────────────────────────────────────────────────────────

    private static SpatialSheetParseResult MigrateV1(JsonElement root)
    {
        var errors = new List<string>();
        var planId = RequiredStr(root, "id", errors);
        if (planId is null) return new SpatialSheetParseResult(null, errors);
        var worldNodeId = RequiredStr(root, "worldNodeId", errors);
        if (worldNodeId is null) return new SpatialSheetParseResult(null, errors);

        var plan = new SpatialPlan(
            planId,
            worldNodeId,
            Str(root, "name") ?? planId,
            Str(root, "coordinates", "units") ?? "normalized",
            null,
            Version: 2);

        var rooms = new List<SpatialRoom>();
        var roomsBySheetId = new Dictionary<string, SpatialRoom>(StringComparer.Ordinal);
        if (root.TryGetProperty("rooms", out var roomsElement) && roomsElement.ValueKind == JsonValueKind.Array)
        {
            foreach (var roomElement in roomsElement.EnumerateArray())
            {
                var id = Str(roomElement, "id");
                var nodeId = Str(roomElement, "nodeId");
                if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(nodeId))
                {
                    errors.Add("a v1 room is missing its id or nodeId.");
                    continue;
                }

                var bounds = roomElement.TryGetProperty("bounds", out var boundsElement) ? boundsElement : default;
                if (bounds.ValueKind != JsonValueKind.Object)
                {
                    errors.Add($"v1 room '{id}' has no bounds object.");
                    continue;
                }

                var room = new SpatialRoom(
                    id, plan.Id, nodeId, Str(roomElement, "name") ?? id,
                    OptionalDouble(bounds, "x0") ?? 0, OptionalDouble(bounds, "y0") ?? 0,
                    OptionalDouble(bounds, "x1") ?? 1, OptionalDouble(bounds, "y1") ?? 1,
                    Str(roomElement, "description") ?? Str(roomElement, "notes"));
                rooms.Add(room);
                roomsBySheetId[id] = room;
            }
        }

        // Openings: v1 lists names on each room's walls. The shared-wall duplicate is collapsed into ONE row owned by
        // the first room that lists it, connecting the room on the other side of that wall (or exterior).
        var openings = new List<SpatialOpening>();
        var seenOpenings = new HashSet<string>(StringComparer.Ordinal);
        foreach (var room in rooms)
        {
            var roomElement = FindById(root, "rooms", room.Id);
            if (roomElement is null || !roomElement.Value.TryGetProperty("walls", out var walls)
                || walls.ValueKind != JsonValueKind.Object) continue;

            foreach (var wall in walls.EnumerateObject())
            {
                if (!ParseWallSide(wall.Name, out var wallSide)) continue;
                if (!wall.Value.TryGetProperty("openings", out var names) || names.ValueKind != JsonValueKind.Array) continue;

                foreach (var nameElement in names.EnumerateArray())
                {
                    var openingId = nameElement.GetString();
                    if (string.IsNullOrWhiteSpace(openingId) || !seenOpenings.Add(openingId)) continue;

                    var connected = FindRoomAcross(rooms, room, wallSide);
                    var (start, end) = DefaultApertureExtent(openingId);
                    openings.Add(new SpatialOpening(
                        openingId, plan.Id, room.Id, wallSide, start, end,
                        InferOpeningKind(openingId), connected?.LocationNodeId,
                        null, null,
                        $"migrated from v1 wall list ({wall.Name})."));
                }
            }
        }

        var anchors = new List<SpatialAnchor>();
        var seenAnchors = new HashSet<string>(StringComparer.Ordinal);
        foreach (var room in rooms)
        {
            var roomElement = FindById(root, "rooms", room.Id);
            if (roomElement is null || !roomElement.Value.TryGetProperty("anchors", out var anchorElements)
                || anchorElements.ValueKind != JsonValueKind.Array) continue;

            foreach (var anchorElement in anchorElements.EnumerateArray())
            {
                var id = Str(anchorElement, "id");
                if (string.IsNullOrWhiteSpace(id) || !seenAnchors.Add(id)) continue;
                var position = Str(anchorElement, "position") ?? string.Empty;
                var (x, y) = EstimateAnchorPosition(room, position);
                anchors.Add(new SpatialAnchor(
                    id, plan.Id, room.LocationNodeId, Str(anchorElement, "name") ?? id,
                    SpatialAnchorKind.Furniture, x, y, null, null, null,
                    JoinNotes(position, Str(anchorElement, "notes"), estimated: true)));
            }
        }

        // Vantages: v1 camera is prose; every camera becomes a real StandingPoint anchor so camera.anchorId resolves.
        var vantages = new List<SpatialVantage>();
        var seenVantages = new HashSet<string>(StringComparer.Ordinal);
        var primaryAssigned = new HashSet<string>(StringComparer.Ordinal);
        if (root.TryGetProperty("vantages", out var vantageElements) && vantageElements.ValueKind == JsonValueKind.Array)
        {
            foreach (var vantageElement in vantageElements.EnumerateArray())
            {
                var id = Str(vantageElement, "id");
                if (string.IsNullOrWhiteSpace(id) || !seenVantages.Add(id)) continue;

                var location = Str(vantageElement, "location");
                SpatialRoom? room = null;
                string locationNodeId;
                if (!string.IsNullOrWhiteSpace(location) && roomsBySheetId.TryGetValue(location, out room))
                {
                    locationNodeId = room.LocationNodeId;
                }
                else
                {
                    // The site/path vantage is provisional until the world-level plan exists; attach it to the world
                    // node so the row is imported and visible, but it has no room geometry to check.
                    locationNodeId = worldNodeId;
                }

                if (!vantageElement.TryGetProperty("camera", out var camera) || camera.ValueKind != JsonValueKind.Object)
                {
                    errors.Add($"v1 vantage '{id}' has no camera object.");
                    continue;
                }

                var cameraAnchorName = Str(camera, "anchor") ?? "camera";
                var cameraAnchorId = $"camera-{id}";
                if (room is not null)
                {
                    var facing = ParseV1Facing(Str(camera, "facing"));
                    anchors.Add(new SpatialAnchor(
                        cameraAnchorId, plan.Id, room.LocationNodeId, cameraAnchorName, SpatialAnchorKind.StandingPoint,
                        room.CenterX, room.CenterY, facing, null, null,
                        "migrated from v1 camera prose; position estimated at the room centre."));
                }
                else
                {
                    anchors.Add(new SpatialAnchor(
                        cameraAnchorId, plan.Id, locationNodeId, cameraAnchorName, SpatialAnchorKind.ExteriorFeature,
                        0.5, -0.25, SpatialFacing.PlusX, null, null,
                        "migrated from v1 site camera prose; site coordinates are provisional."));
                }

                var inFrame = MigrateFrameList(vantageElement, "inFrame", anchors);
                var behind = MigrateFrameList(vantageElement, "behindCamera", anchors);
                var offFrame = MigrateFrameList(vantageElement, "offFrame", anchors);
                var isPrimary = room is not null && primaryAssigned.Add(locationNodeId);

                vantages.Add(new SpatialVantage(
                    id, plan.Id, locationNodeId, Str(vantageElement, "name") ?? id, cameraAnchorId,
                    room is not null ? ParseV1Facing(Str(camera, "facing")) : SpatialFacing.PlusX,
                    null, inFrame.Ids, behind.Ids, offFrame.Ids,
                    Str(vantageElement, "viewContext"), Str(vantageElement, "imagePrompt"),
                    isPrimary, Bool(vantageElement, "provisional") || room is null, null,
                    inFrame.Notes, behind.Notes, offFrame.Notes));
            }
        }

        return new SpatialSheetParseResult(
            new SpatialLayout(plan, rooms, openings, anchors, vantages, [], [], []),
            errors);
    }

    /// <summary>
    /// Deterministic position estimate from a v1 prose position. Every anchor it produces is marked estimated; the prose
    /// is kept verbatim in notes, so an operator can review the coordinate against the sentence that produced it.
    /// </summary>
    private static (double X, double Y) EstimateAnchorPosition(SpatialRoom room, string position)
    {
        var text = position.ToLowerInvariant();
        var x = room.CenterX;
        var y = room.CenterY;

        if (text.Contains("back", StringComparison.Ordinal) || text.Contains("archway wall", StringComparison.Ordinal))
            x = room.X0 + room.Width * 0.15;
        else if (text.Contains("front", StringComparison.Ordinal))
            x = room.X1 - room.Width * 0.15;

        if (text.Contains("outer", StringComparison.Ordinal) || text.Contains("slider", StringComparison.Ordinal))
            y = room.Y0 + room.Height * 0.08;
        else if (text.Contains("inner", StringComparison.Ordinal) || text.Contains("head", StringComparison.Ordinal)
                 || text.Contains("sink wall", StringComparison.Ordinal))
            y = room.Y1 - room.Height * 0.08;

        if (text.Contains("centered", StringComparison.Ordinal) || text.Contains("middle", StringComparison.Ordinal))
        {
            x = room.CenterX;
            y = room.CenterY;
        }
        else if (text.Contains("one side", StringComparison.Ordinal))
        {
            x = room.CenterX - room.Width * 0.08;
            y = room.Y1 - room.Height * 0.08;
        }
        else if (text.Contains("other side", StringComparison.Ordinal))
        {
            x = room.CenterX + room.Width * 0.08;
            y = room.Y1 - room.Height * 0.08;
        }
        else if (text.Contains("end of the room", StringComparison.Ordinal))
        {
            x = room.X1 - room.Width * 0.12;
            y = room.Y1 - room.Height * 0.12;
        }
        else if (text.Contains("above head", StringComparison.Ordinal))
        {
            x = room.CenterX;
            y = room.Y1 - room.Height * 0.04;
        }

        return (x, y);
    }

    private static (double Start, double End) DefaultApertureExtent(string openingId)
    {
        var id = openingId.ToLowerInvariant();
        if (id.Contains("sliding", StringComparison.Ordinal)) return (0.05, 0.85);
        if (id.Contains("bay", StringComparison.Ordinal)) return (0.05, 0.85);
        if (id.Contains("big", StringComparison.Ordinal)) return (0.25, 0.75);
        if (id.Contains("window", StringComparison.Ordinal)) return (0.30, 0.50);
        if (id.Contains("archway", StringComparison.Ordinal)) return (0.10, 0.90);
        return (0.35, 0.65);
    }

    private static SpatialOpeningKind InferOpeningKind(string openingId)
    {
        var id = openingId.ToLowerInvariant();
        if (id.Contains("sliding", StringComparison.Ordinal)) return SpatialOpeningKind.SlidingDoor;
        if (id.Contains("window", StringComparison.Ordinal)) return SpatialOpeningKind.Window;
        if (id.Contains("archway", StringComparison.Ordinal)) return SpatialOpeningKind.Archway;
        return SpatialOpeningKind.Door;
    }

    private static SpatialRoom? FindRoomAcross(IReadOnlyList<SpatialRoom> rooms, SpatialRoom room, SpatialWallSide side)
        => rooms.FirstOrDefault(candidate =>
            !string.Equals(candidate.Id, room.Id, StringComparison.Ordinal)
            && SpatialLayoutValidator.SharesBoundary(room, candidate, side));

    private static SpatialFacing ParseV1Facing(string? prose)
    {
        if (SpatialViewResolver.ParseFacing(prose, out var direct)) return direct;
        var text = (prose ?? string.Empty).ToLowerInvariant();
        if (text.Contains("back", StringComparison.Ordinal) || text.Contains("-x", StringComparison.Ordinal))
            return SpatialFacing.MinusX;
        if (text.Contains("front", StringComparison.Ordinal) || text.Contains("+x", StringComparison.Ordinal)
            || text.Contains("clearing", StringComparison.Ordinal))
            return SpatialFacing.PlusX;
        if (text.Contains("inner", StringComparison.Ordinal) || text.Contains("into the room", StringComparison.Ordinal)
            || text.Contains("+y", StringComparison.Ordinal))
            return SpatialFacing.PlusY;
        if (text.Contains("outer", StringComparison.Ordinal) || text.Contains("bay", StringComparison.Ordinal)
            || text.Contains("-y", StringComparison.Ordinal))
            return SpatialFacing.MinusY;
        return SpatialFacing.PlusX;
    }

    private static FrameList MigrateFrameList(JsonElement vantageElement, string propertyName, IReadOnlyList<SpatialAnchor> anchors)
    {
        if (!vantageElement.TryGetProperty(propertyName, out var element) || element.ValueKind != JsonValueKind.Array)
        {
            return new FrameList([], []);
        }

        var notes = element.EnumerateArray()
            .Select(item => item.GetString())
            .Where(text => !string.IsNullOrWhiteSpace(text))
            .Select(text => text!)
            .ToList();
        var ids = new List<string>();
        foreach (var note in notes)
        {
            foreach (var anchor in anchors)
            {
                if (!ids.Contains(anchor.Id, StringComparer.Ordinal)
                    && VantageProseRules.ContainsName(note, anchor.Name))
                {
                    ids.Add(anchor.Id);
                }
            }
        }

        return new FrameList(ids, notes);
    }

    private static FrameList ParseFrameList(JsonElement parent, string propertyName, List<string> errors, string context)
    {
        if (!parent.TryGetProperty(propertyName, out var element))
        {
            return new FrameList([], []);
        }

        if (element.ValueKind == JsonValueKind.Array)
        {
            // Tolerated for a hand-written sheet: a bare id array, with no notes.
            var bare = element.EnumerateArray()
                .Select(item => item.GetString())
                .Where(text => !string.IsNullOrWhiteSpace(text))
                .Select(text => text!)
                .ToList();
            return new FrameList(bare, []);
        }

        if (element.ValueKind != JsonValueKind.Object)
        {
            errors.Add($"{context} {propertyName} must be an object with anchorIds and notes.");
            return new FrameList([], []);
        }

        var ids = new List<string>();
        if (element.TryGetProperty("anchorIds", out var idsElement) && idsElement.ValueKind == JsonValueKind.Array)
        {
            ids.AddRange(idsElement.EnumerateArray()
                .Select(item => item.GetString())
                .Where(text => !string.IsNullOrWhiteSpace(text))
                .Select(text => text!));
        }

        var notes = new List<string>();
        if (element.TryGetProperty("notes", out var notesElement) && notesElement.ValueKind == JsonValueKind.Array)
        {
            notes.AddRange(notesElement.EnumerateArray()
                .Select(item => item.GetString())
                .Where(text => !string.IsNullOrWhiteSpace(text))
                .Select(text => text!));
        }

        return new FrameList(ids, notes);
    }

    private static List<SpatialExteriorZone> ParseExteriorZones(JsonElement root, SpatialPlan plan, List<string> errors)
    {
        var zones = new List<SpatialExteriorZone>();
        if (!root.TryGetProperty("exteriorZones", out var element) || element.ValueKind != JsonValueKind.Array) return zones;

        foreach (var zoneElement in element.EnumerateArray())
        {
            var id = RequiredStr(zoneElement, "id", errors);
            if (id is null) continue;
            zones.Add(new SpatialExteriorZone(
                id, plan.Id, Str(zoneElement, "name") ?? id, Str(zoneElement, "kind"),
                zoneElement.TryGetProperty("bounds", out var bounds) ? bounds.GetRawText() : null,
                Str(zoneElement, "notes")));
        }

        return zones;
    }

    private static (List<SpatialPath>, List<SpatialPathStop>) ParsePaths(JsonElement root, SpatialPlan plan, List<string> errors)
    {
        var paths = new List<SpatialPath>();
        var stops = new List<SpatialPathStop>();
        if (!root.TryGetProperty("paths", out var element) || element.ValueKind != JsonValueKind.Array) return (paths, stops);

        foreach (var pathElement in element.EnumerateArray())
        {
            var id = RequiredStr(pathElement, "id", errors);
            if (id is null) continue;
            paths.Add(new SpatialPath(
                id, plan.Id, Str(pathElement, "name") ?? id,
                Str(pathElement, "fromZoneId"), Str(pathElement, "toNodeId"), Str(pathElement, "notes")));

            if (pathElement.TryGetProperty("stops", out var stopsElement) && stopsElement.ValueKind == JsonValueKind.Array)
            {
                var order = 0;
                foreach (var stopElement in stopsElement.EnumerateArray())
                {
                    order++;
                    var vantageId = Str(stopElement, "vantageId");
                    if (vantageId is null)
                    {
                        errors.Add($"path '{id}' stop {order} has no vantageId.");
                    }
                    stops.Add(new SpatialPathStop(
                        Str(stopElement, "id") ?? $"{id}-stop-{order}", id, order, vantageId,
                        Str(stopElement, "notes")));
                }
            }
        }

        return (paths, stops);
    }

    // ── Serialize ──────────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>Serializes a layout back to sheet v2 (the export path). Deterministic: every collection is id-ordered.</summary>
    public static string Serialize(SpatialLayout layout)
    {
        ArgumentNullException.ThrowIfNull(layout);

        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            writer.WriteStartObject();
            writer.WriteString("schema", SchemaV2);
            writer.WriteNumber("schemaVersion", 2);
            writer.WriteString("id", layout.Plan.Id);
            writer.WriteString("name", layout.Plan.Name);
            writer.WriteString("worldNodeId", layout.Plan.WorldNodeId);
            if (layout.Plan.ScaleMetersPerUnit is { } scale) writer.WriteNumber("scaleMetersPerUnit", scale);
            writer.WriteNumber("version", layout.Plan.Version);

            writer.WriteStartObject("coordinates");
            writer.WriteString("x", "0 = back wall, 1 = front wall");
            writer.WriteString("y", "0 = outer wall, 1 = inner wall");
            writer.WriteString("units", layout.Plan.Units);
            writer.WriteEndObject();

            writer.WriteStartArray("rooms");
            foreach (var room in layout.Rooms.OrderBy(room => room.Id, StringComparer.Ordinal))
            {
                writer.WriteStartObject();
                writer.WriteString("id", room.Id);
                writer.WriteString("nodeId", room.LocationNodeId);
                writer.WriteString("name", room.Name);
                writer.WriteStartObject("bounds");
                writer.WriteNumber("x0", room.X0);
                writer.WriteNumber("y0", room.Y0);
                writer.WriteNumber("x1", room.X1);
                writer.WriteNumber("y1", room.Y1);
                writer.WriteEndObject();
                WriteNullable(writer, "notes", room.Notes);
                writer.WriteEndObject();
            }
            writer.WriteEndArray();

            writer.WriteStartArray("openings");
            foreach (var opening in layout.Openings.OrderBy(opening => opening.Id, StringComparer.Ordinal))
            {
                writer.WriteStartObject();
                writer.WriteString("id", opening.Id);
                writer.WriteString("roomId", opening.RoomId);
                writer.WriteString("wallSide", WallSideToken(opening.WallSide));
                writer.WriteNumber("alongStart", opening.AlongStart);
                writer.WriteNumber("alongEnd", opening.AlongEnd);
                writer.WriteString("kind", OpeningKindToken(opening.Kind));
                writer.WriteString("connects", layout.RoomByNodeId(opening.ConnectsNodeId)?.Id ?? "exterior");
                if (opening.SillHeight is { } sill) writer.WriteNumber("sillHeight", sill);
                if (opening.HeadHeight is { } head) writer.WriteNumber("headHeight", head);
                WriteNullable(writer, "notes", opening.Notes);
                writer.WriteEndObject();
            }
            writer.WriteEndArray();

            writer.WriteStartArray("anchors");
            foreach (var anchor in layout.Anchors.OrderBy(anchor => anchor.Id, StringComparer.Ordinal))
            {
                writer.WriteStartObject();
                writer.WriteString("id", anchor.Id);
                var room = layout.RoomByNodeId(anchor.OwnerNodeId);
                if (room is not null) writer.WriteString("roomId", room.Id);
                else writer.WriteString("ownerNodeId", anchor.OwnerNodeId);
                writer.WriteString("name", anchor.Name);
                writer.WriteString("kind", AnchorKindToken(anchor.Kind));
                writer.WriteNumber("x", anchor.X);
                writer.WriteNumber("y", anchor.Y);
                if (anchor.Facing is { } facing) writer.WriteString("facing", SpatialViewResolver.FacingToken(facing));
                if (anchor.Width is { } width) writer.WriteNumber("width", width);
                if (anchor.Depth is { } depth) writer.WriteNumber("depth", depth);
                WriteNullable(writer, "notes", anchor.Notes);
                writer.WriteEndObject();
            }
            writer.WriteEndArray();

            writer.WriteStartArray("vantages");
            foreach (var vantage in layout.Vantages.OrderBy(vantage => vantage.SortOrder ?? int.MaxValue)
                         .ThenBy(vantage => vantage.Id, StringComparer.Ordinal))
            {
                writer.WriteStartObject();
                writer.WriteString("id", vantage.Id);
                writer.WriteString("name", vantage.Name);
                var room = layout.RoomByNodeId(vantage.LocationNodeId);
                if (room is not null) writer.WriteString("location", room.Id);
                else writer.WriteString("locationNodeId", vantage.LocationNodeId);
                writer.WriteStartObject("camera");
                writer.WriteString("anchorId", vantage.AnchorId);
                writer.WriteString("facing", SpatialViewResolver.FacingToken(vantage.Facing));
                if (vantage.HalfAngleDeg is { } halfAngle) writer.WriteNumber("halfAngleDeg", halfAngle);
                writer.WriteEndObject();
                WriteFrameList(writer, "inFrame", vantage.InFrameAnchorIds, vantage.InFrameNotes ?? []);
                WriteFrameList(writer, "behindCamera", vantage.BehindCameraAnchorIds, vantage.BehindCameraNotes ?? []);
                WriteFrameList(writer, "offFrame", vantage.OffFrameAnchorIds, vantage.OffFrameNotes ?? []);
                WriteNullable(writer, "viewContext", vantage.ViewContext);
                WriteNullable(writer, "imagePrompt", vantage.ImagePrompt);
                writer.WriteBoolean("isPrimary", vantage.IsPrimary);
                writer.WriteBoolean("provisional", vantage.Provisional);
                if (vantage.SortOrder is { } sortOrder) writer.WriteNumber("sortOrder", sortOrder);
                writer.WriteEndObject();
            }
            writer.WriteEndArray();

            if (layout.ExteriorZones.Count > 0)
            {
                writer.WriteStartArray("exteriorZones");
                foreach (var zone in layout.ExteriorZones.OrderBy(zone => zone.Id, StringComparer.Ordinal))
                {
                    writer.WriteStartObject();
                    writer.WriteString("id", zone.Id);
                    writer.WriteString("name", zone.Name);
                    WriteNullable(writer, "kind", zone.Kind);
                    if (!string.IsNullOrWhiteSpace(zone.BoundsJson)) writer.WriteString("bounds", zone.BoundsJson);
                    WriteNullable(writer, "notes", zone.Notes);
                    writer.WriteEndObject();
                }
                writer.WriteEndArray();
            }

            if (layout.Paths.Count > 0)
            {
                writer.WriteStartArray("paths");
                foreach (var path in layout.Paths.OrderBy(path => path.Id, StringComparer.Ordinal))
                {
                    writer.WriteStartObject();
                    writer.WriteString("id", path.Id);
                    writer.WriteString("name", path.Name);
                    WriteNullable(writer, "fromZoneId", path.FromZoneId);
                    WriteNullable(writer, "toNodeId", path.ToNodeId);
                    WriteNullable(writer, "notes", path.Notes);
                    writer.WriteStartArray("stops");
                    foreach (var stop in layout.PathStops
                                 .Where(stop => string.Equals(stop.PathId, path.Id, StringComparison.Ordinal))
                                 .OrderBy(stop => stop.SortOrder))
                    {
                        writer.WriteStartObject();
                        writer.WriteString("id", stop.Id);
                        WriteNullable(writer, "vantageId", stop.VantageId);
                        WriteNullable(writer, "notes", stop.Notes);
                        writer.WriteEndObject();
                    }
                    writer.WriteEndArray();
                    writer.WriteEndObject();
                }
                writer.WriteEndArray();
            }

            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    // ── Small helpers ──────────────────────────────────────────────────────────────────────────────────────────────

    private sealed record FrameList(IReadOnlyList<string> Ids, IReadOnlyList<string> Notes);

    private static SpatialSheetParseResult Failure(string error)
        => new(null, [error]);

    private static T Fail<T>(List<string> errors, string message)
    {
        errors.Add(message);
        return default!;
    }

    private static JsonElement? FindById(JsonElement root, string arrayName, string id)
    {
        if (!root.TryGetProperty(arrayName, out var array) || array.ValueKind != JsonValueKind.Array) return null;
        foreach (var element in array.EnumerateArray())
        {
            if (string.Equals(Str(element, "id"), id, StringComparison.Ordinal)) return element;
        }
        return null;
    }

    private static string? Str(JsonElement element, string property)
    {
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(property, out var value)) return null;
        return value.ValueKind == JsonValueKind.String ? value.GetString() : null;
    }

    private static string? Str(JsonElement element, string objectProperty, string property)
    {
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(objectProperty, out var inner)) return null;
        return Str(inner, property);
    }

    private static string? RequiredStr(JsonElement element, string property, List<string> errors)
    {
        var value = Str(element, property);
        if (string.IsNullOrWhiteSpace(value))
        {
            errors.Add($"the sheet is missing required '{property}'.");
            return null;
        }
        return value;
    }

    private static double? OptionalDouble(JsonElement element, string property)
    {
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(property, out var value)) return null;
        return value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out var number) ? number : null;
    }

    private static double? RequiredDouble(JsonElement element, string property, string context, List<string> errors)
    {
        var value = OptionalDouble(element, property);
        if (value is null) errors.Add($"{context} is missing required numeric '{property}'.");
        return value;
    }

    private static int? Int(JsonElement element, string property)
    {
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(property, out var value)) return null;
        return value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number) ? number : null;
    }

    private static bool Bool(JsonElement element, string property)
        => element.ValueKind == JsonValueKind.Object
           && element.TryGetProperty(property, out var value)
           && value.ValueKind == JsonValueKind.True;

    private static bool ParseWallSide(string? token, out SpatialWallSide side)
    {
        side = default;
        if (string.IsNullOrWhiteSpace(token)) return false;
        return Enum.TryParse(token.Trim(), ignoreCase: true, out side);
    }

    private static bool ParseOpeningKind(string? token, out SpatialOpeningKind kind)
    {
        kind = default;
        if (string.IsNullOrWhiteSpace(token)) return false;
        var normalized = token.Trim().Replace("-", string.Empty, StringComparison.Ordinal);
        if (string.Equals(normalized, "sliding", StringComparison.OrdinalIgnoreCase))
        {
            kind = SpatialOpeningKind.SlidingDoor;
            return true;
        }
        return Enum.TryParse(normalized, ignoreCase: true, out kind);
    }

    private static bool ParseAnchorKind(string? token, out SpatialAnchorKind kind)
    {
        kind = default;
        if (string.IsNullOrWhiteSpace(token)) return false;
        var normalized = token.Trim().Replace("-", string.Empty, StringComparison.Ordinal).Replace("_", string.Empty, StringComparison.Ordinal);
        return Enum.TryParse(normalized, ignoreCase: true, out kind);
    }

    private static SpatialFacing? OptionalFacing(JsonElement element, List<string> errors, string context)
    {
        var token = Str(element, "facing");
        if (string.IsNullOrWhiteSpace(token)) return null;
        if (SpatialViewResolver.ParseFacing(token, out var facing)) return facing;
        errors.Add($"{context} has an unknown facing '{token}'; expected +x, -x, +y or -y.");
        return null;
    }

    private static string WallSideToken(SpatialWallSide side) => side switch
    {
        SpatialWallSide.Back => "back",
        SpatialWallSide.Front => "front",
        SpatialWallSide.Outer => "outer",
        SpatialWallSide.Inner => "inner",
        _ => throw new ArgumentOutOfRangeException(nameof(side), side, "Unknown wall side.")
    };

    private static string OpeningKindToken(SpatialOpeningKind kind) => kind switch
    {
        SpatialOpeningKind.Door => "door",
        SpatialOpeningKind.Window => "window",
        SpatialOpeningKind.Archway => "archway",
        SpatialOpeningKind.SlidingDoor => "slidingDoor",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown opening kind.")
    };

    private static string AnchorKindToken(SpatialAnchorKind kind) => kind switch
    {
        SpatialAnchorKind.Furniture => "furniture",
        SpatialAnchorKind.Fixture => "fixture",
        SpatialAnchorKind.StandingPoint => "standingPoint",
        SpatialAnchorKind.ExteriorFeature => "exteriorFeature",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown anchor kind.")
    };

    private static void WriteNullable(Utf8JsonWriter writer, string property, string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) writer.WriteNull(property);
        else writer.WriteString(property, value);
    }

    private static void WriteFrameList(Utf8JsonWriter writer, string property, IReadOnlyList<string> ids, IReadOnlyList<string> notes)
    {
        writer.WriteStartObject(property);
        writer.WriteStartArray("anchorIds");
        foreach (var id in ids) writer.WriteStringValue(id);
        writer.WriteEndArray();
        writer.WriteStartArray("notes");
        foreach (var note in notes) writer.WriteStringValue(note);
        writer.WriteEndArray();
        writer.WriteEndObject();
    }

    private static string? JoinNotes(string? position, string? notes, bool estimated)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(position)) parts.Add(position.Trim());
        if (!string.IsNullOrWhiteSpace(notes)) parts.Add(notes.Trim());
        if (estimated) parts.Add("migrated from v1 prose; position estimated.");
        return parts.Count == 0 ? null : string.Join(" ", parts);
    }

    private static string Format(double value) => value.ToString("0.####", CultureInfo.InvariantCulture);
}
