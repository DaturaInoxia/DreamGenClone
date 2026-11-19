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
/// These are the acceptance tests for the amended predicates: the basin CEL itself, the exact live session's facts, and
/// three driven sessions through the REAL pack and REAL orchestrator with scripted render/extraction/verifier doubles
/// in the style of the existing content tests. The driven sessions retire the two recognizers that are not under test
/// (the same isolation <see cref="RealPackMeasurementSession"/> documents), so "completes" depends only on the real
/// <c>arc.affair</c> content.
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

    // ----- the basin CEL ------------------------------------------------------------------------------------------

    /// <summary>
    /// Every amended basin means what its label says, through the same CEL evaluator the recognizer pass uses. The
    /// unchanged basins are pinned too, so a later edit cannot silently make a named ending unreachable.
    /// </summary>
    [Fact]
    public void AmendedBasinPredicates_MeanWhatTheirLabelsSay()
    {
        var flingEnded = Basin("arc.affair", "fling-ended");
        var recommits = Basin("arc.affair", "recommits");
        var hiddenOngoing = Basin("arc.affair", "hidden-ongoing");
        var feelings = Basin("arc.affair", "feelings");
        var open = Basin("arc.sanctioned", "open");
        var joins = Basin("arc.sanctioned", "joins");

        // fling-ended: the fling began (exactly one step) AND then the night went on without another one.
        var oneStepJustBefore = NewState(62 + FlingEndedAfterMinutes - 1);
        Step(oneStepJustBefore, 62, "1a");
        var oneStepAtThreshold = NewState(62 + FlingEndedAfterMinutes);
        Step(oneStepAtThreshold, 62, "1a");
        Assert.False(Holds(flingEnded, oneStepJustBefore));
        Assert.True(Holds(flingEnded, oneStepAtThreshold));

        var noSteps = NewState(500);
        Assert.False(Holds(flingEnded, noSteps), "no intimacy step is not a fling that ended");

        var twoSteps = NewState(900);
        Step(twoSteps, 62, "1a");
        Step(twoSteps, 80, "1b");
        Assert.False(Holds(flingEnded, twoSteps), "a two-step affair is not `count == 1`");

        var threeSteps = NewState(900);
        Step(threeSteps, 62, "1a");
        Step(threeSteps, 80, "1b");
        Step(threeSteps, 100, "1c");
        Assert.False(Holds(flingEnded, threeSteps), "a three-step affair rests in hidden-ongoing, not fling-ended");

        // `since` reads every intimacy-step of the pair, not one rung's code: the fact carries code '1a' and the
        // pattern omits it. At clock 241 the age is 179 (false); at clock 242 it is exactly the 180 threshold (true). If
        // the pattern failed to match the code-bearing fact, `since` would return its none value (9999) and the first
        // assertion would fail.
        var twoStepLate = NewState(80 + FlingEndedAfterMinutes);
        Step(twoStepLate, 62, "1a");
        Step(twoStepLate, 80, "1b");
        Assert.False(Holds(flingEnded, twoStepLate), "an affair that continues is not a fling that stopped");

        // recommits: loyalty-reaffirmed is not enough; the affair must have a second occurrence (the `repeat` milestone).
        var loyaltyOnly = NewState(120);
        Loyalty(loyaltyOnly, 40);
        Assert.False(Holds(recommits, loyaltyOnly), "the ordinary couple-time beat alone must not end the night");

        var loyaltyOneStep = NewState(120);
        Loyalty(loyaltyOneStep, 40);
        Step(loyaltyOneStep, 62, "1a");
        Assert.False(Holds(recommits, loyaltyOneStep));

        var loyaltyTwoSteps = NewState(120);
        Loyalty(loyaltyTwoSteps, 40);
        Step(loyaltyTwoSteps, 62, "1a");
        Step(loyaltyTwoSteps, 80, "1b");
        Assert.True(Holds(recommits, loyaltyTwoSteps));

        var twoStepsNoLoyalty = NewState(120);
        Step(twoStepsNoLoyalty, 62, "1a");
        Step(twoStepsNoLoyalty, 80, "1b");
        Assert.False(Holds(recommits, twoStepsNoLoyalty));

        // hidden-ongoing: unchanged - three steps is an affair that keeps going, not a fling.
        Assert.False(Holds(hiddenOngoing, twoSteps));
        Assert.True(Holds(hiddenOngoing, threeSteps));

        // feelings: unchanged; attachment never moves after genesis (see the measurement test below).
        Assert.False(Holds(feelings, NewState(0, attachment: 59.99m)));
        Assert.True(Holds(feelings, NewState(0, attachment: 60m)));

        // open: the husband's compersion is the arc's premise, not its ending - something must have happened under it.
        Assert.False(Holds(open, NewState(0, compersion: 100m)), "a compersive husband alone is not an open arrangement");
        var sanctioned = NewState(0, compersion: 100m);
        Sanctioned(sanctioned, 100);
        Assert.True(Holds(open, sanctioned));
        var sanctionedAndJoined = NewState(0, compersion: 100m);
        Sanctioned(sanctionedAndJoined, 100);
        Joined(sanctionedAndJoined, 110);
        Assert.False(Holds(open, sanctionedAndJoined), "when the husband joins in, `joins` names the ending");
        var joinedOnly = NewState(0, compersion: 100m);
        Joined(joinedOnly, 110);
        Assert.False(Holds(open, joinedOnly));
        Assert.True(Holds(joins, joinedOnly));
    }

    /// <summary>
    /// The exact facts the live session had when completion fired (step 6 of <c>d28f74fa</c>, clock 97: one
    /// <c>intimacy-step</c> at clock 62 and the wife's refusal at clock 97; step 7 then extracted
    /// <c>loyalty-reaffirmed</c> while playing the closing). Under the old predicates the arc rested in
    /// <c>fling-ended</c> at clock 97; under the amended one it does not, and it does at clock 62 + 180.
    /// </summary>
    [Fact]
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
        Assert.True(Holds(Basin("arc.affair", "fling-ended"), later));
        Assert.False(Holds(Basin("arc.affair", "recommits"), later));
    }

    // ----- driven sessions on the real pack -----------------------------------------------------------------------

    /// <summary>
    /// One intimacy step does not end the night. The session is driven past the step (which used to schedule
    /// <c>fling-ended</c> immediately) and must keep playing until the fling has actually stopped for the threshold;
    /// only then does it schedule the fling-ended closing, and the closing step completes it.
    /// </summary>
    [Fact]
    public async Task OneIntimacyStep_DoesNotCompleteOnFlingEnded_UntilTheFlingHasStopped()
    {
        var (db, harness, sessionId) = await CreateArcAffairSessionAsync(seed: 1313);
        await using var _ = db;

        var prologue = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(sessionId));
        AssertCommitted(prologue, "prologue");

        await ForceAsync(harness, sessionId, "om.opportunity");
        await ForceAsync(harness, sessionId, "ladder.1a");

        var afterFirstStep = await ReplayAsync(db, harness, sessionId);
        var firstStep = Assert.Single(
            afterFirstStep.Facts,
            fact => fact.FactTypeId == "intimacy-step"
                && Equals(fact.Args["a"], BeckyAgent)
                && Equals(fact.Args["b"], DeanAgent));
        var firstStepClock = firstStep.ClockMinute;

        // A refused advance is an arc.affair milestone (`refused`), so the arc instance exists - the test is not
        // vacuous: before the fix this pass put it straight into fling-ended. The keep-distance propensity is now
        // GENERATED from tension-spike (low impulse control / low self-regard / high tension predict closing the
        // distance), so a single forced attempt may land; keep attempting (with a filler to clear the cooldown) until
        // the fall-flat writes advance-refused.
        await RefuseAsync(db, harness, sessionId);

        var state = await ReplayAsync(db, harness, sessionId);
        var affair = Assert.Single(state.Arcs, arc => arc.RecognizerId == "arc.affair");
        Assert.NotEqual("fling-ended", affair.Basin);
        Assert.Null(state.Completion);

        var beat = 0;
        while (state.Clock.Minute - firstStepClock < FlingEndedAfterMinutes && beat < 30)
        {
            await ForceAsync(harness, sessionId, beat % 2 == 0 ? "world.gather" : "world.arrival");
            state = await ReplayAsync(db, harness, sessionId);
            affair = Assert.Single(state.Arcs, arc => arc.RecognizerId == "arc.affair");
            beat++;

            if (state.Clock.Minute - firstStepClock < FlingEndedAfterMinutes)
            {
                Assert.True(
                    affair.Basin is null,
                    $"fling-ended fired {state.Clock.Minute - firstStepClock} minute(s) after the only intimacy step "
                    + $"(threshold {FlingEndedAfterMinutes}); it must wait for the fling to stop.");
                Assert.Null(state.Completion);
            }
        }

        Assert.True(
            state.Clock.Minute - firstStepClock >= FlingEndedAfterMinutes,
            $"the run did not reach {FlingEndedAfterMinutes} minutes after the step in {beat} beat(s)");
        Assert.Equal("fling-ended", affair.Basin);
        Assert.Single(
            state.Facts,
            fact => fact.FactTypeId == "intimacy-step"
                && Equals(fact.Args["a"], BeckyAgent)
                && Equals(fact.Args["b"], DeanAgent));
        Assert.Equal(FlingEndedClosing, state.Completion!.ClosingStoryletId);

        // The scheduled closing plays on the next step and completes the session.
        var closing = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(sessionId));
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
    [Fact]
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
        var affair = Assert.Single(after.Arcs, arc => arc.RecognizerId == "arc.affair");
        Assert.True(affair.Basin is null, $"recommits fired with no second intimacy step (basin {affair.Basin})");
    }

    /// <summary>
    /// The amended predicates are not unreachable: once the affair has had a second occurrence and the reaffirmation is
    /// in the state, <c>recommits</c> holds and the session completes on its closing.
    /// </summary>
    [Fact]
    public async Task TwoIntimacyStepsAndAReaffirmation_StillCompleteOnRecommits()
    {
        var (db, harness, sessionId) = await CreateArcAffairSessionAsync(seed: 2027);
        await using var _ = db;

        var prologue = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(sessionId));
        AssertCommitted(prologue, "prologue");

        await ReaffirmAsync(db, harness, sessionId);

        // Two real intimacy steps: the second makes `count >= 2` true, which is the amended recommits guard.
        await ForceAsync(harness, sessionId, "world.gather");
        await ForceAsync(harness, sessionId, "ladder.1a");
        await ForceAsync(harness, sessionId, "world.arrival"); // the rung's `since(...) >= 10` clock floor
        await ForceAsync(harness, sessionId, "ladder.1b");

        var state = await ReplayAsync(db, harness, sessionId);
        Assert.Equal(
            2,
            state.Facts.Count(fact => fact.FactTypeId == "intimacy-step"
                && Equals(fact.Args["a"], BeckyAgent)
                && Equals(fact.Args["b"], DeanAgent)));
        var affair = Assert.Single(state.Arcs, arc => arc.RecognizerId == "arc.affair");
        Assert.Equal("recommits", affair.Basin);
        Assert.Equal(RecommitsClosing, state.Completion!.ClosingStoryletId);

        var closing = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(sessionId));
        AssertCommitted(closing, "recommits closing");
        Assert.True(closing.SessionCompleted);
        Assert.Equal(DramaStepKind.Closing, closing.Kind);
        Assert.Equal(
            RecommitsClosing,
            (await ReplayAsync(db, harness, sessionId)).Completion!.ClosingStoryletId);
    }

    /// <summary>
    /// The measurement behind leaving <c>feelings</c> unchanged: attachment is a genesis value and nothing in the pack
    /// writes it, so <c>agent(other).disposition.attachment &gt;= 60</c> is not reachable by play in one night. The live
    /// session's Dean rolled 52.51; across the dev database's real sessions the roll never reached 60.
    /// </summary>
    [Fact]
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
            .Where(entry => entry.Kind == CatalogKinds.DriftRule)
            .Select(entry => Assert.IsType<DriftRule>(entry.Payload))
            .Where(drift => drift.Applies.Contains("attachment", StringComparison.Ordinal)
                || drift.PerHour.Any(effect => effect.Contains("attachment", StringComparison.Ordinal)))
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
                ],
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

    private static async Task<DramaState> ReplayAsync(DramaTestDb db, FirstRunHarness harness, string sessionId)
    {
        var record = await db.Sessions.GetSessionAsync(sessionId, CancellationToken.None);
        Assert.NotNull(record);
        var replay = await harness.Replayer.ReplayToAsync(sessionId, record!.HeadStepIndex);
        return replay.State;
    }

    private static async Task ForceAsync(FirstRunHarness harness, string sessionId, string storyletId)
    {
        var step = await harness.Orchestrator.PlayStepAsync(new DramaStepRequest(
            sessionId,
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            PickedStoryletId: storyletId));
        AssertCommitted(step, storyletId);
    }

    /// <summary>
    /// Plays <c>wife.keep-distance</c> until its Crossing check takes the <c>falls-flat</c> branch, which writes the
    /// <c>advance-refused</c> fact arc.affair's <c>refused</c> milestone reads. The derived propensity is state-driven,
    /// so the branch is not fixed; the loop (with a filler beat to clear the agenda cooldown) is what keeps the arc
    /// trigger honest instead of assuming one forced attempt refuses.
    /// </summary>
    private static async Task RefuseAsync(DramaTestDb db, FirstRunHarness harness, string sessionId)
    {
        for (var attempt = 0; attempt < 8; attempt++)
        {
            if (attempt > 0)
            {
                await ForceAsync(harness, sessionId, "world.arrival");
            }

            await ForceAsync(harness, sessionId, "wife.keep-distance");
            var state = await ReplayAsync(db, harness, sessionId);
            if (state.Facts.Any(fact => fact.FactTypeId == "advance-refused"
                && Equals(fact.Args["a"], BeckyAgent)
                && Equals(fact.Args["b"], DeanAgent)
                && fact.Args.TryGetValue("beat", out var beat)
                && Equals(beat, "agenda:keep-distance")))
            {
                return;
            }
        }

        Assert.Fail("wife.keep-distance never fell flat within eight attempts");
    }

    private static void AssertCommitted(DramaStepResult step, string what)
        => Assert.True(
            step.Status == DramaStepStatus.Committed,
            $"{what} did not commit: {step.Status} {step.FailureCode}: {step.FailureMessage}");

    private static string Basin(string recognizerId, string basinId)
    {
        var entry = LoadEntries().Single(entry => entry.Kind == CatalogKinds.ArcRecognizer && entry.EntryId == recognizerId);
        var payload = Assert.IsType<DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.ArcRecognizer>(entry.Payload);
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
