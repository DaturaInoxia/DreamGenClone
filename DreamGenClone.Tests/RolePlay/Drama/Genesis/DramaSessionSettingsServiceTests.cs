using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Web.Application.RolePlay.Drama.Genesis;

namespace DreamGenClone.Tests.RolePlay.Drama.Genesis;

/// <summary>
/// GROK-PROSE-FIRST (2026-12-28): the mid-session session-settings save. Saving the verification profile persists the
/// choice for THAT session only (a new settings revision), never rewrites committed history, never mutates the shared
/// catalog, never invokes a model, and never retries or commits a failed draft. A missing or invalid selection fails
/// with a named diagnostic; Strict is never substituted for invalid data.
/// </summary>
public sealed class DramaSessionSettingsServiceTests
{
    private const string ProseFirstPayload =
        """{"maxRepairs":1,"perClass":{"ActDefining":"RejectStep","Boundary":"RejectStep","Commitment":"AcceptWithDeviation","Continuity":"RejectStep","Crossing":"RejectStep","Disclosure":"RejectStep","Format":"RejectStep","Leak":"RejectStep","Perception":"RejectStep","Presence":"AcceptWithDeviation","Staging":"RejectStep","Style":"AcceptWithDeviation","Tempo":"AcceptWithDeviation","WardrobeContinuity":"RejectStep"},"deterministic":{"wordBandTolerancePercent":30,"absentNameCheck":false,"covertLeakCheck":true,"mustIncludeTermCheck":false,"mustNotTermCheck":true},"proseFirst":{"advisoryReplay":true,"advisoryRecap":true}}""";

    [Fact]
    public async Task Save_PersistsTheProfileForThatSessionOnly_AndIncrementsTheRevision()
    {
        var sessions = new FakeSessionStore();
        var catalog = new FakeCatalog();
        AddSession(sessions, "session-a", SettingsJsonFor("verifier.default", 0));
        AddSession(sessions, "session-b", SettingsJsonFor("verifier.default", 0));
        catalog.Add("verifier.default", DefaultPayload());
        catalog.Add("verifier.prose-first", ProseFirstPayload);

        var service = new DramaSessionSettingsService(sessions, catalog);
        var updated = await service.SaveVerificationProfileAsync("session-a", "verifier.prose-first");

        Assert.Equal("verifier.prose-first", updated.VerificationProfileId);
        Assert.Equal(1, updated.SettingsRevision);

        var storedA = JsonSerializer.Deserialize<SessionSettings>(
            sessions.Stored("session-a"), DramaJson.Options);
        Assert.Equal("verifier.prose-first", storedA!.VerificationProfileId);
        Assert.Equal(1, storedA.SettingsRevision);

        // The other session is untouched, and the shared catalog was never written.
        var storedB = JsonSerializer.Deserialize<SessionSettings>(
            sessions.Stored("session-b"), DramaJson.Options);
        Assert.Equal("verifier.default", storedB!.VerificationProfileId);
        Assert.Equal(0, storedB.SettingsRevision);
        Assert.Equal(0, catalog.Writes);
    }

    [Fact]
    public async Task Save_KeepsTheSessionHeaderElseIntact()
    {
        var sessions = new FakeSessionStore();
        var catalog = new FakeCatalog();
        AddSession(sessions, "session-a", SettingsJsonFor("verifier.default", 2), headStepIndex: 7, pinned: "{}");
        catalog.Add("verifier.prose-first", ProseFirstPayload);

        var service = new DramaSessionSettingsService(sessions, catalog);
        await service.SaveVerificationProfileAsync("session-a", "verifier.prose-first");

        var stored = sessions.Record("session-a");
        // The header keeps its head step and pins; only the settings and the timestamp move.
        Assert.Equal("{}", stored.PinnedCatalogJson);
        Assert.Equal(7, stored.HeadStepIndex);
        Assert.Equal(DramaSessionStatus.Running, stored.Status);
    }

    [Fact]
    public async Task Save_FailsLoudlyOnAnUnknownProfile()
    {
        var sessions = new FakeSessionStore();
        var catalog = new FakeCatalog();
        AddSession(sessions, "session-a", SettingsJsonFor("verifier.default", 0));
        catalog.Add("verifier.default", DefaultPayload());

        var service = new DramaSessionSettingsService(sessions, catalog);
        var error = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => service.SaveVerificationProfileAsync("session-a", "verifier.nope"));

        Assert.Equal("DRAMA-CFG-001", error.Code);
        Assert.Contains("verifier.nope", error.Message, StringComparison.Ordinal);
        // Nothing was persisted.
        Assert.Equal(SettingsJsonFor("verifier.default", 0), sessions.Stored("session-a"));
    }

    [Fact]
    public async Task Save_FailsLoudlyOnARetiredProfile()
    {
        var sessions = new FakeSessionStore();
        var catalog = new FakeCatalog();
        AddSession(sessions, "session-a", SettingsJsonFor("verifier.default", 0));
        catalog.Add("verifier.default", DefaultPayload());
        catalog.AddRetired("verifier.prose-first", ProseFirstPayload);

        var service = new DramaSessionSettingsService(sessions, catalog);
        var error = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => service.SaveVerificationProfileAsync("session-a", "verifier.prose-first"));

        Assert.Equal("DRAMA-CFG-001", error.Code);
    }

    [Fact]
    public async Task Save_FromALegacySession_WritesTheProfileAndTheFirstRevision()
    {
        var sessions = new FakeSessionStore();
        var catalog = new FakeCatalog();
        // A session whose settings predate the verification-profile field: no profile, no revision in the JSON.
        AddSession(sessions, "session-a", """{"tendencies":[],"tendencyInfluence":0.2,"crossingPropensityScale":1,"intensity":{"floor":1,"ceiling":5,"pin":null},"agentControl":{"wife":"Engine"},"arrangement":"none","genesisMode":"Review","autoPlay":false}""");
        catalog.Add("verifier.prose-first", ProseFirstPayload);

        var service = new DramaSessionSettingsService(sessions, catalog);
        var updated = await service.SaveVerificationProfileAsync("session-a", "verifier.prose-first");

        Assert.Equal("verifier.prose-first", updated.VerificationProfileId);
        Assert.Equal(1, updated.SettingsRevision);
    }

    [Fact]
    public async Task Save_Twice_WritesTwoRevisions()
    {
        var sessions = new FakeSessionStore();
        var catalog = new FakeCatalog();
        AddSession(sessions, "session-a", SettingsJsonFor("verifier.default", 0));
        catalog.Add("verifier.default", DefaultPayload());
        catalog.Add("verifier.prose-first", ProseFirstPayload);

        var service = new DramaSessionSettingsService(sessions, catalog);
        await service.SaveVerificationProfileAsync("session-a", "verifier.prose-first");
        var second = await service.SaveVerificationProfileAsync("session-a", "verifier.default");

        Assert.Equal("verifier.default", second.VerificationProfileId);
        Assert.Equal(2, second.SettingsRevision);
    }

    // --- The fixtures ---------------------------------------------------------

    private static string SettingsJsonFor(string profileId, int revision)
        => JsonSerializer.Serialize(
            new SessionSettings(
                [],
                0.2m,
                1m,
                new IntensitySettings(1, 5, null),
                new SortedDictionary<string, AgentControl>(StringComparer.Ordinal) { ["wife"] = AgentControl.Engine },
                "none",
                GenesisMode.Review,
                false,
                VerificationProfileId: profileId,
                SettingsRevision: revision),
            DramaJson.Options);

    private static string DefaultPayload()
        => """{"maxRepairs":2,"perClass":{"ActDefining":"RejectStep","Boundary":"RejectStep","Commitment":"AcceptWithDeviation","Continuity":"RejectStep","Crossing":"RejectStep","Disclosure":"RejectStep","Format":"RejectStep","Leak":"RejectStep","Perception":"RejectStep","Presence":"AcceptWithDeviation","Staging":"RejectStep","Style":"AcceptWithDeviation","Tempo":"AcceptWithDeviation","WardrobeContinuity":"RejectStep"},"deterministic":{"wordBandTolerancePercent":30,"absentNameCheck":false,"covertLeakCheck":true,"mustIncludeTermCheck":false,"mustNotTermCheck":true}}""";

    private static void AddSession(
        FakeSessionStore sessions,
        string sessionId,
        string settingsJson,
        int headStepIndex = 1,
        string pinned = "{}")
    {
        var now = new DateTime(2026, 12, 28, 0, 0, 0, DateTimeKind.Utc);
        sessions.Upsert(new DramaSessionRecord(
            sessionId,
            "the-party",
            DramaSessionStatus.Running,
            42L,
            pinned,
            settingsJson,
            headStepIndex,
            null,
            headStepIndex,
            null,
            now,
            now,
            EngineSchemaVersion: 2));
    }

    private sealed class FakeSessionStore : IDramaSessionStore
    {
        private readonly Dictionary<string, DramaSessionRecord> _sessions = new(StringComparer.Ordinal);

        public void Upsert(DramaSessionRecord session) => _sessions[session.SessionId] = session;

        public string Stored(string sessionId) => _sessions[sessionId].SettingsJson;

        public DramaSessionRecord Record(string sessionId) => _sessions[sessionId];

        public Task<DramaSessionRecord?> GetSessionAsync(string sessionId, CancellationToken cancellationToken = default)
            => Task.FromResult(_sessions.TryGetValue(sessionId, out var session) ? session : null);

        public Task UpsertSessionAsync(DramaSessionRecord session, CancellationToken cancellationToken = default)
        {
            _sessions[session.SessionId] = session;
            return Task.CompletedTask;
        }

        public Task<DramaGenesisSeedRecord?> GetSeedAsync(string sessionId, CancellationToken cancellationToken = default)
            => Task.FromResult<DramaGenesisSeedRecord?>(null);

        public Task UpsertSeedAsync(DramaGenesisSeedRecord seed, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    private sealed class FakeCatalog : IDramaCatalogStore
    {
        private readonly Dictionary<string, (string Payload, DramaCatalogStatus Status)> _entries = new(StringComparer.Ordinal);

        public int Writes { get; private set; }

        public void Add(string entryId, string payload) => _entries[entryId] = (payload, DramaCatalogStatus.Active);

        public void AddRetired(string entryId, string payload) => _entries[entryId] = (payload, DramaCatalogStatus.Retired);

        public Task<DramaCatalogEntry?> GetCurrentAsync(string kind, string entryId, CancellationToken cancellationToken = default)
        {
            if (!_entries.TryGetValue(entryId, out var entry))
            {
                return Task.FromResult<DramaCatalogEntry?>(null);
            }

            return Task.FromResult<DramaCatalogEntry?>(new DramaCatalogEntry(
                CatalogKinds.VerifierPolicy,
                entryId,
                1,
                "Global",
                entry.Status,
                DramaCatalogOrigin.ContentPack,
                "test-pack",
                entryId,
                "test entry",
                "[]",
                entry.Payload,
                ContentPackFormat.Sha256Hex(entry.Payload),
                DateTime.UtcNow,
                "test"));
        }

        public Task<IReadOnlyList<DramaCatalogEntry>> GetHistoryAsync(string kind, string entryId, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<DramaCatalogEntry>>([]);

        public Task<DramaCatalogEntry> EditAsync(DramaCatalogEntry newContent, CancellationToken cancellationToken = default)
        {
            Writes++;
            return Task.FromResult(newContent);
        }

        public Task<DramaCatalogEntry> RetireAsync(string kind, string entryId, CancellationToken cancellationToken = default)
        {
            Writes++;
            throw new NotSupportedException();
        }

        public Task<IReadOnlyList<DramaCatalogEntry>> QueryAsync(
            string kind,
            string scope,
            DramaCatalogStatus? status = null,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<DramaCatalogEntry>>([]);

        public Task<DramaSeedResult> SeedAsync(DramaCatalogEntry packEntry, CancellationToken cancellationToken = default)
            => Task.FromResult(new DramaSeedResult(DramaSeedOutcome.Unchanged, packEntry));
    }
}