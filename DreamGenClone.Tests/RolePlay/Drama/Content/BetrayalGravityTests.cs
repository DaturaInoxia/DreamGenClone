using DreamGenClone.Domain.RolePlay.Drama;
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

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// THE CHEATING GRADIENT (2026-11-23): touching over clothes, hand stimulation, being fingered, a handjob and a blowjob
/// are NOT as much cheating as sex, and the wife knows it — "it was only a handjob, it is not like we had sex". This
/// suite pins the operator's four consequences as deterministic proofs (no rendered session; the operator runs the sweep):
/// <list type="bullet">
/// <item><b>(a)</b> the weight is authored on the content, recorded per act and differs by rung;</item>
/// <item><b>(b)</b> below the sex threshold (80) her self-justification is available AND required in the prose, and above
/// it the fact is absent and the guilt lands in full;</item>
/// <item><b>(c)</b> the resistance gate is PER ACT: the same state lets a handjob land and refuses intercourse;</item>
/// <item><b>(d)</b> a hand or mouth finish is a complete scene: the boundary closes it and the escalation reservation stops
/// forcing the pair deeper;</item>
/// <item><b>(e)</b> her confession and his discovery name the act and its weight, not the binary "cheated", and the arc
/// records consummation only at the sex band.</item>
/// </list>
/// </summary>
public sealed class BetrayalGravityTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";
    private const string PartyScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void CommitRejectsMissingAuthoredActWords(string? what)
    {
        var beat = BetrayalTestStorylet("test.beat", 15, what);
        var error = Assert.Throws<DramaConfigurationException>(() =>
            ApplyBetrayal(beat, DramaFixtures.State(agents: DramaFixtures.DefaultAgents())));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("test.beat", error.Message);
        Assert.Contains("betrayalWhat", error.Message);
    }

    [Fact]
    public void StateCommitterPropagatesMissingAuthoredActWords()
    {
        var beat = DramaFixtures.MakeStorylet(
            "test.betrayal-commit",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            tags: ["ladder", "agenda:intimacy"],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '4a'}, channel: 'Private')"]);
        beat = beat with { Payload = beat.Payload with { BetrayalGravity = 15, BetrayalWhat = null } };

        var error = Assert.Throws<DramaConfigurationException>(() =>
            Commit(beat.Id, beat, DramaFixtures.State(agents: DramaFixtures.DefaultAgents())));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("Storylet 'test.betrayal-commit' declares betrayalGravity but has no betrayalWhat.", error.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void CommitRejectsMissingStagedActWords(string? what)
    {
        var beat = BetrayalTestStorylet("test.beat", 15, "first act");
        var staged = BetrayalTestStorylet("ladder.test", 40, what);
        var error = Assert.Throws<DramaConfigurationException>(() =>
            ApplyBetrayal(beat, DramaFixtures.State(agents: DramaFixtures.DefaultAgents()), [staged]));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("ladder.test", error.Message);
        Assert.Contains("betrayalWhat", error.Message);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CommitRejectsMissingSelectedSceneFloorWordsWithoutChangingHistoricalInspection(bool omitWhat)
    {
        var state = OpenSceneState(40m, "");
        if (omitWhat)
        {
            state.Facts.Single(fact => fact.FactTypeId == BetrayalGravity.ActFactType).Args.Remove("what");
        }

        var beat = BetrayalTestStorylet("test.beat", 15, "first act");
        Assert.Equal("", BetrayalPass.OpenSceneHigh(state, Wife)!.What);

        var error = Assert.Throws<DramaConfigurationException>(() => ApplyBetrayal(beat, state));

        Assert.Equal("DRAMA-CFG-003", error.Code);
        Assert.Contains("open-scene betrayal floor", error.Message);
        Assert.Contains("what", error.Message);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CommitAndDiagnosticNameTheActOwningTheSelectedFloor(bool stagedFloor)
    {
        var beat = BetrayalTestStorylet("test.beat", 15, "first act");
        var state = stagedFloor
            ? DramaFixtures.State(agents: DramaFixtures.DefaultAgents())
            : OpenSceneState(40m, "floor act");
        var staged = BetrayalTestStorylet("ladder.test", 40, "floor act");

        var result = ApplyBetrayal(beat, state, stagedFloor ? [staged] : null)!;

        var act = Assert.Single(result.Facts, fact => fact.FactTypeId == BetrayalGravity.ActFactType);
        Assert.Equal(40m, act.Args["gravity"]);
        Assert.Equal("floor act", act.Args["what"]);
        Assert.Contains("act:floor act:gravity=40", result.Detail);
    }

    [Fact]
    public void CommitAndDiagnosticKeepTheAuthoredActWhenThereIsNoFloor()
    {
        var beat = BetrayalTestStorylet("test.beat", 15, "first act");
        var state = DramaFixtures.State(agents: DramaFixtures.DefaultAgents());

        var result = ApplyBetrayal(beat, state)!;

        var act = Assert.Single(result.Facts, fact => fact.FactTypeId == BetrayalGravity.ActFactType);
        Assert.Equal("first act", act.Args["what"]);
        Assert.Contains("act:first act:gravity=15", result.Detail);
    }

    [Fact]
    public void RefusedActDoesNotDemandActWordsAtCommit()
    {
        var beat = BetrayalTestStorylet("test.beat", 15, null);
        var state = DramaFixtures.State(agents: DramaFixtures.DefaultAgents());
        var refused = DramaFixtures.MakeFact(
            "test:refused", "intimacy-attempt", args: [("a", (object)Wife)]);

        Assert.Null(BetrayalPass.Apply(state, beat.Payload, DramaFixtures.Plan(beat.Id), [refused], DramaFixtures.FactIds()));
    }

    private static StoryletEntry BetrayalTestStorylet(string id, int gravity, string? what)
    {
        var entry = DramaFixtures.MakeStorylet(id);
        return entry with { Payload = entry.Payload with { BetrayalGravity = gravity, BetrayalWhat = what } };
    }

    private static BetrayalResult? ApplyBetrayal(
        StoryletEntry beat,
        DramaState state,
        IReadOnlyList<StoryletEntry>? storylets = null)
    {
        var landed = DramaFixtures.MakeFact(
            "test:landed",
            SceneBoundary.IntimacyStepFactType,
            args: [("a", (object)Wife), ("b", (object)Other), ("code", (object)"test")]);
        return BetrayalPass.Apply(state, beat.Payload, DramaFixtures.Plan(beat.Id), [landed], DramaFixtures.FactIds(), storylets);
    }

    // ── (a) the gravity table: authored per rung, differs by rung, group higher ─────────────────────────────────────

    /// <summary>
    /// The operator's scale, read off the shipped ladder payloads. The lower rungs are one band (clothes), the middle
    /// steps are where the acts become distinct (hands 25-42), oral is its own band (45-50) and intercourse is 80.
    /// </summary>
    [Theory(Skip = "D-132: retired-ladder fixture - authored per-rung betrayal weights are retired; the gravity sequence is D-051/D-128")]
    [InlineData("1b", 10)]
    [InlineData("1c", 10)]
    [InlineData("1f", 10)]
    [InlineData("2a", 15)]
    [InlineData("2d", 15)]
    [InlineData("3a", 25)]
    [InlineData("3b", 25)]
    [InlineData("3c", 28)]
    [InlineData("4c", 30)]
    [InlineData("4b", 35)]
    [InlineData("4a", 40)]
    [InlineData("4d", 42)]
    [InlineData("5b", 45)]
    [InlineData("7b", 50)]
    [InlineData("8b", 80)]
    [InlineData("8g", 80)]
    public void LevelProofA_EveryLadderActCarriesItsAuthoredBetrayalWeight(string code, int expected)
    {
        var payload = Storylet("ladder." + code).Payload;

        Assert.Equal(expected, payload.BetrayalGravity);
        Assert.False(string.IsNullOrWhiteSpace(payload.BetrayalWhat));
        Assert.Equal(expected, (int)payload.BetrayalGravity!);
    }

    /// <summary>
    /// <c>1a</c> is pre-touch tension, not an act: it declares no weight, so a wife sharing a charged look records no
    /// betrayal and the pass writes nothing for the rung. The scale starts at the first contact through fabric (1b, 10).
    /// </summary>
    [Fact(Skip = "D-132: retired-ladder fixture - authored per-rung betrayal weights are retired; the gravity sequence is D-051/D-128")]
    public void LevelProofA_TheContactlessFirstRungIsNotAnActOnTheScale()
    {
        var payload = Storylet("ladder.1a").Payload;

        Assert.Null(payload.BetrayalGravity);
        Assert.Null(payload.BetrayalWhat);
        Assert.Equal(10, (int)Storylet("ladder.1b").Payload.BetrayalGravity!);
    }

    /// <summary>
    /// Every group act is authored higher than the same act with one man: the mildest group act (bringing the second man
    /// in, 55) is above oral, and every core group act (90-95) is above intercourse (80). The collection sits at its own
    /// lesser acts (15-45) because juggling is not a room of three.
    /// </summary>
    [Fact(Skip = "D-132: retired-ladder fixture - authored per-rung betrayal weights are retired; the gravity sequence is D-051/D-128")]
    public void LevelProofA_GroupActsAreHigherThanTheSameActWithOneMan()
    {
        var intercourse = (int)Storylet("ladder.8b").Payload.BetrayalGravity!;
        Assert.Equal(80, intercourse);

        var groupGathers = (int)Storylet("group.gathers-them").Payload.BetrayalGravity!;
        Assert.True(groupGathers > (int)Storylet("ladder.7b").Payload.BetrayalGravity!,
            "even the gathering act must be authored above oral");

        foreach (var id in new[]
                 {
                     "group.takes-two", "group.directs-them", "group.between-them", "group.watches-them",
                     "group.after", "group.husband-joins", "group.husband-waits",
                 })
        {
            var gravity = (int)Storylet(id).Payload.BetrayalGravity!;
            Assert.True(gravity > intercourse, $"{id} is {gravity}, not above intercourse {intercourse}");
        }

        foreach (var id in new[]
                 {
                     "collect.sees-one-then-the-other", "collect.keeps-them-apart", "collect.one-finds-out",
                     "collect.favourite", "collect.near-meet", "collect.plays-them",
                 })
        {
            var gravity = (int)Storylet(id).Payload.BetrayalGravity!;
            Assert.True(gravity < intercourse, $"{id} is a collection act and must stay below intercourse");
            Assert.True(gravity <= 45, $"{id} is {gravity}; the collection's own acts are hand/oral-level, never group");
        }
    }

    /// <summary>
    /// Every act-bearing family declares the weight, and nothing else does: a finish family (hand/oral/penetrative) and a
    /// theme or agenda beat are the control. The engine never hard-codes a rung's weight — the payload is the source.
    /// </summary>
    [Fact(Skip = "D-132: retired-ladder fixture - authored per-rung betrayal weights are retired; the gravity sequence is D-051/D-128")]
    public void LevelProofA_TheWeightIsContentAuthored_OnActsAndNowhereElse()
    {
        foreach (var id in new[] { "finish.manual.him", "finish.oral.him", "finish.penetrative", "finish.grinding" })
        {
            Assert.NotNull(Storylet(id).Payload.BetrayalGravity);
        }

        Assert.Null(Storylet("wife.socialize").Payload.BetrayalGravity);
        Assert.Null(Storylet("wife.keep-distance").Payload.BetrayalGravity);
        Assert.Null(Storylet("theme.affair.spark").Payload.BetrayalGravity);
    }

    // ── (a) the commit-stage record: journaled, per act, monotonic ────────────────────────────────────────────────

    [Fact(Skip = "D-132: retired-ladder fixture - authored per-rung betrayal weights are retired; the gravity sequence is D-051/D-128")]
    public void LevelProofA_TheCommitRecordsTheActWithItsWeightAndBand_AndJournalsIt()
    {
        var handjob = CommitAct("ladder.4a");

        var act = Assert.Single(handjob.NewFacts, fact => fact.FactTypeId == BetrayalGravity.ActFactType);
        Assert.Equal(40m, act.Args["gravity"]);
        Assert.Equal("hands", act.Args["band"]);
        Assert.Equal("a handjob", act.Args["what"]);
        Assert.Equal(Wife, act.Args["a"]);
        Assert.Equal(Other, act.Args["b"]);
        var update = Assert.Single(handjob.DimensionUpdates, update =>
            update.Path == $"agent.{Wife}.{BetrayalGravity.AgentDimension}");
        Assert.Equal(0m, update.Before);
        Assert.Equal(40m, update.After);

        // A deeper act raises the SAME dimension (the record of how far the night went), and the fact carries the weight.
        var sex = CommitAct("ladder.8b");
        var sexAct = Assert.Single(sex.NewFacts, fact => fact.FactTypeId == BetrayalGravity.ActFactType);
        Assert.Equal(80m, sexAct.Args["gravity"]);
        Assert.Equal("sex", sexAct.Args["band"]);
        Assert.Equal("intercourse", sexAct.Args["what"]);
        var sexUpdate = Assert.Single(sex.DimensionUpdates, update =>
            update.Path == $"agent.{Wife}.{BetrayalGravity.AgentDimension}");
        Assert.Equal(0m, sexUpdate.Before);
        Assert.Equal(80m, sexUpdate.After);
    }

    /// <summary>
    /// D-046/D-051 (2026-11-25): the recorded weight never falls inside an OPEN scene. Session 12caf9d3 wrote
    /// <c>betrayal-act{gravity: 40}</c> and then 35 and then 30 on consecutive beats of the same scene — three descending
    /// records for a night whose page had not un-happened anything. The act already recorded in the scene is the floor:
    /// a later beat may raise the weight, and when it is authored lower the record keeps the scene's high and names the
    /// act that high belongs to, so "a kiss" is never printed next to a handjob's weight.
    /// </summary>
    [Fact(Skip = "D-132: retired-ladder fixture - authored per-rung betrayal weights are retired; the gravity sequence is D-051/D-128")]
    public void LevelProofA_TheGradientNeverFallsInsideAnOpenScene()
    {
        // An open scene with a handjob already recorded: 40, "a handjob",
        var state = OpenSceneState(gravity: 40m, what: "a handjob");

        // … and the next beat of that scene is authored shallower (4c, grinding naked, 30).
        Assert.Equal(30, (int)Storylet("ladder.4c").Payload.BetrayalGravity!);
        var shallower = Commit("ladder.4c", Storylet("ladder.4c"), state);

        var act = Assert.Single(shallower.NewFacts, fact => fact.FactTypeId == BetrayalGravity.ActFactType);
        Assert.Equal(40m, act.Args["gravity"]);
        Assert.Equal("hands", act.Args["band"]);
        Assert.Equal("a handjob", act.Args["what"]);

        // The scene's high is what the next recorded beat reads, and a DEEPER act still raises it.
        var deeper = Commit("ladder.8b", Storylet("ladder.8b"), state);
        var deepAct = Assert.Single(deeper.NewFacts, fact => fact.FactTypeId == BetrayalGravity.ActFactType);
        Assert.Equal(80m, deepAct.Args["gravity"]);
        Assert.Equal("intercourse", deepAct.Args["what"]);
    }

    /// <summary>
    /// The one place the plan allows the number to fall: a NEW scene. Once the previous scene has closed, the run that the
    /// monotonic rule protects is over, so the next beat records its own act's weight.
    /// </summary>
    [Fact(Skip = "D-132: retired-ladder fixture - authored per-rung betrayal weights are retired; the gravity sequence is D-051/D-128")]
    public void LevelProofA_TheGradientRestartsAcrossASceneBoundary()
    {
        var state = OpenSceneState(gravity: 40m, what: "a handjob", closed: true);

        Assert.Null(BetrayalPass.OpenSceneHigh(state, Wife));

        var shallower = Commit("ladder.4c", Storylet("ladder.4c"), state);
        var act = Assert.Single(shallower.NewFacts, fact => fact.FactTypeId == BetrayalGravity.ActFactType);
        Assert.Equal(30m, act.Args["gravity"]);
        Assert.Equal("grinding naked", act.Args["what"]);
    }

    /// <summary>
    /// A REFUSED crossing commits <c>intimacy-attempt</c>, not an act: the pass records nothing, her justification is not
    /// written, and no guilt lands. The gradient describes what she did, never what was attempted.
    /// </summary>
    [Fact(Skip = "D-132: retired-ladder fixture - authored per-rung betrayal weights are retired; the gravity sequence is D-051/D-128")]
    public void LevelProofA_ARefusedCrossingRecordsNoBetrayalAndNoGuilt()
    {
        var refused = CommitAct("ladder.1c", outcome: "resist");

        Assert.DoesNotContain(refused.NewFacts, fact => fact.FactTypeId == BetrayalGravity.ActFactType);
        Assert.DoesNotContain(refused.NewFacts, fact => fact.FactTypeId == BetrayalGravity.JustifiedFactType);
        Assert.DoesNotContain(refused.DimensionUpdates, update =>
            update.Path.EndsWith(BetrayalGravity.AgentDimension, StringComparison.Ordinal));
        Assert.DoesNotContain(refused.DimensionUpdates, update =>
            update.Path == $"agent.{Wife}.affect.guilt");
    }

    // ── (b) self-justification: available and REQUIRED below 80, absent above ─────────────────────────────────────

    [Fact(Skip = "D-132: retired-ladder fixture - authored per-rung betrayal weights are retired; the gravity sequence is D-051/D-128")]
    public void LevelProofB_BelowTheSexThreshold_TheProseIsRequiredToShowTheJustification()
    {
        // A non-crossing rung always lands, so the clause is on the storylet contract.
        Assert.Contains(BetrayalGravity.JustificationClause, Storylet("ladder.4a").Payload.Contract.MustInclude);

        // A crossing rung carries it on the LANDED branch only: a refused first kiss must not be required to justify.
        var kiss = Storylet("ladder.1c").Payload;
        var cross = Assert.Single(kiss.Checks[0].Outcomes, outcome => outcome.Id == "cross");
        var resist = Assert.Single(kiss.Checks[0].Outcomes, outcome => outcome.Id == "resist");
        Assert.Contains(BetrayalGravity.JustificationClause, cross.Contract.MustInclude);
        Assert.DoesNotContain(BetrayalGravity.JustificationClause, resist.Contract.MustInclude);

        // The collection acts are below the threshold and carry it too; a group act is above and does not.
        Assert.Contains(BetrayalGravity.JustificationClause, Storylet("collect.favourite").Payload.Contract.MustInclude);
        Assert.DoesNotContain(BetrayalGravity.JustificationClause, Storylet("group.takes-two").Payload.Contract.MustInclude);

        // A hand/mouth finish is still a lesser act, so the finish contract carries it; intercourse does not.
        Assert.Contains(BetrayalGravity.JustificationClause, Storylet("finish.manual.him").Payload.Contract.MustInclude);
        Assert.Contains(BetrayalGravity.JustificationClause, Storylet("finish.oral.him").Payload.Contract.MustInclude);
        Assert.DoesNotContain(
            BetrayalGravity.JustificationClause,
            Storylet("finish.penetrative").Payload.Contract.MustInclude);
    }

    [Fact(Skip = "D-132: retired-ladder fixture - authored per-rung betrayal weights are retired; the gravity sequence is D-051/D-128")]
    public void LevelProofB_BelowTheThreshold_TheFactIsWrittenAndTheGuiltIsDamped_AboveItTheGuiltLands()
    {
        // 40 (a handjob): the justification is available. The act is DUE 5.0 guilt (40 / 8) and the justification lands a
        // quarter of it (1.25), spending one point of her conscience.
        var handjob = CommitAct("ladder.4a");
        var justified = Assert.Single(handjob.NewFacts, fact => fact.FactTypeId == BetrayalGravity.JustifiedFactType);
        Assert.Equal(40m, justified.Args["gravity"]);
        Assert.Equal("hands", justified.Args["band"]);
        Assert.Equal("a handjob", justified.Args["what"]);
        var handjobGuilt = Assert.Single(handjob.DimensionUpdates, update => update.Path == $"agent.{Wife}.affect.guilt");
        Assert.Equal(1.25m, handjobGuilt.After);
        var conscience = Assert.Single(handjob.DimensionUpdates, update =>
            update.Path == $"agent.{Wife}.disposition.conscience");
        Assert.Equal(39m, conscience.After);

        // 80 (intercourse): the justification is UNAVAILABLE, the fact is absent and the FULL 10.0 lands; her conscience
        // is not spent, because there is no "it was not really sex" to tell herself.
        var sex = CommitAct("ladder.8b");
        Assert.DoesNotContain(sex.NewFacts, fact => fact.FactTypeId == BetrayalGravity.JustifiedFactType);
        var sexGuilt = Assert.Single(sex.DimensionUpdates, update => update.Path == $"agent.{Wife}.affect.guilt");
        Assert.Equal(10m, sexGuilt.After);
        Assert.DoesNotContain(sex.DimensionUpdates, update =>
            update.Path == $"agent.{Wife}.disposition.conscience");

        // The scale's own arithmetic, so the numbers above are not re-derived in the test.
        Assert.True(BetrayalGravity.JustificationAvailable(75));
        Assert.False(BetrayalGravity.JustificationAvailable(80));
        Assert.Equal(5m, BetrayalGravity.GuiltDue(40));
        Assert.Equal(1.25m, BetrayalGravity.LandedGuilt(40));
        Assert.Equal(10m, BetrayalGravity.LandedGuilt(80));
    }

    // ── (c) the per-act gate: a handjob lands while the same state refuses intercourse ───────────────────────────

    [Fact(Skip = "D-132: retired-ladder fixture - authored per-rung betrayal weights are retired; the gravity sequence is D-051/D-128")]
    public void LevelProofC_TheSameStateAllowsAHandjobAndRefusesIntercourse()
    {
        // Her boundary and conscience both 68 -> resistance 0.68. That is under the handjob's ceiling (0.71) and over
        // intercourse's (0.62), so the SAME state answers the two acts differently.
        Assert.True(Eligible("ladder.4a", resistance: 68, priorCode: "3c"));
        Assert.False(Eligible("ladder.8b", resistance: 68, priorCode: "8a"));

        // The gate opens for intercourse only once her resistance is below 0.62.
        Assert.True(Eligible("ladder.8b", resistance: 61, priorCode: "8a"));
        Assert.False(Eligible("ladder.8b", resistance: 63, priorCode: "8a"));

        // And the mouth band sits between them: at 0.68 a blowjob is still allowed (its ceiling is 0.69875).
        Assert.True(Eligible("ladder.5b", resistance: 68, priorCode: "5a"));

        // The exclusions are the gate's arithmetic, not a second rule: the threshold is 0.80 - 0.225 * g / 100.
        Assert.Equal(0.71m, BetrayalGravity.Threshold(40));
        Assert.Equal(0.6988m, BetrayalGravity.Threshold(45));
        Assert.Equal(0.62m, BetrayalGravity.Threshold(80));
        Assert.Equal(0.575m, BetrayalGravity.Threshold(100));
    }

    // ── (d) a hand or mouth finish is a complete scene ───────────────────────────────────────────────────────────

    [Fact(Skip = "D-132: retired-ladder fixture - authored per-rung betrayal weights are retired; the gravity sequence is D-051/D-128")]
    public void LevelProofD_AHandOrOralFinishIsLegitimateEnd_AndTheEscalationReservationStops()
    {
        var window = new IntensityWindow(1, 5);
        var hand = new SceneSelectionContext(true, true, false)
        {
            LadderDepth = 4,
            Finishes = [new SceneFinish("manual", "will", "On Stomach")],
        };
        var mouth = new SceneSelectionContext(true, true, false)
        {
            LadderDepth = 4,
            Finishes = [new SceneFinish("oral", "will", "In Mouth Swallow")],
        };
        var intercourse = new SceneSelectionContext(true, true, false)
        {
            LadderDepth = 4,
            Finishes = [new SceneFinish("penetrative", "will", "Creampie")],
        };
        var grinding = new SceneSelectionContext(true, true, false)
        {
            LadderDepth = 4,
            Finishes = [new SceneFinish("grinding", "will", "On Thighs")],
        };
        var noFinish = new SceneSelectionContext(true, true, false) { LadderDepth = 4 };

        Assert.True(StoryletSelector.EscalationReservationCeilingReached(hand, window),
            "a scene that has already finished at the hand has reached its legitimate end");
        Assert.True(StoryletSelector.EscalationReservationCeilingReached(mouth, window),
            "a scene that has already finished at the mouth has reached its legitimate end");
        Assert.False(StoryletSelector.EscalationReservationCeilingReached(intercourse, window),
            "intercourse is not a lesser act: the ceiling rule is the hand/oral one");
        Assert.False(StoryletSelector.EscalationReservationCeilingReached(grinding, window));
        Assert.False(StoryletSelector.EscalationReservationCeilingReached(noFinish, window));
    }

    /// <summary>
    /// The boundary's half: the pack-authored <c>sceneSatiety</c> now ends the encounter on the step a manual or oral
    /// finish commits, for either finisher. A finish from an earlier step leaves a later scene alone, and a penetrative
    /// finish does not close it by this rule.
    /// </summary>
    [Fact(Skip = "D-132: retired-ladder fixture - authored per-rung betrayal weights are retired; the gravity sequence is D-051/D-128")]
    public void LevelProofD_TheBoundaryClosesTheSceneOnAHandOrOralFinish()
    {
        var satiety = Scenario(PartyScenarioId).SceneSatiety;
        Assert.False(string.IsNullOrWhiteSpace(satiety));
        var expression = CelParser.Parse(satiety!);

        Assert.Equal(true, Evaluate(expression, SatietyState("manual", Other, atStep: 7, stateStep: 7)));
        Assert.Equal(true, Evaluate(expression, SatietyState("oral", Other, atStep: 7, stateStep: 7)));
        Assert.Equal(true, Evaluate(expression, SatietyState("manual", Wife, atStep: 7, stateStep: 7)));
        Assert.Equal(true, Evaluate(expression, SatietyState("oral", Wife, atStep: 7, stateStep: 7)));

        // A finish from four beats ago is not this scene's end.
        Assert.Equal(false, Evaluate(expression, SatietyState("manual", Other, atStep: 3, stateStep: 7)));
        // Intercourse is not a hand/oral finish, and the old satiety terms are not met in this state.
        Assert.Equal(false, Evaluate(expression, SatietyState("penetrative", Other, atStep: 7, stateStep: 7)));
    }

    [Fact(Skip = "D-132: retired-ladder fixture - authored per-rung betrayal weights are retired; the gravity sequence is D-051/D-128")]
    public void LevelProofD_TheFinishContractItselfSaysAHandOrMouthFinishIsACompleteScene()
    {
        Assert.Contains(BetrayalGravity.HandOralCompleteClause, Storylet("finish.manual.him").Payload.Contract.MustInclude);
        Assert.Contains(BetrayalGravity.HandOralCompleteClause, Storylet("finish.oral.him").Payload.Contract.MustInclude);
        Assert.Contains(BetrayalGravity.HandOralCompleteClause, Storylet("finish.oral.her").Payload.Contract.MustInclude);
        Assert.DoesNotContain(
            BetrayalGravity.HandOralCompleteClause,
            Storylet("finish.penetrative").Payload.Contract.MustInclude);
    }

    // ── (e) the confession and the discovery read the gravity ────────────────────────────────────────────────────

    [Fact(Skip = "D-132: retired-ladder fixture - authored per-rung betrayal weights are retired; the gravity sequence is D-051/D-128")]
    public void LevelProofE_HerConfessionNamesTheAct_NotTheBinary()
    {
        var blowjob = new BetrayalRecord(45, "a blowjob");
        Assert.Equal("mouth", blowjob.Band);
        Assert.True(blowjob.BelowSexThreshold);

        var mild = ContractBuilder.BetrayalConfessionClause(blowjob);
        Assert.Contains("a blowjob", mild, StringComparison.Ordinal);
        Assert.Contains("not intercourse", mild, StringComparison.Ordinal);
        Assert.DoesNotContain("They had sex", mild, StringComparison.Ordinal);

        var sex = new BetrayalRecord(80, "intercourse");
        Assert.Equal("sex", sex.Band);
        Assert.False(sex.BelowSexThreshold);
        var severe = ContractBuilder.BetrayalConfessionClause(sex);
        Assert.Contains("intercourse", severe, StringComparison.Ordinal);
        Assert.Contains("They had sex", severe, StringComparison.Ordinal);

        // And the discovery is the same night read by him, so the two halves cannot disagree.
        Assert.Contains("a blowjob", ContractBuilder.BetrayalDiscoveryClause(blowjob), StringComparison.Ordinal);
        Assert.Contains("not intercourse", ContractBuilder.BetrayalDiscoveryClause(blowjob), StringComparison.Ordinal);
        Assert.Contains("sex", ContractBuilder.BetrayalDiscoveryClause(sex), StringComparison.Ordinal);
    }

    [Fact(Skip = "D-132: retired-ladder fixture - authored per-rung betrayal weights are retired; the gravity sequence is D-051/D-128")]
    public void LevelProofE_TheConfessionContractCarriesTheNamedAct_WhenTheStateHasOne()
    {
        var confession = Storylet("wife.confess");
        var withBlowjob = BuildConfessionContract(confession, new BetrayalRecord(45, "a blowjob"));
        Assert.Contains(withBlowjob, clause => clause.Contains("a blowjob", StringComparison.Ordinal));
        Assert.Contains(withBlowjob, clause => clause.Contains("not intercourse", StringComparison.Ordinal));

        var withSex = BuildConfessionContract(confession, new BetrayalRecord(80, "intercourse"));
        Assert.Contains(withSex, clause => clause.Contains("They had sex", StringComparison.Ordinal));

        // A caller that does not run the scale (a fixture, a preview) gets no clause: the contract is unchanged.
        var none = BuildConfessionContract(confession, null);
        Assert.DoesNotContain(none, clause => clause.Contains("not intercourse", StringComparison.Ordinal));
    }

    [Fact(Skip = "D-132: retired-ladder fixture - authored per-rung betrayal weights are retired; the gravity sequence is D-051/D-128")]
    public void LevelProofE_TheCommittedConfessionFactCarriesTheGravityAndTheAct()
    {
        var state = ConfessionState();
        var result = Commit("wife.confess", Storylet("wife.confess"), state, outcome: "lands");

        var confessed = Assert.Single(result.NewFacts, fact => fact.FactTypeId == "confessed");
        Assert.Equal(45m, confessed.Args["gravity"]);
        Assert.Equal("mouth", confessed.Args["band"]);
        Assert.Equal("a blowjob", confessed.Args["what"]);

        // A discovery fact is stamped the same way: what he learned is the act, not the binary.
        var discovery = Commit(
            "watch.confront",
            Storylet("wife.confess"),
            state,
            outcome: "lands",
            extraEffects: ["fact('discovered', {a: husband, b: wife}, channel: 'Private')"]);
        var discovered = Assert.Single(discovery.NewFacts, fact => fact.FactTypeId == "discovered");
        Assert.Equal(45m, discovered.Args["gravity"]);
        Assert.Equal("a blowjob", discovered.Args["what"]);
    }

    [Fact(Skip = "D-132: retired-ladder fixture - authored per-rung betrayal weights are retired; the gravity sequence is D-051/D-128")]
    public void LevelProofE_TheArcReadsTheBand_NotABinary()
    {
        var affair = Arc("arc.affair");
        var consummation = Assert.Single(affair.Milestones, milestone => milestone.Id == "consummation");
        Assert.Contains("betrayal-act", consummation.FactPattern, StringComparison.Ordinal);
        Assert.Contains("sex", consummation.FactPattern, StringComparison.Ordinal);

        // The crossing milestone still reads the ladder (additive release), and the discovery's substance now also accepts
        // the betrayal bands, so a discovery about hands or a mouth no longer needs a 2b rung to count.
        var discovery = Arc("arc.discovery");
        var confronted = Assert.Single(discovery.Basins, basin => basin.Id == "confronted");
        Assert.Contains("betrayal-act", confronted.Predicate, StringComparison.Ordinal);
        Assert.Contains("hands", confronted.Predicate, StringComparison.Ordinal);
        Assert.Contains("mouth", confronted.Predicate, StringComparison.Ordinal);

        // A blowjob is not consummation; intercourse is.
        Assert.NotEqual(BetrayalGravity.Band(45), BetrayalGravity.Band(80));
        Assert.Equal("sex", BetrayalGravity.Band(80));
    }

    // ── fixtures ─────────────────────────────────────────────────────────────────────────────────────────────────

    private static bool Eligible(string storyletId, int resistance, string priorCode)
    {
        var value = (decimal)resistance;
        var agents = new[]
        {
            WithDims(
                DramaFixtures.Agent(Wife, "wife"),
                ("disposition.boundaryFirmness", value),
                ("disposition.conscience", value)),
            WithDims(DramaFixtures.Agent(Other, "other"), ("disposition.receptivity", 60m)),
            DramaFixtures.Agent(Husband, "husband"),
        };
        var state = DramaFixtures.State(
            agents: agents,
            facts:
            [
                DramaFixtures.MakeFact(
                    "test:prior",
                    "intimacy-step",
                    clockMinute: 100,
                    args: [("a", (object)Wife), ("b", (object)Other), ("code", (object)priorCode)]),
            ],
            clockMinute: 300);
        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["wife"] = Wife,
            ["other"] = Other,
        };

        var payload = Storylet(storyletId).Payload;
        var result = CelEvaluator.Evaluate(
            CelParser.Parse(payload.Preconditions),
            DramaFixtures.View(state),
            bindings);
        return Assert.IsType<bool>(result);
    }

    private static CommitResult CommitAct(string storyletId, string outcome = "cross")
    {
        var storylet = Storylet(storyletId);
        var checks = new List<ResolvedCheck>();
        if (storylet.Payload.Checks.Count > 0)
        {
            checks.Add(new ResolvedCheck(
                storylet.Payload.Checks[0].Id,
                storylet.Payload.Checks[0].Class,
                Wife,
                new PropensityTerms(0.5m, 1m, 0.5m),
                0.1m,
                outcome));
        }

        return Commit(storyletId, storylet, DramaFixtures.State(agents: DramaFixtures.DefaultAgents()), checks: checks);
    }

    private static CommitResult Commit(
        string storyletId,
        StoryletEntry storylet,
        DramaState state,
        IReadOnlyList<ResolvedCheck>? checks = null,
        string outcome = "cross",
        IReadOnlyList<string>? extraEffects = null,
        IReadOnlyList<StoryletEntry>? storylets = null)
    {
        var resolved = checks;
        if (resolved is null && storylet.Payload.Checks.Count > 0)
        {
            resolved =
            [
                new ResolvedCheck(
                    storylet.Payload.Checks[0].Id,
                    storylet.Payload.Checks[0].Class,
                    Wife,
                    new PropensityTerms(0.5m, 1m, 0.5m),
                    0.1m,
                    outcome),
            ];
        }

        var plan = DramaFixtures.Plan(storyletId, checks: resolved);
        return StateCommitter.Commit(new CommitInput(
            state,
            plan,
            storylet,
            FactTypes("intimacy-step", "intimacy-attempt", "betrayal-act", "self-justified", "told", "confessed", "discovered"),
            Array.Empty<ArcRecognizerEntry>(),
            storylets ?? [storylet],
            Array.Empty<ResolvedNoticing>(),
            DramaFixtures.Timeframe(),
            DramaFixtures.Settings(),
            new SortedDictionary<string, decimal>(StringComparer.Ordinal) { [DramaFixtures.LivingRoom] = 30m },
            DramaFixtures.LocationMap(),
            new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)),
            DramaFixtures.LivingRoom,
            DramaFixtures.FactIds(),
            ExtraEffects: extraEffects));
    }

    /// <summary>
    /// A state whose committed facts describe an OPEN scene in which the wife has already recorded an act of the given
    /// weight — the shape the monotonic rule reads. <paramref name="closed"/> appends the <c>scene-close</c> that ends the
    /// run, which is the case in which the weight may legitimately fall.
    /// </summary>
    /// <summary>
    /// D-046 (2026-11-28): the recorded weight is the weight of the act THE PAGE STAGED, not only of the act the beat
    /// declared. Here the beat declares 15 ("her top off") but its own effect writes rung 4a, whose ladder storylet authors
    /// 40 ("a handjob") — so the record names the handjob and carries its weight instead of understating the night.
    /// </summary>
    [Fact(Skip = "D-132: retired-ladder fixture - authored per-rung betrayal weights are retired; the gravity sequence is D-051/D-128")]
    public void LevelProofA_TheRecordReadsTheRungTheStepActuallyStaged()
    {
        var beat = DramaFixtures.MakeStorylet(
            "test.staged-deeper",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            tags: ["ladder", "agenda:intimacy"],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '4a'}, channel: 'Private')"]);
        beat = beat with
        {
            Payload = beat.Payload with { BetrayalGravity = 15, BetrayalWhat = "her top off" },
        };

        var result = Commit(
            "test.staged-deeper",
            beat,
            DramaFixtures.State(agents: DramaFixtures.DefaultAgents()),
            storylets: [beat, Storylet("ladder.4a")]);

        var act = Assert.Single(result.NewFacts, fact => fact.FactTypeId == BetrayalGravity.ActFactType);
        Assert.Equal(40m, act.Args["gravity"]);
        Assert.Equal("a handjob", act.Args["what"]);
        Assert.Equal("hands", act.Args["band"]);
    }

    private static DramaState OpenSceneState(decimal gravity, string what, bool closed = false)
    {
        var facts = new List<Fact>
        {
            DramaFixtures.MakeFact(
                "test:scene-open",
                SceneBoundary.OpenFactType,
                clockMinute: 100,
                args: [("a", (object)Wife), ("b", (object)Other), ("scene", 1m)]),
            DramaFixtures.MakeFact(
                "test:betrayal",
                BetrayalGravity.ActFactType,
                clockMinute: 110,
                args:
                [
                    ("a", (object)Wife),
                    ("b", (object)Other),
                    ("what", (object)what),
                    ("gravity", gravity),
                    ("band", (object)BetrayalGravity.Band((int)gravity)),
                ]),
        };

        if (closed)
        {
            facts.Add(DramaFixtures.MakeFact(
                "test:scene-close",
                SceneBoundary.CloseFactType,
                clockMinute: 120,
                args: [("a", (object)Wife), ("b", (object)Other), ("scene", 1m), ("reason", (object)"declared")]));
        }

        var state = DramaFixtures.State(
            agents: [DramaFixtures.Agent(Wife, "wife"), DramaFixtures.Agent(Other, "other"), DramaFixtures.Agent(Husband, "husband")],
            facts: facts);

        // The night's dimension carries the same high, because a real night writes both from the same act.
        var wife = state.Agents[Wife];
        state.Agents[Wife] = wife with
        {
            Dims = new SortedDictionary<string, decimal>(wife.Dims, StringComparer.Ordinal)
            {
                [BetrayalGravity.AgentDimension] = gravity,
            },
        };

        return state;
    }

    private static DramaState ConfessionState()
    {
        var state = DramaFixtures.State(
            agents: [DramaFixtures.Agent(Wife, "wife"), DramaFixtures.Agent(Other, "other"), DramaFixtures.Agent(Husband, "husband")],
            facts:
            [
                DramaFixtures.MakeFact(
                    "test:betrayal",
                    BetrayalGravity.ActFactType,
                    clockMinute: 100,
                    args:
                    [
                        ("a", (object)Wife),
                        ("b", (object)Other),
                        ("what", (object)"a blowjob"),
                        ("gravity", 45m),
                        ("band", (object)"mouth"),
                    ]),
            ]);
        var wife = state.Agents[Wife];
        var dims = new SortedDictionary<string, decimal>(wife.Dims, StringComparer.Ordinal)
        {
            [BetrayalGravity.AgentDimension] = 45m,
        };
        state.Agents[Wife] = wife with { Dims = dims };
        return state;
    }

    private static IReadOnlyList<string> BuildConfessionContract(StoryletEntry storylet, BetrayalRecord? betrayal)
    {
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["wife"] = Wife,
            ["husband"] = Husband,
            ["other"] = Other,
        };
        var contracts = ContractBuilder.Build(new ContractRequest(
            storylet,
            bindings,
            [],
            [],
            DramaFixtures.Tempo(),
            "tempo.steady",
            2,
            [],
            DramaFixtures.Settings().AgentControl,
            null,
            null,
            [],
            null,
            null,
            true,
            false,
            null,
            null,
            null,
            null,
            Betrayal: betrayal));
        return contracts.Positions[0].Contract.MustInclude;
    }

    private static bool Evaluate(CelExpression expression, FakeCelState state)
        => Assert.IsType<bool>(CelEvaluator.Evaluate(
            expression,
            state,
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["wife"] = Wife,
                ["other"] = Other,
            }));

    private static FakeCelState SatietyState(string act, string finisher, int atStep, int stateStep)
    {
        var state = new FakeCelState { ClockMinute = 600, StepIndex = stateStep };
        state.AddAgent(Wife);
        state.AddAgent(Other);
        state.SetPresence(Wife, "guest-room");
        state.SetPresence(Other, "guest-room");
        state.SetAgentDimension(Wife, "affect.oversensitivity", 10m);
        state.SetAgentDimension(Wife, "affect.arousal", 50m);
        state.AddFactAtStep(
            "finish",
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["a"] = finisher,
                ["b"] = finisher == Wife ? Other : Wife,
                ["act"] = act,
                ["scene"] = 1m,
            },
            clockMinute: 580,
            stepIndex: atStep);
        return state;
    }

    private static AgentRuntime WithDims(AgentRuntime agent, params (string Path, decimal Value)[] dims)
    {
        var map = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal);
        foreach (var (path, value) in dims)
        {
            map[path] = value;
        }

        return agent with { Dims = map };
    }

    private static StoryletEntry Storylet(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md")));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return new StoryletEntry(entry.EntryId, 1, (Storylet)payload);
    }

    private static DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.ArcRecognizer Arc(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "ArcRecognizer", id + ".md")));
        return (DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.ArcRecognizer)PayloadSchemaValidator.Validate(
            entry.Kind,
            entry.EntryId,
            entry.PayloadJson);
    }

    private static ScenarioSetup Scenario(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "ScenarioSetup", id + ".md")));
        return (ScenarioSetup)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
    }

    private static IReadOnlyList<FactTypeEntry> FactTypes(params string[] ids)
    {
        var entries = new List<FactTypeEntry>(ids.Length);
        foreach (var id in ids)
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
                TestRepositoryRoot.Find(), "content", "drama", "FactType", id + ".md")));
            var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            entries.Add(new FactTypeEntry(id, (FactType)payload));
        }

        return entries;
    }
}
