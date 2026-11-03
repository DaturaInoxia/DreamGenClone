using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Spatial;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.DbQuery;

/// <summary>
/// B-169 authoring commands: <c>validate-layout &lt;sheet.json&gt;</c> and <c>import-layout &lt;sheet.json&gt;</c>.
/// DbQuery references Domain only, so the parser and validator are the Domain implementations and the SQL is raw —
/// the runtime editor is the Web service over the Infrastructure repository, not this command.
/// </summary>
public static class SpatialLayoutCommands
{
    public static async Task<int> ValidateAsync(SqliteConnection connection, string sheetPath)
    {
        var (layout, parseErrors) = ReadSheet(sheetPath);
        if (layout is null)
        {
            foreach (var error in parseErrors) Console.Error.WriteLine("ERROR [sheet] " + error);
            return 3;
        }

        var existing = await ReadDatabaseLayoutAsync(connection, layout.Plan.Id);
        var result = SpatialLayoutValidator.Validate(layout, NodeExists(connection), existing);

        foreach (var line in result.Describe().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries))
        {
            Console.WriteLine(line);
        }

        Console.WriteLine(
            $"layout '{layout.Plan.Id}': {layout.Rooms.Count} rooms, {layout.Openings.Count} openings, "
            + $"{layout.Anchors.Count} anchors, {layout.Vantages.Count} vantages, {layout.Paths.Count} paths; "
            + $"{(result.IsValid ? "VALID" : "INVALID")}." );
        return result.IsValid ? 0 : 3;
    }

    public static async Task<int> ImportAsync(SqliteConnection connection, string sheetPath)
    {
        var (layout, parseErrors) = ReadSheet(sheetPath);
        if (layout is null)
        {
            foreach (var error in parseErrors) Console.Error.WriteLine("ERROR [sheet] " + error);
            return 3;
        }

        var existing = await ReadDatabaseLayoutAsync(connection, layout.Plan.Id);
        var validation = SpatialLayoutValidator.Validate(layout, NodeExists(connection), existing);
        if (!validation.IsValid)
        {
            foreach (var line in validation.Describe().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries))
            {
                Console.Error.WriteLine(line);
            }
            Console.Error.WriteLine("import refused: fix the named errors first; nothing was written.");
            return 3;
        }

        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync();
        await EnsureSchemaAsync(connection, transaction);
        await UpsertPlanAsync(connection, transaction, layout.Plan);
        foreach (var room in layout.Rooms) await UpsertRoomAsync(connection, transaction, room);
        foreach (var opening in layout.Openings) await UpsertOpeningAsync(connection, transaction, opening);
        foreach (var anchor in layout.Anchors) await UpsertAnchorAsync(connection, transaction, anchor);

        var preserved = new List<string>();
        foreach (var vantage in layout.Vantages)
        {
            if (await ExistingProseDiffersAsync(connection, transaction, vantage))
            {
                preserved.Add(vantage.Id);
            }
            await UpsertVantageAsync(connection, transaction, vantage);
        }

        foreach (var zone in layout.ExteriorZones) await UpsertZoneAsync(connection, transaction, zone);
        foreach (var path in layout.Paths) await UpsertPathAsync(connection, transaction, path);
        foreach (var stop in layout.PathStops) await UpsertPathStopAsync(connection, transaction, stop);

        await transaction.CommitAsync();

        var version = await ReadPlanVersionAsync(connection, layout.Plan.Id);
        Console.WriteLine(
            $"imported '{layout.Plan.Id}' version {version}: {layout.Rooms.Count} rooms, {layout.Openings.Count} openings, "
            + $"{layout.Anchors.Count} anchors, {layout.Vantages.Count} vantages, {layout.Paths.Count} paths.");
        if (preserved.Count > 0)
        {
            Console.WriteLine(
                "prose preserved (the sheet's text differs from the operator's authored row; drift was reported, not "
                + "overwritten): " + string.Join(", ", preserved));
        }

        foreach (var warning in validation.Warnings)
        {
            Console.WriteLine($"WARN  [{warning.Code}] {warning.Message}");
        }

        return 0;
    }

    private static (SpatialLayout? Layout, IReadOnlyList<string> Errors) ReadSheet(string sheetPath)
    {
        if (!File.Exists(sheetPath))
        {
            return (null, [$"sheet file was not found: {sheetPath}"]);
        }

        var result = SpatialLayoutSheet.Parse(File.ReadAllText(sheetPath));
        return (result.Layout, result.Errors);
    }

    private static Func<string, bool> NodeExists(SqliteConnection connection)
        => nodeId =>
        {
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM SceneAssets WHERE Id = $id;";
            command.Parameters.AddWithValue("$id", nodeId);
            return Convert.ToInt32(command.ExecuteScalar()) > 0;
        };

    private static async Task<SpatialLayout?> ReadDatabaseLayoutAsync(SqliteConnection connection, string planId)
    {
        if (!await TableExistsAsync(connection, "SpatialPlans")) return null;

        SpatialPlan? plan = null;
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT Id, WorldNodeId, Name, Units, ScaleMetersPerUnit, Version FROM SpatialPlans WHERE Id = $id;";
            command.Parameters.AddWithValue("$id", planId);
            await using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                plan = new SpatialPlan(
                    reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3),
                    reader.IsDBNull(4) ? null : reader.GetDouble(4), reader.GetInt32(5));
            }
        }

        if (plan is null) return null;

        var rooms = new List<SpatialRoom>();
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT Id, PlanId, LocationNodeId, Name, X0, Y0, X1, Y1, Notes FROM SpatialRooms WHERE PlanId = $plan ORDER BY X0, Y0;";
            command.Parameters.AddWithValue("$plan", planId);
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                rooms.Add(new SpatialRoom(
                    reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3),
                    reader.GetDouble(4), reader.GetDouble(5), reader.GetDouble(6), reader.GetDouble(7),
                    reader.IsDBNull(8) ? null : reader.GetString(8)));
            }
        }

        var openings = new List<SpatialOpening>();
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT Id, PlanId, RoomId, WallSide, AlongStart, AlongEnd, Kind, ConnectsNodeId, SillHeight, HeadHeight, Notes FROM SpatialOpenings WHERE PlanId = $plan;";
            command.Parameters.AddWithValue("$plan", planId);
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                openings.Add(new SpatialOpening(
                    reader.GetString(0), reader.GetString(1), reader.GetString(2),
                    Enum.Parse<SpatialWallSide>(reader.GetString(3), ignoreCase: true),
                    reader.GetDouble(4), reader.GetDouble(5),
                    Enum.Parse<SpatialOpeningKind>(reader.GetString(6), ignoreCase: true),
                    reader.IsDBNull(7) ? null : reader.GetString(7),
                    reader.IsDBNull(8) ? null : reader.GetDouble(8),
                    reader.IsDBNull(9) ? null : reader.GetDouble(9),
                    reader.IsDBNull(10) ? null : reader.GetString(10)));
            }
        }

        var anchors = new List<SpatialAnchor>();
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT Id, PlanId, OwnerNodeId, Name, Kind, X, Y, Facing, Width, Depth, Notes FROM SpatialAnchors WHERE PlanId = $plan;";
            command.Parameters.AddWithValue("$plan", planId);
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                anchors.Add(new SpatialAnchor(
                    reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3),
                    Enum.Parse<SpatialAnchorKind>(reader.GetString(4), ignoreCase: true),
                    reader.GetDouble(5), reader.GetDouble(6),
                    reader.IsDBNull(7) ? null : Enum.Parse<SpatialFacing>(reader.GetString(7), ignoreCase: true),
                    reader.IsDBNull(8) ? null : reader.GetDouble(8),
                    reader.IsDBNull(9) ? null : reader.GetDouble(9),
                    reader.IsDBNull(10) ? null : reader.GetString(10)));
            }
        }

        var vantages = new List<SpatialVantage>();
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                SELECT Id, PlanId, LocationNodeId, Name, AnchorId, Facing, HalfAngleDeg,
                       InFrameJson, BehindCameraJson, OffFrameJson, ViewContext, ImagePrompt,
                       IsPrimary, Provisional, SortOrder
                FROM SpatialVantages WHERE PlanId = $plan;
                """;
            command.Parameters.AddWithValue("$plan", planId);
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                vantages.Add(new SpatialVantage(
                    reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetString(4),
                    Enum.Parse<SpatialFacing>(reader.GetString(5), ignoreCase: true),
                    reader.IsDBNull(6) ? null : reader.GetDouble(6),
                    ReadStringList(reader.GetString(7)),
                    ReadStringList(reader.GetString(8)),
                    ReadStringList(reader.GetString(9)),
                    reader.IsDBNull(10) ? null : reader.GetString(10),
                    reader.IsDBNull(11) ? null : reader.GetString(11),
                    reader.GetInt32(12) != 0,
                    reader.GetInt32(13) != 0,
                    reader.IsDBNull(14) ? null : reader.GetInt32(14)));
            }
        }

        return new SpatialLayout(plan, rooms, openings, anchors, vantages, [], [], []);
    }

    private static IReadOnlyList<string> ReadStringList(string? json)
        => string.IsNullOrWhiteSpace(json) ? [] : JsonSerializer.Deserialize<List<string>>(json) ?? [];

    private static async Task<bool> TableExistsAsync(SqliteConnection connection, string table)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = $name;";
        command.Parameters.AddWithValue("$name", table);
        return Convert.ToInt32(await command.ExecuteScalarAsync()) > 0;
    }

    /// <summary>The schema DDL. Kept in step with <c>SpatialRepository.SchemaSql</c>; the repository is the runtime owner.</summary>
    private const string SchemaSql = """
        CREATE TABLE IF NOT EXISTS SpatialPlans (
            Id TEXT PRIMARY KEY, WorldNodeId TEXT NOT NULL, Name TEXT NOT NULL,
            Units TEXT NOT NULL DEFAULT 'normalized', ScaleMetersPerUnit REAL NULL,
            Version INTEGER NOT NULL DEFAULT 1, CreatedUtc TEXT NOT NULL, UpdatedUtc TEXT NOT NULL);
        CREATE TABLE IF NOT EXISTS SpatialRooms (
            Id TEXT PRIMARY KEY, PlanId TEXT NOT NULL, LocationNodeId TEXT NOT NULL, Name TEXT NOT NULL,
            X0 REAL NOT NULL, Y0 REAL NOT NULL, X1 REAL NOT NULL, Y1 REAL NOT NULL, Notes TEXT NULL);
        CREATE UNIQUE INDEX IF NOT EXISTS UX_SpatialRooms_LocationNode ON SpatialRooms (LocationNodeId);
        CREATE INDEX IF NOT EXISTS IX_SpatialRooms_Plan ON SpatialRooms (PlanId);
        CREATE TABLE IF NOT EXISTS SpatialOpenings (
            Id TEXT PRIMARY KEY, PlanId TEXT NOT NULL, RoomId TEXT NOT NULL, WallSide TEXT NOT NULL,
            AlongStart REAL NOT NULL, AlongEnd REAL NOT NULL, Kind TEXT NOT NULL, ConnectsNodeId TEXT NULL,
            SillHeight REAL NULL, HeadHeight REAL NULL, Notes TEXT NULL);
        CREATE INDEX IF NOT EXISTS IX_SpatialOpenings_Room ON SpatialOpenings (RoomId);
        CREATE INDEX IF NOT EXISTS IX_SpatialOpenings_Connects ON SpatialOpenings (ConnectsNodeId);
        CREATE TABLE IF NOT EXISTS SpatialAnchors (
            Id TEXT PRIMARY KEY, PlanId TEXT NOT NULL, OwnerNodeId TEXT NOT NULL, Name TEXT NOT NULL,
            Kind TEXT NOT NULL, X REAL NOT NULL, Y REAL NOT NULL, Facing TEXT NULL,
            Width REAL NULL, Depth REAL NULL, Notes TEXT NULL);
        CREATE INDEX IF NOT EXISTS IX_SpatialAnchors_Owner ON SpatialAnchors (OwnerNodeId);
        CREATE TABLE IF NOT EXISTS SpatialVantages (
            Id TEXT PRIMARY KEY, PlanId TEXT NOT NULL, LocationNodeId TEXT NOT NULL, Name TEXT NOT NULL,
            AnchorId TEXT NOT NULL, Facing TEXT NOT NULL, HalfAngleDeg REAL NULL,
            InFrameJson TEXT NOT NULL DEFAULT '[]', BehindCameraJson TEXT NOT NULL DEFAULT '[]',
            OffFrameJson TEXT NOT NULL DEFAULT '[]', ViewContext TEXT NULL, ImagePrompt TEXT NULL,
            IsPrimary INTEGER NOT NULL DEFAULT 0, Provisional INTEGER NOT NULL DEFAULT 0,
            SortOrder INTEGER NULL, CreatedUtc TEXT NOT NULL, UpdatedUtc TEXT NOT NULL);
        CREATE UNIQUE INDEX IF NOT EXISTS UX_SpatialVantages_NodeName ON SpatialVantages (LocationNodeId, Name);
        CREATE UNIQUE INDEX IF NOT EXISTS UX_SpatialVantages_Primary ON SpatialVantages (LocationNodeId) WHERE IsPrimary = 1;
        CREATE INDEX IF NOT EXISTS IX_SpatialVantages_Node ON SpatialVantages (LocationNodeId);
        CREATE TABLE IF NOT EXISTS SpatialExteriorZones (
            Id TEXT PRIMARY KEY, PlanId TEXT NOT NULL, Name TEXT NOT NULL,
            Kind TEXT NULL, BoundsJson TEXT NULL, Notes TEXT NULL);
        CREATE TABLE IF NOT EXISTS SpatialPaths (
            Id TEXT PRIMARY KEY, PlanId TEXT NOT NULL, Name TEXT NOT NULL,
            FromZoneId TEXT NULL, ToNodeId TEXT NULL, Notes TEXT NULL);
        CREATE TABLE IF NOT EXISTS SpatialPathStops (
            Id TEXT PRIMARY KEY, PathId TEXT NOT NULL, SortOrder INTEGER NOT NULL,
            VantageId TEXT NULL, Notes TEXT NULL);
        CREATE INDEX IF NOT EXISTS IX_SpatialPathStops_Path ON SpatialPathStops (PathId, SortOrder);
        CREATE TABLE IF NOT EXISTS ActorVantages (
            SessionId TEXT NOT NULL, CharacterId TEXT NOT NULL, LocationNodeId TEXT NOT NULL,
            VantageId TEXT NOT NULL, SetBy TEXT NOT NULL, SetUtc TEXT NOT NULL,
            PRIMARY KEY (SessionId, CharacterId));
        """;

    private static async Task EnsureSchemaAsync(SqliteConnection connection, SqliteTransaction transaction)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = SchemaSql;
        await command.ExecuteNonQueryAsync();
    }

    private static async Task UpsertPlanAsync(SqliteConnection connection, SqliteTransaction transaction, SpatialPlan plan)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO SpatialPlans (Id, WorldNodeId, Name, Units, ScaleMetersPerUnit, Version, CreatedUtc, UpdatedUtc)
            VALUES ($id, $world, $name, $units, $scale, $version, $now, $now)
            ON CONFLICT(Id) DO UPDATE SET
                WorldNodeId = excluded.WorldNodeId, Name = excluded.Name, Units = excluded.Units,
                ScaleMetersPerUnit = excluded.ScaleMetersPerUnit, Version = Version + 1, UpdatedUtc = excluded.UpdatedUtc;
            """;
        command.Parameters.AddWithValue("$id", plan.Id);
        command.Parameters.AddWithValue("$world", plan.WorldNodeId);
        command.Parameters.AddWithValue("$name", plan.Name);
        command.Parameters.AddWithValue("$units", plan.Units);
        command.Parameters.AddWithValue("$scale", (object?)plan.ScaleMetersPerUnit ?? DBNull.Value);
        command.Parameters.AddWithValue("$version", plan.Version <= 0 ? 1 : plan.Version);
        command.Parameters.AddWithValue("$now", Utc(DateTime.UtcNow));
        await command.ExecuteNonQueryAsync();
    }

    private static async Task UpsertRoomAsync(SqliteConnection connection, SqliteTransaction transaction, SpatialRoom room)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO SpatialRooms (Id, PlanId, LocationNodeId, Name, X0, Y0, X1, Y1, Notes)
            VALUES ($id, $plan, $node, $name, $x0, $y0, $x1, $y1, $notes)
            ON CONFLICT(Id) DO UPDATE SET
                PlanId = excluded.PlanId, LocationNodeId = excluded.LocationNodeId, Name = excluded.Name,
                X0 = excluded.X0, Y0 = excluded.Y0, X1 = excluded.X1, Y1 = excluded.Y1, Notes = excluded.Notes;
            """;
        command.Parameters.AddWithValue("$id", room.Id);
        command.Parameters.AddWithValue("$plan", room.PlanId);
        command.Parameters.AddWithValue("$node", room.LocationNodeId);
        command.Parameters.AddWithValue("$name", room.Name);
        command.Parameters.AddWithValue("$x0", room.X0);
        command.Parameters.AddWithValue("$y0", room.Y0);
        command.Parameters.AddWithValue("$x1", room.X1);
        command.Parameters.AddWithValue("$y1", room.Y1);
        command.Parameters.AddWithValue("$notes", (object?)room.Notes ?? DBNull.Value);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task UpsertOpeningAsync(SqliteConnection connection, SqliteTransaction transaction, SpatialOpening opening)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO SpatialOpenings (Id, PlanId, RoomId, WallSide, AlongStart, AlongEnd, Kind, ConnectsNodeId, SillHeight, HeadHeight, Notes)
            VALUES ($id, $plan, $room, $wall, $start, $end, $kind, $connects, $sill, $head, $notes)
            ON CONFLICT(Id) DO UPDATE SET
                PlanId = excluded.PlanId, RoomId = excluded.RoomId, WallSide = excluded.WallSide,
                AlongStart = excluded.AlongStart, AlongEnd = excluded.AlongEnd, Kind = excluded.Kind,
                ConnectsNodeId = excluded.ConnectsNodeId, SillHeight = excluded.SillHeight,
                HeadHeight = excluded.HeadHeight, Notes = excluded.Notes;
            """;
        command.Parameters.AddWithValue("$id", opening.Id);
        command.Parameters.AddWithValue("$plan", opening.PlanId);
        command.Parameters.AddWithValue("$room", opening.RoomId);
        command.Parameters.AddWithValue("$wall", opening.WallSide.ToString());
        command.Parameters.AddWithValue("$start", opening.AlongStart);
        command.Parameters.AddWithValue("$end", opening.AlongEnd);
        command.Parameters.AddWithValue("$kind", opening.Kind.ToString());
        command.Parameters.AddWithValue("$connects", (object?)opening.ConnectsNodeId ?? DBNull.Value);
        command.Parameters.AddWithValue("$sill", (object?)opening.SillHeight ?? DBNull.Value);
        command.Parameters.AddWithValue("$head", (object?)opening.HeadHeight ?? DBNull.Value);
        command.Parameters.AddWithValue("$notes", (object?)opening.Notes ?? DBNull.Value);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task UpsertAnchorAsync(SqliteConnection connection, SqliteTransaction transaction, SpatialAnchor anchor)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO SpatialAnchors (Id, PlanId, OwnerNodeId, Name, Kind, X, Y, Facing, Width, Depth, Notes)
            VALUES ($id, $plan, $owner, $name, $kind, $x, $y, $facing, $width, $depth, $notes)
            ON CONFLICT(Id) DO UPDATE SET
                PlanId = excluded.PlanId, OwnerNodeId = excluded.OwnerNodeId, Name = excluded.Name,
                Kind = excluded.Kind, X = excluded.X, Y = excluded.Y, Facing = excluded.Facing,
                Width = excluded.Width, Depth = excluded.Depth, Notes = excluded.Notes;
            """;
        command.Parameters.AddWithValue("$id", anchor.Id);
        command.Parameters.AddWithValue("$plan", anchor.PlanId);
        command.Parameters.AddWithValue("$owner", anchor.OwnerNodeId);
        command.Parameters.AddWithValue("$name", anchor.Name);
        command.Parameters.AddWithValue("$kind", anchor.Kind.ToString());
        command.Parameters.AddWithValue("$x", anchor.X);
        command.Parameters.AddWithValue("$y", anchor.Y);
        command.Parameters.AddWithValue("$facing", anchor.Facing is { } facing ? facing.ToString() : DBNull.Value);
        command.Parameters.AddWithValue("$width", (object?)anchor.Width ?? DBNull.Value);
        command.Parameters.AddWithValue("$depth", (object?)anchor.Depth ?? DBNull.Value);
        command.Parameters.AddWithValue("$notes", (object?)anchor.Notes ?? DBNull.Value);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task UpsertVantageAsync(SqliteConnection connection, SqliteTransaction transaction, SpatialVantage vantage)
    {
        if (vantage.IsPrimary)
        {
            await using var clear = connection.CreateCommand();
            clear.Transaction = transaction;
            clear.CommandText = "UPDATE SpatialVantages SET IsPrimary = 0, UpdatedUtc = $now WHERE LocationNodeId = $node AND Id <> $id;";
            clear.Parameters.AddWithValue("$node", vantage.LocationNodeId);
            clear.Parameters.AddWithValue("$id", vantage.Id);
            clear.Parameters.AddWithValue("$now", Utc(DateTime.UtcNow));
            await clear.ExecuteNonQueryAsync();
        }

        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO SpatialVantages (
                Id, PlanId, LocationNodeId, Name, AnchorId, Facing, HalfAngleDeg,
                InFrameJson, BehindCameraJson, OffFrameJson, ViewContext, ImagePrompt,
                IsPrimary, Provisional, SortOrder, CreatedUtc, UpdatedUtc)
            VALUES ($id, $plan, $node, $name, $anchor, $facing, $half,
                $inFrame, $behind, $offFrame, $viewContext, $imagePrompt,
                $primary, $provisional, $sort, $now, $now)
            ON CONFLICT(Id) DO UPDATE SET
                PlanId = excluded.PlanId, LocationNodeId = excluded.LocationNodeId, Name = excluded.Name,
                AnchorId = excluded.AnchorId, Facing = excluded.Facing, HalfAngleDeg = excluded.HalfAngleDeg,
                InFrameJson = excluded.InFrameJson, BehindCameraJson = excluded.BehindCameraJson,
                OffFrameJson = excluded.OffFrameJson,
                ViewContext = CASE WHEN SpatialVantages.ViewContext IS NULL OR trim(SpatialVantages.ViewContext) = ''
                    THEN excluded.ViewContext ELSE SpatialVantages.ViewContext END,
                ImagePrompt = CASE WHEN SpatialVantages.ImagePrompt IS NULL OR trim(SpatialVantages.ImagePrompt) = ''
                    THEN excluded.ImagePrompt ELSE SpatialVantages.ImagePrompt END,
                IsPrimary = excluded.IsPrimary, Provisional = excluded.Provisional,
                SortOrder = excluded.SortOrder, UpdatedUtc = excluded.UpdatedUtc;
            """;
        command.Parameters.AddWithValue("$id", vantage.Id);
        command.Parameters.AddWithValue("$plan", vantage.PlanId);
        command.Parameters.AddWithValue("$node", vantage.LocationNodeId);
        command.Parameters.AddWithValue("$name", vantage.Name);
        command.Parameters.AddWithValue("$anchor", vantage.AnchorId);
        command.Parameters.AddWithValue("$facing", vantage.Facing.ToString());
        command.Parameters.AddWithValue("$half", (object?)vantage.HalfAngleDeg ?? DBNull.Value);
        command.Parameters.AddWithValue("$inFrame", JsonSerializer.Serialize(vantage.InFrameAnchorIds));
        command.Parameters.AddWithValue("$behind", JsonSerializer.Serialize(vantage.BehindCameraAnchorIds));
        command.Parameters.AddWithValue("$offFrame", JsonSerializer.Serialize(vantage.OffFrameAnchorIds));
        command.Parameters.AddWithValue("$viewContext", (object?)vantage.ViewContext ?? DBNull.Value);
        command.Parameters.AddWithValue("$imagePrompt", (object?)vantage.ImagePrompt ?? DBNull.Value);
        command.Parameters.AddWithValue("$primary", vantage.IsPrimary ? 1 : 0);
        command.Parameters.AddWithValue("$provisional", vantage.Provisional ? 1 : 0);
        command.Parameters.AddWithValue("$sort", (object?)vantage.SortOrder ?? DBNull.Value);
        command.Parameters.AddWithValue("$now", Utc(DateTime.UtcNow));
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<bool> ExistingProseDiffersAsync(
        SqliteConnection connection, SqliteTransaction transaction, SpatialVantage vantage)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT ViewContext, ImagePrompt FROM SpatialVantages WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", vantage.Id);
        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) return false;

        var viewContext = reader.IsDBNull(0) ? null : reader.GetString(0);
        var imagePrompt = reader.IsDBNull(1) ? null : reader.GetString(1);
        return (!string.IsNullOrWhiteSpace(viewContext) && !string.Equals(viewContext, vantage.ViewContext, StringComparison.Ordinal))
               || (!string.IsNullOrWhiteSpace(imagePrompt) && !string.Equals(imagePrompt, vantage.ImagePrompt, StringComparison.Ordinal));
    }

    private static async Task UpsertZoneAsync(SqliteConnection connection, SqliteTransaction transaction, SpatialExteriorZone zone)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO SpatialExteriorZones (Id, PlanId, Name, Kind, BoundsJson, Notes)
            VALUES ($id, $plan, $name, $kind, $bounds, $notes)
            ON CONFLICT(Id) DO UPDATE SET Name = excluded.Name, Kind = excluded.Kind,
                BoundsJson = excluded.BoundsJson, Notes = excluded.Notes;
            """;
        command.Parameters.AddWithValue("$id", zone.Id);
        command.Parameters.AddWithValue("$plan", zone.PlanId);
        command.Parameters.AddWithValue("$name", zone.Name);
        command.Parameters.AddWithValue("$kind", (object?)zone.Kind ?? DBNull.Value);
        command.Parameters.AddWithValue("$bounds", (object?)zone.BoundsJson ?? DBNull.Value);
        command.Parameters.AddWithValue("$notes", (object?)zone.Notes ?? DBNull.Value);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task UpsertPathAsync(SqliteConnection connection, SqliteTransaction transaction, SpatialPath path)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO SpatialPaths (Id, PlanId, Name, FromZoneId, ToNodeId, Notes)
            VALUES ($id, $plan, $name, $from, $to, $notes)
            ON CONFLICT(Id) DO UPDATE SET Name = excluded.Name, FromZoneId = excluded.FromZoneId,
                ToNodeId = excluded.ToNodeId, Notes = excluded.Notes;
            """;
        command.Parameters.AddWithValue("$id", path.Id);
        command.Parameters.AddWithValue("$plan", path.PlanId);
        command.Parameters.AddWithValue("$name", path.Name);
        command.Parameters.AddWithValue("$from", (object?)path.FromZoneId ?? DBNull.Value);
        command.Parameters.AddWithValue("$to", (object?)path.ToNodeId ?? DBNull.Value);
        command.Parameters.AddWithValue("$notes", (object?)path.Notes ?? DBNull.Value);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task UpsertPathStopAsync(SqliteConnection connection, SqliteTransaction transaction, SpatialPathStop stop)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO SpatialPathStops (Id, PathId, SortOrder, VantageId, Notes)
            VALUES ($id, $path, $order, $vantage, $notes)
            ON CONFLICT(Id) DO UPDATE SET SortOrder = excluded.SortOrder,
                VantageId = excluded.VantageId, Notes = excluded.Notes;
            """;
        command.Parameters.AddWithValue("$id", stop.Id);
        command.Parameters.AddWithValue("$path", stop.PathId);
        command.Parameters.AddWithValue("$order", stop.SortOrder);
        command.Parameters.AddWithValue("$vantage", (object?)stop.VantageId ?? DBNull.Value);
        command.Parameters.AddWithValue("$notes", (object?)stop.Notes ?? DBNull.Value);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<int> ReadPlanVersionAsync(SqliteConnection connection, string planId)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Version FROM SpatialPlans WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", planId);
        return Convert.ToInt32(await command.ExecuteScalarAsync());
    }

    private static string Utc(DateTime value)
        => value.ToUniversalTime().ToString("O", System.Globalization.CultureInfo.InvariantCulture);
}
