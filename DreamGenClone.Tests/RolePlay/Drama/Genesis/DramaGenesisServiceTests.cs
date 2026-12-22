using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.RolePlay.Drama;
using DreamGenClone.Tests.RolePlay.Drama.Director;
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
    public async Task AutoAccept_PersistsEncounterConfigurationPinsInSessionAndSeed()
    {
        var db = await DramaTestDb.CreateAsync();
        try
        {
            var (service, _) = await CreateServiceAsync(db, GenesisMode.AutoAccept);
            var accepted = await service.AutoAcceptGenesisAsync(SessionId);
            var expectedPins = new Dictionary<string, string[]>(StringComparer.Ordinal)
            {
                [CatalogKinds.ActBudgetPolicy] = DramaFixtures.BudgetPolicies()
                    .Select(policy => policy.Id)
                    .Order(StringComparer.Ordinal)
                    .ToArray(),
                [CatalogKinds.ActBudgetPolicyPacket] = DramaFixtures.BudgetPolicyPackets()
                    .Select(policy => policy.Id)
                    .Order(StringComparer.Ordinal)
                    .ToArray(),
                [CatalogKinds.EncounterPolicy] = EncounterPolicyResolverTests.Policies()
                    .Select(policy => policy.Id)
                    .Order(StringComparer.Ordinal)
                    .ToArray(),
            };

            var session = await db.Sessions.GetSessionAsync(SessionId)
                ?? throw new InvalidOperationException("The accepted Drama session was not persisted.");
            var sessionPins = JsonSerializer.Deserialize<SortedDictionary<string, SortedDictionary<string, int>>>(
                session.PinnedCatalogJson,
                DramaJson.Options)
                ?? throw new InvalidOperationException("The accepted session pin map was not readable.");
            var seedRecord = await db.Sessions.GetSeedAsync(SessionId)
                ?? throw new InvalidOperationException("The accepted Drama genesis seed was not persisted.");
            var savedSeed = JsonSerializer.Deserialize<GenesisSeed>(seedRecord.SeedJson, DramaJson.Options)
                ?? throw new InvalidOperationException("The accepted genesis seed was not readable.");

            foreach (var (kind, expectedIds) in expectedPins)
            {
                Assert.True(accepted.PinnedCatalog.TryGetValue(kind, out var acceptedKindPins));
                Assert.Equal(expectedIds, acceptedKindPins.Keys);
                Assert.True(sessionPins.TryGetValue(kind, out var persistedKindPins));
                Assert.Equal(expectedIds, persistedKindPins.Keys);
                Assert.True(savedSeed.PinnedCatalog.TryGetValue(kind, out var savedKindPins));
                Assert.Equal(expectedIds, savedKindPins.Keys);
                foreach (var (entryId, version) in acceptedKindPins)
                {
                    Assert.Equal(version, persistedKindPins[entryId]);
                    Assert.Equal(version, savedKindPins[entryId]);
                }
            }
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
            var speechProfile = character.Key switch
            {
                "char.becky" => new SpeechProfile(0, 3, 0, 2, SpeechAdoration.Praise, SpeechHusbandReference.None),
                "char.dean" => new SpeechProfile(2, 5, 1, 3, SpeechAdoration.Adore, SpeechHusbandReference.Compare),
                _ => new SpeechProfile(1, 3, 0, 1, SpeechAdoration.None, SpeechHusbandReference.None),
            };
            await SeedAsync(
                db,
                CatalogKinds.CharacterDefinition,
                character.Key,
                character.Value with { SpeechProfile = speechProfile },
                "Global");
        }

        foreach (var origin in GenesisTestData.Origins())
        {
            await SeedAsync(db, CatalogKinds.OriginType, origin.Key, origin.Value, "Global");
        }

        foreach (var rule in GenesisTestData.SeedRules())
        {
            await SeedAsync(db, CatalogKinds.GenesisRule, rule.Key, rule.Value, "Global");
        }

        await SeedAsync(db, CatalogKinds.EngineSettings, "engine", EncounterPolicyResolverTests.Engine(), "Global");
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

        foreach (var policy in EncounterPolicyResolverTests.Policies())
        {
            await SeedAsync(db, CatalogKinds.EncounterPolicy, policy.Id, policy, "Global");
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
