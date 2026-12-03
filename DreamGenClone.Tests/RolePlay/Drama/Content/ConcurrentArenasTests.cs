using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Migration;
using DreamGenClone.Infrastructure.RolePlay.Drama.Seeding;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;
using DreamGenClone.Tests.RolePlay.Drama.FirstRun;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.Scenarios;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit.Abstractions;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// STEP 1 — THE PARTY AS CONCURRENT ARENAS (2026-11-23). The measured defect this slice answers: at pack 1.6.11 a default
/// night's ignition pass tested eight sparks on every beat with the correct wife x husband product, and EVERY spark was
/// ineligible by <c>presence:other</c> / <c>presence:husband</c> — the couple started in the guest room, the other man in
/// the game room, and no beat ever brought the three together. These tests are the level proofs of the fix:
/// <list type="bullet">
/// <item><b>(a)</b> a default night's first beats bring the three into one room, <c>gathered</c> is written, and the
/// exhibitionism spark is no longer blocked by presence;</item>
/// <item><b>(b)</b> two activities are live at the same minute and the beat's journal lists them;</item>
/// <item><b>(c)</b> a movement beat moves ONE agent for his own state and leaves the others where they were;</item>
/// <item><b>(d)</b> the gather-back restores co-presence after a scatter and writes <c>gathered</c>;</item>
/// <item><b>(e)</b> <c>both-absent</c> is written only when the couple are BOTH away from the party's social rooms;</item>
/// <item><b>(f)</b> nothing orders the slots — no arena beat requires another, and a night can skip an activity.</item>
/// </list>
/// </summary>
public sealed class ConcurrentArenasTests
{
    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";
    private const string ScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";
    private const long Seed = 7L;

    // The fixture agents this file drives selection and commit with (DramaFixtures' own cast).
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";

    private static readonly string[] ArenaBeatIds =
    [
        "world.join-the-party",
        "world.gather-back",
        "world.movement.husband-cards",
        "world.movement.wife-garden",
        "world.movement.other-follows",
        "world.movement.stays-in-conversation",
        "world.movement.husband-turns-in",
        "world.commit.a-private-room",
        "world.misses-the-couple",
    ];

    private readonly ITestOutputHelper _output;

    public ConcurrentArenasTests(ITestOutputHelper output)
    {
        _output = output;
    }

    // ── (a) the arrival: the first beats gather the three ─────────────────────────────────────────────────────────

    [Fact]
    public async Task TheFirstBeats_BringTheThreeIntoOneRoom_AndTheSparkIsNoLongerBlockedByPresence()
    {
        var night = await PlayArrivalNightAsync(exhibitionism: null, thrill: null, selfRegard: null);
        Assert.True(
            night.GatheredAtStep - night.PrologueStep <= 3,
            $"the three were only gathered at step {night.GatheredAtStep}: the arrival must land in the first 2-3 ordinary beats");
        Assert.Equal("world.join-the-party", night.ArrivalStoryletId);

        // The measured defect was every spark blocked by `presence:other` / `presence:husband`. Presence is no longer the
        // blocker. (What remains — `no-act-available` — is the theme's own CAPABILITY gate: this cast's wife is not in a
        // display act's band, so the family has nothing it can do. The next test removes that variable.)
        var exhibition = Assert.Single(night.SparkPlan.Ignition!.Sparks, spark => spark.Theme == "exhibitionism");
        Assert.DoesNotContain("presence:", exhibition.Blocked ?? string.Empty, StringComparison.Ordinal);
        _output.WriteLine(
            $"default cast, after the gather: blocked={exhibition.Blocked ?? "(null)"} W={exhibition.WifeScore:F6} "
            + $"H={exhibition.HusbandScore:F6} p={exhibition.Probability:F6}");
    }

    [Fact]
    public async Task WithACastThatCanDisplay_TheSparkIsFullyEligible_AfterTheArrival()
    {
        // SPARK PRESENCE FIX (2026-11-24, changed expectation): the spark no longer waits for the arrival. It is
        // eligible on every beat now, so on the beat after the gather it is either still slot-eligible (`null`) or it
        // already took a slot (`already-live`), which is the stronger outcome. What must NOT happen is a presence
        // refusal; the capability gate is the only gate that may say the family cannot act.
        var night = await PlayArrivalNightAsync(exhibitionism: 90m, thrill: 60m, selfRegard: 80m);
        var exhibition = Assert.Single(night.SparkPlan.Ignition!.Sparks, spark => spark.Theme == "exhibitionism");
        Assert.True(
            exhibition.Blocked is null or "already-live",
            $"the display-capable spark must be eligible or already live, not refused: {exhibition.Blocked}");
        _output.WriteLine(
            $"display-capable cast, after the gather: blocked={exhibition.Blocked ?? "(null)"} W={exhibition.WifeScore:F6} "
            + $"H={exhibition.HusbandScore:F6} product={exhibition.Product:F6} p={exhibition.Probability:F6} "
            + $"caught={exhibition.Caught}");
    }

    /// <summary>One arrival-night run's evidence, read from the journal.</summary>
    private sealed record ArrivalNight(
        int PrologueStep,
        int GatheredAtStep,
        string ArrivalStoryletId,
        StepPlan SparkPlan);

    /// <summary>
    /// Drives the REAL pack and orchestrator through the prologue and the arrival, and returns the plan of the beat AFTER
    /// the gather (where the spark's eligibility is readable). The genesis dimensions are edited only when supplied, inside
    /// the declared preset ranges: the default run uses the real accepted proposal untouched.
    /// </summary>
    private async Task<ArrivalNight> PlayArrivalNightAsync(decimal? exhibitionism, decimal? thrill, decimal? selfRegard)
    {
        await using var db = await DramaTestDb.CreateAsync();
        var seeder = new DramaContentSeeder(
            db.Catalog, db.PackState, db.PersistenceOptions, NullLogger<DramaContentSeeder>.Instance);
        await seeder.SeedAsync(Path.Combine(TestRepositoryRoot.Find(), "content", "drama"));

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
        // A display-capable run needs presets whose declared ranges ADMIT the numbers (the same overrides the emergent
        // selection proof uses); the default run leaves the presets to genesis.
        SortedDictionary<string, SessionPresetOverride>? overrides = null;
        if (exhibitionism is not null || thrill is not null || selfRegard is not null)
        {
            overrides = new SortedDictionary<string, SessionPresetOverride>(StringComparer.Ordinal)
            {
                [BeckyAgent] = new SessionPresetOverride("wife.uninhibited", "sexself.exhibitionist"),
                [KenAgent] = new SessionPresetOverride("husband.oblivious", "sexself.balanced"),
            };
        }

        var settings = DramaSessionCreation.BuildSettings(
            options,
            options.TendencyInfluence.Value,
            options.CrossingPropensityScale.Value,
            options.IntensityFloor.Value,
            options.IntensityCeiling.Value,
            intensityPin: null,
            tendencies: [],
            options.AgentControl,
            KenAgent,
            arrangement: "none",
            GenesisMode.AutoAccept,
            autoPlay: false,
            presetOverrides: overrides);

        var sessions = new SessionService(db.PersistenceOptions, NullLogger<SessionService>.Instance);
        // The AUTHORED setup, with no seating edit: this is the default night the sweep ran.
        var created = await DramaSessionCreation.CreateAsync(
            sessions, db.Sessions, ScenarioId, "The Party", KenAgent, "Ken", settings, Seed);
        var harness = FirstRunFixture.BuildService(
            db,
            genesisProposal: PackSeedingTests.RealGenesisProposal,
            extractionScript: FirstRunFixture.PrologueThenOrdinaryExtraction,
            projectorOverride: new NoOpProjector());

        if (exhibitionism is null && thrill is null && selfRegard is null)
        {
            await harness.Service.AutoAcceptGenesisAsync(created.SessionId);
        }
        else
        {
            var draft = await harness.Service.CreateGenesisDraftAsync(created.SessionId);
            var wife = draft.Agents.Single(agent => agent.AgentId == BeckyAgent);
            var dims = new SortedDictionary<string, decimal>(wife.Dimensions, StringComparer.Ordinal)
            {
                ["disposition.exhibitionism"] = exhibitionism ?? 90m,
                ["disposition.selfRegard"] = selfRegard ?? 80m,
                ["affect.thrill"] = thrill ?? 60m,
            };
            var edited = draft with
            {
                Agents = draft.Agents
                    .Select(agent => agent.AgentId == BeckyAgent ? wife with { Dimensions = dims } : agent)
                    .ToList(),
            };
            await harness.Service.EditGenesisDraftAsync(created.SessionId, edited);
            await harness.Service.AcceptGenesisAsync(created.SessionId);
        }

        var prologue = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(created.SessionId));
        Assert.True(prologue.Status == DramaStepStatus.Committed, $"{prologue.FailureCode}: {prologue.FailureMessage}");

        var gatheredAt = -1;
        var arrivalId = string.Empty;
        StepPlan? afterGather = null;
        for (var beat = 0; beat < 4; beat++)
        {
            var step = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(created.SessionId));
            Assert.True(step.Status == DramaStepStatus.Committed, $"beat {beat}: {step.FailureCode}: {step.FailureMessage}");

            var plan = await LoadPlanAsync(db, created.SessionId, step.StepIndex);
            var replay = await harness.Replayer.ReplayToAsync(created.SessionId, step.StepIndex);
            var together = string.Equals(
                    replay.State.Agents[BeckyAgent].LocationId,
                    replay.State.Agents[DeanAgent].LocationId,
                    StringComparison.Ordinal)
                && string.Equals(
                    replay.State.Agents[BeckyAgent].LocationId,
                    replay.State.Agents[KenAgent].LocationId,
                    StringComparison.Ordinal);
            _output.WriteLine(
                $"beat {step.StepIndex}: {plan.StoryletId} at "
                + $"{replay.State.Agents[BeckyAgent].LocationId}/{replay.State.Agents[DeanAgent].LocationId}/"
                + $"{replay.State.Agents[KenAgent].LocationId} together={together} "
                + $"arenas=[{string.Join(",", plan.Arenas?.Select(arena => arena.ShortForm()) ?? [])}]");
            if (beat == 0)
            {
                foreach (var line in await TopCandidatesAsync(db, created.SessionId, step.StepIndex))
                {
                    _output.WriteLine("  " + line);
                }
            }

            if (!together)
            {
                continue;
            }

            gatheredAt = step.StepIndex;
            arrivalId = plan.StoryletId;
            var gatheredFacts = replay.State.Facts
                .Where(fact => fact.FactTypeId == ArenaPass.GatheredFactType)
                .ToList();
            Assert.NotEmpty(gatheredFacts);
            Assert.Contains(
                gatheredFacts,
                fact =>
                {
                    var args = FactArgs.RequireAll(fact.Args, fact.FactTypeId, "the gathered proof");
                    // MULTIPLE OTHER MEN (2026-11-23): the arrival gathers "the other man" and the pool may bind either
                    // suitor. The property is the three in one room — wife, ONE other man, husband — not a fixed id.
                    var other = args["b"] as string;
                    return string.Equals(args["a"] as string, BeckyAgent, StringComparison.Ordinal)
                        && (string.Equals(other, DeanAgent, StringComparison.Ordinal)
                            || string.Equals(other, "other2", StringComparison.Ordinal))
                        && string.Equals(args["c"] as string, KenAgent, StringComparison.Ordinal);
                });

            // The NEXT beat is where the spark's eligibility can be read: the measured defect was every spark blocked
            // by presence on every beat, so the claim is that presence is no longer the blocker.
            var next = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(created.SessionId));
            Assert.True(next.Status == DramaStepStatus.Committed, $"{next.FailureCode}: {next.FailureMessage}");
            afterGather = await LoadPlanAsync(db, created.SessionId, next.StepIndex);
            break;
        }

        Assert.True(gatheredAt > 0, "the first four beats never brought the wife, the other man and the husband into one room");
        Assert.NotNull(afterGather?.Ignition);
        return new ArrivalNight(prologue.StepIndex, gatheredAt, arrivalId, afterGather!);
    }

    // ── (b) two arenas live at one minute, and the beat journal lists them ───────────────────────────────────────

    [Fact]
    public void TheTimetableHasConcurrentArenas_AndTheJournalListsEveryArenaLiveAtTheBeatsClock()
    {
        var setup = LoadSetup();
        var activities = Assert.IsAssignableFrom<IReadOnlyList<ActivityArena>>(setup.Activities);
        Assert.Equal(8, activities.Count);
        // D-053 (2026-11-25): the programme now also declares the dead hours (02:00-06:00) and breakfast (07:00-09:00),
        // which is what gives a long intimate scene a designated time and gives the night a horizon it reaches.
        Assert.Equal(
            new[] { "breakfast", "buffet", "cards", "drinks", "hot-tub", "late-night", "terrace", "turn-in" },
            activities.Select(activity => activity.Id).Order(StringComparer.Ordinal).ToArray());

        // 21:45 (1305 wall) — drinks, the terrace and the cards at once.
        var at2145 = ArenaSchedule.LiveAt(activities, 1305);
        Assert.Equal(new[] { "cards", "drinks", "terrace" }, at2145.Select(arena => arena.Id).ToArray());

        // 23:00 (1380) — five at once (the guest room's "turning in" opens at 23:00), which is the whole point of a
        // timetable rather than a slot list.
        var at2300 = ArenaSchedule.LiveAt(activities, 1380);
        Assert.Equal(
            new[] { "cards", "drinks", "hot-tub", "terrace", "turn-in" },
            at2300.Select(arena => arena.Id).ToArray());

        // 02:30 (150 next day) — the party's arenas are over; "turning in" is still open and the DEAD HOURS have opened
        // (02:00-06:00), which is exactly the unhurried window D-053 adds. Neither is social: nobody is at the party.
        var smallHours = ArenaSchedule.LiveAt(activities, 150);
        Assert.Equal(new[] { "late-night", "turn-in" }, smallHours.Select(arena => arena.Id).ToArray());
        Assert.DoesNotContain(smallHours, arena => ArenaSchedule.IsSocial(arena));

        // 07:30 (450) — the party is over and breakfast is the only thing on. It carries the `closing` tag and is the
        // programme's last window, so the night's horizon is the last thing the timetable offers.
        var atBreakfast = ArenaSchedule.LiveAt(activities, 450);
        Assert.Equal(new[] { "breakfast" }, atBreakfast.Select(arena => arena.Id).ToArray());
        Assert.Contains("closing", atBreakfast[0].Tags);

        // The journal entry: the orchestrator's plan records the live set read against the cast. The reading is the one
        // the selector was offered, and every entry is at the arena's own place with its expected roles classified.
        var agents = new List<AgentRuntime>
        {
            DramaFixtures.Agent(Wife, "wife"),
            DramaFixtures.Agent(Other, "other"),
            DramaFixtures.Agent(Husband, "husband"),
        };
        var readings = ArenaSchedule.Read(at2300, agents);
        Assert.Equal(5, readings.Count);
        Assert.All(readings, reading => Assert.Equal(reading.LocationId, LocationOf(setup, reading.Id)));
        var drinks = Assert.Single(readings, reading => reading.Id == "drinks");
        Assert.True(drinks.CoPresent, "the drinks arena expects the three and the fixture has them all in the living room");
        Assert.Equal(new[] { "wife", "husband", "other", "guests" }, drinks.ExpectedRoles.ToArray());
        _output.WriteLine("arenas at 23:00: " + string.Join(", ", readings.Select(reading => reading.ShortForm())));
    }

    // ── (b2) the programme has a horizon: the night closes when breakfast opens ──────────────────────────────────

    /// <summary>
    /// D-052 (2026-11-26): the auto-play cap must let a night REACH its own horizon. This is the second half of the
    /// defect and it is not cosmetic: the Party's horizon is clock minute 720 and a measured real night (session
    /// 3a05e13a, seed 51) advanced about 16 minutes a beat, so 45 beats are needed to arrive at breakfast. With the old
    /// cap of 12, auto-play stopped a third of the way into the night no matter what the horizon said — the engine never
    /// got the chance to close it.
    /// </summary>
    [Fact]
    public void TheAutoPlayCap_LetsANightReachItsHorizon()
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "EngineSettings", "engine.md")));
        var settings = Assert.IsType<EngineSettings>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));

        var setup = LoadSetup();
        var activities = Assert.IsAssignableFrom<IReadOnlyList<ActivityArena>>(setup.Activities);
        var horizon = CompletionCheck.HorizonMinuteOf(LoadTimeframe(setup.TimeframeId), activities);

        // The measured pace of a real night: ~16 minutes of story time per committed beat.
        const int MeasuredMinutesPerBeat = 16;
        var beatsToTheHorizon = (horizon + MeasuredMinutesPerBeat - 1) / MeasuredMinutesPerBeat;

        Assert.True(
            settings.AutoPlay.MaxSteps >= beatsToTheHorizon,
            $"the auto-play cap ({settings.AutoPlay.MaxSteps}) cannot reach the Party's {horizon}-minute horizon, which "
            + $"takes about {beatsToTheHorizon} beats at the measured {MeasuredMinutesPerBeat} minutes a beat; a night "
            + "would stop at the cap and never close");
    }
    /// <summary>
    /// D-052/D-053: the night must END. The Party's span runs to 11:00, two hours past its last window, so a night that
    /// had played every slot still had nowhere to arrive and simply ran until the beat cap stopped it. The scenario's
    /// HORIZON is now the opening of its `closing`-tagged slot (breakfast, 07:00): <see cref="CompletionCheck"/> treats
    /// the timeline as ended there, which is the only forcing path that schedules a closing, so the night's last beat is
    /// a breakfast beat rather than a rung. The span itself is unchanged, which keeps the intensity envelope the numbers
    /// it was calibrated against.
    /// </summary>
    [Fact]
    public void TheProgrammeEndsWhenBreakfastOpens_SoTheNightHasAHorizonItReaches()
    {
        var setup = LoadSetup();
        var activities = Assert.IsAssignableFrom<IReadOnlyList<ActivityArena>>(setup.Activities);
        var timeFrame = LoadTimeframe(setup.TimeframeId);

        // 19:00 for 960 minutes is still 11:00: the span is the authored one.
        Assert.Equal(1140, timeFrame.Start.MinuteOfDay);
        Assert.Equal(960, timeFrame.SpanMinutes);
        Assert.Equal(1, TimeframeProfile.DaysFor(timeFrame.SpanMinutes));

        // The horizon is breakfast's opening: 07:00, i.e. 720 minutes after the scenario starts.
        var breakfast = Assert.Single(activities, activity => activity.Id == "breakfast");
        Assert.Contains("closing", breakfast.Tags);
        Assert.Contains("reality", breakfast.Tags);
        Assert.Equal(420, breakfast.OpenMinute);
        Assert.Equal(720, ArenaChooser.SinceStart(breakfast.OpenMinute, timeFrame.Start.MinuteOfDay));
        Assert.Equal(720, CompletionCheck.HorizonMinuteOf(timeFrame, activities));

        // The horizon is EARLIER than the span end, which is the whole point: without it the night runs to 11:00.
        Assert.True(CompletionCheck.HorizonMinuteOf(timeFrame, activities) < WorldAdvancer.EndMinute(timeFrame));

        // A scenario that declares no closing slot has no horizon of its own and keeps the unconditional span-end close.
        Assert.Equal(WorldAdvancer.EndMinute(timeFrame), CompletionCheck.HorizonMinuteOf(timeFrame, []));

        // A state at the horizon counts as ended; one minute earlier does not.
        var atHorizon = DramaFixtures.State(clockMinute: 720);
        var justBefore = DramaFixtures.State(clockMinute: 719);
        Assert.True(CompletionCheck.IsTimelineEnded(atHorizon, timeFrame, 720));
        Assert.False(CompletionCheck.IsTimelineEnded(justBefore, timeFrame, 720));
        Assert.False(CompletionCheck.IsTimelineEnded(justBefore, timeFrame));

        // The dead hours are a distinct, unhurried window and they open before breakfast does.
        var lateNight = Assert.Single(activities, activity => activity.Id == "late-night");
        Assert.Equal(120, lateNight.OpenMinute);
        Assert.Equal(360, lateNight.CloseMinute);
        Assert.Contains("unhurried", lateNight.Tags);
        Assert.True(
            ArenaChooser.SinceStart(lateNight.OpenMinute, timeFrame.Start.MinuteOfDay)
                < ArenaChooser.SinceStart(breakfast.OpenMinute, timeFrame.Start.MinuteOfDay),
            "the dead hours must open before breakfast in the programme's own order");
    }

    // ── (c) one agent moves for his own state; the others stay ───────────────────────────────────────────────────
    [Fact]
    public void TheHusbandGoesToTheCards_ForHisOwnAttentionAndSociability_AndTheOthersStay()
    {
        var setup = LoadSetup();
        var activities = setup.Activities!;
        var timeFrame = LoadTimeframe(setup.TimeframeId);
        var storylet = LoadStorylet("world.movement.husband-cards");

        // 21:40 (1300 wall): the cards are live. The husband is bored and sociable; the wife and the other man are in
        // the living room with him. Nothing in the beat's gate reads a step count, a slot order or the wife's state.
        const int clockMinute = 160;
        var agents = new List<AgentRuntime>
        {
            DramaFixtures.Agent(Wife, "wife", location: "living-room"),
            DramaFixtures.Agent(Other, "other", location: "living-room"),
            DramaFixtures.Agent(Husband, "husband", attention: 80m, location: "living-room"),
        };
        agents = agents
            .Select(agent => agent.Role == "husband"
                ? agent with
                {
                    Dims = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal)
                    {
                        ["disposition.sociability"] = 70m,
                    },
                }
                : agent)
            .ToList();

        var live = ArenaSchedule.LiveAt(activities, ArenaSchedule.MinuteOfDay(timeFrame, clockMinute));
        Assert.Contains(live, arena => arena.Id == "cards");

        var state = DramaFixtures.State(agents: agents, clockMinute: clockMinute, facts: [GatheredFact()]);
        var outcome = Select(storylet, setup, state, agents, live, clockMinute);
        var result = Assert.IsType<SelectionResult>(outcome.Result);

        Assert.Equal("world.movement.husband-cards", result.Storylet.Id);
        Assert.Equal("game-room", result.SceneLocationId);
        Assert.Equal(new[] { Husband }, result.ArrivedAgentIds.ToArray());
        var candidate = Assert.Single(outcome.Report.Candidates);
        Assert.True(candidate.Eligible);

        // Commit it: the husband is in the game room, the wife and the other man have not moved.
        var plan = DramaFixtures.Plan(
            storylet.Id,
            clockStart: clockMinute - 10,
            clockEnd: clockMinute,
            sceneLocationId: result.SceneLocationId,
            arrivedAgentIds: result.ArrivedAgentIds);
        var commit = StateCommitter.Commit(new CommitInput(
            state,
            plan,
            storylet,
            AllFactTypes(),
            [],
            [storylet],
            [],
            timeFrame,
            DramaFixtures.Settings(),
            Privacy(setup),
            LocationMapOf(setup),
            new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)),
            result.SceneLocationId,
            DramaFixtures.FactIds(),
            LiveArenas: live));

        Assert.Equal("game-room", commit.State.Agents[Husband].LocationId);
        Assert.Equal("living-room", commit.State.Agents[Wife].LocationId);
        Assert.Equal("living-room", commit.State.Agents[Other].LocationId);
        Assert.Contains(commit.State.Facts, fact => fact.FactTypeId == "joined-activity");
        _output.WriteLine("moved: " + string.Join(", ", commit.Moves.Select(move => $"{move.AgentId}->{move.LocationId}")));
    }

    // ── (d) the gather-back restores co-presence after a scatter ────────────────────────────────────────────────

    [Fact]
    public void TheGatherBack_RestoresCoPresenceAfterAScatter_AndWritesGathered()
    {
        var setup = LoadSetup();
        var activities = setup.Activities!;
        var timeFrame = LoadTimeframe(setup.TimeframeId);
        var storylet = LoadStorylet("world.gather-back");

        // Midnight (1440 wall): the drinks are still live. The trio have scattered — she is in the garden, he is at the
        // cards, the other man is in the kitchen — and a `left-activity` fact records that the room broke up.
        const int clockMinute = 300;
        var agents = new List<AgentRuntime>
        {
            DramaFixtures.Agent(Wife, "wife", location: "garden"),
            DramaFixtures.Agent(Other, "other", location: "kitchen"),
            DramaFixtures.Agent(Husband, "husband", location: "game-room"),
        };
        var scattered = DramaFixtures.State(
            agents: agents,
            clockMinute: clockMinute,
            facts: [GatheredFact(), LeftActivityFact()]);
        var live = ArenaSchedule.LiveAt(activities, ArenaSchedule.MinuteOfDay(timeFrame, clockMinute));
        Assert.Contains(live, arena => arena.Id == "drinks");

        var outcome = Select(storylet, setup, scattered, agents, live, clockMinute);
        var result = Assert.IsType<SelectionResult>(outcome.Result);
        Assert.Equal("living-room", result.SceneLocationId);
        Assert.Equal(3, result.ArrivedAgentIds.Count);
        Assert.True(outcome.Report.Candidates.Single().Eligible);

        var plan = DramaFixtures.Plan(
            storylet.Id,
            clockStart: clockMinute - 10,
            clockEnd: clockMinute,
            sceneLocationId: result.SceneLocationId,
            arrivedAgentIds: result.ArrivedAgentIds);
        var commit = StateCommitter.Commit(new CommitInput(
            scattered,
            plan,
            storylet,
            AllFactTypes(),
            [],
            [storylet],
            [],
            timeFrame,
            DramaFixtures.Settings(),
            Privacy(setup),
            LocationMapOf(setup),
            new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)),
            result.SceneLocationId,
            DramaFixtures.FactIds(),
            LiveArenas: live));

        Assert.Equal("living-room", commit.State.Agents[Wife].LocationId);
        Assert.Equal("living-room", commit.State.Agents[Other].LocationId);
        Assert.Equal("living-room", commit.State.Agents[Husband].LocationId);
        Assert.Contains(
            commit.State.Facts,
            fact => fact.FactTypeId == ArenaPass.GatheredFactType
                && string.Equals(fact.Args["a"] as string, Wife, StringComparison.Ordinal));
        _output.WriteLine("gathered-back moves: "
            + string.Join(", ", commit.Moves.Select(move => $"{move.AgentId}->{move.LocationId}")));
    }

    // ── (e) both-absent only when the couple are BOTH out of the social rooms ───────────────────────────────────

    [Fact]
    public void BothAbsent_IsWrittenOnlyWhenTheCoupleAreBothAwayFromTheSocialRooms()
    {
        var setup = LoadSetup();
        var activities = setup.Activities!;
        var agents = new List<AgentRuntime>
        {
            DramaFixtures.Agent(Wife, "wife", location: "living-room"),
            DramaFixtures.Agent(Other, "other", location: "living-room"),
            DramaFixtures.Agent(Husband, "husband", location: "living-room"),
        };
        var state = DramaFixtures.State(agents: agents, clockMinute: 300);
        var plan = DramaFixtures.Plan("world.commit.a-private-room", clockStart: 290, clockEnd: 300);

        // Midnight (1440 wall): the drinks, the terrace and the cards are SOCIAL arenas.
        var midnight = ArenaSchedule.LiveAt(activities, ArenaSchedule.MinuteOfDay(LoadTimeframe(setup.TimeframeId), 300));
        Assert.NotEmpty(midnight.Where(arena => ArenaSchedule.IsSocial(arena)));

        // 1) She is in the den with the other man, but the husband is still at the cards — the party can see him, so the
        //    couple are not BOTH gone and nothing is written.
        var husbandStillSocial = MovesTo((Wife, "den"), (Other, "den"), (Husband, "game-room"));
        Assert.Null(ArenaPass.Apply(state, [], plan, midnight, husbandStillSocial, DramaFixtures.FactIds()));

        // 2) The husband has turned in: now both of them are out of the social rooms, and the absence is written.
        var bothAway = MovesTo((Wife, "den"), (Other, "den"), (Husband, "guest-room"));
        var written = Assert.IsType<ArenaPassResult>(
            ArenaPass.Apply(state, [], plan, midnight, bothAway, DramaFixtures.FactIds()));
        Assert.True(written.BothAbsentWritten);
        var absent = Assert.Single(written.Facts, fact => fact.FactTypeId == ArenaPass.BothAbsentFactType);
        Assert.Equal(Wife, absent.Args["a"]);
        Assert.Equal(Husband, absent.Args["b"]);

        // 3) The party is over (02:30, no SOCIAL arena live): the couple being alone in the guest room is not an absence
        //    anybody would notice, so nothing is written. ("Turning in" is still open at 02:30, but it is not social.)
        var smallHours = ArenaSchedule.LiveAt(activities, 150);
        Assert.DoesNotContain(smallHours, arena => ArenaSchedule.IsSocial(arena));
        var asleep = MovesTo((Wife, "guest-room"), (Other, "den"), (Husband, "guest-room"));
        Assert.Null(ArenaPass.Apply(state, [], plan, smallHours, asleep, DramaFixtures.FactIds()));
        _output.WriteLine("both-absent detail: " + written.Detail);
    }

    // ── (f) nothing orders the slots ─────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void NothingOrdersTheArenas_AndANightCanSkipAnActivity()
    {
        // (i) No arena beat requires another beat: the only `scene-beat` fact any of them reads is its OWN (the arrival's
        //     no-repeat). A slot order would show up here as one beat gating on another's trace.
        foreach (var id in ArenaBeatIds)
        {
            var precondition = LoadStorylet(id).Payload.Preconditions;
            foreach (var other in ArenaBeatIds)
            {
                if (string.Equals(id, other, StringComparison.Ordinal))
                {
                    continue;
                }

                Assert.DoesNotContain($"'{other}'", precondition, StringComparison.Ordinal);
            }
        }

        // (ii) The buffet is a menu item, not a step: no storylet names it, and the minute it closes the night simply has
        //      one fewer place to be. The arrival beat is still eligible at 20:00 with the buffet not yet open, so a
        //      night that never plays the buffet is a legal night.
        foreach (var id in ArenaBeatIds)
        {
            Assert.DoesNotContain("buffet", LoadStorylet(id).Payload.Preconditions, StringComparison.Ordinal);
        }

        var setup = LoadSetup();
        var activities = setup.Activities!;
        var timeFrame = LoadTimeframe(setup.TimeframeId);
        // 20:00 (1200 wall) — the drinks and the terrace are open, the buffet not yet.
        var at2000 = ArenaSchedule.LiveAt(activities, ArenaSchedule.MinuteOfDay(timeFrame, 60));
        Assert.DoesNotContain(at2000, arena => arena.Id == "buffet");
        var at2045 = ArenaSchedule.LiveAt(activities, ArenaSchedule.MinuteOfDay(timeFrame, 135));
        Assert.Contains(at2045, arena => arena.Id == "buffet");
        // ... and after 21:30 it is closed again while the night still has three arenas live.
        var at2200 = ArenaSchedule.LiveAt(activities, ArenaSchedule.MinuteOfDay(timeFrame, 240));
        Assert.DoesNotContain(at2200, arena => arena.Id == "buffet");
        Assert.True(at2200.Count >= 2);
        _output.WriteLine("20:00 arenas: " + string.Join(", ", at2000.Select(arena => arena.Id)));
        _output.WriteLine("22:00 arenas: " + string.Join(", ", at2200.Select(arena => arena.Id)));
    }

    // ── the deciding room ───────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void TheCommitmentBeat_TakesThePairToTheOtherMansRoom_AndIsGatedOnHerState()
    {
        var setup = LoadSetup();
        var storylet = LoadStorylet("world.commit.a-private-room");
        Assert.Equal(StoryletRelocations.PrivateRoom, storylet.Payload.Relocation);

        // The ranking the policy uses, on the Party's own places: the den is the other man's room (owner `other`) and
        // beats the neutral bunkies and the marital guest room while her husband is in the house.
        var map = LocationMapOf(setup);
        var ambient = AffairPlacement.Ambient(
            [
                DramaFixtures.Agent(Wife, "wife", location: "living-room"),
                DramaFixtures.Agent(Other, "other", location: "living-room"),
                DramaFixtures.Agent(Husband, "husband", location: "game-room"),
            ],
            OpportunityBand.Long,
            TrafficBand.High);
        var room = AffairPlacement.ChooseRoom(map, "living-room", ambient, "the commitment beat");
        Assert.Equal("den", room.LocationId);
        Assert.True(room.Relocates);

        // Her state is the gate: the same beat is ineligible with her cold and eligible with her escalated.
        var cold = new List<AgentRuntime>
        {
            DramaFixtures.Agent(Wife, "wife", arousal: 10m, location: "garden"),
            DramaFixtures.Agent(Other, "other", location: "garden"),
            DramaFixtures.Agent(Husband, "husband", location: "living-room"),
        };
        var hot = cold
            .Select(agent => agent.Role == "wife"
                ? agent with
                {
                    Dims = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal)
                    {
                        ["affect.arousal"] = 70m,
                        ["affect.tension"] = 55m,
                        ["disposition.riskTolerance"] = 60m,
                    },
                }
                : agent)
            .ToList();

        var timeFrame = LoadTimeframe(setup.TimeframeId);
        const int clockMinute = 200;
        var live = ArenaSchedule.LiveAt(setup.Activities!, ArenaSchedule.MinuteOfDay(timeFrame, clockMinute));

        var coldOutcome = Select(
            storylet,
            setup,
            DramaFixtures.State(agents: cold, clockMinute: clockMinute),
            cold,
            live,
            clockMinute,
            dyadAttraction: 30m);
        Assert.False(coldOutcome.Report.Candidates.Single().Eligible);

        var hotOutcome = Select(
            storylet,
            setup,
            DramaFixtures.State(agents: hot, clockMinute: clockMinute),
            hot,
            live,
            clockMinute,
            dyadAttraction: 80m);
        var candidate = hotOutcome.Report.Candidates.Single();
        Assert.True(candidate.Eligible, string.Join(",", candidate.Failed));
        Assert.Equal("den", hotOutcome.Result!.SceneLocationId);
        _output.WriteLine($"commitment room: den ({room.Score}) — cold eligible=false, hot eligible=true");
    }

    // ── the operator's correction: themes are not tied to scenarios, and a fling is not an absence ───────────────

    [Fact]
    public void AFlingAndAnAffair_AreTheSameRoomsInTheSameParty_DifferingOnlyInTheDyadsPriorIntimacy()
    {
        // OPERATOR RULING (2026-11-23): "the Fling is the FIRST time with this man; the Affair means it is NOT their
        // first time." It is a fact about the DYAD, not about a place and not about the husband being away. These
        // assertions are the structural half of that ruling for this slice:
        //   1. no arena beat reads an absence or a scenario: the husband may be in the room, at the cards, or not there;
        //   2. the private rooms are not arenas (available at every minute), so a first time is not scheduled;
        //   3. the same commitment beat reaches the same private room in both states — a night with no prior intimacy
        //      between the wife and the other man (a fling) and one with it (an affair).
        foreach (var id in ArenaBeatIds)
        {
            var precondition = LoadStorylet(id).Payload.Preconditions;
            Assert.DoesNotContain("away", precondition, StringComparison.Ordinal);
            Assert.DoesNotContain("not present(husband)", precondition, StringComparison.Ordinal);
            Assert.DoesNotContain(ScenarioId, precondition, StringComparison.Ordinal);
            Assert.DoesNotContain("scenario", precondition, StringComparison.OrdinalIgnoreCase);
        }

        var setup = LoadSetup();
        var scheduled = (setup.Activities ?? []).Select(activity => activity.LocationId).ToHashSet(StringComparer.Ordinal);

        // The den and the bunkies are not arenas at all: a room with no activity attached is a legal destination at
        // every minute, which is what makes entering one a decision rather than a schedule. The guest room carries the
        // two windows that are about being IN A BEDROOM rather than at the party — turning in (23:00-03:00) and the dead
        // hours (02:00-06:00, D-053) — and the room is still reachable by the commitment beat's relocation at any minute,
        // with no arena involved.
        Assert.DoesNotContain("den", scheduled);
        Assert.DoesNotContain("bunkies", scheduled);
        Assert.Equal(
            new[] { "late-night", "turn-in" },
            (setup.Activities ?? [])
                .Where(activity => string.Equals(activity.LocationId, "guest-room", StringComparison.Ordinal))
                .Select(activity => activity.Id)
                .Order(StringComparer.Ordinal)
                .ToArray());

        // The dyad's history, and nothing else, is what separates the two states. `intimacy-step` between the wife and
        // the other man is the engine's own record of "not their first time".
        var fling = new List<AgentRuntime>
        {
            DramaFixtures.Agent(Wife, "wife", arousal: 70m, location: "living-room"),
            DramaFixtures.Agent(Other, "other", location: "living-room"),
            DramaFixtures.Agent(Husband, "husband", location: "game-room"),
        };
        fling = fling
            .Select(agent => agent.Role == "wife"
                ? agent with
                {
                    Dims = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal)
                    {
                        ["affect.arousal"] = 70m,
                        ["affect.tension"] = 55m,
                        ["disposition.riskTolerance"] = 60m,
                    },
                }
                : agent)
            .ToList();

        var storylet = LoadStorylet("world.commit.a-private-room");
        var timeFrame = LoadTimeframe(setup.TimeframeId);
        const int clockMinute = 200;
        var live = ArenaSchedule.LiveAt(setup.Activities!, ArenaSchedule.MinuteOfDay(timeFrame, clockMinute));

        var firstTime = Select(
            storylet,
            setup,
            DramaFixtures.State(agents: fling, clockMinute: clockMinute),
            fling,
            live,
            clockMinute,
            dyadAttraction: 80m);
        Assert.True(firstTime.Report.Candidates.Single().Eligible);
        var flingRoom = firstTime.Result!.SceneLocationId;

        // The affair: the identical state plus two committed intimacy steps between the wife and the other man, with her
        // husband still in the house (at the cards). Nothing about the room or the schedule changes.
        var history = DramaFixtures.MakeFact(
            "intimacy-1", "intimacy-step", clockMinute: 150,
            ("a", Wife), ("b", Other), ("code", "2b"));
        var affair = Select(
            storylet,
            setup,
            DramaFixtures.State(agents: fling, clockMinute: clockMinute, facts: [history]),
            fling,
            live,
            clockMinute,
            dyadAttraction: 80m);
        Assert.True(affair.Report.Candidates.Single().Eligible);
        Assert.Equal(flingRoom, affair.Result!.SceneLocationId);
        Assert.Equal("den", flingRoom);
        _output.WriteLine(
            $"same room, both states: {flingRoom}; fling eligible={firstTime.Report.Candidates.Single().Eligible}, "
            + $"affair eligible={affair.Report.Candidates.Single().Eligible} (husband in the game room in both)");
    }

    // ── the room pass: gathered is a transition, not a per-beat fact ────────────────────────────────────────────

    [Fact]
    public void Gathered_IsWrittenOnTheTransitionIntoSingleRoom_AndNotOnEveryBeatAfter()
    {
        var setup = LoadSetup();
        var agents = new List<AgentRuntime>
        {
            DramaFixtures.Agent(Wife, "wife", location: "hallway"),
            DramaFixtures.Agent(Other, "other", location: "living-room"),
            DramaFixtures.Agent(Husband, "husband", location: "hallway"),
        };
        var state = DramaFixtures.State(agents: agents, clockMinute: 25);
        var plan = DramaFixtures.Plan("world.join-the-party", clockStart: 15, clockEnd: 25);

        // The beat brings the other man into the hall: the transition writes gathered.
        var together = MovesTo((Wife, "hallway"), (Other, "hallway"), (Husband, "hallway"));
        var first = Assert.IsType<ArenaPassResult>(
            ArenaPass.Apply(state, [], plan, setup.Activities, together, DramaFixtures.FactIds()));
        Assert.True(first.GatheredWritten);
        var gathered = Assert.Single(first.Facts, fact => fact.FactTypeId == ArenaPass.GatheredFactType);
        Assert.Equal(Wife, gathered.Args["a"]);
        Assert.Equal(Other, gathered.Args["b"]);
        Assert.Equal(Husband, gathered.Args["c"]);

        // A later beat that leaves them together writes nothing: it is a state, not an event per beat.
        var togetherAgents = new List<AgentRuntime>
        {
            DramaFixtures.Agent(Wife, "wife", location: "hallway"),
            DramaFixtures.Agent(Other, "other", location: "hallway"),
            DramaFixtures.Agent(Husband, "husband", location: "hallway"),
        };
        var already = DramaFixtures.State(agents: togetherAgents, clockMinute: 25);
        Assert.Null(ArenaPass.Apply(already, [], plan, setup.Activities, together, DramaFixtures.FactIds()));
        _output.WriteLine("gathered written once: " + first.Detail);
    }

    // ── helpers ────────────────────────────────────────────────────────────────────────────────────────────────

    private static SelectionOutcome Select(
        StoryletEntry storylet,
        ScenarioSetup setup,
        DramaState state,
        IReadOnlyList<AgentRuntime> agents,
        IReadOnlyList<ActivityArena> live,
        int clockMinute,
        decimal dyadAttraction = 60m)
    {
        var dyads = new List<DyadRuntime>
        {
            new(Other, Wife, null, new SortedDictionary<string, decimal>(StringComparer.Ordinal)
            {
                ["trust"] = 40m,
                ["attraction"] = dyadAttraction,
                ["refusalWear"] = 0m,
            }),
        };
        var withDyads = state with
        {
            Dyads = new SortedDictionary<string, DyadRuntime>(StringComparer.Ordinal)
            {
                [$"{Other}|{Wife}"] = dyads[0],
                [$"{Wife}|{Other}"] = dyads[0],
            },
        };
        var settings = DramaFixtures.Settings();
        var view = new StateCelView(withDyads, settings, Privacy(setup), new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)));
        var intentions = IntentionCalculator.Compute(agents, [storylet], view);
        return StoryletSelector.TrySelect(new SelectionRequest(
            [storylet],
            agents,
            intentions,
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            [],
            [],
            settings,
            0.5m,
            new IntensityWindow(1, 5),
            ScenarioId,
            null,
            2,
            42UL,
            0,
            0,
            setup.Locations,
            LiveArenas: live));
    }

    private static string? LocationOf(ScenarioSetup setup, string activityId)
    {
        foreach (var activity in setup.Activities ?? [])
        {
            if (string.Equals(activity.Id, activityId, StringComparison.Ordinal))
            {
                return activity.LocationId;
            }
        }

        return null;
    }

    private static IReadOnlyList<MoveUpdate> MovesTo(params (string Agent, string Location)[] places)
        => places.Select(place => new MoveUpdate(place.Agent, place.Location)).ToList();

    private static Fact GatheredFact()
        => DramaFixtures.MakeFact(
            "gathered-1", ArenaPass.GatheredFactType, clockMinute: 120,
            ("a", Wife), ("b", Other), ("c", Husband));

    private static Fact LeftActivityFact()
        => DramaFixtures.MakeFact(
            "left-1", ArenaStoryletConverter.LeftActivityFactType, clockMinute: 200,
            ("a", Husband), ("activity", "the drinks"));

    private static async Task<IReadOnlyList<string>> TopCandidatesAsync(DramaTestDb db, string sessionId, int stepIndex)
    {
        var record = (await db.Journal.LoadStepsAsync(sessionId))
            .Last(step => step.StepIndex == stepIndex && step.Status == DramaStepStatus.Committed);
        if (string.IsNullOrWhiteSpace(record.EligibilityJson))
        {
            return [];
        }

        var report = JsonSerializer.Deserialize<EligibilityReport>(record.EligibilityJson, DramaJson.Options);
        if (report is null)
        {
            return [];
        }

        return report.Candidates
            .Where(candidate => candidate.Eligible)
            .OrderByDescending(candidate => candidate.Salience)
            .Take(5)
            .Select(candidate => $"candidate {candidate.StoryletId} salience={candidate.Salience:F1} "
                + $"interest={candidate.Interest:F1} arenaBias={candidate.ArenaBias:F3} "
                + $"tendency={candidate.TendencyBias:F3} envelope={candidate.EnvelopeFit:F3}")
            .ToList();
    }

    private static async Task<StepPlan> LoadPlanAsync(DramaTestDb db, string sessionId, int stepIndex)
    {
        var record = (await db.Journal.LoadStepsAsync(sessionId))
            .Last(step => step.StepIndex == stepIndex && step.Status == DramaStepStatus.Committed);
        var plan = JsonSerializer.Deserialize<StepPlan>(record.PlanJson!, DramaJson.Options);
        Assert.NotNull(plan);
        return plan!;
    }

    private static ScenarioSetup LoadSetup()
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "ScenarioSetup", ScenarioId + ".md")));
        return Assert.IsType<ScenarioSetup>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }

    private static StoryletEntry LoadStorylet(string entryId)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "Storylet", entryId + ".md")));
        return new StoryletEntry(
            entry.EntryId, 1, Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson)));
    }

    private static TimeframeProfile LoadTimeframe(string entryId)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "TimeframeProfile", entryId + ".md")));
        return Assert.IsType<TimeframeProfile>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }

    private static IReadOnlyList<FactTypeEntry> AllFactTypes()
    {
        var entries = new List<FactTypeEntry>();
        foreach (var file in Directory.EnumerateFiles(
            Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "FactType"), "*.md"))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            entries.Add(new FactTypeEntry(
                entry.EntryId,
                Assert.IsType<FactType>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson))));
        }

        return entries;
    }

    private static IReadOnlyDictionary<string, decimal> Privacy(ScenarioSetup setup)
    {
        var privacy = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var location in setup.Locations)
        {
            privacy[location.Id] = location.Privacy;
        }

        return privacy;
    }

    private static LocationMap LocationMapOf(ScenarioSetup setup) => LocationMap.From(setup.Locations);

    private sealed class NoOpProjector : IDramaStepProjector
    {
        public Task<DramaProjectionResult> ProjectAsync(
            DramaProjectionRequest request,
            CancellationToken cancellationToken = default)
            => Task.FromResult(DramaProjectionResult.Projected(null));
    }
}
