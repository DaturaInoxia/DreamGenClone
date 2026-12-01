using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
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

    [Fact]
    public void FirstIntimacyStep_OpensOneScene_AndStampsTheFactWithIt()
    {
        var step = new List<Fact> { Fact("f1", SceneBoundary.IntimacyStepFactType, ("a", Wife), ("b", Other), ("code", "1a")) };

        var result = Apply(step);

        var open = Assert.Single(result.NewFacts);
        Assert.Equal(SceneBoundary.OpenFactType, open.FactTypeId);
        Assert.Equal(1m, open.Args["scene"]);
        Assert.Equal(Wife, open.Args["a"]);
        Assert.Equal(Other, open.Args["b"]);
        Assert.Equal(FactChannels.Private, open.Channel);

        var stamped = Assert.Single(result.StepFacts);
        Assert.Equal(1m, stamped.Args["scene"]);
    }

    [Fact]
    public void RetriedStep_OpensExactlyOnce()
    {
        // A failed attempt commits NOTHING, so the retry starts from the same prior facts and the fact-store guard must
        // still produce exactly one scene-open. A re-commit of the same step (the open already in state) must not open a
        // second one either: "open only when count(open for pair) == count(close for pair)".
        var step = new List<Fact> { Fact("f1", SceneBoundary.IntimacyStepFactType, ("a", Wife), ("b", Other), ("code", "1a")) };
        var first = Apply(step);
        var second = Apply(step, prior: first.NewFacts);

        Assert.Single(first.NewFacts);
        Assert.Empty(second.NewFacts);
        Assert.Equal(1m, Assert.Single(first.NewFacts).Args["scene"]);
        Assert.Equal(1m, Assert.Single(second.StepFacts).Args["scene"]);
    }

    [Fact]
    public void TwoPairs_CountIndependently_AndASeparationClosesOnlyItsOwnPair()
    {
        var pairStep = new List<Fact>
        {
            Fact("f1", SceneBoundary.IntimacyStepFactType, ("a", Wife), ("b", Other), ("code", "1a")),
        };
        var first = Apply(pairStep);

        // A second pair opens the NEXT global ordinal (the identity is global, the open state is pair-scoped).
        var otherPair = new List<Fact>
        {
            Fact("f2", SceneBoundary.IntimacyStepFactType, ("a", Ken), ("b", "guest-1"), ("code", "1a")),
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

        var open = new List<Fact> { Fact("f0", SceneBoundary.IntimacyStepFactType, ("a", Wife), ("b", Other), ("code", "1a")) };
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
            Fact("f1", SceneBoundary.IntimacyStepFactType, ("a", Wife), ("b", Other), ("code", "4a")),
            Fact("f2", SceneBoundary.FinishFactType, ("a", Other), ("b", Wife), ("place", "On Stomach"), ("act", "manual")),
        };

        var result = Apply(step);

        Assert.Equal(1m, Assert.Single(result.NewFacts, fact => fact.FactTypeId == SceneBoundary.OpenFactType).Args["scene"]);
        Assert.All(result.StepFacts, fact => Assert.Equal(1m, fact.Args["scene"]));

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
        var opened = Apply([Fact("f1", SceneBoundary.IntimacyStepFactType, ("a", Wife), ("b", Other), ("code", "2a"))]);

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
        var sceneOne = Apply([Fact("f1", SceneBoundary.IntimacyStepFactType, ("a", Wife), ("b", Other), ("code", "2a"))]);
        var refusal = Apply(
            [Fact("f2", SceneBoundary.BoundaryAssertedFactType, ("a", Wife), ("b", Other))],
            prior: sceneOne.NewFacts);
        Assert.Equal(1m, Assert.Single(refusal.StepFacts).Args["scene"]);

        var splitLocations = new Dictionary<string, string?> { [Wife] = Garden, [Other] = GuestRoom };
        var closed = Apply([], prior: [.. sceneOne.NewFacts, refusal.StepFacts[0]], locations: splitLocations);

        var resumedLocations = new Dictionary<string, string?> { [Wife] = Garden, [Other] = Garden };
        var sceneTwo = Apply(
            [Fact("f3", SceneBoundary.IntimacyStepFactType, ("a", Wife), ("b", Other), ("code", "2b"))],
            prior: [.. sceneOne.NewFacts, refusal.StepFacts[0], .. closed.NewFacts],
            locations: resumedLocations);

        Assert.Equal(2m, Assert.Single(sceneTwo.NewFacts).Args["scene"]);
        Assert.Equal(2m, Assert.Single(sceneTwo.StepFacts).Args["scene"]);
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
        var opened = Apply([Fact("f1", SceneBoundary.IntimacyStepFactType, ("a", Wife), ("b", Other), ("code", "1a"))]);
        Assert.True(opened.NewFacts.Any(fact => fact.FactTypeId == SceneBoundary.OpenFactType));

        // The act that opened the scene is still in progress: the close must end it too.
        var openAct = Fact(
            "f-act",
            "act-in-progress",
            ("a", Wife),
            ("b", Other),
            ("code", "1a"),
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

    [Fact]
    public void ADiscovery_ClosesOnInterruption_AndADeclaredEndClosesAsDeclared()
    {        var opened = Apply([Fact("f1", SceneBoundary.IntimacyStepFactType, ("a", Wife), ("b", Other), ("code", "1a"))]);

        var discovered = Apply(
            [Fact("f2", SceneBoundary.DiscoveredFactType, ("a", Wife), ("b", Other))],
            prior: opened.NewFacts);

        Assert.Equal(SceneBoundary.InterruptionReason, Assert.Single(discovered.NewFacts).Args["reason"]);

        var declared = Apply([], prior: opened.NewFacts, endsEncounter: true);
        Assert.Equal(SceneBoundary.DeclaredReason, Assert.Single(declared.NewFacts).Args["reason"]);
    }

    [Fact]
    public void ANearDiscovery_ClosesOnlyWhenItRecordsThatTheyWereSeen()
    {
        var opened = Apply([Fact("f1", SceneBoundary.IntimacyStepFactType, ("a", Wife), ("b", Other), ("code", "1a"))]);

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

        // ... and being SEEN ends it (path vi's evidence, one beat before the discovery).
        var saw = Apply(
            [Fact("f5", SceneBoundary.NearDiscoveryFactType, ("a", Wife), ("b", Other), ("how", "saw"))],
            prior: opened.NewFacts);
        Assert.Equal(SceneBoundary.InterruptionReason, Assert.Single(saw.NewFacts).Args["reason"]);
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

    private static SceneBoundaryResult Apply(
        IReadOnlyList<Fact> step,
        IReadOnlyList<Fact>? prior = null,
        IReadOnlyDictionary<string, string?>? locations = null,
        IReadOnlyList<MoveUpdate>? moves = null,
        string? satiety = null,
        ICelState? view = null,
        bool endsEncounter = false)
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
            StepIndex: 1,
            ClockMinute: 300,
            NextFactId: () => "boundary-" + (++factId)));
    }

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
