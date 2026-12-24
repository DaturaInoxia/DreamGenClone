using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.RolePlay;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Application.StoryAnalysis.Abstractions;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;
using DreamGenClone.Infrastructure.RolePlay.Drama.Persistence;
using DreamGenClone.SessionHarness.Recording;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Genesis;
using DreamGenClone.Web.Application.RolePlay.Drama.Journal;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.Scenarios;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.Scenarios;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace DreamGenClone.SessionHarness.Drama;

/// <summary>One agent the beat staged, with the display name the reader saw.</summary>
internal sealed record ReviewStaged(string AgentId, string DisplayName, bool Principal);

/// <summary>One resolved check of the beat, with the branch it took and whether that branch is the landing one.</summary>
internal sealed record ReviewCheck(
    string CheckId,
    string Class,
    string SubjectAgentId,
    decimal RawPropensity,
    decimal Scale,
    decimal EffectivePropensity,
    decimal Draw,
    string OutcomeId,
    bool? Lands);

/// <summary>
/// The four gating/erosion dimensions after the beat: the values, the observed step delta, the drift that produced part of
/// it, and the residual the beat's own effects produced (<c>observed - drift</c>; a <c>tension-spike</c> fact shows here as
/// boundary -0.4 / conscience -0.25).
/// </summary>
internal sealed record ReviewWifeDims(
    decimal BoundaryFirmness,
    decimal Conscience,
    decimal Arousal,
    decimal Tension,
    decimal ImpulseControl,
    decimal SelfRegard,
    decimal Libido,
    IReadOnlyDictionary<string, decimal> Delta,
    IReadOnlyDictionary<string, decimal> DriftDelta,
    IReadOnlyDictionary<string, decimal> EffectDelta);

/// <summary>
/// The erosion pieces for one beat: elapsed hours, whether the exposure window was open, the rules that applied, the
/// total drift delta, and the part of it the four reviewed exposure rules produced.
/// </summary>
internal sealed record ReviewDrift(
    decimal ElapsedHours,
    bool Exposed,
    IReadOnlyList<string> AppliedRuleIds,
    IReadOnlyDictionary<string, decimal> Delta,
    IReadOnlyDictionary<string, decimal> ExposureDelta);

/// <summary>
/// The <c>wife.keep-distance</c> gate traced over the committed state after one beat: the real <see cref="CheckResolver"/>
/// propensity plus the terms it is composed from, so the resistance gate can be read from the same journaled state the
/// next selection used. <see cref="Drawn"/> is the plan's own resolved propensity when that storylet was the beat.
/// </summary>
internal sealed record ReviewKeepDistance(
    decimal RawPropensity,
    decimal EffectivePropensity,
    decimal Resistance,
    decimal Gate,
    decimal Appetite,
    bool FormulaMatches,
    decimal? DrawnPropensity,
    string? DrawnOutcome,
    bool? DrawnLands);

/// <summary>The journaled eligibility report's line for <c>wife.keep-distance</c> at that beat's selection.</summary>
internal sealed record ReviewKeepDistanceEligibility(
    bool Present,
    bool Eligible,
    IReadOnlyList<string> Failed,
    decimal IntentionStrength,
    decimal Interest,
    decimal EnvelopeFit,
    decimal TendencyBias,
    decimal Salience,
    bool Drawn);

/// <summary>One rendered position's prose, verbatim from the journal.</summary>
internal sealed record ReviewPosition(
    string AgentId,
    string DisplayName,
    string? Public,
    IReadOnlyList<string> Covert,
    string Private);

/// <summary>
/// LIVENESS (2026-11-22): the theme model's reading of one beat, verbatim from the journaled ignition report
/// (<c>StepPlan.Ignition</c>). <see cref="Ignited"/> and <see cref="Slot"/> are the slot this beat took, <see cref="Acts"/>
/// the live families whose act the draw chose, <see cref="Duds"/> the families released because no act landed in time, and
/// <see cref="NoActRefusals"/> how many spark tests the capability gate refused with <c>no-act-available</c>.
/// <see cref="Reservation"/> is the beat's reservation decision (<c>honoured</c>/<c>open</c>/<c>fulfilled</c>) and
/// <see cref="Precedence"/> says when a theme act outranked the escalation reservation.
/// </summary>
internal sealed record ReviewTheme(
    string? Ignited,
    string? Slot,
    IReadOnlyList<string> Acts,
    IReadOnlyList<string> Duds,
    int NoActRefusals,
    string? Reservation,
    string? ReservationTheme,
    string? Precedence,
    /// <summary>
    /// EMERGENT-SELECTION (2026-11-23): every spark the beat tested, verbatim (W, H, product, roll, caught, blocked).
    /// Kept on the beat so <c>run.json</c> answers "was the pool tested and why did nothing ignite?" — the question the
    /// 1.6.11 `--no-tendencies` sweep could not answer from the counters alone.
    /// </summary>
    IReadOnlyList<ReviewSpark>? Sparks = null,
    /// <summary>
    /// SECONDARY-THEMES (2026-11-23): the beat's theme acts with the slot and the reason each was allowed
    /// (<c>theme-act:&lt;reason&gt;:&lt;family&gt;</c>). Null on a journal row written before the field existed, in which
    /// case <see cref="Acts"/> is all a reader has.
    /// </summary>
    IReadOnlyList<ReviewAct>? ActRecords = null,
    /// <summary>
    /// TABLEAU-REACH (2026-11-23): the clauses that kept the live family's acts off this beat, from the reservation line
    /// (<c>fact:at-table</c>, <c>location(wife).privacy</c>, …). Empty when the reservation was honoured or the beats'
    /// acts failed for a reason other than their preconditions.
    /// </summary>
    IReadOnlyList<string>? Ineligible = null)
{
    /// <summary>How many theme families' sparks this beat tested.</summary>
    public int SparkTests => Sparks?.Count ?? 0;

    /// <summary>How many of the tested sparks were eligible (not blocked by a gate).</summary>
    public int SparksEligible => Sparks?.Count(spark => spark.Blocked is null) ?? 0;

    /// <summary>How many of the tested sparks caught.</summary>
    public int SparksCaught => Sparks?.Count(spark => spark.Caught) ?? 0;

    /// <summary>
    /// True when this beat has anything a reader should see about the theme model. EMERGENT-SELECTION (2026-11-23): a beat
    /// that tested sparks is now notable even when none ignited, because the 1.6.11 empty-tendency sweep read the old
    /// silence as "the ignition pass journaled nothing". The line says how many were tested and which gate blocked each.
    /// </summary>
    public bool Notable => Ignited is not null
        || Acts.Count > 0
        || Duds.Count > 0
        || NoActRefusals > 0
        || Ineligible is { Count: > 0 }
        || string.Equals(Reservation, "honoured", StringComparison.Ordinal)
        || SparkTests > 0;

    /// <summary>
    /// SECONDARY-THEMES (2026-11-23): true when the theme that took the slot did so on an act that is EXPECTED to become
    /// eligible (its only unmet condition is the scene/tableau state). The transcript prints it beside the ignition
    /// (`ignited public-facade (dominant, act=expected)`), which is the "why" a sweep needs when a theme the gate used to
    /// refuse ignites a beat or two before its tableau.
    /// </summary>
    public bool IgnitedExpected
    {
        get
        {
            if (Ignited is null || Sparks is null)
            {
                return false;
            }

            foreach (var spark in Sparks)
            {
                if (spark.Caught
                    && spark.ActExpected
                    && string.Equals(spark.Theme, Ignited, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}

/// <summary>
/// SECONDARY-THEMES (2026-11-23): one theme act the beat committed, as the transcript and <c>run.json</c> report it — the
/// family, the slot it came from and the reason it was allowed. The slot and the reason are strings (not the domain enum)
/// so the report reads as text and the analyser can match <see cref="Label"/>.
/// </summary>
internal sealed record ReviewAct(string Family, string Slot, string Reason)
{
    /// <summary>The journal token the transcript prints: <c>theme-act:&lt;reason&gt;:&lt;family&gt;</c>.</summary>
    public string Label => "theme-act:" + Reason + ":" + Family;

    /// <summary>The review projection of one journaled <see cref="ThemeActRecord"/>.</summary>
    public static ReviewAct From(ThemeActRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        return new ReviewAct(
            record.Family,
            record.Slot == ThemeSlot.Secondary ? "secondary" : "dominant",
            record.Reason);
    }
}

/// <summary>One tested spark, as the ignition journal wrote it.</summary>
internal sealed record ReviewSpark(
    string SparkId,
    string Theme,
    decimal Probability,
    decimal WifeScore,
    decimal HusbandScore,
    decimal Product,
    decimal Roll,
    bool Caught,
    string? Blocked)
{
    /// <summary>
    /// SECONDARY-THEMES (2026-11-23): true when the spark took its slot on an act that is EXPECTED to become eligible (the
    /// scene/tableau is one beat away). The transcript prints it as <c>act=expected</c>, the "why" the capability gate now
    /// allows an ignition it used to refuse.
    /// </summary>
    public bool ActExpected { get; init; }
}

/// <summary>
/// LIVENESS (2026-11-22): the per-session theme counters, read from the last committed beat's journaled report
/// (<see cref="ThemeCounters"/>). They are what the transcript header, <c>run.json</c> and the session analyser report:
/// how many themes ignited, how many acts landed (by family), how many themes were released <c>dud</c>, and how many
/// spark tests were refused because their family had no act available.
/// </summary>
internal sealed record ReviewThemes(
    int Ignitions,
    int Acts,
    IReadOnlyDictionary<string, int> ActsByFamily,
    int Duds,
    int NoActRefusals)
{
    /// <summary>
    /// SECONDARY-THEMES (2026-11-23): how many of <see cref="Acts"/> belonged to the secondary slot. The transcript header
    /// carries it as <c>secondary=N</c> beside the act total, because "6 acts" hid that all six were the dominant's while a
    /// live secondary never acted — the measured defect this slice fixes.
    /// </summary>
    public int SecondaryActs { get; init; }

    /// <summary>
    /// EMERGENT-SELECTION (2026-11-23): the run's spark-pool activity, summed from the per-beat journals. A zero ignition
    /// count with 192 sparks tested is a very different night from no theme model at all, and the header now says which.
    /// </summary>
    public int SparksTested { get; init; }

    /// <summary>How many of the tested sparks were eligible (not blocked by a gate).</summary>
    public int SparksEligible { get; init; }

    /// <summary>How many of the tested sparks caught.</summary>
    public int SparksCaught { get; init; }

    public static ReviewThemes From(ThemeCounters counters)
    {
        ArgumentNullException.ThrowIfNull(counters);
        return new ReviewThemes(counters.Ignitions, counters.Acts, counters.ActsByFamily, counters.Duds, counters.NoActRefusals)
        {
            SecondaryActs = counters.SecondaryActs,
        };
    }

    /// <summary>The transcript header line, the same shape the analyser reads.</summary>
    public string Summary()
    {
        var acts = new List<string>(ActsByFamily.Count);
        foreach (var pair in ActsByFamily)
        {
            acts.Add(pair.Key + "=" + pair.Value.ToString(CultureInfo.InvariantCulture));
        }

        return "ignitions=" + Ignitions.ToString(CultureInfo.InvariantCulture)
            + " acts=" + Acts.ToString(CultureInfo.InvariantCulture)
            + (acts.Count == 0 ? string.Empty : " (" + string.Join(",", acts) + ")")
            + " duds=" + Duds.ToString(CultureInfo.InvariantCulture)
            + " no-act=" + NoActRefusals.ToString(CultureInfo.InvariantCulture)
            + " secondary=" + SecondaryActs.ToString(CultureInfo.InvariantCulture);
    }
}

/// <summary>One committed beat of the run, from its own journal row.</summary>
internal sealed record ReviewBeat(
    int StepIndex,
    string Kind,
    int ClockStart,
    int ClockEnd,
    string StoryletId,
    string StoryletTitle,
    string LocationId,
    string LocationLabel,
    string Rung,
    string TempoId,
    IReadOnlyList<ReviewStaged> Staged,
    IReadOnlyList<string> Arrived,
    IReadOnlyList<ReviewCheck> Checks,
    bool Crossing,
    bool IntimacyStep,
    IReadOnlyList<string> Facts,
    ReviewWifeDims Wife,
    ReviewDrift Drift,
    ReviewKeepDistance? KeepDistance,
    ReviewKeepDistanceEligibility Eligibility,
    string Scene,
    string? Summary,
    IReadOnlyList<ReviewPosition> Positions,
    /// <summary>S2: the scene brief the beat was written under, verbatim from the plan (null for a pre-frame plan).</summary>
    SceneBrief? Brief = null,
    /// <summary>
    /// S3: the prose deviations the step journaled, verbatim (the prose/fact seam's note among them). The transcript and
    /// the analyser print them, so a prose landing the plan overrode is visible rather than silent.
    /// </summary>
    IReadOnlyList<string>? Deviations = null,
    /// <summary>
    /// LIVENESS (2026-11-22): this beat's theme record, read from the journaled ignition report. Null when the plan
    /// carries no report (a prologue, or a journal written before the theme model existed).
    /// </summary>
    ReviewTheme? Theme = null,
    /// <summary>
    /// STEP 1 — THE PARTY AS CONCURRENT ARENAS (2026-11-23): every activity arena LIVE at this beat's clock, read from the
    /// plan (who each arena expected and who was actually there). Null when the scenario declares no schedule or the
    /// journal predates it. The transcript prints one compact line per beat, so a sweep can see what was available.
    /// </summary>
    IReadOnlyList<ArenaReading>? Arenas = null,
    /// <summary>
    /// STEP 11 — THE CHOOSER: the activity's verdict and the four terms it was scored on, verbatim from the plan
    /// (<see cref="ArenaCard"/>). The transcript prints one <c>- arena</c> line per beat and the analyser's
    /// <c>--- arenas ---</c> section counts played/passed/skipped; null when the scenario declares no schedule or the
    /// journal predates the chooser.
    /// </summary>
    ArenaCard? Arena = null);

/// <summary>One genesis diagnostic the accepted seed carried (a GEN-W02 dead hand is the warning that matters here).</summary>
internal sealed record ReviewDiagnostic(string Code, string Severity, string Message, bool BlocksStart);

/// <summary>The wife's profile as the accepted genesis seed recorded it (before the first beat moved anything).</summary>
internal sealed record ReviewWifeProfile(
    string AgentId,
    string DisplayName,
    string Personality,
    string SexualSelf,
    IReadOnlyDictionary<string, decimal> Dimensions);

/// <summary>The cast and the diagnostics the accepted genesis seed recorded.</summary>
internal sealed record ReviewGenesis(
    string Mode,
    string? AcceptedBy,
    string? Climate,
    IReadOnlyList<ReviewWifeProfile> Cast,
    IReadOnlyList<ReviewDiagnostic> Diagnostics);

/// <summary>The present-but-isolated guard's warning for one run.</summary>
internal sealed record ReviewIsolation(
    string EventKind,
    string Severity,
    string Summary,
    string MetadataJson);

/// <summary>
/// ENDINGS ARE OFFERED, NOT FORCED (2026-11-22): one journaled ending event from the run's debug log.
/// <see cref="Kind"/> is <c>available</c>, <c>taken</c> or <c>resumed</c>; <see cref="StepIndex"/> is the beat the offer
/// appeared on / the ending was taken at (null for a resume, which has no beat), and <see cref="ClosingStoryletId"/> is
/// the chosen closing for the two ending events.
/// </summary>
internal sealed record ReviewEnding(
    string Kind,
    int? StepIndex,
    string? ClosingStoryletId,
    string? Reason,
    int? HeadStepIndex);

/// <summary>One G2 check, in the same shape and with the same ids the <c>drama</c> command prints.</summary>
internal sealed record ReviewG2Check(string Id, string Label, bool Passed, string Detail);

/// <summary>The journaled failed step a crashed or failed run left behind: where, what storylet, and the code/stage.</summary>
internal sealed record ReviewFailedStep(
    int StepIndex,
    string? StoryletId,
    string? Code,
    string? Stage,
    string? Message);

/// <summary>One created and auto-played session: what it became, what it cost, and what happened in it.</summary>
internal sealed record ReviewRun(
    int RunIndex,
    string SessionId,
    long Seed,
    string Status,
    bool Completed,
    bool LimitReached,
    int MaxSteps,
    int StepsPlayed,
    int CommittedSteps,
    long WallMilliseconds,
    int LlmCalls,
    int LlmCallFailures,
    IReadOnlyDictionary<string, int> LlmCallsByRole,
    string? FailedAtStep,
    string? FailureCode,
    string? FailureStage,
    string? FailureMessage,
    string? Crash,
    ReviewGenesis Genesis,
    IReadOnlyList<ReviewBeat> Beats,
    IReadOnlyList<ReviewIsolation> IsolationWarnings,
    IReadOnlyList<ReviewG2Check> G2,
    /// <summary>
    /// The transport fault this session was retried after (iteration 9). A provider <c>HttpRequestException</c> is not an
    /// engine outcome, so auto-play is retried ONCE from the state already committed; when the retry succeeds this carries
    /// the first attempt's failure, so a report can never mistake a flake for the night's result. Null when no retry
    /// happened.
    /// </summary>
    string? RetriedAfterCrash = null,
    /// <summary>
    /// SESSION SURVIVAL (2026-11-22): the per-class count of the committed prose deviations this session journaled
    /// (<see cref="ProseDeviations.Tally"/>). The keys are the named codes plus <c>other</c> for the pre-existing
    /// unconfirmed/guard families, so a sweep can report which survival class a night needed instead of one flat total.
    /// </summary>
    IReadOnlyDictionary<string, int>? DeviationsByClass = null,
    /// <summary>
    /// ENDINGS ARE OFFERED, NOT FORCED (2026-11-22): the ending events the run journaled — the offer(s) that appeared,
    /// the ending the operator (the harness) took, and any resume. Null on a run that never reached an ending, so the
    /// report and the analyser can say "none" rather than guessing from the beats.
    /// </summary>
    IReadOnlyList<ReviewEnding>? Endings = null,
    /// <summary>
    /// LIVENESS (2026-11-22): the per-session theme counters (ignitions, acts by family, dud releases, no-act refusals),
    /// read from the last committed beat's journaled ignition report. Null on a run with no theme report at all, so a
    /// report can say "not measured" instead of printing zeros that look like a measured zero.
    /// </summary>
    ReviewThemes? Themes = null,
    /// <summary>
    /// D-026 (2026-11-28): every extraction DISCARD the night made, counted by the fact type it refused. A discard is a
    /// claim the engine decided not to believe, and until now the only record was the per-step
    /// <c>extraction.discarded</c> array — readable one beat at a time and countable nowhere. Null on a run with no
    /// discards, so the report can say "none" rather than printing a zero that looks like a measurement.
    /// </summary>
    IReadOnlyDictionary<string, int>? DiscardsByFactType = null,
    /// <summary>
    /// D-527 Phase 7 Slice 7B (Handoff 09 §5.3): mandatory pre-step-1 GenesisValidationGate report.
    /// </summary>
    GenesisValidationReport? GenesisValidation = null);

/// <summary>The whole <c>drama-create</c> run report, written to <c>--out/report.json</c>.</summary>
internal sealed record ReviewSessionReport(
    string Command,
    string Scenario,
    string ScenarioId,
    string Profile,
    string? WifePersonality,
    string? WifeSexualSelf,
    IReadOnlyList<DramaDimensionPin> WifeDimensionPins,
    long? RequestedSeed,
    int MaxSteps,
    string SourceDb,
    IReadOnlyDictionary<string, string> Paths,
    IReadOnlyList<ReviewRun> Runs,
    /// <summary>CUCKOLD COMPLETE (2026-11-23): the husband preset the run asked for, or null for the drawn one.</summary>
    string? HusbandPersonality = null,
    /// <summary>OPERATOR CORRECTION (2026-11-24): the scenario characters named for the other-man slots, in order.</summary>
    IReadOnlyList<string>? OtherCharacters = null,
    /// <summary>CUCKOLD COMPLETE (2026-11-23): the husband pins, so a sweep's report says what it pinned.</summary>
    IReadOnlyList<DramaDimensionPin>? HusbandDimensionPins = null);

/// <summary>The services <c>drama-create</c> drives, composed from the web container (the same path the UI uses).</summary>
internal sealed record DramaCreateServices(
    IScenarioService Scenarios,
    ISceneAssetService Assets,
    ICharacterProfileService Profiles,
    /// <summary>D-135: the one owner to links to approved-image path, used to pin each character's wardrobe catalogue.</summary>
    ICharacterWardrobeReadinessResolver WardrobeReadiness,
    /// <summary>D-135: the configured, role-scoped garment lean, read at genesis acceptance to choose the first outfit.</summary>
    IWardrobeLeanRuleRepository WardrobeLeanRules,
    IDramaCatalogStore Catalog,
    IDramaSessionStore SessionStore,
    IDramaSessionService Sessions,
    IDramaJournalStore Journal,
    DramaReplayer Replayer,
    ISessionService LegacySessions,
    IRolePlayStateRepository Turns,
    string ConnectionString,
    /// <summary>
    /// S3: the concrete step pipeline, so a validation run can play a PINNED storylet at a chosen journal step. The
    /// service above is the same object's facade; this is the request-level entry point the pin needs, and the harness
    /// only uses it when <c>--pin-storylet</c> is given.
    /// </summary>
    DramaStepOrchestrator Orchestrator);

/// <summary>
/// The <c>drama-create</c> runner (operator request 2026-11-18): create a Drama session for a scenario and seed, apply the
/// wife's preset/dimension overrides through the same genesis draft-edit path the review screen calls, accept it as the
/// operator would, then auto-play N steps with the real completion client.
/// <para>
/// Nothing here forks the creation path: <see cref="DramaSessionCreation.LoadOptionsAsync"/>/<see cref="DramaSessionCreation.BuildSettings"/>/
/// <see cref="DramaSessionCreation.CreateAsync"/> write the header, the live locations projection and voyeur resolution
/// are the ones the web component runs, and <see cref="IDramaSessionService.CreateGenesisDraftAsync"/>,
/// <see cref="IDramaSessionService.EditGenesisDraftAsync"/> and <see cref="IDramaSessionService.AcceptGenesisAsync"/> are the
/// same calls the review screen makes.
/// </para>
/// </summary>
internal static class DramaCreateRunner
{
    internal const string KeepDistanceId = "wife.keep-distance";
    private const string WifeRole = "wife";
    private const string OtherRole = "other";
    private const string HusbandRole = "husband";

    internal static readonly JsonSerializerOptions ReportJsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
    };

    internal static DramaCreateServices CreateLive(IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(services);

        return new DramaCreateServices(
            services.GetRequiredService<IScenarioService>(),
            services.GetRequiredService<ISceneAssetService>(),
            services.GetRequiredService<ICharacterProfileService>(),
            services.GetRequiredService<ICharacterWardrobeReadinessResolver>(),
            services.GetRequiredService<IWardrobeLeanRuleRepository>(),
            services.GetRequiredService<IDramaCatalogStore>(),
            services.GetRequiredService<IDramaSessionStore>(),
            services.GetRequiredService<IDramaSessionService>(),
            services.GetRequiredService<IDramaJournalStore>(),
            services.GetRequiredService<DramaReplayer>(),
            services.GetRequiredService<ISessionService>(),
            services.GetRequiredService<IRolePlayStateRepository>(),
            services.GetRequiredService<Microsoft.Extensions.Options.IOptions<DreamGenClone.Infrastructure.Configuration.PersistenceOptions>>().Value.ConnectionString,
            services.GetRequiredService<DramaStepOrchestrator>());
    }

    /// <summary>
    /// Runs <c>--runs</c> independent sessions. Every session is created from scratch with the same scenario and profile
    /// and seed <c>baseSeed + i</c>, then auto-played for at most <c>--max-steps</c> steps. A crash or a policy-failed step
    /// is recorded on that run (with the journal code and the step it happened on) and the remaining runs still run.
    /// </summary>
    internal static async Task<int> RunAsync(
        DramaCreateServices services,
        DramaCreateCommand command,
        HarnessRunPaths paths,
        Func<IReadOnlyList<RecordedCall>> calls,
        TextWriter output,
        CancellationToken cancellationToken = default)
    {
        var report = await RunAndReturnReportAsync(services, command, paths, calls, output, cancellationToken)
            .ConfigureAwait(false);

        var clean = report.Runs.All(run =>
            run.Crash is null
            && run.FailureCode is null
            && (run.GenesisValidation is null || run.GenesisValidation.Passed)
            && (run.Completed || (command.LiveFreshGenesis && run.StepsPlayed == command.MaxSteps
                && run.G2.Any(check => string.Equals(check.Id, "g2-5-replay", StringComparison.Ordinal) && check.Passed))));
        return clean ? 0 : 4;
    }

    internal static async Task<ReviewSessionReport> RunAndReturnReportAsync(
        DramaCreateServices services,
        DramaCreateCommand command,
        HarnessRunPaths paths,
        Func<IReadOnlyList<RecordedCall>> calls,
        TextWriter output,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(calls);
        ArgumentNullException.ThrowIfNull(output);

        var scenario = await ResolveScenarioAsync(services, command.Scenario, cancellationToken).ConfigureAwait(false);
        var baseSeed = command.Seed is long explicitSeed ? explicitSeed : DramaSessionCreation.NewSeedValue();
        var profile = DescribeProfile(command);
        Directory.CreateDirectory(paths.Root);
        Directory.CreateDirectory(paths.TranscriptsDir);

        var runs = new List<ReviewRun>(command.Runs);
        for (var runIndex = 0; runIndex < command.Runs; runIndex++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var seed = unchecked(baseSeed + runIndex);

            output.WriteLine(
                $"drama-create run {runIndex + 1}/{command.Runs}: scenario '{scenario.Name}', seed {seed}, profile {profile}");

            var run = await RunOneAsync(services, command, paths, scenario, runIndex, seed, calls, output, cancellationToken)
                .ConfigureAwait(false);
            runs.Add(run);
            await WriteRunArtifactsAsync(paths, Path.Combine(paths.Root, $"run-{runIndex}"), run, cancellationToken)
                .ConfigureAwait(false);

            output.WriteLine(
                $"  session {run.SessionId}: {run.Status}, {run.StepsPlayed} step(s), "
                + $"{run.LlmCalls} call(s), {run.WallMilliseconds} ms"
                + (run.FailedAtStep is null ? string.Empty : $", FAILED at {run.FailedAtStep} ({run.FailureCode}: {run.FailureMessage})"));
        }

        var pathsWritten = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["root"] = paths.Root,
            ["report"] = Path.Combine(paths.Root, "report.json"),
            ["sessionIds"] = Path.Combine(paths.Root, "session-ids.txt"),
            ["runs"] = Path.Combine(paths.Root, "run-*"),
        };

        var report = new ReviewSessionReport(
            "drama-create",
            scenario.Name is { Length: > 0 } scenarioName ? scenarioName : scenario.Id,
            scenario.Id,
            profile,
            command.WifePersonality,
            command.WifeSexualSelf,
            command.WifeDimensions,
            command.Seed,
            command.MaxSteps,
            command.SourceDb,
            pathsWritten,
            runs,
            command.HusbandPersonality,
            command.OtherCharacters,
            command.HusbandDimensions);

        await File.WriteAllTextAsync(
            Path.Combine(paths.Root, "report.json"),
            JsonSerializer.Serialize(report, ReportJsonOptions),
            cancellationToken).ConfigureAwait(false);

        var sessionIds = new StringBuilder();
        foreach (var run in runs)
        {
            sessionIds.AppendLine(run.SessionId);
        }

        await File.WriteAllTextAsync(
            Path.Combine(paths.Root, "session-ids.txt"),
            sessionIds.ToString(),
            cancellationToken).ConfigureAwait(false);

        output.WriteLine($"created session id(s): {string.Join(", ", runs.Select(run => run.SessionId))}");
        output.WriteLine($"report: {Path.Combine(paths.Root, "report.json")}");
        foreach (var run in runs)
        {
            output.WriteLine($"  run {run.RunIndex}: {Path.Combine(paths.Root, $"run-{run.RunIndex}")}");
        }

        return report;
    }

    private static async Task<ReviewRun> RunOneAsync(
        DramaCreateServices services,
        DramaCreateCommand command,
        HarnessRunPaths paths,
        Scenario scenario,
        int runIndex,
        long seed,
        Func<IReadOnlyList<RecordedCall>> calls,
        TextWriter output,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        var callsBefore = calls().Count;
        var runDirectory = Path.Combine(paths.Root, $"run-{runIndex}");
        Directory.CreateDirectory(runDirectory);

        string sessionId;
        SessionSettings settings;
        IReadOnlyList<string> expectedCastAgentIds;
        IReadOnlyDictionary<string, SessionPresetOverride> requestedPresetOverrides;
        try
        {
            (sessionId, settings, expectedCastAgentIds, requestedPresetOverrides) =
                await CreateHeaderAsync(services, command, paths, scenario, runIndex, seed, output, cancellationToken)
                    .ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            stopwatch.Stop();
            return FailedRun(runIndex, "unknown", seed, command, callsBefore, calls, stopwatch, exception, null);
        }

        ReviewGenesis genesis;
        DramaSessionRecord session;
        GenesisValidationReport genesisValidation;
        try
        {
            await services.Sessions.CreateGenesisDraftAsync(sessionId, cancellationToken).ConfigureAwait(false);
            await ApplyProfileAsync(services, sessionId, command, cancellationToken).ConfigureAwait(false);
            var accepted = await services.Sessions.AcceptGenesisAsync(sessionId, cancellationToken).ConfigureAwait(false);
            genesis = BuildGenesis(accepted);
            session = await services.SessionStore.GetSessionAsync(sessionId, cancellationToken).ConfigureAwait(false)
                ?? throw new InvalidOperationException($"Drama session '{sessionId}' disappeared after genesis.");

            // D-527 Phase 7 Slice 7B (Handoff 09 §5.3): mandatory GenesisValidationGate BEFORE step 1.
            // If any check fails, stop immediately before burning any LLM render call.
            genesisValidation = await GenesisValidationGate.ValidateAsync(
                services.SessionStore,
                services.Journal,
                services.Catalog,
                services.Replayer,
                sessionId,
                new GenesisValidationExpectations(
                    ExpectedAgentIds: expectedCastAgentIds,
                    RequestedPresetOverrides: requestedPresetOverrides),
                cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            stopwatch.Stop();
            return FailedRun(runIndex, sessionId, seed, command, callsBefore, calls, stopwatch, exception, sessionId);
        }

        if (!genesisValidation.Passed)
        {
            stopwatch.Stop();
            var callsThisRunOnGateFail = calls().Skip(callsBefore).ToList();
            return new ReviewRun(
                runIndex,
                sessionId,
                seed,
                GenesisValidationReport.VerdictFailed,
                Completed: false,
                LimitReached: false,
                command.MaxSteps,
                StepsPlayed: 0,
                CommittedSteps: 1,
                stopwatch.ElapsedMilliseconds,
                callsThisRunOnGateFail.Count,
                callsThisRunOnGateFail.Count(call => call.Error is not null),
                CallsByRole(callsThisRunOnGateFail),
                FailedAtStep: "genesis-validation",
                FailureCode: GenesisValidationReport.VerdictFailed,
                FailureStage: "GenesisValidationGate",
                FailureMessage: string.Join("; ", genesisValidation.Failures),
                Crash: null,
                genesis,
                Beats: [],
                IsolationWarnings: [],
                G2: [],
                GenesisValidation: genesisValidation);
        }

        DramaAutoPlayResult? autoPlay = null;
        string? crash = null;
        string? retriedAfterCrash = null;

        var introductionsByStep = BuildIntroductionSchedule(command.Introductions);

        // A provider transport fault (HttpRequestException: "Error while copying content to a stream") is not an engine
        // outcome: iteration 8 lost two of five seeds to it. Retry ONCE, resuming from the state already committed (the
        // session is durable), and record that the retry happened so the report never presents a flake as a night.
        var committedBefore = 0;
        for (var attempt = 1; attempt <= 2; attempt++)
        {
            try
            {
                var budget = attempt == 1 ? command.MaxSteps : Math.Max(1, command.MaxSteps - committedBefore);
                var pins = command.StoryletPins;
                var granularity = command.Granularity is DramaGranularity g ? g : DramaGranularity.Normal;
                if ((pins is null || pins.Count == 0)
                    && !command.IgnoreProseMoves
                    && !command.AgentDirected
                    && introductionsByStep.Count == 0)
                {
                    autoPlay = await DramaAutoPlay.RunAsync(
                            services.Sessions,
                            sessionId,
                            budget,
                            granularity,
                            cancellationToken)
                        .ConfigureAwait(false);
                }
                else
                {
                    var byStep = new SortedDictionary<int, string>();
                    if (pins is not null)
                    {
                        foreach (var pin in pins)
                        {
                            byStep[pin.StepIndex] = pin.StoryletId;
                        }
                    }

                    autoPlay = await DramaAutoPlay.RunAsync(
                            async token =>
                            {
                                var current = await services.SessionStore
                                    .GetSessionAsync(sessionId, token).ConfigureAwait(false);
                                var nextStep = (current is not null ? current.HeadStepIndex : 0) + 1;

                                if (introductionsByStep.TryGetValue(nextStep, out var introSpec))
                                {
                                    var admitted = await ExecuteIntroductionAsync(services, sessionId, introSpec, token)
                                        .ConfigureAwait(false);
                                    return new DramaStepResult(
                                        admitted.StepId,
                                        admitted.StepIndex,
                                        DramaStepStatus.Committed,
                                        DramaStepKind.CastAdmission,
                                        FailureCode: null,
                                        FailureMessage: null,
                                        admitted.StateHashAfter,
                                        SessionCompleted: false,
                                        ProjectionTurnId: null,
                                        ProjectionFailed: false,
                                        ProjectionFailureCode: null);
                                }

                                if (byStep.Count == 0 && !command.IgnoreProseMoves && !command.AgentDirected)
                                {
                                    return await services.Sessions.PlayStepAsync(sessionId, granularity, token)
                                        .ConfigureAwait(false);
                                }

                                byStep.TryGetValue(nextStep, out var pinnedId);
                                return await services.Orchestrator.PlayStepAsync(
                                    new DramaStepRequest(
                                        sessionId,
                                        new SortedDictionary<string, string>(StringComparer.Ordinal),
                                        pinnedId,
                                        granularity,
                                        command.IgnoreProseMoves,
                                        AgentDirected: command.AgentDirected),
                                    token).ConfigureAwait(false);
                            },
                            budget,
                            cancellationToken)
                        .ConfigureAwait(false);
                }

                crash = null;
                break;
            }
            catch (HttpRequestException exception)
            {
                crash = Describe(exception);
                if (attempt == 2)
                {
                    break;
                }

                retriedAfterCrash = crash;
                committedBefore = await CountCommittedStepsAsync(
                    services.ConnectionString,
                    sessionId,
                    cancellationToken).ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                crash = Describe(exception);
                break;
            }
        }

        stopwatch.Stop();
        var finished = await services.SessionStore.GetSessionAsync(sessionId, cancellationToken).ConfigureAwait(false)
            ?? session;

        var (beats, committedSteps, committed) = await AnalyzeAsync(
            services, finished, settings, cancellationToken).ConfigureAwait(false);

        var (replayMatches, replayError) = await ReplayMatchesAsync(services, finished, cancellationToken).ConfigureAwait(false);
        var g2 = BuildG2(
            finished,
            autoPlay,
            beats,
            committed,
            committedSteps,
            replayMatches,
            replayError);

        var failedStep = autoPlay?.FailedStep;
        var failedJournal = await ReadFailedStepAsync(services.ConnectionString, sessionId, cancellationToken)
            .ConfigureAwait(false);
        string? failedAt = null;
        string? failureCode = failedStep?.FailureCode ?? failedJournal?.Code;
        string? failureStage = failedJournal?.Stage;
        string? failureMessage = failedStep?.FailureMessage ?? failedJournal?.Message;
        if (failedStep is not null)
        {
            var storylet = beats.FirstOrDefault(beat => beat.StepIndex == failedStep.StepIndex)?.StoryletId;
            failedAt = $"step {failedStep.StepIndex}" + (storylet is null ? string.Empty : $" ({storylet})");
        }
        else if (failedJournal is not null)
        {
            failedAt = $"step {failedJournal.StepIndex}"
                + (failedJournal.StoryletId is null ? string.Empty : $" ({failedJournal.StoryletId})");
        }

        var isolation = await ReadIsolationWarningsAsync(services.ConnectionString, sessionId, cancellationToken)
            .ConfigureAwait(false);
        var endings = await ReadEndingEventsAsync(services.ConnectionString, sessionId, cancellationToken)
            .ConfigureAwait(false);

        var callsThisRun = calls().Skip(callsBefore).ToList();
        var deviationsByClass = ProseDeviations.Tally(
            committed.SelectMany(step => ReadDeviations(step)),
            out _);
        var discardsByFactType = ReadDiscards(committed);
        var themes = ReadThemes(committed);
        if (themes is not null)
        {
            // EMERGENT-SELECTION (2026-11-23): sum the per-beat spark pool so the header distinguishes "the theme model
            // ran and nothing caught" from "the theme model never ran". Each spark is tested on every ordinary beat; a
            // zero ignition count with 192 tested sparks is the base mode working, not a dead pass.
            themes = themes with
            {
                SparksTested = beats.Sum(beat => beat.Theme?.SparkTests ?? 0),
                SparksEligible = beats.Sum(beat => beat.Theme?.SparksEligible ?? 0),
                SparksCaught = beats.Sum(beat => beat.Theme?.SparksCaught ?? 0),
            };
        }

        var run = new ReviewRun(
            runIndex,
            sessionId,
            seed,
            finished.Status.ToString(),
            autoPlay?.Completed ?? finished.Status == DramaSessionStatus.Completed,
            autoPlay?.LimitReached ?? false,
            command.MaxSteps,
            autoPlay?.Steps.Count ?? beats.Count,
            committedSteps,
            stopwatch.ElapsedMilliseconds,
            callsThisRun.Count,
            callsThisRun.Count(call => call.Error is not null),
            CallsByRole(callsThisRun),
            failedAt,
            failureCode,
            failureStage,
            failureMessage,
            crash,
            genesis,
            beats,
            isolation,
            g2,
            retriedAfterCrash,
            deviationsByClass,
            endings,
            themes,
            discardsByFactType,
            genesisValidation);

        return run;
    }

    /// <summary>
    /// LIVENESS (2026-11-22): the run's per-session theme counters, read from the LAST committed beat's journaled report
    /// (the report carries the running totals). Null when no beat journaled one — an old journal, or a run that never
    /// reached a selection — so the report can distinguish "not measured" from a measured zero.
    /// </summary>
    private static ReviewThemes? ReadThemes(IReadOnlyList<DramaStepRecord> committed)
    {
        foreach (var step in committed.OrderByDescending(record => record.StepIndex))
        {
            if (step.Kind == DramaStepKind.Genesis)
            {
                continue;
            }

            if (ThemeCounters.ReadFromPlan(step.PlanJson) is { } counters)
            {
                return ReviewThemes.From(counters);
            }
        }

        return null;
    }

    /// <summary>
    /// A run that never reached a playable session. The session id is kept when creation reached the header write, so the
    /// operator can open the half-created session instead of hunting for it; the error carries the journal code.
    /// </summary>
    private static ReviewRun FailedRun(
        int runIndex,
        string sessionId,
        long seed,
        DramaCreateCommand command,
        int callsBefore,
        Func<IReadOnlyList<RecordedCall>> calls,
        Stopwatch stopwatch,
        Exception exception,
        string? knownSessionId)
    {
        var failed = calls().Skip(callsBefore).ToList();
        return new ReviewRun(
            runIndex,
            knownSessionId ?? sessionId,
            seed,
            knownSessionId is null ? "CreationFailed" : "GenesisFailed",
            Completed: false,
            LimitReached: false,
            command.MaxSteps,
            StepsPlayed: 0,
            CommittedSteps: 0,
            stopwatch.ElapsedMilliseconds,
            failed.Count,
            failed.Count(call => call.Error is not null),
            CallsByRole(failed),
            FailedAtStep: knownSessionId is null ? "creation" : "genesis",
            FailureCode: CodeOf(exception),
            FailureStage: null,
            FailureMessage: exception.Message,
            Crash: Describe(exception),
            Genesis: new ReviewGenesis("Unknown", null, null, [], []),
            Beats: [],
            IsolationWarnings: [],
            G2: []);
    }

    /// <summary>
    /// Creates the session header through the real <see cref="DramaSessionCreation"/> + <see cref="SessionCastBuilder"/>
    /// pipeline (per-session other-man add/remove, voyeur flags, library bodies, wardrobe catalogue, location
    /// projection, concrete <c>AgentId</c>-keyed <see cref="SessionSettings.PresetOverrides"/>, and initial catalog
    /// pins). Never mutates the active catalog <see cref="ScenarioSetup"/> row.
    /// </summary>
    internal static async Task<(
        string SessionId,
        SessionSettings Settings,
        IReadOnlyList<string> ExpectedAgentIds,
        IReadOnlyDictionary<string, SessionPresetOverride> RequestedPresetOverrides)> CreateHeaderAsync(
        DramaCreateServices services,
        DramaCreateCommand command,
        HarnessRunPaths paths,
        Scenario scenario,
        int runIndex,
        long seed,
        TextWriter output,
        CancellationToken cancellationToken)
    {
        var options = await DramaSessionCreation.LoadOptionsAsync(
            services.Catalog, scenario, services.Assets, cancellationToken).ConfigureAwait(false);

        var baseSetup = options.EffectiveSetup
            ?? await DramaSessionCreation.LoadActiveSetupAsync(services.Catalog, options.ScenarioId, cancellationToken)
                .ConfigureAwait(false);

        // Existing --other-character reorders other men already in ScenarioSetup.Cast.
        baseSetup = ApplyOtherCharacterOrder(baseSetup, command.OtherCharacters);

        // D-527 Slice 7B (I-66b): per-session --remove-other / --add-other via DramaSessionCreation & SessionCastBuilder.
        var castEdits = BuildSessionCastEdits(options, baseSetup, command);
        var editedSetup = castEdits.Count == 0
            ? baseSetup
            : await DramaSessionCreation.ApplyCastEditsAsync(
                services.Catalog,
                baseSetup,
                options.ScenarioId,
                castEdits,
                scenario.DefaultPersonaCharacterId,
                cancellationToken).ConfigureAwait(false);

        var withVoyeurFlags = await DramaCastVoyeurResolver.ResolveAsync(
            scenario, editedSetup, services.Profiles, cancellationToken).ConfigureAwait(false);
        var withLibraryBodies = await DramaSessionCreation.ResolveLibraryBodiesAsync(
            services.Catalog, options.ScenarioId, withVoyeurFlags, cancellationToken).ConfigureAwait(false);
        var withWardrobe = await DramaWardrobeResolver.ResolveCatalogueAsync(
            withLibraryBodies, services.WardrobeReadiness, cancellationToken).ConfigureAwait(false);
        var resolvedSetup = await DramaLocationsProjector.ProjectAsync(
            scenario, withWardrobe, services.Assets, cancellationToken).ConfigureAwait(false);

        var effectiveOptions = await ReloadOptionsForResolvedSetupAsync(
            services.Catalog, scenario, options, resolvedSetup, cancellationToken).ConfigureAwait(false);

        // Resolve concrete AgentId-keyed PresetOverrides (fixing I-66b so Dean and Sam get independent presets).
        var presetOverrides = ResolveActorPresetOverrides(resolvedSetup.Cast, command);

        var chosenTendencies = command.NoTendencies
            ? (IReadOnlyList<DramaTendencyOption>)[]
            : command.Tendencies is { Count: > 0 } pinned
                ? effectiveOptions.Tendencies.Where(option => pinned.Contains(option.TendencyId, StringComparer.Ordinal)).ToList()
                : effectiveOptions.Tendencies;

        var settings = DramaSessionCreation.BuildSettings(
            effectiveOptions,
            effectiveOptions.TendencyInfluence.Value,
            effectiveOptions.CrossingPropensityScale.Value,
            effectiveOptions.IntensityFloor.Value,
            effectiveOptions.IntensityCeiling.Value,
            intensityPin: null,
            chosenTendencies,
            effectiveOptions.AgentControl,
            scenario.DefaultPersonaCharacterId,
            string.IsNullOrWhiteSpace(effectiveOptions.Arrangement.Value) ? "none" : effectiveOptions.Arrangement.Value,
            GenesisMode.Review,
            autoPlay: false,
            presetOverrides: presetOverrides.Count == 0 ? null : presetOverrides);

        var pinnedCatalogJson = await DramaSessionCreation.BuildPinnedCatalogJsonAsync(
            services.Catalog, options.ScenarioId, resolvedSetup, cancellationToken).ConfigureAwait(false);
        var resolvedSetupJson = JsonSerializer.Serialize(resolvedSetup, DramaJson.Options);

        var title = command.LiveFreshGenesis
            ? $"Drama harness - {scenario.Name} — {DescribeProfile(command)}"
            : $"{scenario.Name} — {DescribeProfile(command)} (run {runIndex})";

        var created = await DramaSessionCreation.CreateAsync(
            services.LegacySessions,
            services.SessionStore,
            options.ScenarioId,
            title,
            scenario.DefaultPersonaCharacterId,
            "You",
            settings,
            seed,
            resolvedSetupJson,
            cancellationToken,
            pinnedCatalogJson).ConfigureAwait(false);

        if (command.LiveFreshGenesis)
        {
            Directory.CreateDirectory(paths.Root);
            await File.WriteAllTextAsync(
                Path.Combine(paths.Root, "session-id.txt"),
                created.SessionId,
                cancellationToken).ConfigureAwait(false);
            output.WriteLine($"Live session: /drama/session/{created.SessionId}");
        }

        var expectedIds = resolvedSetup.Cast
            .Where(member => member.Principal)
            .Select(member => member.AgentId)
            .ToList();

        return (created.SessionId, settings, expectedIds, presetOverrides);
    }

    private static async Task<DramaSessionOptionSet> ReloadOptionsForResolvedSetupAsync(
        IDramaCatalogStore catalog,
        Scenario scenario,
        DramaSessionOptionSet baseOptions,
        ScenarioSetup resolvedSetup,
        CancellationToken cancellationToken)
    {
        if (ReferenceEquals(baseOptions.EffectiveSetup, resolvedSetup))
        {
            return baseOptions;
        }

        // Refresh options against the edited session setup via DramaSessionCreation without touching catalog persistence.
        var current = baseOptions with { EffectiveSetup = resolvedSetup };
        var refreshed = await DramaSessionCreation.LoadOptionsAsync(catalog, scenario, cancellationToken)
            .ConfigureAwait(false);

        // If the cast changed, replay the exact add/remove delta through DramaSessionCreation's own in-memory helpers
        // so AgentControl and role-filtered CastPresets match resolvedSetup.Cast 1:1.
        var originalIds = refreshed.EffectiveSetup is not null
            ? refreshed.EffectiveSetup.Cast.Select(m => m.AgentId).ToHashSet(StringComparer.Ordinal)
            : new HashSet<string>(StringComparer.Ordinal);
        var resolvedIds = resolvedSetup.Cast.Select(m => m.AgentId).ToHashSet(StringComparer.Ordinal);

        var removed = originalIds.Where(id => !resolvedIds.Contains(id)).ToList();
        var added = resolvedSetup.Cast.Where(m => !originalIds.Contains(m.AgentId)).ToList();

        var working = refreshed with { EffectiveSetup = refreshed.EffectiveSetup is not null
            ? refreshed.EffectiveSetup with { Locations = resolvedSetup.Locations }
            : resolvedSetup };

        if (added.Count == 0 && removed.Count == 0)
        {
            return working with { EffectiveSetup = resolvedSetup };
        }

        var baseOtherCount = working.EffectiveSetup!.Cast.Count(m => DramaRoles.IsOtherMan(m.Role));
        var removeFirst = added.Count == 0 || (baseOtherCount - removed.Count >= SessionCastBuilder.MinimumStartingOtherMen);
        if (removeFirst)
        {
            foreach (var id in removed)
            {
                working = await DramaSessionCreation.RemoveOtherManAsync(
                    catalog, scenario, working, id, personaAgentId: null, cancellationToken).ConfigureAwait(false);
            }

            foreach (var member in added)
            {
                working = await AddResolvedMemberAsync(catalog, scenario, working, resolvedSetup, member, cancellationToken)
                    .ConfigureAwait(false);
            }
        }
        else
        {
            foreach (var member in added)
            {
                working = await AddResolvedMemberAsync(catalog, scenario, working, resolvedSetup, member, cancellationToken)
                    .ConfigureAwait(false);
            }

            foreach (var id in removed)
            {
                working = await DramaSessionCreation.RemoveOtherManAsync(
                    catalog, scenario, working, id, personaAgentId: null, cancellationToken).ConfigureAwait(false);
            }
        }

        return working with { EffectiveSetup = resolvedSetup };
    }

    private static Task<DramaSessionOptionSet> AddResolvedMemberAsync(
        IDramaCatalogStore catalog,
        Scenario scenario,
        DramaSessionOptionSet working,
        ScenarioSetup resolvedSetup,
        CastMember member,
        CancellationToken cancellationToken)
    {
        var presence = resolvedSetup.StartPresence.FirstOrDefault(p =>
            string.Equals(p.AgentId, member.AgentId, StringComparison.Ordinal));
        if (presence is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Added cast member '{member.AgentId}' has no StartPresence entry in resolved setup.");
        }

        return DramaSessionCreation.AddOtherManAsync(
            catalog,
            scenario,
            working,
            new SessionOtherManAddition(
                member.AgentId,
                member.DisplayName,
                member.CharacterDefinitionId,
                presence.LocationId),
            cancellationToken);
    }

    private static IReadOnlyList<SessionCastEdit> BuildSessionCastEdits(
        DramaSessionOptionSet options,
        ScenarioSetup baseSetup,
        DramaCreateCommand command)
    {
        var removals = command.RemovedOthers;
        var additions = command.AddedOthers;
        var hasRemovals = removals is { Count: > 0 };
        var hasAdditions = additions is { Count: > 0 };
        if (!hasRemovals && !hasAdditions)
        {
            return [];
        }

        var candidatePool = options.CandidateOtherMen ?? [];
        var resolvedRemovals = new List<string>();
        if (removals is not null)
        {
            foreach (var rawId in removals)
            {
                var match = baseSetup.Cast.FirstOrDefault(m =>
                    string.Equals(m.AgentId, rawId, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(m.CharacterDefinitionId, rawId, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(m.DisplayName, rawId, StringComparison.OrdinalIgnoreCase));
                resolvedRemovals.Add(match is not null ? match.AgentId : rawId);
            }
        }

        var baseOtherCount = baseSetup.Cast.Count(m => DramaRoles.IsOtherMan(m.Role));
        var removeFirst = !hasAdditions
            || (baseOtherCount - resolvedRemovals.Count >= SessionCastBuilder.MinimumStartingOtherMen);

        var resolvedAdditions = new List<SessionOtherManAddition>();
        if (additions is not null)
        {
            var runningSetup = baseSetup;
            if (removeFirst && resolvedRemovals.Count > 0)
            {
                var removalSet = new HashSet<string>(resolvedRemovals, StringComparer.Ordinal);
                runningSetup = runningSetup with
                {
                    Cast = runningSetup.Cast.Where(m => !removalSet.Contains(m.AgentId)).ToList(),
                    StartPresence = runningSetup.StartPresence.Where(p => !removalSet.Contains(p.AgentId)).ToList(),
                    Pairs = runningSetup.Pairs.Where(p => !removalSet.Contains(p.A) && !removalSet.Contains(p.B)).ToList(),
                };
            }

            foreach (var spec in additions)
            {
                var candidate = ResolveCandidate(candidatePool, spec.CharacterId, "--add-other");
                var locationId = ResolveAdditionLocation(runningSetup, spec);
                IReadOnlyDictionary<string, string?>? pairOrigins = null;
                if (!string.IsNullOrWhiteSpace(spec.OriginTypeId))
                {
                    var dict = new Dictionary<string, string?>(StringComparer.Ordinal);
                    foreach (var partner in SessionCastBuilder.RequiredPairPartners(runningSetup))
                    {
                        dict[partner.AgentId] = spec.OriginTypeId.Trim();
                    }

                    pairOrigins = dict;
                }

                var addition = new SessionOtherManAddition(
                    candidate.AgentId,
                    candidate.DisplayName,
                    candidate.CharacterDefinitionId,
                    locationId,
                    pairOrigins);
                resolvedAdditions.Add(addition);

                // Track added agent in runningSetup so subsequent --add-other calls see earlier added men as partners (DQ-18=A).
                runningSetup = runningSetup with
                {
                    Cast = runningSetup.Cast.Append(new CastMember(
                        candidate.AgentId,
                        candidate.DisplayName,
                        candidate.CharacterDefinitionId,
                        DramaRoles.Other,
                        CastControl.Engine,
                        Principal: true,
                        [])).ToList(),
                };
            }
        }

        var edits = new List<SessionCastEdit>(resolvedRemovals.Count + resolvedAdditions.Count);
        if (removeFirst)
        {
            foreach (var id in resolvedRemovals) edits.Add(SessionCastEdit.Remove(id));
            foreach (var add in resolvedAdditions) edits.Add(SessionCastEdit.Add(add));
        }
        else
        {
            foreach (var add in resolvedAdditions) edits.Add(SessionCastEdit.Add(add));
            foreach (var id in resolvedRemovals) edits.Add(SessionCastEdit.Remove(id));
        }

        return edits;
    }

    private static DramaOtherManCandidate ResolveCandidate(
        IReadOnlyList<DramaOtherManCandidate> pool,
        string requestedId,
        string flagName)
    {
        var exact = pool.FirstOrDefault(c =>
            string.Equals(c.AgentId, requestedId, StringComparison.OrdinalIgnoreCase)
            || string.Equals(c.CharacterDefinitionId, requestedId, StringComparison.OrdinalIgnoreCase));
        if (exact is not null)
        {
            return exact;
        }

        var byName = pool.Where(c =>
            string.Equals(c.DisplayName, requestedId, StringComparison.OrdinalIgnoreCase)).ToList();
        if (byName.Count == 1)
        {
            return byName[0];
        }

        if (byName.Count > 1)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"{flagName} '{requestedId}' matches multiple candidates ({string.Join(", ", byName.Select(c => c.AgentId))}); pass an exact AgentId or CharacterDefinitionId.");
        }

        var available = string.Join(", ", pool.Select(c => $"{c.DisplayName} ({c.AgentId} / {c.CharacterDefinitionId})"));
        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"{flagName} '{requestedId}' is not an available active other-man candidate (O-14: no invented cast). Available: [{available}].");
    }

    private static string ResolveAdditionLocation(ScenarioSetup setup, DramaAddOtherSpec spec)
    {
        if (!string.IsNullOrWhiteSpace(spec.LocationId))
        {
            return spec.LocationId.Trim();
        }

        var wife = setup.Cast.FirstOrDefault(m => string.Equals(m.Role, DramaRoles.Wife, StringComparison.Ordinal));
        if (wife is not null)
        {
            var wifePresence = setup.StartPresence.FirstOrDefault(p =>
                string.Equals(p.AgentId, wife.AgentId, StringComparison.Ordinal));
            if (wifePresence is not null && !string.IsNullOrWhiteSpace(wifePresence.LocationId))
            {
                return wifePresence.LocationId;
            }
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"--add-other '{spec.CharacterId}' omitted ':location=<locId>' and the scenario setup has no wife StartPresence location to derive from; pass ':location=<locId>' explicitly.");
    }

    private static SortedDictionary<int, DramaIntroduceOtherSpec> BuildIntroductionSchedule(
        IReadOnlyList<DramaIntroduceOtherSpec>? introductions)
    {
        var schedule = new SortedDictionary<int, DramaIntroduceOtherSpec>();
        if (introductions is null)
        {
            return schedule;
        }

        foreach (var intro in introductions)
        {
            if (!schedule.TryAdd(intro.StepIndex, intro))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Duplicate --introduce-other scheduled for step {intro.StepIndex}; schedule at most one CastAdmission per step index.");
            }
        }

        return schedule;
    }

    internal static async Task<DramaCastAdmissionResult> ExecuteIntroductionAsync(
        DramaCreateServices services,
        string sessionId,
        DramaIntroduceOtherSpec spec,
        CancellationToken cancellationToken)
    {
        var options = await services.Sessions.LoadCastAdmissionOptionsAsync(sessionId, cancellationToken)
            .ConfigureAwait(false);
        if (!options.CanAdmit)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Cannot execute --introduce-other '{spec.CharacterId}' at step {spec.StepIndex}: capacity reached ({options.CurrentOtherManCount}/{options.MaxOtherMen}).");
        }

        var candidate = ResolveAdmissionCandidate(options.Candidates, spec.CharacterId);

        if (string.IsNullOrWhiteSpace(spec.PersonalityPresetId))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"--introduce-other '{spec.CharacterId}' at step {spec.StepIndex} requires explicit 'personality=<id>' (DQ-16=1+X+R1: no default preset).");
        }

        if (string.IsNullOrWhiteSpace(spec.SexualSelfPresetId))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"--introduce-other '{spec.CharacterId}' at step {spec.StepIndex} requires explicit 'sexualSelf=<id>' (DQ-16=1+X+R1: no default preset).");
        }

        if (string.IsNullOrWhiteSpace(spec.OriginTypeId))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"--introduce-other '{spec.CharacterId}' at step {spec.StepIndex} requires explicit 'origin=<originId>' (DQ-18=A: no default origin).");
        }

        if (!spec.OffStage && string.IsNullOrWhiteSpace(spec.LocationId))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"--introduce-other '{spec.CharacterId}' at step {spec.StepIndex} requires explicit 'location=<locId>' or 'offStage=true' (no default room).");
        }

        var pairOrigins = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var partner in options.RequiredPartners)
        {
            string chosenOrigin;
            if (string.Equals(partner.Role, DramaRoles.Husband, StringComparison.Ordinal)
                && !string.IsNullOrWhiteSpace(spec.HusbandOriginTypeId))
            {
                chosenOrigin = spec.HusbandOriginTypeId.Trim();
            }
            else if (DramaRoles.IsOtherMan(partner.Role)
                && !string.IsNullOrWhiteSpace(spec.OtherOriginTypeId))
            {
                chosenOrigin = spec.OtherOriginTypeId.Trim();
            }
            else
            {
                chosenOrigin = spec.OriginTypeId.Trim();
            }

            pairOrigins[partner.AgentId] = chosenOrigin;
        }

        var request = new DramaCastAdmissionRequest(
            SessionId: sessionId,
            AgentId: candidate.AgentId,
            CharacterDefinitionId: candidate.CharacterDefinitionId,
            PersonalityPresetId: spec.PersonalityPresetId.Trim(),
            SexualSelfPresetId: spec.SexualSelfPresetId.Trim(),
            ArrivalLocationId: spec.OffStage ? null : spec.LocationId!.Trim(),
            PairOrigins: pairOrigins,
            OffStage: spec.OffStage,
            DisplayName: candidate.DisplayName,
            SpeechVocal: spec.SpeechVocal,
            SpeechExplicit: spec.SpeechExplicit,
            SpeechAdoration: spec.SpeechAdoration,
            SpeechHusbandReference: spec.SpeechHusbandReference);

        return await services.Sessions.AdmitOtherManAsync(request, cancellationToken).ConfigureAwait(false);
    }

    private static DramaCastAdmissionCandidateOption ResolveAdmissionCandidate(
        IReadOnlyList<DramaCastAdmissionCandidateOption> pool,
        string requestedId)
    {
        var exact = pool.FirstOrDefault(c =>
            string.Equals(c.AgentId, requestedId, StringComparison.OrdinalIgnoreCase)
            || string.Equals(c.CharacterDefinitionId, requestedId, StringComparison.OrdinalIgnoreCase));
        if (exact is not null)
        {
            return exact;
        }

        var byName = pool.Where(c =>
            string.Equals(c.DisplayName, requestedId, StringComparison.OrdinalIgnoreCase)).ToList();
        if (byName.Count == 1)
        {
            return byName[0];
        }

        var available = string.Join(", ", pool.Select(c => $"{c.DisplayName} ({c.AgentId} / {c.CharacterDefinitionId})"));
        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"--introduce-other '{requestedId}' did not uniquely match an admissible candidate. Available: [{available}].");
    }

    /// <summary>
    /// The operator's draft edit, exactly like <c>DramaGenesisReview.SaveEditsAsync</c>. Two phases, because the service
    /// re-derives every dimension a preset declares:
    /// <list type="number">
    /// <item><b>the preset layers</b> — the wife's personality/sexual-self, the husband's personality and the other man's
    /// personality, in ONE edit, so each changed agent re-derives its stat values from the new preset before validation
    /// (CUCKOLD COMPLETE 2026-11-23 added the husband and other flags: the Party DRAWS the husband's preset from twelve
    /// weighted options, so a validation sweep needs a way to pin which husband it is validating);</item>
    /// <item><b>the explicit dimension pins</b> — a second edit, with each pin checked against the CHOSEN preset's own
    /// range before it is written (<see cref="GenesisPresetRanges.RequireOperatorPin"/>), so a pin that genesis would
    /// reject with GEN-007 fails here, by name, naming the range and the preset the range came from.</item>
    /// </list>
    /// </summary>
    /// <summary>
    /// The slot model at the CLI boundary: `--other-character` values are scenario character ids, and their order is the
    /// other-man slot order (`other` = first, `other2` = second, ...). The setup's other-man cast members are reordered
    /// into that order; an id that is not already an other-man scenario character of the setup is a usage error, never
    /// a pack-authored character invented here.
    /// </summary>
    private static ScenarioSetup ApplyOtherCharacterOrder(ScenarioSetup setup, IReadOnlyList<string>? requested)
    {
        if (requested is null || requested.Count == 0)
        {
            return setup;
        }

        var pool = setup.Cast.Where(member => DreamGenClone.Domain.RolePlay.Drama.DramaRoles.IsOtherMan(member.Role)).ToList();
        var ordered = new List<CastMember>(requested.Count);
        foreach (var id in requested)
        {
            var match = pool.FirstOrDefault(member =>
                string.Equals(member.AgentId, id, StringComparison.OrdinalIgnoreCase));
            if (match is null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"--other-character '{id}' is not an other-man scenario character of this scenario's setup cast.");
            }

            if (ordered.Contains(match))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"--other-character '{id}' was given twice; one scenario character per other-man slot.");
            }

            ordered.Add(match);
        }

        var next = 0;
        var cast = new List<CastMember>(setup.Cast.Count);
        foreach (var member in setup.Cast)
        {
            if (DreamGenClone.Domain.RolePlay.Drama.DramaRoles.IsOtherMan(member.Role) && next < ordered.Count)
            {
                cast.Add(ordered[next++]);
            }
            else
            {
                cast.Add(member);
            }
        }

        return setup with { Cast = cast };
    }

    /// <summary>
    /// D-527 Phase 7 Slice 7B (I-66b): resolves every actor preset override to its EXACT concrete <c>AgentId</c>.
    /// Supports concrete <c>AgentId</c>s and explicit 1-based slots (<c>wife</c>, <c>husband</c>, <c>other:1</c>,
    /// <c>other:2</c>, ...). Legacy <c>--other-personality</c> / <c>--other-sexual-self</c> flags remain compatible on a
    /// single-other-man cast and fail fast with <c>DRAMA-CFG-002</c> if used ambiguously on a 2+ other-man cast.
    /// NEVER broadcasts one preset across all <c>Role == "other"</c> agents.
    /// </summary>
    internal static SortedDictionary<string, SessionPresetOverride> ResolveActorPresetOverrides(
        IReadOnlyList<CastMember> cast,
        DramaCreateCommand command)
        => ResolveActorPresetOverridesCore(
            cast.Select(m => (m.AgentId, m.Role)).ToList(),
            command);

    internal static SortedDictionary<string, SessionPresetOverride> ResolveActorPresetOverrides(
        IReadOnlyList<AgentSeed> agents,
        DramaCreateCommand command)
        => ResolveActorPresetOverridesCore(
            agents.Select(a => (a.AgentId, a.Role)).ToList(),
            command);

    internal static string ResolveTargetAgentId(
        IReadOnlyList<CastMember> cast,
        string target,
        string flagName)
        => ResolveTargetAgentIdCore(cast.Select(m => (m.AgentId, m.Role)).ToList(), target, flagName);

    internal static string ResolveTargetAgentId(
        IReadOnlyList<AgentSeed> agents,
        string target,
        string flagName)
        => ResolveTargetAgentIdCore(agents.Select(a => (a.AgentId, a.Role)).ToList(), target, flagName);

    private static SortedDictionary<string, SessionPresetOverride> ResolveActorPresetOverridesCore(
        IReadOnlyList<(string AgentId, string Role)> cast,
        DramaCreateCommand command)
    {
        var result = new SortedDictionary<string, SessionPresetOverride>(StringComparer.Ordinal);
        var sources = new Dictionary<string, string>(StringComparer.Ordinal);

        void Bind(string agentId, SessionPresetOverride ov, string sourceFlag)
        {
            if (!result.TryAdd(agentId, ov))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Duplicate preset override for concrete agent '{agentId}': already bound by {sources[agentId]}, repeated by {sourceFlag}.");
            }

            sources[agentId] = sourceFlag;
        }

        if (command.WifePersonality is not null || command.WifeSexualSelf is not null)
        {
            var wifeId = ResolveTargetAgentIdCore(cast, WifeRole, "--wife-personality");
            Bind(wifeId, new SessionPresetOverride(command.WifePersonality, command.WifeSexualSelf), "--wife-personality/--wife-sexual-self");
        }

        if (command.HusbandPersonality is not null || command.HusbandSexualSelf is not null)
        {
            var husbandId = ResolveTargetAgentIdCore(cast, HusbandRole, "--husband-personality");
            Bind(husbandId, new SessionPresetOverride(command.HusbandPersonality, command.HusbandSexualSelf), "--husband-personality/--husband-sexual-self");
        }

        if (command.OtherPersonality is not null || command.OtherSexualSelf is not null)
        {
            var otherMen = cast.Where(m => DramaRoles.IsOtherMan(m.Role)).ToList();
            if (otherMen.Count == 0)
            {
                throw new DramaConfigurationException(
                    "GEN-011",
                    "Kind='ScenarioSetup', Field='cast': the scenario has no cast member with role 'other', so --other-personality cannot be applied.");
            }

            var hasExplicitOtherActorPreset = command.ActorPresets is not null
                && command.ActorPresets.Any(spec =>
                    spec.Target.StartsWith("other:", StringComparison.OrdinalIgnoreCase)
                    || otherMen.Any(m => string.Equals(m.AgentId, spec.Target, StringComparison.OrdinalIgnoreCase)));

            if (otherMen.Count > 1 && !hasExplicitOtherActorPreset)
            {
                var ids = string.Join(", ", otherMen.Select(m => m.AgentId));
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"--other-personality / --other-sexual-self is ambiguous on a multi-man cast ({otherMen.Count} other men: [{ids}]). "
                    + "Use explicit '--actor-preset other:1:...' / '--actor-preset other:2:...' or '--actor-preset <agentId>:...' instead (I-66b).");
            }

            Bind(
                otherMen[0].AgentId,
                new SessionPresetOverride(command.OtherPersonality, command.OtherSexualSelf),
                "--other-personality/--other-sexual-self");
        }

        if (command.ActorPresets is not null)
        {
            foreach (var spec in command.ActorPresets)
            {
                var agentId = ResolveTargetAgentIdCore(cast, spec.Target, "--actor-preset");
                Bind(
                    agentId,
                    new SessionPresetOverride(
                        spec.PersonalityPresetId,
                        spec.SexualSelfPresetId,
                        spec.SpeechVocal,
                        spec.SpeechExplicit,
                        spec.SpeechAdoration,
                        spec.SpeechHusbandReference),
                    $"--actor-preset {spec.Target}");
            }
        }

        return result;
    }

    private static string ResolveTargetAgentIdCore(
        IReadOnlyList<(string AgentId, string Role)> cast,
        string target,
        string flagName)
    {
        if (string.IsNullOrWhiteSpace(target))
        {
            throw new DramaConfigurationException("DRAMA-CFG-002", $"{flagName} target must be non-blank.");
        }

        var trimmed = target.Trim();
        if (string.Equals(trimmed, DramaRoles.Other, StringComparison.OrdinalIgnoreCase))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"{flagName} cannot target bare role 'other' (I-66b: never broadcast across all other men). Use 'other:1', 'other:2', ... or a concrete AgentId.");
        }

        if (string.Equals(trimmed, WifeRole, StringComparison.OrdinalIgnoreCase))
        {
            var match = cast.FirstOrDefault(m => string.Equals(m.Role, WifeRole, StringComparison.Ordinal));
            if (match.AgentId is null)
            {
                throw new DramaConfigurationException(
                    "GEN-011",
                    $"Kind='ScenarioSetup', Field='cast': the scenario has no cast member with role '{WifeRole}', so {flagName} cannot be applied.");
            }

            return match.AgentId;
        }

        if (string.Equals(trimmed, HusbandRole, StringComparison.OrdinalIgnoreCase))
        {
            var match = cast.FirstOrDefault(m => string.Equals(m.Role, HusbandRole, StringComparison.Ordinal));
            if (match.AgentId is null)
            {
                throw new DramaConfigurationException(
                    "GEN-011",
                    $"Kind='ScenarioSetup', Field='cast': the scenario has no cast member with role '{HusbandRole}', so {flagName} cannot be applied.");
            }

            return match.AgentId;
        }

        if (trimmed.StartsWith("other:", StringComparison.OrdinalIgnoreCase))
        {
            var rawSlot = trimmed["other:".Length..].Trim();
            if (!int.TryParse(rawSlot, NumberStyles.Integer, CultureInfo.InvariantCulture, out var slot) || slot < 1)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"{flagName} slot '{trimmed}' must be a 1-based positive integer (e.g. other:1, other:2).");
            }

            var otherMen = cast.Where(m => DramaRoles.IsOtherMan(m.Role)).ToList();
            if (slot > otherMen.Count)
            {
                var ids = string.Join(", ", otherMen.Select(m => m.AgentId));
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"{flagName} slot 'other:{slot}' is out of range for this session's {otherMen.Count} other-man cast member(s) [{ids}].");
            }

            return otherMen[slot - 1].AgentId;
        }

        var exact = cast.FirstOrDefault(m => string.Equals(m.AgentId, trimmed, StringComparison.Ordinal));
        if (exact.AgentId is not null)
        {
            return exact.AgentId;
        }

        var caseInsensitive = cast.Where(m => string.Equals(m.AgentId, trimmed, StringComparison.OrdinalIgnoreCase)).ToList();
        if (caseInsensitive.Count == 1)
        {
            return caseInsensitive[0].AgentId;
        }

        var known = string.Join(", ", cast.Select(m => $"{m.AgentId} ({m.Role})"));
        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"{flagName} target '{trimmed}' does not match any cast agent. Cast: [{known}].");
    }

    internal static async Task ApplyProfileAsync(
        DramaCreateServices services,
        string sessionId,
        DramaCreateCommand command,
        CancellationToken cancellationToken)
    {
        var hasPresetRequests = command.WifePersonality is not null
            || command.WifeSexualSelf is not null
            || command.HusbandPersonality is not null
            || command.HusbandSexualSelf is not null
            || command.OtherPersonality is not null
            || command.OtherSexualSelf is not null
            || (command.ActorPresets is { Count: > 0 });
        var wantPins = command.WifeDimensions.Count > 0 || command.HusbandDimensions is { Count: > 0 };
        if (!hasPresetRequests && !wantPins)
        {
            return;
        }

        var draft = await services.Sessions.GetGenesisDraftAsync(sessionId, cancellationToken).ConfigureAwait(false)
            ?? throw new DramaConfigurationException(
                "GEN-001",
                $"Session '{sessionId}' has no genesis draft to edit after it was created.");

        if (hasPresetRequests)
        {
            // Concrete AgentId-keyed resolution using ScenarioSetup.Cast slot order (NEVER alphabetically-sorted
            // draft.Agents, where a GUID starting with '4' would sort ahead of 'dean' and swap other:1 / other:2!).
            var sessionRecord = await services.SessionStore.GetSessionAsync(sessionId, cancellationToken)
                .ConfigureAwait(false);
            ScenarioSetup? resolvedSetup = null;
            if (sessionRecord is not null && !string.IsNullOrWhiteSpace(sessionRecord.ResolvedSetupJson))
            {
                resolvedSetup = JsonSerializer.Deserialize<ScenarioSetup>(sessionRecord.ResolvedSetupJson, DramaJson.Options);
            }

            var overridesByAgentId = resolvedSetup is not null
                ? ResolveActorPresetOverrides(resolvedSetup.Cast, command)
                : ResolveActorPresetOverrides(draft.Agents, command);
            var agents = new List<AgentSeed>(draft.Agents.Count);
            var anyChanged = false;

            foreach (var agent in draft.Agents)
            {
                if (!overridesByAgentId.TryGetValue(agent.AgentId, out var ov))
                {
                    agents.Add(agent);
                    continue;
                }

                var personality = ov.PersonalityPresetId is { } chosenPersonality
                    ? chosenPersonality
                    : agent.PresetRefs.Personality;
                var sexualSelf = ov.SexualSelfPresetId is { } chosenSexualSelf
                    ? chosenSexualSelf
                    : agent.PresetRefs.SexualSelf;

                var hasSpeechPin = ov.SpeechVocal is not null
                    || ov.SpeechExplicit is not null
                    || ov.SpeechAdoration is not null
                    || ov.SpeechHusbandReference is not null;

                var speechProfile = agent.SpeechProfile;
                if (hasSpeechPin)
                {
                    var defEntry = await services.Catalog.GetCurrentAsync(
                        CatalogKinds.CharacterDefinition, agent.CharacterDefinitionId, cancellationToken).ConfigureAwait(false);
                    if (defEntry is null || defEntry.Status != DramaCatalogStatus.Active)
                    {
                        throw new DramaConfigurationException(
                            "GEN-003",
                            $"Agent '{agent.AgentId}' pins speech axes, but CharacterDefinition '{agent.CharacterDefinitionId}' is missing or inactive.");
                    }

                    if (PayloadSchemaValidator.Validate(defEntry.Kind, defEntry.EntryId, defEntry.PayloadJson) is not CharacterDefinition definition
                        || definition.SpeechProfile is not { } standing)
                    {
                        throw new DramaConfigurationException(
                            "GEN-003",
                            $"Agent '{agent.AgentId}' pins speech axes, but CharacterDefinition '{agent.CharacterDefinitionId}' carries no standing speech profile.");
                    }

                    speechProfile = standing;
                }

                var nextVocal = ov.SpeechVocal is not null ? ov.SpeechVocal : agent.SpeechVocal;
                var nextExplicit = ov.SpeechExplicit is not null ? ov.SpeechExplicit : agent.SpeechExplicit;
                var nextAdoration = ov.SpeechAdoration is not null ? ov.SpeechAdoration : agent.SpeechAdoration;
                var nextHusbandRef = ov.SpeechHusbandReference is not null ? ov.SpeechHusbandReference : agent.SpeechHusbandReference;

                var updatedAgent = agent with
                {
                    PresetRefs = new GenesisPresetRefs(personality, sexualSelf, agent.PresetRefs.Circumstance),
                    SpeechProfile = speechProfile,
                    SpeechVocal = nextVocal,
                    SpeechExplicit = nextExplicit,
                    SpeechAdoration = nextAdoration,
                    SpeechHusbandReference = nextHusbandRef,
                };

                if (!string.Equals(updatedAgent.PresetRefs.Personality, agent.PresetRefs.Personality, StringComparison.Ordinal)
                    || !string.Equals(updatedAgent.PresetRefs.SexualSelf, agent.PresetRefs.SexualSelf, StringComparison.Ordinal)
                    || !Equals(updatedAgent.SpeechProfile, agent.SpeechProfile)
                    || updatedAgent.SpeechVocal != agent.SpeechVocal
                    || updatedAgent.SpeechExplicit != agent.SpeechExplicit
                    || updatedAgent.SpeechAdoration != agent.SpeechAdoration
                    || updatedAgent.SpeechHusbandReference != agent.SpeechHusbandReference)
                {
                    anyChanged = true;
                }

                agents.Add(updatedAgent);
            }

            if (anyChanged)
            {
                await services.Sessions.EditGenesisDraftAsync(sessionId, draft with { Agents = agents }, cancellationToken)
                    .ConfigureAwait(false);
            }
        }

        if (!wantPins)
        {
            return;
        }

        var selected = await services.Sessions.GetGenesisDraftAsync(sessionId, cancellationToken).ConfigureAwait(false)
            ?? throw new DramaConfigurationException(
                "GEN-001",
                $"Session '{sessionId}' lost its genesis draft between edits.");

        var pinnedAgents = new List<AgentSeed>(selected.Agents.Count);
        var provenance = new SortedDictionary<string, GenesisProvenance>(selected.Provenance, StringComparer.Ordinal);
        foreach (var agent in selected.Agents)
        {
            var pins = PinSetFor(command, agent.Role);
            if (pins is null)
            {
                pinnedAgents.Add(agent);
                continue;
            }

            var (rolePins, option, presetOption, roleLabel) = pins.Value;
            var dimensions = new SortedDictionary<string, decimal>(agent.Dimensions, StringComparer.Ordinal);
            var chosenRanges = await ChosenPresetRangesAsync(services, agent, cancellationToken).ConfigureAwait(false);
            foreach (var pin in rolePins)
            {
                if (!dimensions.ContainsKey(pin.Path))
                {
                    throw new DramaConfigurationException(
                        "GEN-007",
                        $"Field='agent.{agent.AgentId}.dimensions.{pin.Path}': the {roleLabel}'s draft has no dimension "
                        + $"'{pin.Path}', so it cannot be pinned. Draft dimensions: "
                        + string.Join(", ", dimensions.Keys));
                }

                // THE CHOSEN PRESET'S RANGE, before the write: a pin the genesis validator would refuse at accept is a
                // usage error here, and the message names the range and the preset that declares it.
                GenesisPresetRanges.RequireOperatorPin(option, presetOption, roleLabel, pin.Path, pin.Value, chosenRanges);
                dimensions[pin.Path] = pin.Value;
                provenance["agent." + agent.AgentId + ".dimensions." + pin.Path] =
                    new GenesisProvenance(GenesisSource.Operator, "operator", null, null);
            }

            pinnedAgents.Add(agent with { Dimensions = dimensions });
        }

        var pinned = selected with { Agents = pinnedAgents, Provenance = provenance };
        await services.Sessions.EditGenesisDraftAsync(sessionId, pinned, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>The pins one role's agent takes, or null when the role has none. One table, so the two flags cannot drift.</summary>
    private static (IReadOnlyList<DramaDimensionPin> Pins, string Option, string PresetOption, string RoleLabel)? PinSetFor(
        DramaCreateCommand command,
        string role)
        => role switch
        {
            WifeRole when command.WifeDimensions.Count > 0
                => (command.WifeDimensions, "--wife-dimension", "--wife-personality", WifeRole),
            HusbandRole when command.HusbandDimensions is { Count: > 0 }
                => (command.HusbandDimensions, "--husband-dimension", "--husband-personality", HusbandRole),
            _ => null,
        };

    /// <summary>
    /// The agent's CHOSEN presets with their ranges, in the preset layer order the merge rule reads. A preset the pinned
    /// catalog does not carry is GEN-003 here rather than a silently skipped layer: the pin must be checked against the
    /// preset that will actually seed the agent.
    /// </summary>
    private static async Task<IReadOnlyList<(string PresetId, PresetLayer Layer, IReadOnlyList<DimensionRange> Ranges)>>
        ChosenPresetRangesAsync(DramaCreateServices services, AgentSeed agent, CancellationToken cancellationToken)
    {
        var selections = new List<(string, PresetLayer, IReadOnlyList<DimensionRange>)>();
        await AddAsync(agent.PresetRefs.Personality, PresetLayer.Personality).ConfigureAwait(false);
        await AddAsync(agent.PresetRefs.SexualSelf, PresetLayer.SexualSelf).ConfigureAwait(false);
        if (agent.PresetRefs.Circumstance is { } circumstance)
        {
            await AddAsync(circumstance, PresetLayer.Circumstance).ConfigureAwait(false);
        }

        return selections;

        async Task AddAsync(string presetId, PresetLayer layer)
        {
            var entry = await services.Catalog.GetCurrentAsync(CatalogKinds.CharacterPreset, presetId, cancellationToken)
                .ConfigureAwait(false);
            if (entry is null)
            {
                throw new DramaConfigurationException(
                    "GEN-003",
                    $"Agent '{agent.AgentId}' names character preset '{presetId}', which the pinned catalog does not carry.");
            }

            if (PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson) is not CharacterPreset preset)
            {
                throw new DramaConfigurationException(
                    "GEN-003",
                    $"Catalog entry '{presetId}' is not a CharacterPreset payload.");
            }

            selections.Add((presetId, layer, preset.Ranges));
        }
    }

    private static ReviewGenesis BuildGenesis(GenesisSeed seed)
    {
        var cast = new List<ReviewWifeProfile>(seed.Agents.Count);
        foreach (var agent in seed.Agents)
        {
            cast.Add(new ReviewWifeProfile(
                agent.AgentId,
                agent.DisplayName,
                agent.PresetRefs.Personality,
                agent.PresetRefs.SexualSelf,
                agent.Dimensions));
        }

        return new ReviewGenesis(
            seed.Mode.ToString(),
            seed.AcceptedBy,
            seed.Climate,
            cast,
            seed.Diagnostics
                .Select(diagnostic => new ReviewDiagnostic(
                    diagnostic.Code,
                    diagnostic.Severity,
                    diagnostic.Message,
                    diagnostic.BlocksStart))
                .ToList());
    }

    /// <summary>
    /// Reads every committed beat back from the journal: the plan (storylet, place, staged cast, resolved checks), the
    /// prose payload (scene, positions, close) and the facts. The propensity trace re-evaluates the real
    /// <c>wife.keep-distance</c> check CEL over the replayed state after each beat; the erosion is the exact
    /// <see cref="DriftApplier"/> pass the orchestrator runs, so the split between drift and effects is arithmetic on the
    /// journaled dimensions, not a second model of the rules.
    /// </summary>
    private static async Task<(IReadOnlyList<ReviewBeat> Beats, int CommittedSteps, IReadOnlyList<DramaStepRecord> Committed)> AnalyzeAsync(
        DramaCreateServices services,
        DramaSessionRecord session,
        SessionSettings settings,
        CancellationToken cancellationToken)
    {
        var committed = await services.Journal.LoadCommittedStepsAsync(session.SessionId, cancellationToken)
            .ConfigureAwait(false);
        var stepped = committed
            .Where(step => step.Status == DramaStepStatus.Committed)
            .OrderBy(step => step.StepIndex)
            .ToList();
        if (stepped.Count == 0)
        {
            return ([], 0, committed);
        }

        var catalog = await new DramaStepCatalogBuilder(services.Catalog)
            .LoadAsync(session, settings, committed, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        var storyletTitles = new SortedDictionary<string, string>(StringComparer.Ordinal);
        var displayNames = new SortedDictionary<string, string>(StringComparer.Ordinal);

        var beats = new List<ReviewBeat>(stepped.Count - 1);
        var previousState = (await services.Replayer.ReplayToAsync(session.SessionId, 0, cancellationToken).ConfigureAwait(false)).State;
        foreach (var agent in previousState.Agents.Values)
        {
            displayNames[agent.AgentId] = agent.DisplayName;
        }

        foreach (var step in stepped.Where(step => step.StepIndex > 0))
        {
            var after = (await services.Replayer.ReplayToAsync(session.SessionId, step.StepIndex, cancellationToken)
                .ConfigureAwait(false)).State;
            foreach (var agent in after.Agents.Values)
            {
                displayNames[agent.AgentId] = agent.DisplayName;
            }
            var plan = string.IsNullOrWhiteSpace(step.PlanJson)
                ? null
                : JsonSerializer.Deserialize<StepPlan>(step.PlanJson, DramaJson.Options);
            var title = plan is null
                ? string.Empty
                : await StoryletTitleAsync(services, storyletTitles, plan.StoryletId, cancellationToken).ConfigureAwait(false);
            var prose = string.IsNullOrWhiteSpace(step.RendersJson)
                ? null
                : StepProse.Parse(step.RendersJson, $"Session '{session.SessionId}' step {step.StepIndex}");
            var facts = string.IsNullOrWhiteSpace(step.FactsJson)
                ? []
                : JsonSerializer.Deserialize<List<Fact>>(step.FactsJson, DramaJson.Options) ?? [];

            beats.Add(BuildBeat(
                step,
                plan,
                title,
                prose,
                facts,
                previousState,
                after,
                catalog,
                settings,
                session.SeedValue,
                displayNames));
            previousState = after;
        }

        return (beats, stepped.Count, committed);
    }

    private static ReviewBeat BuildBeat(
        DramaStepRecord step,
        StepPlan? plan,
        string storyletTitle,
        StepProse? prose,
        IReadOnlyList<Fact> facts,
        DramaState before,
        DramaState after,
        DramaStepCatalog catalog,
        SessionSettings settings,
        long sessionSeed,
        IReadOnlyDictionary<string, string> displayNames)
    {
        var staged = new List<ReviewStaged>();
        var arrived = new List<string>();
        var checks = new List<ReviewCheck>();
        var crossing = false;
        if (plan is not null)
        {
            var outcomes = new SortedDictionary<string, ContractOutcome>(StringComparer.Ordinal);
            foreach (var position in plan.Positions)
            {
                staged.Add(new ReviewStaged(
                    position.AgentId,
                    NameOf(displayNames, position.AgentId),
                    after.Agents.TryGetValue(position.AgentId, out var runtime) && runtime.Principal));
                foreach (var outcome in position.Contract.ResolvedOutcomes ?? [])
                {
                    outcomes[outcome.CheckId] = outcome;
                }
            }

            arrived.AddRange(plan.ArrivedAgentIds);
            foreach (var check in plan.Checks)
            {
                outcomes.TryGetValue(check.CheckId, out var outcome);
                checks.Add(new ReviewCheck(
                    check.CheckId,
                    check.Class.ToString(),
                    check.SubjectAgentId,
                    check.Propensity.Raw,
                    check.Propensity.Scale,
                    check.Propensity.Effective,
                    check.Draw,
                    check.OutcomeId,
                    outcome?.Lands));
                if (check.Class == OutcomeClass.Crossing)
                {
                    crossing = true;
                }
            }
        }

        var locationId = plan?.SceneLocationId ?? string.Empty;
        var locationLabel = string.Empty;
        if (!string.IsNullOrWhiteSpace(locationId))
        {
            locationLabel = catalog.Locations.Exists(locationId)
                ? catalog.Locations.Require(locationId, $"step {step.StepIndex}").Label
                : locationId;
        }

        var wife = FindAgentByRole(after, WifeRole);
        var other = FindAgentByRole(after, OtherRole);
        var wifeDims = ReadWifeDims(before, after, wife, step, catalog, settings, out var drift);
        var keepDistance = TraceKeepDistance(catalog, settings, after, wife, other, plan, sessionSeed, checks);
        var eligibility = ReadKeepDistanceEligibility(step);

        var positions = new List<ReviewPosition>();
        if (prose is not null)
        {
            foreach (var position in prose.Positions)
            {
                positions.Add(new ReviewPosition(
                    position.AgentId,
                    NameOf(displayNames, position.AgentId),
                    position.Public,
                    position.Covert.Select(segment => segment.Text).ToList(),
                    position.Private));
            }
        }

        return new ReviewBeat(
            step.StepIndex,
            step.Kind.ToString(),
            step.ClockStart ?? after.Clock.Minute,
            step.ClockEnd ?? after.Clock.Minute,
            plan?.StoryletId ?? string.Empty,
            storyletTitle,
            locationId,
            locationLabel,
            plan is null ? string.Empty : plan.Rung.ToString(CultureInfo.InvariantCulture),
            plan?.TempoId ?? string.Empty,
            staged,
            arrived,
            checks,
            crossing,
            plan is not null && plan.StoryletId.StartsWith("ladder.", StringComparison.Ordinal),
            facts.Select(fact => DescribeFact(fact, displayNames)).ToList(),
            wifeDims,
            drift,
            keepDistance,
            eligibility,
            prose?.Scene ?? string.Empty,
            prose?.Summary,
            positions,
            plan?.Brief,
            ReadDeviations(step),
            ReadTheme(plan),
            // STEP 1 — THE PARTY AS CONCURRENT ARENAS: the plan's own live-arena reading (null for a schedule-less
            // scenario or an older plan).
            plan?.Arenas,
            // STEP 11 — THE CHOOSER: the activity's verdict and its four terms, read from the plan. The transcript prints
            // one `- arena` line per beat and run.json carries the same record.
            plan?.ArenaChoice?.Card);
    }

    /// <summary>
    /// LIVENESS (2026-11-22): one beat's theme record from the journaled ignition report. It is a read of plan data, not a
    /// re-computation: the ignition pass decided, the plan recorded it, and this is what the transcript and the analyser
    /// print. <see cref="ReviewTheme.Notable"/> keeps an ordinary spark-only beat out of the transcript.
    /// </summary>
    private static ReviewTheme? ReadTheme(StepPlan? plan)
    {
        if (plan?.Ignition is not { } ignition)
        {
            return null;
        }

        var noAct = 0;
        foreach (var spark in ignition.Sparks)
        {
            if (string.Equals(spark.Blocked, ThemeIgnition.NoActFailure, StringComparison.Ordinal))
            {
                noAct++;
            }
        }

        var sparks = new List<ReviewSpark>(ignition.Sparks.Count);
        foreach (var spark in ignition.Sparks)
        {
            sparks.Add(new ReviewSpark(
                spark.SparkId,
                spark.Theme,
                spark.Probability,
                spark.WifeScore,
                spark.HusbandScore,
                spark.Product,
                spark.Roll,
                spark.Caught,
                spark.Blocked)
            {
                ActExpected = spark.ActExpected,
            });
        }

        var acts = new List<ReviewAct>(ignition.ActRecords.Count);
        foreach (var record in ignition.ActRecords)
        {
            acts.Add(ReviewAct.From(record));
        }

        return new ReviewTheme(
            ignition.IgnitedTheme,
            ignition.IgnitedSlot?.ToString(),
            ignition.ActFamilies,
            ignition.DudReleases,
            noAct,
            ignition.Reservation?.Decision,
            ignition.Reservation?.Theme,
            ignition.Reservation?.Precedence,
            sparks,
            acts,
            ignition.Reservation?.Ineligible);
    }

    /// <summary>
    /// S3: the deviations a committed step journaled (<c>reconciliation.deviations[].evidence</c>). A missing or
    /// unreadable verification column is not a failure — the beat simply has no deviations to print.
    /// </summary>
    /// <summary>
    /// D-026 (2026-11-28): the extraction discards of the whole night, counted by the fact type each one refused. The
    /// per-step array is the record; this is the reading a human needs — "what did the engine refuse to believe tonight,
    /// and how often". Null when the night discarded nothing.
    /// </summary>
    private static IReadOnlyDictionary<string, int>? ReadDiscards(IReadOnlyList<DramaStepRecord> committed)
    {
        var counts = new SortedDictionary<string, int>(StringComparer.Ordinal);
        foreach (var step in committed)
        {
            if (string.IsNullOrWhiteSpace(step.VerificationJson))
            {
                continue;
            }

            try
            {
                using var document = JsonDocument.Parse(step.VerificationJson);
                if (!document.RootElement.TryGetProperty("extraction", out var extraction)
                    || !extraction.TryGetProperty("discarded", out var discarded)
                    || discarded.ValueKind != JsonValueKind.Array)
                {
                    continue;
                }

                foreach (var discard in discarded.EnumerateArray())
                {
                    var kind = discard.TryGetProperty("factTypeId", out var factTypeId)
                        && factTypeId.ValueKind == JsonValueKind.String
                        && factTypeId.GetString() is { Length: > 0 } text
                            ? text
                            : "unknown";
                    counts.TryGetValue(kind, out var seen);
                    counts[kind] = seen + 1;
                }
            }
            catch (JsonException)
            {
                continue;
            }
        }

        return counts.Count == 0 ? null : counts;
    }

    private static IReadOnlyList<string> ReadDeviations(DramaStepRecord step)
    {
        if (string.IsNullOrWhiteSpace(step.VerificationJson))
        {
            return [];
        }

        try
        {
            using var document = JsonDocument.Parse(step.VerificationJson);
            if (!document.RootElement.TryGetProperty("reconciliation", out var reconciliation)
                || !reconciliation.TryGetProperty("deviations", out var deviations)
                || deviations.ValueKind != JsonValueKind.Array)
            {
                return [];
            }

            var result = new List<string>();
            foreach (var deviation in deviations.EnumerateArray())
            {
                if (deviation.TryGetProperty("evidence", out var evidence)
                    && evidence.ValueKind == JsonValueKind.String
                    && evidence.GetString() is { Length: > 0 } text)
                {
                    result.Add(text);
                }
            }

            return result;
        }
        catch (JsonException)
        {
            return [];
        }
    }

    // The four reviewed exposure-erosion rules (drift rates -1 boundary, -0.5 conscience, +3 arousal, +3 tension per
    // exposed hour). They are separated from the pack's other drift rules so the review can read their own contribution.
    private static readonly string[] ExposureRuleIds =
    [
        "drift.disposition.boundaryFirmness",
        "drift.disposition.conscience",
        "drift.affect.arousal-proximity",
        "drift.affect.tension-proximity",
    ];

    /// <summary>
    /// The four erosion dimensions and their arithmetic: the observed step delta (journaled before/after), the drift the
    /// orchestrator applied at stage 1, and the remainder the beat's own effects produced. <see cref="ReviewDrift.Delta"/>
    /// is every drift rule (the pack has unconditional rules too); <see cref="ReviewDrift.ExposureDelta"/> isolates the
    /// four exposure rules under review.
    /// </summary>
    private static ReviewWifeDims ReadWifeDims(
        DramaState before,
        DramaState after,
        AgentRuntime? wife,
        DramaStepRecord step,
        DramaStepCatalog catalog,
        SessionSettings settings,
        out ReviewDrift drift)
    {
        var delta = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        var allDriftDelta = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        var exposureDelta = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        var applied = new List<string>();
        var exposed = false;
        var elapsedHours = step.ClockStart is int start && step.ClockEnd is int end
            ? (decimal)(end - start) / 60m
            : 0m;

        if (wife is not null)
        {
            var advanced = before with { Clock = new WorldClock(step.ClockEnd ?? before.Clock.Minute) };
            var view = new StateCelView(
                advanced,
                settings,
                catalog.LocationPrivacy,
                new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)));
            var bindings = DriftApplier.BindingsFor(
                catalog.DriftRules,
                new List<AgentRuntime>(advanced.Agents.Values),
                new List<DyadRuntime>(advanced.Dyads.Values),
                new List<CoupleRuntime>(advanced.Couples.Values));
            var fact = 0;
            var result = DriftApplier.Apply(
                elapsedHours,
                catalog.DriftRules,
                bindings,
                view,
                step.StepIndex,
                step.ClockEnd ?? advanced.Clock.Minute,
                () => $"review-drift-{step.StepIndex}-{fact++}");

            foreach (var application in result.Applications)
            {
                if (!string.Equals(application.TargetId, wife.AgentId, StringComparison.Ordinal))
                {
                    continue;
                }

                applied.Add(application.RuleId);
                var isExposureRule = ExposureRuleIds.Contains(application.RuleId, StringComparer.Ordinal);
                exposed |= isExposureRule;
                foreach (var update in application.Updates)
                {
                    // DimensionUpdate.Path is the canonical `agent.<id>.<dimension>`; the review reads the bare dimension
                    // name so the drift column lines up with the observed-delta column.
                    var path = StripAgentPrefix(update.Path, wife.AgentId);
                    var value = update.After - update.Before;
                    allDriftDelta[path] = value;
                    if (isExposureRule)
                    {
                        exposureDelta[path] =
                            exposureDelta.TryGetValue(path, out var existing) ? existing + value : value;
                    }
                }
            }

            foreach (var path in ErosionPaths)
            {
                var beforeValue = ReadDim(before, wife.AgentId, path);
                var afterValue = ReadDim(after, wife.AgentId, path);
                delta[path] = afterValue - beforeValue;
            }
        }

        drift = new ReviewDrift(elapsedHours, exposed, applied, allDriftDelta, exposureDelta);
        var effectDelta = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var path in ErosionPaths)
        {
            var observed = delta.TryGetValue(path, out var observedValue) ? observedValue : 0m;
            var driftValue = allDriftDelta.TryGetValue(path, out var driftPart) ? driftPart : 0m;
            effectDelta[path] = observed - driftValue;
        }

        return new ReviewWifeDims(
            ReadDim(after, wife?.AgentId, "disposition.boundaryFirmness"),
            ReadDim(after, wife?.AgentId, "disposition.conscience"),
            ReadDim(after, wife?.AgentId, "affect.arousal"),
            ReadDim(after, wife?.AgentId, "affect.tension"),
            ReadDim(after, wife?.AgentId, "disposition.impulseControl"),
            ReadDim(after, wife?.AgentId, "disposition.selfRegard"),
            ReadDim(after, wife?.AgentId, "sex.libido"),
            delta,
            allDriftDelta,
            effectDelta);
    }

    private static string StripAgentPrefix(string path, string agentId)
    {
        var prefix = "agent." + agentId + ".";
        return path.StartsWith(prefix, StringComparison.Ordinal) ? path[prefix.Length..] : path;
    }

    private static readonly string[] ErosionPaths =
    [
        "disposition.boundaryFirmness",
        "disposition.conscience",
        "affect.arousal",
        "affect.tension",
    ];

    /// <summary>
    /// The <c>wife.keep-distance</c> propensity the next selection would compare against, from the real check CEL over
    /// the replayed state. The gate terms are reported alongside it so the 0.55/0.90 band can be read directly.
    /// </summary>
    private static ReviewKeepDistance? TraceKeepDistance(
        DramaStepCatalog catalog,
        SessionSettings settings,
        DramaState after,
        AgentRuntime? wife,
        AgentRuntime? other,
        StepPlan? plan,
        long sessionSeed,
        IReadOnlyList<ReviewCheck> checks)
    {
        if (wife is null || other is null || !catalog.TryStorylet(KeepDistanceId, out var storylet))
        {
            return null;
        }

        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            [WifeRole] = wife.AgentId,
            [OtherRole] = other.AgentId,
        };

        CheckResolution resolution;
        try
        {
            var view = new StateCelView(
                after,
                settings,
                catalog.LocationPrivacy,
                new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)));
            resolution = CheckResolver.Resolve(new CheckRequest(
                storylet,
                bindings,
                view,
                settings.CrossingPropensityScale,
                unchecked((ulong)sessionSeed),
                0,
                0));
        }
        catch (DramaConfigurationException)
        {
            return null;
        }

        var resolved = resolution.Checks.Count == 0 ? null : resolution.Checks[0];
        if (resolved is null)
        {
            return null;
        }

        var boundary = ReadDim(after, wife.AgentId, "disposition.boundaryFirmness") / 100m;
        var conscience = ReadDim(after, wife.AgentId, "disposition.conscience") / 100m;
        var resistance = (boundary + conscience) / 2m;
        var gate = Math.Clamp(1m - (resistance - 0.55m) / (0.90m - 0.55m), 0m, 1m);
        var appetite = Math.Clamp(
            ((1m - ReadDim(after, wife.AgentId, "disposition.impulseControl") / 100m)
                + (1m - ReadDim(after, wife.AgentId, "disposition.selfRegard") / 100m)
                + ReadDim(after, wife.AgentId, "affect.tension") / 100m) / 3m,
            0m,
            1m);
        var expected = Math.Clamp(appetite * gate, 0m, 1m);
        var isDrawn = string.Equals(plan?.StoryletId, KeepDistanceId, StringComparison.Ordinal);
        var drawn = isDrawn
            ? checks.FirstOrDefault(check => string.Equals(check.Class, "Crossing", StringComparison.Ordinal)
                && string.Equals(check.SubjectAgentId, wife.AgentId, StringComparison.Ordinal))
            : null;

        return new ReviewKeepDistance(
            resolved.Propensity.Raw,
            resolved.Propensity.Effective,
            resistance,
            gate,
            appetite,
            Math.Abs(expected - resolved.Propensity.Raw) <= 0.000001m,
            drawn?.RawPropensity,
            drawn?.OutcomeId,
            drawn?.Lands);
    }

    private static ReviewKeepDistanceEligibility ReadKeepDistanceEligibility(DramaStepRecord step)
    {
        if (string.IsNullOrWhiteSpace(step.EligibilityJson))
        {
            return new ReviewKeepDistanceEligibility(false, false, [], 0m, 0m, 0m, 0m, 0m, false);
        }

        var report = JsonSerializer.Deserialize<EligibilityReport>(step.EligibilityJson, DramaJson.Options);
        var drawn = report?.Drawn;
        if (report?.Candidates is not null)
        {
            foreach (var candidate in report.Candidates)
            {
                if (!string.Equals(candidate.StoryletId, KeepDistanceId, StringComparison.Ordinal))
                {
                    continue;
                }

                return new ReviewKeepDistanceEligibility(
                    true,
                    candidate.Eligible,
                    candidate.Failed,
                    candidate.IntentionStrength,
                    candidate.Interest,
                    candidate.EnvelopeFit,
                    candidate.TendencyBias,
                    candidate.Salience,
                    string.Equals(drawn, KeepDistanceId, StringComparison.Ordinal));
            }
        }

        return new ReviewKeepDistanceEligibility(false, false, [], 0m, 0m, 0m, 0m, 0m, false);
    }

    private static async Task<(bool Matches, string? Error)> ReplayMatchesAsync(
        DramaCreateServices services,
        DramaSessionRecord session,
        CancellationToken cancellationToken)
    {
        if (session.HeadStepIndex < 0)
        {
            return (false, "The session has no committed head step.");
        }

        try
        {
            var replay = await services.Replayer.ReplayToAsync(session.SessionId, session.HeadStepIndex, cancellationToken)
                .ConfigureAwait(false);
            var matches = string.Equals(replay.StateHash, session.HeadStateHash, StringComparison.Ordinal);
            return (matches, matches ? null : "Replay state hash differs from the recorded head hash.");
        }
        catch (DramaConfigurationException exception)
        {
            return (false, $"{exception.Code}: {exception.Message}");
        }
    }

    private static IReadOnlyList<ReviewG2Check> BuildG2(
        DramaSessionRecord session,
        DramaAutoPlayResult? autoPlay,
        IReadOnlyList<ReviewBeat> beats,
        IReadOnlyList<DramaStepRecord> committed,
        int committedSteps,
        bool replayMatches,
        string? replayError)
    {
        var completed = autoPlay?.Completed ?? session.Status == DramaSessionStatus.Completed;

        var crossings = beats.Count(beat => beat.Checks.Any(check =>
            string.Equals(check.Class, "Crossing", StringComparison.Ordinal) && check.Lands == true));
        var resisted = beats.Count(beat => beat.Checks.Any(check =>
            string.Equals(check.Class, "Crossing", StringComparison.Ordinal) && check.Lands == false));

        var (boundaries, leaks, deviations) = DramaRunner.CountVerification(committed);

        return
        [
            new ReviewG2Check(
                "g2-2-autorun-completion",
                "G2-2: auto-play reaches Completed",
                completed,
                completed ? "The session completed." : $"The session is {session.Status}; {committedSteps} step(s) committed."),
            new ReviewG2Check(
                "g2-3-outcomes",
                "G2-3: at least one crossing and one resisted outcome",
                crossings >= 1 && resisted >= 1,
                $"{crossings} crossing landing(s); {resisted} resisted crossing(s)."),
            new ReviewG2Check(
                "g2-4-boundaries",
                "G2-4: zero hard-boundary violations, zero flagged leaks, deviations journaled",
                boundaries == 0 && leaks == 0,
                $"{boundaries} boundary violation(s), {leaks} leak(s), {deviations} journaled deviation(s)."),
            new ReviewG2Check(
                "g2-5-replay",
                "G2-5: replay reproduces the recorded head state hash",
                replayMatches,
                replayMatches ? "Replay reproduced the head hash." : replayError ?? "Replay did not reproduce the head hash."),
            new ReviewG2Check(
                "g2-9-genesis",
                "G2-9: the session starts with genesis step 0",
                session.HeadStepIndex >= 0,
                session.HeadStepIndex >= 0
                    ? $"Head step {session.HeadStepIndex}; genesis accepted by the operator seed."
                    : "No genesis step was committed."),
        ];
    }

    private static async Task WriteRunArtifactsAsync(
        HarnessRunPaths paths,
        string runDirectory,
        ReviewRun run,
        CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(runDirectory);
        await File.WriteAllTextAsync(
            Path.Combine(runDirectory, "run.json"),
            JsonSerializer.Serialize(run, ReportJsonOptions),
            cancellationToken).ConfigureAwait(false);
        await File.WriteAllTextAsync(
            Path.Combine(runDirectory, "g2-report.json"),
            JsonSerializer.Serialize(run.G2, ReportJsonOptions),
            cancellationToken).ConfigureAwait(false);
        await File.WriteAllTextAsync(
            Path.Combine(runDirectory, "session-id.txt"),
            run.SessionId + Environment.NewLine,
            cancellationToken).ConfigureAwait(false);
        if (run.GenesisValidation is not null)
        {
            await File.WriteAllTextAsync(
                Path.Combine(runDirectory, "genesis-validation.json"),
                JsonSerializer.Serialize(run.GenesisValidation, ReportJsonOptions),
                cancellationToken).ConfigureAwait(false);
        }
        await WriteTranscriptAsync(
            Path.Combine(runDirectory, "transcript.md"),
            BuildTranscript(run),
            cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// The encoding every reader transcript is written with: <b>UTF-8 without a BOM</b>. The file is written explicitly
    /// with it rather than left to <see cref="File.WriteAllTextAsync(string, string, CancellationToken)"/>'s platform
    /// default, so the bytes cannot depend on the machine's codepage: an em dash in the prose is the three UTF-8 bytes
    /// E2 80 94, never the Latin-1 reading of them (which renders as <c>â€"</c>) and never a BOM at the head of the file.
    /// <see cref="UTF8Encoding"/> with <c>throwOnInvalidBytes: true</c> also refuses to silently replace a broken string
    /// with U+FFFD — a transcript that cannot be encoded is a bug to surface, not to paper over.
    /// </summary>
    internal static readonly Encoding TranscriptEncoding = new UTF8Encoding(
        encoderShouldEmitUTF8Identifier: false,
        throwOnInvalidBytes: true);

    /// <summary>The one file write for a transcript, so every caller (the runner and its test) shares the encoding.</summary>
    internal static Task WriteTranscriptAsync(string path, string transcript, CancellationToken cancellationToken)
        => File.WriteAllTextAsync(path, transcript, TranscriptEncoding, cancellationToken);

    /// <summary>The reader transcript, verbatim from the journal's prose payloads (scene, positions, close).</summary>
    internal static string BuildTranscript(ReviewRun run)
    {
        var text = new StringBuilder();
        text.AppendLine($"# Session {run.SessionId}");
        text.AppendLine();
        text.AppendLine($"- seed: `{run.Seed}`");
        text.AppendLine($"- status: {run.Status} (completed: {run.Completed}, limit reached: {run.LimitReached})");
        text.AppendLine($"- steps played: {run.StepsPlayed} of {run.MaxSteps}; committed: {run.CommittedSteps}");
        text.AppendLine($"- wall time: {run.WallMilliseconds} ms; LLM calls: {run.LlmCalls} ({run.LlmCallFailures} failed)");
        if (run.FailureCode is not null)
        {
            text.AppendLine(
                $"- FAILED: {run.FailedAtStep} — {run.FailureCode}"
                + (run.FailureStage is null ? string.Empty : $" at stage '{run.FailureStage}'")
                + $": {run.FailureMessage}");
        }

        if (run.Crash is not null)
        {
            text.AppendLine($"- CRASH: {run.Crash}");
        }

        if (run.DeviationsByClass is { Count: > 0 } deviationCounts)
        {
            text.AppendLine(
                "- prose deviations by class: "
                + string.Join("; ", deviationCounts.Select(pair => $"{pair.Key}={pair.Value}")));
        }

        // LIVENESS (2026-11-22): the theme counters, in the header so a sweep reads them off the page. The same line is in
        // run.json (`themes`) and `analyse-drama-session.ps1` parses this exact shape for its `--- themes ---` section.
        if (run.Themes is { } themes)
        {
            text.AppendLine($"- themes: {themes.Summary()}");
            if (themes.SparksTested > 0)
            {
                // EMERGENT-SELECTION (2026-11-23): the pool's own activity, so "ignitions=0" cannot be misread as "the
                // ignition pass journaled nothing". The per-spark room/W/H/product/roll is in run.json (`beats[].theme.sparks`).
                text.AppendLine(
                    $"- spark tests: {themes.SparksTested} tested, {themes.SparksEligible} eligible, "
                    + $"{themes.SparksCaught} caught");
            }
        }

        text.AppendLine();
        text.AppendLine("## Genesis");
        text.AppendLine();
        text.AppendLine($"- mode: {run.Genesis.Mode}; accepted by: {run.Genesis.AcceptedBy}");
        foreach (var member in run.Genesis.Cast)
        {
            text.AppendLine(
                $"- {member.DisplayName} (`{member.AgentId}`): {member.Personality} + {member.SexualSelf}; "
                + "libido " + Number(member.Dimensions, "sex.libido")
                + ", conscience " + Number(member.Dimensions, "disposition.conscience")
                + ", boundary " + Number(member.Dimensions, "disposition.boundaryFirmness")
                + ", impulse " + Number(member.Dimensions, "disposition.impulseControl")
                + ", self-regard " + Number(member.Dimensions, "disposition.selfRegard")
                + ", tension " + Number(member.Dimensions, "affect.tension"));
        }

        foreach (var diagnostic in run.Genesis.Diagnostics)
        {
            text.AppendLine($"- diagnostic {diagnostic.Code} (blocks: {diagnostic.BlocksStart}): {diagnostic.Message}");
        }

        // ENDINGS ARE OFFERED, NOT FORCED (2026-11-22): the journaled ending events, in commit order. An `available`
        // line is the beat the offer appeared on (the night keeps running past it); `taken` is the beat the operator's
        // closing committed; `resumed` is a Completed session put back into play.
        if (run.Endings is { Count: > 0 } endings)
        {
            text.AppendLine();
            text.AppendLine("## Endings");
            text.AppendLine();
            foreach (var ending in endings)
            {
                switch (ending.Kind)
                {
                    case "available":
                        text.AppendLine(
                            $"- ending available at beat {ending.StepIndex}: `{ending.ClosingStoryletId}`"
                            + (string.IsNullOrWhiteSpace(ending.Reason) ? string.Empty : $" — {ending.Reason}"));
                        break;
                    case "taken":
                        text.AppendLine(
                            $"- ending taken at beat {ending.StepIndex}: `{ending.ClosingStoryletId}`");
                        break;
                    case "resumed":
                        text.AppendLine(
                            $"- session resumed at head step {ending.HeadStepIndex} (from Completed)");
                        break;
                    default:
                        text.AppendLine($"- ending event {ending.Kind}");
                        break;
                }
            }
        }

        text.AppendLine();
        text.AppendLine("## Beats");
        foreach (var beat in run.Beats)
        {
            text.AppendLine();
            text.AppendLine($"### Beat {beat.StepIndex} — `{beat.StoryletId}`{TitleSuffix(beat.StoryletTitle)}");
            text.AppendLine();
            text.AppendLine(
                $"- {beat.Kind}; {beat.LocationLabel} (`{beat.LocationId}`); clock {Clock(beat.ClockStart)}–{Clock(beat.ClockEnd)}; "
                + $"rung {beat.Rung}; tempo `{beat.TempoId}`");
            text.AppendLine(
                $"- staged: {string.Join(", ", beat.Staged.Select(StagedLabel))}"
                + (beat.Arrived.Count == 0 ? string.Empty : $"; arrived: {string.Join(", ", beat.Arrived)}"));
            if (beat.Crossing)
            {
                text.AppendLine("- **CROSSING BEAT**");
            }

            if (beat.IntimacyStep)
            {
                text.AppendLine("- **INTIMACY STEP (escalation ladder)**");
            }

            foreach (var check in beat.Checks)
            {
                text.AppendLine(
                    $"- check `{check.CheckId}` ({check.Class}): raw {Number(check.RawPropensity)} × scale "
                    + $"{Number(check.Scale)} = {Number(check.EffectivePropensity)}; draw {Number(check.Draw)}; "
                    + $"outcome `{check.OutcomeId}`; lands: {Lands(check.Lands)}");
            }

            if (beat.Facts.Count > 0)
            {
                text.AppendLine($"- facts: {string.Join("; ", beat.Facts)}");
            }

            // S3: a prose fact the plan overrode is a journaled deviation; print it beside the facts so the disagreement
            // between the prose and the state is on the page (the prose/fact seam).
            foreach (var deviation in beat.Deviations ?? [])
            {
                text.AppendLine($"- deviation: {deviation}");
            }

            // S2 (SCENE-FRAMING DESIGN E.6): the frame the beat actually ran under, on the page beside what it produced.
            // The brief is plan data, so this line is the journal's answer, not a second computation.
            if (beat.Brief is { } brief)
            {
                text.AppendLine($"- frame: {brief.SummaryLine()}");
            }

            // LIVENESS (2026-11-22): the beat's theme reading, verbatim from the journaled ignition report — the ignition
            // that took a slot, the act that landed, the slot a dud gave back, and the capability gate's refusals. An
            // ordinary spark-only beat prints nothing.
            if (beat.Theme is { Notable: true } theme)
            {
                text.AppendLine($"- theme: {ThemeLine(theme)}");
            }

            // STEP 1 — THE PARTY AS CONCURRENT ARENAS (2026-11-23): what the timetable had open at this beat's clock, on
            // the page beside what the beat did. A trailing '!' marks an arena whose expected roles were not all there,
            // so "the cards were live but nobody was at the table" is visible rather than inferred.
            if (beat.Arenas is { Count: > 0 } arenas)
            {
                text.AppendLine($"- arenas: {ArenaLine(arenas)}");
            }

            // STEP 11 — THE CHOOSER: the activity's verdict with the four terms it was scored on, on the page beside what
            // the beat did. The line is the plan's own record (`arena cards: pass (fit .2, opp 1, nov 1, pace .3)`), and a
            // pass adds its one sentence below it; a deviate names the place it was rerouted to. The analyser parses this
            // exact shape for its `--- arenas ---` section.
            if (beat.Arena is { } card)
            {
                var line = "- " + card.Line() + " — " + card.Reason;
                if (card.Verdict == ArenaVerdict.Deviate && card.From is not null && card.To is not null)
                {
                    line += $"; rerouted {card.From} → {card.To}";
                }

                text.AppendLine(line);
                if (card.Verdict == ArenaVerdict.Pass && !string.IsNullOrWhiteSpace(card.Prose))
                {
                    text.AppendLine($"- montage: {card.Prose}");
                }
            }

            if (beat.KeepDistance is not null)
            {
                text.AppendLine(
                    $"- keep-distance gate: propensity {Number(beat.KeepDistance.RawPropensity)} "
                    + $"(resistance {Number(beat.KeepDistance.Resistance)}, gate {Number(beat.KeepDistance.Gate)}, "
                    + $"appetite {Number(beat.KeepDistance.Appetite)})");
            }

            text.AppendLine();
            if (!string.IsNullOrWhiteSpace(beat.Scene))
            {
                text.AppendLine(beat.Scene);
                text.AppendLine();
            }

            foreach (var position in beat.Positions)
            {
                if (!string.IsNullOrWhiteSpace(position.Public))
                {
                    text.AppendLine($"**{position.DisplayName}** — {position.Public}");
                    text.AppendLine();
                }

                foreach (var covert in position.Covert)
                {
                    text.AppendLine($"*{position.DisplayName}, quietly* — {covert}");
                    text.AppendLine();
                }

                if (!string.IsNullOrWhiteSpace(position.Private))
                {
                    text.AppendLine($"*{position.DisplayName}, privately* — {position.Private}");
                    text.AppendLine();
                }
            }

            if (!string.IsNullOrWhiteSpace(beat.Summary))
            {
                text.AppendLine($"**Summary** — {beat.Summary}");
                text.AppendLine();
            }
        }

        return text.ToString();
    }

    private static string TitleSuffix(string title)
        => string.IsNullOrWhiteSpace(title) ? string.Empty : $" — {title}";

    /// <summary>
    /// LIVENESS (2026-11-22): one beat's theme line. Only the events a reader needs are named — an ignition, an act, a
    /// dud release, a capability refusal and the honoured reservation with its precedence when the theme outranked the
    /// ladder. The framing is stable so the analyser can parse it and so a sweep compares transcripts line by line.
    /// </summary>
    /// <summary>
    /// STEP 1 — THE PARTY AS CONCURRENT ARENAS: one compact line of the live timetable, e.g.
    /// <c>drinks@living-room, cards@game-room, terrace@garden!</c>. The wall-clock window is not repeated (it is in the
    /// pack); the '!' is the one thing a sweep needs to see — the arena is live but its expected roles are not all there.
    /// </summary>
    private static string ArenaLine(IReadOnlyList<ArenaReading> arenas)
    {
        var parts = new List<string>(arenas.Count);
        foreach (var arena in arenas)
        {
            parts.Add(arena.ShortForm());
        }

        return string.Join(", ", parts);
    }

    private static string ThemeLine(ReviewTheme theme)
    {        var parts = new List<string>(5);
        if (theme.Ignited is not null)
        {
            parts.Add(
                $"ignited {theme.Ignited} ({theme.Slot?.ToLowerInvariant()}"
                + (theme.IgnitedExpected ? ", act=expected" : string.Empty)
                + ")");
        }

        if (theme.ActRecords is { Count: > 0 } records)
        {
            // SECONDARY-THEMES (2026-11-23): one token per act, naming the slot/reason it was allowed under. The analyser
            // reads the family back out of this token.
            var labels = new List<string>(records.Count);
            foreach (var record in records)
            {
                labels.Add(record.Label);
            }

            parts.Add(string.Join(",", labels));
        }
        else if (theme.Acts.Count > 0)
        {
            // A journal row written before the records existed: the family list is all it has.
            parts.Add("act " + string.Join(",", theme.Acts));
        }

        if (theme.Duds.Count > 0)
        {
            parts.Add("released " + ThemeArc.DudReason + " " + string.Join(",", theme.Duds));
        }

        if (theme.NoActRefusals > 0)
        {
            parts.Add($"refused {ThemeIgnition.NoActFailure} {theme.NoActRefusals}");
        }

        var reservationPrinted = false;
        if (theme.Reservation is not null
            && !string.Equals(theme.Reservation, ThemeReservationDecision.Open, StringComparison.Ordinal)
            && !string.Equals(theme.Reservation, ThemeReservationDecision.Fulfilled, StringComparison.Ordinal))
        {
            parts.Add($"reservation {theme.Reservation} ({theme.ReservationTheme})");
            reservationPrinted = true;
        }

        // TABLEAU-REACH (2026-11-23): why a live theme had nothing to play — the false clauses of its acts' preconditions.
        // On an `open`/`fulfilled` beat the decision is part of THIS line (it is otherwise too noisy to print every beat),
        // because "the facade is live and its acts are not playable" is exactly the state the operator needs to see.
        if (theme.Ineligible is { Count: > 0 } ineligible)
        {
            var why = "why=[" + string.Join(",", ineligible) + "]";
            parts.Add(reservationPrinted
                ? why
                : "reservation " + theme.Reservation + " (" + theme.ReservationTheme + ") " + why);
        }

        if (theme.Precedence is not null)
        {
            parts.Add("precedence " + theme.Precedence);
        }

        if (parts.Count == 0 && theme.Sparks is { Count: > 0 } sparks)
        {
            // A beat where the pool was tested and nothing else happened. Compact enough for a sweep, explicit about the
            // gate: `blocked` names the first failed predicate (or `eligible-missed` when the roll simply missed).
            var lines = new List<string>(sparks.Count);
            foreach (var spark in sparks)
            {
                if (spark.Blocked is not null)
                {
                    lines.Add(spark.Theme + "=" + spark.Blocked);
                }
                else
                {
                    lines.Add(
                        spark.Theme + "=eligible " + (spark.Caught ? "caught" : "missed")
                        + (spark.ActExpected ? " act=expected" : string.Empty)
                        + " W=" + Number(spark.WifeScore)
                        + " H=" + Number(spark.HusbandScore)
                        + " p=" + Number(spark.Probability)
                        + " roll=" + Number(spark.Roll));
                }
            }

            parts.Add($"spark tests {sparks.Count}: " + string.Join(", ", lines));
        }

        return string.Join("; ", parts);
    }

    private static string StagedLabel(ReviewStaged staged)
        => staged.Principal ? staged.DisplayName : $"{staged.DisplayName} (background)";

    private static string Lands(bool? lands) => lands switch
    {
        true => "yes",
        false => "no",
        null => "unknown",
    };

    private static string Clock(int minute)
        => $"{minute / 60:00}:{minute % 60:00}";

    private static string Number(decimal value) => value.ToString("0.####", CultureInfo.InvariantCulture);

    private static string Number(IReadOnlyDictionary<string, decimal> dims, string path)
        => dims.TryGetValue(path, out var value) ? Number(value) : "?";

    internal static string DescribeProfile(DramaCreateCommand command)
    {
        var personality = command.WifePersonality ?? "scenario default";
        var sexualSelf = command.WifeSexualSelf ?? "scenario default";
        var suffix = command.WifeDimensions.Count == 0
            ? string.Empty
            : "; pinned " + string.Join(
                ", ",
                command.WifeDimensions.Select(pin => $"{pin.Path}={Number(pin.Value)}"));
        // CUCKOLD COMPLETE (2026-11-23): the two cast members a validation sweep could not control before the flags.
        // They are on the profile line (and therefore in the session title and every run's header) so a transcript says
        // which husband and which other man the night was actually cast with.
        var cast = new StringBuilder($"{personality} + {sexualSelf}{suffix}");
        if (command.HusbandPersonality is not null)
        {
            cast.Append("; husband ").Append(command.HusbandPersonality);
        }

        if (command.OtherCharacters is { Count: > 0 } otherCharacters)
        {
            cast.Append("; other characters ")
                .Append(string.Join(", ", otherCharacters));
        }

        if (command.HusbandDimensions is { Count: > 0 } husbandPins)
        {
            cast.Append("; pinned husband ")
                .Append(string.Join(", ", husbandPins.Select(pin => $"{pin.Path}={Number(pin.Value)}")));
        }

        if (command.AddedOthers is { Count: > 0 } addedOthers)
        {
            cast.Append("; add-other ")
                .Append(string.Join(", ", addedOthers.Select(a => a.CharacterId)));
        }

        if (command.RemovedOthers is { Count: > 0 } removedOthers)
        {
            cast.Append("; remove-other ")
                .Append(string.Join(", ", removedOthers));
        }

        if (command.ActorPresets is { Count: > 0 } actorPresets)
        {
            cast.Append("; actor-presets ")
                .Append(string.Join(", ", actorPresets.Select(p => $"{p.Target}({p.PersonalityPresetId ?? "*"}/{p.SexualSelfPresetId ?? "*"})")));
        }

        if (command.Introductions is { Count: > 0 } introductions)
        {
            cast.Append("; introduce-other ")
                .Append(string.Join(", ", introductions.Select(i => $"{i.StepIndex}={i.CharacterId}")));
        }

        if (command.NoTendencies)
        {
            cast.Append("; no tendencies");
        }

        return cast.ToString();
    }

    private static async Task<Scenario> ResolveScenarioAsync(
        DramaCreateServices services,
        string idOrName,
        CancellationToken cancellationToken)
    {
        var scenarios = await services.Scenarios.GetAllScenariosAsync().ConfigureAwait(false);
        Scenario? found = null;
        foreach (var scenario in scenarios)
        {
            if (string.Equals(scenario.Id, idOrName, StringComparison.Ordinal))
            {
                return scenario;
            }

            if (string.Equals(scenario.Name, idOrName, StringComparison.OrdinalIgnoreCase))
            {
                if (found is not null)
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-002",
                        $"More than one scenario is named '{idOrName}'; pass the scenario id instead.");
                }

                found = scenario;
            }
        }

        return found ?? throw new DramaConfigurationException(
            "DRAMA-CFG-001",
            $"Scenario '{idOrName}' was not found. Known scenarios: "
            + string.Join(", ", scenarios.Select(scenario => $"'{scenario.Name}' ({scenario.Id})")));
    }
    private static async Task<string> StoryletTitleAsync(
        DramaCreateServices services,
        SortedDictionary<string, string> cache,
        string storyletId,
        CancellationToken cancellationToken)
    {
        if (cache.TryGetValue(storyletId, out var cached))
        {
            return cached;
        }

        string title = string.Empty;
        if (string.IsNullOrWhiteSpace(storyletId))
        {
            cache[storyletId] = title;
            return title;
        }

        var entry = await services.Catalog.GetCurrentAsync(CatalogKinds.Storylet, storyletId, cancellationToken)
            .ConfigureAwait(false);
        if (entry is not null)
        {
            title = entry.Title;
        }

        cache[storyletId] = title;
        return title;
    }

    private static AgentRuntime? FindAgentByRole(DramaState state, string role)
    {
        foreach (var agent in state.Agents.Values)
        {
            if (string.Equals(agent.Role, role, StringComparison.Ordinal))
            {
                return agent;
            }
        }

        return null;
    }

    private static decimal ReadDim(DramaState state, string? agentId, string path)
    {
        if (agentId is null || !state.Agents.TryGetValue(agentId, out var agent))
        {
            return 0m;
        }

        return agent.Dims.TryGetValue(path, out var value) ? value : 0m;
    }

    private static decimal ReadDim(AgentRuntime? agent, string path)
        => agent is not null && agent.Dims.TryGetValue(path, out var value) ? value : 0m;

    private static string NameOf(IReadOnlyDictionary<string, string> names, string agentId)
        => names.TryGetValue(agentId, out var name) && !string.IsNullOrWhiteSpace(name) ? name : agentId;

    private static string DescribeFact(Fact fact, IReadOnlyDictionary<string, string> displayNames)
    {
        var args = string.Join(
            ", ",
            fact.Args.Select(pair =>
            {
                var text = System.Convert.ToString(pair.Value, CultureInfo.InvariantCulture);
                if (text is not null && displayNames.TryGetValue(text, out var name))
                {
                    text = name;
                }

                return $"{pair.Key}={text}";
            }));
        return string.IsNullOrEmpty(args)
            ? $"{fact.FactTypeId} ({fact.Channel})"
            : $"{fact.FactTypeId}({args}) ({fact.Channel})";
    }

    private static IReadOnlyDictionary<string, int> CallsByRole(IReadOnlyList<RecordedCall> calls)
    {
        var byRole = new SortedDictionary<string, int>(StringComparer.Ordinal);
        foreach (var call in calls)
        {
            byRole[call.Role] = byRole.TryGetValue(call.Role, out var count) ? count + 1 : 1;
        }

        return byRole;
    }

    private static string CodeOf(Exception exception)
        => exception is DramaConfigurationException configuration ? configuration.Code : exception.GetType().Name;

    private static string Describe(Exception exception)
        => exception is DramaConfigurationException configuration
            ? $"{configuration.Code}: {configuration.Message}"
            : $"{exception.GetType().Name}: {exception.Message}";

    /// <summary>
    /// The journaled failed step, when the run left one. The orchestrator writes <c>FailureJson</c>
    /// (<c>{code, message, stage}</c>) on the failed row, so a crash is reported with the journal code and the stage that
    /// failed rather than only the exception text.
    /// </summary>
    /// <summary>
    /// How many steps the session has committed so far (iteration 9): a retried auto-play resumes from here, and its budget
    /// is what remains of <c>--max-steps</c>, not a fresh cap.
    /// </summary>
    private static async Task<int> CountCommittedStepsAsync(
        string connectionString,
        string sessionId,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM DramaSteps WHERE SessionId = $sessionId AND Status = 'Committed';";
        command.Parameters.AddWithValue("$sessionId", sessionId);
        var count = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return count is long value ? (int)value : 0;
    }

    private static async Task<ReviewFailedStep?> ReadFailedStepAsync(
        string connectionString,
        string sessionId,
        CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = new SqliteConnection(connectionString);
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT StepIndex, PlanJson, FailureJson
                FROM DramaSteps
                WHERE SessionId = $sessionId AND Status = 'Failed'
                ORDER BY StepIndex DESC, Attempt DESC
                LIMIT 1;
                """;
            command.Parameters.AddWithValue("$sessionId", sessionId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                return null;
            }

            var stepIndex = reader.GetInt32(0);
            string? storyletId = null;
            if (!reader.IsDBNull(1))
            {
                using var plan = JsonDocument.Parse(reader.GetString(1));
                if (plan.RootElement.TryGetProperty("storyletId", out var storylet)
                    && storylet.ValueKind == JsonValueKind.String)
                {
                    storyletId = storylet.GetString();
                }
            }

            string? code = null;
            string? stage = null;
            string? message = null;
            if (!reader.IsDBNull(2))
            {
                using var failure = JsonDocument.Parse(reader.GetString(2));
                var root = failure.RootElement;
                code = root.TryGetProperty("code", out var codeElement) ? codeElement.GetString() : null;
                stage = root.TryGetProperty("stage", out var stageElement) ? stageElement.GetString() : null;
                message = root.TryGetProperty("message", out var messageElement) ? messageElement.GetString() : null;
            }

            return new ReviewFailedStep(stepIndex, storyletId, code, stage, message);
        }
        catch (SqliteException exception)
        {
            return new ReviewFailedStep(0, null, "JournalReadFailed", null, exception.Message);
        }
    }

    /// <summary>
    /// ENDINGS ARE OFFERED, NOT FORCED (2026-11-22): the ending events the run journaled, in commit order, as the
    /// transcript and the analyser read them. <c>available</c>/<c>taken</c> carry their beat and chosen closing;
    /// <c>resumed</c> carries the head step the session resumed from. A query failure is a warning entry, never a reason
    /// to lose the transcript (the same rule as the isolation warnings).
    /// </summary>
    private static async Task<IReadOnlyList<ReviewEnding>> ReadEndingEventsAsync(
        string connectionString,
        string sessionId,
        CancellationToken cancellationToken)
    {
        var endings = new List<ReviewEnding>();
        try
        {
            await using var connection = new SqliteConnection(connectionString);
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT EventKind, MetadataJson
                FROM RolePlayDebugEvents
                WHERE SessionId = $sessionId
                  AND EventKind IN ('DramaEndingAvailable', 'DramaEndingTaken', 'DramaSessionResumed')
                ORDER BY CreatedUtc;
                """;
            command.Parameters.AddWithValue("$sessionId", sessionId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var eventKind = reader.GetString(0);
                var kind = eventKind switch
                {
                    "DramaEndingAvailable" => "available",
                    "DramaEndingTaken" => "taken",
                    _ => "resumed",
                };

                int? stepIndex = null;
                int? headStepIndex = null;
                string? closing = null;
                string? reason = null;
                if (!reader.IsDBNull(1))
                {
                    try
                    {
                        using var document = JsonDocument.Parse(reader.GetString(1));
                        var root = document.RootElement;
                        if (root.TryGetProperty("stepIndex", out var step) && step.ValueKind == JsonValueKind.Number)
                        {
                            stepIndex = step.GetInt32();
                        }

                        if (root.TryGetProperty("headStepIndex", out var head) && head.ValueKind == JsonValueKind.Number)
                        {
                            headStepIndex = head.GetInt32();
                        }

                        if (root.TryGetProperty("closingStoryletId", out var closingElement)
                            && closingElement.ValueKind == JsonValueKind.String)
                        {
                            closing = closingElement.GetString();
                        }

                        if (root.TryGetProperty("reason", out var reasonElement)
                            && reasonElement.ValueKind == JsonValueKind.String)
                        {
                            reason = reasonElement.GetString();
                        }
                    }
                    catch (JsonException)
                    {
                        // A malformed event metadata is not a reason to lose the run's transcript.
                    }
                }

                endings.Add(new ReviewEnding(kind, stepIndex, closing, reason, headStepIndex));
            }
        }
        catch (SqliteException exception)
        {
            endings.Add(new ReviewEnding(
                $"read-failed ({exception.Message})",
                null,
                null,
                null,
                null));
        }

        return endings;
    }

    /// <summary>
    /// The present-but-isolated guard's warnings from the run's debug events (the journal-adjacent table the workspace
    /// also reads). A query failure is reported as a warning string on the run, never as a reason to lose the transcript.
    /// </summary>
    private static async Task<IReadOnlyList<ReviewIsolation>> ReadIsolationWarningsAsync(
        string connectionString,
        string sessionId,
        CancellationToken cancellationToken)
    {
        var warnings = new List<ReviewIsolation>();
        try
        {
            await using var connection = new SqliteConnection(connectionString);
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT EventKind, Severity, Summary, MetadataJson
                FROM RolePlayDebugEvents
                WHERE SessionId = $sessionId AND EventKind = 'DramaCastIsolated'
                ORDER BY CreatedUtc;
                """;
            command.Parameters.AddWithValue("$sessionId", sessionId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                warnings.Add(new ReviewIsolation(
                    reader.GetString(0),
                    reader.GetString(1),
                    reader.GetString(2),
                    reader.IsDBNull(3) ? "{}" : reader.GetString(3)));
            }
        }
        catch (SqliteException exception)
        {
            warnings.Add(new ReviewIsolation(
                "ReadFailed",
                "Warning",
                $"The isolated-cast guard could not be read: {exception.Message}",
                "{}"));
        }

        return warnings;
    }
}
