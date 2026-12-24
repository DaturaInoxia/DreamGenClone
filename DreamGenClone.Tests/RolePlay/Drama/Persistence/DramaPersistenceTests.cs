using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.Configuration;
using DreamGenClone.Infrastructure.Persistence;
using DreamGenClone.Infrastructure.RolePlay.Drama.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DreamGenClone.Tests.RolePlay.Drama.Persistence;

public sealed class DramaPersistenceTests
{
    [Fact]
    public async Task SchemaVersion_MigratesExistingRowsAndRoundTrips()
    {
        await using var db = await DramaTestDb.CreateAsync();
        var now = DateTime.UtcNow;
        await db.Sessions.UpsertSessionAsync(new DramaSessionRecord(
            "old", "scenario", DramaSessionStatus.Ready, 42, "{}", "{}",
            0, null, 0, null, now, now));
        await using (var connection = db.OpenConnection())
        {
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = "ALTER TABLE DramaSessions DROP COLUMN EngineSchemaVersion;";
            await command.ExecuteNonQueryAsync();
        }

        await db.Persistence.InitializeAsync();
        await db.Persistence.InitializeAsync();
        var old = await db.Sessions.GetSessionAsync("old");
        Assert.Equal(1, old!.EngineSchemaVersion);
        await db.Sessions.UpsertSessionAsync(old with { EngineSchemaVersion = 2 });
        Assert.Equal(2, (await db.Sessions.GetSessionAsync("old"))!.EngineSchemaVersion);
    }

    [Fact]
    public async Task AppendCommittedStepAndUpdateSession_CommitsAtomicallyAndRollsBackOnFailure()
    {
        var db = await DramaTestDb.CreateAsync();
        try
        {
            var created = new DateTime(2026, 12, 23, 18, 0, 0, DateTimeKind.Utc);
            var originalSession = new DramaSessionRecord(
                "session-atomic",
                "scenario-1",
                DramaSessionStatus.Ready,
                42,
                "{\"EngineSettings\":{\"engine\":1}}",
                "{\"granularity\":\"Normal\"}",
                0,
                "hash-0",
                0,
                null,
                created,
                created,
                ResolvedSetupJson: "{\"scenario\":\"keep-me\"}",
                EngineSchemaVersion: 2);
            await db.Sessions.UpsertSessionAsync(originalSession);

            // 1. Happy path: inserts step, snapshot, fact AND updates DramaSessions atomically.
            var step1State = MakeEmptyState("session-atomic", 1);
            var step1Hash = StateHasher.Compute(step1State);
            var step1Fact = new Fact(
                "fact-admit-1",
                "cast-admitted",
                new SortedDictionary<string, object>(StringComparer.Ordinal) { ["agent"] = "sam" },
                "Engine",
                "Public",
                true,
                10,
                1,
                false,
                null,
                null);
            var step1UpdatedAt = created.AddMinutes(5);
            var updatedSession1 = originalSession with
            {
                Status = DramaSessionStatus.Running,
                PinnedCatalogJson = "{\"CharacterDefinition\":{\"char.sam\":1},\"EngineSettings\":{\"engine\":1}}",
                SettingsJson = "{\"granularity\":\"Normal\",\"admitted\":\"sam\"}",
                HeadStepIndex = 1,
                HeadStateHash = step1Hash,
                ProjectionStepIndex = 1,
                UpdatedUtc = step1UpdatedAt,
            };

            await db.Journal.AppendCommittedStepAndUpdateSessionAsync(
                MakeAtomicStep("step-1", "session-atomic", 1, 1),
                [],
                step1State,
                [step1Fact],
                updatedSession1);

            var persistedSession = await db.Sessions.GetSessionAsync("session-atomic");
            Assert.NotNull(persistedSession);
            Assert.Equal(DramaSessionStatus.Running, persistedSession!.Status);
            Assert.Equal(updatedSession1.PinnedCatalogJson, persistedSession.PinnedCatalogJson);
            Assert.Equal(updatedSession1.SettingsJson, persistedSession.SettingsJson);
            Assert.Equal(1, persistedSession.HeadStepIndex);
            Assert.Equal(step1Hash, persistedSession.HeadStateHash);
            Assert.Equal(1, persistedSession.ProjectionStepIndex);
            Assert.Equal(step1UpdatedAt, persistedSession.UpdatedUtc);
            Assert.Equal(created, persistedSession.CreatedUtc);
            Assert.Equal("{\"scenario\":\"keep-me\"}", persistedSession.ResolvedSetupJson);
            Assert.Single(await db.Journal.LoadCommittedStepsAsync("session-atomic"));
            Assert.Equal(1, (await db.Journal.LoadLatestSnapshotAsync("session-atomic"))!.StepIndex);
            Assert.Single(await db.Journal.LoadFactsAsync("session-atomic"));

            // 2. Rollback path A: duplicate committed step index fails UX_DramaSteps_Committed -> session header untouched!
            var conflictingSession = updatedSession1 with
            {
                PinnedCatalogJson = "{\"should-not\":\"persist\"}",
                HeadStepIndex = 99,
            };
            await Assert.ThrowsAsync<SqliteException>(() => db.Journal.AppendCommittedStepAndUpdateSessionAsync(
                MakeAtomicStep("step-1-dup", "session-atomic", 1, 2),
                [],
                MakeEmptyState("session-atomic", 1),
                [step1Fact with { FactId = "fact-dup" }],
                conflictingSession));

            var afterStepFail = await db.Sessions.GetSessionAsync("session-atomic");
            Assert.Equal(updatedSession1.PinnedCatalogJson, afterStepFail!.PinnedCatalogJson);
            Assert.Equal(1, afterStepFail.HeadStepIndex);
            Assert.Single(await db.Journal.LoadFactsAsync("session-atomic"));

            // 3. Rollback path B: missing DramaSessions row fails update -> step, snapshot, and facts ALL rolled back!
            var ghostSession = originalSession with { SessionId = "session-missing", HeadStepIndex = 1 };
            var missingErr = await Assert.ThrowsAsync<DramaConfigurationException>(() =>
                db.Journal.AppendCommittedStepAndUpdateSessionAsync(
                    MakeAtomicStep("step-ghost", "session-missing", 1, 1),
                    [],
                    MakeEmptyState("session-missing", 1),
                    [step1Fact with { FactId = "fact-ghost" }],
                    ghostSession));
            Assert.Equal("DRAMA-JRN-001", missingErr.Code);
            Assert.Empty(await db.Journal.LoadCommittedStepsAsync("session-missing"));
            Assert.Null(await db.Journal.LoadLatestSnapshotAsync("session-missing"));
            Assert.Empty(await db.Journal.LoadFactsAsync("session-missing"));

            // 4. Rollback path C: SQLite trigger aborts DramaSessions UPDATE -> step 2, snapshot 2, and fact 2 ALL rolled back!
            await using (var connection = db.OpenConnection())
            {
                await connection.OpenAsync();
                await using var trigger = connection.CreateCommand();
                trigger.CommandText = """
                    CREATE TRIGGER TR_Abort_Session_Update
                    BEFORE UPDATE ON DramaSessions
                    BEGIN
                        SELECT RAISE(ABORT, 'simulated session update failure');
                    END;
                    """;
                await trigger.ExecuteNonQueryAsync();
            }

            await Assert.ThrowsAsync<SqliteException>(() => db.Journal.AppendCommittedStepAndUpdateSessionAsync(
                MakeAtomicStep("step-2", "session-atomic", 2, 1),
                [],
                MakeEmptyState("session-atomic", 2),
                [step1Fact with { FactId = "fact-step-2", StepIndex = 2 }],
                updatedSession1 with { HeadStepIndex = 2, PinnedCatalogJson = "{\"rolled-back\":true}" }));

            Assert.Single(await db.Journal.LoadCommittedStepsAsync("session-atomic"));
            Assert.Equal(1, (await db.Journal.LoadLatestSnapshotAsync("session-atomic"))!.StepIndex);
            Assert.Single(await db.Journal.LoadFactsAsync("session-atomic"));
            Assert.Equal(updatedSession1.PinnedCatalogJson, (await db.Sessions.GetSessionAsync("session-atomic"))!.PinnedCatalogJson);
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    private static DramaStepRecord MakeAtomicStep(string stepId, string sessionId, int stepIndex, int attempt) => new(
        stepId, sessionId, stepIndex, attempt, DramaStepStatus.Committed, DramaStepKind.CastAdmission, null,
        "{\"kind\":\"castAdmission\"}", null, null, null, "[]", null, null, null, null,
        null, null, null, null, null, null, DateTime.UtcNow);

    private static DramaState MakeEmptyState(string sessionId, int stepIndex) => new(
        sessionId, stepIndex, new WorldClock(0),
        new SortedDictionary<string, AgentRuntime>(StringComparer.Ordinal),
        new SortedDictionary<string, DyadRuntime>(StringComparer.Ordinal),
        new SortedDictionary<string, CoupleRuntime>(StringComparer.Ordinal),
        new SortedDictionary<string, ReasonTrack>(StringComparer.Ordinal),
        new SortedDictionary<string, Belief>(StringComparer.Ordinal),
        new List<Fact>(),
        new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
        new SortedDictionary<string, long>(StringComparer.Ordinal),
        "arrangement",
        null);
}

public sealed class DramaDdlTests
{
    [Fact]
    public async Task InitializeAsync_Twice_CreatesEveryDramaTableAndIndex()
    {
        var db = await DramaTestDb.CreateAsync();
        try
        {
            // Second run must be a no-op (idempotent).
            await db.Persistence.InitializeAsync();

            await using var connection = db.OpenConnection();
            await connection.OpenAsync();

            var tables = await ReadNamesAsync(connection, "table");
            foreach (var table in new[]
            {
                "DramaCatalogEntries",
                "DramaContentPackState",
                "DramaSessions",
                "DramaGenesisSeeds",
                "DramaSteps",
                "DramaLlmCalls",
                "DramaStateSnapshots",
                "DramaFacts",
                "DramaBeliefs",
            })
            {
                Assert.True(tables.Contains(table), $"Expected table '{table}' to exist.");
            }

            var indexes = await ReadNamesAsync(connection, "index");
            foreach (var index in new[]
            {
                "IX_DramaCatalogEntries_Kind_Scope_Status",
                "IX_DramaSessions_Scenario",
                "UX_DramaSteps_Committed",
                "IX_DramaSteps_Session",
                "IX_DramaLlmCalls_Session_Step",
                "IX_DramaFacts_Session_Type",
            })
            {
                Assert.True(indexes.Contains(index), $"Expected index '{index}' to exist.");
            }
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    private static async Task<HashSet<string>> ReadNamesAsync(SqliteConnection connection, string type)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT name FROM sqlite_master WHERE type = $type";
        command.Parameters.AddWithValue("$type", type);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            names.Add(reader.GetString(0));
        }

        return names;
    }
}

public sealed class DramaCatalogStoreTests
{
    [Fact]
    public async Task EditAndRetire_WriteNewVersions_AndNeverMutateTheOriginal()
    {
        var db = await DramaTestDb.CreateAsync();
        try
        {
            var seeded = await db.Catalog.SeedAsync(PackEntry("Storylet", "ladder.1c.first-kiss", "hash-1"));

            Assert.Equal(DramaSeedOutcome.Inserted, seeded.Outcome);
            Assert.Equal(1, seeded.Entry!.Version);

            var edited = await db.Catalog.EditAsync(new DramaCatalogEntry(
                "Storylet", "ladder.1c.first-kiss", 0, "Global", DramaCatalogStatus.Active, DramaCatalogOrigin.Operator,
                null, "First kiss (edited)", "Edited description", "{\"source\":[]}", "{\"edited\":true}", "hash-2",
                DateTime.UtcNow, "operator"));

            Assert.Equal(2, edited.Version);
            Assert.Equal(DramaCatalogOrigin.Operator, edited.Origin);
            Assert.Equal(DramaCatalogStatus.Active, edited.Status);

            // Exactly one Active version, so a loader that requires one (the scenario setup card) still opens after a
            // second save. The version an edit replaced is retired, never left Active beside its successor.
            var afterEdit = await db.Catalog.GetHistoryAsync("Storylet", "ladder.1c.first-kiss");
            Assert.Single(afterEdit, entry => entry.Status == DramaCatalogStatus.Active);
            Assert.Equal(2, afterEdit.Single(entry => entry.Status == DramaCatalogStatus.Active).Version);

            var history = await db.Catalog.GetHistoryAsync("Storylet", "ladder.1c.first-kiss");
            Assert.Equal(2, history.Count);
            // Version 1 is untouched.
            Assert.Equal(1, history[0].Version);
            Assert.Equal(DramaCatalogOrigin.ContentPack, history[0].Origin);
            Assert.Equal("hash-1", history[0].PayloadHash);
            Assert.Equal("Title", history[0].Title);

            var current = await db.Catalog.GetCurrentAsync("Storylet", "ladder.1c.first-kiss");
            Assert.Equal(2, current!.Version);
            Assert.Equal("hash-2", current.PayloadHash);

            var retired = await db.Catalog.RetireAsync("Storylet", "ladder.1c.first-kiss");
            Assert.Equal(3, retired.Version);
            Assert.Equal(DramaCatalogStatus.Retired, retired.Status);

            current = await db.Catalog.GetCurrentAsync("Storylet", "ladder.1c.first-kiss");
            Assert.Equal(3, current!.Version);
            Assert.Equal(DramaCatalogStatus.Retired, current.Status);

            Assert.Equal(3, (await db.Catalog.GetHistoryAsync("Storylet", "ladder.1c.first-kiss")).Count);
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    [Fact]
    public async Task Retire_MissingEntry_ThrowsConfigurationException()
    {
        var db = await DramaTestDb.CreateAsync();
        try
        {
            await Assert.ThrowsAsync<DramaConfigurationException>(
                () => db.Catalog.RetireAsync("Storylet", "does.not.exist"));
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    [Fact]
    public async Task Query_ReturnsOnlyTheRequestedKindScopeAndStatus()
    {
        var db = await DramaTestDb.CreateAsync();
        try
        {
            await db.Catalog.SeedAsync(PackEntry("Storylet", "entry-a", "hash-a", "Global"));
            await db.Catalog.SeedAsync(PackEntry("Storylet", "entry-b", "hash-b", "Global"));
            await db.Catalog.SeedAsync(PackEntry("Storylet", "entry-a", "hash-a", "Scenario:sc1"));
            await db.Catalog.RetireAsync("Storylet", "entry-b");

            var globalActive = await db.Catalog.QueryAsync("Storylet", "Global", DramaCatalogStatus.Active);
            Assert.Equal("entry-a", Assert.Single(globalActive).EntryId);

            var scenario = await db.Catalog.QueryAsync("Storylet", "Scenario:sc1", DramaCatalogStatus.Active);
            Assert.Equal("entry-a", Assert.Single(scenario).EntryId);

            var globalRetired = await db.Catalog.QueryAsync("Storylet", "Global", DramaCatalogStatus.Retired);
            Assert.Equal("entry-b", Assert.Single(globalRetired).EntryId);
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    [Fact]
    public async Task Seed_InsertUpgradeAndSkipOperatorEdit()
    {
        var db = await DramaTestDb.CreateAsync();
        try
        {
            // Insert when absent.
            var first = await db.Catalog.SeedAsync(PackEntry("Storylet", "entry", "hash-1"));
            Assert.Equal(DramaSeedOutcome.Inserted, first.Outcome);
            Assert.Equal(1, first.Entry!.Version);

            // Same hash -> unchanged.
            var unchanged = await db.Catalog.SeedAsync(PackEntry("Storylet", "entry", "hash-1"));
            Assert.Equal(DramaSeedOutcome.Unchanged, unchanged.Outcome);
            Assert.Equal(1, unchanged.Entry!.Version);

            // ContentPack with a different hash -> upgrade.
            var upgraded = await db.Catalog.SeedAsync(PackEntry("Storylet", "entry", "hash-2"));
            Assert.Equal(DramaSeedOutcome.Upgraded, upgraded.Outcome);
            Assert.Equal(2, upgraded.Entry!.Version);

            // Operator edit wins: the seeder must skip and report.
            await db.Catalog.EditAsync(new DramaCatalogEntry(
                "Storylet", "entry", 0, "Global", DramaCatalogStatus.Active, DramaCatalogOrigin.Operator,
                null, "Operator title", "Operator description", "{\"source\":[]}", "{\"operator\":true}", "hash-op",
                DateTime.UtcNow, "operator"));

            var skipped = await db.Catalog.SeedAsync(PackEntry("Storylet", "entry", "hash-3"));
            Assert.Equal(DramaSeedOutcome.SkippedOperatorEdited, skipped.Outcome);
            Assert.Equal(DramaCatalogOrigin.Operator, skipped.Entry!.Origin);
            Assert.Equal("hash-op", skipped.Entry.PayloadHash);
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    private static DramaCatalogEntry PackEntry(string kind, string entryId, string payloadHash, string scope = "Global") => new(
        kind, entryId, 0, scope, DramaCatalogStatus.Active, DramaCatalogOrigin.ContentPack, "1.0",
        "Title", "Description", "{\"source\":[]}", "{\"payload\":{}}", payloadHash, DateTime.UtcNow, "seeder:1.0");
}

public sealed class DramaContentPackStateRepositoryTests
{
    [Fact]
    public async Task SaveAndGet_RoundTripsPackState()
    {
        var db = await DramaTestDb.CreateAsync();
        try
        {
            var state = new DramaContentPackState("drama-core", "1.2.0", "pack-hash", DateTime.UtcNow,
                "{\"inserted\":[],\"upgraded\":[],\"skippedOperatorEdited\":[],\"unchanged\":0}");
            await db.PackState.SaveAsync(state);

            var loaded = await db.PackState.GetAsync("drama-core");
            Assert.NotNull(loaded);
            Assert.Equal("1.2.0", loaded!.PackVersion);
            Assert.Equal("pack-hash", loaded.PackHash);
            Assert.Equal(state.ReportJson, loaded.ReportJson);
        }
        finally
        {
            await db.DisposeAsync();
        }
    }
}

public sealed class DramaSessionStoreTests
{
    [Fact]
    public async Task SessionUpsert_PreservesCreatedUtc_AndUpdatesHeader()
    {
        var db = await DramaTestDb.CreateAsync();
        try
        {
            var created = new DateTime(2026, 11, 3, 12, 0, 0, DateTimeKind.Utc);
            await db.Sessions.UpsertSessionAsync(new DramaSessionRecord(
                "session-1", "scenario-1", DramaSessionStatus.Genesis, 42, "{}", "{}",
                -1, null, -1, null, created, created));

            var loaded = await db.Sessions.GetSessionAsync("session-1");
            Assert.NotNull(loaded);
            var session = loaded!;
            Assert.Equal(DramaSessionStatus.Genesis, session.Status);
            Assert.Equal(42L, session.SeedValue);

            await db.Sessions.UpsertSessionAsync(session with
            {
                Status = DramaSessionStatus.Running,
                HeadStepIndex = 3,
                HeadStateHash = "abc",
                UpdatedUtc = created.AddMinutes(10),
            });

            var reloaded = await db.Sessions.GetSessionAsync("session-1");
            Assert.NotNull(reloaded);
            Assert.Equal(DramaSessionStatus.Running, reloaded!.Status);
            Assert.Equal(3, reloaded.HeadStepIndex);
            Assert.Equal("abc", reloaded.HeadStateHash);
            Assert.Equal(created, reloaded.CreatedUtc); // preserved on conflict
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    [Fact]
    public async Task Seed_DraftIsReplaceable_AndAcceptedIsImmutable()
    {
        var db = await DramaTestDb.CreateAsync();
        try
        {
            var created = new DateTime(2026, 11, 3, 12, 0, 0, DateTimeKind.Utc);
            await db.Sessions.UpsertSeedAsync(new DramaGenesisSeedRecord(
                "session-1", GenesisSeedStatus.Draft, GenesisSeedMode.Review, "{\"draft\":1}", "[]",
                null, null, null, created, created));

            // A draft may be replaced.
            await db.Sessions.UpsertSeedAsync(new DramaGenesisSeedRecord(
                "session-1", GenesisSeedStatus.Draft, GenesisSeedMode.Review, "{\"draft\":2}", "[]",
                null, null, null, created, created));

            var draft = await db.Sessions.GetSeedAsync("session-1");
            Assert.NotNull(draft);
            var draftSeed = draft!;
            Assert.Equal(GenesisSeedStatus.Draft, draftSeed.Status);
            Assert.Contains("\"draft\":2", draftSeed.SeedJson);

            // Accepting is the Draft -> Accepted transition and is allowed.
            await db.Sessions.UpsertSeedAsync(draftSeed with
            {
                Status = GenesisSeedStatus.Accepted,
                AcceptedBy = "Operator",
                AcceptedUtc = created.AddMinutes(5),
            });

            // Once accepted, any later write throws.
            var accepted = await db.Sessions.GetSeedAsync("session-1");
            Assert.NotNull(accepted);
            var acceptedSeed = accepted!;
            Assert.Equal(GenesisSeedStatus.Accepted, acceptedSeed.Status);
            Assert.Equal("Operator", acceptedSeed.AcceptedBy);

            await Assert.ThrowsAsync<InvalidOperationException>(() => db.Sessions.UpsertSeedAsync(acceptedSeed with
            {
                SeedJson = "{\"draft\":3}",
            }));
        }
        finally
        {
            await db.DisposeAsync();
        }
    }
}

public sealed class DramaJournalStoreTests
{
    [Fact]
    public async Task AppendStep_WritesStepAndCalls_AndKeepsFailedAttempts()
    {
        var db = await DramaTestDb.CreateAsync();
        try
        {
            // Failed attempt at index 0, then a committed retry at the same index.
            await db.Journal.AppendStepAsync(MakeStep("step-0-a", "session-1", 0, 1, DramaStepStatus.Failed), []);
            await db.Journal.AppendStepAsync(
                MakeStep("step-0-b", "session-1", 0, 2, DramaStepStatus.Committed),
                [MakeCall("call-1", "session-1", "step-0-b")]);

            var all = await db.Journal.LoadStepsAsync("session-1");
            Assert.Equal(2, all.Count);
            Assert.Contains(all, s => s.StepId == "step-0-a" && s.Status == DramaStepStatus.Failed);
            Assert.Contains(all, s => s.StepId == "step-0-b" && s.Status == DramaStepStatus.Committed);

            var committed = await db.Journal.LoadCommittedStepsAsync("session-1");
            Assert.Single(committed);
            Assert.Equal("step-0-b", committed[0].StepId);
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    [Fact]
    public async Task AppendStep_DuplicateCommittedIndex_ThrowsAndRollsBackTheWholeAppend()
    {
        var db = await DramaTestDb.CreateAsync();
        try
        {
            await db.Journal.AppendStepAsync(
                MakeStep("step-1", "session-1", 1, 1, DramaStepStatus.Committed),
                [MakeCall("call-1", "session-1", "step-1")]);

            // A second committed step at index 1 violates UX_DramaSteps_Committed; the calls in this
            // second append must not be persisted.
            await Assert.ThrowsAsync<SqliteException>(() => db.Journal.AppendStepAsync(
                MakeStep("step-1-dup", "session-1", 1, 1, DramaStepStatus.Committed),
                [MakeCall("call-dup", "session-1", "step-1-dup")]));

            await using var connection = db.OpenConnection();
            await connection.OpenAsync();
            await using var count = connection.CreateCommand();
            count.CommandText = "SELECT COUNT(*) FROM DramaLlmCalls WHERE SessionId = 'session-1'";
            Assert.Equal(1L, Convert.ToInt64(await count.ExecuteScalarAsync()));

            var committed = await db.Journal.LoadCommittedStepsAsync("session-1");
            Assert.Single(committed);
            Assert.Equal("step-1", committed[0].StepId);
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    [Fact]
    public async Task LoadLlmCalls_LargeSession_ReturnsEveryCallInJournalOrder()
    {
        // The measured defect: `ORDER BY rowid` over these rows (full prompts and responses) makes SQLite build a TEMP
        // B-TREE; by the twelfth beat it spills, and a process whose temp directory is unwritable fails with
        // `SQLite Error 14: unable to open database file`. The reader must preserve journal order without asking SQLite
        // for a sorter, so this session is deliberately larger than the sorter's in-memory budget (1500 calls x 4KB).
        var db = await DramaTestDb.CreateAsync();
        try
        {
            var calls = new List<DramaLlmCallRecord>(1500);
            for (var i = 0; i < 1500; i++)
            {
                calls.Add(MakeCall($"call-{i:D4}", "session-1", "step-1") with
                {
                    RequestJson = new string('r', 2000),
                    ResponseText = new string('t', 2000),
                });
            }

            await db.Journal.AppendLlmCallsAsync("session-1", calls);

            var loaded = await db.Journal.LoadLlmCallsAsync("session-1");

            Assert.Equal(calls.Count, loaded.Count);
            for (var i = 0; i < loaded.Count; i++)
            {
                Assert.Equal(calls[i].CallId, loaded[i].CallId);
            }

            Assert.Equal(calls[0].RequestJson, loaded[0].RequestJson);
            Assert.Equal(calls[^1].ResponseText, loaded[^1].ResponseText);
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    [Fact]
    public async Task LoadHead_ReturnsLatestSnapshotPlusCommittedDeltasSinceIt()
    {
        var db = await DramaTestDb.CreateAsync();
        try
        {
            Assert.Null(await db.Journal.LoadHeadAsync("session-1"));

            await db.Journal.WriteSnapshotAsync(MakeState("session-1", 0));

            await db.Journal.AppendStepAsync(
                MakeStep("step-1", "session-1", 1, 1, DramaStepStatus.Committed, deltasJson: "{\"a\":{\"before\":0,\"after\":1}}"), []);
            // A failed attempt at index 2 must not appear in the deltas.
            await db.Journal.AppendStepAsync(
                MakeStep("step-2-fail", "session-1", 2, 1, DramaStepStatus.Failed, deltasJson: "{\"x\":{}}"), []);
            await db.Journal.AppendStepAsync(
                MakeStep("step-2", "session-1", 2, 2, DramaStepStatus.Committed, deltasJson: "{\"b\":{\"before\":1,\"after\":2}}"), []);

            var head = await db.Journal.LoadHeadAsync("session-1");
            Assert.NotNull(head);
            Assert.Equal(0, head!.Snapshot.StepIndex);
            Assert.Equal(2, head.DeltasSinceSnapshot.Count);
            Assert.Equal(1, head.DeltasSinceSnapshot[0].StepIndex);
            Assert.Equal(2, head.DeltasSinceSnapshot[1].StepIndex);
            Assert.Equal("{\"b\":{\"before\":1,\"after\":2}}", head.DeltasSinceSnapshot[1].DeltasJson);
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    [Fact]
    public async Task FactAndBeliefProjections_RoundTrip()
    {
        var db = await DramaTestDb.CreateAsync();
        try
        {
            await db.Journal.WriteFactsAsync("session-1",
            [
                new Fact("fact-1", "kissed",
                    new SortedDictionary<string, object>(StringComparer.Ordinal) { ["a"] = "becky", ["count"] = 2m },
                    "Genesis", "Backstory", true, 0, 0, false, null, null),
            ]);

            var facts = await db.Journal.LoadFactsAsync("session-1");
            var fact = Assert.Single(facts);
            Assert.Equal("fact-1", fact.FactId);
            Assert.Equal("kissed", fact.FactTypeId);
            Assert.True(fact.Truth);
            Assert.Contains("\"a\":\"becky\"", fact.ArgsJson);
            Assert.Contains("\"count\":2", fact.ArgsJson);

            await db.Journal.WriteBeliefsAsync("session-1", 1,
            [
                new Belief("becky", "kissed(a=becky,b=dean)", true, 0.75m, 1, "dean", "None", "fact-1"),
            ]);

            var beliefs = await db.Journal.LoadBeliefsAsync("session-1");
            var belief = Assert.Single(beliefs);
            Assert.Equal("becky", belief.HolderId);
            Assert.Equal("kissed(a=becky,b=dean)", belief.PropositionKey);
            Assert.True(belief.BelievedValue);
            Assert.Equal(0.75m, belief.Confidence);
            Assert.Equal(1, belief.Level);

            // Beliefs are head state keyed by (HolderId, PropositionKey): an update replaces the value.
            await db.Journal.WriteBeliefsAsync("session-1", 2,
            [
                new Belief("becky", "kissed(a=becky,b=dean)", false, 0.10m, 0, null, "Conceal", null),
            ]);
            var updated = Assert.Single(await db.Journal.LoadBeliefsAsync("session-1"));
            Assert.False(updated.BelievedValue);
            Assert.Equal(0.10m, updated.Confidence);
            Assert.Equal(2, updated.StepIndex);
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    private static DramaStepRecord MakeStep(
        string stepId,
        string sessionId,
        int stepIndex,
        int attempt,
        DramaStepStatus status,
        string? deltasJson = null,
        DramaStepKind kind = DramaStepKind.Moment) => new(
        stepId, sessionId, stepIndex, attempt, status, kind, null,
        "{\"kind\":\"Continue\"}", null, null, null, "[]", null, null, null, deltasJson,
        null, null, null, null, null, null, DateTime.UtcNow);

    private static DramaLlmCallRecord MakeCall(string callId, string sessionId, string stepId) => new(
        callId, sessionId, stepId, "DramaRender", "render:becky", 1, "model-1", "provider-1",
        "{\"system\":\"s\"}", "response text", "{}", 100, DateTime.UtcNow, null);

    private static DramaState MakeState(string sessionId, int stepIndex) => new(
        sessionId, stepIndex, new WorldClock(0),
        new SortedDictionary<string, AgentRuntime>(StringComparer.Ordinal),
        new SortedDictionary<string, DyadRuntime>(StringComparer.Ordinal),
        new SortedDictionary<string, CoupleRuntime>(StringComparer.Ordinal),
        new SortedDictionary<string, ReasonTrack>(StringComparer.Ordinal),
        new SortedDictionary<string, Belief>(StringComparer.Ordinal),
        new List<Fact>(),
        new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
        new SortedDictionary<string, long>(StringComparer.Ordinal),
        "arrangement",
        null);
}

internal sealed class DramaTestDb : IAsyncDisposable
{
    public string DbPath { get; }
    public IOptions<PersistenceOptions> PersistenceOptions { get; }
    public SqlitePersistence Persistence { get; }
    public DramaCatalogStore Catalog { get; }
    public DramaContentPackStateRepository PackState { get; }
    public DramaSessionStore Sessions { get; }
    public DramaJournalStore Journal { get; }

    private DramaTestDb(
        string dbPath,
        IOptions<PersistenceOptions> options,
        SqlitePersistence persistence,
        DramaCatalogStore catalog,
        DramaContentPackStateRepository packState,
        DramaSessionStore sessions,
        DramaJournalStore journal)
    {
        DbPath = dbPath;
        PersistenceOptions = options;
        Persistence = persistence;
        Catalog = catalog;
        PackState = packState;
        Sessions = sessions;
        Journal = journal;
    }

    public static async Task<DramaTestDb> CreateAsync()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"drama-persistence-{Guid.NewGuid():N}.db");
        var options = Options.Create(new PersistenceOptions { ConnectionString = $"Data Source={dbPath};Pooling=False" });
        var persistence = new SqlitePersistence(
            options,
            Options.Create(new LmStudioOptions()),
            Options.Create(new StoryAnalysisOptions()),
            Options.Create(new ScenarioAdaptationOptions()),
            NullLogger<SqlitePersistence>.Instance);
        await persistence.InitializeAsync();

        return new DramaTestDb(
            dbPath,
            options,
            persistence,
            new DramaCatalogStore(options),
            new DramaContentPackStateRepository(options),
            new DramaSessionStore(options),
            new DramaJournalStore(options));
    }

    public SqliteConnection OpenConnection() => new(PersistenceOptions.Value.ConnectionString);

    public ValueTask DisposeAsync()
    {
        foreach (var suffix in new[] { "", "-wal", "-shm" })
        {
            try
            {
                if (File.Exists(DbPath + suffix))
                {
                    File.Delete(DbPath + suffix);
                }
            }
            catch
            {
            }
        }

        return ValueTask.CompletedTask;
    }
}
