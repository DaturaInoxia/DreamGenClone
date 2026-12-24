using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Components.Shared.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Web.Application.RolePlay.Drama.Journal;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DreamGenClone.Tests.RolePlay.Drama.Ui;

/// <summary>
/// THE ENGINE MUST BE VISIBLE (operator, 2026-11-24: "you say it works but I run a session and I do not see any of the
/// changes at all"). The journal carried the ignition, the acts, the arenas and the chooser's verdict, and the workspace
/// rendered none of them. These tests pin the display the operator asked for, from COMMITTED PLAN JSON of the same shape
/// the real session wrote:
/// <list type="bullet">
/// <item>the session card: ignitions, theme acts by family, duds/exhausted/decayed, activities played/passed/skipped/
/// deviated, montages;</item>
/// <item>each beat's block: the ignited family and slot, the act or the release, the live arenas, the chooser's verdict
/// with its four score terms, and a montage's sentence and clock jump;</item>
/// <item>the wiring: the workspace renders the card and one block per committed beat beside that beat's prose.</item>
/// </list>
/// </summary>
public sealed class DramaNightViewTests
{
    private static readonly string RepositoryRoot = TestRepositoryRoot.Find();

    [Fact]
    public void Builder_PlanWithDurableEncounterId_RetainsTheJournaledBeat()
    {
        var plan = JsonSerializer.Deserialize<StepPlan>(PlanIgnition(), DramaJson.Options)! with
        {
            EncounterId = EncounterId.ForOpening(3, 1),
        };
        var step = Step(3, DramaStepKind.Moment, 37, 54, JsonSerializer.Serialize(plan, DramaJson.Options));

        var night = DramaNightViewBuilder.Build([step], Timeframe());

        Assert.Equal(1, night.Beats);
        Assert.Equal(1, night.Ignitions);
        Assert.Equal(1, night.Acts);
        var beat = Assert.IsType<NightBeatView>(night.ForBeat(3));
        Assert.Equal("stag-vixen", beat.Theme!.IgnitedTheme);
        Assert.Equal(17, beat.Time.ElapsedMinutes);
        Assert.Equal("play", beat.Verdict!.Verdict);
    }

    [Fact]
    public void Builder_ReadsTheThemeTheArenasAndTheVerdictFromTheCommittedPlanJson()
    {
        var night = BuildNight();

        // The session card: theme counters and activity verdicts, all read from the three beat plans.
        Assert.Equal(3, night.Beats);
        Assert.Equal(1, night.Ignitions);
        Assert.Equal(1, night.Acts);
        Assert.Equal(new[] { "stag-vixen" }, night.ActsByFamily.Select(family => family.Label));
        Assert.Equal(1, night.Duds);
        Assert.Equal(0, night.Exhausted);
        Assert.Equal(0, night.Decayed);
        Assert.Equal(1, night.Montages);
        Assert.Equal(1, night.NoActivityDueBeats);
        Assert.Contains("ignitions 1", night.ThemeSummaryLine, StringComparison.Ordinal);
        Assert.Contains("acts 1 (stag-vixen 1)", night.ThemeSummaryLine, StringComparison.Ordinal);
        Assert.Contains("duds 1", night.ThemeSummaryLine, StringComparison.Ordinal);
        Assert.Contains("played 1", night.ActivitySummaryLine, StringComparison.Ordinal);
        Assert.Contains("passed 1", night.ActivitySummaryLine, StringComparison.Ordinal);
        Assert.Contains("montages 1", night.ActivitySummaryLine, StringComparison.Ordinal);
        Assert.Contains("no activity due 1", night.ActivitySummaryLine, StringComparison.Ordinal);

        // Beat 3: the ignition, its dominant slot, the act and the reservation.
        var ignition = Assert.IsType<NightBeatView>(night.ForBeat(3));
        var theme = Assert.IsType<NightThemeView>(ignition.Theme);
        Assert.Equal("stag-vixen", theme.IgnitedTheme);
        Assert.Equal("Dominant", theme.IgnitedSlot);
        Assert.Equal("ignited stag-vixen -> Dominant", theme.IgnitedLine);
        var act = Assert.Single(theme.Acts);
        Assert.Equal("stag-vixen", act.Family);
        Assert.Equal("dominant", act.Reason);
        Assert.Contains("reservation[stag-vixen", theme.ReservationLine!, StringComparison.Ordinal);
        Assert.Contains("honoured", theme.ReservationLine!, StringComparison.Ordinal);

        // Beat 3: the live timetable and the chooser's four terms.
        Assert.Equal(2, ignition.Arenas.Count);
        Assert.Contains("Drinks in the living room at Living room", ignition.Arenas[0].Line, StringComparison.Ordinal);
        Assert.Contains("missing husband", ignition.Arenas[0].Line, StringComparison.Ordinal);
        var verdict = Assert.IsType<NightVerdictView>(ignition.Verdict);
        Assert.Equal("play", verdict.Verdict);
        Assert.Equal("Drinks in the living room", verdict.ActivityLabel);
        Assert.Contains("fit .2", verdict.TermsLine, StringComparison.Ordinal);
        Assert.Contains("opp .5", verdict.TermsLine, StringComparison.Ordinal);
        Assert.Contains("score .61", verdict.TermsLine, StringComparison.Ordinal);
        Assert.Contains("the night opens on a scene", verdict.Reason, StringComparison.Ordinal);
        Assert.Null(ignition.NoActivityDue);

        // Beat 4: the montage — its one sentence and the clock jump the pass committed.
        var montage = Assert.IsType<NightBeatView>(night.ForBeat(4));
        var pass = Assert.IsType<NightVerdictView>(montage.Verdict);
        Assert.Equal("pass", pass.Verdict);
        Assert.True(pass.Montage);
        Assert.Equal("The cards came and went while the evening went on around it.", pass.Sentence);
        Assert.Contains("clock jumps 58 min", pass.JumpLine!, StringComparison.Ordinal);

        // Beat 5: the release and the explicit no-decision record.
        var release = Assert.IsType<NightBeatView>(night.ForBeat(5));
        var released = Assert.IsType<NightThemeView>(release.Theme);
        Assert.Equal(new[] { "stag-vixen" }, released.DudReleases);
        Assert.Null(release.Verdict);
        Assert.Contains("no-activity-due", release.NoActivityDue!, StringComparison.Ordinal);
    }

    [Fact]
    public void Builder_JournalsEachBeatElapsedAndTheNightTimeLedger()
    {
        var night = BuildNight();

        // The ledger: 17 + 58 + 14 = 89 minutes over the three committed beats, and the extremes named.
        Assert.Equal(89, night.TotalMinutes);
        Assert.Equal(14, night.FastestMinutes);
        Assert.Equal(58, night.SlowestMinutes);
        Assert.Equal("89 min over 3 beats; fastest 14, slowest 58", night.TimeLedgerLine);

        // A recorded beat: the elapsed comes from the journal row (clockStart..clockEnd); the band and the source come from
        // the plan's own time record, so the page explains the 17 minutes instead of only stating them.
        var recorded = Assert.IsType<NightBeatView>(night.ForBeat(3));
        Assert.Equal(17, recorded.Time.ElapsedMinutes);
        Assert.Equal(TimeSource.Draw, recorded.Time.Record!.Source);
        Assert.Equal(15, recorded.Time.Record.BandMin);
        Assert.Equal(40, recorded.Time.Record.BandMax);
        Assert.Equal("+17 min (draw 15-40)", recorded.Time.Line);

        // An older plan with no time record still shows its minutes and says the source was not recorded: an absent
        // optional field is a reading, never a fabricated source.
        var unrecorded = Assert.IsType<NightBeatView>(night.ForBeat(4));
        Assert.Null(unrecorded.Time.Record);
        Assert.Equal("+58 min (unrecorded source)", unrecorded.Time.Line);
    }

    [Fact]
    public void Builder_ReadsHistoricalElapsedOnlyWhenRowClockStartIsMissing()
    {
        var recorded = Step(3, DramaStepKind.Moment, 40, 54, PlanIgnition());
        var planTime = recorded with { ClockStart = null };
        var unrecorded = Step(4, DramaStepKind.Montage, 54, 112, PlanMontage()) with { ClockStart = null };

        var night = DramaNightViewBuilder.Build([recorded, planTime with { StepIndex = 6 }, unrecorded], Timeframe());

        Assert.Equal(14, night.ForBeat(3)!.Time.ElapsedMinutes);
        Assert.Equal(17, night.ForBeat(6)!.Time.ElapsedMinutes);
        Assert.Equal(0, night.ForBeat(4)!.Time.ElapsedMinutes);

        var missingEnd = recorded with { ClockEnd = null };
        var error = Assert.Throws<DramaConfigurationException>(
            () => DramaNightViewBuilder.Build([missingEnd], Timeframe()));
        Assert.Equal("DRAMA-JRN-001", error.Code);
        Assert.Contains("ClockEnd", error.Message);
    }

    [Fact]
    public async Task SessionCard_RendersTheThemeAndActivityCounters()
    {
        var html = await RenderAsync<DramaNightPanel>(new Dictionary<string, object?>
        {
            [nameof(DramaNightPanel.Night)] = BuildNight(),
        });

        Assert.Contains("data-drama-night", html, StringComparison.Ordinal);
        Assert.Contains("data-theme-summary", html, StringComparison.Ordinal);
        Assert.Contains("data-activity-summary", html, StringComparison.Ordinal);
        Assert.Contains("ignitions 1", html, StringComparison.Ordinal);
        Assert.Contains("stag-vixen 1", html, StringComparison.Ordinal);
        Assert.Contains("duds 1", html, StringComparison.Ordinal);
        Assert.Contains("exhausted 0", html, StringComparison.Ordinal);
        Assert.Contains("played 1", html, StringComparison.Ordinal);
        Assert.Contains("passed 1", html, StringComparison.Ordinal);
        Assert.Contains("montages 1", html, StringComparison.Ordinal);
        // TIME-SYSTEM-DESIGN 4.3: the night's own time ledger is on the session card, beside the theme and activity ones.
        Assert.Contains("data-time-ledger", html, StringComparison.Ordinal);
        Assert.Contains("89 min over 3 beats", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BeatBlock_RendersTheIgnitionTheActTheArenasAndTheScoreTerms()
    {
        var night = BuildNight();
        var beat = Assert.IsType<NightBeatView>(night.ForBeat(3));

        var html = await RenderAsync<DramaBeatBlock>(new Dictionary<string, object?>
        {
            [nameof(DramaBeatBlock.Beat)] = beat,
        });

        Assert.Contains("data-beat-block=\"3\"", html, StringComparison.Ordinal);
        Assert.Contains("data-theme-ignited", html, StringComparison.Ordinal);
        Assert.Contains("ignited stag-vixen", html, StringComparison.Ordinal);
        Assert.Contains("dominant", html, StringComparison.Ordinal);
        Assert.Contains("data-theme-act", html, StringComparison.Ordinal);
        Assert.Contains("act stag-vixen (Dominant, dominant)", html, StringComparison.Ordinal);
        Assert.Contains("data-theme-reservation", html, StringComparison.Ordinal);
        Assert.Contains("data-arena", html, StringComparison.Ordinal);
        Assert.Contains("Drinks in the living room at Living room", html, StringComparison.Ordinal);
        Assert.Contains("data-arena-verdict=\"play\"", html, StringComparison.Ordinal);
        Assert.Contains("fit .2", html, StringComparison.Ordinal);
        Assert.Contains("opp .5", html, StringComparison.Ordinal);
        Assert.Contains("score .61", html, StringComparison.Ordinal);
        Assert.Contains("data-beat-verdict=\"play\"", html, StringComparison.Ordinal);
        // TIME-SYSTEM-DESIGN 4.1: the beat's elapsed and its source sit on the block beside the clock.
        Assert.Contains("data-beat-time", html, StringComparison.Ordinal);
        // The renderer encodes the leading "+" as an entity, so the assertion names the encoded form.
        Assert.Contains("&#x2B;17 min (draw 15-40)", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BeatBlock_RendersTheMontageSentenceAndItsClockJump()
    {
        var night = BuildNight();
        var beat = Assert.IsType<NightBeatView>(night.ForBeat(4));

        var html = await RenderAsync<DramaBeatBlock>(new Dictionary<string, object?>
        {
            [nameof(DramaBeatBlock.Beat)] = beat,
        });

        Assert.Contains("data-montage-sentence", html, StringComparison.Ordinal);
        Assert.Contains("The cards came and went while the evening went on around it.", html, StringComparison.Ordinal);
        Assert.Contains("data-montage-jump", html, StringComparison.Ordinal);
        Assert.Contains("clock jumps 58 min", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BeatBlock_RendersTheDudReleaseAndTheNoDecisionRecord()
    {
        var night = BuildNight();
        var beat = Assert.IsType<NightBeatView>(night.ForBeat(5));

        var html = await RenderAsync<DramaBeatBlock>(new Dictionary<string, object?>
        {
            [nameof(DramaBeatBlock.Beat)] = beat,
        });

        Assert.Contains("data-theme-release=\"dud\"", html, StringComparison.Ordinal);
        Assert.Contains("released dud: stag-vixen", html, StringComparison.Ordinal);
        Assert.Contains("data-arena-gap", html, StringComparison.Ordinal);
        Assert.Contains("no-activity-due", html, StringComparison.Ordinal);
    }

    [Fact]
    public void Workspace_HostsTheNightCardAndAPerBeatBlockBesideTheProse()
    {
        // The page itself injects a full session service graph, which the project cannot compose without a bUnit harness;
        // its wiring is pinned in source exactly as the other workspace contract tests do.
        var page = File.ReadAllText(Path.Combine(
            RepositoryRoot, "DreamGenClone.Web", "Components", "Pages", "DramaWorkspace.razor"));

        Assert.Contains("_locationLabels = LocationLabels(catalog);", page, StringComparison.Ordinal);
        Assert.Contains("DramaNightViewBuilder.Build(committedSteps, catalog.Timeframe, _locationLabels)", page, StringComparison.Ordinal);
        Assert.Contains("<DramaNightPanel Night=\"@nightBoard\" />", page, StringComparison.Ordinal);
        Assert.Contains("<DramaBeatBlock Beat=\"@beat\" />", page, StringComparison.Ordinal);
        Assert.Contains("line.StepIndex is { } beatIndex", page, StringComparison.Ordinal);
        Assert.Contains("The night at a glance", page, StringComparison.Ordinal);

        // The transcript line carries the beat it belongs to, so the block lands beside that beat's prose and not in a
        // detached table. The labels are built once per load into one map (_locationLabels, operator request
        // 2026-12-02) that the night board and the details popup's panel both read.
        var transcript = File.ReadAllText(Path.Combine(
            RepositoryRoot, "DreamGenClone.Web", "Application", "RolePlay", "Drama", "Journal", "DramaTranscriptBuilder.cs"));
        Assert.Contains("int? StepIndex = null", transcript, StringComparison.Ordinal);
        Assert.Contains("GranularityLabel(step.InputJson),", transcript, StringComparison.Ordinal);
        Assert.Contains("step.StepIndex));", transcript, StringComparison.Ordinal);

        Assert.Contains("_locationLabels = LocationLabels(catalog);", page, StringComparison.Ordinal);
        Assert.Contains(
            "DramaNightViewBuilder.Build(committedSteps, catalog.Timeframe, _locationLabels)",
            page,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Planner_ReadsTheIgnitionAndChooserRecordsTheEngineJournaled()
    {
        // The view builder reads the same columns the transcript does, and nothing else: a plan with no ignition / arenas /
        // choice is an empty reading, never a second computation.
        var source = File.ReadAllText(Path.Combine(
            RepositoryRoot, "DreamGenClone.Web", "Application", "RolePlay", "Drama", "Journal", "DramaNightView.cs"));

        Assert.Contains("plan.Ignition", source, StringComparison.Ordinal);
        Assert.Contains("plan.Arenas", source, StringComparison.Ordinal);
        Assert.Contains("plan.ArenaChoice", source, StringComparison.Ordinal);
        Assert.Contains("plan.ArenaGap", source, StringComparison.Ordinal);
    }

    private static DramaNightView BuildNight()
    {
        var steps = new List<DramaStepRecord>
        {
            Step(0, DramaStepKind.Genesis, 0, 0, null),
            Step(3, DramaStepKind.Moment, 37, 54, PlanIgnition()),
            Step(4, DramaStepKind.Montage, 54, 112, PlanMontage()),
            Step(5, DramaStepKind.TimeSkip, 112, 126, PlanReleased()),
        };

        var labels = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["living-room"] = "Living room",
            ["garden"] = "Garden",
        };

        return DramaNightViewBuilder.Build(steps, Timeframe(), labels);
    }

    private static string PlanIgnition() => """
    {
      "stepId": "s3", "stepIndex": 3, "clockStart": 37, "clockEnd": 54,
      "storyletId": "stag.propose", "storyletVersion": 1, "sceneLocationId": "living-room",
      "arrivedAgentIds": [], "roleBindings": {}, "checks": [], "positions": [], "rung": 2,
      "tempoId": "tempo.steady", "draws": [],
      "time": {
        "elapsedMinutes": 17, "bandMin": 15, "bandMax": 40, "source": "Draw", "cue": null, "skipMinutes": 0
      },
      "ignition": {
        "stepIndex": 3,
        "sparks": [],
        "ignitedTheme": "stag-vixen",
        "ignitedSlot": "Dominant",
        "sceneCondition": null,
        "advances": [
          { "theme": "stag-vixen", "slot": "Dominant", "stage": "ignited", "nextStage": "pattern", "deadlineExpired": false }
        ],
        "decayed": [],
        "reservation": {
          "theme": "stag-vixen", "arc": "arc.sanctioned", "windowOpens": 3, "windowEnds": 8,
          "decision": "honoured", "actIds": ["stag.propose"], "actSlot": "dominant",
          "actReason": "dominant", "ineligible": [], "precedence": null
        },
        "actFamilies": ["stag-vixen"],
        "actRecords": [ { "family": "stag-vixen", "slot": "Dominant", "reason": "dominant" } ],
        "dudReleases": [],
        "exhaustedReleases": []
      },
      "arenas": [
        {
          "id": "drinks", "label": "Drinks in the living room", "locationId": "living-room",
          "openMinute": 1140, "closeMinute": 90,
          "expectedRoles": ["wife", "husband"], "presentRoles": ["wife"], "absentRoles": ["husband"],
          "draw": 0.9, "social": true
        },
        {
          "id": "terrace", "label": "The terrace and the garden", "locationId": "garden",
          "openMinute": 1200, "closeMinute": 1260,
          "expectedRoles": ["wife", "other"], "presentRoles": [], "absentRoles": ["wife", "other"],
          "draw": 0.7, "social": true
        }
      ],
      "arenaChoice": {
        "card": {
          "activityId": "drinks", "label": "Drinks in the living room", "locationId": "living-room",
          "openMinute": 1140, "closeMinute": 90, "minutesToClose": 353, "spine": true,
          "verdict": "Play", "storyFit": 0.2, "opportunity": 0.5, "novelty": 1.0, "pacing": 1.0,
          "score": 0.61, "reason": "the night opens on a scene: the first activity is played"
        },
        "arenas": [],
        "montageMinutes": 0,
        "decidedAtMinute": 54
      }
    }
    """;

    private static string PlanMontage() => """
    {
      "stepId": "s4", "stepIndex": 4, "clockStart": 54, "clockEnd": 112,
      "storyletId": "world.montage", "storyletVersion": 1, "sceneLocationId": "game-room",
      "arrivedAgentIds": [], "roleBindings": {}, "checks": [], "positions": [], "rung": 1,
      "tempoId": "tempo.steady", "draws": [],
      "ignition": {
        "stepIndex": 4,
        "sparks": [],
        "ignitedTheme": null,
        "ignitedSlot": null,
        "sceneCondition": null,
        "advances": [
          { "theme": "stag-vixen", "slot": "Dominant", "stage": "ignited", "nextStage": "pattern", "deadlineExpired": false }
        ],
        "decayed": [],
        "reservation": {
          "theme": "stag-vixen", "arc": "arc.sanctioned", "windowOpens": 3, "windowEnds": 8,
          "decision": "fulfilled", "actIds": [], "actSlot": null, "actReason": null,
          "ineligible": [], "precedence": null
        },
        "actFamilies": [],
        "actRecords": [],
        "dudReleases": [],
        "exhaustedReleases": []
      },
      "arenas": [
        {
          "id": "cards", "label": "Cards in the game room", "locationId": "game-room",
          "openMinute": 1290, "closeMinute": 30,
          "expectedRoles": ["husband", "other"], "presentRoles": ["husband", "other"], "absentRoles": [],
          "draw": 0.8, "social": true
        }
      ],
      "arenaChoice": {
        "card": {
          "activityId": "cards", "label": "Cards in the game room", "locationId": "game-room",
          "openMinute": 1290, "closeMinute": 30, "minutesToClose": 58, "spine": false,
          "verdict": "Pass", "storyFit": 0.5, "opportunity": 1.0, "novelty": 1.0, "pacing": 0.3,
          "score": 0.60, "reason": "worth a sentence, not a scene (everyone it expects is there)",
          "prose": "The cards came and went while the evening went on around it."
        },
        "arenas": [],
        "montageMinutes": 58,
        "decidedAtMinute": 54
      }
    }
    """;

    private static string PlanReleased() => """
    {
      "stepId": "s5", "stepIndex": 5, "clockStart": 112, "clockEnd": 126,
      "storyletId": "world.time-skip", "storyletVersion": 1, "sceneLocationId": "living-room",
      "arrivedAgentIds": [], "roleBindings": {}, "checks": [], "positions": [], "rung": 1,
      "tempoId": "tempo.steady", "draws": [],
      "ignition": {
        "stepIndex": 5,
        "sparks": [],
        "ignitedTheme": null,
        "ignitedSlot": null,
        "sceneCondition": null,
        "advances": [],
        "decayed": [],
        "actFamilies": [],
        "actRecords": [],
        "dudReleases": ["stag-vixen"],
        "exhaustedReleases": []
      },
      "arenas": [
        {
          "id": "drinks", "label": "Drinks in the living room", "locationId": "living-room",
          "openMinute": 1140, "closeMinute": 90,
          "expectedRoles": ["wife", "husband"], "presentRoles": ["wife"], "absentRoles": ["husband"],
          "draw": 0.9, "social": true
        }
      ],
      "arenaGap": {
        "code": "no-activity-due",
        "detail": "every live activity already carries a skip verdict, so there is nothing left to judge"
      }
    }
    """;

    private static DramaStepRecord Step(int stepIndex, DramaStepKind kind, int clockStart, int clockEnd, string? planJson)
        => new(
            "step-" + stepIndex,
            "session",
            stepIndex,
            1,
            DramaStepStatus.Committed,
            kind,
            null,
            "{}",
            planJson,
            null,
            null,
            "[]",
            null,
            null,
            null,
            null,
            clockStart,
            clockEnd,
            null,
            null,
            null,
            null,
            DateTime.UtcNow);

    private static TimeframeProfile Timeframe()
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            RepositoryRoot, "content", "drama", "TimeframeProfile", "timeframe.the-party.md")));
        return Assert.IsType<TimeframeProfile>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }

    private static async Task<string> RenderAsync<TComponent>(Dictionary<string, object?> parameters)
        where TComponent : IComponent
    {
        var services = new ServiceCollection();
        services.AddLogging();

        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());

        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await renderer.RenderComponentAsync<TComponent>(ParameterView.FromDictionary(parameters));
            return output.ToHtmlString();
        });
    }
}
