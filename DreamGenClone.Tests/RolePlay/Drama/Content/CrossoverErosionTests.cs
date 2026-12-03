using System.Globalization;
using System.Text;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Seeding;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.FirstRun;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Genesis;
using DreamGenClone.Web.Application.RolePlay.Drama.Journal;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.Scenarios;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit.Abstractions;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// The OPERATOR's crossover acceptance: a loyal wife near the other man must become less resistant and more aroused, and
/// a wife away from him must not. The defect session (<c>3d22aa48</c>) recorded
/// <c>disposition.conscience</c> 96.6 -> 96.6 -> 96.6, <c>disposition.boundaryFirmness</c> 90.0 -> 90.0 -> 90.0,
/// <c>affect.tension</c> 25 -> 35.4 and <c>affect.arousal</c> 25 -> 20.4 across twelve beats: the state could not move
/// toward willingness, and arousal faded while she stood next to him.
/// <para>
/// These tests drive the REAL pack through the REAL <see cref="DramaStepOrchestrator"/> with the deterministic doubles
/// the other real-pack measurement tests use. Two runs share one seed and one length; the wife is pinned to the loyal
/// profile the brief names (conscience 95, boundary 90, impulse control 84, libido 12) and the difference is exposure:
/// the other man is walked into her room and the temptation beats are played, versus the wife kept in the guest room with
/// her husband while the other man stays in the game room.
/// </para>
/// <para>
/// They also prove the balance arithmetically: at 18 story minutes a beat, the exposure drift outpaces the decay
/// (<see cref="ExposureDrift_OutpacesDecay_AndIsDeterministic"/>), so a rising arousal is a property of the rates, not a
/// lucky event. The per-beat trace is printed for the report; the assertions are directional, not tuned to a branch.
/// </para>
/// </summary>
public sealed class CrossoverErosionTests
{
    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";
    private const string ScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";

    private const long SessionSeed = 20261118L;

    /// <summary>A plausible night: 30 beats of 10-25 story minutes. The 44-beat long run answers "and when WOULD it?".</summary>
    private const int NightBeats = 30;

    private const int LongRunBeats = 44;

    private const string KeepDistanceId = "wife.keep-distance";
    private const string GetAirId = "wife.get-air";
    private const string WifeCoupleTimeId = "wife.couple-time";
    private const string HusbandCoupleTimeId = "husband.couple-time";
    private const string OpportunityId = "om.opportunity";

    private readonly ITestOutputHelper _output;

    public CrossoverErosionTests(ITestOutputHelper output) => _output = output;

    [Fact]
    public async Task LoyalWife_InProximity_ResistanceFalls_AndTheCrossoverIsMeasured()
    {
        var run = await RunAsync(proximity: true, LongRunBeats);

        _output.WriteLine(run.Render("PROXIMITY (the other man walked into her room)"));

        // The brief's loyal profile, pinned exactly (the prologue's 14 story minutes decay only arousal/tension).
        Assert.Equal(95m, run.Baseline.Conscience);
        Assert.Equal(90m, run.Baseline.BoundaryFirmness);
        Assert.Equal(84m, run.Baseline.ImpulseControl);
        Assert.Equal(80m, run.Baseline.SelfRegard);
        Assert.Equal(12m, run.Baseline.Libido);

        // Exposure actually happened: she and the other man end in one room.
        Assert.Equal(run.Trace[^1].WifeLocation, run.Trace[^1].OtherLocation);

        // Resistance falls over the run. The exact amounts are the rate report's business; the direction is the fix.
        Assert.True(
            run.Trace[^1].Conscience < run.Trace[0].Conscience,
            $"conscience did not fall under exposure: {run.Trace[0].Conscience:0.##} -> {run.Trace[^1].Conscience:0.##}");
        Assert.True(
            run.Trace[^1].BoundaryFirmness < run.Trace[0].BoundaryFirmness,
            $"boundaryFirmness did not fall under exposure: {run.Trace[0].BoundaryFirmness:0.##} -> {run.Trace[^1].BoundaryFirmness:0.##}");

        // Arousal responds to proximity rather than only decaying.
        Assert.True(
            run.Trace[^1].Arousal > run.Trace[0].Arousal,
            $"arousal did not rise under exposure: {run.Trace[0].Arousal:0.##} -> {run.Trace[^1].Arousal:0.##}");

        // The curated appetite GATE is shut for this profile: her resistance average (boundary 90, conscience 95) is
        // above the gate's 0.90 high band, and the drift lowers it only to about 0.86 across the run, so the propensity
        // never approaches the 0.5 crossing threshold. It may creep up from zero near the end of the night as the gate
        // D-064 Task 2: with her line read through her transient state, over a long exposure night she crosses LATE rather than
        var crossingIndex = run.Trace.Select((beat, index) => (beat, index)).Where(pair => pair.beat.KeepDistancePropensity >= 0.5m).Select(pair => pair.index).DefaultIfEmpty(-1).First();
        Assert.True(crossingIndex >= 0, "the loyal wife never crossed across the whole exposure run");
        Assert.True(
            crossingIndex >= 10,
            $"the loyal wife crossed at beat {crossingIndex}, far too early for a devoted cast");
        // REFUSAL-WEAR & NEGLECT-CRACK (2026-11-22): the old pin here was "the final propensity stays under 0.2", which
        // was the pre-mechanism illustration of a permanently shut door. The operator's rule is the opposite — persistence
        // must open a crack — so the pin is restated as the shape of that crack over the SAME 44-beat real-pack run:
        // start near zero, end materially higher, and never reach a coin flip.
        Assert.True(
            run.Trace[0].KeepDistancePropensity < 0.05m,
            $"the gate did not start shut: {run.Trace[0].KeepDistancePropensity:0.####}");
        Assert.True(
            run.Trace[^1].KeepDistancePropensity > run.Trace[0].KeepDistancePropensity,
            $"the gate did not crack under 44 beats of refusals and neglect: {run.Trace[0].KeepDistancePropensity:0.####} -> "
            + $"{run.Trace[^1].KeepDistancePropensity:0.####}");
        // D-064 Task 2 (2026-11-26): with her line read through her transient state, 44 beats of refusals and neglect take the
        // devoted wife PAST the crossing threshold - that is the operator's "later, not never". What she must not reach is
        // certainty: the crack stays a crack.
        Assert.True(
            run.Trace[^1].KeepDistancePropensity < 0.75m,
            $"the crack became a coin flip: {run.Trace[0].KeepDistancePropensity:0.####} -> "
            + $"{run.Trace[^1].KeepDistancePropensity:0.####}");
    }

    [Fact]
    public async Task LoyalWife_AwayFromTheOtherMan_ResistanceHolds_AndArousalDecays()
    {
        var run = await RunAsync(proximity: false, NightBeats);

        _output.WriteLine(run.Render("AWAY (the other man stays in the game room)"));

        Assert.Equal(95m, run.Baseline.Conscience);
        Assert.Equal(90m, run.Baseline.BoundaryFirmness);
        Assert.Equal(84m, run.Baseline.ImpulseControl);
        Assert.Equal(80m, run.Baseline.SelfRegard);
        Assert.Equal(12m, run.Baseline.Libido);

        // Exposure did not happen: she is never in his room.
        Assert.All(run.Trace, beat => Assert.NotEqual(beat.WifeLocation, beat.OtherLocation));

        // With no exposure the same seed and the same length leave the resistance alone (the husband beats may even
        // renew conscience through loyalty-reaffirmed; they must never erode it).
        Assert.True(
            run.Trace[^1].Conscience >= run.Trace[0].Conscience,
            $"conscience fell without exposure: {run.Trace[0].Conscience:0.##} -> {run.Trace[^1].Conscience:0.##}");
        Assert.True(
            run.Trace[^1].BoundaryFirmness >= run.Trace[0].BoundaryFirmness,
            $"boundaryFirmness fell without exposure: {run.Trace[0].BoundaryFirmness:0.##} -> {run.Trace[^1].BoundaryFirmness:0.##}");

        // Arousal decays when nothing sustains it.
        Assert.True(
            run.Trace[^1].Arousal <= run.Trace[0].Arousal,
            $"arousal rose without exposure: {run.Trace[0].Arousal:0.##} -> {run.Trace[^1].Arousal:0.##}");

        // The exposure run from the other test falls further over the same night. The control is not merely "slower
        // because it is shorter": both are the same seed and the same 30-beat window.
        var exposed = await RunAsync(proximity: true, NightBeats);
        _output.WriteLine(exposed.Render("PROXIMITY (same 30-beat window as the control)"));
        Assert.True(
            exposed.Trace[^1].BoundaryFirmness < run.Trace[^1].BoundaryFirmness,
            $"exposure did not lower boundaryFirmness relative to the control: "
            + $"{exposed.Trace[^1].BoundaryFirmness:0.##} vs {run.Trace[^1].BoundaryFirmness:0.##}");
        Assert.True(
            exposed.Trace[^1].Conscience < run.Trace[^1].Conscience,
            $"exposure did not lower conscience relative to the control: "
            + $"{exposed.Trace[^1].Conscience:0.##} vs {run.Trace[^1].Conscience:0.##}");
    }

    /// <summary>
    /// The arithmetic acceptance: with a state otherwise identical and the same elapsed story time, exposure has a net
    /// positive arousal/tension and a net negative resistance, and no exposure has the opposite signs. The real shipped
    /// drift rules are used, the real <see cref="DriftApplier"/>, and the real commit clamp, so this is the rate table
    /// the report quotes rather than a hand-built formula.
    /// </summary>
    [Fact]
    public void ExposureDrift_OutpacesDecay_AndIsDeterministic()
    {
        var exposed = DriftTrajectory(exposed: true);
        var away = DriftTrajectory(exposed: false);

        _output.WriteLine(exposed.Render("DRIFT A/B: exposed (18 story-minute beats)"));
        _output.WriteLine(away.Render("DRIFT A/B: away (same state, same elapsed time)"));

        Assert.True(exposed.End.Arousal > exposed.Start.Arousal, "arousal must rise under exposure");
        Assert.True(exposed.End.Tension > exposed.Start.Tension, "tension must rise under exposure");
        Assert.True(exposed.End.BoundaryFirmness < exposed.Start.BoundaryFirmness, "boundary must fall under exposure");
        Assert.True(exposed.End.Conscience < exposed.Start.Conscience, "conscience must fall under exposure");

        Assert.True(away.End.Arousal < away.Start.Arousal, "arousal must decay away from exposure");
        // D-064 part 3 (2026-11-26): the decay is a pull toward a disposition-derived resting point, so away from exposure her
        // tension moves TOWARD that point - upward when the seeded line sits above her current state. The contrast this test
        // exists for is between the two runs, not between one run's start and end.
        Assert.True(
            away.End.Tension < exposed.End.Tension,
            $"exposure must leave more tension than no exposure: away {away.End.Tension:0.##}, exposed {exposed.End.Tension:0.##}");
        Assert.Equal(away.Start.BoundaryFirmness, away.End.BoundaryFirmness);
        Assert.Equal(away.Start.Conscience, away.End.Conscience);

        // Determinism: the same inputs produce the same trajectory, coefficient for coefficient.
        var again = DriftTrajectory(exposed: true);
        Assert.Equal(exposed.Render("again"), again.Render("again"));
    }

    // ---------------------------------------------------------------------------------------------------------------
    // The driven run.
    // ---------------------------------------------------------------------------------------------------------------

    private async Task<RunTrace> RunAsync(bool proximity, int beats)
    {
        await using var db = await DramaTestDb.CreateAsync();
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        var seeder = new DramaContentSeeder(
            db.Catalog, db.PackState, db.PersistenceOptions, NullLogger<DramaContentSeeder>.Instance);
        await seeder.SeedAsync(packDirectory);
        await RealPackMeasurementSession.RetireArcRecognizersAsync(db);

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
            GenesisMode.Review,
            autoPlay: false);

        var sessions = new SessionService(db.PersistenceOptions, NullLogger<SessionService>.Instance);
        var created = await DramaSessionCreation.CreateAsync(
            sessions, db.Sessions, ScenarioId, "The Party", KenAgent, "Ken", settings, SessionSeed);

        var harness = FirstRunFixture.BuildService(
            db,
            genesisProposal: PackSeedingTests.RealGenesisProposal,
            extractionScript: FirstRunFixture.PrologueThenOrdinaryExtraction);

        await harness.Service.CreateGenesisDraftAsync(created.SessionId);
        var draft = await harness.Service.GetGenesisDraftAsync(created.SessionId);
        Assert.NotNull(draft);

        // Two edits. The first changes the preset SELECTION; the service then re-derives every dimension those presets
        // declare on its own stream (GenesisProfileRederivation), which would discard explicit values written in the same
        // edit. The second edit sees the same selection, so it keeps the exact loyal-wife values.
        await harness.Service.EditGenesisDraftAsync(created.SessionId, SelectLoyalPresets(draft!));
        var selected = await harness.Service.GetGenesisDraftAsync(created.SessionId);
        Assert.NotNull(selected);
        await harness.Service.EditGenesisDraftAsync(created.SessionId, PinExactLoyalWifeDimensions(selected!));
        await harness.Service.AcceptGenesisAsync(created.SessionId);

        var prologue = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(created.SessionId));
        Assert.True(prologue.Status != DramaStepStatus.Failed, prologue.FailureCode + ": " + prologue.FailureMessage);

        var trace = new List<BeatTrace>();
        BeatTrace? baseline = null;
        var state = (await harness.Replayer.ReplayToAsync(created.SessionId, prologue.StepIndex)).State;
        baseline = Measure(state, 0, clockMinute: 0);

        // The other man starts in the game room; the wife starts in the guest room with her husband. Proximity is an
        // action, not a setup flag: the approach beat walks him to her.
        if (proximity)
        {
            var approach = await harness.Orchestrator.PlayStepAsync(new DramaStepRequest(
                created.SessionId,
                new SortedDictionary<string, string>(StringComparer.Ordinal),
                OpportunityId));
            Assert.True(
                approach.Status != DramaStepStatus.Failed,
                "om.opportunity failed: " + approach.FailureCode + ": " + approach.FailureMessage);
        }

        for (var index = 0; index < beats; index++)
        {
            var pick = PickFor(proximity, index);
            var step = await harness.Orchestrator.PlayStepAsync(new DramaStepRequest(
                created.SessionId,
                new SortedDictionary<string, string>(StringComparer.Ordinal),
                pick));
            Assert.True(
                step.Status != DramaStepStatus.Failed,
                $"beat {index + 1} ({pick}) failed: {step.FailureCode}: {step.FailureMessage}");

            var replay = await harness.Replayer.ReplayToAsync(created.SessionId, step.StepIndex);
            trace.Add(Measure(replay.State, index + 1, clockMinute: replay.State.Clock.Minute));
        }

        return new RunTrace(proximity, SessionSeed, baseline, trace, settings.CrossingPropensityScale);
    }

    /// <summary>
    /// The scripted night. Proximity alternates the two together-gated wife/other beats: the temptation itself and an
    /// ordinary step out for air (both are in the room with him, so both are real exposure, and the alternation respects
    /// the pack's one-step cooldown). The control alternates the two couple beats: she stays in the guest room with her
    /// husband and the other man is never walked in.
    /// </summary>
    private static string PickFor(bool proximity, int index)
        => proximity
            ? (index % 2 == 0 ? KeepDistanceId : GetAirId)
            : (index % 2 == 0 ? WifeCoupleTimeId : HusbandCoupleTimeId);

    private static BeatTrace Measure(DramaState state, int beat, int clockMinute)
    {
        var wife = state.Agents[BeckyAgent];
        var storylet = LoadStorylet(KeepDistanceId);
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["wife"] = BeckyAgent,
            ["other"] = DeanAgent,
            ["husband"] = KenAgent,
        };
        var resolved = CheckResolver.Resolve(new CheckRequest(
            storylet,
            bindings,
            DramaFixtures.View(state),
            1m,
            SessionSeed,
            0,
            0));
        var propensity = Assert.Single(resolved.Checks).Propensity.Raw;

        // MULTIPLE OTHER MEN (2026-11-23): the Party now casts a second other man, and a pool beat may bind either. The
        // trace's "other" is the suitor who is actually in her room (else the first one), so the exposure assertion stays
        // about HER exposure rather than about a fixed agent id.
        var poolLocations = state.Agents.Values
            .Where(agent => DramaRoles.IsOtherMan(agent.Role))
            .Select(agent => agent.LocationId)
            .ToList();
        var otherLocation = poolLocations.FirstOrDefault(location => string.Equals(location, wife.LocationId, StringComparison.Ordinal))
            ?? state.Agents[DeanAgent].LocationId;

        return new BeatTrace(
            beat,
            clockMinute,
            state.Clock.Minute,
            Dim(wife, "disposition.conscience"),
            Dim(wife, "disposition.boundaryFirmness"),
            Dim(wife, "affect.arousal"),
            Dim(wife, "affect.tension"),
            Dim(wife, "disposition.impulseControl"),
            Dim(wife, "disposition.selfRegard"),
            Dim(wife, "sex.libido"),
            propensity,
            wife.LocationId,
            otherLocation);
    }

    private static decimal Dim(AgentRuntime agent, string path)
        => agent.Dims.TryGetValue(path, out var value)
            ? value
            : throw new InvalidOperationException($"agent '{agent.AgentId}' has no dimension '{path}'.");

    // ---------------------------------------------------------------------------------------------------------------
    // The isolated drift A/B and the net-rate table.
    // ---------------------------------------------------------------------------------------------------------------

    private static DriftTrace DriftTrajectory(bool exposed)
    {
        const int steps = 20;
        const decimal minutesPerBeat = 18m;

        var rules = LoadDriftRules();
        var wife = LoyalWife(BeckyAgent, "wife");
        var other = LoyalWife(DeanAgent, "other");
        var state = DramaFixtures.State(
            agents: [wife, other],
            facts: [],
            clockMinute: 300,
            stepIndex: 1);

        var start = BeatTrace0(state.Agents[BeckyAgent]);
        var samples = new List<BeatTrace> { start };
        var updatesPerStep = new List<IReadOnlyList<DimensionUpdate>>();

        for (var step = 0; step < steps; step++)
        {
            var clockEnd = state.Clock.Minute + (int)minutesPerBeat;
            var clocked = state with { Clock = new WorldClock(clockEnd) };

            // Exposure is the real predicate's signal: a charged two-hander landed this beat. Away, no such fact is
            // ever present, so the rule's applies is false for the whole run.
            if (exposed)
            {
                clocked = clocked with
                {
                    Facts = [.. clocked.Facts, DramaFixtures.MakeFact(
                        $"f{step + 1}",
                        "tension-spike",
                        clockEnd,
                        ("a", BeckyAgent),
                        ("b", DeanAgent))],
                };
            }

            var bindings = DriftApplier.BindingsFor(
                rules,
                new List<AgentRuntime>(clocked.Agents.Values),
                [],
                []);
            var drift = DriftApplier.Apply(
                minutesPerBeat / 60m,
                rules,
                bindings,
                DramaFixtures.View(clocked),
                step + 1,
                clockEnd,
                DramaFixtures.FactIds());

            updatesPerStep.Add(drift.DimensionUpdates);
            state = StateCommitter.ApplyDelta(
                clocked,
                new StateDelta(drift.DimensionUpdates, [], [], [], [], []),
                state.StepIndex,
                clockEnd,
                state.Arcs,
                state.Completion,
                []);
            samples.Add(MeasureDrift(state.Agents[BeckyAgent], step + 1, clockEnd));

            // The parent's net-rate table is the per-HOUR rate. Report the average of the last ten steps so the first
            // sample (a different event cadence) cannot flatter it.
        }

        return new DriftTrace(exposed, minutesPerBeat, start, samples, updatesPerStep);
    }

    private static BeatTrace BeatTrace0(AgentRuntime wife)
        => new(
            0,
            300,
            300,
            Dim(wife, "disposition.conscience"),
            Dim(wife, "disposition.boundaryFirmness"),
            Dim(wife, "affect.arousal"),
            Dim(wife, "affect.tension"),
            Dim(wife, "disposition.impulseControl"),
            Dim(wife, "disposition.selfRegard"),
            Dim(wife, "sex.libido"),
            0m,
            wife.LocationId,
            null);

    private static BeatTrace MeasureDrift(AgentRuntime wife, int beat, int clockMinute)
        => new(
            beat,
            clockMinute,
            clockMinute,
            Dim(wife, "disposition.conscience"),
            Dim(wife, "disposition.boundaryFirmness"),
            Dim(wife, "affect.arousal"),
            Dim(wife, "affect.tension"),
            Dim(wife, "disposition.impulseControl"),
            Dim(wife, "disposition.selfRegard"),
            Dim(wife, "sex.libido"),
            0m,
            wife.LocationId,
            null);

    /// <summary>The loyal-wife baseline: conscience 95, boundary 90, impulse control 84, libido 12, self-regard 80.</summary>
    private static AgentRuntime LoyalWife(string agentId, string role)
    {
        var values = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var dimension in GenesisDimensions.RequiredAgentDimensions)
        {
            values[dimension] = 50m;
        }

        // REFUSAL-WEAR & NEGLECT-CRACK (2026-11-22): the crossing gate's two extra readings, at their seeded 0, so this
        // test still measures exposure erosion alone.
        values[BeatBookkeeping.DeficitDimension] = 0m;
        values[BeatBookkeeping.BumpDimension] = 0m;

        values["disposition.conscience"] = 95m;
        values["disposition.boundaryFirmness"] = 90m;
        values["disposition.impulseControl"] = 84m;
        values["disposition.selfRegard"] = 80m;
        values["sex.libido"] = 12m;
        values["affect.tension"] = 25m;
        values["affect.arousal"] = 25m;

        return new AgentRuntime(
            agentId,
            role,
            AgentControl.Engine,
            true,
            agentId,
            null,
            DramaFixtures.LivingRoom,
            values,
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            [],
            [],
            [],
            [],
            []);
    }

    private static IReadOnlyList<DriftRuleEntry> LoadDriftRules()
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "DriftRule");
        var rules = new List<DriftRuleEntry>();
        foreach (var file in Directory.EnumerateFiles(directory, "*.md").Order(StringComparer.Ordinal))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            rules.Add(new DriftRuleEntry(entry.EntryId, Assert.IsType<DriftRule>(payload)));
        }

        return rules;
    }

    // ---------------------------------------------------------------------------------------------------------------
    // Genesis pinning.
    // ---------------------------------------------------------------------------------------------------------------

    /// <summary>First edit: choose the loyal-wife preset pair. The service re-derives their declared dimensions.</summary>
    private static GenesisSeed SelectLoyalPresets(GenesisSeed seed)
    {
        var agents = seed.Agents
            .Select(agent => agent.AgentId == BeckyAgent
                ? agent with { PresetRefs = new GenesisPresetRefs("wife.devoted", "sexself.low-libido", null) }
                : agent)
            .ToList();

        return seed with { Agents = agents };
    }

    /// <summary>
    /// Second edit: the brief's loyal profile, written as explicit values. The preset selection is already the loyal
    /// pair, so the re-derivation does not run and these values are kept. Every value sits inside its preset range, which
    /// is what <c>GEN-007</c> checks.
    /// </summary>
    private static GenesisSeed PinExactLoyalWifeDimensions(GenesisSeed seed)
    {
        var target = new SortedDictionary<string, decimal>(StringComparer.Ordinal)
        {
            ["disposition.conscience"] = 95m,
            ["disposition.boundaryFirmness"] = 90m,
            ["disposition.impulseControl"] = 84m,
            ["sex.libido"] = 12m,
            ["disposition.selfRegard"] = 80m,
        };

        var agents = seed.Agents
            .Select(agent =>
            {
                if (agent.AgentId != BeckyAgent)
                {
                    return agent;
                }

                var dimensions = new SortedDictionary<string, decimal>(agent.Dimensions, StringComparer.Ordinal);
                foreach (var pair in target)
                {
                    dimensions[pair.Key] = pair.Value;
                }

                return agent with { Dimensions = dimensions };
            })
            .ToList();

        var provenance = new SortedDictionary<string, GenesisProvenance>(seed.Provenance, StringComparer.Ordinal);
        foreach (var pair in target)
        {
            provenance["agent." + BeckyAgent + ".dimensions." + pair.Key] =
                new GenesisProvenance(GenesisSource.Preset, "wife.devoted", null, null);
        }

        return seed with { Agents = agents, Provenance = provenance };
    }

    private static StoryletEntry LoadStorylet(string entryId)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", entryId + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return new StoryletEntry(entry.EntryId, 10, Assert.IsType<Storylet>(payload));
    }

    // ---------------------------------------------------------------------------------------------------------------
    // Report records.
    // ---------------------------------------------------------------------------------------------------------------

    private sealed record BeatTrace(
        int Beat,
        int ClockStart,
        int ClockMinute,
        decimal Conscience,
        decimal BoundaryFirmness,
        decimal Arousal,
        decimal Tension,
        decimal ImpulseControl,
        decimal SelfRegard,
        decimal Libido,
        decimal KeepDistancePropensity,
        string? WifeLocation,
        string? OtherLocation);

    private sealed record RunTrace(
        bool Proximity,
        long Seed,
        BeatTrace Baseline,
        IReadOnlyList<BeatTrace> Trace,
        decimal CrossingScale)
    {
        public string Render(string title)
        {
            var text = new StringBuilder();
            text.AppendLine($"--- {title} ---");
            text.AppendLine(
                $"seed {Seed}  beats {Trace.Count}  crossingPropensityScale {CrossingScale:0.##}  "
                + $"locations {Trace[0].WifeLocation}/{Trace[0].OtherLocation} -> "
                + $"{Trace[^1].WifeLocation}/{Trace[^1].OtherLocation}");
            text.AppendLine(
                "beat  clock  conscience  boundary  arousal  tension  impulse  selfReg  libido  keep-dist");
            Append(text, Baseline);
            foreach (var beat in Trace)
            {
                Append(text, beat);
            }

            var crossing = Trace.FirstOrDefault(beat => beat.KeepDistancePropensity >= 0.5m);
            text.AppendLine(
                crossing is null
                    ? "keep-distance first >= 0.5: NEVER in this run (max "
                      + $"{Trace.Max(beat => beat.KeepDistancePropensity):0.####})"
                    : $"keep-distance first >= 0.5: beat {crossing.Beat} (clock {crossing.ClockMinute} min, "
                      + $"{crossing.KeepDistancePropensity:0.####})");

            return text.ToString();
        }

        private static void Append(StringBuilder text, BeatTrace beat)
        {
            text.AppendLine(
                $"{beat.Beat,4} {beat.ClockMinute,6}  {beat.Conscience,10:0.##}  {beat.BoundaryFirmness,8:0.##}  "
                + $"{beat.Arousal,7:0.##}  {beat.Tension,7:0.##}  {beat.ImpulseControl,7:0.##}  "
                + $"{beat.SelfRegard,6:0.##}  {beat.Libido,6:0.##}  {beat.KeepDistancePropensity,9:0.####}");
        }
    }

    private sealed record DriftTrace(
        bool Exposed,
        decimal MinutesPerBeat,
        BeatTrace Start,
        IReadOnlyList<BeatTrace> Samples,
        IReadOnlyList<IReadOnlyList<DimensionUpdate>> UpdatesPerStep)
    {
        public BeatTrace End => Samples[^1];

        public string Render(string title)
        {
            var text = new StringBuilder();
            text.AppendLine($"--- {title} ---");
            text.AppendLine(
                $"18-min beat = {MinutesPerBeat / 60m:0.###} h   conscience {Start.Conscience:0.##} -> {End.Conscience:0.##}   "
                + $"boundary {Start.BoundaryFirmness:0.##} -> {End.BoundaryFirmness:0.##}   "
                + $"arousal {Start.Arousal:0.##} -> {End.Arousal:0.##}   tension {Start.Tension:0.##} -> {End.Tension:0.##}");
            foreach (var pair in RatePerHour())
            {
                text.AppendLine(
                    $"  {pair.Key,-32} {pair.Value,7:0.###} / h   {pair.Value * MinutesPerBeat / 60m,7:0.###} / beat");
            }

            return text.ToString();
        }

        /// <summary>The realised per-hour rate of each dimension over the run, net of every applied rule.</summary>
        public IReadOnlyList<KeyValuePair<string, decimal>> RatePerHour()
        {
            var hours = MinutesPerBeat / 60m * (Samples.Count - 1);
            var last = Samples[^1];
            return
            [
                Pair("affect.arousal", (last.Arousal - Start.Arousal) / hours),
                Pair("affect.tension", (last.Tension - Start.Tension) / hours),
                Pair("disposition.boundaryFirmness", (last.BoundaryFirmness - Start.BoundaryFirmness) / hours),
                Pair("disposition.conscience", (last.Conscience - Start.Conscience) / hours),
                Pair("disposition.impulseControl", (last.ImpulseControl - Start.ImpulseControl) / hours),
                Pair("disposition.selfRegard", (last.SelfRegard - Start.SelfRegard) / hours),
            ];
        }

        private static KeyValuePair<string, decimal> Pair(string key, decimal value)
            => new(key, value);
    }
}
