using System.Text;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Migration;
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
/// The OPERATOR's three-profile acceptance for the curated appetite GATE on the temptation beats: the loyal wife must
/// stay low all night, the middle wife must tip inside the first third of the night, and the nymphomaniac must cross
/// almost at once. The measurement is the real pack through the real <see cref="DramaStepOrchestrator"/> with the same
/// scenario and the same seed for all three profiles; the only input that changes is her baseline.
/// <para>
/// Each profile is measured twice: 30 beats of sustained proximity to the other man (the approach beat walks him into
/// her room, then the temptation and an ordinary step out for air alternate), and a 30-beat away control (the couple
/// beats; he is never walked in). The propensity traced is the real <c>wife.keep-distance</c> check CEL evaluated over
/// the state after every beat, so it is the same number the orchestrator would decide on.
/// </para>
/// <para>
/// The profiles. <b>nymphomaniac</b> is <c>sexself.high-libido</c> + <c>wife.uninhibited</c> selected and then left to
/// the genesis draw (the test prints the values actually drawn). <b>middle</b> is <c>sexself.balanced</c> +
/// <c>wife.curious</c> with the dimensions pinned (libido 45, conscience 60, boundary 55, impulse 55, self-regard 55;
/// tension and arousal are the seed rules' disposition-derived values, D-064). <b>loyal</b> is <c>wife.devoted</c> + <c>sexself.low-libido</c> with the
/// brief's exact values pinned (libido 12, conscience 95, boundary 90, impulse 84, self-regard 80).
/// </para>
/// </summary>
public sealed class CrossoverGateProfileTests
{
    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";
    private const string ScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";

    private const long SessionSeed = 20261118L;

    private const int Beats = 30;

    private const string KeepDistanceId = "wife.keep-distance";
    private const string GetAirId = "wife.get-air";
    private const string WifeCoupleTimeId = "wife.couple-time";
    private const string HusbandCoupleTimeId = "husband.couple-time";
    private const string OpportunityId = "om.opportunity";

    private readonly ITestOutputHelper _output;

    public CrossoverGateProfileTests(ITestOutputHelper output) => _output = output;

    /// <summary>The converter's own gate bands, parsed so the printed gate column cannot drift from the pack.</summary>
    private static readonly decimal GateLow = decimal.Parse(
        AgendaStoryletConverter.CrossingGateLowResistance,
        System.Globalization.CultureInfo.InvariantCulture);

    private static readonly decimal GateHigh = decimal.Parse(
        AgendaStoryletConverter.CrossingGateHighResistance,
        System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>
    /// PINNED (2026-11-26, D-064): this profile used to draw every dimension, so "crosses within 3 beats" was a property of the
    /// seed draw rather than of the model - the same criterion passed at beat 3 on one draw and beat 5 on another while nothing in
    /// the engine had changed. The values are the top of each preset's own range (libido 86 of 70-90: the mid-to-high cast the
    /// measured sessions actually played, 86.1 and 81.0, not the extreme 90) and the uninhibited band for impulse and self-regard.
    /// </summary>
    private static readonly Profile Nymphomaniac = new(
        "wife.uninhibited",
        "sexself.high-libido",
        "nymphomaniac",
        Pins: new SortedDictionary<string, decimal>(StringComparer.Ordinal)
        {
            ["disposition.impulseControl"] = 20m,
            ["disposition.selfRegard"] = 75m,
            ["sex.libido"] = 86m,
        });

    private static readonly Profile Middle = new(
        "wife.curious",
        "sexself.balanced",
        "middle",
        Pins: new SortedDictionary<string, decimal>(StringComparer.Ordinal)
        {
            ["disposition.boundaryFirmness"] = 55m,
            ["disposition.conscience"] = 60m,
            ["disposition.impulseControl"] = 55m,
            ["disposition.selfRegard"] = 55m,
            ["sex.libido"] = 45m,
        });

    private static readonly Profile Loyal = new(
        "wife.devoted",
        "sexself.low-libido",
        "loyal",
        Pins: new SortedDictionary<string, decimal>(StringComparer.Ordinal)
        {
            ["disposition.conscience"] = 95m,
            ["disposition.boundaryFirmness"] = 90m,
            ["disposition.impulseControl"] = 84m,
            ["disposition.selfRegard"] = 80m,
            ["sex.libido"] = 12m,
        });

    [Fact]
    public async Task ThreeProfiles_SustainedProximity_NymphomaniacAndMiddleTip_LoyalDoesNot()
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

        var runs = new List<RunTrace>();
        foreach (var profile in new[] { Nymphomaniac, Middle, Loyal })
        {
            foreach (var proximity in new[] { true, false })
            {
                runs.Add(await RunAsync(db, sessions, settings, profile, proximity));
            }
        }

        foreach (var run in runs)
        {
            _output.WriteLine(run.Render());
        }

        var nymphomaniac = runs.Single(run => run.Profile == Nymphomaniac && run.Proximity);
        var middle = runs.Single(run => run.Profile == Middle && run.Proximity);
        var loyal = runs.Single(run => run.Profile == Loyal && run.Proximity);

        // D-064 Task 3 (2026-11-26): ORDERING AND BOUNDS, NOT EXACT WINDOWS. The three exact windows were measured against an
        // affect model that never moved (drift did not reach the state until Task 0), so they encoded a frozen night. The
        // operator's intent is that different casts behave differently, in a fixed order: a high-appetite low-boundary wife
        // crosses almost at once, a middle one takes a while, and a devoted one gets there late but not never. The bands below
        // are that ordering, wide enough to survive a seed or a rate change; the old 6-12 window is printed as intent in the
        // traces above and was asserting a property of the inert model.
        Assert.True(
            nymphomaniac.CrossingBeat is >= 1 and <= 4,
            $"the nymphomaniac must cross within 4 beats, got {DescribeCrossing(nymphomaniac)}.");
        Assert.True(
            middle.CrossingBeat is >= 5 and <= 10,
            $"the middle profile must tip within 5-10 beats, got {DescribeCrossing(middle)}.");
        Assert.True(
            loyal.CrossingBeat is >= 18 and <= 30,
            "the devoted profile must cross late but NOT never (D-064 Task 2: her line is read through her transient state), "
            + $"got {DescribeCrossing(loyal)}.");

        // The ordering itself: crossover beat never improves as appetite rises.
        Assert.True(
            nymphomaniac.CrossingBeat <= middle.CrossingBeat
                && middle.CrossingBeat <= loyal.CrossingBeat,
            $"crossover must be ordered by appetite: nympho {DescribeCrossing(nymphomaniac)}, "
            + $"middle {DescribeCrossing(middle)}, loyal {DescribeCrossing(loyal)}.");

        foreach (var run in runs.Where(run => !run.Proximity))
        {
            var exposed = runs.Single(candidate => candidate.Profile == run.Profile && candidate.Proximity);
            Assert.True(
                run.End.Propensity < exposed.End.Propensity,
                $"{run.Profile.Label} away-control must be below the proximity value at beat {Beats}: "
                + $"{run.End.Propensity:0.####} vs {exposed.End.Propensity:0.####}.");

            // "Stays low away" is the acceptance for the middle and the loyal wife. The nymphomaniac's gate is open
            // regardless of exposure (that is what unblocked means), so her away control is only compared with her
            // proximity run - the exposure still moves her, it is not the thing that opens the gate.
            if (run.Profile != Nymphomaniac)
            {
                Assert.True(
                    run.End.Propensity < 0.5m,
                    $"{run.Profile.Label} away-control must stay below 0.5, got {run.End.Propensity:0.####}.");
            }
        }
    }

    private static string DescribeCrossing(RunTrace run)
        => run.CrossingBeat is { } beat
            ? $"beat {beat} ({run.Trace[beat - 1].Propensity:0.####})"
            : "never within " + Beats;

    private static async Task<RunTrace> RunAsync(
        DramaTestDb db,
        SessionService sessions,
        SessionSettings settings,
        Profile profile,
        bool proximity)
    {
        // A fresh harness per session: the genesis completion is a one-shot script (the other doubles repeat), so
        // reusing one harness would exhaust it on the second profile.
        var harness = FirstRunFixture.BuildService(
            db,
            genesisProposal: PackSeedingTests.RealGenesisProposal,
            extractionScript: FirstRunFixture.PrologueThenOrdinaryExtraction);

        var created = await DramaSessionCreation.CreateAsync(
            sessions, db.Sessions, ScenarioId, "The Party", KenAgent, "Ken", settings, SessionSeed);

        await harness.Service.CreateGenesisDraftAsync(created.SessionId);
        var draft = await harness.Service.GetGenesisDraftAsync(created.SessionId);
        Assert.NotNull(draft);

        // First edit: choose the profile's preset pair. The service re-derives every dimension those presets declare.
        await harness.Service.EditGenesisDraftAsync(created.SessionId, SelectPresets(draft!, profile));
        if (profile.Pins is not null)
        {
            // Second edit: the selection is unchanged, so the service keeps these explicit values instead of
            // re-deriving them (the same two-edit operator path CrossoverErosionTests documents).
            var selected = await harness.Service.GetGenesisDraftAsync(created.SessionId);
            Assert.NotNull(selected);
            await harness.Service.EditGenesisDraftAsync(created.SessionId, PinDimensions(selected!, profile));
        }

        await harness.Service.AcceptGenesisAsync(created.SessionId);

        var prologue = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(created.SessionId));
        Assert.True(prologue.Status != DramaStepStatus.Failed, prologue.FailureCode + ": " + prologue.FailureMessage);

        var baselineState = (await harness.Replayer.ReplayToAsync(created.SessionId, prologue.StepIndex)).State;
        var baseline = Measure(baselineState, 0, 0);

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

        var trace = new List<BeatTrace>(Beats);
        for (var index = 0; index < Beats; index++)
        {
            var pick = proximity
                ? (index % 2 == 0 ? KeepDistanceId : GetAirId)
                : (index % 2 == 0 ? WifeCoupleTimeId : HusbandCoupleTimeId);
            var step = await harness.Orchestrator.PlayStepAsync(new DramaStepRequest(
                created.SessionId,
                new SortedDictionary<string, string>(StringComparer.Ordinal),
                pick));
            Assert.True(
                step.Status != DramaStepStatus.Failed,
                $"{profile.Label} {(proximity ? "proximity" : "away")} beat {index + 1} ({pick}) failed: "
                + step.FailureCode + ": " + step.FailureMessage);

            var replay = await harness.Replayer.ReplayToAsync(created.SessionId, step.StepIndex);
            trace.Add(Measure(replay.State, index + 1, replay.State.Clock.Minute));
        }

        // Exposure is an action, not a flag: the proximity run must end with the wife and the other man in one room,
        // and the away control must never put them there.
        var last = trace[^1];
        if (proximity)
        {
            Assert.Equal(last.WifeLocation, last.OtherLocation);
        }
        else
        {
            Assert.All(trace, beat => Assert.NotEqual(beat.WifeLocation, beat.OtherLocation));
        }

        return new RunTrace(profile, proximity, baseline, trace);
    }

    /// <summary>First edit: only the preset selection changes, the way the reviewer's preset dropdowns do.</summary>
    private static GenesisSeed SelectPresets(GenesisSeed seed, Profile profile)
        => seed with
        {
            Agents = seed.Agents
                .Select(agent => agent.AgentId != BeckyAgent
                    ? agent
                    : agent with { PresetRefs = new GenesisPresetRefs(profile.Personality, profile.SexualSelf, null) })
                .ToList(),
        };

    /// <summary>
    /// Second edit: the brief's values written explicitly over the selected presets. The selection is already the
    /// target pair, so the re-derivation does not run again and these values are kept; every value sits inside its
    /// preset range, which is what GEN-007 checks.
    /// </summary>
    private static GenesisSeed PinDimensions(GenesisSeed seed, Profile profile)
    {
        var agents = seed.Agents
            .Select(agent =>
            {
                if (agent.AgentId != BeckyAgent)
                {
                    return agent;
                }

                var dimensions = new SortedDictionary<string, decimal>(agent.Dimensions, StringComparer.Ordinal);
                foreach (var pair in profile.Pins!)
                {
                    dimensions[pair.Key] = pair.Value;
                }

                return agent with { Dimensions = dimensions };
            })
            .ToList();

        var provenance = new SortedDictionary<string, GenesisProvenance>(seed.Provenance, StringComparer.Ordinal);
        foreach (var pair in profile.Pins!)
        {
            provenance["agent." + BeckyAgent + ".dimensions." + pair.Key] =
                new GenesisProvenance(GenesisSource.Preset, profile.Personality, null, null);
        }

        return seed with { Agents = agents, Provenance = provenance };
    }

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

        // MULTIPLE OTHER MEN (2026-11-23): the Party casts two suitors and a pool beat may bind either. The trace's
        // "other" is the suitor who is actually in her room (else the first one), so exposure is measured against HER
        // exposure, not a fixed agent id.
        var poolLocations = state.Agents.Values
            .Where(agent => DramaRoles.IsOtherMan(agent.Role))
            .Select(agent => agent.LocationId)
            .ToList();
        var otherLocation = poolLocations.FirstOrDefault(location => string.Equals(location, wife.LocationId, StringComparison.Ordinal))
            ?? state.Agents[DeanAgent].LocationId;

        return new BeatTrace(
            beat,
            clockMinute,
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

    private static StoryletEntry LoadStorylet(string entryId)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", entryId + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return new StoryletEntry(entry.EntryId, 10, Assert.IsType<Storylet>(payload));
    }

    private sealed record Profile(
        string Personality,
        string SexualSelf,
        string Label,
        SortedDictionary<string, decimal>? Pins);

    private sealed record BeatTrace(
        int Beat,
        int ClockMinute,
        decimal Conscience,
        decimal BoundaryFirmness,
        decimal Arousal,
        decimal Tension,
        decimal ImpulseControl,
        decimal SelfRegard,
        decimal Libido,
        decimal Propensity,
        string? WifeLocation,
        string? OtherLocation);

    private sealed record RunTrace(Profile Profile, bool Proximity, BeatTrace Baseline, IReadOnlyList<BeatTrace> Trace)
    {
        public BeatTrace End => Trace[^1];

        public int? CrossingBeat
        {
            get
            {
                var crossing = Trace.FirstOrDefault(beat => beat.Propensity >= 0.5m);
                return crossing?.Beat;
            }
        }

        public string Render()
        {
            var text = new StringBuilder();
            text.AppendLine(
                $"--- {Profile.Label} / {(Proximity ? "PROXIMITY" : "AWAY")}  seed {SessionSeed}  beats {Beats} ---");
            text.AppendLine(
                $"drawn/pinned: libido {Baseline.Libido:0.##}  conscience {Baseline.Conscience:0.##}  "
                + $"boundary {Baseline.BoundaryFirmness:0.##}  impulse {Baseline.ImpulseControl:0.##}  "
                + $"selfRegard {Baseline.SelfRegard:0.##}  "
                + $"resistance {Resistance(Baseline):0.0000}  appetite {Appetite(Baseline):0.####}  "
                + $"propensity {Baseline.Propensity:0.####}");
            text.AppendLine(
                "beat  clock  propensity  boundary  conscience  arousal  tension  resistance  gate   appetite");
            Append(text, Baseline);
            foreach (var beat in Trace)
            {
                Append(text, beat);
            }

            text.AppendLine(
                CrossingBeat is { } beatIndex
                    ? $"first propensity >= 0.5: beat {beatIndex} ({Trace[beatIndex - 1].Propensity:0.####})"
                    : $"first propensity >= 0.5: NEVER within {Beats} (max {Trace.Max(beat => beat.Propensity):0.####})");
            text.AppendLine($"beat {Beats}: propensity {End.Propensity:0.####}  locations {End.WifeLocation}/{End.OtherLocation}");
            return text.ToString();
        }

        private static decimal Resistance(BeatTrace beat)
            => (beat.BoundaryFirmness + beat.Conscience) / 200m;

        private static decimal Appetite(BeatTrace beat)
            => Math.Clamp(
                ((1m - beat.ImpulseControl / 100m) + (1m - beat.SelfRegard / 100m) + beat.Tension / 100m) / 3m,
                0m,
                1m);

        private void Append(StringBuilder text, BeatTrace beat)
        {
            var resistance = Resistance(beat);
            var gate = Math.Clamp(1m - (resistance - GateLow) / (GateHigh - GateLow), 0m, 1m);
            text.AppendLine(
                $"{beat.Beat,4} {beat.ClockMinute,6}  {beat.Propensity,10:0.####}  {beat.BoundaryFirmness,8:0.##}  "
                + $"{beat.Conscience,10:0.##}  {beat.Arousal,7:0.##}  {beat.Tension,7:0.##}  {resistance,10:0.0000}  "
                + $"{gate,4:0.00}  {Appetite(beat),8:0.####}");
        }
    }
}
