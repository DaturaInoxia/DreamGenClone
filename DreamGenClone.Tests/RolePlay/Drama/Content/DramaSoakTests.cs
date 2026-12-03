using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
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
/// The SOAK: the operator kept finding one rejection cause per live session, because a rejected step ends the session.
/// This plays many ordinary sessions on the REAL pack through the REAL orchestrator with a deterministic scripted render
/// and extractor - the same doubles the existing long-run measurement tests use (<c>FirstRunFixture.BuildService</c>,
/// <c>ScriptedCompletionClient</c>, <c>CheckConfirmingExtractionClient</c>; no model is called) - and reports EVERY step
/// that did not commit with its full rejection reason, grouped into one ranked table.
/// <para>
/// Unlike the pacing measurements it does NOT retire the arc recognizers: the arcs are active, so a session's real
/// state-driven completion path (all arc instances at rest in a basin, or the timeline's end) is exercised and a run can
/// end <c>Completed</c>.
/// </para>
/// <para>
/// The doubles are scripts, and a script that always confirms every planned check can never reject: run alone on all
/// twenty seeds it commits every beat it plays and prints an empty cause table. That is a real measurement - the engine
/// raises no rejection of its own on ordinary play - but it says nothing about the causes the live sessions died of. So
/// the seed set is played against several deterministic MODEL BEHAVIOURS, each one an existing double or an existing
/// scripted answer, because every live rejection is a difference between what the writer wrote and what the
/// extractor/verifier read:
/// <list type="bullet">
/// <item><see cref="SoakProfile.Confirm"/> - the long-run measurement doubles: the extractor confirms every planned
/// check. The baseline for "the models behave".</item>
/// <item><see cref="SoakProfile.SilentExtractor"/> - the live failure's extraction answer (session
/// <c>adfcc9a2</c>): the prose is there but the extractor reports no fact, so a <c>lands</c> check goes unconfirmed.
/// Since the 2026-11-10 amendment the miss is a withheld deviation, not a rejection: the run must keep playing.</item>
/// <item><see cref="SoakProfile.MalformedExtraction"/> - the extractor answers with something that is not the JSON the
/// role requires, twice: the engine's one repair re-ask is exhausted and the answer is unreadable. Since the same
/// amendment that is silence, not <c>DRAMA-EXT-001</c> at stage extraction, so a run must no longer die at step 2.</item>
/// </list>
/// </para>
/// <para>
/// The test always passes: a rejection is a measurement, not a test failure. It asserts only that every requested run
/// produced a record, so a broken soak fails instead of printing a plausible-looking empty table. The report goes to
/// <see cref="ITestOutputHelper"/>; run it with
/// <c>dotnet test --filter "FullyQualifiedName~DramaSoakTests" --logger "console;verbosity=detailed"</c>.
/// </para>
/// </summary>
public sealed class DramaSoakTests
{
    private readonly ITestOutputHelper _output;

    public DramaSoakTests(ITestOutputHelper output)
    {
        _output = output;
    }

    /// <summary>
    /// Twenty seeds is the starting sample: enough to meet the distinct first-rejection causes a handful of live sessions
    /// would have shown one at a time, and still fast because every model call is a double. The seed is the run
    /// dimension; the profile is the model-behaviour dimension and is assigned by index below.
    /// </summary>
    private static readonly long[] SoakSeeds =
        [2, 15, 33, 6, 7, 11, 19, 23, 27, 31, 37, 41, 43, 47, 53, 59, 61, 67, 71, 73];

    private const int BeatsPerSeed = 40;

    [Fact]
    public async Task TwentySeeds_FortyBeats_ReportEveryRejectionCause()
    {
        var report = await DramaSoak.RunAsync(SoakSeeds, BeatsPerSeed);

        _output.WriteLine(report.Render());

        // A measurement, not an assertion: the soak's findings never fail the suite. This only proves the run happened.
        Assert.Equal(SoakSeeds.Length, report.Runs.Count);
        Assert.All(report.Runs, run => Assert.NotEmpty(run.SessionId));
    }
}

// ---------------------------------------------------------------------------------------------------------------------
// The soak runner. Test-only: it composes the existing fixture and doubles and never touches a model or the network.
// ---------------------------------------------------------------------------------------------------------------------

/// <summary>How one soak run ended.</summary>
internal enum SoakTermination
{
    /// <summary>The closing step committed: the session reached <c>Completed</c>.</summary>
    Completed,

    /// <summary>Every draw at one step rejected: the run cannot move past it.</summary>
    Stuck,

    /// <summary>The beat budget ran out with the session still in play.</summary>
    BeatCap,

    /// <summary>The orchestrator threw outside the journaled-rejection path.</summary>
    Error,
}

/// <summary>The deterministic model behaviour one run is played against.</summary>
internal enum SoakProfile
{
    /// <summary>The long-run measurement doubles: the extractor confirms every planned check.</summary>
    Confirm,

    /// <summary>
    /// The live failure's extraction answer: the prose is there, the extractor reports no fact. A <c>lands</c> outcome
    /// goes unconfirmed and - since ARCHITECTURE-V2 section 14's 2026-11-10 amendment - is a withheld deviation, not a
    /// rejection.
    /// </summary>
    SilentExtractor,

    /// <summary>
    /// The extractor answers with something that is not the JSON the role requires, twice. The one repair is exhausted
    /// and - since the same amendment - the step treats the answer as silence, journals the unusable record, and commits
    /// with any planned <c>lands</c> outcome withheld.
    /// </summary>
    MalformedExtraction,

    /// <summary>
    /// A writer who moves people around the house: the extractor still confirms every planned check, and additionally
    /// reports a prose-originated <c>moved</c> fact for the wife every few beats (ARCHITECTURE-V2 section 16.1 rule 4).
    /// This is the profile that answers "do the state's locations follow the prose?", so its run carries the location
    /// table.
    /// </summary>
    WriterMoves,
}

/// <summary>One violation of one non-committing step, unpacked from the journal into the vocabulary the report ranks.</summary>
internal sealed record SoakViolation(
    string AgentId,
    string Class,
    string Kind,
    string? FactTypeId,
    string Detail);

/// <summary>One step that did not commit, with everything needed to reproduce and rank its cause.</summary>
internal sealed record SoakRejection(
    long Seed,
    string SessionId,
    int StepIndex,
    int Attempt,
    string? StoryletId,
    string Code,
    string Stage,
    string Message,
    IReadOnlyList<SoakViolation> Violations,
    bool Repeated);

/// <summary>
/// One beat's recorded place and the cast's locations after it (ARCHITECTURE-V2 section 16.1 acceptance): the plan's
/// scene location and where each agent stood once the beat committed. The soak prints this table for its first run, which
/// is the real pack, so the defect session 2922374f's shape (three characters pinned in one room for twelve beats) is
/// visible or visibly gone.
/// </summary>
internal sealed record SoakBeatLocation(
    int StepIndex,
    string StoryletId,
    string SceneLocationId,
    IReadOnlyList<string> Agents);

/// <summary>One <c>DramaCastIsolated</c> warning a run emitted: which principal, where, and for how many beats.</summary>
internal sealed record SoakIsolationWarning(
    int StepIndex,
    string AgentId,
    string DisplayName,
    string LocationId,
    int ConsecutiveBeats,
    bool AtLeast);

/// <summary>The per-run record: the beat sequence, every rejection, how it ended, and the extraction-fact counts.</summary>
internal sealed record SoakRun(
    long Seed,
    SoakProfile Profile,
    string SessionId,
    SoakTermination Termination,
    IReadOnlyList<string> Beats,
    IReadOnlyList<SoakRejection> Rejections,
    int ExtractionSteps,
    int ZeroFactSteps,
    int NonLandingZeroFactSteps,
    IReadOnlyList<int> FactCounts,
    string? ErrorMessage,
    IReadOnlyList<SoakBeatLocation>? BeatLocations = null,
    IReadOnlyList<int>? EligibleCounts = null,
    IReadOnlyList<SoakIsolationWarning>? IsolationWarnings = null,
    IReadOnlyList<string>? CrossingFacts = null);

/// <summary>The ranked report the test prints.</summary>
internal sealed record SoakReport(IReadOnlyList<SoakRun> Runs, int Beats, TimeSpan Elapsed, TimeSpan SeedTime)
{
    private sealed record CauseKey(string Code, string Stage, string Class, string Kind, string FactTypeId);

    private sealed record CauseRow(
        CauseKey Key,
        int Count,
        IReadOnlyList<long> Seeds,
        IReadOnlyList<SoakProfile> Profiles,
        SoakRejection Example);

    public string Render()
    {
        var text = new StringBuilder(32 * 1024);
        var rejections = Runs.SelectMany(run => run.Rejections).ToList();
        var committedBeats = Runs.Sum(run => run.Beats.Count);

        text.AppendLine("=== DRAMA SOAK: REAL PACK, DETERMINISTIC DOUBLES ===");
        text.AppendLine(
            $"{Runs.Count} seeds x {Beats} beats   played {committedBeats} committed beat(s)   "
            + $"wall {Elapsed.TotalSeconds:0.0}s (one pack seeding {SeedTime.TotalSeconds:0.0}s, play "
            + $"{Elapsed.TotalSeconds - SeedTime.TotalSeconds:0.0}s)");
        text.AppendLine("pack: content/drama (arc recognizers ACTIVE: the real completion path is exercised)");
        text.AppendLine(
            "doubles: ScriptedCompletionClient scene render + scripted verifier pass + the extraction answer of the "
            + "profile (no model, no network)");
        text.AppendLine();

        AppendProfiles(text);
        AppendTerminations(text);
        AppendCrossings(text);
        AppendLocations(text);
        AppendCauses(text, rejections);
        AppendKinds(text);
        AppendFacts(text);
        AppendEligibility(text);
        AppendIsolation(text);
        AppendRuns(text);
        return text.ToString();
    }

    private void AppendProfiles(StringBuilder text)
    {
        text.AppendLine("--- MODEL BEHAVIOURS (profiles; deterministic doubles, one per seed group) ---");
        foreach (var profile in Enum.GetValues<SoakProfile>())
        {
            var runs = Runs.Where(run => run.Profile == profile).ToList();
            if (runs.Count == 0)
            {
                continue;
            }

            var beats = runs.Sum(run => run.Beats.Count);
            var rejections = runs.Sum(run => run.Rejections.Count);
            var completed = runs.Count(run => run.Termination == SoakTermination.Completed);
            var stuck = runs.Count(run => run.Termination == SoakTermination.Stuck);
            var cap = runs.Count(run => run.Termination == SoakTermination.BeatCap);
            var failed = runs.Count(run => run.Termination == SoakTermination.Error);
            text.AppendLine(
                $"{Fit(profile.ToString(), 20)} {runs.Count,3} run(s)  beats {beats,4}  rejections {rejections,3}  "
                + $"Completed {completed}  Stuck {stuck}  BeatCap {cap}  Error {failed}  "
                + $"seeds: {string.Join(", ", runs.Select(run => run.Seed))}");
        }

        text.AppendLine();
    }

    private void AppendTerminations(StringBuilder text)
    {
        text.AppendLine("--- TERMINATION (how each run ended) ---");
        var completed = Runs.Count(run => run.Termination == SoakTermination.Completed);
        text.AppendLine(
            $"Completed  {completed,3} of {Runs.Count}  ({Percent(completed, Runs.Count)})"
            + Seeds(Runs.Where(run => run.Termination == SoakTermination.Completed)));

        foreach (var termination in new[]
                 {
                     SoakTermination.Stuck, SoakTermination.BeatCap, SoakTermination.Error,
                 })
        {
            var count = Runs.Count(run => run.Termination == termination);
            text.AppendLine(
                $"{Fit(termination.ToString(), 10)} {count,3} of {Runs.Count}  ({Percent(count, Runs.Count)})"
                + Seeds(Runs.Where(run => run.Termination == termination)));
        }

        text.AppendLine();
    }

    /// <summary>
    /// How often a line is actually crossed. The crossing rate is the acceptance the crossover task asks for: the
    /// termination table says whether a night finished, this table says whether anything happened in it. Counted from
    /// the committed crossing facts (<see cref="CrossingFactTypes"/>), per profile and overall, as runs with at least
    /// one crossing and as crossing beats per 100 committed beats.
    /// </summary>
    private void AppendCrossings(StringBuilder text)
    {
        text.AppendLine("--- CROSSINGS (committed crossing facts; how often a line is actually crossed) ---");
        var allBeats = Runs.Sum(run => run.Beats.Count);
        var allRuns = Runs.Count;
        var allRunsWithCrossing = Runs.Count(run => run.CrossingFacts is { Count: > 0 });
        var allCrossingSteps = Runs.Sum(run => run.CrossingFacts?.Count ?? 0);
        foreach (var profile in Enum.GetValues<SoakProfile>())
        {
            var runs = Runs.Where(run => run.Profile == profile).ToList();
            if (runs.Count == 0)
            {
                continue;
            }

            var beats = runs.Sum(run => run.Beats.Count);
            var withCrossing = runs.Count(run => run.CrossingFacts is { Count: > 0 });
            var crossingSteps = runs.Sum(run => run.CrossingFacts?.Count ?? 0);
            var byType = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (var fact in runs.SelectMany(run => run.CrossingFacts ?? []))
            {
                byType.TryGetValue(fact, out var count);
                byType[fact] = count + 1;
            }

            text.AppendLine(
                $"{Fit(profile.ToString(), 20)} runs with a crossing {withCrossing,3}/{runs.Count,-3} "
                + $"({Percent(withCrossing, runs.Count)})   crossing beats {crossingSteps,3}/{beats,-4} "
                + $"({Percent(crossingSteps, beats)})   "
                + (byType.Count == 0
                    ? "types: none"
                    : "types: " + string.Join(", ", byType.Select(pair => $"{pair.Key}={pair.Value}"))));
        }

        text.AppendLine(
            $"{Fit("all profiles", 20)} runs with a crossing {allRunsWithCrossing,3}/{allRuns,-3} "
            + $"({Percent(allRunsWithCrossing, allRuns)})   crossing beats {allCrossingSteps,3}/{allBeats,-4} "
            + $"({Percent(allCrossingSteps, allBeats)})");
        text.AppendLine();
    }

    private void AppendLocations(StringBuilder text)
    {
        var run = Runs.FirstOrDefault(candidate => candidate.BeatLocations is { Count: > 0 });
        if (run?.BeatLocations is null)
        {
            return;
        }

        text.AppendLine("--- LOCATION TABLE (the WriterMoves run; ARCHITECTURE-V2 section 16.1 acceptance) ---");
        text.AppendLine(
            $"seed {run.Seed}: each beat's recorded scene location and the cast's location once it committed");
        text.AppendLine("step  storylet                 scene         cast");
        foreach (var beat in run.BeatLocations)
        {
            text.AppendLine(
                $"{beat.StepIndex,4}  {Fit(beat.StoryletId, 24)} {Fit(beat.SceneLocationId, 13)} "
                + string.Join(", ", beat.Agents));
        }

        var distinctPlaces = run.BeatLocations
            .SelectMany(beat => beat.Agents)
            .Select(agent => agent[(agent.IndexOf('@') + 1)..])
            .Distinct(StringComparer.Ordinal)
            .ToList();
        text.AppendLine(
            "places the cast occupied during the run: " + string.Join(", ", distinctPlaces)
            + (distinctPlaces.Count <= 1
                ? "  (ONE place: the defect's freeze shape is still possible)"
                : "  (more than one: the freeze is gone)"));
        text.AppendLine();
    }

    private void AppendCauses(StringBuilder text, IReadOnlyList<SoakRejection> rejections)
    {
        // One rejection can carry several violations. Each DISTINCT cause within a rejection counts once, so the counts
        // answer "how many steps did this reject" rather than "how much text did it produce".
        var buckets = new Dictionary<CauseKey, List<SoakRejection>>();
        foreach (var rejection in rejections)
        {
            if (rejection.Violations.Count == 0)
            {
                Add(new CauseKey(rejection.Code, rejection.Stage, "none", "noViolation", "none"), rejection);
            }

            var seen = new HashSet<CauseKey>();
            foreach (var violation in rejection.Violations)
            {
                var key = new CauseKey(
                    rejection.Code,
                    rejection.Stage,
                    violation.Class,
                    violation.Kind,
                    violation.FactTypeId ?? "none");
                if (seen.Add(key))
                {
                    Add(key, rejection);
                }
            }
        }

        var profilesBySeed = Runs.ToDictionary(run => run.Seed, run => run.Profile);
        var rows = buckets
            .Select(pair => new CauseRow(
                pair.Key,
                pair.Value.Count,
                pair.Value.Select(rejection => rejection.Seed).Distinct().Order().ToList(),
                pair.Value.Select(rejection => profilesBySeed[rejection.Seed]).Distinct().ToList(),
                pair.Value[0]))
            .OrderByDescending(row => row.Count)
            .ThenBy(row => row.Key.Code, StringComparer.Ordinal)
            .ThenBy(row => row.Key.Class, StringComparer.Ordinal)
            .ThenBy(row => row.Key.Kind, StringComparer.Ordinal)
            .ThenBy(row => row.Key.FactTypeId, StringComparer.Ordinal)
            .ToList();

        text.AppendLine(
            $"--- RANKED REJECTION CAUSES ({rejections.Count} non-committing step(s), {rows.Count} distinct cause(s)) ---");
        text.AppendLine(
            "rank count seeds  profile(s)                      code           stage          class         kind                  factType");
        for (var index = 0; index < rows.Count; index++)
        {
            var row = rows[index];
            text.AppendLine(
                $"{index + 1,4} {row.Count,5} {row.Seeds.Count,5}  {Fit(string.Join("/", row.Profiles), 31)} "
                + $"{Fit(row.Key.Code, 14)} {Fit(row.Key.Stage, 14)} {Fit(row.Key.Class, 13)} "
                + $"{Fit(row.Key.Kind, 21)} {row.Key.FactTypeId}");
        }

        text.AppendLine();
        text.AppendLine("exact messages (one per cause; repeated draws collapse here, the per-run list shows every attempt):");
        for (var index = 0; index < rows.Count; index++)
        {
            var row = rows[index];
            var example = row.Example;
            text.AppendLine(
                $"  [{index + 1}] seed {example.Seed} ({string.Join("/", row.Profiles)}) step {example.StepIndex} "
                + $"attempt {example.Attempt} storylet {example.StoryletId ?? "?"} "
                + $"({row.Key.Code} at stage {row.Key.Stage}):");
            foreach (var line in Wrap(example.Message, 116))
            {
                text.AppendLine("      " + line);
            }
        }

        if (rows.Count == 0)
        {
            text.AppendLine("  (none: every played step committed)");
        }

        text.AppendLine();
        return;

        void Add(CauseKey key, SoakRejection rejection)
        {
            if (!buckets.TryGetValue(key, out var list))
            {
                list = [];
                buckets[key] = list;
            }

            list.Add(rejection);
        }
    }

    private void AppendKinds(StringBuilder text)
    {
        text.AppendLine("--- VIOLATION KINDS SEEN (every violation of every non-committing step) ---");
        var kinds = new SortedDictionary<string, int>(StringComparer.Ordinal);
        foreach (var violation in Runs.SelectMany(run => run.Rejections).SelectMany(rejection => rejection.Violations))
        {
            kinds.TryGetValue(violation.Kind, out var count);
            kinds[violation.Kind] = count + 1;
        }

        if (kinds.Count == 0)
        {
            text.AppendLine("(none)");
        }

        foreach (var pair in kinds.OrderByDescending(pair => pair.Value).ThenBy(pair => pair.Key, StringComparer.Ordinal))
        {
            text.AppendLine($"{pair.Value,5}  {pair.Key}");
        }

        text.AppendLine();
    }

    private void AppendFacts(StringBuilder text)
    {
        text.AppendLine(
            "--- ZERO-FACT STEPS (committed steps whose synchronous extraction reported no load-bearing fact) ---");
        foreach (var profile in Enum.GetValues<SoakProfile>())
        {
            var runs = Runs.Where(run => run.Profile == profile).ToList();
            if (runs.Count == 0)
            {
                continue;
            }

            var extractionSteps = runs.Sum(run => run.ExtractionSteps);
            var zero = runs.Sum(run => run.ZeroFactSteps);
            var nonLanding = runs.Sum(run => run.NonLandingZeroFactSteps);
            var counts = runs.SelectMany(run => run.FactCounts).ToList();
            var mean = counts.Count == 0 ? 0m : counts.Sum() / (decimal)counts.Count;
            text.AppendLine(
                $"{Fit(profile.ToString(), 20)} extraction steps {extractionSteps,4}   mean facts/step {mean:0.00}   "
                + $"0 facts {zero,4} ({Percent(zero, extractionSteps)})   "
                + $"1 fact {counts.Count(count => count == 1),4}   "
                + $"2 facts {counts.Count(count => count == 2),4}   "
                + $"3+ {counts.Count(count => count >= 3),4}");
            text.AppendLine(
                $"{Fit(string.Empty, 20)} of those 0-fact commits, {nonLanding} resolved a decided NON-LANDING branch "
                + "(they commit only under the 'only a lands outcome needs confirmation' rule)");
        }

        text.AppendLine();
    }

    /// <summary>
    /// The starvation metric (ARCHITECTURE-V2 section 16.1 rule 4): the mean number of eligible candidates per committed
    /// step, per profile. A state that leaves the principals off stage keeps every cast candidate ineligible, so this
    /// number collapses toward the ambient floor; the live defect session had 82 of about 116 candidates failing
    /// <c>presence:scene</c>.
    /// </summary>
    private void AppendEligibility(StringBuilder text)
    {
        text.AppendLine(
            "--- ELIGIBLE CANDIDATES PER COMMITTED STEP (mean; the starvation metric for presence) ---");
        var all = Runs.SelectMany(run => run.EligibleCounts ?? []).ToList();
        foreach (var profile in Enum.GetValues<SoakProfile>())
        {
            var counts = Runs.Where(run => run.Profile == profile)
                .SelectMany(run => run.EligibleCounts ?? [])
                .ToList();
            if (counts.Count == 0)
            {
                continue;
            }

            var mean = counts.Sum() / (decimal)counts.Count;
            text.AppendLine(
                $"{Fit(profile.ToString(), 20)} steps {counts.Count,4}   mean eligible/step {mean:0.00}   "
                + $"min {counts.Min(),3}   max {counts.Max(),3}");
        }

        if (all.Count > 0)
        {
            var mean = all.Sum() / (decimal)all.Count;
            text.AppendLine(
                $"{Fit("all profiles", 20)} steps {all.Count,4}   mean eligible/step {mean:0.00}   "
                + $"min {all.Min(),3}   max {all.Max(),3}");
        }

        text.AppendLine();
    }

    /// <summary>
    /// FIX 2's measurement: how often the present-but-isolated guard fired. The warning names a principal who has been on
    /// stage, alone among the principals, for more than three consecutive beats - the party continuing around someone the
    /// story left in a side room. This is the real measure of how often a principal is stranded, and - with Fix 1 in the
    /// pack - how often the approach beats fail to bring him back.
    /// </summary>
    private void AppendIsolation(StringBuilder text)
    {
        text.AppendLine(
            "--- ISOLATION WARNINGS (DramaCastIsolated: a principal on stage but alone for more than 3 consecutive beats) ---");
        var warnings = Runs.SelectMany(run => run.IsolationWarnings ?? []).ToList();
        var firing = Runs.Count(run => (run.IsolationWarnings?.Count ?? 0) > 0);
        var beats = Runs.Sum(run => run.Beats.Count);
        text.AppendLine(
            $"{firing} of {Runs.Count} run(s) emitted {warnings.Count} warning(s) across {beats} committed beat(s)"
            + (beats == 0 ? "." : $" ({warnings.Count * 100m / beats:0.0}% of beats)"));

        // Who is being stranded, and for how long: a warning is emitted on every beat past the threshold, so the
        // per-agent numbers say BOTH how many beats warned and how long the longest strand was.
        foreach (var agent in warnings
                     .GroupBy(warning => warning.AgentId, StringComparer.Ordinal)
                     .OrderByDescending(group => group.Count())
                     .ThenBy(group => group.Key, StringComparer.Ordinal))
        {
            var name = agent.First().DisplayName;
            var places = agent.Select(warning => warning.LocationId).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal);
            var longest = agent.Max(warning => warning.ConsecutiveBeats);
            var runsWithAgent = Runs.Count(run => (run.IsolationWarnings ?? [])
                .Any(warning => string.Equals(warning.AgentId, agent.Key, StringComparison.Ordinal)));
            text.AppendLine(
                $"  {Fit(name, 8)} {agent.Key}  warnings {agent.Count(),4}  runs {runsWithAgent,3}  "
                + $"longest reported strand {longest,2}{(agent.Any(warning => warning.AtLeast) ? "+" : " ")} beat(s)  "
                + $"place(s) {string.Join(", ", places)}");
        }

        foreach (var run in Runs)
        {
            var runWarnings = run.IsolationWarnings;
            if (runWarnings is null || runWarnings.Count == 0)
            {
                continue;
            }

            var strands = runWarnings
                .Select(warning => $"{warning.DisplayName} step {warning.StepIndex} for {warning.ConsecutiveBeats}{(warning.AtLeast ? "+" : string.Empty)}")
                .ToList();
            text.AppendLine(
                $"seed {run.Seed,3}  {Fit(run.Profile.ToString(), 20)} beats {run.Beats.Count,3}  "
                + string.Join("; ", strands));
        }

        text.AppendLine();
    }

    private void AppendRuns(StringBuilder text)
    {
        text.AppendLine("--- PER RUN (beat sequence, and how the run ended) ---");
        foreach (var run in Runs)
        {
            text.AppendLine(
                $"seed {run.Seed,3}  {Fit(run.Profile.ToString(), 20)} {Fit(run.Termination.ToString(), 9)} "
                + $"beats {run.Beats.Count,3}  rejections {run.Rejections.Count}  extraction steps "
                + $"{run.ExtractionSteps}  zero-fact {run.ZeroFactSteps}  non-landing {run.NonLandingZeroFactSteps}"
                + $"  crossings {run.CrossingFacts?.Count ?? 0}"
                + (run.ErrorMessage is null ? string.Empty : $"  error: {run.ErrorMessage}"));
            text.AppendLine("    beats: " + (run.Beats.Count == 0 ? "(none)" : string.Join(" > ", run.Beats)));
            foreach (var rejection in run.Rejections)
            {
                var cause = rejection.Violations.Count == 0
                    ? "no violation"
                    : string.Join(", ", rejection.Violations.Select(violation => $"[{violation.Class}] {violation.Kind}"));
                text.AppendLine(
                    $"    rejected: step {rejection.StepIndex} attempt {rejection.Attempt} "
                    + $"{rejection.Code} at {rejection.Stage} storylet {rejection.StoryletId ?? "?"} ({cause})"
                    + (rejection.Repeated ? "  [redraw]" : string.Empty));
                foreach (var line in Wrap(rejection.Message, 112))
                {
                    text.AppendLine("        " + line);
                }
            }
        }
    }

    private static string Seeds(IEnumerable<SoakRun> runs)
    {
        var seeds = runs.Select(run => run.Seed.ToString(CultureInfo.InvariantCulture)).ToList();
        return seeds.Count == 0 ? string.Empty : "  seeds: " + string.Join(", ", seeds);
    }

    private static string Percent(int value, int total)
        => total == 0 ? "0.0%" : $"{value * 100m / total:0.0}%";

    private static string Fit(string value, int width)
        => value.Length >= width ? value[..width] : value.PadRight(width);

    private static IEnumerable<string> Wrap(string message, int width)
    {
        var remaining = message.ReplaceLineEndings(" ");
        while (remaining.Length > width)
        {
            var cut = remaining.LastIndexOf(' ', width);
            if (cut <= 0)
            {
                cut = width;
            }

            yield return remaining[..cut];
            remaining = remaining[cut..].TrimStart();
        }

        if (remaining.Length > 0)
        {
            yield return remaining;
        }
    }
}

/// <summary>
/// The deterministic soak driver: for each seed it creates one Party session (the same cast and settings the live
/// sessions use) on a pack that is seeded once, accepts genesis, plays the prologue, then plays ordinary beats until the
/// session completes, every draw at one step rejects, or the beat budget ends. Nothing here decides anything: it
/// observes.
/// </summary>
internal static class DramaSoak
{
    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";
    private const string ScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";
    private const string ExtractionEvent = "DramaExtractionResult";
    private const string StoryletSelectedEvent = "DramaStoryletSelected";
    private const string CheckResolvedEvent = "DramaCheckResolved";
    private const string IsolationEvent = "DramaCastIsolated";

    /// <summary>
    /// The fact types that mean a line was actually crossed, not merely charged. <c>intimacy-step</c> is the escalation
    /// ladder's landed rung, <c>forbidden-touch</c> a physical transgression, <c>betrayal-committed</c> the affair act,
    /// <c>encounter-completed</c> a consummated encounter, and <c>resistance-breaks</c> the wife allowing what she was
    /// resisting. A committed step carrying any of these is a crossing beat; the soak reports how often one happens so
    /// the crossover work can be measured on real play, not only on the driven acceptance.
    /// </summary>
    private static readonly HashSet<string> CrossingFactTypes = new(StringComparer.Ordinal)
    {
        "intimacy-step",
        "forbidden-touch",
        "betrayal-committed",
        "encounter-completed",
        "resistance-breaks",
    };

    /// <summary>The crossing fact types committed by one step, read from its <c>DramaFactCommitted</c> events.</summary>
    private static IReadOnlyList<string> CrossingFactsFor(FirstRunHarness harness, string stepId)
    {
        var facts = new List<string>();
        foreach (var record in harness.Sink.Events)
        {
            if (record.EventKind != "DramaFactCommitted"
                || !string.Equals(record.CorrelationId, stepId, StringComparison.Ordinal))
            {
                continue;
            }

            using var document = JsonDocument.Parse(record.MetadataJson);
            if (document.RootElement.TryGetProperty("factTypeId", out var type)
                && type.GetString() is { } factType
                && CrossingFactTypes.Contains(factType))
            {
                facts.Add(factType);
            }
        }

        return facts;
    }

    /// <summary>
    /// The engine draws new values for a retried step on purpose (T-S2-40: a retry draws on an attempt-mixed seed while
    /// attempt 1 is the session's own stream), so one failed draw is not "stuck": the same step is drawn up to three
    /// times before the run is declared unable to move past it. Every failed draw is recorded.
    /// </summary>
    private const int DrawsPerBeat = 3;

    /// <summary>
    /// The extraction script of the live failure: the prologue establishes its aspects, and every ordinary beat's
    /// extraction answer reports no fact at all. This is an existing scripted answer
    /// (<see cref="FirstRunFixture.ExtractionEmpty"/>), not a new double.
    /// </summary>
    private static readonly IReadOnlyList<string> SilentExtraction =
        [FirstRunFixture.AspectExtraction(FirstRunFixture.PrologueAspectCodes), FirstRunFixture.ExtractionEmpty];

    /// <summary>
    /// The extractor answering with prose instead of the JSON its role requires: the client re-asks once, the second
    /// answer is as unusable as the first, and the step cannot reconcile.
    /// </summary>
    private static readonly IReadOnlyList<string> MalformedExtraction =
        [FirstRunFixture.AspectExtraction(FirstRunFixture.PrologueAspectCodes), "I could not read this scene."];

    internal static async Task<SoakReport> RunAsync(IReadOnlyList<long> seeds, int beats)
    {
        ArgumentNullException.ThrowIfNull(seeds);
        var started = Stopwatch.StartNew();

        // One database and one pack seeding for the whole batch: the pack is global-scope and every session is its own
        // header, journal, and snapshot, so the runs cannot see each other and the seeding cost is paid once.
        var seedClock = Stopwatch.StartNew();
        await using var db = await DramaTestDb.CreateAsync();
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        var seeder = new DramaContentSeeder(
            db.Catalog, db.PackState, db.PersistenceOptions, NullLogger<DramaContentSeeder>.Instance);
        await seeder.SeedAsync(packDirectory);
        seedClock.Stop();

        var runs = new List<SoakRun>(seeds.Count);
        for (var index = 0; index < seeds.Count; index++)
        {
            runs.Add(await RunOneAsync(db, seeds[index], beats, ProfileFor(index)));
        }

        // The location table for the WriterMoves run: the profile whose extractor reports the prose's movements, so the
        // table answers section 16.1's acceptance question ("does the state follow the prose, and is each beat's recorded
        // place the one the plan says?") on the real pack without replaying every seed.
        var tableRun = runs.FirstOrDefault(run => run.Profile == SoakProfile.WriterMoves);
        if (tableRun is not null && tableRun.Beats.Count > 0)
        {
            var index = runs.IndexOf(tableRun);
            var replayer = new DreamGenClone.Web.Application.RolePlay.Drama.Journal.DramaReplayer(db.Journal);
            var locations = new List<SoakBeatLocation>();
            var steps = await db.Journal.LoadCommittedStepsAsync(tableRun.SessionId);
            foreach (var step in steps)
            {
                if (step.PlanJson is null)
                {
                    continue;
                }

                var plan = JsonSerializer.Deserialize<StepPlan>(step.PlanJson, DramaJson.Options);
                if (plan is null)
                {
                    continue;
                }

                var replay = await replayer.ReplayToAsync(tableRun.SessionId, step.StepIndex);
                var agents = replay.State.Agents.Values
                    .Select(agent => agent.AgentId + "@" + (agent.LocationId ?? "off-stage"))
                    .ToList();
                locations.Add(new SoakBeatLocation(step.StepIndex, plan.StoryletId, plan.SceneLocationId, agents));
            }

            runs[index] = runs[index] with { BeatLocations = locations };
        }

        started.Stop();
        return new SoakReport(runs, beats, started.Elapsed, seedClock.Elapsed);
    }

    /// <summary>
    /// The seed groups: the baseline first, then each recorded model behaviour. Keep the assignment deterministic so the
    /// same seeds always sample the same behaviour and one report can be compared with the next.
    /// </summary>
    private static SoakProfile ProfileFor(int index)
        => index switch
        {
            < 10 => SoakProfile.Confirm,
            < 17 => SoakProfile.SilentExtractor,
            < 19 => SoakProfile.MalformedExtraction,
            _ => SoakProfile.WriterMoves,
        };

    private static async Task<SoakRun> RunOneAsync(DramaTestDb db, long seed, int beats, SoakProfile profile)
    {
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
            GenesisMode.AutoAccept,
            autoPlay: false);
        var sessions = new SessionService(db.PersistenceOptions, NullLogger<SessionService>.Instance);
        var created = await DramaSessionCreation.CreateAsync(
            sessions, db.Sessions, ScenarioId, "The Party", KenAgent, "Ken", settings, seed);

        var harness = FirstRunFixture.BuildService(
            db,
            genesisProposal: PackSeedingTests.RealGenesisProposal,
            extractionScript: profile switch
            {
                SoakProfile.SilentExtractor => SilentExtraction,
                SoakProfile.MalformedExtraction => MalformedExtraction,
                SoakProfile.WriterMoves => FirstRunFixture.PrologueThenWriterMoves,
                _ => FirstRunFixture.PrologueThenOrdinaryExtraction,
            },
            projectorOverride: new SoakProjector());
        await harness.Service.AutoAcceptGenesisAsync(created.SessionId);

        var rejections = new List<SoakRejection>();
        var sequence = new List<string>();
        var factCounts = new List<int>();
        var eligibleCounts = new List<int>();
        var crossingFacts = new List<string>();
        var extractionSteps = 0;
        var nonLandingSteps = 0;
        var termination = SoakTermination.BeatCap;
        string? error = null;

        // The prologue is step 1 and plays through the same path, with the fixture's aspect-coverage extraction answer.
        // It is not one of the measured beats, but a prologue that failed would hide everything after it, so it is
        // reported as a rejection too.
        var prologue = await PlayAsync(harness, created.SessionId);
        if (IsFailed(prologue))
        {
            var (rejection, prologueError) = await DescribeAsync(db, harness, seed, created.SessionId, prologue);
            rejections.Add(rejection);
            return new SoakRun(
                seed, profile, created.SessionId, SoakTermination.Stuck, sequence, rejections, 0, 0, 0, factCounts,
                prologueError);
        }

        if (prologue.Result!.SessionCompleted)
        {
            return new SoakRun(
                seed, profile, created.SessionId, SoakTermination.Completed, sequence, rejections, 0, 0, 0, factCounts,
                null);
        }

        var committed = 0;
        while (committed < beats)
        {
            var advanced = false;
            for (var draw = 0; draw < DrawsPerBeat; draw++)
            {
                var attempt = await PlayAsync(harness, created.SessionId);
                if (IsFailed(attempt))
                {
                    var (rejection, rejectionError) = await DescribeAsync(
                        db, harness, seed, created.SessionId, attempt, repeated: draw > 0);
                    rejections.Add(rejection);
                    error ??= rejectionError;
                    continue;
                }

                var result = attempt.Result!;
                RecordBeat(
                    harness, result, sequence, factCounts, eligibleCounts, ref extractionSteps, ref nonLandingSteps);
                crossingFacts.AddRange(CrossingFactsFor(harness, result.StepId));
                committed++;
                advanced = true;

                if (result.SessionCompleted)
                {
                    termination = SoakTermination.Completed;
                }

                break;
            }

            if (termination == SoakTermination.Completed)
            {
                break;
            }

            if (!advanced)
            {
                termination = error is null ? SoakTermination.Stuck : SoakTermination.Error;
                break;
            }
        }

        var zero = factCounts.Count(count => count == 0);
        return new SoakRun(
            seed, profile, created.SessionId, termination, sequence, rejections, extractionSteps, zero,
            nonLandingSteps, factCounts, error, EligibleCounts: eligibleCounts,
            IsolationWarnings: IsolationWarnings(harness),
            CrossingFacts: crossingFacts);
    }

    /// <summary>Every <c>DramaCastIsolated</c> warning a run emitted, with the principal, place and streak it names.</summary>
    private static IReadOnlyList<SoakIsolationWarning> IsolationWarnings(FirstRunHarness harness)
    {
        var warnings = new List<SoakIsolationWarning>();
        foreach (var record in harness.Sink.Events)
        {
            if (record.EventKind != IsolationEvent)
            {
                continue;
            }

            using var document = JsonDocument.Parse(record.MetadataJson);
            var root = document.RootElement;
            if (!root.TryGetProperty("stepIndex", out var stepIndex)
                || stepIndex.ValueKind != JsonValueKind.Number
                || !root.TryGetProperty("agents", out var agents)
                || agents.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            foreach (var agent in agents.EnumerateArray())
            {
                warnings.Add(new SoakIsolationWarning(
                    stepIndex.GetInt32(),
                    agent.GetProperty("agentId").GetString() ?? "?",
                    agent.GetProperty("displayName").GetString() ?? "?",
                    agent.GetProperty("locationId").GetString() ?? "?",
                    agent.GetProperty("consecutiveBeats").GetInt32(),
                    agent.GetProperty("atLeast").GetBoolean()));
            }
        }

        return warnings;
    }

    private static bool IsFailed((DramaStepResult? Result, string? Error) attempt)
        => attempt.Error is not null || attempt.Result is { Status: DramaStepStatus.Failed };

    private static void RecordBeat(
        FirstRunHarness harness,
        DramaStepResult result,
        List<string> sequence,
        List<int> factCounts,
        List<int> eligibleCounts,
        ref int extractionSteps,
        ref int nonLandingSteps)
    {
        sequence.Add(StoryletOf(harness, result.StepId) ?? "unknown");

        // The selection's own report (the DramaStoryletSelected event carries the EligibilityReport): how many
        // candidates were eligible for the step that actually committed. This is the acceptance's starvation metric.
        if (EligibleCount(harness, result.StepId) is { } eligible)
        {
            eligibleCounts.Add(eligible);
        }

        // The synchronous extraction's own report: the fixture's double IS the extractor, so this is the exact count of
        // load-bearing facts it claimed for the step that then committed (not the branch-effect facts).
        var factCount = ExtractionFactCount(harness, result.StepId);
        if (factCount is { } count)
        {
            extractionSteps++;
            factCounts.Add(count);
        }

        // The rule's fingerprint: a step that committed with NO extracted fact while the plan had decided a non-landing
        // branch is one that the rule saved. Before it, that combination was outcomeUnconfirmed, and under the seeded
        // RejectStep policy for crossing/disclosure/perception it ended the session. Since the 2026-11-10 amendment an
        // unconfirmed LANDING branch commits too, with its effects withheld, so such a step commits without moving the
        // state its branch would have moved.
        if (factCount == 0 && HasNonLandingCheck(harness, result.StepId))
        {
            nonLandingSteps++;
        }
    }

    /// <summary>
    /// Whether the committed step resolved a check onto a NON-landing branch. The contract's convention (S2 resolves
    /// exactly two outcomes, the first is the landing one) makes "not the first outcome id" the non-landing branch, and
    /// the resolved check's own id is what the <c>DramaCheckResolved</c> event carries. A step that committed such a
    /// branch is a step that only commits because a decided non-landing branch needs no extraction confirmation.
    /// </summary>
    private static bool HasNonLandingCheck(FirstRunHarness harness, string stepId)
    {
        foreach (var record in harness.Sink.Events)
        {
            if (record.EventKind != CheckResolvedEvent
                || !string.Equals(record.CorrelationId, stepId, StringComparison.Ordinal))
            {
                continue;
            }

            using var document = JsonDocument.Parse(record.MetadataJson);
            if (document.RootElement.TryGetProperty("outcome", out var outcome)
                && outcome.GetString() is { } outcomeId
                && !string.Equals(outcomeId, "lands", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static async Task<(DramaStepResult? Result, string? Error)> PlayAsync(
        FirstRunHarness harness,
        string sessionId)
    {
        try
        {
            return (await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(sessionId)), null);
        }
        catch (Exception ex)
        {
            return (null, ex.GetType().Name + ": " + ex.Message);
        }
    }

    private static async Task<(SoakRejection Rejection, string? Error)> DescribeAsync(
        DramaTestDb db,
        FirstRunHarness harness,
        long seed,
        string sessionId,
        (DramaStepResult? Result, string? Error) attempt,
        bool repeated = false)
    {
        var code = attempt.Result?.FailureCode ?? "DRAMA-EXCEPTION";
        var stage = "unknown";
        var message = attempt.Error ?? attempt.Result?.FailureMessage ?? "(no message)";
        var stepIndex = attempt.Result?.StepIndex ?? -1;
        var stepId = attempt.Result?.StepId;
        DramaStepRecord? step = null;

        var steps = await db.Journal.LoadStepsAsync(sessionId);
        if (stepId is not null)
        {
            step = steps.LastOrDefault(candidate => string.Equals(candidate.StepId, stepId, StringComparison.Ordinal));
        }
        else
        {
            step = steps.Where(candidate => candidate.Status == DramaStepStatus.Failed)
                .OrderBy(candidate => candidate.StepIndex)
                .ThenBy(candidate => candidate.Attempt)
                .LastOrDefault();
            stepIndex = step?.StepIndex ?? stepIndex;
        }

        if (step?.FailureJson is { Length: > 0 } failureJson)
        {
            using var document = JsonDocument.Parse(failureJson);
            var root = document.RootElement;
            if (root.TryGetProperty("code", out var failureCode) && failureCode.GetString() is { } recordedCode)
            {
                code = recordedCode;
            }

            if (root.TryGetProperty("stage", out var failureStage) && failureStage.GetString() is { } recordedStage)
            {
                stage = recordedStage;
            }

            if (root.TryGetProperty("message", out var failureMessage)
                && failureMessage.GetString() is { Length: > 0 } recordedMessage)
            {
                message = recordedMessage;
            }
        }

        return (new SoakRejection(
            seed,
            sessionId,
            stepIndex,
            step?.Attempt ?? 1,
            StoryletOf(step) ?? StoryletOf(harness, step?.StepId),
            code,
            stage,
            message,
            ParseViolations(step?.VerificationJson),
            repeated),
            // A thrown failure that the engine journaled is a step REJECTION (the orchestrator journals the failed
            // attempt before rethrowing), not an unhandled error: the journal's code, stage, and message are the reason.
            // Only a throw with no journaled step is reported as an error.
            step is null ? attempt.Error : null);
    }

    /// <summary>
    /// Unpacks the journaled verification payload into the report's vocabulary. A rejection at the verification stage
    /// carries the attempts' violations; a rejection at reconciliation carries the reconciliation's violations plus the
    /// fact types it rejected, which is where a prose-originated fact's type is named.
    /// </summary>
    private static IReadOnlyList<SoakViolation> ParseViolations(string? verificationJson)
    {
        if (string.IsNullOrWhiteSpace(verificationJson))
        {
            return [];
        }

        using var document = JsonDocument.Parse(verificationJson);
        var root = document.RootElement;
        var violations = new List<SoakViolation>();

        if (root.TryGetProperty("reconciliation", out var reconciliation)
            && reconciliation.ValueKind == JsonValueKind.Object)
        {
            var rejectedFactTypes = new Dictionary<string, string>(StringComparer.Ordinal);
            if (reconciliation.TryGetProperty("rejected", out var rejected)
                && rejected.ValueKind == JsonValueKind.Array)
            {
                foreach (var fact in rejected.EnumerateArray())
                {
                    var agent = fact.TryGetProperty("agentId", out var agentElement) ? agentElement.GetString() : null;
                    var factType = fact.TryGetProperty("factTypeId", out var typeElement) ? typeElement.GetString() : null;
                    if (agent is not null && factType is not null)
                    {
                        rejectedFactTypes[agent] = factType;
                    }
                }
            }

            if (reconciliation.TryGetProperty("violations", out var reconciliationViolations))
            {
                Add(reconciliationViolations, rejectedFactTypes);
            }

            return violations;
        }

        if (root.TryGetProperty("attempts", out var attempts) && attempts.ValueKind == JsonValueKind.Array)
        {
            var last = attempts.EnumerateArray().LastOrDefault();
            if (last.ValueKind == JsonValueKind.Object
                && last.TryGetProperty("violations", out var attemptViolations))
            {
                Add(attemptViolations, new Dictionary<string, string>(StringComparer.Ordinal));
            }
        }

        return violations;

        void Add(JsonElement array, Dictionary<string, string> factTypes)
        {
            if (array.ValueKind != JsonValueKind.Array)
            {
                return;
            }

            foreach (var violation in array.EnumerateArray())
            {
                var agent = violation.TryGetProperty("agentId", out var agentElement)
                    ? agentElement.GetString() ?? "?"
                    : "?";
                var violationClass = violation.TryGetProperty("class", out var classElement)
                    ? classElement.GetString() ?? "unknown"
                    : "unknown";
                var evidence = violation.TryGetProperty("evidence", out var evidenceElement)
                    ? evidenceElement.GetString() ?? string.Empty
                    : string.Empty;
                var kind = VerificationKinds.TrySplit(evidence, out var splitKind, out var detail)
                    ? splitKind
                    : "unknown";
                factTypes.TryGetValue(agent, out var factType);
                violations.Add(new SoakViolation(agent, violationClass, kind, factType, detail));
            }
        }
    }

    /// <summary>
    /// The number of load-bearing facts the extraction reported for a committed step: the fixture's extraction event
    /// carries the exact list, so no summary text is parsed. <c>null</c> when the step had no extraction (a time skip).
    /// </summary>
    private static int? ExtractionFactCount(FirstRunHarness harness, string stepId)
    {
        var record = harness.Sink.Events.LastOrDefault(
            candidate => candidate.EventKind == ExtractionEvent
                && string.Equals(candidate.CorrelationId, stepId, StringComparison.Ordinal));
        if (record is null)
        {
            return null;
        }

        using var document = JsonDocument.Parse(record.MetadataJson);
        return document.RootElement.TryGetProperty("facts", out var facts)
            && facts.ValueKind == JsonValueKind.Array
            ? facts.GetArrayLength()
            : null;
    }

    /// <summary>
    /// The number of candidates the step's selection found eligible, read from the journaled <c>DramaStoryletSelected</c>
    /// event (its metadata is the DATA-MODEL 8 <c>EligibilityReport</c>). This is the starvation metric: a state that
    /// leaves the principals off stage keeps every cast candidate ineligible and this number near the ambient floor.
    /// </summary>
    private static int? EligibleCount(FirstRunHarness harness, string? stepId)
    {
        if (stepId is null)
        {
            return null;
        }

        foreach (var record in harness.Sink.Events)
        {
            if (record.EventKind != StoryletSelectedEvent
                || !string.Equals(record.CorrelationId, stepId, StringComparison.Ordinal))
            {
                continue;
            }

            using var document = JsonDocument.Parse(record.MetadataJson);
            if (!document.RootElement.TryGetProperty("candidates", out var candidates)
                || candidates.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            return candidates.EnumerateArray().Count(candidate =>
                candidate.TryGetProperty("eligible", out var eligible) && eligible.GetBoolean());
        }

        return null;
    }

    /// <summary>The storylet the step played, read from the plan the step journaled.</summary>
    private static string? StoryletOf(DramaStepRecord? step)
    {
        if (step?.PlanJson is not { Length: > 0 } planJson)
        {
            return null;
        }

        var plan = JsonSerializer.Deserialize<StepPlan>(planJson, DramaJson.Options);
        return plan?.StoryletId;
    }

    /// <summary>
    /// A failed step whose plan was never built still names the selected storylet in the debug event's eligibility
    /// report, which is what the per-run beat sequence needs to stay readable.
    /// </summary>
    private static string? StoryletOf(FirstRunHarness harness, string? stepId)
    {
        if (stepId is null)
        {
            return null;
        }

        var record = harness.Sink.Events.LastOrDefault(
            candidate => candidate.EventKind == StoryletSelectedEvent
                && string.Equals(candidate.CorrelationId, stepId, StringComparison.Ordinal));
        if (record is null)
        {
            return null;
        }

        using var document = JsonDocument.Parse(record.MetadataJson);
        return document.RootElement.TryGetProperty("drawn", out var drawn) ? drawn.GetString() : null;
    }

    private sealed class SoakProjector : IDramaStepProjector
    {
        public Task<DramaProjectionResult> ProjectAsync(
            DramaProjectionRequest request,
            CancellationToken cancellationToken = default)
            => Task.FromResult(DramaProjectionResult.Projected(null));
    }
}
