using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Domain.RolePlay.Drama.World;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama;
using DreamGenClone.Tests.RolePlay.Drama.Director;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.RolePlay.Drama.Prompts;

namespace DreamGenClone.Tests.RolePlay.Drama.Orchestration;

/// <summary>
/// D-527 Phase 4 Slice 4B proofs: multi-finish <see cref="FinishMemory"/> collection, mid-encounter joiner
/// <see cref="SpeechMode"/> stamping + next-beat <see cref="SpeechBands"/> rendering, multi-man witness checks,
/// open-encounter principal resolution, v2/legacy <see cref="DramaStepOrchestrator.LegacySceneBudget"/> without
/// <c>FirstOtherAgentId</c>, and fail-fast <see cref="DramaStepOrchestrator.RequireLandedSubject"/>.
/// </summary>
public sealed class SharedEncounterLifecycleTests
{
    private const string Wife = "becky";
    private const string Dean = "dean";
    private const string Sam = "sam";
    private const string Husband = "ken";
    private const string Guest = "guest-1";
    private const string Den = "guest-room";
    private const string LivingRoom = "living-room";

    [Fact]
    public void SharedEncounterFinishFlow_JoinerSpeechMode_CommitsOnEncounterJoined_AndRendersInSpeechBandsOnNextBeat()
    {
        var catalog = MultiManCatalog();
        var encounterId = EncounterId.ForOpening(1, 1);
        var openFrame = V2Frame(catalog, encounterId, Den, [Wife, Dean]);
        var beckyMode = new SpeechMode(1, Wife, 3, 1, SpeechAdoration.Praise, SpeechHusbandReference.None, 0.2m, 0.3m, encounterId);
        var deanMode = new SpeechMode(1, Dean, 3, 2, SpeechAdoration.Adore, SpeechHusbandReference.Mention, 0.4m, 0.5m, encounterId);

        var openState = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent(Wife, DramaRoles.Wife, location: Den, characterDefinitionId: "char.becky") with { DisplayName = "Becky" },
                DramaFixtures.Agent(Dean, DramaRoles.Other, location: Den, characterDefinitionId: "char.dean") with { DisplayName = "Dean" },
                DramaFixtures.Agent(Sam, DramaRoles.Other, location: Den, characterDefinitionId: "char.sam") with { DisplayName = "Sam" },
                DramaFixtures.Agent(Husband, DramaRoles.Husband, location: LivingRoom, characterDefinitionId: "char.party-husband") with { DisplayName = "Ken" },
            ],
            facts:
            [
                DramaFixtures.MakeFact("open-1", SceneBoundary.OpenFactType, 100,
                    ("a", Wife), ("b", Dean), ("loc", Den), ("scene", 1m), ("encounter", encounterId.Value),
                    ("participants", $"{Wife};{Dean}")) with { StepIndex = 1 },
                EncounterFrame.ToFact("frame-0", openFrame, 1m, StateCommitter.Provenance, 100, 1),
                SpeechMode.ToFact("speech-becky", beckyMode, StateCommitter.Provenance, 100, 1),
                SpeechMode.ToFact("speech-dean", deanMode, StateCommitter.Provenance, 100, 1),
            ],
            stepIndex: 1);

        var joinDecision = new AdvanceResponseDecision(
            StoryletId: "join.sam",
            Kind: AdvanceResponse.Join,
            InitiatorAgentId: Wife,
            InitiatorRole: DramaRoles.Wife,
            TargetAgentId: Sam,
            TargetRole: DramaRoles.Other,
            Verdict: AdvanceResponse.Accept,
            Willingness: 0.9m,
            AppointmentMinute: null,
            MustInclude: [],
            MustNot: [],
            Effects: []);

        var speechPins = new Dictionary<string, DramaStepOrchestrator.SpeechSessionPin>(StringComparer.Ordinal)
        {
            [Wife] = new(catalog.CharacterDefinitions!["char.becky"].SpeechProfile, null, null, null, null),
            [Dean] = new(catalog.CharacterDefinitions["char.dean"].SpeechProfile, null, null, null, null),
            [Sam] = new(catalog.CharacterDefinitions["char.sam"].SpeechProfile, null, null, null, null),
        };
        var pendingJoinModes = DramaStepOrchestrator.PendingJoinSpeechModes(
            catalog,
            openState,
            encounterId,
            sceneNumber: 1,
            joinDecision,
            seed: 42UL,
            speechPins);

        Assert.NotNull(pendingJoinModes);
        var samPending = Assert.Single(pendingJoinModes!);
        Assert.Equal(Sam, samPending.AgentId);
        Assert.Equal(encounterId, samPending.EncounterId);
        Assert.Equal(1, samPending.SceneNumber);

        // Commit the encounter-joined fact through SceneBoundary.Apply with Sam's pending speech mode.
        var joinedFact = DramaFixtures.MakeFact(
            "joined-sam",
            ActiveEncounterRegistry.JoinedFactType,
            105,
            ("encounter", encounterId.Value),
            ("scene", 1m),
            ("agent", Sam),
            ("by", Wife),
            ("path", "wife-invites")) with { StepIndex = 2 };
        var successorFrame = V2Frame(catalog, encounterId, Den, [Wife, Dean, Sam]) with { MaterialChangeSeq = 1 };
        var nextFactId = 0;
        var boundary = SceneBoundary.Apply(new SceneBoundaryRequest(
            openState.Facts,
            [joinedFact],
            new Dictionary<string, string?>(StringComparer.Ordinal) { [Wife] = Den, [Dean] = Den, [Sam] = Den, [Husband] = LivingRoom },
            [],
            new SortedDictionary<string, string>(StringComparer.Ordinal) { [DramaRoles.Wife] = Wife, [DramaRoles.Other] = Sam },
            SatietyExpression: null,
            SatietyView: null,
            EndsEncounter: false,
            StepIndex: 2,
            ClockMinute: 105,
            NextFactId: () => $"b-{++nextFactId}",
            SceneLocationId: Den,
            PendingSpeechModes: pendingJoinModes,
            MaterialChangeFrames: new Dictionary<string, IReadOnlyList<EncounterFrame>>(StringComparer.Ordinal)
            {
                [encounterId.Value] = [successorFrame],
            },
            EncounterId: encounterId,
            AgentRuntimes: openState.Agents,
            MaxOtherMen: 3));

        var committedSamSpeech = Assert.Single(boundary.NewFacts, fact =>
            string.Equals(fact.FactTypeId, SpeechMode.FactType, StringComparison.Ordinal));
        var committedMode = SpeechMode.FromFact(committedSamSpeech);
        Assert.NotNull(committedMode);
        Assert.Equal(Sam, committedMode!.AgentId);
        Assert.Equal(encounterId, committedMode.EncounterId);
        Assert.Equal(1, committedMode.SceneNumber);

        // On the VERY NEXT beat (normal continuation, isOpening: false, pendingModes: null), SpeechBandsFor reads Sam's committed mode.
        var postJoinState = openState with
        {
            StepIndex = 2,
            Facts = [.. openState.Facts, .. boundary.StepFacts, .. boundary.NewFacts],
        };
        var nextStorylet = DramaFixtures.MakeStorylet(
            "act.shared.next",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1), DramaFixtures.Role("other2", order: 2)]);
        var nextBindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            [DramaRoles.Wife] = Wife,
            [DramaRoles.Other] = Dean,
            ["other2"] = Sam,
        };
        var rung = LoadRung("rung.3");
        var bands = DramaStepOrchestrator.SpeechBandsFor(
            catalog,
            postJoinState,
            nextStorylet.Payload,
            nextBindings,
            new EncounterIdentity(1, true, 1),
            pendingModes: null,
            speechPins,
            rung,
            isFinish: false,
            encounterId: encounterId,
            isOpening: false);

        Assert.NotNull(bands);
        Assert.True(bands!.ContainsKey(Wife));
        Assert.True(bands.ContainsKey(Dean));
        Assert.True(bands.ContainsKey(Sam));

        // Rendering the next beat's scene prompt puts Sam's speech band into SPEECH within budget.
        var prompt = DramaScenePromptBuilder.Build(new ScenePromptRequest(
            new BeatContract(Wife, ["They stay together."], [], "Stop at the beat.", "tempo.steady", 3, new WordRange(100, 200), [], [], []),
            catalog.Setup,
            Den,
            [
                new PresentAgent(Wife, "Becky", DramaRoles.Wife),
                new PresentAgent(Dean, "Dean", DramaRoles.Other),
                new PresentAgent(Sam, "Sam", DramaRoles.Other),
            ],
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                [Wife] = "warm",
                [Dean] = "confident",
                [Sam] = "friendly",
            },
            catalog.Engine,
            catalog.Style,
            rung,
            null,
            catalog.Timeframe,
            110,
            SpeechBands: bands));
        var speechSection = prompt.Sections.Single(s => s.Heading == DramaScenePromptBuilder.SpeechHeading).Body;
        Assert.Contains("Sam speaks now:", speechSection, StringComparison.Ordinal);
        Assert.True(speechSection.Length <= catalog.Engine.SectionBudgets.Speech);
    }

    [Fact]
    public void FinishMemoryFor_CollectsAllTerminalHisFinishesFromNewestEncounterOnly()
    {
        var oldEnc = EncounterId.ForOpening(2, 1);
        var newEnc = EncounterId.ForOpening(8, 2);
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent(Wife, DramaRoles.Wife, location: Den) with { DisplayName = "Becky" },
                DramaFixtures.Agent(Dean, DramaRoles.Other, location: Den) with { DisplayName = "Dean" },
                DramaFixtures.Agent(Sam, DramaRoles.Other, location: Den) with { DisplayName = "Sam" },
                DramaFixtures.Agent(Husband, DramaRoles.Husband, location: LivingRoom) with { DisplayName = "Ken" },
            ],
            facts:
            [
                // Earlier encounter finish (must NOT leak into the newest encounter's FinishMemory).
                DramaFixtures.MakeFact("f-old", "finish", 90,
                    ("a", Dean), ("b", Wife), ("place", "On Belly"), ("act", "manual"),
                    ("scene", 1m), ("encounter", oldEnc.Value)) with { StepIndex = 3 },
                // Her finish in the newest encounter (must NOT be counted as HIS finish).
                DramaFixtures.MakeFact("f-her", "finish", 110,
                    ("a", Wife), ("b", Dean), ("place", "Climax"), ("act", "oral"),
                    ("scene", 2m), ("encounter", newEnc.Value)) with { StepIndex = 9 },
                // Dean's terminal HIS finish in the newest encounter.
                DramaFixtures.MakeFact("f-dean", "finish", 115,
                    ("a", Dean), ("b", Wife), ("place", "Creampie"), ("act", "penetrative"),
                    ("scene", 2m), ("encounter", newEnc.Value)) with { StepIndex = 10 },
                // Sam's terminal HIS finish in the newest encounter.
                DramaFixtures.MakeFact("f-sam", "finish", 120,
                    ("a", Sam), ("b", Wife), ("place", "Facial"), ("act", "oral"),
                    ("scene", 2m), ("encounter", newEnc.Value)) with { StepIndex = 11 },
                // Per-finisher resolves.
                DramaFixtures.MakeFact("r-dean", "finish-resolved", 122,
                    ("a", Wife), ("b", Dean), ("how", "hold"), ("scene", 2m), ("encounter", newEnc.Value)) with { StepIndex = 12 },
                DramaFixtures.MakeFact("r-sam", "finish-resolved", 123,
                    ("a", Wife), ("b", Sam), ("how", "wipe"), ("scene", 2m), ("encounter", newEnc.Value)) with { StepIndex = 13 },
            ],
            stepIndex: 13);

        var memory = DramaStepOrchestrator.FinishMemoryFor(state, Wife);
        Assert.NotNull(memory);
        Assert.Equal("Dean", memory!.FinisherName);
        Assert.Equal("Creampie", memory.Place);
        Assert.Equal("penetrative", memory.Act);
        Assert.Equal("hold", memory.ResolvedHow);
        Assert.NotNull(memory.AdditionalFinishes);
        var second = Assert.Single(memory.AdditionalFinishes!);
        Assert.Equal("Sam", second.FinisherName);
        Assert.Equal("Facial", second.Place);
        Assert.Equal("oral", second.Act);
        Assert.Equal("wipe", second.ResolvedHow);
    }

    [Fact]
    public void SharedEncounterFinishFlow_WitnessInScene_ExcludesActualBoundAndActiveParticipants_NotFirstOtherMan()
    {
        var catalog = MultiManCatalog();
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent(Wife, DramaRoles.Wife, location: Den) with { DisplayName = "Becky" },
                DramaFixtures.Agent(Dean, DramaRoles.Other, location: LivingRoom) with { DisplayName = "Dean" },
                DramaFixtures.Agent(Sam, DramaRoles.Other, location: Den) with { DisplayName = "Sam" },
                DramaFixtures.Agent(Husband, DramaRoles.Husband, location: LivingRoom) with { DisplayName = "Ken" },
            ],
            stepIndex: 4);

        // Becky and Sam are alone in the den while Dean and Ken are in the living room.
        // Previously FirstOtherAgentId excluded Dean, falsely reporting Sam as a witness to his own beat!
        var samBindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            [DramaRoles.Wife] = Wife,
            [DramaRoles.Other] = Sam,
        };
        Assert.False(DramaStepOrchestrator.WitnessInScene(state, Den, samBindings, sceneContext: null, catalog.Setup));

        // When Ken walks into the den (even if bound as observer), Ken IS a witness.
        var withKenAgents = new SortedDictionary<string, AgentRuntime>(state.Agents, StringComparer.Ordinal);
        withKenAgents[Husband] = withKenAgents[Husband] with { LocationId = Den };
        var withKen = state with { Agents = withKenAgents };
        var facadeBindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            [DramaRoles.Wife] = Wife,
            [DramaRoles.Other] = Sam,
            [DramaRoles.Husband] = Husband,
        };
        Assert.True(DramaStepOrchestrator.WitnessInScene(withKen, Den, facadeBindings, sceneContext: null, catalog.Setup));
    }

    [Fact]
    public void SharedEncounterFinishFlow_EncounterPrincipalsForBrief_ReturnsAllOpenActiveEncounterMen_AndPreSceneUsesExplicitCoLocatedOrder()
    {
        var catalog = MultiManCatalog();
        var encounterId = EncounterId.ForOpening(5, 1);
        var frame = V2Frame(catalog, encounterId, Den, [Wife, Dean, Sam]);
        var openState = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent(Wife, DramaRoles.Wife, location: Den) with { DisplayName = "Becky" },
                DramaFixtures.Agent(Dean, DramaRoles.Other, location: Den) with { DisplayName = "Dean" },
                DramaFixtures.Agent(Sam, DramaRoles.Other, location: Den) with { DisplayName = "Sam" },
                DramaFixtures.Agent(Husband, DramaRoles.Husband, location: LivingRoom) with { DisplayName = "Ken" },
            ],
            facts:
            [
                DramaFixtures.MakeFact("open-1", SceneBoundary.OpenFactType, 100,
                    ("a", Wife), ("b", Dean), ("c", Sam), ("loc", Den), ("scene", 1m), ("encounter", encounterId.Value),
                    ("participants", $"{Wife};{Dean};{Sam}")) with { StepIndex = 5 },
                EncounterFrame.ToFact("frame-0", frame, 1m, StateCommitter.Provenance, 100, 5),
                DramaFixtures.MakeFact("f-dean", "finish", 110,
                    ("a", Dean), ("b", Wife), ("place", "Creampie"), ("act", "penetrative"),
                    ("scene", 1m), ("encounter", encounterId.Value)) with { StepIndex = 6 },
            ],
            stepIndex: 6);

        var openPrincipals = DramaStepOrchestrator.EncounterPrincipalsForBrief(
            openState,
            headStepIndex: 6,
            catalog.Setup.Cast,
            catalog.Setup.MaxOtherMen);
        Assert.Equal([Wife, Dean, Sam], openPrincipals);

        // Pre-scene beat with Sam co-located with Becky and Dean elsewhere picks Sam explicitly.
        var preSceneCoLocated = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent(Wife, DramaRoles.Wife, location: Den) with { DisplayName = "Becky" },
                DramaFixtures.Agent(Dean, DramaRoles.Other, location: LivingRoom) with { DisplayName = "Dean" },
                DramaFixtures.Agent(Sam, DramaRoles.Other, location: Den) with { DisplayName = "Sam" },
                DramaFixtures.Agent(Husband, DramaRoles.Husband, location: LivingRoom) with { DisplayName = "Ken" },
            ],
            stepIndex: 1);
        Assert.Equal(
            [Wife, Sam],
            DramaStepOrchestrator.EncounterPrincipalsForBrief(preSceneCoLocated, 1, catalog.Setup.Cast, catalog.Setup.MaxOtherMen));

        // Pre-scene beat with neither man co-located picks first cast man (Dean) explicitly.
        var preSceneAloneAgents = new SortedDictionary<string, AgentRuntime>(preSceneCoLocated.Agents, StringComparer.Ordinal);
        preSceneAloneAgents[Sam] = preSceneAloneAgents[Sam] with { LocationId = LivingRoom };
        var preSceneAlone = preSceneCoLocated with { Agents = preSceneAloneAgents };
        Assert.Equal(
            [Wife, Dean],
            DramaStepOrchestrator.EncounterPrincipalsForBrief(preSceneAlone, 1, catalog.Setup.Cast, catalog.Setup.MaxOtherMen));
    }

    [Fact]
    public void SharedEncounterFinishFlow_EncounterPrincipalsForBrief_PreSceneRespectsBoundOtherManEvenWhenAnotherManIsCoLocated()
    {
        var catalog = MultiManCatalog();
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent(Wife, DramaRoles.Wife, location: Den) with { DisplayName = "Becky" },
                DramaFixtures.Agent(Dean, DramaRoles.Other, location: Den) with { DisplayName = "Dean" },
                DramaFixtures.Agent(Sam, DramaRoles.Other, location: LivingRoom) with { DisplayName = "Sam" },
                DramaFixtures.Agent(Husband, DramaRoles.Husband, location: LivingRoom) with { DisplayName = "Ken" },
            ],
            stepIndex: 1);

        var samBindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            [DramaRoles.Wife] = Wife,
            [DramaRoles.Other] = Sam,
        };
        Assert.Equal(
            [Wife, Sam],
            DramaStepOrchestrator.EncounterPrincipalsForBrief(
                state,
                headStepIndex: 1,
                catalog.Setup.Cast,
                catalog.Setup.MaxOtherMen,
                samBindings));

        // When the beat binds no other man (e.g. husband/world beat), pre-scene still selects the co-located other man.
        var husbandOnlyBindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            [DramaRoles.Wife] = Wife,
            [DramaRoles.Husband] = Husband,
        };
        Assert.Equal(
            [Wife, Dean],
            DramaStepOrchestrator.EncounterPrincipalsForBrief(
                state,
                headStepIndex: 1,
                catalog.Setup.Cast,
                catalog.Setup.MaxOtherMen,
                husbandOnlyBindings));
    }

    [Fact]
    public void SharedEncounterFinishFlow_LegacySceneBudget_ReadsOpenActFromActiveNonFirstMan_AndFailsFastWhenOpenLegacySceneHasNoLocation()
    {
        var catalog = MultiManCatalog();
        var encounterId = EncounterId.ForOpening(3, 1);
        var frame = V2Frame(catalog, encounterId, Den, [Wife, Sam]);
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent(Wife, DramaRoles.Wife, location: Den) with { DisplayName = "Becky" },
                DramaFixtures.Agent(Dean, DramaRoles.Other, location: LivingRoom) with { DisplayName = "Dean" },
                DramaFixtures.Agent(Sam, DramaRoles.Other, location: Den) with { DisplayName = "Sam" },
                DramaFixtures.Agent(Husband, DramaRoles.Husband, location: LivingRoom) with { DisplayName = "Ken" },
            ],
            facts:
            [
                DramaFixtures.MakeFact("open-1", SceneBoundary.OpenFactType, 100,
                    ("a", Wife), ("b", Sam), ("loc", Den), ("scene", 1m), ("encounter", encounterId.Value),
                    ("participants", $"{Wife};{Sam}")) with { StepIndex = 3 },
                EncounterFrame.ToFact("frame-0", frame, 1m, StateCommitter.Provenance, 100, 3),
                DramaFixtures.MakeFact("act-1", SceneBoundary.IntimacyStepFactType, 105,
                    ("a", Wife), ("b", Sam), ("code", "6a"), ("scene", 1m), ("encounter", encounterId.Value)) with { StepIndex = 3 },
                DramaFixtures.MakeFact("open-act-sam", "act-in-progress", 105,
                    ("a", Wife), ("b", Sam), ("code", "6a"), ("what", "oral"), ("started", 3m),
                    ("scene", 1m), ("encounter", encounterId.Value)) with { StepIndex = 3 },
            ],
            stepIndex: 4);

        var scene = SceneSelectionContext.For(state.Facts, state.Agents.Values.ToList(), stepIndex: 4, DramaFixtures.PostEncounterPolicy());
        var budgeted = DramaStepOrchestrator.LegacySceneBudget(scene, state, catalog, []);
        Assert.NotNull(budgeted);
        Assert.Equal("6a", budgeted!.OpenActCode);

        // Open legacy scene with neither scene-open loc nor encounter-frame must fail fast with DRAMA-CFG-003 (no wifeRuntime.LocationId fallback).
        var noLocationLegacyState = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent(Wife, DramaRoles.Wife, location: Den) with { DisplayName = "Becky" },
                DramaFixtures.Agent(Dean, DramaRoles.Other, location: Den) with { DisplayName = "Dean" },
            ],
            facts:
            [
                DramaFixtures.MakeFact("legacy-open", SceneBoundary.OpenFactType, 100,
                    ("a", Wife), ("b", Dean), ("scene", 1m)) with { StepIndex = 2 },
            ],
            stepIndex: 3);
        var legacyScene = SceneSelectionContext.ForLegacy(noLocationLegacyState.Facts, noLocationLegacyState.Agents.Values.ToList(), 3, DramaFixtures.PostEncounterPolicy());
        var error = Assert.Throws<DramaConfigurationException>(() =>
            DramaStepOrchestrator.LegacySceneBudget(legacyScene, noLocationLegacyState, catalog, []));
        Assert.Equal("DRAMA-CFG-003", error.Code);
    }

    [Fact]
    public void SharedEncounterFinishFlow_RequireLandedSubject_ResolvesExplicitSubject_AndFailsFastWhenNoneExists()
    {
        var storylet = DramaFixtures.MakeStorylet("world.empty", roles: []);
        var planWithNoSubject = new StepPlan(
            "step-1",
            1,
            100,
            105,
            storylet.Id,
            1,
            LivingRoom,
            [],
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            [],
            [],
            1,
            "tempo.steady",
            []);

        var error = Assert.Throws<DramaConfigurationException>(() =>
            DramaStepOrchestrator.RequireLandedSubject(planWithNoSubject, storylet));
        Assert.Equal("DRAMA-CFG-003", error.Code);

        var landedOutcome = new ContractOutcome("chk-1", OutcomeClass.Crossing, "yes", "no", Lands: true, Clauses: ["He kisses her."]);
        var planWithLandedPosition = planWithNoSubject with
        {
            Positions =
            [
                new PositionPlan(
                    Sam,
                    AgentControl.Engine,
                    new BeatContract(Sam, [], [], "stop", "tempo.steady", 2, new WordRange(50, 100), [], [], [], ResolvedOutcomes: [landedOutcome])),
            ],
        };
        Assert.Equal(Sam, DramaStepOrchestrator.RequireLandedSubject(planWithLandedPosition, storylet));
    }

    private static EncounterFrame V2Frame(DramaStepCatalog catalog, EncounterId id, string location, IReadOnlyList<string> participants)
    {
        var otherCount = participants.Count(idValue => idValue != Wife && idValue != Husband);
        var axes = new EncounterAxes(
            EncounterSetting.Private,
            EncounterExposure.None,
            EncounterHusbandRole.Absent,
            EncounterTime.Some,
            EncounterOrigin.Spontaneous,
            otherCount > 1 ? EncounterOtherManBand.Multiple : EncounterOtherManBand.One);
        return EncounterFrameResolver.Resolve(
                catalog.ActBudgetPolicies,
                ActSituationKind.Private,
                encounterNumber: 1,
                sceneNumber: 1,
                openSceneLocationId: location,
                currentLocationId: location) with
        {
            EncounterId = id,
            MaterialChangeSeq = 0,
            Axes = axes,
            MaterialContext = $"{location}|{string.Join(";", participants)}",
            FinishPolicy = EncounterFinishPolicy.AllActiveMenMustFinish,
            AllowPartialDepartureContinuation = true,
            Disposition = EncounterDisposition.Active,
        };
    }

    private static DramaStepCatalog MultiManCatalog()
    {
        var engine = LoadEngineSettings();
        var baseSetup = DramaFixtures.Setup();
        var locations = baseSetup.Locations;
        var cast = new List<CastMember>
        {
            new(Wife, "Becky", "char.becky", DramaRoles.Wife, CastControl.Engine, true, []),
            new(Husband, "Ken", "char.party-husband", DramaRoles.Husband, CastControl.Engine, true, []),
            new(Dean, "Dean", "char.dean", DramaRoles.Other, CastControl.Engine, true, []),
            new(Sam, "Sam", "char.sam", DramaRoles.Other, CastControl.Engine, true, []),
            new(Guest, "Guest", "char.guest-1", "guest", CastControl.Engine, false, []),
        };
        var setup = baseSetup with { Cast = cast, MaxOtherMen = 3 };
        var prologue = DramaFixtures.MakeStorylet("prologue", roles: []);
        return new DramaStepCatalog(
            engine,
            setup,
            DramaFixtures.Timeframe(),
            new WritingStyle(["keep the prose tactile"], "third", "past", []),
            new VerifierPolicy(1, new SortedDictionary<string, VerifierAction>(StringComparer.Ordinal),
                new DeterministicVerifierSettings(20, true, true)),
            [],
            [],
            [],
            [],
            [],
            [],
            [],
            [],
            new Dictionary<string, TempoBounds>(StringComparer.Ordinal),
            DramaFixtures.PacingBudgets().ToDictionary(pair => pair.Id, pair => pair.Payload, StringComparer.Ordinal),
            ActSituationTable.From(DramaFixtures.ActSituations().ToDictionary(pair => pair.Id, pair => pair.Payload, StringComparer.Ordinal)),
            DramaFixtures.BudgetPolicyTable(),
            [],
            new Dictionary<string, string>(StringComparer.Ordinal),
            new Dictionary<string, string>(StringComparer.Ordinal),
            new Dictionary<string, string>(StringComparer.Ordinal),
            DramaFixtures.DimensionBands(),
            new Dictionary<string, string>(StringComparer.Ordinal),
            new Dictionary<string, string>(StringComparer.Ordinal),
            new Dictionary<string, string>(StringComparer.Ordinal),
            locations.ToDictionary(loc => loc.Id, loc => loc.Privacy, StringComparer.Ordinal),
            new Prologue("prologue", prologue, LivingRoom, [], [], new Dictionary<string, string>(StringComparer.Ordinal)),
            LocationMap.From(locations),
            CharacterDefinitions: new Dictionary<string, CharacterDefinition>(StringComparer.Ordinal)
            {
                ["char.becky"] = LoadCharacter("char.becky"),
                ["char.party-husband"] = LoadCharacter("char.party-husband"),
                ["char.dean"] = LoadCharacter("char.dean"),
                ["char.sam"] = LoadCharacter("char.sam"),
            });
    }

    private static EngineSettings LoadEngineSettings()
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "EngineSettings", "engine.md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<EngineSettings>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }

    private static CharacterDefinition LoadCharacter(string entryId)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "CharacterDefinition", entryId + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<CharacterDefinition>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }

    private static IntensityRung LoadRung(string entryId)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "IntensityRung", entryId + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<IntensityRung>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
