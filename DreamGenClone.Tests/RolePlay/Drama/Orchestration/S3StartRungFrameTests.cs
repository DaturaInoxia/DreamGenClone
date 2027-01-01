using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Domain.RolePlay.Drama.World;
using DreamGenClone.Tests.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;

namespace DreamGenClone.Tests.RolePlay.Drama.Orchestration;

/// <summary>
/// D-379 S3 (2026-12-15): the start-rung preference is read from the encounter frame and never re-resolved by a
/// continuation/world beat. The beat that OPENS an encounter resolves the prospective packet cell's mode for selection;
/// once the frame is written, every later beat reads its frozen <c>StartRungMode</c> beside its budget.
/// </summary>
public sealed class S3StartRungFrameTests
{
    [Fact]
    public void WorldBeat_DoesNotReResolveFrameOrStartRung()
    {
        var frame = EncounterFrameResolver.Resolve(
                DramaFixtures.BudgetPolicyTable(),
                ActSituationKind.Brief,
                encounterNumber: 1,
                sceneNumber: 1,
                openSceneLocationId: "den",
                currentLocationId: "den")
            with { StartRungMode = StartRungMode.High };
        var frameFact = EncounterFrame.ToFact("frame", frame, sceneNumber: 1, StateCommitter.Provenance, 120, 8);

        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", "wife", location: "den"),
                DramaFixtures.Agent("dean", "other", location: "den"),
                DramaFixtures.Agent("ken", "husband", location: "living-room"),
            ],
            facts:
            [
                DramaFixtures.MakeFact("slip", "slipped-away", 90,
                    ("a", "becky"), ("b", "dean"), ("how", "unnoticed")) with { StepIndex = 6 },
                DramaFixtures.MakeFact("open", "scene-open", 100,
                    ("a", "becky"), ("b", "dean"), ("loc", "den"), ("scene", 1m)) with { StepIndex = 8 },
                frameFact with { StepIndex = 8 },
                DramaFixtures.MakeFact("act-1", "intimacy-step", 110,
                    ("a", "becky"), ("b", "dean"), ("code", "1a"), ("scene", 1m)) with { StepIndex = 9 },
            ],
            stepIndex: 10);
        var catalog = EncounterCatalog();

        // The Brief packet's own default selector is StartRung State; the frozen frame says High. A world beat in the
        // living-room must read the frame's High — it may not re-derive the packet's State, and the budget stays 2.
        var scene = DramaStepOrchestrator.LegacySceneBudget(
            SceneSelectionContext.ForLegacy(state.Facts, state.Agents.Values.ToList(), stepIndex: 11, DramaFixtures.PostEncounterPolicy()),
            state,
            catalog,
            []);

        Assert.NotNull(scene);
        Assert.True(scene!.IsOpen);
        Assert.Equal(2, scene.ActBudget);
        Assert.Equal(StartRungMode.High, scene.StartRung);
        Assert.Equal(StartRungMode.High, scene.Frame!.StartRungMode);
        Assert.Equal("actbudget.brief.ordinary", scene.Frame.PolicyId);
        Assert.NotEqual(StartRungMode.State, scene.StartRung);
    }

    [Fact]
    public void OpeningBeat_ResolvesTheProspectivePacketCellsStartRung()
    {
        var catalog = EncounterCatalog();

        // A closed scene where the pair are alone in the private den: the derivation names Private, whose packet's
        // default cell is Low (start slowly).
        var privateState = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", "wife", location: "den"),
                DramaFixtures.Agent("dean", "other", location: "den"),
                DramaFixtures.Agent("ken", "husband", location: "living-room"),
            ],
            stepIndex: 5);
        var closedPrivate = SceneSelectionContext.For(
            privateState.Facts, privateState.Agents.Values.ToList(), stepIndex: 6, DramaFixtures.PostEncounterPolicy());
        Assert.NotNull(closedPrivate);
        Assert.False(closedPrivate!.IsOpen);
        Assert.Equal(StartRungMode.Low, DramaStepOrchestrator.ProspectiveStartRung(catalog, privateState, closedPrivate));

        // The same pair after a slip-away: the derivation names Brief, whose packet's default cell is State.
        var briefState = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", "wife", location: "den"),
                DramaFixtures.Agent("dean", "other", location: "den"),
                DramaFixtures.Agent("ken", "husband", location: "living-room"),
            ],
            facts:
            [
                DramaFixtures.MakeFact("slip", "slipped-away", 90,
                    ("a", "becky"), ("b", "dean"), ("how", "unnoticed")) with { StepIndex = 4 },
            ],
            stepIndex: 5);
        var closedBrief = SceneSelectionContext.For(
            briefState.Facts, briefState.Agents.Values.ToList(), stepIndex: 6, DramaFixtures.PostEncounterPolicy());
        Assert.NotNull(closedBrief);
        Assert.Equal(StartRungMode.State, DramaStepOrchestrator.ProspectiveStartRung(catalog, briefState, closedBrief));
    }

    private static DramaStepCatalog EncounterCatalog()
    {
        var locations = new List<LocationDefinition>
        {
            new("living-room", "Living room", null, 40m, ["den"],
                "The room the world beat happens in.", Surfaces: ["floor"], UndressLimit: "partial",
                Facilities: [], Sound: "muffled", WalkIn: true, Opportunity: "brief", OwnerRole: "shared"),
            new("den", "Den", null, 75m, ["living-room"],
                "The room the encounter opened in.", Surfaces: ["bed"], UndressLimit: "full",
                Facilities: [], Sound: "muffled", WalkIn: true, Opportunity: "long", OwnerRole: "shared"),
        };
        var setup = DramaFixtures.Setup() with { Locations = locations };
        var prologueStorylet = DramaFixtures.MakeStorylet("prologue", roles: []);

        return new DramaStepCatalog(
            new EngineSettings(
                1, 1, 1, 0m, 0m, 1,
                new SectionBudgets(20000, 20000, 20000, 20000, 20000, 20000, 20000, 20000, 20000, 20000, 4000),
                new ChannelFormat("public", "covert", "private"),
                [], new AutoPlay(1), new SessionDefaults(0m, 1m, 1, 5, GenesisMode.Review),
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
                HusbandInterrupt: DramaFixtures.HusbandInterruptPolicy()),
            setup,
            DramaFixtures.Timeframe(),
            new WritingStyle(["keep the prose tactile"], "third", "past", ["purple prose"]),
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
            new Dictionary<string, decimal>(StringComparer.Ordinal),
            new Prologue("prologue", prologueStorylet, "living-room", [], [], new Dictionary<string, string>(StringComparer.Ordinal)),
            LocationMap.From(locations));
    }
}
