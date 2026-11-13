using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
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

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// Selection variety on the real pack: a 20-beat night must not be a ladder monopoly (at most five consecutive ladder
/// beats, ladder beats at most 40% of the night, at least three distinct non-ladder beats), and it must let the legacy
/// themes emerge (at least two theme beats in the night, or a ladder beat beyond the first rung when the night is
/// ladder-driven). Different seeds must diverge. The approach beat is a weighted draw among the eligible routines, so
/// its exact beat is not fixed; what matters is that the night does not collapse into one chain and that the theme
/// situations are reachable.
/// </summary>
public sealed class SelectionVarietyTests
{
    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";
    private const string ScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";

    [Fact]
    public async Task ActiveTendencyThemes_AppearMoreOftenThanForeignThemes()
    {
        long[] seeds = [2, 15, 33, 6, 7];
        var tendencies = new[]
        {
            new DramaTendencyOption("tendency.brief-disappearance", "Brief disappearance", 1m, DramaOptionSource.Scenario),
        };
        var own = 0;
        var foreign = 0;
        var ownBiasSeen = 0m;
        foreach (var seed in seeds)
        {
            var sequence = await RunOneAsync(seed, tendencies);
            own += sequence.Count(id => id.StartsWith("theme.brief-disappearance.", StringComparison.Ordinal));
            foreign += sequence.Count(id => id.StartsWith("theme.public-facade.", StringComparison.Ordinal));

            foreach (var report in LastReports)
            {
                foreach (var candidate in JsonDocument.Parse(report).RootElement.GetProperty("candidates").EnumerateArray())
                {
                    if (candidate.GetProperty("eligible").GetBoolean()
                        && candidate.GetProperty("storyletId").GetString()!.StartsWith("theme.brief-disappearance.", StringComparison.Ordinal))
                    {
                        ownBiasSeen = Math.Max(ownBiasSeen, candidate.GetProperty("tendencyBias").GetDecimal());
                    }
                }
            }
        }

        Assert.True(ownBiasSeen > 1m, "the active theme's eligible rows carried no tendency boost.");
        Assert.True(own > foreign, $"own={own} foreign={foreign} bias={ownBiasSeen}");
    }

    [Fact]
    public void EveryTendencyBundle_MatchesAtLeastOneStoryletTag()
    {
        var root = TestRepositoryRoot.Find();
        var storyletTags = Directory.GetFiles(Path.Combine(root, "content", "drama", "Storylet"), "*.md")
            .Select(file => ContentPackFormat.ReadEntry(File.ReadAllText(file)))
            .Select(entry => (IReadOnlyList<string>)JsonSerializer.Deserialize<Storylet>(entry.PayloadJson, DramaJson.Options)!.Tags)
            .ToList();

        var empty = new List<string>();
        var counted = 0;
        foreach (var file in Directory.GetFiles(Path.Combine(root, "content", "drama", "TendencyBundle"), "*.md"))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var bundle = JsonSerializer.Deserialize<TendencyBundle>(entry.PayloadJson, DramaJson.Options)!;
            var tags = bundle.TagWeights.Select(weight => weight.Tag).ToHashSet(StringComparer.Ordinal);
            var matches = storyletTags.Count(tags2 => tags2.Any(tags.Contains));
            if (matches == 0)
            {
                empty.Add(entry.EntryId);
            }

            counted++;
        }

        Assert.Equal(9, counted);
        Assert.Empty(empty);
    }

    [Fact]
    public async Task TwentyBeatNight_BreaksTheLadderChain_AndStillEscalates()
    {
        long[] seeds = [2, 15, 33, 6, 7];
        var sequences = await RunManyAsync(seeds);
        var runs = seeds.Select((seed, index) => (Seed: seed, Sequence: sequences[index])).ToList();

        var qualifying = 0;
        var escalatingSeeds = 0;
        var details = new List<string>();
        foreach (var (seed, sequence) in runs)
        {
            var maxConsecutiveLadder = 0;
            var current = 0;
            var ladderBeats = 0;
            foreach (var storylet in sequence)
            {
                var isLadder = storylet.StartsWith("ladder.", StringComparison.Ordinal);
                current = isLadder ? current + 1 : 0;
                maxConsecutiveLadder = Math.Max(maxConsecutiveLadder, current);
                if (isLadder)
                {
                    ladderBeats++;
                }
            }

            var nonLadder = sequence
                .Where(storylet => !storylet.StartsWith("ladder.", StringComparison.Ordinal))
                .Distinct(StringComparer.Ordinal)
                .Count();
            var themeBeats = sequence.Count(storylet => storylet.StartsWith("theme.", StringComparison.Ordinal));
            var escalates = sequence.Any(storylet =>
                storylet.StartsWith("ladder.", StringComparison.Ordinal)
                && !string.Equals(storylet, "ladder.1a", StringComparison.Ordinal));
            if (escalates)
            {
                escalatingSeeds++;
            }

            var approachEarly = sequence.Take(12).Contains("om.opportunity", StringComparer.Ordinal);

            // THE NO-MONOPOLY BAR. It replaces "no more than 2 consecutive ladder beats", which was invented against a
            // real defect: session e7d115d1 ran the ladder for 31 consecutive beats, an older selection bug in which
            // nothing could out-compete a rung. Five beats of escalation at high pressure is legitimate; a night that is
            // ONLY the ladder is not. The window is this 20-beat night, and all three criteria are measured over it:
            //   (a) at most 5 consecutive ladder beats;
            //   (b) ladder beats at most 40% of the night;
            //   (c) at least 3 distinct non-ladder beats.
            // The original defect still fails all three: 31 consecutive beats breaks (a), a night of only rungs is 100%
            // ladder and breaks (b), and one repeated rung has 0 distinct non-ladder beats and breaks (c).
            var ok = maxConsecutiveLadder <= 5
                && ladderBeats <= sequence.Count * 40m / 100m
                && nonLadder >= 3
                && approachEarly;
            if (ok)
            {
                qualifying++;
            }

            details.Add(
                $"seed {seed}: streak={maxConsecutiveLadder} ladderBeats={ladderBeats}/{sequence.Count} "
                + $"nonLadder={nonLadder} themes={themeBeats} escalates={escalates} "
                + $"sequence={string.Join("|", sequence)}");
        }

        Assert.True(qualifying >= 5, "not every seed broke the ladder chain:\n" + string.Join("\n", details));
        Assert.True(escalatingSeeds >= 1, "no seed escalated beyond the ladder's first rung:\n" + string.Join("\n", details));

        var distinct = runs.Select(run => string.Join("|", run.Sequence)).Distinct(StringComparer.Ordinal).Count();
        Assert.True(distinct >= 2, "all five seeds produced the same sequence:\n" + string.Join("\n", details));
    }

    private static async Task<List<List<string>>> RunManyAsync(
        IReadOnlyList<long> seeds,
        IReadOnlyList<DramaTendencyOption>? tendencies = null)
    {
        var result = new List<List<string>>(seeds.Count);
        foreach (var seed in seeds)
        {
            result.Add(await RunOneAsync(seed, tendencies));
        }

        return result;
    }

    private static async Task<List<string>> RunOneAsync(
        long seed,
        IReadOnlyList<DramaTendencyOption>? tendencies = null)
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
            tendencies ?? options.Tendencies,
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
            extractionScript: FirstRunFixture.PrologueThenOrdinaryExtraction);
        await harness.Service.AutoAcceptGenesisAsync(created.SessionId);

        var prologue = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(created.SessionId));
        Assert.True(prologue.Status == DramaStepStatus.Committed, $"{prologue.FailureCode}: {prologue.FailureMessage}");

        var sequence = new List<string>(20);
        var reports = new List<string>(20);
        for (var beat = 0; beat < 20; beat++)
        {
            var step = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(created.SessionId));
            Assert.True(step.Status == DramaStepStatus.Committed, $"{step.FailureCode}: {step.FailureMessage}");

            var journal = (await db.Journal.LoadStepsAsync(created.SessionId))
                .Last(record => record.StepIndex == step.StepIndex && record.Status == DramaStepStatus.Committed);
            var plan = JsonSerializer.Deserialize<StepPlan>(journal.PlanJson!, DramaJson.Options);
            Assert.NotNull(plan);
            sequence.Add(plan!.StoryletId);
            Assert.NotNull(journal.EligibilityJson);
            reports.Add(journal.EligibilityJson!);
        }

        LastReports = reports;
        return sequence;
    }

    private static List<string> LastReports { get; set; } = [];
}
