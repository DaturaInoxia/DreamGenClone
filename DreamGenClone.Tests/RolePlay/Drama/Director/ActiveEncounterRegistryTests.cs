using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

public sealed class ActiveEncounterRegistryTests
{
    [Fact]
    public void EncounterFrameReader_SelectsByDurableIdNotSceneNumber()
    {
        var firstId = EncounterId.ForOpening(5, 1);
        var secondId = EncounterId.ForOpening(6, 1);
        var first = FrameFact("frame-first", firstId, scene: 1, revision: 0, "policy-first", step: 5);
        var second = FrameFact("frame-second", secondId, scene: 1, revision: 0, "policy-second", step: 6);
        var facts = new[] { first, second };

        Assert.Equal("policy-first", EncounterFrame.LatestFor(facts, firstId)!.PolicyId);
        Assert.Equal("policy-second", EncounterFrame.LatestFor(facts, secondId)!.PolicyId);
    }

    [Fact]
    public void SpeechModeReader_SelectsByDurableIdNotSceneNumber()
    {
        var firstId = EncounterId.ForOpening(5, 1);
        var secondId = EncounterId.ForOpening(6, 1);
        var facts = new[]
        {
            SpeechMode.ToFact(
                "speech-first",
                Speech(firstId, 1),
                "Engine",
                clockMinute: 300,
                stepIndex: 5),
            SpeechMode.ToFact(
                "speech-second",
                Speech(secondId, 2),
                "Engine",
                clockMinute: 360,
                stepIndex: 6),
        };

        Assert.Equal(1, SpeechMode.LatestFor(facts, firstId, "wife")!.VocalBaseline);
        Assert.Equal(2, SpeechMode.LatestFor(facts, secondId, "wife")!.VocalBaseline);
    }

    [Fact]
    public void SceneNumberCompatibilityReaders_DoNotReadV2Facts()
    {
        var id = EncounterId.ForOpening(5, 1);
        var facts = new[]
        {
            FrameFact("frame-v2", id, scene: 1, revision: 0, "policy-v2", step: 5),
            SpeechMode.ToFact(
                "speech-v2",
                Speech(id, 4),
                "Engine",
                clockMinute: 300,
                stepIndex: 5),
        };

        Assert.Null(EncounterFrame.LatestFor(facts, sceneNumber: 1));
        Assert.Null(SpeechMode.LatestFor(facts, 1, "wife"));
    }

    [Fact]
    public void Build_FailsExplicitlyWhenAnOpeningHasNoDurableEncounterId()
    {
        var agents = Agents();
        var open = MakeFact(
            "open",
            SceneBoundary.OpenFactType,
            5,
            ("a", "wife"),
            ("b", "other"),
            ("scene", 1m));

        var error = Assert.Throws<DramaConfigurationException>(() => ActiveEncounterRegistry.Build(
            [open],
            agents,
            headStepIndex: 5,
            maxOtherMen: 1,
            new Dictionary<string, EncounterHusbandRole>(StringComparer.Ordinal)));

        Assert.Equal("DRAMA-CFG-003", error.Code);
        Assert.Contains("encounter", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_RejectsOneAgentActiveInTwoOpenEncounters()
    {
        var agents = Agents();
        var firstId = EncounterId.ForOpening(5, 1);
        var secondId = EncounterId.ForOpening(6, 2);
        var facts = new List<Fact>
        {
            OpenFact("open-first", firstId, scene: 1, step: 5),
            FrameFact("frame-first", firstId, scene: 1, revision: 0, "first", step: 5),
            OpenFact("open-second", secondId, scene: 2, step: 6),
            FrameFact("frame-second", secondId, scene: 2, revision: 0, "second", step: 6),
        };

        var error = Assert.Throws<DramaConfigurationException>(() => ActiveEncounterRegistry.Build(
            facts,
            agents,
            headStepIndex: 6,
            maxOtherMen: 1,
            new Dictionary<string, EncounterHusbandRole>(StringComparer.Ordinal)
            {
                [firstId.Value] = EncounterHusbandRole.Absent,
                [secondId.Value] = EncounterHusbandRole.Absent,
            }));

        Assert.Equal("DRAMA-CFG-003", error.Code);
        Assert.Contains("active in both encounters", error.Message, StringComparison.Ordinal);
    }

    private static Fact OpenFact(string id, EncounterId encounterId, int scene, int step)
        => MakeFact(
            id,
            SceneBoundary.OpenFactType,
            step,
            (EncounterFrame.Args.Encounter, encounterId.Value),
            ("a", "wife"),
            ("b", "other"),
            ("scene", (decimal)scene));

    private static Fact FrameFact(
        string id,
        EncounterId encounterId,
        int scene,
        int revision,
        string policy,
        int step)
    {
        var frame = new EncounterFrame(
            EncounterNumber: scene,
            SceneNumber: scene,
            SituationKind: ActSituationKind.Brief,
            DurationIntent: DurationIntentKind.Ordinary,
            PolicyId: policy,
            ActBudget: 2,
            FinishAllowed: true,
            BudgetReason: "fixture",
            StartRungMode: StartRungMode.Any,
            LocationPolicy: EncounterLocationPolicy.CurrentOnly,
            RouteRequired: false,
            MayRouteToPrivate: false,
            PrivacyFloor: 0m,
            OpenSceneLocationId: "room",
            CurrentLocationId: "room",
            RouteDestinationId: null,
            RouteCompletedAtStep: null,
            EncounterId: encounterId,
            MaterialChangeSeq: revision,
            Axes: new EncounterAxes(EncounterSetting.Private, EncounterExposure.None,
                EncounterHusbandRole.Absent, EncounterTime.Some, EncounterOrigin.Spontaneous,
                EncounterOtherManBand.One),
            MaterialContext: "room|wife;other",
            FinishPolicy: EncounterFinishPolicy.SingleFinishEnds,
            AllowPartialDepartureContinuation: false,
            Disposition: EncounterDisposition.Active);
        return EncounterFrame.ToFact(id, frame, scene, "Engine", step * 60, step);
    }

    private static IReadOnlyDictionary<string, AgentRuntime> Agents()
        => new Dictionary<string, AgentRuntime>(StringComparer.Ordinal)
        {
            ["wife"] = DramaFixtures.Agent("wife", DramaRoles.Wife),
            ["other"] = DramaFixtures.Agent("other", DramaRoles.Other),
        };

    private static SpeechMode Speech(EncounterId encounterId, int vocal)
        => new(
            SceneNumber: 1,
            AgentId: "wife",
            VocalBaseline: vocal,
            ExplicitBaseline: 1,
            Adoration: SpeechAdoration.None,
            HusbandReference: SpeechHusbandReference.None,
            VocalDraw: 0.1m,
            ExplicitDraw: 0.1m,
            EncounterId: encounterId);

    private static Fact MakeFact(string id, string type, int step, params (string Key, object Value)[] args)
    {
        var values = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (key, value) in args)
        {
            values.Add(key, value);
        }

        return new Fact(id, type, values, "Engine", "Private", true, step * 60, step, false, null, null);
    }
}
