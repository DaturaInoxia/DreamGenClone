using System.Reflection;
using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.ModelManager;
using DreamGenClone.Application.RolePlay;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Application.StoryAnalysis.Abstractions;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.StoryAnalysis;
using DreamGenClone.Infrastructure.RolePlay;
using DreamGenClone.Infrastructure.RolePlay.Drama.Llm;
using DreamGenClone.SessionHarness;
using DreamGenClone.SessionHarness.Drama;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama;
using DreamGenClone.Tests.RolePlay.Drama.Director;
using DreamGenClone.Tests.RolePlay.Drama.Genesis;
using DreamGenClone.Tests.RolePlay.Drama.Llm;
using DreamGenClone.Tests.RolePlay.Drama.Orchestration;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Genesis;
using DreamGenClone.Web.Application.RolePlay.Drama.Journal;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.RolePlay.Drama.Projection;
using DreamGenClone.Web.Application.Scenarios;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.RolePlay;
using DreamGenClone.Web.Domain.Scenarios;
using Microsoft.Extensions.Logging.Abstractions;

namespace DreamGenClone.Tests.Harness;

/// <summary>
/// D-527 Phase 7 Slice 7B (I-66, Handoff 09 §5.2-§5.3): in-memory / temp-SQLite tests proving:
/// <list type="number">
/// <item>Concrete <c>--actor-preset</c> targets Dean (<c>other:1</c>) and Sam (<c>other:2</c> / concrete GUID)
/// independently with distinct presets &amp; 4-axis speech pins (zero <c>Role == "other"</c> broadcast!);</item>
/// <item>Legacy <c>--other-personality</c> remains backward-compatible on a 1-man cast and fails fast on a 2+ man cast;</item>
/// <item><c>--add-other</c> adds an active library character to the session snapshot without mutating catalog <c>ScenarioSetup</c>;</item>
/// <item><c>--introduce-other</c> executes real <see cref="IDramaSessionService.AdmitOtherManAsync"/> cleanly;</item>
/// <item><see cref="GenesisValidationGate"/> passes a valid session and returns <c>GenesisValidationFailed</c> on missing
/// <c>EncounterPolicy</c> pin (I-57), mismatched preset ref, out-of-range dimension, missing dyad origin, or step-0 hash mismatch.</item>
/// </list>
/// </summary>
public sealed class DramaCreateRunnerTests
{
    private const string ScenarioId = GenesisTestData.ScenarioId;
    private const string SamGuid = "4684be8f-73d4-4599-bd9b-3369eddba7d3";
    private const string SamDefId = "char.sam";
    private const string MarcusGuid = "9c3d4185-5b0d-4b88-b9f3-2d62fa451099";
    private const string MarcusDefId = "char.marcus";
    private const string DominantPresetId = "om.dominant";
    private const string HighLibidoPresetId = "sexself.high-libido";
    private const string FriendOriginId = "origin.wife-friend";

    [Fact]
    public void ResolveActorPresetOverrides_TwoOtherMen_AppliesDistinctPresetsAndRejectsAmbiguousLegacyFlag()
    {
        var twoManCast = new List<CastMember>
        {
            new(GenesisTestData.Becky, "Becky", "char.becky", DramaRoles.Wife, CastControl.Engine, true, []),
            new(GenesisTestData.Ken, "Ken", "char.ken", DramaRoles.Husband, CastControl.Engine, true, []),
            new(GenesisTestData.Dean, "Dean", "char.dean", DramaRoles.Other, CastControl.Engine, true, []),
            new(SamGuid, "Sam", SamDefId, DramaRoles.Other, CastControl.Engine, true, []),
        };

        // 1. Concrete slot + GUID targeting gives Dean and Sam completely independent presets & speech pins!
        var command = new DramaCreateCommand(
            "db.db", "out", 1, 5, 101L, "The Party", null, null, [],
            ActorPresets:
            [
                new DramaActorPresetSpec("other:1", PersonalityPresetId: GenesisTestData.OtherManPreset, SpeechVocal: 2, SpeechHusbandReference: SpeechHusbandReference.Mention),
                new DramaActorPresetSpec(SamGuid, PersonalityPresetId: DominantPresetId, SexualSelfPresetId: HighLibidoPresetId, SpeechVocal: 4, SpeechExplicit: 3, SpeechAdoration: SpeechAdoration.Adore, SpeechHusbandReference: SpeechHusbandReference.Claim),
            ]);

        var resolved = DramaCreateRunner.ResolveActorPresetOverrides(twoManCast, command);
        Assert.Equal(2, resolved.Count);
        Assert.Equal(GenesisTestData.OtherManPreset, resolved[GenesisTestData.Dean].PersonalityPresetId);
        Assert.Null(resolved[GenesisTestData.Dean].SexualSelfPresetId);
        Assert.Equal(2, resolved[GenesisTestData.Dean].SpeechVocal);
        Assert.Equal(SpeechHusbandReference.Mention, resolved[GenesisTestData.Dean].SpeechHusbandReference);

        Assert.Equal(DominantPresetId, resolved[SamGuid].PersonalityPresetId);
        Assert.Equal(HighLibidoPresetId, resolved[SamGuid].SexualSelfPresetId);
        Assert.Equal(4, resolved[SamGuid].SpeechVocal);
        Assert.Equal(3, resolved[SamGuid].SpeechExplicit);
        Assert.Equal(SpeechAdoration.Adore, resolved[SamGuid].SpeechAdoration);
        Assert.Equal(SpeechHusbandReference.Claim, resolved[SamGuid].SpeechHusbandReference);

        // 2. Ambiguous --other-personality on a 2-man cast FAILS FAST (never silently broadcasts!).
        var ambiguous = new DramaCreateCommand(
            "db.db", "out", 1, 5, 101L, "The Party", null, null, [],
            OtherPersonality: DominantPresetId);
        var ex = Assert.Throws<DramaConfigurationException>(() => DramaCreateRunner.ResolveActorPresetOverrides(twoManCast, ambiguous));
        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("ambiguous", ex.Message, StringComparison.OrdinalIgnoreCase);

        // 3. Backward-compatible --other-personality on a 1-man cast binds unambiguously to Dean!
        var oneManCast = twoManCast.Take(3).ToList();
        var singleResolved = DramaCreateRunner.ResolveActorPresetOverrides(oneManCast, ambiguous);
        Assert.Single(singleResolved);
        Assert.Equal(DominantPresetId, singleResolved[GenesisTestData.Dean].PersonalityPresetId);
    }

    [Fact]
    public async Task CreateHeaderAndApplyProfile_TwoMenWithDistinctActorPresets_PassesGenesisValidationGateWithoutMutatingCatalog()
    {
        await using var env = await RunnerTestEnv.CreateAsync(maxOtherMen: 3);
        var catalogBefore = await env.Db.Catalog.GetCurrentAsync(CatalogKinds.ScenarioSetup, ScenarioId);
        Assert.NotNull(catalogBefore);

        var outDir = NewTempDir();
        try
        {
            var paths = HarnessRunPaths.Create(TestRepositoryRoot.Find(), "create-test", outDir);
            var command = new DramaCreateCommand(
                env.Db.DbPath,
                outDir,
                Runs: 1,
                MaxSteps: 5,
                Seed: 20261223L,
                Scenario: "The Party",
                WifePersonality: null,
                WifeSexualSelf: null,
                WifeDimensions: [],
                AddedOthers: [new DramaAddOtherSpec(SamDefId, LocationId: "living-room", OriginTypeId: FriendOriginId)],
                ActorPresets:
                [
                    new DramaActorPresetSpec("other:1", PersonalityPresetId: GenesisTestData.OtherManPreset, SexualSelfPresetId: GenesisTestData.SexualSelfPreset, SpeechVocal: 1, SpeechHusbandReference: SpeechHusbandReference.None),
                    new DramaActorPresetSpec("other:2", PersonalityPresetId: DominantPresetId, SexualSelfPresetId: HighLibidoPresetId, SpeechVocal: 3, SpeechExplicit: 2, SpeechAdoration: SpeechAdoration.Praise, SpeechHusbandReference: SpeechHusbandReference.Mention),
                ]);

            var (sessionId, _, expectedIds, requestedOverrides) = await DramaCreateRunner.CreateHeaderAsync(
                env.Services, command, paths, env.Scenario, 0, 20261223L, new StringWriter(), CancellationToken.None);

            // Catalog ScenarioSetup row in SQLite is completely UNTOUCHED!
            var catalogAfter = await env.Db.Catalog.GetCurrentAsync(CatalogKinds.ScenarioSetup, ScenarioId);
            Assert.Equal(catalogBefore!.Version, catalogAfter!.Version);
            Assert.Equal(catalogBefore.PayloadJson, catalogAfter.PayloadJson);

            await env.Services.Sessions.CreateGenesisDraftAsync(sessionId);
            await DramaCreateRunner.ApplyProfileAsync(env.Services, sessionId, command, CancellationToken.None);
            var accepted = await env.Services.Sessions.AcceptGenesisAsync(sessionId);

            // Dean (other:1) and Sam (other:2) landed completely independent presets and speech pins!
            var dean = accepted.Agents.Single(a => a.AgentId == GenesisTestData.Dean);
            var sam = accepted.Agents.Single(a => a.AgentId == SamGuid);
            Assert.Equal(GenesisTestData.OtherManPreset, dean.PresetRefs.Personality);
            Assert.Equal(GenesisTestData.SexualSelfPreset, dean.PresetRefs.SexualSelf);
            Assert.Equal(1, dean.SpeechVocal);
            Assert.Equal(SpeechHusbandReference.None, dean.SpeechHusbandReference);

            Assert.Equal(DominantPresetId, sam.PresetRefs.Personality);
            Assert.Equal(HighLibidoPresetId, sam.PresetRefs.SexualSelf);
            Assert.Equal(3, sam.SpeechVocal);
            Assert.Equal(2, sam.SpeechExplicit);
            Assert.Equal(SpeechAdoration.Praise, sam.SpeechAdoration);
            Assert.Equal(SpeechHusbandReference.Mention, sam.SpeechHusbandReference);

            // Mandatory GenesisValidationGate passes all 5 checks!
            var validation = await GenesisValidationGate.ValidateAsync(
                env.Services.SessionStore,
                env.Services.Journal,
                env.Services.Catalog,
                env.Services.Replayer,
                sessionId,
                new GenesisValidationExpectations(expectedIds, requestedOverrides));

            Assert.True(validation.Passed, string.Join(" | ", validation.Failures));
            Assert.Equal(GenesisValidationReport.VerdictPassed, validation.Verdict);
            Assert.Equal(5, validation.Checks.Count);
            Assert.All(validation.Checks, c => Assert.True(c.Passed, c.Detail));
        }
        finally
        {
            TryDelete(outDir);
        }
    }

    [Fact]
    public async Task CreateHeader_RemoveOtherAndAddOtherWithOriginOnTwoManCast_ExcludesRemovedManFromPairOrigins()
    {
        await using var env = await RunnerTestEnv.CreateAsync(maxOtherMen: 3);

        // Start from a 2-man catalog setup (Dean + Sam) and a 3rd library candidate Marcus so removeFirst == true!
        var setupEntry = await env.Db.Catalog.GetCurrentAsync(CatalogKinds.ScenarioSetup, ScenarioId);
        Assert.NotNull(setupEntry);
        var baseSetup = JsonSerializer.Deserialize<ScenarioSetup>(setupEntry!.PayloadJson, DramaJson.Options)!;
        var twoManSetup = SessionCastBuilder.AddOtherMan(
            baseSetup,
            new SessionOtherManAddition(SamGuid, "Sam", SamDefId, "living-room"),
            ScenarioId);
        await env.Db.Catalog.SeedAsync(setupEntry with
        {
            Version = 0,
            Title = "The Party (2 Men)",
            PayloadJson = JsonSerializer.Serialize(twoManSetup, DramaJson.Options),
            PayloadHash = "hash-two-men-setup",
        });

        var samCharEntry = await env.Db.Catalog.GetCurrentAsync(CatalogKinds.CharacterDefinition, SamDefId);
        var marcusDef = JsonSerializer.Deserialize<CharacterDefinition>(samCharEntry!.PayloadJson, DramaJson.Options)! with
        {
            Identity = new CharacterIdentity(CharacterIdentitySource.LegacyCharacterTemplate, MarcusGuid),
            Voice = "Warm, unhurried tenor.",
        };
        await Seed(env.Db, CatalogKinds.CharacterDefinition, MarcusDefId, marcusDef, "Global", "Marcus");

        var outDir = NewTempDir();
        try
        {
            var paths = HarnessRunPaths.Create(TestRepositoryRoot.Find(), "remove-add-origin-test", outDir);
            var command = new DramaCreateCommand(
                env.Db.DbPath,
                outDir,
                Runs: 1,
                MaxSteps: 5,
                Seed: 20261224L,
                Scenario: "The Party",
                WifePersonality: null,
                WifeSexualSelf: null,
                WifeDimensions: [],
                AddedOthers: [new DramaAddOtherSpec(MarcusDefId, LocationId: "living-room", OriginTypeId: FriendOriginId)],
                RemovedOthers: [GenesisTestData.Dean]);

            var (sessionId, _, expectedIds, requestedOverrides) = await DramaCreateRunner.CreateHeaderAsync(
                env.Services, command, paths, env.Scenario, 0, 20261224L, new StringWriter(), CancellationToken.None);

            Assert.DoesNotContain(GenesisTestData.Dean, expectedIds);
            Assert.Contains(SamGuid, expectedIds);
            Assert.Contains(MarcusGuid, expectedIds);

            await env.Services.Sessions.CreateGenesisDraftAsync(sessionId);
            await DramaCreateRunner.ApplyProfileAsync(env.Services, sessionId, command, CancellationToken.None);
            var accepted = await env.Services.Sessions.AcceptGenesisAsync(sessionId);

            Assert.DoesNotContain(accepted.Agents, a => a.AgentId == GenesisTestData.Dean);
            Assert.Contains(accepted.Agents, a => a.AgentId == SamGuid);
            Assert.Contains(accepted.Agents, a => a.AgentId == MarcusGuid);

            // Marcus must have explicit FriendOriginId pairs with Becky, Ken, and Sam — and ZERO references to removed Dean!
            Assert.DoesNotContain(accepted.Dyads, d => d.A == GenesisTestData.Dean || d.B == GenesisTestData.Dean);
            var marcusPartners = new[] { GenesisTestData.Becky, GenesisTestData.Ken, SamGuid };
            foreach (var partner in marcusPartners)
            {
                var dyad = accepted.Dyads.Single(d => d.A == partner && d.B == MarcusGuid);
                Assert.Equal(FriendOriginId, dyad.OriginTypeId);
            }

            var validation = await GenesisValidationGate.ValidateAsync(
                env.Services.SessionStore,
                env.Services.Journal,
                env.Services.Catalog,
                env.Services.Replayer,
                sessionId,
                new GenesisValidationExpectations(expectedIds, requestedOverrides));
            Assert.True(validation.Passed, string.Join(" | ", validation.Failures));
        }
        finally
        {
            TryDelete(outDir);
        }
    }

    [Fact]
    public async Task ExecuteIntroduction_CallsRealAdmitOtherManAsyncAndReplaysBitForBit()
    {
        await using var env = await RunnerTestEnv.CreateAsync(maxOtherMen: 3);
        var outDir = NewTempDir();
        try
        {
            var paths = HarnessRunPaths.Create(TestRepositoryRoot.Find(), "intro-test", outDir);
            var command = new DramaCreateCommand(
                env.Db.DbPath, outDir, 1, 5, 777L, "The Party", null, null, []);

            var (sessionId, _, _, _) = await DramaCreateRunner.CreateHeaderAsync(
                env.Services, command, paths, env.Scenario, 0, 777L, new StringWriter(), CancellationToken.None);
            await env.Services.Sessions.CreateGenesisDraftAsync(sessionId);
            await env.Services.Sessions.AcceptGenesisAsync(sessionId);

            // Admit Sam mid-session via DramaCreateRunner.ExecuteIntroductionAsync -> real AdmitOtherManAsync!
            var introSpec = HarnessCommandLine.ParseIntroduceOtherSpec(
                $"1={SamDefId}:personality={DominantPresetId},sexualSelf={HighLibidoPresetId},origin={FriendOriginId},location=living-room,vocal=2,husbandRef=Compare");
            var admitted = await DramaCreateRunner.ExecuteIntroductionAsync(
                env.Services, sessionId, introSpec, CancellationToken.None);

            Assert.Equal(1, admitted.StepIndex);
            Assert.Equal(SamGuid, admitted.AgentId);
            Assert.Equal(2, admitted.CurrentOtherManCount);

            var replay0 = await env.Services.Replayer.ReplayToAsync(sessionId, 0);
            var replay1 = await env.Services.Replayer.ReplayToAsync(sessionId, 1);
            Assert.False(replay0.State.Agents.ContainsKey(SamGuid));
            Assert.True(replay1.State.Agents.ContainsKey(SamGuid));
            Assert.Equal(admitted.StateHashAfter, replay1.StateHash);
        }
        finally
        {
            TryDelete(outDir);
        }
    }

    [Fact]
    public async Task GenesisValidationGate_RejectsMissingEncounterPolicyPin_I57Guard()
    {
        await using var env = await RunnerTestEnv.CreateAsync(maxOtherMen: 2);
        var sessionId = await CreateAcceptedBaselineSessionAsync(env);

        // Strip EncounterPolicy from PinnedCatalogJson (simulating I-57 pin gap!).
        var record = await env.Db.Sessions.GetSessionAsync(sessionId);
        var pins = JsonSerializer.Deserialize<SortedDictionary<string, SortedDictionary<string, int>>>(
            record!.PinnedCatalogJson, DramaJson.Options)!;
        pins.Remove(CatalogKinds.EncounterPolicy);
        await env.Db.Sessions.UpsertSessionAsync(record with
        {
            PinnedCatalogJson = JsonSerializer.Serialize(pins, DramaJson.Options),
        });

        var report = await GenesisValidationGate.ValidateAsync(
            env.Services.SessionStore, env.Services.Journal, env.Services.Catalog, env.Services.Replayer, sessionId);

        Assert.False(report.Passed);
        Assert.Equal(GenesisValidationReport.VerdictFailed, report.Verdict);
        Assert.Contains(report.Failures, f => f.Contains(CatalogKinds.EncounterPolicy, StringComparison.Ordinal));
    }

    [Fact]
    public async Task GenesisValidationGate_RejectsMismatchedPresetRef()
    {
        await using var env = await RunnerTestEnv.CreateAsync(maxOtherMen: 2);
        var sessionId = await CreateAcceptedBaselineSessionAsync(env);

        // Expect DominantPresetId on Dean when Dean actually landed OtherManPreset.
        var expectations = new GenesisValidationExpectations(
            RequestedPresetOverrides: new Dictionary<string, SessionPresetOverride>(StringComparer.Ordinal)
            {
                [GenesisTestData.Dean] = new SessionPresetOverride(DominantPresetId, null),
            });

        var report = await GenesisValidationGate.ValidateAsync(
            env.Services.SessionStore, env.Services.Journal, env.Services.Catalog, env.Services.Replayer, sessionId, expectations);

        Assert.False(report.Passed);
        Assert.Equal(GenesisValidationReport.VerdictFailed, report.Verdict);
        Assert.Contains(report.Failures, f => f.Contains(DominantPresetId, StringComparison.Ordinal) && f.Contains("genesis.presets", StringComparison.Ordinal));
    }

    [Fact]
    public async Task GenesisValidationGate_RejectsOutOfRangeDimension()
    {
        await using var env = await RunnerTestEnv.CreateAsync(maxOtherMen: 2);
        var sessionId = await CreateAcceptedBaselineSessionAsync(env);

        // Corrupt one sampled dimension on Dean directly in temp SQLite to test GenesisValidationGate detection.
        var seedRecord = await env.Db.Sessions.GetSeedAsync(sessionId);
        var seed = JsonSerializer.Deserialize<GenesisSeed>(seedRecord!.SeedJson, DramaJson.Options)!;
        var agents = seed.Agents.Select(a =>
        {
            if (a.AgentId != GenesisTestData.Dean) return a;
            var dims = new SortedDictionary<string, decimal>(a.Dimensions, StringComparer.Ordinal)
            {
                ["disposition.assertiveness"] = 99m, // GenesisTestData PersonalityPreset range is [40, 60]
            };
            return a with { Dimensions = dims };
        }).ToList();
        await OverwriteSeedJsonAsync(env.Db, sessionId, JsonSerializer.Serialize(seed with { Agents = agents }, DramaJson.Options));

        var report = await GenesisValidationGate.ValidateAsync(
            env.Services.SessionStore, env.Services.Journal, env.Services.Catalog, env.Services.Replayer, sessionId);

        Assert.False(report.Passed);
        Assert.Equal(GenesisValidationReport.VerdictFailed, report.Verdict);
        Assert.Contains(report.Failures, f => f.Contains("disposition.assertiveness", StringComparison.Ordinal) && f.Contains("outside preset", StringComparison.Ordinal));
    }

    [Fact]
    public async Task GenesisValidationGate_RejectsMissingDyadOrigin()
    {
        await using var env = await RunnerTestEnv.CreateAsync(maxOtherMen: 2);
        var sessionId = await CreateAcceptedBaselineSessionAsync(env);

        // Strip OriginTypeId from the (becky, dean) dyad directly in temp SQLite to test GenesisValidationGate detection.
        var seedRecord = await env.Db.Sessions.GetSeedAsync(sessionId);
        var seed = JsonSerializer.Deserialize<GenesisSeed>(seedRecord!.SeedJson, DramaJson.Options)!;
        var dyads = seed.Dyads.Select(d =>
            d.A == GenesisTestData.Becky && d.B == GenesisTestData.Dean
                ? d with { OriginTypeId = null }
                : d).ToList();
        await OverwriteSeedJsonAsync(env.Db, sessionId, JsonSerializer.Serialize(seed with { Dyads = dyads }, DramaJson.Options));

        var report = await GenesisValidationGate.ValidateAsync(
            env.Services.SessionStore, env.Services.Journal, env.Services.Catalog, env.Services.Replayer, sessionId);

        Assert.False(report.Passed);
        Assert.Equal(GenesisValidationReport.VerdictFailed, report.Verdict);
        Assert.Contains(report.Failures, f => f.Contains("GEN-004", StringComparison.Ordinal) && f.Contains("OriginTypeId", StringComparison.Ordinal));
    }

    [Fact]
    public async Task RunAsync_WhenGenesisValidationGateFails_HaltsBeforeStepOneWithZeroRenderCalls()
    {
        await using var env = await RunnerTestEnv.CreateAsync(maxOtherMen: 2);
        // Retire EncounterPolicy AFTER seeding so catalog pins miss EncounterPolicy -> GenesisValidationGate fails!
        foreach (var ep in EncounterPolicyResolverTests.Policies())
        {
            await env.Db.Catalog.RetireAsync(CatalogKinds.EncounterPolicy, ep.Id);
        }

        var outDir = NewTempDir();
        try
        {
            var paths = HarnessRunPaths.Create(TestRepositoryRoot.Find(), "gate-halt-test", outDir);
            var command = new DramaCreateCommand(
                env.Db.DbPath, outDir, 1, 5, 888L, "The Party", null, null, []);

            var exitCode = await DramaCreateRunner.RunAsync(
                env.Services, command, paths, () => [], new StringWriter(), CancellationToken.None);

            Assert.Equal(4, exitCode);
            var reportJson = await File.ReadAllTextAsync(Path.Combine(outDir, "report.json"));
            using var doc = JsonDocument.Parse(reportJson);
            var run0 = doc.RootElement.GetProperty("runs")[0];
            Assert.Equal(GenesisValidationReport.VerdictFailed, run0.GetProperty("status").GetString());
            Assert.Equal(GenesisValidationReport.VerdictFailed, run0.GetProperty("failureCode").GetString());
            Assert.Equal(0, run0.GetProperty("stepsPlayed").GetInt32());
            Assert.True(File.Exists(Path.Combine(outDir, "run-0", "genesis-validation.json")));
        }
        finally
        {
            TryDelete(outDir);
        }
    }

    private static async Task OverwriteSeedJsonAsync(DramaTestDb db, string sessionId, string seedJson)
    {
        await using var conn = new Microsoft.Data.Sqlite.SqliteConnection(db.PersistenceOptions.Value.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE DramaGenesisSeeds SET SeedJson = $json WHERE SessionId = $id;";
        cmd.Parameters.AddWithValue("$json", seedJson);
        cmd.Parameters.AddWithValue("$id", sessionId);
        await cmd.ExecuteNonQueryAsync();
    }

    [Fact]
    public async Task GenesisValidationGate_RejectsStepZeroHashMismatch()
    {
        await using var env = await RunnerTestEnv.CreateAsync(maxOtherMen: 2);
        var sessionId = await CreateAcceptedBaselineSessionAsync(env);

        // Tamper HeadStateHash on the session record so step-0 replay does not match.
        var record = await env.Db.Sessions.GetSessionAsync(sessionId);
        await env.Db.Sessions.UpsertSessionAsync(record! with { HeadStateHash = "tampered-hash-deadbeef" });

        var report = await GenesisValidationGate.ValidateAsync(
            env.Services.SessionStore, env.Services.Journal, env.Services.Catalog, env.Services.Replayer, sessionId);

        Assert.False(report.Passed);
        Assert.Equal(GenesisValidationReport.VerdictFailed, report.Verdict);
        Assert.Contains(report.Failures, f => f.Contains("HeadStateHash", StringComparison.Ordinal) && f.Contains("genesis.replay", StringComparison.Ordinal));
    }

    private static async Task<string> CreateAcceptedBaselineSessionAsync(RunnerTestEnv env)
    {
        var outDir = NewTempDir();
        try
        {
            var paths = HarnessRunPaths.Create(TestRepositoryRoot.Find(), "baseline", outDir);
            var command = new DramaCreateCommand(
                env.Db.DbPath, outDir, 1, 3, 555L, "The Party", null, null, []);
            var (sessionId, _, _, _) = await DramaCreateRunner.CreateHeaderAsync(
                env.Services, command, paths, env.Scenario, 0, 555L, new StringWriter(), CancellationToken.None);
            await env.Services.Sessions.CreateGenesisDraftAsync(sessionId);
            await env.Services.Sessions.AcceptGenesisAsync(sessionId);
            return sessionId;
        }
        finally
        {
            TryDelete(outDir);
        }
    }

    private sealed class RunnerTestEnv : IAsyncDisposable
    {
        public required DramaTestDb Db { get; init; }
        public required Scenario Scenario { get; init; }
        public required DramaCreateServices Services { get; init; }

        public static async Task<RunnerTestEnv> CreateAsync(int maxOtherMen)
        {
            var db = await DramaTestDb.CreateAsync();
            await SeedCatalogAsync(db, maxOtherMen);

            var scenario = new Scenario
            {
                Id = ScenarioId,
                Name = "The Party",
                DefaultPersonaCharacterId = GenesisTestData.Ken,
                Characters =
                [
                    new Character { Id = GenesisTestData.Becky, Name = "Becky" },
                    new Character { Id = GenesisTestData.Ken, Name = "Ken" },
                    new Character { Id = GenesisTestData.Dean, Name = "Dean" },
                    new Character { Id = GenesisTestData.Host, Name = "Host" },
                ],
            };

            var legacySessions = new SessionService(db.PersistenceOptions, NullLogger<SessionService>.Instance);
            var turns = new RolePlayStateRepository(db.PersistenceOptions);
            var replayer = new DramaReplayer(db.Journal);
            var scenarios = new SingleScenarioService(scenario);
            var assets = DispatchProxy.Create<ISceneAssetService, EmptySceneAssetProxy>();
            var profiles = new EmptyCharacterProfileService();
            var wardrobe = new EmptyWardrobeReadinessResolver();
            var leanRules = DispatchProxy.Create<IWardrobeLeanRuleRepository, EmptyWardrobeLeanRuleProxy>();
            var debugSink = new NoOpDebugSink();

            var genesis = new DramaGenesisService(
                db.Sessions,
                db.Journal,
                new StubGenesisClient(),
                debugSink,
                new GenesisCatalogBuilder(db.Catalog));

            var resolver = new DramaScriptedModelResolver();
            var scripted = new ScriptedCompletionClient([]);
            var orchestrator = new DramaStepOrchestrator(
                db.Sessions,
                db.Journal,
                replayer,
                new DramaStepCatalogBuilder(db.Catalog),
                new DramaCloseClient(scripted, resolver),
                new DramaExtractionClient(scripted, resolver),
                new RepairLoop(new DramaRenderClient(scripted, resolver), new DramaVerifierClient(scripted, resolver), debugSink),
                new CompatibilityProjector(legacySessions, turns, db.Journal),
                debugSink,
                finishChooser: new ScriptedFinishMoveChooser());

            var admission = new DramaCastAdmissionService(
                db.Sessions,
                db.Journal,
                db.Catalog,
                scenarios,
                profiles,
                wardrobe,
                debugSink,
                leanRules);

            var sessionService = new DramaSessionService(genesis, orchestrator, admission);
            var services = new DramaCreateServices(
                scenarios,
                assets,
                profiles,
                wardrobe,
                leanRules,
                db.Catalog,
                db.Sessions,
                sessionService,
                db.Journal,
                replayer,
                legacySessions,
                turns,
                db.PersistenceOptions.Value.ConnectionString,
                orchestrator);

            return new RunnerTestEnv { Db = db, Scenario = scenario, Services = services };
        }

        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }

    private static async Task SeedCatalogAsync(DramaTestDb db, int maxOtherMen)
    {
        var input = GenesisTestData.Input();
        var setup = input.Setup with
        {
            MaxOtherMen = maxOtherMen,
            Locations = input.Setup.Locations.Select(loc => loc with { IsDramaOnly = true }).ToList(),
        };
        await Seed(db, CatalogKinds.ScenarioSetup, ScenarioId, setup, "Scenario:" + ScenarioId, "The Party");
        await Seed(db, CatalogKinds.EngineSettings, "engine", EncounterPolicyResolverTests.Engine(), "Global", "Engine");
        await Seed(db, CatalogKinds.TimeframeProfile, setup.TimeframeId, DramaFixtures.Timeframe(), "Global", "Evening");

        foreach (var pair in input.Characters)
        {
            var isOther = pair.Key == "char.dean";
            var adoration = pair.Key switch
            {
                "char.becky" => SpeechAdoration.Compare,
                "char.host" => SpeechAdoration.None,
                _ => SpeechAdoration.Adore,
            };
            var speech = new SpeechProfile(
                0, 4, 0, 3,
                adoration,
                isOther ? SpeechHusbandReference.Claim : SpeechHusbandReference.None);
            await Seed(db, CatalogKinds.CharacterDefinition, pair.Key, pair.Value with { SpeechProfile = speech }, "Global", pair.Key);
        }

        // Seed library other man Sam (DQ-14=A) with full 4-axis standing speech profile!
        var samDef = input.Characters["char.dean"] with
        {
            Identity = new CharacterIdentity(CharacterIdentitySource.LegacyCharacterTemplate, SamGuid),
            Voice = "Low, confident baritone.",
            SpeechProfile = new SpeechProfile(0, 5, 0, 3, SpeechAdoration.Adore, SpeechHusbandReference.Claim),
        };
        await Seed(db, CatalogKinds.CharacterDefinition, SamDefId, samDef, "Global", "Sam");

        foreach (var pair in input.Presets)
        {
            await Seed(db, CatalogKinds.CharacterPreset, pair.Key, pair.Value, "Global", pair.Key);
        }

        // Distinct second other-man personality & sexual-self presets for I-66b independence test!
        var domRanges = input.Presets[GenesisTestData.OtherManPreset].Ranges
            .Select(r => r.Path == "disposition.assertiveness" ? new DimensionRange(r.Path, 75m, 95m) : r)
            .ToList();
        var dominantPreset = input.Presets[GenesisTestData.OtherManPreset] with
        {
            Ranges = domRanges,
        };
        await Seed(db, CatalogKinds.CharacterPreset, DominantPresetId, dominantPreset, "Global", "Dominant OM");

        var highLibidoPreset = input.Presets[GenesisTestData.SexualSelfPreset] with
        {
            Ranges = [new DimensionRange("sex.libido", 75m, 95m)],
        };
        await Seed(db, CatalogKinds.CharacterPreset, HighLibidoPresetId, highLibidoPreset, "Global", "High Libido");

        foreach (var pair in input.OriginTypes)
        {
            await Seed(db, CatalogKinds.OriginType, pair.Key, pair.Value, "Global", pair.Key);
        }

        await Seed(db, CatalogKinds.OriginType, FriendOriginId, input.OriginTypes[GenesisTestData.OriginPreset], "Global", "Wife Friend");

        foreach (var pair in input.GenesisRules)
            await Seed(db, CatalogKinds.GenesisRule, pair.Key, pair.Value, "Global", pair.Key);
        foreach (var pair in input.CompatibilityRules)
            await Seed(db, CatalogKinds.CompatibilityRule, pair.Key, pair.Value, "Global", pair.Key);
        foreach (var pair in input.FactTypes)
            await Seed(db, CatalogKinds.FactType, pair.Key, pair.Value, "Global", pair.Key);
        await Seed(db, CatalogKinds.FactType, CastAdmissionBuilder.CastAdmittedFactType,
            new FactType(FactCategory.Texture, FactObservability.Observable, null,
                [
                    new FactArg("agent", FactArgType.Agent, true),
                    new FactArg("role", FactArgType.Text, true),
                    new FactArg("definition", FactArgType.Text, true),
                    new FactArg("loc", FactArgType.Text, true),
                    new FactArg("origin", FactArgType.Text, true),
                ], [], [], true, "Admitted mid-session.", GenesisProposable: false),
            "Global", "Cast Admitted");
        await Seed(db, CatalogKinds.FactType, "arrived",
            new FactType(FactCategory.LoadBearing, FactObservability.Observable, OutcomeClass.Presence,
                [new FactArg("a", FactArgType.Agent, true), new FactArg("loc", FactArgType.Location, false)],
                [], [], true, "Arrived.", PresenceEffect: PresenceEffect.Arrive, GenesisProposable: false),
            "Global", "Arrived");

        foreach (var pair in input.Roles)
            await Seed(db, CatalogKinds.RoleDefinition, pair.Key, pair.Value, "Global", pair.Key);
        foreach (var roleId in new[] { "wife", "husband", "other", "background" })
        {
            if (!input.Roles.ContainsKey(roleId))
            {
                await Seed(db, CatalogKinds.RoleDefinition, roleId, new DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.RoleDefinition(roleId, [], [], [], []), "Global", roleId);
            }
        }
        foreach (var pair in input.Reasons)
            await Seed(db, CatalogKinds.ReasonDefinition, pair.Key, pair.Value, "Global", pair.Key);

        var chat = DramaFixtures.MakeStorylet(
            "s.chat",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            tags: ["agenda:socialize"],
            interest: "10",
            effects: ["add(agent(wife).need.attention, 5)"]);
        await Seed(db, CatalogKinds.Storylet, chat.Id, chat.Payload, "Global", "Chat");
        for (var rung = 1; rung <= 5; rung++)
        {
            await Seed(db, CatalogKinds.IntensityRung, "rung." + rung,
                new IntensityRung(rung, "Rung " + rung,
                    new IntensityDirectives("scene", "prose", "voice", "tone", "focus", "heat"),
                    ["grounded"], ["melodrama"], "Committed", SpeechExplicitnessCeiling: 3),
                "Global", "Rung " + rung);
        }

        await Seed(db, CatalogKinds.TempoBounds, "tempo.steady", new TempoBounds(TempoMode.Scene, new WordRange(40, 200)), "Global", "Steady");

        // Seed required ActBudgetPolicy, ActBudgetPolicyPacket, and EncounterPolicy (I-57 guard!).
        foreach (var (id, payload) in DramaFixtures.BudgetPolicies())
            await Seed(db, CatalogKinds.ActBudgetPolicy, id, payload, "Global", id);
        foreach (var (id, payload) in DramaFixtures.BudgetPolicyPackets())
            await Seed(db, CatalogKinds.ActBudgetPolicyPacket, id, payload, "Global", id);
        foreach (var ep in EncounterPolicyResolverTests.Policies())
            await Seed(db, CatalogKinds.EncounterPolicy, ep.Id, ep, "Global", ep.Id);
    }

    private static Task Seed<T>(DramaTestDb db, string kind, string entryId, T payload, string scope, string title)
        => db.Catalog.SeedAsync(new DramaCatalogEntry(
            kind, entryId, 0, scope, DramaCatalogStatus.Active, DramaCatalogOrigin.ContentPack,
            "test", title, title, "[]",
            JsonSerializer.Serialize(payload, DramaJson.Options),
            $"hash-{kind}-{entryId}", DateTime.UtcNow, "test"));

    private static string NewTempDir()
        => Path.Combine(Path.GetTempPath(), $"drama-create-runner-test-{Guid.NewGuid():N}");

    private static void TryDelete(string dir)
    {
        try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch (IOException) { }
    }

    private sealed class StubGenesisClient : IDramaGenesisClient
    {
        public Task<DramaGenesisProposalResult> ProposeAsync(
            DramaGenesisProposalRequest request, CancellationToken cancellationToken = default)
        {
            var origins = request.Context.OpenPairs
                .Select(p => new GenesisProposalOrigin(p.A, p.B, GenesisTestData.OriginPreset, "Fixture origin."))
                .ToList();
            return Task.FromResult(new DramaGenesisProposalResult(
                new GenesisProposal(origins, [], [], null, "Warm evening climate."),
                [],
                1,
                []));
        }
    }

    private sealed class NoOpDebugSink : IRolePlayDebugEventSink
    {
        public Task WriteAsync(RolePlayDebugEventRecord record, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    private sealed class SingleScenarioService(Scenario scenario) : IScenarioService
    {
        public Task<Scenario> CreateScenarioAsync(string name, string? description = null) => throw new NotImplementedException();
        public Task<Scenario?> GetScenarioAsync(string id) => Task.FromResult<Scenario?>(id == scenario.Id ? scenario : null);
        public Task<List<Scenario>> GetAllScenariosAsync() => Task.FromResult(new List<Scenario> { scenario });
        public Task<Scenario> SaveScenarioAsync(Scenario s) => throw new NotImplementedException();
        public Task<bool> DeleteScenarioAsync(string id) => throw new NotImplementedException();
        public Task<Scenario> CloneScenarioAsync(string id, string newName) => throw new NotImplementedException();
    }

    public class EmptySceneAssetProxy : DispatchProxy
    {
        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod?.Name == nameof(ISceneAssetService.ListAssetsAsync))
                return Task.FromResult<IReadOnlyList<SceneAsset>>([]);
            if (targetMethod?.Name == nameof(ISceneAssetService.GetAssetAsync))
                return Task.FromResult<SceneAsset?>(null);
            throw new NotSupportedException(targetMethod?.Name);
        }
    }

    public class EmptyWardrobeLeanRuleProxy : DispatchProxy
    {
        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod?.Name == nameof(IWardrobeLeanRuleRepository.ListAsync))
                return Task.FromResult<IReadOnlyList<WardrobeLeanRule>>([]);
            throw new NotSupportedException(targetMethod?.Name);
        }
    }

    private sealed class EmptyCharacterProfileService : ICharacterProfileService
    {
        public Task<CharacterProfile?> GetAsync(string id, CancellationToken cancellationToken = default) => Task.FromResult<CharacterProfile?>(null);
        public Task<IReadOnlyList<CharacterProfile>> GetAllAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<CharacterProfile>>([]);
        public Task<IReadOnlyList<CharacterProfile>> GetByRoleAsync(string targetRole, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<CharacterProfile>>([]);
        public Task SaveAsync(CharacterProfile profile, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task EnsureDefaultsAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }

    private sealed class EmptyWardrobeReadinessResolver : ICharacterWardrobeReadinessResolver
    {
        public Task<IReadOnlyList<CharacterWardrobeReadinessItem>> ResolveForOwnerAsync(string ownerId, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<CharacterWardrobeReadinessItem>>([]);
        public Task<IReadOnlyList<CharacterWardrobeReadinessItem>?> TryResolveForOwnerAsync(string ownerId, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<CharacterWardrobeReadinessItem>?>(null);
    }
}
