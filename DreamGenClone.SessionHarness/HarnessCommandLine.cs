using System.Globalization;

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

internal sealed record HeadlessCommand(string SourceDb, string Recipe, int Runs, int MaxSteps, ulong Seed)
    : HarnessCommand("headless");

internal sealed record DramaCommand(string SourceDb, string Session, int Runs, int MaxSteps, bool Scripted, string? Out)
    : HarnessCommand("drama");

/// <summary>One wife dimension the operator pins on the genesis draft (<c>--wife-dimension path=value</c>).</summary>
internal sealed record DramaDimensionPin(string Path, decimal Value);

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
    IReadOnlyList<DramaDimensionPin> WifeDimensions)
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
                  [--wife-dimension <p>=<v>]  pin one of the wife's draft dimensions (repeatable), e.g.
                                              disposition.conscience=95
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
        var wifeDimensions = new List<DramaDimensionPin>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            if (!arg.StartsWith("--", StringComparison.Ordinal))
            {
                throw new HarnessUsageException($"Expected an option, got '{arg}'.");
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
                case "wife-dimension":
                    wifeDimensions.Add(ParseDimensionPin(value));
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
            wifeDimensions);
    }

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
