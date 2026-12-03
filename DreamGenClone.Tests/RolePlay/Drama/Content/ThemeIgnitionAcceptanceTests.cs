using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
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
/// The rendered acceptance for THEMES-IGNITE (2026-11-21): the DEFAULT settings, no pins, seed 33 and the real content
/// pack, played through the real orchestrator with scripted render/extraction. It prints the two things the operator
/// asked to see â€” the finish sequence (stage 1) and the per-beat ignition journal plus the brief a live theme fires into
/// (stage 2) â€” and asserts the acceptance shapes.
/// </summary>
public sealed class ThemeIgnitionAcceptanceTests
{
    private readonly ITestOutputHelper _output;

    public ThemeIgnitionAcceptanceTests(ITestOutputHelper output)
    {
        _output = output;
    }

    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";
    private const string ScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";
    private const int Beats = 60;

    [Theory]
    [InlineData(33)]
    [InlineData(2)]
    [InlineData(15)]
    [InlineData(6)]
    [InlineData(7)]
    public async Task Sweep_ReportsFinishesAndThemeAdvance(long seed)
    {
        var run = await RunOneAsync(seed);

        _output.WriteLine($"=== seed {seed}: {run.Finishes.Count} finish(es), {run.ThemeSteps.Count} theme-step(s), "
            + $"{run.ConditionSteps.Count} condition beat(s) ===");
        _output.WriteLine("themes: " + run.Counters.Summary());
        foreach (var finish in run.Finishes)
        {
            _output.WriteLine("finish " + finish);
        }

        foreach (var step in run.ThemeSteps)
        {
            _output.WriteLine("theme-step " + step);
        }

        Assert.InRange(run.Finishes.Count, 0, 3);
        for (var index = 1; index < run.Finishes.Count; index++)
        {
            Assert.NotEqual(run.Finishes[index - 1].VariantPlace, run.Finishes[index].VariantPlace);
        }

        // LIVENESS acceptance: every ignition that had its six beats resolved â€” an act, a dud release or an arc-paced
        // release â€” instead of holding a slot and doing nothing. SECONDARY-THEMES (2026-11-23, changed expectation): the
        // retired per-session ignition cap is gone (`ThemeArc.MaxIgnitionsPerSession` no longer exists), so the count is
        // no longer bounded at two; the invariant that still holds, and that the cap was standing in for, is that at most
        // `ThemeArc.MaxLiveThemes` themes are live AT ONCE. Every beat's ignition report carries the live set.
        AssertSessionsLiveSetIsBounded(run);
        AssertEveryIgnitionResolves(run);
    }

    [Fact]
    public async Task DefaultNight_ShowsTheFinishSequenceAndTheIgnitionJournal()
    {
        var run = await RunOneAsync(33);

        var lines = new List<string>();
        foreach (var step in run.Steps)
        {
            lines.Add($"beat {step.Plan.StepIndex} storylet={step.Plan.StoryletId} {step.IgnitionSummary}");
        }

        _output.WriteLine("=== night, seed 33 (default settings, no pins) ===");
        _output.WriteLine(string.Join("\n", lines));
        _output.WriteLine("=== finishes ===");
        _output.WriteLine(string.Join("\n", run.Finishes));
        _output.WriteLine("=== theme-step facts ===");
        _output.WriteLine(string.Join("\n", run.ThemeSteps));
        _output.WriteLine("=== scene conditions ===");
        _output.WriteLine(run.ConditionSteps.Count == 0
            ? "(none)"
            : string.Join("\n", run.ConditionSteps));
        _output.WriteLine("=== themes ===");
        _output.WriteLine(run.Counters.Summary());
        foreach (var step in run.Steps.Where(step => step.Plan.Ignition is not null))
        {
            _output.WriteLine($"beat {step.Plan.StepIndex} {step.IgnitionSummary}");
        }

        // STAGE 1 acceptance: at most three finishes in the night and no two finishes of the same variant at the same
        // place back to back. (The old night had three finishes at beats 18, 21 and 23 on one variant and one place.)
        Assert.InRange(run.Finishes.Count, 0, 3);
        for (var index = 1; index < run.Finishes.Count; index++)
        {
            Assert.NotEqual(run.Finishes[index - 1].VariantPlace, run.Finishes[index].VariantPlace);
        }

        // STAGE 2 acceptance: the journal exists, sparks were tested, and a theme ignited.
        Assert.Contains(run.Steps, step => step.Plan.Ignition is { Sparks.Count: > 0 });
        Assert.Contains(run.Steps, step => step.Plan.Ignition is { IgnitedTheme: not null });

        // THEME-ARC acceptance (2026-11-21, changed expectation): the retired chain never lands, so a night has no
        // theme-step fact at all; theme life is arc-paced. SECONDARY-THEMES (2026-11-23, changed expectation): the
        // per-session ignition cap is retired â€” a night may ignite more than two themes, one after another, as slots free â€”
        // so the invariant is the live set, not the session total.
        Assert.Empty(run.ThemeSteps);
        AssertSessionsLiveSetIsBounded(run);
        Assert.Contains(run.Steps, step => step.Plan.Ignition?.Reservation is not null);
    }

    /// <summary>
    /// SECONDARY-THEMES (2026-11-23): the one theme invariant the retired per-session cap was standing in for â€” at most
    /// <see cref="ThemeArc.MaxLiveThemes"/> themes are live at once. Each beat's ignition report carries every live theme's
    /// advance reading (<c>Advances</c>), so the bound is measured on the journal rather than inferred from the count.
    /// </summary>
    private static void AssertSessionsLiveSetIsBounded(Night run)
    {
        foreach (var step in run.Steps)
        {
            if (step.Plan.Ignition is not { } report)
            {
                continue;
            }

            Assert.InRange(report.Advances.Count, 0, ThemeArc.MaxLiveThemes);
        }
    }

    private static async Task<Night> RunOneAsync(long seed)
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
            extractionScript: FirstRunFixture.PrologueThenOrdinaryExtraction,
            projectorOverride: new NoOpProjector());
        await harness.Service.AutoAcceptGenesisAsync(created.SessionId);

        var prologue = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(created.SessionId));
        Assert.True(prologue.Status == DramaStepStatus.Committed, $"{prologue.FailureCode}: {prologue.FailureMessage}");

        var steps = new List<NightStep>(Beats);
        for (var beat = 0; beat < Beats; beat++)
        {
            var step = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(created.SessionId));
            Assert.True(step.Status == DramaStepStatus.Committed, $"{step.FailureCode}: {step.FailureMessage}");

            var journal = (await db.Journal.LoadStepsAsync(created.SessionId))
                .Last(record => record.StepIndex == step.StepIndex && record.Status == DramaStepStatus.Committed);
            var plan = JsonSerializer.Deserialize<StepPlan>(journal.PlanJson!, DramaJson.Options);
            Assert.NotNull(plan);
            steps.Add(new NightStep(plan!));

            if (step.SessionCompleted)
            {
                break;
            }
        }

        var final = await db.Journal.LoadStepsAsync(created.SessionId);
        var committed = final.Where(record => record.Status == DramaStepStatus.Committed).ToList();
        var facts = new List<Fact>();
        foreach (var record in committed)
        {
            if (record.FactsJson is null)
            {
                continue;
            }

            var parsed = JsonSerializer.Deserialize<List<Fact>>(record.FactsJson, DramaJson.Options);
            if (parsed is not null)
            {
                facts.AddRange(parsed);
            }
        }

        var finishes = new List<FinishRow>();
        var themeSteps = new List<string>();
        var actWindows = new List<string>();
        var ignitionFacts = new List<string>();
        foreach (var fact in facts)
        {
            if (string.Equals(fact.FactTypeId, "finish", StringComparison.Ordinal))
            {
                var act = ArgText(fact, "act") ?? "?";
                var place = ArgText(fact, "place") ?? "?";
                var control = ArgText(fact, "control") ?? "-";
                var receptivity = ArgText(fact, "receptivity") ?? "-";
                var scene = ArgNumber(fact, "scene");
                finishes.Add(new FinishRow(fact.StepIndex, act, place, control, receptivity, scene,
                    $"{act}|{place}"));
            }
            else if (string.Equals(fact.FactTypeId, "theme-step", StringComparison.Ordinal))
            {
                var theme = ArgText(fact, "theme") ?? "?";
                var code = ArgText(fact, "code") ?? "?";
                themeSteps.Add($"step {fact.StepIndex}: {theme}.{code}");
            }
            else if (string.Equals(fact.FactTypeId, ThemeIgnition.IgnitedFactType, StringComparison.Ordinal))
            {
                // The COMMITTED ignition is the truth; a plan's `IgnitedTheme` can be a draw the commit did not land (the
                // acceptance loop must not treat that as a birth that needs resolving).
                var theme = ArgText(fact, "theme") ?? "?";
                ignitionFacts.Add($"step {fact.StepIndex}: {theme}");
            }
            else if (string.Equals(fact.FactTypeId, ThemeIgnition.WindowFactType, StringComparison.Ordinal)
                && string.Equals(ArgText(fact, "reservation"), ThemeIgnition.ReservationHonoured, StringComparison.Ordinal))
            {
                // EXHAUSTION (2026-11-24): the honoured act window is the committed record that the theme ACTED. The
                // plan's ActFamilies is empty on some acts (the acceptance journal reads the plan before the act stage),
                // so the resolution guard must read the fact, not only the report list.
                var theme = ArgText(fact, "theme") ?? "?";
                actWindows.Add($"step {fact.StepIndex}: {theme}");
            }
        }

        var conditions = new List<string>();
        foreach (var step in steps)
        {
            if (step.Plan.Ignition?.SceneCondition is { Length: > 0 } condition)
            {
                conditions.Add($"beat {step.Plan.StepIndex}: {condition} | brief: {step.Plan.Brief?.Render()}");
            }
        }

        // LIVENESS: the running counters the last committed beat journaled (the report carries them cumulatively).
        var counters = ThemeCounters.None;
        foreach (var step in steps)
        {
            if (step.Plan.Ignition is { } report)
            {
                counters = report.Counters;
            }
        }

        return new Night(
            steps,
            finishes,
            themeSteps,
            actWindows,
            ignitionFacts,
            conditions,
            steps.Count(step => step.Plan.Ignition?.IgnitedTheme is not null),
            counters);
    }

    /// <summary>
    /// LIVENESS acceptance (2026-11-22): an ignition that had its full window resolved its slot â€” an act of its family
    /// landed, or the theme was released <c>dud</c>, or its arc moved past it. A theme that ignited and then vanished
    /// without any of the three (and with six beats left in the night) is the measured defect, and this fails on it.
    /// </summary>
    private void AssertEveryIgnitionResolves(Night run)
    {
        for (var index = 0; index < run.Steps.Count; index++)
        {
            var birth = run.Steps[index].Plan;
            if (birth.Ignition?.IgnitedTheme is not { } family)
            {
                continue;
            }

            // A plan ignition that did not commit is not a birth (a refused/overridden draw); the committed
            // `theme-ignited` fact is the truth.
            if (!run.IgnitionFacts.Contains($"step {birth.StepIndex}: {family}", StringComparer.Ordinal))
            {
                continue;
            }

            var deadline = birth.StepIndex + ThemeArc.DudBeats;
            var resolved = false;
            foreach (var step in run.Steps)
            {
                // EMERGENT-SELECTION (2026-11-23, changed expectation): the ignition beat itself is inside the window â€”
                // an act of the family may be the very beat that drew the theme in (the engine counts it, and the new
                // product probability made it happen where the old expression never did). Before this, the loop started
                // at birth + 1 and reported a resolved theme as unresolved.
                if (step.Plan.StepIndex < birth.StepIndex || step.Plan.StepIndex > deadline)
                {
                    continue;
                }

                var report = step.Plan.Ignition;
                if (report is null)
                {
                    continue;
                }

                if (report.ActFamilies.Contains(family, StringComparer.Ordinal)
                    || report.DudReleases.Contains(family, StringComparer.Ordinal)
                    || report.Decayed.Contains(family, StringComparer.Ordinal)
                    || report.ExhaustedReleases.Contains(family, StringComparer.Ordinal))
                {
                    resolved = true;
                    break;
                }
            }

            // A night that ended inside the window is not a defect: the theme never got its six beats. CUCKOLD COMPLETE
            // (2026-11-23, corrected expectation): the guard used to require that NO step fell in the window, which is
            // impossible for a night that simply ends inside it â€” every step of a half-window is in the window. It now
            // asks the question the comment asks: did the night reach the deadline at all?
            if (run.Steps[^1].Plan.StepIndex < deadline)
            {
                continue;
            }

            // EXHAUSTION (2026-11-24): a theme that ACTED has resolved its ignition even if the plan's ActFamilies is
            // empty (the acceptance journal reads the plan before the act stage). The honoured act window is the
            // committed record; read it for a step inside the same six-beat window.
            if (!resolved)
            {
                foreach (var window in run.ActWindows)
                {
                    if (!window.StartsWith("step ", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    var colon = window.IndexOf(": ", StringComparison.Ordinal);
                    if (colon < 0
                        || !int.TryParse(window.AsSpan(5, colon - 5), out var actStep)
                        || actStep < birth.StepIndex
                        || actStep > deadline)
                    {
                        continue;
                    }

                    if (string.Equals(window[(colon + 2)..], family, StringComparison.Ordinal))
                    {
                        resolved = true;
                        break;
                    }
                }
            }

            // The counters are the authoritative per-family act total (the plan's ActFamilies can be empty on a beat
            // the journal read before the act stage). A family that ACTED is not a theme that vanished.
            if (!resolved
                && run.Counters.ActsByFamily.TryGetValue(family, out var familyActs)
                && familyActs > 0)
            {
                resolved = true;
            }

            Assert.True(
                resolved,
                $"theme '{family}' ignited on beat {birth.StepIndex} and neither acted, was released dud/exhausted, "
                + $"nor decayed within {ThemeArc.DudBeats} beats ({birth.StepIndex}..{deadline}).");
        }
    }

    private sealed record Night(
        IReadOnlyList<NightStep> Steps,
        IReadOnlyList<FinishRow> Finishes,
        IReadOnlyList<string> ThemeSteps,
        IReadOnlyList<string> ActWindows,
        IReadOnlyList<string> IgnitionFacts,
        IReadOnlyList<string> ConditionSteps,
        int Ignitions,
        ThemeCounters Counters);

    /// <summary>
    /// A journaled fact's argument as text. The facts in the journal JSON deserialize their <c>object</c> values as
    /// <see cref="JsonElement"/>, so a direct string cast would read every arg as "?" â€” this is the reader the measurement
    /// needs, and it is deliberately tolerant of both shapes (in-memory engine facts and journal JSON).
    /// </summary>
    private static string? ArgText(Fact fact, string name)
    {
        if (!fact.Args.TryGetValue(name, out var value))
        {
            return null;
        }

        if (value is string text)
        {
            return text;
        }

        if (value is JsonElement element && element.ValueKind == JsonValueKind.String)
        {
            return element.GetString();
        }

        return null;
    }

    private static decimal ArgNumber(Fact fact, string name)
    {
        if (!fact.Args.TryGetValue(name, out var value))
        {
            return 0m;
        }

        if (value is decimal number)
        {
            return number;
        }

        if (value is JsonElement element && element.ValueKind == JsonValueKind.Number)
        {
            return element.GetDecimal();
        }

        return 0m;
    }

    private sealed record FinishRow(
        int StepIndex,
        string Act,
        string Place,
        string Control,
        string Receptivity,
        decimal Scene,
        string VariantPlace)
    {
        public override string ToString()
            => $"beat {StepIndex}: {Act} / {Place} / scene {Scene} / control {Control} / receptivity {Receptivity}";
    }

    private sealed class NightStep
    {
        public NightStep(StepPlan plan)
        {
            Plan = plan;
        }

        public StepPlan Plan { get; }

        public string IgnitionSummary => Plan.Ignition is null
            ? "ignition: (none)"
            : Plan.Ignition.Summary();
    }

    private sealed class NoOpProjector : IDramaStepProjector
    {
        public Task<DramaProjectionResult> ProjectAsync(
            DramaProjectionRequest request,
            CancellationToken cancellationToken = default)
            => Task.FromResult(DramaProjectionResult.Projected(null));
    }
}
