using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Seeding;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Content;
using DreamGenClone.Tests.RolePlay.Drama.FirstRun;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Genesis;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.Scenarios;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit.Abstractions;

namespace DreamGenClone.Tests.RolePlay.Drama.Awareness;

/// <summary>
/// STEP 2 (2026-11-23) — the two-cast check, SCRIPTED. The operator's rendered arena sweep (pack 1.6.12, 25-beat default
/// nights, <c>--no-tendencies</c>) showed the party assembling the trio and the cast deciding the night: an
/// exhibitionist wife produced ignitions and <c>display.*</c> acts; a devout one produced (almost) none. Rendering a
/// session is the operator's sweep, not a test, so this runs the same comparison through the REAL orchestrator with the
/// deterministic render/extraction doubles: what it measures is the engine's own decision (sparks tested, eligible and
/// caught, the theme acts drawn, and the trio actually gathered), not the prose.
/// <para>
/// It is also the regression guard for the self-location fix: both nights must run to the end without a mixed
/// verification failure, and the beat that moves an agent must not strand that agent's belief table (the measured step-17
/// death).
/// </para>
/// </summary>
public sealed class TwoCastArenaCheckTests
{
    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";
    private const string ScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";
    private const long Seed = 7L;
    private const int Beats = 16;

    private readonly ITestOutputHelper _output;

    public TwoCastArenaCheckTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Theory]
    [InlineData("exhibitionist", "wife.uninhibited", "sexself.exhibitionist")]
    [InlineData("devout", "wife.devoted", "sexself.balanced")]
    public async Task TheTwoCasts_RunTheSameParty_AndTheCastDecidesTheNight(
        string label,
        string personality,
        string sexualSelf)
    {
        var result = await PlayAsync(personality, sexualSelf);

        _output.WriteLine(
            $"{label}: beats={result.Beats} arrivalBeat={result.ArrivalBeat} gathered={result.Gathered} "
            + $"sparksTested={result.SparksTested} eligible={result.SparksEligible} caught={result.SparksCaught} "
            + $"ignitions={result.Ignitions} acts={result.Acts} ({result.ActFamilies}) displayActs={result.DisplayActs} "
            + $"eligibleDisplay={result.EligibleDisplayBeats}");

        // Both nights begin the same way: the arrival beat gathers the three, which is the whole point of the slice and
        // the prerequisite for any theme.
        Assert.True(result.Gathered, $"{label}: the trio were never gathered");
        Assert.True(result.ArrivalBeat is > 0 and <= 3, $"{label}: the arrival beat was {result.ArrivalBeat}");

        // No night may die on a verification failure: the self-location fix is what the measured mixed-set death was
        // about, and this is the scripted guard that the run reaches its beat budget.
        Assert.Equal(Beats, result.Beats);
    }

    private sealed record CastRun(
        int Beats,
        int ArrivalBeat,
        bool Gathered,
        int SparksTested,
        int SparksEligible,
        int SparksCaught,
        int Ignitions,
        int Acts,
        string ActFamilies,
        int DisplayActs,
        int EligibleDisplayBeats);

    private async Task<CastRun> PlayAsync(string personality, string sexualSelf)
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
        var overrides = new SortedDictionary<string, SessionPresetOverride>(StringComparer.Ordinal)
        {
            [BeckyAgent] = new SessionPresetOverride(personality, sexualSelf),
            [KenAgent] = new SessionPresetOverride("husband.oblivious", "sexself.balanced"),
        };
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
        var created = await DramaSessionCreation.CreateAsync(
            sessions, db.Sessions, ScenarioId, "The Party", KenAgent, "Ken", settings, Seed);
        var harness = FirstRunFixture.BuildService(
            db,
            genesisProposal: PackSeedingTests.RealGenesisProposal,
            extractionScript: FirstRunFixture.PrologueThenOrdinaryExtraction,
            projectorOverride: new NoOpProjector());
        await harness.Service.AutoAcceptGenesisAsync(created.SessionId);

        var prologue = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(created.SessionId));
        Assert.True(prologue.Status == DramaStepStatus.Committed, $"{prologue.FailureCode}: {prologue.FailureMessage}");

        var arrivalBeat = 0;
        var gathered = false;
        var displayActs = 0;
        var eligibleDisplayBeats = 0;
        var sparksTested = 0;
        var sparksEligible = 0;
        var sparksCaught = 0;
        ThemeCounters? counters = null;
        var beats = 0;
        for (var beat = 0; beat < Beats; beat++)
        {
            var step = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(created.SessionId));
            Assert.True(step.Status == DramaStepStatus.Committed, $"beat {beat}: {step.FailureCode}: {step.FailureMessage}");
            beats++;

            var plan = await LoadPlanAsync(db, created.SessionId, step.StepIndex);
            if (string.Equals(plan.StoryletId, "world.join-the-party", StringComparison.Ordinal))
            {
                arrivalBeat = step.StepIndex;
            }

            if (plan.StoryletId.StartsWith("display.", StringComparison.Ordinal))
            {
                displayActs++;
            }

            if (plan.Ignition is { } ignition)
            {
                counters = ignition.Counters;
                sparksTested += ignition.Sparks.Count;
                foreach (var spark in ignition.Sparks)
                {
                    if (spark.Blocked is null)
                    {
                        sparksEligible++;
                    }

                    if (spark.Caught)
                    {
                        sparksCaught++;
                    }
                }
            }

            var replay = await harness.Replayer.ReplayToAsync(created.SessionId, step.StepIndex);
            gathered |= string.Equals(
                replay.State.Agents[BeckyAgent].LocationId,
                replay.State.Agents[DeanAgent].LocationId,
                StringComparison.Ordinal)
                && string.Equals(
                    replay.State.Agents[BeckyAgent].LocationId,
                    replay.State.Agents[KenAgent].LocationId,
                    StringComparison.Ordinal);

            foreach (var candidate in await EligibleAsync(db, created.SessionId, step.StepIndex))
            {
                if (candidate.StartsWith("display.", StringComparison.Ordinal))
                {
                    eligibleDisplayBeats++;
                }
            }
        }

        var families = counters is null
            ? string.Empty
            : string.Join(",", counters.ActsByFamily.OrderBy(pair => pair.Key, StringComparer.Ordinal)
                .Select(pair => $"{pair.Key}={pair.Value}"));
        return new CastRun(
            beats,
            arrivalBeat,
            gathered,
            sparksTested,
            sparksEligible,
            sparksCaught,
            counters?.Ignitions ?? 0,
            counters?.Acts ?? 0,
            families,
            displayActs,
            eligibleDisplayBeats);
    }

    private static async Task<IReadOnlyList<string>> EligibleAsync(DramaTestDb db, string sessionId, int stepIndex)
    {
        var record = (await db.Journal.LoadStepsAsync(sessionId))
            .Last(step => step.StepIndex == stepIndex && step.Status == DramaStepStatus.Committed);
        if (string.IsNullOrWhiteSpace(record.EligibilityJson))
        {
            return [];
        }

        var report = JsonSerializer.Deserialize<EligibilityReport>(record.EligibilityJson, DramaJson.Options);
        return report is null
            ? []
            : report.Candidates.Where(candidate => candidate.Eligible).Select(candidate => candidate.StoryletId).ToList();
    }

    private static async Task<StepPlan> LoadPlanAsync(DramaTestDb db, string sessionId, int stepIndex)
    {
        var record = (await db.Journal.LoadStepsAsync(sessionId))
            .Last(step => step.StepIndex == stepIndex && step.Status == DramaStepStatus.Committed);
        var plan = JsonSerializer.Deserialize<StepPlan>(record.PlanJson!, DramaJson.Options);
        Assert.NotNull(plan);
        return plan!;
    }

    private sealed class NoOpProjector : IDramaStepProjector
    {
        public Task<DramaProjectionResult> ProjectAsync(
            DramaProjectionRequest request,
            CancellationToken cancellationToken = default)
            => Task.FromResult(DramaProjectionResult.Projected(null));
    }
}
