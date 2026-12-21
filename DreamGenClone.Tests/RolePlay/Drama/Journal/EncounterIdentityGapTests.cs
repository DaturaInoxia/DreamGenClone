using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Journal;

/// <summary>
/// Phase 0A (D-527 Gate C4): the current open/frame facts have a global scene number and, at best, per-pair scenes —
/// no durable `EncounterId`. These tests assert the required id/successor-frame contract and therefore fail against the
/// old model. The world-beat case is a preserved control. The future ActiveEncounterRegistry must replace these with
/// its production path; do not infer `enc:<step>:<scene>` from absent fields.
/// </summary>
public sealed class EncounterIdentityGapTests
{
    private const string Wife = "wife-1";
    private const string Dean = "dean-1";
    private const string Sam = "sam-1";
    private const string Husband = "husband-1";
    private const string Room = "room-1";

    [Fact]
    public void C4_DisjointOpenEncounters_CarryDistinctDurableEncounterIds()
    {
        var first = OpenPair(Dean, step: 5);
        var second = OpenPair(Sam, step: 6);
        var deanOpen = Assert.Single(first.NewFacts, fact => fact.FactTypeId == SceneBoundary.OpenFactType);
        var samOpen = Assert.Single(second.NewFacts, fact => fact.FactTypeId == SceneBoundary.OpenFactType);

        Assert.True(TryEncounterId(deanOpen, out var deanId));
        Assert.True(TryEncounterId(samOpen, out var samId));
        Assert.NotEqual(deanId, samId);
    }

    [Fact]
    public void Control_A_WorldBeat_DoesNotMutateAnOpenScene()
    {
        var opened = OpenPair(Dean, step: 5);
        var world = Apply(
            opened.NewFacts.Concat(opened.StepFacts).ToList(),
            [NonEncounterFact("world", "party-continues")],
            step: 6);

        Assert.Empty(world.NewFacts);
    }

    [Fact]
    public void C4_Join_AppendsSuccessorFrameForTheSameEncounterId()
    {
        var opened = OpenPair(Dean, step: 5);
        var open = Assert.Single(opened.NewFacts, fact => fact.FactTypeId == SceneBoundary.OpenFactType);
        Assert.True(TryEncounterId(open, out var encounterId));

        var joined = Apply(
            opened.NewFacts.Concat(opened.StepFacts).ToList(),
            [
                EncounterFact("join", SceneBoundary.GroupFactType, ("a", Wife), ("b", Dean), ("c", Sam)),
                EncounterFact("act", SceneBoundary.IntimacyStepFactType, ("a", Wife), ("b", Dean), ("code", "1c")),
            ],
            step: 6);

        Assert.DoesNotContain(joined.NewFacts, fact =>
            fact.FactTypeId == SceneBoundary.OpenFactType
            && string.Equals(TryId(fact), encounterId, StringComparison.Ordinal));
        var successor = Assert.Single(joined.NewFacts, fact => fact.FactTypeId == EncounterFrame.FactType);
        Assert.Equal(encounterId, TryId(successor));
    }

    [Fact]
    public void C4_TwoOpensAtTheSameStep_HaveDistinctDurableIds()
    {
        var first = OpenPair(Dean, step: 5);
        var second = Apply(
            first.NewFacts.Concat(first.StepFacts).ToList(),
            [EncounterFact("act2", SceneBoundary.IntimacyStepFactType, ("a", Wife), ("b", Sam), ("code", "1c"))],
            step: 5);
        var firstOpen = Assert.Single(first.NewFacts, fact => fact.FactTypeId == SceneBoundary.OpenFactType);
        var secondOpens = second.NewFacts.Where(fact => fact.FactTypeId == SceneBoundary.OpenFactType).ToList();

        Assert.True(TryEncounterId(firstOpen, out var firstId));
        Assert.NotEmpty(secondOpens);
        Assert.All(secondOpens, fact =>
        {
            Assert.True(TryEncounterId(fact, out var secondId));
            Assert.NotEqual(firstId, secondId);
        });
    }

    [Fact]
    public void C4_FrameReader_CannotCollideOnSceneNumberAlone()
    {
        var first = new EncounterFrame(
            EncounterNumber: 51,
            SceneNumber: 1,
            SituationKind: ActSituationKind.Brief,
            DurationIntent: DurationIntentKind.Ordinary,
            PolicyId: "policy-a",
            ActBudget: 2,
            FinishAllowed: true,
            BudgetReason: "first",
            StartRungMode: StartRungMode.Any,
            LocationPolicy: EncounterLocationPolicy.CurrentOnly,
            RouteRequired: false,
            MayRouteToPrivate: true,
            PrivacyFloor: 50m,
            OpenSceneLocationId: Room,
            CurrentLocationId: Room,
            RouteDestinationId: null,
            RouteCompletedAtStep: null);
        var second = first with { EncounterNumber = 52, PolicyId = "policy-b", BudgetReason = "second" };
        var factA = EncounterFrame.ToFact("frame-a", first, 1m, "Engine", 300, 5);
        var factB = EncounterFrame.ToFact("frame-b", second, 1m, "Engine", 300, 5);

        // Both frames are legal under the old reader and share scene number 1. A durable encounter id must be part of
        // the fact and frame contract; the legacy numeric `encounter` is not that durable id.
        Assert.True(TryEncounterId(factA, out var firstId));
        Assert.True(TryEncounterId(factB, out var secondId));
        Assert.NotEqual(firstId, secondId);
        Assert.NotEqual(EncounterFrame.FromFact(factA)!.EncounterNumber, EncounterFrame.FromFact(factB)!.EncounterNumber);
    }

    private static bool TryEncounterId(Fact fact, out string id)
    {
        id = string.Empty;
        if (!fact.Args.TryGetValue("encounter", out var value)) return false;
        if (value is not string text || string.IsNullOrWhiteSpace(text)) return false;
        id = text;
        return true;
    }

    private static string? TryId(Fact fact) =>
        fact.Args.TryGetValue("encounter", out var value) && value is string text ? text : null;

    private static SceneBoundaryResult OpenPair(string other, int step) => Apply(
        [],
        [EncounterFact("act-" + step, SceneBoundary.IntimacyStepFactType, ("a", Wife), ("b", other), ("code", "1c"))],
        step);

    private static SceneBoundaryResult Apply(
        IReadOnlyList<Fact> prior,
        IReadOnlyList<Fact> stepFacts,
        int step)
    {
        var id = 0;
        return SceneBoundary.Apply(new SceneBoundaryRequest(
            prior,
            stepFacts,
            new Dictionary<string, string?>(StringComparer.Ordinal)
            {
                [Wife] = Room,
                [Dean] = Room,
                [Sam] = Room,
                [Husband] = Room,
            },
            [],
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = Wife,
                ["other"] = step == 5 ? Dean : Sam,
                ["other2"] = Sam,
                ["husband"] = Husband,
            },
            null,
            null,
            EndsEncounter: false,
            StepIndex: step,
            ClockMinute: 300,
            NextFactId: () => "boundary-" + (++id),
            SceneLocationId: Room,
            ScenePlace: null,
            AgentRoles: new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [Wife] = "wife",
                [Dean] = "other",
                [Sam] = "other2",
                [Husband] = "husband",
            },
            PendingFrame: null));
    }

    private static Fact EncounterFact(
        string id,
        string type,
        params (string Key, object Value)[] args)
    {
        var values = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (key, value) in args)
        {
            values[key] = value;
        }

        return new Fact(id, type, values, "Engine", "Private", true, 300, 1, false, null, null);
    }

    private static Fact NonEncounterFact(string id, string type) => EncounterFact(id, type);
}