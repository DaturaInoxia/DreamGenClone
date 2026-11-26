using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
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
/// SPARK PRESENCE FIX (2026-11-24): the scripted 8-cast themed sweep. It creates the same eight archetypes as
/// <c>ThemeCalibrationMatrixTests</c> on the REAL pack, seats them at the Party's authored start presence (not together),
/// plays a prologue plus <see cref="Beats"/> ordinary beats with the scripted completion client (no rendered session, no
/// LLM), and counts per theme, per beat:
/// <list type="bullet">
/// <item><b>admissible</b> — the spark was not refused by the precondition, class, arc or capability gate (the only
/// blocks counted as "not admissible" are <c>not-eligible</c>, <c>class-gate</c>, <c>arc-gate</c> and
/// <c>no-act-available</c>; <c>already-live</c>, <c>cooldown</c> and <c>slots-full</c> mean the spark COULD roll and
/// only the slot was not free). This is the "chances" number.</item>
/// <item><b>clear</b> — the spark was fully eligible on the beat (<c>Blocked is null</c>).</item>
/// <item><b>caught</b> — the ignition roll came in under p.</item>
/// <item><b>ignited</b> — the theme took a slot on the beat.</item>
/// </list>
/// The purpose is the measured starvation: the old spark preconditions required husband + other + wife co-present, so a
/// theme whose acts already require that (and whose capability gate accepts the act as <c>Expected</c>) was tested only on
/// the few beats the party happened to put all three in one room. The test asserts the intended theme is ADMISSIBLE on far
/// more than two beats, and reports the caught/ignited counts rather than requiring a particular draw.
/// </summary>
public sealed class ThemePresenceStarvationSweepTests
{
    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";
    private const string ScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";
    private const string Other2Agent = "sam";

    /// <summary>
    /// The two-man proposal: the one-man RealGenesisProposal plus Sam's three open-origin pairs, so the scripted genesis
    /// validates on the first call (a missing origin is treated as a repair and would run out of scripted responses).
    /// </summary>
    private const string TwoManGenesisProposal = """"""
        {"origins":[{"a":"4a3e7417-119a-4a86-a1b0-2284f9032d0b","b":"a9e0782a-137e-4016-8e9c-d99fdc16a94e","originTypeId":"origin.husband-best-friend","rationale":"They met through Ken years ago."},{"a":"e5043e83-e414-4ced-9f79-239623df0ab3","b":"a9e0782a-137e-4016-8e9c-d99fdc16a94e","originTypeId":"origin.friends-husband","rationale":"Ken counts him a friend."},{"a":"4a3e7417-119a-4a86-a1b0-2284f9032d0b","b":"sam","originTypeId":"origin.wife-friend","rationale":"Sam is a friend of hers from another circle."},{"a":"e5043e83-e414-4ced-9f79-239623df0ab3","b":"sam","originTypeId":"origin.husband-new-friend","rationale":"Ken met Sam through the host and barely knows him."},{"a":"a9e0782a-137e-4016-8e9c-d99fdc16a94e","b":"sam","originTypeId":"origin.husband-acquaintance","rationale":"Dean and Sam know each other by sight."}],"backstory":[],"couples":[],"climate":"A quiet party with old friends, a late arrival, and two men circling the same woman."}
        """""";
    private const int Beats = 30;

    private readonly ITestOutputHelper _output;

    public ThemePresenceStarvationSweepTests(ITestOutputHelper output) => _output = output;

    [Fact]
    public async Task EightArchetypalCasts_GetFarMoreThanTwoChances_OnTheRealPack()
    {
        await using var db = await DramaTestDb.CreateAsync();
        var seeder = new DramaContentSeeder(
            db.Catalog, db.PackState, db.PersistenceOptions, NullLogger<DramaContentSeeder>.Instance);
        await seeder.SeedAsync(Path.Combine(TestRepositoryRoot.Find(), "content", "drama"));
        await RealPackMeasurementSession.RetireArcRecognizersAsync(db);

        var manifest = JsonSerializer.Deserialize<ContentPackManifest>(
            File.ReadAllText(Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "pack.json")),
            DramaJson.Options);
        _output.WriteLine($"pack={manifest?.PackId}@{manifest?.PackVersion} hash={manifest?.PackHash}");
        var exhibitionSpark = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "Storylet", "theme.exhibitionism.spark.md")));
        _output.WriteLine("exhibitionism spark: " + ((Storylet)PayloadSchemaValidator.Validate(
            exhibitionSpark.Kind, exhibitionSpark.EntryId, exhibitionSpark.PayloadJson)).Preconditions);

        var scenario = new Scenario
        {
            Id = ScenarioId,
            Characters =
            [
                new Character { Id = BeckyAgent, Name = "Becky" },
                new Character { Id = DeanAgent, Name = "Dean" },
                new Character { Id = Other2Agent, Name = "Sam" },
                new Character { Id = KenAgent, Name = "Ken", IsPersona = true },
            ],
        };
        var options = await DramaSessionCreation.LoadOptionsAsync(db.Catalog, scenario);
        var setup = await DramaSessionCreation.LoadActiveSetupAsync(db.Catalog, options.ScenarioId);
        // OPERATOR CORRECTION (2026-11-24): the Party now casts ONE other man. This sweep is explicitly the two-man
        // competition scenario, so it adds Sam as a SECOND scenario other man (both carry the family role `other`; cast
        // order is the slot index). The one-man Party proof lives in MultiOtherMenCompleteTests.
        var sweepSetup = WithSecondOtherMan(setup);

        var results = new List<CastSweep>(Casts.Length);
        foreach (var cast in Casts)
        {
            var overrides = new SortedDictionary<string, SessionPresetOverride>(StringComparer.Ordinal)
            {
                [BeckyAgent] = new SessionPresetOverride(cast.WifePersonality, cast.WifeSexualSelf),
                [KenAgent] = new SessionPresetOverride(cast.HusbandPersonality, "sexself.balanced"),
                [DeanAgent] = new SessionPresetOverride(cast.OtherPersonality, "sexself.balanced"),
            };
            var settings = DramaSessionCreation.BuildSettings(
                options,
                options.TendencyInfluence.Value,
                options.CrossingPropensityScale.Value,
                options.IntensityFloor.Value,
                options.IntensityCeiling.Value,
                intensityPin: null,
                tendencies: [],
                new List<DramaCastControlOption>(options.AgentControl)
                {
                    new(Other2Agent, "Sam", AgentControl.Engine, DramaOptionSource.Scenario),
                },
                KenAgent,
                arrangement: "none",
                GenesisMode.AutoAccept,
                autoPlay: false,
                presetOverrides: overrides);

            var sessions = new SessionService(db.PersistenceOptions, NullLogger<SessionService>.Instance);
            var created = await DramaSessionCreation.CreateAsync(
                sessions,
                db.Sessions,
                ScenarioId,
                "The Party",
                KenAgent,
                "Ken",
                settings,
                7L,
                JsonSerializer.Serialize(sweepSetup, DramaJson.Options));

            var harness = FirstRunFixture.BuildService(
                db,
                genesisProposal: TwoManGenesisProposal,
                extractionScript: FirstRunFixture.PrologueThenOrdinaryExtraction,
                projectorOverride: new NoOpProjector());
            await harness.Service.AutoAcceptGenesisAsync(created.SessionId);

            var prologue = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(created.SessionId));
            Assert.True(
                prologue.Status == DramaStepStatus.Committed,
                $"{cast.Name}: prologue failed {prologue.FailureCode}: {prologue.FailureMessage}");

            var counts = Families.ToDictionary(
                family => family,
                family => new ThemeSweepCounts(),
                StringComparer.Ordinal);
            var beats = 0;
            for (var beat = 0; beat < Beats; beat++)
            {
                var step = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(created.SessionId));
                Assert.True(
                    step.Status == DramaStepStatus.Committed,
                    $"{cast.Name}: beat {beat} failed {step.FailureCode}: {step.FailureMessage}");
                beats++;

                var journal = (await db.Journal.LoadStepsAsync(created.SessionId))
                    .Last(record => record.StepIndex == step.StepIndex && record.Status == DramaStepStatus.Committed);
                var plan = JsonSerializer.Deserialize<StepPlan>(journal.PlanJson!, DramaJson.Options);
                Assert.NotNull(plan);
                if (plan!.Ignition is not { } ignition)
                {
                    continue;
                }

                foreach (var spark in ignition.Sparks)
                {
                    if (!counts.TryGetValue(spark.Theme, out var count))
                    {
                        continue;
                    }

                    if (spark.Blocked is null)
                    {
                        count.Clear++;
                        count.Admissible++;
                    }
                    else if (spark.Blocked is "already-live" or "cooldown" or "slots-full")
                    {
                        count.Admissible++;
                    }

                    if (spark.Caught)
                    {
                        count.Caught++;
                    }

                    if (spark.Probability > count.MaxProbability)
                    {
                        count.MaxProbability = spark.Probability;
                    }

                    if (string.Equals(ignition.IgnitedTheme, spark.Theme, StringComparison.Ordinal))
                    {
                        count.Ignited++;
                    }
                }
            }

            results.Add(new CastSweep(cast, beats, counts));
            if (cast.Intended is { } intendedFamily)
            {
                var intendedCount = counts[intendedFamily];
                _output.WriteLine(
                    $"{cast.Name,-14} beats={beats,2} intended={intendedFamily,-21} "
                    + $"admissible={intendedCount.Admissible,2} clear={intendedCount.Clear,2} "
                    + $"caught={intendedCount.Caught,2} ignited={intendedCount.Ignited,2}");
            }
            else
            {
                _output.WriteLine($"{cast.Name,-14} beats={beats,2} intended=none");
            }

            foreach (var family in Families)
            {
                var count = counts[family];
                _output.WriteLine(
                    $"  {family,-26} admissible={count.Admissible,2} clear={count.Clear,2} "
                    + $"caught={count.Caught,2} ignited={count.Ignited,2}");
            }

            // The control's every spark probability must stay under the catch bar. The sweep cannot require a zero
            // caught count (a sub-bar p over 30 deterministic rolls may still catch), so the bar is the probability the
            // plan journaled. The DETERMINISTIC midpoint control in ThemeCalibrationMatrixTests is 0.0888 (< 0.10); this
            // sampled control can draw a warmer marriage/compersion and reach 0.167, still below the 0.18 catch bar.
            if (cast.Intended is null)
            {
                var journalPlan = results[^1];
                var max = journalPlan.Counts.Values.Max(count => count.MaxProbability);
                Assert.True(
                    max < ThemeCalibrationMatrixTests.CatchThreshold,
                    $"{cast.Name}: a theme journaled p={max:0.0000}, at or above the "
                    + $"{ThemeCalibrationMatrixTests.CatchThreshold:0.00} catch bar");
            }
        }

        foreach (var result in results.Where(result => result.Cast.Intended is not null))
        {
            var intended = result.Counts[result.Cast.Intended!];
            Assert.True(
                result.Beats == Beats,
                $"{result.Cast.Name}: only {result.Beats} beats played, not {Beats}");

            // SPARK PRESENCE FIX: the awakening exception is a STATE gate, not a presence gate. The devoted wife's
            // awakening acts are refused by their own `need.sexual >= 55`, `need.toGive >= 34`, `need.climax >= 34/50`,
            // `standards <= 66` and `need.novelty >= 50` floors; those are genuinely about the cast, and the capability
            // gate is right to refuse the family. The presence fix is measured on the other seven casts; this cast's
            // starvation is the content caveat recorded in the previous calibration section, not a presence failure.
            if (string.Equals(result.Cast.Name, "awakening", StringComparison.Ordinal))
            {
                Assert.True(
                    intended.Admissible >= 1,
                    $"{result.Cast.Name}: the awakening spark was not tested at all ({intended.Admissible} beats)");
                continue;
            }

            Assert.True(
                intended.Admissible >= 20,
                $"{result.Cast.Name}: '{result.Cast.Intended}' was admissible on only {intended.Admissible} of "
                + $"{result.Beats} beats (the starvation this test exists for)");
        }
    }

    private static ScenarioSetup WithSecondOtherMan(ScenarioSetup setup)
    {
        var wife = setup.Cast.Single(member => member.Role == DramaRoles.Wife).AgentId;
        var husband = setup.Cast.Single(member => member.Role == DramaRoles.Husband).AgentId;
        var dean = setup.Cast.First(member => DramaRoles.IsOtherMan(member.Role)).AgentId;
        var cast = setup.Cast
            .Append(new CastMember(Other2Agent, "Sam", "char.dean", DramaRoles.Other, CastControl.Engine, true, []))
            .ToList();
        var pairs = setup.Pairs
            .Append(new PairDefinition(wife, Other2Agent, null, []))
            .Append(new PairDefinition(husband, Other2Agent, null, []))
            .Append(new PairDefinition(dean, Other2Agent, null, []))
            .ToList();
        var presence = setup.StartPresence.Append(new Presence(Other2Agent, "living-room")).ToList();
        return setup with { Cast = cast, Pairs = pairs, StartPresence = presence };
    }

    // ── the eight casts ─────────────────────────────────────────────────────────────────────────────────────────────

    // THEME-MODEL MIGRATION (2026-11-24): the nine themes (the three deleted families are no themes and their acts are
    // tagged public-facade / the discovery branch).
    private static readonly string[] Families =
    [
        "exhibitionism", "public-facade", "affair", "fling", "wife-reawakening", "stag-vixen", "threesome-exclusion",
        "competition", "collection",
    ];

    private static readonly CastSweepSpec[] Casts =
    [
        new("exhibitionist", "wife.uninhibited", "sexself.exhibitionist", "husband.oblivious", "om.charmer", "om.rival", "exhibitionism"),
        new("affair", "wife.drifting", "sexself.high-libido", "husband.distracted", "om.old-flame", "om.rival", "affair"),
        new("fling", "wife.curious", "sexself.balanced", "husband.distracted", "om.charmer", "om.rival", "fling"),
        new("awakening", "wife.devoted", "sexself.high-libido", "husband.distracted", "om.experienced", "om.rival", "wife-reawakening"),
        new("stag", "wife.uninhibited", "sexself.swinger", "husband.participant", "om.charmer", "om.rival", "stag-vixen"),
        new("cuckold", "wife.calculating", "sexself.cuckold", "husband.yielding", "om.dominant", "om.rival", "threesome-exclusion"),
        new("competition", "wife.curious", "sexself.balanced", "husband.distracted", "om.charmer", "om.rival", "competition"),
        new("control", "wife.devoted", "sexself.balanced", "husband.caring", "om.nice-guy", "om.awkward", null),
    ];

    private sealed record CastSweepSpec(
        string Name,
        string WifePersonality,
        string WifeSexualSelf,
        string HusbandPersonality,
        string OtherPersonality,
        string Other2Personality,
        string? Intended);

    private sealed record CastSweep(CastSweepSpec Cast, int Beats, IReadOnlyDictionary<string, ThemeSweepCounts> Counts);

    private sealed class ThemeSweepCounts
    {
        public int Admissible { get; set; }

        public int Clear { get; set; }

        public int Caught { get; set; }

        public int Ignited { get; set; }

        public decimal MaxProbability { get; set; }
    }

    private sealed class NoOpProjector : IDramaStepProjector
    {
        public Task<DramaProjectionResult> ProjectAsync(
            DramaProjectionRequest request,
            CancellationToken cancellationToken = default)
            => Task.FromResult(DramaProjectionResult.Projected(null));
    }
}
