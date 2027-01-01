using System.Text.Json;
using DreamGenClone.Application.Abstractions;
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
using DreamGenClone.Domain.RolePlay.Drama.World;
using DreamGenClone.Domain.StoryAnalysis;
using DreamGenClone.Infrastructure.RolePlay.Drama.Llm;
using DreamGenClone.Tests.RolePlay.Drama.Director;
using DreamGenClone.Tests.RolePlay.Drama.Llm;
using DreamGenClone.Tests.RolePlay.Drama.Orchestration;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Genesis;
using DreamGenClone.Web.Application.RolePlay.Drama.Journal;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.Scenarios;
using DreamGenClone.Web.Domain.Scenarios;
using ChannelFormat = DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.ChannelFormat;
using Range = DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.Range;

namespace DreamGenClone.Tests.RolePlay.Drama.Genesis;

/// <summary>
/// D-527 Phase 6 Slice 6C (I-68; DQ-14=A, DQ-16=1+X+R1, DQ-18=A): end-to-end SQLite tests covering
/// <see cref="DramaCastAdmissionService"/> via <see cref="IDramaSessionService"/>, additive <c>PinnedCatalogJson</c>
/// extension, <c>SettingsJson</c> updates, step-scoped <see cref="DramaStepPlanner.EffectiveSetupAt"/> catalog
/// loading, post-admission step play, bit-for-bit <see cref="DramaReplayer.ReplayToAsync"/> hash proof,
/// <see cref="DramaStepOrchestrator.RetryStepAsync"/> / truncation rollback, fail-fast diagnostics, and open-origin
/// <see cref="GenesisProposalContext"/> deduplication.
/// </summary>
public sealed class DramaCastAdmissionServiceTests
{
    private const string SessionId = "session-admit-1";
    private const string ScenarioId = GenesisTestData.ScenarioId;
    private const string SamGuid = "4684be8f-73d4-4599-bd9b-3369eddba7d3";
    private const string SamDefId = "char.sam";
    private const string MarcusId = "marcus-scenario-char";
    private const string MarcusDefId = "char.marcus";
    private const string SamBoundaryId = "boundary.sam-personal";
    private const string FriendOriginId = "origin.wife-friend";
    private const string StrangerOriginId = "origin.stranger";
    private const string SecondOtherPresetId = "om.charmer";

    private const string PrologueRenderText =
        "<public>The room is quiet and warm with the evening's arrival already underway. Becky and Ken stand by the "
        + "table in the living room while Dean leans near the doorway, the party's low murmur carrying through the hall. "
        + "Their marriage is visible in easy glances, the situation is a staying night at a friend's house, and each of "
        + "them carries unspoken wants as the night begins.</public>";

    private const string MomentRenderText =
        "<public>They trade an easy smile across the room while the conversation warms between them.</public>";

    private const string CloseText = "The evening moves forward while the room stays lively around them.";
    private const string VerifierPass = "{\"violations\":[]}";
    private const string ExtractionEmpty = "{\"facts\":[]}";

    [Fact]
    public async Task EndToEndAdmission_ExtendsPinsUpdatesSettingsPlaysPostAdmissionStepAndReplaysBitForBit()
    {
        await using var harness = await AdmissionTestHarness.CreateAsync(
            maxOtherMen: 3,
            includeExtraScenarioCharacter: true,
            samBoundaryRule: true,
            responses:
            [
                // Step 1 (Opening / Prologue): scene + 3 positions (becky, ken, dean) + verifier + extraction.
                // Wait: Opening has scene + positions (Engine-controlled principals) + verifier + extraction (no close!).
                PrologueRenderText,
                PrologueRenderText,
                PrologueRenderText,
                PrologueRenderText,
                VerifierPass,
                ExtractionEmpty,
                // Step 3 (Moment after Step 2 CastAdmission): scene + 2 positions (wife, other) + verifier + extraction + close!
                MomentRenderText,
                MomentRenderText,
                MomentRenderText,
                VerifierPass,
                ExtractionEmpty,
                CloseText,
            ]);

        // 0. Accept step-0 genesis (writes real full PinnedCatalogJson including ActBudgetPolicy / EncounterPolicy).
        await harness.SessionService.AutoAcceptGenesisAsync(SessionId);

        var sessionAtStep0 = await harness.Db.Sessions.GetSessionAsync(SessionId);
        Assert.NotNull(sessionAtStep0);
        var originalResolvedSetupJson = sessionAtStep0!.ResolvedSetupJson;
        var pinsAtStep0 = ParsePins(sessionAtStep0.PinnedCatalogJson);
        Assert.False(pinsAtStep0[CatalogKinds.BoundaryRule].ContainsKey(SamBoundaryId));

        // 1. Play step 1 (Opening beat) with the original 3-principal cast (Becky, Ken, Dean).
        var step1 = await harness.SessionService.PlayStepAsync(SessionId);
        Assert.Equal(DramaStepStatus.Committed, step1.Status);
        Assert.Equal(1, step1.StepIndex);

        // 2. Load mid-session cast admission options (DQ-14=A, DQ-18=A, 4-axis speech).
        var options = await harness.SessionService.LoadCastAdmissionOptionsAsync(SessionId);
        Assert.Equal(1, options.CurrentOtherManCount);
        Assert.Equal(3, options.MaxOtherMen);
        Assert.True(options.CanAdmit);
        Assert.Contains(options.Candidates, c => c.AgentId == SamGuid && c.CharacterDefinitionId == SamDefId && c.SourceLabel == "Character library");
        Assert.Contains(options.Candidates, c => c.AgentId == MarcusId && c.CharacterDefinitionId == MarcusDefId && c.SourceLabel == "Scenario character");
        Assert.DoesNotContain(options.Candidates, c => c.AgentId == GenesisTestData.Dean);
        Assert.Contains(options.PersonalityPresets, p => p.PresetId == GenesisTestData.OtherManPreset);
        Assert.Contains(options.PersonalityPresets, p => p.PresetId == SecondOtherPresetId);
        Assert.DoesNotContain(options.PersonalityPresets, p => p.PresetId == GenesisTestData.WifePreset);
        Assert.Contains(options.SexualSelfPresets, p => p.PresetId == GenesisTestData.SexualSelfPreset);
        Assert.Equal([GenesisTestData.Becky, GenesisTestData.Ken, GenesisTestData.Dean], options.RequiredPartners.Select(p => p.AgentId).ToList());
        Assert.Contains(options.Locations, l => l.LocationId == "living-room" && !l.IsOffStage);
        Assert.Contains(options.Locations, l => l.LocationId == LocationVocabulary.OffStageId && l.IsOffStage);
        Assert.NotEmpty(options.VocalChoices);
        Assert.NotEmpty(options.ExplicitChoices);
        Assert.Equal(["None", "Praise", "Adore"], options.PussyAdorationChoices.Select(c => c.Value).ToList());
        Assert.Equal(["None", "Mention", "Compare", "Claim"], options.HusbandReferenceChoices.Select(c => c.Value).ToList());

        // 3. Admit Sam at step 2 with explicit presets, 4-axis speech pins (including Vocal=1), DQ-18=A origins, and living-room!
        var admissionRequest = new DramaCastAdmissionRequest(
            SessionId: SessionId,
            AgentId: SamGuid,
            CharacterDefinitionId: SamDefId,
            PersonalityPresetId: SecondOtherPresetId,
            SexualSelfPresetId: GenesisTestData.SexualSelfPreset,
            ArrivalLocationId: "living-room",
            PairOrigins: new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [GenesisTestData.Becky] = GenesisTestData.OriginPreset,
                [GenesisTestData.Ken] = FriendOriginId,
                [GenesisTestData.Dean] = StrangerOriginId,
            },
            OffStage: false,
            DisplayName: "Sam",
            SpeechVocal: 1,
            SpeechExplicit: 1,
            SpeechAdoration: SpeechAdoration.Praise,
            SpeechHusbandReference: SpeechHusbandReference.Mention);

        var admission = await harness.SessionService.AdmitOtherManAsync(admissionRequest);
        Assert.Equal(2, admission.StepIndex);
        Assert.Equal(SamGuid, admission.AgentId);
        Assert.Equal("Sam", admission.DisplayName);
        Assert.Equal("living-room", admission.LocationId);
        Assert.Equal(2, admission.CurrentOtherManCount);
        Assert.Equal(3, admission.MaxOtherMen);

        // Verify immutable step-0 ResolvedSetupJson, additive PinnedCatalogJson (no downgrade), and SettingsJson updates.
        var sessionAtStep2 = await harness.Db.Sessions.GetSessionAsync(SessionId);
        Assert.NotNull(sessionAtStep2);
        Assert.Equal(originalResolvedSetupJson, sessionAtStep2!.ResolvedSetupJson);
        Assert.Equal(2, sessionAtStep2.HeadStepIndex);
        Assert.Equal(2, sessionAtStep2.ProjectionStepIndex);
        Assert.Equal(admission.StateHashAfter, sessionAtStep2.HeadStateHash);

        var pinsAtStep2 = ParsePins(sessionAtStep2.PinnedCatalogJson);
        foreach (var kindPair in pinsAtStep0)
        {
            Assert.True(pinsAtStep2.ContainsKey(kindPair.Key));
            foreach (var entryPair in kindPair.Value)
            {
                Assert.Equal(entryPair.Value, pinsAtStep2[kindPair.Key][entryPair.Key]);
            }
        }

        Assert.True(pinsAtStep2[CatalogKinds.CharacterDefinition].ContainsKey(SamDefId));
        Assert.True(pinsAtStep2[CatalogKinds.CharacterPreset].ContainsKey(SecondOtherPresetId));
        Assert.True(pinsAtStep2[CatalogKinds.OriginType].ContainsKey(FriendOriginId));
        Assert.True(pinsAtStep2[CatalogKinds.OriginType].ContainsKey(StrangerOriginId));
        Assert.True(pinsAtStep2[CatalogKinds.BoundaryRule].ContainsKey(SamBoundaryId));

        var updatedSettings = JsonSerializer.Deserialize<SessionSettings>(sessionAtStep2.SettingsJson, DramaJson.Options)!;
        Assert.Equal(AgentControl.Engine, updatedSettings.AgentControl[SamGuid]);
        Assert.NotNull(updatedSettings.PresetOverrides);
        var samOverride = updatedSettings.PresetOverrides![SamGuid];
        Assert.Equal(SecondOtherPresetId, samOverride.PersonalityPresetId);
        Assert.Equal(GenesisTestData.SexualSelfPreset, samOverride.SexualSelfPresetId);
        Assert.Equal(1, samOverride.SpeechVocal);
        Assert.Equal(1, samOverride.SpeechExplicit);
        Assert.Equal(SpeechAdoration.Praise, samOverride.SpeechAdoration);
        Assert.Equal(SpeechHusbandReference.Mention, samOverride.SpeechHusbandReference);

        // Verify debug event emitted.
        Assert.Contains(harness.Sink.Events, e => e.EventKind == DramaCastAdmissionService.CastAdmittedDebugEventKind && e.CorrelationId == admission.StepId);

        // 4. Verify EffectiveSetupAt via DramaStepCatalogBuilder.LoadAsync at step < m (1) vs step >= m (2)!
        var committedAfterAdmission = await harness.Db.Journal.LoadCommittedStepsAsync(SessionId);
        var catalogBeforeAdmission = await harness.CatalogBuilder.LoadAsync(sessionAtStep2, updatedSettings, committedAfterAdmission, targetStepIndex: 1);
        var catalogAtAdmission = await harness.CatalogBuilder.LoadAsync(sessionAtStep2, updatedSettings, committedAfterAdmission, targetStepIndex: 2);

        Assert.DoesNotContain(catalogBeforeAdmission.Setup.Cast, m => m.AgentId == SamGuid);
        Assert.DoesNotContain(catalogBeforeAdmission.BoundaryRules, b => b.Id == SamBoundaryId);

        var samMember = Assert.Single(catalogAtAdmission.Setup.Cast, m => m.AgentId == SamGuid);
        Assert.NotNull(samMember.Body);
        Assert.NotNull(samMember.Wardrobe);
        Assert.Contains(samMember.Wardrobe!.Catalogue, g => g.Name == "Linen Shirt");
        Assert.Contains(catalogAtAdmission.BoundaryRules, b => b.Id == SamBoundaryId);
        Assert.True(catalogAtAdmission.Voices.ContainsKey(SamDefId));

        // 5. Play step 3 (a Moment storylet that binds the newly admitted other man!) AFTER admission!
        var step3 = await harness.SessionService.PlayStepAsync(SessionId);
        Assert.Equal(DramaStepStatus.Committed, step3.Status);
        Assert.Equal(3, step3.StepIndex);

        var committedAfterStep3 = await harness.Db.Journal.LoadCommittedStepsAsync(SessionId);
        Assert.Equal(4, committedAfterStep3.Count);
        Assert.Equal(DramaStepKind.Genesis, committedAfterStep3[0].Kind);
        Assert.Equal(DramaStepKind.Opening, committedAfterStep3[1].Kind);
        Assert.Equal(DramaStepKind.CastAdmission, committedAfterStep3[2].Kind);
        Assert.Equal(DramaStepKind.Moment, committedAfterStep3[3].Kind);

        // Verify DramaReplayer reproduces EVERY single step hash (0, 1, 2, 3) bit-for-bit!
        var replay0 = await harness.Replayer.ReplayToAsync(SessionId, 0);
        var replay1 = await harness.Replayer.ReplayToAsync(SessionId, 1);
        var replay2 = await harness.Replayer.ReplayToAsync(SessionId, 2);
        var replay3 = await harness.Replayer.ReplayToAsync(SessionId, 3);

        Assert.Equal(committedAfterStep3[0].StateHashAfter, replay0.StateHash);
        Assert.Equal(step1.StateHashAfter, replay1.StateHash);
        Assert.Equal(admission.StateHashAfter, replay2.StateHash);
        Assert.Equal(step3.StateHashAfter, replay3.StateHash);

        Assert.False(replay1.State.Agents.ContainsKey(SamGuid));
        Assert.True(replay2.State.Agents.ContainsKey(SamGuid));
        Assert.True(replay3.State.Agents.ContainsKey(SamGuid));
        Assert.True(replay3.State.Dyads.ContainsKey($"{GenesisTestData.Becky}|{SamGuid}"));
        Assert.True(replay3.State.Dyads.ContainsKey($"{GenesisTestData.Ken}|{SamGuid}"));
        Assert.True(replay3.State.Dyads.ContainsKey($"{GenesisTestData.Dean}|{SamGuid}"));
        Assert.Contains(replay3.State.Facts, f => f.FactTypeId == CastAdmissionBuilder.CastAdmittedFactType && Equals(f.Args["agent"], SamGuid));
        Assert.Contains(replay3.State.Facts, f => f.FactTypeId == GarmentFactTypes.Worn && Equals(f.Args["agent"], SamGuid));

        // Verify transcript, night board, and director panel render over committed steps containing CastAdmission with ZERO errors!
        var transcript = DramaTranscriptBuilder.Build(committedAfterStep3, replay3.State, catalogAtAdmission.Timeframe);
        Assert.NotEmpty(transcript);
        var nightBoard = DramaNightViewBuilder.Build(committedAfterStep3, catalogAtAdmission.Timeframe);
        Assert.Equal(3, nightBoard.Beats);
        var directorPanel = DirectorPanelViewBuilder.Build(committedAfterStep3[2]);
        Assert.Contains(directorPanel.Facts, f => f.FactTypeId == CastAdmissionBuilder.CastAdmittedFactType);

        // Reloading options now reflects 2 / 3 other men and includes Sam as a required partner for any 3rd man!
        var optionsAfter = await harness.SessionService.LoadCastAdmissionOptionsAsync(SessionId);
        Assert.Equal(2, optionsAfter.CurrentOtherManCount);
        Assert.DoesNotContain(optionsAfter.Candidates, c => c.AgentId == SamGuid);
        Assert.Contains(optionsAfter.RequiredPartners, p => p.AgentId == SamGuid);
    }

    [Fact]
    public async Task RetryStepAndTruncationRollback_BeforeAdmission_CleanlyRestoresOriginalCast()
    {
        await using var harness = await AdmissionTestHarness.CreateAsync(
            maxOtherMen: 2,
            responses:
            [
                // Step 1 (Opening)
                PrologueRenderText,
                PrologueRenderText,
                PrologueRenderText,
                PrologueRenderText,
                VerifierPass,
                ExtractionEmpty,
                // Step 2 (RetryStep replaces truncated CastAdmission with a normal Moment on original cast!)
                MomentRenderText,
                MomentRenderText,
                MomentRenderText,
                VerifierPass,
                ExtractionEmpty,
                CloseText,
            ]);

        await harness.SessionService.AutoAcceptGenesisAsync(SessionId);
        var step1 = await harness.SessionService.PlayStepAsync(SessionId);
        Assert.Equal(DramaStepStatus.Committed, step1.Status);

        var admission = await harness.SessionService.AdmitOtherManAsync(new DramaCastAdmissionRequest(
            SessionId,
            SamGuid,
            SamDefId,
            GenesisTestData.OtherManPreset,
            GenesisTestData.SexualSelfPreset,
            "living-room",
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [GenesisTestData.Becky] = GenesisTestData.OriginPreset,
                [GenesisTestData.Ken] = FriendOriginId,
                [GenesisTestData.Dean] = StrangerOriginId,
            }));
        Assert.Equal(2, admission.StepIndex);

        // RetryProse on a CastAdmission step fails fast with DRAMA-CFG-002 (no prose to retry).
        var proseErr = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => harness.SessionService.RetryProseAsync(SessionId, 2));
        Assert.Equal("DRAMA-CFG-002", proseErr.Code);

        // RetryStep on the CastAdmission head step truncates the admission, strips Sam from SettingsJson,
        // and plays step 2 cleanly against the original pre-admission cast!
        var retried = await harness.SessionService.RetryStepAsync(SessionId, 2);
        Assert.Equal(DramaStepStatus.Committed, retried.Status);
        Assert.Equal(DramaStepKind.Moment, retried.Kind);
        Assert.Equal(2, retried.StepIndex);

        var sessionAfterRetry = await harness.Db.Sessions.GetSessionAsync(SessionId);
        Assert.NotNull(sessionAfterRetry);
        var settingsAfterRetry = JsonSerializer.Deserialize<SessionSettings>(sessionAfterRetry!.SettingsJson, DramaJson.Options)!;
        Assert.False(settingsAfterRetry.AgentControl.ContainsKey(SamGuid));
        Assert.True(settingsAfterRetry.PresetOverrides is null || !settingsAfterRetry.PresetOverrides.ContainsKey(SamGuid));

        var replayAfterRetry = await harness.Replayer.ReplayToAsync(SessionId, 2);
        Assert.Equal(retried.StateHashAfter, replayAfterRetry.StateHash);
        Assert.False(replayAfterRetry.State.Agents.ContainsKey(SamGuid));

        var allRows = await harness.Db.Journal.LoadStepsAsync(SessionId);
        Assert.Contains(allRows, row => row.StepIndex == 2 && row.Kind == DramaStepKind.CastAdmission && row.Status == DramaStepStatus.Truncated);
        Assert.Contains(allRows, row => row.StepIndex == 2 && row.Kind == DramaStepKind.Moment && row.Status == DramaStepStatus.Committed);
    }

    [Fact]
    public async Task V1Session_FailsFastWithDramaMig001_OnOptionsAndAdmit()
    {
        await using var harness = await AdmissionTestHarness.CreateAsync(maxOtherMen: 2);
        await harness.SessionService.AutoAcceptGenesisAsync(SessionId);

        var session = await harness.Db.Sessions.GetSessionAsync(SessionId);
        await harness.Db.Sessions.UpsertSessionAsync(session! with { EngineSchemaVersion = 1 });

        var optErr = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => harness.SessionService.LoadCastAdmissionOptionsAsync(SessionId));
        Assert.Equal("DRAMA-MIG-001", optErr.Code);

        var admitErr = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => harness.SessionService.AdmitOtherManAsync(new DramaCastAdmissionRequest(
                SessionId,
                SamGuid,
                SamDefId,
                GenesisTestData.OtherManPreset,
                GenesisTestData.SexualSelfPreset,
                "living-room",
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    [GenesisTestData.Becky] = GenesisTestData.OriginPreset,
                    [GenesisTestData.Ken] = FriendOriginId,
                    [GenesisTestData.Dean] = StrangerOriginId,
                })));
        Assert.Equal("DRAMA-MIG-001", admitErr.Code);
    }

    [Fact]
    public async Task OverCapacityMissingDq18OriginInactiveCatalogAndVersionDrift_FailFast()
    {
        // 1. Over-capacity fails DRAMA-CFG-002 (maxOtherMen = 1 while Dean is already in cast).
        await using (var fullHarness = await AdmissionTestHarness.CreateAsync(maxOtherMen: 1))
        {
            await fullHarness.SessionService.AutoAcceptGenesisAsync(SessionId);
            var fullOptions = await fullHarness.SessionService.LoadCastAdmissionOptionsAsync(SessionId);
            Assert.False(fullOptions.CanAdmit);
            Assert.Equal(1, fullOptions.CurrentOtherManCount);
            Assert.Equal(1, fullOptions.MaxOtherMen);

            var capErr = await Assert.ThrowsAsync<DramaConfigurationException>(
                () => fullHarness.SessionService.AdmitOtherManAsync(new DramaCastAdmissionRequest(
                    SessionId,
                    SamGuid,
                    SamDefId,
                    GenesisTestData.OtherManPreset,
                    GenesisTestData.SexualSelfPreset,
                    "living-room",
                    new Dictionary<string, string>(StringComparer.Ordinal)
                    {
                        [GenesisTestData.Becky] = GenesisTestData.OriginPreset,
                        [GenesisTestData.Ken] = FriendOriginId,
                        [GenesisTestData.Dean] = StrangerOriginId,
                    })));
            Assert.Equal("DRAMA-CFG-002", capErr.Code);
            Assert.Contains("maxOtherMen", capErr.Message, StringComparison.Ordinal);
        }

        // 2. Missing DQ-18 origin, inactive CharacterDefinition, and version drift on an already-pinned preset.
        await using var harness = await AdmissionTestHarness.CreateAsync(maxOtherMen: 3);
        await harness.SessionService.AutoAcceptGenesisAsync(SessionId);

        var missingOriginErr = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => harness.SessionService.AdmitOtherManAsync(new DramaCastAdmissionRequest(
                SessionId,
                SamGuid,
                SamDefId,
                GenesisTestData.OtherManPreset,
                GenesisTestData.SexualSelfPreset,
                "living-room",
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    [GenesisTestData.Becky] = GenesisTestData.OriginPreset,
                    [GenesisTestData.Ken] = FriendOriginId,
                })));
        Assert.Equal("DRAMA-CFG-002", missingOriginErr.Code);
        Assert.Contains(GenesisTestData.Dean, missingOriginErr.Message, StringComparison.Ordinal);

        // Inactive CharacterDefinition fails DRAMA-CFG-001.
        await harness.Db.Catalog.RetireAsync(CatalogKinds.CharacterDefinition, SamDefId);
        var retiredErr = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => harness.SessionService.AdmitOtherManAsync(new DramaCastAdmissionRequest(
                SessionId,
                SamGuid,
                SamDefId,
                GenesisTestData.OtherManPreset,
                GenesisTestData.SexualSelfPreset,
                "living-room",
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    [GenesisTestData.Becky] = GenesisTestData.OriginPreset,
                    [GenesisTestData.Ken] = FriendOriginId,
                    [GenesisTestData.Dean] = StrangerOriginId,
                })));
        Assert.Equal("DRAMA-CFG-001", retiredErr.Code);

        // Already-pinned preset bumped to a newer version fails DRAMA-CFG-001 (never silently re-pins or downgrades!).
        await harness.Db.Catalog.EditAsync(new DramaCatalogEntry(
            CatalogKinds.CharacterPreset,
            GenesisTestData.OtherManPreset,
            0,
            "Global",
            DramaCatalogStatus.Active,
            DramaCatalogOrigin.Operator,
            null,
            GenesisTestData.OtherManPreset,
            "bumped preset description",
            "[]",
            JsonSerializer.Serialize(
                GenesisTestData.Presets()[GenesisTestData.OtherManPreset] with { Roles = ["role.other-man"] },
                DramaJson.Options),
            "hash-bumped-preset",
            DateTime.UtcNow,
            "test"));
        await harness.SeedLibrarySamAsync(MarcusDefId, "Marcus", MarcusId);

        var driftErr = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => harness.SessionService.AdmitOtherManAsync(new DramaCastAdmissionRequest(
                SessionId,
                MarcusId,
                MarcusDefId,
                GenesisTestData.OtherManPreset,
                GenesisTestData.SexualSelfPreset,
                "living-room",
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    [GenesisTestData.Becky] = GenesisTestData.OriginPreset,
                    [GenesisTestData.Ken] = FriendOriginId,
                    [GenesisTestData.Dean] = StrangerOriginId,
                })));
        Assert.Equal("DRAMA-CFG-001", driftErr.Code);
        Assert.Contains("never downgrades or re-pins", driftErr.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RetryStepRollback_RemovesAddedPinKeysAllowingV2CharacterDefinitionReAdmissionWithoutDrift()
    {
        const string lateId = "c8e1a2b3-4d5e-6f70-8192-a3b4c5d6e7f8";
        const string lateDefId = "char.late-arrival";
        const string lateBoundaryId = "boundary.late-personal";

        await using var harness = await AdmissionTestHarness.CreateAsync(
            maxOtherMen: 3,
            responses:
            [
                // Step 1 (Opening)
                PrologueRenderText,
                PrologueRenderText,
                PrologueRenderText,
                PrologueRenderText,
                VerifierPass,
                ExtractionEmpty,
                // Step 2 (RetryStep replaces rolled-back CastAdmission with a normal Moment on original cast)
                MomentRenderText,
                MomentRenderText,
                MomentRenderText,
                VerifierPass,
                ExtractionEmpty,
                CloseText,
            ]);

        await harness.SessionService.AutoAcceptGenesisAsync(SessionId);
        var step1 = await harness.SessionService.PlayStepAsync(SessionId);
        Assert.Equal(DramaStepStatus.Committed, step1.Status);

        // Seed a brand-new library CharacterDefinition + Character:* BoundaryRule AFTER step-0 genesis (not yet pinned),
        // and remove FactType/cast-admitted from PinnedCatalogJson so it is additively pinned and tracked too!
        await harness.SeedLibrarySamAsync(lateDefId, "Late", lateId);
        await harness.Db.Catalog.SeedAsync(new DramaCatalogEntry(
            CatalogKinds.BoundaryRule,
            lateBoundaryId,
            0,
            "Character:" + lateId,
            DramaCatalogStatus.Active,
            DramaCatalogOrigin.ContentPack,
            "test",
            "Late personal boundary",
            "fixture",
            "[]",
            JsonSerializer.Serialize(
                new BoundaryRule(new CharacterBoundaryScope(lateId), BoundaryKind.Tag, ["no-rough"], null, null),
                DramaJson.Options),
            "hash-late-boundary",
            DateTime.UtcNow,
            "seeder:test"));

        var preSession = await harness.Db.Sessions.GetSessionAsync(SessionId);
        var prePins = ParsePins(preSession!.PinnedCatalogJson);
        prePins[CatalogKinds.FactType].Remove(CastAdmissionBuilder.CastAdmittedFactType);
        await harness.Db.Sessions.UpsertSessionAsync(preSession with
        {
            PinnedCatalogJson = JsonSerializer.Serialize(prePins, DramaJson.Options),
        });

        var admitReq = new DramaCastAdmissionRequest(
            SessionId,
            lateId,
            lateDefId,
            GenesisTestData.OtherManPreset,
            GenesisTestData.SexualSelfPreset,
            "living-room",
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [GenesisTestData.Becky] = GenesisTestData.OriginPreset,
                [GenesisTestData.Ken] = FriendOriginId,
                [GenesisTestData.Dean] = StrangerOriginId,
            });

        // 1. Admit actor -> pins CharacterDefinition/char.late-arrival (v1), BoundaryRule/boundary.late-personal (v1),
        //    and FactType/cast-admitted (v1), recording all three in AddedPinKeys!
        var firstAdmit = await harness.SessionService.AdmitOtherManAsync(admitReq);
        Assert.Equal(2, firstAdmit.StepIndex);

        var sessionAtStep2 = await harness.Db.Sessions.GetSessionAsync(SessionId);
        var pinsAtStep2 = ParsePins(sessionAtStep2!.PinnedCatalogJson);
        Assert.Equal(1, pinsAtStep2[CatalogKinds.CharacterDefinition][lateDefId]);
        Assert.Equal(1, pinsAtStep2[CatalogKinds.BoundaryRule][lateBoundaryId]);
        Assert.Equal(1, pinsAtStep2[CatalogKinds.FactType][CastAdmissionBuilder.CastAdmittedFactType]);

        var committedStep2 = (await harness.Db.Journal.LoadCommittedStepsAsync(SessionId)).Single(s => s.StepIndex == 2);
        var step2Delta = DramaJournalDelta.Parse(committedStep2.DeltasJson, 2);
        Assert.NotNull(step2Delta.CastAdmission?.AddedPinKeys);
        Assert.Contains($"{CatalogKinds.CharacterDefinition}|{lateDefId}", step2Delta.CastAdmission!.AddedPinKeys!);
        Assert.Contains($"{CatalogKinds.BoundaryRule}|{lateBoundaryId}", step2Delta.CastAdmission.AddedPinKeys!);
        Assert.Contains($"{CatalogKinds.FactType}|{CastAdmissionBuilder.CastAdmittedFactType}", step2Delta.CastAdmission.AddedPinKeys!);

        // 2. Roll back step 2 via RetryStepAsync -> PinnedCatalogJson no longer contains the rolled-back pins!
        var retried = await harness.SessionService.RetryStepAsync(SessionId, 2);
        Assert.Equal(DramaStepStatus.Committed, retried.Status);
        Assert.Equal(DramaStepKind.Moment, retried.Kind);

        var sessionAfterRollback = await harness.Db.Sessions.GetSessionAsync(SessionId);
        var pinsAfterRollback = ParsePins(sessionAfterRollback!.PinnedCatalogJson);
        Assert.False(pinsAfterRollback[CatalogKinds.CharacterDefinition].ContainsKey(lateDefId));
        Assert.False(pinsAfterRollback[CatalogKinds.BoundaryRule].ContainsKey(lateBoundaryId));
        Assert.False(pinsAfterRollback[CatalogKinds.FactType].ContainsKey(CastAdmissionBuilder.CastAdmittedFactType));
        // Original step-0 pins remain intact!
        Assert.Equal(1, pinsAfterRollback[CatalogKinds.CharacterDefinition]["char.becky"]);

        // 3. Bump char.late-arrival to v2 and re-admit cleanly without DRAMA-CFG-001!
        await harness.Db.Catalog.EditAsync(new DramaCatalogEntry(
            CatalogKinds.CharacterDefinition,
            lateDefId,
            0,
            "Global",
            DramaCatalogStatus.Active,
            DramaCatalogOrigin.Operator,
            null,
            "Late v2",
            "updated character definition",
            "[]",
            JsonSerializer.Serialize(BuildSamDefinition(lateId) with { Voice = "Calm, steady v2." }, DramaJson.Options),
            "hash-late-v2",
            DateTime.UtcNow,
            "operator"));

        var secondAdmit = await harness.SessionService.AdmitOtherManAsync(admitReq);
        Assert.Equal(3, secondAdmit.StepIndex);
        var pinsAtStep3 = ParsePins((await harness.Db.Sessions.GetSessionAsync(SessionId))!.PinnedCatalogJson);
        Assert.Equal(2, pinsAtStep3[CatalogKinds.CharacterDefinition][lateDefId]);
        Assert.Equal(1, pinsAtStep3[CatalogKinds.BoundaryRule][lateBoundaryId]);
        Assert.Equal(1, pinsAtStep3[CatalogKinds.FactType][CastAdmissionBuilder.CastAdmittedFactType]);
    }

    [Fact]
    public async Task FullPinDriftValidation_RejectsUnpinnedOrDriftedEngineSettingsAndGenesisRuleWithDramaCfg001()
    {
        static DramaCastAdmissionRequest MakeRequest() => new(
            SessionId,
            SamGuid,
            SamDefId,
            GenesisTestData.OtherManPreset,
            GenesisTestData.SexualSelfPreset,
            "living-room",
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [GenesisTestData.Becky] = GenesisTestData.OriginPreset,
                [GenesisTestData.Ken] = FriendOriginId,
                [GenesisTestData.Dean] = StrangerOriginId,
            });

        // 1. Drifted EngineSettings (v1 pinned, v2 active) fails DRAMA-CFG-001.
        await using (var h = await AdmissionTestHarness.CreateAsync(maxOtherMen: 3))
        {
            await h.SessionService.AutoAcceptGenesisAsync(SessionId);
            var currentEngine = (await h.Db.Catalog.GetCurrentAsync(CatalogKinds.EngineSettings, "engine"))!;
            await h.Db.Catalog.EditAsync(currentEngine with
            {
                Version = 0,
                Origin = DramaCatalogOrigin.Operator,
                Description = "bumped engine",
                PayloadHash = "hash-engine-v2",
                CreatedUtc = DateTime.UtcNow,
                CreatedBy = "test",
            });

            var ex = await Assert.ThrowsAsync<DramaConfigurationException>(
                () => h.SessionService.AdmitOtherManAsync(MakeRequest()));
            Assert.Equal("DRAMA-CFG-001", ex.Code);
            Assert.Contains(CatalogKinds.EngineSettings, ex.Message, StringComparison.Ordinal);
        }

        // 2. Unpinned EngineSettings fails DRAMA-CFG-001.
        await using (var h = await AdmissionTestHarness.CreateAsync(maxOtherMen: 3))
        {
            await h.SessionService.AutoAcceptGenesisAsync(SessionId);
            var session = (await h.Db.Sessions.GetSessionAsync(SessionId))!;
            var pins = ParsePins(session.PinnedCatalogJson);
            pins.Remove(CatalogKinds.EngineSettings);
            await h.Db.Sessions.UpsertSessionAsync(session with
            {
                PinnedCatalogJson = JsonSerializer.Serialize(pins, DramaJson.Options),
            });

            var ex = await Assert.ThrowsAsync<DramaConfigurationException>(
                () => h.SessionService.AdmitOtherManAsync(MakeRequest()));
            Assert.Equal("DRAMA-CFG-001", ex.Code);
            Assert.Contains(CatalogKinds.EngineSettings, ex.Message, StringComparison.Ordinal);
        }

        // 3. Drifted GenesisRule (v1 pinned, v2 active) fails DRAMA-CFG-001.
        await using (var h = await AdmissionTestHarness.CreateAsync(maxOtherMen: 3))
        {
            await h.SessionService.AutoAcceptGenesisAsync(SessionId);
            var firstRuleId = GenesisTestData.SeedRules().Keys.First();
            var currentRule = (await h.Db.Catalog.GetCurrentAsync(CatalogKinds.GenesisRule, firstRuleId))!;
            await h.Db.Catalog.EditAsync(currentRule with
            {
                Version = 0,
                Origin = DramaCatalogOrigin.Operator,
                Description = "bumped genesis rule",
                PayloadHash = "hash-genesis-rule-v2",
                CreatedUtc = DateTime.UtcNow,
                CreatedBy = "test",
            });

            var ex = await Assert.ThrowsAsync<DramaConfigurationException>(
                () => h.SessionService.AdmitOtherManAsync(MakeRequest()));
            Assert.Equal("DRAMA-CFG-001", ex.Code);
            Assert.Contains(CatalogKinds.GenesisRule, ex.Message, StringComparison.Ordinal);
            Assert.Contains(firstRuleId, ex.Message, StringComparison.Ordinal);
        }

        // 4. Unpinned GenesisRule entry fails DRAMA-CFG-001.
        await using (var h = await AdmissionTestHarness.CreateAsync(maxOtherMen: 3))
        {
            await h.SessionService.AutoAcceptGenesisAsync(SessionId);
            var firstRuleId = GenesisTestData.SeedRules().Keys.First();
            var session = (await h.Db.Sessions.GetSessionAsync(SessionId))!;
            var pins = ParsePins(session.PinnedCatalogJson);
            pins[CatalogKinds.GenesisRule].Remove(firstRuleId);
            await h.Db.Sessions.UpsertSessionAsync(session with
            {
                PinnedCatalogJson = JsonSerializer.Serialize(pins, DramaJson.Options),
            });

            var ex = await Assert.ThrowsAsync<DramaConfigurationException>(
                () => h.SessionService.AdmitOtherManAsync(MakeRequest()));
            Assert.Equal("DRAMA-CFG-001", ex.Code);
            Assert.Contains(CatalogKinds.GenesisRule, ex.Message, StringComparison.Ordinal);
            Assert.Contains(firstRuleId, ex.Message, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void GenesisProposalContext_CanonicalAndDuplicateOpenPairsForAddedOtherMan_ProduceUniqueOpenPairsAndPassGen009()
    {
        var baseInput = GenesisTestData.Input(seedValue: 99);
        var characters = new SortedDictionary<string, CharacterDefinition>(baseInput.Characters, StringComparer.Ordinal)
        {
            [SamDefId] = BuildSamDefinition(SamGuid),
        };
        var origins = new SortedDictionary<string, OriginType>(baseInput.OriginTypes, StringComparer.Ordinal)
        {
            [StrangerOriginId] = new OriginType(
                new OriginRanges(new Range(15m, 35m), new Range(5m, 20m), new Range(20m, 40m), null, null, null),
                ["party"],
                [],
                [],
                "They are strangers at the party."),
        };
        var setupWithOpenSam = SessionCastBuilder.AddOtherMan(
            baseInput.Setup with { MaxOtherMen = 2 },
            new SessionOtherManAddition(SamGuid, "Sam", SamDefId, "living-room"));

        // SessionCastBuilder emits ONE canonical open PairDefinition per required partner (3 open rows, no reverse duplicates).
        var rawOpenPairCount = setupWithOpenSam.Pairs.Count(p => p.OriginTypeId is null);
        Assert.Equal(3, rawOpenPairCount);

        var settingsControl = new SortedDictionary<string, AgentControl>(baseInput.Session.AgentControl, StringComparer.Ordinal)
        {
            [SamGuid] = AgentControl.Engine,
        };
        var input = baseInput with
        {
            Setup = setupWithOpenSam,
            Session = baseInput.Session with { AgentControl = settingsControl },
            Characters = characters,
            OriginTypes = origins,
        };

        // GenesisProposalContext.Create also deduplicates by OrderedKey even if a setup includes a reverse open pair.
        var setupWithReverseDuplicate = setupWithOpenSam with
        {
            Pairs = [.. setupWithOpenSam.Pairs, new PairDefinition(SamGuid, GenesisTestData.Becky, null, [])],
        };
        var deduplicatedContext = GenesisProposalContext.Create(input with { Setup = setupWithReverseDuplicate });
        Assert.Equal(3, deduplicatedContext.OpenPairs.Count);

        var context = GenesisProposalContext.Create(input);
        var orderedKeys = context.OpenPairs.Select(p => GenesisCollections.OrderedKey(p.A, p.B)).ToList();
        Assert.Equal(orderedKeys.Distinct(StringComparer.Ordinal).Count(), orderedKeys.Count);
        Assert.Contains(context.OpenPairs, p => GenesisCollections.OrderedKey(p.A, p.B) == GenesisCollections.OrderedKey(GenesisTestData.Becky, SamGuid));
        Assert.Contains(context.OpenPairs, p => GenesisCollections.OrderedKey(p.A, p.B) == GenesisCollections.OrderedKey(GenesisTestData.Ken, SamGuid));
        Assert.Contains(context.OpenPairs, p => GenesisCollections.OrderedKey(p.A, p.B) == GenesisCollections.OrderedKey(GenesisTestData.Dean, SamGuid));

        // Filling each canonical open pair ONCE passes GenesisProposalValidator without GEN-009 AND assembles all 6 directed dyads cleanly!
        var proposedOrigins = context.OpenPairs
            .Select(p => new GenesisProposalOrigin(p.A, p.B, StrangerOriginId, "Met at the party."))
            .ToList();
        var proposal = new GenesisProposal(proposedOrigins, [], [], null, "An evening with a second man arriving.");

        var violations = GenesisProposalValidator.Validate(context, proposal);
        Assert.Empty(violations);
        GenesisProposalValidator.EnsureValid(context, proposal);

        var draft = GenesisDraftBuilder.Build(input);
        Assert.Equal(3, draft.Gaps.Count);
        var assembled = GenesisSeedAssembler.Apply(input, draft, proposal, []);
        Assert.Contains(assembled.Dyads, d => d.A == GenesisTestData.Becky && d.B == SamGuid && d.OriginTypeId == StrangerOriginId);
        Assert.Contains(assembled.Dyads, d => d.A == SamGuid && d.B == GenesisTestData.Becky && d.OriginTypeId == StrangerOriginId);
        Assert.Contains(assembled.Dyads, d => d.A == GenesisTestData.Ken && d.B == SamGuid && d.OriginTypeId == StrangerOriginId);
        Assert.Contains(assembled.Dyads, d => d.A == SamGuid && d.B == GenesisTestData.Ken && d.OriginTypeId == StrangerOriginId);
        Assert.Contains(assembled.Dyads, d => d.A == GenesisTestData.Dean && d.B == SamGuid && d.OriginTypeId == StrangerOriginId);
        Assert.Contains(assembled.Dyads, d => d.A == SamGuid && d.B == GenesisTestData.Dean && d.OriginTypeId == StrangerOriginId);
    }

    // --- Test harness & builders. ---

    private static SortedDictionary<string, SortedDictionary<string, int>> ParsePins(string json)
        => JsonSerializer.Deserialize<SortedDictionary<string, SortedDictionary<string, int>>>(json, DramaJson.Options)
            ?? throw new InvalidOperationException("Unreadable PinnedCatalogJson.");

    private static CharacterDefinition BuildSamDefinition(string identityRef)
    {
        var physical = new CharacterPhysicalAttributes(
            Age: "38", Height: "6'1\"", Ethnicity: null, HairColour: null, HairStyle: null, EyeColour: null,
            SkinTone: null, SkinTexture: null, FaceShape: null, EyeShape: null, Eyebrows: null, NoseShape: null,
            LipsShape: null, Jawline: null, FacialHair: null, FacePiercings: null, BodyBuild: null, Silhouette: null,
            Adiposity: null, FatDistribution: null, MuscleMass: null, MuscleDefinition: null, BodyHair: null,
            BustSize: null, WaistSize: null, HipSize: null, ButtSize: null, ClothingStyle: null, DefaultClothing: null,
            DistinguishingMarks: null, Piercings: null, Tattoos: null, PubicHair: null, AttractivenessRating: 8,
            Scent: null, SexualSkill: null, SexualDrive: null, SexualConfidence: null, OralSkill: null,
            EndowmentLength: "Long", EndowmentGirth: "Thick", Stamina: "High", Recovery: "Fast",
            EjaculationIntensity: "Heavy", VaginalTightness: null, Sensitivity: null, Lubrication: null,
            OrgasmicCapacity: null, BustMeasurement: null, WaistMeasurement: null, HipMeasurement: null,
            FemaleGenitalia: null);

        return new CharacterDefinition(
            new CharacterIdentity(CharacterIdentitySource.LegacyCharacterTemplate, identityRef),
            new CharacterPresets(
                new PresetOptions([new PresetOption(GenesisTestData.OtherManPreset, 1m), new PresetOption(SecondOtherPresetId, 1m)]),
                new PresetOptions([new PresetOption(GenesisTestData.SexualSelfPreset, 1m)]),
                null),
            null,
            ["non-consent"],
            [],
            "Warm, relaxed, and attentive.",
            Description: "An authored library character.",
            PhysicalAttributes: physical,
            BaseStats: null,
            SpeechProfile: new SpeechProfile(1, 3, 0, 2, SpeechAdoration.Praise, SpeechHusbandReference.Mention));
    }

    private sealed class AdmissionTestHarness : IAsyncDisposable
    {
        public DramaTestDb Db { get; }
        public DramaSessionService SessionService { get; }
        public DramaStepCatalogBuilder CatalogBuilder { get; }
        public DramaReplayer Replayer { get; }
        public CapturingDebugSink Sink { get; }

        private AdmissionTestHarness(
            DramaTestDb db,
            DramaSessionService sessionService,
            DramaStepCatalogBuilder catalogBuilder,
            DramaReplayer replayer,
            CapturingDebugSink sink)
        {
            Db = db;
            SessionService = sessionService;
            CatalogBuilder = catalogBuilder;
            Replayer = replayer;
            Sink = sink;
        }

        public ValueTask DisposeAsync() => Db.DisposeAsync();

        public Task SeedLibrarySamAsync(string defId, string title, string identityRef)
            => SeedEntryAsync(Db, CatalogKinds.CharacterDefinition, defId, BuildSamDefinition(identityRef), "Global", title);

        public static async Task<AdmissionTestHarness> CreateAsync(
            int maxOtherMen,
            bool includeExtraScenarioCharacter = false,
            bool samBoundaryRule = false,
            string[]? responses = null)
        {
            var db = await DramaTestDb.CreateAsync();
            await SeedCatalogAsync(db, maxOtherMen, includeExtraScenarioCharacter, samBoundaryRule);

            var sink = new CapturingDebugSink();
            var catalogBuilder = new DramaStepCatalogBuilder(db.Catalog);
            var replayer = new DramaReplayer(db.Journal);
            var genesis = new DramaGenesisService(
                db.Sessions,
                db.Journal,
                new FillingGenesisClient(),
                sink,
                new GenesisCatalogBuilder(db.Catalog));

            var completion = new ScriptedCompletionClient(responses ?? []);
            var render = new DramaRenderClient(completion, new FixedModelResolver(AppFunction.DramaRender));
            var verifier = new DramaVerifierClient(completion, new FixedModelResolver(AppFunction.DramaVerifier));
            var close = new DramaCloseClient(completion, new FixedModelResolver(AppFunction.DramaNarrativeClose));
            var extraction = new DramaExtractionClient(completion, new FixedModelResolver(AppFunction.DramaExtraction));
            var repairLoop = new RepairLoop(render, verifier, sink);

            var orchestrator = new DramaStepOrchestrator(
                db.Sessions,
                db.Journal,
                replayer,
                catalogBuilder,
                close,
                extraction,
                repairLoop,
                new NoOpProjector(),
                sink,
                DramaProjectionPolicy.Default,
                finishChooser: new FixedFinishChooser());

            var scenario = BuildScenario(includeExtraScenarioCharacter);
            var castAdmission = new DramaCastAdmissionService(
                db.Sessions,
                db.Journal,
                db.Catalog,
                new StubScenarioService(scenario),
                new StubProfileService(),
                new StubWardrobeReadiness(SamGuid, "asset-sam-shirt", "Linen Shirt", "A crisp unbuttoned linen shirt."),
                sink);

            var service = new DramaSessionService(genesis, orchestrator, castAdmission);
            return new AdmissionTestHarness(db, service, catalogBuilder, replayer, sink);
        }

        private static async Task SeedCatalogAsync(
            DramaTestDb db,
            int maxOtherMen,
            bool includeExtraScenarioCharacter,
            bool samBoundaryRule)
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

            var charmerPreset = GenesisTestData.Presets()[GenesisTestData.OtherManPreset] with
            {
                Roles = ["role.other-man"],
            };
            await SeedEntryAsync(
                db,
                CatalogKinds.CharacterPreset,
                SecondOtherPresetId,
                charmerPreset,
                "Global",
                "Charmer");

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

            await SeedEntryAsync(db, CatalogKinds.CharacterDefinition, SamDefId, BuildSamDefinition(SamGuid), "Global", "Sam");
            if (includeExtraScenarioCharacter)
            {
                await SeedEntryAsync(db, CatalogKinds.CharacterDefinition, MarcusDefId, BuildSamDefinition(MarcusId), "Global", "Marcus");
            }

            if (samBoundaryRule)
            {
                await SeedEntryAsync(
                    db,
                    CatalogKinds.BoundaryRule,
                    SamBoundaryId,
                    new BoundaryRule(new CharacterBoundaryScope(SamGuid), BoundaryKind.Tag, ["no-rough"], null, null),
                    "Character:" + SamGuid,
                    "Sam personal boundary");
            }

            foreach (var origin in GenesisTestData.Origins())
            {
                await SeedEntryAsync(db, CatalogKinds.OriginType, origin.Key, origin.Value, "Global", "Husband's best friend");
            }

            await SeedEntryAsync(
                db,
                CatalogKinds.OriginType,
                FriendOriginId,
                new OriginType(
                    new OriginRanges(new Range(35m, 55m), new Range(25m, 45m), new Range(30m, 50m), null, null, null),
                    ["mutual-friends"],
                    [],
                    [],
                    "They are mutual friends."),
                "Global",
                "Mutual friend");

            await SeedEntryAsync(
                db,
                CatalogKinds.OriginType,
                StrangerOriginId,
                new OriginType(
                    new OriginRanges(new Range(15m, 35m), new Range(5m, 20m), new Range(20m, 40m), null, null, null),
                    ["party"],
                    [],
                    [],
                    "They are strangers at the party."),
                "Global",
                "Stranger at the party");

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

            await SeedEntryAsync(
                db,
                CatalogKinds.ReasonDefinition,
                "reason.other.pursuit",
                new ReasonDefinition(DramaRoles.Other, "agent(self).drive.pursuit > 0", "agent(self).drive.pursuit <= 0", [], null),
                "Global",
                "Pursuit");

            await SeedEntryAsync(
                db,
                CatalogKinds.FactType,
                "cast-admitted",
                new FactType(
                    FactCategory.Texture,
                    FactObservability.Observable,
                    null,
                    [
                        new FactArg("agent", FactArgType.Agent, true),
                        new FactArg("role", FactArgType.Text, true),
                        new FactArg("definition", FactArgType.Text, true),
                        new FactArg("loc", FactArgType.Text, true),
                        new FactArg("origin", FactArgType.Text, true),
                    ],
                    [],
                    [],
                    true,
                    "Mid-session cast admission record.",
                    GenesisProposable: false),
                "Global",
                "cast-admitted");

            await SeedEntryAsync(
                db,
                CatalogKinds.FactType,
                "arrived",
                new FactType(
                    FactCategory.LoadBearing,
                    FactObservability.Observable,
                    OutcomeClass.Presence,
                    [
                        new FactArg("a", FactArgType.Agent, true),
                        new FactArg("loc", FactArgType.Location, false),
                    ],
                    [],
                    [],
                    true,
                    "Agent arrived at location.",
                    PresenceEffect: PresenceEffect.Arrive,
                    GenesisProposable: false),
                "Global",
                "arrived");

            await SeedEntryAsync(
                db,
                CatalogKinds.FactType,
                "garment-worn",
                new FactType(
                    FactCategory.LoadBearing,
                    FactObservability.Observable,
                    OutcomeClass.Wardrobe,
                    [
                        new FactArg("agent", FactArgType.Agent, true),
                        new FactArg("item", FactArgType.Text, true),
                        new FactArg("garment", FactArgType.Text, true),
                    ],
                    [],
                    [],
                    true,
                    "Garment worn by an agent.",
                    GenesisProposable: false),
                "Global",
                "garment-worn");

            await SeedEntryAsync(
                db,
                CatalogKinds.FactType,
                "lovers-before",
                new FactType(
                    FactCategory.Texture,
                    FactObservability.Interpretive,
                    null,
                    [
                        new FactArg("a", FactArgType.Agent, true),
                        new FactArg("b", FactArgType.Agent, true),
                    ],
                    [],
                    [],
                    true,
                    "Prior lovers history.",
                    GenesisProposable: false),
                "Global",
                "lovers-before");

            await SeedEntryAsync(
                db,
                CatalogKinds.FactType,
                "modifier-live",
                new FactType(
                    FactCategory.Texture,
                    FactObservability.Observable,
                    OutcomeClass.Presence,
                    [new FactArg("family", FactArgType.Text, true)],
                    [],
                    [],
                    false,
                    "Engine-written live modifier flag.",
                    GenesisProposable: false),
                "Global",
                "modifier-live");

            await SeedEntryAsync(
                db,
                CatalogKinds.FactType,
                "prologue-aspect",
                new FactType(
                    FactCategory.LoadBearing,
                    FactObservability.Observable,
                    OutcomeClass.Commitment,
                    [new FactArg("code", FactArgType.Tag, true)],
                    [],
                    [],
                    false,
                    "Prologue aspect coverage.",
                    GenesisProposable: false),
                "Global",
                "prologue-aspect");

            await SeedEntryAsync(
                db,
                CatalogKinds.FactType,
                "witness-response",
                DramaFixtures.WitnessResponseFactType(),
                "Global",
                "witness-response");

            await SeedEntryAsync(
                db,
                CatalogKinds.Vocabulary,
                DimensionBandLexicon.VocabularyId,
                DramaFixtures.DimensionBandsVocabulary(),
                "Global",
                "Dimension Bands");

            var engine = EncounterPolicyResolverTests.Engine() with
            {
                Speech = new SpeechSettings(
                    30m, 70m, 1, 2, -1, 2, 45m,
                    FacadeConversationCeiling: 1, FacadeWhisperCeiling: 2, FacadeWhisperAmount: 2, FacadeNonSpokenIntensity: 2),
            };
            await SeedEntryAsync(db, CatalogKinds.EngineSettings, "engine", engine, "Global", "Engine");
            await SeedEntryAsync(
                db,
                CatalogKinds.VerifierPolicy,
                "verifier.default",
                new VerifierPolicy(
                    0,
                    new SortedDictionary<string, VerifierAction>(StringComparer.Ordinal)
                    {
                        ["Crossing"] = VerifierAction.AcceptWithDeviation,
                        ["Disclosure"] = VerifierAction.AcceptWithDeviation,
                        ["Perception"] = VerifierAction.AcceptWithDeviation,
                        ["Commitment"] = VerifierAction.AcceptWithDeviation,
                        ["Presence"] = VerifierAction.AcceptWithDeviation,
                        ["Continuity"] = VerifierAction.AcceptWithDeviation,
                        ["Style"] = VerifierAction.AcceptWithDeviation,
                        ["Tempo"] = VerifierAction.AcceptWithDeviation,
                        ["Format"] = VerifierAction.AcceptWithDeviation,
                        ["Leak"] = VerifierAction.AcceptWithDeviation,
                        ["Boundary"] = VerifierAction.AcceptWithDeviation,
                        ["WardrobeContinuity"] = VerifierAction.AcceptWithDeviation,
                    },
                    new DeterministicVerifierSettings(20, true, true)),
                "Global",
                "Verifier Default");
            await SeedEntryAsync(db, CatalogKinds.TimeframeProfile, "timeframe.party", DramaFixtures.Timeframe(), "Global", "Party");
            await SeedEntryAsync(
                db,
                CatalogKinds.WritingStyle,
                "style.party",
                new WritingStyle(["keep the prose tactile"], "third", "past", ["purple prose"]),
                "Global",
                "Party Style");
            await SeedEntryAsync(
                db,
                CatalogKinds.TempoBounds,
                "tempo.steady",
                new TempoBounds(TempoMode.Scene, new WordRange(1, 500)),
                "Global",
                "Steady");

            foreach (var (id, payload) in DramaFixtures.PacingBudgets())
            {
                await SeedEntryAsync(db, CatalogKinds.PacingBudget, id, payload, "Global", id);
            }

            foreach (var (id, payload) in DramaFixtures.ActSituations())
            {
                await SeedEntryAsync(db, CatalogKinds.ActSituation, id, payload, "Global", id);
            }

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

            for (var rung = 1; rung <= 5; rung++)
            {
                await SeedEntryAsync(
                    db,
                    CatalogKinds.IntensityRung,
                    "rung." + rung,
                    new IntensityRung(
                        rung,
                        "Rung " + rung,
                        new IntensityDirectives("scene", "prose", "voice", "tone", "focus", "heat"),
                        ["grounded"],
                        ["melodrama"],
                        "Committed",
                        SpeechExplicitnessCeiling: rung >= 5 ? 3 : 1),
                    "Global",
                    "Rung " + rung);
            }

            // One social storylet binding wife + other (so post-admission steps exercise the expanded other-man pool!).
            var smallTalk = DramaFixtures.MakeStorylet(
                "party.smalltalk",
                roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
                tags: ["agenda:socialize", "content:flirt"],
                interest: "10",
                effects: ["add(agent(wife).need.attention, 5)"]);
            await SeedEntryAsync(db, CatalogKinds.Storylet, smallTalk.Id, smallTalk.Payload, "Global", "Party Small Talk");

            var setup = GenesisTestData.Setup(openPair: true) with
            {
                MaxOtherMen = maxOtherMen,
                WritingStyleId = "style.party",
                OpeningStoryletIds = ["party.smalltalk"],
                SettingAnchor = "A small party in a house; the evening is just beginning and the couple has just arrived.",
                Premise = new ScenarioPremise(
                    "A small party of friends and co-workers, staying the night.",
                    "A house with a living room and garden.",
                    "An evening, a night, and a morning."),
                OpeningTitle = "Arrival",
                OpeningText = "The couple has just arrived at the party house, and the party has not started yet.",
                Locations =
                [
                    GenesisTestData.Setup().Locations[0] with { EncounterRisk = 35m },
                    new LocationDefinition(
                        "garden",
                        "Garden",
                        null,
                        70m,
                        ["living-room"],
                        "A quiet garden outside the party house.",
                        Surfaces: ["bench"],
                        UndressLimit: "full",
                        Facilities: [],
                        Sound: "quiet",
                        WalkIn: false,
                        Opportunity: "long",
                        OwnerRole: "none",
                        EncounterRisk: 20m),
                ],
            };
            await SeedEntryAsync(db, CatalogKinds.ScenarioSetup, ScenarioId, setup, "Scenario:" + ScenarioId, "The Party");

            var settings = GenesisTestData.Settings(GenesisMode.AutoAccept);
            var now = DateTime.UtcNow;
            await db.Sessions.UpsertSessionAsync(new DramaSessionRecord(
                SessionId,
                ScenarioId,
                DramaSessionStatus.Genesis,
                42L,
                "{}",
                JsonSerializer.Serialize(settings, DramaJson.Options),
                -1,
                null,
                -1,
                null,
                now,
                now,
                JsonSerializer.Serialize(setup, DramaJson.Options),
                EngineSchemaVersion: 2));
        }

        private static async Task SeedEntryAsync(
            DramaTestDb db,
            string kind,
            string entryId,
            object payload,
            string scope,
            string title)
        {
            await db.Catalog.SeedAsync(new DramaCatalogEntry(
                kind,
                entryId,
                0,
                scope,
                DramaCatalogStatus.Active,
                DramaCatalogOrigin.ContentPack,
                "test",
                title,
                "test fixture description",
                "[]",
                JsonSerializer.Serialize(payload, DramaJson.Options),
                "hash-" + kind + "-" + entryId,
                DateTime.UtcNow,
                "seeder:test"));
        }

        private static Scenario BuildScenario(bool includeExtraOtherMan)
        {
            var chars = new List<Character>
            {
                new() { Id = GenesisTestData.Becky, Name = "Becky", Role = "Wife" },
                new() { Id = GenesisTestData.Ken, Name = "Ken", Role = "Husband" },
                new() { Id = GenesisTestData.Dean, Name = "Dean", Role = "OtherMan" },
                new() { Id = GenesisTestData.Host, Name = "Host", Role = "Background" },
            };
            if (includeExtraOtherMan)
            {
                chars.Add(new Character { Id = MarcusId, Name = "Marcus", Role = "OtherMan" });
            }

            return new Scenario { Id = ScenarioId, Name = "The Party", Characters = chars };
        }
    }

    private sealed class FillingGenesisClient : IDramaGenesisClient
    {
        public Task<DramaGenesisProposalResult> ProposeAsync(
            DramaGenesisProposalRequest request,
            CancellationToken cancellationToken = default)
        {
            var origins = request.Context.OpenPairs
                .Select(p => new GenesisProposalOrigin(p.A, p.B, GenesisTestData.OriginPreset, "Fixture origin."))
                .ToList();
            return Task.FromResult(new DramaGenesisProposalResult(
                new GenesisProposal(origins, [], [], null, "A quiet party evening."),
                [],
                1,
                []));
        }
    }

    private sealed class NoOpProjector : IDramaStepProjector
    {
        public Task<DramaProjectionResult> ProjectAsync(
            DramaProjectionRequest request,
            CancellationToken cancellationToken = default)
            => Task.FromResult(DramaProjectionResult.Projected($"turn-{request.StepIndex}"));
    }

    private sealed class FixedFinishChooser : IFinishMoveChooser
    {
        public Task<FinishMoveChoiceResult> ChooseAsync(
            FinishMoveChoiceRequest request,
            CancellationToken cancellationToken = default)
            => Task.FromResult(new FinishMoveChoiceResult(
                request.Allowed[0].Key,
                null,
                new DramaLlmCallRecord(
                    "call-finish",
                    request.SessionId,
                    request.StepId,
                    "DramaRender",
                    "finish-choice",
                    1,
                    "scripted",
                    "scripted",
                    "{}",
                    request.Allowed[0].Key,
                    "{}",
                    0,
                    DateTime.UtcNow,
                    null)));
    }

    private sealed class StubScenarioService : IScenarioService
    {
        private readonly Scenario _scenario;
        public StubScenarioService(Scenario scenario) => _scenario = scenario;
        public Task<Scenario?> GetScenarioAsync(string id) => Task.FromResult<Scenario?>(id == _scenario.Id ? _scenario : null);
        public Task<Scenario> CreateScenarioAsync(string name, string? description = null) => throw new NotSupportedException();
        public Task<List<Scenario>> GetAllScenariosAsync() => Task.FromResult(new List<Scenario> { _scenario });
        public Task<Scenario> SaveScenarioAsync(Scenario scenario) => throw new NotSupportedException();
        public Task<bool> DeleteScenarioAsync(string id) => throw new NotSupportedException();
        public Task<Scenario> CloneScenarioAsync(string id, string newName) => throw new NotSupportedException();
    }

    private sealed class StubProfileService : ICharacterProfileService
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
        private readonly string _ownerId;
        private readonly CharacterWardrobeReadinessItem _item;

        public StubWardrobeReadiness(string ownerId, string assetId, string name, string prose)
        {
            _ownerId = ownerId;
            _item = new CharacterWardrobeReadinessItem(
                new CharacterWardrobeLink { Id = "link-1", CharacterTemplateId = ownerId, WardrobeAssetId = assetId },
                new SceneAsset
                {
                    Id = assetId,
                    Name = name,
                    Type = SceneAssetType.Wardrobe,
                    NarrativeDescription = prose,
                    WardrobeHints = WardrobeGarmentHint.Everyday,
                },
                []);
        }

        public Task<IReadOnlyList<CharacterWardrobeReadinessItem>> ResolveForOwnerAsync(string ownerId, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<CharacterWardrobeReadinessItem>>(ownerId == _ownerId ? [_item] : []);

        public Task<IReadOnlyList<CharacterWardrobeReadinessItem>?> TryResolveForOwnerAsync(string ownerId, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<CharacterWardrobeReadinessItem>?>(ownerId == _ownerId ? [_item] : null);
    }

    public sealed class CapturingDebugSink : IRolePlayDebugEventSink
    {
        public List<RolePlayDebugEventRecord> Events { get; } = [];

        public Task WriteAsync(RolePlayDebugEventRecord record, CancellationToken cancellationToken = default)
        {
            Events.Add(record);
            return Task.CompletedTask;
        }
    }
}
