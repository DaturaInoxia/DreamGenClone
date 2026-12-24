using System.Globalization;
using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Components.Shared;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Seeding;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.FirstRun;
using DreamGenClone.Tests.RolePlay.Drama.Llm;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Genesis;
using DreamGenClone.Web.Application.RolePlay.Drama.Journal;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.RolePlay.Drama.Prompts;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.Scenarios;
using Microsoft.Extensions.Logging.Abstractions;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// The prologue: step 1 of every session is the scenario's own establishing beat. It is DERIVED from the
/// <see cref="ScenarioSetup"/> (its principals, their start location, the premise, the place, the character definitions,
/// and the couple) and scheduled - the selector is never asked to choose it. These tests drive the REAL pack at
/// <c>content/drama</c> through the real orchestrator, and the derivation itself through <see cref="PrologueBuilder"/>.
/// </summary>
public sealed class PrologueTests
{
    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";
    private const string ScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";

    [Fact]
    public async Task Prologue_IsStepOneAndScheduled_TheSelectorCannotChooseIt()
    {
        var (harness, sessionId) = await StartAsync();

        // Step 1 cannot be picked: the prologue is scheduled, so a storylet pick for it is rejected rather than
        // silently replaced.
        var rejected = await Assert.ThrowsAsync<DramaConfigurationException>(() => harness.Orchestrator.PlayStepAsync(
            new DramaStepRequest(
                sessionId,
                new SortedDictionary<string, string>(StringComparer.Ordinal),
                PickedStoryletId: "wife.seek-attention")));
        Assert.Equal("DRAMA-SEL-001", rejected.Code);
        Assert.Contains("prologue", rejected.Message, StringComparison.OrdinalIgnoreCase);
        // Genesis is committed at step 0; the rejected pick must not commit a step 1.
        Assert.DoesNotContain(await harness.Db.Journal.LoadCommittedStepsAsync(sessionId), step => step.StepIndex == 1);

        // Played plainly, step 1 is the prologue - not one of the catalog's storylets. The persona is a label, so every
        // position is engine-controlled and the step needs no operator text.
        var step = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(sessionId));
        Assert.True(step.Status != DramaStepStatus.Failed, $"{step.FailureCode}: {step.FailureMessage}");
        Assert.Equal(DramaStepKind.Opening, step.Kind);
        Assert.Equal(1, step.StepIndex);

        var committed = Assert.Single((await harness.Db.Journal.LoadCommittedStepsAsync(sessionId)).Where(step => step.StepIndex == 1));
        Assert.Equal(DramaStepKind.Opening, committed.Kind);
        Assert.Contains("\"storyletId\":\"" + PrologueBuilder.StoryletId + "\"", committed.PlanJson, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Prologue_WithAPersonaLabel_PlaysEndToEndWithNoOperatorText()
    {
        // The persona is a recorded label. Every position is engine-controlled, so the plain Continue needs no text.
        var (harness, sessionId) = await StartAsync(KenAgent);

        var header = await new SessionService(harness.Db.PersistenceOptions, NullLogger<SessionService>.Instance)
            .LoadRolePlaySessionAsync(sessionId);
        Assert.NotNull(header);
        Assert.Equal(KenAgent, header!.PersonaCharacterId);

        var record = await harness.Db.Sessions.GetSessionAsync(sessionId);
        var settings = JsonSerializer.Deserialize<SessionSettings>(record!.SettingsJson, DramaJson.Options);
        Assert.NotNull(settings);
        Assert.All(settings!.AgentControl.Values, control => Assert.Equal(AgentControl.Engine, control));

        var step = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(sessionId));
        Assert.True(step.Status != DramaStepStatus.Failed, $"{step.FailureCode}: {step.FailureMessage}");
        Assert.Equal(1, step.StepIndex);
    }

    [Fact]
    public async Task Prologue_WithoutAPersona_PlaysEndToEndWithNoOperatorText()
    {
        var (harness, sessionId) = await StartAsync(personaAgentId: null);

        var header = await new SessionService(harness.Db.PersistenceOptions, NullLogger<SessionService>.Instance)
            .LoadRolePlaySessionAsync(sessionId);
        Assert.NotNull(header);
        Assert.Null(header!.PersonaCharacterId);

        var record = await harness.Db.Sessions.GetSessionAsync(sessionId);
        var settings = JsonSerializer.Deserialize<SessionSettings>(record!.SettingsJson, DramaJson.Options);
        Assert.NotNull(settings);
        Assert.All(settings!.AgentControl.Values, control => Assert.Equal(AgentControl.Engine, control));

        var step = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(sessionId));
        Assert.True(step.Status != DramaStepStatus.Failed, $"{step.FailureCode}: {step.FailureMessage}");
        Assert.Equal(1, step.StepIndex);
    }

    [Fact]
    public void Prologue_OpeningThatNamesALocation_UsesThatLocationNotTheFirstPrincipalsStart()
    {
        // The first principal starts in the garden; the authored opening names the guest room, where the other two
        // principals start. The prologue must open where the opening says, with the people who are there.
        var setup = Setup(
            presence:
            [
                new Presence(BeckyAgent, "garden"),
                new Presence(KenAgent, "guest-room"),
                new Presence(DeanAgent, "guest-room"),
            ],
            couples: [new CoupleDefinition(KenAgent, DeanAgent, new PresetOptions([new PresetOption("marriage.warm", 1m)]), null)],
            locations:
            [
                new LocationDefinition("garden", "Garden", "legacy-garden", 90m, [], "The garden."),
                new LocationDefinition("guest-room", "Guest room", "legacy-guest-room", 70m, [], "The room they are staying in."),
            ],
            openingLocationId: "legacy-guest-room");

        var prologue = PrologueBuilder.Build(setup, Definitions());

        Assert.Equal("guest-room", prologue.LocationId);
        Assert.DoesNotContain(prologue.Cast, character => string.Equals(character.AgentId, BeckyAgent, StringComparison.Ordinal));
        Assert.Contains(prologue.Cast, character => string.Equals(character.AgentId, KenAgent, StringComparison.Ordinal));
    }

    [Fact]
    public void Prologue_OpeningThatNamesAPlaceId_UsesThatPlace()
    {
        // The editor stores the Drama place id: the same id start presence, activities and every location check use.
        // A setup authored that way must open there, not at the first principal's start (the garden here), and it must
        // not need a legacy id to resolve.
        var setup = Setup(
            presence:
            [
                new Presence(BeckyAgent, "garden"),
                new Presence(KenAgent, "guest-room"),
                new Presence(DeanAgent, "guest-room"),
            ],
            couples: [new CoupleDefinition(KenAgent, DeanAgent, new PresetOptions([new PresetOption("marriage.warm", 1m)]), null)],
            locations:
            [
                new LocationDefinition("garden", "Garden", "legacy-garden", 90m, [], "The garden."),
                new LocationDefinition("guest-room", "Guest room", "legacy-guest-room", 70m, [], "The room they are staying in."),
            ],
            openingLocationId: "guest-room");

        var prologue = PrologueBuilder.Build(setup, Definitions());

        Assert.Equal("guest-room", prologue.LocationId);
        Assert.Contains(prologue.Cast, character => string.Equals(character.AgentId, KenAgent, StringComparison.Ordinal));
        Assert.DoesNotContain(prologue.Cast, character => string.Equals(character.AgentId, BeckyAgent, StringComparison.Ordinal));
    }

    [Fact]
    public void Prologue_OpeningThatNamesALocationNoSetupLocationMaps_IsDramaConfiguration002()
    {
        var setup = Setup(openingLocationId: "legacy-missing");

        var exception = Assert.Throws<DramaConfigurationException>(() => PrologueBuilder.Build(setup, Definitions()));

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains("legacy-missing", exception.Message, StringComparison.Ordinal);
        Assert.Contains("legacyLocationId", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Prologue_WithoutAnOpening_IsDramaConfiguration002()
    {
        var setup = Setup(withOpening: false);

        var exception = Assert.Throws<DramaConfigurationException>(() => PrologueBuilder.Build(setup, Definitions()));

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains("opening", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Prologue_WithoutAPremise_IsDramaConfiguration002()
    {
        var setup = Setup(withPremise: false);

        var exception = Assert.Throws<DramaConfigurationException>(() => PrologueBuilder.Build(setup, Definitions()));

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains("premise", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Prologue_CastMemberWithoutACharacterDefinitionId_IsDramaConfiguration002()
    {
        var setup = Setup(cast:
        [
            Member(BeckyAgent, "Becky", "wife", principal: true, definitionId: ""),
            Member(KenAgent, "Ken", "husband", principal: true, "char.ken"),
            Member(DeanAgent, "Dean", "other", principal: true, "char.dean"),
        ]);

        var exception = Assert.Throws<DramaConfigurationException>(() => PrologueBuilder.Build(setup, Definitions()));

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains("Becky", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Prologue_CharacterDefinitionMissingFromTheCatalog_IsDramaConfiguration002()
    {
        var setup = Setup(cast:
        [
            Member(BeckyAgent, "Becky", "wife", principal: true, "char.missing"),
            Member(KenAgent, "Ken", "husband", principal: true, "char.ken"),
            Member(DeanAgent, "Dean", "other", principal: true, "char.dean"),
        ]);

        var exception = Assert.Throws<DramaConfigurationException>(() => PrologueBuilder.Build(setup, Definitions()));

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains("char.missing", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Prologue_WithoutACoupleForItsPrincipals_IsDramaConfiguration002()
    {
        var setup = Setup(couples: []);

        var exception = Assert.Throws<DramaConfigurationException>(() => PrologueBuilder.Build(setup, Definitions()));

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains("Becky", exception.Message, StringComparison.Ordinal);
        Assert.Contains("Ken", exception.Message, StringComparison.Ordinal);
        Assert.Contains("couple", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Prologue_PrincipalsThatShareNoStartLocation_IsDramaConfiguration002()
    {
        // The first principal starts alone: the other principals start elsewhere, so there is nobody to open with her.
        var setup = Setup(presence:
        [
            new Presence(BeckyAgent, "guest-room"),
            new Presence(KenAgent, "living-room"),
            new Presence(DeanAgent, "game-room"),
        ]);

        var exception = Assert.Throws<DramaConfigurationException>(() => PrologueBuilder.Build(setup, Definitions()));

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains("guest-room", exception.Message, StringComparison.Ordinal);
        Assert.Contains("Becky", exception.Message, StringComparison.Ordinal);
    }

    // -- Prologue aspects: declared shape, re-issue, and the safety diagnostic ------------------

    [Fact]
    public void Prologue_ForStep_ReplacesOnlyAspectClausesAndRetainsContractMetadata()
    {
        var oldAspect = new PrologueAspect("old", "Already established.");
        var missing = new PrologueAspect("missing", "Still to establish.");
        var contract = DramaVerifyFixtures.Contract(BeckyAgent) with
        {
            MustInclude = ["Keep this.", PrologueAspectProgress.Clause(oldAspect)],
        };
        var position = new PositionPlan(BeckyAgent, AgentControl.Engine, contract);
        var garments = new[] { new GarmentAssertion("garment-adjusted", BeckyAgent, "coat", "opened") };
        var frame = ActFrames.All[0];
        var staging = new StagingChoice("standing", "either", "standing together", "clothed", null);
        var original = new ContractSet([position], garments, frame, staging);

        var result = PrologueAspectProgress.ForStep(original, [missing]);

        Assert.Same(garments, result.Garments);
        Assert.Same(frame, result.Frame);
        Assert.Same(staging, result.Staging);
        var updatedPosition = Assert.Single(result.Positions);
        Assert.Equal(["Keep this.", PrologueAspectProgress.Clause(missing)], updatedPosition.Contract.MustInclude);
        Assert.Equal(position, updatedPosition with
        {
            Contract = updatedPosition.Contract with { MustInclude = contract.MustInclude },
        });
        Assert.Equal(["Keep this.", PrologueAspectProgress.Clause(oldAspect)], contract.MustInclude);
    }

    [Fact]
    public void Prologue_ForStep_PreservesEmptyGarmentsAndOptionalMetadata()
    {
        var emptyGarments = Array.Empty<GarmentAssertion>();
        var original = new ContractSet([], emptyGarments);

        var result = PrologueAspectProgress.ForStep(original, []);

        Assert.Same(emptyGarments, result.Garments);
        Assert.Null(result.Frame);
        Assert.Null(result.Staging);
        Assert.Empty(result.Positions);
    }

    [Fact]
    public void ContractGarments_RequireListButAcceptEmpty()
    {
        var emptyGarments = Array.Empty<GarmentAssertion>();
        Assert.Same(emptyGarments, DramaStepOrchestrator.RequireContractGarments(new ContractSet([], emptyGarments), 7));

        var error = Assert.Throws<DramaConfigurationException>(
            () => DramaStepOrchestrator.RequireContractGarments(new ContractSet([]), 7));

        Assert.Equal("DRAMA-CFG-003", error.Code);
        Assert.Contains("garment assertion list", error.Message, StringComparison.Ordinal);
        Assert.Contains("step 7", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Prologue_DeclaredAspects_EachBecomeAMustIncludeClause()
    {
        var aspects = new[]
        {
            new PrologueAspect("arrival", "The couple has just arrived at the party house."),
            new PrologueAspect("wants", "What each of them wants from the night."),
        };
        var setup = Setup(prologueAspects: aspects);

        var prologue = PrologueBuilder.Build(setup, Definitions());

        foreach (var aspect in aspects)
        {
            Assert.Contains(
                PrologueAspectProgress.Clause(aspect),
                prologue.Storylet.Payload.Contract.MustInclude,
                StringComparer.Ordinal);
        }
    }

    [Fact]
    public void Prologue_DuplicateAspectCode_IsDramaConfiguration002()
    {
        var setup = Setup(prologueAspects:
        [
            new PrologueAspect("arrival", "One description."),
            new PrologueAspect("arrival", "A contradictory description."),
        ]);

        var exception = Assert.Throws<DramaConfigurationException>(() => PrologueBuilder.Build(setup, Definitions()));

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains("arrival", exception.Message, StringComparison.Ordinal);
        Assert.Contains("unique", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Prologue_MissingAspectsAfterSixBeats_FailsWithTheNamedDiagnostic()
    {
        // No extraction answer reports an aspect, so every prologue beat leaves all four missing.
        var (harness, sessionId) = await StartAsync();

        for (var beat = 1; beat <= PrologueAspectProgress.MaxBeats; beat++)
        {
            var step = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(sessionId));
            Assert.Equal(DramaStepStatus.Committed, step.Status);
            Assert.Equal(DramaStepKind.Opening, step.Kind);
        }

        var exception = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(sessionId)));

        Assert.Equal("DRAMA-PRO-001", exception.Code);
        Assert.Contains("6 beat(s)", exception.Message, StringComparison.Ordinal);
        // B7 (2026-11-28): the scenario declares only the two aspects that carry the marriage. "arrival" and "situation" were
        // removed because four arrival clauses out-competed the one state-derived clause and the opening stayed a template
        // about bags and coats.
        Assert.DoesNotContain("'arrival'", exception.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("'situation'", exception.Message, StringComparison.Ordinal);
        Assert.Contains("'relationship'", exception.Message, StringComparison.Ordinal);
        Assert.Contains("'wants'", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Pack_CarriesTheRaisedPrologueTempo()
    {
        var path = Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "TempoBounds", PrologueBuilder.TempoId + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        var tempo = Assert.IsType<TempoBounds>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));

        Assert.Equal(TempoMode.Scene, tempo.Mode);
        // Raised with the prologue's own tempo (PrologueBuilder.Tempo, 750-1250); the old 550-800 pin was the pre-raise
        // value and is what the "raised" in this test's name refers to.
        Assert.Equal(750, tempo.WordTarget.Min);
        Assert.Equal(1250, tempo.WordTarget.Max);
    }

    [Fact]
    public async Task Prologue_PositionRenders_ContributeTheirOwnPrivateMaterial_AndTheReaderShowsItPerCharacter()
    {
        var prologueRenders = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            // One position's public is empty and the other's is a short structural line: the material that matters is in
            // the private channel, and it must survive even though the reader never sees the position's public.
            ["Becky"] = "<public></public><private>She is thinking about the promise.</private>",
            ["Ken"] = "<public>The room is quiet.</public><private>He notices the ring.</private>",
        };

        var (harness, sessionId) = await StartAsync(
            prologueRendersByCharacter: prologueRenders,
            extractionScript: FirstRunFixture.PrologueThenOrdinaryExtraction);

        var step = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(sessionId));
        Assert.Equal(DramaStepStatus.Committed, step.Status);

        var committed = Assert.Single(
            (await harness.Db.Journal.LoadCommittedStepsAsync(sessionId)).Where(candidate => candidate.StepIndex == 1));
        var prose = StepProse.Parse(committed.RendersJson!, "step 1");
        Assert.Equal(2, prose.Positions.Count);
        Assert.Contains(prose.Positions, position => position.Private == "She is thinking about the promise.");
        Assert.Contains(prose.Positions, position => position.Private == "He notices the ring.");

        // The reader shows the shared scene ONCE, then each character's private material under their own name.
        var head = await harness.Replayer.ReplayToAsync(sessionId, 1);
        var transcript = DramaTranscriptBuilder.Build([committed], head.State, DramaFixtures.Timeframe());
        var entries = transcript.Where(line => line.Entry is not null).Select(line => line.Entry!).ToList();

        Assert.Equal(TranscriptEntryKind.Narrative, entries[0].Kind);
        Assert.Contains(prose.Scene, entries[0].Segments[0].Text, StringComparison.Ordinal);

        var becky = Assert.Single(entries, entry => string.Equals(entry.ActorName, "Becky", StringComparison.Ordinal));
        Assert.Contains(
            becky.Segments,
            segment => segment.Style == TranscriptSegmentStyle.Private
                && segment.Text == "She is thinking about the promise.");
        var ken = Assert.Single(entries, entry => string.Equals(entry.ActorName, "Ken", StringComparison.Ordinal));
        Assert.Contains(
            ken.Segments,
            segment => segment.Style == TranscriptSegmentStyle.Private
                && segment.Text == "He notices the ring.");
    }

    [Fact]
    public async Task Prologue_LongSceneWithExchange_CommitsWhenPositionsRenderOnlyShortPrivate()
    {
        var prologueRenders = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Becky"] = "<public></public><private>She is thinking about the promise.</private>",
            ["Ken"] = "<public>The room is quiet.</public><private>He notices the ring.</private>",
        };

        var (harness, sessionId) = await StartAsync(
            prologueRendersByCharacter: prologueRenders,
            extractionScript: FirstRunFixture.PrologueThenOrdinaryExtraction,
            sceneRenderText: LongExchangeScene());

        var step = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(sessionId));
        Assert.Equal(DramaStepStatus.Committed, step.Status);

        var committed = Assert.Single(
            (await harness.Db.Journal.LoadCommittedStepsAsync(sessionId)).Where(candidate => candidate.StepIndex == 1));
        var prose = StepProse.Parse(committed.RendersJson!, "step 1");
        Assert.All(prose.Positions, position => Assert.False(string.IsNullOrWhiteSpace(position.Private)));
        Assert.Contains("Becky asks Ken", prose.Scene, StringComparison.Ordinal);
    }

    // -- Real pack plumbing ----------------------------------------------------------------

    private static async Task<(FirstRunHarness Harness, string SessionId)> StartAsync(
        string personaAgentId = KenAgent,
        IReadOnlyList<string>? extractionScript = null,
        IReadOnlyDictionary<string, string>? prologueRendersByCharacter = null,
        string? sceneRenderText = null,
        ICompletionClient? extractionCompletion = null)
    {
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");

        var db = await DramaTestDb.CreateAsync();
        var seeder = new DramaContentSeeder(
            db.Catalog, db.PackState, db.PersistenceOptions, NullLogger<DramaContentSeeder>.Instance);
        await seeder.SeedAsync(packDirectory);
        await PartySetupFixture.SeedPlacesAsync(db, ScenarioId);

        var scenario = new Scenario
        {
            Id = ScenarioId,
            Characters =
            [
                new Character { Id = BeckyAgent, Name = "Becky" },
                new Character { Id = DeanAgent, Name = "Dean" },
                new Character { Id = KenAgent, Name = "Ken", IsPersona = true },
            
                
                new Character { Id = "28d673b0-88ce-4932-a99e-65c5b4957412", Name = "Sam" },],
        };
        var options = await DramaSessionCreation.LoadOptionsAsync(db.Catalog, scenario);
        var settings = DramaSessionCreation.BuildSettings(
            options,
            options.TendencyInfluence.Value,
            options.CrossingPropensityScale.Value,
            options.IntensityFloor.Value,
            options.IntensityCeiling.Value,
            intensityPin: null,
            options.Tendencies,
            options.AgentControl,
            personaAgentId,
            arrangement: "none",
            GenesisMode.AutoAccept,
            autoPlay: false);

        var personaName = personaAgentId switch
        {
            null => "You",
            _ when string.Equals(personaAgentId, DeanAgent, StringComparison.Ordinal) => "Dean",
            _ => "Ken",
        };
        var sessions = new SessionService(db.PersistenceOptions, NullLogger<SessionService>.Instance);
        var created = await DramaSessionCreation.CreateAsync(
            sessions, db.Sessions, ScenarioId, "The Party", personaAgentId, personaName, settings, 1313);

        var harness = FirstRunFixture.BuildService(
            db,
            genesisProposal: PackSeedingTests.RealGenesisProposal,
            extractionJson: FirstRunFixture.ExtractionEmpty,
            extractionScript: extractionScript,
            prologueRendersByCharacter: prologueRendersByCharacter,
            sceneRenderText: sceneRenderText,
            extractionCompletion: extractionCompletion);

        await harness.Service.AutoAcceptGenesisAsync(created.SessionId);
        return (harness, created.SessionId);
    }

    /// <summary>The ONE shared scene prompt the render client sent for the prologue step.</summary>
    private static string ScenePromptOf(FirstRunHarness harness)
    {
        foreach (var request in harness.Completion.Requests)
        {
            if (request.System.StartsWith(DramaScenePromptBuilder.SceneTemplate, StringComparison.Ordinal))
            {
                return request.System + "\n" + request.User;
            }
        }

        throw new Xunit.Sdk.XunitException("no scene prompt was sent for the prologue step.");
    }

    /// <summary>Every shared scene prompt the render client sent, in send order (one per played step).</summary>
    private static IReadOnlyList<string> ScenePromptsOf(FirstRunHarness harness)
    {
        var prompts = new List<string>();
        foreach (var request in harness.Completion.Requests)
        {
            if (request.System.StartsWith(DramaScenePromptBuilder.SceneTemplate, StringComparison.Ordinal))
            {
                prompts.Add(request.System + "\n" + request.User);
            }
        }

        return prompts;
    }

    /// <summary>The accepted genesis seed of a session (the operator's preset selection lives there).</summary>
    private static async Task<GenesisSeed> LoadSeedAsync(FirstRunHarness harness, string sessionId)
    {
        var record = await harness.Db.Sessions.GetSeedAsync(sessionId);
        Assert.NotNull(record);
        return JsonSerializer.Deserialize<GenesisSeed>(record!.SeedJson, DramaJson.Options)!;
    }

    /// <summary>The <c>CharacterPreset</c> entries of the committed pack, keyed by entry id.</summary>
    private static IReadOnlyDictionary<string, ContentPackEntry> PackPresets()
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "CharacterPreset");
        var presets = new Dictionary<string, ContentPackEntry>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(directory, "*.md", SearchOption.TopDirectoryOnly))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            presets[entry.EntryId] = entry;
        }

        return presets;
    }

    /// <summary>The <c>CharacterDefinition</c> entries of the committed pack, keyed by entry id.</summary>
    private static IReadOnlyDictionary<string, CharacterDefinition> PackDefinitions()
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "CharacterDefinition");
        var definitions = new Dictionary<string, CharacterDefinition>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(directory, "*.md", SearchOption.TopDirectoryOnly))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            if (payload is CharacterDefinition definition)
            {
                definitions[entry.EntryId] = definition;
            }
        }

        return definitions;
    }

    /// <summary>
    /// A scene render long enough for the raised prologue band (550-800 ±15%) and containing a real exchange. The word
    /// band now belongs to the SCENE, not to each position's short private monologue.
    /// </summary>
    private static string LongExchangeScene()
    {
        var text = new System.Text.StringBuilder();
        text.Append(
            "Becky asks Ken whether the drive was as slow as it looked, and he answers that the lanes were full and "
            + "the guests are still arriving. ");

        while (text.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries).Length < 560)
        {
            text.Append(
                "They stand together at the window of the guest room, the bags open on the luggage rack, and the party "
                + "below is only a murmur through the floor. ");
            text.Append(
                "She says the evening has not started yet; he answers that they have time before anyone comes looking "
                + "for them. ");
        }

        return "<public>" + text.ToString().Trim() + "</public>";
    }

    /// <summary>A prologue extraction answer that reports the given aspect codes as established.</summary>
    private static string AspectExtraction(params string[] codes)
        => "{\"facts\":[" + string.Join(
            ",",
            codes.Select(code =>
                "{\"agentId\":\"" + BeckyAgent + "\",\"factTypeId\":\"prologue-aspect\",\"plannedCheckId\":null,"
                + "\"args\":{\"code\":\"" + code + "\"},\"channel\":\"Public\",\"confidence\":0.9,"
                + "\"evidenceSpan\":\"the room they are staying in\"}"))
            + "]}";

    /// <summary>The committed pack's <c>ScenarioSetup</c> for The Party, read through the real validator.</summary>
    private static ScenarioSetup PackSetup()
    {
        var path = Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "ScenarioSetup", ScenarioId + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<ScenarioSetup>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }

    /// <summary>The committed pack's <c>TimeframeProfile</c> for The Party, read through the real validator.</summary>
    private static TimeframeProfile PackTimeframe()
    {
        var path = Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "TimeframeProfile", "timeframe.the-party.md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<TimeframeProfile>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }

    // -- ScenarioSetup / CharacterDefinition fixtures ----------------------------------------

    private static ScenarioSetup Setup(
        bool withPremise = true,
        IReadOnlyList<CastMember>? cast = null,
        IReadOnlyList<Presence>? presence = null,
        IReadOnlyList<CoupleDefinition>? couples = null,
        IReadOnlyList<LocationDefinition>? locations = null,
        bool withOpening = true,
        string? openingLocationId = null,
        IReadOnlyList<PrologueAspect>? prologueAspects = null)
        => new(
            "timeframe.test",
            "style.test",
            cast ??
            [
                Member(BeckyAgent, "Becky", "wife", principal: true, "char.becky"),
                Member(KenAgent, "Ken", "husband", principal: true, "char.ken"),
                Member(DeanAgent, "Dean", "other", principal: true, "char.dean"),
            ],
            [],
            couples ?? [new CoupleDefinition(BeckyAgent, KenAgent, new PresetOptions([new PresetOption("marriage.warm", 1m)]), null)],
            "none",
            locations ??
            [
                new LocationDefinition("guest-room", "Guest room", "legacy-guest-room", 70m, [], "The room they are staying in."),
            ],
            presence ??
            [
                new Presence(BeckyAgent, "guest-room"),
                new Presence(KenAgent, "guest-room"),
                new Presence(DeanAgent, "game-room"),
            ],
            [],
            [],
            [],
            null,
            "A party in a house, on the night it begins.",
            withPremise
                ? new ScenarioPremise("A party, and a marriage in the middle of it.", "A house.", "One night.")
                : null,
            OpeningTitle: withOpening ? "Arrival" : null,
            OpeningText: withOpening
                ? "The couple has just arrived at the party house and is putting their things away in the guest room; the "
                    + "party has not started yet."
                : null,
            OpeningLocationId: openingLocationId,
            OpeningGuidanceText: withOpening
                ? "State the marriage as it currently is and keep the focus on the husband and wife."
                : null,
            PrologueAspects: prologueAspects);

    private static CastMember Member(string agentId, string name, string role, bool principal, string definitionId)
        => new(agentId, name, definitionId, role, CastControl.Engine, principal, []);

    private static IReadOnlyDictionary<string, CharacterDefinition> Definitions()
    {
        static CharacterDefinition Definition(string voice, string personality, string sexualSelf)
            => new(
                new CharacterIdentity(CharacterIdentitySource.ScenarioCharacter, null),
                new CharacterPresets(
                    new PresetOptions([new PresetOption(personality, 0.7m)]),
                    new PresetOptions([new PresetOption(sexualSelf, 0.5m)]),
                    null),
                null,
                [],
                [],
                voice,
                Description: null,
                PhysicalAttributes: null,
                BaseStats: null);

        return new SortedDictionary<string, CharacterDefinition>(StringComparer.Ordinal)
        {
            ["char.becky"] = Definition("Warm, careful.", "wife.devoted", "sexself.low-libido"),
            ["char.ken"] = Definition("Quiet, deliberate.", "husband.caring", "sexself.balanced"),
            ["char.dean"] = Definition("Easy, amused.", "om.charmer", "sexself.balanced"),
        };
    }
}
