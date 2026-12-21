using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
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
/// W1's pacing MEASUREMENT on the real pack. A representative night is five seeds of up to twenty-five ordinary beats
/// played through the real orchestrator, scripted render/extraction, and the real content pack; the projection seam is a
/// no-op because this measures SELECTION, and the numbers come from each step's journaled <c>EligibilityJson</c> exactly
/// as the weighted draw saw them.
/// <para>
/// The operator ruled the invented "no-monopoly" thresholds out and had the unauthorised <c>ChainMomentum</c> salience
/// term deleted, so this test asserts only that the same seed over the same inputs produces the same run. It still
/// measures and prints the ladder share of eligible mass, the rungs per beat, the longest ladder run, the distinct beat
/// count and the distinct sequences, so pacing is reported rather than tuned against a bar.
/// </para>
/// <para>
/// This is a SELECTION measurement, so the sessions retire the pack's arc recognizers before creation (selection never
/// reads arcs, I-18): otherwise a session's proper state-driven ending (ARCHITECTURE-V2 section 11.12) would close the
/// night part-way through the 25-beat window. A run still stops early if it completes for any reason.
/// </para>
/// </summary>
public sealed class PacingAcceptanceTests
{
    private readonly ITestOutputHelper _output;

    public PacingAcceptanceTests(ITestOutputHelper output)
    {
        _output = output;
    }

    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";
    private const string SamAgent = "sam";
    private const string ScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";

    // OPERATOR CORRECTION (2026-11-24): the pacing measurement is a TWO-MAN night (the competition scenario), so it adds
    // Sam as a second scenario other man to the one-man Party. The one-man Party's own proof is in MultiOtherMenCompleteTests.
    private const string TwoManProposal = """"""
        {"origins":[{"a":"4a3e7417-119a-4a86-a1b0-2284f9032d0b","b":"a9e0782a-137e-4016-8e9c-d99fdc16a94e","originTypeId":"origin.husband-best-friend","rationale":"They met through Ken years ago."},{"a":"e5043e83-e414-4ced-9f79-239623df0ab3","b":"a9e0782a-137e-4016-8e9c-d99fdc16a94e","originTypeId":"origin.friends-husband","rationale":"Ken counts him a friend."},{"a":"4a3e7417-119a-4a86-a1b0-2284f9032d0b","b":"sam","originTypeId":"origin.wife-friend","rationale":"Sam is a friend of hers from another circle."},{"a":"e5043e83-e414-4ced-9f79-239623df0ab3","b":"sam","originTypeId":"origin.husband-new-friend","rationale":"Ken met Sam through the host."},{"a":"a9e0782a-137e-4016-8e9c-d99fdc16a94e","b":"sam","originTypeId":"origin.husband-acquaintance","rationale":"Dean and Sam know each other by sight."}],"backstory":[],"couples":[],"climate":"A quiet party with old friends and two men circling the same woman."}
        """""";

    private const int BeatsPerSeed = 25;

    private static readonly long[] Seeds = [2, 15, 33, 6, 7];

    [Fact]
    public async Task FiveNights_MeasurePacingDeterministically()
    {
        var runs = new List<RunMeasurement>(Seeds.Length);
        foreach (var seed in Seeds)
        {
            runs.Add(await RunOneAsync(seed));
        }

        var beats = runs.Sum(run => run.Sequence.Count);
        var totalMass = runs.Sum(run => run.Shares.Sum(share => share.Total));
        var ladderMass = runs.Sum(run => run.Shares.Sum(share => share.Ladder));
        var rungs = runs.Sum(run => run.Sequence.Count(id => IsLadder(id)));
        var share = totalMass == 0m ? 0m : ladderMass / totalMass;
        var rungsPerBeat = beats == 0 ? 0m : rungs / (decimal)beats;
        var rungsPer25 = rungsPerBeat * 25m;
        var ladderBeats = runs.Sum(run => run.Sequence.Count(IsLadder));
        var ladderBeatShare = beats == 0 ? 0m : ladderBeats / (decimal)beats;
        var distinctNonLadder = runs
            .SelectMany(run => run.Sequence)
            .Where(storyletId => !IsLadder(storyletId))
            .Distinct(StringComparer.Ordinal)
            .Count();
        var distinct = runs.Select(run => string.Join("|", run.Sequence)).Distinct(StringComparer.Ordinal).Count();
        var perStepShare = runs
            .SelectMany(run => run.Shares)
            .Where(entry => entry.Total > 0m)
            .Select(entry => entry.Ladder / entry.Total)
            .DefaultIfEmpty(0m)
            .Average();

        // The measurement is the report. The operator ruled the invented "no-monopoly" thresholds out, so nothing below
        // is a pass/fail bar: rungsPerBeat and rungsPer25 are printed for the record after ChainMomentum's removal.
        var detail = $"overall: massShare={share:P2} meanStepShare={perStepShare:P2} rungs={rungs}/{beats} "
            + $"rungsPerBeat={rungsPerBeat:F3} rungsPer25={rungsPer25:F2} ladderBeats={ladderBeats}/{beats} "
            + $"({ladderBeatShare:P2}) distinctNonLadder={distinctNonLadder} distinct={distinct}\n"
            + Describe(runs);
        _output.WriteLine(detail);

        Assert.All(runs, run => Assert.NotEmpty(run.Sequence));
        Assert.All(runs, run => Assert.NotEmpty(run.Reports));

        // The only assertion: the run is deterministic. The same seed over the same inputs replays the same beats and
        // the same journaled salience terms.
        foreach (var seed in new[] { Seeds[0], Seeds[^1] })
        {
            var first = runs.Single(run => run.Seed == seed);
            var repeat = await RunOneAsync(seed);
            Assert.Equal(first.Sequence, repeat.Sequence);
            Assert.Equal(
                first.Shares.Select(entry => (entry.Ladder, entry.Total)),
                repeat.Shares.Select(entry => (entry.Ladder, entry.Total)));
        }
    }

    private static string Describe(IReadOnlyList<RunMeasurement> runs)
    {
        var lines = new List<string>();
        foreach (var run in runs)
        {
            var rungs = run.Sequence.Count(IsLadder);
            var ladderMass = run.Shares.Sum(share => share.Ladder);
            var totalMass = run.Shares.Sum(share => share.Total);
            var share = totalMass == 0m ? 0m : ladderMass / totalMass;
            var families = MaxConsecutiveByFamily(run.Sequence);
            var worst = families.OrderByDescending(pair => pair.Value).FirstOrDefault();
            var ladderRun = MaxConsecutiveLadder(run.Sequence);
            var ladderBeats = run.Sequence.Count(IsLadder);
            var distinctNonLadder = run.Sequence
                .Where(storyletId => !IsLadder(storyletId))
                .Distinct(StringComparer.Ordinal)
                .Count();
            lines.Add(
                $"seed {run.Seed}: completed={run.Completed} share={share:P2} rungs={rungs} "
                + $"ladderBeats={ladderBeats}/{run.Sequence.Count} "
                + $"ladderRun={ladderRun} distinctNonLadder={distinctNonLadder} "
                + $"worstTagFamily={worst.Key}:{worst.Value} sequence={string.Join("|", run.Sequence)}");
            var ladderSteps = run.Shares
                .Select((entry, index) => (entry, index))
                .Where(item => item.entry.Ladder > 0m)
                .Select(item => $"#{item.index + 1}={item.entry.Ladder / item.entry.Total:P2}[{string.Join(",", item.entry.LadderRows)}]")
                .ToList();
            if (ladderSteps.Count > 0)
            {
                lines.Add("  ladder share by beat: " + string.Join(" ", ladderSteps));
            }
        }

        return string.Join("\n", lines);
    }

    private static bool IsLadder(string storyletId)
        => storyletId.StartsWith("ladder.", StringComparison.Ordinal);

    private static int MaxConsecutiveLadder(IReadOnlyList<string> sequence)
    {
        var longest = 0;
        var current = 0;
        foreach (var storyletId in sequence)
        {
            current = IsLadder(storyletId) ? current + 1 : 0;
            if (current > longest)
            {
                longest = current;
            }
        }

        return longest;
    }

    /// <summary>
    /// A FAMILY is the storylet's tag set — exactly the unit the removed recency penalty keyed on: every ladder rung
    /// carries <c>ladder</c>/<c>agenda:intimacy</c>, every world beat <c>content:world</c>, each theme family its own
    /// <c>theme:*</c>/<c>content:theme</c> pair, and each ordinary agenda beat its own <c>agenda:*</c> tag. The longest run
    /// of consecutive beats from one family is what the acceptance bounds.
    /// </summary>
    private static IReadOnlyList<KeyValuePair<string, int>> MaxConsecutiveByFamily(IReadOnlyList<string> sequence)
    {
        var longest = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var current = new SortedDictionary<string, int>(StringComparer.Ordinal);
        foreach (var storyletId in sequence)
        {
            var family = Family(storyletId);
            foreach (var known in current.Keys.ToList())
            {
                if (!string.Equals(known, family, StringComparison.Ordinal))
                {
                    current[known] = 0;
                }
            }

            current.TryGetValue(family, out var run);
            current[family] = run + 1;
            longest.TryGetValue(family, out var best);
            if (current[family] > best)
            {
                longest[family] = current[family];
            }
        }

        return longest.ToList();
    }

    private static readonly Lazy<IReadOnlyDictionary<string, string>> Families = new(LoadFamilies);

    private static IReadOnlyDictionary<string, string> LoadFamilies()
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        var families = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var file in Directory.GetFiles(directory, "*.md"))
        {
            var payload = File.ReadLines(file).First(line => line.StartsWith("{\"", StringComparison.Ordinal));
            using var document = JsonDocument.Parse(payload);
            var tags = document.RootElement
                .GetProperty("tags")
                .EnumerateArray()
                .Select(tag => tag.GetString()!)
                .Order(StringComparer.Ordinal);
            families[Path.GetFileNameWithoutExtension(file)] = string.Join(",", tags);
        }

        return families;
    }

    private static string Family(string storyletId)
        => Families.Value.TryGetValue(storyletId, out var family) ? family : storyletId;

    private static ScenarioSetup WithSecondOtherMan(ScenarioSetup setup)
    {
        var wife = setup.Cast.Single(member => member.Role == DramaRoles.Wife).AgentId;
        var husband = setup.Cast.Single(member => member.Role == DramaRoles.Husband).AgentId;
        var dean = setup.Cast.First(member => DramaRoles.IsOtherMan(member.Role)).AgentId;
        var cast = setup.Cast
            .Append(new CastMember(SamAgent, "Sam", "char.dean", DramaRoles.Other, CastControl.Engine, true, []))
            .ToList();
        var pairs = setup.Pairs
            .Append(new PairDefinition(wife, SamAgent, null, []))
            .Append(new PairDefinition(husband, SamAgent, null, []))
            .Append(new PairDefinition(dean, SamAgent, null, []))
            .ToList();
        var presence = setup.StartPresence.Append(new Presence(SamAgent, "living-room")).ToList();
        return setup with { Cast = cast, Pairs = pairs, StartPresence = presence };
    }

    private static async Task<RunMeasurement> RunOneAsync(long seed)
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
                new Character { Id = SamAgent, Name = "Sam" },
                new Character { Id = KenAgent, Name = "Ken", IsPersona = true },
            
                
                new Character { Id = "28d673b0-88ce-4932-a99e-65c5b4957412", Name = "Sam" },],
        };
        var options = await DramaSessionCreation.LoadOptionsAsync(db.Catalog, scenario);
        var setup = await DramaSessionCreation.LoadActiveSetupAsync(db.Catalog, options.ScenarioId);
        var twoManSetup = WithSecondOtherMan(setup);
        var settings = DramaSessionCreation.BuildSettings(
            options,
            options.TendencyInfluence.Value,
            options.CrossingPropensityScale.Value,
            options.IntensityFloor.Value,
            options.IntensityCeiling.Value,
            intensityPin: null,
            options.Tendencies,
            new List<DramaCastControlOption>(options.AgentControl)
            {
                new(SamAgent, "Sam", AgentControl.Engine, DramaOptionSource.Scenario),
            },
            KenAgent,
            arrangement: "none",
            GenesisMode.AutoAccept,
            autoPlay: false);

        var sessions = new SessionService(db.PersistenceOptions, NullLogger<SessionService>.Instance);
        var created = await DramaSessionCreation.CreateAsync(
            sessions, db.Sessions, ScenarioId, "The Party", KenAgent, "Ken", settings, seed,
            JsonSerializer.Serialize(twoManSetup, DramaJson.Options));
        var harness = FirstRunFixture.BuildService(
            db,
            genesisProposal: TwoManProposal,
            extractionScript: FirstRunFixture.PrologueThenOrdinaryExtraction,
            projectorOverride: new NoOpProjector());
        await harness.Service.AutoAcceptGenesisAsync(created.SessionId);

        var prologue = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(created.SessionId));
        Assert.True(prologue.Status == DramaStepStatus.Committed, $"{prologue.FailureCode}: {prologue.FailureMessage}");

        var sequence = new List<string>(BeatsPerSeed);
        var shares = new List<(decimal Ladder, decimal Total, IReadOnlyList<string> LadderRows)>(BeatsPerSeed);
        var reports = new List<string>(BeatsPerSeed);
        var completed = false;
        for (var beat = 0; beat < BeatsPerSeed; beat++)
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

            var report = JsonSerializer.Deserialize<EligibilityReport>(journal.EligibilityJson!, DramaJson.Options);
            Assert.NotNull(report);
            var ladder = 0m;
            var total = 0m;
            var ladderRows = new List<string>();
            foreach (var candidate in report!.Candidates)
            {
                if (!candidate.Eligible || candidate.Salience <= 0m)
                {
                    continue;
                }

                total += candidate.Salience;
                if (IsLadder(candidate.StoryletId))
                {
                    ladder += candidate.Salience;
                    ladderRows.Add(candidate.StoryletId);
                }
            }

            shares.Add((ladder, total, ladderRows));

            // An arc at rest in a basin schedules the closing; the closing step completes the session. Stop there:
            // there is no next beat to measure.
            if (step.SessionCompleted)
            {
                completed = true;
                break;
            }
        }

        return new RunMeasurement(seed, completed, sequence, shares, reports);
    }

    private sealed record RunMeasurement(
        long Seed,
        bool Completed,
        IReadOnlyList<string> Sequence,
        IReadOnlyList<(decimal Ladder, decimal Total, IReadOnlyList<string> LadderRows)> Shares,
        IReadOnlyList<string> Reports);

    private sealed class NoOpProjector : IDramaStepProjector
    {
        public Task<DramaProjectionResult> ProjectAsync(
            DramaProjectionRequest request,
            CancellationToken cancellationToken = default)
            => Task.FromResult(DramaProjectionResult.Projected(null));
    }
}
