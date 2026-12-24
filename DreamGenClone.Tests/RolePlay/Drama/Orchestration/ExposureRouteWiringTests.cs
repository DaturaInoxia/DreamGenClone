using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Orchestration;

/// <summary>Exposure eligibility and authored route substitution happen before the manager pick.</summary>
public sealed class ExposureRouteWiringTests
{
    [Fact]
    public void Selector_ExcludesBlockedExposureActsBeforeSelection()
    {
        // Session 8ea8c5b2's hot-tub shape: the open ladder's exposure acts are all blocked and no route can host them.
        // Exposure is decided for the whole candidate pool before selection, so the legal act is chosen without any
        // post-pick substitution.
        var wife = DramaFixtures.Agent("becky", "wife", arousal: 80m, location: "living-room");
        wife.Dims["need.attention"] = 50m;
        wife.Dims["need.climax"] = 70m;
        wife.Dims["disposition.exhibitionism"] = 80m;
        var willingOther = DramaFixtures.Agent("dean", "other", location: "living-room");
        willingOther.Dims["sex.libido"] = 100m;
        willingOther.Dims["affect.arousal"] = 100m;
        willingOther.Dims["disposition.conscience"] = 0m;
        willingOther.Dims["disposition.boundaryFirmness"] = 0m;
        willingOther.Dims["affect.guilt"] = 0m;
        willingOther.Dims["drive.pursuit"] = 100m;
        willingOther.Dims["need.attention"] = 100m;
        var agents = new List<AgentRuntime>
        {
            wife,
            willingOther,
            DramaFixtures.Agent("ken", "husband", location: "kitchen"),
        };

        var storylets = new List<StoryletEntry>();
        for (var i = 0; i < 17; i++)
        {
            var blocked = DramaFixtures.MakeStorylet(
                "act.blocked." + i,
                tags: ["ladder", "agenda:pursue"],
                roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
                effects: ["fact('intimacy-step', {a: wife, b: other, code: '3a'}, channel: 'Public')"]);
            blocked = blocked with
            {
                Payload = blocked.Payload with
                {
                    ExposureTier = ExposureTier.Bare,
                    PublicContact = PublicContact.Open,
                },
            };
            storylets.Add(blocked);
        }

        storylets.Add(DramaFixtures.MakeStorylet(
            "act.hand-brush",
            tags: ["ladder", "agenda:pursue"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '1b'}, channel: 'Public')"]));

        var state = DramaFixtures.State(
            agents: agents,
            dyads: [DramaFixtures.Dyad("becky", "dean", attraction: 100m)],
            facts:
            [
                DramaFixtures.MakeFact(
                    "open-exposure-route-test",
                    "scene-open",
                    5,
                    ("encounter", "enc:5:1"),
                    ("scene", 1m),
                    ("participants", "becky;dean")),
            ],
            clockMinute: 110,
            stepIndex: 6);
        var view = DramaFixtures.View(state);
        var frame = EncounterFrameResolver.Resolve(
            DramaFixtures.BudgetPolicyTable(),
            ActSituationKind.Brief,
            encounterNumber: 1,
            sceneNumber: 1,
            openSceneLocationId: "living-room",
            currentLocationId: "living-room") with
        {
            EncounterId = EncounterId.ForOpening(5, 1),
            MaterialChangeSeq = 0,
            Axes = new EncounterAxes(
                EncounterSetting.Public,
                EncounterExposure.Covered,
                EncounterHusbandRole.Absent,
                EncounterTime.Brief,
                EncounterOrigin.Planned,
                EncounterOtherManBand.One),
            Disposition = EncounterDisposition.Active,
        };
        var scene = new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
        {
            Phase = EncounterPhase.Act,
            Encounter = new EncounterIdentity(1, true, 1),
            OpenActCode = "1a",
            ActKind = "brief",
            ActBudget = 2,
            ActsLanded = 1,
            BeatsInScene = 2,
            Frame = frame,
        };
        var request = new SelectionRequest(
            storylets,
            agents,
            IntentionCalculator.Compute(agents, storylets, view),
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            [],
            [],
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            PickedStoryletId: null,
            StepIndex: 6,
            SessionSeed: 42UL,
            SelectDrawIndex: 0,
            TiebreakDrawIndex: 0,
            Locations: DramaFixtures.Locations(),
            Scene: scene,
            Setup: DramaFixtures.ExposureSetup() with { MaxOtherMen = 2 },
            ExposureRisk: DramaFixtures.ExposureRisk(),
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy());

        var selected = StoryletSelector.TrySelect(request).Result;

        Assert.NotNull(selected);
        Assert.Equal("act.hand-brush", selected.Storylet.Id);
        Assert.All(
            selected.Report.Candidates.Where(candidate => candidate.StoryletId.StartsWith("act.blocked.", StringComparison.Ordinal)),
            candidate =>
            {
                Assert.False(candidate.Eligible);
                Assert.Contains(candidate.Failed, failure => failure.StartsWith("exposure:", StringComparison.Ordinal));
            });
    }
}
