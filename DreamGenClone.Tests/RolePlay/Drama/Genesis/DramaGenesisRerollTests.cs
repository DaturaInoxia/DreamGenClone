using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.RolePlay.Drama.Genesis;

namespace DreamGenClone.Tests.RolePlay.Drama.Genesis;

/// <summary>
/// T-S2-56 / B-193 8.2: the genesis service's section re-roll. It rebuilds a candidate draft on the section's own seeded
/// reroll stream (with a fresh <c>DramaGenesis</c> proposal, so open origins stay filled) and persists only that section;
/// every other section and the session seed value stay exactly as the draft had them.
/// </summary>
public sealed class DramaGenesisRerollTests
{
    private const string SessionId = "session-1";
    private const string ScenarioId = GenesisTestData.ScenarioId;

    private static DramaGenesisService CreateService(DramaTestDb db)
        => new(
            db.Sessions,
            db.Journal,
            new FillingGenesisClient(),
            new CapturingDebugSink(),
            new GenesisCatalogBuilder(db.Catalog));

    private static async Task SeedCatalogAsync(DramaTestDb db)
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

        var settings = GenesisTestData.Settings();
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

    private static string Serialize<T>(T value) => JsonSerializer.Serialize(value, DramaJson.Options);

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
                "call-" + Guid.NewGuid().ToString("N"),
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
