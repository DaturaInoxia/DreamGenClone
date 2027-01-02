using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Components.Shared;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Infrastructure.RolePlay.Drama.Llm;
using DreamGenClone.Tests.RolePlay.Drama.Genesis;
using DreamGenClone.Tests.RolePlay.Drama.Llm;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.RolePlay.Drama.Journal;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;

namespace DreamGenClone.Tests.RolePlay.Drama.Orchestration;

/// <summary>
/// T-S2-39: the 13-stage step orchestrator over the temp-SQLite persistence pattern and a small in-memory catalog. Every
/// LLM role is the real Infrastructure client driven by a <see cref="ScriptedCompletionClient"/> (the
/// <c>DramaLlmDoubles</c> pattern), so the tests exercise rendering, verification, the reader close, and extraction as
/// the pipeline actually calls them.
/// </summary>
public sealed class DramaStepOrchestratorTests
{
    private const string SessionId = "session-1";
    private const string ScenarioId = "the-party";
    private const string RenderText = "<public>She holds his gaze across the table and says nothing at all.</public>";
    private const string CloseText = "The room holds its breath while the moment settles between them.";
    private const string VerifierPass = "{\"violations\":[]}";
    private const string ExtractionEmpty = "{\"facts\":[]}";

    [Theory]
    [InlineData(60, "party")]
    [InlineData(110, "late")]
    [InlineData(60, null)]
    public async Task SceneBrief_UsesScenarioEnvironmentAndRequiresIt(int clockMinute, string? expectedEnvironment)
    {
        var storylet = DramaFixtures.MakeStorylet("world.test", roles: [DramaFixtures.Role("wife")]);
        var store = BuildCatalog(1, [storylet]);
        var session = new DramaSessionRecord("session", ScenarioId, DramaSessionStatus.Ready, 1, "{}",
            "{}", 0, null, 0, null, DateTime.UtcNow, DateTime.UtcNow);
        var catalog = await new DramaStepCatalogBuilder(store).LoadAsync(session, DramaFixtures.Settings());
        var environments = expectedEnvironment is null ? [] : DramaFixtures.ExposureSetup().Environments;
        catalog = catalog with { Setup = catalog.Setup with { Environments = environments } };
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", "wife", location: "living-room"),
                DramaFixtures.Agent("dean", "other", location: "living-room"),
                DramaFixtures.Agent("ken", "husband", location: "kitchen"),
            ],
            dyads: [DramaFixtures.Dyad("becky", "dean")], clockMinute: clockMinute, stepIndex: 1);
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal) { ["wife"] = "becky" };

        SceneBrief Build() => DramaStepOrchestrator.BuildSceneBrief(
            catalog, state, DramaFixtures.View(state), sceneLocation: "living-room",
            bindings: bindings, storylet: storylet, eligibleStoryletIds: [],
            presence: AgentPresence.ForState(state, "living-room", []),
            granularity: DramaGranularity.Normal, rung: 1, stepIndex: 2, headStepIndex: 1,
            situation: new ActSituation(ActSituationKind.Brief, 2, true, 0), encounter: null);

        if (expectedEnvironment is null)
        {
            var error = Assert.Throws<DramaConfigurationException>(Build);
            Assert.Equal("DRAMA-CFG-002", error.Code);
            Assert.Contains("environment", error.Message, StringComparison.OrdinalIgnoreCase);
        }
        else
        {
            Assert.Equal(expectedEnvironment, Build().EnvironmentId);
        }
    }

    [Fact]
    public async Task BuildSceneBrief_OpenCommittedSceneWithoutEncounterContext_ThrowsCfg003()
    {
        var storylet = DramaFixtures.MakeStorylet("world.test", roles: [DramaFixtures.Role("wife")]);
        var store = BuildCatalog(1, [storylet]);
        var session = new DramaSessionRecord("session", ScenarioId, DramaSessionStatus.Ready, 1, "{}",
            "{}", 0, null, 0, null, DateTime.UtcNow, DateTime.UtcNow);
        var catalog = await new DramaStepCatalogBuilder(store).LoadAsync(session, DramaFixtures.Settings());
        var state = OpenPrivateEncounterHead(catalog.Setup);
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal) { ["wife"] = "becky" };

        var error = Assert.Throws<DramaConfigurationException>(() => DramaStepOrchestrator.BuildSceneBrief(
            catalog, state, DramaFixtures.View(state), sceneLocation: "living-room",
            bindings: bindings, storylet: storylet, eligibleStoryletIds: [],
            presence: AgentPresence.ForState(state, "living-room", []),
            granularity: DramaGranularity.Normal, rung: 1, stepIndex: 2, headStepIndex: 1,
            situation: new ActSituation(ActSituationKind.Private, 3, true, 67), encounter: null));

        Assert.Equal("DRAMA-CFG-003", error.Code);
        Assert.Contains("open SceneSelectionContext", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CatalogLoad_MissingWitnessResponseFactType_FailsAtLoad()
    {
        // D-621 R2-02: the required husbandWitness policy emits witness-response; a pinned catalog that omits the fact
        // type fails at load with the named fact-type diagnostic, not mid-step at commit.
        var storylet = DramaFixtures.MakeStorylet("world.test", roles: [DramaFixtures.Role("wife")]);
        var store = BuildCatalog(1, [storylet], includeWitnessResponse: false);
        var session = new DramaSessionRecord("session", ScenarioId, DramaSessionStatus.Ready, 1, "{}",
            "{}", 0, null, 0, null, DateTime.UtcNow, DateTime.UtcNow);

        var error = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => new DramaStepCatalogBuilder(store).LoadAsync(session, DramaFixtures.Settings()));

        Assert.Equal("DRAMA-CFG-001", error.Code);
        Assert.Contains("witness-response", error.Message, StringComparison.Ordinal);
        Assert.Contains("husbandWitness", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task LegacySceneBudget_V2WeightedActExhaustsBudgetTwoAfterOneBeat()
    {
        var storylet = DramaFixtures.MakeStorylet("act.weighted.test", roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)]);
        var store = BuildCatalog(1, [storylet]);
        var session = new DramaSessionRecord("session", ScenarioId, DramaSessionStatus.Ready, 1, "{}",
            "{}", 0, null, 0, null, DateTime.UtcNow, DateTime.UtcNow);
        var catalog = await new DramaStepCatalogBuilder(store).LoadAsync(session, DramaFixtures.Settings());
        var head = OpenPrivateEncounterHead(catalog.Setup);
        var id = EncounterId.ForOpening(1, 1);
        var frameFact = head.Facts.Single(fact => fact.FactTypeId == EncounterFrame.FactType);
        var budgetTwoFrame = EncounterFrame.FromFact(frameFact)! with { ActBudget = 2, FinishAllowed = true };
        var weightedAct = DramaFixtures.MakeFact(
            "act-weighted-1",
            SceneBoundary.IntimacyStepFactType,
            105,
            ("a", "becky"),
            ("b", "dean"),
            ("code", "3a"),
            (EncounterFrame.Args.Scene, 1m),
            (EncounterFrame.Args.Encounter, id.Value),
            (EncounterBudgetAccountant.BudgetCostArg, 2m)) with { StepIndex = 1 };
        var state = head with
        {
            Facts =
            [
                head.Facts.Single(fact => fact.FactTypeId == SceneBoundary.OpenFactType),
                EncounterFrame.ToFact(frameFact.FactId, budgetTwoFrame, 1m, StateCommitter.Provenance, 100, 1),
                weightedAct,
            ],
        };
        var scene = SceneSelectionContext.For(state.Facts, state.Agents.Values.ToList(), stepIndex: 2, DramaFixtures.PostEncounterPolicy());

        var budgeted = DramaStepOrchestrator.LegacySceneBudget(scene, state, catalog, []);

        Assert.NotNull(budgeted);
        Assert.Equal(2, budgeted!.ActBudget);
        Assert.Equal(2, budgeted.ActsLanded);
        Assert.True(budgeted.FinishPending);
    }

    [Fact]
    public async Task SpeechBandsFor_RequiresDurableEncounterId_AndSeparatesOpenerFromContinuation()
    {
        var storylet = DramaFixtures.MakeStorylet("act.speech.test", roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)]);
        var store = BuildCatalog(
            1,
            [storylet],
            engineSettings: BuildEngineSettings() with { Speech = new SpeechSettings(
                30m, 70m, 1, 2, -1, 2, 45m,
                FacadeConversationCeiling: 1, FacadeWhisperCeiling: 2, FacadeWhisperAmount: 2, FacadeNonSpokenIntensity: 2) });
        var session = new DramaSessionRecord("session", ScenarioId, DramaSessionStatus.Ready, 1, "{}",
            "{}", 0, null, 0, null, DateTime.UtcNow, DateTime.UtcNow);
        var catalog = await new DramaStepCatalogBuilder(store).LoadAsync(session, DramaFixtures.Settings());
        var state = OpenPrivateEncounterHead(catalog.Setup);
        var id = EncounterId.ForOpening(1, 1);
        var openIdentity = new EncounterIdentity(1, true, 1);
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            [DramaRoles.Wife] = "becky",
            [DramaRoles.Other] = "dean",
        };
        var rung = catalog.IntensityRungs.Single(item => item.Rung == 3).Payload;
        var pending = new[]
        {
            new SpeechMode(1, "becky", 5, 1, SpeechAdoration.Praise, SpeechHusbandReference.None, 0.2m, 0.2m, id),
        };
        var committedMode = new SpeechMode(1, "becky", 2, 1, SpeechAdoration.None, SpeechHusbandReference.None, 0.1m, 0.1m, id);
        var stateWithCommittedSpeech = state with
        {
            Facts =
            [
                .. state.Facts,
                SpeechMode.ToFact("speech-1", committedMode, StateCommitter.Provenance, 100, 1),
            ],
        };

        // Missing durable encounter id on an open v2 encounter fails fast (never resolves via scene number).
        var missingIdError = Assert.Throws<DramaConfigurationException>(() => DramaStepOrchestrator.SpeechBandsFor(
            catalog, stateWithCommittedSpeech, storylet.Payload, bindings, openIdentity, pending,
            new Dictionary<string, DramaStepOrchestrator.SpeechSessionPin>(StringComparer.Ordinal), rung, isFinish: false,
            encounterId: null, isOpening: false));
        Assert.Equal("DRAMA-CFG-003", missingIdError.Code);

        // Opener reads pendingModes (vocal baseline 4) rather than committed facts (vocal baseline 1).
        var openerBands = DramaStepOrchestrator.SpeechBandsFor(
            catalog, stateWithCommittedSpeech, storylet.Payload, bindings, openIdentity, pending,
            new Dictionary<string, DramaStepOrchestrator.SpeechSessionPin>(StringComparer.Ordinal), rung, isFinish: false,
            encounterId: id, isOpening: true);
        Assert.NotNull(openerBands);
        Assert.True(openerBands!.TryGetValue("becky", out var openerBeat));

        // Continuation reads committed SpeechMode.LatestFor(facts, id, agentId) (vocal baseline 1), ignoring pendingModes.
        var continuationBands = DramaStepOrchestrator.SpeechBandsFor(
            catalog, stateWithCommittedSpeech, storylet.Payload, bindings, openIdentity, pending,
            new Dictionary<string, DramaStepOrchestrator.SpeechSessionPin>(StringComparer.Ordinal), rung, isFinish: false,
            encounterId: id, isOpening: false);
        Assert.NotNull(continuationBands);
        Assert.True(continuationBands!.TryGetValue("becky", out var continuationBeat));
        Assert.NotEqual(openerBeat.Vocal, continuationBeat.Vocal);
    }

    // ---- D-568: the facade voice through the orchestrator --------------------------------------

    private static SpeechSettings FacadeSpeech() => new(
        ArousalLow: 30m, ArousalHigh: 70m, MidClimb: 1, HighClimb: 2, HesitantPull: -1, FinishClimb: 2, AdorationArousalFloor: 45m,
        FacadeConversationCeiling: 1, FacadeWhisperCeiling: 2, FacadeWhisperAmount: 2, FacadeNonSpokenIntensity: 2);

    private static EncounterFrame FacadeFrame(EncounterHusbandRole husbandRole = EncounterHusbandRole.Participant)
        => new(
            EncounterNumber: 1,
            SceneNumber: 1,
            SituationKind: ActSituationKind.Facade,
            DurationIntent: DurationIntentKind.Ordinary,
            PolicyId: "policy.test",
            ActBudget: 2,
            FinishAllowed: true,
            BudgetReason: "test",
            StartRungMode: StartRungMode.Any,
            LocationPolicy: EncounterLocationPolicy.CurrentOnly,
            RouteRequired: false,
            MayRouteToPrivate: false,
            PrivacyFloor: 0m,
            OpenSceneLocationId: "living-room",
            CurrentLocationId: "living-room",
            RouteDestinationId: null,
            RouteCompletedAtStep: null,
            Axes: new EncounterAxes(EncounterSetting.Public, EncounterExposure.Covered, husbandRole,
                EncounterTime.Brief, EncounterOrigin.Spontaneous, EncounterOtherManBand.One),
            MaterialContext: "the party",
            FinishPolicy: EncounterFinishPolicy.SingleFinishEnds,
            AllowPartialDepartureContinuation: false,
            Disposition: EncounterDisposition.Active);

    private static DramaSessionRecord SpeechSession() => new(
        "session", ScenarioId, DramaSessionStatus.Ready, 1, "{}", "{}", 0, null, 0, null,
        DateTime.UtcNow, DateTime.UtcNow);

    private static async Task<DramaStepCatalog> LoadFacadeCatalogAsync(StoryletEntry storylet)
    {
        var store = BuildCatalog(1, [storylet], engineSettings: BuildEngineSettings() with { Speech = FacadeSpeech() });
        return await new DramaStepCatalogBuilder(store).LoadAsync(SpeechSession(), DramaFixtures.Settings());
    }

    private static readonly Dictionary<string, DramaStepOrchestrator.SpeechSessionPin> NoSpeechPins =
        new(StringComparer.Ordinal);

    [Fact]
    public async Task PendingSpeechModes_OnAnOpeningFacade_FlagsExactlyTheEligibleBoundSpeakers()
    {
        // D-568 7A: the opening draw flags the wife, every bound other man and the participant husband — and the
        // eligibility reads the BINDING-SLOT role, never agent.Role: sam's cast role "other-man" is not a pool
        // role by name, but his binding slot "other2" is, so he is flagged.
        var storylet = DramaFixtures.MakeStorylet(
            "act.speech.facade", roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)]);
        var catalog = await LoadFacadeCatalogAsync(storylet);
        var state = DramaFixtures.State(agents:
        [
            DramaFixtures.Agent("becky", "wife", characterDefinitionId: "char.becky"),
            DramaFixtures.Agent("dean", "other", characterDefinitionId: "char.dean"),
            DramaFixtures.Agent("sam", "other-man", characterDefinitionId: "char.dean"),
            DramaFixtures.Agent("ken", "husband", control: AgentControl.Operator, characterDefinitionId: "char.ken"),
        ]);
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            [DramaRoles.Wife] = "becky",
            [DramaRoles.Other] = "dean",
            ["other2"] = "sam",
            [DramaRoles.Husband] = "ken",
        };

        var modes = DramaStepOrchestrator.PendingSpeechModes(
            catalog, state, bindings, seed: 42, NoSpeechPins, FacadeFrame(EncounterHusbandRole.Participant));

        Assert.NotNull(modes);
        Assert.Equal(4, modes!.Count);
        foreach (var mode in modes)
        {
            Assert.True(mode.FacadeVoice, $"agent '{mode.AgentId}' should be flagged on a covered facade opening.");
        }
    }

    [Fact]
    public async Task PendingSpeechModes_AnOutsiderHusbandIsNotFlagged_EveryoneElseIs()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "act.speech.facade", roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)]);
        var catalog = await LoadFacadeCatalogAsync(storylet);
        var state = DramaFixtures.State(agents:
        [
            DramaFixtures.Agent("becky", "wife", characterDefinitionId: "char.becky"),
            DramaFixtures.Agent("dean", "other", characterDefinitionId: "char.dean"),
            DramaFixtures.Agent("sam", "other-man", characterDefinitionId: "char.dean"),
            DramaFixtures.Agent("ken", "husband", control: AgentControl.Operator, characterDefinitionId: "char.ken"),
        ]);
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            [DramaRoles.Wife] = "becky",
            [DramaRoles.Other] = "dean",
            ["other2"] = "sam",
            [DramaRoles.Husband] = "ken",
        };

        var modes = DramaStepOrchestrator.PendingSpeechModes(
            catalog, state, bindings, seed: 42, NoSpeechPins,
            FacadeFrame(EncounterHusbandRole.Outsider));

        Assert.NotNull(modes);
        Assert.Equal(4, modes!.Count);
        foreach (var mode in modes)
        {
            var expected = mode.AgentId != "ken";
            Assert.Equal(expected, mode.FacadeVoice);
        }
    }

    [Fact]
    public async Task PendingJoinSpeechModes_TheJoinerGetsTheFlagOnUnchangedStreamOrder()
    {
        // D-568 7A: the joining man draws on the same named speech stream at his own indices (the joiner is the
        // only agent drawn), carries the frame's eligibility from his ADVANCE-SLOT role (other2), and the agents
        // that already hold a committed mode are not re-drawn.
        var storylet = DramaFixtures.MakeStorylet(
            "act.speech.facade", roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)]);
        var catalog = await LoadFacadeCatalogAsync(storylet);
        var id = EncounterId.ForOpening(1, 1);
        var beckyMode = new SpeechMode(1, "becky", 2, 1, SpeechAdoration.None, SpeechHusbandReference.None, 0.2m, 0.2m, id);
        var deanMode = new SpeechMode(1, "dean", 2, 1, SpeechAdoration.None, SpeechHusbandReference.None, 0.2m, 0.2m, id);
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", "wife", characterDefinitionId: "char.becky"),
                DramaFixtures.Agent("dean", "other", characterDefinitionId: "char.dean"),
                DramaFixtures.Agent("sam", "other", characterDefinitionId: "char.dean"),
            ],
            facts:
            [
                SpeechMode.ToFact("speech-becky", beckyMode, StateCommitter.Provenance, 100, 1),
                SpeechMode.ToFact("speech-dean", deanMode, StateCommitter.Provenance, 100, 1),
            ]);
        var advance = new AdvanceResponseDecision(
            storylet.Id, AdvanceResponse.Join, "becky", DramaRoles.Wife, "sam", "other2",
            AdvanceResponse.Accept, 0.8m, null, [], [], [], null);

        var modes = DramaStepOrchestrator.PendingJoinSpeechModes(
            catalog, state, id, sceneNumber: 1, advance, seed: 42, NoSpeechPins, FacadeFrame());

        Assert.NotNull(modes);
        var joiner = Assert.Single(modes!);
        Assert.Equal("sam", joiner.AgentId);
        Assert.True(joiner.FacadeVoice);
        Assert.Equal(1, joiner.SceneNumber);
        Assert.Equal(id, joiner.EncounterId);

        // The stream order is unchanged: the joiner alone draws, at indices 0 and 1 of the named speech stream.
        var streamSeed = RandomStreams.StreamSeed(42, DialoguePlanner.StreamName);
        Assert.Equal(RandomStreams.Uniform(RandomStreams.Draw(streamSeed, 0)), joiner.VocalDraw);
        Assert.Equal(RandomStreams.Uniform(RandomStreams.Draw(streamSeed, 1)), joiner.ExplicitDraw);
    }

    [Fact]
    public async Task SpeechBandsFor_TheLiveFacadeCoverHolds_ReleasesAndResumes()
    {
        // D-568 7B: a flagged mode's beat is the facade band only while the facade-scoped cover is in force;
        // leaving cover restores the ordinary climb, retaking the cover resumes the facade band.
        var storylet = DramaFixtures.MakeStorylet(
            "act.speech.facade", roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)]);
        var catalog = await LoadFacadeCatalogAsync(storylet);
        var id = EncounterId.ForOpening(1, 1);
        var openIdentity = new EncounterIdentity(1, true, 1);
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            [DramaRoles.Wife] = "becky",
            [DramaRoles.Other] = "dean",
        };
        var rung = catalog.IntensityRungs.Single(item => item.Rung == 3).Payload;
        var frame = FacadeFrame();
        DramaState WithCover(bool covered)
        {
            var facts = new List<Fact>
            {
                SpeechMode.ToFact("speech-becky", new SpeechMode(1, "becky", 2, 1, SpeechAdoration.None, SpeechHusbandReference.None, 0.2m, 0.2m, id, true), StateCommitter.Provenance, 100, 1),
                SpeechMode.ToFact("speech-dean", new SpeechMode(1, "dean", 2, 1, SpeechAdoration.None, SpeechHusbandReference.None, 0.2m, 0.2m, id, true), StateCommitter.Provenance, 100, 1),
            };
            if (covered)
            {
                facts.Add(new Fact(
                    "cover-1",
                    FacadeCover.CoverFactType,
                    new SortedDictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["a"] = "becky",
                        ["b"] = "dean",
                        ["kind"] = "sofa",
                        [FacadeCover.ScopeArg] = FacadeCover.FacadeScope,
                    },
                    "Engine",
                    FactChannels.Private,
                    Truth: true,
                    ClockMinute: 100,
                    StepIndex: 2,
                    IsMilestone: false,
                    PlannedCheckId: null,
                    EvidenceSpan: null));
            }

            return DramaFixtures.State(
                agents:
                [
                    DramaFixtures.Agent("becky", "wife", arousal: 90m, characterDefinitionId: "char.becky"),
                    DramaFixtures.Agent("dean", "other", arousal: 90m, characterDefinitionId: "char.dean"),
                ],
                facts: facts);
        }

        SpeechBeat? BeatOf(DramaState state, string agentId)
        {
            var bands = DramaStepOrchestrator.SpeechBandsFor(
                catalog, state, storylet.Payload, bindings, openIdentity, null, NoSpeechPins,
                rung, isFinish: false, id, isOpening: false, frame);
            Assert.NotNull(bands);
            return bands!.TryGetValue(agentId, out var beat) ? beat : null;
        }

        // Live cover: the flagged beat is the facade band — baseline held, whisper and non-spoken channels authored.
        var live = BeatOf(WithCover(covered: true), "becky");
        Assert.NotNull(live);
        Assert.True(live!.FacadeVoice);
        Assert.Equal(2, live.Vocal);
        Assert.Equal(2, live.Whisper);
        Assert.Equal(2, live.NonSpokenIntensity);

        // Released: the ordinary climb restores (arousal 90 is above arousalHigh, HighClimb 2 over the baseline 2).
        var released = BeatOf(WithCover(covered: false), "becky");
        Assert.NotNull(released);
        Assert.False(released!.FacadeVoice);
        Assert.Equal(4, released.Vocal);

        // Retaken: the facade band resumes with the same authored channels.
        var retaken = BeatOf(WithCover(covered: true), "dean");
        Assert.NotNull(retaken);
        Assert.True(retaken!.FacadeVoice);
        Assert.Equal(2, retaken.Vocal);
    }

    [Fact]
    public async Task ResolveRetryFrame_UsesTheFirstRenderFrame_NotTheCurrentFacts()
    {
        // D-568 7C: the retry reads the SAME journaled frame the first render read — the plan's frame on the
        // opening; only a plan without a frame falls to the frame the pre-step facts resolve.
        var storylet = DramaFixtures.MakeStorylet(
            "act.speech.facade", roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)]);
        var catalog = await LoadFacadeCatalogAsync(storylet);
        var head = OpenPrivateEncounterHead(catalog.Setup);
        var postEncounter = catalog.Engine.RequirePostEncounter();
        var facadeFrame = FacadeFrame();
        StepPlan Plan(EncounterFrame? frame) => new(
            "step-2", 2, 100, 120, storylet.Id, 1, "living-room", [],
            new SortedDictionary<string, string>(StringComparer.Ordinal), [], [],
            3, "tempo.steady", [], EncounterFrame: frame);

        var withPlanFrame = DramaStepOrchestrator.ResolveRetryFrame(Plan(facadeFrame), head, 2, postEncounter);
        Assert.Same(facadeFrame, withPlanFrame);

        var withoutPlanFrame = DramaStepOrchestrator.ResolveRetryFrame(Plan(null), head, 2, postEncounter);
        var factsFrame = SceneSelectionContext.For(head.Facts, head.Agents.Values.ToList(), 2, postEncounter)?.Frame;
        Assert.Equal(factsFrame, withoutPlanFrame);
    }

    [Fact]
    public async Task ResolveRetryFrame_NeverInventsAFrame_WhenThePlanHasNoneAndTheFactsResolveNone()
    {
        // A plan without a journaled frame reads the frame the pre-step facts resolve — and when the facts resolve
        // nothing (an undecorated head carries no frame on its selection context), the retry stays null: no default,
        // no re-resolution. A flagged mode that then needs its frame fails by name in FacadeVoice.Active.
        var storylet = DramaFixtures.MakeStorylet(
            "act.speech.facade", roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)]);
        var catalog = await LoadFacadeCatalogAsync(storylet);
        var head = OpenPrivateEncounterHead(catalog.Setup);
        var postEncounter = catalog.Engine.RequirePostEncounter();
        StepPlan Plan(EncounterFrame? frame) => new(
            "step-2", 2, 100, 120, storylet.Id, 1, "living-room", [],
            new SortedDictionary<string, string>(StringComparer.Ordinal), [], [],
            3, "tempo.steady", [], EncounterFrame: frame);

        var withoutPlanFrame = DramaStepOrchestrator.ResolveRetryFrame(Plan(null), head, 2, postEncounter);
        var factsFrame = SceneSelectionContext.For(head.Facts, head.Agents.Values.ToList(), 2, postEncounter)?.Frame;
        Assert.Null(factsFrame);
        Assert.Null(withoutPlanFrame);
    }

    [Fact]
    public void ClaimModeReadings_RequiresTheWifeBinding()
    {
        var state = DramaFixtures.State(agents: [AgentWithDimensions("becky", "wife", ClaimDimensions())]);
        var error = InvokeConfigurationFailure(
            "ClaimModeReadings",
            state,
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            null);

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains(DramaRoles.Wife, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ClaimModeReadings_RequiresTheBoundWifeInSeededState()
    {
        var state = DramaFixtures.State(agents: []);
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            [DramaRoles.Wife] = "becky",
        };

        var error = InvokeConfigurationFailure("ClaimModeReadings", state, bindings, null);

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("becky", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("disposition.conscience")]
    [InlineData("disposition.boundaryFirmness")]
    [InlineData("disposition.attachment")]
    [InlineData("disposition.receptivity")]
    [InlineData("disposition.exhibitionism")]
    [InlineData("sex.libido")]
    public void ClaimModeReadings_MissingWifeDimension_FailsExplicitly(string dimension)
    {
        var dimensions = ClaimDimensions();
        dimensions.Remove(dimension);
        var state = DramaFixtures.State(agents: [AgentWithDimensions("becky", "wife", dimensions)]);
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            [DramaRoles.Wife] = "becky",
        };

        var error = InvokeConfigurationFailure("ClaimModeReadings", state, bindings, null);

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("becky", error.Message, StringComparison.Ordinal);
        Assert.Contains(dimension, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ClaimModeReadings_PreservesConfiguredZeroWithoutRequiringAbsentHusband()
    {
        var dimensions = ClaimDimensions();
        dimensions["disposition.conscience"] = 0m;
        dimensions["disposition.boundaryFirmness"] = 0m;
        var state = DramaFixtures.State(agents: [AgentWithDimensions("becky", "wife", dimensions)]);
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            [DramaRoles.Wife] = "becky",
        };

        var input = Assert.IsType<ClaimModeInput>(InvokePrivate("ClaimModeReadings", state, bindings, null));

        Assert.Equal(0m, input.Conscience);
        Assert.Equal(0m, input.BoundaryFirmness);
        Assert.Equal(35m, input.Attachment);
        Assert.Equal(45m, input.Receptivity);
        Assert.Equal(55m, input.Exhibitionism);
        Assert.Equal(65m, input.Libido);
    }

    [Theory]
    [InlineData("wife", "disposition.exhibitionism")]
    [InlineData("wife", "affect.thrill")]
    [InlineData("wife", "affect.arousal")]
    [InlineData("wife", "disposition.standards")]
    [InlineData("husband", "disposition.compersion")]
    [InlineData("husband", "disposition.humiliation")]
    public void SituationEffectsFor_MissingRequiredDimension_FailsExplicitly(string role, string dimension)
    {
        var wifeDimensions = SituationDimensions();
        var husbandDimensions = SituationDimensions();
        var targetDimensions = role == "wife" ? wifeDimensions : husbandDimensions;
        targetDimensions.Remove(dimension);
        var agents = role == "wife"
            ? new[] { AgentWithDimensions("becky", "wife", wifeDimensions) }
            : new[]
            {
                AgentWithDimensions("becky", "wife", wifeDimensions),
                AgentWithDimensions("ken", "husband", husbandDimensions),
            };

        var error = InvokeConfigurationFailure("SituationEffectsFor", agents, Array.Empty<Fact>());

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains(dimension, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void SituationEffectsFor_UsesSeededValuesAndAllowsAbsentHusband()
    {
        var wife = AgentWithDimensions("becky", "wife", SituationDimensions());
        var noHusbandEffects = Assert.IsAssignableFrom<IReadOnlyList<string>>(
            InvokePrivate("SituationEffectsFor", new[] { wife }, Array.Empty<Fact>()));
        Assert.Empty(noHusbandEffects);

        var excitedWifeDimensions = SituationDimensions();
        excitedWifeDimensions["disposition.exhibitionism"] = 40m;
        excitedWifeDimensions["affect.thrill"] = 55m;
        excitedWifeDimensions["affect.arousal"] = 60m;
        excitedWifeDimensions["disposition.standards"] = 40m;
        var husbandDimensions = SituationDimensions();
        husbandDimensions["disposition.compersion"] = 60m;
        husbandDimensions["disposition.humiliation"] = 20m;
        var landed = DramaFixtures.MakeFact("landed", "intimacy-step");
        var effects = Assert.IsAssignableFrom<IReadOnlyList<string>>(
            InvokePrivate(
                "SituationEffectsFor",
                new[]
                {
                    AgentWithDimensions("becky", "wife", excitedWifeDimensions),
                    AgentWithDimensions("ken", "husband", husbandDimensions),
                },
                new[] { landed }));

        Assert.Contains("fact('modifier-live', {family: 'exhibitionism'}, channel: 'Private')", effects);
        Assert.Contains("fact('modifier-live', {family: 'stag'}, channel: 'Private')", effects);
        Assert.Contains("fact('mode', {name: 'wife-reawakening'}, channel: 'Private')", effects);
    }

    [Fact]
    public async Task PlayStep_SituationFactsUseTheSeededDimensions()
    {
        var storylet = DramaStepHarness.SmallTalk();
        var wife = WithDimensions(
            DramaFixtures.Agent("becky", "wife", characterDefinitionId: "char.becky"),
            ("disposition.exhibitionism", 40m),
            ("affect.thrill", 55m),
            ("affect.arousal", 60m),
            ("disposition.standards", 40m));
        var husband = WithDimensions(
            DramaFixtures.Agent("ken", "husband", characterDefinitionId: "char.ken"),
            ("disposition.compersion", 60m),
            ("disposition.humiliation", 20m));
        var head = DramaFixtures.State(
            agents:
            [
                wife,
                DramaFixtures.Agent("dean", "other", characterDefinitionId: "char.dean"),
                husband,
            ],
            dyads: [DramaFixtures.Dyad("becky", "dean")],
            clockMinute: 0,
            stepIndex: 1);
        var factTypes = new[]
        {
            TextFactType("modifier-live", "family", FactCategory.Texture),
        };

        await using var harness = await DramaStepHarness.CreateWithStateAndFactTypesAsync(
            maxRepairs: 0,
            [storylet],
            factTypes,
            head,
            RenderText,
            VerifierPass,
            ExtractionEmpty,
            CloseText);

        var result = await harness.Orchestrator.PlayStepAsync(new DramaStepRequest(
            DramaStepHarness.SessionId,
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            storylet.Id));

        Assert.Equal(DramaStepStatus.Committed, result.Status);
        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));
        Assert.Contains("exhibitionism", step.FactsJson, StringComparison.Ordinal);
        Assert.Contains("stag", step.FactsJson, StringComparison.Ordinal);
    }

    [Fact]
    public void WatcherPositions_UseSessionControlsWhenCastControlsConflict()
    {
        CastMember[] cast =
        [
            new("open", "Open", "char.open", "husband", CastControl.Engine, true, []),
            new("hidden", "Hidden", "char.hidden", "husband", CastControl.OperatorChoice, true, []),
        ];
        var settings = GenesisTestData.Settings();
        settings.AgentControl["open"] = AgentControl.Operator;
        settings.AgentControl["hidden"] = AgentControl.Engine;
        var resolve = typeof(DramaStepOrchestrator).GetMethod(
            "ResolveWatcherPositions", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!;

        (string? Open, AgentControl? OpenControl, string? Hidden, AgentControl? HiddenControl) Resolve(string? open, string? hidden)
            => ((string?, AgentControl?, string?, AgentControl?))resolve.Invoke(null, [cast, settings, open, hidden])!;

        Assert.Equal((null, null, null, null), Resolve(null, null));
        Assert.Equal(("open", AgentControl.Operator, null, null), Resolve("open", null));
        Assert.Equal((null, null, "hidden", AgentControl.Engine), Resolve(null, "hidden"));
        Assert.Equal(("open", AgentControl.Operator, "hidden", AgentControl.Engine), Resolve("open", "hidden"));
        Assert.Equal((null, null, "hidden", AgentControl.Engine), Resolve("hidden", "hidden"));
        Assert.Equal((null, null, null, null), Resolve("open", "open"));
        Assert.Equal((null, null, null, null), Resolve(null, "open"));
    }

    [Theory]
    [InlineData("missing", null)]
    [InlineData(null, "missing")]
    [InlineData("open", "missing")]
    public void WatcherPositions_MissingCast_FailsExplicitly(string? open, string? hidden)
    {
        CastMember[] cast = [new("open", "Open", "char.open", "husband", CastControl.Engine, true, [])];
        var settings = GenesisTestData.Settings();
        settings.AgentControl["open"] = AgentControl.Engine;
        settings.AgentControl["missing"] = AgentControl.Engine;
        var resolve = typeof(DramaStepOrchestrator).GetMethod(
            "ResolveWatcherPositions", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!;
        var thrown = Assert.Throws<System.Reflection.TargetInvocationException>(() => resolve.Invoke(null, [cast, settings, open, hidden]));
        var error = Assert.IsType<DramaConfigurationException>(thrown.InnerException);
        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("missing", error.Message);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(false, true)]
    public void WatcherPositions_MissingOrInvalidSessionControl_FailsExplicitly(bool hidden, bool invalid)
    {
        CastMember[] cast = [new("ken", "Ken", "char.ken", "husband", CastControl.Engine, true, [])];
        var settings = GenesisTestData.Settings();
        settings.AgentControl.Remove("ken");
        if (invalid)
            settings.AgentControl["ken"] = (AgentControl)123;
        var resolve = typeof(DramaStepOrchestrator).GetMethod(
            "ResolveWatcherPositions", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!;
        var thrown = Assert.Throws<System.Reflection.TargetInvocationException>(
            () => resolve.Invoke(null, [cast, settings, hidden ? null : "ken", hidden ? "ken" : null]));
        var error = Assert.IsType<DramaConfigurationException>(thrown.InnerException);
        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("ken", error.Message);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WatcherPositions_MissingSessionControlMap_FailsExplicitly(bool hidden)
    {
        CastMember[] cast = [new("ken", "Ken", "char.ken", "husband", CastControl.Engine, true, [])];
        var settings = GenesisTestData.Settings() with { AgentControl = null! };
        var resolve = typeof(DramaStepOrchestrator).GetMethod(
            "ResolveWatcherPositions", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!;
        var thrown = Assert.Throws<System.Reflection.TargetInvocationException>(
            () => resolve.Invoke(null, [cast, settings, hidden ? null : "ken", hidden ? "ken" : null]));
        var error = Assert.IsType<DramaConfigurationException>(thrown.InnerException);
        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("ken", error.Message);
    }

    [Theory]
    [InlineData("unknown")]
    [InlineData(null)]
    public void InvalidSerializedSessionControl_FailsWithConfigurationDiagnostic(string? value)
    {
        var settings = JsonSerializer.SerializeToNode(GenesisTestData.Settings(), DramaJson.Options)!;
        settings["agentControl"]!["ken"] = value;
        var session = new DramaSessionRecord("session", "scenario", DramaSessionStatus.Ready, 1, "{}",
            settings.ToJsonString(), 0, null, 0, null, DateTime.UtcNow, DateTime.UtcNow);
        var parse = typeof(DramaStepOrchestrator).GetMethod(
            "ParseSettings", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!;
        var thrown = Assert.Throws<System.Reflection.TargetInvocationException>(() => parse.Invoke(null, [session]));
        var error = Assert.IsType<DramaConfigurationException>(thrown.InnerException);
        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("agentControl", error.Message);
        Assert.Contains("ken", error.Message);
    }

    [Theory]
    [InlineData("ReadPlanSituationKind", "PlanJson")]
    [InlineData("PlanEncounterNumber", "PlanJson")]
    [InlineData("WatcherAgentIdsFromPlan", "PlanJson")]
    [InlineData("PlanWatchesAsPov", "PlanJson")]
    [InlineData("ActInProgressWhat", "FactsJson")]
    public void CorruptJournalJson_ReportsColumnAndStep(string method, string column)
    {
        var target = typeof(DramaStepOrchestrator).GetMethod(
            method, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!;
        object?[] args = method == "PlanWatchesAsPov"
            ? ["{", "husband", 17, null]
            : ["{", 17];
        var thrown = Assert.Throws<System.Reflection.TargetInvocationException>(() => target.Invoke(null, args));
        var error = Assert.IsType<DramaConfigurationException>(thrown.InnerException);
        Assert.Equal("DRAMA-JRN-001", error.Code);
        Assert.Contains("17", error.Message);
        Assert.Contains(column, error.Message);
    }

    [Fact]
    public void CorruptPreviousScenePlan_ReportsColumnAndStep()
    {
        var target = typeof(DramaStepOrchestrator).GetMethod(
            "PreviousCommittedSceneLocation",
            System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!;
        var row = new DramaStepRecord(
            "step", "session", 18, 1, DramaStepStatus.Committed, DramaStepKind.Moment, null, "{}",
            "{", null, null, "[]", null, null, null, null, null, null, null, null, null, null, DateTime.UtcNow);
        var thrown = Assert.Throws<System.Reflection.TargetInvocationException>(
            () => target.Invoke(null, [new[] { row }]));
        var error = Assert.IsType<DramaConfigurationException>(thrown.InnerException);
        Assert.Equal("DRAMA-JRN-001", error.Code);
        Assert.Contains("18", error.Message);
        Assert.Contains("PlanJson", error.Message);
    }

    [Fact]
    public async Task PlayStep_EqualSalienceTie_IsDrawnByTheWeightedSelectorAndReplayable()
    {
        await using var harness = await Harness.CreateAsync(
            maxRepairs: 0,
            [SmallTalk(), DramaStepHarness.AltSmallTalk()],
            RenderText,
            VerifierPass,
            ExtractionEmpty,
            CloseText);

        var result = await harness.Orchestrator.PlayStepAsync(SessionId);
        Assert.Equal(DramaStepStatus.Committed, result.Status);

        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(SessionId));
        Assert.Contains("\"purpose\":\"select\"", step.DrawsJson, StringComparison.Ordinal);
        Assert.NotNull(step.PlanJson);

        var plan = JsonSerializer.Deserialize<StepPlan>(step.PlanJson!, DramaJson.Options);
        Assert.NotNull(plan);
        Assert.Contains(plan!.StoryletId, new[] { "party.smalltalk", "party.smalltalk.alt" }, StringComparer.Ordinal);

        var eligibility = JsonSerializer.Deserialize<EligibilityReport>(step.EligibilityJson!, DramaJson.Options);
        Assert.Equal(plan.StoryletId, eligibility!.Drawn);

        var replay = await new DramaReplayer(harness.Db.Journal).ReplayToAsync(SessionId, step.StepIndex);
        Assert.Equal(step.StateHashAfter, replay.StateHash);
    }

    /// <summary>
    /// 2026-12-11 (session 9ca16636): two circuits - or a double-clicked Auto-Play - called PlayStepAsync on the same
    /// session, both read the same head, both planned the same step index, and the second insert hit
    /// <c>UNIQUE constraint failed: DramaSteps.SessionId, DramaSteps.StepIndex</c>, which escaped the component and
    /// killed the Blazor circuit ("An unhandled error has occurred. Reload"). The per-session step gate serializes the
    /// calls: the second waits, reads the advanced head, and plays the NEXT step - two committed steps, no duplicate.
    /// </summary>
    [Fact]
    public async Task TwoConcurrentPlaySteps_AreSerialized_AndDoNotDuplicateTheStep()
    {
        await using var harness = await Harness.CreateAsync(
            maxRepairs: 0,
            [SmallTalk(), DramaStepHarness.AltSmallTalk()],
            // The scripted client replays one answer per role call; the second step needs its own four.
            RenderText,
            VerifierPass,
            ExtractionEmpty,
            CloseText,
            RenderText,
            VerifierPass,
            ExtractionEmpty,
            CloseText);

        var first = harness.Orchestrator.PlayStepAsync(SessionId);
        var second = harness.Orchestrator.PlayStepAsync(SessionId);
        var results = await Task.WhenAll(first, second);

        Assert.All(results, result => Assert.Equal(DramaStepStatus.Committed, result.Status));
        var steps = (await harness.Db.Journal.LoadCommittedStepsAsync(SessionId))
            .OrderBy(step => step.StepIndex)
            .ToList();
        Assert.Equal(2, steps.Count);
        // Two DISTINCT consecutive steps, never the same index twice (the harness's prologue is the step before these).
        Assert.Equal(steps[0].StepIndex + 1, steps[1].StepIndex);
    }

    /// <summary>
    /// A non-encounter social beat allocates neither a legacy encounter ordinal nor a durable v2 encounter id.
    /// </summary>
    [Fact]
    public async Task PlayStep_WithoutAnEncounter_DoesNotAllocateEncounterIdentity()
    {
        await using var harness = await Harness.CreateAsync(
            maxRepairs: 0,
            [SmallTalk()],
            RenderText,
            VerifierPass,
            ExtractionEmpty,
            CloseText);

        var result = await harness.Orchestrator.PlayStepAsync(SessionId);
        Assert.Equal(DramaStepStatus.Committed, result.Status);

        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(SessionId));
        var plan = JsonSerializer.Deserialize<StepPlan>(step.PlanJson!, DramaJson.Options);
        Assert.NotNull(plan);
        Assert.Null(plan!.Encounter);
        Assert.Null(plan.EncounterId);
    }

    [Fact]
    public async Task PlayStep_PreEncounterPrivateRelocation_CommitsMovementWithoutEncounterRoute()
    {
        var relocation = DramaFixtures.MakeStorylet(
            "brief.slip-away.hungry",
            roles:
            [
                DramaFixtures.Role("wife", order: 0),
                DramaFixtures.Role("other-man", order: 1),
            ],
            tags: ["agenda:socialize", "content:relocation"],
            interest: "30",
            relocation: StoryletRelocations.Private);

        await using var harness = await Harness.CreateAsync(
            maxRepairs: 0,
            [relocation],
            RenderText,
            RenderText,
            VerifierPass,
            ExtractionEmpty,
            CloseText);

        var result = await harness.Orchestrator.PlayStepAsync(new DramaStepRequest(
            SessionId,
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            relocation.Id));

        Assert.Equal(DramaStepStatus.Committed, result.Status);
        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(SessionId));
        var plan = JsonSerializer.Deserialize<StepPlan>(step.PlanJson!, DramaJson.Options);
        Assert.NotNull(plan);
        Assert.Null(plan!.EncounterId);
        Assert.Null(plan.RouteRelocation);
        Assert.False(plan.RouteApplied);
        Assert.False(plan.Brief?.SceneOpens == true);

        var snapshot = await harness.Db.Journal.LoadLatestSnapshotAsync(SessionId);
        Assert.NotNull(snapshot);
        var state = JsonSerializer.Deserialize<DramaState>(snapshot!.StateJson, DramaJson.Options);
        Assert.NotNull(state);
        Assert.Equal("kitchen", state!.Agents["becky"].LocationId);
        Assert.Equal("kitchen", state.Agents["dean"].LocationId);
        Assert.DoesNotContain(step.FactsJson!, "\"scene-open\"", StringComparison.Ordinal);
        Assert.DoesNotContain(step.FactsJson!, "\"encounter-frame\"", StringComparison.Ordinal);
    }

    [Fact]
    public async Task PlayStep_OpenEncounterPrivateRoomRoute_PersistsSuccessorFrameWithDurableIdentity()
    {
        var route = DramaFixtures.MakeStorylet(
            "world.commit.a-private-room",
            initiatorRole: null,
            world: true,
            roles:
            [
                DramaFixtures.Role("wife", order: 0),
                DramaFixtures.Role("other", order: 1),
            ],
            tags: ["content:route", "content:world", "content:relocation"],
            interest: "30",
            relocation: "private-room");
        var baselineSetup = BuildScenarioSetup(route.Id);
        var setup = baselineSetup with
        {
            Cast = baselineSetup.Cast
                .Select(member => member.AgentId == "dean" ? member with { Role = DramaRoles.Other } : member)
                .ToArray(),
            Locations = baselineSetup.Locations
                .Select(location => location.Id == "kitchen" ? location with { OwnerRole = "other" } : location)
                .ToArray(),
        };
        var head = OpenPrivateEncounterHead(setup);

        await using var harness = await Harness.CreateWithInitialStateAsync(
            maxRepairs: 0,
            [route],
            head,
            setup,
            BuildEngineSettings() with
            {
                Speech = new SpeechSettings(
                    30m, 70m, 1, 2, -1, 2, 45m,
                    FacadeConversationCeiling: 1, FacadeWhisperCeiling: 2, FacadeWhisperAmount: 2, FacadeNonSpokenIntensity: 2),
            },
            RenderText,
            RenderText,
            VerifierPass,
            ExtractionEmpty,
            CloseText);

        var result = await harness.Orchestrator.PlayStepAsync(new DramaStepRequest(
            SessionId,
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            route.Id));

        Assert.True(result.Status == DramaStepStatus.Committed, result.FailureMessage);
        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(SessionId));
        using var planDocument = JsonDocument.Parse(step.PlanJson!);
        var plan = planDocument.RootElement;
        var encounterId = EncounterId.ForOpening(1, 1);
        Assert.Equal(encounterId.Value, plan.GetProperty("encounterId").GetProperty("value").GetString());
        Assert.Equal("private-room", plan.GetProperty("routeRelocation").GetString());
        Assert.True(plan.GetProperty("routeApplied").GetBoolean());
        var brief = plan.GetProperty("brief");
        Assert.False(brief.GetProperty("sceneOpens").GetBoolean());
        Assert.True(brief.GetProperty("sceneOpen").GetBoolean());

        var snapshot = await harness.Db.Journal.LoadLatestSnapshotAsync(SessionId);
        Assert.NotNull(snapshot);
        var state = JsonSerializer.Deserialize<DramaState>(snapshot!.StateJson, DramaJson.Options);
        Assert.NotNull(state);
        var persistedState = state!.NormaliseFactArgs();
        Assert.Equal("kitchen", persistedState.Agents["becky"].LocationId);
        Assert.Equal("kitchen", persistedState.Agents["dean"].LocationId);
        var encounterFrames = persistedState.Facts
            .Where(fact => fact.FactTypeId == EncounterFrame.FactType
                && fact.Args.TryGetValue(EncounterFrame.Args.Encounter, out var value)
                && string.Equals(value as string, encounterId.Value, StringComparison.Ordinal))
            .OrderBy(fact => fact.StepIndex)
            .ToList();
        Assert.Equal(2, encounterFrames.Count);
        var successor = EncounterFrame.FromFact(encounterFrames[^1])!;
        Assert.Equal(encounterId, successor.EncounterId);
        Assert.Equal("living-room", successor.OpenSceneLocationId);
        Assert.Equal("kitchen", successor.CurrentLocationId);
        Assert.Equal("kitchen", successor.RouteDestinationId);
        Assert.Equal(2, successor.RouteCompletedAtStep);
        Assert.Equal(1, successor.MaterialChangeSeq);
    }

    [Fact]
    public async Task ProseFirst_OffRoomNotTogetherPosition_CommitsWithPresentNarrationOnly_AndWithholdsSceneSoFar()
    {
        // D-641 (session c477a2ba step 8): under Verifier policy (prose-first), a not-together storylet staged in the
        // husband's room (kitchen) that also binds an off-room rendering position (wife in living-room) must NOT throw
        // DRAMA-CFG-002. Only present participants (ken) enter SceneNarrationContext / STATE IN WORDS, and off-room
        // becky renders from her actual room (living-room) without receiving SCENE SO FAR from kitchen.
        var storylet = DramaFixtures.MakeStorylet(
            "husband.hears-something.pinned",
            initiatorRole: "husband",
            intentionPredicate: "true",
            intentionStrength: "20",
            roles:
            [
                DramaFixtures.Role("husband", renders: true, order: 0),
                DramaFixtures.Role("wife", renders: true, order: 1),
            ],
            preconditions: "present(husband) and not together(husband, wife)",
            tags: ["agenda:watchful"],
            interest: "20");

        var setup = BuildScenarioSetup(storylet.Id) with
        {
            Cast =
            [
                new CastMember("becky", "becky", "char.becky", "wife", CastControl.Engine, true, []),
                new CastMember("dean", "dean", "char.dean", "other", CastControl.Engine, true, []),
                new CastMember("ken", "ken", "char.ken", "husband", CastControl.Engine, true, []),
            ],
        };
        var head = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", "wife", location: "kitchen", control: AgentControl.Engine, characterDefinitionId: "char.becky"),
                DramaFixtures.Agent("dean", "other", location: "kitchen", control: AgentControl.Engine, characterDefinitionId: "char.dean"),
                DramaFixtures.Agent("ken", "husband", location: "living-room", control: AgentControl.Engine, characterDefinitionId: "char.ken"),
            ],
            dyads: [DramaFixtures.Dyad("becky", "dean")],
            clockMinute: 114,
            stepIndex: 1);
        var settings = DramaFixtures.Settings() with
        {
            AgentControl = new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
            {
                ["becky"] = AgentControl.Engine,
                ["dean"] = AgentControl.Engine,
                ["ken"] = AgentControl.Engine,
            },
        };
        var proseFirstPolicy = BuildVerifierPolicy(maxRepairs: 1) with
        {
            ProseFirst = new ProseFirstSettings(true, true, new ProseFirstNarrationSettings(true)),
        };

        await using var harness = await Harness.CreateWithProseFirstAsync(
            maxRepairs: 1,
            [storylet],
            head,
            setup,
            BuildEngineSettings(),
            settings,
            proseFirstPolicy,
            "<public>Ken listens from the living room.</public><private>He wonders what made her laugh like that.</private>",
            "<public>She keeps her voice low beside Dean.</public><private>She leans against the counter beside Dean.</private>",
            VerifierPass,
            ExtractionEmpty,
            CloseText);

        var result = await harness.Orchestrator.PlayStepAsync(new DramaStepRequest(
            SessionId,
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            storylet.Id));

        Assert.True(result.Status == DramaStepStatus.Committed, result.FailureMessage);
        Assert.True(harness.Completion.Requests.Count >= 3);

        var scenePrompt = harness.Completion.Requests[0].User;
        Assert.Contains("NARRATION AUTHORITY", scenePrompt, StringComparison.Ordinal);
        Assert.Contains("ken:", scenePrompt, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("becky:", scenePrompt.Split("NARRATION AUTHORITY", StringSplitOptions.None)[1], StringComparison.OrdinalIgnoreCase);

        var beckyPrompt = harness.Completion.Requests[2].User;
        Assert.Contains("Kitchen", beckyPrompt, StringComparison.Ordinal);
        Assert.DoesNotContain("SCENE SO FAR", beckyPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PlayStep_CommittedStep_AdvancesHeadAndJournalsOneStep()
    {
        await using var harness = await Harness.CreateAsync(
            maxRepairs: 0,
            [SmallTalk()],
            RenderText,
            VerifierPass,
            ExtractionEmpty,
            CloseText);

        var result = await harness.Orchestrator.PlayStepAsync(SessionId);

        Assert.Equal(DramaStepStatus.Committed, result.Status);
        Assert.Equal(2, result.StepIndex);
        Assert.Equal(DramaStepKind.Moment, result.Kind);
        Assert.False(result.SessionCompleted);
        // The projection turn is named after the step index, and the fixtures start after the played prologue (step 1).
        Assert.Equal("turn-2", result.ProjectionTurnId);

        var session = await harness.Db.Sessions.GetSessionAsync(SessionId);
        Assert.NotNull(session);
        Assert.Equal(2, session!.HeadStepIndex);
        Assert.Equal(DramaSessionStatus.Running, session.Status);
        Assert.Equal(result.StateHashAfter, session.HeadStateHash);

        var committed = await harness.Db.Journal.LoadCommittedStepsAsync(SessionId);
        var step = Assert.Single(committed);
        Assert.Equal(2, step.StepIndex);
        Assert.Equal(1, step.Attempt);
        Assert.Equal(DramaStepKind.Moment, step.Kind);
        Assert.NotNull(step.PlanJson);
        Assert.NotNull(step.IntentionsJson);
        Assert.NotNull(step.EligibilityJson);
        Assert.NotNull(step.DeltasJson);
        Assert.NotNull(step.RendersJson);
        Assert.NotNull(step.VerificationJson);
        Assert.Null(step.FailureJson);

        var snapshot = await harness.Db.Journal.LoadLatestSnapshotAsync(SessionId);
        Assert.NotNull(snapshot);
        Assert.Equal(2, snapshot!.StepIndex);
        Assert.Equal(step.StateHashAfter, snapshot.StateHash);

        var head = JsonSerializer.Deserialize<DramaState>(snapshot.StateJson, DramaJson.Options);
        Assert.NotNull(head);
        Assert.True(head!.Clock.Minute > 0, "stage 0 must advance the clock before the step commits.");
        Assert.Equal(2, head.StepIndex);

        // TIME-SYSTEM-DESIGN section 4.1 (D-006 Phase A): the beat journals its elapsed minutes, the band they were drawn
        // inside, the source that chose them and the declared skip (none here), so the clock's movement is a decision on
        // the record and never an unexplained jump. `draw` is the pre-existing mechanism Phase A records without changing.
        var plan = JsonDocument.Parse(step.PlanJson!).RootElement;
        var time = plan.GetProperty("time");
        Assert.Equal(head.Clock.Minute - step.ClockStart!.Value, time.GetProperty("elapsedMinutes").GetInt32());
        Assert.Equal("Draw", time.GetProperty("source").GetString());
        Assert.True(
            time.GetProperty("bandMax").GetInt32() >= time.GetProperty("bandMin").GetInt32(),
            "the recorded band must be a real band: min <= max.");
        Assert.Equal(0, time.GetProperty("skipMinutes").GetInt32());
        Assert.Equal(JsonValueKind.Null, time.GetProperty("cue").ValueKind);

        Assert.Contains(harness.Sink.Events, e => e.EventKind == "DramaStepCommitted");

        // scene + render + verifier + close + extraction.
        Assert.Equal(5, await CountCallsAsync(harness.Db, step.StepId));
    }

    [Fact]
    public async Task PlayStep_VerifyThrowsLeavesStateUnchangedAndJournalsFailedStepWithTheCode()
    {
        await using var harness = await Harness.CreateAsync(
            maxRepairs: 0,
            [SmallTalk()],
            RenderText,
            "not a verifier answer",
            "still not a verifier answer");

        var ex = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => harness.Orchestrator.PlayStepAsync(SessionId));
        Assert.Equal("DRAMA-VER-001", ex.Code);

        await AssertStateUnchangedAsync(harness);
        var failed = Assert.Single(await harness.Db.Journal.LoadStepsAsync(SessionId));
        Assert.Equal(DramaStepStatus.Failed, failed.Status);
        Assert.Contains("DRAMA-VER-001", failed.FailureJson, StringComparison.Ordinal);
        Assert.Null(failed.StateHashAfter);
        Assert.Contains(harness.Sink.Events, e => e.EventKind == "DramaStepFailed");
    }

    [Fact]
    public async Task PlayStep_FormatFailureThenValidRender_RepairsAndCommits()
    {
        await using var harness = await Harness.CreateAsync(
            maxRepairs: 2,
            [SmallTalk()],
            "no channel tags at all",
            RenderText,
            VerifierPass,
            ExtractionEmpty,
            CloseText);

        var result = await harness.Orchestrator.PlayStepAsync(SessionId);

        Assert.Equal(DramaStepStatus.Committed, result.Status);
        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(SessionId));
        Assert.NotNull(step.VerificationJson);
        using var verification = JsonDocument.Parse(step.VerificationJson!);
        Assert.Equal(2, verification.RootElement.GetProperty("attempts").GetArrayLength());

        // 1 scene + 2 renders + 1 verifier + 1 close + 1 extraction.
        Assert.Equal(6, await CountCallsAsync(harness.Db, step.StepId));
    }

    [Fact]
    public async Task PlayStep_RejectPolicy_JournalsFailedStepAndKeepsState()
    {
        var crossingViolation =
            "{\"violations\":[{\"agentId\":\"becky\",\"class\":\"Crossing\",\"kind\":\"mustIncludeMissing\","
            + "\"evidence\":\"the position did not render the planned crossing\"}]}";

        await using var harness = await Harness.CreateAsync(
            maxRepairs: 0,
            [SmallTalk()],
            RenderText,
            crossingViolation);

        var result = await harness.Orchestrator.PlayStepAsync(SessionId);

        Assert.Equal(DramaStepStatus.Failed, result.Status);
        Assert.Equal("DRAMA-VER-001", result.FailureCode);
        await AssertStateUnchangedAsync(harness);

        var failed = Assert.Single(await harness.Db.Journal.LoadStepsAsync(SessionId));
        Assert.Equal(DramaStepStatus.Failed, failed.Status);
        Assert.Contains("DRAMA-VER-001", failed.FailureJson, StringComparison.Ordinal);

        // scene + render + verifier.
        Assert.Equal(3, await CountCallsAsync(harness.Db, failed.StepId));
    }

    [Fact]
    public async Task PlayStep_OperatorPosition_IsNeverRenderedByTheEngine()
    {
        const string operatorText = "He leans against the doorframe and says nothing at all.";

        await using var harness = await Harness.CreateAsync(
            maxRepairs: 0,
            [Confide()],
            RenderText,
            VerifierPass,
            ExtractionEmpty,
            CloseText);

        var result = await harness.Orchestrator.PlayStepAsync(new DramaStepRequest(
            SessionId,
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["ken"] = operatorText },
            null));

        Assert.Equal(DramaStepStatus.Committed, result.Status);

        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(SessionId));
        using var renders = JsonDocument.Parse(step.RendersJson!);
        var root = renders.RootElement;

        // The journal payload stores the shared scene ONCE at the root (ARCHITECTURE-V2 12.1a); a position record carries
        // its own public only when it is not the scene, which is the operator position's text here.
        Assert.Equal("The room holds its breath while the moment finds its shape.", root.GetProperty("scene").GetString());
        var records = root.GetProperty("positions");
        Assert.Equal(2, records.GetArrayLength());

        JsonElement? operatorRecord = null;
        foreach (var record in records.EnumerateArray())
        {
            if (string.Equals(record.GetProperty("agentId").GetString(), "ken", StringComparison.Ordinal))
            {
                operatorRecord = record;
                continue;
            }

            Assert.False(
                record.TryGetProperty("public", out _),
                "an engine position's public is the shared scene, so it must not be repeated on the position record.");
        }

        Assert.True(operatorRecord.HasValue, "the operator position must still be journaled as a position record.");
        Assert.Equal(operatorText, operatorRecord!.Value.GetProperty("public").GetString());
        Assert.Equal(0, operatorRecord.Value.GetProperty("callIds").GetArrayLength());

        // The request's operator text is the journaled input the retry path replays (DRAMA-JRN-001 input round-trip).
        using var input = JsonDocument.Parse(step.InputJson);
        Assert.Equal(
            operatorText,
            input.RootElement.GetProperty("operatorPositions").GetProperty("ken").GetString());

        var renderPrompts = 0;
        foreach (var request in harness.Completion.Requests)
        {
            if (request.System.Contains("You render exactly one character", StringComparison.Ordinal))
            {
                renderPrompts++;
            }
        }

        Assert.Equal(1, renderPrompts);
    }

    [Fact]
    public async Task PlayStep_OperatorPositionWithoutText_IsStillDramaConfiguration002()
    {
        await using var harness = await Harness.CreateAsync(
            maxRepairs: 0,
            [Confide()],
            RenderText,
            VerifierPass,
            ExtractionEmpty,
            CloseText);

        var exception = await Assert.ThrowsAsync<DramaConfigurationException>(() =>
            harness.Orchestrator.PlayStepAsync(new DramaStepRequest(
                SessionId,
                new SortedDictionary<string, string>(StringComparer.Ordinal),
                null)));

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains("operator", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(
            await harness.Db.Journal.LoadCommittedStepsAsync(SessionId),
            step => step.Status == DramaStepStatus.Committed);
    }

    /// <summary>
    /// The observed duplication (session bfb5b3a8): a two-position step journaled the shared scene once per position, so
    /// the reader printed it once per character. The payload now stores it once, and the transcript the workspace builds
    /// from that payload shows it once and attributes each position's private material to its own character.
    /// </summary>
    [Fact]
    public async Task PlayStep_TwoPositions_JournalsTheSceneOnceAndKeepsEachPositionsPrivateMaterial()
    {
        const string beckyRender =
            "<public>Becky's own account of the beat.</public><private>She wonders whether he noticed the ring.</private>";
        const string deanRender =
            "<public>Dean's own account of the beat.</public><private>He decides not to say anything yet.</private>";
        const string sceneText = "The room holds its breath while the moment finds its shape.";

        await using var harness = await Harness.CreateAsync(
            maxRepairs: 0,
            [Duo()],
            beckyRender,
            deanRender,
            VerifierPass,
            ExtractionEmpty,
            CloseText);

        var result = await harness.Orchestrator.PlayStepAsync(SessionId);
        Assert.Equal(DramaStepStatus.Committed, result.Status);

        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(SessionId));
        using var payload = JsonDocument.Parse(step.RendersJson!);
        var root = payload.RootElement;

        // One scene at the root, and no engine position repeats it: the old "renders" array is gone.
        Assert.False(root.TryGetProperty("renders", out _));
        Assert.Equal(sceneText, root.GetProperty("scene").GetString());
        var positions = root.GetProperty("positions");
        Assert.Equal(2, positions.GetArrayLength());
        foreach (var position in positions.EnumerateArray())
        {
            Assert.False(position.TryGetProperty("public", out _));
        }

        var transcript = DramaTranscriptBuilder.Build([step], harness.Head, DramaFixtures.Timeframe());
        var entries = transcript
            .Where(line => line.Entry is not null)
            .Select(line => line.Entry!)
            .ToList();

        // (a) the scene text appears in exactly one entry: the step's narrative paragraph.
        var sceneEntries = entries
            .Where(entry => entry.Segments.Any(segment => segment.Text.Contains(sceneText, StringComparison.Ordinal)))
            .ToList();
        var sceneEntry = Assert.Single(sceneEntries);
        Assert.Equal(TranscriptEntryKind.Narrative, sceneEntry.Kind);

        // (b) each position's private text still appears, in the entry attributed to that character.
        foreach (var position in positions.EnumerateArray())
        {
            var agentId = position.GetProperty("agentId").GetString();
            var privateText = position.GetProperty("private").GetString();
            Assert.False(string.IsNullOrWhiteSpace(privateText), "the fixture must journal a private channel per position.");

            var entry = Assert.Single(entries, candidate => string.Equals(candidate.ActorName, agentId, StringComparison.Ordinal));
            Assert.Contains(
                entry.Segments,
                segment => segment.Style == TranscriptSegmentStyle.Private
                    && string.Equals(segment.Text, privateText, StringComparison.Ordinal));
        }
    }

    [Fact]
    public async Task PlayStep_ClosingStep_MarksTheSessionCompleted()
    {
        var closing = Closing();
        var completion = new Completion(
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            closing.Id);

        await using var harness = await Harness.CreateAsync(
            maxRepairs: 0,
            [SmallTalk(), closing],
            completion,
            RenderText,
            VerifierPass,
            ExtractionEmpty,
            CloseText);

        var result = await harness.Orchestrator.PlayStepAsync(SessionId);

        Assert.Equal(DramaStepStatus.Committed, result.Status);
        Assert.Equal(DramaStepKind.Closing, result.Kind);
        Assert.True(result.SessionCompleted);

        var session = await harness.Db.Sessions.GetSessionAsync(SessionId);
        Assert.NotNull(session);
        Assert.Equal(DramaSessionStatus.Completed, session!.Status);
        Assert.Equal(2, session.HeadStepIndex);
        Assert.Contains(closing.Id, session.CompletionJson!, StringComparison.Ordinal);

        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(SessionId));
        Assert.Equal(DramaStepKind.Closing, step.Kind);
        Assert.Equal(step.ClockStart, step.ClockEnd);
    }

    [Fact]
    public async Task PlayToEnd_ClosingScheduled_StopsAtCompleted()
    {
        var closing = Closing();
        var completion = new Completion(
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            closing.Id);

        await using var harness = await Harness.CreateAsync(
            maxRepairs: 0,
            [SmallTalk(), closing],
            completion,
            RenderText,
            VerifierPass,
            ExtractionEmpty,
            CloseText);

        var result = await harness.Orchestrator.PlayToEndAsync(SessionId, maxSteps: 5);

        Assert.True(result.Completed);
        Assert.False(result.LimitReached);
        Assert.Null(result.FailedStep);
        Assert.Single(result.Steps);
        Assert.True(result.Steps[0].SessionCompleted);
    }

    private static async Task AssertStateUnchangedAsync(Harness harness)
    {
        var session = await harness.Db.Sessions.GetSessionAsync(SessionId);
        Assert.NotNull(session);
        Assert.Equal(1, session!.HeadStepIndex);
        Assert.Equal(DramaSessionStatus.Ready, session.Status);
        Assert.Empty(await harness.Db.Journal.LoadCommittedStepsAsync(SessionId));

        var snapshot = await harness.Db.Journal.LoadLatestSnapshotAsync(SessionId);
        Assert.NotNull(snapshot);
        Assert.Equal(1, snapshot!.StepIndex);
        Assert.Equal(StateHasher.Compute(harness.Head), snapshot.StateHash);
    }

    private static async Task<int> CountCallsAsync(DramaTestDb db, string stepId)
    {
        await using var connection = db.OpenConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM DramaLlmCalls WHERE StepId = $stepId;";
        command.Parameters.AddWithValue("$stepId", stepId);
        return Convert.ToInt32(await command.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture);
    }

    private static StoryletEntry SmallTalk()
        => DramaFixtures.MakeStorylet(
            "party.smalltalk",
            roles: [DramaFixtures.Role("wife")],
            tags: ["agenda:socialize", "content:flirt"],
            interest: "10");

    private static StoryletEntry Confide()
        => DramaFixtures.MakeStorylet(
            "party.confide",
            roles: [DramaFixtures.Role("wife", order: 0), DramaFixtures.Role("husband", order: 1)],
            tags: ["agenda:socialize"],
            interest: "10");

    /// <summary>Two ENGINE positions (wife and other-man), so a step renders two characters in the same scene.</summary>
    private static StoryletEntry Duo()
        => DramaFixtures.MakeStorylet(
            "party.duo",
            roles: [DramaFixtures.Role("wife", order: 0), DramaFixtures.Role("other-man", order: 1)],
            tags: ["agenda:socialize"],
            interest: "10");

    private static object? InvokePrivate(string methodName, params object?[] arguments)
    {
        var method = typeof(DramaStepOrchestrator).GetMethod(
            methodName,
            System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!;
        return method.Invoke(null, arguments);
    }

    private static DramaConfigurationException InvokeConfigurationFailure(string methodName, params object?[] arguments)
    {
        var thrown = Assert.Throws<System.Reflection.TargetInvocationException>(() => InvokePrivate(methodName, arguments));
        return Assert.IsType<DramaConfigurationException>(thrown.InnerException);
    }

    private static AgentRuntime AgentWithDimensions(
        string agentId,
        string role,
        SortedDictionary<string, decimal> dimensions)
        => DramaFixtures.Agent(agentId, role) with { Dims = dimensions };

    private static AgentRuntime WithDimensions(AgentRuntime agent, params (string Path, decimal Value)[] dimensions)
    {
        var updated = new SortedDictionary<string, decimal>(
            agent.Dims.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal),
            StringComparer.Ordinal);
        foreach (var (path, value) in dimensions)
        {
            updated[path] = value;
        }

        return agent with { Dims = updated };
    }

    private static FactTypeEntry TextFactType(string id, string argument, FactCategory category)
        => new(
            id,
            new FactType(
                category,
                FactObservability.Observable,
                OutcomeClass.Presence,
                [new FactArg(argument, FactArgType.Text, true)],
                [],
                [],
                false,
                "Engine-written situation state."));

    private static SortedDictionary<string, decimal> ClaimDimensions()
        => new(StringComparer.Ordinal)
        {
            ["disposition.conscience"] = 25m,
            ["disposition.boundaryFirmness"] = 30m,
            ["disposition.attachment"] = 35m,
            ["disposition.receptivity"] = 45m,
            ["disposition.exhibitionism"] = 55m,
            ["sex.libido"] = 65m,
        };

    private static SortedDictionary<string, decimal> SituationDimensions()
        => new(StringComparer.Ordinal)
        {
            ["disposition.exhibitionism"] = 0m,
            ["affect.thrill"] = 0m,
            ["affect.arousal"] = 0m,
            ["disposition.standards"] = 0m,
            ["disposition.compersion"] = 0m,
            ["disposition.humiliation"] = 0m,
        };

    private static StoryletEntry Closing()
        => DramaFixtures.MakeStorylet(
            "closing.the-party",
            initiatorRole: null,
            world: true,
            preconditions: "true",
            roles: [DramaFixtures.Role("wife")],
            tags: ["content:closing"],
            interest: "10",
            closesBasins: ["arc.party:unnamed"],
            cooldown: new StoryletCooldown(null, 1, new StoryletScope()));

    internal sealed class Harness : IAsyncDisposable
    {
        private Harness(
            DramaTestDb db,
            ScriptedCompletionClient completion,
            RecordingDebugSink sink,
            RecordingProjector projector,
            DramaStepOrchestrator orchestrator,
            DramaState head)
        {
            Db = db;
            Completion = completion;
            Sink = sink;
            Projector = projector;
            Orchestrator = orchestrator;
            Head = head;
        }

        internal DramaTestDb Db { get; }

        internal ScriptedCompletionClient Completion { get; }

        internal RecordingDebugSink Sink { get; }

        internal RecordingProjector Projector { get; }

        internal DramaStepOrchestrator Orchestrator { get; }

        internal DramaState Head { get; }

        internal static async Task<Harness> CreateAsync(
            int maxRepairs,
            IReadOnlyList<StoryletEntry> storylets,
            params string[] responses)
            => await CreateAsync(maxRepairs, storylets, null, responses);

        internal static async Task<Harness> CreateAsync(
            int maxRepairs,
            IReadOnlyList<StoryletEntry> storylets,
            Completion? completion,
            params string[] responses)
            => await CreateCoreAsync(
                maxRepairs,
                storylets,
                completion,
                _ => new RecordingProjector(),
                DramaProjectionPolicy.Default,
                responses);

        internal static async Task<Harness> CreateWithInitialStateAsync(
            int maxRepairs,
            IReadOnlyList<StoryletEntry> storylets,
            DramaState initialState,
            ScenarioSetup scenarioSetup,
            EngineSettings engineSettings,
            params string[] responses)
            => await CreateCoreAsync(
                maxRepairs,
                storylets,
                null,
                _ => new RecordingProjector(),
                DramaProjectionPolicy.Default,
                initialState,
                scenarioSetup,
                engineSettings,
                null,
                null,
                responses);

        internal static async Task<Harness> CreateWithProseFirstAsync(
            int maxRepairs,
            IReadOnlyList<StoryletEntry> storylets,
            DramaState initialState,
            ScenarioSetup scenarioSetup,
            EngineSettings engineSettings,
            SessionSettings sessionSettings,
            VerifierPolicy verifierPolicy,
            params string[] responses)
            => await CreateCoreAsync(
                maxRepairs,
                storylets,
                null,
                _ => new RecordingProjector(),
                DramaProjectionPolicy.Default,
                initialState,
                scenarioSetup,
                engineSettings,
                sessionSettings,
                verifierPolicy,
                responses);

        /// <summary>
        /// T-S2-41: the projection seam under test. The caller supplies a factory because the harness owns the temp
        /// database the real <c>CompatibilityProjector</c> must read and write.
        /// </summary>
        internal static async Task<Harness> CreateWithProjectorAsync(
            int maxRepairs,
            IReadOnlyList<StoryletEntry> storylets,
            Func<DramaTestDb, IDramaStepProjector> projectorFactory,
            params string[] responses)
            => await CreateCoreAsync(
                maxRepairs,
                storylets,
                null,
                projectorFactory,
                DramaProjectionPolicy.Default,
                responses);

        /// <summary>
        /// The projection seam with an explicit drain policy, so a test can exercise a timeout or a retry budget without
        /// waiting the production 30s/attempt.
        /// </summary>
        internal static async Task<Harness> CreateWithProjectorAndPolicyAsync(
            int maxRepairs,
            IReadOnlyList<StoryletEntry> storylets,
            Func<DramaTestDb, IDramaStepProjector> projectorFactory,
            DramaProjectionPolicy projectionPolicy,
            params string[] responses)
            => await CreateCoreAsync(maxRepairs, storylets, null, projectorFactory, projectionPolicy, responses);

        private static Task<Harness> CreateCoreAsync(
            int maxRepairs,
            IReadOnlyList<StoryletEntry> storylets,
            Completion? completion,
            Func<DramaTestDb, IDramaStepProjector> projectorFactory,
            DramaProjectionPolicy projectionPolicy,
            params string[] responses)
            => CreateCoreAsync(
                maxRepairs,
                storylets,
                completion,
                projectorFactory,
                projectionPolicy,
                null,
                null,
                null,
                null,
                null,
                responses);

        private static async Task<Harness> CreateCoreAsync(
            int maxRepairs,
            IReadOnlyList<StoryletEntry> storylets,
            Completion? completion,
            Func<DramaTestDb, IDramaStepProjector> projectorFactory,
            DramaProjectionPolicy projectionPolicy,
            DramaState? initialState,
            ScenarioSetup? scenarioSetup,
            EngineSettings? engineSettings,
            SessionSettings? sessionSettings,
            VerifierPolicy? verifierPolicy,
            params string[] responses)
        {
            var db = await DramaTestDb.CreateAsync();
            var completionClient = new ScriptedCompletionClient(responses);
            var sink = new RecordingDebugSink();
            var recordingProjector = new RecordingProjector();
            var projector = projectorFactory(db);
            var model = new FixedModelResolver(AppFunction.DramaRender);

            var render = new DramaRenderClient(completionClient, model);
            var verifier = new DramaVerifierClient(completionClient, new FixedModelResolver(AppFunction.DramaVerifier));
            var close = new DramaCloseClient(completionClient, new FixedModelResolver(AppFunction.DramaNarrativeClose));
            var extraction = new DramaExtractionClient(completionClient, new FixedModelResolver(AppFunction.DramaExtraction));
            var repairLoop = new RepairLoop(render, verifier, sink);
            var catalog = BuildCatalog(maxRepairs, storylets, scenarioSetup, engineSettings, verifierPolicy: verifierPolicy);

            var head = initialState ?? DramaFixtures.State(
                agents: DefaultAgents(),
                dyads: [DramaFixtures.Dyad("becky", "dean")],
                clockMinute: 0,
                // The prologue is step 1 of every session and establishes only, so these fixtures start from "genesis
                // plus the played prologue": head step 1, first played moment step 2.
                stepIndex: 1,
                completion: completion);

            await db.Journal.WriteSnapshotAsync(head);

            var now = DateTime.UtcNow;
            var effectiveSettings = sessionSettings ?? DramaFixtures.Settings();
            var session = new DramaSessionRecord(
                SessionId,
                ScenarioId,
                DramaSessionStatus.Ready,
                42L,
                "{}",
                JsonSerializer.Serialize(effectiveSettings, DramaJson.Options),
                1,
                StateHasher.Compute(head),
                1,
                null,
                now,
                now,
                EngineSchemaVersion: 2);
            await db.Sessions.UpsertSessionAsync(session);

            // B-193 section 8.2 / I-19: the step prompt states the genesis-selected preset, so the fixture carries an
            // accepted seed for the head state it fabricates (the preset descriptions live in BuildCatalog).
            await db.Sessions.UpsertSeedAsync(new DramaGenesisSeedRecord(
                SessionId,
                GenesisSeedStatus.Accepted,
                DreamGenClone.Application.RolePlay.Drama.GenesisSeedMode.AutoAccept,
                JsonSerializer.Serialize(GenesisDraftBuilder.Build(GenesisTestData.Input()).Seed, DramaJson.Options),
                "[]",
                "Harness",
                now,
                null,
                now,
                now));

            var orchestrator = new DramaStepOrchestrator(
                db.Sessions,
                db.Journal,
                new DramaReplayer(db.Journal),
                new DramaStepCatalogBuilder(catalog),
                close,
                extraction,
                repairLoop,
                projector,
                sink,
                projectionPolicy);

            return new Harness(db, completionClient, sink, recordingProjector, orchestrator, head);
        }

        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }

    private static IReadOnlyList<AgentRuntime> DefaultAgents()
        =>
        [
            DramaFixtures.Agent("becky", "wife", characterDefinitionId: "char.becky"),
            DramaFixtures.Agent("dean", "other-man", characterDefinitionId: "char.dean"),
            DramaFixtures.Agent("ken", "husband", control: AgentControl.Operator, characterDefinitionId: "char.ken"),
        ];

    private static DramaState OpenPrivateEncounterHead(ScenarioSetup setup)
    {
        var agents = DefaultAgents()
            .Select(agent => agent with
            {
                Role = agent.AgentId == "dean" ? DramaRoles.Other : agent.Role,
                LocationId = agent.AgentId == "ken" ? null : "living-room",
            })
            .ToArray();
        var state = DramaFixtures.State(
            agents: agents,
            dyads: [DramaFixtures.Dyad("becky", "dean")],
            clockMinute: 100,
            stepIndex: 1);
        var context = new EncounterPolicyContext(
            DreamGenClone.Tests.RolePlay.Drama.Director.EncounterPolicyResolverTests.Resolver(),
            setup,
            state,
            DramaFixtures.Settings(),
            setup.Locations.ToDictionary(location => location.Id, location => location.Privacy, StringComparer.Ordinal),
            new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)));
        var encounterId = EncounterId.ForOpening(1, 1);
        var frame = context.Open(
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = "becky",
                ["other"] = "dean",
            },
            sceneNumber: 1,
            locationId: "living-room",
            husbandParticipates: false) with
        {
            EncounterId = encounterId,
            MaterialChangeSeq = 0,
        };
        var sceneOpen = DramaFixtures.MakeFact(
            "scene-open:enc:1:1",
            "scene-open",
            100,
            (EncounterFrame.Args.Encounter, encounterId.Value),
            ("a", "becky"),
            ("b", "dean"),
            ("loc", "living-room"),
            (EncounterFrame.Args.Scene, 1m)) with
        {
            Channel = FactChannels.Private,
        };
        var frameFact = EncounterFrame.ToFact(
            "encounter-frame:enc:1:1:0",
            frame,
            1m,
            "Engine",
            100,
            1);
        return state with { Facts = [sceneOpen, frameFact] };
    }

    private static InMemoryDramaCatalogStore BuildCatalog(
        int maxRepairs,
        IReadOnlyList<StoryletEntry> storylets,
        ScenarioSetup? scenarioSetup = null,
        EngineSettings? engineSettings = null,
        bool includeWitnessResponse = true,
        VerifierPolicy? verifierPolicy = null)
    {
        var catalog = new InMemoryDramaCatalogStore();
        catalog.AddPayload(CatalogKinds.EngineSettings, "engine", "Global", engineSettings ?? BuildEngineSettings());
        foreach (var (id, policy) in DramaFixtures.EncounterPolicies())
        {
            catalog.AddPayload(CatalogKinds.EncounterPolicy, id, "Global", policy);
        }

        catalog.AddPayload(CatalogKinds.VerifierPolicy, "verifier.default", "Global", verifierPolicy ?? BuildVerifierPolicy(maxRepairs));
        catalog.AddPayload(CatalogKinds.TimeframeProfile, "timeframe.the-party", "Global", DramaFixtures.Timeframe());
        catalog.AddPayload(CatalogKinds.WritingStyle, "style.sultry", "Global", BuildWritingStyle());
        catalog.AddPayload(CatalogKinds.TempoBounds, "tempo.steady", "Global", new TempoBounds(TempoMode.Scene, new WordRange(1, 500)));

        // S2: the authored pacing table.
        foreach (var (id, payload) in DramaFixtures.PacingBudgets())
        {
            catalog.AddPayload(CatalogKinds.PacingBudget, id, "Global", payload);
        }

        // D-142: the scene-kind table.
        foreach (var (id, payload) in DramaFixtures.ActSituations())
        {
            catalog.AddPayload(CatalogKinds.ActSituation, id, "Global", payload);
        }

        // D-379/D-379B: the budget policy's cells and per-kind packets (the load requires all four packets).
        foreach (var (id, payload) in DramaFixtures.BudgetPolicies())
        {
            catalog.AddPayload(CatalogKinds.ActBudgetPolicy, id, "Global", payload);
        }

        foreach (var (id, payload) in DramaFixtures.BudgetPolicyPackets())
        {
            catalog.AddPayload(CatalogKinds.ActBudgetPolicyPacket, id, "Global", payload);
        }

        for (var rung = 1; rung <= 5; rung++)
        {
            catalog.AddPayload(
                CatalogKinds.IntensityRung,
                "rung." + rung,
                "Global",
                new IntensityRung(
                    rung,
                    "Rung " + rung,
                    new IntensityDirectives("scene", "prose", "voice", "tone", "focus", "heat"),
                    ["keep it grounded"],
                    ["purple prose"],
                    "Committed",
                    // D-437 (Â§0 ruling 1): the rung's authored explicit-dialogue ceiling â€” the ruled map 1=X0, 2=X1,
                    // 3=X1, 4=X2, 5=X3, required by the validator, never inferred.
                    SpeechExplicitnessCeiling: rung switch
                    {
                        1 => 0,
                        2 or 3 => 1,
                        4 => 2,
                        _ => 3,
                    }));
        }

        catalog.AddPayload(
            CatalogKinds.ScenarioSetup,
            ScenarioId,
            "Scenario:" + ScenarioId,
            scenarioSetup ?? BuildScenarioSetup(storylets[0].Id));

        // D-506: the position SELF state in words needs the authored band lexicon (no raw-key fallback).
        catalog.AddPayload(
            CatalogKinds.Vocabulary,
            DimensionBandLexicon.VocabularyId,
            "Global",
            DramaFixtures.DimensionBandsVocabulary());

        // D-621 R2-02: the harness engine carries the required husbandWitness policy, so the pinned catalog must
        // define the witness fact type to satisfy the load-time coherence check.
        if (includeWitnessResponse)
        {
            catalog.AddPayload(
                CatalogKinds.FactType,
                "witness-response",
                "Global",
                DramaFixtures.WitnessResponseFactType());
        }

        foreach (var entry in storylets)
        {
            catalog.AddPayload(CatalogKinds.Storylet, entry.Id, "Global", entry.Payload);
        }

        foreach (var (id, voice) in new[]
        {
            ("char.becky", "becky's voice is warm and watchful"),
            ("char.dean", "dean's voice is easy and amused"),
            ("char.ken", "ken's voice is quiet and deliberate"),
        })
        {
            catalog.AddPayload(CatalogKinds.CharacterDefinition, id, "Global", BuildCharacterDefinition(id, voice));
        }

        // B-193 section 8.2: the preset entries the accepted fixture seed references (see CreateCoreAsync).
        foreach (var id in new[] { "wife.devoted", "husband.caring", "om.charmer", "bg.host" })
        {
            catalog.AddPayload(
                CatalogKinds.CharacterPreset,
                id,
                "Global",
                new CharacterPreset(PresetLayer.Personality, [], [], null, null, null, null, null, null, null));
        }

        catalog.AddPayload(
            CatalogKinds.CharacterPreset,
            "sexself.balanced",
            "Global",
            new CharacterPreset(PresetLayer.SexualSelf, [], [], null, null, null, null, null, null, null));

        return catalog;
    }

    private static EngineSettings BuildEngineSettings()
        => new(
            SnapshotEveryK: 1,
            PromptRetentionSteps: 100,
            SuggestionsTopK: 3,
            TendencyInfluenceCap: 0.5m,
            GenesisClickSpread: 5m,
            MaxRepairsGenesis: 1,
            SectionBudgets: new SectionBudgets(20000, 20000, 20000, 20000, 20000, 20000, 20000, 20000, 20000, 20000, 4000),
            ChannelFormat: new DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.ChannelFormat("public", "covert", "private"),
            ModelSeeds: [],
            AutoPlay: new AutoPlay(5),
            SessionDefaults: new SessionDefaults(0m, 1m, 1, 5, GenesisMode.Review), CloseExtraction: false,
            Commitments: CommitmentFixtures.Settings,
            ExposureRisk: DramaFixtures.ExposureRisk(),
            AdvanceResponse: DramaFixtures.AdvanceResponsePolicy(),
            Finish: DramaFixtures.FinishPolicy(),
            Encounter: DramaFixtures.EncounterConfiguration(),
            Director: DramaFixtures.DirectorPolicy(),
            ClaimModes: DramaFixtures.ClaimModePolicy(),
            DisplayRisk: DramaFixtures.DisplayRiskPolicy(),
            Placement: DramaFixtures.PlacementPolicy(),
            PostEncounter: DramaFixtures.PostEncounterPolicy(),
            PrivateTarget: DramaFixtures.PrivateTargetPolicy(),
            Awareness: DramaFixtures.AwarenessPolicy(),
            HusbandWitness: DramaFixtures.HusbandWitnessPolicy(),
            HusbandResponse: DramaFixtures.HusbandResponsePolicy(),
            HusbandInterrupt: DramaFixtures.HusbandInterruptPolicy(),
            Routes: DramaFixtures.RoutePolicy());

    private static VerifierPolicy BuildVerifierPolicy(int maxRepairs)
        => new(
            maxRepairs,
            new SortedDictionary<string, VerifierAction>(StringComparer.Ordinal)
            {
                ["Crossing"] = VerifierAction.RejectStep,
                ["Disclosure"] = VerifierAction.RejectStep,
                ["Perception"] = VerifierAction.RejectStep,
                ["Commitment"] = VerifierAction.RejectStep,
                ["Presence"] = VerifierAction.AcceptWithDeviation,
                ["Style"] = VerifierAction.AcceptWithDeviation,
                ["Tempo"] = VerifierAction.AcceptWithDeviation,
                ["Format"] = VerifierAction.RejectStep,
                ["Leak"] = VerifierAction.RejectStep,
                ["Boundary"] = VerifierAction.RejectStep,
                ["WardrobeContinuity"] = VerifierAction.RejectStep,
            },
            new DeterministicVerifierSettings(20, true, true));

    private static WritingStyle BuildWritingStyle()
        => new(["keep the prose tactile"], "third", "past", ["purple prose"]);

    private static ScenarioSetup BuildScenarioSetup(string openingStoryletId)
        => new(
            TimeframeId: "timeframe.the-party",
            WritingStyleId: "style.sultry",
            Cast:
            [
                new CastMember("becky", "becky", "char.becky", "wife", CastControl.Engine, true, []),
                new CastMember("dean", "dean", "char.dean", "other-man", CastControl.Engine, true, []),
                new CastMember("ken", "ken", "char.ken", "husband", CastControl.OperatorChoice, true, []),
            ],
            Pairs: [],
            Couples: [],
            Arrangement: "monogamous",
            Locations:
            [
                new LocationDefinition(
                    "living-room", "Living room", null, 30m, [], "A room used by the tests.",
                    Surfaces: ["floor", "seat", "wall"],
                    UndressLimit: "partial",
                    Facilities: [],
                    Sound: "muffled",
                    WalkIn: true,
                    Opportunity: "some",
                    OwnerRole: "shared",
                    EncounterRisk: 20m,
                    RiskNote: "A familiar shared room is plausibly occupied."),
                new LocationDefinition(
                    "kitchen", "Kitchen", null, 60m, [], "A room used by the tests.",
                    Surfaces: ["counter", "floor", "wall"],
                    UndressLimit: "none",
                    Facilities: ["water"],
                    Sound: "carries",
                    WalkIn: true,
                    Opportunity: "brief",
                    OwnerRole: "shared",
                    EncounterRisk: 20m),
            ],
            StartPresence:
            [
                new Presence("becky", "living-room"),
                new Presence("dean", "living-room"),
                new Presence("ken", "living-room"),
            ],
            OpeningStoryletIds: [openingStoryletId],
            Tendencies: [],
            BoundaryRuleIds: [],
            SessionDefaults: null,
            SettingAnchor: "A small party in a house; the evening is just beginning and the couple has just arrived.",
            // The prologue is derived from the setup on every catalog load, so a fixture setup needs its premise and the
            // authored opening the prologue must establish.
            Premise: new ScenarioPremise(
                "A small party of friends and co-workers, staying the night.",
                "A house with a garden and a hot tub.",
                "An evening, a night, and a morning."),
            OpeningTitle: "Arrival",
            OpeningText: "The couple has just arrived at the party house, and the party has not started yet.",
            Environments:
            [
                new ScenarioEnvironment("party", "The party", "high", "critical", "long", "true"),
            ],
            DefaultEnvironmentId: "party",
            MaxOtherMen: 1);

    private static CharacterDefinition BuildCharacterDefinition(string id, string voice)
        => new(
            new CharacterIdentity(CharacterIdentitySource.ScenarioCharacter, id),
            new CharacterPresets(BuildPreset(), BuildPreset(), null),
            null,
            [],
            [],
            voice,
            Description: null,
            PhysicalAttributes: null,
            BaseStats: null,
            // D-437 (Â§0 ruling 3): the catalog validator requires every cast member's authored speech profile â€” a
            // fixture character authors one real profile within the bands, never a default the loader infers.
            SpeechProfile: new SpeechProfile(2, 5, 1, 3, SpeechAdoration.Praise, SpeechHusbandReference.None));

    private static PresetOptions BuildPreset()
        => new([new PresetOption("preset.default", 1m)]);

    internal sealed class RecordingDebugSink : IRolePlayDebugEventSink
    {
        public List<RolePlayDebugEventRecord> Events { get; } = [];

        public Task WriteAsync(RolePlayDebugEventRecord record, CancellationToken cancellationToken = default)
        {
            Events.Add(record);
            return Task.CompletedTask;
        }
    }

    internal sealed class RecordingProjector : IDramaStepProjector
    {
        public Task<DramaProjectionResult> ProjectAsync(
            DramaProjectionRequest request,
            CancellationToken cancellationToken = default)
            => Task.FromResult(DramaProjectionResult.Projected("turn-" + request.StepIndex));
    }
}

/// <summary>
/// The small in-memory catalog fixture: it holds one active version per <c>(kind, scope, entryId)</c> and implements the
/// scope query the step catalog builder reads. Only the query surface is implemented; the editor/seeder methods are not
/// part of the orchestrator's contract.
/// </summary>
internal sealed class InMemoryDramaCatalogStore : IDramaCatalogStore
{
    private readonly List<DramaCatalogEntry> _entries = [];

    public void AddPayload<T>(string kind, string entryId, string scope, T payload, string? title = null)
        => AddPayloadJson(kind, entryId, scope, JsonSerializer.Serialize(payload, DramaJson.Options), title);

    public void AddPayloadJson(string kind, string entryId, string scope, string payloadJson, string? title = null)
    {
        _entries.Add(new DramaCatalogEntry(
            kind,
            entryId,
            1,
            scope,
            DramaCatalogStatus.Active,
            DramaCatalogOrigin.ContentPack,
            "test-pack",
            title ?? entryId,
            "test entry",
            "{\"source\":[\"test\"]}",
            payloadJson,
            "hash-" + entryId,
            DateTime.UtcNow,
            "test"));
    }

    public Task<DramaCatalogEntry?> GetCurrentAsync(string kind, string entryId, CancellationToken cancellationToken = default)
    {
        var current = Current(kind, entryId, null);
        return Task.FromResult(current);
    }

    public Task<IReadOnlyList<DramaCatalogEntry>> GetHistoryAsync(string kind, string entryId, CancellationToken cancellationToken = default)
    {
        var history = new List<DramaCatalogEntry>();
        foreach (var entry in _entries)
        {
            if (string.Equals(entry.Kind, kind, StringComparison.Ordinal)
                && string.Equals(entry.EntryId, entryId, StringComparison.Ordinal))
            {
                history.Add(entry);
            }
        }

        history.Sort((left, right) => left.Version.CompareTo(right.Version));
        return Task.FromResult<IReadOnlyList<DramaCatalogEntry>>(history);
    }

    public Task<DramaCatalogEntry> EditAsync(DramaCatalogEntry newContent, CancellationToken cancellationToken = default)
        => throw new NotSupportedException("The orchestrator tests do not edit the catalog.");

    public Task<DramaCatalogEntry> RetireAsync(string kind, string entryId, CancellationToken cancellationToken = default)
        => throw new NotSupportedException("The orchestrator tests do not retire catalog entries.");

    public Task<IReadOnlyList<DramaCatalogEntry>> QueryAsync(
        string kind,
        string scope,
        DramaCatalogStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var result = new List<DramaCatalogEntry>();
        var ids = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var entry in _entries)
        {
            if (string.Equals(entry.Kind, kind, StringComparison.Ordinal)
                && string.Equals(entry.Scope, scope, StringComparison.Ordinal))
            {
                ids.Add(entry.EntryId);
            }
        }

        foreach (var id in ids)
        {
            var current = Current(kind, id, scope);
            if (current is null)
            {
                continue;
            }

            if (status is not null && current.Status != status)
            {
                continue;
            }

            result.Add(current);
        }

        return Task.FromResult<IReadOnlyList<DramaCatalogEntry>>(result);
    }

    public Task<DramaSeedResult> SeedAsync(DramaCatalogEntry packEntry, CancellationToken cancellationToken = default)
        => throw new NotSupportedException("The orchestrator tests do not seed the catalog.");

    private DramaCatalogEntry? Current(string kind, string entryId, string? scope)
    {
        DramaCatalogEntry? current = null;
        foreach (var entry in _entries)
        {
            if (!string.Equals(entry.Kind, kind, StringComparison.Ordinal)
                || !string.Equals(entry.EntryId, entryId, StringComparison.Ordinal))
            {
                continue;
            }

            if (scope is not null && !string.Equals(entry.Scope, scope, StringComparison.Ordinal))
            {
                continue;
            }

            if (current is null || entry.Version > current.Version)
            {
                current = entry;
            }
        }

        return current;
    }
}

