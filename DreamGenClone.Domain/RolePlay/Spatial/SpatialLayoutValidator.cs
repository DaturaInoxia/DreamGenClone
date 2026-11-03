namespace DreamGenClone.Domain.RolePlay.Spatial;

/// <summary>
/// The single validation decision path the sheet, the importer and the prose surfaces share (B-169 plan §1,
/// data-model §5). Rules 1–8 produce named errors; a vantage whose authored frame entry cannot resolve is a named
/// warning (Partial), not a hard failure, because the row still renders with the facts it has.
/// </summary>
public static class SpatialLayoutValidator
{
    /// <summary>Boundary comparison tolerance in the normalized plan frame.</summary>
    private const double BoundaryTolerance = 0.02;

    /// <param name="layout">The sheet or runtime layout under validation.</param>
    /// <param name="nodeExists">Whether a B-168 <c>SceneAssets</c> node exists; the DB command passes raw SQL here.</param>
    /// <param name="databaseLayout">Optional persisted layout for drift reporting; null skips the comparison.</param>
    public static SpatialLayoutValidationResult Validate(
        SpatialLayout layout,
        Func<string, bool> nodeExists,
        SpatialLayout? databaseLayout = null)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(nodeExists);

        var errors = new List<SpatialLayoutIssue>();
        var warnings = new List<SpatialLayoutIssue>();
        var drift = new List<string>();

        void Error(string code, string message) => errors.Add(new SpatialLayoutIssue(code, message));
        void Warning(string code, string message) => warnings.Add(new SpatialLayoutIssue(code, message));

        // ── Rule 1: every referenced node exists ─────────────────────────────────────────────────────────────────
        if (!string.IsNullOrWhiteSpace(layout.Plan.WorldNodeId) && !nodeExists(layout.Plan.WorldNodeId))
        {
            Error("unknown-node", $"plan '{layout.Plan.Id}' references world node '{layout.Plan.WorldNodeId}', which does not exist.");
        }

        foreach (var room in layout.Rooms)
        {
            if (!nodeExists(room.LocationNodeId))
            {
                Error("unknown-node", $"room '{room.Id}' references location node '{room.LocationNodeId}', which does not exist.");
            }
        }

        foreach (var anchor in layout.Anchors)
        {
            if (!nodeExists(anchor.OwnerNodeId))
            {
                Error("unknown-node", $"anchor '{anchor.Id}' references owner node '{anchor.OwnerNodeId}', which does not exist.");
            }
        }

        foreach (var opening in layout.Openings)
        {
            if (!string.IsNullOrWhiteSpace(opening.ConnectsNodeId) && !nodeExists(opening.ConnectsNodeId))
            {
                Error("unknown-node", $"opening '{opening.Id}' connects node '{opening.ConnectsNodeId}', which does not exist.");
            }
        }

        foreach (var vantage in layout.Vantages)
        {
            if (!nodeExists(vantage.LocationNodeId))
            {
                Error("unknown-node", $"vantage '{vantage.Id}' is attached to location node '{vantage.LocationNodeId}', which does not exist.");
            }
        }

        // ── Rule 2: an opening connects the exterior or a room sharing that boundary ─────────────────────────────
        foreach (var opening in layout.Openings)
        {
            var room = layout.RoomById(opening.RoomId);
            if (room is null)
            {
                Error("opening-room", $"opening '{opening.Id}' names room '{opening.RoomId}', which is not in the plan.");
                continue;
            }

            if (string.IsNullOrWhiteSpace(opening.ConnectsNodeId)) continue;

            var connected = layout.RoomByNodeId(opening.ConnectsNodeId);
            if (connected is null)
            {
                if (nodeExists(opening.ConnectsNodeId))
                {
                    Error("opening-no-room",
                        $"opening '{opening.Id}' connects node '{opening.ConnectsNodeId}', but that node has no room in this plan; "
                        + "an opening's other side must be a room or the exterior.");
                }
                continue;
            }

            if (!SharesBoundary(room, connected, opening.WallSide))
            {
                Error("opening-boundary",
                    $"opening '{opening.Id}' on {room.Name}'s {opening.WallSide} wall claims to connect {connected.Name}, "
                    + "but the two rooms do not share that boundary.");
            }
        }

        // ── Rule 3: the camera anchor is owned by the vantage's room ─────────────────────────────────────────────
        foreach (var vantage in layout.Vantages)
        {
            var room = layout.RoomByNodeId(vantage.LocationNodeId);
            if (room is null)
            {
                // The site/path vantage is provisional until the phase-6 site plan gives it a room. It is imported and
                // visible, but it has no geometry to check.
                if (vantage.Provisional)
                {
                    Warning("provisional-vantage",
                        $"vantage '{vantage.Id}' has no room for node '{vantage.LocationNodeId}' and is provisional; "
                        + "its geometry is not checked until the world-level plan lands.");
                }
                else
                {
                    Error("vantage-no-room",
                        $"vantage '{vantage.Id}' is attached to node '{vantage.LocationNodeId}', which has no room in this plan.");
                }
                continue;
            }

            var camera = layout.AnchorById(vantage.AnchorId);
            if (camera is null)
            {
                Error("vantage-camera", $"vantage '{vantage.Id}' names camera anchor '{vantage.AnchorId}', which is not in the plan.");
            }
            else if (!string.Equals(camera.OwnerNodeId, vantage.LocationNodeId, StringComparison.Ordinal))
            {
                Error("vantage-camera-owner",
                    $"vantage '{vantage.Id}' is in {room.Name}, but its camera anchor '{camera.Id}' is owned by node "
                    + $"'{camera.OwnerNodeId}', not '{vantage.LocationNodeId}'.");
            }
        }

        // ── Rule 4: every authored in-frame anchor resolves from the camera ──────────────────────────────────────
        foreach (var vantage in layout.Vantages)
        {
            var room = layout.RoomByNodeId(vantage.LocationNodeId);
            var camera = layout.AnchorById(vantage.AnchorId);
            if (room is null || camera is null) continue; // rules 2–3 already said so by name

            var resolution = SpatialViewResolver.Resolve(layout, new SpatialViewRequest(
                room.Id,
                camera.Id,
                vantage.Facing,
                vantage.HalfAngleDeg,
                ExpectedInFrameAnchorIds: vantage.InFrameAnchorIds));

            if (resolution.Status == ViewResolutionStatus.Partial)
            {
                Warning("vantage-partial", $"vantage '{vantage.Id}': {resolution.Reason}");
            }
            else if (resolution.Status == ViewResolutionStatus.Impossible)
            {
                Error("vantage-impossible", $"vantage '{vantage.Id}': {resolution.Reason}");
            }
        }

        // ── Rules 5–7: prose must not name what the geometry excludes ────────────────────────────────────────────
        foreach (var vantage in layout.Vantages)
        {
            var vantageRoom = layout.RoomByNodeId(vantage.LocationNodeId);
            var excludedIds = vantage.BehindCameraAnchorIds.Concat(vantage.OffFrameAnchorIds).ToList();

            foreach (var excludedId in excludedIds)
            {
                var anchor = layout.AnchorById(excludedId);
                if (anchor is null)
                {
                    Warning("unknown-frame-anchor",
                        $"vantage '{vantage.Id}' lists frame anchor '{excludedId}', which is not in the plan.");
                    continue;
                }

                // The camera anchor itself is the viewer; its name is allowed ("camera at the side door").
                if (string.Equals(anchor.Id, vantage.AnchorId, StringComparison.Ordinal)) continue;

                var names = new List<string> { anchor.Name };
                var anchorRoom = layout.RoomByNodeId(anchor.OwnerNodeId);
                var roomIsPartlyInFrame = anchorRoom is not null
                    && vantage.InFrameAnchorIds.Any(id =>
                        string.Equals(layout.AnchorById(id)?.OwnerNodeId, anchorRoom.LocationNodeId, StringComparison.Ordinal));
                if (anchorRoom is not null
                    && !string.Equals(anchorRoom.Id, vantageRoom?.Id, StringComparison.Ordinal)
                    && !roomIsPartlyInFrame)
                {
                    // A room with an in-frame anchor may be named ("the living room front wall" when the TV through the
                    // opening is visible); the specific off-frame anchors in it are still checked by name above.
                    names.Add(anchorRoom.Name);
                }

                if (VantageProseRules.OffFrameNamesIn(vantage.ImagePrompt, names) is { Count: > 0 } hits)
                {
                    Error("off-frame-name",
                        $"vantage '{vantage.Id}' names off-frame {string.Join(", ", hits.Select(hit => $"'{hit}'"))} "
                        + "in its imagePrompt, where only in-frame content may appear.");
                }
            }

            if (VantageProseRules.CompassTermsIn(vantage.ImagePrompt) is { Count: > 0 } imageCompass)
            {
                Error("compass-term",
                    $"vantage '{vantage.Id}' imagePrompt contains compass term(s) {string.Join(", ", imageCompass)}; "
                    + "the view is relative to the camera, never to a bearing.");
            }

            if (VantageProseRules.CompassTermsIn(vantage.ViewContext) is { Count: > 0 } contextCompass)
            {
                Error("compass-term",
                    $"vantage '{vantage.Id}' viewContext contains compass term(s) {string.Join(", ", contextCompass)}; "
                    + "RP prose stays in the camera's relative frame.");
            }

            if (VantageProseRules.PeopleTermsIn(vantage.ImagePrompt) is { Count: > 0 } people)
            {
                Error("people-term",
                    $"vantage '{vantage.Id}' imagePrompt contains people/observer term(s) {string.Join(", ", people)}; "
                    + "a vantage image is a picture of a place.");
            }
        }

        // ── Rule 8: at most one primary vantage per location node ────────────────────────────────────────────────
        foreach (var group in layout.Vantages.GroupBy(vantage => vantage.LocationNodeId, StringComparer.Ordinal))
        {
            var primary = group.Where(vantage => vantage.IsPrimary).Select(vantage => vantage.Id).ToList();
            if (primary.Count > 1)
            {
                Error("multiple-primary",
                    $"location node '{group.Key}' has {primary.Count} primary vantages ({string.Join(", ", primary)}); "
                    + "at most one is allowed.");
            }
        }

        // ── Drift: the DB and the sheet are reported, never silently reconciled ──────────────────────────────────
        if (databaseLayout is not null)
        {
            CollectDrift(layout, databaseLayout, drift);
        }

        return new SpatialLayoutValidationResult(errors, warnings, drift);
    }

    /// <summary>
    /// Whether two rooms share the wall an opening sits on. A door in the bedroom's front wall can only connect the
    /// room on the other side of that x = x1 plane, and their along-wall extents must overlap.
    /// </summary>
    public static bool SharesBoundary(SpatialRoom room, SpatialRoom connected, SpatialWallSide side)
    {
        var xOverlap = Math.Min(room.X1, connected.X1) - Math.Max(room.X0, connected.X0);
        var yOverlap = Math.Min(room.Y1, connected.Y1) - Math.Max(room.Y0, connected.Y0);
        return side switch
        {
            SpatialWallSide.Back => Math.Abs(connected.X1 - room.X0) <= BoundaryTolerance && yOverlap > 0,
            SpatialWallSide.Front => Math.Abs(connected.X0 - room.X1) <= BoundaryTolerance && yOverlap > 0,
            SpatialWallSide.Outer => Math.Abs(connected.Y1 - room.Y0) <= BoundaryTolerance && xOverlap > 0,
            SpatialWallSide.Inner => Math.Abs(connected.Y0 - room.Y1) <= BoundaryTolerance && xOverlap > 0,
            _ => false
        };
    }

    private static void CollectDrift(SpatialLayout sheet, SpatialLayout database, List<string> drift)
    {
        void Compare<T>(string kind, string id, T sheetValue, T databaseValue)
        {
            if (!EqualityComparer<T>.Default.Equals(sheetValue, databaseValue))
            {
                drift.Add($"{kind} '{id}' differs: sheet={Format(sheetValue)}, db={Format(databaseValue)}");
            }
        }

        static string Format<T>(T value) => value switch
        {
            null => "(null)",
            string text => $"\"{text}\"",
            IReadOnlyList<string> list => $"[{string.Join(", ", list)}]",
            _ => value.ToString() ?? "(null)"
        };

        void CompareList(string kind, string id, IReadOnlyList<string> sheetValue, IReadOnlyList<string> databaseValue)
        {
            if (!sheetValue.SequenceEqual(databaseValue, StringComparer.Ordinal))
            {
                drift.Add($"{kind} '{id}' differs: sheet={Format(sheetValue)}, db={Format(databaseValue)}");
            }
        }

        Compare("plan units", sheet.Plan.Id, sheet.Plan.Units, database.Plan.Units);

        var dbRooms = database.Rooms.ToDictionary(room => room.Id, StringComparer.Ordinal);
        foreach (var room in sheet.Rooms)
        {
            if (!dbRooms.TryGetValue(room.Id, out var dbRoom))
            {
                drift.Add($"room '{room.Id}' exists in the sheet but not in the database.");
                continue;
            }

            Compare("room name", room.Id, room.Name, dbRoom.Name);
            Compare("room bounds", room.Id,
                (room.X0, room.Y0, room.X1, room.Y1),
                (dbRoom.X0, dbRoom.Y0, dbRoom.X1, dbRoom.Y1));
        }

        foreach (var room in database.Rooms.Where(room => sheet.Rooms.All(candidate => !string.Equals(candidate.Id, room.Id, StringComparison.Ordinal))))
        {
            drift.Add($"room '{room.Id}' exists in the database but not in the sheet.");
        }

        var dbAnchors = database.Anchors.ToDictionary(anchor => anchor.Id, StringComparer.Ordinal);
        foreach (var anchor in sheet.Anchors)
        {
            if (!dbAnchors.TryGetValue(anchor.Id, out var dbAnchor))
            {
                drift.Add($"anchor '{anchor.Id}' exists in the sheet but not in the database.");
                continue;
            }

            Compare("anchor name", anchor.Id, anchor.Name, dbAnchor.Name);
            Compare("anchor position", anchor.Id, (anchor.X, anchor.Y), (dbAnchor.X, dbAnchor.Y));
        }

        var dbVantages = database.Vantages.ToDictionary(vantage => vantage.Id, StringComparer.Ordinal);
        foreach (var vantage in sheet.Vantages)
        {
            if (!dbVantages.TryGetValue(vantage.Id, out var dbVantage))
            {
                drift.Add($"vantage '{vantage.Id}' exists in the sheet but not in the database.");
                continue;
            }

            Compare("vantage name", vantage.Id, vantage.Name, dbVantage.Name);
            CompareList("vantage inFrame", vantage.Id, vantage.InFrameAnchorIds, dbVantage.InFrameAnchorIds);
            Compare("vantage viewContext", vantage.Id, vantage.ViewContext, dbVantage.ViewContext);
            Compare("vantage imagePrompt", vantage.Id, vantage.ImagePrompt, dbVantage.ImagePrompt);
        }
    }
}
