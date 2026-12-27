using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.RolePlay.Drama;

namespace DreamGenClone.Tests.RolePlay.Drama.Journal;

public sealed class EncounterIdentityGapTests
{
    private const string Room = "room-1";
    private const string Wife = "wife-1";
    private const string Dean = "dean-1";
    private const string Sam = "sam-1";
    private const string OtherWife = "wife-2";
    private const string OtherMan = "other-1";

    [Fact]
    public void C4_DisjointEncounters_ResolveAndCloseIndependentlyThroughSceneBoundary()
    {
        var agents = Agents(
            Wife, DramaRoles.Wife,
            Dean, DramaRoles.Other,
            OtherWife, DramaRoles.Wife,
            OtherMan, DramaRoles.Other);
        var first = OpenPair([], Wife, Dean, step: 5);
        var second = Apply(
            AllFacts(first),
            [Fact("act-6", SceneBoundary.RouteOpenerFactType, 6, ("a", OtherWife), ("b", OtherMan))],
            step: 6,
            agents,
            boundWife: OtherWife,
            boundOther: OtherMan);

        var active = ActiveEncounterRegistry.Build(
            AllFacts(first).Concat(AllFacts(second)).ToList(),
            agents,
            headStepIndex: 6,
            maxOtherMen: 2,
            HusbandRoles(EncounterId.ForOpening(5, 1), EncounterId.ForOpening(6, 2)));

        Assert.Equal(2, active.Count);
        Assert.Equal(["enc:5:1", "enc:6:2"], active.Select(encounter => encounter.EncounterId.Value));
        // D-589: the route beat OPENS the encounter, so a beat that only commits the route lands no acts of its own.
        Assert.All(active, encounter => Assert.Equal(0, encounter.ActsLanded));

        var separated = Apply(
            AllFacts(first).Concat(AllFacts(second)).ToList(),
            [],
            step: 7,
            agents,
            boundWife: OtherWife,
            boundOther: OtherMan,
            locations: new Dictionary<string, string?>(StringComparer.Ordinal)
            {
                [Wife] = "room-a",
                [Dean] = "room-b",
                [OtherWife] = Room,
                [OtherMan] = Room,
            });
        var afterClose = ActiveEncounterRegistry.Build(
            AllFacts(first).Concat(AllFacts(second)).Concat(AllFacts(separated)).ToList(),
            agents,
            headStepIndex: 7,
            maxOtherMen: 2,
            HusbandRoles(EncounterId.ForOpening(5, 1), EncounterId.ForOpening(6, 2)));

        var remaining = Assert.Single(afterClose);
        Assert.Equal("enc:6:2", remaining.EncounterId.Value);
        // D-589: the encounter opened on its route beat, so the only beat inside it committed the route, not an act.
        Assert.Equal(0, remaining.ActsLanded);
    }

    [Fact]
    public void C4_WorldBeat_DoesNotMutateOrRelocateAnOpenEncounter()
    {
        const string husband = "husband-1";
        var agents = Agents(
            Wife, DramaRoles.Wife,
            Dean, DramaRoles.Other,
            husband, DramaRoles.Husband);
        var opened = OpenPair([], Wife, Dean, step: 5);
        var before = Assert.Single(ActiveEncounterRegistry.Build(
            AllFacts(opened),
            agents,
            headStepIndex: 5,
            maxOtherMen: 1,
            EncounterRoles((EncounterId.ForOpening(5, 1), EncounterHusbandRole.Outsider))));
        var world = Apply(
            AllFacts(opened),
            [
                Fact("world-6", "world-event", 6, ("event", "party-continues")),
                Fact("husband-6", "husband-solo-beat", 6, ("agent", husband)),
            ],
            step: 6,
            agents,
            boundWife: Wife,
            boundOther: Dean);
        var after = Assert.Single(ActiveEncounterRegistry.Build(
            AllFacts(opened).Concat(AllFacts(world)).ToList(),
            agents,
            headStepIndex: 6,
            maxOtherMen: 1,
            EncounterRoles((EncounterId.ForOpening(5, 1), EncounterHusbandRole.Outsider))));

        Assert.Empty(world.NewFacts);
        Assert.Equal(before.EncounterId, after.EncounterId);
        Assert.Equal(before.Frame, after.Frame);
        Assert.Equal(before.Participants.ActiveOtherManIds, after.Participants.ActiveOtherManIds);
        Assert.Equal(before.ActsLanded, after.ActsLanded);
    }

    [Fact]
    public void C4_JoinAndPartialLeave_KeepOneEncounterAndAdvanceItsFrameRevision()
    {
        var agents = Agents(Wife, DramaRoles.Wife, Dean, DramaRoles.Other, Sam, DramaRoles.Other);
        var opened = OpenPair([], Wife, Dean, step: 5);
        var id = EncounterId.ForOpening(5, 1);
        var openingFrame = Assert.Single(AllFacts(opened).Where(fact => fact.FactTypeId == EncounterFrame.FactType));
        var frame = EncounterFrame.FromFact(openingFrame)!;
        var joinedBoundary = Apply(
            AllFacts(opened),
            [MembershipFact("joined-6", ActiveEncounterRegistry.JoinedFactType, wife: Wife, other: Dean, agent: Sam, step: 6)],
            step: 6,
            agents,
            boundWife: Wife,
            boundOther: Dean,
            materialChangeFrames: MaterialChangeFrames(id, frame with { PolicyId = "policy-after-join" }));
        var joined = Assert.Single(joinedBoundary.StepFacts);
        Assert.Equal(id.Value, joined.Args[EncounterFrame.Args.Encounter]);
        var joinFrame = Assert.Single(joinedBoundary.NewFacts.Where(fact => fact.FactTypeId == EncounterFrame.FactType));
        var leftBoundary = Apply(
            AllFacts(opened).Concat(AllFacts(joinedBoundary)).ToList(),
            [MembershipFact("left-7", ActiveEncounterRegistry.LeftFactType, wife: Wife, other: Dean, agent: Dean, step: 7)],
            step: 7,
            agents,
            boundWife: Wife,
            boundOther: Dean,
            materialChangeFrames: MaterialChangeFrames(id, frame with { PolicyId = "policy-after-partial-leave" }));
        var left = Assert.Single(leftBoundary.StepFacts);
        Assert.Equal(id.Value, left.Args[EncounterFrame.Args.Encounter]);
        var leaveFrame = Assert.Single(leftBoundary.NewFacts.Where(fact => fact.FactTypeId == EncounterFrame.FactType));
        var facts = AllFacts(opened)
            .Concat(AllFacts(joinedBoundary))
            .Concat(AllFacts(leftBoundary))
            .ToList();

        var active = Assert.Single(ActiveEncounterRegistry.Build(
            facts,
            agents,
            headStepIndex: 7,
            maxOtherMen: 2,
            HusbandRoles(id)));

        Assert.Equal(id, active.EncounterId);
        Assert.Equal(2, active.Frame.MaterialChangeSeq);
        Assert.Equal("policy-after-partial-leave", active.Frame.PolicyId);
        Assert.True(active.Participants.ActiveOtherManIds.SetEquals([Sam]));
        Assert.True(active.Participants.DepartedOtherManIds.SetEquals([Dean]));
        Assert.Equal(id.Value, joinFrame.Args[EncounterFrame.Args.Encounter]);
        Assert.Equal(1m, joinFrame.Args[EncounterFrame.Args.MaterialChangeSeq]);
        Assert.Equal(id.Value, leaveFrame.Args[EncounterFrame.Args.Encounter]);
        Assert.Equal(2m, leaveFrame.Args[EncounterFrame.Args.MaterialChangeSeq]);
    }

    [Fact]
    public void C4_JoinWithoutAuthoredPath_FailsAsInvalidCommittedLifecycle()
    {
        var agents = Agents(Wife, DramaRoles.Wife, Dean, DramaRoles.Other, Sam, DramaRoles.Other);
        var opened = OpenPair([], Wife, Dean, step: 5);
        var id = EncounterId.ForOpening(5, 1);
        var frame = EncounterFrame.FromFact(
            Assert.Single(AllFacts(opened).Where(fact => fact.FactTypeId == EncounterFrame.FactType)))!;
        var joined = Apply(
            AllFacts(opened),
            [MembershipFact("joined-6", ActiveEncounterRegistry.JoinedFactType, Wife, Dean, Sam, step: 6)],
            step: 6,
            agents,
            boundWife: Wife,
            boundOther: Dean,
            materialChangeFrames: MaterialChangeFrames(id, frame with { PolicyId = "policy-after-join" }));
        var facts = AllFacts(opened).Concat(AllFacts(joined)).ToList();
        var joinedFactIndex = facts.FindIndex(fact => fact.FactTypeId == ActiveEncounterRegistry.JoinedFactType);
        var joinedFact = facts[joinedFactIndex];
        var args = new SortedDictionary<string, object>(joinedFact.Args, StringComparer.Ordinal);
        args.Remove("path");
        facts[joinedFactIndex] = joinedFact with { Args = args };

        var error = Assert.Throws<DramaConfigurationException>(() => ActiveEncounterRegistry.Build(
            facts,
            agents,
            headStepIndex: 6,
            maxOtherMen: 2,
            HusbandRoles(id)));

        Assert.Equal("DRAMA-CFG-003", error.Code);
        Assert.Contains("path", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void C4_MembershipChangeWithoutResolvedSuccessorFrame_FailsExplicitly()
    {
        var agents = Agents(Wife, DramaRoles.Wife, Dean, DramaRoles.Other, Sam, DramaRoles.Other);
        var opened = OpenPair([], Wife, Dean, step: 5);

        var error = Assert.Throws<DramaConfigurationException>(() => Apply(
            AllFacts(opened),
            [MembershipFact("joined-6", ActiveEncounterRegistry.JoinedFactType, wife: Wife, other: Dean, agent: Sam, step: 6)],
            step: 6,
            agents,
            boundWife: Wife,
            boundOther: Dean));

        Assert.Equal("DRAMA-CFG-003", error.Code);
    }

    [Fact]
    public void C4_V2MembershipChangeWithoutPlanIdentity_FailsExplicitly()
    {
        var agents = Agents(Wife, DramaRoles.Wife, Dean, DramaRoles.Other, Sam, DramaRoles.Other);
        var opened = OpenPair([], Wife, Dean, step: 5);
        var id = EncounterId.ForOpening(5, 1);
        var frame = EncounterFrame.FromFact(
            Assert.Single(opened.NewFacts.Where(fact => fact.FactTypeId == EncounterFrame.FactType)))!;

        var error = Assert.Throws<DramaConfigurationException>(() => Apply(
            AllFacts(opened),
            [MembershipFact("joined-6", ActiveEncounterRegistry.JoinedFactType, wife: Wife, other: Dean, agent: Sam, step: 6)],
            step: 6,
            agents,
            boundWife: Wife,
            boundOther: Dean,
            materialChangeFrames: MaterialChangeFrames(id, frame),
            omitPlanEncounterId: true));

        Assert.Equal("DRAMA-CFG-003", error.Code);
    }

    [Fact]
    public void C4_EachSameStepMembershipChangeWritesItsOwnSequentialFrameRevision()
    {
        var third = "third-man-1";
        var agents = Agents(
            Wife, DramaRoles.Wife,
            Dean, DramaRoles.Other,
            Sam, DramaRoles.Other,
            third, DramaRoles.Other);
        var opened = OpenPair([], Wife, Dean, step: 5);
        var id = EncounterId.ForOpening(5, 1);
        var frame = EncounterFrame.FromFact(
            Assert.Single(AllFacts(opened).Where(fact => fact.FactTypeId == EncounterFrame.FactType)))!;
        var joined = Apply(
            AllFacts(opened),
            [
                MembershipFact("joined-sam", ActiveEncounterRegistry.JoinedFactType, Wife, Dean, Sam, step: 6),
                MembershipFact("joined-third", ActiveEncounterRegistry.JoinedFactType, Wife, Dean, third, step: 6),
            ],
            step: 6,
            agents,
            boundWife: Wife,
            boundOther: Dean,
            materialChangeFrames: MaterialChangeFrames(
                id,
                frame with { PolicyId = "policy-after-first-join" },
                frame with { PolicyId = "policy-after-second-join" }));

        var successorFrames = joined.NewFacts
            .Where(fact => fact.FactTypeId == EncounterFrame.FactType)
            .Select(EncounterFrame.FromFact)
            .ToList();
        Assert.Equal(
            new int?[] { 1, 2 },
            successorFrames.Select(successor => successor!.MaterialChangeSeq));

        var active = Assert.Single(ActiveEncounterRegistry.Build(
            AllFacts(opened).Concat(AllFacts(joined)).ToList(),
            agents,
            headStepIndex: 6,
            maxOtherMen: 3,
            HusbandRoles(id)));
        // D-589: the opening beat committed the route, not an act, so no act has landed yet.
        Assert.Equal(0, active.ActsLanded);
        Assert.Equal(2, active.Frame.MaterialChangeSeq);
        Assert.True(active.Participants.ActiveOtherManIds.SetEquals([Dean, Sam, third]));
    }

    [Fact]
    public void C4_SecondOpeningOnTheSameStepGetsADistinctDeterministicId()
    {
        var agents = Agents(
            Wife, DramaRoles.Wife,
            Dean, DramaRoles.Other,
            OtherWife, DramaRoles.Wife,
            OtherMan, DramaRoles.Other);
        var first = OpenPair([], Wife, Dean, step: 5);
        var second = Apply(
            AllFacts(first),
            [Fact("act-5-second", SceneBoundary.RouteOpenerFactType, 5, ("a", OtherWife), ("b", OtherMan))],
            step: 5,
            agents,
            boundWife: OtherWife,
            boundOther: OtherMan);

        var opens = AllFacts(first).Concat(AllFacts(second))
            .Where(fact => fact.FactTypeId == SceneBoundary.OpenFactType)
            .ToList();
        Assert.Equal(2, opens.Count);
        Assert.Equal(["enc:5:1", "enc:5:2"], opens.Select(fact => fact.Args[EncounterFrame.Args.Encounter]));
    }

    [Fact]
    public void C4_SceneScopedActAndFinishFactsCarryTheirOpeningEncounterId()
    {
        var agents = Agents(Wife, DramaRoles.Wife, Dean, DramaRoles.Other);
        var opened = Apply(
            [],
            [
                Fact("act-5", SceneBoundary.IntimacyStepFactType, 5, ("a", Wife), ("b", Dean), ("code", "1c")),
                Fact("finish-5", SceneBoundary.FinishFactType, 5, ("a", Dean), ("b", Wife), ("in-act", 1m)),
                Fact("cover-5", "cover", 5, ("a", Wife), ("b", Dean), ("kind", "lap")),
            ],
            5,
            agents,
            boundWife: Wife,
            boundOther: Dean,
            pendingSpeechModes:
            [
                new SpeechMode(
                    SceneNumber: 0,
                    AgentId: Wife,
                    VocalBaseline: 1,
                    ExplicitBaseline: 1,
                    Adoration: SpeechAdoration.None,
                    HusbandReference: SpeechHusbandReference.None,
                    VocalDraw: 0.1m,
                    ExplicitDraw: 0.1m),
            ]);
        var id = EncounterId.ForOpening(5, 1);

        var open = Assert.Single(opened.NewFacts.Where(fact => fact.FactTypeId == SceneBoundary.OpenFactType));
        var act = Assert.Single(opened.StepFacts.Where(fact => fact.FactTypeId == SceneBoundary.IntimacyStepFactType));
        var frame = Assert.Single(opened.NewFacts.Where(fact => fact.FactTypeId == EncounterFrame.FactType));
        var finish = Assert.Single(opened.StepFacts.Where(fact => fact.FactTypeId == SceneBoundary.FinishFactType));
        var cover = Assert.Single(opened.StepFacts.Where(fact => fact.FactTypeId == "cover"));
        var speech = Assert.Single(opened.NewFacts.Where(fact => fact.FactTypeId == SpeechMode.FactType));

        Assert.Equal(id.Value, open.Args[EncounterFrame.Args.Encounter]);
        Assert.Equal(id.Value, act.Args[EncounterFrame.Args.Encounter]);
        Assert.Equal(id.Value, finish.Args[EncounterFrame.Args.Encounter]);
        Assert.Equal(id.Value, cover.Args[EncounterFrame.Args.Encounter]);
        Assert.Equal(id.Value, frame.Args[EncounterFrame.Args.Encounter]);
        Assert.Equal(0m, frame.Args[EncounterFrame.Args.MaterialChangeSeq]);
        Assert.Equal(id.Value, speech.Args[SpeechMode.Args.Encounter]);
        Assert.Single(ActiveEncounterRegistry.Build(
            AllFacts(opened), agents, headStepIndex: 5, maxOtherMen: 1, HusbandRoles(id)));
    }

    private static SceneBoundaryResult OpenPair(
        IReadOnlyList<Fact> stateFacts,
        string wife,
        string other,
        int step)
    {
        var agents = Agents(wife, DramaRoles.Wife, other, DramaRoles.Other);
        return Apply(
            stateFacts,
            [Fact("act-" + step, SceneBoundary.RouteOpenerFactType, step, ("a", wife), ("b", other))],
            step,
            agents,
            boundWife: wife,
            boundOther: other);
    }

    private static SceneBoundaryResult Apply(
        IReadOnlyList<Fact> stateFacts,
        IReadOnlyList<Fact> stepFacts,
        int step,
        IReadOnlyDictionary<string, AgentRuntime> agents,
        string boundWife,
        string boundOther,
        IReadOnlyDictionary<string, string?>? locations = null,
        IReadOnlyList<SpeechMode>? pendingSpeechModes = null,
        IReadOnlyDictionary<string, IReadOnlyList<EncounterFrame>>? materialChangeFrames = null,
        bool omitPlanEncounterId = false)
    {
        var nextId = 0;
        var pairState = SceneBoundary.PairState(stateFacts, boundWife, boundOther, step - 1);
        var encounterId = pairState.EncounterId;
        if (!pairState.IsOpen
            && stepFacts.Any(fact =>
                (string.Equals(fact.FactTypeId, SceneBoundary.RouteOpenerFactType, StringComparison.Ordinal)
                    || string.Equals(fact.FactTypeId, "cover", StringComparison.Ordinal)
                    || string.Equals(fact.FactTypeId, SceneBoundary.FinishFactType, StringComparison.Ordinal))
                && fact.Args.TryGetValue("a", out var a)
                && fact.Args.TryGetValue("b", out var b)
                && (string.Equals(a as string, boundWife, StringComparison.Ordinal)
                    || string.Equals(a as string, boundOther, StringComparison.Ordinal))
                && (string.Equals(b as string, boundWife, StringComparison.Ordinal)
                    || string.Equals(b as string, boundOther, StringComparison.Ordinal))))
        {
            var nextScene = stateFacts.Count(fact => fact.FactTypeId == SceneBoundary.OpenFactType) + 1;
            encounterId = EncounterId.ForOpening(step, nextScene);
        }

        return SceneBoundary.Apply(new SceneBoundaryRequest(
            stateFacts,
            stepFacts,
            locations ?? agents.Keys.ToDictionary(id => id, _ => (string?)Room, StringComparer.Ordinal),
            [],
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                [DramaRoles.Wife] = boundWife,
                [DramaRoles.Other] = boundOther,
            },
            null,
            null,
            EndsEncounter: false,
            StepIndex: step,
            ClockMinute: step * 60,
            NextFactId: () => $"boundary-{step}-{++nextId}",
            SceneLocationId: Room,
            AgentRoles: agents.ToDictionary(pair => pair.Key, pair => pair.Value.Role, StringComparer.Ordinal),
            PendingFrame: PendingFrame(Room, agents, boundWife, boundOther),
            PendingSpeechModes: pendingSpeechModes,
            MaterialChangeFrames: materialChangeFrames,
            EncounterId: omitPlanEncounterId ? null : encounterId,
            AgentRuntimes: agents,
            MaxOtherMen: agents.Values.Count(agent => DramaRoles.IsOtherMan(agent.Role))));
    }

    private static IReadOnlyDictionary<string, IReadOnlyList<EncounterFrame>> MaterialChangeFrames(
        EncounterId id,
        params EncounterFrame[] successors)
        => new Dictionary<string, IReadOnlyList<EncounterFrame>>(StringComparer.Ordinal)
        {
            [id.Value] = successors,
        };

    private static EncounterFrame PendingFrame(
        string room,
        IReadOnlyDictionary<string, AgentRuntime> agents,
        string wife,
        string other)
    {
        var hasHusband = agents.Values.Any(agent => string.Equals(agent.Role, DramaRoles.Husband, StringComparison.Ordinal));
        var setting = hasHusband ? EncounterSetting.Public : EncounterSetting.Private;
        var exposure = hasHusband ? EncounterExposure.Covered : EncounterExposure.None;
        var husbandRole = hasHusband ? EncounterHusbandRole.Outsider : EncounterHusbandRole.Absent;
        return new(
            EncounterNumber: 0,
            SceneNumber: 0,
            SituationKind: ActSituationKind.Brief,
            DurationIntent: DurationIntentKind.Ordinary,
            PolicyId: "policy.test",
            ActBudget: 2,
            FinishAllowed: true,
            BudgetReason: "fixture",
            StartRungMode: StartRungMode.Any,
            LocationPolicy: EncounterLocationPolicy.CurrentOnly,
            RouteRequired: false,
            MayRouteToPrivate: false,
            PrivacyFloor: 0m,
            OpenSceneLocationId: room,
            CurrentLocationId: room,
            RouteDestinationId: null,
            RouteCompletedAtStep: null,
            Axes: new EncounterAxes(
                setting,
                exposure,
                husbandRole,
                EncounterTime.Some,
                EncounterOrigin.Spontaneous,
                EncounterOtherManBand.One),
            MaterialContext: $"{room}|{wife};{other}",
            FinishPolicy: EncounterFinishPolicy.SingleFinishEnds,
            AllowPartialDepartureContinuation: true,
            Disposition: EncounterDisposition.Active);
    }

    private static IReadOnlyDictionary<string, AgentRuntime> Agents(params string[] idsAndRoles)
    {
        var agents = new Dictionary<string, AgentRuntime>(StringComparer.Ordinal);
        for (var index = 0; index < idsAndRoles.Length; index += 2)
        {
            var agent = DramaFixtures.Agent(idsAndRoles[index], idsAndRoles[index + 1], location: Room);
            agents.Add(agent.AgentId, agent);
        }

        return agents;
    }

    private static IReadOnlyDictionary<string, EncounterHusbandRole> HusbandRoles(params EncounterId[] ids)
        => ids.ToDictionary(id => id.Value, _ => EncounterHusbandRole.Absent, StringComparer.Ordinal);

    private static Fact MembershipFact(
        string id,
        string type,
        string wife,
        string other,
        string agent,
        int step)
    {
        var args = new List<(string Key, object Value)>
        {
            ("a", wife),
            ("b", other),
            ("agent", agent),
        };
        if (string.Equals(type, ActiveEncounterRegistry.JoinedFactType, StringComparison.Ordinal))
        {
            args.Add(("by", wife));
            args.Add(("path", "invitation"));
        }

        return Fact(id, type, step, args.ToArray());
    }

    private static IReadOnlyDictionary<string, EncounterHusbandRole> EncounterRoles(
        params (EncounterId Id, EncounterHusbandRole Role)[] roles)
        => roles.ToDictionary(pair => pair.Id.Value, pair => pair.Role, StringComparer.Ordinal);

    private static Fact Fact(string id, string type, int step, params (string Key, object Value)[] args)
    {
        var values = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (key, value) in args)
        {
            values.Add(key, value);
        }

        return new Fact(id, type, values, "Engine", "Private", true, step * 60, step, false, null, null);
    }

    private static IReadOnlyList<Fact> AllFacts(SceneBoundaryResult result)
        => result.StepFacts.Concat(result.NewFacts).ToList();
}
