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
