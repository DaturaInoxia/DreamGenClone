using System.Globalization;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;
using DreamGenClone.SessionHarness.Drama;

namespace DreamGenClone.SessionHarness;

internal sealed class HarnessUsageException : Exception
{
    public HarnessUsageException(string message)
        : base(message)
    {
    }
}

internal abstract record HarnessCommand(string Name);

internal sealed record LegacyCommand(string SourceDb, string Recipe, int Runs, int MaxSteps, decimal? JudgeTemperature, string? Out)
    : HarnessCommand("legacy");

internal sealed record V1Command(string SourceDb, string Fixtures, int Samples, decimal JudgeTemperature, string? Only, string? Out)
    : HarnessCommand("v1");

internal sealed record ConvertCommand(string SourceDb, string Out)
    : HarnessCommand("convert");

/// <summary>
/// Rebuilds a content pack's <c>pack.json</c> manifest from the entry files on disk. The pack directory is the union of
/// the deterministic converter output and authored entries (the act chain, the act situations, the engine fact types),
/// and the converter's manifest only counts its own output — so after authored entries land, the manifest is rebuilt
/// from the directory: every entry file is read and validated, and the count/hash use the converter's own recipe.
/// </summary>
internal sealed record PackManifestCommand(string Dir, string Version, string? PackId)
    : HarnessCommand("pack-manifest");

internal sealed record HeadlessCommand(string SourceDb, string Recipe, int Runs, int MaxSteps, ulong Seed)
    : HarnessCommand("headless");

/// <summary>
/// D-527 Phase 7 Slice 7B (I-66, DQ-14=A, DQ-18=A): session-creation cast addition
/// (<c>--add-other &lt;characterId&gt;[:location=&lt;locId&gt;,origin=&lt;originId&gt;]</c>). Edits only the session's
/// projected <see cref="ScenarioSetup"/> snapshot via <c>DramaSessionCreation</c> / <c>SessionCastBuilder</c>; never
/// mutates catalog <c>ScenarioSetup</c>.
/// </summary>
internal sealed record DramaAddOtherSpec(
    string CharacterId,
    string? LocationId = null,
    string? OriginTypeId = null);

/// <summary>
/// D-527 Phase 7 Slice 7B (I-66b): concrete per-actor preset &amp; 4-axis speech override
/// (<c>--actor-preset &lt;agentIdOrSlot&gt;:personality=&lt;id&gt;,sexualSelf=&lt;id&gt;,vocal=&lt;n&gt;,explicit=&lt;n&gt;,adoration=&lt;lvl&gt;,husbandRef=&lt;lvl&gt;</c>).
/// <see cref="Target"/> is an exact concrete <c>AgentId</c> or an explicit 1-based slot (<c>wife</c>, <c>husband</c>,
/// <c>other:1</c>, <c>other:2</c>, <c>other:3</c>, ...); bare <c>other</c> is rejected and never broadcasts.
/// </summary>
internal sealed record DramaActorPresetSpec(
    string Target,
    string? PersonalityPresetId = null,
    string? SexualSelfPresetId = null,
    int? SpeechVocal = null,
    int? SpeechExplicit = null,
    SpeechAdoration? SpeechAdoration = null,
    SpeechHusbandReference? SpeechHusbandReference = null);

/// <summary>
/// D-527 Phase 7 Slice 7B (I-66/I-68, DQ-16=1+X+R1): scheduled mid-session other-man admission
/// (<c>--introduce-other &lt;step&gt;=&lt;characterId&gt;[:personality=&lt;id&gt;,sexualSelf=&lt;id&gt;,origin=&lt;id&gt;,location=&lt;locId&gt;]</c>).
/// Triggers real <c>IDramaSessionService.AdmitOtherManAsync</c> at step <see cref="StepIndex"/>.
/// </summary>
internal sealed record DramaIntroduceOtherSpec(
    int StepIndex,
    string CharacterId,
    string? PersonalityPresetId = null,
    string? SexualSelfPresetId = null,
    string? OriginTypeId = null,
    string? LocationId = null,
    bool OffStage = false,
    string? HusbandOriginTypeId = null,
    string? OtherOriginTypeId = null,
    int? SpeechVocal = null,
    int? SpeechExplicit = null,
    SpeechAdoration? SpeechAdoration = null,
    SpeechHusbandReference? SpeechHusbandReference = null);

internal record DramaCommand(
    string SourceDb,
    string Session,
    int Runs,
    int MaxSteps,
    bool Scripted,
    string? Out,
    bool LiveNewSession = false,
    bool LiveResume = false,
    bool LiveFreshGenesis = false,
    string? Scenario = null,
    long? Seed = null,
    IReadOnlyList<DramaAddOtherSpec>? AddedOthers = null,
    IReadOnlyList<string>? RemovedOthers = null,
    IReadOnlyList<DramaActorPresetSpec>? ActorPresets = null,
    IReadOnlyList<DramaIntroduceOtherSpec>? Introductions = null,
    string CommandName = "drama")
    : HarnessCommand(CommandName);

/// <summary>
/// D-527 Phase 7 Slice 7B (Handoff 09 §5.4, I-18): declarative non-scripted situation-coverage command
/// (<c>drama-situation</c>). Inherits <see cref="DramaCommand"/> so the existing entry point dispatches it cleanly
/// through <see cref="HarnessCommands.RunDramaAsync"/> without modifying <c>Program.cs</c>.
/// </summary>
internal sealed record DramaSituationCommand : DramaCommand
{
    public DramaSituationCommand(
        string sourceDb,
        string caseId,
        int maxSteps,
        string outDir,
        long? seed = null,
        string? scenario = null,
        string? session = null,
        bool live = false,
        bool scripted = false,
        IReadOnlyList<DramaAddOtherSpec>? addedOthers = null,
        IReadOnlyList<string>? removedOthers = null,
        IReadOnlyList<DramaActorPresetSpec>? actorPresets = null,
        IReadOnlyList<DramaIntroduceOtherSpec>? introductions = null)
        : base(
            sourceDb,
            session is null ? string.Empty : session,
            Runs: 1,
            maxSteps,
            scripted,
            outDir,
            LiveNewSession: false,
            LiveResume: false,
            LiveFreshGenesis: live,
            Scenario: scenario,
            Seed: seed,
            AddedOthers: addedOthers,
            RemovedOthers: removedOthers,
            ActorPresets: actorPresets,
            Introductions: introductions,
            CommandName: "drama-situation")
    {
        CaseId = caseId;
        Live = live;
    }

    public string CaseId { get; init; }

    public bool Live { get; init; }
}

/// <summary>
/// D-527 Phase 7 Slice 7B (Handoff 09 §5.5, DQ-17=A): paired A-vs-B preset-sensitivity comparison command
/// (<c>drama-compare</c>). Holds scenario, seed, cast, and active catalog pins identical while flipping exactly one
/// actor's preset override between Run A and Run B.
/// </summary>
internal sealed record DramaCompareCommand : DramaCommand
{
    public DramaCompareCommand(
        string sourceDb,
        string outDir,
        string scenario,
        long seed,
        int maxSteps,
        string actorTarget,
        DramaActorPresetSpec presetA,
        DramaActorPresetSpec presetB,
        bool live = false,
        bool scripted = false,
        IReadOnlyList<DramaAddOtherSpec>? addedOthers = null,
        IReadOnlyList<string>? removedOthers = null,
        IReadOnlyList<DramaActorPresetSpec>? sharedPresets = null)
        : base(
            sourceDb,
            string.Empty,
            Runs: 2,
            maxSteps,
            scripted,
            outDir,
            LiveNewSession: false,
            LiveResume: false,
            LiveFreshGenesis: live,
            Scenario: scenario,
            Seed: seed,
            AddedOthers: addedOthers,
            RemovedOthers: removedOthers,
            ActorPresets: sharedPresets,
            Introductions: null,
            CommandName: "drama-compare")
    {
        ActorTarget = actorTarget;
        PresetA = presetA;
        PresetB = presetB;
        Live = live;
    }

    public string ActorTarget { get; init; }

    public DramaActorPresetSpec PresetA { get; init; }

    public DramaActorPresetSpec PresetB { get; init; }

    public bool Live { get; init; }
}

/// <summary>One wife dimension the operator pins on the genesis draft (<c>--wife-dimension path=value</c>).</summary>
internal sealed record DramaDimensionPin(string Path, decimal Value);

/// <summary>
/// S3 validation: force one storylet at one journal step (<c>--pin-storylet 5=frame.window.shrinks.phone</c>). The
/// orchestrator's picked-storylet path evaluates ONLY that storylet and plays it when it is eligible, so a validation run
/// can put a frame event at a chosen beat without changing the engine. It is a harness pin, not engine state; a pinned
/// storylet that is not eligible is a named failure (<c>DRAMA-SEL-001</c>), never a silent fallback to another beat.
/// </summary>
internal sealed record DramaStoryletPin(int StepIndex, string StoryletId);

/// <summary>
/// The <c>drama-create</c> command: create a Drama session for a scenario and seed through the same creation and
/// genesis-draft path the web app uses, apply the wife's preset overrides as draft edits, then auto-play it with the
/// real completion client. <see cref="Seed"/> is the base seed; run <c>i</c> uses <c>Seed + i</c>.
/// </summary>
internal sealed record DramaCreateCommand(
    string SourceDb,
    string Out,
    int Runs,
    int MaxSteps,
    long? Seed,
    string Scenario,
    string? WifePersonality,
    string? WifeSexualSelf,
    IReadOnlyList<DramaDimensionPin> WifeDimensions,
    /// <summary>
    /// S4 acceptance: pin one of the HUSBAND's draft dimensions (repeatable). The watcher's response is chosen from those
    /// dimensions, and the Party's husband personality is drawn, so a validation run that needs a specific response
    /// (a confrontation, a join) pins the readings the choice consults rather than the choice itself. It is the same kind
    /// of review-screen edit <c>--wife-dimension</c> makes.
    /// </summary>
    IReadOnlyList<DramaDimensionPin>? HusbandDimensions = null,
    /// <summary>
    /// S2 acceptance: pin the pacing every beat of the run plays at (Collapse / Normal / PlayOut). Without it every beat
    /// uses the session's standing choice (Normal), which is what the app does; with it a validation run can prove the
    /// SAME scenario produces different beat budgets at different pacing. It is a harness pin, not engine state.
    /// </summary>
    DramaGranularity? Granularity = null,
    /// <summary>
    /// S3 acceptance: force a storylet at a journal step (see <see cref="DramaStoryletPin"/>). Repeatable; empty means the
    /// ordinary selection path. This is what lets the window-shrink and cover-failure renders happen at a chosen beat
    /// instead of waiting for a random draw.
    /// </summary>
    IReadOnlyList<DramaStoryletPin>? StoryletPins = null,
    /// <summary>
    /// S3 validation control: do not apply prose-originated presence facts (moved / arrived / left) for any step. The
    /// controlled frame runs need the pair held in the place the plan put them; the dropped facts are journaled as
    /// deviations. Off by default, never used by the app.
    /// </summary>
    bool IgnoreProseMoves = false,
    /// <summary>
    /// THEMES-LIVE acceptance control (2026-11-21): create the session with an EMPTY tendency selection. That is the
    /// engine's base mode — no tendency chosen, the scenario's arenas neutral — and it is how the removal of the NTR
    /// tendency is proven not to be a removal of the no-tendency path. Off by default: the app pre-fills the scenario's
    /// tendencies.
    /// </summary>
    bool NoTendencies = false,
    /// <summary>
    /// CUCKOLD COMPLETE validation (2026-11-23): the HUSBAND's personality preset, mirroring <see cref="WifePersonality"/>.
    /// The Party DRAWS the husband's preset from twelve weighted options, so a validation sweep that needs a particular
    /// husband (a proud/encouraging one, or a humiliating one) could not get one before this flag: the drawn preset was a
    /// coin toss. Applying the preset through the same genesis draft edit also re-derives every dimension it declares, so
    /// the <c>--husband-dimension</c> pins are checked against the CHOSEN preset's range (see the runner).
    /// </summary>
    string? HusbandPersonality = null,
    /// <summary>
    /// OPERATOR CORRECTION (2026-11-24): the other-man slots are filled by SCENARIO CHARACTERS, in order. Each repeat
    /// names one scenario character for slot 1 (`other`), slot 2 (`other2`), ...; no pack-authored character and no
    /// persona preset flag. A scenario with one other man simply passes one id.
    /// </summary>
    IReadOnlyList<string>? OtherCharacters = null,
    /// <summary>G1's OM column (2026-12-01): pin the first other man's personality preset.</summary>
    string? OtherPersonality = null,
    /// <summary>G1 (2026-12-01): pin the themes the session may ignite (repeatable). With one theme pinned the
    /// character flip is measured against a held theme instead of the theme lottery.</summary>
    IReadOnlyList<string>? Tendencies = null,
    /// <summary>
    /// D-168 acceptance (2026-12-03): play every step through the AGENT DIRECTOR instead of the selector's global argmax.
    /// Off by default; the intent-based probe sets it.
    /// </summary>
    bool AgentDirected = false,
    /// <summary>
    /// Same review-screen edit as <see cref="WifeSexualSelf"/>, for the husband. The Party draws the husband's sexual
    /// self; pinning it keeps the same character profile across validation runs (e.g. sexself.voyeur).
    /// </summary>
    string? HusbandSexualSelf = null,
    /// <summary>The first other man's sexual-self preset, mirroring <see cref="OtherPersonality"/>.</summary>
    string? OtherSexualSelf = null,
    /// <summary>
    /// D-527 Phase 7 Slice 7B (I-66a): run fresh-genesis creation directly against the live development database
    /// (<c>DreamGenClone.Web\data\dreamgenclone.dev.db</c>) with full production startup &amp; seeding parity so the
    /// session is immediately visible at <c>/drama/session/{id}</c>. Requires 1 run, 1..40 steps, and zero storylet pins.
    /// </summary>
    bool LiveFreshGenesis = false,
    /// <summary>D-527 Slice 7B (I-66b): per-session other-man additions via SessionCastBuilder (never mutates catalog).</summary>
    IReadOnlyList<DramaAddOtherSpec>? AddedOthers = null,
    /// <summary>D-527 Slice 7B (I-66b, DQ-15=B): per-session other-man removals via SessionCastBuilder (min 1 enforced).</summary>
    IReadOnlyList<string>? RemovedOthers = null,
    /// <summary>D-527 Slice 7B (I-66b): concrete per-actor preset &amp; 4-axis speech overrides (never broadcasts across Role == "other").</summary>
    IReadOnlyList<DramaActorPresetSpec>? ActorPresets = null,
    /// <summary>D-527 Slice 7B (I-66/I-68, DQ-16=1+X+R1): scheduled mid-session other-man admissions via AdmitOtherManAsync.</summary>
    IReadOnlyList<DramaIntroduceOtherSpec>? Introductions = null)
    : HarnessCommand("drama-create");

/// <summary>
/// B-177 (S1): command-line parsing. Every behavior option is required (or explicit); nothing has a default.
/// Missing/invalid options raise <see cref="HarnessUsageException"/> so <c>Program</c> prints usage and exits 1.
/// </summary>
internal static class HarnessCommandLine
{
    internal const string Usage = """
        Usage: DreamGenClone.SessionHarness <command> [options]

        LIVE MODE PREFLIGHT: before any --live* command, check the harness executable with
          icacls DreamGenClone.SessionHarness\bin\Debug\net9.0\DreamGenClone.SessionHarness.exe
        It must NOT print "Mandatory Label\Low Mandatory Level". A Low-labeled exe runs at Low integrity and cannot
        write the Medium-integrity dev DB: SQLite reports Error 8 "attempt to write a readonly database" although the
        DB is writable and reads still work. Rebuild to a Medium output directory; do not change DB permissions.
        See DreamGenClone.SessionHarness/README.md "Integrity preflight before a live write".

        Commands:
          legacy  Run the legacy RP engine end to end on a database copy.
                  --source-db <path>          (required) database to copy
                  --recipe <path>             (required) recipe JSON
                  --runs <n>                  (required) number of runs
                  --max-steps <n>             (required) auto-play steps per run
                  [--judge-temperature <t>]   optional LLM-judge temperature
                  [--out <dir>]               optional output root
          v1      Run the V1 Wizard-of-Oz experiment.
                  --source-db <path>          (required) database to copy
                  --fixtures <dir>            (required) fixtures directory
                  --samples <n>               (required) samples per case position
                  --judge-temperature <t>     (required) judge temperature
                  [--only <caseId>]           optional single case
                  [--out <dir>]               optional output root
          convert Convert legacy rows into the Drama content pack (CP-1, deterministic).
                  --source-db <path>          (required) database to copy
                  --out <dir>                 (required) output content-pack directory
          pack-manifest
                  Rebuild a content pack's pack.json from the entry files on disk (use after authored entries land).
                  --dir <dir>                 (required) content-pack directory
                  --version <v>               (required) pack version for the manifest
                  [--pack-id <id>]            optional pack id (read from the existing pack.json when omitted)
          headless Run the pure Drama layers across seeds with no LLM (A-44).
                  --source-db <path>          (required) database to copy
                  --recipe <json>             (required) headless recipe
                  --runs <n>                  (required) number of seeded runs
                  --max-steps <n>             (required) maximum steps per run
                  --seed <n>                  (required) base session seed
          drama   Auto-play a Drama session over a database copy and print the G2 report.
                  --source-db <path>          (required) database to copy (or live dev DB in live modes)
                  --session <id>              (required except with --live-fresh-genesis) Drama session to auto-play
                  --runs <n>                  (required except --live-fresh-genesis, where default is 1) number of runs
                  --max-steps <n>             (required) maximum steps per run
                  [--scripted]                optional deterministic fake completion client
                  [--live-new-session]        pin a new session in the live development database (one run, at most 40 steps)
                  [--live-resume]             continue an existing live harness session (one run, at most 40 total beats)
                  [--live-fresh-genesis]      create and play a fresh-genesis session in the live dev DB (requires --scenario)
                  [--scenario <id|name>]      scenario id or name (required with --live-fresh-genesis)
                  [--seed <n>]                optional 64-bit session seed (with --live-fresh-genesis)
                  [--add-other <spec>]        session-creation other-man addition (repeatable, with --live-fresh-genesis)
                  [--remove-other <charId>]   session-creation other-man removal (repeatable, with --live-fresh-genesis)
                  [--actor-preset <spec>]     concrete per-actor preset/speech override (repeatable, with --live-fresh-genesis)
                  [--introduce-other <spec>]  mid-session admission at step <k> (repeatable, with --live-fresh-genesis)
                  [--out <dir>]               optional output root
          drama-create  Create a Drama session, apply per-actor preset overrides through the genesis draft, validate
                        step-0 genesis via GenesisValidationGate, then auto-play it and write the run to --out.
                  --source-db <path>          (required) database to copy (or live dev DB with --live-fresh-genesis)
                  --out <dir>                 (required) output root for the run artifacts
                  --scenario <id|name>        (default The Party) scenario to create the session for
                  --max-steps <n>             (required) auto-play steps per run
                  [--runs <n>]                number of independent sessions (default 1)
                  [--seed <n>]                base session seed (default: a fresh random seed; run i uses seed + i)
                  [--live-fresh-genesis]      run directly against live DreamGenClone.Web\data\dreamgenclone.dev.db (1 run, <=40 steps)
                  [--add-other <charId>[:location=<locId>,origin=<originId>]]
                                              add an other man to this session's projected cast via SessionCastBuilder (repeatable)
                  [--remove-other <charId>]   remove an other man from this session's projected cast (DQ-15=B min 1; repeatable)
                  [--actor-preset <agentIdOrSlot>:personality=<id>,sexualSelf=<id>,vocal=<n>,explicit=<n>,adoration=<lvl>,husbandRef=<lvl>]
                                              concrete per-actor preset & 4-axis speech override (wife, husband, other:1, other:2, or AgentId; repeatable)
                  [--introduce-other <step>=<charId>[:personality=<id>,sexualSelf=<id>,origin=<id>,location=<locId>]]
                                              schedule a real mid-session AdmitOtherManAsync call at step <step> (repeatable)
                  [--wife-personality <id>]   wife's personality preset, e.g. wife.uninhibited
                  [--wife-sexual-self <id>]   wife's sexual-self preset, e.g. sexself.high-libido
                  [--husband-personality <id>] husband's personality preset, e.g. husband.proud (the Party draws it
                                              otherwise, so a sweep needs this to pin the husband)
                  [--husband-sexual-self <id>] husband's sexual-self preset, e.g. sexself.voyeur
                  [--other-personality <id>]  single other man's personality preset (fails fast on 2+ other men; prefer --actor-preset)
                  [--other-sexual-self <id>]  single other man's sexual-self preset (fails fast on 2+ other men; prefer --actor-preset)
                  [--other-character <scenarioCharId>] one scenario character per other-man slot, in order (repeatable):
                                              slot 1 = other, slot 2 = other2. No pack character; a one-other-man
                                              scenario passes one id. The character must be in the scenario setup cast.
                  [--wife-dimension <p>=<v>]  pin one of the wife's draft dimensions (repeatable), e.g.
                                              disposition.conscience=95
                  [--husband-dimension <p>=<v>] pin one of the husband's draft dimensions (repeatable): the readings the
                                              watcher's response is chosen from and, for theme 7, humiliation vs compersion;
                                              the value is validated against the CHOSEN personality preset's range
                  [--granularity <mode>]      pin the pacing of every beat: collapse | normal | playout
                  [--pin-storylet <step>=<id>] force a storylet at a journal step (repeatable), e.g.
                                              8=frame.window.shrinks.phone (disallowed with --live-fresh-genesis)
                  [--ignore-prose-moves]      hold every agent where the plan put them (drop prose moved/arrived/left;
                                              a validation control, journaled as deviations)
                  [--no-tendencies]           create the session with no tendency selected (the engine's base mode)
          drama-situation
                  Run one named non-scripted situation profile (Handoff 09 §5.4, I-18) and emit Pass/Fail/Inconclusive.
                  --source-db <path>          (required) database to copy (or live dev DB with --live)
                  --case <caseId>             (required) named situation id (e.g. sit.oblivious-husband, sit.group-two-men-start)
                  --max-steps <n>             (required) auto-play steps (<=40 with --live)
                  --out <dir>                 (required) output root
                  [--seed <n>]                optional 64-bit seed
                  [--scenario <id|name>]      optional scenario override
                  [--session <id>]            source session id (required for sit.pinned-genesis-regression)
                  [--live]                    run against live DreamGenClone.Web\data\dreamgenclone.dev.db
                  [--scripted]                offline scripted client (supported ONLY for --case sit.pinned-genesis-regression; cannot combine with --live)
                  [--add-other <spec>]        optional extra cast addition (repeatable)
                  [--remove-other <charId>]   optional cast removal (repeatable)
                  [--actor-preset <spec>]     optional concrete per-actor preset override (repeatable)
                  [--introduce-other <spec>]  optional mid-session admission (repeatable)
          drama-compare
                  Run paired A-vs-B preset-sensitivity comparison (Handoff 09 §5.5, DQ-17=A) and emit comparison.json/.md.
                  --source-db <path>          (required) database to copy (or live dev DB with --live)
                  --out <dir>                 (required) output root
                  --seed <n>                  (required) shared 64-bit seed for Run A and Run B
                  --max-steps <n>             (required) auto-play steps per run (<=40 with --live)
                  --actor <agentIdOrSlot>     (required) single actor whose preset is flipped (wife, husband, other:1, other:2, or AgentId)
                  --preset-a <spec>           (required) Run A preset (personality id or key=value pairs)
                  --preset-b <spec>           (required) Run B preset (personality id or key=value pairs; must differ from --preset-a)
                  [--scenario <id|name>]      (default The Party) scenario id or name
                  [--actor-preset <spec>]     shared preset overrides for other actors held constant across A and B (repeatable)
                  [--add-other <spec>]        shared session-creation other-man additions (repeatable)
                  [--remove-other <charId>]   shared session-creation other-man removals (repeatable)
                  [--live]                    run both sessions against live dev DB (DQ-17=A paired A-vs-B)
        """;

    internal static HarnessCommand Parse(string[] args)
    {
        if (args.Length == 0)
        {
            throw new HarnessUsageException("No command given.");
        }

        var command = args[0];
        var rest = args[1..];

        return command switch
        {
            "drama" => ParseDrama(rest),
            "drama-create" => ParseDramaCreate(rest),
            "drama-situation" => ParseDramaSituation(rest),
            "drama-compare" => ParseDramaCompare(rest),
            "convert" => ParseConvert(rest),
            "pack-manifest" => ParsePackManifest(rest),
            "headless" => ParseHeadless(rest),
            "legacy" => ParseLegacy(rest),
            "v1" => ParseV1(rest),
            _ => throw new HarnessUsageException($"Unknown command '{command}'."),
        };
    }

    private static HarnessCommand ParseLegacy(string[] args)
    {
        var map = ParseOptions(args);
        var sourceDb = Required(map, "source-db");
        var recipe = Required(map, "recipe");
        var runs = RequiredInt(map, "runs");
        var maxSteps = RequiredInt(map, "max-steps");
        var judgeTemperature = OptionalDecimal(map, "judge-temperature");
        var outDir = Optional(map, "out");

        if (runs <= 0)
        {
            throw new HarnessUsageException("--runs must be a positive integer.");
        }

        if (maxSteps <= 0)
        {
            throw new HarnessUsageException("--max-steps must be a positive integer.");
        }

        return new LegacyCommand(sourceDb, recipe, runs, maxSteps, judgeTemperature, outDir);
    }

    private static HarnessCommand ParseV1(string[] args)
    {
        var map = ParseOptions(args);
        var sourceDb = Required(map, "source-db");
        var fixtures = Required(map, "fixtures");
        var samples = RequiredInt(map, "samples");
        var judgeTemperature = RequiredDecimal(map, "judge-temperature");
        var only = Optional(map, "only");
        var outDir = Optional(map, "out");

        if (samples <= 0)
        {
            throw new HarnessUsageException("--samples must be a positive integer.");
        }

        return new V1Command(sourceDb, fixtures, samples, judgeTemperature, only, outDir);
    }

    private static HarnessCommand ParseConvert(string[] args)
    {
        var map = ParseOptions(args);
        var sourceDb = Required(map, "source-db");
        var outDir = Required(map, "out");

        return new ConvertCommand(sourceDb, outDir);
    }

    private static HarnessCommand ParsePackManifest(string[] args)
    {
        var map = ParseOptions(args);
        var dir = Required(map, "dir");
        var version = Required(map, "version");
        var packId = Optional(map, "pack-id");

        if (string.IsNullOrWhiteSpace(version))
        {
            throw new HarnessUsageException("--version must be a non-empty pack version.");
        }

        return new PackManifestCommand(dir, version, packId);
    }

    private static HarnessCommand ParseDrama(string[] args)
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        var scripted = false;
        var liveNewSession = false;
        var liveResume = false;
        var liveFreshGenesis = false;
        var addedOthers = new List<DramaAddOtherSpec>();
        var removedOthers = new List<string>();
        var actorPresets = new List<DramaActorPresetSpec>();
        var seenActorTargets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var introductions = new List<DramaIntroduceOtherSpec>();
        var known = new HashSet<string>(StringComparer.Ordinal)
        {
            "source-db", "session", "runs", "max-steps", "out", "scenario", "seed",
        };

        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            if (string.Equals(arg, "--scripted", StringComparison.Ordinal))
            {
                if (scripted)
                {
                    throw new HarnessUsageException("Option '--scripted' was given twice.");
                }

                scripted = true;
                continue;
            }

            if (string.Equals(arg, "--live-new-session", StringComparison.Ordinal))
            {
                if (liveNewSession)
                {
                    throw new HarnessUsageException("Option '--live-new-session' was given twice.");
                }

                liveNewSession = true;
                continue;
            }

            if (string.Equals(arg, "--live-resume", StringComparison.Ordinal))
            {
                if (liveResume)
                {
                    throw new HarnessUsageException("Option '--live-resume' was given twice.");
                }

                liveResume = true;
                continue;
            }

            if (string.Equals(arg, "--live-fresh-genesis", StringComparison.Ordinal))
            {
                if (liveFreshGenesis)
                {
                    throw new HarnessUsageException("Option '--live-fresh-genesis' was given twice.");
                }

                liveFreshGenesis = true;
                continue;
            }

            if (!arg.StartsWith("--", StringComparison.Ordinal))
            {
                throw new HarnessUsageException($"Expected an option, got '{arg}'.");
            }

            var key = arg[2..];
            if (string.Equals(key, "add-other", StringComparison.Ordinal)
                || string.Equals(key, "remove-other", StringComparison.Ordinal)
                || string.Equals(key, "actor-preset", StringComparison.Ordinal)
                || string.Equals(key, "introduce-other", StringComparison.Ordinal))
            {
                if (i + 1 >= args.Length || args[i + 1].StartsWith("--", StringComparison.Ordinal))
                {
                    throw new HarnessUsageException($"Option '--{key}' requires a value.");
                }

                var val = args[++i];
                switch (key)
                {
                    case "add-other":
                        addedOthers.Add(ParseAddOtherSpec(val));
                        break;
                    case "remove-other":
                        removedOthers.Add(ParseRemoveOtherId(val));
                        break;
                    case "actor-preset":
                        AddUniqueActorPreset(actorPresets, seenActorTargets, ParseActorPresetSpec(val));
                        break;
                    case "introduce-other":
                        introductions.Add(ParseIntroduceOtherSpec(val));
                        break;
                }

                continue;
            }

            if (!known.Contains(key))
            {
                throw new HarnessUsageException($"Unknown 'drama' option '--{key}'.");
            }

            if (i + 1 >= args.Length || args[i + 1].StartsWith("--", StringComparison.Ordinal))
            {
                throw new HarnessUsageException($"Option '--{key}' requires a value.");
            }

            map[key] = args[++i];
        }

        var liveModeCount = (liveNewSession ? 1 : 0) + (liveResume ? 1 : 0) + (liveFreshGenesis ? 1 : 0);
        if (liveModeCount > 1)
        {
            throw new HarnessUsageException(
                "--live-new-session, --live-resume, and --live-fresh-genesis cannot be combined.");
        }

        var sourceDb = Required(map, "source-db");
        var maxSteps = RequiredInt(map, "max-steps");
        var outDir = Optional(map, "out");
        var scenario = Optional(map, "scenario");
        long? seed = null;
        if (map.TryGetValue("seed", out var rawSeed))
        {
            seed = ParseSeed(rawSeed);
        }

        if (maxSteps <= 0)
        {
            throw new HarnessUsageException("--max-steps must be a positive integer.");
        }

        if (liveFreshGenesis)
        {
            if (map.ContainsKey("session"))
            {
                throw new HarnessUsageException(
                    "--session cannot be used with --live-fresh-genesis; pass --scenario instead.");
            }

            if (string.IsNullOrWhiteSpace(scenario))
            {
                throw new HarnessUsageException(
                    "Option '--live-fresh-genesis' requires '--scenario <id|name>'.");
            }

            var freshRuns = map.ContainsKey("runs") ? RequiredInt(map, "runs") : 1;
            if (scripted || freshRuns != 1 || maxSteps > 40)
            {
                throw new HarnessUsageException(
                    "Live mode requires --runs 1, at most 40 steps, and no --scripted flag.");
            }

            return new DramaCommand(
                sourceDb,
                string.Empty,
                freshRuns,
                maxSteps,
                Scripted: false,
                outDir,
                LiveNewSession: false,
                LiveResume: false,
                LiveFreshGenesis: true,
                Scenario: scenario.Trim(),
                Seed: seed,
                AddedOthers: addedOthers.Count == 0 ? null : addedOthers,
                RemovedOthers: removedOthers.Count == 0 ? null : removedOthers,
                ActorPresets: actorPresets.Count == 0 ? null : actorPresets,
                Introductions: introductions.Count == 0 ? null : introductions);
        }

        if (scenario is not null || seed is not null || addedOthers.Count > 0 || removedOthers.Count > 0
            || actorPresets.Count > 0 || introductions.Count > 0)
        {
            throw new HarnessUsageException(
                "Options --scenario, --seed, --add-other, --remove-other, --actor-preset, and --introduce-other "
                + "on 'drama' require '--live-fresh-genesis'.");
        }

        var session = Required(map, "session");
        var runs = RequiredInt(map, "runs");

        if (runs <= 0)
        {
            throw new HarnessUsageException("--runs must be a positive integer.");
        }

        if ((liveNewSession || liveResume) && (scripted || runs != 1 || maxSteps > 40))
        {
            throw new HarnessUsageException(
                "Live mode requires --runs 1, at most 40 steps, and no --scripted flag.");
        }

        return new DramaCommand(sourceDb, session, runs, maxSteps, scripted, outDir, liveNewSession, liveResume);
    }

    /// <summary>
    /// Parses <c>drama-create</c>. Its options are stricter than the other commands' because several are repeatable
    /// and each value is validated here, so a typo fails before any database copy or model call.
    /// </summary>
    private static HarnessCommand ParseDramaCreate(string[] args)
    {
        string? sourceDb = null;
        string? outDir = null;
        string? scenario = null;
        int? runs = null;
        int? maxSteps = null;
        long? seed = null;
        string? wifePersonality = null;
        string? wifeSexualSelf = null;
        string? husbandPersonality = null;
        string? husbandSexualSelf = null;
        var otherCharacters = new List<string>();
        string? otherPersonality = null;
        string? otherSexualSelf = null;
        var tendencies = new List<string>();
        DramaGranularity? granularity = null;
        var wifeDimensions = new List<DramaDimensionPin>();
        var husbandDimensions = new List<DramaDimensionPin>();
        var storyletPins = new List<DramaStoryletPin>();
        var addedOthers = new List<DramaAddOtherSpec>();
        var removedOthers = new List<string>();
        var actorPresets = new List<DramaActorPresetSpec>();
        var seenActorTargets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var introductions = new List<DramaIntroduceOtherSpec>();
        var ignoreProseMoves = false;
        var noTendencies = false;
        var agentDirected = false;
        var liveFreshGenesis = false;
        var seen = new HashSet<string>(StringComparer.Ordinal);

        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            if (!arg.StartsWith("--", StringComparison.Ordinal))
            {
                throw new HarnessUsageException($"Expected an option, got '{arg}'.");
            }

            if (string.Equals(arg, "--ignore-prose-moves", StringComparison.Ordinal))
            {
                if (ignoreProseMoves)
                {
                    throw new HarnessUsageException("Option '--ignore-prose-moves' was given twice.");
                }

                ignoreProseMoves = true;
                continue;
            }

            if (string.Equals(arg, "--agent-directed", StringComparison.Ordinal))
            {
                if (agentDirected)
                {
                    throw new HarnessUsageException("Option '--agent-directed' was given twice.");
                }

                agentDirected = true;
                continue;
            }

            if (string.Equals(arg, "--no-tendencies", StringComparison.Ordinal))
            {
                if (noTendencies)
                {
                    throw new HarnessUsageException("Option '--no-tendencies' was given twice.");
                }

                noTendencies = true;
                continue;
            }

            if (string.Equals(arg, "--live-fresh-genesis", StringComparison.Ordinal))
            {
                if (liveFreshGenesis)
                {
                    throw new HarnessUsageException("Option '--live-fresh-genesis' was given twice.");
                }

                liveFreshGenesis = true;
                continue;
            }

            var key = arg[2..];
            if (i + 1 >= args.Length || args[i + 1].StartsWith("--", StringComparison.Ordinal))
            {
                throw new HarnessUsageException($"Option '--{key}' requires a value.");
            }

            var value = args[++i];
            switch (key)
            {
                case "source-db":
                    RequireOnce(seen, key);
                    sourceDb = value;
                    break;
                case "out":
                    RequireOnce(seen, key);
                    outDir = value;
                    break;
                case "scenario":
                    RequireOnce(seen, key);
                    scenario = value;
                    break;
                case "runs":
                    RequireOnce(seen, key);
                    runs = ParsePositiveInt(key, value);
                    break;
                case "max-steps":
                    RequireOnce(seen, key);
                    maxSteps = ParsePositiveInt(key, value);
                    break;
                case "seed":
                    RequireOnce(seen, key);
                    seed = ParseSeed(value);
                    break;
                case "wife-personality":
                    RequireOnce(seen, key);
                    wifePersonality = value;
                    break;
                case "wife-sexual-self":
                    RequireOnce(seen, key);
                    wifeSexualSelf = value;
                    break;
                case "husband-personality":
                    RequireOnce(seen, key);
                    husbandPersonality = value;
                    break;
                case "husband-sexual-self":
                    RequireOnce(seen, key);
                    husbandSexualSelf = value;
                    break;
                case "tendency":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        throw new HarnessUsageException("Option '--tendency' needs a theme id.");
                    }

                    tendencies.Add(value.Trim());
                    break;
                case "other-personality":
                    RequireOnce(seen, key);
                    otherPersonality = value;
                    break;
                case "other-sexual-self":
                    RequireOnce(seen, key);
                    otherSexualSelf = value;
                    break;
                case "other-character":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        throw new HarnessUsageException("Option '--other-character' needs a scenario character id.");
                    }

                    otherCharacters.Add(value.Trim());
                    break;
                case "add-other":
                    addedOthers.Add(ParseAddOtherSpec(value));
                    break;
                case "remove-other":
                    removedOthers.Add(ParseRemoveOtherId(value));
                    break;
                case "actor-preset":
                    AddUniqueActorPreset(actorPresets, seenActorTargets, ParseActorPresetSpec(value));
                    break;
                case "introduce-other":
                    introductions.Add(ParseIntroduceOtherSpec(value));
                    break;
                case "wife-dimension":
                    wifeDimensions.Add(ParseDimensionPin(value));
                    break;
                case "husband-dimension":
                    husbandDimensions.Add(ParseDimensionPin(value));
                    break;
                case "granularity":
                    RequireOnce(seen, key);
                    granularity = ParseGranularity(value);
                    break;
                case "pin-storylet":
                    storyletPins.Add(ParseStoryletPin(value));
                    break;
                default:
                    throw new HarnessUsageException($"Unknown 'drama-create' option '--{key}'.");
            }
        }

        if (sourceDb is null)
        {
            throw new HarnessUsageException("Missing required option '--source-db'.");
        }

        if (outDir is null)
        {
            throw new HarnessUsageException("Missing required option '--out'.");
        }

        if (maxSteps is null)
        {
            throw new HarnessUsageException("Missing required option '--max-steps'.");
        }

        var effectiveRuns = runs is int r ? r : 1;
        if (liveFreshGenesis)
        {
            if (effectiveRuns != 1 || maxSteps.Value > 40)
            {
                throw new HarnessUsageException(
                    "Option '--live-fresh-genesis' requires --runs 1 and at most 40 steps.");
            }

            if (storyletPins.Count > 0)
            {
                throw new HarnessUsageException(
                    "Option '--pin-storylet' is forbidden with '--live-fresh-genesis' (I-18: no scripted arcs).");
            }
        }

        return new DramaCreateCommand(
            sourceDb,
            outDir,
            effectiveRuns,
            maxSteps.Value,
            seed,
            string.IsNullOrWhiteSpace(scenario) ? "The Party" : scenario.Trim(),
            string.IsNullOrWhiteSpace(wifePersonality) ? null : wifePersonality.Trim(),
            string.IsNullOrWhiteSpace(wifeSexualSelf) ? null : wifeSexualSelf.Trim(),
            wifeDimensions,
            husbandDimensions,
            granularity,
            storyletPins,
            ignoreProseMoves,
            noTendencies,
            string.IsNullOrWhiteSpace(husbandPersonality) ? null : husbandPersonality.Trim(),
            otherCharacters,
            OtherPersonality: string.IsNullOrWhiteSpace(otherPersonality) ? null : otherPersonality.Trim(),
            Tendencies: tendencies.Count == 0 ? null : tendencies,
            AgentDirected: agentDirected,
            HusbandSexualSelf: string.IsNullOrWhiteSpace(husbandSexualSelf) ? null : husbandSexualSelf.Trim(),
            OtherSexualSelf: string.IsNullOrWhiteSpace(otherSexualSelf) ? null : otherSexualSelf.Trim(),
            LiveFreshGenesis: liveFreshGenesis,
            AddedOthers: addedOthers.Count == 0 ? null : addedOthers,
            RemovedOthers: removedOthers.Count == 0 ? null : removedOthers,
            ActorPresets: actorPresets.Count == 0 ? null : actorPresets,
            Introductions: introductions.Count == 0 ? null : introductions);
    }

    private static HarnessCommand ParseDramaSituation(string[] args)
    {
        string? sourceDb = null;
        string? caseId = null;
        int? maxSteps = null;
        string? outDir = null;
        long? seed = null;
        string? scenario = null;
        string? session = null;
        var live = false;
        var scripted = false;
        var addedOthers = new List<DramaAddOtherSpec>();
        var removedOthers = new List<string>();
        var actorPresets = new List<DramaActorPresetSpec>();
        var seenActorTargets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var introductions = new List<DramaIntroduceOtherSpec>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            if (!arg.StartsWith("--", StringComparison.Ordinal))
            {
                throw new HarnessUsageException($"Expected an option, got '{arg}'.");
            }

            if (string.Equals(arg, "--live", StringComparison.Ordinal))
            {
                if (live)
                {
                    throw new HarnessUsageException("Option '--live' was given twice.");
                }

                live = true;
                continue;
            }

            if (string.Equals(arg, "--scripted", StringComparison.Ordinal))
            {
                if (scripted)
                {
                    throw new HarnessUsageException("Option '--scripted' was given twice.");
                }

                scripted = true;
                continue;
            }

            var key = arg[2..];
            if (i + 1 >= args.Length || args[i + 1].StartsWith("--", StringComparison.Ordinal))
            {
                throw new HarnessUsageException($"Option '--{key}' requires a value.");
            }

            var value = args[++i];
            switch (key)
            {
                case "source-db":
                    RequireOnce(seen, key);
                    sourceDb = value;
                    break;
                case "case":
                    RequireOnce(seen, key);
                    caseId = value.Trim();
                    break;
                case "max-steps":
                    RequireOnce(seen, key);
                    maxSteps = ParsePositiveInt(key, value);
                    break;
                case "out":
                    RequireOnce(seen, key);
                    outDir = value;
                    break;
                case "seed":
                    RequireOnce(seen, key);
                    seed = ParseSeed(value);
                    break;
                case "scenario":
                    RequireOnce(seen, key);
                    scenario = value.Trim();
                    break;
                case "session":
                    RequireOnce(seen, key);
                    session = value.Trim();
                    break;
                case "add-other":
                    addedOthers.Add(ParseAddOtherSpec(value));
                    break;
                case "remove-other":
                    removedOthers.Add(ParseRemoveOtherId(value));
                    break;
                case "actor-preset":
                    AddUniqueActorPreset(actorPresets, seenActorTargets, ParseActorPresetSpec(value));
                    break;
                case "introduce-other":
                    introductions.Add(ParseIntroduceOtherSpec(value));
                    break;
                default:
                    throw new HarnessUsageException($"Unknown 'drama-situation' option '--{key}'.");
            }
        }

        if (sourceDb is null)
        {
            throw new HarnessUsageException("Missing required option '--source-db'.");
        }

        if (string.IsNullOrWhiteSpace(caseId))
        {
            throw new HarnessUsageException("Missing required option '--case'.");
        }

        if (!SituationHarnessEvaluator.IsKnownCaseId(caseId))
        {
            throw new HarnessUsageException(
                $"Unknown situation case '{caseId}'. Known cases: {string.Join(", ", SituationHarnessEvaluator.KnownCaseIds)}.");
        }

        if (maxSteps is null)
        {
            throw new HarnessUsageException("Missing required option '--max-steps'.");
        }

        if (outDir is null)
        {
            throw new HarnessUsageException("Missing required option '--out'.");
        }

        if (live && scripted)
        {
            throw new HarnessUsageException("--live and --scripted cannot be combined.");
        }

        if (scripted
            && !string.Equals(caseId, SituationHarnessEvaluator.CasePinnedGenesisRegression, StringComparison.Ordinal))
        {
            throw new HarnessUsageException(
                $"Option '--scripted' is only supported for '--case {SituationHarnessEvaluator.CasePinnedGenesisRegression}'; "
                + $"fresh-genesis situation '{caseId}' requires live LLM genesis creation and cannot run with '--scripted'.");
        }

        if (live && maxSteps.Value > 40)
        {
            throw new HarnessUsageException("Live situation mode allows at most 40 steps.");
        }

        if (string.Equals(caseId, SituationHarnessEvaluator.CasePinnedGenesisRegression, StringComparison.Ordinal)
            && string.IsNullOrWhiteSpace(session))
        {
            throw new HarnessUsageException(
                $"Situation case '{caseId}' requires '--session <sourceSessionId>' to clone an accepted genesis.");
        }

        return new DramaSituationCommand(
            sourceDb,
            caseId,
            maxSteps.Value,
            outDir,
            seed,
            scenario,
            session,
            live,
            scripted,
            addedOthers.Count == 0 ? null : addedOthers,
            removedOthers.Count == 0 ? null : removedOthers,
            actorPresets.Count == 0 ? null : actorPresets,
            introductions.Count == 0 ? null : introductions);
    }

    private static HarnessCommand ParseDramaCompare(string[] args)
    {
        string? sourceDb = null;
        string? outDir = null;
        string? scenario = null;
        long? seed = null;
        int? maxSteps = null;
        string? actorTarget = null;
        string? rawPresetA = null;
        string? rawPresetB = null;
        var live = false;
        var addedOthers = new List<DramaAddOtherSpec>();
        var removedOthers = new List<string>();
        var sharedPresets = new List<DramaActorPresetSpec>();
        var seenSharedTargets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seen = new HashSet<string>(StringComparer.Ordinal);

        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            if (!arg.StartsWith("--", StringComparison.Ordinal))
            {
                throw new HarnessUsageException($"Expected an option, got '{arg}'.");
            }

            if (string.Equals(arg, "--live", StringComparison.Ordinal))
            {
                if (live)
                {
                    throw new HarnessUsageException("Option '--live' was given twice.");
                }

                live = true;
                continue;
            }

            if (string.Equals(arg, "--scripted", StringComparison.Ordinal))
            {
                throw new HarnessUsageException(
                    "Option '--scripted' is not supported on 'drama-compare'; paired A-vs-B comparison creates fresh genesis via live LLM.");
            }

            var key = arg[2..];
            if (i + 1 >= args.Length || args[i + 1].StartsWith("--", StringComparison.Ordinal))
            {
                throw new HarnessUsageException($"Option '--{key}' requires a value.");
            }

            var value = args[++i];
            switch (key)
            {
                case "source-db":
                    RequireOnce(seen, key);
                    sourceDb = value;
                    break;
                case "out":
                    RequireOnce(seen, key);
                    outDir = value;
                    break;
                case "scenario":
                    RequireOnce(seen, key);
                    scenario = value.Trim();
                    break;
                case "seed":
                    RequireOnce(seen, key);
                    seed = ParseSeed(value);
                    break;
                case "max-steps":
                    RequireOnce(seen, key);
                    maxSteps = ParsePositiveInt(key, value);
                    break;
                case "actor":
                    RequireOnce(seen, key);
                    actorTarget = ValidateActorTarget(value, "--actor");
                    break;
                case "preset-a":
                    RequireOnce(seen, key);
                    rawPresetA = value;
                    break;
                case "preset-b":
                    RequireOnce(seen, key);
                    rawPresetB = value;
                    break;
                case "add-other":
                    addedOthers.Add(ParseAddOtherSpec(value));
                    break;
                case "remove-other":
                    removedOthers.Add(ParseRemoveOtherId(value));
                    break;
                case "actor-preset":
                    AddUniqueActorPreset(sharedPresets, seenSharedTargets, ParseActorPresetSpec(value));
                    break;
                default:
                    throw new HarnessUsageException($"Unknown 'drama-compare' option '--{key}'.");
            }
        }

        if (sourceDb is null)
        {
            throw new HarnessUsageException("Missing required option '--source-db'.");
        }

        if (outDir is null)
        {
            throw new HarnessUsageException("Missing required option '--out'.");
        }

        if (seed is null)
        {
            throw new HarnessUsageException("Missing required option '--seed'.");
        }

        if (maxSteps is null)
        {
            throw new HarnessUsageException("Missing required option '--max-steps'.");
        }

        if (actorTarget is null)
        {
            throw new HarnessUsageException("Missing required option '--actor'.");
        }

        if (rawPresetA is null)
        {
            throw new HarnessUsageException("Missing required option '--preset-a'.");
        }

        if (rawPresetB is null)
        {
            throw new HarnessUsageException("Missing required option '--preset-b'.");
        }

        if (live && maxSteps.Value > 40)
        {
            throw new HarnessUsageException("Live comparison mode allows at most 40 steps per run.");
        }

        var presetA = ParseComparePresetOption(actorTarget, rawPresetA, "--preset-a");
        var presetB = ParseComparePresetOption(actorTarget, rawPresetB, "--preset-b");
        if (Equals(presetA, presetB))
        {
            throw new HarnessUsageException(
                "Options '--preset-a' and '--preset-b' must differ to run an A-vs-B preset comparison.");
        }

        if (seenSharedTargets.Contains(actorTarget))
        {
            throw new HarnessUsageException(
                $"Shared '--actor-preset' cannot target the flipped actor '{actorTarget}'; use --preset-a and --preset-b.");
        }

        return new DramaCompareCommand(
            sourceDb,
            outDir,
            string.IsNullOrWhiteSpace(scenario) ? "The Party" : scenario,
            seed.Value,
            maxSteps.Value,
            actorTarget,
            presetA,
            presetB,
            live,
            scripted: false,
            addedOthers.Count == 0 ? null : addedOthers,
            removedOthers.Count == 0 ? null : removedOthers,
            sharedPresets.Count == 0 ? null : sharedPresets);
    }

    internal static DramaAddOtherSpec ParseAddOtherSpec(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new HarnessUsageException(
                "Option '--add-other' expects '<characterId>[:location=<locId>,origin=<originId>]'.");
        }

        var trimmed = value.Trim();
        var colon = trimmed.IndexOf(':');
        if (colon < 0)
        {
            return new DramaAddOtherSpec(trimmed);
        }

        var characterId = trimmed[..colon].Trim();
        var rest = trimmed[(colon + 1)..].Trim();
        if (characterId.Length == 0 || rest.Length == 0)
        {
            throw new HarnessUsageException(
                $"Option '--add-other' expects '<characterId>[:location=<locId>,origin=<originId>]', got '{value}'.");
        }

        string? location = null;
        string? origin = null;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var pair in ParseKeyValueList(rest, "--add-other"))
        {
            if (!seen.Add(pair.Key))
            {
                throw new HarnessUsageException($"Option '--add-other' repeated key '{pair.Key}' in '{value}'.");
            }

            switch (pair.Key)
            {
                case "location":
                    location = pair.Value;
                    break;
                case "origin":
                    origin = pair.Value;
                    break;
                default:
                    throw new HarnessUsageException(
                        $"Option '--add-other' has unknown key '{pair.Key}' (allowed: location, origin).");
            }
        }

        return new DramaAddOtherSpec(characterId, location, origin);
    }

    private static string ParseRemoveOtherId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new HarnessUsageException("Option '--remove-other' requires a character/agent id.");
        }

        return value.Trim();
    }

    internal static DramaActorPresetSpec ParseActorPresetSpec(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new HarnessUsageException(
                "Option '--actor-preset' expects '<agentIdOrSlot>:personality=<id>,sexualSelf=<id>,vocal=<n>,explicit=<n>,adoration=<lvl>,husbandRef=<lvl>'.");
        }

        var trimmed = value.Trim();
        int separatorIndex;
        if (trimmed.StartsWith("other:", StringComparison.OrdinalIgnoreCase))
        {
            var firstColon = trimmed.IndexOf(':');
            var secondColon = trimmed.IndexOf(':', firstColon + 1);
            if (secondColon < 0)
            {
                throw new HarnessUsageException(
                    $"Option '--actor-preset' cannot use bare role 'other'; specify a 1-based slot 'other:1', 'other:2', ... or a concrete agentId, got '{value}'.");
            }

            separatorIndex = secondColon;
        }
        else
        {
            separatorIndex = trimmed.IndexOf(':');
            if (separatorIndex <= 0 || separatorIndex == trimmed.Length - 1)
            {
                throw new HarnessUsageException(
                    $"Option '--actor-preset' expects '<agentIdOrSlot>:<key=value,...>', got '{value}'.");
            }
        }

        var rawTarget = trimmed[..separatorIndex].Trim();
        var rest = trimmed[(separatorIndex + 1)..].Trim();
        var target = ValidateActorTarget(rawTarget, "--actor-preset");
        if (rest.Length == 0)
        {
            throw new HarnessUsageException(
                $"Option '--actor-preset' for '{target}' requires at least one key=value override.");
        }

        return ParsePresetFields(target, rest, "--actor-preset");
    }

    private static DramaActorPresetSpec ParseComparePresetOption(string target, string raw, string optionName)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            throw new HarnessUsageException($"Option '{optionName}' requires a preset id or key=value spec.");
        }

        var trimmed = raw.Trim();
        if (!trimmed.Contains('=', StringComparison.Ordinal))
        {
            return new DramaActorPresetSpec(target, PersonalityPresetId: trimmed);
        }

        return ParsePresetFields(target, trimmed, optionName);
    }

    private static DramaActorPresetSpec ParsePresetFields(string target, string fieldList, string optionName)
    {
        string? personality = null;
        string? sexualSelf = null;
        int? vocal = null;
        int? explicitBand = null;
        SpeechAdoration? adoration = null;
        SpeechHusbandReference? husbandRef = null;
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var pair in ParseKeyValueList(fieldList, optionName))
        {
            if (!seen.Add(pair.Key))
            {
                throw new HarnessUsageException($"Option '{optionName}' repeated key '{pair.Key}'.");
            }

            switch (pair.Key)
            {
                case "personality":
                    personality = pair.Value;
                    break;
                case "sexualSelf":
                    sexualSelf = pair.Value;
                    break;
                case "vocal":
                    vocal = ParseIntInRange(pair.Value, SpeechProfile.VocalFloor, SpeechProfile.VocalCeiling, optionName, "vocal");
                    break;
                case "explicit":
                    explicitBand = ParseIntInRange(pair.Value, SpeechProfile.ExplicitFloor, SpeechProfile.ExplicitCeiling, optionName, "explicit");
                    break;
                case "adoration":
                    adoration = ParseNamedEnum<SpeechAdoration>(pair.Value, optionName, "adoration");
                    break;
                case "husbandRef":
                    husbandRef = ParseNamedEnum<SpeechHusbandReference>(pair.Value, optionName, "husbandRef");
                    break;
                default:
                    throw new HarnessUsageException(
                        $"Option '{optionName}' has unknown key '{pair.Key}' "
                        + "(allowed: personality, sexualSelf, vocal, explicit, adoration, husbandRef).");
            }
        }

        if (personality is null && sexualSelf is null && vocal is null && explicitBand is null
            && adoration is null && husbandRef is null)
        {
            throw new HarnessUsageException(
                $"Option '{optionName}' for '{target}' must specify at least one preset or speech axis.");
        }

        return new DramaActorPresetSpec(target, personality, sexualSelf, vocal, explicitBand, adoration, husbandRef);
    }

    internal static DramaIntroduceOtherSpec ParseIntroduceOtherSpec(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new HarnessUsageException(
                "Option '--introduce-other' expects '<step>=<characterId>[:personality=<id>,sexualSelf=<id>,origin=<id>,location=<locId>]'.");
        }

        var trimmed = value.Trim();
        var eq = trimmed.IndexOf('=');
        if (eq <= 0 || eq == trimmed.Length - 1)
        {
            throw new HarnessUsageException(
                $"Option '--introduce-other' expects '<step>=<characterId>[:...]', got '{value}'.");
        }

        var rawStep = trimmed[..eq].Trim();
        if (!int.TryParse(rawStep, NumberStyles.Integer, CultureInfo.InvariantCulture, out var step) || step < 1)
        {
            throw new HarnessUsageException(
                $"Option '--introduce-other' step must be an integer >= 1 (step 0 is genesis), got '{rawStep}'.");
        }

        var rhs = trimmed[(eq + 1)..].Trim();
        var colon = rhs.IndexOf(':');
        if (colon < 0)
        {
            if (rhs.Length == 0)
            {
                throw new HarnessUsageException(
                    $"Option '--introduce-other' requires a character id after '=', got '{value}'.");
            }

            return new DramaIntroduceOtherSpec(step, rhs);
        }

        var characterId = rhs[..colon].Trim();
        var rest = rhs[(colon + 1)..].Trim();
        if (characterId.Length == 0 || rest.Length == 0)
        {
            throw new HarnessUsageException(
                $"Option '--introduce-other' expects '<step>=<characterId>[:key=value,...]', got '{value}'.");
        }

        string? personality = null;
        string? sexualSelf = null;
        string? origin = null;
        string? husbandOrigin = null;
        string? otherOrigin = null;
        string? location = null;
        var offStage = false;
        int? vocal = null;
        int? explicitBand = null;
        SpeechAdoration? adoration = null;
        SpeechHusbandReference? husbandRef = null;
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var pair in ParseKeyValueList(rest, "--introduce-other"))
        {
            if (!seen.Add(pair.Key))
            {
                throw new HarnessUsageException($"Option '--introduce-other' repeated key '{pair.Key}' in '{value}'.");
            }

            switch (pair.Key)
            {
                case "personality":
                    personality = pair.Value;
                    break;
                case "sexualSelf":
                    sexualSelf = pair.Value;
                    break;
                case "origin":
                    origin = pair.Value;
                    break;
                case "husbandOrigin":
                    husbandOrigin = pair.Value;
                    break;
                case "otherOrigin":
                    otherOrigin = pair.Value;
                    break;
                case "location":
                    if (string.Equals(pair.Value, LocationVocabulary.OffStageId, StringComparison.OrdinalIgnoreCase))
                    {
                        offStage = true;
                        location = null;
                    }
                    else
                    {
                        location = pair.Value;
                    }

                    break;
                case "offStage":
                    if (!bool.TryParse(pair.Value, out var parsedOffStage))
                    {
                        throw new HarnessUsageException(
                            $"Option '--introduce-other' key 'offStage' must be true or false, got '{pair.Value}'.");
                    }

                    offStage = parsedOffStage;
                    break;
                case "vocal":
                    vocal = ParseIntInRange(pair.Value, SpeechProfile.VocalFloor, SpeechProfile.VocalCeiling, "--introduce-other", "vocal");
                    break;
                case "explicit":
                    explicitBand = ParseIntInRange(pair.Value, SpeechProfile.ExplicitFloor, SpeechProfile.ExplicitCeiling, "--introduce-other", "explicit");
                    break;
                case "adoration":
                    adoration = ParseNamedEnum<SpeechAdoration>(pair.Value, "--introduce-other", "adoration");
                    break;
                case "husbandRef":
                    husbandRef = ParseNamedEnum<SpeechHusbandReference>(pair.Value, "--introduce-other", "husbandRef");
                    break;
                default:
                    throw new HarnessUsageException(
                        $"Option '--introduce-other' has unknown key '{pair.Key}' "
                        + "(allowed: personality, sexualSelf, origin, husbandOrigin, otherOrigin, location, offStage, vocal, explicit, adoration, husbandRef).");
            }
        }

        if (offStage && location is not null)
        {
            throw new HarnessUsageException(
                $"Option '--introduce-other' cannot combine offStage=true with arrival location '{location}'.");
        }

        return new DramaIntroduceOtherSpec(
            step,
            characterId,
            personality,
            sexualSelf,
            origin,
            location,
            offStage,
            husbandOrigin,
            otherOrigin,
            vocal,
            explicitBand,
            adoration,
            husbandRef);
    }

    private static string ValidateActorTarget(string rawTarget, string optionName)
    {
        if (string.IsNullOrWhiteSpace(rawTarget))
        {
            throw new HarnessUsageException($"Option '{optionName}' requires a non-blank actor target.");
        }

        var target = rawTarget.Trim();
        if (string.Equals(target, "other", StringComparison.OrdinalIgnoreCase))
        {
            throw new HarnessUsageException(
                $"Option '{optionName}' cannot use ambiguous role 'other'; specify a concrete agentId or 1-based slot 'other:1', 'other:2', ...");
        }

        if (target.StartsWith("other:", StringComparison.OrdinalIgnoreCase))
        {
            var rawIndex = target["other:".Length..].Trim();
            if (!int.TryParse(rawIndex, NumberStyles.Integer, CultureInfo.InvariantCulture, out var slot)
                || slot < 1
                || slot > ScenarioCastValidator.MaximumConfiguredOtherMen)
            {
                throw new HarnessUsageException(
                    $"Option '{optionName}' slot '{target}' must be a 1-based index between 1 and {ScenarioCastValidator.MaximumConfiguredOtherMen}.");
            }

            return "other:" + slot.ToString(CultureInfo.InvariantCulture);
        }

        return target;
    }

    private static void AddUniqueActorPreset(
        List<DramaActorPresetSpec> list,
        HashSet<string> seenTargets,
        DramaActorPresetSpec spec)
    {
        if (!seenTargets.Add(spec.Target))
        {
            throw new HarnessUsageException(
                $"Option '--actor-preset' targeted '{spec.Target}' more than once; combine fields into one --actor-preset.");
        }

        list.Add(spec);
    }

    private static IReadOnlyList<(string Key, string Value)> ParseKeyValueList(string raw, string optionName)
    {
        var items = raw.Split(',', StringSplitOptions.None);
        var result = new List<(string Key, string Value)>(items.Length);
        foreach (var item in items)
        {
            var trimmed = item.Trim();
            var eq = trimmed.IndexOf('=');
            if (eq <= 0 || eq == trimmed.Length - 1)
            {
                throw new HarnessUsageException(
                    $"Option '{optionName}' expects comma-separated key=value pairs, got '{item}'.");
            }

            var key = trimmed[..eq].Trim();
            var val = trimmed[(eq + 1)..].Trim();
            if (key.Length == 0 || val.Length == 0)
            {
                throw new HarnessUsageException(
                    $"Option '{optionName}' has blank key or value in '{item}'.");
            }

            result.Add((key, val));
        }

        return result;
    }

    private static int ParseIntInRange(string raw, int min, int max, string optionName, string key)
    {
        if (!int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
            || parsed < min || parsed > max)
        {
            throw new HarnessUsageException(
                $"Option '{optionName}' key '{key}' must be an integer between {min} and {max}, got '{raw}'.");
        }

        return parsed;
    }

    private static TEnum ParseNamedEnum<TEnum>(string raw, string optionName, string key)
        where TEnum : struct, Enum
    {
        if (int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out _)
            || !Enum.TryParse<TEnum>(raw, ignoreCase: true, out var parsed)
            || !Enum.IsDefined(parsed))
        {
            var allowed = string.Join(", ", Enum.GetNames<TEnum>());
            throw new HarnessUsageException(
                $"Option '{optionName}' key '{key}' must be one of [{allowed}], got '{raw}'.");
        }

        return parsed;
    }

    private static long ParseSeed(string value)
        => long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedSeed)
            ? parsedSeed
            : throw new HarnessUsageException("Option '--seed' must be a 64-bit integer.");

    /// <summary>The storylet pin: <c>&lt;stepIndex&gt;=&lt;storyletId&gt;</c>. The step is the journal step index, the same
    /// number the transcript and the analyser print; the id must be non-blank (a typo fails before any model call).</summary>
    private static DramaStoryletPin ParseStoryletPin(string value)
    {
        var separator = value.IndexOf('=');
        if (separator <= 0 || separator == value.Length - 1)
        {
            throw new HarnessUsageException(
                $"Option '--pin-storylet' expects '<stepIndex>=<storyletId>', got '{value}'.");
        }

        var step = int.TryParse(value[..separator].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : throw new HarnessUsageException("Option '--pin-storylet' step must be an integer.");
        if (step < 1)
        {
            throw new HarnessUsageException("Option '--pin-storylet' step must be at least 1 (step 0 is the genesis).");
        }

        var storyletId = value[(separator + 1)..].Trim();
        if (storyletId.Length == 0)
        {
            throw new HarnessUsageException("Option '--pin-storylet' requires a storylet id.");
        }

        return new DramaStoryletPin(step, storyletId);
    }

    /// <summary>The pacing pin: <c>collapse</c>, <c>normal</c> or <c>playout</c> (case-insensitive).</summary>
    private static DramaGranularity ParseGranularity(string value)
        => value.Trim().ToLowerInvariant() switch
        {
            "collapse" => DramaGranularity.Collapse,
            "normal" => DramaGranularity.Normal,
            "playout" => DramaGranularity.PlayOut,
            _ => throw new HarnessUsageException(
                $"Option '--granularity' expects 'collapse', 'normal' or 'playout', got '{value}'."),
        };

    private static void RequireOnce(HashSet<string> seen, string key)
    {
        if (!seen.Add(key))
        {
            throw new HarnessUsageException($"Option '--{key}' was given twice.");
        }
    }

    private static int ParsePositiveInt(string key, string value)
    {
        var parsed = int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result)
            ? result
            : throw new HarnessUsageException($"Option '--{key}' must be an integer.");
        if (parsed <= 0)
        {
            throw new HarnessUsageException($"--{key} must be a positive integer.");
        }

        return parsed;
    }

    private static DramaDimensionPin ParseDimensionPin(string value)
    {
        var separator = value.IndexOf('=');
        if (separator <= 0 || separator == value.Length - 1)
        {
            throw new HarnessUsageException(
                $"Option '--wife-dimension' expects '<path>=<value>', got '{value}'.");
        }

        var path = value[..separator].Trim();
        var raw = value[(separator + 1)..].Trim();
        var parsed = decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var number)
            ? number
            : throw new HarnessUsageException($"Option '--wife-dimension' value '{raw}' is not a number.");

        return new DramaDimensionPin(path, parsed);
    }

    private static HarnessCommand ParseHeadless(string[] args)
    {
        var map = ParseOptions(args);
        var sourceDb = Required(map, "source-db");
        var recipe = Required(map, "recipe");
        var runs = RequiredInt(map, "runs");
        var maxSteps = RequiredInt(map, "max-steps");
        var seed = RequiredULong(map, "seed");

        if (runs <= 0)
        {
            throw new HarnessUsageException("--runs must be a positive integer.");
        }

        if (maxSteps <= 0)
        {
            throw new HarnessUsageException("--max-steps must be a positive integer.");
        }

        return new HeadlessCommand(sourceDb, recipe, runs, maxSteps, seed);
    }

    private static Dictionary<string, string> ParseOptions(string[] args)
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            if (!arg.StartsWith("--", StringComparison.Ordinal))
            {
                throw new HarnessUsageException($"Expected an option, got '{arg}'.");
            }

            var key = arg[2..];
            if (key.Length == 0)
            {
                throw new HarnessUsageException($"Expected an option name, got '{arg}'.");
            }

            if (i + 1 >= args.Length || args[i + 1].StartsWith("--", StringComparison.Ordinal))
            {
                throw new HarnessUsageException($"Option '--{key}' requires a value.");
            }

            map[key] = args[++i];
        }

        return map;
    }

    private static string Required(Dictionary<string, string> map, string key)
        => map.TryGetValue(key, out var value)
            ? value
            : throw new HarnessUsageException($"Missing required option '--{key}'.");

    private static int RequiredInt(Dictionary<string, string> map, string key)
        => int.TryParse(Required(map, key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
            ? value
            : throw new HarnessUsageException($"Option '--{key}' must be an integer.");

    private static ulong RequiredULong(Dictionary<string, string> map, string key)
        => ulong.TryParse(Required(map, key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
            ? value
            : throw new HarnessUsageException($"Option '--{key}' must be an unsigned integer.");

    private static decimal RequiredDecimal(Dictionary<string, string> map, string key)
        => decimal.TryParse(Required(map, key), NumberStyles.Number, CultureInfo.InvariantCulture, out var value)
            ? value
            : throw new HarnessUsageException($"Option '--{key}' must be a number.");

    private static decimal? OptionalDecimal(Dictionary<string, string> map, string key)
        => map.TryGetValue(key, out var raw)
            ? decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var value)
                ? value
                : throw new HarnessUsageException($"Option '--{key}' must be a number.")
            : null;

    private static string? Optional(Dictionary<string, string> map, string key)
        => map.TryGetValue(key, out var value) ? value : null;
}
