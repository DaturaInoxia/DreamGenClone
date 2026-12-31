using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.RolePlay.Drama.Journal;
using Range = DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.Range;

namespace DreamGenClone.Tests.RolePlay.Drama.Genesis;

/// <summary>
/// D-527 Phase 5 Slice 5B (I-68; DQ-14=A, DQ-16=1+X+R1, DQ-18=A): proves pure mid-session cast admission,
/// fail-fast validation, byte-identical non-admission serialization, deterministic journal replay and truncation,
/// step-scoped effective cast order, and strict encounter isolation (DQ-4).
/// </summary>
public sealed class CastAdmissionTests
{
    private const string Sam = "sam";
    private const string Marcus = "marcus";
    private const string SamDefId = "char.sam";
    private const string MarcusDefId = "char.marcus";
    private const string StrangerOriginId = "origin.stranger";
    private const string AcquaintanceOriginId = "origin.acquaintance";

    [Fact]
    public void Build_ValidAdmission_ProducesCompleteAgentDyadsReasonsSpeechWardrobeFactsAndDeterministicRng()
    {
        var fixture = CreateFixture(maxOtherMen: 3);
        var candidate = SamCandidate(
            wardrobe: SamWardrobe(),
            speechVocal: 2,
            speechExplicit: 1,
            speechAdoration: SpeechAdoration.Praise,
            speechHusbandReference: SpeechHusbandReference.Compare);

        var first = CastAdmissionBuilder.Build(fixture.BuildInput(candidate, stepIndex: 1, clockMinute: 30));
        var second = CastAdmissionBuilder.Build(fixture.BuildInput(candidate, stepIndex: 1, clockMinute: 30));

        // Deterministic across identical inputs.
        Assert.Equal(first.StateHashAfter, second.StateHashAfter);
        Assert.Equal(first.Draws, second.Draws);
        Assert.Equal(
            DramaJournalDelta.Serialize(first.JournalDelta),
            DramaJournalDelta.Serialize(second.JournalDelta));

        // Complete AgentRuntime & O-16 hard limits copied unchanged.
        var sam = Assert.Single(first.AdmissionDelta.AddedAgents);
        Assert.Equal(Sam, sam.AgentId);
        Assert.Equal(DramaRoles.Other, sam.Role);
        Assert.True(sam.Principal);
        Assert.Equal(SamDefId, sam.CharacterDefinitionId);
        Assert.Equal("living-room", sam.LocationId);
        foreach (var requiredDim in GenesisDimensions.RequiredAgentDimensions)
        {
            Assert.True(sam.Dims.ContainsKey(requiredDim), $"Missing required dimension '{requiredDim}'.");
        }

        var hardLimits = sam.Limits.Where(limit => limit.Hard).Select(limit => limit.Tag).ToList();
        Assert.Equal(["non-consent", "permanent-harm"], hardLimits);
        Assert.Contains(sam.Limits, limit => !limit.Hard && limit.Tag == "public-display");

        // DQ-18=A: ALL required pairs (wife, husband, existing other) derived in BOTH directions!
        Assert.Equal(6, first.AdmissionDelta.AddedDyads.Count);
        var expectedKeys = new[]
        {
            $"{GenesisTestData.Becky}|{Sam}",
            $"{Sam}|{GenesisTestData.Becky}",
            $"{GenesisTestData.Ken}|{Sam}",
            $"{Sam}|{GenesisTestData.Ken}",
            $"{GenesisTestData.Dean}|{Sam}",
            $"{Sam}|{GenesisTestData.Dean}",
        };
        foreach (var key in expectedKeys)
        {
            Assert.True(first.State.Dyads.ContainsKey(key), $"Expected dyad '{key}' in committed state.");
        }

        // Verify StateCelView reads BOTH directed and symmetric dimensions in BOTH directions without DRAMA-CEL-003!
        var privacy = new Dictionary<string, decimal>(StringComparer.Ordinal)
        {
            ["living-room"] = 40m,
            ["garden"] = 70m,
        };
        var celView = new StateCelView(first.State, fixture.Settings, privacy, new RecentBeatWindow(0m, new HashSet<string>()));
        foreach (var partner in new[] { GenesisTestData.Becky, GenesisTestData.Ken, GenesisTestData.Dean })
        {
            Assert.InRange(celView.DyadDimension(partner, Sam, "attraction"), 0m, 100m);
            Assert.InRange(celView.DyadDimension(Sam, partner, "attraction"), 0m, 100m);
            Assert.InRange(celView.DyadDimension(partner, Sam, "access"), 0m, 100m);
            Assert.InRange(celView.DyadDimension(Sam, partner, "access"), 0m, 100m);
            Assert.InRange(celView.DyadDimension(partner, Sam, "familiarity"), 0m, 100m);
            Assert.InRange(celView.DyadDimension(Sam, partner, "opportunity"), 0m, 100m);
        }

        // ReasonTrack seeded for other-man reason definitions.
        var reason = Assert.Single(first.AdmissionDelta.AddedReasons);
        Assert.Equal(Sam, reason.AgentId);
        Assert.Equal("reason.other.pursuit", reason.ReasonId);
        Assert.True(reason.Active);
        Assert.True(first.State.Reasons.ContainsKey($"{Sam}|reason.other.pursuit"));

        // Resolved SpeechProfile preserves standing bounds verbatim; per-axis pins live separately in AddedSpeechPins.
        Assert.Equal(
            new GenesisPresetRefs(GenesisTestData.OtherManPreset, GenesisTestData.SexualSelfPreset, null),
            first.AdmissionDelta.AddedPresetRefs[Sam]);
        var speech = first.AdmissionDelta.AddedSpeechProfiles[Sam];
        Assert.Equal(1, speech.VocalMin);
        Assert.Equal(4, speech.VocalMax);
        Assert.Equal(0, speech.ExplicitMin);
        Assert.Equal(3, speech.ExplicitMax);
        Assert.Equal(SpeechAdoration.Adore, speech.Adoration);
        Assert.Equal(SpeechHusbandReference.Compare, speech.HusbandReference);

        Assert.NotNull(first.AdmissionDelta.AddedSpeechPins);
        var pin = first.AdmissionDelta.AddedSpeechPins![Sam];
        Assert.Equal(2, pin.Vocal);
        Assert.Equal(1, pin.Explicit);
        Assert.Equal("Praise", pin.Adoration);
        Assert.Equal("Compare", pin.HusbandReference);

        // Engine facts: cast-admitted, arrived, garment-worn; zero encounter-joined.
        var admittedFact = Assert.Single(first.Facts, fact => fact.FactTypeId == CastAdmissionBuilder.CastAdmittedFactType);
        Assert.Equal(FactProvenance.Engine, admittedFact.Provenance);
        Assert.Equal(Sam, admittedFact.Args["agent"]);
        Assert.Equal(DramaRoles.Other, admittedFact.Args["role"]);
        Assert.Equal(SamDefId, admittedFact.Args["definition"]);
        Assert.Equal("living-room", admittedFact.Args["loc"]);
        Assert.Equal(GenesisTestData.OriginPreset, admittedFact.Args["origin"]);

        var arrivedFact = Assert.Single(first.Facts, fact => fact.FactTypeId == CastAdmissionBuilder.ArrivedFactType);
        Assert.Equal(Sam, arrivedFact.Args["a"]);
        Assert.Equal("living-room", arrivedFact.Args["loc"]);

        var wornFacts = first.Facts.Where(fact => fact.FactTypeId == GarmentFactTypes.Worn).ToList();
        Assert.NotEmpty(wornFacts);
        Assert.All(wornFacts, worn =>
        {
            Assert.Equal(FactProvenance.Engine, worn.Provenance);
            Assert.Equal(Sam, worn.Args["agent"]);
        });
        Assert.DoesNotContain(first.Facts, fact => fact.FactTypeId == ActiveEncounterRegistry.JoinedFactType);

        // Deterministic named RNG streams recorded & advanced in DramaState.Rng.
        Assert.Contains(first.Draws, draw => draw.StreamName == CastAdmissionBuilder.DimsStreamName(Sam));
        Assert.Contains(first.Draws, draw => draw.StreamName == CastAdmissionBuilder.DyadStreamName(Sam, GenesisTestData.Becky));
        Assert.Contains(first.Draws, draw => draw.StreamName == CastAdmissionBuilder.DyadStreamName(Sam, GenesisTestData.Ken));
        Assert.Contains(first.Draws, draw => draw.StreamName == CastAdmissionBuilder.DyadStreamName(Sam, GenesisTestData.Dean));
        Assert.Contains(first.Draws, draw => draw.StreamName == CastAdmissionBuilder.WardrobeStreamName(Sam));
        Assert.True(first.State.Rng[CastAdmissionBuilder.DimsStreamName(Sam)] > 0);
        Assert.True(first.State.Rng[CastAdmissionBuilder.DyadStreamName(Sam, GenesisTestData.Becky)] > 0);
        Assert.True(first.State.Rng[CastAdmissionBuilder.WardrobeStreamName(Sam)] > 0);
    }

    [Fact]
    public void Build_OffStageAdmission_SetsNullLocationAndEmitsOffStageCastAdmittedWithoutArrived()
    {
        var fixture = CreateFixture(maxOtherMen: 2);
        var explicitFlag = SamCandidate(arrivalLocationId: null, offStage: true);
        var explicitToken = SamCandidate(arrivalLocationId: LocationVocabulary.OffStageId, offStage: false);

        var resultFlag = CastAdmissionBuilder.Build(fixture.BuildInput(explicitFlag, stepIndex: 1, clockMinute: 15));
        var resultToken = CastAdmissionBuilder.Build(fixture.BuildInput(explicitToken, stepIndex: 1, clockMinute: 15));

        foreach (var result in new[] { resultFlag, resultToken })
        {
            Assert.Null(result.State.Agents[Sam].LocationId);
            Assert.Empty(result.JournalDelta.Moves);
            var admitted = Assert.Single(result.Facts, fact => fact.FactTypeId == CastAdmissionBuilder.CastAdmittedFactType);
            Assert.Equal(LocationVocabulary.OffStageId, admitted.Args["loc"]);
            Assert.DoesNotContain(result.Facts, fact => fact.FactTypeId == CastAdmissionBuilder.ArrivedFactType);
        }
    }

    [Fact]
    public void Build_V1Session_IsRejectedWithDramaMig001()
    {
        var fixture = CreateFixture(maxOtherMen: 2);
        var input = fixture.BuildInput(SamCandidate(), stepIndex: 1, clockMinute: 10) with
        {
            EngineSchemaVersion = 1,
        };

        var error = Assert.Throws<DramaConfigurationException>(() => CastAdmissionBuilder.Build(input));

        Assert.Equal("DRAMA-MIG-001", error.Code);
    }

    [Fact]
    public void Build_DuplicateAgentOverCapacityMissingOriginAndInvalidLocation_AreRejectedWithDramaCfg002()
    {
        // 1. Duplicate agent already in head state.
        var fixture = CreateFixture(maxOtherMen: 3);
        var duplicate = SamCandidate() with { AgentId = GenesisTestData.Dean };
        var dupError = Assert.Throws<DramaConfigurationException>(
            () => CastAdmissionBuilder.Build(fixture.BuildInput(duplicate, stepIndex: 1, clockMinute: 10)));
        Assert.Equal("DRAMA-CFG-002", dupError.Code);
        Assert.Contains(GenesisTestData.Dean, dupError.Message, StringComparison.Ordinal);

        // 2. Over maxOtherMen capacity (ScenarioCastValidator).
        var fullFixture = CreateFixture(maxOtherMen: 1);
        var capError = Assert.Throws<DramaConfigurationException>(
            () => CastAdmissionBuilder.Build(fullFixture.BuildInput(SamCandidate(), stepIndex: 1, clockMinute: 10)));
        Assert.Equal("DRAMA-CFG-002", capError.Code);
        Assert.Contains("maxOtherMen", capError.Message, StringComparison.Ordinal);

        // 3. Missing DQ-18 origin for wife, husband, or existing other man — ZERO guessed origin fallback!
        var missingWifeOrigin = SamCandidate(pairOrigins: new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [GenesisTestData.Ken] = AcquaintanceOriginId,
            [GenesisTestData.Dean] = StrangerOriginId,
        });
        var wifeErr = Assert.Throws<DramaConfigurationException>(
            () => CastAdmissionBuilder.Build(fixture.BuildInput(missingWifeOrigin, stepIndex: 1, clockMinute: 10)));
        Assert.Equal("DRAMA-CFG-002", wifeErr.Code);
        Assert.Contains(GenesisTestData.Becky, wifeErr.Message, StringComparison.Ordinal);

        var missingHusbandOrigin = SamCandidate(pairOrigins: new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [GenesisTestData.Becky] = GenesisTestData.OriginPreset,
            [GenesisTestData.Dean] = StrangerOriginId,
        });
        var husbandErr = Assert.Throws<DramaConfigurationException>(
            () => CastAdmissionBuilder.Build(fixture.BuildInput(missingHusbandOrigin, stepIndex: 1, clockMinute: 10)));
        Assert.Equal("DRAMA-CFG-002", husbandErr.Code);
        Assert.Contains(GenesisTestData.Ken, husbandErr.Message, StringComparison.Ordinal);

        var missingOtherOrigin = SamCandidate(pairOrigins: new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [GenesisTestData.Becky] = GenesisTestData.OriginPreset,
            [GenesisTestData.Ken] = AcquaintanceOriginId,
        });
        var otherErr = Assert.Throws<DramaConfigurationException>(
            () => CastAdmissionBuilder.Build(fixture.BuildInput(missingOtherOrigin, stepIndex: 1, clockMinute: 10)));
        Assert.Equal("DRAMA-CFG-002", otherErr.Code);
        Assert.Contains(GenesisTestData.Dean, otherErr.Message, StringComparison.Ordinal);

        // 4. Invalid arrival location (and contradictory OffStage=true + concrete room).
        var badLoc = SamCandidate(arrivalLocationId: "nonexistent-attic");
        var locErr = Assert.Throws<DramaConfigurationException>(
            () => CastAdmissionBuilder.Build(fixture.BuildInput(badLoc, stepIndex: 1, clockMinute: 10)));
        Assert.Equal("DRAMA-CFG-002", locErr.Code);
        Assert.Contains("nonexistent-attic", locErr.Message, StringComparison.Ordinal);

        var contradictoryOffStage = SamCandidate(arrivalLocationId: "living-room", offStage: true);
        var offStageErr = Assert.Throws<DramaConfigurationException>(
            () => CastAdmissionBuilder.Build(fixture.BuildInput(contradictoryOffStage, stepIndex: 1, clockMinute: 10)));
        Assert.Equal("DRAMA-CFG-002", offStageErr.Code);

        // 5. Unknown CharacterDefinition (O-14 no invented characters).
        var unknownDef = SamCandidate() with { CharacterDefinitionId = "char.invented" };
        var defErr = Assert.Throws<DramaConfigurationException>(
            () => CastAdmissionBuilder.Build(fixture.BuildInput(unknownDef, stepIndex: 1, clockMinute: 10)));
        Assert.Equal("DRAMA-CFG-002", defErr.Code);

        // 6. Non-other role or non-principal rejected.
        var nonOtherRole = SamCandidate() with { Role = DramaRoles.Husband };
        Assert.Equal("DRAMA-CFG-002", Assert.Throws<DramaConfigurationException>(
            () => CastAdmissionBuilder.Build(fixture.BuildInput(nonOtherRole, stepIndex: 1, clockMinute: 10))).Code);

        var nonPrincipal = SamCandidate() with { Principal = false };
        Assert.Equal("DRAMA-CFG-002", Assert.Throws<DramaConfigurationException>(
            () => CastAdmissionBuilder.Build(fixture.BuildInput(nonPrincipal, stepIndex: 1, clockMinute: 10))).Code);

        // 7. Role-mismatched preset rejected.
        var wrongRolePreset = SamCandidate() with { PersonalityPresetId = GenesisTestData.WifePreset };
        Assert.Equal("DRAMA-CFG-002", Assert.Throws<DramaConfigurationException>(
            () => CastAdmissionBuilder.Build(fixture.BuildInput(wrongRolePreset, stepIndex: 1, clockMinute: 10))).Code);

        // 8. Invalid speech pin (other-man pussy-adoration ladder stops at Adore, and vocal/explicit pins outside standing range).
        var badAdoration = SamCandidate(speechAdoration: SpeechAdoration.Compare);
        Assert.Equal("DRAMA-CFG-002", Assert.Throws<DramaConfigurationException>(
            () => CastAdmissionBuilder.Build(fixture.BuildInput(badAdoration, stepIndex: 1, clockMinute: 10))).Code);

        var vocalBelowMin = SamCandidate(speechVocal: 0);
        Assert.Equal("DRAMA-CFG-002", Assert.Throws<DramaConfigurationException>(
            () => CastAdmissionBuilder.Build(fixture.BuildInput(vocalBelowMin, stepIndex: 1, clockMinute: 10))).Code);

        var explicitAboveMax = SamCandidate(speechExplicit: 4);
        Assert.Equal("DRAMA-CFG-002", Assert.Throws<DramaConfigurationException>(
            () => CastAdmissionBuilder.Build(fixture.BuildInput(explicitAboveMax, stepIndex: 1, clockMinute: 10))).Code);
    }

    [Fact]
    public void Build_SpeechPins_PreserveStandingBoundsAndRecordZeroVocalPinSeparately()
    {
        var fixture = CreateFixture(maxOtherMen: 3);
        var standingWithZeroFloor = new SpeechProfile(0, 4, 0, 3, SpeechAdoration.Adore, SpeechHusbandReference.Compare);
        fixture.Characters[SamDefId] = fixture.Characters[SamDefId] with { SpeechProfile = standingWithZeroFloor };

        var zeroPinCandidate = SamCandidate(speechVocal: 0);
        var pinnedResult = CastAdmissionBuilder.Build(fixture.BuildInput(zeroPinCandidate, stepIndex: 1, clockMinute: 10));

        // Standing profile bounds are preserved intact; vocal=0 is recorded explicitly in AddedSpeechPins.
        Assert.Equal(standingWithZeroFloor, pinnedResult.AdmissionDelta.AddedSpeechProfiles[Sam]);
        Assert.NotNull(pinnedResult.AdmissionDelta.AddedSpeechPins);
        var pin = pinnedResult.AdmissionDelta.AddedSpeechPins![Sam];
        Assert.Equal(0, pin.Vocal);
        Assert.Null(pin.Explicit);
        Assert.Null(pin.Adoration);
        Assert.Null(pin.HusbandReference);

        var pinnedJson = DramaJournalDelta.Serialize(pinnedResult.JournalDelta);
        Assert.Contains("\"addedSpeechPins\":{\"sam\":{\"vocal\":0}}", pinnedJson, StringComparison.Ordinal);

        // Unpinned admission omits AddedSpeechPins completely.
        var unpinnedResult = CastAdmissionBuilder.Build(fixture.BuildInput(SamCandidate(), stepIndex: 1, clockMinute: 10));
        Assert.Equal(standingWithZeroFloor, unpinnedResult.AdmissionDelta.AddedSpeechProfiles[Sam]);
        Assert.Null(unpinnedResult.AdmissionDelta.AddedSpeechPins);
        Assert.DoesNotContain("addedSpeechPins", DramaJournalDelta.Serialize(unpinnedResult.JournalDelta), StringComparison.Ordinal);
    }

    [Fact]
    public void ApplyDelta_RejectsDuplicateAgentDyadAndReasonKeysWithDramaJrn001()
    {
        var fixture = CreateFixture(maxOtherMen: 3);
        var admission = CastAdmissionBuilder.Build(fixture.BuildInput(SamCandidate(), stepIndex: 1, clockMinute: 10));

        // Duplicate AgentId against existing state.
        var dupAgentDelta = new StateDelta(
            [],
            [],
            [],
            [],
            [],
            [],
            CastAdmission: new CastAdmissionDelta(
                [],
                [fixture.HeadState.Agents[GenesisTestData.Dean]],
                [],
                [],
                [],
                new SortedDictionary<string, GenesisPresetRefs>(StringComparer.Ordinal),
                new SortedDictionary<string, SpeechProfile>(StringComparer.Ordinal)));
        var dupAgentErr = Assert.Throws<DramaConfigurationException>(
            () => StateCommitter.ApplyDelta(fixture.HeadState, dupAgentDelta, 1, 10, null, []));
        Assert.Equal("DRAMA-JRN-001", dupAgentErr.Code);

        // Duplicate Dyad key against existing state.
        var existingDyad = fixture.HeadState.Dyads.Values.First();
        var dupDyadDelta = new StateDelta(
            [],
            [],
            [],
            [],
            [],
            [],
            CastAdmission: new CastAdmissionDelta(
                [],
                [],
                [existingDyad],
                [],
                [],
                new SortedDictionary<string, GenesisPresetRefs>(StringComparer.Ordinal),
                new SortedDictionary<string, SpeechProfile>(StringComparer.Ordinal)));
        var dupDyadErr = Assert.Throws<DramaConfigurationException>(
            () => StateCommitter.ApplyDelta(fixture.HeadState, dupDyadDelta, 1, 10, null, []));
        Assert.Equal("DRAMA-JRN-001", dupDyadErr.Code);

        // Duplicate Reason key against post-admission state.
        var existingReason = admission.AdmissionDelta.AddedReasons[0];
        var dupReasonDelta = new StateDelta(
            [],
            [],
            [],
            [],
            [],
            [],
            CastAdmission: new CastAdmissionDelta(
                [],
                [],
                [],
                [existingReason],
                [],
                new SortedDictionary<string, GenesisPresetRefs>(StringComparer.Ordinal),
                new SortedDictionary<string, SpeechProfile>(StringComparer.Ordinal)));
        var dupReasonErr = Assert.Throws<DramaConfigurationException>(
            () => StateCommitter.ApplyDelta(admission.State, dupReasonDelta, 2, 15, null, []));
        Assert.Equal("DRAMA-JRN-001", dupReasonErr.Code);
    }

    [Fact]
    public void NonAdmissionJournalDeltaAndStateDelta_SerializeByteIdenticallyWithCastAdmissionOmitted()
    {
        var journalDelta = DramaJournalDelta.Create(
            [new DimensionUpdate("agent.becky.affect.arousal", 20m, 25m)],
            [],
            [new CooldownUpdate("storylet:smalltalk", 45, null)],
            [new MoveUpdate("becky", "garden")],
            completion: null);

        var serializedJournal = DramaJournalDelta.Serialize(journalDelta);
        const string expectedLegacyJournal =
            """{"dimensions":{"agent.becky.affect.arousal":{"before":20,"after":25}},"beliefs":[],"cooldowns":[{"key":"storylet:smalltalk","untilMinute":45,"untilStep":null}],"moves":[{"agentId":"becky","locationId":"garden"}],"completion":null}""";

        Assert.Equal(expectedLegacyJournal, serializedJournal);
        Assert.DoesNotContain("castAdmission", serializedJournal, StringComparison.Ordinal);

        var parsed = DramaJournalDelta.Parse(expectedLegacyJournal, stepIndex: 1);
        Assert.Null(parsed.CastAdmission);
        Assert.Equal(expectedLegacyJournal, DramaJournalDelta.Serialize(parsed));

        var stateDelta = parsed.ToStateDelta();
        var serializedStateDelta = JsonSerializer.Serialize(stateDelta, DramaJson.Options);
        Assert.DoesNotContain("castAdmission", serializedStateDelta, StringComparison.Ordinal);

        // AddedPinKeys is omitted when null and round-trips cleanly when populated without changing StateHasher.
        var fixture = CreateFixture(maxOtherMen: 3);
        var admission = CastAdmissionBuilder.Build(fixture.BuildInput(SamCandidate(), stepIndex: 1, clockMinute: 10));
        Assert.Null(admission.AdmissionDelta.AddedPinKeys);
        Assert.DoesNotContain("addedPinKeys", DramaJournalDelta.Serialize(admission.JournalDelta), StringComparison.Ordinal);

        var withPins = admission.JournalDelta with
        {
            CastAdmission = admission.AdmissionDelta with
            {
                AddedPinKeys = ["BoundaryRule|boundary.sam", "CharacterDefinition|char.sam"],
            },
        };
        var roundTripped = DramaJournalDelta.Parse(DramaJournalDelta.Serialize(withPins), stepIndex: 1);
        Assert.Equal(
            ["BoundaryRule|boundary.sam", "CharacterDefinition|char.sam"],
            roundTripped.CastAdmission!.AddedPinKeys);
    }

    [Fact]
    public async Task JournalReplayAndDramaReplayer_Step0NormalAdmissionPostAdmissionAndTruncation_ReproduceExactHashes()
    {
        var fixture = CreateFixture(maxOtherMen: 3);
        var step0State = fixture.HeadState;
        var step0Hash = StateHasher.Compute(step0State);

        // Step 1: normal Moment step mutating becky's arousal.
        var step1Before = step0Hash;
        var step1Delta = DramaJournalDelta.Create(
            [new DimensionUpdate("agent.becky.affect.arousal", step0State.Agents[GenesisTestData.Becky].Dims["affect.arousal"], 35m)],
            [],
            [new CooldownUpdate("storylet:party.smalltalk", 45, null)],
            [],
            step0State.Completion);
        IReadOnlyList<Fact> step1Facts = [];
        IReadOnlyList<RngDraw> step1Draws = [new RngDraw("step.1.select", 0, 0.25m, "select:moment")];
        var step1State = StateCommitter.ApplyDelta(step0State, step1Delta.ToStateDelta(), 1, 15, step0State.Completion, step1Draws);
        var step1Hash = StateHasher.Compute(step1State);

        // Step 2: DramaStepKind.CastAdmission step admitting Sam into living-room with wardrobe.
        var admission = CastAdmissionBuilder.Build(
            fixture.BuildInput(SamCandidate(wardrobe: SamWardrobe()), stepIndex: 2, clockMinute: 20, headState: step1State));
        Assert.Equal(step1Hash, admission.StateHashBefore);
        var step2State = admission.State;
        var step2Hash = admission.StateHashAfter;

        // Step 3: post-admission Moment step mutating Sam's arousal, (becky, sam) attraction, and moving Sam to garden!
        var step3Before = step2Hash;
        var samArousalBefore = step2State.Agents[Sam].Dims["affect.arousal"];
        var beckySamAttractionBefore = step2State.Dyads[$"{GenesisTestData.Becky}|{Sam}"].Dims["attraction"];
        var step3Delta = DramaJournalDelta.Create(
            [
                new DimensionUpdate($"agent.{Sam}.affect.arousal", samArousalBefore, 42m),
                new DimensionUpdate($"dyad.{GenesisTestData.Becky}|{Sam}.attraction", beckySamAttractionBefore, 77m),
            ],
            [],
            [],
            [new MoveUpdate(Sam, "garden")],
            step2State.Completion);
        IReadOnlyList<Fact> step3Facts =
        [
            new Fact(
                "step3:moved:sam",
                "moved",
                new SortedDictionary<string, object>(StringComparer.Ordinal) { ["a"] = Sam, ["loc"] = "garden" },
                FactProvenance.Engine,
                FactChannels.Public,
                true,
                30,
                3,
                false,
                null,
                null),
        ];
        IReadOnlyList<RngDraw> step3Draws = [new RngDraw("step.3.select", 0, 0.50m, "select:moment")];
        var step3State = StateCommitter.ApplyDelta(step2State, step3Delta.ToStateDelta(), 3, 30, step2State.Completion, step3Draws);
        step3State = step3State with { Facts = [.. step3State.Facts, .. step3Facts] };
        var step3Hash = StateHasher.Compute(step3State);

        // Pure JournalReplay proof across step 0 -> 1 -> 2 (CastAdmission) -> 3!
        var replaySteps = new List<JournalReplayStep>
        {
            new(1, 15, step1Before, step1Hash, DramaJournalDelta.Serialize(step1Delta), JsonSerializer.Serialize(step1Facts, DramaJson.Options), JsonSerializer.Serialize(step1Draws, DramaJson.Options)),
            new(2, 20, admission.StateHashBefore, step2Hash, DramaJournalDelta.Serialize(admission.JournalDelta), JsonSerializer.Serialize(admission.Facts, DramaJson.Options), JsonSerializer.Serialize(admission.Draws, DramaJson.Options)),
            new(3, 30, step3Before, step3Hash, DramaJournalDelta.Serialize(step3Delta), JsonSerializer.Serialize(step3Facts, DramaJson.Options), JsonSerializer.Serialize(step3Draws, DramaJson.Options)),
        };

        var pureReplay = JournalReplay.Apply(step0State, 0, replaySteps);
        Assert.Equal(step3Hash, pureReplay.StateHash);
        Assert.Equal(3, pureReplay.Entries.Count);
        Assert.Equal(step1Hash, pureReplay.Entries[0].RecomputedStateHash);
        Assert.Equal(step2Hash, pureReplay.Entries[1].RecomputedStateHash);
        Assert.Equal(step3Hash, pureReplay.Entries[2].RecomputedStateHash);
        Assert.Equal("garden", pureReplay.State.Agents[Sam].LocationId);
        Assert.Equal(42m, pureReplay.State.Agents[Sam].Dims["affect.arousal"]);
        Assert.Equal(77m, pureReplay.State.Dyads[$"{GenesisTestData.Becky}|{Sam}"].Dims["attraction"]);

        // Full SQLite DramaJournalStore + DramaReplayer proof including DramaStepKind.CastAdmission persistence and TruncateAsync!
        await using var db = await DramaTestDb.CreateAsync();
        var now = DateTime.UtcNow;
        const string sessionId = "session-1";
        await db.Sessions.UpsertSessionAsync(new DramaSessionRecord(
            sessionId,
            GenesisTestData.ScenarioId,
            DramaSessionStatus.Running,
            42,
            "{}",
            "{}",
            3,
            step3Hash,
            0,
            null,
            now,
            now,
            EngineSchemaVersion: 2));

        await db.Journal.AppendGenesisAsync(
            MakeStepRecord("step-0", sessionId, 0, DramaStepKind.Genesis, null, 0, 0, null, step0Hash, "{}", "[]", "[]", now),
            [],
            step0State,
            step0State.Facts);
        await db.Journal.AppendCommittedStepAsync(
            MakeStepRecord("step-1", sessionId, 1, DramaStepKind.Moment, "step-0", 0, 15, step1Before, step1Hash, replaySteps[0].DeltasJson!, replaySteps[0].FactsJson!, replaySteps[0].DrawsJson!, now),
            [],
            step1State,
            step1Facts);
        await db.Journal.AppendCommittedStepAsync(
            MakeStepRecord("step-2", sessionId, 2, DramaStepKind.CastAdmission, "step-1", 15, 20, admission.StateHashBefore, step2Hash, replaySteps[1].DeltasJson!, replaySteps[1].FactsJson!, replaySteps[1].DrawsJson!, now),
            [],
            step2State,
            admission.Facts);
        await db.Journal.AppendCommittedStepAsync(
            MakeStepRecord("step-3", sessionId, 3, DramaStepKind.Moment, "step-2", 20, 30, step3Before, step3Hash, replaySteps[2].DeltasJson!, replaySteps[2].FactsJson!, replaySteps[2].DrawsJson!, now),
            [],
            step3State,
            step3Facts);

        var committed = await db.Journal.LoadCommittedStepsAsync(sessionId);
        Assert.Equal(4, committed.Count);
        Assert.Equal(DramaStepKind.CastAdmission, committed[2].Kind);

        var replayer = new DramaReplayer(db.Journal);
        Assert.Equal(step0Hash, (await replayer.ReplayToAsync(sessionId, 0)).StateHash);
        Assert.Equal(step1Hash, (await replayer.ReplayToAsync(sessionId, 1)).StateHash);
        var replayedAt2 = await replayer.ReplayToAsync(sessionId, 2);
        Assert.Equal(step2Hash, replayedAt2.StateHash);
        Assert.True(replayedAt2.State.Agents.ContainsKey(Sam));
        var replayedAt3 = await replayer.ReplayToAsync(sessionId, 3);
        Assert.Equal(step3Hash, replayedAt3.StateHash);
        Assert.Equal("garden", replayedAt3.State.Agents[Sam].LocationId);

        // Truncate before the CastAdmission step (step 2) and confirm original cast & exact step-1 hash are restored!
        await db.Journal.TruncateAsync(sessionId, 2);
        var afterTruncate = await db.Journal.LoadCommittedStepsAsync(sessionId);
        Assert.Equal(2, afterTruncate.Count);
        var replayedAfterTruncate = await replayer.ReplayToAsync(sessionId, 1);
        Assert.Equal(step1Hash, replayedAfterTruncate.StateHash);
        Assert.False(replayedAfterTruncate.State.Agents.ContainsKey(Sam));
        Assert.Equal(step0State.Agents.Keys, replayedAfterTruncate.State.Agents.Keys);
    }

    [Fact]
    public void EffectiveSetupAt_PreservesBaseCastBeforeAdmissionAndExpandsInStepOrderAtAndAfterAdmission()
    {
        var fixture = CreateFixture(maxOtherMen: 3);
        var baseSetup = fixture.BaseSetup;
        var baseCastIds = baseSetup.Cast.Select(member => member.AgentId).ToList();
        var basePairCount = baseSetup.Pairs.Count;

        // Admit Sam at step 2, then Marcus at step 5.
        var step1State = fixture.HeadState with { StepIndex = 1 };
        var samAdmission = CastAdmissionBuilder.Build(
            fixture.BuildInput(SamCandidate(), stepIndex: 2, clockMinute: 20, headState: step1State));

        var step4State = samAdmission.State with { StepIndex = 4 };
        var marcusCandidate = new CastAdmissionCandidate(
            Marcus,
            "Marcus",
            MarcusDefId,
            DramaRoles.Other,
            Principal: true,
            CastControl.Engine,
            GenesisTestData.OtherManPreset,
            GenesisTestData.SexualSelfPreset,
            "garden",
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [GenesisTestData.Becky] = StrangerOriginId,
                [GenesisTestData.Ken] = AcquaintanceOriginId,
                [GenesisTestData.Dean] = StrangerOriginId,
                [Sam] = AcquaintanceOriginId,
            });
        var marcusAdmission = CastAdmissionBuilder.Build(
            fixture.BuildInput(
                marcusCandidate,
                stepIndex: 5,
                clockMinute: 40,
                headState: step4State,
                effectiveSetup: samAdmission.EffectiveSetupAfter));

        // Deliberately pass admissions out of order to verify ascending StepIndex ordering.
        var admissions = new List<(int StepIndex, CastAdmissionDelta Admission)>
        {
            (5, marcusAdmission.AdmissionDelta),
            (2, samAdmission.AdmissionDelta),
        };

        var atStep0 = DramaStepPlanner.EffectiveSetupAt(baseSetup, admissions, 0);
        var atStep1 = DramaStepPlanner.EffectiveSetupAt(baseSetup, admissions, 1);
        var atStep2 = DramaStepPlanner.EffectiveSetupAt(baseSetup, admissions, 2);
        var atStep4 = DramaStepPlanner.EffectiveSetupAt(baseSetup, admissions, 4);
        var atStep5 = DramaStepPlanner.EffectiveSetupAt(baseSetup, admissions, 5);

        // Unchanged baseSetup before admission, never mutated.
        Assert.Same(baseSetup, atStep0);
        Assert.Same(baseSetup, atStep1);
        Assert.Equal(baseCastIds, baseSetup.Cast.Select(member => member.AgentId).ToList());
        Assert.Equal(basePairCount, baseSetup.Pairs.Count);

        // Expanded at steps 2..4 (base + Sam) and step 5 (base + Sam + Marcus).
        Assert.Equal([.. baseCastIds, Sam], atStep2.Cast.Select(member => member.AgentId).ToList());
        Assert.Equal([.. baseCastIds, Sam], atStep4.Cast.Select(member => member.AgentId).ToList());
        Assert.Equal([.. baseCastIds, Sam, Marcus], atStep5.Cast.Select(member => member.AgentId).ToList());
        Assert.Equal(basePairCount + 3, atStep2.Pairs.Count);
        Assert.Equal(basePairCount + 3 + 4, atStep5.Pairs.Count);

        // Exact 1:1 bijection with DramaStepPlanner.OrderParticipants before and after admission!
        var orderedBefore = DramaStepPlanner.OrderParticipants(atStep1, step1State.Agents.Values.ToList());
        Assert.Equal(baseCastIds, orderedBefore.Select(agent => agent.AgentId).ToList());

        var orderedAt2 = DramaStepPlanner.OrderParticipants(atStep2, samAdmission.State.Agents.Values.ToList());
        Assert.Equal([.. baseCastIds, Sam], orderedAt2.Select(agent => agent.AgentId).ToList());

        var orderedAt5 = DramaStepPlanner.OrderParticipants(atStep5, marcusAdmission.State.Agents.Values.ToList());
        Assert.Equal([.. baseCastIds, Sam, Marcus], orderedAt5.Select(agent => agent.AgentId).ToList());
    }

    [Fact]
    public void Build_DuringOpenEncounter_NeverJoinsEncounterAndShowsAsVisibleOutsiderWhenAdmittedToSameRoom()
    {
        var fixture = CreateFixture(maxOtherMen: 3);
        var encounterId = EncounterId.ForOpening(1, 1);

        // Open a v2 encounter between Becky and Dean in garden (Ken is in living-room).
        var agentsAtStep1 = new SortedDictionary<string, AgentRuntime>(fixture.HeadState.Agents, StringComparer.Ordinal)
        {
            [GenesisTestData.Becky] = fixture.HeadState.Agents[GenesisTestData.Becky] with { LocationId = "garden" },
            [GenesisTestData.Dean] = fixture.HeadState.Agents[GenesisTestData.Dean] with { LocationId = "garden" },
            [GenesisTestData.Ken] = fixture.HeadState.Agents[GenesisTestData.Ken] with { LocationId = "living-room" },
        };
        var openFact = new Fact(
            "open-1",
            SceneBoundary.OpenFactType,
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                [EncounterFrame.Args.Encounter] = encounterId.Value,
                ["a"] = GenesisTestData.Becky,
                ["b"] = GenesisTestData.Dean,
                ["scene"] = 1m,
            },
            FactProvenance.Engine,
            FactChannels.Private,
            true,
            15,
            1,
            false,
            null,
            null);
        var axes = new EncounterAxes(
            EncounterSetting.Private,
            EncounterExposure.None,
            EncounterHusbandRole.Absent,
            EncounterTime.Long,
            EncounterOrigin.Spontaneous,
            EncounterOtherManBand.One);
        var frame = new EncounterFrame(
            EncounterNumber: 1,
            SceneNumber: 1,
            SituationKind: ActSituationKind.Private,
            DurationIntent: DurationIntentKind.Ordinary,
            PolicyId: "policy.private.long.one",
            ActBudget: 4,
            FinishAllowed: true,
            BudgetReason: "test",
            StartRungMode: StartRungMode.Any,
            LocationPolicy: EncounterLocationPolicy.CurrentOnly,
            RouteRequired: false,
            MayRouteToPrivate: false,
            PrivacyFloor: 60m,
            OpenSceneLocationId: "garden",
            CurrentLocationId: "garden",
            RouteDestinationId: null,
            RouteCompletedAtStep: null,
            EncounterId: encounterId,
            MaterialChangeSeq: 0,
            Axes: axes,
            MaterialContext: "garden|becky;dean",
            FinishPolicy: EncounterFinishPolicy.SingleFinishEnds,
            AllowPartialDepartureContinuation: false,
            Disposition: EncounterDisposition.Active);
        var frameFact = EncounterFrame.ToFact("frame-1", frame, 1m, FactProvenance.Engine, 15, 1);

        var openEncounterState = fixture.HeadState with
        {
            StepIndex = 1,
            Clock = new WorldClock(15),
            Agents = agentsAtStep1,
            Facts = [.. fixture.HeadState.Facts, openFact, frameFact],
        };

        // Case 1: Admit Sam directly into the open encounter's room ("garden").
        var admittedInRoom = CastAdmissionBuilder.Build(
            fixture.BuildInput(SamCandidate(arrivalLocationId: "garden"), stepIndex: 2, clockMinute: 20, headState: openEncounterState));

        Assert.DoesNotContain(admittedInRoom.Facts, fact => fact.FactTypeId == ActiveEncounterRegistry.JoinedFactType);

        var activeInRoom = Assert.Single(ActiveEncounterRegistry.ValidateCommittedState(
            admittedInRoom.State.Facts,
            admittedInRoom.State.Agents,
            admittedInRoom.State.StepIndex,
            maxOtherMen: 3,
            expectedEncounterId: encounterId));

        Assert.True(activeInRoom.Participants.ActiveOtherManIds.SetEquals([GenesisTestData.Dean]));
        Assert.DoesNotContain(Sam, activeInRoom.Participants.ActiveOtherManIds);
        Assert.DoesNotContain(Sam, activeInRoom.Participants.InnerCircleAgentIds);

        var outsidersInRoom = EncounterParticipantDeriver.VisibleOutsiders(
            activeInRoom.Participants,
            admittedInRoom.State,
            "garden",
            ConcealmentState.InForce(admittedInRoom.State));
        Assert.Contains(Sam, outsidersInRoom);

        // Case 2: Admit Sam into a different room ("living-room") — still not a participant and not a visible outsider in garden.
        var admittedElsewhere = CastAdmissionBuilder.Build(
            fixture.BuildInput(SamCandidate(arrivalLocationId: "living-room"), stepIndex: 2, clockMinute: 20, headState: openEncounterState));

        var activeElsewhere = Assert.Single(ActiveEncounterRegistry.ValidateCommittedState(
            admittedElsewhere.State.Facts,
            admittedElsewhere.State.Agents,
            admittedElsewhere.State.StepIndex,
            maxOtherMen: 3,
            expectedEncounterId: encounterId));

        Assert.DoesNotContain(Sam, activeElsewhere.Participants.ActiveOtherManIds);
        var outsidersElsewhere = EncounterParticipantDeriver.VisibleOutsiders(
            activeElsewhere.Participants,
            admittedElsewhere.State,
            "garden",
            ConcealmentState.InForce(admittedElsewhere.State));
        Assert.DoesNotContain(Sam, outsidersElsewhere);
    }

    [Fact]
    public void Build_WithoutHusbandInCast_RequiresOnlyWifeAndExistingOtherOrigins()
    {
        var fixture = CreateFixture(maxOtherMen: 2);
        var noHusbandAgents = new SortedDictionary<string, AgentRuntime>(fixture.HeadState.Agents, StringComparer.Ordinal);
        noHusbandAgents.Remove(GenesisTestData.Ken);
        var noHusbandState = fixture.HeadState with { Agents = noHusbandAgents };
        var noHusbandSetup = fixture.BaseSetup with
        {
            Cast = fixture.BaseSetup.Cast.Where(member => member.AgentId != GenesisTestData.Ken).ToList(),
        };

        var candidate = SamCandidate(pairOrigins: new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [GenesisTestData.Becky] = GenesisTestData.OriginPreset,
            [GenesisTestData.Dean] = StrangerOriginId,
        });

        var result = CastAdmissionBuilder.Build(
            fixture.BuildInput(candidate, stepIndex: 1, clockMinute: 15, headState: noHusbandState, effectiveSetup: noHusbandSetup));

        // 2 partners (wife + existing other) * 2 directions = 4 directed dyads.
        Assert.Equal(4, result.AdmissionDelta.AddedDyads.Count);
        Assert.True(result.State.Dyads.ContainsKey($"{GenesisTestData.Becky}|{Sam}"));
        Assert.True(result.State.Dyads.ContainsKey($"{Sam}|{GenesisTestData.Becky}"));
        Assert.True(result.State.Dyads.ContainsKey($"{GenesisTestData.Dean}|{Sam}"));
        Assert.True(result.State.Dyads.ContainsKey($"{Sam}|{GenesisTestData.Dean}"));
    }

    // --- Test fixtures & helpers. ---

    private sealed record AdmissionFixture(
        ScenarioSetup BaseSetup,
        DramaState HeadState,
        SessionSettings Settings,
        EngineSettings Engine,
        SortedDictionary<string, CharacterDefinition> Characters,
        SortedDictionary<string, CharacterPreset> Presets,
        SortedDictionary<string, OriginType> Origins,
        SortedDictionary<string, GenesisRule> GenesisRules,
        SortedDictionary<string, CompatibilityRule> CompatibilityRules,
        SortedDictionary<string, FactType> FactTypes,
        SortedDictionary<string, ReasonDefinition> Reasons)
    {
        public CastAdmissionInput BuildInput(
            CastAdmissionCandidate candidate,
            int stepIndex,
            int clockMinute,
            DramaState? headState = null,
            ScenarioSetup? effectiveSetup = null)
            => new(
                EngineSchemaVersion: 2,
                ScenarioId: GenesisTestData.ScenarioId,
                SessionSeed: 42,
                AdmissionStepIndex: stepIndex,
                ClockMinute: clockMinute,
                HeadState: headState ?? HeadState,
                EffectiveSetup: effectiveSetup ?? BaseSetup,
                SessionSettings: Settings,
                Engine: Engine,
                Characters: Characters,
                Presets: Presets,
                OriginTypes: Origins,
                GenesisRules: GenesisRules,
                CompatibilityRules: CompatibilityRules,
                FactTypes: FactTypes,
                Reasons: Reasons,
                Candidate: candidate);
    }

    private static AdmissionFixture CreateFixture(int maxOtherMen)
    {
        var baseInput = GenesisTestData.Input(seedValue: 42);
        var setup = baseInput.Setup with
        {
            MaxOtherMen = maxOtherMen,
            Locations =
            [
                baseInput.Setup.Locations[0],
                new LocationDefinition(
                    "garden",
                    "Garden",
                    null,
                    70m,
                    ["living-room"],
                    "A quiet garden outside the party house.",
                    Surfaces: ["bench", "wall"],
                    UndressLimit: "full",
                    Facilities: [],
                    Sound: "quiet",
                    WalkIn: false,
                    Opportunity: "long",
                    OwnerRole: "none"),
            ],
        };

        var characters = new SortedDictionary<string, CharacterDefinition>(baseInput.Characters, StringComparer.Ordinal);
        characters[SamDefId] = new CharacterDefinition(
            new CharacterIdentity(CharacterIdentitySource.Persona, SamDefId),
            new CharacterPresets(
                new PresetOptions([new PresetOption(GenesisTestData.OtherManPreset, 1m)]),
                new PresetOptions([new PresetOption(GenesisTestData.SexualSelfPreset, 1m)]),
                null),
            null,
            ["non-consent", "permanent-harm"],
            [],
            "voice sam",
            Description: "An authored library character.",
            PhysicalAttributes: null,
            BaseStats: null,
            SpeechProfile: new SpeechProfile(1, 4, 0, 3, SpeechAdoration.Adore, SpeechHusbandReference.Compare));
        characters[MarcusDefId] = characters[SamDefId] with
        {
            Identity = new CharacterIdentity(CharacterIdentitySource.Persona, MarcusDefId),
            Voice = "voice marcus",
        };

        var origins = new SortedDictionary<string, OriginType>(baseInput.OriginTypes, StringComparer.Ordinal)
        {
            [StrangerOriginId] = new OriginType(
                new OriginRanges(new Range(15m, 35m), new Range(5m, 20m), new Range(20m, 40m), null, null, null),
                ["party"],
                [],
                [],
                "They are strangers at the party."),
            [AcquaintanceOriginId] = new OriginType(
                new OriginRanges(new Range(35m, 55m), new Range(25m, 45m), new Range(30m, 50m), null, null, null),
                ["mutual-friends"],
                [],
                [],
                "They are acquaintances through mutual friends."),
        };

        var reasons = new SortedDictionary<string, ReasonDefinition>(baseInput.Reasons, StringComparer.Ordinal)
        {
            ["reason.other.pursuit"] = new ReasonDefinition(
                DramaRoles.Other,
                "agent(self).drive.pursuit > 0",
                "agent(self).drive.pursuit <= 0",
                [],
                null),
        };

        var genesisInput = baseInput with
        {
            Setup = setup,
            Characters = characters,
            OriginTypes = origins,
            Reasons = reasons,
        };
        var draft = GenesisDraftBuilder.Build(genesisInput);
        var step0State = GenesisStateBuilder.BuildState(draft.Seed, startClockMinute: 0, setup);

        return new AdmissionFixture(
            setup,
            step0State,
            genesisInput.Session,
            genesisInput.Engine,
            characters,
            genesisInput.Presets,
            origins,
            genesisInput.GenesisRules,
            genesisInput.CompatibilityRules,
            genesisInput.FactTypes,
            reasons);
    }

    private static CastAdmissionCandidate SamCandidate(
        string? arrivalLocationId = "living-room",
        bool offStage = false,
        IReadOnlyDictionary<string, string>? pairOrigins = null,
        CastWardrobeSnapshot? wardrobe = null,
        int? speechVocal = null,
        int? speechExplicit = null,
        SpeechAdoration? speechAdoration = null,
        SpeechHusbandReference? speechHusbandReference = null)
        => new(
            AgentId: Sam,
            DisplayName: "Sam",
            CharacterDefinitionId: SamDefId,
            Role: DramaRoles.Other,
            Principal: true,
            Control: CastControl.Engine,
            PersonalityPresetId: GenesisTestData.OtherManPreset,
            SexualSelfPresetId: GenesisTestData.SexualSelfPreset,
            ArrivalLocationId: arrivalLocationId,
            PairOrigins: pairOrigins ?? new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [GenesisTestData.Becky] = GenesisTestData.OriginPreset,
                [GenesisTestData.Ken] = AcquaintanceOriginId,
                [GenesisTestData.Dean] = StrangerOriginId,
            },
            OffStage: offStage,
            SpeechVocal: speechVocal,
            SpeechExplicit: speechExplicit,
            SpeechAdoration: speechAdoration,
            SpeechHusbandReference: speechHusbandReference,
            Wardrobe: wardrobe);

    private static CastWardrobeSnapshot SamWardrobe()
        => new(
            Catalogue:
            [
                new WardrobeGarmentDefinition(
                    "asset-sam-trousers",
                    "Dark Charcoal Trousers",
                    "Tailored charcoal trousers worn with a black belt.",
                    WardrobeGarmentHint.Formal,
                    HasApprovedImage: true),
                new WardrobeGarmentDefinition(
                    "asset-sam-boxers",
                    "Black Cotton Boxers",
                    "Fitted black cotton boxers.",
                    WardrobeGarmentHint.Everyday,
                    HasApprovedImage: false),
            ],
            InitialOutfit: []);

    private static DramaStepRecord MakeStepRecord(
        string stepId,
        string sessionId,
        int stepIndex,
        DramaStepKind kind,
        string? parentStepId,
        int clockStart,
        int clockEnd,
        string? hashBefore,
        string hashAfter,
        string deltasJson,
        string factsJson,
        string drawsJson,
        DateTime now)
        => new(
            stepId,
            sessionId,
            stepIndex,
            Attempt: 1,
            DramaStepStatus.Committed,
            kind,
            parentStepId,
            InputJson: "{}",
            PlanJson: null,
            IntentionsJson: null,
            EligibilityJson: null,
            DrawsJson: drawsJson,
            RendersJson: null,
            VerificationJson: null,
            FactsJson: factsJson,
            DeltasJson: deltasJson,
            ClockStart: clockStart,
            ClockEnd: clockEnd,
            StateHashBefore: hashBefore,
            StateHashAfter: hashAfter,
            FailureJson: null,
            TurnId: null,
            CreatedUtc: now);
}
