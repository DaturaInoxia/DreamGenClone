using System.Text.Json;
using System.Text.Json.Nodes;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Seeding;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.FirstRun;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Genesis;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.Scenarios;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit.Abstractions;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// The operator's acceptance test for the derived agenda propensities: the SAME scenario and the SAME seed, run twice
/// with only ONE character's baseline profile changed (the wife for the acceptance test and B1, the husband for B2).
/// <list type="bullet">
/// <item>Nymphomaniac-ish: <c>sexself.high-libido</c> + <c>wife.uninhibited</c>.</item>
/// <item>Asexual-ish: <c>sexself.low-libido</c> + <c>wife.reserved</c>.</item>
/// </list>
/// <para>
/// The presets are selected by genesis weight, so the test drives them directly: the genesis draft is created normally,
/// then the wife's preset refs are pinned and every dimension those two presets declare is set to the MIDPOINT of its
/// real pack range. Every other dimension keeps the drafted value, and both runs use the same seed, so the need/affect
/// values and the whole drafted state are otherwise identical.
/// </para>
/// <para>
/// The run is the real pack through the real <see cref="DramaStepOrchestrator"/>. The divergence measure compares the
/// ordinary beat sequence and each resolved check's branch; the propensity report evaluates the four key beats' real
/// CEL over the state at the start of the ordinary run.
/// </para>
/// <para>
/// <b>B1 — the dose–response instrument (CHARACTER-DRIVEN-OUTCOMES-PLAN §4 Phase B, step B1).</b> The operator's goal is
/// that "the more the variation in the character, the more the story session will be different", and the plan records
/// that nothing measured the second half of that sentence. The two tests below do: three shipped wife profiles, ordered
/// by the MEASURED L1 distance between the wife's accepted starting dimensions, on one seed, and the divergence of the
/// ordinary beat sequence from the base profile. The first test measures the night's opening beats; the second measures
/// the MID-SCENE beats of a longer run — the territory of the scene funnels (the escalation reservation, the ladder's
/// next code, the theme act reservation, thread pricing, the D-142 act budget), where a rule-driven beat could flatten
/// the character difference even though the opening beats diverged.
/// </para>
/// <para>
/// This file's runs go through the D-134 session-creation projection: the archived Party pack setup authors no
/// locations (the Asset Manager is the single author, operator ruling B), so every run links the Party's real asset
/// tree through <see cref="DramaPartyAssets"/> and stores the projected setup snapshot the app stores.
/// </para>
/// <para>
/// <b>B2 — the husband divergence instrument (§4 Phase B, step B2; F-003's acceptance bar).</b> The same harness with the
/// HUSBAND's personality preset flipped: <c>husband.oblivious</c> vs <c>husband.observer</c> (perceptiveness/attentiveness
/// 10/10 vs 85/85), <c>sexself.low-libido</c> held for both so libido is identical, one seed. The measurement test proves
/// the input flip is real and prints the noticing channel; the acceptance test — the two husbands must not notice the
/// same things — is QUARANTINED red, because the shipped <c>husband.watchful</c> check keys the noticing propensity on
/// <c>sex.libido</c> (F-003 Point 2), which both runs pin to 20. C2 turns it green.
/// </para>
/// <para>
/// <b>B3 — the other-man divergence instrument (§4 Phase B, step B3; C5's acceptance bar).</b> The same harness with the
/// OTHER MAN's personality preset flipped: <c>om.nice-guy</c> vs <c>om.dominant</c>, <c>sexself.balanced</c> held for both.
/// The measurement (green) proves his own <c>om.*</c> checks respond to his own character at the same state; the
/// behavioural claim — the beats HE INITIATES, by the pack's own initiator role, are not the same sequence — is
/// QUARANTINED red, because on the acceptance seed the same draws landed the same branches and selection does not read
/// his dims. What it cannot cover — origin has no readers, entanglement has no dimension, his discretion/persistence are
/// read by nothing he initiates — is B4's read-only audit and C5's work.
/// </para>
/// </summary>
public sealed class ProfileDrivenDivergenceTests
{
    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";
    private const string ScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";

    private const int OrdinaryBeats = 6;

    /// <summary>
    /// B1's mid-scene horizon: enough ordinary beats for every profile to be inside an open encounter past its opening
    /// at the same night beat. Twelve is too short (the window is empty — the bases open their first encounter at beat
    /// 10, the others at beats 5/6). D-590 moved the baseline: the route now opens the next encounter after a close, so
        /// the baseline's late second encounter (steps 13-22), the Sam detour (24-25) and its fourth encounter (26+) all
        /// play. At 24 beats the baseline's fourth encounter opens on the last beat and is still at beat 2, leaving no
    /// shared mid-scene window; 30 carries all three runs into mid-scene (baseline beats 28-30) without changing the
    /// window rule. The assertion's own instruction is to increase the horizon rather than weaken that rule.
    /// </summary>
    private const int MidSceneBeats = 30;

    /// <summary>The first beat of a derived scene that counts as MID-SCENE: the opening beat is 1, so beat 3 is the
    /// first one after the scene's establishing beats.</summary>
    private const int MidSceneFirstBeat = 3;

    private readonly ITestOutputHelper _output;

    public ProfileDrivenDivergenceTests(ITestOutputHelper output) => _output = output;

    private static readonly Profile Nymphomaniac = new("wife.uninhibited", "sexself.high-libido", "nymphomaniac (high-libido + uninhibited)");
    private static readonly Profile Asexual = new("wife.reserved", "sexself.low-libido", "asexual (low-libido + reserved)");

    /// <summary>
    /// B1's middle rung: a shipped profile that sits BETWEEN the two acceptance profiles in measured dimension distance.
    /// Its role is to be a real character, not a synthetic blend — a pin outside the selected preset's own ranges is a
    /// <c>GEN-007</c> at accept, so the character space the test can reach is exactly the shipped presets' midpoint space.
    /// </summary>
    private static readonly Profile Curious = new("wife.curious", "sexself.balanced", "curious (curious + balanced)");

    /// <summary>
    /// B1b's base: the same far end as B1a, but a base that actually holds an encounter. The asexual wife (B1a's base)
    /// spends almost no beat past a scene's opening — her encounters are one or two beats long — so a same-position
    /// mid-scene comparison against her has nothing to measure. The conflicted wife is a shipped character with a
    /// moderate libido: she opens encounters and stays in them, which is what the funnels' territory needs.
    /// </summary>
    private static readonly Profile Conflicted = new("wife.conflicted", "sexself.balanced", "conflicted (conflicted + balanced)");

    /// <summary>
    /// B2's two husband profiles: the same wife, the same seeded everything else, and the husband's personality preset
    /// flipped between the two shipped ends of the awareness model (dimension-midpoint L1 distance 586; the largest gaps
    /// are perceptiveness 10 → 85, attentiveness 10 → 85, voyeurism 7.5 → 80, attachment 15 → 75, conscience 50 → 92.5).
    /// `sexself.low-libido` is held for BOTH, so the only input the current noticing check reads (`sex.libido`, pinned to
    /// 20) is identical — which is exactly what makes the measured equality below a defect and not a character effect.
    /// </summary>
    private static readonly Profile ObliviousHusband = new("husband.oblivious", "sexself.low-libido", "oblivious husband (oblivious + low-libido)");
    private static readonly Profile ObserverHusband = new("husband.observer", "sexself.low-libido", "observer husband (observer + low-libido)");

    /// <summary>The husband's noticing storylet — F-003's named beat, whose check keys the noticing on `sex.libido`.</summary>
    private const string NoticingStorylet = "husband.watchful";

    /// <summary>The husband's second perception beat that keys on `sex.libido`, reported beside the noticing beat.</summary>
    private const string GamesStorylet = "husband.games";

    /// <summary>
    /// B2's horizon. B1's runs selected `husband.watchful` by beat 11, so half a night is enough for the noticing beat to
    /// play when the profiles let it; the run is longer than B1's opening window because the beat is not forced.
    /// </summary>
    private const int HusbandBeats = 20;

    /// <summary>
    /// B3's two other-man profiles: the same wife, husband and seed, with Dean's personality preset flipped between the
    /// shipped "nice guy" and "dominant" ends (assertiveness 30 → 87.5, conscience 75 → 22.5, discretion 75 → 17.5,
    /// impulseControl 75 → 27.5, riskTolerance 80 → 15, selfRegard 60 → 92.5, persistence 10 → 80, warmth 80 → 45,
    /// pursuit 35 → 80). `sexself.balanced` is held for both so his libido — a dimension several of his own checks read —
    /// is identical, and any divergence comes from the character.
    /// </summary>
    private static readonly Profile NiceGuyOther = new("om.nice-guy", "sexself.balanced", "nice-guy other man (nice-guy + balanced)");
    private static readonly Profile DominantOther = new("om.dominant", "sexself.balanced", "dominant other man (dominant + balanced)");

    /// <summary>B3's horizon: enough beats for the other man's own beats to be selected several times (B1's runs saw the `om.*` family from beat 3 onward).</summary>
    private const int OtherManBeats = 20;

    /// <summary>The other man's own checks B3 probes: three propensities that read his character (assertiveness, selfRegard).</summary>
    private static readonly string[] OtherManProbes = ["om.flirt", "om.pursue", "om.claim"];

    /// <summary>The four key beats the brief names: keep-distance, seek-attention, conceal, confess.</summary>
    private static readonly string[] KeyBeats =
    [
        "wife.keep-distance",
        "wife.seek-attention",
        "wife.conceal",
        "wife.confess",
    ];

    /// <summary>The headline acceptance seed, the same one <c>KeepDistanceTemptationTests</c> uses.</summary>
    private const long AcceptanceSeed = 20261118L;

    /// <summary>
    /// THE acceptance: one seed, one scenario, only the wife's baseline profile differs. The stories must not merely
    /// differ in flavour - they must differ in what happens. On this seed they diverge on the SECOND ordinary beat
    /// (wife.seek-attention lands for the nymphomaniac and falls flat for the asexual wife), inside the first four.
    /// </summary>
    [Fact]
    public async Task TwoProfiles_SameScenarioAndSeed_DivergeEarly()
    {
        var nymphomaniac = await RunAsync(Nymphomaniac, AcceptanceSeed);
        var asexual = await RunAsync(Asexual, AcceptanceSeed);
        WriteRuns(nymphomaniac, asexual);

        AssertKeyDirections(nymphomaniac, asexual);

        var divergence = FirstDivergence(nymphomaniac, asexual);
        Assert.True(
            divergence is > 0 and <= 4,
            $"the two profiles did not diverge within the first four ordinary beats (first divergence: "
            + $"{divergence?.ToString() ?? "none"}).\n"
            + $"  nymphomaniac: {nymphomaniac.DescribeBeats()}\n"
            + $"  asexual:      {asexual.DescribeBeats()}");
        _output.WriteLine(
            $"ACCEPTANCE seed {AcceptanceSeed}: first divergence at ordinary beat {divergence}: "
            + DescribeDivergence(nymphomaniac, asexual, divergence!.Value));
    }

    /// <summary>
    /// The same comparison on more seeds, reported honestly. Divergence needs a WIFE/OTHER check to be selected and its
    /// draw to fall inside the gap between the two propensities; selection is still profile-blind (the later stage's
    /// job), so a seed can spend its first beats on husband-only checks whose propensity the wife's profile does not
    /// move. This sweep records that limit instead of hiding it: on seed 7 the wife's confess check was selected, its
    /// propensity differs by 0.42, and the same low draw landed both runs on the same branch.
    /// </summary>
    [Fact]
    public async Task ProfileSweep_DivergesEarlyForMostSeeds()
    {
        long[] seeds = [7L, 42L];
        var early = 1; // the acceptance seed above diverges at beat 2
        var details = new List<string>();
        foreach (var seed in seeds)
        {
            var nymphomaniac = await RunAsync(Nymphomaniac, seed);
            var asexual = await RunAsync(Asexual, seed);
            WriteRuns(nymphomaniac, asexual);
            AssertKeyDirections(nymphomaniac, asexual);

            var divergence = FirstDivergence(nymphomaniac, asexual);
            if (divergence is > 0 and <= 4)
            {
                early++;
            }

            details.Add(
                $"seed {seed}: divergence={(divergence?.ToString() ?? "none")}"
                + (divergence is null ? string.Empty : $" ({DescribeDivergence(nymphomaniac, asexual, divergence.Value)})"));
        }

        _output.WriteLine("SWEEP: " + string.Join("; ", details));
        Assert.True(
            early >= 2,
            $"only {early}/3 seeds diverged within four ordinary beats.\n" + string.Join("\n", details));
    }

    /// <summary>
    /// B1a — THE NIGHT'S OPENING BEATS. Three shipped wife profiles whose accepted starting dimensions are ordered by
    /// measured L1 distance from the base profile; one seed. The dose–response claim: the profile that is FURTHER from
    /// the base must change at least as much of the ordinary beat sequence as the profile that is CLOSER, and must leave
    /// the night FURTHER changed.
    /// <para>
    /// Two measures, because one is not enough. The CHANGED-BEAT count is the operator-facing "did the night differ"
    /// measure, and it saturates: once two runs play different beats, every later beat counts, so it can only show
    /// non-decreasing growth. The END-STATE distance (L1 over every principal's dimensions at the head) is graded and
    /// grows with the dose; it is the assertion that the claim is actually dose–response rather than a cliff.
    /// </para>
    /// <para>
    /// The measured baseline (seed 20261118, recorded in <c>B1-DIVERGENCE-BASELINE.md</c>) is: distances 0 / 509.5 /
    /// 1099.5, changed beats 0 / 5 / 5 of 6 (MONOTONE, flat middle rung), end-state distances 0 / 613.9 / 1172.53
    /// (strictly growing). So "a bigger character delta changes more of the night" holds in the graded outcome, and the
    /// changed-beat count cannot say more than "more than zero differ".
    /// </para>
    /// </summary>
    [Fact]
    public async Task DoseResponse_ThreeProfiles_MoreStatDistanceChangesMoreOfTheNight()
    {
        var baseline = await RunAsync(Asexual, AcceptanceSeed);
        var middle = await RunAsync(Curious, AcceptanceSeed);
        var far = await RunAsync(Nymphomaniac, AcceptanceSeed);

        var index = Enumerable.Range(0, OrdinaryBeats).ToList();
        var distanceMiddle = StatDistance(baseline, middle);
        var distanceFar = StatDistance(baseline, far);
        var changedMiddle = DivergentBeats(baseline, middle, index);
        var changedFar = DivergentBeats(baseline, far, index);
        var endMiddle = EndStateDistance(baseline, middle);
        var endFar = EndStateDistance(baseline, far);

        WriteBaseline(
            "OPENING", baseline, middle, far, distanceMiddle, distanceFar, endMiddle, endFar,
            changedMiddle, changedFar, index);

        Assert.True(
            distanceMiddle > 0m && distanceMiddle < distanceFar,
            $"the three profiles are not ordered by stat distance: base->middle {distanceMiddle:0.##}, "
            + $"base->far {distanceFar:0.##} (both must be positive and middle < far).");
        Assert.True(
            changedFar > 0,
            $"the far profile changed NO ordinary beat ({OrdinaryBeats} compared), so the instrument cannot detect a "
            + "character difference at all on this seed.\n" + DescribeBeatsTable(baseline, middle, far));
        Assert.True(
            changedMiddle <= changedFar,
            $"bigger stat distance changed FEWER beats: base->middle {changedMiddle}/{OrdinaryBeats}, "
            + $"base->far {changedFar}/{OrdinaryBeats}.\n" + DescribeBeatsTable(baseline, middle, far));
        Assert.True(
            endMiddle > 0m && endMiddle < endFar,
            $"a bigger stat distance did not leave the night FURTHER changed: base->middle end-state {endMiddle:0.##}, "
            + $"base->far {endFar:0.##} (both must be positive and middle < far).\n"
            + DescribeBeatsTable(baseline, middle, far));
    }

    /// <summary>
    /// B1b — THE MID-SCENE BEATS (the funnels' territory). Three shipped wife profiles whose base holds an encounter;
    /// divergence is measured only on beats where EVERY run is past its encounter's opening (the state the escalation
    /// reservation, the ladder's next code, the theme act reservation, thread pricing and the D-142 act budget act on).
    /// Today no test covers that window. A flat result here would be a measured reason Phase F's funnel audit exists —
    /// the character difference real at the door and gone in the room.
    /// <para>
    /// The base is the conflicted wife, not B1a's asexual one: the asexual wife's encounters last one or two beats, so a
    /// same-beat mid-scene window against her has ONE comparable beat at a 12- and at a 20-beat horizon — not enough to
    /// measure anything. The measured baseline (seed 20261118, window beats 14–17, recorded in
    /// <c>B1-DIVERGENCE-BASELINE.md</c>): distances 0 / 297.5 / 847.5, changed beats 0 / 4 / 4 of 4 (MONOTONE, flat
    /// middle rung), end-state distances 0 / 492.31 / 995.72 (strictly growing).
    /// </para>
    /// <para>
    /// It fails loudly when the horizon reaches no shared mid-scene beat: that is an instrument limit (the window would
    /// be empty), never a silent pass.
    /// </para>
    /// </summary>
    [Fact]
    public async Task DoseResponse_MidScene_MoreStatDistanceChangesMoreOfTheScene()
    {
        var baseline = await RunAsync(Conflicted, AcceptanceSeed, MidSceneBeats);
        var middle = await RunAsync(Curious, AcceptanceSeed, MidSceneBeats);
        var far = await RunAsync(Nymphomaniac, AcceptanceSeed, MidSceneBeats);

        var window = MidSceneWindow(baseline, middle, far);
        Assert.True(
            window.Count > 0,
            $"no shared mid-scene beat was reached in {MidSceneBeats} ordinary beats, so the mid-scene instrument has "
            + "nothing to measure. Increase MidSceneBeats rather than weakening the window.\n"
            + DescribeBeatPositions(baseline, middle, far));

        var distanceMiddle = StatDistance(baseline, middle);
        var distanceFar = StatDistance(baseline, far);
        var changedMiddle = DivergentBeats(baseline, middle, window);
        var changedFar = DivergentBeats(baseline, far, window);
        var endMiddle = EndStateDistance(baseline, middle);
        var endFar = EndStateDistance(baseline, far);

        WriteBaseline(
            "MID-SCENE", baseline, middle, far, distanceMiddle, distanceFar, endMiddle, endFar,
            changedMiddle, changedFar, window);

        Assert.True(
            distanceMiddle > 0m && distanceMiddle < distanceFar,
            $"the three profiles are not ordered by stat distance: base->middle {distanceMiddle:0.##}, "
            + $"base->far {distanceFar:0.##} (both must be positive and middle < far).");
        Assert.True(
            changedMiddle <= changedFar,
            $"bigger stat distance changed FEWER mid-scene beats: base->middle {changedMiddle}/{window.Count}, "
            + $"base->far {changedFar}/{window.Count}.\n" + DescribeBeatsTable(baseline, middle, far));
        Assert.True(
            endMiddle > 0m && endMiddle < endFar,
            $"a bigger stat distance did not leave the encounter FURTHER changed: base->middle end-state "
            + $"{endMiddle:0.##}, base->far {endFar:0.##} (both must be positive and middle < far).\n"
            + DescribeBeatsTable(baseline, middle, far));
    }

    /// <summary>
    /// B2 — THE HUSBAND DIVERGENCE INSTRUMENT (CHARACTER-DRIVEN-OUTCOMES-PLAN §4 Phase B, step B2; F-003's acceptance
    /// bar). Two husbands on one seed, only the husband's personality preset flipped: <c>husband.oblivious</c>
    /// (perceptiveness/attentiveness 10/10) vs <c>husband.observer</c> (85/85), with <c>sexself.low-libido</c> held for
    /// both so the one input the current noticing check reads (libido 20) is identical.
    /// <para>
    /// The noticing beat is PINNED on the first ordinary beat through the operator's steer pick, because the measured
    /// runs never select it naturally: <c>husband.watchful</c> has authored interest 5 and did not play once in 20
    /// natural beats for either profile. Pinning holds the beat and the moment constant, so the two runs differ only in
    /// the husband's character; the beat's own check is still the engine's real decision. The remaining 19 beats run
    /// naturally.
    /// </para>
    /// <para>
    /// This test MEASURES the channel and is green: it proves the two characters really are far apart and prints what
    /// the engine makes of them (the propensity of <c>husband.watchful</c> over the state right after the prologue, and
    /// the resolved noticing beat itself). The acceptance claim — that the two must not notice the same things — is the
    /// quarantined test below, because it is RED today and the plan records B2 as expected red until C2 lands.
    /// </para>
    /// </summary>
    [Fact]
    public async Task HusbandDivergence_MeasuresTheNoticingChannel()
    {
        var oblivious = await RunAsync(
            ObliviousHusband, AcceptanceSeed, HusbandBeats, KenAgent, pinnedFirstBeat: NoticingStorylet,
            probeStorylets: [NoticingStorylet, GamesStorylet]);
        var observer = await RunAsync(
            ObserverHusband, AcceptanceSeed, HusbandBeats, KenAgent, pinnedFirstBeat: NoticingStorylet,
            probeStorylets: [NoticingStorylet, GamesStorylet]);

        WriteHusbandMeasurement(oblivious, observer);

        // The input flip is real, and it is the flip F-003 measured: 75 points on both dimensions the operator's ruling
        // names (the pins sit at each preset's own midpoints, which GEN-007 guarantees are inside its ranges).
        Assert.True(
            observer.StateDims["disposition.perceptiveness"] - oblivious.StateDims["disposition.perceptiveness"] >= 50m,
            "the husband profiles do not differ in perceptiveness: "
            + DescribeHusbandDim(oblivious, observer, "disposition.perceptiveness"));
        Assert.True(
            observer.StateDims["disposition.attentiveness"] - oblivious.StateDims["disposition.attentiveness"] >= 50m,
            "the husband profiles do not differ in attentiveness: "
            + DescribeHusbandDim(oblivious, observer, "disposition.attentiveness"));

        // The confound is removed: both runs pin the same libido, so an identical propensity cannot be blamed on a
        // different desire. This is what makes the measured equality a defect of the check rather than a character effect.
        Assert.Equal(oblivious.StateDims["sex.libido"], observer.StateDims["sex.libido"]);
    }

    /// <summary>
    /// B2's BEHAVIOURAL ACCEPTANCE (F-003's bar; the C2 acceptance). The bar the operator approved: the oblivious husband
    /// (perceptiveness/attentiveness 10/10) must render the explain-away and NOT notice where the observer (85/85) must
    /// NOT be blind.
    /// <para>
    /// C2 (2026-12-01) repointed the husband's Perception propensities from the legacy desire predictor (<c>sex.libido</c>)
    /// to the awareness pair, so this test is no longer quarantined. At the B2 baseline it measured the identical
    /// propensity (0.2000) and the identical branch <c>falls-flat</c>; with pack <c>drama-core@1.9.2</c> the oblivious
    /// husband is at 0.1000 (below the 0.4422 draw, so he falls flat) and the observer at 0.8500 (above it, so he
    /// notices).
    /// </para>
    /// </summary>
    [Fact]
    public async Task HusbandDivergence_NoticingOutcomesDiverge()
    {
        var oblivious = await RunAsync(
            ObliviousHusband, AcceptanceSeed, HusbandBeats, KenAgent, pinnedFirstBeat: NoticingStorylet,
            probeStorylets: [NoticingStorylet, GamesStorylet]);
        var observer = await RunAsync(
            ObserverHusband, AcceptanceSeed, HusbandBeats, KenAgent, pinnedFirstBeat: NoticingStorylet,
            probeStorylets: [NoticingStorylet, GamesStorylet]);

        // The mechanism must move first: the check's inputs must include the dimensions the presets vary.
        Assert.True(
            observer.Probes[NoticingStorylet] - oblivious.Probes[NoticingStorylet] >= 0.10m,
            $"the noticing propensity does not respond to the husband's character: {oblivious.Probes[NoticingStorylet]:0.####} "
            + $"(perceptiveness {oblivious.StateDims["disposition.perceptiveness"]:0.##}) vs "
            + $"{observer.Probes[NoticingStorylet]:0.####} (perceptiveness "
            + $"{observer.StateDims["disposition.perceptiveness"]:0.##}).");

        // The behaviour must follow on the noticing beat: the oblivious husband must fall flat where the observer does
        // not. (The explain-away contract clause is C2's content assertion; this bar is the resolved outcome.)
        var obliviousNotice = FirstBeat(oblivious, NoticingStorylet);
        var observerNotice = FirstBeat(observer, NoticingStorylet);
        Assert.True(
            obliviousNotice is not null,
            $"the oblivious husband never played '{NoticingStorylet}' in {HusbandBeats} beats, so the bar cannot be "
            + "evaluated; extend HusbandBeats rather than weakening the bar.\n" + DescribeBeatsTable(oblivious, observer));
        Assert.True(
            observerNotice is not null,
            $"the observer husband never played '{NoticingStorylet}' in {HusbandBeats} beats, so the bar cannot be "
            + "evaluated; extend HusbandBeats rather than weakening the bar.\n" + DescribeBeatsTable(oblivious, observer));
        Assert.Equal("falls-flat", obliviousNotice!.OutcomeId);
        Assert.NotEqual("falls-flat", observerNotice!.OutcomeId);
    }

    private void WriteHusbandMeasurement(ProfileRun oblivious, ProfileRun observer)
    {
        _output.WriteLine(
            $"B2 HUSBAND NOTICING (seed {oblivious.Seed}, {HusbandBeats} beats each, '{NoticingStorylet}' pinned on the "
            + "first ordinary beat; only the husband's personality preset flipped; low-libido held for both):");
        foreach (var run in new[] { oblivious, observer })
        {
            _output.WriteLine(
                $"  {run.Profile.Label}: perceptiveness {run.StateDims["disposition.perceptiveness"]:0.##}, "
                + $"attentiveness {run.StateDims["disposition.attentiveness"]:0.##}, "
                + $"libido {run.StateDims["sex.libido"]:0.##}; "
                + $"husband.watchful propensity at the scene open {run.Probes[NoticingStorylet]:0.####}; "
                + $"husband.games {run.Probes[GamesStorylet]:0.####}");
            var notice = FirstBeat(run, NoticingStorylet);
            _output.WriteLine(notice is null
                ? $"    {NoticingStorylet}: not played"
                : $"    {NoticingStorylet}: beat {notice.StepIndex}, propensity {notice.Propensity:0.####}, "
                    + $"draw {notice.Draw:0.####}, branch {notice.OutcomeId}");
        }

        var obliviousNotice = FirstBeat(oblivious, NoticingStorylet);
        var observerNotice = FirstBeat(observer, NoticingStorylet);
        _output.WriteLine(
            "  BAR (F-003 / C2 acceptance): oblivious must fall flat and explain it away; observer must NOT be blind. "
            + $"Today the propensity is {oblivious.Probes[NoticingStorylet]:0.####} vs {observer.Probes[NoticingStorylet]:0.####} and the "
            + $"branch is {obliviousNotice?.OutcomeId ?? "none"} vs {observerNotice?.OutcomeId ?? "none"} — "
            + (oblivious.Probes[NoticingStorylet] == observer.Probes[NoticingStorylet]
                ? "IDENTICAL, because the check reads sex.libido only (the defect B2 exists to show)."
                : "different (the check reads the character)."));
    }

    private static BeatRecord? FirstBeat(ProfileRun run, string storyletId)
        => run.Beats.FirstOrDefault(beat => string.Equals(beat.StoryletId, storyletId, StringComparison.Ordinal));

    private static string DescribeHusbandDim(ProfileRun left, ProfileRun right, string dimension)
        => $"{left.Profile.Label}={left.StateDims[dimension]:0.##}, {right.Profile.Label}={right.StateDims[dimension]:0.##}";

    /// <summary>
    /// B3 — THE OTHER-MAN DIVERGENCE INSTRUMENT (CHARACTER-DRIVEN-OUTCOMES-PLAN §4 Phase B, step B3; C5's acceptance
    /// bar). Two other men on one seed, only Dean's personality preset flipped: <c>om.nice-guy</c> vs <c>om.dominant</c>,
    /// with <c>sexself.balanced</c> held for both so libido is identical.
    /// <para>
    /// This test MEASURES the channel and is green: it proves the input flip is real and that his own checks
    /// (<c>om.flirt</c>, <c>om.pursue</c>, <c>om.claim</c>) respond to his own character at the same state. The
    /// BEHAVIOURAL claim — the beats HE INITIATES are not the same sequence — is the quarantined test below: measured
    /// RED on the acceptance seed even though the propensities moved (the same draws landed the same branches, and
    /// selection does not read his dims).
    /// </para>
    /// <para>
    /// The gaps this cannot cover — origin has no storylet readers, entanglement has no dimension, his discretion and
    /// persistence are read by nothing he initiates — are the read-only audit (B4) and C5's work.
    /// </para>
    /// </summary>
    [Fact]
    public async Task OtherManDivergence_MeasuresHisChannel()
    {
        var nice = await RunAsync(
            NiceGuyOther,
            AcceptanceSeed,
            OtherManBeats,
            DeanAgent,
            probeStorylets: OtherManProbes,
            oneSuitor: true);
        var dominant = await RunAsync(
            DominantOther,
            AcceptanceSeed,
            OtherManBeats,
            DeanAgent,
            probeStorylets: OtherManProbes,
            oneSuitor: true);

        WriteOtherManMeasurement(nice, dominant);

        // The input flip is real, and the confound is held: assertiveness/selfRegard move, libido does not.
        Assert.True(
            dominant.StateDims["disposition.assertiveness"] - nice.StateDims["disposition.assertiveness"] >= 40m,
            "the two other-man profiles do not differ in assertiveness: "
            + $"{nice.StateDims["disposition.assertiveness"]:0.##} vs {dominant.StateDims["disposition.assertiveness"]:0.##}.");
        Assert.True(
            dominant.StateDims["disposition.selfRegard"] - nice.StateDims["disposition.selfRegard"] >= 20m,
            "the two other-man profiles do not differ in selfRegard: "
            + $"{nice.StateDims["disposition.selfRegard"]:0.##} vs {dominant.StateDims["disposition.selfRegard"]:0.##}.");
        Assert.Equal(nice.StateDims["sex.libido"], dominant.StateDims["sex.libido"]);

        // The mechanism: his OWN checks move with his OWN character at the same point in the night.
        foreach (var storylet in OtherManProbes)
        {
            Assert.True(
                Math.Abs(dominant.Probes[storylet] - nice.Probes[storylet]) >= 0.10m,
                $"'{storylet}' does not respond to the other man's character: {nice.Probes[storylet]:0.####} vs "
                + $"{dominant.Probes[storylet]:0.####}.");
        }
    }

    /// <summary>
    /// B3's BEHAVIOURAL acceptance (QUARANTINED — red by design until C5). The bar: two different other men must not
    /// initiate the same night.
    /// <para>
    /// Measured 2026-12-01, seed 20261118, pack drama-core@1.9.1: the two runs initiated the IDENTICAL sequence —
    /// <c>om.brag:falls-flat | om.flirt:lands | om.pursue:lands | om.proposition:falls-flat</c> at steps 5, 6, 7, 18 —
    /// even though the check propensities moved a lot (<c>om.flirt</c>/<c>om.pursue</c> 0.4818 → 0.2901,
    /// <c>om.claim</c> 0.60 → 0.925). Two reasons, both wiring: the same seeded draw landed the same branch on every
    /// check (a propensity gap only flips a branch when the draw falls inside it), and the beat SELECTION does not read
    /// his dims (the om.* interests are flat, and his preset declares no need it would change), so his character never
    /// changed WHICH beats he initiates. Remove the <c>Skip</c> when C5 gives his character storylet readers that move
    /// selection and outcomes, not only odds.
    /// </para>
    /// </summary>
    /// <summary>The Party's second other man (Sam) — E1's +1 subject.</summary>
    private const string SamAgent = "28d673b0-88ce-4932-a99e-65c5b4957412";

    /// <summary>E4 (2026-12-01): the SECOND other man's personality flip. Sam's definition allows om.nice-guy and
    /// om.charmer, so those two are the flip (a pin outside his declared presets is a GEN-007).</summary>
    private static readonly Profile CharmerOther = new("om.charmer", "sexself.balanced", "charmer other man (charmer + balanced)");

    /// <summary>
    /// E4 — THE +1 DIVERGENCE, second half: flipping the SECOND man's personality preset must change the beats HE
    /// initiates. This is the instrument B3's red points at: with two suitors the pair-level sequence can stay identical
    /// because the other man who acts changes, so the second man needs his own attribution.
    /// </summary>
    [Fact]
    public async Task SecondOtherManDivergence_HisOwnBeatsDiverge()
    {
        var nice = await RunAsync(
            NiceGuyOther,
            AcceptanceSeed,
            OtherManBeats,
            SamAgent,
            probeStorylets: OtherManProbes,
            oneSuitor: false);
        var charmer = await RunAsync(
            CharmerOther,
            AcceptanceSeed,
            OtherManBeats,
            SamAgent,
            probeStorylets: OtherManProbes,
            oneSuitor: false);

        var niceBeats = OtherInitiated(nice, SamAgent);
        var charmerBeats = OtherInitiated(charmer, SamAgent);
        Assert.True(
            niceBeats.Count > 0 || charmerBeats.Count > 0,
            "neither run had the second man initiate a beat in " + OtherManBeats + " beats; the +1 bar cannot be "
            + "evaluated on this seed.\n" + DescribeBeatsTable(nice, charmer));
        Assert.False(
            niceBeats.SequenceEqual(charmerBeats),
            "the second man initiated the IDENTICAL beat sequence across his own preset flip:\n  "
            + string.Join(" | ", niceBeats) + "\n  " + string.Join(" | ", charmerBeats));
    }

    /// <summary>
    /// E4's FIRST half (O-CD-11: the one-suitor fixture pack): the SAME seed and the SAME pinned profile on the ONE-suitor
    /// Party and on the shipped TWO-suitor Party. Adding a man must change the world - the beat sequence cannot be the
    /// same once a whole act family (the `other2` slots) exists on one side only.
    /// </summary>
    [Fact]
    public async Task E4_OneOtherManVsTwo_PlayDifferentNights()
    {
        var one = await RunAsync(Nymphomaniac, AcceptanceSeed, OtherManBeats, BeckyAgent, oneSuitor: true);
        var two = await RunAsync(Nymphomaniac, AcceptanceSeed, OtherManBeats, BeckyAgent, oneSuitor: false);

        var oneSequence = Sequence(one);
        var twoSequence = Sequence(two);
        Assert.True(oneSequence.Count > 0 && twoSequence.Count > 0, "a run played no beats");
        Assert.False(
            oneSequence.SequenceEqual(twoSequence),
            "one other man and two played the IDENTICAL night, so the +1 topology never reached the story:\n  "
            + string.Join(" | ", oneSequence) + "\n  " + string.Join(" | ", twoSequence));
    }

    /// <summary>The committed beat sequence of a run, in commit order.</summary>
    private static List<string> Sequence(ProfileRun run)
        => run.Beats.Select(beat => $"{beat.StepIndex}:{beat.StoryletId}:{beat.OutcomeId}").ToList();

    [Fact]
    public async Task OtherManDivergence_HisOwnBeatsDiverge()
    {
        var nice = await RunAsync(
            NiceGuyOther, AcceptanceSeed, OtherManBeats, DeanAgent,
            probeStorylets: OtherManProbes, oneSuitor: true);
        var dominant = await RunAsync(
            DominantOther, AcceptanceSeed, OtherManBeats, DeanAgent,
            probeStorylets: OtherManProbes, oneSuitor: true);

        var niceBeats = OtherInitiated(nice, DeanAgent);
        var dominantBeats = OtherInitiated(dominant, DeanAgent);
        Assert.True(
            niceBeats.Count > 0 && dominantBeats.Count > 0,
            "one of the runs initiated no other-man beat in " + OtherManBeats + " beats, so the bar cannot be "
            + "evaluated; extend OtherManBeats rather than weakening the bar.\n" + DescribeBeatsTable(nice, dominant));
        Assert.False(
            niceBeats.SequenceEqual(dominantBeats),
            "the two other men initiated the IDENTICAL beat sequence, so the character difference never reached the "
            + "story:\n  " + string.Join(" | ", niceBeats) + "\n  " + string.Join(" | ", dominantBeats));
    }

    /// <summary>
    /// The beats a run had the OTHER MAN initiate, in commit order: the pack's own initiator role decides, so this is
    /// the scenario's definition of "his" beats, not a tag list maintained by the test.
    /// </summary>
    private static List<string> OtherInitiated(ProfileRun run, string otherAgentId)
    {
        var initiators = new Dictionary<string, string?>(StringComparer.Ordinal);
        var beats = new List<string>();
        foreach (var beat in run.Beats)
        {
            if (!initiators.TryGetValue(beat.StoryletId, out var role))
            {
                role = LoadStorylet(beat.StoryletId).Payload.Initiator.Role;
                initiators[beat.StoryletId] = role;
            }

            // E1 (2026-12-01): the pinned man's own beats, not "some other man's" — a second suitor is present now.
            if (string.Equals(role, "other", StringComparison.Ordinal)
                && string.Equals(beat.InitiatorAgentId, otherAgentId, StringComparison.Ordinal))
            {
                beats.Add($"{beat.StepIndex}:{beat.StoryletId}:{beat.OutcomeId}");
            }
        }

        return beats;
    }

    private void WriteOtherManMeasurement(ProfileRun nice, ProfileRun dominant)
    {
        _output.WriteLine(
            $"B3 OTHER-MAN DIVERGENCE (seed {nice.Seed}, {OtherManBeats} beats each, only the other man's personality "
            + "preset flipped; balanced libido held for both):");
        foreach (var run in new[] { nice, dominant })
        {
            _output.WriteLine(
                $"  {run.Profile.Label}: assertiveness {run.StateDims["disposition.assertiveness"]:0.##}, "
                + $"conscience {run.StateDims["disposition.conscience"]:0.##}, "
                + $"discretion {run.StateDims["disposition.discretion"]:0.##}, "
                + $"impulseControl {run.StateDims["disposition.impulseControl"]:0.##}, "
                + $"selfRegard {run.StateDims["disposition.selfRegard"]:0.##}, "
                + $"pursuit {run.StateDims["drive.pursuit"]:0.##}, "
                + $"persistence {run.StateDims["drive.persistence"]:0.##}, "
                + $"libido {run.StateDims["sex.libido"]:0.##}");
            _output.WriteLine(
                "    his own checks at the scene open: "
                + string.Join(", ", OtherManProbes.Select(entryId => $"{entryId}={run.Probes[entryId]:0.####}")));
            var beats = OtherInitiated(run, DeanAgent);
            _output.WriteLine("    beats he initiates: " + (beats.Count == 0 ? "none" : string.Join(" | ", beats)));
        }

        var niceBeats = OtherInitiated(nice, DeanAgent);
        var dominantBeats = OtherInitiated(dominant, DeanAgent);
        _output.WriteLine(
            "  VERDICT: his initiated-beat sequence is "
            + (niceBeats.SequenceEqual(dominantBeats) ? "IDENTICAL (red)" : "different")
            + "; the mechanism responds on "
            + string.Join(", ", OtherManProbes.Select(entryId => $"{entryId} ({nice.Probes[entryId]:0.####}→{dominant.Probes[entryId]:0.####})")));
    }

    private void WriteRuns(ProfileRun nymphomaniac, ProfileRun asexual)
    {
        _output.WriteLine($"seed {nymphomaniac.Seed}");
        foreach (var profile in new[] { nymphomaniac, asexual })
        {
            _output.WriteLine($"  {profile.Profile.Label}: {profile.DescribeBeats()}");
            _output.WriteLine(
                "    key propensities: "
                + string.Join(", ", profile.KeyPropensities.Select(pair => $"{pair.Key}={pair.Value:0.####}")));
            _output.WriteLine("    wife state: " + profile.WifeProfileValues);
        }
    }

    /// <summary>Writes one dose–response measurement line per rung: the distance and the changed beats in the window.</summary>
    private void WriteBaseline(
        string window,
        ProfileRun baseline,
        ProfileRun middle,
        ProfileRun far,
        decimal distanceMiddle,
        decimal distanceFar,
        decimal endMiddle,
        decimal endFar,
        int changedMiddle,
        int changedFar,
        IReadOnlyList<int> indices)
    {
        _output.WriteLine(
            $"B1 {window} (seed {baseline.Seed}, {indices.Count} compared beat(s), beats "
            + string.Join(",", indices.Select(index => index + 1)) + "):");
        WriteRung(baseline, baseline, 0m, 0m, indices);
        WriteRung(middle, baseline, distanceMiddle, endMiddle, indices);
        WriteRung(far, baseline, distanceFar, endFar, indices);
        _output.WriteLine(
            $"  VERDICT: changed beats {(changedMiddle <= changedFar ? "monotone" : "INVERTED")} "
            + $"({changedMiddle} then {changedFar}, {indices.Count} compared); end-state distance "
            + $"{(endMiddle <= endFar ? "monotone" : "INVERTED")} ({endMiddle:0.##} then {endFar:0.##}).");
        _output.WriteLine("  beats: " + DescribeBeatsTable(baseline, middle, far));
    }

    private void WriteRung(
        ProfileRun run, ProfileRun baseline, decimal distance, decimal endDistance, IReadOnlyList<int> indices)
    {
        _output.WriteLine(
            $"  {run.Profile.Label}: stat distance {distance:0.##}; end-state distance {endDistance:0.##}; "
            + $"changed {DivergentBeats(baseline, run, indices)}/{indices.Count}; beats {run.DescribeBeats()}");
    }

    private static void AssertKeyDirections(ProfileRun nymphomaniac, ProfileRun asexual)
    {
        // The uninhibited/high-libido wife is likelier to close the distance, to seek his attention and to voice the
        // desire; her low conscience also makes concealment likelier (lying-to-husband is predicted by a loose
        // conscience, and the derived term is 1 - q).
        Assert.True(
            nymphomaniac.KeyPropensities["wife.keep-distance"] > asexual.KeyPropensities["wife.keep-distance"],
            "keep-distance must be likelier for the nymphomaniac: " + DescribeKeyPair(nymphomaniac, asexual, "wife.keep-distance"));
        Assert.True(
            nymphomaniac.KeyPropensities["wife.seek-attention"] > asexual.KeyPropensities["wife.seek-attention"],
            "seek-attention must be likelier for the nymphomaniac: " + DescribeKeyPair(nymphomaniac, asexual, "wife.seek-attention"));
        Assert.True(
            nymphomaniac.KeyPropensities["wife.confess"] > asexual.KeyPropensities["wife.confess"],
            "confess must be likelier for the nymphomaniac: " + DescribeKeyPair(nymphomaniac, asexual, "wife.confess"));
        Assert.True(
            nymphomaniac.KeyPropensities["wife.conceal"] > asexual.KeyPropensities["wife.conceal"],
            "conceal must be likelier for the low-conscience nymphomaniac: " + DescribeKeyPair(nymphomaniac, asexual, "wife.conceal"));
    }

    /// <summary>
    /// One full deterministic run of the real pack for one pinned profile. <paramref name="pinAgentId"/> is the agent
    /// whose two preset refs are pinned (the wife for the B1 tests, the husband for B2); every other agent keeps its
    /// seeded draft, so the two runs differ in that agent's character and in nothing else.
    /// <paramref name="pinnedFirstBeat"/> forces the FIRST ordinary beat through the operator's steer pick (the
    /// orchestrator's <c>PickedStoryletId</c> path), so two runs can face the SAME beat at the SAME state; the beat's
    /// own check is still the engine's real decision. Null means every beat is selected by the engine.
    /// </summary>
    private async Task<ProfileRun> RunAsync(
        Profile profile,
        long seed,
        int beats = OrdinaryBeats,
        string pinAgentId = BeckyAgent,
        string? pinnedFirstBeat = null,
        IReadOnlyList<string>? probeStorylets = null,
        bool oneSuitor = false)
    {
        await using var db = await DramaTestDb.CreateAsync();
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        var seeder = new DramaContentSeeder(
            db.Catalog, db.PackState, db.PersistenceOptions, NullLogger<DramaContentSeeder>.Instance);
        await seeder.SeedAsync(packDirectory);
        // E1 (2026-12-01): these instruments were measured on the ONE-suitor topology; keep it so their baselines
        // stay comparable (the two-suitor comparison is E4's).
        await RealPackMeasurementSession.RetireArcRecognizersAsync(db);

        var scenario = new Scenario
        {
            Id = ScenarioId,
            Characters =
            [
                new Character { Id = BeckyAgent, Name = "Becky" },
                new Character { Id = DeanAgent, Name = "Dean" },
                new Character { Id = KenAgent, Name = "Ken", IsPersona = true },
                // E1 (2026-12-01): the Party's second other man (a proper scenario character). Omitted in the
                // ONE-suitor topology, so the settings and the resolved setup agree.
                .. (oneSuitor ? Array.Empty<Character>() : new[] { new Character { Id = "28d673b0-88ce-4932-a99e-65c5b4957412", Name = "Sam" } }),
            ],
        };

        // D-134 / operator ruling B: the pack setup authors no locations; the places come from the scenario's linked
        // Asset Manager tree, exactly as the app projects them at session creation. Without the projection the
        // prologue's opening place does not exist (DRAMA-CFG-002) — the shape ~35 content tests still have to migrate.
        DramaPartyAssets.Link(scenario);
        // O-CD-11 (2026-12-01): the topology is a first-class fixture, not a json seam - the setup is built from
        // the pack's own object (places added, Sam removed when oneSuitor) and serialized by the engine's codec.
        var projectedSetupJson = await PartySetupFixture.SetupJsonAsync(db, ScenarioId, oneSuitor);
        await PartySetupFixture.SeedPlacesAsync(db, ScenarioId, oneSuitor);
        if (oneSuitor)
        {
            Assert.DoesNotContain(SamAgent, projectedSetupJson);
            Assert.DoesNotContain(SamAgent, GenesisProposalForCast(oneSuitor));
        }
        if (oneSuitor)
        {
            Assert.DoesNotContain(SamAgent, projectedSetupJson);
            Assert.DoesNotContain(SamAgent, GenesisProposalForCast(oneSuitor));
        }
        // E4 (2026-12-01): this harness measures the ONE-suitor topology; the two-suitor comparison is E4's own test.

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
            GenesisMode.Review,
            autoPlay: false);

        var sessions = new SessionService(db.PersistenceOptions, NullLogger<SessionService>.Instance);
        var created = await DramaSessionCreation.CreateAsync(
            sessions, db.Sessions, ScenarioId, "The Party", KenAgent, "Ken", settings, seed,
            resolvedSetupJson: projectedSetupJson);
        if (oneSuitor)
        {
            var storedSession = await db.Sessions.GetSessionAsync(created.SessionId, CancellationToken.None);
            Assert.NotNull(storedSession);
            Assert.DoesNotContain(SamAgent, storedSession!.ResolvedSetupJson);
        }

        var harness = FirstRunFixture.BuildService(
            db,
            genesisProposal: GenesisProposalForCast(oneSuitor),
            extractionScript: FirstRunFixture.PrologueThenOrdinaryExtraction);

        // The presets are chosen by genesis weight; pin this run's profile after the draft exists, then accept it.
        await harness.Service.CreateGenesisDraftAsync(created.SessionId);
        var draft = await harness.Service.GetGenesisDraftAsync(created.SessionId);
        Assert.NotNull(draft);
        if (oneSuitor)
        {
            Assert.DoesNotContain(draft!.Agents, agent => string.Equals(agent.AgentId, SamAgent, StringComparison.Ordinal));
        }

        // Changing the preset selection re-derives the agent's preset-drawn stats before validation. That is the
        // operator's first save (the reviewer's preset dropdowns), and it overwrites the old profile's values.
        await harness.Service.EditGenesisDraftAsync(created.SessionId, SetPresetRefs(draft!, pinAgentId, profile));

        // The profile comparison wants exact midpoints, so the second save is a deliberate operator stat edit on the
        // newly selected pools: the refs are unchanged, so those values are kept rather than re-derived again.
        var rederived = await harness.Service.GetGenesisDraftAsync(created.SessionId);
        Assert.NotNull(rederived);
        await harness.Service.EditGenesisDraftAsync(created.SessionId, PinProfile(rederived!, pinAgentId, profile));
        await harness.Service.AcceptGenesisAsync(created.SessionId);

        // The ACCEPTED starting state is the dose the instrument measures: every dimension the pinned agent actually
        // starts with (including the affect seeds genesis re-derives from them), not the preset's authored ranges.
        var accepted = await harness.Service.GetGenesisDraftAsync(created.SessionId);
        Assert.NotNull(accepted);
        var pinnedSeed = accepted!.Agents.Single(agent => agent.AgentId == pinAgentId);

        var prologue = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(created.SessionId));
        Assert.True(prologue.Status != DramaStepStatus.Failed, prologue.FailureCode + ": " + prologue.FailureMessage);

        // The mechanism witness for the profile-flip instruments: the named checks over the state at the SAME point in
        // the night. The draw and the stream indices never feed a propensity, so this compares the two characters'
        // decisions before any selection or prose can confound it.
        var startHead = await harness.Replayer.ReplayToAsync(created.SessionId, prologue.StepIndex);
        if (oneSuitor)
        {
            Assert.DoesNotContain(SamAgent, startHead.State.Agents.Keys);
        }

        var probes = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        if (probeStorylets is not null)
        {
            foreach (var entryId in probeStorylets)
            {
                probes[entryId] = MeasureCheck(startHead.State, entryId);
            }
        }

        var recorded = new List<BeatRecord>(beats);
        for (var index = 0; index < beats; index++)
        {
            var request = index == 0 && pinnedFirstBeat is not null
                ? new DramaStepRequest(
                    created.SessionId,
                    new SortedDictionary<string, string>(StringComparer.Ordinal),
                    pinnedFirstBeat)
                : DramaStepRequest.Continue(created.SessionId);
            var step = await harness.Orchestrator.PlayStepAsync(request);
            Assert.True(
                step.Status != DramaStepStatus.Failed,
                $"beat {index + 1}: {step.FailureCode}: {step.FailureMessage}");
            recorded.Add(await ReadBeatAsync(db, created.SessionId, step.StepIndex));
            if (oneSuitor && index == 0)
            {
                var afterArrival = await harness.Replayer.ReplayToAsync(created.SessionId, step.StepIndex);
                Assert.DoesNotContain(SamAgent, afterArrival.State.Agents.Keys);
            }
        }

        var record = await db.Sessions.GetSessionAsync(created.SessionId, CancellationToken.None);
        Assert.NotNull(record);
        if (oneSuitor)
        {
            var finalHead = await harness.Replayer.ReplayToAsync(created.SessionId, record!.HeadStepIndex);
            Assert.DoesNotContain(SamAgent, finalHead.State.Agents.Keys);
        }

        var head = await harness.Replayer.ReplayToAsync(created.SessionId, record!.HeadStepIndex);
        var propensities = MeasureKeyPropensities(head.State);
        var wife = head.State.Agents[BeckyAgent];

        // The state the night ENDED in, for every principal and every dimension: the graded half of the dose–response.
        // The changed-beat count saturates as soon as two runs start playing different beats (every later beat differs),
        // so it can only answer "did the night differ", never "how much". This can: the further the character moved, the
        // further apart the two nights' people should have ended up.
        var headDims = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var agent in head.State.Agents.Values)
        {
            foreach (var pair in agent.Dims)
            {
                headDims[agent.AgentId + "|" + pair.Key] = pair.Value;
            }
        }

        return new ProfileRun(
            profile,
            seed,
            recorded,
            propensities,
            profile.Personality,
            profile.SexualSelf,
            $"impulseControl={wife.Dims["disposition.impulseControl"]:0.##}, "
            + $"selfRegard={wife.Dims["disposition.selfRegard"]:0.##}, "
            + $"tension={wife.Dims["affect.tension"]:0.##}, "
            + $"libido={wife.Dims["sex.libido"]:0.##}, "
            + $"conscience={wife.Dims["disposition.conscience"]:0.##}",
            new SortedDictionary<string, decimal>(pinnedSeed.Dimensions, StringComparer.Ordinal),
            headDims,
            probes);
    }

    private static string GenesisProposalForCast(bool oneSuitor)
    {
        if (!oneSuitor)
        {
            return PackSeedingTests.RealGenesisProposal;
        }

        var proposal = JsonNode.Parse(PackSeedingTests.RealGenesisProposal)?.AsObject()
            ?? throw new InvalidOperationException("The shared genesis proposal is not a JSON object.");
        var origins = proposal["origins"]?.AsArray()
            ?? throw new InvalidOperationException("The shared genesis proposal has no origin array.");
        for (var index = origins.Count - 1; index >= 0; index--)
        {
            var origin = origins[index]?.AsObject();
            if (origin is not null
                && (string.Equals((string?)origin["a"], SamAgent, StringComparison.Ordinal)
                    || string.Equals((string?)origin["b"], SamAgent, StringComparison.Ordinal)))
            {
                origins.RemoveAt(index);
            }
        }

        return proposal.ToJsonString();
    }

    /// <summary>Pins only the selected agent's preset selection, the way the reviewer's preset dropdowns do.</summary>
    private static GenesisSeed SetPresetRefs(GenesisSeed seed, string agentId, Profile profile)
        => seed with
        {
            Agents = seed.Agents
                .Select(agent => agent.AgentId != agentId
                    ? agent
                    : agent with { PresetRefs = new GenesisPresetRefs(profile.Personality, profile.SexualSelf, null) })
                .ToList(),
        };

    /// <summary>
    /// Pins the selected agent's two preset refs and sets every dimension those presets declare to the midpoint of its
    /// pack range. Everything the presets do not declare keeps the drafted, seeded value.
    /// </summary>
    private static GenesisSeed PinProfile(GenesisSeed seed, string agentId, Profile profile)
    {
        var personality = LoadPreset(profile.Personality);
        var sexualSelf = LoadPreset(profile.SexualSelf);
        var ranges = new SortedDictionary<string, (decimal Min, decimal Max, string Owner)>(StringComparer.Ordinal);
        foreach (var range in personality.Ranges)
        {
            ranges[range.Path] = (range.Min, range.Max, profile.Personality);
        }

        foreach (var range in sexualSelf.Ranges)
        {
            ranges[range.Path] = (range.Min, range.Max, profile.SexualSelf);
        }

        var agents = seed.Agents
            .Select(agent =>
            {
                if (agent.AgentId != agentId)
                {
                    return agent;
                }

                var dimensions = new SortedDictionary<string, decimal>(agent.Dimensions, StringComparer.Ordinal);
                foreach (var pair in ranges)
                {
                    dimensions[pair.Key] = (pair.Value.Min + pair.Value.Max) / 2m;
                }

                return agent with
                {
                    PresetRefs = new GenesisPresetRefs(profile.Personality, profile.SexualSelf, null),
                    Dimensions = dimensions,
                };
            })
            .ToList();

        var provenance = new SortedDictionary<string, GenesisProvenance>(seed.Provenance, StringComparer.Ordinal);
        foreach (var pair in ranges)
        {
            provenance["agent." + agentId + ".dimensions." + pair.Key] =
                new GenesisProvenance(GenesisSource.Preset, pair.Value.Owner, null, null);
        }

        return seed with { Agents = agents, Provenance = provenance };
    }

    private static CharacterPreset LoadPreset(string presetId)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "CharacterPreset", presetId + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<CharacterPreset>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }

    private static async Task<BeatRecord> ReadBeatAsync(DramaTestDb db, string sessionId, int stepIndex)
    {
        var journal = await db.Journal.LoadStepsAsync(sessionId);
        var record = journal.Last(candidate => candidate.StepIndex == stepIndex && candidate.Status == DramaStepStatus.Committed);
        var plan = JsonSerializer.Deserialize<StepPlan>(record.PlanJson!, DramaJson.Options);
        Assert.NotNull(plan);
        var check = plan!.Checks.Count == 0
            ? null
            : plan.Checks[0];
        string? actKind = null;
        if (plan.Brief is { Situation: not null } brief)
        {
            actKind = brief.ActKind;
        }

        // E1 (2026-12-01): with two suitors, "the other man initiated it" is not enough — the instrument must know WHICH
        // man the initiator role bound to, or Sam's beats would be compared across a Dean preset flip.
        var initiatorRole = LoadStorylet(plan.StoryletId).Payload.Initiator.Role;
        string? initiatorAgentId = initiatorRole is not null
            && plan.RoleBindings.TryGetValue(initiatorRole, out var boundInitiator)
                ? boundInitiator
                : null;

        return new BeatRecord(
            stepIndex,
            plan.StoryletId,
            check?.CheckId,
            check?.Class,
            check?.OutcomeId,
            check?.Propensity.Raw,
            check?.Draw,
            plan.Brief?.SceneNumber,
            plan.Brief?.BeatNumber,
            actKind,
            initiatorAgentId);
    }

    /// <summary>
    /// Evaluates the real check CEL of each key beat over the state at the head of the ordinary run. The draw and the
    /// stream indices are irrelevant to a propensity: only the state and the bindings feed it.
    /// </summary>
    private static SortedDictionary<string, decimal> MeasureKeyPropensities(DramaState state)
    {
        var values = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var entryId in KeyBeats)
        {
            values[entryId] = MeasureCheck(state, entryId);
        }

        return values;
    }

    /// <summary>
    /// The real check CEL of one storylet, evaluated over a state with the scenario's three principals bound. It is the
    /// propensity the engine itself would resolve — the same input the draw uses — with no selection, prose or draw
    /// involved, so two runs can be compared at the same moment of the night.
    /// </summary>
    private static decimal MeasureCheck(DramaState state, string entryId)
    {
        var view = DramaFixtures.View(state);
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["wife"] = BeckyAgent,
            ["other"] = DeanAgent,
            ["husband"] = KenAgent,
        };
        var storylet = LoadStorylet(entryId);
        return Assert.Single(CheckResolver.Resolve(new CheckRequest(storylet, bindings, view, 1m, 0, 0, 0)).Checks)
            .Propensity.Raw;
    }

    private static StoryletEntry LoadStorylet(string entryId)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", entryId + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return new StoryletEntry(entry.EntryId, 10, Assert.IsType<Storylet>(payload));
    }

    private static int? FirstDivergence(ProfileRun left, ProfileRun right)
    {
        for (var index = 0; index < Math.Min(left.Beats.Count, right.Beats.Count); index++)
        {
            if (!SameBeat(left.Beats[index], right.Beats[index]))
            {
                return index + 1;
            }
        }

        return null;
    }

    /// <summary>
    /// Two beats are the same EVENT when the storylet, the resolved check's class and its outcome all agree. The draw
    /// and the propensity are not part of the event: a different propensity that lands the same branch is the same
    /// beat, and counting it as divergence would inflate the measure.
    /// </summary>
    private static bool SameBeat(BeatRecord left, BeatRecord right)
        => string.Equals(left.StoryletId, right.StoryletId, StringComparison.Ordinal)
            && left.Class == right.Class
            && string.Equals(left.OutcomeId, right.OutcomeId, StringComparison.Ordinal);

    /// <summary>The number of compared beats whose EVENT differs between the two runs.</summary>
    private static int DivergentBeats(ProfileRun left, ProfileRun right, IReadOnlyList<int> indices)
        => indices.Count(index => !SameBeat(left.Beats[index], right.Beats[index]));

    /// <summary>
    /// The L1 distance between the two runs' ACCEPTED starting dimension vectors — the one input the dose–response claim
    /// is about. Measured, never assumed: the profiles are shipped presets, and two presets can be far apart in a
    /// direction the person does not care about.
    /// </summary>
    private static decimal StatDistance(ProfileRun left, ProfileRun right)
    {
        Assert.Equal(left.StateDims.Count, right.StateDims.Count);
        var total = 0m;
        foreach (var pair in left.StateDims)
        {
            Assert.True(
                right.StateDims.TryGetValue(pair.Key, out var other),
                $"dimension '{pair.Key}' is missing from '{right.Profile.Label}', so the runs are not comparable.");
            total += Math.Abs(pair.Value - other);
        }

        return total;
    }

    /// <summary>
    /// The L1 distance between the two runs' END states, over every principal and every dimension. Unlike the changed-beat
    /// count (which is 1 per beat however differently the beat played), this is graded: a bigger character shift should
    /// leave the two nights' people further apart. It is the outcome-side half of the dose–response measure.
    /// </summary>
    private static decimal EndStateDistance(ProfileRun left, ProfileRun right)
    {
        Assert.Equal(left.HeadDims.Count, right.HeadDims.Count);
        var total = 0m;
        foreach (var pair in left.HeadDims)
        {
            Assert.True(
                right.HeadDims.TryGetValue(pair.Key, out var other),
                $"state value '{pair.Key}' is missing from '{right.Profile.Label}', so the runs are not comparable.");
            total += Math.Abs(pair.Value - other);
        }

        return total;
    }

    /// <summary>
    /// The beats that are MID-SCENE in ALL runs at once: every run's plan reports an OPEN encounter (<c>SceneNumber</c>
    /// above zero) and a position past that encounter's opening beat. It does NOT require the two runs' scene NUMBERS to
    /// be equal: the number is the pair's own open count (a per-run identity), so the third encounter of one profile and
    /// the first of another are not the same object. What the funnels read is the pair's <c>BeatsInScene</c>, and
    /// "inside an encounter, past its opening" is exactly that state; the in-scene depth is deliberately NOT matched —
    /// the profiles reach different depths at the same night beat, which is itself the character difference.
    /// </summary>
    private static IReadOnlyList<int> MidSceneWindow(params ProfileRun[] runs)
    {
        var count = runs.Min(run => run.Beats.Count);
        var indices = new List<int>();
        for (var index = 0; index < count; index++)
        {
            if (runs.All(run => run.Beats[index].SceneNumber > 0
                && run.Beats[index].BeatNumber >= MidSceneFirstBeat))
            {
                indices.Add(index);
            }
        }

        return indices;
    }

    private static string DescribeDivergence(ProfileRun left, ProfileRun right, int beat)
    {
        var a = left.Beats[beat - 1];
        var b = right.Beats[beat - 1];
        if (!string.Equals(a.StoryletId, b.StoryletId, StringComparison.Ordinal))
        {
            return $"different beat: {a.StoryletId} vs {b.StoryletId}";
        }

        var propensity = a.Propensity is null ? string.Empty : $", propensity {a.Propensity:0.####} vs {b.Propensity:0.####}";
        return $"same beat {a.StoryletId} ({a.Class}), branch {a.OutcomeId} vs {b.OutcomeId}"
            + $" (draw {a.Draw:0.####}{propensity})";
    }

    private static string DescribeKeyPair(ProfileRun left, ProfileRun right, string beat)
        => $"{left.Profile.Label}={left.KeyPropensities[beat]:0.####}, {right.Profile.Label}={right.KeyPropensities[beat]:0.####}";

    private static string DescribeBeatsTable(params ProfileRun[] runs)
    {
        var count = runs.Max(run => run.Beats.Count);
        var lines = new List<string>();
        for (var index = 0; index < count; index++)
        {
            var cells = runs.Select(run => index < run.Beats.Count ? run.Beats[index].Describe() : "-");
            lines.Add($"    {index + 1,2}: " + string.Join("  |  ", cells));
        }

        return string.Join("\n", lines);
    }

    private static string DescribeBeatPositions(params ProfileRun[] runs)
    {
        var count = runs.Max(run => run.Beats.Count);
        var lines = new List<string>();
        for (var index = 0; index < count; index++)
        {
            var cells = runs.Select(run =>
            {
                if (index >= run.Beats.Count)
                {
                    return "-";
                }

                var beat = run.Beats[index];
                return beat.SceneNumber is null
                    ? "no brief"
                    : $"scene {beat.SceneNumber} beat {beat.BeatNumber} ({beat.ActKind})";
            });
            lines.Add($"    {index + 1,2}: " + string.Join("  |  ", cells));
        }

        return string.Join("\n", lines);
    }

    private sealed record Profile(string Personality, string SexualSelf, string Label);

    private sealed record BeatRecord(
        int StepIndex,
        string StoryletId,
        string? CheckId,
        OutcomeClass? Class,
        string? OutcomeId,
        decimal? Propensity,
        decimal? Draw,
        int? SceneNumber,
        int? BeatNumber,
        string? ActKind,
        string? InitiatorAgentId = null)
    {
        public string Describe()
            => (OutcomeId is null ? StoryletId : $"{StoryletId}:{OutcomeId}")
                + (SceneNumber is null ? string.Empty : $"@s{SceneNumber}b{BeatNumber}")
                + (InitiatorAgentId is null ? string.Empty : $"[{InitiatorAgentId}]");
    }

    private sealed record ProfileRun(
        Profile Profile,
        long Seed,
        IReadOnlyList<BeatRecord> Beats,
        SortedDictionary<string, decimal> KeyPropensities,
        string Personality,
        string SexualSelf,
        string WifeProfileValues,
        SortedDictionary<string, decimal> StateDims,
        SortedDictionary<string, decimal> HeadDims,
        SortedDictionary<string, decimal> Probes)
    {
        public string DescribeBeats()
            => string.Join(
                " | ",
                Beats.Select(beat => beat.OutcomeId is null ? beat.StoryletId : $"{beat.StoryletId}:{beat.OutcomeId}"));
    }
}
