using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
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

    [Fact]
    public void Build_WeightedBudgetCostSurvivesJoinAndSuccessorFrameWithoutReset()
    {
        var agents = new Dictionary<string, AgentRuntime>(StringComparer.Ordinal)
        {
            ["wife"] = DramaFixtures.Agent("wife", DramaRoles.Wife, location: "room"),
            ["other"] = DramaFixtures.Agent("other", DramaRoles.Other, location: "room"),
            ["other2"] = DramaFixtures.Agent("other2", DramaRoles.Other, location: "room"),
        };
        var id = EncounterId.ForOpening(5, 1);
        var facts = new List<Fact>
        {
            OpenFact("open-1", id, scene: 1, step: 5),
            FrameFact("frame-r0", id, scene: 1, revision: 0, "policy.private.some.one", step: 5, actBudget: 3),
            MakeFact("act-step5", SceneBoundary.IntimacyStepFactType, 5,
                ("a", "wife"), ("b", "other"), ("code", "1c"), ("scene", 1m),
                (EncounterFrame.Args.Encounter, id.Value),
                (EncounterBudgetAccountant.BudgetCostArg, 1m)),
            MakeFact("join-step6", ActiveEncounterRegistry.JoinedFactType, 6,
                ("agent", "other2"), ("by", "wife"), ("path", "invitation"), ("scene", 1m),
                (EncounterFrame.Args.Encounter, id.Value)),
            FrameFact("frame-r1", id, scene: 1, revision: 1, "policy.private.some.shared", step: 6, actBudget: 4,
                otherManBand: EncounterOtherManBand.Multiple,
                finishPolicy: EncounterFinishPolicy.AllActiveMenMustFinish,
                allowPartialDepartureContinuation: true),
            MakeFact("act-step7-m1", SceneBoundary.IntimacyStepFactType, 7,
                ("a", "wife"), ("b", "other"), ("code", "4a"), ("scene", 1m),
                (EncounterFrame.Args.Encounter, id.Value),
                (EncounterBudgetAccountant.BudgetCostArg, 2m)),
            MakeFact("act-step7-m2", SceneBoundary.IntimacyStepFactType, 7,
                ("a", "wife"), ("b", "other2"), ("code", "4a"), ("scene", 1m),
                (EncounterFrame.Args.Encounter, id.Value),
                (EncounterBudgetAccountant.BudgetCostArg, 2m)),
        };

        var encounter = Assert.Single(ActiveEncounterRegistry.Build(
            facts,
            agents,
            headStepIndex: 7,
            maxOtherMen: 2,
            new Dictionary<string, EncounterHusbandRole>(StringComparer.Ordinal)
            {
                [id.Value] = EncounterHusbandRole.Absent,
            }));

        Assert.Equal(id, encounter.EncounterId);
        Assert.Equal(1, encounter.Frame.MaterialChangeSeq);
        Assert.Equal(4, encounter.Frame.ActBudget);
        Assert.Equal(3, encounter.ActsLanded);
        Assert.Equal(1, EncounterBudgetAccountant.Remaining(encounter.Frame.ActBudget, encounter.ActsLanded));
        Assert.False(EncounterBudgetAccountant.IsExhausted(encounter.Frame.ActBudget, encounter.ActsLanded));
        Assert.True(encounter.Participants.ActiveOtherManIds.SetEquals(["other", "other2"]));
    }

    [Fact]
    public void Build_BudgetShrinkageOnSuccessorFrameTriggersExhaustion()
    {
        var agents = new Dictionary<string, AgentRuntime>(StringComparer.Ordinal)
        {
            ["wife"] = DramaFixtures.Agent("wife", DramaRoles.Wife, location: "room"),
            ["other"] = DramaFixtures.Agent("other", DramaRoles.Other, location: "room"),
            ["other2"] = DramaFixtures.Agent("other2", DramaRoles.Other, location: "room"),
        };
        var id = EncounterId.ForOpening(5, 1);
        var facts = new List<Fact>
        {
            OpenFact("open-1", id, scene: 1, step: 5),
            FrameFact("frame-r0", id, scene: 1, revision: 0, "policy.private.some.one", step: 5, actBudget: 3),
            MakeFact("act-step5", SceneBoundary.IntimacyStepFactType, 5,
                ("a", "wife"), ("b", "other"), ("code", "1c"), ("scene", 1m),
                (EncounterFrame.Args.Encounter, id.Value),
                (EncounterBudgetAccountant.BudgetCostArg, 1m)),
            MakeFact("join-step6", ActiveEncounterRegistry.JoinedFactType, 6,
                ("agent", "other2"), ("by", "wife"), ("path", "invitation"), ("scene", 1m),
                (EncounterFrame.Args.Encounter, id.Value)),
            FrameFact("frame-r1", id, scene: 1, revision: 1, "policy.private.some.shared", step: 6, actBudget: 4,
                otherManBand: EncounterOtherManBand.Multiple,
                finishPolicy: EncounterFinishPolicy.AllActiveMenMustFinish,
                allowPartialDepartureContinuation: true),
            MakeFact("act-step7", SceneBoundary.IntimacyStepFactType, 7,
                ("a", "wife"), ("b", "other2"), ("code", "5a"), ("scene", 1m),
                (EncounterFrame.Args.Encounter, id.Value),
                (EncounterBudgetAccountant.BudgetCostArg, 2m)),
            FrameFact("frame-r2-shrunk", id, scene: 1, revision: 2, "policy.public.exposed.exhibition", step: 8,
                actBudget: 2,
                setting: EncounterSetting.Public,
                exposure: EncounterExposure.Exposed,
                otherManBand: EncounterOtherManBand.Multiple,
                finishPolicy: EncounterFinishPolicy.AllActiveMenMustFinish,
                allowPartialDepartureContinuation: true),
        };

        var encounter = Assert.Single(ActiveEncounterRegistry.Build(
            facts,
            agents,
            headStepIndex: 8,
            maxOtherMen: 2,
            new Dictionary<string, EncounterHusbandRole>(StringComparer.Ordinal)
            {
                [id.Value] = EncounterHusbandRole.Absent,
            }));

        Assert.Equal(2, encounter.Frame.MaterialChangeSeq);
        Assert.Equal(2, encounter.Frame.ActBudget);
        Assert.Equal(3, encounter.ActsLanded);
        Assert.True(encounter.ActsLanded >= encounter.Frame.ActBudget);
        Assert.Equal(0, EncounterBudgetAccountant.Remaining(encounter.Frame.ActBudget, encounter.ActsLanded));
        Assert.True(EncounterBudgetAccountant.IsExhausted(encounter.Frame.ActBudget, encounter.ActsLanded));
    }

    [Fact]
    public void Build_ConflictingSameStepBudgetCosts_ThrowsCfg003()
    {
        var agents = Agents();
        var id = EncounterId.ForOpening(5, 1);
        var facts = new List<Fact>
        {
            OpenFact("open-1", id, scene: 1, step: 5),
            FrameFact("frame-r0", id, scene: 1, revision: 0, "policy.private.some.one", step: 5, actBudget: 3),
            MakeFact("act-a", SceneBoundary.IntimacyStepFactType, 5,
                ("a", "wife"), ("b", "other"), ("code", "1c"), ("scene", 1m),
                (EncounterFrame.Args.Encounter, id.Value),
                (EncounterBudgetAccountant.BudgetCostArg, 1m)),
            MakeFact("act-b", SceneBoundary.IntimacyStepFactType, 5,
                ("a", "wife"), ("b", "other"), ("code", "1d"), ("scene", 1m),
                (EncounterFrame.Args.Encounter, id.Value),
                (EncounterBudgetAccountant.BudgetCostArg, 2m)),
        };

        var error = Assert.Throws<DramaConfigurationException>(() => ActiveEncounterRegistry.Build(
            facts,
            agents,
            headStepIndex: 5,
            maxOtherMen: 1,
            new Dictionary<string, EncounterHusbandRole>(StringComparer.Ordinal)
            {
                [id.Value] = EncounterHusbandRole.Absent,
            }));

        Assert.Equal("DRAMA-CFG-003", error.Code);
        Assert.Contains("act-b", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void C4_ConcurrentDisjointEncounters_ResolveBudgetAndCloseIndependently()
    {
        var agents = new Dictionary<string, AgentRuntime>(StringComparer.Ordinal)
        {
            ["wife1"] = DramaFixtures.Agent("wife1", DramaRoles.Wife, location: "room-a"),
            ["other1"] = DramaFixtures.Agent("other1", DramaRoles.Other, location: "room-a"),
            ["wife2"] = DramaFixtures.Agent("wife2", DramaRoles.Wife, location: "room-b"),
            ["other2"] = DramaFixtures.Agent("other2", DramaRoles.Other, location: "room-b"),
        };
        var firstId = EncounterId.ForOpening(5, 1);
        var secondId = EncounterId.ForOpening(6, 2);
        var roles = new Dictionary<string, EncounterHusbandRole>(StringComparer.Ordinal)
        {
            [firstId.Value] = EncounterHusbandRole.Absent,
            [secondId.Value] = EncounterHusbandRole.Absent,
        };
        var facts = new List<Fact>
        {
            OpenFact("open-1", firstId, scene: 1, step: 5, wife: "wife1", other: "other1"),
            FrameFact("frame-1", firstId, scene: 1, revision: 0, "policy-1", step: 5, actBudget: 3),
            MakeFact("act-1", SceneBoundary.IntimacyStepFactType, 5,
                ("a", "wife1"), ("b", "other1"), ("code", "1c"), ("scene", 1m),
                (EncounterFrame.Args.Encounter, firstId.Value),
                (EncounterBudgetAccountant.BudgetCostArg, 2m)),
            OpenFact("open-2", secondId, scene: 2, step: 6, wife: "wife2", other: "other2"),
            FrameFact("frame-2", secondId, scene: 2, revision: 0, "policy-2", step: 6, actBudget: 4),
            MakeFact("act-2a", SceneBoundary.IntimacyStepFactType, 6,
                ("a", "wife2"), ("b", "other2"), ("code", "1c"), ("scene", 2m),
                (EncounterFrame.Args.Encounter, secondId.Value),
                (EncounterBudgetAccountant.BudgetCostArg, 1m)),
            MakeFact("act-2b", SceneBoundary.IntimacyStepFactType, 7,
                ("a", "wife2"), ("b", "other2"), ("code", "2a"), ("scene", 2m),
                (EncounterFrame.Args.Encounter, secondId.Value),
                (EncounterBudgetAccountant.BudgetCostArg, 2m)),
        };

        var bothOpen = ActiveEncounterRegistry.Build(facts, agents, headStepIndex: 7, maxOtherMen: 2, roles);
        Assert.Equal(2, bothOpen.Count);
        Assert.Equal(firstId, bothOpen[0].EncounterId);
        Assert.Equal(2, bothOpen[0].ActsLanded);
        Assert.Equal(secondId, bothOpen[1].EncounterId);
        Assert.Equal(3, bothOpen[1].ActsLanded);

        facts.Add(MakeFact("close-1", SceneBoundary.CloseFactType, 8,
            ("a", "wife1"), ("b", "other1"), ("participants", "wife1;other1"),
            ("scene", 1m), ("reason", SceneBoundary.DeclaredReason),
            (EncounterFrame.Args.Encounter, firstId.Value)));

        var afterFirstClosed = ActiveEncounterRegistry.Build(facts, agents, headStepIndex: 8, maxOtherMen: 2, roles);
        var remaining = Assert.Single(afterFirstClosed);
        Assert.Equal(secondId, remaining.EncounterId);
        Assert.Equal(3, remaining.ActsLanded);
    }

    [Fact]
    public void C4_WorldAndSoloHusbandBeat_LeaveOpenEncounterIntact_AndResolveHusbandRoleWithoutFallback()
    {
        var agents = new Dictionary<string, AgentRuntime>(StringComparer.Ordinal)
        {
            ["wife"] = DramaFixtures.Agent("wife", DramaRoles.Wife, location: "room"),
            ["other"] = DramaFixtures.Agent("other", DramaRoles.Other, location: "room"),
            ["husband"] = DramaFixtures.Agent("husband", DramaRoles.Husband, location: "hall"),
        };
        var id = EncounterId.ForOpening(5, 1);
        var facts = new List<Fact>
        {
            OpenFact("open-1", id, scene: 1, step: 5),
            FrameFact("frame-r0", id, scene: 1, revision: 0, "policy.public.covered.brief", step: 5, actBudget: 3,
                setting: EncounterSetting.Public,
                exposure: EncounterExposure.Covered,
                husbandRole: EncounterHusbandRole.Outsider),
            MakeFact("act-5", SceneBoundary.IntimacyStepFactType, 5,
                ("a", "wife"), ("b", "other"), ("code", "1c"), ("scene", 1m),
                (EncounterFrame.Args.Encounter, id.Value),
                (EncounterBudgetAccountant.BudgetCostArg, 2m)),
        };

        var before = Assert.Single(ActiveEncounterRegistry.ValidateCommittedState(
            facts,
            agents,
            headStepIndex: 5,
            maxOtherMen: 1,
            expectedEncounterId: id));

        var seq = 0;
        var worldResult = SceneBoundary.Apply(new SceneBoundaryRequest(
            StateFacts: facts,
            StepFacts:
            [
                MakeFact("world-6", "world-event", 6, ("event", "music-changes")),
                MakeFact("husband-6", "husband-solo-beat", 6, ("agent", "husband")),
            ],
            Locations: new Dictionary<string, string?>(StringComparer.Ordinal)
            {
                ["wife"] = "room",
                ["other"] = "room",
                ["husband"] = "hall",
            },
            Moves: [],
            RoleBindings: new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [DramaRoles.Husband] = "husband",
            },
            SatietyExpression: null,
            SatietyView: null,
            EndsEncounter: false,
            StepIndex: 6,
            ClockMinute: 360,
            NextFactId: () => $"world-{++seq}",
            SceneLocationId: "hall",
            EncounterId: id,
            AgentRuntimes: agents,
            MaxOtherMen: 1));

        Assert.Empty(worldResult.NewFacts);
        var committed = facts.Concat(worldResult.StepFacts).ToList();
        var after = Assert.Single(ActiveEncounterRegistry.ValidateCommittedState(
            committed,
            agents,
            headStepIndex: 6,
            maxOtherMen: 1,
            expectedEncounterId: id));

        Assert.Equal(before.EncounterId, after.EncounterId);
        Assert.Equal(before.Frame, after.Frame);
        Assert.Equal(EncounterHusbandRole.Outsider, after.Participants.HusbandRole);
        Assert.Equal(2, after.ActsLanded);
    }

    [Fact]
    public void C4_JoinAndPartialLeave_AppendSuccessorFramesOnSameEncounterId()
    {
        var agents = new Dictionary<string, AgentRuntime>(StringComparer.Ordinal)
        {
            ["wife"] = DramaFixtures.Agent("wife", DramaRoles.Wife, location: "room"),
            ["other"] = DramaFixtures.Agent("other", DramaRoles.Other, location: "room"),
            ["other2"] = DramaFixtures.Agent("other2", DramaRoles.Other, location: "room"),
        };
        var id = EncounterId.ForOpening(5, 1);
        var facts = new List<Fact>
        {
            OpenFact("open-1", id, scene: 1, step: 5),
            FrameFact("frame-r0", id, scene: 1, revision: 0, "policy.private.some.one", step: 5, actBudget: 3,
                allowPartialDepartureContinuation: true),
            MakeFact("act-5", SceneBoundary.IntimacyStepFactType, 5,
                ("a", "wife"), ("b", "other"), ("code", "1c"), ("scene", 1m),
                (EncounterFrame.Args.Encounter, id.Value),
                (EncounterBudgetAccountant.BudgetCostArg, 1m)),
            MakeFact("join-6", ActiveEncounterRegistry.JoinedFactType, 6,
                ("agent", "other2"), ("by", "wife"), ("path", "invitation"), ("scene", 1m),
                (EncounterFrame.Args.Encounter, id.Value)),
            FrameFact("frame-r1", id, scene: 1, revision: 1, "policy.private.some.shared", step: 6, actBudget: 4,
                otherManBand: EncounterOtherManBand.Multiple,
                finishPolicy: EncounterFinishPolicy.AllActiveMenMustFinish,
                allowPartialDepartureContinuation: true),
            MakeFact("act-6", SceneBoundary.IntimacyStepFactType, 6,
                ("a", "wife"), ("b", "other2"), ("code", "3a"), ("scene", 1m),
                (EncounterFrame.Args.Encounter, id.Value),
                (EncounterBudgetAccountant.BudgetCostArg, 2m)),
            MakeFact("leave-7", ActiveEncounterRegistry.LeftFactType, 7,
                ("agent", "other"), ("reason", "departed"), ("scene", 1m),
                (EncounterFrame.Args.Encounter, id.Value)),
            FrameFact("frame-r2", id, scene: 1, revision: 2, "policy.private.some.one", step: 7, actBudget: 3,
                otherManBand: EncounterOtherManBand.One,
                finishPolicy: EncounterFinishPolicy.SingleFinishEnds,
                allowPartialDepartureContinuation: true),
        };

        var encounter = Assert.Single(ActiveEncounterRegistry.Build(
            facts,
            agents,
            headStepIndex: 7,
            maxOtherMen: 2,
            new Dictionary<string, EncounterHusbandRole>(StringComparer.Ordinal)
            {
                [id.Value] = EncounterHusbandRole.Absent,
            }));

        Assert.Equal(id, encounter.EncounterId);
        Assert.Equal(2, encounter.Frame.MaterialChangeSeq);
        Assert.True(encounter.Participants.ActiveOtherManIds.SetEquals(["other2"]));
        Assert.True(encounter.Participants.DepartedOtherManIds.SetEquals(["other"]));
        Assert.Equal(3, encounter.ActsLanded);
    }

    [Fact]
    public void C4_SameStepSecondOpen_ThrowsCfg003()
    {
        var agents = new Dictionary<string, AgentRuntime>(StringComparer.Ordinal)
        {
            ["wife"] = DramaFixtures.Agent("wife", DramaRoles.Wife, location: "room"),
            ["other"] = DramaFixtures.Agent("other", DramaRoles.Other, location: "room"),
            ["wife2"] = DramaFixtures.Agent("wife2", DramaRoles.Wife, location: "room"),
            ["other2"] = DramaFixtures.Agent("other2", DramaRoles.Other, location: "room"),
        };
        var collidingId = EncounterId.ForOpening(5, 1);

        var duplicateOpenError = Assert.Throws<DramaConfigurationException>(() => ActiveEncounterRegistry.Build(
            [
                OpenFact("open-first", collidingId, scene: 1, step: 5, wife: "wife", other: "other"),
                OpenFact("open-second", collidingId, scene: 1, step: 5, wife: "wife2", other: "other2"),
            ],
            agents,
            headStepIndex: 5,
            maxOtherMen: 2,
            new Dictionary<string, EncounterHusbandRole>(StringComparer.Ordinal)
            {
                [collidingId.Value] = EncounterHusbandRole.Absent,
            }));
        Assert.Equal("DRAMA-CFG-003", duplicateOpenError.Code);

        var seq = 0;
        var sameStepApplyError = Assert.Throws<DramaConfigurationException>(() => SceneBoundary.Apply(
            new SceneBoundaryRequest(
                StateFacts: [],
                StepFacts:
                [
                    MakeFact("act-a", SceneBoundary.IntimacyStepFactType, 5, ("a", "wife"), ("b", "other"), ("code", "1c")),
                    MakeFact("act-b", SceneBoundary.IntimacyStepFactType, 5, ("a", "wife2"), ("b", "other2"), ("code", "1c")),
                ],
                Locations: new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    ["wife"] = "room",
                    ["other"] = "room",
                    ["wife2"] = "room",
                    ["other2"] = "room",
                },
                Moves: [],
                RoleBindings: new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    [DramaRoles.Wife] = "wife",
                    [DramaRoles.Other] = "other",
                },
                SatietyExpression: null,
                SatietyView: null,
                EndsEncounter: false,
                StepIndex: 5,
                ClockMinute: 300,
                NextFactId: () => $"same-step-{++seq}",
                SceneLocationId: "room",
                EncounterId: collidingId,
                AgentRuntimes: agents,
                MaxOtherMen: 2)));
        Assert.Equal("DRAMA-CFG-003", sameStepApplyError.Code);
    }

    [Fact]
    public void C4_DurableEncounterIdIsolation_PreventsSceneNumberCollisionAcrossReaders()
    {
        var firstId = EncounterId.ForOpening(5, 1);
        var secondId = EncounterId.ForOpening(6, 1);
        var facts = new List<Fact>
        {
            FrameFact("frame-first", firstId, scene: 1, revision: 0, "policy-first", step: 5, actBudget: 3),
            FrameFact("frame-second", secondId, scene: 1, revision: 0, "policy-second", step: 6, actBudget: 5),
            SpeechMode.ToFact("speech-first", Speech(firstId, 1), "Engine", clockMinute: 300, stepIndex: 5),
            SpeechMode.ToFact("speech-second", Speech(secondId, 3), "Engine", clockMinute: 360, stepIndex: 6),
            MakeFact("act-first", SceneBoundary.IntimacyStepFactType, 5,
                ("a", "wife"), ("b", "other"), ("code", "1c"), ("scene", 1m),
                (EncounterFrame.Args.Encounter, firstId.Value),
                (EncounterBudgetAccountant.BudgetCostArg, 2m)),
            MakeFact("act-second", SceneBoundary.IntimacyStepFactType, 6,
                ("a", "wife2"), ("b", "other2"), ("code", "1c"), ("scene", 1m),
                (EncounterFrame.Args.Encounter, secondId.Value),
                (EncounterBudgetAccountant.BudgetCostArg, 1m)),
        };

        Assert.Equal("policy-first", EncounterFrame.LatestFor(facts, firstId)!.PolicyId);
        Assert.Equal("policy-second", EncounterFrame.LatestFor(facts, secondId)!.PolicyId);
        Assert.Equal(1, SpeechMode.LatestFor(facts, firstId, "wife")!.VocalBaseline);
        Assert.Equal(3, SpeechMode.LatestFor(facts, secondId, "wife")!.VocalBaseline);
        Assert.Equal(2, EncounterBudgetAccountant.ActsLanded(facts, firstId));
        Assert.Equal(1, EncounterBudgetAccountant.ActsLanded(facts, secondId));
    }

    [Fact]
    public void Build_IgnoresProseProvenanceIntimacySteps_OnWeightedAndNonActBeats()
    {
        var agents = Agents();
        var weightedId = EncounterId.ForOpening(5, 1);
        var weightedFacts = new List<Fact>
        {
            OpenFact("open-weighted", weightedId, scene: 1, step: 5),
            FrameFact("frame-weighted", weightedId, scene: 1, revision: 0, "policy-weighted", step: 5, actBudget: 3),
            MakeFact("engine-act-5", SceneBoundary.IntimacyStepFactType, 5,
                ("a", "wife"), ("b", "other"), ("code", "1c"), ("scene", 1m),
                (EncounterFrame.Args.Encounter, weightedId.Value),
                (EncounterBudgetAccountant.BudgetCostArg, 2m)),
            MakeFact("prose-act-5", SceneBoundary.IntimacyStepFactType, 5,
                ("a", "wife"), ("b", "other"), ("code", "1d"), ("scene", 1m),
                (EncounterFrame.Args.Encounter, weightedId.Value)) with { Provenance = FactProvenance.Prose },
            MakeFact("prose-non-act-6", SceneBoundary.IntimacyStepFactType, 6,
                ("a", "wife"), ("b", "other"), ("code", "2a"), ("scene", 1m),
                (EncounterFrame.Args.Encounter, weightedId.Value)) with { Provenance = FactProvenance.Prose },
        };

        var weightedEncounter = Assert.Single(ActiveEncounterRegistry.Build(
            weightedFacts,
            agents,
            headStepIndex: 6,
            maxOtherMen: 1,
            new Dictionary<string, EncounterHusbandRole>(StringComparer.Ordinal)
            {
                [weightedId.Value] = EncounterHusbandRole.Absent,
            }));
        Assert.Equal(2, weightedEncounter.ActsLanded);

        var proseOnlyId = EncounterId.ForOpening(7, 1);
        var proseOnlyFacts = new List<Fact>
        {
            OpenFact("open-prose-only", proseOnlyId, scene: 1, step: 7),
            FrameFact("frame-prose-only", proseOnlyId, scene: 1, revision: 0, "policy-prose-only", step: 7, actBudget: 3),
            MakeFact("prose-only-8", SceneBoundary.IntimacyStepFactType, 8,
                ("a", "wife"), ("b", "other"), ("code", "2a"), ("scene", 1m),
                (EncounterFrame.Args.Encounter, proseOnlyId.Value)) with { Provenance = FactProvenance.Prose },
        };

        var proseOnlyEncounter = Assert.Single(ActiveEncounterRegistry.Build(
            proseOnlyFacts,
            agents,
            headStepIndex: 8,
            maxOtherMen: 1,
            new Dictionary<string, EncounterHusbandRole>(StringComparer.Ordinal)
            {
                [proseOnlyId.Value] = EncounterHusbandRole.Absent,
            }));
        Assert.Equal(0, proseOnlyEncounter.ActsLanded);
    }

    [Fact]
    public void ValidateCommittedState_RejectsOpenEncounterMissingFrameOrAxes_NeverGuessesOutsider()
    {
        var agents = new Dictionary<string, AgentRuntime>(StringComparer.Ordinal)
        {
            ["wife"] = DramaFixtures.Agent("wife", DramaRoles.Wife, location: "room"),
            ["other"] = DramaFixtures.Agent("other", DramaRoles.Other, location: "room"),
            ["husband"] = DramaFixtures.Agent("husband", DramaRoles.Husband, location: "hall"),
        };
        var id = EncounterId.ForOpening(5, 1);

        var missingFrameError = Assert.Throws<DramaConfigurationException>(() => ActiveEncounterRegistry.ValidateCommittedState(
            [OpenFact("open-no-frame", id, scene: 1, step: 5)],
            agents,
            headStepIndex: 5,
            maxOtherMen: 1,
            expectedEncounterId: id));
        Assert.Equal("DRAMA-CFG-003", missingFrameError.Code);
        Assert.Contains("resolved axes", missingFrameError.Message, StringComparison.Ordinal);

        var frameWithoutAxes = new EncounterFrame(
            EncounterNumber: 1,
            SceneNumber: 1,
            SituationKind: ActSituationKind.Brief,
            DurationIntent: DurationIntentKind.Ordinary,
            PolicyId: "policy.no.axes",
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
            EncounterId: id,
            MaterialChangeSeq: 0,
            Axes: null);
        var missingAxesError = Assert.Throws<DramaConfigurationException>(() => ActiveEncounterRegistry.ValidateCommittedState(
            [
                OpenFact("open-no-axes", id, scene: 1, step: 5),
                EncounterFrame.ToFact("frame-no-axes", frameWithoutAxes, 1m, StateCommitter.Provenance, 300, 5),
            ],
            agents,
            headStepIndex: 5,
            maxOtherMen: 1,
            expectedEncounterId: id));
        Assert.Equal("DRAMA-CFG-003", missingAxesError.Code);
        Assert.Contains("resolved axes", missingAxesError.Message, StringComparison.Ordinal);
    }

    private static Fact OpenFact(
        string id,
        EncounterId encounterId,
        int scene,
        int step,
        string wife = "wife",
        string other = "other")
        => MakeFact(
            id,
            SceneBoundary.OpenFactType,
            step,
            (EncounterFrame.Args.Encounter, encounterId.Value),
            ("a", wife),
            ("b", other),
            ("scene", (decimal)scene));

    private static Fact FrameFact(
        string id,
        EncounterId encounterId,
        int scene,
        int revision,
        string policy,
        int step,
        int actBudget = 2,
        EncounterSetting setting = EncounterSetting.Private,
        EncounterExposure exposure = EncounterExposure.None,
        EncounterHusbandRole husbandRole = EncounterHusbandRole.Absent,
        EncounterOtherManBand otherManBand = EncounterOtherManBand.One,
        EncounterFinishPolicy finishPolicy = EncounterFinishPolicy.SingleFinishEnds,
        bool allowPartialDepartureContinuation = false)
    {
        var frame = new EncounterFrame(
            EncounterNumber: scene,
            SceneNumber: scene,
            SituationKind: ActSituationKind.Brief,
            DurationIntent: DurationIntentKind.Ordinary,
            PolicyId: policy,
            ActBudget: actBudget,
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
            Axes: new EncounterAxes(setting, exposure, husbandRole, EncounterTime.Some,
                EncounterOrigin.Spontaneous, otherManBand),
            MaterialContext: "room|wife;other",
            FinishPolicy: finishPolicy,
            AllowPartialDepartureContinuation: allowPartialDepartureContinuation,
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
