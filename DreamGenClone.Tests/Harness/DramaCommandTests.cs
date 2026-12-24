using System.Text.Json;
using System.Reflection;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay;
using DreamGenClone.SessionHarness;
using DreamGenClone.SessionHarness.Drama;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama;
using DreamGenClone.Tests.RolePlay.Drama.FirstRun;
using DreamGenClone.Tests.RolePlay.Drama.Genesis;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.RolePlay;
using Microsoft.Extensions.Logging.Abstractions;

namespace DreamGenClone.Tests.Harness;

/// <summary>
/// T-S2-62: the offline half of the <c>drama</c> harness command. It parses as a first-class command, runs an auto-play
/// over a temp database with the deterministic fake completion client, prints the G2 report, and returns a non-zero exit
/// when a session cannot start or play.
/// </summary>
public sealed class DramaCommandTests
{

    [Fact]
    public async Task LiveSession_PinsSourceGenesisAndCreatesASeparateVisibleHeader()
    {
        await using var harness = await FirstRunFixture.CreateAsync(autoAcceptGenesis: false);
        var db = harness.Db;
        await PrepareAcceptedGenesisAsync(harness);
        var currentEngine = await db.Catalog.GetCurrentAsync(CatalogKinds.EngineSettings, FirstRunFixture.EngineSettingsId);
        Assert.NotNull(currentEngine);
        await db.Catalog.SeedAsync(currentEngine with { PayloadHash = "upgraded-engine" });
        await harness.Service.RepinAsync(FirstRunFixture.SessionId);
        var sessions = new SessionService(db.PersistenceOptions, NullLogger<SessionService>.Instance);
        var services = new DramaHarnessServices(
            harness.Service, db.Sessions, db.Journal, harness.Replayer, sessions,
            new RolePlayStateRepository(db.PersistenceOptions));
        var sourceBefore = await db.Sessions.GetSessionAsync(FirstRunFixture.SessionId);
        var seedBefore = await db.Sessions.GetSeedAsync(FirstRunFixture.SessionId);
        Assert.NotNull(seedBefore);
        var outDir = NewOutputDirectory();
        try
        {
            var paths = HarnessRunPaths.Create(TestRepositoryRoot.Find(), "live-test", outDir);
            var sessionId = await HarnessCommands.CreateLiveSessionAsync(
                services, FirstRunFixture.SessionId, paths, new StringWriter(), CancellationToken.None);

            Assert.NotEqual(FirstRunFixture.SessionId, sessionId);
            Assert.Equal(sessionId, await File.ReadAllTextAsync(Path.Combine(outDir, "session-id.txt")));
            var header = await sessions.LoadRolePlaySessionAsync(sessionId);
            Assert.NotNull(header);
            Assert.Equal(RolePlayEngineKind.Drama, header.EngineKind);
            Assert.Equal(FirstRunFixture.SessionId, header.ParentSessionId);
            var pinned = await db.Sessions.GetSeedAsync(sessionId);
            Assert.NotNull(pinned);
            var sourceSeed = JsonSerializer.Deserialize<GenesisSeed>(seedBefore.SeedJson, DramaJson.Options);
            var newSeed = JsonSerializer.Deserialize<GenesisSeed>(pinned.SeedJson, DramaJson.Options);
            Assert.NotNull(sourceSeed);
            Assert.NotNull(newSeed);
            Assert.Equal(FirstRunFixture.SessionId, newSeed.DerivedFromSessionId);
            Assert.Equal(JsonSerializer.Serialize(sourceSeed.Agents, DramaJson.Options),
                JsonSerializer.Serialize(newSeed.Agents, DramaJson.Options));
            Assert.NotEqual(sourceBefore!.PinnedCatalogJson, JsonSerializer.Serialize(newSeed.PinnedCatalog, DramaJson.Options));
            var newSession = await db.Sessions.GetSessionAsync(sessionId);
            Assert.NotNull(newSession);
            Assert.Equal(sourceBefore.PinnedCatalogJson, newSession.PinnedCatalogJson);
            Assert.Equal(sourceBefore, await db.Sessions.GetSessionAsync(FirstRunFixture.SessionId));
            Assert.Equal(seedBefore, await db.Sessions.GetSeedAsync(FirstRunFixture.SessionId));

            await HarnessCommands.ValidateLiveResumeAsync(services, sessionId, 40, CancellationToken.None);
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                HarnessCommands.ValidateLiveResumeAsync(services, sessionId, 41, CancellationToken.None));
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                HarnessCommands.ValidateLiveResumeAsync(services, FirstRunFixture.SessionId, 1, CancellationToken.None));
            await db.Sessions.UpsertSessionAsync(newSession with { HeadStepIndex = 1, ProjectionStepIndex = 1 });
            await HarnessCommands.ValidateLiveResumeAsync(services, sessionId, 39, CancellationToken.None);
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                HarnessCommands.ValidateLiveResumeAsync(services, sessionId, 40, CancellationToken.None));
            await db.Sessions.UpsertSessionAsync(newSession with { HeadStepIndex = 1, ProjectionStepIndex = 0 });
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                HarnessCommands.ValidateLiveResumeAsync(services, sessionId, 1, CancellationToken.None));

            var upgradedEngine = await db.Catalog.GetCurrentAsync(CatalogKinds.EngineSettings, FirstRunFixture.EngineSettingsId);
            Assert.NotNull(upgradedEngine);
            await db.Catalog.SeedAsync(upgradedEngine with { PayloadHash = "later-engine" });
            var mismatchDir = Path.Combine(outDir, "mismatch");
            var mismatchPaths = HarnessRunPaths.Create(TestRepositoryRoot.Find(), "live-test-mismatch", mismatchDir);
            var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                HarnessCommands.CreateLiveSessionAsync(
                    services, FirstRunFixture.SessionId, mismatchPaths, new StringWriter(), CancellationToken.None));
            Assert.Contains("differs from source session", error.Message, StringComparison.Ordinal);
            var mismatchSessionId = await File.ReadAllTextAsync(Path.Combine(mismatchDir, "session-id.txt"));
            Assert.NotNull(await sessions.LoadRolePlaySessionAsync(mismatchSessionId));
            Assert.Equal(0, (await db.Sessions.GetSessionAsync(mismatchSessionId))!.HeadStepIndex);
            Assert.Equal(sourceBefore, await db.Sessions.GetSessionAsync(FirstRunFixture.SessionId));
            Assert.Equal(seedBefore, await db.Sessions.GetSeedAsync(FirstRunFixture.SessionId));
        }
        finally
        {
            TryDelete(outDir);
        }
    }

    [Fact]
    public async Task Drama_LiveNewSession_RejectsOtherDatabasesBeforeStartingHost()
    {
        await using var db = await DramaTestDb.CreateAsync();
        var command = new DramaCommand(db.DbPath, "source", 1, 40, Scripted: false, Out: null, LiveNewSession: true);

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            HarnessCommands.RunDramaAsync(TestRepositoryRoot.Find(), command, CancellationToken.None));

        Assert.Contains("development database", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Drama_LiveFreshGenesisSituationAndCompare_RejectOtherDatabasesBeforeStartingHost()
    {
        await using var db = await DramaTestDb.CreateAsync();
        var outDir = NewOutputDirectory();
        try
        {
            var dramaFresh = new DramaCommand(
                db.DbPath, string.Empty, 1, 10, Scripted: false, Out: outDir,
                LiveFreshGenesis: true, Scenario: "The Party", Seed: 42);
            var err1 = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                HarnessCommands.RunDramaAsync(TestRepositoryRoot.Find(), dramaFresh, CancellationToken.None));
            Assert.Contains("development database", err1.Message, StringComparison.Ordinal);

            var createFresh = new DramaCreateCommand(
                db.DbPath, outDir, 1, 10, 42, "The Party", null, null, [], LiveFreshGenesis: true);
            var err2 = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                HarnessCommands.RunDramaCreateAsync(TestRepositoryRoot.Find(), createFresh, CancellationToken.None));
            Assert.Contains("development database", err2.Message, StringComparison.Ordinal);

            var sitLive = new DramaSituationCommand(
                db.DbPath, SituationHarnessEvaluator.CaseObliviousHusband, 10, outDir, seed: 42, live: true);
            var err3 = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                HarnessCommands.RunDramaAsync(TestRepositoryRoot.Find(), sitLive, CancellationToken.None));
            Assert.Contains("development database", err3.Message, StringComparison.Ordinal);

            var compareLive = new DramaCompareCommand(
                db.DbPath, outDir, "The Party", 42, 10, "husband",
                new DramaActorPresetSpec("husband", PersonalityPresetId: "husband.oblivious"),
                new DramaActorPresetSpec("husband", PersonalityPresetId: "husband.watchful"),
                live: true);
            var err4 = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                HarnessCommands.RunDramaAsync(TestRepositoryRoot.Find(), compareLive, CancellationToken.None));
            Assert.Contains("development database", err4.Message, StringComparison.Ordinal);
        }
        finally
        {
            TryDelete(outDir);
        }
    }

    [Fact]
    public async Task DramaSituation_FreshGenesisScripted_AndDramaCompareScripted_RejectBeforeStartingHost()
    {
        await using var db = await DramaTestDb.CreateAsync();
        var outDir = NewOutputDirectory();
        try
        {
            var freshSitScripted = new DramaSituationCommand(
                db.DbPath, SituationHarnessEvaluator.CaseObliviousHusband, 10, outDir, seed: 42, scripted: true);
            var sitErr = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                HarnessCommands.RunDramaAsync(TestRepositoryRoot.Find(), freshSitScripted, CancellationToken.None));
            Assert.Contains("--scripted", sitErr.Message, StringComparison.Ordinal);
            Assert.Contains(SituationHarnessEvaluator.CasePinnedGenesisRegression, sitErr.Message, StringComparison.Ordinal);

            var compareScripted = new DramaCompareCommand(
                db.DbPath, outDir, "The Party", 42, 10, "husband",
                new DramaActorPresetSpec("husband", PersonalityPresetId: "husband.oblivious"),
                new DramaActorPresetSpec("husband", PersonalityPresetId: "husband.watchful"),
                scripted: true);
            var cmpErr = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                HarnessCommands.RunDramaAsync(TestRepositoryRoot.Find(), compareScripted, CancellationToken.None));
            Assert.Contains("--scripted", cmpErr.Message, StringComparison.Ordinal);
        }
        finally
        {
            TryDelete(outDir);
        }
    }

    [Fact]
    public async Task DramaSituation_PinnedGenesisRegression_Scripted_RunsOfflineWithoutLiveHost()
    {
        await using var harness = await FirstRunFixture.CreateAsync(autoAcceptGenesis: false);
        await PreparePlayableOfflineSessionAsync(harness);
        var outDir = NewOutputDirectory();
        try
        {
            var command = new DramaSituationCommand(
                harness.Db.DbPath,
                SituationHarnessEvaluator.CasePinnedGenesisRegression,
                maxSteps: 2,
                outDir,
                seed: 20261223L,
                session: FirstRunFixture.SessionId,
                scripted: true);
            var writer = new StringWriter();

            var exit = await HarnessCommands.RunDramaAsync(
                TestRepositoryRoot.Find(),
                command,
                CancellationToken.None,
                writer);

            var evalJsonPath = Path.Combine(outDir, "situation-evaluation.json");
            Assert.True(File.Exists(evalJsonPath), writer.ToString());
            Assert.True(File.Exists(Path.Combine(outDir, "situation-evaluation.md")));
            var evalJson = await File.ReadAllTextAsync(evalJsonPath);
            Assert.True(exit == 0, $"Expected exit 0, got {exit}. Output: {writer} | Evaluation: {evalJson}");
            using var doc = JsonDocument.Parse(evalJson);
            Assert.Equal((int)SituationVerdict.Pass, doc.RootElement.GetProperty("verdict").GetInt32());
            Assert.Contains("PASS", doc.RootElement.GetProperty("summary").GetString()!, StringComparison.Ordinal);
            Assert.Equal(SituationHarnessEvaluator.CasePinnedGenesisRegression, doc.RootElement.GetProperty("caseId").GetString());
        }
        finally
        {
            TryDelete(outDir);
        }
    }

    private static async Task PreparePlayableOfflineSessionAsync(FirstRunHarness harness)
    {
        var db = harness.Db;
        foreach (var character in GenesisTestData.Characters())
        {
            var profile = new SpeechProfile(0, 3, 0, 2, SpeechAdoration.None, SpeechHusbandReference.None);
            await db.Catalog.SeedAsync(new DramaCatalogEntry(
                CatalogKinds.CharacterDefinition, character.Key, 0, "Global", DramaCatalogStatus.Active,
                DramaCatalogOrigin.ContentPack, "test", character.Key, "test fixture", "[]",
                JsonSerializer.Serialize(character.Value with { SpeechProfile = profile }, DramaJson.Options),
                "speech-" + character.Key, DateTime.UtcNow, "seeder:test"));
        }

        foreach (var (id, payload) in DramaFixtures.BudgetPolicies())
        {
            await db.Catalog.SeedAsync(new DramaCatalogEntry(
                CatalogKinds.ActBudgetPolicy, id, 0, "Global", DramaCatalogStatus.Active,
                DramaCatalogOrigin.ContentPack, "test", id, "test fixture", "[]",
                JsonSerializer.Serialize(payload, DramaJson.Options), "budget-" + id, DateTime.UtcNow, "seeder:test"));
        }

        foreach (var (id, payload) in DramaFixtures.BudgetPolicyPackets())
        {
            await db.Catalog.SeedAsync(new DramaCatalogEntry(
                CatalogKinds.ActBudgetPolicyPacket, id, 0, "Global", DramaCatalogStatus.Active,
                DramaCatalogOrigin.ContentPack, "test", id, "test fixture", "[]",
                JsonSerializer.Serialize(payload, DramaJson.Options), "packet-" + id, DateTime.UtcNow, "seeder:test"));
        }

        for (var rung = 1; rung <= 5; rung++)
        {
            var rungId = rung.ToString(System.Globalization.CultureInfo.InvariantCulture);
            await db.Catalog.SeedAsync(new DramaCatalogEntry(
                CatalogKinds.IntensityRung, rungId, 0, "Global", DramaCatalogStatus.Active,
                DramaCatalogOrigin.ContentPack, "test", "Rung " + rungId, "test fixture", "[]",
                JsonSerializer.Serialize(new IntensityRung(
                    rung, "Rung " + rungId,
                    new IntensityDirectives("scene", "prose", "voice", "tone", "focus", "heat"),
                    [], [], "Committed", SpeechExplicitnessCeiling: 3), DramaJson.Options),
                "rung-speech-" + rungId, DateTime.UtcNow, "seeder:test"));
        }

        foreach (var ep in DreamGenClone.Tests.RolePlay.Drama.Director.EncounterPolicyResolverTests.Policies())
        {
            await db.Catalog.SeedAsync(new DramaCatalogEntry(
                CatalogKinds.EncounterPolicy, ep.Id, 0, "Global", DramaCatalogStatus.Active,
                DramaCatalogOrigin.ContentPack, "test", ep.Id, "test fixture", "[]",
                JsonSerializer.Serialize(ep, DramaJson.Options), "ep-" + ep.Id, DateTime.UtcNow, "seeder:test"));
        }

        var factTypeDir = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "FactType");
        foreach (var file in Directory.GetFiles(factTypeDir, "*.md"))
        {
            var ftPack = DreamGenClone.Infrastructure.RolePlay.Drama.Catalog.ContentPackFormat.ReadEntry(
                await File.ReadAllTextAsync(file));
            await db.Catalog.SeedAsync(new DramaCatalogEntry(
                CatalogKinds.FactType, ftPack.EntryId, 0, "Global", DramaCatalogStatus.Active,
                DramaCatalogOrigin.ContentPack, "test", ftPack.Title, "test fixture", "[]",
                ftPack.PayloadJson, "ft-" + ftPack.EntryId, DateTime.UtcNow, "seeder:test"));
        }

        var dimBandsPack = DreamGenClone.Infrastructure.RolePlay.Drama.Catalog.ContentPackFormat.ReadEntry(
            await File.ReadAllTextAsync(Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Vocabulary", "dimension-bands.md")));
        await db.Catalog.SeedAsync(new DramaCatalogEntry(
            CatalogKinds.Vocabulary, dimBandsPack.EntryId, 0, "Global", DramaCatalogStatus.Active,
            DramaCatalogOrigin.ContentPack, "test", dimBandsPack.Title, "test fixture", "[]",
            dimBandsPack.PayloadJson, "vocab-dimension-bands", DateTime.UtcNow, "seeder:test"));

        var setupEntry = await db.Catalog.GetCurrentAsync(CatalogKinds.ScenarioSetup, "setup");
        Assert.NotNull(setupEntry);
        var currentSetup = JsonSerializer.Deserialize<ScenarioSetup>(setupEntry!.PayloadJson, DramaJson.Options)!;
        var enrichedSetup = currentSetup with
        {
            Locations = currentSetup.Locations
                .Select(loc => loc with { EncounterRisk = loc.EncounterRisk ?? 20m, RiskNote = loc.RiskNote ?? "Fixture room." })
                .ToList(),
        };
        await db.Catalog.SeedAsync(setupEntry with
        {
            Version = 0,
            PayloadJson = JsonSerializer.Serialize(enrichedSetup, DramaJson.Options),
            PayloadHash = "setup-with-risk",
        });

        var existingHeader = await db.Sessions.GetSessionAsync(FirstRunFixture.SessionId);
        Assert.NotNull(existingHeader);
        await db.Sessions.UpsertSessionAsync(existingHeader! with { EngineSchemaVersion = 2 });

        await harness.Service.AutoAcceptGenesisAsync(FirstRunFixture.SessionId);
    }

    [Fact]
    public async Task Drama_UnplayableSession_ReturnsNonZeroAndReportsTheCrash()
    {
        await using var db = await DramaTestDb.CreateAsync();
        var now = DateTime.UtcNow;
        var settings = new SessionSettings(
            [],
            0m,
            1m,
            new IntensitySettings(1, 5, null),
            new SortedDictionary<string, AgentControl>(StringComparer.Ordinal),
            "none",
            GenesisMode.Review,
            false);
        await db.Sessions.UpsertSessionAsync(new DramaSessionRecord(
            "failing-session",
            FirstRunFixture.ScenarioId,
            DramaSessionStatus.Genesis,
            7,
            "{}",
            JsonSerializer.Serialize(settings, DramaJson.Options),
            -1,
            null,
            -1,
            null,
            now,
            now));

        var outDir = NewOutputDirectory();
        try
        {
            var command = new DramaCommand(db.DbPath, "failing-session", 1, 4, Scripted: true, Out: outDir);
            var writer = new StringWriter();

            var exit = await HarnessCommands.RunDramaAsync(
                TestRepositoryRoot.Find(),
                command,
                CancellationToken.None,
                writer);

            Assert.NotEqual(0, exit);
            using var document = JsonDocument.Parse(writer.ToString());
            var runs = document.RootElement.GetProperty("runs");
            Assert.Equal(1, runs.GetArrayLength());
            var run = runs[0];
            Assert.True(run.GetProperty("crashed").GetBoolean());
            Assert.False(run.GetProperty("completed").GetBoolean());
            Assert.Contains("genesis", run.GetProperty("error").GetString()!, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            TryDelete(outDir);
        }
    }

    [Fact]
    public async Task Drama_CrashReport_PreservesCommittedGenesisAndActualStatus()
    {
        await using var harness = await FirstRunFixture.CreateAsync(autoAcceptGenesis: false);
        await PrepareAcceptedGenesisAsync(harness);
        var sessions = new SessionService(harness.Db.PersistenceOptions, NullLogger<SessionService>.Instance);
        var services = new DramaHarnessServices(
            DispatchProxy.Create<IDramaSessionService, ThrowingSessionProxy>(),
            harness.Db.Sessions, harness.Db.Journal, harness.Replayer, sessions,
            new RolePlayStateRepository(harness.Db.PersistenceOptions));
        var session = await harness.Db.Sessions.GetSessionAsync(FirstRunFixture.SessionId);
        Assert.NotNull(session);

        var report = await DramaRunner.RunAsync(services, FirstRunFixture.SessionId, 1, 1, false, "crash-test");

        var run = Assert.Single(report.Runs);
        Assert.True(run.Crashed);
        Assert.Equal(session.Status.ToString(), run.Status);
        Assert.Equal(1, run.CommittedSteps);
        Assert.True(run.GenesisStepPresent);
        Assert.Equal(session.HeadStateHash, run.HeadStateHash);
        Assert.Contains("simulated step failure", run.Error, StringComparison.Ordinal);
    }

    public class ThrowingSessionProxy : DispatchProxy
    {
        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
            => throw new InvalidOperationException($"simulated step failure in {targetMethod?.Name}");
    }

    private static async Task PrepareAcceptedGenesisAsync(FirstRunHarness harness)
    {
        var db = harness.Db;
        foreach (var character in GenesisTestData.Characters())
        {
            var profile = new SpeechProfile(0, 3, 0, 2, SpeechAdoration.None, SpeechHusbandReference.None);
            await db.Catalog.SeedAsync(new DramaCatalogEntry(
                CatalogKinds.CharacterDefinition, character.Key, 0, "Global", DramaCatalogStatus.Active,
                DramaCatalogOrigin.ContentPack, "test", character.Key, "test fixture", "[]",
                JsonSerializer.Serialize(character.Value with { SpeechProfile = profile }, DramaJson.Options),
                "speech-" + character.Key, DateTime.UtcNow, "seeder:test"));
        }
        var engine = GenesisTestData.Engine() with
        {
            AdvanceResponse = DramaFixtures.AdvanceResponsePolicy(),
            Finish = DramaFixtures.FinishPolicy(),
        };
        await db.Catalog.SeedAsync(new DramaCatalogEntry(
            CatalogKinds.EngineSettings, FirstRunFixture.EngineSettingsId, 0, "Global", DramaCatalogStatus.Active,
            DramaCatalogOrigin.ContentPack, "test", "engine", "test fixture", "[]",
            JsonSerializer.Serialize(engine, DramaJson.Options), "current-engine", DateTime.UtcNow, "seeder:test"));
        await harness.Service.AutoAcceptGenesisAsync(FirstRunFixture.SessionId);
    }

    private static string NewOutputDirectory()
        => Path.Combine(Path.GetTempPath(), $"drama-harness-command-{Guid.NewGuid():N}");

    private static void TryDelete(string directory)
    {
        try
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
        catch (IOException)
        {
            // A leftover temp directory never fails the test; the run already produced its report.
        }
    }
}
