using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.RolePlay.Drama;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.RolePlay.Drama.Genesis;
using DomainGenesisMode = DreamGenClone.Domain.RolePlay.Drama.Genesis.GenesisSeedMode;

namespace DreamGenClone.Tests.RolePlay.Drama.Genesis;

/// <summary>T-S2-28: the genesis service over the temp-db persistence pattern (draft, accept, auto-accept, pin, immutability).</summary>
public sealed class DramaGenesisServiceTests
{
    private const string SessionId = "session-1";
    private const string ScenarioId = GenesisTestData.ScenarioId;

    [Fact]
    public async Task CreateDraft_ThenAccept_JournalsStepZeroAndSnapshotAtomically()
    {
        var db = await DramaTestDb.CreateAsync();
        try
        {
            var (service, sink) = await CreateServiceAsync(db, GenesisMode.Review);
            var draft = await service.CreateGenesisDraftAsync(SessionId);

            Assert.NotNull(draft.Climate);
            Assert.NotEmpty(draft.Draws);
            var draftRecord = await db.Sessions.GetSeedAsync(SessionId);
            Assert.NotNull(draftRecord);
            Assert.Equal(GenesisSeedStatus.Draft, draftRecord!.Status);

            var accepted = await service.AcceptGenesisAsync(SessionId);
            Assert.Equal("Operator", accepted.AcceptedBy);

            var steps = await db.Journal.LoadCommittedStepsAsync(SessionId);
            var step = Assert.Single(steps);
            Assert.Equal(0, step.StepIndex);
            Assert.Equal(1, step.Attempt);
            Assert.Equal(DramaStepKind.Genesis, step.Kind);
            Assert.False(string.IsNullOrWhiteSpace(step.StateHashAfter));
            Assert.NotEqual("[]", step.DrawsJson);

            var snapshot = await db.Journal.LoadLatestSnapshotAsync(SessionId);
            Assert.NotNull(snapshot);
            Assert.Equal(0, snapshot!.StepIndex);
            Assert.Equal(step.StateHashAfter, snapshot.StateHash);

            var session = await db.Sessions.GetSessionAsync(SessionId);
            Assert.NotNull(session);
            Assert.Equal(DramaSessionStatus.Ready, session!.Status);
            Assert.Equal(0, session.HeadStepIndex);
            Assert.Equal(step.StateHashAfter, session.HeadStateHash);

            var seedRecord = await db.Sessions.GetSeedAsync(SessionId);
            Assert.NotNull(seedRecord);
            Assert.Equal(GenesisSeedStatus.Accepted, seedRecord!.Status);
            Assert.Equal("Operator", seedRecord.AcceptedBy);

            Assert.Contains(sink.Events, e => e.EventKind == "DramaGenesisCompleted" && e.SessionId == SessionId);

            // Accepting a second time is blocked because the accepted seed is immutable.
            await Assert.ThrowsAsync<InvalidOperationException>(() => service.AcceptGenesisAsync(SessionId));
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    [Fact]
    public async Task AcceptedSeed_RejectsDraftAndEdit()
    {
        var db = await DramaTestDb.CreateAsync();
        try
        {
            var (service, _) = await CreateServiceAsync(db, GenesisMode.Review);
            await service.CreateGenesisDraftAsync(SessionId);
            var accepted = await service.AcceptGenesisAsync(SessionId);

            await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateGenesisDraftAsync(SessionId));
            await Assert.ThrowsAsync<InvalidOperationException>(() => service.EditGenesisDraftAsync(SessionId, accepted));
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    [Fact]
    public async Task EditDraft_CannotChangeHardLimits()
    {
        var db = await DramaTestDb.CreateAsync();
        try
        {
            var (service, _) = await CreateServiceAsync(db, GenesisMode.Review);
            var draft = await service.CreateGenesisDraftAsync(SessionId);

            var agents = draft.Agents.ToList();
            for (var i = 0; i < agents.Count; i++)
            {
                if (!string.Equals(agents[i].AgentId, GenesisTestData.Becky, StringComparison.Ordinal))
                {
                    continue;
                }

                agents[i] = agents[i] with { Limits = agents[i].Limits.Where(l => !l.Hard).ToList() };
            }

            var tampered = draft with { Agents = agents };
            var ex = await Assert.ThrowsAsync<DramaConfigurationException>(
                () => service.EditGenesisDraftAsync(SessionId, tampered));
            Assert.Equal("GEN-010", ex.Code);
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    [Fact]
    public async Task AutoAccept_UsesAutoAcceptModeAndAcceptedBy()
    {
        var db = await DramaTestDb.CreateAsync();
        try
        {
            var (service, sink) = await CreateServiceAsync(db, GenesisMode.AutoAccept);
            var accepted = await service.AutoAcceptGenesisAsync(SessionId);

            Assert.Equal(DomainGenesisMode.AutoAccept, accepted.Mode);
            Assert.Equal("AutoAccept", accepted.AcceptedBy);
            var record = await db.Sessions.GetSeedAsync(SessionId);
            Assert.Equal(GenesisSeedStatus.Accepted, record!.Status);
            Assert.Contains(sink.Events, e => e.EventKind == "DramaGenesisCompleted");
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    [Fact]
    public async Task AutoAccept_OnReviewSession_IsRejected()
    {
        var db = await DramaTestDb.CreateAsync();
        try
        {
            var (service, _) = await CreateServiceAsync(db, GenesisMode.Review);
            await Assert.ThrowsAsync<InvalidOperationException>(() => service.AutoAcceptGenesisAsync(SessionId));
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    [Fact]
    public async Task AcceptedSessionPin_ContainsBudgetPoliciesAndPackets_WithOneSelectedCellPerKind()
    {
        var db = await DramaTestDb.CreateAsync();
        try
        {
            var (service, _) = await CreateServiceAsync(db, GenesisMode.AutoAccept);
            await service.AutoAcceptGenesisAsync(SessionId);

            var session = await db.Sessions.GetSessionAsync(SessionId);
            Assert.NotNull(session);
            var pin = JsonSerializer.Deserialize<SortedDictionary<string, SortedDictionary<string, int>>>(
                session!.PinnedCatalogJson,
                DramaJson.Options);
            Assert.NotNull(pin);
            Assert.True(pin!.TryGetValue(CatalogKinds.ActBudgetPolicy, out var cells));
            Assert.True(pin.TryGetValue(CatalogKinds.ActBudgetPolicyPacket, out var packets));
            Assert.Equal(DramaFixtures.BudgetPolicies().Count, cells.Count);
            Assert.Equal(DramaFixtures.BudgetPolicyPackets().Count, packets.Count);

            foreach (var (packetId, packet) in DramaFixtures.BudgetPolicyPackets())
            {
                Assert.True(packets.ContainsKey(packetId), $"the pin has no packet '{packetId}'");
                var selected = Assert.Single(packet.PolicyIds, id => id == packet.DefaultSelector);
                Assert.True(cells.ContainsKey(selected), $"the pin has no selected cell '{selected}'");
            }

            // The session pin is the durable snapshot: re-reading the session returns the same policy/packet versions.
            var reread = await db.Sessions.GetSessionAsync(SessionId);
            Assert.Equal(session.PinnedCatalogJson, reread!.PinnedCatalogJson);
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    [Fact]
    public async Task Pin_CopiesTheAcceptedWorldIntoSessionsStepZero()
    {
        var db = await DramaTestDb.CreateAsync();
        try
        {
            var (service, _) = await CreateServiceAsync(db, GenesisMode.Review);
            await service.CreateGenesisDraftAsync(SessionId);
            var source = await service.AcceptGenesisAsync(SessionId);

            var pinned = await service.PinGenesisAsync(SessionId, "session-2", 99);

            Assert.Equal("session-2", pinned.SessionId);
            Assert.Equal(SessionId, pinned.DerivedFromSessionId);
            Assert.Equal(99, pinned.SeedValue);
            Assert.Equal("Operator", pinned.AcceptedBy);
            Assert.Equal(source.Agents.Count, pinned.Agents.Count);
            Assert.Equal(source.Dyads.Count, pinned.Dyads.Count);
            Assert.Equal(source.Couples.Count, pinned.Couples.Count);

            var steps = await db.Journal.LoadCommittedStepsAsync("session-2");
            var step = Assert.Single(steps);
            Assert.Equal(0, step.StepIndex);
            Assert.Equal(DramaStepKind.Genesis, step.Kind);

            var session = await db.Sessions.GetSessionAsync("session-2");
            Assert.NotNull(session);
            Assert.Equal(DramaSessionStatus.Ready, session!.Status);

            var seedRecord = await db.Sessions.GetSeedAsync("session-2");
            Assert.Equal(GenesisSeedStatus.Accepted, seedRecord!.Status);
            Assert.Equal(SessionId, seedRecord.DerivedFromSessionId);

            // The pinned step-0 state is the source world; only the session identity in DramaState differs, so the
            // hash of the source state under the new session id equals the pinned step-0 hash.
            var sourceSnapshot = await db.Journal.LoadLatestSnapshotAsync(SessionId);
            var pinnedSnapshot = await db.Journal.LoadLatestSnapshotAsync("session-2");
            Assert.NotNull(sourceSnapshot);
            Assert.NotNull(pinnedSnapshot);
            var sourceState = JsonSerializer.Deserialize<DramaState>(sourceSnapshot!.StateJson, DramaJson.Options)!;
            var pinnedState = JsonSerializer.Deserialize<DramaState>(pinnedSnapshot!.StateJson, DramaJson.Options)!;
            var normalizedSource = sourceState with { SessionId = "session-2" };
            Assert.Equal(
                JsonSerializer.Serialize(normalizedSource, DramaJson.Options),
                JsonSerializer.Serialize(pinnedState, DramaJson.Options));
            Assert.Equal(StateHasher.Compute(normalizedSource), pinnedSnapshot.StateHash);
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    private static async Task<(DramaGenesisService Service, CapturingDebugSink Sink)> CreateServiceAsync(
        DramaTestDb db,
        GenesisMode mode)
    {
        await SeedCatalogAsync(db, mode);
        var sink = new CapturingDebugSink();
        var client = new FillingGenesisClient();
        var service = new DramaGenesisService(
            db.Sessions,
            db.Journal,
            client,
            sink,
            new GenesisCatalogBuilder(db.Catalog));
        return (service, sink);
    }

    private static async Task SeedCatalogAsync(DramaTestDb db, GenesisMode mode)
    {
        foreach (var preset in GenesisTestData.Presets())
        {
            await SeedAsync(db, CatalogKinds.CharacterPreset, preset.Key, preset.Value, "Global");
        }

        foreach (var character in GenesisTestData.Characters())
        {
            await SeedAsync(db, CatalogKinds.CharacterDefinition, character.Key, character.Value, "Global");
        }

        foreach (var origin in GenesisTestData.Origins())
        {
            await SeedAsync(db, CatalogKinds.OriginType, origin.Key, origin.Value, "Global");
        }

        foreach (var rule in GenesisTestData.SeedRules())
        {
            await SeedAsync(db, CatalogKinds.GenesisRule, rule.Key, rule.Value, "Global");
        }

        await SeedAsync(db, CatalogKinds.EngineSettings, "engine", GenesisTestData.Engine(), "Global");
        await SeedAsync(db, CatalogKinds.TimeframeProfile, "timeframe.party", GenesisTestData.Timeframe(), "Global");
        await SeedAsync(db, CatalogKinds.ScenarioSetup, "setup", GenesisTestData.Setup(openPair: true), "Scenario:" + ScenarioId);

        foreach (var (id, payload) in DramaFixtures.BudgetPolicies())
        {
            await SeedAsync(db, CatalogKinds.ActBudgetPolicy, id, payload, "Global");
        }

        foreach (var (id, payload) in DramaFixtures.BudgetPolicyPackets())
        {
            await SeedAsync(db, CatalogKinds.ActBudgetPolicyPacket, id, payload, "Global");
        }

        var settings = GenesisTestData.Settings(mode);
        var now = DateTime.UtcNow;
        await db.Sessions.UpsertSessionAsync(new DramaSessionRecord(
            SessionId,
            ScenarioId,
            DramaSessionStatus.Genesis,
            42,
            "{}",
            JsonSerializer.Serialize(settings, DramaJson.Options),
            -1,
            null,
            -1,
            null,
            now,
            now));
    }

    private static async Task SeedAsync(DramaTestDb db, string kind, string entryId, object payload, string scope)
    {
        var payloadJson = JsonSerializer.Serialize(payload, DramaJson.Options);
        await db.Catalog.SeedAsync(new DramaCatalogEntry(
            kind,
            entryId,
            0,
            scope,
            DramaCatalogStatus.Active,
            DramaCatalogOrigin.ContentPack,
            "test",
            entryId,
            "test fixture",
            "[]",
            payloadJson,
            "hash-" + kind + "-" + entryId,
            DateTime.UtcNow,
            "seeder:test"));
    }

    private sealed class FillingGenesisClient : IDramaGenesisClient
    {
        public Task<DramaGenesisProposalResult> ProposeAsync(
            DramaGenesisProposalRequest request,
            CancellationToken cancellationToken = default)
        {
            var origins = new List<GenesisProposalOrigin>();
            foreach (var pair in request.Context.OpenPairs)
            {
                origins.Add(new GenesisProposalOrigin(pair.A, pair.B, GenesisTestData.OriginPreset, "Fixture origin."));
            }

            var proposal = new GenesisProposal(origins, [], [], null, "A quiet evening at the party.");
            var call = new DramaLlmCallRecord(
                "call-1",
                request.SessionId,
                request.StepId,
                "DramaGenesis",
                "genesis",
                1,
                "deepseek-flash",
                "TestProvider",
                "{}",
                "{}",
                null,
                1,
                DateTime.UtcNow,
                null);

            return Task.FromResult(new DramaGenesisProposalResult(proposal, [call], 1, []));
        }
    }

    private sealed class CapturingDebugSink : IRolePlayDebugEventSink
    {
        public List<RolePlayDebugEventRecord> Events { get; } = new();

        public Task WriteAsync(RolePlayDebugEventRecord record, CancellationToken cancellationToken = default)
        {
            Events.Add(record);
            return Task.CompletedTask;
        }
    }
}
