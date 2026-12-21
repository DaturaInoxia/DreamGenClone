using System.Globalization;
using DreamGenClone.Domain.RolePlay.Drama.State;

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

internal sealed record DramaCommand(string SourceDb, string Session, int Runs, int MaxSteps, bool Scripted, string? Out)
    : HarnessCommand("drama");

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
    string? OtherSexualSelf = null)
    : HarnessCommand("drama-create");

/// <summary>
/// B-177 (S1): command-line parsing. Every behavior option is required (or explicit); nothing has a default.
/// Missing/invalid options raise <see cref="HarnessUsageException"/> so <c>Program</c> prints usage and exits 1.
/// </summary>
internal static class HarnessCommandLine
{
    internal const string Usage = """
        Usage: DreamGenClone.SessionHarness <command> [options]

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
                  --source-db <path>          (required) database to copy
                  --session <id>              (required) Drama session to auto-play
                  --runs <n>                  (required) number of auto-play runs
                  --max-steps <n>             (required) maximum steps per run
                  [--scripted]                optional deterministic fake completion client
                  [--out <dir>]               optional output root
          drama-create  Create a Drama session, apply the wife's preset overrides through the genesis draft, then
                        auto-play it with the real completion client and write the run to --out.
                  --source-db <path>          (required) database to copy
                  --out <dir>                 (required) output root for the run artifacts
                  --scenario <id|name>        (default The Party) scenario to create the session for
                  --max-steps <n>             (required) auto-play steps per run
                  [--runs <n>]                number of independent sessions (default 1)
                  [--seed <n>]                base session seed (default: a fresh random seed; run i uses seed + i)
                  [--wife-personality <id>]   wife's personality preset, e.g. wife.uninhibited
                  [--wife-sexual-self <id>]   wife's sexual-self preset, e.g. sexself.high-libido
                  [--husband-personality <id>] husband's personality preset, e.g. husband.proud (the Party draws it
                                              otherwise, so a sweep needs this to pin the husband)
                  [--husband-sexual-self <id>] husband's sexual-self preset, e.g. sexself.voyeur
                  [--other-personality <id>]  first other man's personality preset, e.g. om.experienced
                  [--other-sexual-self <id>]  first other man's sexual-self preset, e.g. sexself.high-libido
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
                                              8=frame.window.shrinks.phone
                  [--ignore-prose-moves]      hold every agent where the plan put them (drop prose moved/arrived/left;
                                              a validation control, journaled as deviations)
                  [--no-tendencies]           create the session with no tendency selected (the engine's base mode)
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
        var known = new HashSet<string>(StringComparer.Ordinal)
        {
            "source-db", "session", "runs", "max-steps", "out",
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

            if (!arg.StartsWith("--", StringComparison.Ordinal))
            {
                throw new HarnessUsageException($"Expected an option, got '{arg}'.");
            }

            var key = arg[2..];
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

        var sourceDb = Required(map, "source-db");
        var session = Required(map, "session");
        var runs = RequiredInt(map, "runs");
        var maxSteps = RequiredInt(map, "max-steps");
        var outDir = Optional(map, "out");

        if (runs <= 0)
        {
            throw new HarnessUsageException("--runs must be a positive integer.");
        }

        if (maxSteps <= 0)
        {
            throw new HarnessUsageException("--max-steps must be a positive integer.");
        }

        return new DramaCommand(sourceDb, session, runs, maxSteps, scripted, outDir);
    }

    /// <summary>
    /// Parses <c>drama-create</c>. Its options are stricter than the other commands' because two of them are repeatable
    /// (<c>--wife-dimension</c>) and each value is validated here, so a typo fails before any database copy or model call.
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
        var ignoreProseMoves = false;
        var noTendencies = false;
        var agentDirected = false;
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
                    seed = long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedSeed)
                        ? parsedSeed
                        : throw new HarnessUsageException("Option '--seed' must be a 64-bit integer.");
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
                    // G1 OM column (2026-12-01): the first other man's preset, same review-screen edit
                    // as --wife-personality. The second slot keeps its drawn preset.
                    RequireOnce(seen, key);
                    otherPersonality = value;
                    break;
                case "other-sexual-self":
                    RequireOnce(seen, key);
                    otherSexualSelf = value;
                    break;
                case "other-character":
                    // OPERATOR CORRECTION (2026-11-24): repeatable, ONE SCENARIO CHARACTER PER OTHER-MAN SLOT, in order.
                    // No pack character and no personality flag: the slot index is the binding.
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        throw new HarnessUsageException("Option '--other-character' needs a scenario character id.");
                    }

                    otherCharacters.Add(value.Trim());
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

        return new DramaCreateCommand(
            sourceDb,
            outDir,
            runs ?? 1,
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
            OtherSexualSelf: string.IsNullOrWhiteSpace(otherSexualSelf) ? null : otherSexualSelf.Trim());
    }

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
