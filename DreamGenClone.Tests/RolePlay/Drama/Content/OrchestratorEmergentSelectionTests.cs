using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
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
/// EMERGENT-SELECTION (2026-11-23): the empty-tendency path proved through the REAL orchestrator, not through a
/// hand-built selector request. The 1.6.11 sweep reported <c>ignitions=0</c> with <c>--no-tendencies</c> and read the
/// transcript's silence as "the ignition pass journaled nothing"; the pass was running, but the beats' spark lines were
/// only in <c>PlanJson</c> and no spark was eligible because the three were never in one room. These tests drive
/// <see cref="DramaStepOrchestrator"/> over the real pack, with the cast seated together, and assert the per-spark
/// journal the sweep needed: every family tested, the exhibitionism spark's wife score, husband score, product, roll and
/// catch, with an EMPTY tendency list. The high/low pair is the same seed, so the roll is identical and only the cast
/// moves the probability.
/// </summary>
public sealed class OrchestratorEmergentSelectionTests
{
    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";
    private const string ScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";
    // SPARK CALIBRATION (2026-11-24, changed expectation): seed 7's exhibitionism roll (0.2483) is now BELOW the low
    // cast's calibrated probability (0.3322, the family prior 1.20), so the old same-roll proof no longer separated high
    // from low. Seed 3's roll is 0.5021 — above the low cast (~0.28-0.35) and below the high cast (~0.57-0.71) for every
    // legal oblivious attentiveness draw — so the same-seed high-catches/low-misses proof is restored without weakening
    // it or touching the prior.
    private const long Seed = 3L;
    private const string GuestRoom = "guest-room";

    private readonly ITestOutputHelper _output;

    public OrchestratorEmergentSelectionTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public async Task EmptyTendencies_HighProductCatches_AndLowProductMisses_OnTheSameSeed_ThroughTheOrchestrator()
    {
        // The same cast, presets, seed and husband; only the WIFE's numbers move. High: exhibitionism 90, thrill 60,
        // self-regard 80 (all inside the declared preset ranges; `sexself.exhibitionist` owns exhibitionism 70-90).
        // Low: exhibitionism 70 (the preset's floor), thrill 0, self-regard 20. The spark stream is keyed by seed + beat +
        // spark id, so the roll is identical; only W x H moves the probability. Both stay inside the display acts' entry
        // band (exhibitionism >= 40), so the capability gate passes on both and the miss is a probability miss, not a gate.
        var high = await PlayFirstOrdinaryBeatAsync(
            exhibitionism: 90m, selfRegard: 80m, thrill: 60m, tendencies: []);
        var low = await PlayFirstOrdinaryBeatAsync(
            exhibitionism: 70m, selfRegard: 20m, thrill: 0m, tendencies: []);

        // The stored session settings really are the empty list (the lead's --no-tendencies).
        Assert.Empty(high.Tendencies);
        Assert.Empty(low.Tendencies);

        var highSparks = high.Plan.Ignition!.Sparks;
        var lowSparks = low.Plan.Ignition!.Sparks;

        // Every shipped family's spark is tested with no tendency selected: the pool is every theme bundle. THEME-MODEL
        // MIGRATION (2026-11-24, changed expectation): the model's NINE themes, not the twelve legacy families.
        // D-087: awakening is disabled in the pack, so the pool is the other EIGHT families (it was nine).
        Assert.Equal(8, highSparks.Count);
        Assert.Equal(8, lowSparks.Count);
        var highExhibition = Assert.Single(highSparks, spark => spark.Theme == "exhibitionism");
        var lowExhibition = Assert.Single(lowSparks, spark => spark.Theme == "exhibitionism");

        // Both are ELIGIBLE (the three are in the room), so the difference is the product, not a gate.
        Assert.Null(highExhibition.Blocked);
        Assert.Null(lowExhibition.Blocked);
        Assert.True(highExhibition.WifeScore > 0m);
        Assert.True(highExhibition.HusbandScore > 0m);
        Assert.True(lowExhibition.WifeScore > 0m);
        Assert.True(lowExhibition.HusbandScore > 0m);
        Assert.Equal(highExhibition.WifeScore * highExhibition.HusbandScore, highExhibition.Product);
        Assert.True(highExhibition.Product > lowExhibition.Product);
        Assert.Equal(highExhibition.Roll, lowExhibition.Roll);

        // The proof: high catches, low misses on the SAME roll.
        Assert.True(highExhibition.Caught, Line(highExhibition));
        Assert.False(lowExhibition.Caught, Line(lowExhibition));
        Assert.True(highExhibition.Probability > highExhibition.Roll);
        Assert.True(lowExhibition.Probability <= lowExhibition.Roll);

        _output.WriteLine("empty tendencies, high product: " + Line(highExhibition));
        _output.WriteLine("empty tendencies, low product:  " + Line(lowExhibition));
        foreach (var spark in highSparks)
        {
            _output.WriteLine("  " + Line(spark));
        }
    }

    [Fact]
    public async Task EmptyTendencies_StillTestEveryFamily_WhenTheCastIsNotCoLocated()
    {
        // The LEAD'S NIGHT, reproduced at the orchestrator level: the Party's authored start presence (no seating edit),
        // an empty tendency list, and one ordinary beat. SPARK PRESENCE FIX (2026-11-24, changed expectation): the pool
        // is still 12 sparks, but a spark is no longer refused by the missing co-presence — it is tested with its real
        // p/roll and is either slot-eligible (`null`) or already live; the capability gate is the only thing that can
        // refuse a family that genuinely cannot act (`no-act-available`).
        var run = await PlayFirstOrdinaryBeatAsync(90m, 80m, 60m, tendencies: [], seatTogether: false);

        Assert.Empty(run.Tendencies);
        Assert.NotNull(run.Plan.Ignition);
        // D-087: the enabled families only - awakening is disabled in the pack, leaving eight.
        Assert.Equal(8, run.Plan.Ignition!.Sparks.Count);
        var exhibition = Assert.Single(run.Plan.Ignition.Sparks, spark => spark.Theme == "exhibitionism");
        Assert.True(
            exhibition.Blocked is null or "already-live",
            $"the spark must not be refused by the missing co-presence: {exhibition.Blocked}");
        Assert.True(exhibition.WifeScore > 0m);
        Assert.True(exhibition.HusbandScore > 0m);
        _output.WriteLine("not co-located: " + Line(exhibition));
    }

    [Fact]
    public async Task ANonEmptyTendencyList_AddsOnlyTheSmallNudge_AndKeepsTheSparkTested()
    {
        // THEME-MODEL MIGRATION (2026-11-24, changed expectation): the Party declares NO tendencies now, so there is no
        // scenario lean to compare against. The proof is the operator's own explicit nudge: the same high cast with
        // `tendency.exhibitionism` at weight 1. The bundle's own tag weight is 0.5, so T = 0.5 and the factor is
        // 1 + 0.15 x 0.5 = 1.075; the spark is still tested and still catches.
        var empty = await PlayFirstOrdinaryBeatAsync(90m, 80m, 60m, tendencies: []);
        var nudged = await PlayFirstOrdinaryBeatAsync(
            90m,
            80m,
            60m,
            tendencies:
            [
                new DramaTendencyOption(
                    "tendency.exhibitionism",
                    "Exhibitionism",
                    1m,
                    DramaOptionSource.Operator),
            ]);

        Assert.Single(nudged.Tendencies);
        var emptySpark = Assert.Single(empty.Plan.Ignition!.Sparks, spark => spark.Theme == "exhibitionism");
        var leanSpark = Assert.Single(nudged.Plan.Ignition!.Sparks, spark => spark.Theme == "exhibitionism");

        Assert.Equal(emptySpark.WifeScore, leanSpark.WifeScore);
        Assert.Equal(emptySpark.HusbandScore, leanSpark.HusbandScore);
        Assert.Equal(emptySpark.Product, leanSpark.Product);
        Assert.Equal(emptySpark.Roll, leanSpark.Roll);
        Assert.True(leanSpark.Probability > emptySpark.Probability);
        Assert.Equal(emptySpark.Probability * 1.075m, leanSpark.Probability);
        Assert.True(leanSpark.Caught);
        _output.WriteLine("with an explicit exhibitionism nudge: " + Line(leanSpark));
    }

    // â”€â”€ the real orchestrator drive â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private sealed record BeatRun(SessionSettings Settings, StepPlan Plan)
    {
        public IReadOnlyList<TendencySetting> Tendencies => Settings.Tendencies;
    }

    /// <summary>
    /// <paramref name="tendencies"/> null means the scenario's own list (the Party lean); an empty list is the engine's
    /// base mode. The cast is seated together so the exhibitionism spark's presence precondition is satisfied; that is
    /// the real state the sweep's night never reached.
    /// </summary>
    private async Task<BeatRun> PlayFirstOrdinaryBeatAsync(
        decimal exhibitionism,
        decimal selfRegard,
        decimal thrill,
        IReadOnlyList<DreamGenClone.Web.Application.RolePlay.Drama.DramaTendencyOption>? tendencies,
        bool seatTogether = true)
    {
        await using var db = await DramaTestDb.CreateAsync();
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        var seeder = new DramaContentSeeder(
            db.Catalog, db.PackState, db.PersistenceOptions, NullLogger<DramaContentSeeder>.Instance);
        await seeder.SeedAsync(packDirectory);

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
        DramaPartyAssets.Link(scenario);
        var options = await DramaSessionCreation.LoadOptionsAsync(db.Catalog, scenario);
        var overrides = new SortedDictionary<string, SessionPresetOverride>(StringComparer.Ordinal)
        {
            [BeckyAgent] = new SessionPresetOverride("wife.uninhibited", "sexself.exhibitionist"),
            [KenAgent] = new SessionPresetOverride("husband.oblivious", "sexself.balanced"),
        };
        var settings = DramaSessionCreation.BuildSettings(
            options,
            options.TendencyInfluence.Value,
            options.CrossingPropensityScale.Value,
            options.IntensityFloor.Value,
            options.IntensityCeiling.Value,
            intensityPin: null,
            tendencies ?? options.Tendencies,
            options.AgentControl,
            KenAgent,
            arrangement: "none",
            GenesisMode.Review,
            autoPlay: false,
            presetOverrides: overrides);

        // Seat all three in the opening room. The Party's authored start presence has the wife and husband alone in the
        // guest room and the other man elsewhere; the exhibitionism spark needs the three together.
        var projected = await DramaPartyAssets.ProjectAsync(scenario);
        var setup = (await DramaSessionCreation.LoadActiveSetupAsync(db.Catalog, options.ScenarioId)) with
        {
            Locations = projected.Locations,
        };
        if (seatTogether)
        {
            var seated = setup.StartPresence
                .Where(presence => presence.AgentId != BeckyAgent
                    && presence.AgentId != DeanAgent
                    && presence.AgentId != KenAgent)
                .ToList();
            seated.Add(new Presence(BeckyAgent, GuestRoom));
            seated.Add(new Presence(DeanAgent, GuestRoom));
            seated.Add(new Presence(KenAgent, GuestRoom));
            setup = setup with { StartPresence = seated };
        }

        var resolvedSetup = setup;

        var sessions = new SessionService(db.PersistenceOptions, NullLogger<SessionService>.Instance);
        var created = await DramaSessionCreation.CreateAsync(
            sessions,
            db.Sessions,
            ScenarioId,
            "The Party",
            KenAgent,
            "Ken",
            settings,
            Seed,
            JsonSerializer.Serialize(resolvedSetup, DramaJson.Options));

        var harness = FirstRunFixture.BuildService(
            db,
            genesisProposal: PackSeedingTests.RealGenesisProposal,
            extractionScript: FirstRunFixture.PrologueThenOrdinaryExtraction,
            projectorOverride: new NoOpProjector());
        var draft = await harness.Service.CreateGenesisDraftAsync(created.SessionId);
        var wife = draft.Agents.Single(agent => agent.AgentId == BeckyAgent);
        var dims = new SortedDictionary<string, decimal>(wife.Dimensions, StringComparer.Ordinal)
        {
            ["disposition.exhibitionism"] = exhibitionism,
            ["disposition.selfRegard"] = selfRegard,
            ["affect.thrill"] = thrill,
        };
        var editedWife = wife with { Dimensions = dims };
        var editedAgents = draft.Agents
            .Select(agent => agent.AgentId == BeckyAgent ? editedWife : agent)
            .ToList();
        await harness.Service.EditGenesisDraftAsync(created.SessionId, draft with { Agents = editedAgents });
        await harness.Service.AcceptGenesisAsync(created.SessionId);


        var prologue = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(created.SessionId));
        Assert.True(prologue.Status == DramaStepStatus.Committed, $"{prologue.FailureCode}: {prologue.FailureMessage}");

        var beat = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(created.SessionId));
        Assert.True(beat.Status == DramaStepStatus.Committed, $"{beat.FailureCode}: {beat.FailureMessage}");

        var journal = (await db.Journal.LoadStepsAsync(created.SessionId))
            .Last(record => record.StepIndex == beat.StepIndex && record.Status == DramaStepStatus.Committed);
        var plan = JsonSerializer.Deserialize<StepPlan>(journal.PlanJson!, DramaJson.Options);
        Assert.NotNull(plan);
        Assert.NotNull(plan!.Ignition);

        var stored = await db.Sessions.GetSessionAsync(created.SessionId);
        var storedSettings = JsonSerializer.Deserialize<SessionSettings>(stored!.SettingsJson!, DramaJson.Options);
        Assert.NotNull(storedSettings);
        return new BeatRun(storedSettings!, plan);
    }

    private static string Line(SparkIgnition spark)
        => $"{spark.Theme}: p={spark.Probability:F6} W={spark.WifeScore:F6} H={spark.HusbandScore:F6} "
            + $"product={spark.Product:F6} roll={spark.Roll:F6} caught={spark.Caught}"
            + (spark.Blocked is null ? string.Empty : $" blocked={spark.Blocked}");

    private sealed class NoOpProjector : IDramaStepProjector
    {
        public Task<DramaProjectionResult> ProjectAsync(
            DramaProjectionRequest request,
            CancellationToken cancellationToken = default)
            => Task.FromResult(DramaProjectionResult.Projected(null));
    }
}
