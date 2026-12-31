using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Application.StoryAnalysis.Abstractions;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.StoryAnalysis;
using DreamGenClone.Tests.RolePlay.Drama.Director;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Genesis;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.RolePlay;
using DreamGenClone.Web.Domain.Scenarios;
using DreamGenClone.Web.Domain.Story;

namespace DreamGenClone.Tests.RolePlay.Drama.Genesis;

/// <summary>
/// D-527 Phase 6 Slice 6B (I-67; DQ-1, DQ-14=A, DQ-15=B, DQ-18=A): end-to-end session creation tests over SQLite
/// proving active library CharacterDefinition addition, PinnedCatalogJson pinning, zero mutation of the catalog
/// ScenarioSetup row, body/wardrobe resolution, removal override cleanup, and fail-fast inactive/persona/min-1 checks.
/// </summary>
public sealed class DramaSessionCreationTests
{
    private const string ScenarioId = GenesisTestData.ScenarioId;
    private const string SamGuid = "4684be8f-73d4-4599-bd9b-3369eddba7d3";
    private const string SamDefId = "char.sam";
    private const string MarcusId = "marcus-scenario-char";
    private const string MarcusDefId = "char.marcus";
    private const string SamBoundaryId = "boundary.sam-personal";
    private const string FriendOriginId = "origin.wife-friend";

    [Fact]
    public async Task LoadOptions_Dq14CandidatePool_IncludesUncastScenarioCharsAndActiveLibraryDefinitionsOnly()
    {
        await using var db = await DramaTestDb.CreateAsync();
        await SeedFullCatalogAsync(db, maxOtherMen: 3);

        // Add an uncast scenario character (Marcus) + an active library CharacterDefinition (Sam) + a retired library
        // definition + a wife-tagged library definition that must be filtered out.
        await SeedLibraryOtherManAsync(db, SamDefId, "Sam", SamGuid);
        await SeedLibraryOtherManAsync(db, MarcusDefId, "Marcus", MarcusId);

        var retiredDef = LibraryOtherManDefinition("retired-guid-0001");
        await SeedEntryAsync(db, CatalogKinds.CharacterDefinition, "char.retired", retiredDef, "Global", "Retired Guy");
        await db.Catalog.RetireAsync(CatalogKinds.CharacterDefinition, "char.retired");

        var wifeLibraryDef = GenesisTestData.Characters()["char.becky"] with
        {
            Identity = new CharacterIdentity(CharacterIdentitySource.LegacyCharacterTemplate, "wife-lib-guid-0001"),
            SpeechProfile = new SpeechProfile(0, 3, 0, 2, SpeechAdoration.Praise, SpeechHusbandReference.None),
        };
        await SeedEntryAsync(db, CatalogKinds.CharacterDefinition, "char.wife-extra", wifeLibraryDef, "Global", "Extra Wife");

        var scenario = BuildScenario(includeExtraUncastOtherMan: true);
        var options = await DramaSessionCreation.LoadOptionsAsync(db.Catalog, scenario);

        Assert.NotNull(options.CandidateOtherMen);
        var candidates = options.CandidateOtherMen!;

        var marcus = Assert.Single(candidates, candidate => candidate.AgentId == MarcusId);
        Assert.Equal(DramaCandidateSource.ScenarioCharacter, marcus.Source);
        Assert.Equal(MarcusDefId, marcus.CharacterDefinitionId);

        var sam = Assert.Single(candidates, candidate => candidate.AgentId == SamGuid);
        Assert.Equal(DramaCandidateSource.LibraryCharacterDefinition, sam.Source);
        Assert.Equal(SamDefId, sam.CharacterDefinitionId);
        Assert.Equal("Sam", sam.DisplayName);

        Assert.DoesNotContain(candidates, candidate => candidate.AgentId == GenesisTestData.Dean);
        Assert.DoesNotContain(candidates, candidate => candidate.CharacterDefinitionId == "char.retired");
        Assert.DoesNotContain(candidates, candidate => candidate.CharacterDefinitionId == "char.wife-extra");
        Assert.DoesNotContain(candidates, candidate => candidate.CharacterDefinitionId == "char.becky");
        Assert.DoesNotContain(candidates, candidate => candidate.CharacterDefinitionId == "char.ken");
        Assert.DoesNotContain(candidates, candidate => candidate.CharacterDefinitionId == "char.host");
    }

    [Fact]
    public async Task Create_AddingActiveLibraryCharacter_SnapshotsResolvedSetupAndPinsWithoutMutatingCatalogSetup()
    {
        await using var db = await DramaTestDb.CreateAsync();
        await SeedFullCatalogAsync(db, maxOtherMen: 2);
        await SeedLibraryOtherManAsync(db, SamDefId, "Sam", SamGuid);
        await SeedEntryAsync(
            db,
            CatalogKinds.BoundaryRule,
            SamBoundaryId,
            new BoundaryRule(new CharacterBoundaryScope(SamGuid), BoundaryKind.Tag, ["no-rough"], null, null),
            "Character:" + SamGuid,
            "Sam personal limit");

        var catalogBefore = await db.Catalog.GetCurrentAsync(CatalogKinds.ScenarioSetup, ScenarioId);
        Assert.NotNull(catalogBefore);
        var catalogBeforeJson = catalogBefore!.PayloadJson;
        var catalogBeforeVersion = catalogBefore.Version;

        var sessions = new CapturingSessionService();
        var wardrobe = new StubWardrobeReadiness(SamGuid, "asset-shirt-1", "Linen Shirt", "A crisp unbuttoned linen shirt.");
        var addition = new SessionOtherManAddition(
            SamGuid,
            "Sam",
            SamDefId,
            "living-room",
            new Dictionary<string, string?>(StringComparer.Ordinal)
            {
                [GenesisTestData.Becky] = GenesisTestData.OriginPreset,
                [GenesisTestData.Ken] = FriendOriginId,
                [GenesisTestData.Dean] = FriendOriginId,
            });

        var request = new DramaSessionCreationRequest(
            Scenario: BuildScenario(),
            Title: "Two Men Party",
            TendencyInfluence: 0.5m,
            CrossingPropensityScale: 1m,
            IntensityFloor: 1,
            IntensityCeiling: 5,
            IntensityPin: null,
            Tendencies: [],
            PersonaAgentId: GenesisTestData.Ken,
            Arrangement: "none",
            GenesisMode: GenesisMode.AutoAccept,
            AutoPlay: false,
            SeedValue: 777L,
            PresetOverrides: new Dictionary<string, SessionPresetOverride>(StringComparer.Ordinal)
            {
                [SamGuid] = new SessionPresetOverride(
                    GenesisTestData.OtherManPreset,
                    GenesisTestData.SexualSelfPreset,
                    SpeechVocal: 2,
                    SpeechExplicit: 1,
                    SpeechAdoration: SpeechAdoration.Praise,
                    SpeechHusbandReference: SpeechHusbandReference.Mention),
            },
            AddedOtherMen: [addition]);

        var created = await DramaSessionCreation.CreateAsync(
            db.Catalog,
            sessions,
            db.Sessions,
            new EmptyProfileService(),
            wardrobe,
            assets: null,
            request);

        // 1. Active catalog ScenarioSetup row in SQLite is completely UNTOUCHED!
        var catalogAfter = await db.Catalog.GetCurrentAsync(CatalogKinds.ScenarioSetup, ScenarioId);
        Assert.NotNull(catalogAfter);
        Assert.Equal(catalogBeforeVersion, catalogAfter!.Version);
        Assert.Equal(catalogBeforeJson, catalogAfter.PayloadJson);

        // 2. Session record carries the expanded ResolvedSetupJson & PinnedCatalogJson.
        var record = await db.Sessions.GetSessionAsync(created.SessionId);
        Assert.NotNull(record);
        var resolvedSetup = JsonSerializer.Deserialize<ScenarioSetup>(record!.ResolvedSetupJson, DramaJson.Options);
        Assert.NotNull(resolvedSetup);

        var samCast = Assert.Single(resolvedSetup!.Cast, member => member.AgentId == SamGuid);
        Assert.Equal(DramaRoles.Other, samCast.Role);
        Assert.True(samCast.Principal);
        Assert.Equal(SamDefId, samCast.CharacterDefinitionId);
        // DQ-14=A: body and wardrobe resolved from linked definition / template GUID!
        Assert.NotNull(samCast.Body);
        Assert.Contains("Very long", samCast.Body!, StringComparison.Ordinal);
        Assert.NotNull(samCast.Wardrobe);
        Assert.Contains(samCast.Wardrobe!.Catalogue, garment => garment.AssetId == "asset-shirt-1");
        Assert.Contains(resolvedSetup.StartPresence, p => p.AgentId == SamGuid && p.LocationId == "living-room");

        // DQ-18=A: ONE canonical PairDefinition per required partner in ResolvedSetupJson (no reverse duplicates).
        Assert.Single(resolvedSetup.Pairs, p => p.A == GenesisTestData.Becky && p.B == SamGuid && p.OriginTypeId == GenesisTestData.OriginPreset);
        Assert.DoesNotContain(resolvedSetup.Pairs, p => p.A == SamGuid && p.B == GenesisTestData.Becky);
        Assert.Single(resolvedSetup.Pairs, p => p.A == GenesisTestData.Ken && p.B == SamGuid && p.OriginTypeId == FriendOriginId);
        Assert.DoesNotContain(resolvedSetup.Pairs, p => p.A == SamGuid && p.B == GenesisTestData.Ken);
        Assert.Single(resolvedSetup.Pairs, p => p.A == GenesisTestData.Dean && p.B == SamGuid && p.OriginTypeId == FriendOriginId);
        Assert.DoesNotContain(resolvedSetup.Pairs, p => p.A == SamGuid && p.B == GenesisTestData.Dean);

        // PinnedCatalogJson pins CharacterDefinition, Character:<id> BoundaryRule, and OriginType.
        var pins = JsonSerializer.Deserialize<SortedDictionary<string, SortedDictionary<string, int>>>(
            record.PinnedCatalogJson,
            DramaJson.Options);
        Assert.NotNull(pins);
        Assert.Equal(1, pins![CatalogKinds.CharacterDefinition][SamDefId]);
        Assert.Equal(1, pins[CatalogKinds.BoundaryRule][SamBoundaryId]);
        Assert.Equal(1, pins[CatalogKinds.OriginType][FriendOriginId]);
        Assert.Equal(1, pins[CatalogKinds.OriginType][GenesisTestData.OriginPreset]);

        // 3. Full step-0 genesis (CreateGenesisDraftAsync + AcceptGenesisAsync) succeeds on the added library man
        //    and expands each canonical PairDefinition into BOTH directed DyadRuntimes!
        var genesisService = new DramaGenesisService(
            db.Sessions,
            db.Journal,
            new StubGenesisClient(),
            new NoOpDebugSink(),
            new GenesisCatalogBuilder(db.Catalog));

        var accepted = await genesisService.AutoAcceptGenesisAsync(created.SessionId);
        Assert.Contains(accepted.Agents, agent => agent.AgentId == SamGuid && agent.CharacterDefinitionId == SamDefId);
        Assert.Equal(1, accepted.PinnedCatalog[CatalogKinds.CharacterDefinition][SamDefId]);
        Assert.Equal(1, accepted.PinnedCatalog[CatalogKinds.BoundaryRule][SamBoundaryId]);
        Assert.Equal(1, accepted.PinnedCatalog[CatalogKinds.OriginType][FriendOriginId]);

        Assert.Single(accepted.Dyads, d => d.A == GenesisTestData.Becky && d.B == SamGuid && d.OriginTypeId == GenesisTestData.OriginPreset);
        Assert.Single(accepted.Dyads, d => d.A == SamGuid && d.B == GenesisTestData.Becky && d.OriginTypeId == GenesisTestData.OriginPreset);
        Assert.Single(accepted.Dyads, d => d.A == GenesisTestData.Ken && d.B == SamGuid && d.OriginTypeId == FriendOriginId);
        Assert.Single(accepted.Dyads, d => d.A == SamGuid && d.B == GenesisTestData.Ken && d.OriginTypeId == FriendOriginId);
        Assert.Single(accepted.Dyads, d => d.A == GenesisTestData.Dean && d.B == SamGuid && d.OriginTypeId == FriendOriginId);
        Assert.Single(accepted.Dyads, d => d.A == SamGuid && d.B == GenesisTestData.Dean && d.OriginTypeId == FriendOriginId);
    }

    [Fact]
    public async Task Step0Genesis_AddedOtherMan_ProducesBothDirectedDyadsWithZeroDuplicateBackstoryZeroDuplicateGapsAndGuardedHusbandOrigin()
    {
        await using var db = await DramaTestDb.CreateAsync();
        await SeedFullCatalogAsync(db, maxOtherMen: 2);
        await SeedLibraryOtherManAsync(db, SamDefId, "Sam", SamGuid);

        // Seed a FactType and two origins WITH BackstoryFacts (and TrustWithHusband/ClosenessWithHusband on wife origin)
        // so any duplicate PairDefinition would immediately produce duplicate backstory facts and any unguarded
        // ApplyHusbandOriginRanges would overwrite (husband, Sam)'s explicit origin!
        await SeedEntryAsync(
            db,
            CatalogKinds.FactType,
            "origin-history",
            new FactType(
                FactCategory.Texture,
                FactObservability.Interpretive,
                null,
                [new FactArg("tag", FactArgType.Text, true)],
                [],
                [],
                true,
                "Origin backstory marker.",
                GenesisProposable: false),
            "Global",
            "origin-history");

        var wifeOriginWithBackstory = GenesisTestData.Origins()[GenesisTestData.OriginPreset] with
        {
            BackstoryFacts =
            [
                new BackstoryFact("origin-history", new SortedDictionary<string, object>(StringComparer.Ordinal) { ["tag"] = "wife-origin" }),
            ],
        };
        await db.Catalog.EditAsync(new DramaCatalogEntry(
            CatalogKinds.OriginType,
            GenesisTestData.OriginPreset,
            0,
            "Global",
            DramaCatalogStatus.Active,
            DramaCatalogOrigin.Operator,
            null,
            "Husband's best friend",
            "with backstory",
            "[]",
            JsonSerializer.Serialize(wifeOriginWithBackstory, DramaJson.Options),
            "hash-origin-wife-backstory",
            DateTime.UtcNow,
            "test"));

        var husbandOriginWithBackstory = new OriginType(
            new OriginRanges(
                new DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.Range(20m, 40m),
                new DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.Range(20m, 40m),
                new DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.Range(15m, 35m),
                null,
                null,
                null),
            ["colleagues"],
            [],
            [
                new BackstoryFact("origin-history", new SortedDictionary<string, object>(StringComparer.Ordinal) { ["tag"] = "husband-origin" }),
            ],
            "They already know each other; do not stage a first introduction.");
        await db.Catalog.EditAsync(new DramaCatalogEntry(
            CatalogKinds.OriginType,
            FriendOriginId,
            0,
            "Global",
            DramaCatalogStatus.Active,
            DramaCatalogOrigin.Operator,
            null,
            "Husband colleague",
            "explicit husband origin",
            "[]",
            JsonSerializer.Serialize(husbandOriginWithBackstory, DramaJson.Options),
            "hash-origin-husband-backstory",
            DateTime.UtcNow,
            "test"));

        // 1. Explicit origins via DramaSessionCreation.CreateAsync + AutoAcceptGenesisAsync.
        var sessions = new CapturingSessionService();
        var explicitCreated = await DramaSessionCreation.CreateAsync(
            db.Catalog,
            sessions,
            db.Sessions,
            new EmptyProfileService(),
            new StubWardrobeReadiness(),
            assets: null,
            new DramaSessionCreationRequest(
                Scenario: BuildScenario(),
                Title: "Explicit Origins Night",
                TendencyInfluence: 0.5m,
                CrossingPropensityScale: 1m,
                IntensityFloor: 1,
                IntensityCeiling: 5,
                IntensityPin: null,
                Tendencies: [],
                PersonaAgentId: GenesisTestData.Ken,
                Arrangement: "none",
                GenesisMode: GenesisMode.AutoAccept,
                AutoPlay: false,
                SeedValue: 404L,
                AddedOtherMen:
                [
                    new SessionOtherManAddition(
                        SamGuid,
                        "Sam",
                        SamDefId,
                        "living-room",
                        new Dictionary<string, string?>(StringComparer.Ordinal)
                        {
                            [GenesisTestData.Becky] = GenesisTestData.OriginPreset,
                            [GenesisTestData.Ken] = FriendOriginId,
                            [GenesisTestData.Dean] = FriendOriginId,
                        }),
                ]));

        var genesisService = new DramaGenesisService(
            db.Sessions,
            db.Journal,
            new StubGenesisClient(),
            new NoOpDebugSink(),
            new GenesisCatalogBuilder(db.Catalog));
        var accepted = await genesisService.AutoAcceptGenesisAsync(explicitCreated.SessionId);

        // Verify committed step-0 DramaState has ALL 6 directed DyadRuntimes for Sam!
        var headSnapshot = await db.Journal.LoadLatestSnapshotAsync(explicitCreated.SessionId);
        Assert.NotNull(headSnapshot);
        var state = JsonSerializer.Deserialize<DramaState>(headSnapshot!.StateJson, DramaJson.Options)!;
        Assert.True(state.Dyads.ContainsKey($"{GenesisTestData.Becky}|{SamGuid}"));
        Assert.True(state.Dyads.ContainsKey($"{SamGuid}|{GenesisTestData.Becky}"));
        Assert.True(state.Dyads.ContainsKey($"{GenesisTestData.Ken}|{SamGuid}"));
        Assert.True(state.Dyads.ContainsKey($"{SamGuid}|{GenesisTestData.Ken}"));
        Assert.True(state.Dyads.ContainsKey($"{GenesisTestData.Dean}|{SamGuid}"));
        Assert.True(state.Dyads.ContainsKey($"{SamGuid}|{GenesisTestData.Dean}"));

        // Explicit (husband, Sam) origin preserved (NOT overwritten by (wife, Sam)'s TrustWithHusband origin!).
        Assert.Equal(FriendOriginId, accepted.Dyads.Single(d => d.A == GenesisTestData.Ken && d.B == SamGuid).OriginTypeId);
        Assert.Equal(FriendOriginId, accepted.Dyads.Single(d => d.A == SamGuid && d.B == GenesisTestData.Ken).OriginTypeId);

        // ZERO duplicate backstory facts (both in accepted GenesisSeed.Backstory and committed step-0 DramaState.Facts)!
        // wife-origin fires ONCE for (becky, dean) + ONCE for (becky, sam) = 2 (NOT 3!).
        var normalisedState = state.NormaliseFactArgs();
        var wifeOriginBackstoryCount = accepted.Backstory.Count(
            f => f.FactTypeId == "origin-history"
                && string.Equals(f.Args["tag"]?.ToString(), "wife-origin", StringComparison.Ordinal));
        Assert.Equal(2, wifeOriginBackstoryCount);
        Assert.Equal(
            2,
            normalisedState.Facts.Count(f => f.FactTypeId == "origin-history" && Equals(f.Args["tag"], "wife-origin")));
        // husband-origin fires ONCE for (ken, sam) + ONCE for (dean, sam) = 2 (NOT 4!).
        var husbandOriginBackstoryCount = accepted.Backstory.Count(
            f => f.FactTypeId == "origin-history"
                && string.Equals(f.Args["tag"]?.ToString(), "husband-origin", StringComparison.Ordinal));
        Assert.Equal(2, husbandOriginBackstoryCount);
        Assert.Equal(
            2,
            normalisedState.Facts.Count(f => f.FactTypeId == "origin-history" && Equals(f.Args["tag"], "husband-origin")));

        // 2. Direct ApplyHusbandOriginRanges guard test when (husband, Sam) is listed BEFORE (wife, Sam) in Setup.Pairs!
        var baseInput = GenesisTestData.Input(seedValue: 505L);
        var samAddedSetup = SessionCastBuilder.AddOtherMan(
            baseInput.Setup with { MaxOtherMen = 2 },
            new SessionOtherManAddition(
                SamGuid,
                "Sam",
                SamDefId,
                "living-room",
                new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    [GenesisTestData.Becky] = GenesisTestData.OriginPreset,
                    [GenesisTestData.Ken] = FriendOriginId,
                    [GenesisTestData.Dean] = FriendOriginId,
                }));
        // Reverse the Sam pairs so (ken, Sam) runs BEFORE (becky, Sam)!
        var reorderedPairs = samAddedSetup.Pairs
            .OrderByDescending(p => p.A == GenesisTestData.Ken && p.B == SamGuid ? 1 : 0)
            .ToList();
        var reorderedInput = baseInput with
        {
            Setup = samAddedSetup with { Pairs = reorderedPairs },
            Session = baseInput.Session with
            {
                AgentControl = new SortedDictionary<string, AgentControl>(baseInput.Session.AgentControl, StringComparer.Ordinal)
                {
                    [SamGuid] = AgentControl.Engine,
                },
            },
            Characters = new SortedDictionary<string, CharacterDefinition>(baseInput.Characters, StringComparer.Ordinal)
            {
                [SamDefId] = LibraryOtherManDefinition(SamGuid),
            },
            OriginTypes = new SortedDictionary<string, OriginType>(baseInput.OriginTypes, StringComparer.Ordinal)
            {
                [GenesisTestData.OriginPreset] = wifeOriginWithBackstory,
                [FriendOriginId] = husbandOriginWithBackstory,
            },
            FactTypes = new SortedDictionary<string, FactType>(baseInput.FactTypes, StringComparer.Ordinal)
            {
                ["origin-history"] = new FactType(
                    FactCategory.Texture,
                    FactObservability.Interpretive,
                    null,
                    [new FactArg("tag", FactArgType.Text, true)],
                    [],
                    [],
                    true,
                    "Origin backstory marker.",
                    GenesisProposable: false),
            },
        };
        var reorderedDraft = GenesisDraftBuilder.Build(reorderedInput);
        Assert.Equal(FriendOriginId, reorderedDraft.Seed.Dyads.Single(d => d.A == GenesisTestData.Ken && d.B == SamGuid).OriginTypeId);
        Assert.Equal(FriendOriginId, reorderedDraft.Seed.Dyads.Single(d => d.A == SamGuid && d.B == GenesisTestData.Ken).OriginTypeId);
        Assert.Empty(reorderedDraft.Gaps);

        // 3. Open origins for an added man produce ZERO duplicate GEN-004 gaps (exactly 1 per required partner = 3)!
        var openSetup = SessionCastBuilder.AddOtherMan(
            baseInput.Setup with { MaxOtherMen = 2 },
            new SessionOtherManAddition(SamGuid, "Sam", SamDefId, "living-room"));
        var openDraft = GenesisDraftBuilder.Build(reorderedInput with { Setup = openSetup });
        Assert.Equal(3, openDraft.Gaps.Count);
        Assert.Equal(3, openDraft.Seed.Diagnostics.Count(d => d.Code == "GEN-004"));
        var gapFields = openDraft.Gaps.Select(g => g.Field).ToList();
        Assert.Equal(gapFields.Distinct(StringComparer.Ordinal).Count(), gapFields.Count);
    }

    [Fact]
    public async Task ApplyCastEdits_RemoveThenReAddPersonaSucceeds_WhileFinalRemovedPersonaFailsDramaCfg002()
    {
        await using var db = await DramaTestDb.CreateAsync();
        await SeedFullCatalogAsync(db, maxOtherMen: 2, includeSecondOtherManInBaseSetup: true);
        await SeedLibraryOtherManAsync(db, SamDefId, "Sam", SamGuid);

        var baseSetup = await DramaSessionCreation.LoadActiveSetupAsync(db.Catalog, ScenarioId);
        var samAddition = new SessionOtherManAddition(
            SamGuid,
            "Sam",
            SamDefId,
            "living-room",
            new Dictionary<string, string?>(StringComparer.Ordinal)
            {
                [GenesisTestData.Becky] = GenesisTestData.OriginPreset,
                [GenesisTestData.Ken] = FriendOriginId,
                [GenesisTestData.Dean] = FriendOriginId,
            });

        // Remove(Sam) -> Add(Sam) -> Persona = Sam succeeds cleanly!
        var reAdded = await DramaSessionCreation.ApplyCastEditsAsync(
            db.Catalog,
            baseSetup,
            ScenarioId,
            [SessionCastEdit.Remove(SamGuid), SessionCastEdit.Add(samAddition)],
            personaAgentId: SamGuid);
        Assert.Contains(reAdded.Cast, member => member.AgentId == SamGuid);

        // End-to-end CreateAsync with CastEdits = [Remove(Sam), Add(Sam)] and PersonaAgentId = Sam also succeeds!
        var created = await DramaSessionCreation.CreateAsync(
            db.Catalog,
            new CapturingSessionService(),
            db.Sessions,
            new EmptyProfileService(),
            new StubWardrobeReadiness(),
            assets: null,
            new DramaSessionCreationRequest(
                Scenario: BuildScenario(),
                Title: "Remove Then Re-Add Persona",
                TendencyInfluence: 0.5m,
                CrossingPropensityScale: 1m,
                IntensityFloor: 1,
                IntensityCeiling: 5,
                IntensityPin: null,
                Tendencies: [],
                PersonaAgentId: SamGuid,
                Arrangement: "none",
                GenesisMode: GenesisMode.Review,
                AutoPlay: false,
                SeedValue: 606L,
                CastEdits: [SessionCastEdit.Remove(SamGuid), SessionCastEdit.Add(samAddition)]));
        var persisted = await db.Sessions.GetSessionAsync(created.SessionId);
        Assert.NotNull(persisted);

        // Remove(Sam) -> Persona = Sam (absent from final cast) still fails DRAMA-CFG-002!
        var removedEx = await Assert.ThrowsAsync<DramaConfigurationException>(() => DramaSessionCreation.ApplyCastEditsAsync(
            db.Catalog,
            baseSetup,
            ScenarioId,
            [SessionCastEdit.Remove(SamGuid)],
            personaAgentId: SamGuid));
        Assert.Equal("DRAMA-CFG-002", removedEx.Code);
        Assert.Contains("persona", removedEx.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(SamGuid, removedEx.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Create_RemovingSecondOtherMan_StripsAgentControlAndPresetOverridesCleanly()
    {
        await using var db = await DramaTestDb.CreateAsync();
        await SeedFullCatalogAsync(db, maxOtherMen: 2, includeSecondOtherManInBaseSetup: true);
        await SeedLibraryOtherManAsync(db, SamDefId, "Sam", SamGuid);

        var sessions = new CapturingSessionService();
        var request = new DramaSessionCreationRequest(
            Scenario: BuildScenario(),
            Title: "One Man Night",
            TendencyInfluence: 0.5m,
            CrossingPropensityScale: 1m,
            IntensityFloor: 1,
            IntensityCeiling: 5,
            IntensityPin: null,
            Tendencies: [],
            PersonaAgentId: GenesisTestData.Ken,
            Arrangement: "none",
            GenesisMode: GenesisMode.Review,
            AutoPlay: false,
            SeedValue: 123L,
            PresetOverrides: new Dictionary<string, SessionPresetOverride>(StringComparer.Ordinal)
            {
                [GenesisTestData.Dean] = new SessionPresetOverride(
                    GenesisTestData.OtherManPreset,
                    null,
                    SpeechVocal: 3),
                [SamGuid] = new SessionPresetOverride(
                    GenesisTestData.OtherManPreset,
                    GenesisTestData.SexualSelfPreset,
                    SpeechVocal: 2,
                    SpeechHusbandReference: SpeechHusbandReference.Mention),
            },
            RemovedOtherManIds: [SamGuid]);

        var created = await DramaSessionCreation.CreateAsync(
            db.Catalog,
            sessions,
            db.Sessions,
            new EmptyProfileService(),
            new StubWardrobeReadiness(),
            assets: null,
            request);

        var record = await db.Sessions.GetSessionAsync(created.SessionId);
        Assert.NotNull(record);

        var settings = JsonSerializer.Deserialize<SessionSettings>(record!.SettingsJson, DramaJson.Options);
        Assert.NotNull(settings);
        Assert.False(settings!.AgentControl.ContainsKey(SamGuid));
        Assert.True(settings.AgentControl.ContainsKey(GenesisTestData.Dean));
        Assert.NotNull(settings.PresetOverrides);
        Assert.False(settings.PresetOverrides!.ContainsKey(SamGuid));
        Assert.Equal(3, settings.PresetOverrides[GenesisTestData.Dean].SpeechVocal);

        var resolvedSetup = JsonSerializer.Deserialize<ScenarioSetup>(record.ResolvedSetupJson, DramaJson.Options);
        Assert.NotNull(resolvedSetup);
        Assert.DoesNotContain(resolvedSetup!.Cast, member => member.AgentId == SamGuid);
        Assert.DoesNotContain(resolvedSetup.Pairs, pair => pair.A == SamGuid || pair.B == SamGuid);
        Assert.DoesNotContain(resolvedSetup.StartPresence, p => p.AgentId == SamGuid);

        // Catalog ScenarioSetup still has Sam untouched!
        var catalogAfter = await db.Catalog.GetCurrentAsync(CatalogKinds.ScenarioSetup, ScenarioId);
        var catalogSetup = JsonSerializer.Deserialize<ScenarioSetup>(catalogAfter!.PayloadJson, DramaJson.Options);
        Assert.Contains(catalogSetup!.Cast, member => member.AgentId == SamGuid);
    }

    [Fact]
    public async Task Create_InactiveLibraryCharacterOrRemovedPersona_FailsFastWithNamedDiagnostics()
    {
        await using var db = await DramaTestDb.CreateAsync();
        await SeedFullCatalogAsync(db, maxOtherMen: 2, includeSecondOtherManInBaseSetup: true);
        await SeedLibraryOtherManAsync(db, SamDefId, "Sam", SamGuid);
        await SeedLibraryOtherManAsync(db, "char.retired-man", "Retired", "retired-man-guid");
        await db.Catalog.RetireAsync(CatalogKinds.CharacterDefinition, "char.retired-man");

        // 1. Inactive library CharacterDefinition fails DRAMA-CFG-001.
        var retiredRequest = new DramaSessionCreationRequest(
            Scenario: BuildScenario(),
            Title: "Bad Char",
            TendencyInfluence: 0.5m,
            CrossingPropensityScale: 1m,
            IntensityFloor: 1,
            IntensityCeiling: 5,
            IntensityPin: null,
            Tendencies: [],
            PersonaAgentId: GenesisTestData.Ken,
            Arrangement: "none",
            GenesisMode: GenesisMode.Review,
            AutoPlay: false,
            SeedValue: 1L,
            AddedOtherMen: [new SessionOtherManAddition("retired-man-guid", "Retired", "char.retired-man", "living-room")],
            RemovedOtherManIds: [SamGuid]);

        var retiredEx = await Assert.ThrowsAsync<DramaConfigurationException>(() => DramaSessionCreation.CreateAsync(
            db.Catalog,
            new CapturingSessionService(),
            db.Sessions,
            new EmptyProfileService(),
            new StubWardrobeReadiness(),
            assets: null,
            retiredRequest));
        Assert.Equal("DRAMA-CFG-001", retiredEx.Code);
        Assert.Contains("char.retired-man", retiredEx.Message, StringComparison.Ordinal);

        // 2. Removing the pinned PersonaAgentId fails DRAMA-CFG-002.
        var personaRequest = retiredRequest with
        {
            PersonaAgentId = SamGuid,
            AddedOtherMen = null,
            RemovedOtherManIds = [SamGuid],
        };
        var personaEx = await Assert.ThrowsAsync<DramaConfigurationException>(() => DramaSessionCreation.CreateAsync(
            db.Catalog,
            new CapturingSessionService(),
            db.Sessions,
            new EmptyProfileService(),
            new StubWardrobeReadiness(),
            assets: null,
            personaRequest));
        Assert.Equal("DRAMA-CFG-002", personaEx.Code);
        Assert.Contains("persona", personaEx.Message, StringComparison.OrdinalIgnoreCase);

        // 3. Inactive OriginType on an added other man fails DRAMA-CFG-001.
        await SeedEntryAsync(
            db,
            CatalogKinds.OriginType,
            "origin.retired",
            GenesisTestData.Origins()[GenesisTestData.OriginPreset],
            "Global",
            "Retired Origin");
        await db.Catalog.RetireAsync(CatalogKinds.OriginType, "origin.retired");
        await SeedLibraryOtherManAsync(db, "char.alex", "Alex", "alex-lib-guid");

        var badOriginRequest = retiredRequest with
        {
            AddedOtherMen =
            [
                new SessionOtherManAddition(
                    "alex-lib-guid",
                    "Alex",
                    "char.alex",
                    "living-room",
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        [GenesisTestData.Becky] = "origin.retired",
                    }),
            ],
            RemovedOtherManIds = [SamGuid],
        };
        var badOriginEx = await Assert.ThrowsAsync<DramaConfigurationException>(() => DramaSessionCreation.CreateAsync(
            db.Catalog,
            new CapturingSessionService(),
            db.Sessions,
            new EmptyProfileService(),
            new StubWardrobeReadiness(),
            assets: null,
            badOriginRequest));
        Assert.Equal("DRAMA-CFG-001", badOriginEx.Code);
        Assert.Contains("origin.retired", badOriginEx.Message, StringComparison.Ordinal);

        // 4. Removing down to 0 other men fails DRAMA-CFG-002 (DQ-15=B).
        var zeroMenRequest = retiredRequest with
        {
            AddedOtherMen = null,
            RemovedOtherManIds = [SamGuid, GenesisTestData.Dean],
        };
        var zeroMenEx = await Assert.ThrowsAsync<DramaConfigurationException>(() => DramaSessionCreation.CreateAsync(
            db.Catalog,
            new CapturingSessionService(),
            db.Sessions,
            new EmptyProfileService(),
            new StubWardrobeReadiness(),
            assets: null,
            zeroMenRequest));
        Assert.Equal("DRAMA-CFG-002", zeroMenEx.Code);
        Assert.Contains("DQ-15=B", zeroMenEx.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task LoadOptions_SyntheticPrincipalNotInScenarioOrLibrary_StillBlocksWithGen011()
    {
        await using var db = await DramaTestDb.CreateAsync();
        await SeedFullCatalogAsync(db, maxOtherMen: 2);

        var setup = GenesisTestData.Setup() with { MaxOtherMen = 2 };
        var withSynthetic = SessionCastBuilder.AddOtherMan(
            setup,
            new SessionOtherManAddition("synthetic-invented-id", "Ghost", "char.nonexistent", "living-room"));
        await db.Catalog.EditAsync(new DramaCatalogEntry(
            CatalogKinds.ScenarioSetup,
            ScenarioId,
            0,
            "Scenario:" + ScenarioId,
            DramaCatalogStatus.Active,
            DramaCatalogOrigin.Operator,
            null,
            "The Party",
            "synthetic test",
            "[]",
            JsonSerializer.Serialize(withSynthetic, DramaJson.Options),
            "hash-synthetic",
            DateTime.UtcNow,
            "test"));

        var ex = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => DramaSessionCreation.LoadOptionsAsync(db.Catalog, BuildScenario()));
        Assert.Equal("GEN-011", ex.Code);
        Assert.Contains("synthetic-invented-id", ex.Message, StringComparison.Ordinal);
    }

    private static async Task SeedFullCatalogAsync(
        DramaTestDb db,
        int maxOtherMen,
        bool includeSecondOtherManInBaseSetup = false)
    {
        foreach (var (entryId, roleId) in new[]
                 {
                     ("role.wife", "wife"),
                     ("role.husband", "husband"),
                     ("role.other-man", "other"),
                     ("role.background", "background"),
                 })
        {
            await SeedEntryAsync(
                db,
                CatalogKinds.RoleDefinition,
                entryId,
                new DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.RoleDefinition(roleId, [], [], [], []),
                "Global",
                roleId);
        }

        var roleEntryForPreset = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal)
        {
            [GenesisTestData.WifePreset] = ["role.wife"],
            [GenesisTestData.HusbandPreset] = ["role.husband"],
            [GenesisTestData.OtherManPreset] = ["role.other-man"],
            [GenesisTestData.BackgroundPreset] = ["role.background"],
            [GenesisTestData.SexualSelfPreset] = [],
            [GenesisTestData.MarriagePreset] = ["role.wife", "role.husband"],
        };
        foreach (var preset in GenesisTestData.Presets())
        {
            await SeedEntryAsync(
                db,
                CatalogKinds.CharacterPreset,
                preset.Key,
                preset.Value with { Roles = roleEntryForPreset[preset.Key] },
                "Global",
                preset.Key);
        }

        foreach (var character in GenesisTestData.Characters())
        {
            var speechProfile = character.Key switch
            {
                "char.becky" => new SpeechProfile(0, 3, 0, 2, SpeechAdoration.Praise, SpeechHusbandReference.None),
                "char.dean" => new SpeechProfile(2, 5, 1, 3, SpeechAdoration.Adore, SpeechHusbandReference.Compare),
                _ => new SpeechProfile(1, 3, 0, 1, SpeechAdoration.None, SpeechHusbandReference.None),
            };
            await SeedEntryAsync(
                db,
                CatalogKinds.CharacterDefinition,
                character.Key,
                character.Value with { SpeechProfile = speechProfile },
                "Global",
                character.Key);
        }

        foreach (var origin in GenesisTestData.Origins())
        {
            await SeedEntryAsync(db, CatalogKinds.OriginType, origin.Key, origin.Value, "Global", "Husband's best friend");
        }

        await SeedEntryAsync(
            db,
            CatalogKinds.OriginType,
            FriendOriginId,
            GenesisTestData.Origins()[GenesisTestData.OriginPreset],
            "Global",
            "Wife's friend");

        foreach (var rule in GenesisTestData.SeedRules())
        {
            await SeedEntryAsync(db, CatalogKinds.GenesisRule, rule.Key, rule.Value, "Global", rule.Key);
        }

        foreach (var click in GenesisTestData.ClickRules())
        {
            await SeedEntryAsync(db, CatalogKinds.CompatibilityRule, click.Key, click.Value, "Global", click.Key);
        }

        foreach (var reason in GenesisTestData.Reasons())
        {
            await SeedEntryAsync(db, CatalogKinds.ReasonDefinition, reason.Key, reason.Value, "Global", reason.Key);
        }

        await SeedEntryAsync(db, CatalogKinds.EngineSettings, "engine", EncounterPolicyResolverTests.Engine(), "Global", "Engine");
        await SeedEntryAsync(db, CatalogKinds.TimeframeProfile, "timeframe.party", GenesisTestData.Timeframe(), "Global", "Party");
        await SeedEntryAsync(db, CatalogKinds.IntensityRung, "rung.1", Rung(1, "Soft"), "Global", "Soft");
        await SeedEntryAsync(db, CatalogKinds.IntensityRung, "rung.5", Rung(5, "Explicit"), "Global", "Explicit");

        foreach (var (id, payload) in DramaFixtures.BudgetPolicies())
        {
            await SeedEntryAsync(db, CatalogKinds.ActBudgetPolicy, id, payload, "Global", id);
        }

        foreach (var (id, payload) in DramaFixtures.BudgetPolicyPackets())
        {
            await SeedEntryAsync(db, CatalogKinds.ActBudgetPolicyPacket, id, payload, "Global", id);
        }

        foreach (var policy in EncounterPolicyResolverTests.Policies())
        {
            await SeedEntryAsync(db, CatalogKinds.EncounterPolicy, policy.Id, policy, "Global", policy.Id);
        }

        var setup = GenesisTestData.Setup() with { MaxOtherMen = maxOtherMen };
        if (includeSecondOtherManInBaseSetup)
        {
            setup = SessionCastBuilder.AddOtherMan(
                setup,
                new SessionOtherManAddition(SamGuid, "Sam", SamDefId, "living-room"));
        }

        await SeedEntryAsync(db, CatalogKinds.ScenarioSetup, ScenarioId, setup, "Scenario:" + ScenarioId, "The Party");
    }

    private static async Task SeedLibraryOtherManAsync(DramaTestDb db, string defId, string title, string identityRef)
        => await SeedEntryAsync(
            db,
            CatalogKinds.CharacterDefinition,
            defId,
            LibraryOtherManDefinition(identityRef),
            "Global",
            title);

    private static CharacterDefinition LibraryOtherManDefinition(string identityRef)
    {
        var physical = new CharacterPhysicalAttributes(
            Age: "40", Height: "6'", Ethnicity: null, HairColour: null, HairStyle: null, EyeColour: null,
            SkinTone: null, SkinTexture: null, FaceShape: null, EyeShape: null, Eyebrows: null, NoseShape: null,
            LipsShape: null, Jawline: null, FacialHair: null, FacePiercings: null, BodyBuild: null, Silhouette: null,
            Adiposity: null, FatDistribution: null, MuscleMass: null, MuscleDefinition: null, BodyHair: null,
            BustSize: null, WaistSize: null, HipSize: null, ButtSize: null, ClothingStyle: null, DefaultClothing: null,
            DistinguishingMarks: null, Piercings: null, Tattoos: null, PubicHair: null, AttractivenessRating: 8,
            Scent: null, SexualSkill: null, SexualDrive: null, SexualConfidence: null, OralSkill: null,
            EndowmentLength: "Very long", EndowmentGirth: "Thick", Stamina: "Good", Recovery: "Fast",
            EjaculationIntensity: "Heavy", VaginalTightness: null, Sensitivity: null, Lubrication: null,
            OrgasmicCapacity: null, BustMeasurement: null, WaistMeasurement: null, HipMeasurement: null,
            FemaleGenitalia: null);

        return new CharacterDefinition(
            new CharacterIdentity(CharacterIdentitySource.LegacyCharacterTemplate, identityRef),
            new CharacterPresets(
                new PresetOptions([new PresetOption(GenesisTestData.OtherManPreset, 1m)]),
                new PresetOptions([new PresetOption(GenesisTestData.SexualSelfPreset, 1m)]),
                null),
            null,
            ["non-consent"],
            [],
            "Warm and easygoing.",
            Description: "A real library character.",
            PhysicalAttributes: physical,
            BaseStats: null,
            SpeechProfile: new SpeechProfile(1, 3, 0, 2, SpeechAdoration.Praise, SpeechHusbandReference.Mention));
    }

    private static async Task SeedEntryAsync(
        DramaTestDb db,
        string kind,
        string entryId,
        object payload,
        string scope,
        string title)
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
            title,
            "fixture",
            "[]",
            payloadJson,
            "hash-" + kind + "-" + entryId,
            DateTime.UtcNow,
            "seeder:test"));
    }

    private static IntensityRung Rung(int rung, string label)
        => new(
            rung,
            label,
            new IntensityDirectives("scene", "prose", "voice", "tone", "focus", "heat"),
            [],
            [],
            "phase-" + rung,
            SpeechExplicitnessCeiling: rung >= 5 ? 3 : 0);

    private static Scenario BuildScenario(bool includeExtraUncastOtherMan = false)
    {
        var characters = new List<Character>
        {
            new() { Id = GenesisTestData.Becky, Name = "Becky", Role = "Wife" },
            new() { Id = GenesisTestData.Ken, Name = "Ken", Role = "Husband" },
            new() { Id = GenesisTestData.Dean, Name = "Dean", Role = "OtherMan" },
            new() { Id = GenesisTestData.Host, Name = "Host", Role = "Background" },
        };
        if (includeExtraUncastOtherMan)
        {
            characters.Add(new Character { Id = MarcusId, Name = "Marcus", Role = "OtherMan" });
        }

        return new Scenario
        {
            Id = ScenarioId,
            Name = "The Party",
            Characters = characters,
        };
    }

    private sealed class CapturingSessionService : ISessionService
    {
        public List<RolePlaySession> Saved { get; } = [];

        public Task SaveRolePlaySessionAsync(RolePlaySession session, CancellationToken cancellationToken = default)
        {
            Saved.Add(session);
            return Task.CompletedTask;
        }

        public Task<RolePlaySession?> LoadRolePlaySessionAsync(string sessionId, CancellationToken cancellationToken = default)
            => Task.FromResult<RolePlaySession?>(Saved.FirstOrDefault(s => s.Id == sessionId));

        public Task SaveStorySessionAsync(StorySession session, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<StorySession?> LoadStorySessionAsync(string sessionId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<SessionListItem>> GetSessionsByTypeAsync(string sessionType, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<SessionExportEnvelope?> GetExportEnvelopeAsync(string sessionId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> DeleteAsync(string sessionId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class EmptyProfileService : ICharacterProfileService
    {
        public Task<CharacterProfile?> GetAsync(string id, CancellationToken cancellationToken = default) => Task.FromResult<CharacterProfile?>(null);
        public Task<IReadOnlyList<CharacterProfile>> GetAllAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<CharacterProfile>>([]);
        public Task<IReadOnlyList<CharacterProfile>> GetByRoleAsync(string targetRole, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<CharacterProfile>>([]);
        public Task SaveAsync(CharacterProfile profile, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task EnsureDefaultsAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class StubWardrobeReadiness : ICharacterWardrobeReadinessResolver
    {
        private readonly string? _ownerId;
        private readonly CharacterWardrobeReadinessItem? _item;

        public StubWardrobeReadiness(string? ownerId = null, string? assetId = null, string? name = null, string? prose = null)
        {
            _ownerId = ownerId;
            if (ownerId is not null && assetId is not null && name is not null)
            {
                _item = new CharacterWardrobeReadinessItem(
                    new CharacterWardrobeLink { Id = "link-1", CharacterTemplateId = ownerId, WardrobeAssetId = assetId },
                    new SceneAsset
                    {
                        Id = assetId,
                        Name = name,
                        Type = SceneAssetType.Wardrobe,
                        NarrativeDescription = prose ?? string.Empty,
                        WardrobeHints = WardrobeGarmentHint.Everyday,
                    },
                    []);
            }
        }

        public Task<IReadOnlyList<CharacterWardrobeReadinessItem>> ResolveForOwnerAsync(string ownerId, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<CharacterWardrobeReadinessItem>>(_item is not null && ownerId == _ownerId ? [_item] : []);

        public Task<IReadOnlyList<CharacterWardrobeReadinessItem>?> TryResolveForOwnerAsync(string ownerId, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<CharacterWardrobeReadinessItem>?>(_item is not null && ownerId == _ownerId ? [_item] : null);
    }

    private sealed class StubGenesisClient : IDramaGenesisClient
    {
        public Task<DramaGenesisProposalResult> ProposeAsync(DramaGenesisProposalRequest request, CancellationToken cancellationToken = default)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var origins = new List<GenesisProposalOrigin>();
            foreach (var pair in request.Context.OpenPairs)
            {
                if (seen.Add(GenesisCollections.OrderedKey(pair.A, pair.B)))
                {
                    origins.Add(new GenesisProposalOrigin(pair.A, pair.B, GenesisTestData.OriginPreset, "Fixture origin."));
                }
            }

            var proposal = new GenesisProposal(origins, [], [], null, "An evening with two other men.");
            return Task.FromResult(new DramaGenesisProposalResult(proposal, [], 1, []));
        }
    }

    private sealed class NoOpDebugSink : IRolePlayDebugEventSink
    {
        public Task WriteAsync(RolePlayDebugEventRecord record, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
