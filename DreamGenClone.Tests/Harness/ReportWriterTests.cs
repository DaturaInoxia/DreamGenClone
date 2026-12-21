using ClosedXML.Excel;
using DreamGenClone.SessionHarness.Legacy;
using DreamGenClone.SessionHarness.Reporting;

namespace DreamGenClone.Tests.Harness;

public sealed class ReportWriterTests
{
    [Fact]
    public void WriteXlsx_CreatesExpectedSheets()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"report-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, "report.xlsx");
        try
        {
            var report = new HarnessReport(
                RunId: "r1",
                Command: "legacy",
                Machine: Environment.MachineName,
                StartedUtc: DateTimeOffset.UtcNow,
                Inputs: new Dictionary<string, string> { ["source-db"] = "db.db" },
                Runs:
                [
                    new LegacyRunResult(1, "s1", "MaxTurnsReached", 7, 2, new Dictionary<string, int>(), [], [], 100),
                ],
                Aggregates: new Dictionary<string, double> { ["diversity"] = 1.0 });

            ReportWriter.WriteXlsx(report, path);

            using var workbook = new XLWorkbook(path);
            Assert.Contains("Summary", workbook.Worksheets.Select(w => w.Name));
            Assert.Contains("Runs", workbook.Worksheets.Select(w => w.Name));
            Assert.Contains("Calls", workbook.Worksheets.Select(w => w.Name));
            Assert.Contains("Latency", workbook.Worksheets.Select(w => w.Name));
            Assert.Contains("Phases", workbook.Worksheets.Select(w => w.Name));
        }
        finally
        {
            try
            {
                Directory.Delete(dir, recursive: true);
            }
            catch
            {
            }
        }
    }
}
