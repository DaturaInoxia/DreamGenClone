using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-521: a facade contact act that opens the encounter used the room's cover reading, but that reading was never
/// written into state. The facade-only beats read cover/cover-change; these tests pin the bridge and its boundaries.
/// </summary>
public sealed class FacadeCoverTests
{
    private const string Wife = "wife-id";
    private const string Other = "other-id";
    private const string Other2 = "other2-id";
    private const string Husband = "husband-id";

    private static readonly IReadOnlyDictionary<string, string> Bindings =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["wife"] = Wife,
            ["other"] = Other,
        };

    private static readonly RoomSightline Sightline =
        new("living-room.hearth-couch", "the long couch at the hearth", "living-room.couch-back-hearth",
            "the long couch's back", "sofa", "partial", "heads over the back; hands and lap hidden");

    [Fact]
    public void TheOpeningFacadeAct_RecordsTheCoverChangeAndConcealment()
    {
        var effects = FacadeCover.Effects(
            Bindings,
            Sightline,
            sceneNumber: 1,
            opensScene: true,
            actLanded: true,
            facadeContactAct: true,
            facts: []);

        Assert.Collection(
            effects,
            effect => Assert.Equal("fact('cover', {a: wife, b: other, kind: 'sofa', scope: 'facade'}, channel: 'Private')", effect),
            effect => Assert.Equal(
                "fact('cover-change', {a: wife, b: other, to: 'sofa', how: 'taken', scene: 1, scope: 'facade'}, channel: 'Public')",
                effect),
            effect => Assert.Equal("set(dyad(wife, other).concealment, 50)", effect));
    }

    [Fact]
    public void ANonOpeningBeat_DoesNotWriteTheCover()
    {
        Assert.Empty(FacadeCover.Effects(Bindings, Sightline, sceneNumber: 1, opensScene: false, actLanded: true,
            facadeContactAct: true, facts: []));
    }

    [Fact]
    public void AnUnlandedOpeningAct_DoesNotWriteTheCover()
    {
        Assert.Empty(FacadeCover.Effects(Bindings, Sightline, sceneNumber: 1, opensScene: true, actLanded: false,
            facadeContactAct: true, facts: []));
    }

    [Fact]
    public void ANonFacadeAct_DoesNotWriteTheCover()
    {
        Assert.Empty(FacadeCover.Effects(Bindings, Sightline, sceneNumber: 1, opensScene: true, actLanded: true,
            facadeContactAct: false, facts: []));
    }

    [Fact]
    public void AnExistingPairCover_IsNotOverwritten()
    {
        var facts = new[]
        {
            new Fact(
                "f-cover",
                "cover",
                new SortedDictionary<string, object>(StringComparer.Ordinal)
                {
                    ["a"] = Wife,
                    ["b"] = Other,
                    ["kind"] = "table",
                },
                "Engine",
                "Private",
                Truth: true,
                ClockMinute: 0,
                StepIndex: 1,
                IsMilestone: false,
                PlannedCheckId: null,
                EvidenceSpan: null),
        };

        Assert.Empty(FacadeCover.Effects(Bindings, Sightline, sceneNumber: 1, opensScene: true, actLanded: true,
            facadeContactAct: true, facts: facts));
    }

    [Fact]
    public void AFacadeScopedCover_IsNotTheBriefCover_WhileAnOrdinaryCoverIs()
    {
        Assert.True(FacadeCover.IsFacadeScopedCover([CoverFact("facade")], Wife, Other));
        Assert.False(FacadeCover.IsFacadeScopedCover([CoverFact(null)], Wife, Other));
    }

    private static Fact CoverFact(string? scope)
    {
        var args = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["a"] = Wife,
            ["b"] = Other,
            ["kind"] = "sofa",
        };
        if (scope is not null)
        {
            args["scope"] = scope;
        }

        return new Fact(
            "f-cover",
            "cover",
            args,
            "Engine",
            "Private",
            Truth: true,
            ClockMinute: 0,
            StepIndex: 1,
            IsMilestone: false,
            PlannedCheckId: null,
            EvidenceSpan: null);
    }

    [Fact]
    public void TheCouchCoverKind_IsThePartialCoverTheRoomGraphNames()
    {
        Assert.Equal(CoverLift.Partial, FrameBands.LiftOf("sofa"));
    }

    [Fact]
    public void ASightlineWithoutACoverKind_FailsLoudly()
    {
        var sightline = Sightline with { ZoneKind = string.Empty };

        Assert.Throws<DramaConfigurationException>(() =>
            FacadeCover.Effects(Bindings, sightline, sceneNumber: 1, opensScene: true, actLanded: true,
                facadeContactAct: true, facts: []));
    }

    [Fact]
    public void ThreePersonOpeningFacadeAct_WritesSortedParticipants_AndConcealmentForBothOtherMen()
    {
        var trioBindings = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [DramaRoles.Wife] = Wife,
            [DramaRoles.Other] = Other,
            ["other2"] = Other2,
        };

        var effects = FacadeCover.Effects(
            trioBindings,
            Sightline,
            sceneNumber: 1,
            opensScene: true,
            actLanded: true,
            facadeContactAct: true,
            facts: []);

        Assert.Collection(
            effects,
            effect => Assert.Equal(
                "fact('cover', {a: wife, b: other, participants: 'other-id;other2-id;wife-id', kind: 'sofa', scope: 'facade'}, channel: 'Private')",
                effect),
            effect => Assert.Equal(
                "fact('cover-change', {a: wife, b: other, to: 'sofa', how: 'taken', scene: 1, scope: 'facade'}, channel: 'Public')",
                effect),
            effect => Assert.Equal("set(dyad(wife, other).concealment, 50)", effect),
            effect => Assert.Equal("set(dyad(wife, other2).concealment, 50)", effect));

        // Execute the emitted CEL effects against real DramaState to prove end-to-end parsing, evaluation,
        // participant-set concealment, and facade-scope recognition for BOTH (wife, other) and (wife, other2).
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent(Wife, DramaRoles.Wife),
                DramaFixtures.Agent(Other, DramaRoles.Other),
                DramaFixtures.Agent(Other2, "other2"),
                DramaFixtures.Agent(Husband, DramaRoles.Husband),
            ],
            dyads:
            [
                new DyadRuntime(Wife, Other, null, new SortedDictionary<string, decimal>(StringComparer.Ordinal) { ["concealment"] = 0m }),
                new DyadRuntime(Wife, Other2, null, new SortedDictionary<string, decimal>(StringComparer.Ordinal) { ["concealment"] = 0m }),
            ]);
        var celBindings = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            [DramaRoles.Wife] = Wife,
            [DramaRoles.Other] = Other,
            ["other2"] = Other2,
        };
        var parsed = effects.Select(CelParser.Parse).ToList();
        var delta = CelEffects.Apply(
            parsed,
            DramaFixtures.View(state),
            celBindings,
            new EffectContext(StepIndex: 1, ClockMinute: 1200, Provenance: "Engine", NextFactId: DramaFixtures.FactIds()),
            DimensionRegistry.ResolveNumericSpec);

        Assert.Contains(delta.DimensionUpdates, update => update.Path == $"dyad.{Other}|{Wife}.concealment" && update.After == 50m);
        Assert.Contains(delta.DimensionUpdates, update => update.Path == $"dyad.{Other2}|{Wife}.concealment" && update.After == 50m);

        var concealment = ConcealmentState.InForce(delta.NewFacts);
        Assert.True(concealment.SharesGroupWith(Wife, Other));
        Assert.True(concealment.SharesGroupWith(Wife, Other2));
        Assert.True(concealment.SharesGroupWith(Other, Other2));
        Assert.False(concealment.Perceives(Husband, Other2));

        Assert.True(FacadeCover.IsFacadeScopedCover(delta.NewFacts, Wife, Other));
        Assert.True(FacadeCover.IsFacadeScopedCover(delta.NewFacts, Wife, Other2));
        Assert.False(FacadeCover.IsFacadeScopedCover(delta.NewFacts, Wife, Husband));

        Assert.True(FacadeCover.HasCoverInForce(delta.NewFacts, Wife, Other));
        Assert.True(FacadeCover.HasCoverInForce(delta.NewFacts, Wife, Other2));
        Assert.False(FacadeCover.HasCoverInForce(delta.NewFacts, Wife, Husband));

        // Existing 3-person cover is not overwritten on a subsequent call.
        Assert.Empty(FacadeCover.Effects(
            trioBindings,
            Sightline,
            sceneNumber: 1,
            opensScene: true,
            actLanded: true,
            facadeContactAct: true,
            facts: delta.NewFacts));

        // Releasing all 3 participants clears both IsFacadeScopedCover and HasCoverInForce.
        var releasedFacts = delta.NewFacts
            .Append(new Fact(
                "f-release",
                "cover",
                new SortedDictionary<string, object>(StringComparer.Ordinal)
                {
                    ["a"] = Wife,
                    ["b"] = Other,
                    ["participants"] = $"{Other};{Other2};{Wife}",
                    ["kind"] = "none",
                },
                "Engine",
                "Private",
                Truth: true,
                ClockMinute: 1205,
                StepIndex: 2,
                IsMilestone: false,
                PlannedCheckId: null,
                EvidenceSpan: null))
            .ToList();

        Assert.False(FacadeCover.IsFacadeScopedCover(releasedFacts, Wife, Other));
        Assert.False(FacadeCover.IsFacadeScopedCover(releasedFacts, Wife, Other2));
        Assert.False(FacadeCover.HasCoverInForce(releasedFacts, Wife, Other));
        Assert.False(FacadeCover.HasCoverInForce(releasedFacts, Wife, Other2));
    }

    [Fact]
    public void BoundAudienceHusband_IsExcludedByDefault_AndIncludedOnlyWhenExplicitlyRequested()
    {
        var withHusband = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [DramaRoles.Wife] = Wife,
            [DramaRoles.Other] = Other,
            [DramaRoles.Husband] = Husband,
        };

        // Default: audience husband is NOT put under the pair's cover (output stays 2-person byte-identical).
        var defaultEffects = FacadeCover.Effects(
            withHusband,
            Sightline,
            sceneNumber: 1,
            opensScene: true,
            actLanded: true,
            facadeContactAct: true,
            facts: []);

        Assert.Collection(
            defaultEffects,
            effect => Assert.Equal("fact('cover', {a: wife, b: other, kind: 'sofa', scope: 'facade'}, channel: 'Private')", effect),
            effect => Assert.Equal(
                "fact('cover-change', {a: wife, b: other, to: 'sofa', how: 'taken', scene: 1, scope: 'facade'}, channel: 'Public')",
                effect),
            effect => Assert.Equal("set(dyad(wife, other).concealment, 50)", effect));

        // Explicit opt-in for a participating husband includes him in participants.
        var participantHusbandEffects = FacadeCover.Effects(
            withHusband,
            Sightline,
            sceneNumber: 1,
            opensScene: true,
            actLanded: true,
            facadeContactAct: true,
            facts: [],
            includeHusband: true);

        Assert.Collection(
            participantHusbandEffects,
            effect => Assert.Equal(
                "fact('cover', {a: wife, b: other, participants: 'husband-id;other-id;wife-id', kind: 'sofa', scope: 'facade'}, channel: 'Private')",
                effect),
            effect => Assert.Equal(
                "fact('cover-change', {a: wife, b: other, to: 'sofa', how: 'taken', scene: 1, scope: 'facade'}, channel: 'Public')",
                effect),
            effect => Assert.Equal("set(dyad(wife, other).concealment, 50)", effect));
    }

    [Fact]
    public void ExistingTwoPersonCover_DoesNotSuppressThreePersonFacadeCover()
    {
        var trioBindings = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [DramaRoles.Wife] = Wife,
            [DramaRoles.Other] = Other,
            ["other2"] = Other2,
        };
        var existingPairCover = new[] { CoverFact("facade") };

        var effects = FacadeCover.Effects(
            trioBindings,
            Sightline,
            sceneNumber: 1,
            opensScene: true,
            actLanded: true,
            facadeContactAct: true,
            facts: existingPairCover);

        Assert.Equal(4, effects.Count);
        Assert.Contains("participants: 'other-id;other2-id;wife-id'", effects[0], StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(SceneBoundary.SatietyReason)]
    [InlineData(SceneBoundary.InterruptionReason)]
    public void OpeningFacadeCover_IsReleasedWhenSceneBoundaryClosesEncounter(string expectedReason)
    {
        var effects = FacadeCover.Effects(
            Bindings,
            Sightline,
            sceneNumber: 1,
            opensScene: true,
            actLanded: true,
            facadeContactAct: true,
            facts: []);

        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent(Wife, DramaRoles.Wife, location: DramaFixtures.LivingRoom),
                DramaFixtures.Agent(Other, DramaRoles.Other, location: DramaFixtures.LivingRoom),
                DramaFixtures.Agent(Husband, DramaRoles.Husband, location: DramaFixtures.LivingRoom),
            ],
            dyads:
            [
                new DyadRuntime(Wife, Other, null, new SortedDictionary<string, decimal>(StringComparer.Ordinal) { ["concealment"] = 0m }),
            ]);
        var celBindings = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            [DramaRoles.Wife] = Wife,
            [DramaRoles.Other] = Other,
        };
        var delta = CelEffects.Apply(
            effects.Select(CelParser.Parse).ToList(),
            DramaFixtures.View(state),
            celBindings,
            new EffectContext(StepIndex: 1, ClockMinute: 1200, Provenance: StateCommitter.Provenance, NextFactId: DramaFixtures.FactIds()),
            DimensionRegistry.ResolveNumericSpec);

        var locations = new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            [Wife] = DramaFixtures.LivingRoom,
            [Other] = DramaFixtures.LivingRoom,
            [Husband] = DramaFixtures.LivingRoom,
        };
        var nextId = 0;
        var openStepFacts = new List<Fact>
        {
            new(
                "act-open",
                SceneBoundary.IntimacyStepFactType,
                new SortedDictionary<string, object>(StringComparer.Ordinal)
                {
                    ["a"] = Wife,
                    ["b"] = Other,
                    ["code"] = "1f",
                },
                StateCommitter.Provenance,
                FactChannels.Private,
                Truth: true,
                ClockMinute: 1200,
                StepIndex: 1,
                IsMilestone: false,
                PlannedCheckId: null,
                EvidenceSpan: null),
        };
        openStepFacts.AddRange(delta.NewFacts);

        var opened = SceneBoundary.Apply(new SceneBoundaryRequest(
            [],
            openStepFacts,
            locations,
            [],
            Bindings,
            SatietyExpression: null,
            SatietyView: null,
            EndsEncounter: false,
            StepIndex: 1,
            ClockMinute: 1200,
            NextFactId: () => $"fc-{++nextId}",
            SceneLocationId: DramaFixtures.LivingRoom));

        var afterOpen = opened.StepFacts.Concat(opened.NewFacts).ToList();
        Assert.True(ConcealmentState.InForce(afterOpen).IsConcealed(Wife));
        Assert.True(ConcealmentState.InForce(afterOpen).IsConcealed(Other));
        Assert.True(FacadeCover.IsFacadeScopedCover(afterOpen, Wife, Other));

        var closeStepFacts = expectedReason == SceneBoundary.SatietyReason
            ? new List<Fact>
            {
                new(
                    "fin-close",
                    SceneBoundary.FinishFactType,
                    new SortedDictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["a"] = Other,
                        ["b"] = Wife,
                        ["place"] = "On Stomach",
                        ["act"] = "manual",
                    },
                    StateCommitter.Provenance,
                    FactChannels.Private,
                    Truth: true,
                    ClockMinute: 1205,
                    StepIndex: 2,
                    IsMilestone: false,
                    PlannedCheckId: null,
                    EvidenceSpan: null),
            }
            : new List<Fact>
            {
                new(
                    "disc-close",
                    SceneBoundary.DiscoveredFactType,
                    new SortedDictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["a"] = Wife,
                        ["b"] = Other,
                    },
                    StateCommitter.Provenance,
                    FactChannels.Private,
                    Truth: true,
                    ClockMinute: 1205,
                    StepIndex: 2,
                    IsMilestone: false,
                    PlannedCheckId: null,
                    EvidenceSpan: null),
            };

        var closed = SceneBoundary.Apply(new SceneBoundaryRequest(
            afterOpen,
            closeStepFacts,
            locations,
            [],
            Bindings,
            SatietyExpression: null,
            SatietyView: null,
            EndsEncounter: false,
            StepIndex: 2,
            ClockMinute: 1205,
            NextFactId: () => $"fc-{++nextId}",
            SceneLocationId: DramaFixtures.LivingRoom));

        var closeFact = Assert.Single(closed.NewFacts, fact => fact.FactTypeId == SceneBoundary.CloseFactType);
        Assert.Equal(expectedReason, closeFact.Args["reason"]);
        var releaseFact = Assert.Single(closed.NewFacts, fact => fact.FactTypeId == ConcealmentState.DyadCoverFactType);
        Assert.Equal(ConcealmentState.NoCover, releaseFact.Args["kind"]);

        var afterClose = afterOpen.Concat(closed.StepFacts).Concat(closed.NewFacts).ToList();
        var concealment = ConcealmentState.InForce(afterClose);
        Assert.False(concealment.IsConcealed(Wife));
        Assert.False(concealment.IsConcealed(Other));
        Assert.False(FacadeCover.HasCoverInForce(afterClose, Wife, Other));
        Assert.False(FacadeCover.IsFacadeScopedCover(afterClose, Wife, Other));
    }

    [Fact]
    public void ThreePersonFacadeCover_IsReleasedForAllThreeParticipants_WhenSceneCloses()
    {
        var trioBindings = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [DramaRoles.Wife] = Wife,
            [DramaRoles.Other] = Other,
            ["other2"] = Other2,
        };
        var effects = FacadeCover.Effects(
            trioBindings,
            Sightline,
            sceneNumber: 1,
            opensScene: true,
            actLanded: true,
            facadeContactAct: true,
            facts: []);

        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent(Wife, DramaRoles.Wife, location: DramaFixtures.LivingRoom),
                DramaFixtures.Agent(Other, DramaRoles.Other, location: DramaFixtures.LivingRoom),
                DramaFixtures.Agent(Other2, "other2", location: DramaFixtures.LivingRoom),
                DramaFixtures.Agent(Husband, DramaRoles.Husband, location: DramaFixtures.LivingRoom),
            ],
            dyads:
            [
                new DyadRuntime(Wife, Other, null, new SortedDictionary<string, decimal>(StringComparer.Ordinal) { ["concealment"] = 0m }),
                new DyadRuntime(Wife, Other2, null, new SortedDictionary<string, decimal>(StringComparer.Ordinal) { ["concealment"] = 0m }),
            ]);
        var celBindings = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            [DramaRoles.Wife] = Wife,
            [DramaRoles.Other] = Other,
            ["other2"] = Other2,
        };
        var delta = CelEffects.Apply(
            effects.Select(CelParser.Parse).ToList(),
            DramaFixtures.View(state),
            celBindings,
            new EffectContext(StepIndex: 1, ClockMinute: 1200, Provenance: StateCommitter.Provenance, NextFactId: DramaFixtures.FactIds()),
            DimensionRegistry.ResolveNumericSpec);

        var locations = new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            [Wife] = DramaFixtures.LivingRoom,
            [Other] = DramaFixtures.LivingRoom,
            [Other2] = DramaFixtures.LivingRoom,
            [Husband] = DramaFixtures.LivingRoom,
        };
        var nextId = 0;
        var openStepFacts = new List<Fact>
        {
            new(
                "group-open",
                SceneBoundary.GroupFactType,
                new SortedDictionary<string, object>(StringComparer.Ordinal)
                {
                    ["a"] = Wife,
                    ["b"] = Other,
                    ["c"] = Other2,
                },
                StateCommitter.Provenance,
                FactChannels.Private,
                Truth: true,
                ClockMinute: 1200,
                StepIndex: 1,
                IsMilestone: false,
                PlannedCheckId: null,
                EvidenceSpan: null),
            new(
                "act-open",
                SceneBoundary.IntimacyStepFactType,
                new SortedDictionary<string, object>(StringComparer.Ordinal)
                {
                    ["a"] = Wife,
                    ["b"] = Other,
                    ["code"] = "1f",
                },
                StateCommitter.Provenance,
                FactChannels.Private,
                Truth: true,
                ClockMinute: 1200,
                StepIndex: 1,
                IsMilestone: false,
                PlannedCheckId: null,
                EvidenceSpan: null),
        };
        openStepFacts.AddRange(delta.NewFacts);

        var opened = SceneBoundary.Apply(new SceneBoundaryRequest(
            [],
            openStepFacts,
            locations,
            [],
            trioBindings,
            SatietyExpression: null,
            SatietyView: null,
            EndsEncounter: false,
            StepIndex: 1,
            ClockMinute: 1200,
            NextFactId: () => $"fc3-{++nextId}",
            SceneLocationId: DramaFixtures.LivingRoom));

        var afterOpen = opened.StepFacts.Concat(opened.NewFacts).ToList();
        var openConcealment = ConcealmentState.InForce(afterOpen);
        Assert.True(openConcealment.IsConcealed(Wife));
        Assert.True(openConcealment.IsConcealed(Other));
        Assert.True(openConcealment.IsConcealed(Other2));

        var closed = SceneBoundary.Apply(new SceneBoundaryRequest(
            afterOpen,
            [],
            locations,
            [],
            trioBindings,
            SatietyExpression: null,
            SatietyView: null,
            EndsEncounter: true,
            StepIndex: 2,
            ClockMinute: 1205,
            NextFactId: () => $"fc3-{++nextId}",
            SceneLocationId: DramaFixtures.LivingRoom));

        var release = Assert.Single(closed.NewFacts, fact => fact.FactTypeId == ConcealmentState.DyadCoverFactType);
        Assert.Equal(ConcealmentState.NoCover, release.Args["kind"]);
        Assert.Equal(Wife, release.Args["a"]);
        Assert.Equal($"{Other};{Other2};{Wife}", release.Args[ConcealmentState.ParticipantsArg]);

        var afterClose = afterOpen.Concat(closed.StepFacts).Concat(closed.NewFacts).ToList();
        var closedConcealment = ConcealmentState.InForce(afterClose);
        Assert.False(closedConcealment.IsConcealed(Wife));
        Assert.False(closedConcealment.IsConcealed(Other));
        Assert.False(closedConcealment.IsConcealed(Other2));
        Assert.False(FacadeCover.HasCoverInForce(afterClose, Wife, Other));
        Assert.False(FacadeCover.HasCoverInForce(afterClose, Wife, Other2));
        Assert.False(FacadeCover.IsFacadeScopedCover(afterClose, Wife, Other));
        Assert.False(FacadeCover.IsFacadeScopedCover(afterClose, Wife, Other2));
    }
}
