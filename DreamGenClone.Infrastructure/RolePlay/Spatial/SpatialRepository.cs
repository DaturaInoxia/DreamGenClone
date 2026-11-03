using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Spatial;
using DreamGenClone.Infrastructure.Configuration;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

namespace DreamGenClone.Infrastructure.RolePlay.Spatial;

/// <summary>
/// SQLite persistence for the spatial graph (B-169 data-model §3). Additive-only tables; ids are TEXT, enums are
/// persisted by name, timestamps are TEXT UTC — the same conventions every other repository in the project uses.
/// </summary>
/// <remarks>
/// The runtime never imports: this repository is the runtime editor's store, and the DbQuery command is the one-off
/// seed path. The resolver never reads it — <see cref="GetLayoutAsync"/> materialises a pure graph for it.
/// </remarks>
public sealed class SpatialRepository
{
    private readonly string _connectionString;

    public SpatialRepository(IOptions<PersistenceOptions> options)
    {
        _connectionString = options.Value.ConnectionString;
    }

    // ── Reads ───────────────────────────────────────────────────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<SpatialPlan>> ListPlansAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = PlanSelect + " ORDER BY Name;";
        var plans = new List<SpatialPlan>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken)) plans.Add(ReadPlan(reader));
        return plans;
    }

    public async Task<SpatialPlan?> GetPlanAsync(string planId, CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken);
        return await GetPlanCoreAsync(connection, planId, cancellationToken);
    }

    /// <summary>The plan that owns a location node, found through its room (or a provisional vantage).</summary>
    public async Task<SpatialPlan?> GetPlanForNodeAsync(string locationNodeId, CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT PlanId FROM SpatialRooms WHERE LocationNodeId = $node
            UNION ALL
            SELECT PlanId FROM SpatialVantages WHERE LocationNodeId = $node
            LIMIT 1;
            """;
        command.Parameters.AddWithValue("$node", locationNodeId);
        var result = await command.ExecuteScalarAsync(cancellationToken);
        return result is string planId ? await GetPlanCoreAsync(connection, planId, cancellationToken) : null;
    }

    public async Task<SpatialLayout?> GetLayoutAsync(string planId, CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken);
        return await GetLayoutCoreAsync(connection, planId, cancellationToken);
    }

    public async Task<SpatialLayout?> GetLayoutForNodeAsync(string locationNodeId, CancellationToken cancellationToken = default)
    {
        var plan = await GetPlanForNodeAsync(locationNodeId, cancellationToken);
        return plan is null ? null : await GetLayoutAsync(plan.Id, cancellationToken);
    }

    public async Task<SpatialRoom?> GetRoomForNodeAsync(string locationNodeId, CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = RoomSelect + " WHERE LocationNodeId = $node;";
        command.Parameters.AddWithValue("$node", locationNodeId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadRoom(reader) : null;
    }

    public async Task<IReadOnlyList<SpatialVantage>> ListVantagesAsync(
        string locationNodeId, CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = VantageSelect + " WHERE LocationNodeId = $node ORDER BY SortOrder, Name;";
        command.Parameters.AddWithValue("$node", locationNodeId);
        var vantages = new List<SpatialVantage>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken)) vantages.Add(ReadVantage(reader));
        return vantages;
    }

    public async Task<SpatialVantage?> GetVantageAsync(string vantageId, CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = VantageSelect + " WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", vantageId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadVantage(reader) : null;
    }

    public async Task<ActorVantage?> GetActorVantageAsync(
        string sessionId, string characterId, CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT SessionId, CharacterId, LocationNodeId, VantageId, SetBy, SetUtc FROM ActorVantages WHERE SessionId = $session AND CharacterId = $character;";
        command.Parameters.AddWithValue("$session", sessionId);
        command.Parameters.AddWithValue("$character", characterId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return null;
        return new ActorVantage(
            reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetString(4),
            DateTime.Parse(reader.GetString(5), null, System.Globalization.DateTimeStyles.RoundtripKind));
    }

    public async Task<IReadOnlyList<ActorVantage>> ListActorVantagesAsync(
        string sessionId, CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT SessionId, CharacterId, LocationNodeId, VantageId, SetBy, SetUtc FROM ActorVantages WHERE SessionId = $session ORDER BY CharacterId;";
        command.Parameters.AddWithValue("$session", sessionId);
        var rows = new List<ActorVantage>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(new ActorVantage(
                reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetString(4),
                DateTime.Parse(reader.GetString(5), null, System.Globalization.DateTimeStyles.RoundtripKind)));
        }
        return rows;
    }

    // ── Writes (runtime editing) ───────────────────────────────────────────────────────────────────────────────────

    public async Task<SpatialPlan> UpsertPlanAsync(SpatialPlan plan, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(plan);
        Require(plan.Id, "Plan id");
        Require(plan.WorldNodeId, "World node id");

        await using var connection = await OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        await UpsertPlanCoreAsync(connection, transaction, plan, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return (await GetPlanCoreAsync(connection, plan.Id, cancellationToken))!;
    }

    public async Task<SpatialRoom> UpsertRoomAsync(SpatialRoom room, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(room);
        Require(room.Id, "Room id");
        Require(room.PlanId, "Plan id");
        Require(room.LocationNodeId, "Location node id");
        if (room.X1 <= room.X0 || room.Y1 <= room.Y0)
            throw new InvalidOperationException($"Room '{room.Id}' has empty bounds.");

        await using var connection = await OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        await UpsertRoomCoreAsync(connection, transaction, room, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return room;
    }

    public async Task<SpatialOpening> UpsertOpeningAsync(SpatialOpening opening, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(opening);
        Require(opening.Id, "Opening id");
        Require(opening.RoomId, "Opening room id");
        if (opening.AlongStart is < 0 or > 1 || opening.AlongEnd is < 0 or > 1 || opening.AlongEnd <= opening.AlongStart)
            throw new InvalidOperationException($"Opening '{opening.Id}' has an invalid along-wall extent.");

        await using var connection = await OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        await UpsertOpeningCoreAsync(connection, transaction, opening, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return opening;
    }

    public async Task<SpatialAnchor> UpsertAnchorAsync(SpatialAnchor anchor, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(anchor);
        Require(anchor.Id, "Anchor id");
        Require(anchor.OwnerNodeId, "Anchor owner node id");

        await using var connection = await OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        await UpsertAnchorCoreAsync(connection, transaction, anchor, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return anchor;
    }

    public async Task<SpatialVantage> UpsertVantageAsync(SpatialVantage vantage, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(vantage);
        Require(vantage.Id, "Vantage id");
        Require(vantage.LocationNodeId, "Vantage location node id");
        Require(vantage.AnchorId, "Vantage camera anchor id");

        await using var connection = await OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        await UpsertVantageCoreAsync(connection, transaction, vantage, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return (await GetVantageAsync(vantage.Id, cancellationToken))!;
    }

    /// <summary>Clears every other primary for the node, then marks this vantage primary.</summary>
    public async Task SetVantagePrimaryAsync(string vantageId, bool isPrimary, CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);

        await using var location = connection.CreateCommand();
        location.Transaction = transaction;
        location.CommandText = "SELECT LocationNodeId FROM SpatialVantages WHERE Id = $id;";
        location.Parameters.AddWithValue("$id", vantageId);
        var locationNodeId = await location.ExecuteScalarAsync(cancellationToken) as string
            ?? throw new InvalidOperationException($"Vantage '{vantageId}' was not found.");

        if (isPrimary)
        {
            await using var clear = connection.CreateCommand();
            clear.Transaction = transaction;
            clear.CommandText = "UPDATE SpatialVantages SET IsPrimary = 0, UpdatedUtc = $now WHERE LocationNodeId = $node;";
            clear.Parameters.AddWithValue("$node", locationNodeId);
            clear.Parameters.AddWithValue("$now", Utc(DateTime.UtcNow));
            await clear.ExecuteNonQueryAsync(cancellationToken);
        }

        await using var set = connection.CreateCommand();
        set.Transaction = transaction;
        set.CommandText = "UPDATE SpatialVantages SET IsPrimary = $primary, UpdatedUtc = $now WHERE Id = $id;";
        set.Parameters.AddWithValue("$primary", isPrimary ? 1 : 0);
        set.Parameters.AddWithValue("$now", Utc(DateTime.UtcNow));
        set.Parameters.AddWithValue("$id", vantageId);
        await set.ExecuteNonQueryAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task DeleteVantageAsync(string vantageId, CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM SpatialVantages WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", vantageId);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task DeleteAnchorAsync(string anchorId, CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM SpatialAnchors WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", anchorId);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task DeleteOpeningAsync(string openingId, CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM SpatialOpenings WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", openingId);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task DeleteRoomAsync(string roomId, CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM SpatialRooms WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", roomId);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task SetActorVantageAsync(ActorVantage vantage, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(vantage);
        Require(vantage.SessionId, "Session id");
        Require(vantage.CharacterId, "Character id");
        Require(vantage.LocationNodeId, "Location node id");
        Require(vantage.VantageId, "Vantage id");

        await using var connection = await OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO ActorVantages (SessionId, CharacterId, LocationNodeId, VantageId, SetBy, SetUtc)
            VALUES ($session, $character, $node, $vantage, $setBy, $setUtc)
            ON CONFLICT(SessionId, CharacterId) DO UPDATE SET
                LocationNodeId = excluded.LocationNodeId,
                VantageId = excluded.VantageId,
                SetBy = excluded.SetBy,
                SetUtc = excluded.SetUtc;
            """;
        command.Parameters.AddWithValue("$session", vantage.SessionId);
        command.Parameters.AddWithValue("$character", vantage.CharacterId);
        command.Parameters.AddWithValue("$node", vantage.LocationNodeId);
        command.Parameters.AddWithValue("$vantage", vantage.VantageId);
        command.Parameters.AddWithValue("$setBy", vantage.SetBy);
        command.Parameters.AddWithValue("$setUtc", Utc(vantage.SetUtc));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task ClearActorVantageAsync(
        string sessionId, string characterId, CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM ActorVantages WHERE SessionId = $session AND CharacterId = $character;";
        command.Parameters.AddWithValue("$session", sessionId);
        command.Parameters.AddWithValue("$character", characterId);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    // ── Import (sheet → tables) ────────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Idempotent upsert of a validated sheet. Geometry and names are updated; authored prose is NOT overwritten unless
    /// the existing row has none. Re-import bumps the plan version (data-model §4).
    /// </summary>
    public async Task<SpatialImportResult> ImportLayoutAsync(
        SpatialLayout layout, bool overwriteProse = false, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(layout);

        await using var connection = await OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);

        await UpsertPlanCoreAsync(connection, transaction, layout.Plan, cancellationToken);
        foreach (var room in layout.Rooms) await UpsertRoomCoreAsync(connection, transaction, room, cancellationToken);
        foreach (var opening in layout.Openings) await UpsertOpeningCoreAsync(connection, transaction, opening, cancellationToken);
        foreach (var anchor in layout.Anchors) await UpsertAnchorCoreAsync(connection, transaction, anchor, cancellationToken);

        var prosePreserved = new List<string>();
        foreach (var vantage in layout.Vantages)
        {
            var existing = await GetVantageCoreAsync(connection, transaction, vantage.Id, cancellationToken);
            var effective = vantage;
            if (existing is not null && !overwriteProse)
            {
                // Authored prose is the operator's; the sheet never silently replaces it on re-import.
                var viewContext = string.IsNullOrWhiteSpace(existing.ViewContext) ? vantage.ViewContext : existing.ViewContext;
                var imagePrompt = string.IsNullOrWhiteSpace(existing.ImagePrompt) ? vantage.ImagePrompt : existing.ImagePrompt;
                if (!string.Equals(viewContext, vantage.ViewContext, StringComparison.Ordinal)
                    || !string.Equals(imagePrompt, vantage.ImagePrompt, StringComparison.Ordinal))
                {
                    prosePreserved.Add(vantage.Id);
                }
                effective = vantage with { ViewContext = viewContext, ImagePrompt = imagePrompt };
            }

            await UpsertVantageCoreAsync(connection, transaction, effective, cancellationToken);
        }

        await upsertZones(connection, transaction, layout);
        await upsertPaths(connection, transaction, layout);

        await transaction.CommitAsync(cancellationToken);
        var plan = await GetPlanAsync(layout.Plan.Id, cancellationToken);
        return new SpatialImportResult(plan?.Version ?? 1, prosePreserved);

        async Task upsertZones(SqliteConnection conn, SqliteTransaction tx, SpatialLayout source)
        {
            foreach (var zone in source.ExteriorZones)
            {
                await using var command = conn.CreateCommand();
                command.Transaction = tx;
                command.CommandText = """
                    INSERT INTO SpatialExteriorZones (Id, PlanId, Name, Kind, BoundsJson, Notes)
                    VALUES ($id, $plan, $name, $kind, $bounds, $notes)
                    ON CONFLICT(Id) DO UPDATE SET
                        Name = excluded.Name, Kind = excluded.Kind, BoundsJson = excluded.BoundsJson, Notes = excluded.Notes;
                    """;
                command.Parameters.AddWithValue("$id", zone.Id);
                command.Parameters.AddWithValue("$plan", zone.PlanId);
                command.Parameters.AddWithValue("$name", zone.Name);
                command.Parameters.AddWithValue("$kind", (object?)zone.Kind ?? DBNull.Value);
                command.Parameters.AddWithValue("$bounds", (object?)zone.BoundsJson ?? DBNull.Value);
                command.Parameters.AddWithValue("$notes", (object?)zone.Notes ?? DBNull.Value);
                await command.ExecuteNonQueryAsync(cancellationToken);
            }
        }

        async Task upsertPaths(SqliteConnection conn, SqliteTransaction tx, SpatialLayout source)
        {
            foreach (var path in source.Paths)
            {
                await using var command = conn.CreateCommand();
                command.Transaction = tx;
                command.CommandText = """
                    INSERT INTO SpatialPaths (Id, PlanId, Name, FromZoneId, ToNodeId, Notes)
                    VALUES ($id, $plan, $name, $from, $to, $notes)
                    ON CONFLICT(Id) DO UPDATE SET
                        Name = excluded.Name, FromZoneId = excluded.FromZoneId, ToNodeId = excluded.ToNodeId, Notes = excluded.Notes;
                    """;
                command.Parameters.AddWithValue("$id", path.Id);
                command.Parameters.AddWithValue("$plan", path.PlanId);
                command.Parameters.AddWithValue("$name", path.Name);
                command.Parameters.AddWithValue("$from", (object?)path.FromZoneId ?? DBNull.Value);
                command.Parameters.AddWithValue("$to", (object?)path.ToNodeId ?? DBNull.Value);
                command.Parameters.AddWithValue("$notes", (object?)path.Notes ?? DBNull.Value);
                await command.ExecuteNonQueryAsync(cancellationToken);
            }

            foreach (var stop in source.PathStops)
            {
                await using var command = conn.CreateCommand();
                command.Transaction = tx;
                command.CommandText = """
                    INSERT INTO SpatialPathStops (Id, PathId, SortOrder, VantageId, Notes)
                    VALUES ($id, $path, $order, $vantage, $notes)
                    ON CONFLICT(Id) DO UPDATE SET
                        SortOrder = excluded.SortOrder, VantageId = excluded.VantageId, Notes = excluded.Notes;
                    """;
                command.Parameters.AddWithValue("$id", stop.Id);
                command.Parameters.AddWithValue("$path", stop.PathId);
                command.Parameters.AddWithValue("$order", stop.SortOrder);
                command.Parameters.AddWithValue("$vantage", (object?)stop.VantageId ?? DBNull.Value);
                command.Parameters.AddWithValue("$notes", (object?)stop.Notes ?? DBNull.Value);
                await command.ExecuteNonQueryAsync(cancellationToken);
            }
        }
    }

    // ── Schema ─────────────────────────────────────────────────────────────────────────────────────────────────────

    public const string SchemaSql = """
        CREATE TABLE IF NOT EXISTS SpatialPlans (
            Id TEXT PRIMARY KEY,
            WorldNodeId TEXT NOT NULL,
            Name TEXT NOT NULL,
            Units TEXT NOT NULL DEFAULT 'normalized',
            ScaleMetersPerUnit REAL NULL,
            Version INTEGER NOT NULL DEFAULT 1,
            CreatedUtc TEXT NOT NULL,
            UpdatedUtc TEXT NOT NULL
        );

        CREATE TABLE IF NOT EXISTS SpatialRooms (
            Id TEXT PRIMARY KEY,
            PlanId TEXT NOT NULL,
            LocationNodeId TEXT NOT NULL,
            Name TEXT NOT NULL,
            X0 REAL NOT NULL, Y0 REAL NOT NULL, X1 REAL NOT NULL, Y1 REAL NOT NULL,
            Notes TEXT NULL
        );
        CREATE UNIQUE INDEX IF NOT EXISTS UX_SpatialRooms_LocationNode ON SpatialRooms (LocationNodeId);
        CREATE INDEX IF NOT EXISTS IX_SpatialRooms_Plan ON SpatialRooms (PlanId);

        CREATE TABLE IF NOT EXISTS SpatialOpenings (
            Id TEXT PRIMARY KEY,
            PlanId TEXT NOT NULL,
            RoomId TEXT NOT NULL,
            WallSide TEXT NOT NULL,
            AlongStart REAL NOT NULL,
            AlongEnd REAL NOT NULL,
            Kind TEXT NOT NULL,
            ConnectsNodeId TEXT NULL,
            SillHeight REAL NULL,
            HeadHeight REAL NULL,
            Notes TEXT NULL
        );
        CREATE INDEX IF NOT EXISTS IX_SpatialOpenings_Room ON SpatialOpenings (RoomId);
        CREATE INDEX IF NOT EXISTS IX_SpatialOpenings_Connects ON SpatialOpenings (ConnectsNodeId);

        CREATE TABLE IF NOT EXISTS SpatialAnchors (
            Id TEXT PRIMARY KEY,
            PlanId TEXT NOT NULL,
            OwnerNodeId TEXT NOT NULL,
            Name TEXT NOT NULL,
            Kind TEXT NOT NULL,
            X REAL NOT NULL, Y REAL NOT NULL,
            Facing TEXT NULL,
            Width REAL NULL, Depth REAL NULL,
            Notes TEXT NULL
        );
        CREATE INDEX IF NOT EXISTS IX_SpatialAnchors_Owner ON SpatialAnchors (OwnerNodeId);

        CREATE TABLE IF NOT EXISTS SpatialVantages (
            Id TEXT PRIMARY KEY,
            PlanId TEXT NOT NULL,
            LocationNodeId TEXT NOT NULL,
            Name TEXT NOT NULL,
            AnchorId TEXT NOT NULL,
            Facing TEXT NOT NULL,
            HalfAngleDeg REAL NULL,
            InFrameJson TEXT NOT NULL DEFAULT '[]',
            BehindCameraJson TEXT NOT NULL DEFAULT '[]',
            OffFrameJson TEXT NOT NULL DEFAULT '[]',
            ViewContext TEXT NULL,
            ImagePrompt TEXT NULL,
            IsPrimary INTEGER NOT NULL DEFAULT 0,
            Provisional INTEGER NOT NULL DEFAULT 0,
            SortOrder INTEGER NULL,
            CreatedUtc TEXT NOT NULL,
            UpdatedUtc TEXT NOT NULL
        );
        CREATE UNIQUE INDEX IF NOT EXISTS UX_SpatialVantages_NodeName ON SpatialVantages (LocationNodeId, Name);
        CREATE UNIQUE INDEX IF NOT EXISTS UX_SpatialVantages_Primary
            ON SpatialVantages (LocationNodeId) WHERE IsPrimary = 1;
        CREATE INDEX IF NOT EXISTS IX_SpatialVantages_Node ON SpatialVantages (LocationNodeId);

        CREATE TABLE IF NOT EXISTS SpatialExteriorZones (
            Id TEXT PRIMARY KEY, PlanId TEXT NOT NULL, Name TEXT NOT NULL,
            Kind TEXT NULL, BoundsJson TEXT NULL, Notes TEXT NULL
        );
        CREATE TABLE IF NOT EXISTS SpatialPaths (
            Id TEXT PRIMARY KEY, PlanId TEXT NOT NULL, Name TEXT NOT NULL,
            FromZoneId TEXT NULL, ToNodeId TEXT NULL, Notes TEXT NULL
        );
        CREATE TABLE IF NOT EXISTS SpatialPathStops (
            Id TEXT PRIMARY KEY, PathId TEXT NOT NULL, SortOrder INTEGER NOT NULL,
            VantageId TEXT NULL, Notes TEXT NULL
        );
        CREATE INDEX IF NOT EXISTS IX_SpatialPathStops_Path ON SpatialPathStops (PathId, SortOrder);

        CREATE TABLE IF NOT EXISTS ActorVantages (
            SessionId TEXT NOT NULL,
            CharacterId TEXT NOT NULL,
            LocationNodeId TEXT NOT NULL,
            VantageId TEXT NOT NULL,
            SetBy TEXT NOT NULL,
            SetUtc TEXT NOT NULL,
            PRIMARY KEY (SessionId, CharacterId)
        );
        """;

    public async Task EnsureSchemaAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken);
    }

    // ── Core helpers ───────────────────────────────────────────────────────────────────────────────────────────────

    private async Task<SqliteConnection> OpenAsync(CancellationToken cancellationToken)
    {
        var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var schema = connection.CreateCommand();
        schema.CommandText = SchemaSql;
        await schema.ExecuteNonQueryAsync(cancellationToken);
        return connection;
    }

    private static async Task<SpatialPlan?> GetPlanCoreAsync(
        SqliteConnection connection, string planId, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = PlanSelect + " WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", planId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadPlan(reader) : null;
    }

    private static async Task<SpatialLayout?> GetLayoutCoreAsync(
        SqliteConnection connection, string planId, CancellationToken cancellationToken)
    {
        var plan = await GetPlanCoreAsync(connection, planId, cancellationToken);
        if (plan is null) return null;

        var rooms = new List<SpatialRoom>();
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = RoomSelect + " WHERE PlanId = $plan ORDER BY X0, Y0;";
            command.Parameters.AddWithValue("$plan", planId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken)) rooms.Add(ReadRoom(reader));
        }

        var openings = new List<SpatialOpening>();
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = OpeningSelect + " WHERE PlanId = $plan ORDER BY RoomId, Id;";
            command.Parameters.AddWithValue("$plan", planId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken)) openings.Add(ReadOpening(reader));
        }

        var anchors = new List<SpatialAnchor>();
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = AnchorSelect + " WHERE PlanId = $plan ORDER BY OwnerNodeId, Id;";
            command.Parameters.AddWithValue("$plan", planId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken)) anchors.Add(ReadAnchor(reader));
        }

        var vantages = new List<SpatialVantage>();
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = VantageSelect + " WHERE PlanId = $plan ORDER BY SortOrder, Name;";
            command.Parameters.AddWithValue("$plan", planId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken)) vantages.Add(ReadVantage(reader));
        }

        var zones = new List<SpatialExteriorZone>();
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT Id, PlanId, Name, Kind, BoundsJson, Notes FROM SpatialExteriorZones WHERE PlanId = $plan ORDER BY Id;";
            command.Parameters.AddWithValue("$plan", planId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                zones.Add(new SpatialExteriorZone(
                    reader.GetString(0), reader.GetString(1), reader.GetString(2),
                    reader.IsDBNull(3) ? null : reader.GetString(3),
                    reader.IsDBNull(4) ? null : reader.GetString(4),
                    reader.IsDBNull(5) ? null : reader.GetString(5)));
            }
        }

        var paths = new List<SpatialPath>();
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT Id, PlanId, Name, FromZoneId, ToNodeId, Notes FROM SpatialPaths WHERE PlanId = $plan ORDER BY Name;";
            command.Parameters.AddWithValue("$plan", planId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                paths.Add(new SpatialPath(
                    reader.GetString(0), reader.GetString(1), reader.GetString(2),
                    reader.IsDBNull(3) ? null : reader.GetString(3),
                    reader.IsDBNull(4) ? null : reader.GetString(4),
                    reader.IsDBNull(5) ? null : reader.GetString(5)));
            }
        }

        var stops = new List<SpatialPathStop>();
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                SELECT s.Id, s.PathId, s.SortOrder, s.VantageId, s.Notes
                FROM SpatialPathStops s
                JOIN SpatialPaths p ON p.Id = s.PathId
                WHERE p.PlanId = $plan
                ORDER BY s.PathId, s.SortOrder;
                """;
            command.Parameters.AddWithValue("$plan", planId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                stops.Add(new SpatialPathStop(
                    reader.GetString(0), reader.GetString(1), reader.GetInt32(2),
                    reader.IsDBNull(3) ? null : reader.GetString(3),
                    reader.IsDBNull(4) ? null : reader.GetString(4)));
            }
        }

        return new SpatialLayout(plan, rooms, openings, anchors, vantages, zones, paths, stops);
    }

    private static async Task UpsertPlanCoreAsync(
        SqliteConnection connection, SqliteTransaction transaction, SpatialPlan plan, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO SpatialPlans (Id, WorldNodeId, Name, Units, ScaleMetersPerUnit, Version, CreatedUtc, UpdatedUtc)
            VALUES ($id, $world, $name, $units, $scale, $version, $now, $now)
            ON CONFLICT(Id) DO UPDATE SET
                WorldNodeId = excluded.WorldNodeId,
                Name = excluded.Name,
                Units = excluded.Units,
                ScaleMetersPerUnit = excluded.ScaleMetersPerUnit,
                Version = Version + 1,
                UpdatedUtc = excluded.UpdatedUtc;
            """;
        command.Parameters.AddWithValue("$id", plan.Id);
        command.Parameters.AddWithValue("$world", plan.WorldNodeId);
        command.Parameters.AddWithValue("$name", plan.Name);
        command.Parameters.AddWithValue("$units", plan.Units);
        command.Parameters.AddWithValue("$scale", (object?)plan.ScaleMetersPerUnit ?? DBNull.Value);
        command.Parameters.AddWithValue("$version", plan.Version <= 0 ? 1 : plan.Version);
        command.Parameters.AddWithValue("$now", Utc(DateTime.UtcNow));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task UpsertRoomCoreAsync(
        SqliteConnection connection, SqliteTransaction transaction, SpatialRoom room, CancellationToken cancellationToken)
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
        AddRoomParameters(command, room);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task UpsertOpeningCoreAsync(
        SqliteConnection connection, SqliteTransaction transaction, SpatialOpening opening, CancellationToken cancellationToken)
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
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task UpsertAnchorCoreAsync(
        SqliteConnection connection, SqliteTransaction transaction, SpatialAnchor anchor, CancellationToken cancellationToken)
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
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task UpsertVantageCoreAsync(
        SqliteConnection connection, SqliteTransaction transaction, SpatialVantage vantage, CancellationToken cancellationToken)
    {
        if (vantage.IsPrimary)
        {
            await using var clear = connection.CreateCommand();
            clear.Transaction = transaction;
            clear.CommandText = "UPDATE SpatialVantages SET IsPrimary = 0, UpdatedUtc = $now WHERE LocationNodeId = $node AND Id <> $id;";
            clear.Parameters.AddWithValue("$node", vantage.LocationNodeId);
            clear.Parameters.AddWithValue("$id", vantage.Id);
            clear.Parameters.AddWithValue("$now", Utc(DateTime.UtcNow));
            await clear.ExecuteNonQueryAsync(cancellationToken);
        }

        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO SpatialVantages (
                Id, PlanId, LocationNodeId, Name, AnchorId, Facing, HalfAngleDeg,
                InFrameJson, BehindCameraJson, OffFrameJson, ViewContext, ImagePrompt,
                IsPrimary, Provisional, SortOrder, CreatedUtc, UpdatedUtc)
            VALUES (
                $id, $plan, $node, $name, $anchor, $facing, $halfAngle,
                $inFrame, $behind, $offFrame, $viewContext, $imagePrompt,
                $primary, $provisional, $sortOrder, $now, $now)
            ON CONFLICT(Id) DO UPDATE SET
                PlanId = excluded.PlanId, LocationNodeId = excluded.LocationNodeId, Name = excluded.Name,
                AnchorId = excluded.AnchorId, Facing = excluded.Facing, HalfAngleDeg = excluded.HalfAngleDeg,
                InFrameJson = excluded.InFrameJson, BehindCameraJson = excluded.BehindCameraJson,
                OffFrameJson = excluded.OffFrameJson, ViewContext = excluded.ViewContext,
                ImagePrompt = excluded.ImagePrompt, IsPrimary = excluded.IsPrimary,
                Provisional = excluded.Provisional, SortOrder = excluded.SortOrder,
                UpdatedUtc = excluded.UpdatedUtc;
            """;
        command.Parameters.AddWithValue("$id", vantage.Id);
        command.Parameters.AddWithValue("$plan", vantage.PlanId);
        command.Parameters.AddWithValue("$node", vantage.LocationNodeId);
        command.Parameters.AddWithValue("$name", vantage.Name);
        command.Parameters.AddWithValue("$anchor", vantage.AnchorId);
        command.Parameters.AddWithValue("$facing", vantage.Facing.ToString());
        command.Parameters.AddWithValue("$halfAngle", (object?)vantage.HalfAngleDeg ?? DBNull.Value);
        command.Parameters.AddWithValue("$inFrame", JsonSerializer.Serialize(vantage.InFrameAnchorIds));
        command.Parameters.AddWithValue("$behind", JsonSerializer.Serialize(vantage.BehindCameraAnchorIds));
        command.Parameters.AddWithValue("$offFrame", JsonSerializer.Serialize(vantage.OffFrameAnchorIds));
        command.Parameters.AddWithValue("$viewContext", (object?)vantage.ViewContext ?? DBNull.Value);
        command.Parameters.AddWithValue("$imagePrompt", (object?)vantage.ImagePrompt ?? DBNull.Value);
        command.Parameters.AddWithValue("$primary", vantage.IsPrimary ? 1 : 0);
        command.Parameters.AddWithValue("$provisional", vantage.Provisional ? 1 : 0);
        command.Parameters.AddWithValue("$sortOrder", (object?)vantage.SortOrder ?? DBNull.Value);
        command.Parameters.AddWithValue("$now", Utc(DateTime.UtcNow));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task<SpatialVantage?> GetVantageCoreAsync(
        SqliteConnection connection, SqliteTransaction transaction, string vantageId, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = VantageSelect + " WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", vantageId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadVantage(reader) : null;
    }

    private const string PlanSelect =
        "SELECT Id, WorldNodeId, Name, Units, ScaleMetersPerUnit, Version FROM SpatialPlans";

    private const string RoomSelect =
        "SELECT Id, PlanId, LocationNodeId, Name, X0, Y0, X1, Y1, Notes FROM SpatialRooms";

    private const string OpeningSelect =
        "SELECT Id, PlanId, RoomId, WallSide, AlongStart, AlongEnd, Kind, ConnectsNodeId, SillHeight, HeadHeight, Notes FROM SpatialOpenings";

    private const string AnchorSelect =
        "SELECT Id, PlanId, OwnerNodeId, Name, Kind, X, Y, Facing, Width, Depth, Notes FROM SpatialAnchors";

    private const string VantageSelect =
        "SELECT Id, PlanId, LocationNodeId, Name, AnchorId, Facing, HalfAngleDeg, InFrameJson, BehindCameraJson, OffFrameJson, ViewContext, ImagePrompt, IsPrimary, Provisional, SortOrder FROM SpatialVantages";

    private static SpatialPlan ReadPlan(SqliteDataReader reader)
        => new(
            reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3),
            reader.IsDBNull(4) ? null : reader.GetDouble(4), reader.GetInt32(5));

    private static SpatialRoom ReadRoom(SqliteDataReader reader)
        => new(
            reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3),
            reader.GetDouble(4), reader.GetDouble(5), reader.GetDouble(6), reader.GetDouble(7),
            reader.IsDBNull(8) ? null : reader.GetString(8));

    private static SpatialOpening ReadOpening(SqliteDataReader reader)
        => new(
            reader.GetString(0), reader.GetString(1), reader.GetString(2),
            Enum.Parse<SpatialWallSide>(reader.GetString(3), ignoreCase: true),
            reader.GetDouble(4), reader.GetDouble(5),
            Enum.Parse<SpatialOpeningKind>(reader.GetString(6), ignoreCase: true),
            reader.IsDBNull(7) ? null : reader.GetString(7),
            reader.IsDBNull(8) ? null : reader.GetDouble(8),
            reader.IsDBNull(9) ? null : reader.GetDouble(9),
            reader.IsDBNull(10) ? null : reader.GetString(10));

    private static SpatialAnchor ReadAnchor(SqliteDataReader reader)
        => new(
            reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3),
            Enum.Parse<SpatialAnchorKind>(reader.GetString(4), ignoreCase: true),
            reader.GetDouble(5), reader.GetDouble(6),
            reader.IsDBNull(7) ? null : Enum.Parse<SpatialFacing>(reader.GetString(7), ignoreCase: true),
            reader.IsDBNull(8) ? null : reader.GetDouble(8),
            reader.IsDBNull(9) ? null : reader.GetDouble(9),
            reader.IsDBNull(10) ? null : reader.GetString(10));

    private static SpatialVantage ReadVantage(SqliteDataReader reader)
        => new(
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
            reader.IsDBNull(14) ? null : reader.GetInt32(14));

    private static IReadOnlyList<string> ReadStringList(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return [];
        try
        {
            return JsonSerializer.Deserialize<List<string>>(json) ?? [];
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException($"A spatial frame-list column contains invalid JSON: {exception.Message}");
        }
    }

    private static void AddRoomParameters(SqliteCommand command, SpatialRoom room)
    {
        command.Parameters.AddWithValue("$id", room.Id);
        command.Parameters.AddWithValue("$plan", room.PlanId);
        command.Parameters.AddWithValue("$node", room.LocationNodeId);
        command.Parameters.AddWithValue("$name", room.Name);
        command.Parameters.AddWithValue("$x0", room.X0);
        command.Parameters.AddWithValue("$y0", room.Y0);
        command.Parameters.AddWithValue("$x1", room.X1);
        command.Parameters.AddWithValue("$y1", room.Y1);
        command.Parameters.AddWithValue("$notes", (object?)room.Notes ?? DBNull.Value);
    }

    private static void Require(string? value, string name)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new InvalidOperationException($"A spatial {name} is required.");
    }

    private static string Utc(DateTime value)
        => value.ToUniversalTime().ToString("O", System.Globalization.CultureInfo.InvariantCulture);
}

public sealed record SpatialImportResult(int PlanVersion, IReadOnlyList<string> ProsePreservedVantageIds);
