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

    [Fact]
    public async Task RerollAgents_KeepsEveryOtherSectionAndTheSessionSeed()
    {
        await using var db = await DramaTestDb.CreateAsync();
        await SeedCatalogAsync(db);
        var service = CreateService(db);
        var draft = await service.CreateGenesisDraftAsync(SessionId);

        var rerolled = await service.RerollSectionAsync(SessionId, GenesisReviewSection.Agents);

        Assert.Null(rerolled.AcceptedBy);
        Assert.Equal(draft.SeedValue, rerolled.SeedValue);
        Assert.Equal(draft.SessionId, rerolled.SessionId);
        Assert.Equal(draft.Agents.Count, rerolled.Agents.Count);

        Assert.Equal(Serialize(draft.Dyads), Serialize(rerolled.Dyads));
        Assert.Equal(Serialize(draft.Couples), Serialize(rerolled.Couples));
        Assert.Equal(Serialize(draft.Backstory), Serialize(rerolled.Backstory));
        Assert.Equal(Serialize(draft.Reasons), Serialize(rerolled.Reasons));
        Assert.Equal(Serialize(draft.Arrangement), Serialize(rerolled.Arrangement));

        var marker = Assert.Single(
            rerolled.Draws.Where(draw => draw.StreamName == GenesisSectionReroll.StreamName(GenesisReviewSection.Agents)));
        Assert.Equal(0L, marker.Index);

        var record = await db.Sessions.GetSeedAsync(SessionId);
        Assert.NotNull(record);
        Assert.Equal(GenesisSeedStatus.Draft, record!.Status);

        // The section re-roll is persisted, not merely returned.
        var persisted = await service.GetGenesisDraftAsync(SessionId);
        Assert.NotNull(persisted);
        Assert.Equal(Serialize(rerolled.Agents), Serialize(persisted!.Agents));
    }

    [Fact]
    public async Task RerollRelationships_KeepsThePairsOpenOriginsFilled()
    {
        await using var db = await DramaTestDb.CreateAsync();
        await SeedCatalogAsync(db);
        var service = CreateService(db);
        var draft = await service.CreateGenesisDraftAsync(SessionId);

        var rerolled = await service.RerollSectionAsync(SessionId, GenesisReviewSection.Dyads);

        var openPair = rerolled.Dyads.Single(dyad =>
            string.Equals(dyad.A, GenesisTestData.Becky, StringComparison.Ordinal)
            && string.Equals(dyad.B, GenesisTestData.Dean, StringComparison.Ordinal));
        Assert.Equal(GenesisTestData.OriginPreset, openPair.OriginTypeId);

        Assert.Equal(Serialize(draft.Agents), Serialize(rerolled.Agents));
        Assert.Equal(Serialize(draft.Couples), Serialize(rerolled.Couples));
        Assert.Equal(Serialize(draft.Backstory), Serialize(rerolled.Backstory));
        Assert.Equal(draft.SeedValue, rerolled.SeedValue);
    }

    [Fact]
    public async Task RerollTwice_AdvancesTheSectionsAttempt()
    {
        await using var db = await DramaTestDb.CreateAsync();
        await SeedCatalogAsync(db);
        var service = CreateService(db);
        await service.CreateGenesisDraftAsync(SessionId);

        await service.RerollSectionAsync(SessionId, GenesisReviewSection.Couples);
        var second = await service.RerollSectionAsync(SessionId, GenesisReviewSection.Couples);

        var markers = second.Draws
            .Where(draw => draw.StreamName == GenesisSectionReroll.StreamName(GenesisReviewSection.Couples))
            .OrderBy(draw => draw.Index)
            .ToList();
        Assert.Equal(2, markers.Count);
        Assert.Equal(0L, markers[0].Index);
        Assert.Equal(1L, markers[1].Index);
    }

    [Fact]
    public async Task RerollAfterAccept_IsRejected()
    {
        await using var db = await DramaTestDb.CreateAsync();
        await SeedCatalogAsync(db);
        var service = CreateService(db);
        await service.CreateGenesisDraftAsync(SessionId);
        await service.AcceptGenesisAsync(SessionId);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.RerollSectionAsync(SessionId, GenesisReviewSection.Agents));
    }

    [Fact]
    public async Task AcceptAfterReview_WritesStepZeroAndMarksTheSessionReady()
    {
        await using var db = await DramaTestDb.CreateAsync();
        await SeedCatalogAsync(db);
        var service = CreateService(db);
        await service.CreateGenesisDraftAsync(SessionId);
        await service.RerollSectionAsync(SessionId, GenesisReviewSection.Agents);

        var accepted = await service.AcceptGenesisAsync(SessionId);

        Assert.Equal("Operator", accepted.AcceptedBy);
        var steps = await db.Journal.LoadCommittedStepsAsync(SessionId);
        var stepZero = Assert.Single(steps);
        Assert.Equal(0, stepZero.StepIndex);
        Assert.Equal(DramaStepKind.Genesis, stepZero.Kind);

        var session = await db.Sessions.GetSessionAsync(SessionId);
        Assert.NotNull(session);
        Assert.Equal(DramaSessionStatus.Ready, session!.Status);
        Assert.Equal(stepZero.StateHashAfter, session.HeadStateHash);
    }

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
