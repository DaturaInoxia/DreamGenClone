using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama;
using DreamGenClone.Tests.RolePlay.Drama.Cel;

namespace DreamGenClone.Tests.RolePlay.Drama.Journal;

/// <summary>
/// S1b (FINISH-SYSTEM-DESIGN A.1, decisions 9/10/15): the derived scene boundary, proven as the ENGINE's writer — the
/// facts it writes, the pair-scoped guard that makes it idempotent, the scene stamp, and the edges the design names
/// (a finish with no open scene OPENS one and stamps it; a step that opens and finishes carries the NEW number).
/// <para>
/// The failure this fixes is measured, not hypothetical: both pinned S1 runs committed <c>boundary-asserted</c> within
/// ~15 beats and the finish family then starved for the rest of the night, because nothing wrote <c>scene-open</c> and
/// <c>world.scene.number</c> was therefore always 0.
/// </para>
/// </summary>
public sealed class SceneBoundaryTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Ken = "ken";
    private const string GuestRoom = "guest-room";
    private const string Garden = "garden";
    private const string PackRoot = "content/drama";

    [Theory]
    [InlineData(SceneBoundary.OpenFactType)]
    [InlineData(SceneBoundary.CloseFactType)]
    [InlineData(ActiveEncounterRegistry.JoinedFactType)]
    [InlineData(ActiveEncounterRegistry.LeftFactType)]
    [InlineData(EncounterFrame.FactType)]
    [InlineData(SceneBoundary.RouteOpenerFactType)]
    [InlineData(SceneBoundary.FinishFactType)]
    public void LiveProjection_RejectsMissingLifecycleIdentity_EvenWithoutABoundaryOrCast(string type)
    {
        // D-589: the route opener is not a lifecycle fact, so it carries no identity requirement; the others do.
        var fact = type == SceneBoundary.RouteOpenerFactType
            ? Fact("missing-id", type, ("a", Wife), ("b", Other))
            : Fact("missing-id", type, ("a", Wife), ("b", Other), ("scene", 1m));

        if (type != SceneBoundary.RouteOpenerFactType)
        {
            Assert.Equal("DRAMA-CFG-003", Assert.Throws<DreamGenClone.Domain.RolePlay.Drama.DramaConfigurationException>(
                () => SceneBoundary.PairState([fact], Wife, Other, 1)).Code);
            Assert.Equal("DRAMA-CFG-003", Assert.Throws<DreamGenClone.Domain.RolePlay.Drama.DramaConfigurationException>(
                () => SceneSelectionContext.For([fact], [], 2, DramaFixtures.PostEncounterPolicy())).Code);
        }

        Assert.False(SceneBoundary.PairState([fact], Wife, Other, 0).IsOpen);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("bad-id")]
    [InlineData(1)]
    public void LiveProjection_RejectsMalformedIdentity(object? value)
    {
        var fact = Fact("bad-id", SceneBoundary.OpenFactType,
            ("a", Wife), ("b", Other), ("scene", 1m), (EncounterFrame.Args.Encounter, value!));

        Assert.Equal("DRAMA-CFG-003", Assert.Throws<DreamGenClone.Domain.RolePlay.Drama.DramaConfigurationException>(
            () => SceneBoundary.PairState([fact], Wife, Other, 1)).Code);
    }

    [Fact]
    public void EmptyV2History_AndPreEncounterWarmUp_AreValidWithoutInventingAnIdentity()
    {
        Assert.False(SceneBoundary.PairState([], Wife, Other, 0).IsOpen);
        Assert.False(SceneBoundary.PairState(
            [Fact("warmup", SceneBoundary.RouteOpenerFactType, ("a", Wife), ("b", Other))],
            Wife, Other, 1).IsOpen);
        Assert.Null(SceneSelectionContext.For([], [], 1, DramaFixtures.PostEncounterPolicy()));
        // A scene-scoped boundary fact with no encounter identity is a configuration failure. D-589: the route opener
        // is not scene-scoped, so this reads the scene-scoped act instead.
        Assert.Equal("DRAMA-CFG-003", Assert.Throws<DreamGenClone.Domain.RolePlay.Drama.DramaConfigurationException>(
            () => SceneBoundary.PairState(
                [Fact("scoped-warmup", SceneBoundary.IntimacyStepFactType,
                    ("a", Wife), ("b", Other), ("code", "1c"), ("scene", 1m))], Wife, Other, 1)).Code);
    }

    [Fact]
    public void FirstRouteOpener_OpensOneScene_AndStampsTheFactWithIt()
    {
        // D-589: the ROUTE beat opens the scene. The act that follows plays inside it and is stamped with it.
        var step = new List<Fact>
        {
            Fact("f1", SceneBoundary.RouteOpenerFactType, ("a", Wife), ("b", Other)),
            Fact("f2", SceneBoundary.IntimacyStepFactType, ("a", Wife), ("b", Other), ("code", "1c")),
        };

        var result = Apply(step);

        var open = Assert.Single(result.NewFacts);
        Assert.Equal(SceneBoundary.OpenFactType, open.FactTypeId);
        Assert.Equal(1m, open.Args["scene"]);
        Assert.Equal(Wife, open.Args["a"]);
        Assert.Equal(Other, open.Args["b"]);
        Assert.Equal(FactChannels.Private, open.Channel);

        var stamped = result.StepFacts.Single(fact => fact.FactTypeId == SceneBoundary.IntimacyStepFactType);
        Assert.Equal(1m, stamped.Args["scene"]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void PairOpening_RejectsBlankBoundAdditionalParticipant(string missingId)
    {
        var step = new[] { Fact("act", SceneBoundary.RouteOpenerFactType, ("a", Wife), ("b", Other)) };
        var request = new SceneBoundaryRequest(
            [], step, new Dictionary<string, string?> { [Wife] = GuestRoom, [Other] = GuestRoom }, [],
            new Dictionary<string, string> { ["wife"] = Wife, ["other"] = Other, ["other2"] = missingId },
            null, null, false, 1, 301, () => "boundary");

        var error = Assert.Throws<DreamGenClone.Domain.RolePlay.Drama.DramaConfigurationException>(
            () => SceneBoundary.Apply(request));

        Assert.Equal("DRAMA-CFG-003", error.Code);
        Assert.Contains("other2", error.Message);
    }

    [Fact]
    public void SharedEncounter_EndingClosesEveryOpenPairAct()
    {
        const string sam = "sam";
        var roles = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [Wife] = "wife",
            [Other] = "other",
            [sam] = "other2",
        };
        var locations = new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            [Wife] = GuestRoom,
            [Other] = GuestRoom,
            [sam] = GuestRoom,
        };
        var opened = Apply(
            [
                Fact("group-open", SceneBoundary.GroupFactType, ("a", Wife), ("b", Other), ("c", sam)),
                Fact("group-route", SceneBoundary.RouteOpenerFactType, ("a", Wife), ("b", Other)),
                Fact(
                    "act-dean",
                    ActContinuity.InProgressFactType,
                    ("a", Wife),
                    ("b", Other),
                    ("code", "kiss"),
                    ("what", "a kiss"),
                    ("started", 1m)),
                Fact(
                    "act-sam",
                    ActContinuity.InProgressFactType,
                    ("a", Wife),
                    ("b", sam),
                    ("code", "kiss"),
                    ("what", "a kiss"),
                    ("started", 1m)),
            ],
            locations: locations,
            agentRoles: roles,
            pendingFrame: TestFrame());
        var ended = Apply(
            [],
            prior: [.. opened.NewFacts, .. opened.StepFacts],
            locations: locations,
            agentRoles: roles,
            endsEncounter: true,
            stepIndex: 2);

        var close = Assert.Single(ended.NewFacts, fact => fact.FactTypeId == SceneBoundary.CloseFactType);
        Assert.Equal(SceneBoundary.DeclaredReason, close.Args["reason"]);
        Assert.Equal(2, ended.NewFacts.Count(fact => fact.FactTypeId == ActContinuity.ClosedFactType));
    }

    [Theory]
    [InlineData(true, SceneBoundary.DeclaredReason)]
    [InlineData(false, SceneBoundary.InterruptionReason)]
    public void PairOpeningWithAdditionalParticipant_ClosesTheWholeEncounterInTheSameStep(
        bool declared, string expectedReason)
    {
        const string sam = "sam";
        var id = EncounterId.ForOpening(1, 1);
        var agents = new[] {
            DramaFixtures.Agent(Wife, "wife", location: GuestRoom),
            DramaFixtures.Agent(Other, "other", location: GuestRoom),
            DramaFixtures.Agent(sam, "other", location: GuestRoom),
        }.ToDictionary(agent => agent.AgentId, StringComparer.Ordinal);
        var step = new List<Fact>
        {
            // D-589: ONE route beat opens the encounter; the additional participant joins it, it does not open a second.
            Fact("dean-act", SceneBoundary.RouteOpenerFactType, ("a", Wife), ("b", Other)),
            Fact("dean-progress", ActContinuity.InProgressFactType,
                ("a", Wife), ("b", Other), ("code", "kiss"), ("what", "a kiss"), ("started", 1m)),
            Fact("sam-progress", ActContinuity.InProgressFactType,
                ("a", Wife), ("b", sam), ("code", "kiss"), ("what", "a kiss"), ("started", 1m)),
        };
        if (!declared)
            step.Add(Fact("discovery", SceneBoundary.DiscoveredFactType, ("a", Wife), ("b", sam)));
        var next = 0;
        var result = SceneBoundary.Apply(new SceneBoundaryRequest(
            [], step, agents.ToDictionary(item => item.Key, item => item.Value.LocationId), [],
            new Dictionary<string, string> { ["wife"] = Wife, ["other"] = Other, ["other2"] = sam },
            null, null, declared, 1, 301, () => $"boundary-{++next}", GuestRoom,
            PendingFrame: V2TestFrame(id),
            EncounterId: id, AgentRuntimes: agents, MaxOtherMen: 2));

        var open = Assert.Single(result.NewFacts, fact => fact.FactTypeId == SceneBoundary.OpenFactType);
        var close = Assert.Single(result.NewFacts, fact => fact.FactTypeId == SceneBoundary.CloseFactType);
        Assert.Equal(expectedReason, close.Args["reason"]);
        Assert.Equal(new[] { Wife, Other, sam }, ActiveEncounterRegistry.ParticipantIds(open));
        Assert.Equal(ActiveEncounterRegistry.ParticipantIds(open), ActiveEncounterRegistry.ParticipantIds(close));
        // D-589: the route opener is not a scene-scoped fact, so only the act-continuity facts are stamped.
        Assert.All(
            result.StepFacts.Where(fact => fact.FactTypeId == ActContinuity.InProgressFactType),
            fact =>
            {
                Assert.Equal(1m, fact.Args["scene"]);
                Assert.Equal(id.Value, fact.Args[EncounterFrame.Args.Encounter]);
            });
        var history = result.NewFacts.Concat(result.StepFacts).ToList();
        var closedActs = result.NewFacts.Where(fact => fact.FactTypeId == ActContinuity.ClosedFactType).ToList();
        Assert.Equal(2, closedActs.Count);
        Assert.Contains(closedActs, fact => Equals(fact.Args["b"], Other));
        Assert.Contains(closedActs, fact => Equals(fact.Args["b"], sam));
        Assert.False(SceneBoundary.PairState(history, Wife, Other, 1).IsOpen);
        Assert.False(SceneBoundary.PairState(history, Wife, sam, 1).IsOpen);
        Assert.Empty(ActiveEncounterRegistry.ValidateCommittedState(history, agents, 1, 2, id));
        var replay = SceneBoundary.Apply(new SceneBoundaryRequest(
            history, [], agents.ToDictionary(item => item.Key, item => item.Value.LocationId), [],
            new Dictionary<string, string> { ["wife"] = Wife, ["other"] = Other, ["other2"] = sam },
            null, null, true, 2, 302, () => $"replay-{++next}", GuestRoom));
        Assert.DoesNotContain(replay.NewFacts, fact => fact.FactTypeId == SceneBoundary.CloseFactType);
    }

    [Fact]
    public void Acts_PlayButNeverOpenTheEncounter_TheRouteOpenerDoes()
    {
        // D-589 (operator, 2026-12-27): an act never opens the encounter. 1a, 1b and 1c all play; only the route
        // opener (D-589: `slipped-away` / `cover`) opens the scene.
        var gaze = Apply([Fact("f1", SceneBoundary.IntimacyStepFactType, ("a", Wife), ("b", Other), ("code", "1a"))]);
        Assert.Empty(gaze.NewFacts);
        Assert.Single(gaze.StepFacts);

        var brush = Apply(
            [Fact("f2", SceneBoundary.IntimacyStepFactType, ("a", Wife), ("b", Other), ("code", "1b"))],
            prior: gaze.NewFacts.Concat(gaze.StepFacts).ToList());
        Assert.Empty(brush.NewFacts);

        var kiss = Apply(
            [Fact("f3", SceneBoundary.IntimacyStepFactType, ("a", Wife), ("b", Other), ("code", "1c"))],
            prior: gaze.NewFacts.Concat(gaze.StepFacts).Concat(brush.NewFacts).Concat(brush.StepFacts).ToList());
        Assert.Empty(kiss.NewFacts);

        var route = Apply(
            [Fact("f4", SceneBoundary.RouteOpenerFactType, ("a", Wife), ("b", Other))],
            prior: gaze.NewFacts.Concat(gaze.StepFacts).Concat(brush.NewFacts).Concat(brush.StepFacts)
                .Concat(kiss.NewFacts).Concat(kiss.StepFacts).ToList());
        var open = Assert.Single(route.NewFacts, fact => fact.FactTypeId == SceneBoundary.OpenFactType);
        Assert.Equal(1m, open.Args["scene"]);
    }

    /// <summary>
    /// D-379/D-379B: the opening beat's resolved frame is written as the SIBLING `encounter-frame` fact when the
    /// boundary opens the scene — stamped with the boundary's own scene number, with canonical string/numeric
    /// arguments (booleans 0/1). A beat that resolved no frame writes none.
    /// </summary>
    [Fact]
    public void ThePendingFrame_IsWrittenBesideTheSceneOpen_WithTheBoundarySceneNumber()
    {
        var frame = EncounterFrameResolver.Resolve(
            DramaFixtures.BudgetPolicyTable(),
            ActSituationKind.Brief,
            encounterNumber: 7,
            sceneNumber: 7,
            openSceneLocationId: Garden,
            currentLocationId: Garden);
        var step = new List<Fact> { Fact("f1", SceneBoundary.RouteOpenerFactType, ("a", Wife), ("b", Other)) };

        var result = Apply(step, pendingFrame: frame);

        var open = Assert.Single(result.NewFacts, fact => fact.FactTypeId == SceneBoundary.OpenFactType);
        var written = Assert.Single(result.NewFacts, fact => fact.FactTypeId == EncounterFrame.FactType);
        Assert.Equal(1m, written.Args[EncounterFrame.Args.Scene]);
        Assert.Equal(1m, written.Args[EncounterFrame.Args.Encounter]);
        Assert.Equal("actbudget.brief.ordinary", written.Args[EncounterFrame.Args.PolicyId]);
        Assert.Equal(2m, written.Args[EncounterFrame.Args.ActBudget]);
        Assert.Equal(1m, written.Args[EncounterFrame.Args.FinishAllowed]);
        Assert.Equal(Garden, written.Args[EncounterFrame.Args.OpenSceneLocationId]);
        Assert.Equal(Garden, written.Args[EncounterFrame.Args.CurrentLocationId]);
        // The reader reads the fact the writer wrote, with the boundary's scene number — not the plan's prediction (7).
        var read = EncounterFrame.FromFact(written);
        Assert.Equal(1, read!.SceneNumber);
        Assert.Equal(2, read.ActBudget);
        Assert.Equal(open.Args["scene"], written.Args[EncounterFrame.Args.Scene]);

        // A beat with no pending frame writes no frame fact.
        var bare = Apply([Fact("f2", SceneBoundary.RouteOpenerFactType, ("a", Wife), ("b", Other))], prior: result.NewFacts);
        Assert.DoesNotContain(bare.NewFacts, fact => fact.FactTypeId == EncounterFrame.FactType);
    }

    [Fact]
    public void RetriedStep_OpensExactlyOnce()
    {
        // A failed attempt commits NOTHING, so the retry starts from the same prior facts and the fact-store guard must
        // still produce exactly one scene-open. A re-commit of the same step (the open already in state) must not open a
        // second one either: "open only when count(open for pair) == count(close for pair)".
        var step = new List<Fact> { Fact("f1", SceneBoundary.RouteOpenerFactType, ("a", Wife), ("b", Other)) };
        var first = Apply(step);
        var second = Apply(step, prior: first.NewFacts);

        Assert.Single(first.NewFacts);
        Assert.Empty(second.NewFacts);
        Assert.Equal(1m, Assert.Single(first.NewFacts).Args["scene"]);
    }

    [Fact]
    public void TwoPairs_CountIndependently_AndASeparationClosesOnlyItsOwnPair()
    {
        var pairStep = new List<Fact>
        {
            Fact("f1", SceneBoundary.RouteOpenerFactType, ("a", Wife), ("b", Other)),
        };
        var first = Apply(pairStep);

        // A second pair opens the NEXT global ordinal (the identity is global, the open state is pair-scoped).
        var otherPair = new List<Fact>
        {
            Fact("f2", SceneBoundary.RouteOpenerFactType, ("a", Ken), ("b", "guest-1")),
        };
        var bothPairs = new Dictionary<string, string?>
        {
            [Wife] = GuestRoom,
            [Other] = GuestRoom,
            [Ken] = GuestRoom,
            ["guest-1"] = GuestRoom,
        };
        var second = Apply(otherPair, prior: first.NewFacts, locations: bothPairs);

        Assert.Equal(2m, Assert.Single(second.NewFacts).Args["scene"]);

        // Ken's pair separates: only THAT scene closes, and it closes at its own number.
        var separation = new List<Fact>();
        var closed = Apply(
            separation,
            prior: [.. first.NewFacts, .. second.NewFacts],
            locations: new Dictionary<string, string?>
            {
                [Wife] = GuestRoom,
                [Other] = GuestRoom,
                [Ken] = Garden,
                ["guest-1"] = GuestRoom,
            });

        var close = Assert.Single(closed.NewFacts);
        Assert.Equal(SceneBoundary.CloseFactType, close.FactTypeId);
        Assert.Equal(SceneBoundary.SeparationReason, close.Args["reason"]);
        Assert.Equal(2m, close.Args["scene"]);
        Assert.Equal(Ken, close.Args["a"]);

        // Becky's scene is still open, so a fact of her pair still stamps scene 1, not 2 and not 0.
        var stillOpen = Apply(
            [Fact("f3", SceneBoundary.FinishFactType, ("a", Other), ("b", Wife), ("place", "On Stomach"), ("act", "manual"))],
            prior: [.. first.NewFacts, .. second.NewFacts, close],
            locations: new Dictionary<string, string?>
            {
                [Wife] = GuestRoom,
                [Other] = GuestRoom,
                [Ken] = Garden,
                ["guest-1"] = GuestRoom,
            });

        Assert.Equal(1m, Assert.Single(stillOpen.StepFacts).Args["scene"]);
    }

    [Fact]
    public void Satiety_UsesTheShippedPackPredicate_WithTheDesignedNumbers()
    {
        // The predicate is pack data (decision 12), so the test reads the SHIPPED expression out of the pack instead of
        // restating it: (arousal 25, oversensitivity 0) does not close; (20, 0) does.
        var satiety = ShippedSatiety();
        Assert.False(string.IsNullOrWhiteSpace(satiety));

        var open = new List<Fact> { Fact("f0", SceneBoundary.RouteOpenerFactType, ("a", Wife), ("b", Other)) };
        var sceneOpen = Apply(open).NewFacts;

        var notSated = Apply(
            [],
            prior: sceneOpen,
            satiety: satiety,
            view: SatietyView(arousal: 25m, oversensitivity: 0m));

        Assert.Empty(notSated.NewFacts);

        var sated = Apply(
            [],
            prior: sceneOpen,
            satiety: satiety,
            view: SatietyView(arousal: 20m, oversensitivity: 0m));

        var close = Assert.Single(sated.NewFacts);
        Assert.Equal(SceneBoundary.SatietyReason, close.Args["reason"]);

        // Oversensitivity is the other her-side term: >= 75 closes whatever her arousal is.
        var flooded = Apply(
            [],
            prior: sceneOpen,
            satiety: satiety,
            view: SatietyView(arousal: 60m, oversensitivity: 75m));

        Assert.Equal(SceneBoundary.SatietyReason, Assert.Single(flooded.NewFacts).Args["reason"]);
    }

    /// <summary>
    /// A FINISH ENDS THE ENCOUNTER (2026-12-07, session c645aadc step 9): the finish's act was <c>grinding</c>, the Party's
    /// authored satiety names only <c>manual</c>/<c>oral</c>, and the scene stayed open while every act was refused
    /// <c>ladder:closed-by-finish</c> — the night re-slipped inside its own encounter and the return could not be selected.
    /// A finish closes an already-open pair scene whatever the act family.
    /// </summary>
    [Fact]
    public void AFinishInAnOpenScene_ClosesIt_EvenWhenTheSatietyDoesNotNameTheAct()
    {
        var satiety = ShippedSatiety();
        var open = Apply([Fact("f0", SceneBoundary.RouteOpenerFactType, ("a", Wife), ("b", Other))]).NewFacts;

        var finish = Apply(
            [Fact("f1", SceneBoundary.FinishFactType, ("a", Other), ("b", Wife), ("place", "Facial Eyes Closed"), ("act", "grinding"))],
            prior: open,
            satiety: satiety,
            view: SatietyView(arousal: 60m, oversensitivity: 0m));

        // The authored predicate does NOT fire for a grinding finish (arousal 60, oversensitivity 0, no manual/oral finish).
        var close = Assert.Single(finish.NewFacts, fact => fact.FactTypeId == SceneBoundary.CloseFactType);
        Assert.Equal(SceneBoundary.SatietyReason, close.Args["reason"]);
        Assert.Equal(1m, close.Args["scene"]);
    }

    [Fact]
    public void AnInActFinish_DoesNotCloseTheScene_ButATerminalFinishDoes()
    {
        var opened = Apply([Fact("f0", SceneBoundary.RouteOpenerFactType, ("a", Wife), ("b", Other))]).NewFacts;

        var inAct = Apply(
            [Fact("f1", SceneBoundary.FinishFactType, ("a", Wife), ("b", Other), ("in-act", 1m), ("place", "none"))],
            prior: opened);
        Assert.DoesNotContain(inAct.NewFacts, fact => fact.FactTypeId == SceneBoundary.CloseFactType);

        var terminal = Apply(
            [Fact("f2", SceneBoundary.FinishFactType, ("a", Other), ("b", Wife), ("place", "Facial Eyes Closed"))],
            prior: opened);
        var close = Assert.Single(terminal.NewFacts, fact => fact.FactTypeId == SceneBoundary.CloseFactType);
        Assert.Equal(SceneBoundary.SatietyReason, close.Args["reason"]);
    }

    [Fact]
    public void AFinishThatOpenedTheScene_DoesNotAlsoCloseItInTheSameStep()
    {
        // The retry guard: a finish that opened the scene in this step keeps it open. Closing it here would make the
        // pair-scoped count guard open a second scene on a re-commit of the same step (S1b's idempotence).
        var step = new List<Fact> { Fact("f1", SceneBoundary.FinishFactType, ("a", Other), ("b", Wife), ("place", "On Stomach"), ("act", "grinding")) };

        var result = Apply(step);

        Assert.Single(result.NewFacts, fact => fact.FactTypeId == SceneBoundary.OpenFactType);
        Assert.DoesNotContain(result.NewFacts, fact => fact.FactTypeId == SceneBoundary.CloseFactType);
    }

    [Fact]
    public void FinishWithNoOpenScene_OpensOne_AndStampsTheNewNumber()
    {
        // S1b follow-up: the measured gap was a finish landing after a separation closed the scene and the pair reunited
        // with only a move. A finish is now an open trigger, so it is always inside the scene it caused (scene >= 1).
        var step = new List<Fact> { Fact("f1", SceneBoundary.FinishFactType, ("a", Other), ("b", Wife), ("place", "On Stomach"), ("act", "manual")) };

        var result = Apply(step);

        var open = Assert.Single(result.NewFacts, fact => fact.FactTypeId == SceneBoundary.OpenFactType);
        Assert.Equal(1m, open.Args["scene"]);
        Assert.Equal(1m, Assert.Single(result.StepFacts).Args["scene"]);
        // The engine also writes the occasion wrapper for the step's finishes, whichever scene they landed in.
        var occasion = Assert.Single(result.NewFacts, fact => fact.FactTypeId == SceneBoundary.ClimaxEventFactType);
        Assert.Equal(1m, occasion.Args["finishes"]);
    }

    [Fact]
    public void AFinishOpen_IsIdempotent_SoAReCommitOpensNothing()
    {
        // The same pair-scoped guard the intimacy-step trigger uses: count(open for pair) == count(close for pair).
        var step = new List<Fact> { Fact("f1", SceneBoundary.FinishFactType, ("a", Other), ("b", Wife), ("place", "On Stomach"), ("act", "manual")) };
        var first = Apply(step);
        var second = Apply(step, prior: first.NewFacts);

        Assert.Single(first.NewFacts, fact => fact.FactTypeId == SceneBoundary.OpenFactType);
        // The pair is open after the first pass, so the re-commit opens nothing and the finish keeps scene 1.
        Assert.DoesNotContain(second.NewFacts, fact => fact.FactTypeId == SceneBoundary.OpenFactType);
        Assert.Equal(1m, Assert.Single(second.StepFacts).Args["scene"]);
    }

    [Fact]
    public void AFinishThatSeparatesInTheSameStep_StillCarriesItsScene()
    {
        // The finish is evidence the pair were together IN the beat; a same-beat move that ends the encounter must not
        // leave the finish outside the scene it caused. Open (scene 1) -> stamp (1) -> close (separation, 1).
        var step = new List<Fact> { Fact("f1", SceneBoundary.FinishFactType, ("a", Other), ("b", Wife), ("place", "On Stomach"), ("act", "manual")) };
        var apart = new Dictionary<string, string?> { [Wife] = Garden, [Other] = GuestRoom };

        var result = Apply(step, locations: apart);

        Assert.Equal(1m, Assert.Single(result.StepFacts).Args["scene"]);
        var open = Assert.Single(result.NewFacts, fact => fact.FactTypeId == SceneBoundary.OpenFactType);
        Assert.Equal(1m, open.Args["scene"]);
        var close = Assert.Single(result.NewFacts, fact => fact.FactTypeId == SceneBoundary.CloseFactType);
        Assert.Equal(SceneBoundary.SeparationReason, close.Args["reason"]);
        Assert.Equal(1m, close.Args["scene"]);
    }

    [Fact]
    public void StepThatOpensAndFinishes_StampsTheNewNumber_OpenBeforeStamp()
    {
        var step = new List<Fact>
        {
            Fact("f1", SceneBoundary.RouteOpenerFactType, ("a", Wife), ("b", Other)),
            Fact("f2", SceneBoundary.FinishFactType, ("a", Other), ("b", Wife), ("place", "On Stomach"), ("act", "manual")),
        };

        var result = Apply(step);

        Assert.Equal(1m, Assert.Single(result.NewFacts, fact => fact.FactTypeId == SceneBoundary.OpenFactType).Args["scene"]);
        // D-589: the route opener is not a scene-scoped fact, so only the scene-scoped step facts are stamped.
        Assert.All(
            result.StepFacts.Where(fact => fact.FactTypeId != SceneBoundary.RouteOpenerFactType),
            fact => Assert.Equal(1m, fact.Args["scene"]));

        // One climax-event for the occasion, wife first (B.2's `a` convention).
        var occasion = Assert.Single(result.NewFacts, fact => fact.FactTypeId == SceneBoundary.ClimaxEventFactType);
        Assert.Equal(Wife, occasion.Args["a"]);
        Assert.Equal(Other, occasion.Args["b"]);
        Assert.Equal(1m, occasion.Args["finishes"]);
    }

    [Fact]
    public void AFinishInTheStepThatEndsTheScene_CarriesTheSceneItHappenedIn()
    {
        // The 2026-11-20 render reported two `finish-outside-scene` deviations on storylet finishes: a beat separated the
        // pair (ending the scene) in the SAME step as the finish, and the old write order (close, open, stamp) stamped the
        // finish 0. The scene a step's facts belong to is the one they happened IN, so the stamp uses it and the close is
        // written after it.
        var opened = Apply([Fact("f1", SceneBoundary.RouteOpenerFactType, ("a", Wife), ("b", Other))]);

        var endStep = new List<Fact>
        {
            Fact("f2", SceneBoundary.FinishFactType, ("a", Other), ("b", Wife), ("place", "On Stomach"), ("act", "manual")),
        };
        var apart = new Dictionary<string, string?> { [Wife] = Garden, [Other] = GuestRoom };
        var result = Apply(endStep, prior: opened.NewFacts, locations: apart);

        Assert.Equal(1m, Assert.Single(result.StepFacts).Args["scene"]);
        var close = Assert.Single(result.NewFacts, fact => fact.FactTypeId == SceneBoundary.CloseFactType);
        Assert.Equal(1m, close.Args["scene"]);
        Assert.Equal(SceneBoundary.SeparationReason, close.Args["reason"]);
    }

    [Fact]
    public void BoundaryAsserted_IsSceneScoped_SoAPreviousScenesRefusalCannotPoisonThisOne()
    {
        // Scene 1 opens, she asserts a boundary (stamped scene 1), the pair separate (scene 1 closes), and they resume
        // (scene 2 opens). The refusal must NOT be stamped 2: the finish gate reads the CURRENT scene, which is the whole
        // point of decision 24's "no boundary-asserted this scene".
        var sceneOne = Apply([Fact("f1", SceneBoundary.RouteOpenerFactType, ("a", Wife), ("b", Other))]);
        var refusal = Apply(
            [Fact("f2", SceneBoundary.BoundaryAssertedFactType, ("a", Wife), ("b", Other))],
            prior: sceneOne.NewFacts);
        Assert.Equal(1m, Assert.Single(refusal.StepFacts).Args["scene"]);

        var splitLocations = new Dictionary<string, string?> { [Wife] = Garden, [Other] = GuestRoom };
        var closed = Apply([], prior: [.. sceneOne.NewFacts, refusal.StepFacts[0]], locations: splitLocations);

        var resumedLocations = new Dictionary<string, string?> { [Wife] = Garden, [Other] = Garden };
        var sceneTwo = Apply(
            [Fact("f3", SceneBoundary.RouteOpenerFactType, ("a", Wife), ("b", Other))],
            prior: [.. sceneOne.NewFacts, refusal.StepFacts[0], .. closed.NewFacts],
            locations: resumedLocations);

        Assert.Equal(2m, Assert.Single(sceneTwo.NewFacts).Args["scene"]);
        // D-589: the route opener is not a scene-scoped fact, so it is committed unstamped rather than dropped.
        var opener = Assert.Single(sceneTwo.StepFacts);
        Assert.Equal(SceneBoundary.RouteOpenerFactType, opener.FactTypeId);
        Assert.False(opener.Args.ContainsKey("scene"));
    }

    /// <summary>
    /// SHE REFUSED, THE ENCOUNTER ENDS (2026-11-29, operator session 25b8846b): a boundary assertion closes the scene as a
    /// DECLARED end, in the same step. It used to only sit in the acts' preconditions, scoped to
    /// <c>scene: world.scene.number</c> — the count of scene OPENS — so the closed scene's assertion kept matching every
    /// later beat, every act stayed ineligible, and no act could open the next scene: the session was locked until a
    /// non-ladder fling beat happened to write a rung. Both a boundary assertion and a refused advance close it.
    /// </summary>
    [Fact]
    public void ABoundaryAssertion_ClosesTheEncounterAsDeclared()
    {
        var opened = Apply([Fact("f1", SceneBoundary.RouteOpenerFactType, ("a", Wife), ("b", Other))]);
        Assert.True(opened.NewFacts.Any(fact => fact.FactTypeId == SceneBoundary.OpenFactType));

        // The act that opened the scene is still in progress: the close must end it too.
        var openAct = Fact(
            "f-act",
            "act-in-progress",
            ("a", Wife),
            ("b", Other),
            ("code", "1c"),
            ("what", "a kiss"),
            ("started", 1m),
            ("scene", 1m));

        var refused = Apply(
            [Fact("f2", SceneBoundary.BoundaryAssertedFactType, ("a", Wife), ("b", Other))],
            prior: [.. opened.NewFacts, openAct]);

        var close = Assert.Single(refused.NewFacts, fact => fact.FactTypeId == SceneBoundary.CloseFactType);
        Assert.Equal(SceneBoundary.DeclaredReason, close.Args["reason"]);

        // The act record a close ends is written as well: the open act is over, not still happening.
        var actClose = Assert.Single(refused.NewFacts, fact => fact.FactTypeId == "act-closed");
        Assert.Equal("scene-closed", actClose.Args["how"]);

        // The same for a refused advance.
        var advanceRefused = Apply(
            [Fact("f3", SceneBoundary.AdvanceRefusedFactType, ("a", Wife), ("b", Other))],
            prior: [.. opened.NewFacts, openAct]);
        var refusedClose = Assert.Single(advanceRefused.NewFacts, fact => fact.FactTypeId == SceneBoundary.CloseFactType);
        Assert.Equal(SceneBoundary.DeclaredReason, refusedClose.Args["reason"]);
    }

    /// <summary>
    /// D-513 (session 4f9d522b step 12): when the same step lands the act, its contradictory engine refusal cannot
    /// close the scene; without that same-step Engine rung the refusal still closes normally.
    /// </summary>
    [Fact]
    public void ALandedEngineActAndARefusalInOneStep_DoNotCloseTheScene() 
    {
        // D-589: the scene is opened by the ROUTE beat, then an act lands and a refusal is committed in the same step -
        // the refusal must not close the scene it is still inside.
        var opened = Apply([Fact("f0", SceneBoundary.RouteOpenerFactType, ("a", Wife), ("b", Other))]);
        var landed = Apply(
            [
                Fact("f1", SceneBoundary.IntimacyStepFactType, ("a", Wife), ("b", Other), ("code", "1c")),
                Fact("f2", SceneBoundary.AdvanceRefusedFactType, ("a", Other), ("b", Wife), ("beat", "advance")),
            ],
            prior: opened.NewFacts);

        Assert.DoesNotContain(landed.NewFacts, fact => fact.FactTypeId == SceneBoundary.CloseFactType);

        var refusalOnly = Apply(
            [Fact("f3", SceneBoundary.AdvanceRefusedFactType, ("a", Other), ("b", Wife), ("beat", "advance"))],
            prior: [.. opened.NewFacts, .. landed.NewFacts]);
        var close = Assert.Single(refusalOnly.NewFacts, fact => fact.FactTypeId == SceneBoundary.CloseFactType);
        Assert.Equal(SceneBoundary.DeclaredReason, close.Args["reason"]);
    }

    [Fact]
    public void ADiscovery_ClosesOnInterruption_AndADeclaredEndClosesAsDeclared()
    {        var opened = Apply([Fact("f1", SceneBoundary.RouteOpenerFactType, ("a", Wife), ("b", Other))]);

        var discovered = Apply(
            [Fact("f2", SceneBoundary.DiscoveredFactType, ("a", Wife), ("b", Other))],
            prior: opened.NewFacts);

        Assert.Equal(SceneBoundary.InterruptionReason, Assert.Single(discovered.NewFacts).Args["reason"]);

        var declared = Apply([], prior: opened.NewFacts, endsEncounter: true);
        Assert.Equal(SceneBoundary.DeclaredReason, Assert.Single(declared.NewFacts).Args["reason"]);
    }

    [Fact]
    public void ANearDiscovery_ClosesOnlyWhenItIsPublicAndRecordsThatTheyWereSeen()
    {
        var opened = Apply([Fact("f1", SceneBoundary.RouteOpenerFactType, ("a", Wife), ("b", Other))]);

        // S4 (SCENE-FRAMING DESIGN D.10): a near miss is a RISK RAISER, not an ending. Path (vii): he heard something and
        // saw nothing, the moment passes, and the pair carry on with the risk raised.
        var heard = Apply(
            [Fact("f2", SceneBoundary.NearDiscoveryFactType, ("a", Wife), ("b", Other), ("how", "heard"))],
            prior: opened.NewFacts);
        Assert.Empty(heard.NewFacts);

        // An arrival in the same step does NOT change that: the old rule closed on "a near-discovery with a third party
        // arriving", which made the operator's "nearly caught and concealed, continuing" inexpressible. What ends a scene
        // is being SEEN, not someone walking past the door.
        var heardWithArrival = Apply(
            [Fact("f3", SceneBoundary.NearDiscoveryFactType, ("a", Wife), ("b", Other), ("how", "heard"))],
            prior: opened.NewFacts,
            moves: [new MoveUpdate(Ken, GuestRoom)]);
        Assert.Empty(heardWithArrival.NewFacts);

        // A near miss that records no evidence at all is a scare too: the fact predates `how`, and a legacy journal must
        // keep rendering the scene it always did rather than acquiring a close it never had.
        var silent = Apply(
            [Fact("f4", SceneBoundary.NearDiscoveryFactType, ("a", Wife), ("b", Other))],
            prior: opened.NewFacts);
        Assert.Empty(silent.NewFacts);

        // ... and being SEEN on the shared page ends it (path vi's evidence, one beat before the discovery).
        var saw = Apply(
            [Fact("f5", SceneBoundary.NearDiscoveryFactType, ("a", Wife), ("b", Other), ("how", "saw"))
                with { Channel = FactChannels.Public }],
            prior: opened.NewFacts);
        Assert.Equal(SceneBoundary.InterruptionReason, Assert.Single(saw.NewFacts).Args["reason"]);

        // D-553: a Covert watcher near-discovery is the watcher's risk/knowledge. The pair do not perceive it, so it
        // stays in the facts and does not close their encounter.
        var covert = Apply(
            [Fact("f6", SceneBoundary.NearDiscoveryFactType, ("a", Wife), ("b", Other), ("how", "saw"))
                with { Channel = FactChannels.Covert }],
            prior: opened.NewFacts);
        Assert.Empty(covert.NewFacts);
        Assert.Contains(covert.StepFacts, fact => fact.FactTypeId == SceneBoundary.NearDiscoveryFactType);

        // The same for a Private near-discovery: only the shared page can be a pair-facing interruption.
        var privateSaw = Apply(
            [Fact("f7", SceneBoundary.NearDiscoveryFactType, ("a", Wife), ("b", Other), ("how", "saw"))],
            prior: opened.NewFacts);
        Assert.Empty(privateSaw.NewFacts);
    }

    [Theory]
    [InlineData(FactChannels.Covert, false)]
    [InlineData(FactChannels.Private, false)]
    [InlineData(FactChannels.Public, true)]
    public void AGroupNearDiscovery_ClosesOnlyWhenTheSharedPageShowsTheSighting(string channel, bool closes)
    {
        const string sam = "sam";
        var roles = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [Wife] = "wife",
            [Other] = "other",
            [sam] = "other2",
        };
        var locations = new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            [Wife] = GuestRoom,
            [Other] = GuestRoom,
            [sam] = GuestRoom,
        };
        var opened = Apply(
            [
                Fact("group-open", SceneBoundary.GroupFactType, ("a", Wife), ("b", Other), ("c", sam)),
                Fact("act-open", SceneBoundary.RouteOpenerFactType, ("a", Wife), ("b", Other)),
            ],
            locations: locations,
            agentRoles: roles);
        var next = Apply(
            [
                Fact("near", SceneBoundary.NearDiscoveryFactType, ("a", Wife), ("b", Other), ("how", "saw"))
                    with { Channel = channel },
            ],
            prior: [.. opened.NewFacts, .. opened.StepFacts],
            locations: locations,
            agentRoles: roles,
            stepIndex: 2);

        if (closes)
        {
            var close = Assert.Single(next.NewFacts, fact => fact.FactTypeId == SceneBoundary.CloseFactType);
            Assert.Equal(SceneBoundary.InterruptionReason, close.Args["reason"]);
        }
        else
        {
            Assert.DoesNotContain(next.NewFacts, fact => fact.FactTypeId == SceneBoundary.CloseFactType);
            Assert.Contains(next.StepFacts, fact => fact.FactTypeId == SceneBoundary.NearDiscoveryFactType);
        }
    }

    [Fact]
    public void TheSceneScopedExpression_IsTheOneTheFinishGateUses()
    {
        // One place for the expression: the generator and this test read the same helper, so a change to the gate cannot
        // drift from the writer.
        Assert.Equal(
            "not exists(fact('boundary-asserted', {a: wife, b: other, scene: world.scene.number}))",
            SceneBoundary.SceneScopedAbsence(SceneBoundary.BoundaryAssertedFactType, "wife", "other"));

        // And it type-checks and evaluates: with no scene open (scene 0) a refusal stamped 0 blocks; a refusal stamped 1
        // does not; with scene 1 open a refusal stamped 1 blocks and one stamped 0 does not.
        var expression = CelParser.Parse(SceneBoundary.SceneScopedAbsence(
            SceneBoundary.BoundaryAssertedFactType, "wife", "other"));
        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal) { ["wife"] = Wife, ["other"] = Other };

        var noScene = new FakeCelState();
        noScene.AddFact("boundary-asserted", ArgsWithScene(0m), 120);
        Assert.Equal(false, CelEvaluator.Evaluate(expression, noScene, bindings));

        var sceneOneOpen = new FakeCelState();
        sceneOneOpen.AddFact("scene-open", ArgsWithScene(1m), 100);
        sceneOneOpen.AddFact("boundary-asserted", ArgsWithScene(0m), 120);
        Assert.Equal(true, CelEvaluator.Evaluate(expression, sceneOneOpen, bindings));

        sceneOneOpen.AddFact("boundary-asserted", ArgsWithScene(1m), 130);
        Assert.Equal(false, CelEvaluator.Evaluate(expression, sceneOneOpen, bindings));
    }

    private static SortedDictionary<string, object> ArgsWithScene(decimal scene)
    {
        var args = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["a"] = Wife,
            ["b"] = Other,
            ["scene"] = scene,
        };
        return args;
    }

    /// <summary>
    /// D-242 (2026-12-08, operator's facade brainstorm): the room itself can end the facade. A character who moves into
    /// the beat's place and takes a vantage with a CLEAR sightline to the pair's cover has seen them; a partial line is
    /// the risk, not an ending; a blocked line is nothing.
    /// </summary>
    [Fact]
    public void AClearSightlineFromAnApproachersVantage_ClosesTheSceneAsInterruption()
    {
        var prior = new List<Fact>
        {
            Fact(
                "open",
                SceneBoundary.OpenFactType,
                ("a", Wife),
                ("b", Other),
                ("loc", GuestRoom),
                ("scene", 1m)),
            Fact("cover", "cover", ("a", Wife), ("b", Other), ("kind", "table")),
        };

        var result = Apply(
            [],
            prior: prior,
            locations: new Dictionary<string, string?> { [Wife] = GuestRoom, [Other] = GuestRoom, ["guest-1"] = GuestRoom },
            moves: [new MoveUpdate("guest-1", GuestRoom)],
            sceneLocation: GuestRoom,
            scenePlace: RoomWithSightline("clear"),
            agentRoles: new Dictionary<string, string> { ["guest-1"] = "guest" });

        var close = Assert.Single(result.NewFacts, fact => fact.FactTypeId == SceneBoundary.CloseFactType);
        Assert.Equal(SceneBoundary.InterruptionReason, close.Args["reason"]);
    }

    [Fact]
    public void APartialOrBlockedSightline_DoesNotCloseTheScene()
    {
        var prior = new List<Fact>
        {
            Fact(
                "open",
                SceneBoundary.OpenFactType,
                ("a", Wife),
                ("b", Other),
                ("loc", GuestRoom),
                ("scene", 1m)),
            Fact("cover", "cover", ("a", Wife), ("b", Other), ("kind", "table")),
        };

        foreach (var state in new[] { "partial", "blocked" })
        {
            var result = Apply(
                [],
                prior: prior,
                locations: new Dictionary<string, string?> { [Wife] = GuestRoom, [Other] = GuestRoom, ["guest-1"] = GuestRoom },
                moves: [new MoveUpdate("guest-1", GuestRoom)],
                sceneLocation: GuestRoom,
                scenePlace: RoomWithSightline(state),
                agentRoles: new Dictionary<string, string> { ["guest-1"] = "guest" });

            Assert.DoesNotContain(result.NewFacts, fact => fact.FactTypeId == SceneBoundary.CloseFactType);
        }
    }

    [Fact]
    public void ACoveredFacadeInterrupt_FallsThroughToTheSightlineCheck()
    {
        // D-621 IG-11: a cover fact alone does not hold the facade forever; a clear sightline still closes it.
        var prior = new List<Fact>
        {
            Fact("open", SceneBoundary.OpenFactType, ("a", Wife), ("b", Other), ("loc", GuestRoom), ("scene", 1m)),
            Fact("cover", "cover", ("a", Wife), ("b", Other), ("kind", "table")),
        };

        foreach (var (sightline, shouldClose) in new[] { ("clear", true), ("partial", false), ("blocked", false) })
        {
            var result = Apply(
                [Fact("interrupt", "interrupted", ("a", "guest-1"), ("b", Wife)) with { Channel = FactChannels.Public }],
                prior: prior,
                locations: new Dictionary<string, string?>
                {
                    [Wife] = GuestRoom,
                    [Other] = GuestRoom,
                    ["guest-1"] = GuestRoom,
                },
                moves: [new MoveUpdate("guest-1", GuestRoom)],
                sceneLocation: GuestRoom,
                scenePlace: RoomWithSightline(sightline),
                agentRoles: new Dictionary<string, string> { ["guest-1"] = "guest" });

            if (shouldClose)
            {
                var close = Assert.Single(result.NewFacts, fact => fact.FactTypeId == SceneBoundary.CloseFactType);
                Assert.Equal(SceneBoundary.InterruptionReason, close.Args["reason"]);
            }
            else
            {
                Assert.DoesNotContain(result.NewFacts, fact => fact.FactTypeId == SceneBoundary.CloseFactType);
            }
        }
    }

    private static LocationDefinition RoomWithSightline(string state)
        => new(
            GuestRoom,
            "Guest room",
            null,
            75m,
            [],
            "A guest room.",
            CoverZones:
            [
                new CoverZone(
                    "table",
                    "The table",
                    "table",
                    "waist",
                    "opaque",
                    "fixed",
                    ["lap", "lower-body", "standing-grope", "seated-act"],
                    "against the wall"),
            ],
            Vantages:
            [
                new Vantage("guest-chair", "The chair", "chair", "seated", ["guests"], "the table", "by the door"),
            ],
            Sightlines:
            [
                new Sightline("guest-chair-table", "guest-chair", "table", [], state, "the table"),
            ]);

    /// <summary>
    /// D-245 (2026-12-08, session 2f921cd8 steps 7-8): the pair's scene state counts the encounter's ACTS separately from
    /// the narrative beats. A world frame in the same scene must not spend the act budget; the step-7 frame did, so the
    /// step-8 brief printed 0 beats left and the observer watch took the pair's beat.
    /// </summary>
    [Fact]
    public void ThePairSceneState_CountsThePairsActs_NotTheWorldBeats()
    {
        var facts = new List<Fact>
        {
            Fact(
                "open",
                SceneBoundary.OpenFactType,
                ("a", Wife),
                ("b", Other),
                ("loc", GuestRoom),
                ("scene", 1m),
                (EncounterFrame.Args.Encounter, "enc:1:1")),
            // D-589: the act inside an open scene is an intimacy-step; the route fact is what OPENED it.
            Fact(
                "act",
                SceneBoundary.IntimacyStepFactType,
                ("a", Wife),
                ("b", Other),
                ("code", "1c"),
                ("scene", 1m),
                (EncounterFrame.Args.Encounter, "enc:1:1")),
            Fact("frame", "opportunity-change", ("a", Wife), ("b", Other), ("to", "open")),
        };

        var state = SceneBoundary.PairState(facts, Wife, Other, headStepIndex: 3);

        Assert.Equal(3, state.BeatsInScene);
        Assert.Equal(1, state.ActBeatsInScene);
    }

    [Theory]
    [InlineData(SceneBoundary.OpenFactType)]
    [InlineData(SceneBoundary.CloseFactType)]
    [InlineData(SceneBoundary.RouteOpenerFactType)]
    public void LegacyPairState_HistoricalHeadExcludesFutureBoundariesAndActs(string futureType)
    {
        var facts = new List<Fact>
        {
            Fact("open", SceneBoundary.OpenFactType, ("a", Wife), ("b", Other), ("scene", 1m))
                with { StepIndex = 2 },
            Fact("act", SceneBoundary.IntimacyStepFactType,
                ("a", Wife), ("b", Other), ("scene", 1m), ("code", "1c"))
                with { StepIndex = 2 },
        };
        if (futureType == SceneBoundary.OpenFactType)
        {
            facts.Add(Fact("close", SceneBoundary.CloseFactType,
                ("a", Wife), ("b", Other), ("scene", 1m)) with { StepIndex = 4 });
        }
        facts.Add(Fact("future", futureType, ("a", Wife), ("b", Other),
            ("scene", futureType == SceneBoundary.OpenFactType ? 2m : 1m), ("code", "1d"))
            with { StepIndex = 6 });

        var earlier = SceneBoundary.LegacyPairState(facts, Wife, Other, headStepIndex: 3);

        Assert.True(earlier.IsOpen);
        Assert.Equal(1, earlier.SceneNumber);
        Assert.Equal(2, earlier.OpenedAtStepIndex);
        Assert.Equal(2, earlier.BeatsInScene);
        Assert.Equal(1, earlier.ActBeatsInScene);
        Assert.Equal(new SceneBoundary.PairSceneState(true, 1, 2, 1, 1),
            SceneBoundary.LegacyPairState(facts, Wife, Other, headStepIndex: 2));
        Assert.Equal(new SceneBoundary.PairSceneState(false, 0, 0, 0),
            SceneBoundary.LegacyPairState(facts, Wife, Other, headStepIndex: 1));
    }

    [Fact]
    public void EncounterJoined_CommitsJoinerSpeechMode_AndSkipsDuplicates()
    {
        var encounterId = EncounterId.ForOpening(1, 1);
        var openFrame = V2TestFrame(encounterId);
        var successorFrame = openFrame with { MaterialChangeSeq = 1 };
        var prior = new List<Fact>
        {
            Fact("open-1", SceneBoundary.OpenFactType,
                ("a", Wife), ("b", Other), ("loc", GuestRoom), ("scene", 1m), ("encounter", encounterId.Value),
                ("participants", $"{Wife};{Other}")),
            EncounterFrame.ToFact("frame-0", openFrame, 1m, StateCommitter.Provenance, 301, 1),
            SpeechMode.ToFact(
                "speech-dean",
                new SpeechMode(1, Other, 3, 2, SpeechAdoration.Praise, SpeechHusbandReference.None, 0.2m, 0.3m, encounterId),
                StateCommitter.Provenance,
                301,
                1),
        };
        var joined = Fact(
            "join-sam",
            ActiveEncounterRegistry.JoinedFactType,
            ("encounter", encounterId.Value),
            ("scene", 1m),
            ("agent", "sam"),
            ("by", Wife),
            ("path", "wife-invites")) with { StepIndex = 2 };
        var pending = new[]
        {
            new SpeechMode(1, "sam", 2, 1, SpeechAdoration.None, SpeechHusbandReference.None, 0.4m, 0.5m, encounterId),
            new SpeechMode(1, Other, 5, 3, SpeechAdoration.Adore, SpeechHusbandReference.Claim, 0.9m, 0.9m, encounterId),
        };

        var runtimes = new Dictionary<string, AgentRuntime>(StringComparer.Ordinal)
        {
            [Wife] = DramaFixtures.Agent(Wife, "wife", location: GuestRoom),
            [Other] = DramaFixtures.Agent(Other, "other", location: GuestRoom),
            ["sam"] = DramaFixtures.Agent("sam", "other", location: GuestRoom),
            ["marcus"] = DramaFixtures.Agent("marcus", "other", location: GuestRoom),
        };
        var factId = 0;
        var result = SceneBoundary.Apply(new SceneBoundaryRequest(
            prior,
            [joined],
            new Dictionary<string, string?>(StringComparer.Ordinal) { [Wife] = GuestRoom, [Other] = GuestRoom, ["sam"] = GuestRoom, ["marcus"] = GuestRoom },
            [],
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["wife"] = Wife, ["other"] = "sam" },
            SatietyExpression: null,
            SatietyView: null,
            EndsEncounter: false,
            StepIndex: 2,
            ClockMinute: 302,
            NextFactId: () => "boundary-" + (++factId),
            SceneLocationId: GuestRoom,
            PendingSpeechModes: pending,
            MaterialChangeFrames: new Dictionary<string, IReadOnlyList<EncounterFrame>>(StringComparer.Ordinal)
            {
                [encounterId.Value] = [successorFrame],
            },
            EncounterId: encounterId,
            AgentRuntimes: runtimes,
            MaxOtherMen: 3));

        var speechFacts = result.NewFacts
            .Where(fact => string.Equals(fact.FactTypeId, SpeechMode.FactType, StringComparison.Ordinal))
            .ToList();
        var written = Assert.Single(speechFacts);
        var mode = SpeechMode.FromFact(written);
        Assert.NotNull(mode);
        Assert.Equal("sam", mode!.AgentId);
        Assert.Equal(encounterId, mode.EncounterId);
        Assert.Equal(1, mode.SceneNumber);
        Assert.Equal(2, mode.VocalBaseline);
        Assert.Equal(1, mode.ExplicitBaseline);

        // When Marcus joins while already having a committed speech-mode in history, no duplicate speech-mode is written.
        var withMarcusMode = prior.Concat(result.StepFacts).Concat(result.NewFacts).Append(
            SpeechMode.ToFact(
                "speech-marcus-existing",
                new SpeechMode(1, "marcus", 3, 1, SpeechAdoration.None, SpeechHusbandReference.None, 0.1m, 0.1m, encounterId),
                StateCommitter.Provenance,
                302,
                2)).ToList();
        var marcusJoined = Fact(
            "join-marcus",
            ActiveEncounterRegistry.JoinedFactType,
            ("encounter", encounterId.Value),
            ("scene", 1m),
            ("agent", "marcus"),
            ("by", Wife),
            ("path", "wife-invites")) with { StepIndex = 3 };
        var second = SceneBoundary.Apply(new SceneBoundaryRequest(
            withMarcusMode,
            [marcusJoined],
            new Dictionary<string, string?>(StringComparer.Ordinal) { [Wife] = GuestRoom, [Other] = GuestRoom, ["sam"] = GuestRoom, ["marcus"] = GuestRoom },
            [],
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["wife"] = Wife, ["other"] = "marcus" },
            SatietyExpression: null,
            SatietyView: null,
            EndsEncounter: false,
            StepIndex: 3,
            ClockMinute: 303,
            NextFactId: () => "boundary-" + (++factId),
            SceneLocationId: GuestRoom,
            PendingSpeechModes:
            [
                new SpeechMode(1, "marcus", 5, 3, SpeechAdoration.Adore, SpeechHusbandReference.Claim, 0.9m, 0.9m, encounterId),
            ],
            MaterialChangeFrames: new Dictionary<string, IReadOnlyList<EncounterFrame>>(StringComparer.Ordinal)
            {
                [encounterId.Value] = [successorFrame with { MaterialChangeSeq = 2 }],
            },
            EncounterId: encounterId,
            AgentRuntimes: runtimes,
            MaxOtherMen: 3));
        Assert.DoesNotContain(second.NewFacts, fact =>
            string.Equals(fact.FactTypeId, SpeechMode.FactType, StringComparison.Ordinal));
    }

    [Fact]
    public void PartialDepartureInEncounter1_DoesNotPoisonParticipantsEverForEncounter2()
    {
        const string sam = "sam";
        var enc1 = EncounterId.ForOpening(1, 1);
        var enc2 = EncounterId.ForOpening(5, 2);
        var frame1 = V2TestFrame(enc1);
        var frame2 = V2TestFrame(enc2) with
        {
            EncounterNumber = 2,
            SceneNumber = 2,
            Axes = new EncounterAxes(
                EncounterSetting.Private,
                EncounterExposure.None,
                EncounterHusbandRole.Absent,
                EncounterTime.Some,
                EncounterOrigin.Spontaneous,
                EncounterOtherManBand.One),
            MaterialContext = $"{GuestRoom}|{Wife};{Other}",
        };
        var locations = new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            [Wife] = GuestRoom,
            [Other] = GuestRoom,
            [sam] = DramaFixtures.LivingRoom,
        };
        var runtimes = new Dictionary<string, AgentRuntime>(StringComparer.Ordinal)
        {
            [Wife] = DramaFixtures.Agent(Wife, "wife", location: GuestRoom),
            [Other] = DramaFixtures.Agent(Other, "other", location: GuestRoom),
            [sam] = DramaFixtures.Agent(sam, "other", location: DramaFixtures.LivingRoom),
        };

        // Encounter 1 opens (wife, dean, sam), sam departs via encounter-left, then encounter 1 closes naming all 3.
        var history = new List<Fact>
        {
            Fact("open-1", SceneBoundary.OpenFactType,
                ("a", Wife), ("b", Other), ("c", sam), ("loc", GuestRoom), ("scene", 1m),
                (EncounterFrame.Args.Encounter, enc1.Value),
                ("participants", $"{Wife};{Other};{sam}")) with { StepIndex = 1 },
            EncounterFrame.ToFact("frame-1-0", frame1, 1m, StateCommitter.Provenance, 301, 1),
            Fact("left-sam", ActiveEncounterRegistry.LeftFactType,
                ("encounter", enc1.Value), ("scene", 1m), ("agent", sam), ("reason", "departed")) with { StepIndex = 2 },
            Fact("close-1", SceneBoundary.CloseFactType,
                ("a", Wife), ("b", Other), ("c", sam), ("scene", 1m), ("reason", SceneBoundary.SatietyReason),
                (EncounterFrame.Args.Encounter, enc1.Value),
                ("participants", $"{Wife};{Other};{sam}")) with { StepIndex = 3 },
        };

        // Encounter 2 opens (wife, dean) via SceneBoundary.Apply (reusing the pair entry in Stage 1b).
        var factId = 0;
        var open2Step = SceneBoundary.Apply(new SceneBoundaryRequest(
            history,
            [Fact("act-2", SceneBoundary.RouteOpenerFactType, ("a", Wife), ("b", Other)) with { StepIndex = 5 }],
            locations,
            [],
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["wife"] = Wife, ["other"] = Other },
            SatietyExpression: null,
            SatietyView: null,
            EndsEncounter: false,
            StepIndex: 5,
            ClockMinute: 305,
            NextFactId: () => "enc2-" + (++factId),
            SceneLocationId: GuestRoom,
            PendingFrame: frame2,
            EncounterId: enc2,
            AgentRuntimes: runtimes,
            MaxOtherMen: 3));

        var open2Fact = Assert.Single(open2Step.NewFacts, fact => fact.FactTypeId == SceneBoundary.OpenFactType);
        Assert.Equal($"{Wife};{Other}", open2Fact.Args["participants"]);
        history.AddRange(open2Step.StepFacts);
        history.AddRange(open2Step.NewFacts);

        // During encounter 2: (wife, dean) is open at scene 2, while (wife, sam) does NOT match encounter 2.
        var deanOpen = SceneBoundary.PairState(history, Wife, Other, headStepIndex: 5);
        Assert.True(deanOpen.IsOpen);
        Assert.Equal(2, deanOpen.SceneNumber);
        Assert.Equal(enc2, deanOpen.EncounterId);

        var samDuringEnc2 = SceneBoundary.PairState(history, Wife, sam, headStepIndex: 5);
        Assert.False(samDuringEnc2.IsOpen);
        Assert.NotEqual(2, samDuringEnc2.SceneNumber);
        Assert.NotEqual(enc2, samDuringEnc2.EncounterId);

        // Encounter 2 finishes and closes (wife, dean) cleanly with zero DRAMA-CFG-003.
        var close2Step = SceneBoundary.Apply(new SceneBoundaryRequest(
            history,
            [Fact("fin-2", SceneBoundary.FinishFactType, ("a", Other), ("b", Wife), ("place", "Creampie"), ("act", "penetrative")) with { StepIndex = 6 }],
            locations,
            [],
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["wife"] = Wife, ["other"] = Other },
            SatietyExpression: null,
            SatietyView: null,
            EndsEncounter: true,
            StepIndex: 6,
            ClockMinute: 306,
            NextFactId: () => "enc2-" + (++factId),
            SceneLocationId: GuestRoom,
            EncounterId: enc2,
            AgentRuntimes: runtimes,
            MaxOtherMen: 3));

        var close2Fact = Assert.Single(close2Step.NewFacts, fact => fact.FactTypeId == SceneBoundary.CloseFactType);
        Assert.Equal($"{Wife};{Other}", close2Fact.Args["participants"]);
        history.AddRange(close2Step.StepFacts);
        history.AddRange(close2Step.NewFacts);

        // Replaying the complete history through SceneBoundary.PairState succeeds cleanly with zero DRAMA-CFG-003.
        var deanClosed = SceneBoundary.PairState(history, Wife, Other, headStepIndex: 6);
        Assert.False(deanClosed.IsOpen);
        Assert.Equal(2, deanClosed.SceneNumber);

        var samAfterEnc2 = SceneBoundary.PairState(history, Wife, sam, headStepIndex: 6);
        Assert.False(samAfterEnc2.IsOpen);
        Assert.NotEqual(2, samAfterEnc2.SceneNumber);
        Assert.NotEqual(enc2, samAfterEnc2.EncounterId);
    }

    [Theory]
    [InlineData(SceneBoundary.SatietyReason)]
    [InlineData(SceneBoundary.InterruptionReason)]
    public void FacadeCover_IsReleasedOnSceneClose_ForSatietyAndInterruption(string expectedReason)
    {
        var locations = new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            [Wife] = DramaFixtures.LivingRoom,
            [Other] = DramaFixtures.LivingRoom,
            [Ken] = DramaFixtures.LivingRoom,
        };
        var watcherConcealed = Fact(
            "watcher-concealed",
            ConcealmentState.AgentConcealmentFactType,
            ("agent", Ken),
            ("cover", "dark"));

        var opened = Apply(
            [
                Fact("act-1", SceneBoundary.RouteOpenerFactType, ("a", Wife), ("b", Other)),
                Fact("cover-1", ConcealmentState.DyadCoverFactType,
                    ("a", Wife), ("b", Other), ("kind", "sofa"), (FacadeCover.ScopeArg, FacadeCover.FacadeScope)),
            ],
            prior: [watcherConcealed],
            locations: locations,
            sceneLocation: DramaFixtures.LivingRoom,
            stepIndex: 1);

        var afterOpen = new List<Fact> { watcherConcealed };
        afterOpen.AddRange(opened.StepFacts);
        afterOpen.AddRange(opened.NewFacts);

        var openConcealment = ConcealmentState.InForce(afterOpen);
        Assert.True(openConcealment.IsConcealed(Wife));
        Assert.True(openConcealment.IsConcealed(Other));
        Assert.True(openConcealment.IsConcealed(Ken));
        Assert.True(FacadeCover.IsFacadeScopedCover(afterOpen, Wife, Other));

        var closingStepFacts = expectedReason == SceneBoundary.SatietyReason
            ? new List<Fact>
            {
                Fact("fin-2", SceneBoundary.FinishFactType,
                    ("a", Other), ("b", Wife), ("place", "On Stomach"), ("act", "manual")) with { StepIndex = 2 },
            }
            : new List<Fact>
            {
                Fact("disc-2", SceneBoundary.DiscoveredFactType,
                    ("a", Wife), ("b", Other)) with { StepIndex = 2 },
            };

        var closed = Apply(
            closingStepFacts,
            prior: afterOpen,
            locations: locations,
            sceneLocation: DramaFixtures.LivingRoom,
            stepIndex: 2);

        var close = Assert.Single(closed.NewFacts, fact => fact.FactTypeId == SceneBoundary.CloseFactType);
        Assert.Equal(expectedReason, close.Args["reason"]);

        var release = Assert.Single(closed.NewFacts, fact => fact.FactTypeId == ConcealmentState.DyadCoverFactType);
        Assert.Equal(ConcealmentState.NoCover, release.Args["kind"]);
        Assert.Equal(Wife, release.Args["a"]);
        Assert.Equal(Other, release.Args["b"]);
        Assert.Equal(1m, release.Args["scene"]);
        Assert.Equal(StateCommitter.Provenance, release.Provenance);
        Assert.Equal(FactChannels.Private, release.Channel);
        Assert.True(release.Truth);
        Assert.Equal(2, release.StepIndex);

        var afterClose = afterOpen.Concat(closed.StepFacts).Concat(closed.NewFacts).ToList();
        var closedConcealment = ConcealmentState.InForce(afterClose);
        Assert.False(closedConcealment.IsConcealed(Wife));
        Assert.False(closedConcealment.IsConcealed(Other));
        Assert.True(closedConcealment.IsConcealed(Ken));
        Assert.False(FacadeCover.HasCoverInForce(afterClose, Wife, Other));
        Assert.False(FacadeCover.IsFacadeScopedCover(afterClose, Wife, Other));
    }

    [Fact]
    public void ThreePersonParticipantSetCover_ReleasesAllThreeParticipants_OnSceneClose()
    {
        const string sam = "sam";
        var id = EncounterId.ForOpening(1, 1);
        var agents = new Dictionary<string, AgentRuntime>(StringComparer.Ordinal)
        {
            [Wife] = DramaFixtures.Agent(Wife, "wife", location: DramaFixtures.LivingRoom),
            [Other] = DramaFixtures.Agent(Other, "other", location: DramaFixtures.LivingRoom),
            [sam] = DramaFixtures.Agent(sam, "other", location: DramaFixtures.LivingRoom),
        };
        var locations = agents.ToDictionary(pair => pair.Key, pair => pair.Value.LocationId, StringComparer.Ordinal);
        var bindings = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["wife"] = Wife,
            ["other"] = Other,
            ["other2"] = sam,
        };
        var next = 0;

        var opened = SceneBoundary.Apply(new SceneBoundaryRequest(
            [],
            [
                Fact("act-1", SceneBoundary.RouteOpenerFactType, ("a", Wife), ("b", Other)),
                Fact("cover-3", ConcealmentState.DyadCoverFactType,
                    ("a", Wife),
                    ("b", Other),
                    (ConcealmentState.ParticipantsArg, $"{Wife};{Other};{sam}"),
                    ("kind", "sofa"),
                    (FacadeCover.ScopeArg, FacadeCover.FacadeScope)),
            ],
            locations,
            [],
            bindings,
            null,
            null,
            false,
            StepIndex: 1,
            ClockMinute: 301,
            NextFactId: () => $"trio-{++next}",
            SceneLocationId: DramaFixtures.LivingRoom,
            PendingFrame: V2TestFrame(id) with
            {
                OpenSceneLocationId = DramaFixtures.LivingRoom,
                CurrentLocationId = DramaFixtures.LivingRoom,
                MaterialContext = $"{DramaFixtures.LivingRoom}|{Wife};{Other};{sam}",
            },
            EncounterId: id,
            AgentRuntimes: agents,
            MaxOtherMen: 2));

        var afterOpen = opened.StepFacts.Concat(opened.NewFacts).ToList();
        var openConcealment = ConcealmentState.InForce(afterOpen);
        Assert.True(openConcealment.IsConcealed(Wife));
        Assert.True(openConcealment.IsConcealed(Other));
        Assert.True(openConcealment.IsConcealed(sam));

        var closed = SceneBoundary.Apply(new SceneBoundaryRequest(
            afterOpen,
            [],
            locations,
            [],
            bindings,
            null,
            null,
            EndsEncounter: true,
            StepIndex: 2,
            ClockMinute: 302,
            NextFactId: () => $"trio-{++next}",
            SceneLocationId: DramaFixtures.LivingRoom,
            EncounterId: id,
            AgentRuntimes: agents,
            MaxOtherMen: 2));

        var close = Assert.Single(closed.NewFacts, fact => fact.FactTypeId == SceneBoundary.CloseFactType);
        Assert.Equal(SceneBoundary.DeclaredReason, close.Args["reason"]);

        var release = Assert.Single(closed.NewFacts, fact => fact.FactTypeId == ConcealmentState.DyadCoverFactType);
        Assert.Equal(ConcealmentState.NoCover, release.Args["kind"]);
        Assert.Equal(Wife, release.Args["a"]);
        Assert.Equal(Other, release.Args["b"]);
        Assert.Equal($"{Wife};{Other};{sam}", release.Args[ConcealmentState.ParticipantsArg]);
        Assert.Equal(1m, release.Args["scene"]);
        Assert.Equal(id.Value, release.Args[EncounterFrame.Args.Encounter]);
        Assert.Equal(StateCommitter.Provenance, release.Provenance);
        Assert.Equal(FactChannels.Private, release.Channel);

        var afterClose = afterOpen.Concat(closed.StepFacts).Concat(closed.NewFacts).ToList();
        var closedConcealment = ConcealmentState.InForce(afterClose);
        Assert.False(closedConcealment.IsConcealed(Wife));
        Assert.False(closedConcealment.IsConcealed(Other));
        Assert.False(closedConcealment.IsConcealed(sam));
        Assert.False(FacadeCover.HasCoverInForce(afterClose, Wife, Other));
        Assert.False(FacadeCover.HasCoverInForce(afterClose, Wife, sam));
        Assert.Empty(ActiveEncounterRegistry.ValidateCommittedState(afterClose, agents, 2, 2, id));
    }

    [Fact]
    public void ClosingEncounterWithNoActiveCover_EmitsNoSpuriousCoverReleaseFact()
    {
        var opened = Apply([Fact("act-1", SceneBoundary.RouteOpenerFactType, ("a", Wife), ("b", Other))]);

        var closedNoCover = Apply([], prior: [.. opened.StepFacts, .. opened.NewFacts], endsEncounter: true, stepIndex: 2);

        Assert.Contains(closedNoCover.NewFacts, fact => fact.FactTypeId == SceneBoundary.CloseFactType);
        Assert.DoesNotContain(closedNoCover.NewFacts, fact => fact.FactTypeId == ConcealmentState.DyadCoverFactType);

        // An encounter whose cover was already released before closing also emits no duplicate cover release fact.
        List<Fact> priorWithReleasedCover =
        [
            .. opened.StepFacts,
            .. opened.NewFacts,
            Fact("cover-on", ConcealmentState.DyadCoverFactType, ("a", Wife), ("b", Other), ("kind", "sofa")) with { StepIndex = 1 },
            Fact("cover-off", ConcealmentState.DyadCoverFactType, ("a", Wife), ("b", Other), ("kind", ConcealmentState.NoCover)) with { StepIndex = 2 },
        ];
        var closedAfterManualRelease = Apply([], prior: priorWithReleasedCover, endsEncounter: true, stepIndex: 3);

        Assert.Contains(closedAfterManualRelease.NewFacts, fact => fact.FactTypeId == SceneBoundary.CloseFactType);
        Assert.DoesNotContain(closedAfterManualRelease.NewFacts, fact => fact.FactTypeId == ConcealmentState.DyadCoverFactType);
    }

    [Fact]
    public void CoverReleaseFact_IsNotTreatedAsActiveCoverByRoomInterruption_AndClosingOnePairNeverWipesAnotherPairsNewCover()
    {
        // Regression for review Findings #3 & #4:
        // 1) A released cover(kind: "none") from an earlier closed encounter must NOT cause RoomInterruption to read
        //    an unrelated cover zone on a later uncovered encounter.
        // 2) Closing (wife, dean) on the same step (wife, sam) opens a brand-new covered encounter must NOT wipe out
        //    (wife, sam)'s cover.
        const string sam = "sam";
        const string husband = "ken";
        const string livingRoom = "living-room";
        const string garden = "garden";
        var roomWithClearSofa = new LocationDefinition(
            livingRoom,
            "Living room",
            "public",
            20m,
            [garden],
            "Open room.",
            WalkIn: true,
            CoverZones:
            [
                new CoverZone(
                    "living-room.sofa",
                    "the sofa",
                    "sofa",
                    "waist",
                    "opaque",
                    "fixed",
                    ["lap", "lower-body", "standing-grope", "seated-act"],
                    "by the hearth",
                    MaxCoveredParticipants: 2),
            ],
            Vantages:
            [
                new Vantage("living-room.door", "the door", "doorway", "standing", ["husband"], "the sofa", "door"),
            ],
            Sightlines:
            [
                new Sightline("door->sofa", "living-room.door", "living-room.sofa", [], "clear", "everything behind the sofa"),
            ]);

        // Prior step released (wife, dean)'s cover with kind: "none", then an uncovered encounter opened in living-room.
        List<Fact> priorUncovered =
        [
            Fact("c-on", ConcealmentState.DyadCoverFactType, ("a", Wife), ("b", Other), ("kind", "sofa")) with { StepIndex = 1 },
            Fact("c-off", ConcealmentState.DyadCoverFactType, ("a", Wife), ("b", Other), ("kind", ConcealmentState.NoCover)) with { StepIndex = 2 },
            Fact("open-2", SceneBoundary.OpenFactType, ("a", Wife), ("b", Other), ("scene", 2m)) with { StepIndex = 3 },
            Fact("act-2", SceneBoundary.RouteOpenerFactType, ("a", Wife), ("b", Other), ("scene", 2m)) with { StepIndex = 3 },
        ];

        // Husband enters living-room on step 4: because CoverFact returns null for kind:"none", RoomInterruption must
        // NOT falsely read the sofa's clear sightline as an active-cover breach.
        var afterWalkIn = Apply(
            [],
            prior: priorUncovered,
            locations: new Dictionary<string, string?> { [Wife] = livingRoom, [Other] = livingRoom, [husband] = garden },
            moves: [new MoveUpdate(husband, livingRoom)],
            sceneLocation: livingRoom,
            scenePlace: roomWithClearSofa,
            agentRoles: new Dictionary<string, string> { [Wife] = "wife", [Other] = "other", [husband] = "husband" },
            stepIndex: 4);
        Assert.DoesNotContain(afterWalkIn.NewFacts, fact => fact.FactTypeId == SceneBoundary.CloseFactType);

        // Now test same-step close of (wife, dean) while (wife, sam) opens a new covered encounter in garden:
        var enc1 = EncounterId.ForOpening(1, 1);
        var enc2 = EncounterId.ForOpening(5, 2);
        var frame1 = V2TestFrame(enc1) with
        {
            SceneNumber = 1,
            OpenSceneLocationId = livingRoom,
            CurrentLocationId = livingRoom,
            MaterialContext = $"{livingRoom}|{Wife};{Other}",
        };
        var frame2 = V2TestFrame(enc2) with
        {
            SceneNumber = 2,
            OpenSceneLocationId = garden,
            CurrentLocationId = garden,
            MaterialContext = $"{garden}|{Wife};{sam}",
        };
        var agents = new Dictionary<string, AgentRuntime>(StringComparer.Ordinal)
        {
            [Wife] = DramaFixtures.Agent(Wife, "wife", location: garden),
            [Other] = DramaFixtures.Agent(Other, "other", location: livingRoom),
            [sam] = DramaFixtures.Agent(sam, "other", location: garden),
        };
        List<Fact> priorPair1 =
        [
            Fact("open-1", SceneBoundary.OpenFactType, ("a", Wife), ("b", Other), ("participants", $"{Wife};{Other}"), ("scene", 1m), (EncounterFrame.Args.Encounter, enc1.Value)) with { StepIndex = 1 },
            EncounterFrame.ToFact("frame-1", frame1, 1m, StateCommitter.Provenance, 100, 1),
            Fact("cover-1", ConcealmentState.DyadCoverFactType, ("a", Wife), ("b", Other), ("kind", "sofa"), ("scene", 1m), (EncounterFrame.Args.Encounter, enc1.Value)) with { StepIndex = 1 },
        ];
        List<Fact> stepOpen2 =
        [
            Fact("act-sam", SceneBoundary.RouteOpenerFactType, ("a", Wife), ("b", sam)) with { StepIndex = 5 },
            Fact("cover-sam", ConcealmentState.DyadCoverFactType, ("a", Wife), ("b", sam), ("kind", "hedge")) with { StepIndex = 5 },
        ];

        var nextId = 0;
        var transition = SceneBoundary.Apply(new SceneBoundaryRequest(
            priorPair1,
            stepOpen2,
            new Dictionary<string, string?> { [Wife] = garden, [Other] = livingRoom, [sam] = garden },
            [new MoveUpdate(Wife, garden)],
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["wife"] = Wife, ["other"] = sam },
            null,
            null,
            EndsEncounter: false,
            StepIndex: 5,
            ClockMinute: 500,
            NextFactId: () => $"boundary-{++nextId}",
            SceneLocationId: garden,
            PendingFrame: frame2,
            EncounterId: enc2,
            AgentRuntimes: agents,
            MaxOtherMen: 2));

        var allAfter = priorPair1.Concat(transition.StepFacts).Concat(transition.NewFacts).ToList();
        var concealment = ConcealmentState.InForce(allAfter);
        // (wife, dean)'s cover MUST be released while (wife, sam)'s brand-new hedge cover MUST remain intact.
        Assert.False(concealment.IsConcealed(Other));
        Assert.True(concealment.SharesGroupWith(Wife, sam));
        Assert.Equal("hedge", concealment.CoverOf(sam));
    }

    [Fact]
    public void AnInterruptedFact_ClosesAnUncoveredPrivateScene_AndHoldsACoveredFacade()
    {
        // D-621 Slice 4: Private closes as interruption; a covered Facade holds its cover (the husband saw nothing).
        var privateOpen = Apply([Fact("slip", SceneBoundary.RouteOpenerFactType, ("a", Wife), ("b", Other))
            with { Channel = FactChannels.Public }]);
        var privateClosed = Apply(
            [Fact("interrupted-private", "interrupted", ("a", Ken), ("b", Wife), ("how", "unaware"))
                with { Channel = FactChannels.Public }],
            prior: [.. privateOpen.StepFacts, .. privateOpen.NewFacts]);
        var privateClose = Assert.Single(privateClosed.NewFacts, fact => fact.FactTypeId == SceneBoundary.CloseFactType);
        Assert.Equal(SceneBoundary.InterruptionReason, privateClose.Args["reason"]);

        var coverOpen = Apply([Fact("cover", ConcealmentState.DyadCoverFactType, ("a", Wife), ("b", Other), ("kind", "table"))]);
        var coverHeld = Apply(
            [Fact("interrupted-cover", "interrupted", ("a", Ken), ("b", Wife), ("how", "unaware"))
                with { Channel = FactChannels.Public }],
            prior: [.. coverOpen.StepFacts, .. coverOpen.NewFacts]);
        Assert.DoesNotContain(coverHeld.NewFacts, fact => fact.FactTypeId == SceneBoundary.CloseFactType);
    }

    private static SceneBoundaryResult Apply(
        IReadOnlyList<Fact> step,
        IReadOnlyList<Fact>? prior = null,
        IReadOnlyDictionary<string, string?>? locations = null,
        IReadOnlyList<MoveUpdate>? moves = null,
        string? satiety = null,
        ICelState? view = null,
        bool endsEncounter = false,
        string? sceneLocation = null,
        LocationDefinition? scenePlace = null,
        IReadOnlyDictionary<string, string>? agentRoles = null,
        EncounterFrame? pendingFrame = null,
        int stepIndex = 1)
    {
        var factId = 0;
        return SceneBoundary.Apply(new SceneBoundaryRequest(
            prior ?? [],
            step,
            locations ?? new Dictionary<string, string?> { [Wife] = GuestRoom, [Other] = GuestRoom },
            moves ?? [],
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["wife"] = Wife, ["other"] = Other },
            satiety,
            view,
            endsEncounter,
            StepIndex: stepIndex,
            ClockMinute: 300 + stepIndex,
            NextFactId: () => "boundary-" + (++factId),
            SceneLocationId: sceneLocation,
            ScenePlace: scenePlace,
            AgentRoles: agentRoles ?? new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [Wife] = "wife",
                [Other] = "other",
                [Ken] = "husband",
            },
            PendingFrame: pendingFrame));
    }

    private static EncounterFrame TestFrame()
        => EncounterFrameResolver.Resolve(
            DramaFixtures.BudgetPolicyTable(),
            ActSituationKind.Brief,
            encounterNumber: 1,
            sceneNumber: 1,
            openSceneLocationId: GuestRoom,
            currentLocationId: GuestRoom);

    private static EncounterFrame V2TestFrame(EncounterId id)
        => TestFrame() with
        {
            EncounterId = id,
            MaterialChangeSeq = 0,
            Axes = new EncounterAxes(
                EncounterSetting.Private,
                EncounterExposure.None,
                EncounterHusbandRole.Absent,
                EncounterTime.Some,
                EncounterOrigin.Spontaneous,
                EncounterOtherManBand.Multiple),
            MaterialContext = $"{GuestRoom}|{Wife};{Other};sam",
            FinishPolicy = EncounterFinishPolicy.AllActiveMenMustFinish,
            AllowPartialDepartureContinuation = true,
            Disposition = EncounterDisposition.Active,
        };

    private static FakeCelState SatietyView(decimal arousal, decimal oversensitivity)
    {
        var view = new FakeCelState();
        view.AddAgent(Wife);
        view.AddAgent(Other);
        view.SetPresence(Wife, GuestRoom);
        view.SetPresence(Other, GuestRoom);
        view.SetAgentDimension(Wife, "affect.arousal", arousal);
        view.SetAgentDimension(Wife, "affect.oversensitivity", oversensitivity);
        view.SetAgentDimension(Other, "affect.arousal", 60m);
        return view;
    }

    private static Fact Fact(string id, string type, params (string Key, object Value)[] args)
    {
        var sorted = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var pair in args)
        {
            sorted[pair.Key] = pair.Value;
        }

        return new Fact(id, type, sorted, "Engine", FactChannels.Private, true, 300, 1, false, null, null);
    }

    /// <summary>The shipped satiety predicate, read from the pack (decision 12: pack data, never a code constant).</summary>
    private static string? ShippedSatiety()
    {
        var packDir = Path.Combine(TestRepositoryRoot.Find(), PackRoot, CatalogKinds.ScenarioSetup);
        foreach (var file in Directory.EnumerateFiles(packDir, "*.md").Order(StringComparer.Ordinal))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var payload = Assert.IsType<ScenarioSetup>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
            if (payload.SceneSatiety is not null)
            {
                return payload.SceneSatiety;
            }
        }

        return null;
    }
}
