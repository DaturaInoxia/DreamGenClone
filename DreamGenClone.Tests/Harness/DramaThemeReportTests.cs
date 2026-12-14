using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.SessionHarness.Drama;

namespace DreamGenClone.Tests.Harness;

/// <summary>
/// LIVENESS (2026-11-22): the per-session theme counters reach the surfaces an operator reads. The counters live on the
/// journaled ignition report, so <c>drama-create</c> only has to project them: the transcript header carries the one-line
/// summary (<see cref="ReviewThemes.Summary"/>) and <c>run.json</c> carries the structured record. The session analyser
/// parses the same header line for its <c>--- themes ---</c> section, which is why the format is asserted here verbatim.
/// </summary>
public sealed class DramaThemeReportTests
{
    [Fact]
    public void TheTranscriptHeaderCarriesTheThemeCounters_AndRunJsonCarriesTheRecords()
    {
        var acts = new SortedDictionary<string, int>(StringComparer.Ordinal) { ["exhibitionism"] = 3 };
        var run = new ReviewRun(
            0,
            "session-liveness",
            7,
            "Completed",
            Completed: true,
            LimitReached: false,
            MaxSteps: 10,
            StepsPlayed: 2,
            CommittedSteps: 2,
            WallMilliseconds: 1234,
            LlmCalls: 0,
            LlmCallFailures: 0,
            LlmCallsByRole: new SortedDictionary<string, int>(StringComparer.Ordinal),
            FailedAtStep: null,
            FailureCode: null,
            FailureStage: null,
            FailureMessage: null,
            Crash: null,
            Genesis: new ReviewGenesis("auto-accept", "operator", null, [], []),
            Beats:
            [
                Beat(1),
                Beat(
                    2,
                    new ReviewTheme(
                        Ignited: "exhibitionism",
                        Slot: "Dominant",
                        Acts: ["exhibitionism"],
                        Duds: [],
                        NoActRefusals: 1,
                        Reservation: "honoured",
                        ReservationTheme: "exhibitionism",
                        Precedence: "theme-act-over-escalation")),
            ],
            IsolationWarnings: [],
            G2: [new ReviewG2Check("g2-2-autorun-completion", "G2-2", true, "ok")],
            Themes: new ReviewThemes(Ignitions: 1, Acts: 3, ActsByFamily: acts, Duds: 0, NoActRefusals: 1)
            {
                // SECONDARY-THEMES (2026-11-23): the header now separates the secondary slot's acts from the dominant's.
                SecondaryActs = 1,
            });

        var transcript = DramaCreateRunner.BuildTranscript(run);

        // The analyser's exact header shape: one line, the five counts, the family breakdown in parentheses. The
        // `secondary=N` arm is new (SECONDARY-THEMES 2026-11-23): it says how many of the acts came from the secondary
        // slot, which the old total could not ("6 acts" hid that all six were the dominant's).
        Assert.Contains(
            "- themes: ignitions=1 acts=3 (exhibitionism=3) duds=0 no-act=1 secondary=1",
            transcript,
            StringComparison.Ordinal);
        // The per-beat theme line: the ignition, the act, the capability refusals, the honoured reservation and the
        // precedence. Exact text, because the format is what a sweep reads off the page. (This beat's journal row predates
        // `ActRecords`, so it keeps the legacy `act <families>` form the analyser still reads.)
        Assert.Contains(
            "- theme: ignited exhibitionism (dominant); act exhibitionism; refused no-act-available 1; "
            + "reservation honoured (exhibitionism); precedence theme-act-over-escalation",
            transcript,
            StringComparison.Ordinal);

        var json = JsonSerializer.Serialize(run, DramaCreateRunner.ReportJsonOptions);
        using var document = JsonDocument.Parse(json);
        var themes = document.RootElement.GetProperty("themes");
        Assert.Equal(1, themes.GetProperty("ignitions").GetInt32());
        Assert.Equal(3, themes.GetProperty("acts").GetInt32());
        Assert.Equal(0, themes.GetProperty("duds").GetInt32());
        Assert.Equal(1, themes.GetProperty("noActRefusals").GetInt32());
        Assert.Equal(1, themes.GetProperty("secondaryActs").GetInt32());
        Assert.Equal(3, themes.GetProperty("actsByFamily").GetProperty("exhibitionism").GetInt32());

        var beatTheme = document.RootElement.GetProperty("beats")[1].GetProperty("theme");
        Assert.Equal("exhibitionism", beatTheme.GetProperty("ignited").GetString());
        Assert.Equal("Dominant", beatTheme.GetProperty("slot").GetString());
        Assert.Equal(1, beatTheme.GetProperty("noActRefusals").GetInt32());
        Assert.Equal("theme-act-over-escalation", beatTheme.GetProperty("precedence").GetString());
        Assert.Equal("honoured", beatTheme.GetProperty("reservation").GetString());
    }

    [Fact]
    public void ABeatWithActRecords_PrintsTheThemeActTokens_AndAnExpectedIgnitionSaysWhy()
    {
        // SECONDARY-THEMES (2026-11-23): the operator reads the transcript. A secondary act must be visible as
        // `theme-act:<reason>:<family>` (not just as a family name), and an ignition that took its slot on an act that is
        // EXPECTED to become eligible must say `act=expected` — that is the "why" the capability gate changed.
        var run = new ReviewRun(
            0,
            "session-secondary",
            7,
            "Running",
            Completed: false,
            LimitReached: true,
            MaxSteps: 10,
            StepsPlayed: 3,
            CommittedSteps: 3,
            WallMilliseconds: 1,
            LlmCalls: 0,
            LlmCallFailures: 0,
            LlmCallsByRole: new SortedDictionary<string, int>(StringComparer.Ordinal),
            FailedAtStep: null,
            FailureCode: null,
            FailureStage: null,
            FailureMessage: null,
            Crash: null,
            Genesis: new ReviewGenesis("auto-accept", "operator", null, [], []),
            Beats:
            [
                Beat(1),
                Beat(
                    2,
                    new ReviewTheme(
                        Ignited: null,
                        Slot: null,
                        Acts: ["wife-reawakening"],
                        Duds: [],
                        NoActRefusals: 0,
                        Reservation: "honoured",
                        ReservationTheme: "wife-reawakening",
                        Precedence: null,
                        Sparks: null,
                        ActRecords:
                        [
                            new ReviewAct("wife-reawakening", "secondary", ThemeActReason.NoDominantActEligible),
                        ])),
                Beat(
                    3,
                    new ReviewTheme(
                        Ignited: "public-facade",
                        Slot: "Dominant",
                        Acts: [],
                        Duds: [],
                        NoActRefusals: 0,
                        Reservation: null,
                        ReservationTheme: null,
                        Precedence: null,
                        Sparks:
                        [
                            new ReviewSpark(
                                "theme.public-facade.spark",
                                "public-facade",
                                Probability: 0.39m,
                                WifeScore: 0.58m,
                                HusbandScore: 0.9m,
                                Product: 0.522m,
                                Roll: 0.2m,
                                Caught: true,
                                Blocked: null)
                            {
                                ActExpected = true,
                            },
                        ])),
            ],
            IsolationWarnings: [],
            G2: []);

        var transcript = DramaCreateRunner.BuildTranscript(run);
        Assert.Contains(
            "- theme: theme-act:no-dominant-act-eligible:wife-reawakening; "
            + "reservation honoured (wife-reawakening)",
            transcript,
            StringComparison.Ordinal);
        Assert.Contains("- theme: ignited public-facade (dominant, act=expected)", transcript, StringComparison.Ordinal);

        using var document = JsonDocument.Parse(JsonSerializer.Serialize(run, DramaCreateRunner.ReportJsonOptions));
        var act = document.RootElement.GetProperty("beats")[1].GetProperty("theme").GetProperty("actRecords")[0];
        Assert.Equal("wife-reawakening", act.GetProperty("family").GetString());
        Assert.Equal("secondary", act.GetProperty("slot").GetString());
        Assert.Equal("no-dominant-act-eligible", act.GetProperty("reason").GetString());
        var spark = document.RootElement.GetProperty("beats")[2].GetProperty("theme").GetProperty("sparks")[0];
        Assert.True(spark.GetProperty("actExpected").GetBoolean());
    }

    [Fact]
    public void AStalledLiveTheme_SaysInTheTranscriptWhichClausesKeptItsActsOffTheBeat()
    {
        // TABLEAU-REACH (2026-11-23): the measured stall was a live, dominant façade whose acts were never playable, and
        // the transcript said only "reservation open". The reservation now carries the failing clauses, and this pins the
        // surface the operator reads (and run.json's mirror of it).
        var run = new ReviewRun(
            0,
            "session-stalled",
            7,
            "Running",
            Completed: false,
            LimitReached: true,
            MaxSteps: 10,
            StepsPlayed: 2,
            CommittedSteps: 2,
            WallMilliseconds: 1,
            LlmCalls: 0,
            LlmCallFailures: 0,
            LlmCallsByRole: new SortedDictionary<string, int>(StringComparer.Ordinal),
            FailedAtStep: null,
            FailureCode: null,
            FailureStage: null,
            FailureMessage: null,
            Crash: null,
            Genesis: new ReviewGenesis("auto-accept", "operator", null, [], []),
            Beats:
            [
                Beat(1),
                Beat(
                    2,
                    new ReviewTheme(
                        Ignited: null,
                        Slot: null,
                        Acts: [],
                        Duds: [],
                        NoActRefusals: 0,
                        Reservation: "open",
                        ReservationTheme: "public-facade",
                        Precedence: null,
                        Sparks: null,
                        ActRecords: null,
                        Ineligible: ["fact:at-table", "agent(husband).disposition.attentiveness"])),
            ],
            IsolationWarnings: [],
            G2: []);

        var transcript = DramaCreateRunner.BuildTranscript(run);
        Assert.Contains(
            "- theme: reservation open (public-facade) "
            + "why=[fact:at-table,agent(husband).disposition.attentiveness]",
            transcript,
            StringComparison.Ordinal);

        using var document = JsonDocument.Parse(JsonSerializer.Serialize(run, DramaCreateRunner.ReportJsonOptions));
        var ineligible = document.RootElement.GetProperty("beats")[1].GetProperty("theme").GetProperty("ineligible");
        Assert.Equal(2, ineligible.GetArrayLength());
        Assert.Equal("fact:at-table", ineligible[0].GetString());
    }

    [Fact]
    public void ASparkOnlyBeat_ReportsThePoolActivity_SoAZeroIgnitionCountIsNotReadAsADeadPass()
    {
        // EMERGENT-SELECTION (2026-11-23): the 1.6.11 empty-tendency sweep read "ignitions=0" as "nothing was tested". The
        // ignition report did test every family; the transcript's header now says how many, and run.json carries each
        // spark's W/H/product/roll under the beat. This pins that surface.
        var spark = new ReviewSpark(
            "theme.exhibitionism.spark",
            "exhibitionism",
            Probability: 0.546488m,
            WifeScore: 0.77m,
            HusbandScore: 0.9463m,
            Product: 0.728651m,
            Roll: 0.248295m,
            Caught: true,
            Blocked: null);
        var run = new ReviewRun(
            0,
            "session-sparks",
            7,
            "Running",
            Completed: false,
            LimitReached: true,
            MaxSteps: 25,
            StepsPlayed: 2,
            CommittedSteps: 2,
            WallMilliseconds: 1,
            LlmCalls: 0,
            LlmCallFailures: 0,
            LlmCallsByRole: new SortedDictionary<string, int>(StringComparer.Ordinal),
            FailedAtStep: null,
            FailureCode: null,
            FailureStage: null,
            FailureMessage: null,
            Crash: null,
            Genesis: new ReviewGenesis("auto-accept", "operator", null, [], []),
            Beats:
            [
                Beat(1),
                Beat(
                    2,
                    new ReviewTheme(
                        Ignited: "exhibitionism",
                        Slot: "Dominant",
                        Acts: [],
                        Duds: [],
                        NoActRefusals: 0,
                        Reservation: null,
                        ReservationTheme: null,
                        Precedence: null,
                        Sparks: [spark])),
            ],
            IsolationWarnings: [],
            G2: [],
            Themes: new ReviewThemes(1, 0, new SortedDictionary<string, int>(StringComparer.Ordinal), 0, 0)
            {
                SparksTested = 8,
                SparksEligible = 1,
                SparksCaught = 1,
            });

        var transcript = DramaCreateRunner.BuildTranscript(run);
        Assert.Contains("- spark tests: 8 tested, 1 eligible, 1 caught", transcript, StringComparison.Ordinal);

        using var document = JsonDocument.Parse(JsonSerializer.Serialize(run, DramaCreateRunner.ReportJsonOptions));
        var beatSpark = document.RootElement.GetProperty("beats")[1].GetProperty("theme").GetProperty("sparks")[0];
        Assert.Equal("exhibitionism", beatSpark.GetProperty("theme").GetString());
        Assert.Equal(0.77m, beatSpark.GetProperty("wifeScore").GetDecimal());
        Assert.Equal(0.9463m, beatSpark.GetProperty("husbandScore").GetDecimal());
        Assert.Equal(0.728651m, beatSpark.GetProperty("product").GetDecimal());
        Assert.Equal(0.248295m, beatSpark.GetProperty("roll").GetDecimal());
        Assert.True(beatSpark.GetProperty("caught").GetBoolean());
        Assert.Equal(8, document.RootElement.GetProperty("themes").GetProperty("sparksTested").GetInt32());
    }

    [Fact]
    public void ARunWithNoThemeReport_SaysNothingRatherThanZero()
    {
        // A night whose journal carries no ignition report (an old journal, or a caller that does not run the theme model)
        // has `Themes: null`: the header prints no theme line and run.json says null, so "not measured" cannot be read as
        // "measured zero".
        var run = new ReviewRun(
            0,
            "session-no-theme",
            7,
            "Completed",
            Completed: true,
            LimitReached: false,
            MaxSteps: 1,
            StepsPlayed: 1,
            CommittedSteps: 1,
            WallMilliseconds: 1,
            LlmCalls: 0,
            LlmCallFailures: 0,
            LlmCallsByRole: new SortedDictionary<string, int>(StringComparer.Ordinal),
            FailedAtStep: null,
            FailureCode: null,
            FailureStage: null,
            FailureMessage: null,
            Crash: null,
            Genesis: new ReviewGenesis("auto-accept", "operator", null, [], []),
            Beats: [Beat(1)],
            IsolationWarnings: [],
            G2: []);

        var transcript = DramaCreateRunner.BuildTranscript(run);
        Assert.DoesNotContain("- themes:", transcript, StringComparison.Ordinal);
        Assert.DoesNotContain("- theme:", transcript, StringComparison.Ordinal);

        using var document = JsonDocument.Parse(JsonSerializer.Serialize(run, DramaCreateRunner.ReportJsonOptions));
        Assert.Equal(JsonValueKind.Null, document.RootElement.GetProperty("themes").ValueKind);
        Assert.Equal(JsonValueKind.Null, document.RootElement.GetProperty("beats")[0].GetProperty("theme").ValueKind);
    }

    [Fact]
    public async Task TheTranscriptIsWrittenAsUtf8WithoutBom_AndAnEmDashRoundTrips()
    {
        // UNDER-HIS-NOSE (2026-11-23): the transcript writer pins UTF-8 without a BOM. The operator's sweep showed an em
        // dash as `â€"` in a reader; that reading is the three UTF-8 bytes E2 80 94 decoded as Latin-1. This test writes a
        // real transcript through the runner's own write path and reads the bytes back: no BOM, the exact UTF-8 bytes for
        // the em dash, and never the Latin-1 mojibake.
        var run = new ReviewRun(
            0,
            "session-em-dash",
            7,
            "Completed",
            Completed: true,
            LimitReached: false,
            MaxSteps: 1,
            StepsPlayed: 1,
            CommittedSteps: 1,
            WallMilliseconds: 1,
            LlmCalls: 0,
            LlmCallFailures: 0,
            LlmCallsByRole: new SortedDictionary<string, int>(StringComparer.Ordinal),
            FailedAtStep: null,
            FailureCode: null,
            FailureStage: null,
            FailureMessage: null,
            Crash: null,
            Genesis: new ReviewGenesis("auto-accept", "operator", null, [], []),
            Beats: [Beat(1, scene: "He said it quietly \u2014 and then looked away \u2014 and nobody answered.")],
            IsolationWarnings: [],
            G2: []);

        var transcript = DramaCreateRunner.BuildTranscript(run);
        Assert.Contains("\u2014", transcript, StringComparison.Ordinal);

        var directory = Path.Combine(Path.GetTempPath(), "drama-transcript-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var path = Path.Combine(directory, "transcript.md");
            await DramaCreateRunner.WriteTranscriptAsync(path, transcript, CancellationToken.None).ConfigureAwait(false);
            var bytes = await File.ReadAllBytesAsync(path).ConfigureAwait(false);

            // No BOM: the markdown starts with '#'.
            Assert.Equal((byte)'#', bytes[0]);
            Assert.False(
                bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF,
                "the transcript must not start with a UTF-8 BOM");

            // The em dash is exactly E2 80 94, and the Latin-1 mojibake (`â€"`) is C3 A2 C2 80 C2 94 — absent.
            Assert.True(Sequence(bytes, 0xE2, 0x80, 0x94), "the em dash must be the three UTF-8 bytes E2 80 94");
            Assert.False(
                Sequence(bytes, 0xC3, 0xA2, 0xC2, 0x80, 0xC2, 0x94),
                "the transcript must not contain the Latin-1 reading of the em dash");

            // Decoding as UTF-8 returns the text unchanged; decoded as Latin-1 it would contain the mojibake, which is the
            // reader-side symptom this pins against.
            var decoded = await File.ReadAllTextAsync(path, System.Text.Encoding.UTF8).ConfigureAwait(false);
            Assert.Equal(transcript, decoded);
            Assert.Contains("\u2014", decoded, StringComparison.Ordinal);
            Assert.DoesNotContain("\u00E2\u0080\u0094", decoded, StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static bool Sequence(byte[] bytes, params byte[] needle)
    {
        for (var i = 0; i <= bytes.Length - needle.Length; i++)
        {
            var match = true;
            for (var j = 0; j < needle.Length; j++)
            {
                if (bytes[i + j] != needle[j])
                {
                    match = false;
                    break;
                }
            }

            if (match)
            {
                return true;
            }
        }

        return false;
    }

    private static ReviewBeat Beat(int step, ReviewTheme? theme = null, string scene = "A beat.")
        => new(
            StepIndex: step,
            Kind: "Moment",
            ClockStart: 10,
            ClockEnd: 20,
            StoryletId: "wife.socialize",
            StoryletTitle: "Socialize",
            LocationId: "living-room",
            LocationLabel: "Living room",
            Rung: "1",
            TempoId: "tempo.steady",
            Staged: [],
            Arrived: [],
            Checks: [],
            Crossing: false,
            IntimacyStep: false,
            Facts: [],
            Wife: new ReviewWifeDims(50m, 50m, 20m, 20m, 50m, 50m, 50m,
                new SortedDictionary<string, decimal>(StringComparer.Ordinal),
                new SortedDictionary<string, decimal>(StringComparer.Ordinal),
                new SortedDictionary<string, decimal>(StringComparer.Ordinal)),
            Drift: new ReviewDrift(1m, false, [],
                new SortedDictionary<string, decimal>(StringComparer.Ordinal),
                new SortedDictionary<string, decimal>(StringComparer.Ordinal)),
            KeepDistance: null,
            Eligibility: new ReviewKeepDistanceEligibility(false, false, [], 0m, 0m, 0m, 0m, 0m, false),
            Scene: scene,
            Summary: null,
            Positions: [],
            Theme: theme);
}
