using System.Text;
using System.Text.Json;
using ClosedXML.Excel;
using DreamGenClone.SessionHarness.Legacy;

namespace DreamGenClone.SessionHarness.Reporting;

internal sealed record HarnessReport(
    string RunId,
    string Command,
    string Machine,
    DateTimeOffset StartedUtc,
    IReadOnlyDictionary<string, string> Inputs,
    IReadOnlyList<LegacyRunResult> Runs,
    IReadOnlyDictionary<string, double> Aggregates);

/// <summary>Writes the machine-readable JSON report and the operator-facing Excel workbook.</summary>
internal static class ReportWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    internal static void WriteJson(HarnessReport report, string path)
        => File.WriteAllText(path, JsonSerializer.Serialize(report, JsonOptions));

    internal static void WriteXlsx(HarnessReport report, string path)
    {
        using var workbook = new XLWorkbook();

        var summary = workbook.AddWorksheet("Summary");
        summary.Cell(1, 1).Value = "runId";
        summary.Cell(1, 2).Value = report.RunId;
        summary.Cell(2, 1).Value = "command";
        summary.Cell(2, 2).Value = report.Command;
        summary.Cell(3, 1).Value = "machine";
        summary.Cell(3, 2).Value = report.Machine;
        summary.Cell(4, 1).Value = "startedUtc";
        summary.Cell(4, 2).Value = report.StartedUtc.ToString("O");
        var aggregateRow = 6;
        foreach (var (key, value) in report.Aggregates)
        {
            summary.Cell(aggregateRow, 1).Value = key;
            summary.Cell(aggregateRow, 2).Value = value;
            aggregateRow++;
        }

        var runs = workbook.AddWorksheet("Runs");
        runs.Cell(1, 1).Value = "runIndex";
        runs.Cell(1, 2).Value = "sessionId";
        runs.Cell(1, 3).Value = "stopReason";
        runs.Cell(1, 4).Value = "steps";
        runs.Cell(1, 5).Value = "interactions";
        runs.Cell(1, 6).Value = "durationMs";
        for (var i = 0; i < report.Runs.Count; i++)
        {
            var r = report.Runs[i];
            var row = i + 2;
            runs.Cell(row, 1).Value = r.RunIndex;
            runs.Cell(row, 2).Value = r.SessionId;
            runs.Cell(row, 3).Value = r.StopReason;
            runs.Cell(row, 4).Value = r.Steps;
            runs.Cell(row, 5).Value = r.Interactions;
            runs.Cell(row, 6).Value = r.DurationMs;
        }

        var calls = workbook.AddWorksheet("Calls");
        calls.Cell(1, 1).Value = "callId";
        calls.Cell(1, 2).Value = "role";
        calls.Cell(1, 3).Value = "modelIdentifier";
        calls.Cell(1, 4).Value = "promptChars";
        calls.Cell(1, 5).Value = "responseChars";
        calls.Cell(1, 6).Value = "durationMs";
        var callRow = 2;
        foreach (var run in report.Runs)
        {
            foreach (var call in run.Calls)
            {
                calls.Cell(callRow, 1).Value = call.CallId;
                calls.Cell(callRow, 2).Value = call.Role;
                calls.Cell(callRow, 3).Value = call.ModelIdentifier;
                calls.Cell(callRow, 4).Value = call.PromptChars;
                calls.Cell(callRow, 5).Value = call.ResponseChars;
                calls.Cell(callRow, 6).Value = call.DurationMs;
                callRow++;
            }
        }

        var latency = workbook.AddWorksheet("Latency");
        latency.Cell(1, 1).Value = "role";
        latency.Cell(1, 2).Value = "p50";
        latency.Cell(1, 3).Value = "p95";
        var latencyRow = 2;
        foreach (var role in report.Aggregates.Keys
                     .Where(k => k.EndsWith(":latency-p50", StringComparison.Ordinal))
                     .Select(k => k[..^":latency-p50".Length])
                     .OrderBy(r => r, StringComparer.Ordinal))
        {
            latency.Cell(latencyRow, 1).Value = role;
            latency.Cell(latencyRow, 2).Value = report.Aggregates[$"{role}:latency-p50"];
            latency.Cell(latencyRow, 3).Value = report.Aggregates[$"{role}:latency-p95"];
            latencyRow++;
        }

        var phases = workbook.AddWorksheet("Phases");
        phases.Cell(1, 1).Value = "runIndex";
        phases.Cell(1, 2).Value = "phaseSequence";
        for (var i = 0; i < report.Runs.Count; i++)
        {
            phases.Cell(i + 2, 1).Value = report.Runs[i].RunIndex;
            phases.Cell(i + 2, 2).Value = string.Join(" -> ", report.Runs[i].PhaseSequence);
        }

        workbook.SaveAs(path);
    }
}

/// <summary>Writes one Markdown transcript per run.</summary>
internal static class TranscriptWriter
{
    internal static void Write(LegacyRunResult run, string path)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"# Run {run.RunIndex}");
        sb.AppendLine();
        sb.AppendLine($"- sessionId: `{run.SessionId}`");
        sb.AppendLine($"- stopReason: {run.StopReason}");
        sb.AppendLine($"- steps: {run.Steps}");
        sb.AppendLine($"- interactions: {run.Interactions}");
        sb.AppendLine($"- durationMs: {run.DurationMs}");
        sb.AppendLine();
        sb.AppendLine("## Calls");
        sb.AppendLine();
        sb.AppendLine("| role | model | promptChars | responseChars | durationMs |");
        sb.AppendLine("|---|---|---|---|---|");
        foreach (var call in run.Calls)
        {
            sb.AppendLine($"| {call.Role} | {call.ModelIdentifier} | {call.PromptChars} | {call.ResponseChars} | {call.DurationMs} |");
        }

        File.WriteAllText(path, sb.ToString());
    }
}
