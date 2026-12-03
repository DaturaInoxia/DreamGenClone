using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Seeding;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;
using DreamGenClone.Tests.RolePlay.Drama.FirstRun;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Genesis;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.Scenarios;
using Microsoft.Extensions.Logging.Abstractions;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// The completion defect measured on live session <c>d28f74fa-4575-4429-9afd-b18e8c60d296</c>: the night completed
/// after 7 beats (clock 97 of 960) on <c>closing.arc.affair.fling-ended</c>, immediately after the FIRST intimacy step.
/// <c>arc.affair:fling-ended</c> was <c>count(intimacy-step) == 1</c> - true the instant the fling began - and
/// <c>arc.affair:recommits</c> was the bare existence of <c>loyalty-reaffirmed</c>, which the ordinary
/// <c>wife.couple-time</c> beat writes.
/// <para>
/// TERMINAL BASINS NEED SUBSTANCE (2026-11-22): the follow-up defect is live session
/// <c>196885ea-62e0-4b99-ae43-601882928e4c</c>, which landed 1a/1b/1c/1d and then closed the whole night on
/// <c>arc.discovery:confronted</c> after one <c>husband.confront</c> beat wrote <c>discovered</c>. Every terminal basin
/// now needs the evidence its label claims (a crossing, or a discovery's evidence), so the tests below pin the exact
/// predicates, the measured session shapes, and driven sessions through the REAL pack and REAL orchestrator with
/// scripted render/extraction/verifier doubles in the style of the existing content tests. The driven sessions retire the
/// two recognizers that are not under test (the same isolation <see cref="RealPackMeasurementSession"/> documents), so
/// "completes" depends only on the real <c>arc.affair</c> content.
/// </para>
/// </summary>
public sealed class ArcBasinCompletionTests
{
    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";
    private const string ScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";

    private const string FlingEndedClosing = "closing.arc.affair.fling-ended";
    private const string RecommitsClosing = "closing.arc.affair.recommits";

    /// <summary>The threshold the amended fling-ended basin uses, in clock minutes.</summary>
    private const int FlingEndedAfterMinutes = 180;

    /// <summary>
    /// COMPLETION-TERMINAL (2026-11-22): the content's terminal/ambient split. hidden-ongoing is the ONE ambient basin (a
    /// three-step affair still going is where the arc rests, not an ending); every other affair basin is terminal, and the
    /// discovery and sanctioned arcs declare no ambient basin at all.
    /// </summary>
    [Fact(Skip = "D-132: retired-ladder fixture - misses a ladder catalog entry that D-089 retired")]
    public void AffairBasinKinds_HiddenOngoingIsAmbientAndEveryOtherBasinIsTerminal()
    {
        var affair = RecognizerPayload("arc.affair");
        var hidden = Assert.Single(affair.Basins, basin => basin.Id == "hidden-ongoing");
        Assert.True(hidden.Ambient, "hidden-ongoing must be ambient; otherwise a three-step affair ends the night");
        Assert.All(
            affair.Basins.Where(basin => basin.Id != "hidden-ongoing"),
            basin => Assert.False(basin.Ambient, $"{basin.Id} must stay terminal"));

        Assert.All(
            new[] { "arc.discovery", "arc.sanctioned" },
            id => Assert.All(RecognizerPayload(id).Basins, basin => Assert.False(basin.Ambient, $"{id}:{basin.Id}")));
    }

    // ----- the basin CEL ------------------------------------------------------------------------------------------

    /// <summary>
    /// Every amended basin means what its label says, through the same CEL evaluator the recognizer pass uses. The
    /// unchanged basins are pinned too, so a later edit cannot silently make a named ending unreachable.
    /// </summary>
    [Fact(Skip = "D-132: retired-ladder fixture - misses a ladder catalog entry that D-089 retired")]
    public void AmendedBasinPredicates_MeanWhatTheirLabelsSay()
    {
        var flingEnded = Basin("arc.affair", "fling-ended");
        var recommits = Basin("arc.affair", "recommits");
        var hiddenOngoing = Basin("arc.affair", "hidden-ongoing");
        var feelings = Basin("arc.affair", "feelings");
        var open = Basin("arc.sanctioned", "open");
        var joins = Basin("arc.sanctioned", "joins");

        // fling-ended: a REAL crossing (1c or deeper) AND then the night went on without another one. An early rung is
        // not a fling that ended, however long the night then runs - this is level proof (b) and the d28f74fa shape.
        var earlyOnlyAtThreshold = NewState(62 + FlingEndedAfterMinutes);
        Step(earlyOnlyAtThreshold, 62, "1a");
        Assert.False(Holds(flingEnded, earlyOnlyAtThreshold), "an early rung is not a fling that ended");

        var crossingJustBefore = NewState(62 + FlingEndedAfterMinutes - 1);
        Step(crossingJustBefore, 62, "1c");
        Assert.False(Holds(flingEnded, crossingJustBefore));

        var crossingAtThreshold = NewState(62 + FlingEndedAfterMinutes);
        Step(crossingAtThreshold, 62, "1d");
        Assert.True(Holds(flingEnded, crossingAtThreshold));

        var noSteps = NewState(500);
        Assert.False(Holds(flingEnded, noSteps), "no intimacy step is not a fling that ended");

        var twoEarlySteps = NewState(900);
        Step(twoEarlySteps, 62, "1a");
        Step(twoEarlySteps, 80, "1b");
        Assert.False(Holds(flingEnded, twoEarlySteps), "two pre-touch rungs are not a crossing");

        var continuingThree = NewState(120);
        Step(continuingThree, 62, "1a");
        Step(continuingThree, 80, "1b");
        Step(continuingThree, 100, "1c");
        Assert.False(Holds(flingEnded, continuingThree), "a three-step affair that is still going has not ended");
        Assert.True(Holds(hiddenOngoing, continuingThree));

        var stoppedThree = NewState(100 + FlingEndedAfterMinutes);
        Step(stoppedThree, 62, "1a");
        Step(stoppedThree, 80, "1b");
        Step(stoppedThree, 100, "1c");
        Assert.True(Holds(flingEnded, stoppedThree), "a crossing followed by the lull is a fling that ended");

        // The exact measured d28f74fa shape: one pre-touch rung and then 180 minutes. It used to close; it now has no
        // terminal basin because no crossing ever happened. (The crossing cases above are what prove `since` reads a
        // code-bearing fact and not its none value: 179 minutes false, exactly 180 true.)
        var twoStepLate = NewState(80 + FlingEndedAfterMinutes);
        Step(twoStepLate, 62, "1a");
        Step(twoStepLate, 80, "1b");
        Assert.False(Holds(flingEnded, twoStepLate), "an affair that never crossed is not a fling that ended");

        // recommits: loyalty-reaffirmed is not enough; `count >= 2` counts ANY two rungs and does NOT mean a crossing
        // (1a+1b are both pre-touch), so the crossing is explicit.
        var loyaltyOnly = NewState(120);
        Loyalty(loyaltyOnly, 40);
        Assert.False(Holds(recommits, loyaltyOnly), "the ordinary couple-time beat alone must not end the night");

        var loyaltyOneStep = NewState(120);
        Loyalty(loyaltyOneStep, 40);
        Step(loyaltyOneStep, 62, "1a");
        Assert.False(Holds(recommits, loyaltyOneStep));

        var loyaltyTwoEarlySteps = NewState(120);
        Loyalty(loyaltyTwoEarlySteps, 40);
        Step(loyaltyTwoEarlySteps, 62, "1a");
        Step(loyaltyTwoEarlySteps, 80, "1b");
        Assert.False(Holds(recommits, loyaltyTwoEarlySteps), "two pre-touch rungs do not mean a crossing");

        var loyaltyTwoCrossings = NewState(120);
        Loyalty(loyaltyTwoCrossings, 40);
        Step(loyaltyTwoCrossings, 62, "1b");
        Step(loyaltyTwoCrossings, 80, "1c");
        Assert.True(Holds(recommits, loyaltyTwoCrossings));

        var twoCrossingsNoLoyalty = NewState(120);
        Step(twoCrossingsNoLoyalty, 62, "1c");
        Step(twoCrossingsNoLoyalty, 80, "2b");
        Assert.False(Holds(recommits, twoCrossingsNoLoyalty));

        // hidden-ongoing: unchanged - three steps is an affair that keeps going, not a fling.
        Assert.False(Holds(hiddenOngoing, twoEarlySteps));
        Assert.True(Holds(hiddenOngoing, continuingThree));

        // feelings: the same crossing bar; attachment alone is not a fling with substance.
        Assert.False(Holds(feelings, NewState(0, attachment: 60m)), "attachment alone is not a fling with substance");
        var feelingsCrossed = NewState(0, attachment: 60m);
        Step(feelingsCrossed, 10, "1c");
        Assert.True(Holds(feelings, feelingsCrossed));
        var feelingsEarly = NewState(0, attachment: 60m);
        Step(feelingsEarly, 10, "1a");
        Assert.False(Holds(feelings, feelingsEarly));

        // open: the husband's compersion and the consent fact are the arc's premise, not its ending - a crossing must
        // also have happened under the sanction.
        Assert.False(Holds(open, NewState(0, compersion: 100m)), "a compersive husband alone is not an open arrangement");
        var sanctionedOnly = NewState(0, compersion: 100m);
        Sanctioned(sanctionedOnly, 100);
        Assert.False(Holds(open, sanctionedOnly), "consensual contact without a crossing is not an open arrangement");
        var sanctioned = NewState(0, compersion: 100m);
        Sanctioned(sanctioned, 100);
        Step(sanctioned, 110, "1c");
        Assert.True(Holds(open, sanctioned));
        var sanctionedAndJoined = NewState(0, compersion: 100m);
        Sanctioned(sanctionedAndJoined, 100);
        Step(sanctionedAndJoined, 105, "1c");
        Joined(sanctionedAndJoined, 110);
        Assert.False(Holds(open, sanctionedAndJoined), "when the husband joins in, `joins` names the ending");
        Assert.True(Holds(joins, sanctionedAndJoined));
        var joinedOnly = NewState(0, compersion: 100m);
        Joined(joinedOnly, 110);
        Assert.False(Holds(open, joinedOnly));
        Assert.False(Holds(joins, joinedOnly), "shared pleasure without a crossing is not joining");
        Step(joinedOnly, 120, "1c");
        Assert.True(Holds(joins, joinedOnly));
    }

    /// <summary>
    /// TERMINAL BASINS NEED SUBSTANCE (2026-11-22), the <c>arc.discovery</c> half (level proof (a)). A
    /// <c>discovered</c>/<c>hides-knows</c> fact is a claim about what the husband knows; on its own it is what one
    /// confrontation beat can write over a kiss. The basin now needs evidence he could have learned it from
    /// (<c>evidence-found</c>, his own <c>noticed</c>, a <c>near-discovery</c>, a betrayal, or a crossing at 2b or
    /// deeper — the arc's own <c>crossing</c> milestone).
    /// <para>
    /// The measured live session <c>196885ea-62e0-4b99-ae43-601882928e4c</c> landed 1a/1b/1c/1d at steps 2-5 and then a
    /// prose <c>discovered</c> on the husband's confrontation at step 6. 1c/1d is the "early kiss", so it is NOT
    /// substance; that exact shape must not rest in <c>confronted</c>, and its real crossing successor (2b) still must.
    /// </para>
    /// </summary>
    [Fact(Skip = "D-132: retired-ladder fixture - misses a ladder catalog entry that D-089 retired")]
    public void DiscoveryBasins_RequireSubstanceBeyondTheDiscoveryFact()
    {
        var confronted = Basin("arc.discovery", "confronted");
        var pretends = Basin("arc.discovery", "pretends");

        var discoveredOnly = NewState(174);
        Discovered(discoveredOnly, 162);
        Assert.False(Holds(confronted, discoveredOnly), "a bare discovery fact is not a discovery with substance");

        var discoveredWithEvidence = NewState(174);
        Discovered(discoveredWithEvidence, 162);
        Evidence(discoveredWithEvidence, 160);
        Assert.True(Holds(confronted, discoveredWithEvidence), "evidence plus the discovery closes `confronted`");

        var discoveredWithNotice = NewState(174);
        Discovered(discoveredWithNotice, 162);
        Noticed(discoveredWithNotice, 160);
        Assert.True(Holds(confronted, discoveredWithNotice));

        var discoveredWithNearMiss = NewState(174);
        Discovered(discoveredWithNearMiss, 162);
        NearDiscovery(discoveredWithNearMiss, 160);
        Assert.True(Holds(confronted, discoveredWithNearMiss));

        // The measured 196885ea shape: the husband confronts after a kiss. 1c/1d are real rungs but still an early kiss.
        var measured = NewState(174);
        Step(measured, 35, "1a");
        Step(measured, 54, "1b");
        Step(measured, 94, "1c");
        Step(measured, 133, "1d");
        Discovered(measured, 162);
        Asked(measured, 174);
        Assert.False(Holds(confronted, measured), "the measured 196885ea shape must not close on confronted");
        Assert.False(Holds(pretends, measured));

        // A real crossing (2b or deeper) plus the discovery still closes it - the sanity the brief calls for.
        var discoveredWithCrossing = NewState(174);
        Step(discoveredWithCrossing, 100, "2b");
        Discovered(discoveredWithCrossing, 162);
        Assert.True(Holds(confronted, discoveredWithCrossing), "a real crossing plus the discovery still closes");

        var discoveredWithBetrayal = NewState(174);
        Betrayal(discoveredWithBetrayal, 100);
        Discovered(discoveredWithBetrayal, 162);
        Assert.True(Holds(confronted, discoveredWithBetrayal));

        // pretends uses the same substance bar; hides-knows alone is not enough either.
        var hidesOnly = NewState(174);
        HidesKnows(hidesOnly, 162);
        Assert.False(Holds(pretends, hidesOnly));

        var hidesWithEvidence = NewState(174);
        HidesKnows(hidesWithEvidence, 162);
        Evidence(hidesWithEvidence, 160);
        Assert.True(Holds(pretends, hidesWithEvidence));

        var hidesWithCrossing = NewState(174);
        HidesKnows(hidesWithCrossing, 162);
        Step(hidesWithCrossing, 100, "2b");
        Assert.True(Holds(pretends, hidesWithCrossing));

        var hidesOverEarlyKiss = NewState(174);
        HidesKnows(hidesOverEarlyKiss, 162);
        Step(hidesOverEarlyKiss, 100, "1c");
        Assert.False(Holds(pretends, hidesOverEarlyKiss));

        // A background guest's `noticed` is not the husband's evidence: the substance facts are bound husband->wife.
        var backgroundNoticed = NewState(174);
        Discovered(backgroundNoticed, 162);
        backgroundNoticed.AddFact("noticed", Args(("a", "guest-agent"), ("b", "wife-agent")), 160);
        Assert.False(Holds(confronted, backgroundNoticed));
    }

    /// <summary>
    /// The exact facts the live session had when completion fired (step 6 of <c>d28f74fa</c>, clock 97: one
    /// <c>intimacy-step</c> at clock 62 and the wife's refusal at clock 97; step 7 then extracted
    /// <c>loyalty-reaffirmed</c> while playing the closing). Under the old predicates the arc rested in
    /// <c>fling-ended</c> at clock 97; under the amended one it does not - and it does not even at clock 62 + 180,
    /// because a single early rung never crossed - while a 1c crossing at clock 62 does at clock 62 + 180.
    /// </summary>
    [Fact(Skip = "D-132: retired-ladder fixture - misses a ladder catalog entry that D-089 retired")]
    public void LiveSessionD28f74fa_WouldNotHaveClosedAtBeatSeven()
    {
        const decimal otherAttachment = 52.51m; // the live genesis roll for Dean
        const decimal husbandCompersion = 37.86m; // the live genesis roll for Ken

        var atClosing = NewState(97, otherAttachment, husbandCompersion);
        Step(atClosing, 62, "1a");
        atClosing.AddFact(
            "advance-refused",
            Args(("a", "wife-agent"), ("b", "other-agent"), ("beat", "agenda:keep-distance")),
            clockMinute: 97);
        Loyalty(atClosing, 97);

        var heldAtClosing = new[] { "fling-ended", "feelings", "hidden-ongoing", "recommits" }
            .Where(id => Holds(Basin("arc.affair", id), atClosing))
            .ToList();
        Assert.True(
            heldAtClosing.Count == 0,
            "the amended arc.affair basins held at the live closing step: " + string.Join(", ", heldAtClosing));

        var later = NewState(62 + FlingEndedAfterMinutes, otherAttachment, husbandCompersion);
        Step(later, 62, "1a");
        Loyalty(later, 97);
        Assert.False(
            Holds(Basin("arc.affair", "fling-ended"), later),
            "the live shape is one early rung, not a crossing; it must never become a fling that ended");
        Assert.False(Holds(Basin("arc.affair", "recommits"), later));

        var laterWithCrossing = NewState(62 + FlingEndedAfterMinutes, otherAttachment, husbandCompersion);
        Step(laterWithCrossing, 62, "1c");
        Loyalty(laterWithCrossing, 97);
        Assert.True(Holds(Basin("arc.affair", "fling-ended"), laterWithCrossing));
        Assert.False(Holds(Basin("arc.affair", "recommits"), laterWithCrossing));
    }

    // ----- driven sessions on the real pack -----------------------------------------------------------------------

    /// <summary>
    /// An early rung alone never ends the night: after one <c>ladder.1a</c> the arc has no basin (level proof (b)), and
    /// a single <c>1a</c> would still have none after the full lull because it never crossed. A real crossing (1c/1d)
    /// then makes <c>fling-ended</c> available once the fling has stopped for the threshold: the ending is OFFERED on the
    /// step result (ENDINGS ARE OFFERED, NOT FORCED, 2026-11-22), the session keeps Running, and the operator's take
    /// plays the closing and completes it.
    /// </summary>
    [Fact(Skip = "D-132: retired-ladder fixture - misses a ladder catalog entry that D-089 retired")]
    public async Task EarlyRungAlone_DoesNotCompleteOnFlingEnded_AndACrossingOffersItAfterTheLull()
    {
        var (db, harness, sessionId) = await CreateArcAffairSessionAsync(seed: 1313);
        await using var _ = db;

        var prologue = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(sessionId));
        AssertCommitted(prologue, "prologue");

        // 1a is pre-touch: a rung, not a crossing. The old predicate closed on it after 180 minutes.
        await ForceAsync(harness, sessionId, "ladder.1a");
        var afterEarlyRung = await ReplayAsync(db, harness, sessionId);
        Assert.Null(afterEarlyRung.Completion);
        Assert.DoesNotContain(afterEarlyRung.Arcs, arc => arc.RecognizerId == "arc.affair" && arc.Basin is not null);

        var (crossingClock, _) = await LandCrossingAsync(db, harness, sessionId, firstRungAlreadyLanded: true);

        var state = await ReplayAsync(db, harness, sessionId);
        var affair = Assert.Single(state.Arcs, arc => arc.RecognizerId == "arc.affair");
        // The crossing starts the scene, so the arc may already REST in the ambient `hidden-ongoing` (count >= 3); the
        // point is that the TERMINAL fling-ended has not fired while the fling is still going.
        Assert.NotEqual("fling-ended", affair.Basin);
        Assert.Null(state.Completion);

        var beat = 0;
        DramaStepResult? offering = null;
        while (state.Clock.Minute - crossingClock < FlingEndedAfterMinutes && beat < 40)
        {
            var filler = await FillerAsync(harness, sessionId, beat);
            AssertCommitted(filler, $"filler {beat}");
            state = await ReplayAsync(db, harness, sessionId);
            affair = Assert.Single(state.Arcs, arc => arc.RecognizerId == "arc.affair");
            beat++;

            if (state.Clock.Minute - crossingClock < FlingEndedAfterMinutes)
            {
                Assert.True(
                    affair.Basin != "fling-ended",
                    $"fling-ended fired {state.Clock.Minute - crossingClock} minute(s) after the crossing "
                    + $"(threshold {FlingEndedAfterMinutes}); it must wait for the fling to stop.");
                Assert.Null(state.Completion);
                Assert.Null(filler.EndingAvailable);
            }
            else
            {
                offering = filler;
            }
        }

        Assert.True(
            state.Clock.Minute - crossingClock >= FlingEndedAfterMinutes,
            $"the run did not reach {FlingEndedAfterMinutes} minutes after the crossing in {beat} beat(s)");
        Assert.Equal("fling-ended", affair.Basin);
        Assert.Contains(
            state.Facts,
            fact => fact.FactTypeId == "intimacy-step"
                && Equals(fact.Args["a"], BeckyAgent)
                && Equals(fact.Args["b"], DeanAgent)
                && fact.Args.TryGetValue("code", out var code)
                && Equals(code, "1d"));

        // (a) The terminal basin OFFERS the ending and schedules nothing: the session is still in play.
        Assert.NotNull(offering);
        Assert.Equal(FlingEndedClosing, offering!.EndingAvailable!.ClosingStoryletId);
        Assert.False(offering.SessionCompleted);
        Assert.Null(state.Completion);
        var inPlay = await db.Sessions.GetSessionAsync(sessionId, CancellationToken.None);
        Assert.Equal(DramaSessionStatus.Running, inPlay!.Status);
        Assert.Null(inPlay.CompletionJson);

        // (b) The operator takes it: the closing plays and the session completes.
        var closing = await harness.Orchestrator.EndSessionAsync(sessionId);
        AssertCommitted(closing, "fling-ended closing");
        Assert.True(closing.SessionCompleted);
        Assert.Equal(DramaStepKind.Closing, closing.Kind);

        var completed = await ReplayAsync(db, harness, sessionId);
        Assert.Equal(FlingEndedClosing, completed.Completion!.ClosingStoryletId);
    }

    /// <summary>
    /// A warm marital moment (<c>wife.couple-time</c> writes <c>loyalty-reaffirmed</c>) does not end the night on
    /// <c>recommits</c> while the affair has had no second occurrence.
    /// </summary>
    [Fact(Skip = "D-132: retired-ladder fixture - misses a ladder catalog entry that D-089 retired")]
    public async Task LoyaltyReaffirmed_WithFewerThanTwoIntimacySteps_DoesNotCompleteOnRecommits()
    {
        var (db, harness, sessionId) = await CreateArcAffairSessionAsync(seed: 2027);
        await using var _ = db;

        var prologue = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(sessionId));
        AssertCommitted(prologue, "prologue");

        await ReaffirmAsync(db, harness, sessionId);
        var atReaffirmation = await ReplayAsync(db, harness, sessionId);
        Assert.Equal(
            0,
            atReaffirmation.Facts.Count(fact => fact.FactTypeId == "intimacy-step"
                && Equals(fact.Args["a"], BeckyAgent)
                && Equals(fact.Args["b"], DeanAgent)));

        // Play on: the old predicate would have scheduled the closing on the recognition pass that recorded
        // loyalty-reaffirmed. The amended one requires count >= 2, so the night keeps going.
        var next = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(sessionId));
        AssertCommitted(next, "beat after the reaffirmation");
        var after = await ReplayAsync(db, harness, sessionId);
        Assert.False(next.SessionCompleted);
        Assert.Null(after.Completion);
        var affair = AffairArc(after.Arcs);
        Assert.True(affair.Basin is null, $"recommits fired with no second intimacy step (basin {affair.Basin})");
    }

    /// <summary>
    /// The amended predicates are not unreachable: once the affair has crossed (1c or deeper) and the reaffirmation is
    /// in the state, <c>recommits</c> holds and the session completes on its closing. The crossing also proves the
    /// basin-ordering fix: a four-step affair would otherwise be named <c>hidden-ongoing</c> (count &gt;= 3, ambient),
    /// which is why <c>recommits</c> is declared before it - a terminal ending must not be masked by the ambient rest.
    /// </summary>
    [Fact(Skip = "D-132: retired-ladder fixture - misses a ladder catalog entry that D-089 retired")]
    public async Task ACrossingAndAReaffirmation_StillCompleteOnRecommits()
    {
        var (db, harness, sessionId) = await CreateArcAffairSessionAsync(seed: 2027);
        await using var _ = db;

        var prologue = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(sessionId));
        AssertCommitted(prologue, "prologue");

        await ReaffirmAsync(db, harness, sessionId);

        // A real crossing: 1a, 1b and 1c (lands or resists) then 1d, which always lands. `count >= 2` alone (1a+1b)
        // is not enough any more; the crossing is the second half of the recommits guard.
        var (_, crossingStep) = await LandCrossingAsync(db, harness, sessionId);

        var afterCrossing = await ReplayAsync(db, harness, sessionId);
        var steps = afterCrossing.Facts.Count(fact => fact.FactTypeId == "intimacy-step"
            && Equals(fact.Args["a"], BeckyAgent)
            && Equals(fact.Args["b"], DeanAgent));
        Assert.True(steps >= 3, $"expected at least the 1a/1b steps plus the crossing, got {steps}");
        var affair = AffairArc(afterCrossing.Arcs);
        Assert.Equal("recommits", affair.Basin);

        // ENDINGS ARE OFFERED, NOT FORCED (2026-11-22): recommits is a TERMINAL basin, so reaching it OFFERS the closing;
        // nothing is scheduled and the session is still in play. MULTIPLE OTHER MEN (2026-11-23): the offer may land on
        // an earlier beat of the crossing sequence (the second suitor gives the night more beats to reach the basin), so
        // the proof is the journaled offer itself rather than one specific step's return value.
        Assert.Contains(
            harness.Sink.Events,
            record => string.Equals(record.EventKind, "DramaEndingAvailable", StringComparison.Ordinal)
                && record.MetadataJson.Contains(RecommitsClosing, StringComparison.Ordinal));
        Assert.False(crossingStep.SessionCompleted);
        Assert.Null(afterCrossing.Completion);

        var closing = await harness.Orchestrator.EndSessionAsync(sessionId);
        AssertCommitted(closing, "recommits closing");
        Assert.True(closing.SessionCompleted);
        Assert.Equal(DramaStepKind.Closing, closing.Kind);
        Assert.Equal(
            RecommitsClosing,
            (await ReplayAsync(db, harness, sessionId)).Completion!.ClosingStoryletId);
    }

    /// <summary>
    /// The measurement behind the <c>feelings</c> crossing bar: attachment is a genesis value and nothing in the pack
    /// writes it, so even with the crossing half satisfied the attachment half is not reachable by play in one night.
    /// The live session's Dean rolled 52.51; across the dev database's real sessions the roll never reached 60. The
    /// preset ranges assert the other half of that claim (genesis can only reach 60 at the very top).
    /// </summary>
    [Fact(Skip = "D-132: retired-ladder fixture - misses a ladder catalog entry that D-089 retired")]
    public void Feelings_AttachmentHasNoWriterOutsideGenesis()
    {
        var storyletWriters = LoadEntries()
            .Where(entry => entry.Kind == CatalogKinds.Storylet)
            .SelectMany(entry => WriteEffects(Assert.IsType<Storylet>(entry.Payload))
                .Where(effect => effect.Contains("attachment", StringComparison.Ordinal))
                .Select(effect => entry.EntryId))
            .ToList();
        Assert.Empty(storyletWriters);

        var driftWriters = LoadEntries()
            // D-064 part 3: an expression that MENTIONS attachment is a read; this forbids a rule that WRITES it.
            .Where(entry => entry.Kind == CatalogKinds.DriftRule)
            .Select(entry => Assert.IsType<DriftRule>(entry.Payload))
            .Where(drift => drift.PerHour.Any(effect =>
                System.Text.RegularExpressions.Regex.IsMatch(
                    effect,
                    @"add\(agent\([^)]*\)\.disposition\.attachment\s*,")))
            .ToList();
        Assert.Empty(driftWriters);

        // The other man's personality presets cap attachment at 60 and no sexual-self preset carries it, so genesis can
        // only reach the basin threshold by rolling the very top of the range.
        var attachmentRanges = LoadEntries()
            .Where(entry => entry.Kind == CatalogKinds.CharacterPreset)
            .Select(entry => (entry.EntryId, Preset: Assert.IsType<CharacterPreset>(entry.Payload)))
            .Where(pair => pair.Preset.Roles.Contains("role.other-man"))
            .SelectMany(pair => pair.Preset.Ranges
                .Where(range => string.Equals(range.Path, "disposition.attachment", StringComparison.Ordinal))
                .Select(range => (pair.EntryId, range.Max)))
            .ToList();
        Assert.NotEmpty(attachmentRanges);
        Assert.All(attachmentRanges, pair => Assert.True(
            pair.Max <= 60m,
            $"{pair.EntryId} attachment range max {pair.Max} exceeds 60, so genesis could satisfy `feelings` outright"));
    }

    // ----- helpers ------------------------------------------------------------------------------------------------

    private sealed class NoOpProjector : IDramaStepProjector
    {
        public Task<DramaProjectionResult> ProjectAsync(
            DramaProjectionRequest request,
            CancellationToken cancellationToken = default)
            => Task.FromResult(DramaProjectionResult.Projected(null));
    }

    /// <summary>
    /// Seeds the real pack, retires the two recognizers the test does not read (the documented isolation for a
    /// measurement session), creates and auto-accepts the Party session.
    /// </summary>
    private static async Task<(DramaTestDb Db, FirstRunHarness Harness, string SessionId)> CreateArcAffairSessionAsync(long seed)
    {
        var db = await DramaTestDb.CreateAsync();
        try
        {
            var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
            var seeder = new DramaContentSeeder(
                db.Catalog, db.PackState, db.PersistenceOptions, NullLogger<DramaContentSeeder>.Instance);
            await seeder.SeedAsync(packDirectory);

            foreach (var entry in await db.Catalog.QueryAsync(
                         CatalogKinds.ArcRecognizer, "Global", DramaCatalogStatus.Active, CancellationToken.None))
            {
                if (!string.Equals(entry.EntryId, "arc.affair", StringComparison.Ordinal))
                {
                    await db.Catalog.RetireAsync(CatalogKinds.ArcRecognizer, entry.EntryId, CancellationToken.None);
                }
            }

            var scenario = new Scenario
            {
                Id = ScenarioId,
                Characters =
                [
                    new Character { Id = BeckyAgent, Name = "Becky" },
                    new Character { Id = DeanAgent, Name = "Dean" },
                    new Character { Id = KenAgent, Name = "Ken", IsPersona = true },
                
                    
                    new Character { Id = "28d673b0-88ce-4932-a99e-65c5b4957412", Name = "Sam" },],
            };
            var options = await DramaSessionCreation.LoadOptionsAsync(db.Catalog, scenario);
            var settings = DramaSessionCreation.BuildSettings(
                options,
                options.TendencyInfluence.Value,
                options.CrossingPropensityScale.Value,
                options.IntensityFloor.Value,
                options.IntensityCeiling.Value,
                intensityPin: null,
                options.Tendencies,
                options.AgentControl,
                KenAgent,
                arrangement: "none",
                GenesisMode.AutoAccept,
                autoPlay: false);

            var sessions = new SessionService(db.PersistenceOptions, NullLogger<SessionService>.Instance);
            var created = await DramaSessionCreation.CreateAsync(
                sessions, db.Sessions, ScenarioId, "The Party", KenAgent, "Ken", settings, seed);

            var harness = FirstRunFixture.BuildService(
                db,
                genesisProposal: PackSeedingTests.RealGenesisProposal,
                extractionScript: FirstRunFixture.PrologueThenOrdinaryExtraction,
                projectorOverride: new NoOpProjector());
            await WillingWife.PinAsync(harness.Service, created.SessionId);
            return (db, harness, created.SessionId);
        }
        catch
        {
            await db.DisposeAsync();
            throw;
        }
    }

    /// <summary>
    /// Plays <c>wife.couple-time</c> until its Disclosure check lands <c>loyalty-reaffirmed</c>. A fall-flat writes
    /// <c>advance-refused</c> instead, so the loop alternates a filler beat to clear the rung's cooldown; without the
    /// assertion a fall-flat would silently make the recommits tests vacuous.
    /// </summary>
    private static async Task ReaffirmAsync(DramaTestDb db, FirstRunHarness harness, string sessionId)
    {
        for (var attempt = 0; attempt < 8; attempt++)
        {
            if (attempt > 0)
            {
                await ForceAsync(harness, sessionId, "world.arrival");
            }

            await ForceAsync(harness, sessionId, "wife.couple-time");
            var state = await ReplayAsync(db, harness, sessionId);
            if (state.Facts.Any(fact => fact.FactTypeId == "loyalty-reaffirmed"
                && Equals(fact.Args["a"], BeckyAgent)
                && Equals(fact.Args["b"], KenAgent)))
            {
                return;
            }
        }

        Assert.Fail("wife.couple-time never landed loyalty-reaffirmed within eight attempts");
    }

    /// <summary>
    /// MULTIPLE OTHER MEN (2026-11-23): the Party now casts a second other man, so the recognizer records one
    /// <c>arc.affair</c> instance PER wife/other-man dyad. These tests are about the affair with DEAN (the driven beats
    /// bind him); the second instance is Theo's separate affair line and must not make the assertions ambiguous.
    /// </summary>
    private static ArcInstance AffairArc(IReadOnlyList<ArcInstance> arcs)
        => Assert.Single(
            arcs,
            arc => string.Equals(arc.RecognizerId, "arc.affair", StringComparison.Ordinal)
                && arc.Bindings.TryGetValue("other", out var other)
                && string.Equals(other, DeanAgent, StringComparison.Ordinal));

    private static async Task<DramaState> ReplayAsync(DramaTestDb db, FirstRunHarness harness, string sessionId)
    {
        var record = await db.Sessions.GetSessionAsync(sessionId, CancellationToken.None);
        Assert.NotNull(record);
        var replay = await harness.Replayer.ReplayToAsync(sessionId, record!.HeadStepIndex);
        return replay.State;
    }

    private static async Task<DramaStepResult> ForceAsync(FirstRunHarness harness, string sessionId, string storyletId)
    {
        var step = await harness.Orchestrator.PlayStepAsync(new DramaStepRequest(
            sessionId,
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            PickedStoryletId: storyletId));
        AssertCommitted(step, storyletId);
        return step;
    }

    /// <summary>
    /// Lands a real crossing through the real ladder and returns the clock of the crossing step and the step result
    /// that committed it (whose <see cref="DramaStepResult.EndingAvailable"/> is the offer a terminal basin raises).
    /// <c>1a</c> and <c>1b</c> always land; <c>1c</c> is the first crossing and may refuse (it then writes
    /// <c>intimacy-attempt</c>); <c>1d</c> has no crossing check, so it always lands — that is why the helper forces it
    /// rather than asserting <c>1c</c>, which would make the driven tests a coin flip.
    /// </summary>
    private static async Task<(int Clock, DramaStepResult Step)> LandCrossingAsync(
        DramaTestDb db,
        FirstRunHarness harness,
        string sessionId,
        bool firstRungAlreadyLanded = false)
    {
        var filler = 0;
        if (!firstRungAlreadyLanded)
        {
            await ForceAsync(harness, sessionId, "ladder.1a");
        }

        await FillerAsync(harness, sessionId, filler++);
        await ForceAsync(harness, sessionId, "ladder.1b");
        await FillerAsync(harness, sessionId, filler++);
        await ForceAsync(harness, sessionId, "ladder.1c");
        await FillerAsync(harness, sessionId, filler++);
        var landing = await ForceAsync(harness, sessionId, "ladder.1d");

        var state = await ReplayAsync(db, harness, sessionId);
        var crossing = state.Facts.LastOrDefault(fact => fact.FactTypeId == "intimacy-step"
            && Equals(fact.Args["a"], BeckyAgent)
            && Equals(fact.Args["b"], DeanAgent)
            && fact.Args.TryGetValue("code", out var code)
            && Equals(code, "1d"));
        Assert.NotNull(crossing);
        return (crossing!.ClockMinute, landing);
    }

    /// <summary>Alternates the two one-beat world fillers, exactly as the old lull loop did.</summary>
    private static Task<DramaStepResult> FillerAsync(FirstRunHarness harness, string sessionId, int beat)
        => ForceAsync(harness, sessionId, beat % 2 == 0 ? "world.arrival" : "world.gather");

    private static void AssertCommitted(DramaStepResult step, string what)
        => Assert.True(
            step.Status == DramaStepStatus.Committed,
            $"{what} did not commit: {step.Status} {step.FailureCode}: {step.FailureMessage}");

    private static DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.ArcRecognizer RecognizerPayload(string recognizerId)
    {
        var entry = LoadEntries().Single(entry => entry.Kind == CatalogKinds.ArcRecognizer && entry.EntryId == recognizerId);
        return Assert.IsType<DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.ArcRecognizer>(entry.Payload);
    }

    private static string Basin(string recognizerId, string basinId)
    {
        var payload = RecognizerPayload(recognizerId);
        return payload.Basins.Single(basin => basin.Id == basinId).Predicate;
    }

    private static FakeCelState NewState(int clock, decimal attachment = 50m, decimal compersion = 30m)
    {
        var state = new FakeCelState { ClockMinute = clock };
        state.SetAgentDimension("other-agent", "disposition.attachment", attachment);
        state.SetAgentDimension("husband-agent", "disposition.compersion", compersion);
        return state;
    }

    private static void Step(FakeCelState state, int clock, string code)
        => state.AddFact(
            "intimacy-step",
            Args(("a", "wife-agent"), ("b", "other-agent"), ("code", code)),
            clock);

    private static void Loyalty(FakeCelState state, int clock)
        => state.AddFact(
            "loyalty-reaffirmed",
            Args(("a", "wife-agent"), ("b", "husband-agent")),
            clock);

    private static void Discovered(FakeCelState state, int clock)
        => state.AddFact("discovered", Args(("a", "husband-agent"), ("b", "wife-agent")), clock);

    private static void HidesKnows(FakeCelState state, int clock)
        => state.AddFact("hides-knows", Args(("a", "husband-agent"), ("b", "wife-agent")), clock);

    private static void Evidence(FakeCelState state, int clock)
        => state.AddFact("evidence-found", Args(("a", "husband-agent"), ("b", "wife-agent")), clock);

    private static void Noticed(FakeCelState state, int clock)
        => state.AddFact("noticed", Args(("a", "husband-agent"), ("b", "wife-agent")), clock);

    private static void NearDiscovery(FakeCelState state, int clock)
        => state.AddFact("near-discovery", Args(("a", "husband-agent"), ("b", "wife-agent")), clock);

    private static void Asked(FakeCelState state, int clock)
        => state.AddFact("asked", Args(("a", "husband-agent"), ("b", "wife-agent")), clock);

    private static void Betrayal(FakeCelState state, int clock)
        => state.AddFact("betrayal-committed", Args(("a", "wife-agent"), ("b", "other-agent")), clock);

    private static void Sanctioned(FakeCelState state, int clock)
        => state.AddFact(
            "consensual-contact",
            Args(("a", "wife-agent"), ("b", "other-agent")),
            clock);

    private static void Joined(FakeCelState state, int clock)
        => state.AddFact(
            "shared-pleasure",
            Args(("a", "husband-agent"), ("b", "wife-agent")),
            clock);

    private static bool Holds(string predicate, FakeCelState state)
    {
        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["wife"] = "wife-agent",
            ["other"] = "other-agent",
            ["husband"] = "husband-agent",
        };

        var value = CelEvaluator.Evaluate(CelParser.Parse(predicate), state, bindings);
        return Assert.IsType<bool>(value);
    }

    private static SortedDictionary<string, object> Args(params (string Key, string Value)[] pairs)
    {
        var args = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (key, value) in pairs)
        {
            args[key] = value;
        }

        return args;
    }

    private static IReadOnlyList<CatalogEntryPayload> LoadEntries()
    {
        var packDir = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        var entries = new List<CatalogEntryPayload>();
        foreach (var file in Directory.EnumerateFiles(packDir, "*.md", SearchOption.AllDirectories)
                     .Order(StringComparer.Ordinal))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            entries.Add(new CatalogEntryPayload(entry.Kind, entry.EntryId, entry.SourceJson, payload));
        }

        return entries;
    }

    private static IEnumerable<string> WriteEffects(Storylet payload)
    {
        foreach (var effect in payload.Effects)
        {
            yield return effect;
        }

        foreach (var check in payload.Checks)
        {
            foreach (var outcome in check.Outcomes)
            {
                foreach (var effect in outcome.Effects)
                {
                    yield return effect;
                }
            }
        }
    }
}
